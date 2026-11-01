using System;
using System.Collections.Generic;
using System.Linq;
using Artech.Architecture.Common.Objects;
using Artech.Architecture.Common.Services;
using Artech.Genexus.Common;
using Artech.Genexus.Common.Objects;
using Artech.Genexus.Common.Types;
using GenexusOpenApiBuilder.Extension.Domain;

namespace GenexusOpenApiBuilder.Extension.Diagnostics;

internal static class ApiPlanBusinessComponentWriter
{
    /// <summary>
    /// Propriedade publica 'Required' de variavel de parametro de servico. Aplicada apenas nas
    /// variaveis de request do API Object: e a unica marcacao que o gerador de YAML honra,
    /// emitindo 'requestBody: required: true'.
    /// </summary>
    internal const string ServiceRequiredPropertyId = "idVarServiceRequired";

    public static ApiPlanBusinessComponentWriteResult Apply(
        KBModel model,
        Transaction transaction,
        ApiPlan plan,
        bool allowIntentionalContractRefresh,
        IReadOnlyCollection<string>? preserveSdtNames,
        ApiPlanKbObjectNameIndex kbIndex,
        System.Action<ApiPlanSdtWriteItemResult>? onSdtWrite = null,
        ApiPlanBusyProgressSession? progress = null,
        ApiPlanTransientApiContext? apiContext = null,
        System.Action<string, string, long>? onSaveCompleted = null,
        System.Action<Guid>? onApiSaveCompleted = null,
        System.Action<Guid>? onApiPhysicalSave = null,
        System.Action? onApiSaveAttempted = null,
        ApiPlanPersistenceLog? persistenceLog = null)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        if (transaction is null) throw new ArgumentNullException(nameof(transaction));
        if (plan is null) throw new ArgumentNullException(nameof(plan));
        if (kbIndex is null) throw new ArgumentNullException(nameof(kbIndex));
        ApiPlanWritePreflight.ValidateTransactionIdentity(transaction, plan, "B055");
        if (!transaction.IsBusinessComponent)
            throw new InvalidOperationException($"B055 bloqueado: Transaction='{transaction.Name}' esta com Business Component desabilitado. Nenhuma alteracao foi feita.");
        if (!HasService(plan, "Get") || !HasService(plan, "Create") || !HasService(plan, "Update"))
            throw new InvalidOperationException("B071-B073/B079 bloqueado: o ApiPlan precisa conter Get, Create e Update. Nenhuma alteracao foi feita.");

        progress?.Report("Business Component", 0, 0, "Preparando");
        progress?.PumpAndThrowIfAbortRequested();
        EnsureSdts(model, plan, kbIndex);
        progress?.PumpAndThrowIfAbortRequested();
        ApiPlanTransactionFolder.Preflight(model, transaction, plan);
        var getContent = GetContent(plan);
        var getRules = GetRules(plan);
        var getVariables = CoalesceVariableSpecs(GetVariables(plan), "B071-B073/B079");
        var createContent = CreateContent(plan);
        var createRules = CreateRules();
        var createVariables = CoalesceVariableSpecs(CreateVariables(plan), "B071-B073/B079");
        var updateContent = UpdateContent(plan);
        var updateRules = UpdateRules(plan);
        var updateVariables = CoalesceVariableSpecs(UpdateVariables(plan), "B071-B073/B079");
        var deleteContent = HasService(plan, "Delete") ? DeleteContent(plan) : null;
        var deleteRules = HasService(plan, "Delete") ? DeleteRules(plan) : null;
        var deleteVariables = HasService(plan, "Delete") ? CoalesceVariableSpecs(DeleteVariables(plan), "B100") : null;
        var apiSource = CreateB055ServiceGroupSource(plan);
        var apiVariables = CoalesceVariableSpecs(ApiVariableSpecs(plan), "B071-B073/B079");

        var get = FindProcedure(model, plan, "Get", "B051");
        var create = FindProcedure(model, plan, "Create", "B052");
        var update = FindProcedure(model, plan, "Update", "B053");
        var delete = HasService(plan, "Delete") ? FindProcedure(model, plan, "Delete", "B100") : null;
        var api = apiContext?.Api ?? FindApi(model, kbIndex, plan, allowIntentionalContractRefresh);
        if (apiContext is not null && apiContext.PlannedApiGuid != api.Guid)
            throw new InvalidOperationException("B055 bloqueado: o contexto transitório do API Object não corresponde ao GUID planejado. Nenhuma alteracao foi feita.");
        EnsureProcedure(kbIndex, get, plan, "B051", "Get", Skeleton("B051", "Get"), getContent, getVariables, getRules, IsManagedGetSource, allowIntentionalContractRefresh: allowIntentionalContractRefresh);
        EnsureProcedure(kbIndex, create, plan, "B052", "Create", Skeleton("B052", "Create"), createContent, createVariables, createRules, IsManagedCreateSource, LegacyCreateContent(plan), LegacyCreateRules(), LegacyCreateVariables(plan), PreviousB079CreateVariables(plan), allowIntentionalContractRefresh);
        EnsureProcedure(kbIndex, update, plan, "B053", "Update", Skeleton("B053", "Update"), updateContent, updateVariables, updateRules, IsManagedUpdateSource, LegacyUpdateContent(plan), LegacyUpdateRules(plan), LegacyUpdateVariables(plan), PreviousB079UpdateVariables(plan), allowIntentionalContractRefresh);
        if (delete is not null && deleteContent is not null && deleteRules is not null && deleteVariables is not null)
        {
            EnsureProcedure(kbIndex, delete, plan, "B100", "Delete", Skeleton("B100", "Delete"), deleteContent, deleteVariables, deleteRules, IsManagedDeleteSource, allowIntentionalContractRefresh: allowIntentionalContractRefresh);
        }
        progress?.PumpAndThrowIfAbortRequested();
        if (!allowIntentionalContractRefresh)
        {
            EnsureApi(kbIndex, api, plan);
        }
        else if (!HasManagedApiEvents(api, plan))
        {
            throw new InvalidOperationException($"B071-B073/B079 bloqueado: API Object proprio '{api.Name}' possui Events divergentes da geracao REST runtime. Nenhuma alteracao foi feita.");
        }
        ValidateProcedureVariableSpecs(model, kbIndex, get, getVariables);
        ValidateProcedureVariableSpecs(model, kbIndex, create, createVariables);
        ValidateProcedureVariableSpecs(model, kbIndex, update, updateVariables);
        if (delete is not null && deleteVariables is not null)
        {
            ValidateProcedureVariableSpecs(model, kbIndex, delete, deleteVariables);
        }
        if (apiContext is null || apiContext.PersistApiObject)
        {
            ValidateApiVariableSpecs(model, kbIndex, api, apiVariables);
        }

        progress?.PumpAndThrowIfAbortRequested();
        ApiPlanSdtWriter.CreateOrReencounter(
            model,
            transaction,
            plan,
            preserveSdtNames,
            kbIndex,
            onSdtWrite,
            progress,
            ApiPlanSdtWriter.WriteMode.StrictReencounter,
            persistenceLog: persistenceLog);
        progress?.PumpAndThrowIfAbortRequested();
        var transactionFolder = apiContext?.TransactionFolder ?? ApiPlanTransactionFolder.GetOrReencounterStrict(model, transaction, plan);

        var saveSteps = new List<ApiPlanSaveStep>
        {
            CreateProcedureSaveStep(model, kbIndex, plan, get, getContent, getVariables, getRules),
            CreateProcedureSaveStep(model, kbIndex, plan, create, createContent, createVariables, createRules),
            CreateProcedureSaveStep(model, kbIndex, plan, update, updateContent, updateVariables, updateRules),
        };
        if (delete is not null && deleteContent is not null && deleteRules is not null && deleteVariables is not null)
        {
            saveSteps.Add(CreateProcedureSaveStep(model, kbIndex, plan, delete, deleteContent, deleteVariables, deleteRules));
        }
        if (apiContext is null || (apiContext.PersistApiObject && string.Equals(apiContext.FinalWriter, "Business Component", StringComparison.Ordinal)))
        {
            saveSteps.Add(CreateApiSaveStep(model, kbIndex, plan, api, transactionFolder, apiSource, apiVariables, onApiSaveCompleted, onApiPhysicalSave, onApiSaveAttempted));
        }

        ApiPlanSaveStepExecutor.Execute(saveSteps, progress, onSaveCompleted);

        return new ApiPlanBusinessComponentWriteResult(get.Guid, create.Guid, update.Guid, api.Guid, plan.PrimaryKey.Count, plan.CreateRequestFields.Count, plan.UpdateRequestFields.Count, plan.ResponseFields.Count, delete is null ? Guid.Empty : delete.Guid);
    }

    internal static bool IsManagedApiObject(KBModel model, ApiPlanKbObjectNameIndex kbIndex, ApiPlan plan, API api)
    {
        if (plan is null) throw new ArgumentNullException(nameof(plan));
        if (kbIndex is null) throw new ArgumentNullException(nameof(kbIndex));
        if (api is null) throw new ArgumentNullException(nameof(api));
        var source = NormalizeForComparison(api.ServiceGroupSource.Source);
        return ApiPlanListProcedureWriter.IsB070ApiObject(model, kbIndex, plan, api)
            || IsB054ServiceGroupSource(plan, source)
            || (HasNoNonStandardVariables(api) && IsSemanticallyB054ServiceGroupSource(plan, source))
            || (IsB055ServiceGroupSource(plan, source) && HasManagedB055ApiVariables(model, kbIndex, plan, api) && HasManagedApiEvents(api, plan));
    }

    internal static bool IsB055ApiObject(KBModel model, ApiPlanKbObjectNameIndex kbIndex, ApiPlan plan, API api) =>
        api is not null && IsB055ServiceGroupSource(plan, NormalizeForComparison(api.ServiceGroupSource.Source)) &&
        HasManagedB055ApiVariables(model, kbIndex, plan, api) &&
        HasManagedApiEvents(api, plan);

    internal static bool IsCurrentB055ApiObject(KBModel model, ApiPlanKbObjectNameIndex kbIndex, ApiPlan plan, API api) =>
        api is not null &&
        ((string.Equals(NormalizeForComparison(api.ServiceGroupSource.Source), NormalizeForComparison(CreateB055ServiceGroupSource(plan)), StringComparison.Ordinal) &&
          HasExpectedVariables(model, kbIndex, api, CoalesceVariableSpecs(ApiVariableSpecs(plan), "B071-B073/B079")) &&
          HasExpectedApiEvents(api, plan)) ||
         (IsSemanticallyB055ServiceGroupSource(plan, NormalizeForComparison(api.ServiceGroupSource.Source)) &&
          HasExpectedVariables(model, kbIndex, api, CoalesceVariableSpecs(LegacyApiVariableSpecs(plan), "B055 legacy")) &&
          string.IsNullOrWhiteSpace(api.Events.Source)));

    internal static string CreateB054ServiceGroupSource(ApiPlan plan) => CreateServiceGroupSource(plan, includeBusinessComponentParameters: false, includeDescriptions: true);

    internal static string CreateB055ServiceGroupSource(ApiPlan plan) => CreateServiceGroupSource(plan, includeBusinessComponentParameters: true, includeDescriptions: true, exposeErrorResponse: true);

    internal static string CreateB079InternalErrorOnlyServiceGroupSource(ApiPlan plan) => CreateServiceGroupSource(plan, includeBusinessComponentParameters: true, includeDescriptions: true);

    internal static bool IsB054ServiceGroupSource(ApiPlan plan, string normalizedSource) =>
        string.Equals(normalizedSource, NormalizeForComparison(CreateB054ServiceGroupSource(plan)), StringComparison.Ordinal) ||
        string.Equals(normalizedSource, NormalizeForComparison(CreateLegacyB054ServiceGroupSource(plan)), StringComparison.Ordinal);

    internal static bool IsB055ServiceGroupSource(ApiPlan plan, string normalizedSource) =>
        string.Equals(normalizedSource, NormalizeForComparison(CreateB055ServiceGroupSource(plan)), StringComparison.Ordinal) ||
        string.Equals(normalizedSource, NormalizeForComparison(CreateLegacyB055ServiceGroupSource(plan)), StringComparison.Ordinal) ||
        IsSemanticallyB055ServiceGroupSource(plan, normalizedSource);

    private static bool HasNoNonStandardVariables(API api) => !api.Variables.Variables.Any(variable => !variable.IsStandard);

    private static bool IsSemanticallyB054ServiceGroupSource(ApiPlan plan, string normalizedSource)
    {
        return ApiPlanServiceSourceContract.MatchesB054(
            normalizedSource,
            plan.ApiName,
            plan.TransactionName,
            plan.ModuleTarget,
            plan.Services.Select(service => service.Name));
    }

    private static bool IsSemanticallyB055ServiceGroupSource(ApiPlan plan, string normalizedSource)
    {
        return ApiPlanServiceSourceContract.MatchesB055(
            normalizedSource,
            plan.ApiName,
            plan.TransactionName,
            plan.ModuleTarget,
            plan.Services.Select(service => service.Name),
            plan.PrimaryKey.Select(field => field.Name)) ||
            ApiPlanServiceSourceContract.MatchesB079(
                normalizedSource,
                plan.ApiName,
                plan.TransactionName,
                plan.ModuleTarget,
                plan.Services.Select(service => service.Name),
                plan.PrimaryKey.Select(field => field.Name),
                Array.Empty<string>(),
                hasListContract: false) ||
            ApiPlanServiceSourceContract.MatchesB079InternalErrorOnly(
                normalizedSource,
                plan.ApiName,
                plan.TransactionName,
                plan.ModuleTarget,
                plan.Services.Select(service => service.Name),
                plan.PrimaryKey.Select(field => field.Name),
                Array.Empty<string>(),
                hasListContract: false) ||
            ApiPlanServiceSourceContract.MatchesPreviousB079SecurityLevelContract(
                normalizedSource,
                plan.ApiName,
                plan.TransactionName,
                plan.ModuleTarget,
                plan.Services.Select(service => service.Name),
                plan.PrimaryKey.Select(field => field.Name),
                Array.Empty<string>(),
                hasListContract: false) ||
            ApiPlanServiceSourceContract.MatchesPreviousB079RestMethodContract(
                normalizedSource,
                plan.ApiName,
                plan.TransactionName,
                plan.ModuleTarget,
                plan.Services.Select(service => service.Name),
                plan.PrimaryKey.Select(field => field.Name),
                Array.Empty<string>(),
                hasListContract: false);
    }

    private static bool ContainsB055ServiceCall(string compactSource, ApiPlan plan, string serviceName)
    {
        var servicePrefix = B055ServiceSignature(plan, serviceName) + "=>";
        if (!TryReadProcedureCall(compactSource, servicePrefix, out var calledObject, out var calledArguments))
        {
            return false;
        }

        var procedure = $"proc{plan.TransactionName}_API_{serviceName}";
        return IsExpectedProcedureName(plan, calledObject, procedure) &&
            string.Equals(calledArguments, B055ProcedureArguments(plan, serviceName), StringComparison.Ordinal);
    }
    private static bool ContainsB054ServiceCall(string compactSource, ApiPlan plan, string serviceName)
    {
        var servicePrefix = serviceName + "()=>";
        if (!TryReadProcedureCall(compactSource, servicePrefix, out var calledObject, out var calledArguments))
        {
            return false;
        }

        var procedure = $"proc{plan.TransactionName}_API_{serviceName}";
        return IsExpectedProcedureName(plan, calledObject, procedure) && string.IsNullOrEmpty(calledArguments);
    }

    private static bool TryReadProcedureCall(string compactSource, string servicePrefix, out string calledObject, out string calledArguments)
    {
        calledObject = string.Empty;
        calledArguments = string.Empty;

        var serviceIndex = compactSource.IndexOf(servicePrefix, StringComparison.Ordinal);
        if (serviceIndex < 0)
        {
            return false;
        }

        var callStart = serviceIndex + servicePrefix.Length;
        var argumentsStart = compactSource.IndexOf("(", callStart, StringComparison.Ordinal);
        if (argumentsStart < 0)
        {
            return false;
        }

        var argumentsEnd = compactSource.IndexOf(");", argumentsStart, StringComparison.Ordinal);
        if (argumentsEnd < 0)
        {
            return false;
        }

        calledObject = compactSource.Substring(callStart, argumentsStart - callStart);
        calledArguments = compactSource.Substring(argumentsStart + 1, argumentsEnd - argumentsStart - 1);
        return true;
    }

    private static bool IsExpectedProcedureName(ApiPlan plan, string calledObject, string procedure)
    {
        return string.Equals(calledObject, ExpectedProcedureReference(plan, procedure), StringComparison.Ordinal);
    }

    private static string ExpectedProcedureReference(ApiPlan plan, string procedure)
    {
        if (string.IsNullOrWhiteSpace(plan.ModuleTarget) || string.Equals(plan.ModuleTarget, "Root Module", StringComparison.Ordinal))
        {
            return procedure;
        }

        return plan.ModuleTarget + "." + procedure;
    }

    private static string B055ServiceSignature(ApiPlan plan, string serviceName)
    {
        if (string.Equals(serviceName, "Create", StringComparison.OrdinalIgnoreCase))
        {
            return "Create(in:&CreateRequest,out:&CreateResponse)";
        }

        if (string.Equals(serviceName, "Update", StringComparison.OrdinalIgnoreCase))
        {
            var parameters = string.Join(",", plan.PrimaryKey.Select(field => $"in:&{field.Name}").Concat(new[] { "in:&UpdateRequest", "out:&UpdateResponse" }));
            return "Update(" + parameters + ")";
        }

        return serviceName + "()";
    }

    private static string B055ProcedureArguments(ApiPlan plan, string serviceName)
    {
        if (string.Equals(serviceName, "Create", StringComparison.OrdinalIgnoreCase))
        {
            return "&CreateRequest,&CreateResponse";
        }

        if (string.Equals(serviceName, "Update", StringComparison.OrdinalIgnoreCase))
        {
            return string.Join(",", plan.PrimaryKey.Select(field => $"&{field.Name}").Concat(new[] { "&UpdateRequest", "&UpdateResponse" }));
        }

        return string.Empty;
    }
    private static int CountOccurrences(string value, string token)
    {
        var count = 0;
        var index = 0;
        while ((index = value.IndexOf(token, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += token.Length;
        }

        return count;
    }

    private static string RemoveWhitespace(string value) => new(value.Where(character => !char.IsWhiteSpace(character)).ToArray());
    private static string CreateLegacyB054ServiceGroupSource(ApiPlan plan) => CreateServiceGroupSource(plan, includeBusinessComponentParameters: false, includeDescriptions: false);

    private static string CreateLegacyB055ServiceGroupSource(ApiPlan plan) => CreateServiceGroupSource(plan, includeBusinessComponentParameters: true, includeDescriptions: false);

    private static string CreateServiceGroupSource(ApiPlan plan, bool includeBusinessComponentParameters, bool includeDescriptions, bool exposeErrorResponse = false)
    {
        var services = plan.Services.Select(service => ServiceSource(plan, service.Name, includeBusinessComponentParameters, includeDescriptions, exposeErrorResponse));
        return $"{plan.ApiName}{Environment.NewLine}{{{Environment.NewLine}{string.Join(Environment.NewLine + Environment.NewLine, services)}{Environment.NewLine}}}";
    }

    private static API FindApi(KBModel model, ApiPlanKbObjectNameIndex kbIndex, ApiPlan plan, bool allowIntentionalContractRefresh = false)
    {
        var matches = API.GetAll(model).Where(item => string.Equals(item.Name, plan.ApiName, StringComparison.OrdinalIgnoreCase)).ToArray();
        var owned = matches.Length == 1 &&
            (allowIntentionalContractRefresh
                ? ApiPlanApiObjectWriter.IsOwnedApiObjectForIntentionalWrite(model, kbIndex, plan, matches.Single())
                : ApiPlanApiObjectWriter.IsOwnedApiObject(model, kbIndex, plan, matches.Single()));
        if (!owned)
            throw new InvalidOperationException($"B055 bloqueado: API Object proprio '{plan.ApiName}' nao foi reencontrado com seguranca. Gere o API Object pelo Wizard antes. Nenhuma alteracao foi feita.");
        return matches.Single();
    }

    private static Procedure FindProcedure(KBModel model, ApiPlan plan, string service, string backlog)
    {
        var name = $"proc{plan.TransactionName}_API_{service}";
        var matches = ApiPlanScanProbe.Scan("Procedure", "bc-find-procedure", () => Procedure.GetAll(model).Where(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)).ToArray());
        if (matches.Length != 1 || !ApiPlanOwnedObjectDescription.IsOwnedProcedure(matches.Single().Description, name))
            throw new InvalidOperationException($"B055 bloqueado: Procedure propria '{name}' nao foi reencontrada com seguranca. Gere as Procedures pelo Wizard antes. Nenhuma alteracao foi feita.");
        return matches.Single();
    }

    private static void EnsureSdts(KBModel model, ApiPlan plan, ApiPlanKbObjectNameIndex kbIndex)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        if (kbIndex is null) throw new ArgumentNullException(nameof(kbIndex));

        var definitions = ApiPlanSdtGenerationPlanBuilder.Create(plan);
        foreach (var definition in definitions.SharedSdts.Concat(definitions.OwnSdts))
        {
            var matches = kbIndex.FindSdts(definition.Name);
            if (matches.Count != 1 || !ApiPlanOwnedObjectDescription.IsOwnedSdt(matches[0].Description, definition.Name))
                throw new InvalidOperationException($"B055 bloqueado: SDT proprio requerido '{definition.Name}' nao foi reencontrado com seguranca. Nenhuma alteracao foi feita.");
        }
    }

    private static void EnsureApi(ApiPlanKbObjectNameIndex kbIndex, API api, ApiPlan plan)
    {
        if (!IsManagedApiObject(api.Model, kbIndex, plan, api))
        {
            throw new InvalidOperationException($"B055 bloqueado: API Object proprio '{api.Name}' possui fonte ou variaveis divergentes da geracao B054/B055. Nenhuma alteracao foi feita.");
        }

        if (!HasManagedApiEvents(api, plan))
        {
            throw new InvalidOperationException($"B071-B073/B079 bloqueado: API Object proprio '{api.Name}' possui Events divergentes da geracao REST runtime. Nenhuma alteracao foi feita.");
        }
    }

    private static bool HasManagedB055ApiVariables(KBModel model, ApiPlanKbObjectNameIndex kbIndex, ApiPlan plan, API api) =>
        HasExpectedVariables(model, kbIndex, api, CoalesceVariableSpecs(ApiVariableSpecs(plan), "B071-B073/B079")) ||
        HasExpectedVariables(model, kbIndex, api, CoalesceVariableSpecs(LegacyApiVariableSpecs(plan), "B055 legacy"));

    private static void EnsureProcedure(
        ApiPlanKbObjectNameIndex kbIndex,
        Procedure procedure,
        ApiPlan plan,
        string backlog,
        string service,
        string skeleton,
        string content,
        IReadOnlyList<VariableSpec> variables,
        string rules,
        Func<string, ApiPlan, bool>? isManagedCurrentSource = null,
        string? legacyContent = null,
        string? legacyRules = null,
        IReadOnlyList<VariableSpec>? legacyVariables = null,
        IReadOnlyList<VariableSpec>? previousB079Variables = null,
        bool allowIntentionalContractRefresh = false)
    {
        // Sync reconstrói Source/Rules/variáveis de propósito a partir do novo ApiPlan.
        // Ownership já foi comprovada por FindProcedure (nome + Description).
        if (allowIntentionalContractRefresh)
        {
            return;
        }

        var currentSource = NormalizeForComparison(procedure.ProcedurePart.Source);
        var legacySkeleton = LegacySkeleton(backlog, service);
        var previousGeneratedSkeleton = PreviousGeneratedSkeleton(service);
        if (!string.IsNullOrWhiteSpace(currentSource) &&
            !string.Equals(currentSource, NormalizeForComparison(skeleton), StringComparison.Ordinal) &&
            !string.Equals(currentSource, NormalizeForComparison(legacySkeleton), StringComparison.Ordinal) &&
            !string.Equals(currentSource, NormalizeForComparison(previousGeneratedSkeleton), StringComparison.Ordinal) &&
            !string.Equals(currentSource, NormalizeForComparison(content), StringComparison.Ordinal) &&
            (isManagedCurrentSource is null || !isManagedCurrentSource(currentSource, plan)) &&
            (string.IsNullOrWhiteSpace(legacyContent) || !string.Equals(currentSource, NormalizeForComparison(legacyContent), StringComparison.Ordinal)))
        {
            throw new InvalidOperationException($"B055 bloqueado: Procedure propria '{procedure.Name}' possui Source divergente da geracao {backlog}/{service}. Nenhuma alteracao foi feita.");
        }

        var currentRules = NormalizeForComparison(procedure.Rules.Source);
        if (!string.IsNullOrWhiteSpace(currentRules) &&
            !string.Equals(currentRules, NormalizeForComparison(rules), StringComparison.Ordinal) &&
            (string.IsNullOrWhiteSpace(legacyRules) || !string.Equals(currentRules, NormalizeForComparison(legacyRules), StringComparison.Ordinal)))
        {
            throw new InvalidOperationException($"B055 bloqueado: Procedure propria '{procedure.Name}' possui Rules divergentes da geracao {backlog}/{service}. Nenhuma alteracao foi feita.");
        }

        var currentVariables = procedure.Variables.Variables
            .Where(variable => !variable.IsStandard)
            .Select(variable => variable.Name)
            .ToArray();
        if (currentVariables.Length == 0)
        {
            if (IsPreB055ProcedureSkeleton(currentSource, currentRules, skeleton)
                || IsPreB055ProcedureSkeleton(currentSource, currentRules, previousGeneratedSkeleton)
                || IsPreB055ProcedureSkeleton(currentSource, currentRules, legacySkeleton))
            {
                return;
            }

            throw new InvalidOperationException($"B055 bloqueado: Procedure propria '{procedure.Name}' nao possui as variaveis esperadas da geracao {backlog}/{service}. Nenhuma alteracao foi feita.");
        }

        if (!HasExpectedVariables(procedure.Model, kbIndex, procedure, variables) &&
            (legacyVariables is null || !HasExpectedVariables(procedure.Model, kbIndex, procedure, legacyVariables)) &&
            (previousB079Variables is null || !HasMigrablePreviousB079Variables(procedure.Model, kbIndex, procedure, previousB079Variables)) &&
            !HasExpectedCreateOrUpdateVariables(procedure.Model, kbIndex, procedure, plan, service))
        {
            throw new InvalidOperationException($"B055 bloqueado: Procedure propria '{procedure.Name}' possui variaveis divergentes da geracao {backlog}/{service}. Nenhuma alteracao foi feita.");
        }
    }

    internal static string NormalizeForComparison(string? value)
    {
        return (value ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n").Trim();
    }

    private static bool IsPreB055ProcedureSkeleton(string currentSource, string currentRules, string skeleton) =>
        string.Equals(currentSource, NormalizeForComparison(skeleton), StringComparison.Ordinal) && string.IsNullOrWhiteSpace(currentRules);

    private static bool IsManagedGetSource(string source, ApiPlan plan)
    {
        return HasEquivalentGeneratedSource(source, GetContent(plan));
    }

    private static bool IsManagedDeleteSource(string source, ApiPlan plan)
    {
        return HasEquivalentGeneratedSource(source, DeleteContent(plan, includeMessageForwarding: true)) ||
            HasEquivalentGeneratedSource(source, DeleteContent(plan, includeMessageForwarding: false));
    }

    private static bool IsManagedCreateSource(string source, ApiPlan plan)
    {
        return HasEquivalentGeneratedSource(source, CreateContent(plan, includeFieldLimitValidation: true, includeMessageForwarding: true)) ||
            HasEquivalentGeneratedSource(source, CreateContent(plan, includeFieldLimitValidation: true, includeMessageForwarding: false)) ||
            HasEquivalentGeneratedSource(source, CreateContent(plan, includeFieldLimitValidation: true, includeMessageForwarding: true, accumulatePayloadValidation: false)) ||
            HasEquivalentGeneratedSource(source, CreateContent(plan, includeFieldLimitValidation: true, includeMessageForwarding: false, accumulatePayloadValidation: false)) ||
            HasEquivalentGeneratedSource(source, CreateContent(plan, includeFieldLimitValidation: false, includeMessageForwarding: true)) ||
            HasEquivalentGeneratedSource(source, CreateContent(plan, includeFieldLimitValidation: false, includeMessageForwarding: false)) ||
            HasEquivalentGeneratedSource(source, PreviousB079CreateContentWithLocationUrlAndUrlEncodeTrim(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079CreateContentWithInlineLocationHeader(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079CreateContentWithMethodTrimUrlEncodeLocationHeader(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079CreateContentWithGenericToStringLocationHeader(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079CreateContentWithoutLocationHeader(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079CreateContentWithNativeJsonValidation(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079CreateContentWithSdtDirtyValidation(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079CreateContentWithOriginalMemberDirtyValidation(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079CreateContentWithUnwrappedRequiredMemberValidation(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079CreateContentWithWrappedRequiredMemberValidation(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079CreateContentWithNewtonsoftRequiredMemberValidation(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079CreateContentWithoutRequiredMemberValidation(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079CreateContentWithoutCommit(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079CreateContent(plan));
    }

    private static bool IsManagedUpdateSource(string source, ApiPlan plan)
    {
        return HasEquivalentGeneratedSource(source, UpdateContent(plan, includeFieldLimitValidation: true, includeMessageForwarding: true)) ||
            HasEquivalentGeneratedSource(source, UpdateContent(plan, includeFieldLimitValidation: true, includeMessageForwarding: false)) ||
            HasEquivalentGeneratedSource(source, UpdateContent(plan, includeFieldLimitValidation: true, includeMessageForwarding: true, accumulatePayloadValidation: false)) ||
            HasEquivalentGeneratedSource(source, UpdateContent(plan, includeFieldLimitValidation: true, includeMessageForwarding: false, accumulatePayloadValidation: false)) ||
            HasEquivalentGeneratedSource(source, UpdateContent(plan, includeFieldLimitValidation: false, includeMessageForwarding: true)) ||
            HasEquivalentGeneratedSource(source, UpdateContent(plan, includeFieldLimitValidation: false, includeMessageForwarding: false)) ||
            HasEquivalentGeneratedSource(source, PreviousB079UpdateContentWithNativeJsonValidation(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079UpdateContentWithSdtDirtyValidation(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079UpdateContentWithOriginalMemberDirtyValidation(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079UpdateContentWithUnwrappedRequiredMemberValidation(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079UpdateContentWithWrappedRequiredMemberValidation(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079UpdateContentWithNewtonsoftRequiredMemberValidation(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079UpdateContentWithoutRequiredMemberValidation(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079UpdateContentWithoutCommit(plan)) ||
            HasEquivalentGeneratedSource(source, PreviousB079UpdateContent(plan));
    }

    private static bool HasEquivalentGeneratedSource(string source, string expectedSource)
    {
        return string.Equals(RemoveWhitespace(source), RemoveWhitespace(expectedSource), StringComparison.Ordinal);
    }

    private static ApiPlanSaveStep CreateProcedureSaveStep(
        KBModel model,
        ApiPlanKbObjectNameIndex kbIndex,
        ApiPlan plan,
        Procedure procedure,
        string content,
        IReadOnlyList<VariableSpec> variables,
        string rules)
    {
        return new ApiPlanSaveStep(
            procedure.Name,
            "Procedure",
            "Business Component",
            new CompositeIdentity(
                procedure.Name,
                "Procedure",
                ApiPlanJournalRoles.RequireForProcedureName(procedure.Name, "B071-B073/B079"),
                procedure.Description,
                plan.TransactionGuid,
                // O campo é o GUID do API Object a que a Procedure pertence, não o dela
                // própria: é esse vínculo que a identidade histórica usa para autorizar
                // exclusão. Numa criação nova o API ainda não existe, e Guid.Empty é o
                // valor honesto.
                plan.PlannedApiGuid ?? Guid.Empty),
            PersistenceFaultPoint.ProcedureSave,
            () => PrepareProcedure(model, kbIndex, procedure, variables, rules, content),
            () =>
            {
                try
                {
                    procedure.Save();
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException(
                        $"B071-B073/B079 falhou ao salvar a Procedure '{procedure.Name}': {ex.Message}. {DescribeProcedureSaveState(procedure, variables)}",
                        ex);
                }
            },
            () => ConfirmProcedure(model, kbIndex, procedure, content, variables, rules));
    }

    private static void PrepareProcedure(
        KBModel model,
        ApiPlanKbObjectNameIndex kbIndex,
        Procedure procedure,
        IReadOnlyList<VariableSpec> variables,
        string rules,
        string content)
    {
        ReplaceVariables(model, kbIndex, procedure, variables);
        procedure.Rules.Source = rules;
        procedure.ProcedurePart.Source = content;
    }

    private static PersistenceConfirmation ConfirmProcedure(
        KBModel model,
        ApiPlanKbObjectNameIndex kbIndex,
        Procedure procedure,
        string content,
        IReadOnlyList<VariableSpec> variables,
        string rules)
    {
        try
        {
            var persisted = Procedure.Get(model, procedure.Guid);
            if (persisted is null)
            {
                return PersistenceConfirmation.Absent("Procedure não foi reencontrada pelo GUID.");
            }

            if (!HasEquivalentGeneratedSource(persisted.ProcedurePart.Source, content)
                || !string.Equals(NormalizeForComparison(persisted.Rules.Source), NormalizeForComparison(rules), StringComparison.Ordinal)
                || !HasExpectedVariables(model, kbIndex, persisted, variables))
            {
                return PersistenceConfirmation.Divergent(
                    persisted.Guid.ToString(),
                    $"Procedure '{procedure.Name}' não corresponde ao contrato Business Component planejado.");
            }

            return PersistenceConfirmation.Confirmed(persisted.Guid.ToString());
        }
        catch (Exception exception)
        {
            return PersistenceConfirmation.Unreadable(exception);
        }
    }

    private static string DescribeProcedureSaveState(Procedure procedure, IReadOnlyList<VariableSpec> variables)
    {
        var expectedVariables = string.Join(", ", variables.Select(variable => $"&{variable.Name}:{variable.DataType}"));
        var currentVariables = string.Join(", ", procedure.Variables.Variables
            .Where(variable => !variable.IsStandard)
            .Select(variable => $"&{variable.Name}:Type={variable.Type};ATTCUSTOMTYPE={variable.GetPropertyValueString("ATTCUSTOMTYPE")};KBObject={variable.KBObject?.Name ?? string.Empty};Domain={variable.DomainBasedOn?.Name ?? string.Empty};Attribute={variable.AttributeBasedOn?.Name ?? string.Empty}"));
        var relevantSource = ExtractRelevantProcedureLines(procedure.ProcedurePart.Source);
        return $"Rules='{procedure.Rules.Source}'. ExpectedVariables=[{expectedVariables}]. CurrentVariables=[{currentVariables}]. SourceLines=[{relevantSource}]";
    }

    private static string ExtractRelevantProcedureLines(string source)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return string.Empty;
        }

        return string.Join(" | ", source
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
            .Select(line => line.Trim())
            .Where(line =>
                line.IndexOf("ErrorResponse", StringComparison.Ordinal) >= 0 ||
                line.IndexOf("Messages", StringComparison.Ordinal) >= 0 ||
                line.IndexOf("RestStatusCode", StringComparison.Ordinal) >= 0 ||
                line.IndexOf("Location", StringComparison.Ordinal) >= 0 ||
                line.IndexOf("URLEncode", StringComparison.OrdinalIgnoreCase) >= 0 ||
                line.IndexOf("StrReplace", StringComparison.OrdinalIgnoreCase) >= 0 ||
                line.IndexOf("StrSearch", StringComparison.OrdinalIgnoreCase) >= 0 ||
                line.IndexOf("Year(", StringComparison.Ordinal) >= 0 ||
                line.IndexOf("LocationUrl", StringComparison.Ordinal) >= 0)
            .Take(40));
    }

    private static ApiPlanSaveStep CreateApiSaveStep(
        KBModel model,
        ApiPlanKbObjectNameIndex kbIndex,
        ApiPlan plan,
        API api,
        Folder transactionFolder,
        string source,
        IReadOnlyList<VariableSpec> variables,
        System.Action<Guid>? onApiSaveCompleted,
        System.Action<Guid>? onApiPhysicalSave,
        System.Action? onApiSaveAttempted)
    {
        return new ApiPlanSaveStep(
            api.Name,
            "API",
            "Business Component",
            new GuidIdentity(api.Guid),
            PersistenceFaultPoint.ApiSave,
            () => PrepareApi(api, transactionFolder, plan, model, kbIndex, source, variables),
            () =>
            {
                onApiSaveAttempted?.Invoke();
                api.Save();
                onApiPhysicalSave?.Invoke(api.Guid);
            },
            () => ConfirmApi(model, kbIndex, api, plan, variables, onApiSaveCompleted));
    }

    private static void PrepareApi(
        API api,
        Folder transactionFolder,
        ApiPlan plan,
        KBModel model,
        ApiPlanKbObjectNameIndex kbIndex,
        string source,
        IReadOnlyList<VariableSpec> variables)
    {
        api.Parent = transactionFolder;
        api.ServiceGroupSource.Source = source;
        api.Events.Source = CreateB079ApiEventsForPlan(plan);
        ReplaceVariables(model, kbIndex, api, variables);
    }

    private static PersistenceConfirmation ConfirmApi(
        KBModel model,
        ApiPlanKbObjectNameIndex kbIndex,
        API api,
        ApiPlan plan,
        IReadOnlyList<VariableSpec> variables,
        System.Action<Guid>? onApiSaveCompleted)
    {
        try
        {
            var existing = API.Get(model, api.Guid);
            if (existing is null)
            {
                return PersistenceConfirmation.Absent("API Object não foi reencontrado pelo GUID.");
            }

            var persisted = ApiPlanApiObjectWriter.RequirePersistedApiObject(model, api.Guid, api.Name, "B055");

            if (!IsB055ServiceGroupSource(plan, NormalizeForComparison(persisted.ServiceGroupSource.Source))
                || !HasExpectedVariables(model, kbIndex, persisted, variables)
                || !HasExpectedApiEvents(persisted, plan))
            {
                return PersistenceConfirmation.Divergent(
                    persisted.Guid.ToString(),
                    $"API Object '{api.Name}' não corresponde ao contrato API/Procedure planejado.");
            }

            onApiSaveCompleted?.Invoke(persisted.Guid);
            return PersistenceConfirmation.Confirmed(persisted.Guid.ToString());
        }
        catch (Exception exception)
        {
            return PersistenceConfirmation.Unreadable(exception);
        }
    }

    private static void ValidateProcedureVariableSpecs(KBModel model, ApiPlanKbObjectNameIndex kbIndex, Procedure procedure, IReadOnlyList<VariableSpec> variables)
    {
        foreach (var variable in variables)
        {
            var item = new Variable(variable.Name, procedure.Variables);
            if (!TrySetVariableType(model, kbIndex, item, variable.DataType))
            {
                throw new InvalidOperationException($"B055 bloqueado: tipo da variavel '&{variable.Name}' nao foi resolvido antes da escrita: '{variable.DataType}'. Nenhuma alteracao foi feita.");
            }
        }
    }

    private static void ValidateApiVariableSpecs(KBModel model, ApiPlanKbObjectNameIndex kbIndex, API api, IReadOnlyList<VariableSpec> variables)
    {
        foreach (var variable in variables)
        {
            var item = new Variable(variable.Name, api.Variables);
            if (!TrySetVariableType(model, kbIndex, item, variable.DataType))
            {
                throw new InvalidOperationException($"B055 bloqueado: tipo da variavel de API '&{variable.Name}' nao foi resolvido antes da escrita: '{variable.DataType}'. Nenhuma alteracao foi feita.");
            }
        }
    }

    internal static void ReplaceVariables(KBModel model, ApiPlanKbObjectNameIndex kbIndex, Procedure procedure, IReadOnlyList<VariableSpec> variables)
    {
        foreach (var existing in procedure.Variables.Variables.Where(variable => !variable.IsStandard).ToArray())
        {
            procedure.Variables.Variables.Remove(existing);
        }

        foreach (var variable in variables)
        {
            var item = new Variable(variable.Name, procedure.Variables);
            if (!TrySetVariableType(model, kbIndex, item, variable.DataType))
            {
                throw new InvalidOperationException($"B055 bloqueado: tipo da variavel '&{variable.Name}' nao foi resolvido: '{variable.DataType}'. Nenhuma alteracao foi feita.");
            }

            item.IsCollection = variable.IsCollection;
            procedure.Variables.Variables.Add(item);
        }
    }

    private static void ReplaceVariables(KBModel model, ApiPlanKbObjectNameIndex kbIndex, API api, IReadOnlyList<VariableSpec> variables)
    {
        foreach (var existing in api.Variables.Variables.Where(variable => !variable.IsStandard).ToArray())
        {
            api.Variables.Variables.Remove(existing);
        }

        foreach (var variable in variables)
        {
            var item = new Variable(variable.Name, api.Variables);
            if (!TrySetVariableType(model, kbIndex, item, variable.DataType))
            {
                throw new InvalidOperationException($"B055 bloqueado: tipo da variavel de API '&{variable.Name}' nao foi resolvido: '{variable.DataType}'. Nenhuma alteracao foi feita.");
            }

            item.IsCollection = variable.IsCollection;
            ConfigureServiceRequired(item, variable);
            api.Variables.Variables.Add(item);
        }
    }

    private static void ConfigureServiceRequired(Variable variable, VariableSpec spec)
    {
        if (!spec.IsServiceRequired || !variable.ContainsPropertyDefinition(ServiceRequiredPropertyId))
        {
            return;
        }

        variable.SetPropertyValue(ServiceRequiredPropertyId, true);
    }

    private static bool HasExpectedVariables(KBModel model, ApiPlanKbObjectNameIndex kbIndex, Procedure procedure, IReadOnlyList<VariableSpec> variables)
    {
        var currentVariables = procedure.Variables.Variables
            .Where(variable => !variable.IsStandard)
            .Select(variable => variable.Name)
            .ToArray();
        var expectedVariables = new HashSet<string>(variables.Select(variable => variable.Name), StringComparer.OrdinalIgnoreCase);
        return currentVariables.Length == expectedVariables.Count &&
            currentVariables.All(variable => expectedVariables.Contains(variable)) &&
            variables.All(variable => MatchesVariableSpec(model, kbIndex, procedure, variable));
    }

    private static bool HasMigrablePreviousB079Variables(KBModel model, ApiPlanKbObjectNameIndex kbIndex, Procedure procedure, IReadOnlyList<VariableSpec> variables)
    {
        var currentVariables = procedure.Variables.Variables
            .Where(variable => !variable.IsStandard)
            .Select(variable => variable.Name)
            .ToArray();
        var fullVariables = variables.ToArray();
        var variablesWithoutNestedErrorItems = variables
            .Where(variable =>
                !string.Equals(variable.Name, "ErrorItem", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(variable.Name, "Message", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        return MatchesVariableSet(model, kbIndex, procedure, currentVariables, fullVariables, skipTypeCheckForErrorItem: true) ||
            MatchesVariableSet(model, kbIndex, procedure, currentVariables, variablesWithoutNestedErrorItems, skipTypeCheckForErrorItem: false) ||
            MatchesVariableSetAllowingRequiredMemberMigrationVariables(model, kbIndex, procedure, currentVariables, variablesWithoutNestedErrorItems);
    }

    private static bool MatchesVariableSet(KBModel model, ApiPlanKbObjectNameIndex kbIndex, Procedure procedure, IReadOnlyList<string> currentVariables, IReadOnlyList<VariableSpec> variables, bool skipTypeCheckForErrorItem)
    {
        var expectedVariables = new HashSet<string>(variables.Select(variable => variable.Name), StringComparer.OrdinalIgnoreCase);
        return currentVariables.Count == expectedVariables.Count &&
            currentVariables.All(variable => expectedVariables.Contains(variable)) &&
            variables
                .Where(variable => !skipTypeCheckForErrorItem || !string.Equals(variable.Name, "ErrorItem", StringComparison.OrdinalIgnoreCase))
                .All(variable => MatchesVariableSpec(model, kbIndex, procedure, variable));
    }

    private static bool MatchesVariableSetAllowingRequiredMemberMigrationVariables(KBModel model, ApiPlanKbObjectNameIndex kbIndex, Procedure procedure, IReadOnlyList<string> currentVariables, IReadOnlyList<VariableSpec> baseVariables)
    {
        var optionalMigrationVariables = new[]
        {
            new VariableSpec("HttpRequest", "HttpRequest"),
            new VariableSpec("HttpResponse", "HttpResponse"),
            new VariableSpec("LocationUrl", "VarChar(1K)"),
            new VariableSpec("RequestBody", "LongVarChar"),
            new VariableSpec("RequestProperties", "Properties"),
            new VariableSpec("RequestPayloadJson", "LongVarChar"),
            new VariableSpec("RequestPayloadProperties", "Properties"),
            new VariableSpec("JsonProperty", "Property"),
            new VariableSpec("RequiredMemberFound", "Boolean"),
            new VariableSpec("RequestJsonHasRequiredMembers", "Boolean"),
            new VariableSpec("MissingRequiredFields", "VarChar(1K)"),
        };
        var allowedVariables = baseVariables.Concat(optionalMigrationVariables).ToArray();

        // Procedures geradas antes da validacao por valor default nao possuem a instancia vazia do SDT de
        // request, entao ela nao pode ser exigida para reconhecer o objeto como migravel.
        // LocationUrl e HttpResponse tambem entram como opcionais de migracao: variantes anteriores do
        // Create com Location inline nao declaravam LocationUrl, e variantes pre-Location nao tinham HttpResponse.
        var absentInPreviousVariants = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            EmptyRequestVariableName("CreateRequest"),
            EmptyRequestVariableName("UpdateRequest"),
            "LocationUrl",
        };
        var optionalNameOnly = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            EmptyRequestVariableName("CreateRequest"),
            EmptyRequestVariableName("UpdateRequest"),
        };
        var baseNames = new HashSet<string>(
            baseVariables
                .Where(variable => !absentInPreviousVariants.Contains(variable.Name))
                .Select(variable => variable.Name),
            StringComparer.OrdinalIgnoreCase);
        var allowedNames = new HashSet<string>(
            allowedVariables.Select(variable => variable.Name).Concat(optionalNameOnly),
            StringComparer.OrdinalIgnoreCase);
        return baseNames.All(name => currentVariables.Any(current => string.Equals(current, name, StringComparison.OrdinalIgnoreCase))) &&
            currentVariables.All(variable => allowedNames.Contains(variable)) &&
            allowedVariables
                .Where(variable => currentVariables.Any(current => string.Equals(current, variable.Name, StringComparison.OrdinalIgnoreCase)))
                .All(variable => MatchesVariableSpec(model, kbIndex, procedure, variable));
    }

    private static bool HasExpectedVariables(KBModel model, ApiPlanKbObjectNameIndex kbIndex, API api, IReadOnlyList<VariableSpec> variables)
    {
        var currentVariables = api.Variables.Variables
            .Where(variable => !variable.IsStandard)
            .Select(variable => variable.Name)
            .ToArray();
        var expectedVariables = new HashSet<string>(variables.Select(variable => variable.Name), StringComparer.OrdinalIgnoreCase);
        return currentVariables.Length == expectedVariables.Count &&
            currentVariables.All(variable => expectedVariables.Contains(variable)) &&
            variables.All(variable => MatchesVariableSpec(model, kbIndex, api, variable));
    }

    private static bool MatchesVariableSpec(KBModel model, ApiPlanKbObjectNameIndex kbIndex, Procedure procedure, VariableSpec variable)
    {
        var current = procedure.Variables.GetVariable(variable.Name, false);
        if (current is null)
        {
            return false;
        }

        var expected = new Variable(variable.Name, procedure.Variables);
        if (!TrySetVariableType(model, kbIndex, expected, variable.DataType))
        {
            return false;
        }

        expected.IsCollection = variable.IsCollection;
        return MatchesVariableSpec(current, expected);
    }

    private static bool MatchesVariableSpec(KBModel model, ApiPlanKbObjectNameIndex kbIndex, API api, VariableSpec variable)
    {
        var current = api.Variables.GetVariable(variable.Name, false);
        if (current is null)
        {
            return false;
        }

        var expected = new Variable(variable.Name, api.Variables);
        if (!TrySetVariableType(model, kbIndex, expected, variable.DataType))
        {
            return false;
        }

        expected.IsCollection = variable.IsCollection;
        return MatchesVariableSpec(current, expected);
    }

    private static bool MatchesVariableSpec(Variable current, Variable expected) =>
        current.Type == expected.Type &&
        current.IsCollection == expected.IsCollection &&
        SameKbObject(current.AttributeBasedOn, expected.AttributeBasedOn) &&
        SameKbObject(current.DomainBasedOn, expected.DomainBasedOn) &&
        Equals(current.DomainKey, expected.DomainKey) &&
        SameKbObject(current.KBObject, expected.KBObject) &&
        string.Equals(current.GetPropertyValueString("ATTCUSTOMTYPE"), expected.GetPropertyValueString("ATTCUSTOMTYPE"), StringComparison.Ordinal);

    private static bool TrySetVariableType(KBModel model, ApiPlanKbObjectNameIndex kbIndex, Variable variable, string dataType) =>
        TrySetAttributeBasedOn(kbIndex, variable, dataType) ||
        ApiPlanSdkReadRetry.Run("Tipo " + dataType, () => DataType.ParseInto(model, dataType, variable));

    private static bool SameKbObject(KBObject? current, KBObject? expected)
    {
        if (current is null || expected is null)
        {
            return current is null && expected is null;
        }

        return current.Guid == expected.Guid &&
            string.Equals(current.Name, expected.Name, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TrySetAttributeBasedOn(ApiPlanKbObjectNameIndex kbIndex, Variable variable, string dataType)
    {
        const string prefix = "Attribute:";
        if (!dataType.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        variable.AttributeBasedOn = EnsureAttributeExists(kbIndex, variable.Name, dataType);
        return true;
    }

    private static Artech.Genexus.Common.Objects.Attribute EnsureAttributeExists(
        ApiPlanKbObjectNameIndex kbIndex,
        string variableName,
        string dataType)
    {
        const string prefix = "Attribute:";
        var attributeName = dataType.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? dataType.Substring(prefix.Length).Trim()
            : dataType.Trim();
        if (!kbIndex.TryGetSingleAttribute(attributeName, out var attribute))
        {
            throw new InvalidOperationException($"B055 bloqueado: atributo base da variavel '&{variableName}' nao foi reencontrado com seguranca: '{attributeName}'. Nenhuma alteracao foi feita.");
        }

        return attribute;
    }

    /// <summary>
    /// Emissão atual de Source Create para a linha de base offline da Fase 0.
    /// </summary>
    internal static string CreateCurrentSource(ApiPlan plan) => CreateContent(plan);

    private static string CreateContent(ApiPlan plan) =>
        CreateContent(plan, includeFieldLimitValidation: true, includeMessageForwarding: plan.IncludeBusinessComponentErrorMessages);

    private static string CreateContent(ApiPlan plan, bool includeFieldLimitValidation, bool includeMessageForwarding, bool accumulatePayloadValidation = true)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "CreateRequest", plan.CreateRequestFields);
        var hasFieldLimitValidation = includeFieldLimitValidation && HasFieldLimitValidation(plan.CreateRequestFields);
        var guarded = requiredFields.Count > 0 || hasFieldLimitValidation;
        var bodyIndent = guarded ? "    " : string.Empty;
        var successIndent = guarded ? 8 : 4;
        var committedIndent = successIndent + 4;
        var slashGuard = PrimaryKeySlashGuardCondition(bc, plan);
        var lines = new List<string> { "&RestStatusCode = 201" };
        if (accumulatePayloadValidation && guarded)
        {
            lines.AddRange(BeginPayloadValidation(0));
        }

        if (accumulatePayloadValidation)
        {
            lines.AddRange(RequiredMemberPresenceValidation("CreateRequest", "&CreateRequest", requiredFields, 0));
            if (includeFieldLimitValidation)
            {
                lines.AddRange(FieldLimitValidation("&CreateRequest", plan.CreateRequestFields, 0));
            }
        }
        else
        {
            lines.AddRange(PreviousB111RequiredMemberPresenceValidation("CreateRequest", "&CreateRequest", requiredFields, 0));
            if (includeFieldLimitValidation)
            {
                lines.AddRange(PreviousB111FieldLimitValidation("&CreateRequest", plan.CreateRequestFields, 0));
            }
        }

        if (guarded)
        {
            lines.Add("If &RestStatusCode = 201");
        }

        lines.Add($"{bodyIndent}{bc} = new()");
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bodyIndent}{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        if (ApiPlanSdtHierarchicalNaming.HasSelectedSublevels(plan))
        {
            lines.AddRange(ApiPlanBusinessComponentHierarchicalSource.EmitCreateCollectionAssignments(
                plan,
                bc,
                "&CreateRequest",
                guarded ? 4 : 0));
        }

        lines.Add($"{bodyIndent}{bc}.Save()");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        if (!string.IsNullOrEmpty(slashGuard))
        {
            lines.Add($"{bodyIndent}    If {slashGuard}");
            lines.Add($"{bodyIndent}        Rollback");
            lines.Add($"{bodyIndent}        &RestStatusCode = 400");
            lines.Add($"{bodyIndent}        &ErrorResponse = new()");
            lines.Add($"{bodyIndent}        &ErrorResponse.Code = !\"invalid_request\"");
            lines.Add($"{bodyIndent}        &ErrorResponse.Message = !\"Primary key text value must not contain '/' because it cannot be addressed in the REST path Location.\"");
            lines.Add($"{bodyIndent}    Else");
            lines.Add($"{bodyIndent}        Commit");
            lines.Add($"{bodyIndent}        {bc}.Load({LoadArguments(plan, bc)})");
            lines.Add($"{bodyIndent}        &CreateResponse = new()");
            lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", committedIndent));
            if (ApiPlanSdtHierarchicalNaming.HasSelectedSublevels(plan))
            {
                lines.AddRange(ApiPlanBusinessComponentHierarchicalSource.EmitGetCollectionAssignments(
                    plan,
                    bc,
                    "&CreateResponse",
                    committedIndent));
            }

            lines.AddRange(CreateLocationUrlAssignments(plan, bc, committedIndent));
            lines.Add($"{bodyIndent}        &HttpResponse.AddHeader(!\"Location\", &LocationUrl)");
            lines.Add($"{bodyIndent}        &RestStatusCode = 201");
            lines.Add($"{bodyIndent}    EndIf");
        }
        else
        {
            lines.Add($"{bodyIndent}    Commit");
            lines.Add($"{bodyIndent}    {bc}.Load({LoadArguments(plan, bc)})");
            lines.Add($"{bodyIndent}    &CreateResponse = new()");
            lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", successIndent));
            if (ApiPlanSdtHierarchicalNaming.HasSelectedSublevels(plan))
            {
                lines.AddRange(ApiPlanBusinessComponentHierarchicalSource.EmitGetCollectionAssignments(
                    plan,
                    bc,
                    "&CreateResponse",
                    successIndent));
            }

            lines.AddRange(CreateLocationUrlAssignments(plan, bc, successIndent));
            lines.Add($"{bodyIndent}    &HttpResponse.AddHeader(!\"Location\", &LocationUrl)");
            lines.Add($"{bodyIndent}    &RestStatusCode = 201");
        }

        lines.Add($"{bodyIndent}Else");
        lines.AddRange(CurrentBusinessRuleFailureMessages(successIndent, includeMessageForwarding, bc));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
            if (accumulatePayloadValidation)
            {
                lines.AddRange(FinalizePayloadValidation(0));
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static IEnumerable<string> CreateLocationUrlAssignments(ApiPlan plan, string bc, int spaces)
    {
        var indent = new string(' ', spaces);
        var basePath = plan.RestPath.TrimEnd('/');
        yield return $"{indent}&LocationUrl = !\"{basePath}\"";
        foreach (var field in plan.PrimaryKey)
        {
            yield return $"{indent}&LocationUrl = &LocationUrl + !\"/\" + {PrimaryKeyLocationPartExpression(bc, field)}";
        }
    }

    private static string CreateLocationUrlExpression(ApiPlan plan, string bc)
    {
        // Congelada na forma URLEncode(Trim(...)) sem StrReplace: usada apenas por
        // PreviousB079CreateContentWithInlineLocationHeader para reconhecer Sources antigos.
        var basePath = plan.RestPath.TrimEnd('/');
        var keyParts = plan.PrimaryKey.Select(field => PreviousB079PrimaryKeyLocationPartExpressionWithUrlEncodeTrim(bc, field));
        return $"!\"{basePath}/\" + " + string.Join(" + !\"/\" + ", keyParts);
    }

    private static string PrimaryKeyLocationPartExpression(string bc, ApiPlanField field)
    {
        var member = $"{bc}.{field.Name}";
        var dataType = field.DataType?.Trim() ?? string.Empty;
        if (string.Equals(dataType, "Date", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(dataType, "DateTime", StringComparison.OrdinalIgnoreCase))
        {
            return $"PadL(Trim(Str(Year({member}))), 4, !\"0\") + !\"-\" + PadL(Trim(Str(Month({member}))), 2, !\"0\") + !\"-\" + PadL(Trim(Str(Day({member}))), 2, !\"0\")";
        }

        if (IsTextLocationKeyDataType(dataType))
        {
            // URLEncode nativo (GXUtil.UrlEncode) emite espaco como "+" (form-urlencoded).
            // Em segmento de path, "+" e literal; StrReplace troca apenas esses "+" por "%20".
            // "+" e "%" literais no valor original ja saem de URLEncode como "%2B" e "%25".
            return $"StrReplace(URLEncode(Trim({member})), !\"+\" , !\"%20\")";
        }

        return $"{member}.ToString().Trim()";
    }

    private static bool IsTextLocationKeyDataType(string dataType)
    {
        return string.Equals(dataType, "VarChar", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(dataType, "LongVarChar", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(dataType, "Character", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(dataType, "Char", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(dataType, "String", StringComparison.OrdinalIgnoreCase);
    }

    private static string PrimaryKeySlashGuardCondition(string bc, ApiPlan plan)
    {
        var parts = plan.PrimaryKey
            .Where(field => IsTextLocationKeyDataType(field.DataType?.Trim() ?? string.Empty))
            .Select(field => $"StrSearch(Trim({bc}.{field.Name}), !\"/\") > 0")
            .ToArray();
        return parts.Length == 0 ? string.Empty : string.Join(" or ", parts);
    }

    private static string PreviousB079PrimaryKeyLocationPartExpressionWithUrlEncodeTrim(string bc, ApiPlanField field)
    {
        var member = $"{bc}.{field.Name}";
        var dataType = field.DataType?.Trim() ?? string.Empty;
        if (string.Equals(dataType, "Date", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(dataType, "DateTime", StringComparison.OrdinalIgnoreCase))
        {
            return $"PadL(Trim(Str(Year({member}))), 4, !\"0\") + !\"-\" + PadL(Trim(Str(Month({member}))), 2, !\"0\") + !\"-\" + PadL(Trim(Str(Day({member}))), 2, !\"0\")";
        }

        if (IsTextLocationKeyDataType(dataType))
        {
            // Forma vigente ate a correcao de path-encoding: URLEncode(Trim(...)) sem StrReplace.
            return $"URLEncode(Trim({member}))";
        }

        return $"{member}.ToString().Trim()";
    }

    private static IEnumerable<string> PreviousB079CreateLocationUrlAssignmentsWithUrlEncodeTrim(ApiPlan plan, string bc, int spaces)
    {
        var indent = new string(' ', spaces);
        var basePath = plan.RestPath.TrimEnd('/');
        yield return $"{indent}&LocationUrl = !\"{basePath}\"";
        foreach (var field in plan.PrimaryKey)
        {
            yield return $"{indent}&LocationUrl = &LocationUrl + !\"/\" + {PreviousB079PrimaryKeyLocationPartExpressionWithUrlEncodeTrim(bc, field)}";
        }
    }

    private static string PreviousB079PrimaryKeyLocationPartExpressionWithMethodTrim(string bc, ApiPlanField field)
    {
        var member = $"{bc}.{field.Name}";
        var dataType = field.DataType?.Trim() ?? string.Empty;
        if (string.Equals(dataType, "Date", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(dataType, "DateTime", StringComparison.OrdinalIgnoreCase))
        {
            return $"PadL(Trim(Str(Year({member}))), 4, !\"0\") + !\"-\" + PadL(Trim(Str(Month({member}))), 2, !\"0\") + !\"-\" + PadL(Trim(Str(Day({member}))), 2, !\"0\")";
        }

        if (string.Equals(dataType, "VarChar", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(dataType, "LongVarChar", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(dataType, "Character", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(dataType, "Char", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(dataType, "String", StringComparison.OrdinalIgnoreCase))
        {
            return $"URLEncode({member}.Trim())";
        }

        return $"{member}.ToString().Trim()";
    }

    private static string PreviousB079CreateLocationUrlExpressionWithMethodTrim(ApiPlan plan, string bc)
    {
        var basePath = plan.RestPath.TrimEnd('/');
        var keyParts = plan.PrimaryKey.Select(field => PreviousB079PrimaryKeyLocationPartExpressionWithMethodTrim(bc, field));
        return $"!\"{basePath}/\" + " + string.Join(" + !\"/\" + ", keyParts);
    }

    /// <summary>
    /// Emissão atual de Source Get para a linha de base offline da Fase 0.
    /// </summary>
    internal static string CreateCurrentGetSource(ApiPlan plan) => GetContent(plan);

    private static string GetContent(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var lines = new List<string>
        {
            "&RestStatusCode = 200",
            $"{bc}.Load({LoadArguments(plan, "&")})",
            $"If {bc}.Success()",
            "    &GetResponse = new()",
        };
        lines.AddRange(ResponseAssignments(plan, bc, "&GetResponse", 4));
        if (ApiPlanSdtHierarchicalNaming.HasSelectedSublevels(plan))
        {
            lines.AddRange(ApiPlanBusinessComponentHierarchicalSource.EmitGetCollectionAssignments(
                plan,
                bc,
                "&GetResponse",
                4));
        }

        lines.Add("    &RestStatusCode = 200");
        lines.Add("Else");
        lines.AddRange(NotFoundMessages(plan, 4));
        lines.Add("EndIf");
        return string.Join(Environment.NewLine, lines);
    }

    internal static string CreateCurrentDeleteSource(ApiPlan plan) => DeleteContent(plan);

    private static string DeleteContent(ApiPlan plan) =>
        DeleteContent(plan, plan.IncludeBusinessComponentErrorMessages);

    private static string DeleteContent(ApiPlan plan, bool includeMessageForwarding)
    {
        var bc = "&" + plan.TransactionName;
        var lines = new List<string>
        {
            "&RestStatusCode = 200",
            $"{bc}.Load({LoadArguments(plan, "&")})",
            $"If {bc}.Success()",
            $"    {bc}.Delete()",
            $"    If {bc}.Success()",
            "        Commit",
            "        &RestStatusCode = 200",
            "    Else",
        };
        lines.AddRange(CurrentBusinessRuleFailureMessages(8, includeMessageForwarding, bc));
        lines.Add("        Rollback");
        lines.Add("    EndIf");
        lines.Add("Else");
        lines.AddRange(NotFoundMessages(plan, 4));
        lines.Add("EndIf");
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>
    /// Emissão atual de Source Update para a linha de base offline da Fase 0.
    /// </summary>
    internal static string CreateCurrentUpdateSource(ApiPlan plan) => UpdateContent(plan);

    private static string UpdateContent(ApiPlan plan) =>
        UpdateContent(plan, includeFieldLimitValidation: true, includeMessageForwarding: plan.IncludeBusinessComponentErrorMessages);

    private static string UpdateContent(ApiPlan plan, bool includeFieldLimitValidation, bool includeMessageForwarding, bool accumulatePayloadValidation = true)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "UpdateRequest", plan.UpdateRequestFields);
        var hasFieldLimitValidation = includeFieldLimitValidation && HasFieldLimitValidation(plan.UpdateRequestFields);
        var guarded = requiredFields.Count > 0 || hasFieldLimitValidation;
        var bodyIndent = guarded ? "    " : string.Empty;
        var assignmentIndent = guarded ? 8 : 4;
        var nestedIndent = guarded ? 12 : 8;
        var failureIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 200" };
        if (accumulatePayloadValidation && guarded)
        {
            lines.AddRange(BeginPayloadValidation(0));
        }

        if (accumulatePayloadValidation)
        {
            lines.AddRange(RequiredMemberPresenceValidation("UpdateRequest", "&UpdateRequest", requiredFields, 0));
            if (includeFieldLimitValidation)
            {
                lines.AddRange(FieldLimitValidation("&UpdateRequest", plan.UpdateRequestFields, 0));
            }
        }
        else
        {
            lines.AddRange(PreviousB111RequiredMemberPresenceValidation("UpdateRequest", "&UpdateRequest", requiredFields, 0));
            if (includeFieldLimitValidation)
            {
                lines.AddRange(PreviousB111FieldLimitValidation("&UpdateRequest", plan.UpdateRequestFields, 0));
            }
        }

        if (guarded)
        {
            lines.Add("If &RestStatusCode = 200");
        }

        lines.Add($"{bodyIndent}{bc}.Load({LoadArguments(plan, "&")})");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.AddRange(plan.UpdateRequestFields.Select(field => $"{new string(' ', assignmentIndent)}{bc}.{field.Name} = &UpdateRequest.{field.Name}"));
        if (ApiPlanSdtHierarchicalNaming.HasSelectedSublevels(plan))
        {
            lines.AddRange(ApiPlanBusinessComponentHierarchicalSource.EmitUpdateCollectionAssignments(
                plan,
                bc,
                "&UpdateRequest",
                assignmentIndent));
        }

        lines.Add($"{new string(' ', assignmentIndent)}{bc}.Save()");
        lines.Add($"{new string(' ', assignmentIndent)}If {bc}.Success()");
        lines.Add($"{new string(' ', nestedIndent)}Commit");
        lines.Add($"{new string(' ', nestedIndent)}{bc}.Load({LoadArguments(plan, "&")})");
        lines.Add($"{new string(' ', nestedIndent)}&UpdateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&UpdateResponse", nestedIndent));
        if (ApiPlanSdtHierarchicalNaming.HasSelectedSublevels(plan))
        {
            lines.AddRange(ApiPlanBusinessComponentHierarchicalSource.EmitGetCollectionAssignments(
                plan,
                bc,
                "&UpdateResponse",
                nestedIndent));
        }

        lines.Add($"{new string(' ', nestedIndent)}&RestStatusCode = 200");
        lines.Add($"{new string(' ', assignmentIndent)}Else");
        lines.AddRange(CurrentBusinessRuleFailureMessages(nestedIndent, includeMessageForwarding, bc));
        lines.Add($"{new string(' ', assignmentIndent)}EndIf");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(NotFoundMessages(plan, failureIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
            if (accumulatePayloadValidation)
            {
                lines.AddRange(FinalizePayloadValidation(0));
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static IEnumerable<string> ResponseAssignments(ApiPlan plan, string bc, string response, int spaces) =>
        plan.ResponseFields.Select(field => $"{new string(' ', spaces)}{response}.{field.Name} = {bc}.{field.Name}");

    private static bool HasFieldLimitValidation(IReadOnlyList<ApiPlanField> fields)
    {
        foreach (var field in fields)
        {
            if (TryGetFieldLimitCondition("&Request", field, out _))
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<string> BeginPayloadValidation(int spaces)
    {
        var indent = new string(' ', spaces);
        yield return $"{indent}&PayloadErrorCode = !\"\"";
        yield return $"{indent}&PayloadErrorMessage = !\"\"";
    }

    private static IEnumerable<string> AppendPayloadValidationError(string code, string messageExpression, int spaces)
    {
        var indent = new string(' ', spaces);
        yield return $"{indent}&RestStatusCode = 400";
        yield return $"{indent}If &PayloadErrorCode.IsEmpty()";
        yield return $"{indent}    &PayloadErrorCode = !\"{code}\"";
        yield return $"{indent}    &ErrorResponse = new()";
        yield return $"{indent}EndIf";
        yield return $"{indent}&PayloadErrorItem = new()";
        yield return $"{indent}&PayloadErrorItem.Code = !\"{code}\"";
        yield return $"{indent}&PayloadErrorItem.Message = {messageExpression}";
        yield return $"{indent}&ErrorResponse.Messages.Add(&PayloadErrorItem)";
        yield return $"{indent}If &PayloadErrorMessage.IsEmpty()";
        yield return $"{indent}    &PayloadErrorMessage = {messageExpression}";
        yield return $"{indent}Else";
        yield return $"{indent}    &PayloadErrorMessage = &PayloadErrorMessage + !\" | \" + {messageExpression}";
        yield return $"{indent}EndIf";
    }

    private static IEnumerable<string> FinalizePayloadValidation(int spaces)
    {
        var indent = new string(' ', spaces);
        yield return $"{indent}If not &PayloadErrorMessage.IsEmpty()";
        yield return $"{indent}    &ErrorResponse.Code = &PayloadErrorCode";
        yield return $"{indent}    &ErrorResponse.Message = &PayloadErrorMessage";
        yield return $"{indent}EndIf";
    }

    private static IEnumerable<string> FieldLimitValidation(string requestVariable, IReadOnlyList<ApiPlanField> fields, int spaces)
    {
        var indent = new string(' ', spaces);
        foreach (var field in fields)
        {
            if (!TryGetFieldLimitCondition(requestVariable, field, out var condition))
            {
                continue;
            }

            yield return $"{indent}If {condition}";
            foreach (var line in AppendPayloadValidationError(
                "attribute_limit_exceeded",
                $"Format(!\"Value of field %1 exceeds the limit defined by its attribute.\", !\"{field.Name}\")",
                spaces + 4))
            {
                yield return line;
            }

            yield return $"{indent}EndIf";
        }
    }

    private static IEnumerable<string> PreviousB111FieldLimitValidation(string requestVariable, IReadOnlyList<ApiPlanField> fields, int spaces)
    {
        var indent = new string(' ', spaces);
        foreach (var field in fields)
        {
            if (!TryGetFieldLimitCondition(requestVariable, field, out var condition))
            {
                continue;
            }

            yield return $"{indent}If {condition}";
            yield return $"{indent}    &RestStatusCode = 400";
            yield return $"{indent}    &ErrorResponse = new()";
            yield return $"{indent}    &ErrorResponse.Code = !\"attribute_limit_exceeded\"";
            yield return $"{indent}    &ErrorResponse.Message = Format(!\"Value of field %1 exceeds the limit defined by its attribute.\", !\"{field.Name}\")";
            yield return $"{indent}EndIf";
        }
    }

    private static bool TryGetFieldLimitCondition(string requestVariable, ApiPlanField field, out string condition)
    {
        var member = $"{requestVariable}.{field.Name}";
        if (IsNumericDataType(field.DataType) && field.Length > 0 && field.Decimals >= 0 && field.Decimals <= field.Length)
        {
            condition = $"{member} > {NumericMaximumLiteral(field.Length, field.Decimals)}";
            return true;
        }

        if (IsTextDataType(field.DataType) && field.Length > 0)
        {
            condition = $"Len({member}) > {field.Length}";
            return true;
        }

        condition = string.Empty;
        return false;
    }

    private static bool IsNumericDataType(string dataType) =>
        dataType.StartsWith("Numeric", StringComparison.OrdinalIgnoreCase);

    private static bool IsTextDataType(string dataType) =>
        string.Equals(dataType, "Character", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(dataType, "Char", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(dataType, "VarChar", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(dataType, "LongVarChar", StringComparison.OrdinalIgnoreCase);

    private static string NumericMaximumLiteral(int length, int decimals)
    {
        var integerDigits = length - decimals;
        var integerPart = integerDigits > 0 ? new string('9', integerDigits) : "0";
        return decimals == 0
            ? integerPart
            : integerPart + "." + new string('9', decimals);
    }

    private static IReadOnlyList<ApiPlanField> RequiredFieldsFor(ApiPlan plan, string requestName, IReadOnlyList<ApiPlanField> candidateFields)
    {
        var fieldNames = new HashSet<string>(candidateFields.Select(field => field.Name), StringComparer.OrdinalIgnoreCase);
        return plan.RequiredFields
            .Where(field => field.IsRequired &&
                string.Equals(field.RequestName, requestName, StringComparison.OrdinalIgnoreCase) &&
                fieldNames.Contains(field.FieldName))
            .Select(field => candidateFields.Single(candidate => string.Equals(candidate.Name, field.FieldName, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
    }

    private static IEnumerable<string> RequiredMemberPresenceValidation(string requestName, string requestVariable, IReadOnlyList<ApiPlanField> requiredFields, int spaces)
    {
        return DefaultValueRequiredMemberValidation(requestName, requestVariable, requiredFields, spaces);
    }

    private static IEnumerable<string> PreviousB079OriginalMemberDirtyPresenceValidation(string requestVariable, IReadOnlyList<ApiPlanField> requiredFields, int spaces)
    {
        if (requiredFields.Count == 0)
        {
            yield break;
        }

        var indent = new string(' ', spaces);
        var requiredNames = string.Join(", ", requiredFields.Select(field => $"\"{field.Name}\""));
        yield return $"{indent}&RequestJsonHasRequiredMembers = False";
        yield return $"{indent}&MissingRequiredFields = !\"\"";
        yield return $"{indent}csharp try {{ var __goabSdt = [!{requestVariable}!]; var __goabMissing = new System.Collections.Generic.List<string>(); foreach (var __goabName in new[] {{ {requiredNames} }}) {{ if (__goabSdt == null || !__goabSdt.IsDirty(__goabName)) __goabMissing.Add(__goabName); }} [!&MissingRequiredFields!] = string.Join(\", \", __goabMissing); [!&RequestJsonHasRequiredMembers!] = __goabMissing.Count == 0; }} catch {{ [!&MissingRequiredFields!] = \"{string.Join(", ", requiredFields.Select(field => field.Name))}\"; [!&RequestJsonHasRequiredMembers!] = false; }}";
        yield return $"{indent}If not &RequestJsonHasRequiredMembers";
        yield return $"{indent}    &RestStatusCode = 400";
        yield return $"{indent}    &ErrorResponse = new()";
        yield return $"{indent}    &ErrorResponse.Code = !\"invalid_request\"";
        yield return $"{indent}    &ErrorResponse.Message = Format(!\"Required JSON member(s) missing: %1.\", &MissingRequiredFields.Trim())";
        yield return $"{indent}EndIf";
    }

    private static IEnumerable<string> NativeJsonRequiredMemberPresenceValidation(string requestName, IReadOnlyList<ApiPlanField> requiredFields, int spaces)
    {
        if (requiredFields.Count == 0)
        {
            yield break;
        }

        var indent = new string(' ', spaces);
        yield return $"{indent}&RequestBody = &HttpRequest.ToString()";
        yield return $"{indent}&RequestJsonHasRequiredMembers = False";
        yield return $"{indent}&MissingRequiredFields = !\"\"";
        yield return $"{indent}&RequestPayloadJson = !\"\"";
        yield return $"{indent}&RequestProperties.FromJson(&RequestBody)";
        yield return $"{indent}&RequestPayloadJson = &RequestProperties.Get(!\"{requestName}\")";
        yield return $"{indent}If &RequestPayloadJson.IsEmpty()";
        yield return $"{indent}    &RequestPayloadJson = &RequestBody";
        yield return $"{indent}EndIf";
        yield return $"{indent}&RequestPayloadProperties.FromJson(&RequestPayloadJson)";

        foreach (var field in requiredFields)
        {
            yield return $"{indent}&RequiredMemberFound = False";
            yield return $"{indent}For &JsonProperty in &RequestPayloadProperties";
            yield return $"{indent}    If &JsonProperty.Key.Trim().ToLower() = !\"{field.Name.ToLowerInvariant()}\"";
            yield return $"{indent}        &RequiredMemberFound = True";
            yield return $"{indent}    EndIf";
            yield return $"{indent}EndFor";
            yield return $"{indent}If not &RequiredMemberFound";
            yield return $"{indent}    &MissingRequiredFields = iif(&MissingRequiredFields.IsEmpty(), !\"{field.Name}\", &MissingRequiredFields + !\", {field.Name}\")";
            yield return $"{indent}EndIf";
        }

        yield return $"{indent}&RequestJsonHasRequiredMembers = &MissingRequiredFields.IsEmpty()";
        yield return $"{indent}If not &RequestJsonHasRequiredMembers";
        yield return $"{indent}    &RestStatusCode = 400";
        yield return $"{indent}    &ErrorResponse = new()";
        yield return $"{indent}    &ErrorResponse.Code = !\"invalid_request\"";
        yield return $"{indent}    &ErrorResponse.Message = Format(!\"Required JSON member(s) missing: %1.\", &MissingRequiredFields.Trim())";
        yield return $"{indent}EndIf";
    }

    /// <summary>
    /// Valida membros JSON obrigatorios comparando cada membro recebido com o valor default do mesmo membro
    /// em uma instancia vazia do proprio SDT de request.
    /// </summary>
    /// <remarks>
    /// O GeneXus nao expoe, sem comando csharp, a informacao de presenca de membro no JSON recebido:
    /// o corpo bruto ja foi consumido pelo pipeline REST antes de qualquer codigo GeneXus executar,
    /// tanto na Procedure quanto no evento Before do API Object, nos geradores .NET e .NET Framework.
    /// Por isso a validacao passa a ser por preenchimento, e nao por presenca. A comparacao contra
    /// instancia vazia dispensa ramificar por tipo de dado e vale para qualquer tipo de membro.
    /// Limitacao assumida: membro obrigatorio cujo valor legitimo seja igual ao default do tipo
    /// (por exemplo, numerico zero) e recusado com 400.
    /// </remarks>
    private static IEnumerable<string> DefaultValueRequiredMemberValidation(string requestName, string requestVariable, IReadOnlyList<ApiPlanField> requiredFields, int spaces)
    {
        if (requiredFields.Count == 0)
        {
            yield break;
        }

        var indent = new string(' ', spaces);
        var emptyVariable = "&" + EmptyRequestVariableName(requestName);
        yield return $"{indent}&RequestJsonHasRequiredMembers = True";
        yield return $"{indent}&MissingRequiredFields = !\"\"";
        yield return $"{indent}{emptyVariable} = new()";

        foreach (var field in requiredFields)
        {
            yield return $"{indent}If {requestVariable}.{field.Name} = {emptyVariable}.{field.Name}";
            yield return $"{indent}    &RequestJsonHasRequiredMembers = False";
            yield return $"{indent}    If &MissingRequiredFields.IsEmpty()";
            yield return $"{indent}        &MissingRequiredFields = !\"{field.Name}\"";
            yield return $"{indent}    Else";
            yield return $"{indent}        &MissingRequiredFields = &MissingRequiredFields + !\", {field.Name}\"";
            yield return $"{indent}    EndIf";
            yield return $"{indent}EndIf";
        }

        yield return $"{indent}If not &RequestJsonHasRequiredMembers";
        foreach (var line in AppendPayloadValidationError(
            "invalid_request",
            "Format(!\"Required JSON member(s) missing or empty: %1.\", &MissingRequiredFields.Trim())",
            spaces + 4))
        {
            yield return line;
        }

        yield return $"{indent}EndIf";
    }

    private static IEnumerable<string> PreviousB111RequiredMemberPresenceValidation(string requestName, string requestVariable, IReadOnlyList<ApiPlanField> requiredFields, int spaces)
    {
        return PreviousB079DefaultValueRequiredMemberValidation(requestName, requestVariable, requiredFields, spaces);
    }

    private static IEnumerable<string> PreviousB079DefaultValueRequiredMemberValidation(string requestName, string requestVariable, IReadOnlyList<ApiPlanField> requiredFields, int spaces)
    {
        if (requiredFields.Count == 0)
        {
            yield break;
        }

        var indent = new string(' ', spaces);
        var emptyVariable = "&" + EmptyRequestVariableName(requestName);
        yield return $"{indent}&RequestJsonHasRequiredMembers = True";
        yield return $"{indent}&MissingRequiredFields = !\"\"";
        yield return $"{indent}{emptyVariable} = new()";

        foreach (var field in requiredFields)
        {
            yield return $"{indent}If {requestVariable}.{field.Name} = {emptyVariable}.{field.Name}";
            yield return $"{indent}    &RequestJsonHasRequiredMembers = False";
            yield return $"{indent}    If &MissingRequiredFields.IsEmpty()";
            yield return $"{indent}        &MissingRequiredFields = !\"{field.Name}\"";
            yield return $"{indent}    Else";
            yield return $"{indent}        &MissingRequiredFields = &MissingRequiredFields + !\", {field.Name}\"";
            yield return $"{indent}    EndIf";
            yield return $"{indent}EndIf";
        }

        yield return $"{indent}If not &RequestJsonHasRequiredMembers";
        yield return $"{indent}    &RestStatusCode = 400";
        yield return $"{indent}    &ErrorResponse = new()";
        yield return $"{indent}    &ErrorResponse.Code = !\"invalid_request\"";
        yield return $"{indent}    &ErrorResponse.Message = Format(!\"Required JSON member(s) missing or empty: %1.\", &MissingRequiredFields.Trim())";
        yield return $"{indent}EndIf";
    }

    private static string EmptyRequestVariableName(string requestName) => "Empty" + requestName;

    private static string RequestSdtName(ApiPlan plan, string requestName) =>
        string.Equals(requestName, "CreateRequest", StringComparison.OrdinalIgnoreCase)
            ? plan.CreateRequestSdtName
            : plan.UpdateRequestSdtName;

    private static IEnumerable<string> PreviousB079SdtDirtyMemberPresenceValidation(string requestVariable, IReadOnlyList<ApiPlanField> requiredFields, int spaces, bool useDirtyMemberNames)
    {
        if (requiredFields.Count == 0)
        {
            yield break;
        }

        var indent = new string(' ', spaces);
        var dirtyNames = string.Join(", ", requiredFields.Select(field => $"\"{(useDirtyMemberNames ? SdtDirtyMemberName(field.Name) : field.Name)}\""));
        var displayNames = string.Join(", ", requiredFields.Select(field => $"\"{field.Name}\""));
        yield return $"{indent}&RequestJsonHasRequiredMembers = False";
        yield return $"{indent}&MissingRequiredFields = !\"\"";
        yield return $"{indent}csharp try {{ var __goabSdt = [!{requestVariable}!]; var __goabMissing = new System.Collections.Generic.List<string>(); var __goabDirtyNames = new[] {{ {dirtyNames} }}; var __goabDisplayNames = new[] {{ {displayNames} }}; for (var __goabIndex = 0; __goabIndex < __goabDirtyNames.Length; __goabIndex++) {{ if (__goabSdt == null || !__goabSdt.IsDirty(__goabDirtyNames[__goabIndex])) __goabMissing.Add(__goabDisplayNames[__goabIndex]); }} [!&MissingRequiredFields!] = string.Join(\", \", __goabMissing); [!&RequestJsonHasRequiredMembers!] = __goabMissing.Count == 0; }} catch {{ [!&MissingRequiredFields!] = \"{string.Join(", ", requiredFields.Select(field => field.Name))}\"; [!&RequestJsonHasRequiredMembers!] = false; }}";
        yield return $"{indent}If not &RequestJsonHasRequiredMembers";
        yield return $"{indent}    &RestStatusCode = 400";
        yield return $"{indent}    &ErrorResponse = new()";
        yield return $"{indent}    &ErrorResponse.Code = !\"invalid_request\"";
        yield return $"{indent}    &ErrorResponse.Message = Format(!\"Required JSON member(s) missing: %1.\", &MissingRequiredFields.Trim())";
        yield return $"{indent}EndIf";
    }

    private static string SdtDirtyMemberName(string name)
    {
        return string.IsNullOrEmpty(name)
            ? name
            : char.ToUpperInvariant(name[0]) + name.Substring(1).ToLowerInvariant();
    }

    private static IEnumerable<string> PreviousB079NewtonsoftRequiredMemberPresenceValidation(string requestName, IReadOnlyList<ApiPlanField> requiredFields, int spaces)
    {
        if (requiredFields.Count == 0)
        {
            yield break;
        }

        var indent = new string(' ', spaces);
        var requiredNames = string.Join(", ", requiredFields.Select(field => $"\"{field.Name}\""));
        yield return $"{indent}&RequestBody = &HttpRequest.ToString()";
        yield return $"{indent}&RequestJsonHasRequiredMembers = False";
        yield return $"{indent}&MissingRequiredFields = !\"\"";
        yield return $"{indent}csharp try {{ var __goabJson = Newtonsoft.Json.Linq.JObject.Parse([!&RequestBody!]); var __goabPayload = __goabJson[\"{requestName}\"] as Newtonsoft.Json.Linq.JObject; var __goabMissing = new System.Collections.Generic.List<string>(); foreach (var __goabName in new[] {{ {requiredNames} }}) {{ if (__goabPayload == null || __goabPayload.Property(__goabName, System.StringComparison.OrdinalIgnoreCase) == null) __goabMissing.Add(__goabName); }} [!&MissingRequiredFields!] = string.Join(\", \", __goabMissing); [!&RequestJsonHasRequiredMembers!] = __goabMissing.Count == 0; }} catch {{ [!&MissingRequiredFields!] = \"{string.Join(", ", requiredFields.Select(field => field.Name))}\"; [!&RequestJsonHasRequiredMembers!] = false; }}";
        yield return $"{indent}If not &RequestJsonHasRequiredMembers";
        yield return $"{indent}    &RestStatusCode = 400";
        yield return $"{indent}    &ErrorResponse = new()";
        yield return $"{indent}    &ErrorResponse.Code = !\"invalid_request\"";
        yield return $"{indent}    &ErrorResponse.Message = Format(!\"Required JSON member(s) missing: %1.\", &MissingRequiredFields.Trim())";
        yield return $"{indent}EndIf";
    }

    private static IEnumerable<string> PreviousB079WrappedRequiredMemberPresenceValidation(string requestName, IReadOnlyList<ApiPlanField> requiredFields, int spaces)
    {
        if (requiredFields.Count == 0)
        {
            yield break;
        }

        var indent = new string(' ', spaces);
        var requiredNames = string.Join(", ", requiredFields.Select(field => $"\"{field.Name}\""));
        yield return $"{indent}&RequestBody = &HttpRequest.ToString()";
        yield return $"{indent}&RequestJsonHasRequiredMembers = False";
        yield return $"{indent}&MissingRequiredFields = !\"\"";
        yield return $"{indent}csharp try {{ var __goabBody = [!&RequestBody!] ?? string.Empty; var __goabMissing = new System.Collections.Generic.List<string>(); var __goabHasPayload = System.Text.RegularExpressions.Regex.IsMatch(__goabBody, \"\\\\\\\"{requestName}\\\\\\\"\\\\s*:\", System.Text.RegularExpressions.RegexOptions.IgnoreCase); foreach (var __goabName in new[] {{ {requiredNames} }}) {{ if (!__goabHasPayload || !System.Text.RegularExpressions.Regex.IsMatch(__goabBody, \"\\\\\\\"\" + System.Text.RegularExpressions.Regex.Escape(__goabName) + \"\\\\\\\"\\\\s*:\", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) __goabMissing.Add(__goabName); }} [!&MissingRequiredFields!] = string.Join(\", \", __goabMissing); [!&RequestJsonHasRequiredMembers!] = __goabMissing.Count == 0; }} catch {{ [!&MissingRequiredFields!] = \"{string.Join(", ", requiredFields.Select(field => field.Name))}\"; [!&RequestJsonHasRequiredMembers!] = false; }}";
        yield return $"{indent}If not &RequestJsonHasRequiredMembers";
        yield return $"{indent}    &RestStatusCode = 400";
        yield return $"{indent}    &ErrorResponse = new()";
        yield return $"{indent}    &ErrorResponse.Code = !\"invalid_request\"";
        yield return $"{indent}    &ErrorResponse.Message = Format(!\"Required JSON member(s) missing: %1.\", &MissingRequiredFields.Trim())";
        yield return $"{indent}EndIf";
    }

    private static IEnumerable<string> PreviousB079UnwrappedRequiredMemberPresenceValidation(IReadOnlyList<ApiPlanField> requiredFields, int spaces)
    {
        if (requiredFields.Count == 0)
        {
            yield break;
        }

        var indent = new string(' ', spaces);
        var requiredNames = string.Join(", ", requiredFields.Select(field => $"\"{field.Name}\""));
        yield return $"{indent}&RequestBody = &HttpRequest.ToString()";
        yield return $"{indent}&RequestJsonHasRequiredMembers = False";
        yield return $"{indent}&MissingRequiredFields = !\"\"";
        yield return $"{indent}csharp try {{ var __goabBody = [!&RequestBody!] ?? string.Empty; var __goabMissing = new System.Collections.Generic.List<string>(); foreach (var __goabName in new[] {{ {requiredNames} }}) {{ if (!System.Text.RegularExpressions.Regex.IsMatch(__goabBody, \"\\\\\\\"\" + System.Text.RegularExpressions.Regex.Escape(__goabName) + \"\\\\\\\"\\\\s*:\", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) __goabMissing.Add(__goabName); }} [!&MissingRequiredFields!] = string.Join(\", \", __goabMissing); [!&RequestJsonHasRequiredMembers!] = __goabMissing.Count == 0; }} catch {{ [!&MissingRequiredFields!] = \"{string.Join(", ", requiredFields.Select(field => field.Name))}\"; [!&RequestJsonHasRequiredMembers!] = false; }}";
        yield return $"{indent}If not &RequestJsonHasRequiredMembers";
        yield return $"{indent}    &RestStatusCode = 400";
        yield return $"{indent}    &ErrorResponse = new()";
        yield return $"{indent}    &ErrorResponse.Code = !\"invalid_request\"";
        yield return $"{indent}    &ErrorResponse.Message = Format(!\"Required JSON member(s) missing: %1.\", &MissingRequiredFields.Trim())";
        yield return $"{indent}EndIf";
    }

    private static string LegacyCreateContent(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var lines = new List<string> { $"{bc} = new()" };
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bc}.Save()");
        lines.Add($"If {bc}.Success()");
        lines.Add($"    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add("    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", 4));
        lines.Add("Else");
        lines.AddRange(LegacyFailureMessages(bc, 4));
        lines.Add("EndIf");
        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079CreateContentWithLocationUrlAndUrlEncodeTrim(ApiPlan plan)
    {
        // Forma vigente imediatamente antes do StrReplace(+→%20) e da recusa de '/':
        // LocationUrl segmento a segmento com URLEncode(Trim(...)), sem guarda de barra.
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "CreateRequest", plan.CreateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var successIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 201" };
        lines.AddRange(RequiredMemberPresenceValidation("CreateRequest", "&CreateRequest", requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 201");
        }

        lines.Add($"{bodyIndent}{bc} = new()");
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bodyIndent}{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bodyIndent}{bc}.Save()");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.Add($"{bodyIndent}    Commit");
        lines.Add($"{bodyIndent}    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add($"{bodyIndent}    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", successIndent));
        lines.AddRange(PreviousB079CreateLocationUrlAssignmentsWithUrlEncodeTrim(plan, bc, successIndent));
        lines.Add($"{bodyIndent}    &HttpResponse.AddHeader(!\"Location\", &LocationUrl)");
        lines.Add($"{bodyIndent}    &RestStatusCode = 201");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, successIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079CreateContentWithoutLocationHeader(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "CreateRequest", plan.CreateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var successIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 201" };
        lines.AddRange(RequiredMemberPresenceValidation("CreateRequest", "&CreateRequest", requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 201");
        }

        lines.Add($"{bodyIndent}{bc} = new()");
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bodyIndent}{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bodyIndent}{bc}.Save()");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.Add($"{bodyIndent}    Commit");
        lines.Add($"{bodyIndent}    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add($"{bodyIndent}    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", successIndent));
        lines.Add($"{bodyIndent}    &RestStatusCode = 201");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, successIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079CreateContentWithInlineLocationHeader(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "CreateRequest", plan.CreateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var successIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 201" };
        lines.AddRange(RequiredMemberPresenceValidation("CreateRequest", "&CreateRequest", requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 201");
        }

        lines.Add($"{bodyIndent}{bc} = new()");
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bodyIndent}{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bodyIndent}{bc}.Save()");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.Add($"{bodyIndent}    Commit");
        lines.Add($"{bodyIndent}    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add($"{bodyIndent}    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", successIndent));
        lines.Add($"{bodyIndent}    &HttpResponse.AddHeader(!\"Location\", {CreateLocationUrlExpression(plan, bc)})");
        lines.Add($"{bodyIndent}    &RestStatusCode = 201");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, successIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079CreateContentWithMethodTrimUrlEncodeLocationHeader(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "CreateRequest", plan.CreateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var successIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 201" };
        lines.AddRange(RequiredMemberPresenceValidation("CreateRequest", "&CreateRequest", requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 201");
        }

        lines.Add($"{bodyIndent}{bc} = new()");
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bodyIndent}{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bodyIndent}{bc}.Save()");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.Add($"{bodyIndent}    Commit");
        lines.Add($"{bodyIndent}    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add($"{bodyIndent}    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", successIndent));
        lines.Add($"{bodyIndent}    &HttpResponse.AddHeader(!\"Location\", {PreviousB079CreateLocationUrlExpressionWithMethodTrim(plan, bc)})");
        lines.Add($"{bodyIndent}    &RestStatusCode = 201");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, successIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079CreateContentWithGenericToStringLocationHeader(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "CreateRequest", plan.CreateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var successIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 201" };
        lines.AddRange(RequiredMemberPresenceValidation("CreateRequest", "&CreateRequest", requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 201");
        }

        lines.Add($"{bodyIndent}{bc} = new()");
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bodyIndent}{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bodyIndent}{bc}.Save()");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.Add($"{bodyIndent}    Commit");
        lines.Add($"{bodyIndent}    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add($"{bodyIndent}    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", successIndent));
        lines.Add($"{bodyIndent}    &HttpResponse.AddHeader(!\"Location\", {PreviousB079GenericToStringCreateLocationUrlExpression(plan, bc)})");
        lines.Add($"{bodyIndent}    &RestStatusCode = 201");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, successIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079GenericToStringCreateLocationUrlExpression(ApiPlan plan, string bc)
    {
        var basePath = plan.RestPath.TrimEnd('/');
        var keyParts = plan.PrimaryKey.Select(field => $"{bc}.{field.Name}.ToString().Trim()");
        return $"!\"{basePath}/\" + " + string.Join(" + !\"/\" + ", keyParts);
    }

    private static string PreviousB079CreateContent(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var lines = new List<string> { "&RestStatusCode = 201", $"{bc} = new()" };
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bc}.Save()");
        lines.Add($"If {bc}.Success()");
        lines.Add($"    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add("    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", 4));
        lines.Add("    &RestStatusCode = 201");
        lines.Add("Else");
        lines.AddRange(PreviousB079BusinessRuleFailureMessages(bc, 4));
        lines.Add("EndIf");
        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079CreateContentWithoutCommit(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var lines = new List<string> { "&RestStatusCode = 201", $"{bc} = new()" };
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bc}.Save()");
        lines.Add($"If {bc}.Success()");
        lines.Add($"    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add("    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", 4));
        lines.Add("    &RestStatusCode = 201");
        lines.Add("Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, 4));
        lines.Add("EndIf");
        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079CreateContentWithoutRequiredMemberValidation(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var lines = new List<string> { "&RestStatusCode = 201", $"{bc} = new()" };
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bc}.Save()");
        lines.Add($"If {bc}.Success()");
        lines.Add("    Commit");
        lines.Add($"    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add("    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", 4));
        lines.Add("    &RestStatusCode = 201");
        lines.Add("Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, 4));
        lines.Add("EndIf");
        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079CreateContentWithNewtonsoftRequiredMemberValidation(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "CreateRequest", plan.CreateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var successIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 201" };
        lines.AddRange(PreviousB079NewtonsoftRequiredMemberPresenceValidation("CreateRequest", requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 201");
        }

        lines.Add($"{bodyIndent}{bc} = new()");
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bodyIndent}{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bodyIndent}{bc}.Save()");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.Add($"{bodyIndent}    Commit");
        lines.Add($"{bodyIndent}    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add($"{bodyIndent}    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", successIndent));
        lines.Add($"{bodyIndent}    &RestStatusCode = 201");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, successIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079CreateContentWithWrappedRequiredMemberValidation(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "CreateRequest", plan.CreateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var successIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 201" };
        lines.AddRange(PreviousB079WrappedRequiredMemberPresenceValidation("CreateRequest", requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 201");
        }

        lines.Add($"{bodyIndent}{bc} = new()");
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bodyIndent}{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bodyIndent}{bc}.Save()");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.Add($"{bodyIndent}    Commit");
        lines.Add($"{bodyIndent}    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add($"{bodyIndent}    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", successIndent));
        lines.Add($"{bodyIndent}    &RestStatusCode = 201");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, successIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079CreateContentWithUnwrappedRequiredMemberValidation(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "CreateRequest", plan.CreateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var successIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 201" };
        lines.AddRange(PreviousB079UnwrappedRequiredMemberPresenceValidation(requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 201");
        }

        lines.Add($"{bodyIndent}{bc} = new()");
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bodyIndent}{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bodyIndent}{bc}.Save()");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.Add($"{bodyIndent}    Commit");
        lines.Add($"{bodyIndent}    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add($"{bodyIndent}    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", successIndent));
        lines.Add($"{bodyIndent}    &RestStatusCode = 201");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, successIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079CreateContentWithOriginalMemberDirtyValidation(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "CreateRequest", plan.CreateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var successIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 201" };
        lines.AddRange(PreviousB079OriginalMemberDirtyPresenceValidation("&CreateRequest", requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 201");
        }

        lines.Add($"{bodyIndent}{bc} = new()");
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bodyIndent}{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bodyIndent}{bc}.Save()");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.Add($"{bodyIndent}    Commit");
        lines.Add($"{bodyIndent}    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add($"{bodyIndent}    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", successIndent));
        lines.Add($"{bodyIndent}    &RestStatusCode = 201");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, successIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079CreateContentWithNativeJsonValidation(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "CreateRequest", plan.CreateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var successIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 201" };
        lines.AddRange(NativeJsonRequiredMemberPresenceValidation("CreateRequest", requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 201");
        }

        lines.Add($"{bodyIndent}{bc} = new()");
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bodyIndent}{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bodyIndent}{bc}.Save()");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.Add($"{bodyIndent}    Commit");
        lines.Add($"{bodyIndent}    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add($"{bodyIndent}    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", successIndent));
        lines.Add($"{bodyIndent}    &RestStatusCode = 201");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, successIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079CreateContentWithSdtDirtyValidation(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "CreateRequest", plan.CreateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var successIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 201" };
        lines.AddRange(PreviousB079SdtDirtyMemberPresenceValidation("&CreateRequest", requiredFields, 0, useDirtyMemberNames: true));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 201");
        }

        lines.Add($"{bodyIndent}{bc} = new()");
        lines.AddRange(plan.CreateRequestFields.Select(field => $"{bodyIndent}{bc}.{field.Name} = &CreateRequest.{field.Name}"));
        lines.Add($"{bodyIndent}{bc}.Save()");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.Add($"{bodyIndent}    Commit");
        lines.Add($"{bodyIndent}    {bc}.Load({LoadArguments(plan, bc)})");
        lines.Add($"{bodyIndent}    &CreateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&CreateResponse", successIndent));
        lines.Add($"{bodyIndent}    &RestStatusCode = 201");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, successIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string LegacyUpdateContent(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var lines = new List<string> { $"{bc}.Load({LoadArguments(plan, "&")})", $"If {bc}.Success()" };
        lines.AddRange(plan.UpdateRequestFields.Select(field => $"    {bc}.{field.Name} = &UpdateRequest.{field.Name}"));
        lines.Add($"    {bc}.Save()");
        lines.Add($"    If {bc}.Success()");
        lines.Add($"        {bc}.Load({LoadArguments(plan, "&")})");
        lines.Add("        &UpdateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&UpdateResponse", 8));
        lines.Add("    Else");
        lines.AddRange(LegacyFailureMessages(bc, 8));
        lines.Add("    EndIf");
        lines.Add("Else");
        lines.AddRange(LegacyFailureMessages(bc, 4));
        lines.Add("EndIf");
        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079UpdateContent(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var lines = new List<string> { "&RestStatusCode = 200", $"{bc}.Load({LoadArguments(plan, "&")})", $"If {bc}.Success()" };
        lines.AddRange(plan.UpdateRequestFields.Select(field => $"    {bc}.{field.Name} = &UpdateRequest.{field.Name}"));
        lines.Add($"    {bc}.Save()");
        lines.Add($"    If {bc}.Success()");
        lines.Add($"        {bc}.Load({LoadArguments(plan, "&")})");
        lines.Add("        &UpdateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&UpdateResponse", 8));
        lines.Add("        &RestStatusCode = 200");
        lines.Add("    Else");
        lines.AddRange(PreviousB079BusinessRuleFailureMessages(bc, 8));
        lines.Add("    EndIf");
        lines.Add("Else");
        lines.AddRange(NotFoundMessages(plan, 4));
        lines.Add("EndIf");
        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079UpdateContentWithoutCommit(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var lines = new List<string> { "&RestStatusCode = 200", $"{bc}.Load({LoadArguments(plan, "&")})", $"If {bc}.Success()" };
        lines.AddRange(plan.UpdateRequestFields.Select(field => $"    {bc}.{field.Name} = &UpdateRequest.{field.Name}"));
        lines.Add($"    {bc}.Save()");
        lines.Add($"    If {bc}.Success()");
        lines.Add($"        {bc}.Load({LoadArguments(plan, "&")})");
        lines.Add("        &UpdateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&UpdateResponse", 8));
        lines.Add("        &RestStatusCode = 200");
        lines.Add("    Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, 8));
        lines.Add("    EndIf");
        lines.Add("Else");
        lines.AddRange(NotFoundMessages(plan, 4));
        lines.Add("EndIf");
        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079UpdateContentWithoutRequiredMemberValidation(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var lines = new List<string> { "&RestStatusCode = 200", $"{bc}.Load({LoadArguments(plan, "&")})", $"If {bc}.Success()" };
        lines.AddRange(plan.UpdateRequestFields.Select(field => $"    {bc}.{field.Name} = &UpdateRequest.{field.Name}"));
        lines.Add($"    {bc}.Save()");
        lines.Add($"    If {bc}.Success()");
        lines.Add("        Commit");
        lines.Add($"        {bc}.Load({LoadArguments(plan, "&")})");
        lines.Add("        &UpdateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&UpdateResponse", 8));
        lines.Add("        &RestStatusCode = 200");
        lines.Add("    Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, 8));
        lines.Add("    EndIf");
        lines.Add("Else");
        lines.AddRange(NotFoundMessages(plan, 4));
        lines.Add("EndIf");
        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079UpdateContentWithNewtonsoftRequiredMemberValidation(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "UpdateRequest", plan.UpdateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var assignmentIndent = guarded ? 8 : 4;
        var nestedIndent = guarded ? 12 : 8;
        var failureIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 200" };
        lines.AddRange(PreviousB079NewtonsoftRequiredMemberPresenceValidation("UpdateRequest", requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 200");
        }

        lines.Add($"{bodyIndent}{bc}.Load({LoadArguments(plan, "&")})");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.AddRange(plan.UpdateRequestFields.Select(field => $"{new string(' ', assignmentIndent)}{bc}.{field.Name} = &UpdateRequest.{field.Name}"));
        lines.Add($"{new string(' ', assignmentIndent)}{bc}.Save()");
        lines.Add($"{new string(' ', assignmentIndent)}If {bc}.Success()");
        lines.Add($"{new string(' ', nestedIndent)}Commit");
        lines.Add($"{new string(' ', nestedIndent)}{bc}.Load({LoadArguments(plan, "&")})");
        lines.Add($"{new string(' ', nestedIndent)}&UpdateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&UpdateResponse", nestedIndent));
        lines.Add($"{new string(' ', nestedIndent)}&RestStatusCode = 200");
        lines.Add($"{new string(' ', assignmentIndent)}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, nestedIndent));
        lines.Add($"{new string(' ', assignmentIndent)}EndIf");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(NotFoundMessages(plan, failureIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079UpdateContentWithWrappedRequiredMemberValidation(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "UpdateRequest", plan.UpdateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var assignmentIndent = guarded ? 8 : 4;
        var nestedIndent = guarded ? 12 : 8;
        var failureIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 200" };
        lines.AddRange(PreviousB079WrappedRequiredMemberPresenceValidation("UpdateRequest", requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 200");
        }

        lines.Add($"{bodyIndent}{bc}.Load({LoadArguments(plan, "&")})");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.AddRange(plan.UpdateRequestFields.Select(field => $"{new string(' ', assignmentIndent)}{bc}.{field.Name} = &UpdateRequest.{field.Name}"));
        lines.Add($"{new string(' ', assignmentIndent)}{bc}.Save()");
        lines.Add($"{new string(' ', assignmentIndent)}If {bc}.Success()");
        lines.Add($"{new string(' ', nestedIndent)}Commit");
        lines.Add($"{new string(' ', nestedIndent)}{bc}.Load({LoadArguments(plan, "&")})");
        lines.Add($"{new string(' ', nestedIndent)}&UpdateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&UpdateResponse", nestedIndent));
        lines.Add($"{new string(' ', nestedIndent)}&RestStatusCode = 200");
        lines.Add($"{new string(' ', assignmentIndent)}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, nestedIndent));
        lines.Add($"{new string(' ', assignmentIndent)}EndIf");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(NotFoundMessages(plan, failureIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079UpdateContentWithUnwrappedRequiredMemberValidation(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "UpdateRequest", plan.UpdateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var assignmentIndent = guarded ? 8 : 4;
        var nestedIndent = guarded ? 12 : 8;
        var failureIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 200" };
        lines.AddRange(PreviousB079UnwrappedRequiredMemberPresenceValidation(requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 200");
        }

        lines.Add($"{bodyIndent}{bc}.Load({LoadArguments(plan, "&")})");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.AddRange(plan.UpdateRequestFields.Select(field => $"{new string(' ', assignmentIndent)}{bc}.{field.Name} = &UpdateRequest.{field.Name}"));
        lines.Add($"{new string(' ', assignmentIndent)}{bc}.Save()");
        lines.Add($"{new string(' ', assignmentIndent)}If {bc}.Success()");
        lines.Add($"{new string(' ', nestedIndent)}Commit");
        lines.Add($"{new string(' ', nestedIndent)}{bc}.Load({LoadArguments(plan, "&")})");
        lines.Add($"{new string(' ', nestedIndent)}&UpdateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&UpdateResponse", nestedIndent));
        lines.Add($"{new string(' ', nestedIndent)}&RestStatusCode = 200");
        lines.Add($"{new string(' ', assignmentIndent)}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, nestedIndent));
        lines.Add($"{new string(' ', assignmentIndent)}EndIf");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(NotFoundMessages(plan, failureIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079UpdateContentWithOriginalMemberDirtyValidation(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "UpdateRequest", plan.UpdateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var assignmentIndent = guarded ? 8 : 4;
        var nestedIndent = guarded ? 12 : 8;
        var failureIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 200" };
        lines.AddRange(PreviousB079OriginalMemberDirtyPresenceValidation("&UpdateRequest", requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 200");
        }

        lines.Add($"{bodyIndent}{bc}.Load({LoadArguments(plan, "&")})");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.AddRange(plan.UpdateRequestFields.Select(field => $"{new string(' ', assignmentIndent)}{bc}.{field.Name} = &UpdateRequest.{field.Name}"));
        lines.Add($"{new string(' ', assignmentIndent)}{bc}.Save()");
        lines.Add($"{new string(' ', assignmentIndent)}If {bc}.Success()");
        lines.Add($"{new string(' ', nestedIndent)}Commit");
        lines.Add($"{new string(' ', nestedIndent)}{bc}.Load({LoadArguments(plan, "&")})");
        lines.Add($"{new string(' ', nestedIndent)}&UpdateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&UpdateResponse", nestedIndent));
        lines.Add($"{new string(' ', nestedIndent)}&RestStatusCode = 200");
        lines.Add($"{new string(' ', assignmentIndent)}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, nestedIndent));
        lines.Add($"{new string(' ', assignmentIndent)}EndIf");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(NotFoundMessages(plan, failureIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079UpdateContentWithNativeJsonValidation(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "UpdateRequest", plan.UpdateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var assignmentIndent = guarded ? 8 : 4;
        var nestedIndent = guarded ? 12 : 8;
        var failureIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 200" };
        lines.AddRange(NativeJsonRequiredMemberPresenceValidation("UpdateRequest", requiredFields, 0));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 200");
        }

        lines.Add($"{bodyIndent}{bc}.Load({LoadArguments(plan, "&")})");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.AddRange(plan.UpdateRequestFields.Select(field => $"{new string(' ', assignmentIndent)}{bc}.{field.Name} = &UpdateRequest.{field.Name}"));
        lines.Add($"{new string(' ', assignmentIndent)}{bc}.Save()");
        lines.Add($"{new string(' ', assignmentIndent)}If {bc}.Success()");
        lines.Add($"{new string(' ', nestedIndent)}Commit");
        lines.Add($"{new string(' ', nestedIndent)}{bc}.Load({LoadArguments(plan, "&")})");
        lines.Add($"{new string(' ', nestedIndent)}&UpdateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&UpdateResponse", nestedIndent));
        lines.Add($"{new string(' ', nestedIndent)}&RestStatusCode = 200");
        lines.Add($"{new string(' ', assignmentIndent)}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, nestedIndent));
        lines.Add($"{new string(' ', assignmentIndent)}EndIf");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(NotFoundMessages(plan, failureIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string PreviousB079UpdateContentWithSdtDirtyValidation(ApiPlan plan)
    {
        var bc = "&" + plan.TransactionName;
        var requiredFields = RequiredFieldsFor(plan, "UpdateRequest", plan.UpdateRequestFields);
        var guarded = requiredFields.Count > 0;
        var bodyIndent = guarded ? "    " : string.Empty;
        var assignmentIndent = guarded ? 8 : 4;
        var nestedIndent = guarded ? 12 : 8;
        var failureIndent = guarded ? 8 : 4;
        var lines = new List<string> { "&RestStatusCode = 200" };
        lines.AddRange(PreviousB079SdtDirtyMemberPresenceValidation("&UpdateRequest", requiredFields, 0, useDirtyMemberNames: true));
        if (guarded)
        {
            lines.Add("If &RestStatusCode = 200");
        }

        lines.Add($"{bodyIndent}{bc}.Load({LoadArguments(plan, "&")})");
        lines.Add($"{bodyIndent}If {bc}.Success()");
        lines.AddRange(plan.UpdateRequestFields.Select(field => $"{new string(' ', assignmentIndent)}{bc}.{field.Name} = &UpdateRequest.{field.Name}"));
        lines.Add($"{new string(' ', assignmentIndent)}{bc}.Save()");
        lines.Add($"{new string(' ', assignmentIndent)}If {bc}.Success()");
        lines.Add($"{new string(' ', nestedIndent)}Commit");
        lines.Add($"{new string(' ', nestedIndent)}{bc}.Load({LoadArguments(plan, "&")})");
        lines.Add($"{new string(' ', nestedIndent)}&UpdateResponse = new()");
        lines.AddRange(ResponseAssignments(plan, bc, "&UpdateResponse", nestedIndent));
        lines.Add($"{new string(' ', nestedIndent)}&RestStatusCode = 200");
        lines.Add($"{new string(' ', assignmentIndent)}Else");
        lines.AddRange(BusinessRuleFailureMessages(bc, nestedIndent));
        lines.Add($"{new string(' ', assignmentIndent)}EndIf");
        lines.Add($"{bodyIndent}Else");
        lines.AddRange(NotFoundMessages(plan, failureIndent));
        lines.Add($"{bodyIndent}EndIf");
        if (guarded)
        {
            lines.Add("EndIf");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static IEnumerable<string> LegacyFailureMessages(string bc, int spaces) => new[]
    {
        $"{new string(' ', spaces)}&Messages = {bc}.GetMessages()",
        $"{new string(' ', spaces)}msg(Format(!\"Genexus Open API Builder B055 BC failure: %1\", &Messages.ToJson()), status)",
    };

    private static IEnumerable<string> CurrentBusinessRuleFailureMessages(int spaces, bool includeMessageForwarding, string bc)
    {
        return includeMessageForwarding
            ? CurrentBusinessRuleFailureMessagesWithForwarding(spaces, bc)
            : PreviousAlphaBusinessRuleFailureMessages(spaces);
    }

    private static IEnumerable<string> CurrentBusinessRuleFailureMessagesWithForwarding(int spaces, string bc)
    {
        var indent = new string(' ', spaces);
        yield return $"{indent}&RestStatusCode = 422";
        yield return $"{indent}&ErrorResponse = new()";
        yield return $"{indent}&ErrorResponse.Code = !\"validation_error\"";
        yield return $"{indent}&Messages = {bc}.GetMessages()";
        yield return $"{indent}&ConcatenatedMessage = !\"\"";
        yield return $"{indent}For &i = 1 To &Messages.Count";
        yield return $"{indent}    &Message = &Messages.Item(&i)";
        // Filtro pelo domínio enumerado: a KB de produção compara Type a MessageTypes.Error; literal numérico falharia em silêncio.
        yield return $"{indent}    If &Message.Type = MessageTypes.Error";
        yield return $"{indent}        &ErrorItem = new()";
        yield return $"{indent}        If &Message.Id.IsEmpty()";
        yield return $"{indent}            &ErrorItem.Code = !\"business_rule\"";
        yield return $"{indent}        Else";
        yield return $"{indent}            &ErrorItem.Code = &Message.Id";
        yield return $"{indent}        EndIf";
        yield return $"{indent}        &ErrorItem.Message = &Message.Description";
        yield return $"{indent}        &ErrorResponse.Messages.Add(&ErrorItem)";
        yield return $"{indent}        If &ConcatenatedMessage.IsEmpty()";
        yield return $"{indent}            &ConcatenatedMessage = &Message.Description";
        yield return $"{indent}        Else";
        yield return $"{indent}            &ConcatenatedMessage = &ConcatenatedMessage + !\" | \" + &Message.Description";
        yield return $"{indent}        EndIf";
        yield return $"{indent}    EndIf";
        yield return $"{indent}EndFor";
        yield return $"{indent}If &ConcatenatedMessage.IsEmpty()";
        yield return $"{indent}    &ErrorResponse.Message = !\"Business rules rejected the request.\"";
        yield return $"{indent}Else";
        yield return $"{indent}    If Len(&ConcatenatedMessage) > 2048";
        yield return $"{indent}        &ErrorResponse.Message = Substr(&ConcatenatedMessage, 1, 2045) + !\"...\"";
        yield return $"{indent}    Else";
        yield return $"{indent}        &ErrorResponse.Message = &ConcatenatedMessage";
        yield return $"{indent}    EndIf";
        yield return $"{indent}EndIf";
    }

    private static IEnumerable<string> PreviousAlphaBusinessRuleFailureMessages(int spaces)
    {
        var indent = new string(' ', spaces);
        yield return $"{indent}&RestStatusCode = 422";
        yield return $"{indent}&ErrorResponse = new()";
        yield return $"{indent}&ErrorResponse.Code = !\"validation_error\"";
        yield return $"{indent}&ErrorResponse.Message = !\"Business rules rejected the request.\"";
    }

    private static IEnumerable<string> BusinessRuleFailureMessages(string bc, int spaces)
    {
        var indent = new string(' ', spaces);
        yield return $"{indent}&RestStatusCode = 422";
        yield return $"{indent}&ErrorResponse = new()";
        yield return $"{indent}&ErrorResponse.Code = !\"validation_error\"";
        yield return $"{indent}&ErrorResponse.Message = !\"Business rules rejected the request.\"";
        yield return $"{indent}&Messages = {bc}.GetMessages()";
        yield return $"{indent}msg(Format(!\"Genexus Open API Builder BC failure: %1\", &Messages.ToJson()), status)";
    }

    private static IEnumerable<string> PreviousB079BusinessRuleFailureMessages(string bc, int spaces)
    {
        var indent = new string(' ', spaces);
        yield return $"{indent}&RestStatusCode = 422";
        yield return $"{indent}&ErrorResponse = new()";
        yield return $"{indent}&ErrorResponse.Code = !\"validation_error\"";
        yield return $"{indent}&ErrorResponse.Message = !\"Business rules rejected the request.\"";
        yield return $"{indent}&Messages = {bc}.GetMessages()";
        yield return $"{indent}msg(Format(!\"Genexus Open API Builder B079 BC failure: %1\", &Messages.ToJson()), status)";
    }

    private static IEnumerable<string> NotFoundMessages(ApiPlan plan, int spaces)
    {
        var indent = new string(' ', spaces);
        yield return $"{indent}&RestStatusCode = 404";
        yield return $"{indent}&ErrorResponse = new()";
        yield return $"{indent}&ErrorResponse.Code = !\"not_found\"";
        yield return $"{indent}&ErrorResponse.Message = !\"{plan.TransactionName} was not found.\"";
    }

    private static IReadOnlyList<VariableSpec> GetVariables(ApiPlan plan)
    {
        var variables = plan.PrimaryKey.Select(field => new VariableSpec(field.Name, $"Attribute:{field.Name}"))
            .Concat(new[]
            {
                new VariableSpec("GetResponse", plan.ResponseSdtName),
                new VariableSpec("ErrorResponse", "sdt_API_ErrorResponse"),
                new VariableSpec("RestStatusCode", "Numeric(3.0)"),
                new VariableSpec(plan.TransactionName, plan.TransactionName),
            })
            .ToList();
        if (ApiPlanSdtHierarchicalNaming.HasSelectedSublevels(plan))
        {
            variables.AddRange(ApiPlanBusinessComponentHierarchicalSource.CollectGetVariables(plan));
        }

        return variables;
    }

    private static IReadOnlyList<VariableSpec> DeleteVariables(ApiPlan plan) =>
        DeleteVariables(plan, plan.IncludeBusinessComponentErrorMessages);

    private static IReadOnlyList<VariableSpec> DeleteVariables(ApiPlan plan, bool includeMessageForwarding)
    {
        var variables = plan.PrimaryKey.Select(field => new VariableSpec(field.Name, $"Attribute:{field.Name}"))
            .Concat(new[]
            {
                new VariableSpec("ErrorResponse", "sdt_API_ErrorResponse"),
                new VariableSpec("RestStatusCode", "Numeric(3.0)"),
                new VariableSpec(plan.TransactionName, plan.TransactionName),
            })
            .ToList();
        if (includeMessageForwarding)
        {
            variables.AddRange(MessageForwardingVariables());
        }

        return variables;
    }

    private static IReadOnlyList<VariableSpec> CreateVariables(ApiPlan plan) =>
        CreateVariables(plan, plan.IncludeBusinessComponentErrorMessages);

    private static IReadOnlyList<VariableSpec> CreateVariables(ApiPlan plan, bool includeMessageForwarding, bool includePayloadValidation = true)
    {
        var variables = new List<VariableSpec>
        {
            new VariableSpec("CreateRequest", plan.CreateRequestSdtName),
            new VariableSpec("CreateResponse", plan.ResponseSdtName),
            new VariableSpec("ErrorResponse", "sdt_API_ErrorResponse"),
            new VariableSpec("HttpResponse", "HttpResponse"),
            new VariableSpec("LocationUrl", "VarChar(1K)"),
            new VariableSpec("RestStatusCode", "Numeric(3.0)"),
            new VariableSpec(plan.TransactionName, plan.TransactionName),
        };
        if (includeMessageForwarding)
        {
            variables.AddRange(MessageForwardingVariables());
        }

        if (includePayloadValidation)
        {
            variables.AddRange(PayloadValidationVariables(plan, "CreateRequest", plan.CreateRequestFields));
        }

        variables.AddRange(RequiredMemberPresenceVariables(plan, "CreateRequest", plan.CreateRequestFields));
        if (ApiPlanSdtHierarchicalNaming.HasSelectedSublevels(plan))
        {
            variables.AddRange(ApiPlanBusinessComponentHierarchicalSource.CollectCreateVariables(plan));
        }

        return variables;
    }

    private static IReadOnlyList<VariableSpec> LegacyCreateVariables(ApiPlan plan) => new[]
    {
        new VariableSpec("CreateRequest", plan.CreateRequestSdtName),
        new VariableSpec("CreateResponse", plan.ResponseSdtName),
        new VariableSpec(plan.TransactionName, plan.TransactionName),
        new VariableSpec("Messages", "Messages, GeneXus.Common"),
    };

    private static IReadOnlyList<VariableSpec> PreviousB079CreateVariables(ApiPlan plan) => new[]
    {
        new VariableSpec("CreateRequest", plan.CreateRequestSdtName),
        new VariableSpec("CreateResponse", plan.ResponseSdtName),
        new VariableSpec("ErrorResponse", "sdt_API_ErrorResponse"),
        new VariableSpec("RestStatusCode", "Numeric(3.0)"),
        new VariableSpec(plan.TransactionName, plan.TransactionName),
        new VariableSpec("Messages", "Messages, GeneXus.Common"),
    };

    private static IReadOnlyList<VariableSpec> UpdateVariables(ApiPlan plan) =>
        UpdateVariables(plan, plan.IncludeBusinessComponentErrorMessages);

    private static IReadOnlyList<VariableSpec> UpdateVariables(ApiPlan plan, bool includeMessageForwarding, bool includePayloadValidation = true)
    {
        var variables = plan.PrimaryKey.Select(field => new VariableSpec(field.Name, $"Attribute:{field.Name}"))
            .Concat(new[]
            {
                new VariableSpec("UpdateRequest", plan.UpdateRequestSdtName),
                new VariableSpec("UpdateResponse", plan.ResponseSdtName),
                new VariableSpec("ErrorResponse", "sdt_API_ErrorResponse"),
                new VariableSpec("RestStatusCode", "Numeric(3.0)"),
                new VariableSpec(plan.TransactionName, plan.TransactionName),
            })
            .ToList();
        if (includeMessageForwarding)
        {
            variables.AddRange(MessageForwardingVariables());
        }

        if (includePayloadValidation)
        {
            variables.AddRange(PayloadValidationVariables(plan, "UpdateRequest", plan.UpdateRequestFields));
        }

        variables.AddRange(RequiredMemberPresenceVariables(plan, "UpdateRequest", plan.UpdateRequestFields));
        if (ApiPlanSdtHierarchicalNaming.HasSelectedSublevels(plan))
        {
            variables.AddRange(ApiPlanBusinessComponentHierarchicalSource.CollectUpdateVariables(plan));
        }

        return variables;
    }

    private static IEnumerable<VariableSpec> MessageForwardingVariables()
    {
        yield return new VariableSpec("Messages", "Messages, GeneXus.Common");
        yield return new VariableSpec("Message", "Messages.Message, GeneXus.Common");
        yield return new VariableSpec("ErrorItem", "sdt_API_ErrorMessage");
        yield return new VariableSpec("ConcatenatedMessage", "LongVarChar");
        yield return new VariableSpec("i", "Numeric(8.0)");
    }

    private static bool HasExpectedCreateOrUpdateVariables(KBModel model, ApiPlanKbObjectNameIndex kbIndex, Procedure procedure, ApiPlan plan, string service)
    {
        if (string.Equals(service, "Create", StringComparison.OrdinalIgnoreCase))
        {
            return HasExpectedVariables(model, kbIndex, procedure, CreateVariables(plan, true))
                || HasExpectedVariables(model, kbIndex, procedure, CreateVariables(plan, false))
                || HasExpectedVariables(model, kbIndex, procedure, CreateVariables(plan, true, includePayloadValidation: false))
                || HasExpectedVariables(model, kbIndex, procedure, CreateVariables(plan, false, includePayloadValidation: false));
        }

        if (string.Equals(service, "Update", StringComparison.OrdinalIgnoreCase))
        {
            return HasExpectedVariables(model, kbIndex, procedure, UpdateVariables(plan, true))
                || HasExpectedVariables(model, kbIndex, procedure, UpdateVariables(plan, false))
                || HasExpectedVariables(model, kbIndex, procedure, UpdateVariables(plan, true, includePayloadValidation: false))
                || HasExpectedVariables(model, kbIndex, procedure, UpdateVariables(plan, false, includePayloadValidation: false));
        }

        return false;
    }

    private static IReadOnlyList<VariableSpec> LegacyUpdateVariables(ApiPlan plan) => plan.PrimaryKey.Select(field => new VariableSpec(field.Name, $"Attribute:{field.Name}"))
        .Concat(new[]
        {
            new VariableSpec("UpdateRequest", plan.UpdateRequestSdtName),
            new VariableSpec("UpdateResponse", plan.ResponseSdtName),
            new VariableSpec(plan.TransactionName, plan.TransactionName),
            new VariableSpec("Messages", "Messages, GeneXus.Common"),
        })
        .ToArray();

    private static IReadOnlyList<VariableSpec> PreviousB079UpdateVariables(ApiPlan plan) => plan.PrimaryKey.Select(field => new VariableSpec(field.Name, $"Attribute:{field.Name}"))
        .Concat(new[]
        {
            new VariableSpec("UpdateRequest", plan.UpdateRequestSdtName),
            new VariableSpec("UpdateResponse", plan.ResponseSdtName),
            new VariableSpec("ErrorResponse", "sdt_API_ErrorResponse"),
            new VariableSpec("ErrorItem", "sdt_API_ErrorResponse.Error"),
            new VariableSpec("RestStatusCode", "Numeric(3.0)"),
            new VariableSpec(plan.TransactionName, plan.TransactionName),
            new VariableSpec("Message", "Messages.Message, GeneXus.Common"),
            new VariableSpec("Messages", "Messages, GeneXus.Common"),
        })
        .ToArray();

    private static IReadOnlyList<VariableSpec> PayloadValidationVariables(ApiPlan plan, string requestName, IReadOnlyList<ApiPlanField> candidateFields)
    {
        if (RequiredFieldsFor(plan, requestName, candidateFields).Count == 0 && !HasFieldLimitValidation(candidateFields))
        {
            return Array.Empty<VariableSpec>();
        }

        return new[]
        {
            new VariableSpec("PayloadErrorCode", "VarChar(64)"),
            new VariableSpec("PayloadErrorMessage", "LongVarChar"),
            new VariableSpec("PayloadErrorItem", "sdt_API_ErrorMessage"),
        };
    }

    private static IEnumerable<VariableSpec> RequiredMemberPresenceVariables(ApiPlan plan, string requestName, IReadOnlyList<ApiPlanField> candidateFields)
    {
        if (RequiredFieldsFor(plan, requestName, candidateFields).Count == 0)
        {
            return Array.Empty<VariableSpec>();
        }

        return new[]
        {
            new VariableSpec("RequestJsonHasRequiredMembers", "Boolean"),
            new VariableSpec("MissingRequiredFields", "VarChar(1K)"),
            new VariableSpec(EmptyRequestVariableName(requestName), RequestSdtName(plan, requestName)),
        };
    }

    private static IReadOnlyList<VariableSpec> ApiVariableSpecs(ApiPlan plan) => plan.PrimaryKey.Select(field => new VariableSpec(field.Name, $"Attribute:{field.Name}"))
        .Concat(new[]
        {
            new VariableSpec("GetResponse", plan.ResponseSdtName),
            new VariableSpec("CreateRequest", plan.CreateRequestSdtName, isServiceRequired: true),
            new VariableSpec("CreateResponse", plan.ResponseSdtName),
            new VariableSpec("UpdateRequest", plan.UpdateRequestSdtName, isServiceRequired: true),
            new VariableSpec("UpdateResponse", plan.ResponseSdtName),
            new VariableSpec("ErrorResponse", "sdt_API_ErrorResponse"),
            new VariableSpec("RestStatusCode", "Numeric(3.0)"),
        })
        .ToArray();

    private static IReadOnlyList<VariableSpec> LegacyApiVariableSpecs(ApiPlan plan) => plan.PrimaryKey.Select(field => new VariableSpec(field.Name, $"Attribute:{field.Name}"))
        .Concat(new[]
        {
            new VariableSpec("CreateRequest", plan.CreateRequestSdtName),
            new VariableSpec("CreateResponse", plan.ResponseSdtName),
            new VariableSpec("UpdateRequest", plan.UpdateRequestSdtName),
            new VariableSpec("UpdateResponse", plan.ResponseSdtName),
        })
        .ToArray();

    private static IReadOnlyList<VariableSpec> CoalesceVariableSpecs(IEnumerable<VariableSpec> variables, string backlog)
    {
        var resolved = new List<VariableSpec>();
        foreach (var variable in variables)
        {
            var existing = resolved.FirstOrDefault(item => string.Equals(item.Name, variable.Name, StringComparison.OrdinalIgnoreCase));
            if (existing is null)
            {
                resolved.Add(variable);
                continue;
            }

            if (!string.Equals(existing.DataType, variable.DataType, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"{backlog} bloqueado: variavel '&{variable.Name}' foi planejada com tipos divergentes: '{existing.DataType}' e '{variable.DataType}'. Nenhuma alteracao foi feita.");
            }
        }

        return resolved;
    }

    private static string ApiVariables(ApiPlan plan) => string.Join(Environment.NewLine, ApiVariableSpecs(plan).Select(variable => $"{variable.Name} [ DataType = '{variable.DataType}' ]"));

    private static string GetRules(ApiPlan plan) => $"parm({string.Join(", ", plan.PrimaryKey.Select(field => $"in:&{field.Name}").Concat(new[] { "out:&GetResponse", "out:&ErrorResponse", "out:&RestStatusCode" }))});";
    private static string DeleteRules(ApiPlan plan) => $"parm({string.Join(", ", plan.PrimaryKey.Select(field => $"in:&{field.Name}").Concat(new[] { "out:&ErrorResponse", "out:&RestStatusCode" }))});";
    private static string CreateRules() => "parm(in:&CreateRequest, out:&CreateResponse, out:&ErrorResponse, out:&RestStatusCode);";
    private static string UpdateRules(ApiPlan plan) => $"parm({string.Join(", ", plan.PrimaryKey.Select(field => $"in:&{field.Name}").Concat(new[] { "in:&UpdateRequest", "out:&UpdateResponse", "out:&ErrorResponse", "out:&RestStatusCode" }))});";
    private static string LegacyCreateRules() => "parm(in:&CreateRequest, out:&CreateResponse);";
    private static string LegacyUpdateRules(ApiPlan plan) => $"parm({string.Join(", ", plan.PrimaryKey.Select(field => $"in:&{field.Name}").Concat(new[] { "in:&UpdateRequest", "out:&UpdateResponse" }))});";
    private static string LoadArguments(ApiPlan plan, string prefix) => string.Join(", ", plan.PrimaryKey.Select(field => prefix == "&" ? $"&{field.Name}" : $"{prefix}.{field.Name}"));
    private static bool HasService(ApiPlan plan, string name) => plan.Services.Any(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
    private static string Skeleton(string backlog, string service) =>
        $"// Genexus Open API Builder: Procedure skeleton for {service}.";

    /// <summary>B108: Source do esqueleto vigente, o mesmo que o B050 grava numa Procedure nova.</summary>
    internal static string CreateProcedureSkeleton(string service) => Skeleton(string.Empty, service);

    /// <summary>B108: reconhece as três gerações de esqueleto que a extensão já gravou.</summary>
    internal static bool IsProcedureSkeletonSource(string backlog, string service, string? source)
    {
        var current = NormalizeForComparison(source);
        return current.Length == 0
            || string.Equals(current, NormalizeForComparison(Skeleton(backlog, service)), StringComparison.Ordinal)
            || string.Equals(current, NormalizeForComparison(PreviousGeneratedSkeleton(service)), StringComparison.Ordinal)
            || string.Equals(current, NormalizeForComparison(LegacySkeleton(backlog, service)), StringComparison.Ordinal);
    }

    private static string PreviousGeneratedSkeleton(string service) =>
        $"// Genexus Open API Builder: Procedure skeleton for {service}." + Environment.NewLine +
        $"msg(!\"Genexus Open API Builder {service} skeleton.\", status)";

    private static string LegacySkeleton(string backlog, string service) =>
        $"// Genexus Open API Builder {backlog}: Procedure skeleton for {service}. REST behavior remains pending Sprint 6." + Environment.NewLine +
        $"msg(!\"Genexus Open API Builder {backlog} {service} skeleton. REST behavior pending Sprint 6.\", status)";
    private static string ServiceSource(ApiPlan plan, string service, bool includeBusinessComponentParameters, bool includeDescriptions, bool exposeErrorResponse)
    {
        var procedure = ExpectedProcedureReference(plan, $"proc{plan.TransactionName}_API_{service}");
        var annotation = ServiceAnnotations(plan, service, includeDescriptions, includeRestMethod: true);
        if (includeBusinessComponentParameters && string.Equals(service, "Get", StringComparison.OrdinalIgnoreCase))
        {
            var parameters = string.Join(", ", plan.PrimaryKey.Select(field => $"in: &{field.Name}").Concat(exposeErrorResponse ? new[] { "out: &GetResponse", "out: &ErrorResponse" } : new[] { "out: &GetResponse" }));
            var arguments = string.Join(", ", plan.PrimaryKey.Select(field => $"&{field.Name}").Concat(new[] { "&GetResponse", "&ErrorResponse", "&RestStatusCode" }));
            return annotation + $"    Get({parameters}){Environment.NewLine}        => {procedure}({arguments});";
        }

        if (includeBusinessComponentParameters && string.Equals(service, "Create", StringComparison.OrdinalIgnoreCase))
            return annotation + $"    Create(in: &CreateRequest, out: &CreateResponse{(exposeErrorResponse ? ", out: &ErrorResponse" : string.Empty)}){Environment.NewLine}        => {procedure}(&CreateRequest, &CreateResponse, &ErrorResponse, &RestStatusCode);";
        if (includeBusinessComponentParameters && string.Equals(service, "Update", StringComparison.OrdinalIgnoreCase))
        {
            var parameters = string.Join(", ", plan.PrimaryKey.Select(field => $"in: &{field.Name}").Concat(exposeErrorResponse ? new[] { "in: &UpdateRequest", "out: &UpdateResponse", "out: &ErrorResponse" } : new[] { "in: &UpdateRequest", "out: &UpdateResponse" }));
            var arguments = string.Join(", ", plan.PrimaryKey.Select(field => $"&{field.Name}").Concat(new[] { "&UpdateRequest", "&UpdateResponse", "&ErrorResponse", "&RestStatusCode" }));
            return annotation + $"    Update({parameters}){Environment.NewLine}        => {procedure}({arguments});";
        }

        if (includeBusinessComponentParameters && string.Equals(service, "Delete", StringComparison.OrdinalIgnoreCase))
        {
            var parameters = string.Join(", ", plan.PrimaryKey.Select(field => $"in: &{field.Name}").Concat(exposeErrorResponse ? new[] { "out: &ErrorResponse" } : Array.Empty<string>()));
            var arguments = string.Join(", ", plan.PrimaryKey.Select(field => $"&{field.Name}").Concat(new[] { "&ErrorResponse", "&RestStatusCode" }));
            return annotation + $"    Delete({parameters}){Environment.NewLine}        => {procedure}({arguments});";
        }

        return annotation + $"    {service}(){Environment.NewLine}        => {procedure}();";
    }

    internal static string CreateB079ApiEvents()
    {
        return CreateApiEvents(includeList: true, includeGet: true, includeCreate: true, includeUpdate: true);
    }

    internal static string CreateB079ApiEventsForPlan(ApiPlan plan)
    {
        if (plan is null)
        {
            throw new ArgumentNullException(nameof(plan));
        }

        return CreateApiEvents(
            plan.Services.Any(service => string.Equals(service.Name, "List", StringComparison.OrdinalIgnoreCase)),
            plan.Services.Any(service => string.Equals(service.Name, "Get", StringComparison.OrdinalIgnoreCase)),
            plan.Services.Any(service => string.Equals(service.Name, "Create", StringComparison.OrdinalIgnoreCase)),
            plan.Services.Any(service => string.Equals(service.Name, "Update", StringComparison.OrdinalIgnoreCase)),
            plan.Services.Any(service => string.Equals(service.Name, "Delete", StringComparison.OrdinalIgnoreCase)));
    }

    private static string CreateApiEvents(bool includeList, bool includeGet, bool includeCreate, bool includeUpdate, bool includeDelete = false)
    {
        var events = new List<string>();
        if (includeList)
        {
            AddStatusEvent(events, "List");
        }

        if (includeGet)
        {
            AddStatusEvent(events, "Get");
        }

        if (includeCreate)
        {
            AddStatusEvent(events, "Create");
        }

        if (includeUpdate)
        {
            AddStatusEvent(events, "Update");
        }

        if (includeDelete)
        {
            AddStatusEvent(events, "Delete");
        }

        return string.Join(Environment.NewLine, events);
    }

    private static void AddStatusEvent(List<string> events, string service)
    {
        if (events.Count > 0)
        {
            events.Add(string.Empty);
        }

        events.Add($"Event {service}.After");
        events.Add("    &RestCode = &RestStatusCode");
        events.Add("EndEvent");
    }

    internal static string CreatePreviousB079ApiEvents()
    {
        return string.Join(Environment.NewLine, new[]
        {
            "Event Get.After",
            "    &RestCode = &RestStatusCode",
            "EndEvent",
            string.Empty,
            "Event Create.After",
            "    &RestCode = &RestStatusCode",
            "EndEvent",
            string.Empty,
            "Event Update.After",
            "    &RestCode = &RestStatusCode",
            "EndEvent",
        });
    }

    internal static bool HasExpectedApiEvents(API api, ApiPlan? plan = null)
    {
        if (api is null)
        {
            return false;
        }

        var expected = plan is null ? CreateB079ApiEvents() : CreateB079ApiEventsForPlan(plan);
        return string.IsNullOrWhiteSpace(api.Events.Source) ||
            string.Equals(NormalizeForComparison(api.Events.Source), NormalizeForComparison(expected), StringComparison.Ordinal);
    }

    internal static bool HasManagedApiEvents(API api, ApiPlan? plan = null)
    {
        if (api is null)
        {
            return false;
        }

        var current = NormalizeForComparison(api.Events.Source);
        if (string.IsNullOrWhiteSpace(api.Events.Source))
        {
            return true;
        }

        if (HasExpectedApiEvents(api, plan))
        {
            return true;
        }

        if (string.Equals(current, NormalizeForComparison(CreatePreviousB079ApiEvents()), StringComparison.Ordinal))
        {
            return true;
        }

        if (plan is not null && HasService(plan, "Delete"))
        {
            var predecessorWithoutDelete = CreateApiEvents(
                plan.Services.Any(service => string.Equals(service.Name, "List", StringComparison.OrdinalIgnoreCase)),
                plan.Services.Any(service => string.Equals(service.Name, "Get", StringComparison.OrdinalIgnoreCase)),
                plan.Services.Any(service => string.Equals(service.Name, "Create", StringComparison.OrdinalIgnoreCase)),
                plan.Services.Any(service => string.Equals(service.Name, "Update", StringComparison.OrdinalIgnoreCase)),
                includeDelete: false);
            if (string.Equals(current, NormalizeForComparison(predecessorWithoutDelete), StringComparison.Ordinal))
            {
                return true;
            }
        }

        // B108: o caminho inverso — tirar o Delete de uma API que o tinha. Os Events ainda trazem
        // o Delete.After da geração anterior (smoke de 2026-11-01, cenário 9 na Escola).
        if (plan is not null && !HasService(plan, "Delete"))
        {
            var predecessorWithDelete = CreateApiEvents(
                plan.Services.Any(service => string.Equals(service.Name, "List", StringComparison.OrdinalIgnoreCase)),
                plan.Services.Any(service => string.Equals(service.Name, "Get", StringComparison.OrdinalIgnoreCase)),
                plan.Services.Any(service => string.Equals(service.Name, "Create", StringComparison.OrdinalIgnoreCase)),
                plan.Services.Any(service => string.Equals(service.Name, "Update", StringComparison.OrdinalIgnoreCase)),
                includeDelete: true);
            if (string.Equals(current, NormalizeForComparison(predecessorWithDelete), StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string ServiceAnnotations(ApiPlan plan, string service, bool includeDescriptions, bool includeRestMethod)
    {
        var annotations = new List<string>();
        if (includeDescriptions)
        {
            annotations.Add($"    [Description(\"{EscapeDescription(ResolveServiceDescription(plan, service))}\")]");
        }

        if (includeRestMethod)
        {
            var method = ResolveService(plan, service).HttpMethod.Trim();
            if (!string.Equals(method, "GET", StringComparison.OrdinalIgnoreCase))
            {
                annotations.Add($"    [RestMethod({method.ToUpperInvariant()})]");
            }
        }

        annotations.Add($"    [RestPath(\"{EscapeDescription(ResolveService(plan, service).RestPath.Trim())}\")]");
        annotations.Add($"    [SecurityLevel({ResolveService(plan, service).ResolveSecurityLevel(plan.Security.SecurityLevel)})]");
        return string.Join(Environment.NewLine, annotations) + Environment.NewLine;
    }

    private static string DescriptionAnnotation(ApiPlan plan, string service) => $"    [Description(\"{EscapeDescription(ResolveServiceDescription(plan, service))}\")]";

    private static ApiPlanService ResolveService(ApiPlan plan, string service)
    {
        var matches = plan.Services
            .Where(item => string.Equals(item.Name, service, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (matches.Length != 1)
        {
            throw new InvalidOperationException($"B071-B073/B079 bloqueado: servico '{service}' nao foi reencontrado de forma unica no ApiPlan. Nenhuma alteracao foi feita.");
        }

        return matches[0];
    }

    private static string ResolveServiceDescription(ApiPlan plan, string service)
    {
        var matches = plan.ServiceDescriptions
            .Where(item => string.Equals(item.ServiceName, service, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (matches.Length != 1)
        {
            throw new InvalidOperationException($"B056 bloqueado: descricao do servico '{service}' nao foi reencontrada de forma unica no ApiPlan. Nenhuma alteracao foi feita.");
        }

        var description = matches[0].Description?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(description) || string.Equals(description, ApiPlan.UnresolvedB056ServiceDescription, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"B056 bloqueado: descricao do servico '{service}' nao esta resolvida no ApiPlan. Nenhuma alteracao foi feita.");
        }

        if (description.IndexOfAny(new[] { '\r', '\n' }) >= 0)
        {
            throw new InvalidOperationException($"B056 bloqueado: descricao do servico '{service}' contem quebra de linha. Nenhuma alteracao foi feita.");
        }

        return description;
    }

    private static string EscapeDescription(string description) => description.Replace("\\", "\\\\").Replace("\"", "\\\"");
}

internal sealed class VariableSpec
{
    public VariableSpec(string name, string dataType, bool isServiceRequired = false, bool isCollection = false)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        DataType = dataType ?? throw new ArgumentNullException(nameof(dataType));
        IsServiceRequired = isServiceRequired;
        IsCollection = isCollection;
    }

    public string Name { get; }
    public string DataType { get; }
    public bool IsServiceRequired { get; }
    public bool IsCollection { get; }
}

internal sealed class ApiPlanBusinessComponentWriteResult
{
    public ApiPlanBusinessComponentWriteResult(Guid getProcedureGuid, Guid createProcedureGuid, Guid updateProcedureGuid, Guid apiObjectGuid, int primaryKeyParts, int createFields, int updateFields, int responseFields, Guid deleteProcedureGuid)
    {
        GetProcedureGuid = getProcedureGuid;
        CreateProcedureGuid = createProcedureGuid;
        UpdateProcedureGuid = updateProcedureGuid;
        ApiObjectGuid = apiObjectGuid;
        PrimaryKeyParts = primaryKeyParts;
        CreateFields = createFields;
        UpdateFields = updateFields;
        ResponseFields = responseFields;
        DeleteProcedureGuid = deleteProcedureGuid;
    }

    public Guid GetProcedureGuid { get; }
    public Guid CreateProcedureGuid { get; }
    public Guid UpdateProcedureGuid { get; }
    public Guid ApiObjectGuid { get; }
    public Guid DeleteProcedureGuid { get; }
    public int PrimaryKeyParts { get; }
    public int CreateFields { get; }
    public int UpdateFields { get; }
    public int ResponseFields { get; }
}
