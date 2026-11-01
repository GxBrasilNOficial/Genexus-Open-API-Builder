using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Artech.Architecture.Common.Objects;
using Artech.Common;
using Artech.Genexus.Common.Objects;
using Artech.Genexus.Common.Wiki;
using GenexusOpenApiBuilder.Extension.Domain;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace GenexusOpenApiBuilder.Extension.Diagnostics;

internal static class ApiPlanMetadataFileWriter
{
    internal const string SchemaVersionV1 = ApiPlanMetadataSchema.V1;
    internal const string SchemaVersionV2 = ApiPlanMetadataSchema.V2;
    internal const string SchemaVersionV3 = ApiPlanMetadataSchema.V3;

    /// <summary>
    /// Versão emitida por Apply, Sync e B115. A promoção V3→V4 é aditiva:
    /// acrescenta posse histórica do Folder (<c>guid</c> e
    /// <c>ownedByThisApi</c>). V1–V3 continuam sendo entradas de leitura e
    /// nunca são regravadas implicitamente só para preencher os campos novos.
    /// </summary>
    internal const string SchemaVersion = ApiPlanMetadataSchema.Current;
    internal static readonly string[] SupportedSchemaVersions = ApiPlanMetadataSchema.Supported;
    internal const string B067IntegrityVersion = ApiPlanMetadataIntegrity.Version;

    /// <summary>
    /// Lê <c>ownership.applicationId</c> de uma metadata já carregada. Metadata
    /// legada V1/V2 não tem o campo: nesse caso devolve <see langword="false"/> e a
    /// adoção tardia do identificador é registrada fora do File legado.
    /// </summary>
    internal static bool TryReadApplicationId(JObject? metadata, out Guid applicationId)
    {
        applicationId = Guid.Empty;
        var token = metadata?.SelectToken("ownership.applicationId");
        if (token is null || token.Type != JTokenType.String)
        {
            return false;
        }

        var value = token.Value<string>();
        if (string.IsNullOrWhiteSpace(value) || !Guid.TryParse(value, out var parsed) || parsed == Guid.Empty)
        {
            return false;
        }

        applicationId = parsed;
        return true;
    }

    internal static bool IsSupportedSchemaVersion(string? schemaVersion) =>
        ApiPlanMetadataSchema.IsSupported(schemaVersion);

    public static ApiPlanMetadataFileWriteResult CreateOrReencounter(
        KBModel designModel,
        Transaction transaction,
        ApiPlan apiPlan,
        ApiPlanKbObjectNameIndex kbIndex,
        ApiPlanPersistenceLog? persistenceLog = null)
    {
        return CreateOrReencounter(designModel, transaction, apiPlan, allowIntentionalContractRefresh: false, kbIndex, persistenceLog);
    }

    public static ApiPlanMetadataFileWriteResult CreateOrReencounter(
        KBModel designModel,
        Transaction transaction,
        ApiPlan apiPlan,
        bool allowIntentionalContractRefresh,
        ApiPlanKbObjectNameIndex kbIndex,
        ApiPlanPersistenceLog? persistenceLog = null)
    {
        if (designModel is null)
        {
            throw new ArgumentNullException(nameof(designModel));
        }

        if (transaction is null)
        {
            throw new ArgumentNullException(nameof(transaction));
        }

        if (apiPlan is null)
        {
            throw new ArgumentNullException(nameof(apiPlan));
        }

        if (kbIndex is null)
        {
            throw new ArgumentNullException(nameof(kbIndex));
        }

        ApiPlanWritePreflight.ValidateTransactionIdentity(transaction, apiPlan, "Gravacao de metadata B060");

        var apiObject = PreflightApiObject(designModel, apiPlan, allowIntentionalContractRefresh, kbIndex);
        var preflight = PreflightMetadataFile(designModel, transaction, apiPlan, apiObject, allowIntentionalContractRefresh, kbIndex);
        var json = CreateMetadataJson(transaction, apiPlan, apiObject, kbIndex, preflight.ExistingMetadata);
        var bytes = Encoding.UTF8.GetBytes(json);
        var file = preflight.ExistingFile ?? new WikiFileKBObject(designModel);
        if (preflight.ExistingFile is null)
        {
            file.Name = apiPlan.MetadataFileName;
        }

        var externalFileName = CreateExternalFileName(apiPlan);
        file.Description = CreateOwnedDescription(apiPlan);
        AlignWithTransactionModule(file, transaction);
        SetExtractionFlags(file);
        file.BlobPart.SetPropertyValue("FileName", externalFileName);
        file.BlobPart.Data = BinaryStream.FromBytes(bytes);
        var expectedSha256 = ComputeSha256(bytes);
        var receipt = ApiPlanSaveBoundaryProbe.Persist(
            PersistenceFaultPoint.MetadataSave,
            "Save",
            "File",
            "B060",
            file.Name,
            new FileIdentity(file.Guid, apiPlan.MetadataFileName, expectedSha256),
            file.Save,
            () => ConfirmMetadataFile(designModel, apiPlan, file, bytes, externalFileName));
        if (receipt is not null && receipt.Outcome != PersistenceOutcome.Confirmed)
        {
            throw new InvalidOperationException(
                $"Persistência da metadata '{apiPlan.MetadataFileName}' não foi confirmada: Outcome='{receipt.Outcome}', Confirmation='{receipt.Confirmation}', Detail='{receipt.ConfirmationDetail}'.",
                receipt.ConfirmationCause);
        }

        var persisted = WikiFileKBObject.GetAll(designModel)
            .Single(item => string.Equals(item.Name, apiPlan.MetadataFileName, StringComparison.OrdinalIgnoreCase));
        var persistedBytes = persisted.BlobPart?.Data?.GetBytes();
        if (persistedBytes is null || !persistedBytes.SequenceEqual(bytes))
        {
            throw new InvalidOperationException($"Gravacao de metadata B060 falhou: o File '{apiPlan.MetadataFileName}' nao preservou os bytes UTF-8 esperados.");
        }

        var persistedExternalFileName = persisted.BlobPart?.GetPropertyValue<string>("FileName");
        if (!string.Equals(persistedExternalFileName, externalFileName, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Gravacao de metadata B060 falhou: o File '{apiPlan.MetadataFileName}' nao preservou BlobPart FileName='{externalFileName}'.");
        }

        return new ApiPlanMetadataFileWriteResult(
            persisted.Name,
            persisted.Guid,
            preflight.ExistingFile is null ? ApiPlanMetadataFileWriteStatus.Created : ApiPlanMetadataFileWriteStatus.Reencountered,
            SchemaVersion,
            bytes.Length,
            expectedSha256,
            B067IntegrityVersion,
            ComputePlannedContractHash(apiPlan));
    }

    private static PersistenceConfirmation ConfirmMetadataFile(
        KBModel designModel,
        ApiPlan apiPlan,
        WikiFileKBObject file,
        byte[] expectedBytes,
        string expectedExternalFileName)
    {
        try
        {
            var matches = WikiFileKBObject.GetAll(designModel)
                .Where(item => string.Equals(item.Name, apiPlan.MetadataFileName, StringComparison.OrdinalIgnoreCase))
                .ToArray();
            if (matches.Length == 0)
            {
                return PersistenceConfirmation.Absent("File de metadata não foi reencontrado pelo nome exato.");
            }

            var persisted = matches.SingleOrDefault(item => item.Guid == file.Guid);
            if (matches.Length != 1 || persisted is null)
            {
                return PersistenceConfirmation.Divergent(
                    string.Join(",", matches.Select(item => item.Guid.ToString())),
                    "A identidade do File de metadata divergiu do alvo planejado.");
            }

            var bytes = persisted.BlobPart?.Data?.GetBytes();
            var externalFileName = persisted.BlobPart?.GetPropertyValue<string>("FileName");
            return bytes is not null && bytes.SequenceEqual(expectedBytes) && string.Equals(externalFileName, expectedExternalFileName, StringComparison.Ordinal)
                ? PersistenceConfirmation.Confirmed(persisted.Guid.ToString())
                : PersistenceConfirmation.Divergent(persisted.Guid.ToString(), "Os bytes ou o nome externo persistido não correspondem ao contrato B060.");
        }
        catch (Exception exception)
        {
            return PersistenceConfirmation.Unreadable(exception);
        }
    }

    internal static string CreateOwnedDescription(ApiPlan apiPlan)
    {
        if (apiPlan is null)
        {
            throw new ArgumentNullException(nameof(apiPlan));
        }

        return ApiPlanOwnedObjectDescription.Create(apiPlan.MetadataFileName);
    }

    private static void AlignWithTransactionModule(WikiFileKBObject file, Transaction transaction)
    {
        if (transaction.Module is not null)
        {
            file.Module = transaction.Module;
        }
    }

    private static API PreflightApiObject(KBModel designModel, ApiPlan apiPlan, bool allowIntentionalContractRefresh, ApiPlanKbObjectNameIndex kbIndex)
    {
        var apiObject = allowIntentionalContractRefresh
            ? ApiPlanApiObjectWriter.PreflightExistingApiObjectForMetadataRefresh(
                designModel,
                apiPlan,
                kbIndex)
            : ApiPlanApiObjectWriter.PreflightExistingApiObjectStrict(
                designModel,
                apiPlan,
                allowIntentionalContractRefresh: false,
                kbIndex);

        // O GUID ja foi validado antes da leitura/escrita do File; metadata-only nao passa pelo contexto transient.
        apiPlan.PlannedApiGuid = apiObject.Guid;
        return apiObject;
    }

    private static ApiPlanMetadataFilePreflightResult PreflightMetadataFile(
        KBModel designModel,
        Transaction transaction,
        ApiPlan apiPlan,
        API apiObject,
        bool allowIntentionalContractRefresh,
        ApiPlanKbObjectNameIndex kbIndex)
    {
        var matches = WikiFileKBObject.GetAll(designModel)
            .Where(file => string.Equals(file.Name, apiPlan.MetadataFileName, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (matches.Length > 1)
        {
            throw new InvalidOperationException($"Gravacao de metadata B060 bloqueada: foram encontrados {matches.Length} Files chamados '{apiPlan.MetadataFileName}'. Nenhuma alteracao foi feita.");
        }

        if (matches.Length == 0)
        {
            return new ApiPlanMetadataFilePreflightResult(null, null);
        }

        var file = matches[0];
        if (!string.Equals(file.Name, apiPlan.MetadataFileName, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Gravacao de metadata B060 bloqueada: o File '{apiPlan.MetadataFileName}' foi reencontrado com caixa divergente. Nenhuma alteracao foi feita.");
        }

        if (!ApiPlanOwnedObjectDescription.IsOwnedMetadataFile(file.Description, apiPlan.MetadataFileName, apiPlan.TransactionName))
        {
            throw new InvalidOperationException($"Gravacao de metadata B060 bloqueada: ja existe File externo ou incompativel chamado '{apiPlan.MetadataFileName}'. Nenhuma alteracao foi feita.");
        }

        var existingMetadata = ValidateExistingMetadata(file, transaction, apiPlan, apiObject, allowIntentionalContractRefresh, kbIndex);
        return new ApiPlanMetadataFilePreflightResult(file, existingMetadata);
    }

    private static JObject ValidateExistingMetadata(
        WikiFileKBObject file,
        Transaction transaction,
        ApiPlan apiPlan,
        API apiObject,
        bool allowIntentionalContractRefresh,
        ApiPlanKbObjectNameIndex kbIndex)
    {
        var bytes = file.BlobPart?.Data?.GetBytes();
        if (bytes is null || bytes.Length == 0)
        {
            throw new InvalidOperationException($"Gravacao de metadata B060 bloqueada: File proprio '{apiPlan.MetadataFileName}' nao possui JSON persistido. Nenhuma alteracao foi feita.");
        }

        JObject metadata;
        try
        {
            metadata = ApiPlanMetadataIntegrity.ParseMetadataBytes(bytes);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Gravacao de metadata B060 bloqueada: File proprio '{apiPlan.MetadataFileName}' possui JSON invalido. Nenhuma alteracao foi feita.", ex);
        }

        RequireSupportedSchemaVersion(metadata["schemaVersion"], apiPlan.MetadataFileName);
        RequireString(metadata.SelectToken("ownership.transactionName"), apiPlan.TransactionName, "ownership.transactionName", apiPlan.MetadataFileName);
        RequireString(metadata.SelectToken("ownership.transactionGuid"), transaction.Guid.ToString(), "ownership.transactionGuid", apiPlan.MetadataFileName);
        RequireString(metadata.SelectToken("ownership.apiName"), apiPlan.ApiName, "ownership.apiName", apiPlan.MetadataFileName);
        RequireApiGuid(metadata.SelectToken("ownership.apiGuid"), apiObject.Guid.ToString(), apiPlan.MetadataFileName);
        RequireString(metadata.SelectToken("ownership.metadataFileName"), apiPlan.MetadataFileName, "ownership.metadataFileName", apiPlan.MetadataFileName);
        if (!allowIntentionalContractRefresh)
        {
            ValidateB067IntegrityIfPresent(metadata, apiPlan, apiObject, kbIndex);
        }

        return metadata;
    }

    internal static bool HasCompatibleB067Integrity(JObject metadata, ApiPlanKbObjectNameIndex kbIndex, ApiPlan apiPlan, API apiObject)
    {
        if (metadata is null)
        {
            throw new ArgumentNullException(nameof(metadata));
        }

        if (kbIndex is null)
        {
            throw new ArgumentNullException(nameof(kbIndex));
        }

        if (apiPlan is null)
        {
            throw new ArgumentNullException(nameof(apiPlan));
        }

        if (apiObject is null)
        {
            throw new ArgumentNullException(nameof(apiObject));
        }

        return ApiPlanMetadataIntegrity.HasCompatibleIntegrity(
            metadata,
            ComputeServiceDescriptionsHash(apiPlan),
            ComputeCompatiblePlannedContractHashes(metadata, apiPlan),
            ComputeActualServiceDescriptionsHash(apiPlan, apiObject.ServiceGroupSource.Source),
            ApiPlanApiObjectWriter.CreateOwnedDescriptionCandidates(apiPlan),
            ComputeCompatibleExpectedServiceSources(apiPlan),
            ApiPlanBusinessComponentWriter.IsManagedApiObject(apiObject.Model, kbIndex, apiPlan, apiObject));
    }

    /// <summary>
    /// Confere se a metadata e o API Object ainda correspondem ao ultimo
    /// estado gravado pela extensao. Nao usa o ApiPlan novo: uma mudanca feita
    /// pelo Wizard ou pelo Sincronizar deve poder produzir um novo contrato.
    /// </summary>
    internal static bool HasCompatibleGeneratedBaseline(JObject metadata, API apiObject)
    {
        if (metadata is null)
        {
            throw new ArgumentNullException(nameof(metadata));
        }

        if (apiObject is null)
        {
            throw new ArgumentNullException(nameof(apiObject));
        }

        if (!HasCompatibleMetadataFingerprint(metadata))
        {
            return false;
        }

        var integrity = metadata["integrity"] as JObject;
        if (integrity is null)
        {
            return true;
        }

        var serviceNames = ((JArray?)integrity.SelectToken("generatedDescriptions.services"))
            ?.Select(item => item["serviceName"]?.Value<string>() ?? string.Empty)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .ToArray();
        if (serviceNames is null || serviceNames.Length == 0)
        {
            return false;
        }

        var actualDescriptionsHash = ApiPlanMetadataIntegrity.ComputeJsonSha256(
            ApiPlanMetadataIntegrity.CreateServiceDescriptionsContractFromSource(
                apiObject.ServiceGroupSource.Source,
                serviceNames));
        var actualSourceHash = ApiPlanMetadataIntegrity.ComputeNormalizedTextSha256(apiObject.ServiceGroupSource.Source);
        return ApiPlanMetadataIntegrity.HasCompatibleGeneratedBaseline(
            metadata,
            actualDescriptionsHash,
            actualSourceHash,
            apiObject.Description,
            apiObject.Guid.ToString());
    }

    private static void ValidateB067IntegrityIfPresent(JObject metadata, ApiPlan apiPlan, API apiObject, ApiPlanKbObjectNameIndex kbIndex)
    {
        if (!HasCompatibleB067Integrity(metadata, kbIndex, apiPlan, apiObject))
        {
            throw new InvalidOperationException($"Gravacao de metadata B067 bloqueada: File proprio '{apiPlan.MetadataFileName}' indica alteracao manual posterior em descricoes, ownership ou contrato essencial. Nenhuma alteracao foi feita.");
        }
    }

    internal static bool HasCompatibleMetadataFingerprint(JObject metadata)
    {
        return ApiPlanMetadataIntegrity.DiagnoseMetadataFingerprint(metadata).IsCompatible;
    }

    private static string CreateMetadataJson(
        Transaction transaction,
        ApiPlan apiPlan,
        API apiObject,
        ApiPlanKbObjectNameIndex kbIndex,
        JObject? previousMetadata)
    {
        var transactionStructure = BuildTransactionStructure(transaction);
        var metadata = new JObject
        {
            ["schemaVersion"] = SchemaVersion,
            ["generator"] = "Genexus Open API Builder",
            ["generatedAtUtc"] = DateTime.UtcNow.ToString("O"),
            ["ownership"] = new JObject
            {
                ["descriptionSentinel"] = CreateOwnedDescription(apiPlan),
                ["transactionName"] = apiPlan.TransactionName,
                ["transactionGuid"] = transaction.Guid.ToString(),
                ["transactionModule"] = apiPlan.ModuleTarget,
                // V3: identidade da aplicação que gravou esta metadata. Entra no
                // payload e, por consequência, no fingerprint.
                ["applicationId"] = apiPlan.ApplicationId.ToString("D"),
                ["apiName"] = apiPlan.ApiName,
                ["apiGuid"] = apiObject.Guid.ToString(),
                ["metadataFileName"] = apiPlan.MetadataFileName,
                ["restArtifactTarget"] = apiPlan.RestArtifactTarget,
                ["conflictMode"] = apiPlan.ConflictMode,
                ["reexecutionMode"] = apiPlan.ReexecutionMode,
            },
            ["api"] = new JObject
            {
                ["name"] = apiPlan.ApiName,
                ["servicesBasePath"] = apiPlan.ServicesBasePath,
                ["restPath"] = apiPlan.RestPath,
                ["endpointsCount"] = apiPlan.EndpointsCount,
            },
            ["objects"] = new JObject
            {
                ["transactionFolder"] = CreateTransactionFolderToken(apiPlan, previousMetadata, kbIndex),
                ["apiObject"] = new JObject { ["name"] = apiPlan.ApiName, ["guid"] = apiObject.Guid.ToString() },
                // B108: a Procedure do Delete rebaixada continua no inventário do Remover.
                ["procedures"] = ToStringArray(ApiPlanRetractionWriter.MetadataProcedureNames(apiPlan, kbIndex)),
                ["sdts"] = new JObject
                {
                    ["createRequest"] = apiPlan.CreateRequestSdtName,
                    ["updateRequest"] = apiPlan.UpdateRequestSdtName,
                    ["response"] = apiPlan.ResponseSdtName,
                    ["listFilters"] = apiPlan.ListFiltersSdtName,
                    // B120: envelope ListResponse deixou de ser gerado; campo omitido na metadata nova.
                    // Remover de APIs legadas ainda lê listResponse via BuildFlatOwnSdtNames.
                    ["own"] = ToStringArray(ApiPlanGeneratedApiRemovalInventory.BuildOwnSdtNamesForRemoval(apiPlan)),
                    ["shared"] = ToStringArray(apiPlan.SharedSdtNames),
                },
            },
            ["services"] = new JArray(apiPlan.Services.Select(service => new JObject
            {
                ["name"] = service.Name,
                ["httpMethod"] = service.HttpMethod,
                ["restPath"] = service.RestPath,
                ["operationId"] = service.OperationId,
                ["securityLevel"] = service.ResolveSecurityLevel(apiPlan.Security.SecurityLevel),
                ["description"] = apiPlan.ServiceDescriptions.Single(description => string.Equals(description.ServiceName, service.Name, StringComparison.OrdinalIgnoreCase)).Description,
            })),
            ["transactionStructure"] = ToFieldArray(transactionStructure),
            ["levels"] = ApiPlanMetadataLevelsCodec.CreateLevelsToken(apiPlan),
            ["fields"] = new JObject
            {
                ["primaryKey"] = ToFieldArray(apiPlan.PrimaryKey),
                ["createRequest"] = ToFieldArray(apiPlan.CreateRequestFields),
                ["updateRequest"] = ToFieldArray(apiPlan.UpdateRequestFields),
                ["response"] = ToFieldArray(apiPlan.ResponseFields),
                ["listFilters"] = new JArray(apiPlan.ListFilters.Select(filter => new JObject
                {
                    ["field"] = ToFieldObject(filter.Field),
                    ["operator"] = filter.FilterOperator,
                    ["usesPeriod"] = filter.UsesPeriod,
                    ["usesRange"] = filter.UsesRange,
                })),
                ["required"] = new JArray(apiPlan.RequiredFields.Select(field => new JObject
                {
                    ["requestName"] = field.RequestName,
                    ["fieldName"] = field.FieldName,
                    ["attributeGuid"] = ResolveRequiredAttributeGuid(apiPlan, field),
                    ["isRequired"] = field.IsRequired,
                    ["reason"] = field.Reason,
                })),
            },
            ["pagination"] = new JObject
            {
                ["defaultPageSize"] = apiPlan.DefaultPageSize,
                ["maximumPageSize"] = apiPlan.MaximumPageSize,
            },
            ["order"] = new JArray(apiPlan.StaticOrder.Select(order => new JObject
            {
                ["order"] = order.Order,
                ["attributeName"] = order.AttributeName,
                ["attributeGuid"] = ResolveOrderAttributeGuid(apiPlan, order.AttributeName, transactionStructure),
                ["direction"] = order.Direction,
            })),
            ["security"] = new JObject
            {
                ["level"] = apiPlan.Security.SecurityLevel,
                ["gamCondition"] = apiPlan.Security.GamCondition,
                ["requiresGenerationConfirmation"] = apiPlan.Security.RequiresGenerationConfirmation,
                ["notes"] = ToStringArray(apiPlan.Security.Notes),
            },
            ["errorDetail"] = new JObject
            {
                ["includeBusinessComponentMessages"] = apiPlan.IncludeBusinessComponentErrorMessages,
            },
            ["descriptions"] = new JObject
            {
                ["language"] = apiPlan.ServiceDescriptionLanguage,
                ["languageSource"] = apiPlan.ServiceDescriptionLanguageSource,
                ["fallbackUsed"] = apiPlan.ServiceDescriptionFallbackUsed,
                ["fallbackReason"] = apiPlan.ServiceDescriptionFallbackReason,
                ["services"] = new JArray(apiPlan.ServiceDescriptions.Select(description => new JObject
                {
                    ["serviceName"] = description.ServiceName,
                    ["description"] = description.Description,
                })),
            },
            ["integrity"] = CreateB067IntegrityObject(apiPlan, apiObject, kbIndex, transactionStructure),
            ["classification"] = CreateClassificationObject(apiPlan.FieldClassificationConfiguration),
            ["businessComponent"] = new JObject
            {
                ["transactionName"] = apiPlan.BusinessComponent.TransactionName,
                ["isBusinessComponent"] = apiPlan.BusinessComponent.IsBusinessComponent,
                ["enabledDuringWizard"] = apiPlan.BusinessComponent.EnabledDuringWizard,
                ["status"] = apiPlan.BusinessComponent.Status,
            },
            ["engine"] = new JObject
            {
                ["generatorTarget"] = apiPlan.GeneratorTarget,
                ["isEngineReady"] = apiPlan.IsEngineReady,
                ["readinessNotes"] = ToStringArray(apiPlan.EngineReadinessNotes),
            },
            ["scope"] = new JObject
            {
                ["b060"] = "Initial persistent metadata File only",
                ["doesNotCompleteRest"] = true,
                ["doesNotApplyFinalHttpCodes"] = true,
                ["doesNotApplyFinalSecurity"] = true,
            },
        };

        var snapshotJson = metadata.ToString(Formatting.None);
        metadata["fingerprint"] = new JObject
        {
            ["algorithm"] = "SHA-256",
            ["scope"] = "metadataWithoutFingerprint",
            ["value"] = ComputeSha256(Encoding.UTF8.GetBytes(snapshotJson)),
        };

        return metadata.ToString(Formatting.Indented) + "\n";
    }

    private static JObject CreateB067IntegrityObject(ApiPlan apiPlan, API apiObject, ApiPlanKbObjectNameIndex kbIndex, IReadOnlyList<ApiPlanField>? transactionStructure = null)
    {
        return ApiPlanMetadataIntegrity.Create(
            CreateServiceDescriptionsContract(apiPlan),
            CreatePlannedContract(apiPlan, transactionStructure: transactionStructure, includePagination: false),
            ApiPlanApiObjectWriter.CreateOwnedDescription(apiPlan),
            apiObject.Guid.ToString(),
            ResolveServiceSourceMode(apiPlan, apiObject, kbIndex),
            apiObject.ServiceGroupSource.Source,
            ComputeExpectedServiceSource(apiPlan, apiObject, kbIndex));
    }

    private static JArray CreateServiceDescriptionsContract(ApiPlan apiPlan)
    {
        return new JArray(apiPlan.ServiceDescriptions
            .OrderBy(description => description.ServiceName, StringComparer.Ordinal)
            .Select(description => new JObject
            {
                ["serviceName"] = description.ServiceName,
                ["description"] = description.Description,
            }));
    }

    private static JObject CreatePlannedContract(
        ApiPlan apiPlan,
        bool useLegacyPathParameterSyntax = false,
        IReadOnlyList<ApiPlanField>? transactionStructure = null,
        bool includePagination = true)
    {
        var contract = new JObject
        {
            ["api"] = new JObject
            {
                ["name"] = apiPlan.ApiName,
                ["servicesBasePath"] = apiPlan.ServicesBasePath,
                ["restPath"] = NormalizePlannedContractRestPath(apiPlan.RestPath, useLegacyPathParameterSyntax),
                ["securityLevel"] = apiPlan.Security.SecurityLevel,
                ["gamCondition"] = apiPlan.Security.GamCondition,
            },
            ["services"] = new JArray(apiPlan.Services.Select(service => new JObject
            {
                ["name"] = service.Name,
                ["httpMethod"] = service.HttpMethod,
                ["restPath"] = NormalizePlannedContractRestPath(service.RestPath, useLegacyPathParameterSyntax),
                ["operationId"] = service.OperationId,
            })),
            ["fields"] = new JObject
            {
                ["primaryKey"] = ToFieldArray(apiPlan.PrimaryKey),
                ["createRequest"] = ToFieldArray(apiPlan.CreateRequestFields),
                ["updateRequest"] = ToFieldArray(apiPlan.UpdateRequestFields),
                ["response"] = ToFieldArray(apiPlan.ResponseFields),
                ["listFilters"] = new JArray(apiPlan.ListFilters.Select(filter => new JObject
                {
                    ["field"] = ToFieldObject(filter.Field),
                    ["operator"] = filter.FilterOperator,
                    ["usesPeriod"] = filter.UsesPeriod,
                    ["usesRange"] = filter.UsesRange,
                })),
                ["required"] = new JArray(apiPlan.RequiredFields.Select(field => new JObject
                {
                    ["requestName"] = field.RequestName,
                    ["fieldName"] = field.FieldName,
                    ["attributeGuid"] = ResolveRequiredAttributeGuid(apiPlan, field),
                    ["isRequired"] = field.IsRequired,
                    ["reason"] = field.Reason,
                })),
            },
            ["order"] = new JArray(apiPlan.StaticOrder.Select(order => new JObject
            {
                ["order"] = order.Order,
                ["attributeName"] = order.AttributeName,
                ["attributeGuid"] = ResolveOrderAttributeGuid(apiPlan, order.AttributeName, transactionStructure),
                ["direction"] = order.Direction,
            })),
        };

        if (includePagination)
        {
            contract["pagination"] = new JObject
            {
                ["defaultPageSize"] = apiPlan.DefaultPageSize,
                ["maximumPageSize"] = apiPlan.MaximumPageSize,
            };
        }

        var levels = ApiPlanMetadataLevelsCodec.CreateLevelsToken(apiPlan);
        if (levels is not null)
        {
            contract["levels"] = levels;
        }

        return contract;
    }

    private static JObject CreateClassificationObject(ApiPlanFieldClassificationConfiguration configuration)
    {
        return new JObject
        {
            ["scope"] = configuration.Scope,
            ["source"] = configuration.Source,
            ["status"] = configuration.Status,
            ["isPersistedMetadata"] = configuration.IsPersistedMetadata,
            ["isKnowledgeBaseConfigured"] = configuration.IsKnowledgeBaseConfigured,
            ["sensitiveExactNames"] = ToStringArray(configuration.SensitiveExactNames),
            ["auditSuffixes"] = ToStringArray(configuration.AuditSuffixes),
            ["metadataContract"] = new JObject
            {
                ["schemaVersion"] = configuration.MetadataContract.SchemaVersion,
                ["sectionName"] = configuration.MetadataContract.SectionName,
                ["sensitiveExactNamesMember"] = configuration.MetadataContract.SensitiveExactNamesMember,
                ["auditExactNamesMember"] = configuration.MetadataContract.AuditExactNamesMember,
                ["auditSuffixesMember"] = configuration.MetadataContract.AuditSuffixesMember,
                ["requiredMembers"] = ToStringArray(configuration.MetadataContract.RequiredMembers),
            },
            ["notes"] = ToStringArray(configuration.Notes),
        };
    }

    private static JArray ToFieldArray(IEnumerable<ApiPlanField> fields)
    {
        return new JArray(fields.Select(ToFieldObject));
    }

    private static JObject ToFieldObject(ApiPlanField field)
    {
        return new JObject
        {
            ["order"] = field.Order,
            ["attributeGuid"] = field.AttributeGuid,
            ["name"] = field.Name,
            ["dataType"] = field.DataType,
            ["length"] = field.Length,
            ["decimals"] = field.Decimals,
            ["isPrimaryKey"] = field.IsPrimaryKey,
            ["isNullable"] = field.IsNullable,
            ["isSensitive"] = field.IsSensitive,
            ["isAuditField"] = field.IsAuditField,
            ["sensitiveClassificationSource"] = field.SensitiveClassificationSource,
            ["sensitiveClassificationReason"] = field.SensitiveClassificationReason,
            ["auditClassificationSource"] = field.AuditClassificationSource,
            ["auditClassificationReason"] = field.AuditClassificationReason,
            ["isFormula"] = field.IsFormula,
            ["isInferred"] = field.IsInferred,
            ["isRedundant"] = field.IsRedundant,
            ["isWritableByCreate"] = field.IsWritableByCreate,
            ["isWritableByUpdate"] = field.IsWritableByUpdate,
            ["isFilterEligible"] = field.IsFilterEligible,
        };
    }

    private static IReadOnlyList<ApiPlanField> BuildTransactionStructure(Transaction transaction)
    {
        return PrototypeWizardContractReader.Read(transaction).Attributes
            .OrderBy(item => item.Order)
            .Select(item => new ApiPlanField(
                item.Order,
                item.AttributeGuid,
                item.Name,
                item.DataType,
                item.Length,
                item.Decimals,
                item.IsPrimaryKey,
                item.IsNullable,
                item.IsSensitive,
                item.IsAudit,
                item.SensitiveClassificationSource,
                item.SensitiveClassificationReason,
                item.AuditClassificationSource,
                item.AuditClassificationReason,
                item.IsFormula,
                item.IsInferred,
                item.IsRedundant,
                item.IsPayloadEligible,
                item.IsUpdatePayloadEligible,
                item.IsFilterEligible))
            .ToArray();
    }

    private static string ResolveRequiredAttributeGuid(ApiPlan apiPlan, ApiPlanRequiredField field)
    {
        var source = string.Equals(field.RequestName, "UpdateRequest", StringComparison.OrdinalIgnoreCase)
            ? apiPlan.UpdateRequestFields
            : apiPlan.CreateRequestFields;
        var match = source.FirstOrDefault(item => string.Equals(item.Name, field.FieldName, StringComparison.OrdinalIgnoreCase));
        if (match is null)
        {
            throw new InvalidOperationException($"Campo required '{field.RequestName}.{field.FieldName}' nao foi encontrado no ApiPlan para gravar attributeGuid.");
        }

        return match.AttributeGuid;
    }

    private static string ResolveOrderAttributeGuid(ApiPlan apiPlan, string attributeName, IReadOnlyList<ApiPlanField>? transactionStructure = null)
    {
        var match = (transactionStructure ?? Array.Empty<ApiPlanField>())
            .Concat(apiPlan.PrimaryKey)
            .Concat(apiPlan.ResponseFields)
            .Concat(apiPlan.CreateRequestFields)
            .Concat(apiPlan.UpdateRequestFields)
            .Concat(apiPlan.ListFilters.Select(filter => filter.Field))
            .FirstOrDefault(item => string.Equals(item.Name, attributeName, StringComparison.OrdinalIgnoreCase));
        if (match is null)
        {
            throw new InvalidOperationException($"Atributo de ordenacao '{attributeName}' nao foi encontrado no ApiPlan para gravar attributeGuid.");
        }

        return match.AttributeGuid;
    }

    private static JArray ToStringArray(IEnumerable<string> values)
    {
        return new JArray(values.Select(value => new JValue(value)));
    }

    private static bool HasString(JToken? token, string expectedValue)
    {
        return token is not null && token.Type == JTokenType.String && string.Equals(token.Value<string>(), expectedValue, StringComparison.Ordinal);
    }

    /// <summary>
    /// O `apiGuid` divergente tem mensagem própria porque é o único descompasso de ownership com
    /// uma saída prática, e nomear o campo não a revelava.
    ///
    /// Ele acontece quando o API Object registrado foi apagado ou substituído fora da
    /// ferramenta: o Wizard cria outro, com GUID novo, e a metadata continua apontando para o
    /// antigo. Nesse estado o Wizard travava aqui, o Remover parava em `TargetAbsentBeforeDelete`
    /// e a recuperação de metadata órfã não se oferecia — ela exige exatamente um API Object
    /// presente. Três recusas corretas e nenhuma dizia o que fazer.
    ///
    /// A saída é apagar **o par**: o API Object e o File de metadata. Apagar só a metadata deixa
    /// o API Object órfão de posse e troca este bloqueio por `MetadataMissing` — medido na IDE em
    /// 2026-09-14, com a orientação anterior, que mandava apagar apenas o File. A mensagem diz o
    /// que se perde antes de a pessoa decidir: o que só existia na metadata.
    /// </summary>
    private static void RequireApiGuid(JToken? token, string expectedValue, string fileName)
    {
        if (token is not null && token.Type == JTokenType.String
            && string.Equals(token.Value<string>(), expectedValue, StringComparison.Ordinal))
        {
            return;
        }

        throw new InvalidOperationException(
            $"Gravação de metadata B060 bloqueada: o File '{fileName}'"
            + " registra um API Object que não existe mais na KB, ou outro que não é o desta aplicação."
            + " Para regerar a API a partir do que restou na KB, apague esse File e o API Object que leva o nome da API"
            + " — os dois, porque um sem o outro apenas troca este bloqueio pelo seguinte — e execute o Wizard de novo:"
            + " os SDTs e as Procedures existentes são reencontrados, e o API Object e a metadata são recriados."
            + " Paginação, ordenação e campos obrigatórios voltam aos padrões das preferências, porque só existiam"
            + " na metadata apagada. Nenhuma alteração foi feita.");
    }

    private static void RequireString(JToken? token, string expectedValue, string tokenPath, string fileName)
    {
        if (token is null || token.Type != JTokenType.String || !string.Equals(token.Value<string>(), expectedValue, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Gravacao de metadata B060 bloqueada: File proprio '{fileName}' possui '{tokenPath}' incompativel. Nenhuma alteracao foi feita.");
        }
    }

    private static void RequireSupportedSchemaVersion(JToken? token, string fileName)
    {
        var actual = token is not null && token.Type == JTokenType.String ? token.Value<string>() : null;
        if (!IsSupportedSchemaVersion(actual))
        {
            throw new InvalidOperationException($"Gravacao de metadata B060 bloqueada: File proprio '{fileName}' possui 'schemaVersion' incompativel. Nenhuma alteracao foi feita.");
        }
    }

    private static void RequireString(JObject metadata, string propertyName, string expectedValue, string fileName)
    {
        RequireString(metadata[propertyName], expectedValue, propertyName, fileName);
    }

    private static string CreateExternalFileName(ApiPlan apiPlan)
    {
        return apiPlan.MetadataFileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? apiPlan.MetadataFileName : apiPlan.MetadataFileName + ".json";
    }

    private static void SetExtractionFlags(WikiFileKBObject file)
    {
        file.SetPropertyValue("JavaExtract", false);
        file.SetPropertyValue("NetExtract", false);
        file.SetPropertyValue("NetCoreExtract", false);
        file.SetPropertyValue("IOSExtract", false);
        file.SetPropertyValue("AndroidExtract", false);
        file.SetPropertyValue("ExtractZip", false);
        TrySetOptionalProperty(file, "Extract", false);
    }

    private static void TrySetOptionalProperty(WikiFileKBObject file, string propertyId, object value)
    {
        try
        {
            file.SetPropertyValue(propertyId, value);
        }
        catch
        {
        }
    }

    internal static string ComputePlannedContractHash(ApiPlan apiPlan)
    {
        if (apiPlan is null)
        {
            throw new ArgumentNullException(nameof(apiPlan));
        }

        return ApiPlanMetadataIntegrity.ComputeJsonSha256(CreatePlannedContract(apiPlan, includePagination: false));
    }

    private static string ComputeServiceDescriptionsHash(ApiPlan apiPlan)
    {
        return ApiPlanMetadataIntegrity.ComputeJsonSha256(CreateServiceDescriptionsContract(apiPlan));
    }

    private static string ComputeActualServiceDescriptionsHash(ApiPlan apiPlan, string source)
    {
        return ApiPlanMetadataIntegrity.ComputeJsonSha256(ApiPlanMetadataIntegrity.CreateServiceDescriptionsContractFromSource(source, apiPlan.Services.Select(service => service.Name)));
    }

    private static string ComputeExpectedServiceSource(ApiPlan apiPlan, API apiObject, ApiPlanKbObjectNameIndex kbIndex)
    {
        if (ApiPlanListProcedureWriter.IsB070ApiObject(apiObject.Model, kbIndex, apiPlan, apiObject))
        {
            return ApiPlanListProcedureWriter.CreateB070ServiceGroupSource(
                apiPlan,
                includeBusinessComponentParameters: IsActualB070WithBusinessComponent(apiPlan, apiObject));
        }

        return ApiPlanBusinessComponentWriter.IsB055ApiObject(apiObject.Model, kbIndex, apiPlan, apiObject)
            ? ApiPlanBusinessComponentWriter.CreateB055ServiceGroupSource(apiPlan)
            : ApiPlanBusinessComponentWriter.CreateB054ServiceGroupSource(apiPlan);
    }

    private static IReadOnlyList<string> ComputeCompatibleExpectedServiceSources(ApiPlan apiPlan)
    {
        return new[]
        {
            ApiPlanBusinessComponentWriter.CreateB054ServiceGroupSource(apiPlan),
            ApiPlanBusinessComponentWriter.CreateB055ServiceGroupSource(apiPlan),
            ApiPlanBusinessComponentWriter.CreateB079InternalErrorOnlyServiceGroupSource(apiPlan),
            ApiPlanListProcedureWriter.CreateB070ServiceGroupSource(apiPlan, includeBusinessComponentParameters: false),
            ApiPlanListProcedureWriter.CreateB070ServiceGroupSource(apiPlan, includeBusinessComponentParameters: true),
            ApiPlanListProcedureWriter.CreateB070InternalErrorOnlyServiceGroupSource(apiPlan, includeBusinessComponentParameters: true),
        }
        .SelectMany(CreateCompatibleServiceSourceVariants)
        .Distinct(StringComparer.Ordinal)
        .ToArray();
    }

    private static IEnumerable<string> CreateCompatibleServiceSourceVariants(string source)
    {
        var legacyPath = NormalizeServiceSourceRestPath(source, useLegacyPathParameterSyntax: true);
        var withoutPut = RemoveServiceSourceLine(source, "[RestMethod(PUT)]");
        var withoutRestPath = RemoveServiceSourceRestPathAnnotations(source);
        var legacyPathWithoutPut = RemoveServiceSourceLine(legacyPath, "[RestMethod(PUT)]");
        var legacyPathWithoutRestPath = RemoveServiceSourceRestPathAnnotations(legacyPath);
        var withoutPutOrRestPath = RemoveServiceSourceRestPathAnnotations(withoutPut);
        var legacyPathWithoutPutOrRestPath = RemoveServiceSourceRestPathAnnotations(legacyPathWithoutPut);

        var withoutSecurityLevel = RemoveServiceSourceSecurityLevelAnnotations(source);

        return new[]
        {
            source,
            legacyPath,
            withoutPut,
            withoutRestPath,
            withoutSecurityLevel,
            legacyPathWithoutPut,
            legacyPathWithoutRestPath,
            withoutPutOrRestPath,
            legacyPathWithoutPutOrRestPath,
            RemoveServiceSourceSecurityLevelAnnotations(legacyPath),
            RemoveServiceSourceSecurityLevelAnnotations(withoutPut),
            RemoveServiceSourceSecurityLevelAnnotations(withoutRestPath),
        };
    }

    private static string[] ComputeCompatiblePlannedContractHashes(JObject metadata, ApiPlan apiPlan)
    {
        var hashes = new List<string>
        {
            ComputePlannedContractHash(apiPlan),
            ApiPlanMetadataIntegrity.ComputeJsonSha256(CreatePlannedContract(apiPlan, useLegacyPathParameterSyntax: true, includePagination: false)),
            // Metadata B067 generated before pagination became mutable included
            // the page limits in the essential-contract hash. Keep both legacy
            // variants accepted so existing APIs can be reencountered safely.
            ApiPlanMetadataIntegrity.ComputeJsonSha256(CreatePlannedContract(apiPlan)),
            ApiPlanMetadataIntegrity.ComputeJsonSha256(CreatePlannedContract(apiPlan, useLegacyPathParameterSyntax: true)),
        };

        var storedContract = metadata.SelectToken("integrity.plannedContract.contract") as JObject;
        if (storedContract is not null)
        {
            var storedContractWithoutPagination = (JObject)storedContract.DeepClone();
            storedContractWithoutPagination.Remove("pagination");
            var currentContractWithoutPagination = CreatePlannedContract(apiPlan, includePagination: false);
            var currentLegacyContractWithoutPagination = CreatePlannedContract(apiPlan, useLegacyPathParameterSyntax: true, includePagination: false);
            if (JToken.DeepEquals(storedContractWithoutPagination, currentContractWithoutPagination) ||
                JToken.DeepEquals(storedContractWithoutPagination, currentLegacyContractWithoutPagination))
            {
                // The stored legacy hash is accepted only when removing
                // pagination leaves the current essential contract unchanged.
                hashes.Add(ApiPlanMetadataIntegrity.ComputeJsonSha256(storedContract));
            }
        }

        return hashes
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }

    private static string NormalizePlannedContractRestPath(string restPath, bool useLegacyPathParameterSyntax)
    {
        if (!useLegacyPathParameterSyntax || string.IsNullOrEmpty(restPath))
        {
            return restPath;
        }

        return restPath.Replace("{&", "{");
    }

    private static string NormalizeServiceSourceRestPath(string source, bool useLegacyPathParameterSyntax)
    {
        if (!useLegacyPathParameterSyntax || string.IsNullOrEmpty(source))
        {
            return source;
        }

        return source.Replace("{&", "{");
    }

    private static string RemoveServiceSourceLine(string source, string exactTrimmedLine)
    {
        return string.Join(
            Environment.NewLine,
            NormalizeForComparison(source)
                .Split('\n')
                .Where(line => !string.Equals(line.Trim(), exactTrimmedLine, StringComparison.OrdinalIgnoreCase)));
    }

    private static string RemoveServiceSourceRestPathAnnotations(string source)
    {
        return string.Join(
            Environment.NewLine,
            NormalizeForComparison(source)
                .Split('\n')
                .Where(line => !line.TrimStart().StartsWith("[RestPath(", StringComparison.OrdinalIgnoreCase)));
    }

    private static string RemoveServiceSourceSecurityLevelAnnotations(string source)
    {
        return string.Join(
            Environment.NewLine,
            NormalizeForComparison(source)
                .Split('\n')
                .Where(line => !line.TrimStart().StartsWith("[SecurityLevel(", StringComparison.OrdinalIgnoreCase)));
    }

    private static bool IsActualB070WithBusinessComponent(ApiPlan apiPlan, API apiObject)
    {
        return string.Equals(
            NormalizeForComparison(apiObject.ServiceGroupSource.Source),
            NormalizeForComparison(ApiPlanListProcedureWriter.CreateB070ServiceGroupSource(apiPlan, includeBusinessComponentParameters: true)),
            StringComparison.Ordinal);
    }

    private static string ResolveServiceSourceMode(ApiPlan apiPlan, API apiObject, ApiPlanKbObjectNameIndex kbIndex)
    {
        if (ApiPlanListProcedureWriter.IsB070ApiObject(apiObject.Model, kbIndex, apiPlan, apiObject))
        {
            return "B070";
        }

        return ApiPlanBusinessComponentWriter.IsB055ApiObject(apiObject.Model, kbIndex, apiPlan, apiObject) ? "B055" : "B054";
    }

    private static string NormalizeForComparison(string? value) => (value ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n").Trim();

    internal static string ComputeSha256(byte[] bytes)
    {
        using (var algorithm = SHA256.Create())
        {
            return BitConverter.ToString(algorithm.ComputeHash(bytes)).Replace("-", string.Empty);
        }
    }

    private static JObject CreateTransactionFolderToken(
        ApiPlan apiPlan,
        JObject? previousMetadata,
        ApiPlanKbObjectNameIndex kbIndex)
    {
        var createdThisRun = apiPlan.TransactionFolderWasCreated;
        var folder = kbIndex.FindFolders(apiPlan.TransactionFolderName).FirstOrDefault();
        // GUID vivo (índice ou plano desta run) — não cair no previousMetadata antes
        // de decidir posse: senão homônimo herda ownedByThisApi do GUID antigo.
        var liveGuid = folder?.Guid ?? apiPlan.TransactionFolderGuid;
        var owned = ApiPlanTransactionFolderOwnership.ResolveOwnedByThisApi(
            createdThisRun,
            previousMetadata,
            liveGuid);
        apiPlan.TransactionFolderOwnedByThisApi = owned;

        var guid = liveGuid ?? ApiPlanTransactionFolderOwnership.TryReadFolderGuid(previousMetadata);
        if (guid.HasValue && guid.Value != Guid.Empty)
        {
            apiPlan.TransactionFolderGuid = guid;
        }

        var token = new JObject
        {
            ["name"] = apiPlan.TransactionFolderName,
            ["wasCreated"] = createdThisRun,
            ["ownedByThisApi"] = owned,
        };
        if (guid.HasValue && guid.Value != Guid.Empty)
        {
            token["guid"] = guid.Value.ToString("D");
        }

        return token;
    }
}

internal static class ApiPlanMetadataFileWriteStatus
{
    public const string Created = "Created";
    public const string Reencountered = "Reencountered";
}

internal sealed class ApiPlanMetadataFilePreflightResult
{
    public ApiPlanMetadataFilePreflightResult(WikiFileKBObject? existingFile, JObject? existingMetadata)
    {
        ExistingFile = existingFile;
        ExistingMetadata = existingMetadata;
    }

    public WikiFileKBObject? ExistingFile { get; }

    public JObject? ExistingMetadata { get; }
}

internal sealed class ApiPlanMetadataFileWriteResult
{
    public ApiPlanMetadataFileWriteResult(string fileName, Guid guid, string status, string schemaVersion, int bytes, string sha256, string integrityVersion, string plannedContractHash)
    {
        FileName = fileName ?? throw new ArgumentNullException(nameof(fileName));
        Guid = guid;
        Status = status ?? throw new ArgumentNullException(nameof(status));
        SchemaVersion = schemaVersion ?? throw new ArgumentNullException(nameof(schemaVersion));
        Bytes = bytes;
        Sha256 = sha256 ?? throw new ArgumentNullException(nameof(sha256));
        IntegrityVersion = integrityVersion ?? throw new ArgumentNullException(nameof(integrityVersion));
        PlannedContractHash = plannedContractHash ?? throw new ArgumentNullException(nameof(plannedContractHash));
    }

    public string FileName { get; }

    public Guid Guid { get; }

    public string Status { get; }

    public string SchemaVersion { get; }

    public int Bytes { get; }

    public string Sha256 { get; }

    public string IntegrityVersion { get; }

    public string PlannedContractHash { get; }
}
