using System;
using System.Collections.Generic;
using System.Linq;
using Artech.Architecture.Common.Objects;
using Artech.Genexus.Common;
using Artech.Genexus.Common.Objects;
using Artech.Genexus.Common.Types;
using GenexusOpenApiBuilder.Extension.Domain;

namespace GenexusOpenApiBuilder.Extension.Diagnostics;

internal static class ApiPlanListProcedureWriter
{
    private const string PageVariableName = "ApiPage";
    private const string PageSizeVariableName = "ApiPageSize";
    private const string PageParameterName = "pApiPage";
    private const string PageSizeParameterName = "pApiPageSize";

    public static ApiPlanListProcedureWriteResult Apply(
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
        ApiPlanWritePreflight.ValidateTransactionIdentity(transaction, plan, "B070");
        if (!HasService(plan, "List"))
            throw new InvalidOperationException("B070 bloqueado: o ApiPlan precisa conter List. Nenhuma alteracao foi feita.");

        progress?.Report("List", 0, 0, "Preparando");
        progress?.PumpAndThrowIfAbortRequested();
        ApiPlanSdtWriter.Preflight(model, transaction, plan, kbIndex);
        var procedure = FindListProcedure(model, plan);
        var api = apiContext?.Api ?? FindApi(model, kbIndex, plan, allowIntentionalContractRefresh);
        if (apiContext is not null && apiContext.PlannedApiGuid != api.Guid)
            throw new InvalidOperationException("B070 bloqueado: o contexto transitório do API Object não corresponde ao GUID planejado. Nenhuma alteracao foi feita.");
        var source = CreateListSource(plan);
        var rules = CreateListRules(plan);
        var procedureVariables = ProcedureVariableSpecs(plan);
        // B108: com o rebaixamento do BC confirmado, o List não preserva os parâmetros REST
        // que o API Object ainda tem — as Procedures de Get/Create/Update já viraram esqueleto.
        // Sem o BC nesta execução, quem decide são as Procedures, não as variáveis do API Object:
        // o reconhecedor do API falhava com gerador anterior, e um Apply interrompido deixa
        // Procedures em esqueleto sob um API ainda REST (smoke de 2026-11-01).
        // API novo nunca herda os parâmetros REST de Procedures que sobraram na KB.
        var includeBusinessComponentParameters = !plan.Retraction.BusinessComponent
            && ((apiContext is not null && apiContext.BusinessComponentParticipated)
                || (!(apiContext is not null && apiContext.ApiWasCreated)
                    && ApiPlanRetractionWriter.ReadBusinessComponentProcedureState(kbIndex, plan) == ApiPlanAppliedStage.Applied));
        var apiSource = CreateB070ServiceGroupSource(plan, includeBusinessComponentParameters);
        var apiVariables = CoalesceVariableSpecs(ApiVariableSpecs(plan, includeBusinessComponentParameters));

        ValidateGeneratedVariableNames(procedureVariables.Concat(apiVariables));
        EnsureProcedure(kbIndex, procedure, plan, source, rules, procedureVariables, allowIntentionalContractRefresh);
        if (!allowIntentionalContractRefresh)
        {
            EnsureApi(model, kbIndex, api, plan);
        }
        ValidateVariableSpecs(model, kbIndex, procedure, procedureVariables);
        if (apiContext is null || apiContext.PersistApiObject)
        {
            ValidateVariableSpecs(model, kbIndex, api, apiVariables);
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
            CreateProcedureSaveStep(model, kbIndex, plan, procedure, source, procedureVariables, rules),
        };
        if (apiContext is null || (apiContext.PersistApiObject && string.Equals(apiContext.FinalWriter, "List", StringComparison.Ordinal)))
        {
            saveSteps.Add(CreateApiSaveStep(model, kbIndex, plan, api, transactionFolder, apiSource, apiVariables, onApiSaveCompleted, onApiPhysicalSave, onApiSaveAttempted));
        }
        ApiPlanSaveStepExecutor.Execute(saveSteps, progress, onSaveCompleted);

        // B120 A2 — após Procedure/API flat, apagar SDT envelope ListResponse órfão se ainda existir.
        var removedOrphan = ApiPlanListResponseOrphanCleanup.TryDeleteOwnedOrphan(model, plan, kbIndex, progress);

        return new ApiPlanListProcedureWriteResult(
            procedure.Guid,
            api.Guid,
            plan.ListFilters.Count,
            plan.StaticOrder.Count,
            plan.DefaultPageSize,
            plan.MaximumPageSize,
            removedOrphan);
    }

    internal static bool IsB070ApiObject(KBModel model, ApiPlanKbObjectNameIndex kbIndex, ApiPlan plan, API api)
    {
        if (api is null)
        {
            return false;
        }

        return (IsB070ServiceGroupSource(plan, api.ServiceGroupSource.Source, includeBusinessComponentParameters: false) &&
                (HasExpectedVariables(model, kbIndex, api, CoalesceVariableSpecs(ApiVariableSpecs(plan, includeBusinessComponentParameters: false))) ||
                 HasExpectedVariables(model, kbIndex, api, CoalesceVariableSpecs(PreviousB070ApiVariableSpecs(plan, includeBusinessComponentParameters: false))) ||
                 HasExpectedVariables(model, kbIndex, api, CoalesceVariableSpecs(LegacyPreviousB070ApiVariableSpecsWithoutListError(plan)))))
            || (IsB070ServiceGroupSource(plan, api.ServiceGroupSource.Source, includeBusinessComponentParameters: true) &&
                (HasExpectedVariables(model, kbIndex, api, CoalesceVariableSpecs(ApiVariableSpecs(plan, includeBusinessComponentParameters: true))) ||
                 HasExpectedVariables(model, kbIndex, api, CoalesceVariableSpecs(PreviousB070ApiVariableSpecs(plan, includeBusinessComponentParameters: true)))) &&
                ApiPlanBusinessComponentWriter.HasManagedApiEvents(api, plan));
    }

    internal static bool IsB070ApiObjectWithBusinessComponentParameters(KBModel model, ApiPlanKbObjectNameIndex kbIndex, ApiPlan plan, API api)
    {
        if (api is null)
        {
            return false;
        }

        return IsB070ServiceGroupSource(plan, api.ServiceGroupSource.Source, includeBusinessComponentParameters: true) &&
            HasExpectedVariables(model, kbIndex, api, CoalesceVariableSpecs(ApiVariableSpecs(plan, includeBusinessComponentParameters: true)));
    }

    private static bool IsB070ServiceGroupSource(ApiPlan plan, string source, bool includeBusinessComponentParameters)
    {
        return string.Equals(
                NormalizeForComparison(source),
                NormalizeForComparison(CreateB070ServiceGroupSource(plan, includeBusinessComponentParameters)),
                StringComparison.Ordinal) ||
            ApiPlanServiceSourceContract.MatchesCurrentB070(
                source,
                plan.ApiName,
                plan.TransactionName,
                plan.ModuleTarget,
                plan.Services.Select(service => service.Name),
                plan.PrimaryKey.Select(field => field.Name),
                plan.ListFilters.SelectMany(FilterVariableNames),
                includeBusinessComponentParameters) ||
            ApiPlanServiceSourceContract.MatchesPreviousB070ListEnvelope(
                source,
                plan.ApiName,
                plan.TransactionName,
                plan.ModuleTarget,
                plan.Services.Select(service => service.Name),
                plan.PrimaryKey.Select(field => field.Name),
                plan.ListFilters.SelectMany(FilterVariableNames),
                includeBusinessComponentParameters) ||
            ApiPlanServiceSourceContract.MatchesB070(
                source,
                plan.ApiName,
                plan.TransactionName,
                plan.ModuleTarget,
                plan.Services.Select(service => service.Name),
                plan.PrimaryKey.Select(field => field.Name),
                plan.ListFilters.SelectMany(FilterVariableNames),
                includeBusinessComponentParameters) ||
            (includeBusinessComponentParameters &&
             ApiPlanServiceSourceContract.MatchesB079(
                 source,
                 plan.ApiName,
                 plan.TransactionName,
                 plan.ModuleTarget,
                 plan.Services.Select(service => service.Name),
                 plan.PrimaryKey.Select(field => field.Name),
                 plan.ListFilters.SelectMany(FilterVariableNames),
                 hasListContract: true) ||
             ApiPlanServiceSourceContract.MatchesB079InternalErrorOnly(
                 source,
                 plan.ApiName,
                 plan.TransactionName,
                 plan.ModuleTarget,
                 plan.Services.Select(service => service.Name),
                 plan.PrimaryKey.Select(field => field.Name),
                 plan.ListFilters.SelectMany(FilterVariableNames),
                 hasListContract: true) ||
             ApiPlanServiceSourceContract.MatchesPreviousB079SecurityLevelContract(
                 source,
                 plan.ApiName,
                 plan.TransactionName,
                 plan.ModuleTarget,
                 plan.Services.Select(service => service.Name),
                 plan.PrimaryKey.Select(field => field.Name),
                 plan.ListFilters.SelectMany(FilterVariableNames),
                 hasListContract: true) ||
             ApiPlanServiceSourceContract.MatchesPreviousB079RestMethodContract(
                 source,
                 plan.ApiName,
                 plan.TransactionName,
                 plan.ModuleTarget,
                 plan.Services.Select(service => service.Name),
                 plan.PrimaryKey.Select(field => field.Name),
                 plan.ListFilters.SelectMany(FilterVariableNames),
                 hasListContract: true));
    }

    private static Procedure FindListProcedure(KBModel model, ApiPlan plan)
    {
        var name = $"proc{plan.TransactionName}_API_List";
        var matches = ApiPlanScanProbe.Scan("Procedure", "list-find-procedure", () => Procedure.GetAll(model).Where(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)).ToArray());
        if (matches.Length != 1 || !ApiPlanOwnedObjectDescription.IsOwnedProcedure(matches.Single().Description, name))
            throw new InvalidOperationException($"B070 bloqueado: Procedure propria '{name}' nao foi reencontrada com seguranca. Gere as Procedures pelo Wizard antes. Nenhuma alteracao foi feita.");
        return matches.Single();
    }

    private static API FindApi(KBModel model, ApiPlanKbObjectNameIndex kbIndex, ApiPlan plan, bool allowIntentionalContractRefresh = false)
    {
        var matches = API.GetAll(model).Where(item => string.Equals(item.Name, plan.ApiName, StringComparison.OrdinalIgnoreCase)).ToArray();
        var owned = matches.Length == 1 &&
            (allowIntentionalContractRefresh
                ? ApiPlanApiObjectWriter.IsOwnedApiObjectForIntentionalWrite(model, kbIndex, plan, matches.Single())
                : ApiPlanApiObjectWriter.IsOwnedApiObject(model, kbIndex, plan, matches.Single()));
        if (!owned)
            throw new InvalidOperationException($"B070 bloqueado: API Object proprio '{plan.ApiName}' nao foi reencontrado com seguranca. Gere o API Object pelo Wizard antes. Nenhuma alteracao foi feita.");
        return matches.Single();
    }

    private static void EnsureProcedure(
        ApiPlanKbObjectNameIndex kbIndex,
        Procedure procedure,
        ApiPlan plan,
        string source,
        string rules,
        IReadOnlyList<VariableSpec> variables,
        bool allowIntentionalContractRefresh = false)
    {
        // Sync reconstrói Source/Rules/variáveis de propósito a partir do novo ApiPlan.
        // Ownership já foi comprovada por FindListProcedure (nome + Description).
        if (allowIntentionalContractRefresh)
        {
            return;
        }

        var currentSource = NormalizeForComparison(procedure.ProcedurePart.Source);
        var skeleton = Skeleton();
        var previousGeneratedSkeleton = PreviousGeneratedSkeleton();
        var legacySkeleton = LegacySkeleton();
        var legacySource = NormalizeForComparison(CreateLegacyListSource(plan));
        var previousB070Source = NormalizeForComparison(CreatePreviousB070ListSource(plan));
        var previousB077Source = NormalizeForComparison(CreatePreviousB077ListSource(plan));
        var previousConditionalB077Source = NormalizeForComparison(CreatePreviousConditionalB077ListSource(plan));
        var manualB077Source = NormalizeForComparison(CreateManualB077ListSource(plan));
        var invalidB077Source = NormalizeForComparison(CreateInvalidB077ListSource(plan));
        if (!ApiPlanListProcedureReencounterPolicy.IsSourceAllowed(
            currentSource,
            source,
            new[]
            {
                skeleton,
                previousGeneratedSkeleton,
                legacySkeleton,
                invalidB077Source,
                manualB077Source,
                previousConditionalB077Source,
                previousB077Source,
                previousB070Source,
                legacySource,
            }))
        {
            throw new InvalidOperationException($"B070 bloqueado: Procedure propria '{procedure.Name}' possui Source divergente da geracao B050/B070. Nenhuma alteracao foi feita.");
        }

        var currentRules = NormalizeForComparison(procedure.Rules.Source);
        var legacyRules = NormalizeForComparison(CreateLegacyListRules(plan));
        var previousB070Rules = NormalizeForComparison(CreatePreviousB070ListRules(plan));
        if (!ApiPlanListProcedureReencounterPolicy.IsRulesAllowed(currentRules, rules, legacyRules, new[] { previousB070Rules }))
        {
            throw new InvalidOperationException($"B070 bloqueado: Procedure propria '{procedure.Name}' possui Rules divergentes da geracao B070. Nenhuma alteracao foi feita.");
        }

        var currentVariables = procedure.Variables.Variables.Where(variable => !variable.IsStandard).Select(variable => variable.Name).ToArray();
        var variablesAllowed = currentVariables.Length == 0 ||
            ApiPlanListProcedureReencounterPolicy.AreVariablesAllowed(
                true,
                HasExpectedVariables(procedure.Model, kbIndex, procedure, variables),
                HasExpectedVariables(procedure.Model, kbIndex, procedure, PreviousConditionalB077ProcedureVariableSpecs(plan)),
                HasExpectedVariables(procedure.Model, kbIndex, procedure, InvalidB077ProcedureVariableSpecs(plan)),
                HasExpectedVariables(procedure.Model, kbIndex, procedure, PreviousB070ProcedureVariableSpecs(plan)),
                HasExpectedVariables(procedure.Model, kbIndex, procedure, LegacyProcedureVariableSpecs(plan)));
        if (!variablesAllowed)
        {
            throw new InvalidOperationException($"B070 bloqueado: Procedure propria '{procedure.Name}' possui variaveis divergentes da geracao B070. Nenhuma alteracao foi feita.");
        }
    }

    private static void EnsureApi(KBModel model, ApiPlanKbObjectNameIndex kbIndex, API api, ApiPlan plan)
    {
        if (!ApiPlanBusinessComponentWriter.IsManagedApiObject(model, kbIndex, plan, api))
        {
            throw new InvalidOperationException($"B070 bloqueado: API Object proprio '{api.Name}' possui fonte ou variaveis divergentes da geracao B054/B055/B070. Nenhuma alteracao foi feita.");
        }
    }

    /// <summary>
    /// Emissão atual de Source List para a linha de base offline da Fase 0.
    /// </summary>
    internal static string CreateCurrentListSource(ApiPlan plan) => CreateListSource(plan);

    private static string CreateListSource(ApiPlan plan)
    {
        return CreateListSource(plan, includeParameterCopy: true, initializeAppliedFilters: true, useAppliedFiltersVariable: true, attachAppliedFiltersImmediately: true, assignAppliedFiltersThroughResponse: false, trackAppliedFilters: false, useExplicitErrors: true);
    }

    private static string CreateLegacyListSource(ApiPlan plan)
    {
        return CreateListSource(plan, includeParameterCopy: false, initializeAppliedFilters: false, useExplicitErrors: false);
    }

    private static string CreatePreviousB070ListSource(ApiPlan plan)
    {
        return CreateListSource(plan, includeParameterCopy: true, initializeAppliedFilters: false, useExplicitErrors: false);
    }

    private static string CreateInvalidB077ListSource(ApiPlan plan)
    {
        return CreateListSource(plan, includeParameterCopy: true, initializeAppliedFilters: true, useAppliedFiltersVariable: false, assignAppliedFiltersThroughResponse: true, trackAppliedFilters: false, useExplicitErrors: false);
    }

    private static string CreatePreviousB077ListSource(ApiPlan plan)
    {
        return CreateListSource(plan, includeParameterCopy: true, initializeAppliedFilters: true, useAppliedFiltersVariable: true, attachAppliedFiltersImmediately: true, assignAppliedFiltersThroughResponse: true, trackAppliedFilters: false, useExplicitErrors: false);
    }

    private static string CreatePreviousConditionalB077ListSource(ApiPlan plan)
    {
        return CreateListSource(plan, includeParameterCopy: true, initializeAppliedFilters: true, useAppliedFiltersVariable: true, assignAppliedFiltersThroughResponse: false, trackAppliedFilters: true, useExplicitErrors: false);
    }

    private static string CreateManualB077ListSource(ApiPlan plan)
    {
        return CreateListSource(plan, includeParameterCopy: true, initializeAppliedFilters: true, useAppliedFiltersVariable: true, assignAppliedFiltersThroughResponse: false, trackAppliedFilters: true, commentConditionalAppliedFiltersAttachment: true, useExplicitErrors: false);
    }

    private static string CreateListSource(
        ApiPlan plan,
        bool includeParameterCopy,
        bool initializeAppliedFilters,
        bool useAppliedFiltersVariable = true,
        bool attachAppliedFiltersImmediately = false,
        bool assignAppliedFiltersThroughResponse = false,
        bool trackAppliedFilters = true,
        bool commentConditionalAppliedFiltersAttachment = false,
        bool useExplicitErrors = false)
    {
        var lines = new List<string>();
        if (useExplicitErrors)
        {
            // B120 — outs flat (Items/Pagination/AppliedFilters/ErrorResponse). Sem envelope ListResponse.
            lines.Add("&RestStatusCode = 200");
            lines.Add("&Pagination = new()");
            if (initializeAppliedFilters && useAppliedFiltersVariable)
            {
                lines.Add("&AppliedFilters = new()");
            }

            if (includeParameterCopy)
            {
                lines.Add($"&{PageVariableName} = &{PageParameterName}");
                lines.Add($"&{PageSizeVariableName} = &{PageSizeParameterName}");
            }

            lines.AddRange(new[]
            {
                $"If &{PageVariableName}.IsEmpty()",
                $"    &{PageVariableName} = 1",
                "EndIf",
                $"If &{PageSizeVariableName}.IsEmpty()",
                $"    &{PageSizeVariableName} = {plan.DefaultPageSize}",
                "EndIf",
            });

            lines.AddRange(InvalidRequestCondition(
                $"If &{PageVariableName} < 1",
                useExplicitErrors,
                "page must be greater than or equal to 1"));
            lines.AddRange(InvalidRequestCondition(
                $"If &{PageSizeVariableName} < 1",
                useExplicitErrors,
                "pageSize must be greater than or equal to 1"));
            lines.AddRange(InvalidRequestCondition(
                $"If &{PageSizeVariableName} > {plan.MaximumPageSize}",
                useExplicitErrors,
                "pageSize exceeds the configured maximum"));

            lines.AddRange(ValidateRanges(plan, useExplicitErrors));
            lines.Add($"&FirstRecord = ((&{PageVariableName} - 1) * &{PageSizeVariableName}) + 1");
            lines.Add($"&LastRecord = &{PageVariableName} * &{PageSizeVariableName}");
            lines.Add("&TotalCount = 0");
            lines.AddRange(AssignAppliedFilters(plan, assignThroughResponse: false, trackAppliedFilters: false));

            lines.Add("For each");
            var flatOrder = ResolveDeterministicOrder(plan);
            if (flatOrder.Count > 0)
            {
                lines.Add("    order " + string.Join(", ", flatOrder.Select(FormatOrderPart)));
            }

            lines.AddRange(FilterWhereClauses(plan));
            lines.Add("    &TotalCount += 1");
            lines.Add("    If &TotalCount >= &FirstRecord and &TotalCount <= &LastRecord");
            lines.Add("        &Item = new()");
            lines.AddRange(plan.ResponseFields.Select(field => $"        &Item.{field.Name} = {field.Name}"));
            foreach (var count in ResolveListCountAssignments(plan))
            {
                lines.Add($"        &Item.{count.MemberName} = count({count.AggregateAttributeName})");
            }

            lines.Add("        &Items.Add(&Item)");
            lines.Add("    EndIf");
            lines.Add("EndFor");
            lines.Add($"&Pagination.Page = &{PageVariableName}");
            lines.Add($"&Pagination.PageSize = &{PageSizeVariableName}");
            lines.Add("&Pagination.TotalCount = &TotalCount");
            lines.Add("If &TotalCount = 0");
            lines.Add("    &Pagination.TotalPages = 0");
            lines.Add("Else");
            lines.Add($"    &Pagination.TotalPages = Int((&TotalCount + &{PageSizeVariableName} - 1) / &{PageSizeVariableName})");
            lines.Add("EndIf");
            return string.Join(Environment.NewLine, lines);
        }

        lines.Add("&ListResponse = new()");
        if (initializeAppliedFilters)
        {
            if (useAppliedFiltersVariable)
            {
                lines.Add("&AppliedFilters = new()");
                if (attachAppliedFiltersImmediately)
                {
                    lines.Add("&ListResponse.AppliedFilters = &AppliedFilters");
                }

                if (trackAppliedFilters)
                {
                    lines.Add("&AppliedFiltersWereApplied = 0");
                }
            }
            else
            {
                lines.Add("&ListResponse.AppliedFilters = new()");
            }
        }

        if (includeParameterCopy)
        {
            lines.Add($"&{PageVariableName} = &{PageParameterName}");
            lines.Add($"&{PageSizeVariableName} = &{PageSizeParameterName}");
        }

        lines.AddRange(new[]
        {
            $"If &{PageVariableName}.IsEmpty()",
            $"    &{PageVariableName} = 1",
            "EndIf",
            $"If &{PageSizeVariableName}.IsEmpty()",
            $"    &{PageSizeVariableName} = {plan.DefaultPageSize}",
            "EndIf",
        });

        lines.AddRange(InvalidRequestCondition(
            $"If &{PageVariableName} < 1",
            useExplicitErrors,
            "page must be greater than or equal to 1"));
        lines.AddRange(InvalidRequestCondition(
            $"If &{PageSizeVariableName} < 1",
            useExplicitErrors,
            "pageSize must be greater than or equal to 1"));
        lines.AddRange(InvalidRequestCondition(
            $"If &{PageSizeVariableName} > {plan.MaximumPageSize}",
            useExplicitErrors,
            "pageSize exceeds the configured maximum"));

        lines.AddRange(ValidateRanges(plan, useExplicitErrors));
        lines.Add($"&FirstRecord = ((&{PageVariableName} - 1) * &{PageSizeVariableName}) + 1");
        lines.Add($"&LastRecord = &{PageVariableName} * &{PageSizeVariableName}");
        lines.Add("&TotalCount = 0");
        lines.AddRange(AssignAppliedFilters(plan, assignAppliedFiltersThroughResponse, trackAppliedFilters));
        if (initializeAppliedFilters && useAppliedFiltersVariable && trackAppliedFilters && !attachAppliedFiltersImmediately)
        {
            lines.Add((commentConditionalAppliedFiltersAttachment ? "//" : string.Empty) + "If &AppliedFiltersWereApplied = 1");
            lines.Add("    &ListResponse.AppliedFilters = &AppliedFilters");
            lines.Add((commentConditionalAppliedFiltersAttachment ? "//" : string.Empty) + "EndIf");
        }

        lines.Add("For each");
        var order = ResolveDeterministicOrder(plan);
        if (order.Count > 0)
        {
            lines.Add("    order " + string.Join(", ", order.Select(FormatOrderPart)));
        }

        lines.AddRange(FilterWhereClauses(plan));
        lines.Add("    &TotalCount += 1");
        lines.Add("    If &TotalCount >= &FirstRecord and &TotalCount <= &LastRecord");
        lines.Add("        &Item = new()");
        lines.AddRange(plan.ResponseFields.Select(field => $"        &Item.{field.Name} = {field.Name}"));
        foreach (var count in ResolveListCountAssignments(plan))
        {
            lines.Add($"        &Item.{count.MemberName} = count({count.AggregateAttributeName})");
        }

        lines.Add("        &ListResponse.Items.Add(&Item)");
        lines.Add("    EndIf");
        lines.Add("EndFor");
        lines.Add($"&ListResponse.Pagination.Page = &{PageVariableName}");
        lines.Add($"&ListResponse.Pagination.PageSize = &{PageSizeVariableName}");
        lines.Add("&ListResponse.Pagination.TotalCount = &TotalCount");
        lines.Add("If &TotalCount = 0");
        lines.Add("    &ListResponse.Pagination.TotalPages = 0");
        lines.Add("Else");
        lines.Add($"    &ListResponse.Pagination.TotalPages = Int((&TotalCount + &{PageSizeVariableName} - 1) / &{PageSizeVariableName})");
        lines.Add("EndIf");
        return string.Join(Environment.NewLine, lines);
    }

    private static IReadOnlyList<ApiPlanListCountMember> ResolveListCountAssignments(ApiPlan plan)
    {
        if (!ApiPlanSdtHierarchicalNaming.HasSelectedSublevels(plan))
        {
            return Array.Empty<ApiPlanListCountMember>();
        }

        return ApiPlanListHierarchicalContractBuilder.Create(plan).Counts;
    }

    internal static string ResolveListItemSdtName(ApiPlan plan)
    {
        if (!ApiPlanSdtHierarchicalNaming.HasSelectedSublevels(plan))
        {
            return plan.ResponseSdtName;
        }

        var contract = ApiPlanListHierarchicalContractBuilder.Create(plan);
        if (!contract.HasListResponseItem)
        {
            throw new InvalidOperationException("List hierarquico bloqueado: ListResponse_Item ausente no contrato. Nenhuma alteracao foi feita.");
        }

        return contract.ListResponseItemSdtName;
    }

    private static IEnumerable<string> ValidateRanges(ApiPlan plan, bool useExplicitErrors)
    {
        foreach (var filter in plan.ListFilters.Where(item => item.UsesRange || item.UsesPeriod))
        {
            var first = FilterVariableName(filter, filter.UsesPeriod ? "From" : "Min");
            var second = FilterVariableName(filter, filter.UsesPeriod ? "To" : "Max");
            yield return $"If not &{first}.IsEmpty() and not &{second}.IsEmpty() and &{first} > &{second}";
            if (useExplicitErrors)
            {
                yield return "    &RestStatusCode = 400";
                yield return "    &ErrorResponse = new()";
                yield return "    &ErrorResponse.Code = !\"invalid_request\"";
                yield return "    &ErrorResponse.Message = !\"filter minimum is greater than maximum\"";
            }
            else
            {
                yield return "    msg(!\"invalid_request: filter minimum is greater than maximum\", status)";
            }

            yield return "    return";
            yield return "EndIf";
        }
    }

    private static IEnumerable<string> InvalidRequestCondition(string condition, bool useExplicitErrors, string message)
    {
        yield return condition;
        if (useExplicitErrors)
        {
            yield return "    &RestStatusCode = 400";
            yield return "    &ErrorResponse = new()";
            yield return "    &ErrorResponse.Code = !\"invalid_request\"";
            yield return $"    &ErrorResponse.Message = !\"{message}\"";
        }
        else
        {
            yield return $"    msg(!\"invalid_request: {message}\", status)";
        }

        yield return "    return";
        yield return "EndIf";
    }

    private static IEnumerable<string> AssignAppliedFilters(ApiPlan plan, bool assignThroughResponse, bool trackAppliedFilters)
    {
        foreach (var filter in plan.ListFilters.Where(item => !item.Field.IsSensitive))
        {
            foreach (var variable in FilterVariableNames(filter))
            {
                yield return $"If not &{variable}.IsEmpty()";
                yield return assignThroughResponse
                    ? $"    &ListResponse.AppliedFilters.{variable} = &{variable}"
                    : $"    &AppliedFilters.{variable} = &{variable}";
                if (trackAppliedFilters)
                {
                    yield return "    &AppliedFiltersWereApplied = 1";
                }

                yield return "EndIf";
            }
        }
    }

    private static IEnumerable<string> FilterWhereClauses(ApiPlan plan)
    {
        foreach (var filter in plan.ListFilters)
        {
            if (filter.UsesPeriod)
            {
                var from = FilterVariableName(filter, "From");
                var to = FilterVariableName(filter, "To");
                yield return $"    where {filter.Field.Name} >= &{from} when not &{from}.IsEmpty()";
                yield return $"    where {filter.Field.Name} <= &{to} when not &{to}.IsEmpty()";
                continue;
            }

            if (filter.UsesRange)
            {
                var min = FilterVariableName(filter, "Min");
                var max = FilterVariableName(filter, "Max");
                yield return $"    where {filter.Field.Name} >= &{min} when not &{min}.IsEmpty()";
                yield return $"    where {filter.Field.Name} <= &{max} when not &{max}.IsEmpty()";
                continue;
            }

            var variable = filter.Field.Name;
            if (string.Equals(filter.FilterOperator, "Contem", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(filter.FilterOperator, "Contém", StringComparison.OrdinalIgnoreCase))
            {
                yield return $"    where {filter.Field.Name} like !\"%\" + &{variable}.Trim() + !\"%\" when not &{variable}.IsEmpty()";
            }
            else if (string.Equals(filter.FilterOperator, "ComecaCom", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(filter.FilterOperator, "Começa com", StringComparison.OrdinalIgnoreCase))
            {
                yield return $"    where {filter.Field.Name} like &{variable}.Trim() + !\"%\" when not &{variable}.IsEmpty()";
            }
            else
            {
                yield return $"    where {filter.Field.Name} = &{variable} when not &{variable}.IsEmpty()";
            }
        }
    }

    private static IReadOnlyList<ApiPlanStaticOrder> ResolveDeterministicOrder(ApiPlan plan)
    {
        var ordered = plan.StaticOrder.OrderBy(item => item.Order).ToList();
        foreach (var key in plan.PrimaryKey.OrderBy(item => item.Order))
        {
            if (ordered.All(item => !string.Equals(item.AttributeName, key.Name, StringComparison.OrdinalIgnoreCase)))
            {
                ordered.Add(new ApiPlanStaticOrder(ordered.Count + 1, key.Name, "ASC"));
            }
        }

        return ordered;
    }

    private static string FormatOrderPart(ApiPlanStaticOrder order)
    {
        return string.Equals(order.Direction, "DESC", StringComparison.OrdinalIgnoreCase)
            ? "(" + order.AttributeName + ")"
            : order.AttributeName;
    }

    private static string CreateListRules(ApiPlan plan)
    {
        var parameters = new List<string> { $"in:&{PageParameterName}", $"in:&{PageSizeParameterName}" };
        parameters.AddRange(plan.ListFilters.SelectMany(FilterVariableNames).Select(name => "in:&" + name));
        parameters.AddRange(new[] { "out:&Items", "out:&Pagination", "out:&AppliedFilters", "out:&ErrorResponse", "out:&RestStatusCode" });
        return "parm(" + string.Join(", ", parameters) + ");";
    }

    private static string CreateLegacyListRules(ApiPlan plan)
    {
        var parameters = new List<string> { $"in:&{PageVariableName}", $"in:&{PageSizeVariableName}" };
        parameters.AddRange(plan.ListFilters.SelectMany(FilterVariableNames).Select(name => "in:&" + name));
        parameters.Add("out:&ListResponse");
        return "parm(" + string.Join(", ", parameters) + ");";
    }

    private static string CreatePreviousB070ListRules(ApiPlan plan)
    {
        var parameters = new List<string> { $"in:&{PageParameterName}", $"in:&{PageSizeParameterName}" };
        parameters.AddRange(plan.ListFilters.SelectMany(FilterVariableNames).Select(name => "in:&" + name));
        parameters.Add("out:&ListResponse");
        return "parm(" + string.Join(", ", parameters) + ");";
    }

    internal static string CreateB070ServiceGroupSource(ApiPlan plan, bool includeBusinessComponentParameters)
    {
        return CreateB070ServiceGroupSource(plan, includeBusinessComponentParameters, exposeErrorResponse: true);
    }

    internal static string CreateB070InternalErrorOnlyServiceGroupSource(ApiPlan plan, bool includeBusinessComponentParameters)
    {
        return CreateB070ServiceGroupSource(plan, includeBusinessComponentParameters, exposeErrorResponse: false);
    }

    private static string CreateB070ServiceGroupSource(ApiPlan plan, bool includeBusinessComponentParameters, bool exposeErrorResponse)
    {
        var services = plan.Services.Select(service => ServiceSource(plan, service.Name, includeBusinessComponentParameters, exposeErrorResponse));
        return $"{plan.ApiName}{Environment.NewLine}{{{Environment.NewLine}{string.Join(Environment.NewLine + Environment.NewLine, services)}{Environment.NewLine}}}";
    }

    private static string ServiceSource(ApiPlan plan, string service, bool includeBusinessComponentParameters, bool exposeErrorResponse)
    {
        var procedure = ExpectedProcedureReference(plan, $"proc{plan.TransactionName}_API_{service}");
        var annotation = ServiceAnnotations(plan, service);
        if (string.Equals(service, "List", StringComparison.OrdinalIgnoreCase))
        {
            var parameters = new List<string> { $"in: &{PageVariableName}", $"in: &{PageSizeVariableName}" };
            parameters.AddRange(plan.ListFilters.SelectMany(FilterVariableNames).Select(name => "in: &" + name));
            parameters.Add("out: &Items");
            parameters.Add("out: &Pagination");
            parameters.Add("out: &AppliedFilters");
            if (exposeErrorResponse)
            {
                parameters.Add("out: &ErrorResponse");
            }

            var arguments = new List<string> { $"&{PageVariableName}", $"&{PageSizeVariableName}" };
            arguments.AddRange(plan.ListFilters.SelectMany(FilterVariableNames).Select(name => "&" + name));
            arguments.Add("&Items");
            arguments.Add("&Pagination");
            arguments.Add("&AppliedFilters");
            if (exposeErrorResponse)
            {
                arguments.AddRange(new[] { "&ErrorResponse", "&RestStatusCode" });
            }

            return annotation + $"    List({string.Join(", ", parameters)}){Environment.NewLine}        => {procedure}({string.Join(", ", arguments)});";
        }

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

    private static IReadOnlyList<VariableSpec> ProcedureVariableSpecs(ApiPlan plan)
    {
        var variables = new List<VariableSpec>
        {
            new(PageParameterName, "Numeric(9.0)"),
            new(PageSizeParameterName, "Numeric(9.0)"),
            new(PageVariableName, "Numeric(9.0)"),
            new(PageSizeVariableName, "Numeric(9.0)"),
            new("Items", ResolveListItemSdtName(plan), isCollection: true),
            new("Pagination", "sdt_API_Pagination"),
            new("AppliedFilters", plan.ListFiltersSdtName),
            new("ErrorResponse", "sdt_API_ErrorResponse"),
            new("RestStatusCode", "Numeric(3.0)"),
            new("Item", ResolveListItemSdtName(plan)),
            new("FirstRecord", "Numeric(18.0)"),
            new("LastRecord", "Numeric(18.0)"),
            new("TotalCount", "Numeric(18.0)"),
        };
        variables.AddRange(plan.ListFilters.SelectMany(FilterVariableSpecs));
        return CoalesceVariableSpecs(variables);
    }

    private static IReadOnlyList<VariableSpec> PreviousConditionalB077ProcedureVariableSpecs(ApiPlan plan)
    {
        var variables = new List<VariableSpec>
        {
            new(PageParameterName, "Numeric(9.0)"),
            new(PageSizeParameterName, "Numeric(9.0)"),
            new(PageVariableName, "Numeric(9.0)"),
            new(PageSizeVariableName, "Numeric(9.0)"),
            new("ListResponse", plan.ListResponseSdtName),
            new("AppliedFilters", plan.ListFiltersSdtName),
            new("AppliedFiltersWereApplied", "Numeric(1.0)"),
            new("Item", plan.ResponseSdtName),
            new("FirstRecord", "Numeric(18.0)"),
            new("LastRecord", "Numeric(18.0)"),
            new("TotalCount", "Numeric(18.0)"),
        };
        variables.AddRange(plan.ListFilters.SelectMany(FilterVariableSpecs));
        return CoalesceVariableSpecs(variables);
    }

    private static IReadOnlyList<VariableSpec> InvalidB077ProcedureVariableSpecs(ApiPlan plan)
    {
        var variables = new List<VariableSpec>
        {
            new(PageParameterName, "Numeric(9.0)"),
            new(PageSizeParameterName, "Numeric(9.0)"),
            new(PageVariableName, "Numeric(9.0)"),
            new(PageSizeVariableName, "Numeric(9.0)"),
            new("ListResponse", plan.ListResponseSdtName),
            new("AppliedFilters", plan.ListFiltersSdtName),
            new("Item", plan.ResponseSdtName),
            new("FirstRecord", "Numeric(18.0)"),
            new("LastRecord", "Numeric(18.0)"),
            new("TotalCount", "Numeric(18.0)"),
        };
        variables.AddRange(plan.ListFilters.SelectMany(FilterVariableSpecs));
        return CoalesceVariableSpecs(variables);
    }

    private static IReadOnlyList<VariableSpec> PreviousB070ProcedureVariableSpecs(ApiPlan plan)
    {
        var variables = new List<VariableSpec>
        {
            new(PageParameterName, "Numeric(9.0)"),
            new(PageSizeParameterName, "Numeric(9.0)"),
            new(PageVariableName, "Numeric(9.0)"),
            new(PageSizeVariableName, "Numeric(9.0)"),
            new("ListResponse", plan.ListResponseSdtName),
            new("Item", plan.ResponseSdtName),
            new("FirstRecord", "Numeric(18.0)"),
            new("LastRecord", "Numeric(18.0)"),
            new("TotalCount", "Numeric(18.0)"),
        };
        variables.AddRange(plan.ListFilters.SelectMany(FilterVariableSpecs));
        return CoalesceVariableSpecs(variables);
    }

    private static IReadOnlyList<VariableSpec> LegacyProcedureVariableSpecs(ApiPlan plan)
    {
        var variables = new List<VariableSpec>
        {
            new(PageVariableName, "Numeric(9.0)"),
            new(PageSizeVariableName, "Numeric(9.0)"),
            new("ListResponse", plan.ListResponseSdtName),
            new("Item", plan.ResponseSdtName),
            new("FirstRecord", "Numeric(18.0)"),
            new("LastRecord", "Numeric(18.0)"),
            new("TotalCount", "Numeric(18.0)"),
        };
        variables.AddRange(plan.ListFilters.SelectMany(FilterVariableSpecs));
        return CoalesceVariableSpecs(variables);
    }

    private static IReadOnlyList<VariableSpec> ApiVariableSpecs(ApiPlan plan, bool includeBusinessComponentParameters)
    {
        var variables = new List<VariableSpec>
        {
            new(PageVariableName, "Numeric(9.0)"),
            new(PageSizeVariableName, "Numeric(9.0)"),
            new("Items", ResolveListItemSdtName(plan), isCollection: true),
            new("Pagination", "sdt_API_Pagination"),
            new("AppliedFilters", plan.ListFiltersSdtName),
            new("ErrorResponse", "sdt_API_ErrorResponse"),
            new("RestStatusCode", "Numeric(3.0)"),
        };
        variables.AddRange(plan.ListFilters.SelectMany(FilterVariableSpecs));
        if (includeBusinessComponentParameters)
        {
            variables.AddRange(plan.PrimaryKey.Select(field => new VariableSpec(field.Name, $"Attribute:{field.Name}")));
            variables.Add(new VariableSpec("GetResponse", plan.ResponseSdtName));
            variables.Add(new VariableSpec("CreateRequest", plan.CreateRequestSdtName, isServiceRequired: true));
            variables.Add(new VariableSpec("CreateResponse", plan.ResponseSdtName));
            variables.Add(new VariableSpec("UpdateRequest", plan.UpdateRequestSdtName, isServiceRequired: true));
            variables.Add(new VariableSpec("UpdateResponse", plan.ResponseSdtName));
            variables.Add(new VariableSpec("ErrorResponse", "sdt_API_ErrorResponse"));
            variables.Add(new VariableSpec("RestStatusCode", "Numeric(3.0)"));
        }

        return CoalesceVariableSpecs(variables);
    }

    /// <summary>
    /// Variáveis do API Object no contrato List com envelope (pré-B120 / alpha.8):
    /// <c>ListResponse</c> + <c>ErrorResponse</c> + <c>RestStatusCode</c>.
    /// Sem BC, esses três já estavam no objeto; o fallback antigo omitia os dois últimos e
    /// falhava o match exato de <see cref="HasExpectedVariables"/>.
    /// </summary>
    private static IReadOnlyList<VariableSpec> PreviousB070ApiVariableSpecs(ApiPlan plan, bool includeBusinessComponentParameters)
    {
        var variables = new List<VariableSpec>
        {
            new(PageVariableName, "Numeric(9.0)"),
            new(PageSizeVariableName, "Numeric(9.0)"),
            new("ListResponse", plan.ListResponseSdtName),
            new("ErrorResponse", "sdt_API_ErrorResponse"),
            new("RestStatusCode", "Numeric(3.0)"),
        };
        variables.AddRange(plan.ListFilters.SelectMany(FilterVariableSpecs));
        if (includeBusinessComponentParameters)
        {
            variables.AddRange(plan.PrimaryKey.Select(field => new VariableSpec(field.Name, $"Attribute:{field.Name}")));
            variables.Add(new VariableSpec("GetResponse", plan.ResponseSdtName));
            variables.Add(new VariableSpec("CreateRequest", plan.CreateRequestSdtName, isServiceRequired: true));
            variables.Add(new VariableSpec("CreateResponse", plan.ResponseSdtName));
            variables.Add(new VariableSpec("UpdateRequest", plan.UpdateRequestSdtName, isServiceRequired: true));
            variables.Add(new VariableSpec("UpdateResponse", plan.ResponseSdtName));
        }

        return CoalesceVariableSpecs(variables);
    }

    /// <summary>
    /// List ainda mais antigo: só <c>ListResponse</c> nas variáveis do API Object (sem
    /// <c>ErrorResponse</c>/<c>RestStatusCode</c>). Mantido para não perder reencontro sem metadata.
    /// </summary>
    private static IReadOnlyList<VariableSpec> LegacyPreviousB070ApiVariableSpecsWithoutListError(ApiPlan plan)
    {
        var variables = new List<VariableSpec>
        {
            new(PageVariableName, "Numeric(9.0)"),
            new(PageSizeVariableName, "Numeric(9.0)"),
            new("ListResponse", plan.ListResponseSdtName),
        };
        variables.AddRange(plan.ListFilters.SelectMany(FilterVariableSpecs));
        return CoalesceVariableSpecs(variables);
    }

    private static IReadOnlyList<VariableSpec> CoalesceVariableSpecs(IEnumerable<VariableSpec> variables)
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
                throw new InvalidOperationException($"B070 bloqueado: variavel '&{variable.Name}' foi planejada com tipos divergentes: '{existing.DataType}' e '{variable.DataType}'. Nenhuma alteracao foi feita.");
            }
        }

        return resolved;
    }

    private static IEnumerable<VariableSpec> FilterVariableSpecs(ApiPlanFilter filter)
    {
        foreach (var name in FilterVariableNames(filter))
        {
            yield return new VariableSpec(name, FilterVariableDataType(filter));
        }
    }

    private static string FilterVariableDataType(ApiPlanFilter filter)
    {
        if (filter.UsesPeriod && string.Equals(filter.Field.DataType, "DateTime", StringComparison.OrdinalIgnoreCase))
        {
            return "Date";
        }

        return $"Attribute:{filter.Field.Name}";
    }

    private static IEnumerable<string> FilterVariableNames(ApiPlanFilter filter)
    {
        if (filter.UsesPeriod)
        {
            yield return FilterVariableName(filter, "From");
            yield return FilterVariableName(filter, "To");
            yield break;
        }

        if (filter.UsesRange)
        {
            yield return FilterVariableName(filter, "Min");
            yield return FilterVariableName(filter, "Max");
            yield break;
        }

        yield return filter.Field.Name;
    }

    private static string FilterVariableName(ApiPlanFilter filter, string suffix) => filter.Field.Name + suffix;

    private static void ValidateGeneratedVariableNames(IEnumerable<VariableSpec> variables)
    {
        foreach (var variable in variables)
        {
            if (IsReservedVariableName(variable.Name))
            {
                throw new InvalidOperationException($"B070 bloqueado: nome de variavel reservado ou interno nao pode ser usado por B070: '&{variable.Name}'. Ajuste o contrato antes de gravar. Nenhuma alteracao foi feita.");
            }
        }
    }

    private static bool IsReservedVariableName(string name)
    {
        var reserved = new[]
        {
            "page",
            "pageSize",
            "pgmname",
            "pgmdesc",
            "context",
            "restMethod",
            "restCode",
            "webSession",
        };

        return reserved.Any(item => string.Equals(item, name, StringComparison.OrdinalIgnoreCase)) ||
            name.StartsWith("Http", StringComparison.OrdinalIgnoreCase);
    }

    private static void ValidateVariableSpecs(KBModel model, ApiPlanKbObjectNameIndex kbIndex, Procedure procedure, IReadOnlyList<VariableSpec> variables)
    {
        var index = 0;
        foreach (var variable in variables)
        {
            var item = new Variable("GOABB070TypeProbe" + index, procedure.Variables);
            if (!TrySetAttributeBasedOn(kbIndex, item, variable.DataType) && !ApiPlanSdkReadRetry.Run("Tipo " + variable.DataType, () => DataType.ParseInto(model, variable.DataType, item)))
                throw new InvalidOperationException($"B070 bloqueado: tipo da variavel '&{variable.Name}' nao foi resolvido antes da escrita: '{variable.DataType}'. Nenhuma alteracao foi feita.");
            index++;
        }
    }

    private static void ValidateVariableSpecs(KBModel model, ApiPlanKbObjectNameIndex kbIndex, API api, IReadOnlyList<VariableSpec> variables)
    {
        var index = 0;
        foreach (var variable in variables)
        {
            var item = new Variable("GOABB070ApiTypeProbe" + index, api.Variables);
            if (!TrySetAttributeBasedOn(kbIndex, item, variable.DataType) && !ApiPlanSdkReadRetry.Run("Tipo " + variable.DataType, () => DataType.ParseInto(model, variable.DataType, item)))
                throw new InvalidOperationException($"B070 bloqueado: tipo da variavel de API '&{variable.Name}' nao foi resolvido antes da escrita: '{variable.DataType}'. Nenhuma alteracao foi feita.");
            index++;
        }
    }

    private static ApiPlanSaveStep CreateProcedureSaveStep(
        KBModel model,
        ApiPlanKbObjectNameIndex kbIndex,
        ApiPlan plan,
        Procedure procedure,
        string source,
        IReadOnlyList<VariableSpec> variables,
        string rules)
    {
        return new ApiPlanSaveStep(
            procedure.Name,
            "Procedure",
            "List",
            // apiGuid é o GUID do API Object a que a Procedure pertence, não o dela própria:
            // é esse vínculo que autoriza exclusão na identidade histórica.
            new CompositeIdentity(procedure.Name, "Procedure", ApiPlanJournalRoles.RequireForProcedureName(procedure.Name, "B070"), procedure.Description, plan.TransactionGuid, plan.PlannedApiGuid ?? Guid.Empty),
            PersistenceFaultPoint.ProcedureSave,
            () => PrepareProcedure(model, kbIndex, procedure, source, variables, rules),
            () => procedure.Save(),
            () => ConfirmProcedure(model, kbIndex, procedure, source, variables, rules));
    }

    private static void PrepareProcedure(
        KBModel model,
        ApiPlanKbObjectNameIndex kbIndex,
        Procedure procedure,
        string source,
        IReadOnlyList<VariableSpec> variables,
        string rules)
    {
        ReplaceVariables(model, kbIndex, procedure, variables);
        procedure.Rules.Source = rules;
        procedure.ProcedurePart.Source = source;
    }

    private static PersistenceConfirmation ConfirmProcedure(
        KBModel model,
        ApiPlanKbObjectNameIndex kbIndex,
        Procedure procedure,
        string source,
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

            if (!string.Equals(NormalizeForComparison(persisted.ProcedurePart.Source), NormalizeForComparison(source), StringComparison.Ordinal) ||
                !string.Equals(NormalizeForComparison(persisted.Rules.Source), NormalizeForComparison(rules), StringComparison.Ordinal) ||
                !HasExpectedVariables(model, kbIndex, persisted, variables))
            {
                return PersistenceConfirmation.Divergent(
                    persisted.Guid.ToString(),
                    $"Procedure '{procedure.Name}' não corresponde ao contrato List planejado.");
            }

            return PersistenceConfirmation.Confirmed(persisted.Guid.ToString());
        }
        catch (Exception exception)
        {
            return PersistenceConfirmation.Unreadable(exception);
        }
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
            "List",
            new GuidIdentity(api.Guid),
            PersistenceFaultPoint.ApiSave,
            () => PrepareApi(model, kbIndex, api, transactionFolder, plan, source, variables),
            () =>
            {
                onApiSaveAttempted?.Invoke();
                api.Save();
                onApiPhysicalSave?.Invoke(api.Guid);
            },
            () => ConfirmApi(model, kbIndex, api, plan, variables, onApiSaveCompleted));
    }

    private static void PrepareApi(
        KBModel model,
        ApiPlanKbObjectNameIndex kbIndex,
        API api,
        Folder transactionFolder,
        ApiPlan plan,
        string source,
        IReadOnlyList<VariableSpec> variables)
    {
        api.Parent = transactionFolder;
        api.ServiceGroupSource.Source = source;
        if (variables.Any(variable => string.Equals(variable.Name, "RestStatusCode", StringComparison.OrdinalIgnoreCase)))
        {
            api.Events.Source = ApiPlanBusinessComponentWriter.CreateB079ApiEventsForPlan(plan);
        }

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

            var persisted = ApiPlanApiObjectWriter.RequirePersistedApiObject(model, api.Guid, api.Name, "B070");

            if (!IsB070ApiObject(model, kbIndex, plan, persisted))
            {
                return PersistenceConfirmation.Divergent(
                    persisted.Guid.ToString(),
                    $"API Object '{api.Name}' não corresponde ao contrato List planejado.");
            }

            onApiSaveCompleted?.Invoke(persisted.Guid);
            return PersistenceConfirmation.Confirmed(persisted.Guid.ToString());
        }
        catch (Exception exception)
        {
            return PersistenceConfirmation.Unreadable(exception);
        }
    }

    private static void ReplaceVariables(KBModel model, ApiPlanKbObjectNameIndex kbIndex, Procedure procedure, IReadOnlyList<VariableSpec> variables)
    {
        foreach (var existing in procedure.Variables.Variables.Where(variable => !variable.IsStandard).ToArray())
        {
            procedure.Variables.Variables.Remove(existing);
        }

        foreach (var variable in variables)
        {
            var item = new Variable(variable.Name, procedure.Variables);
            if (!TrySetAttributeBasedOn(kbIndex, item, variable.DataType) && !ApiPlanSdkReadRetry.Run("Tipo " + variable.DataType, () => DataType.ParseInto(model, variable.DataType, item)))
                throw new InvalidOperationException($"B070 bloqueado: tipo da variavel '&{variable.Name}' nao foi resolvido: '{variable.DataType}'. Nenhuma alteracao foi feita.");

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
            if (!TrySetAttributeBasedOn(kbIndex, item, variable.DataType) && !ApiPlanSdkReadRetry.Run("Tipo " + variable.DataType, () => DataType.ParseInto(model, variable.DataType, item)))
                throw new InvalidOperationException($"B070 bloqueado: tipo da variavel de API '&{variable.Name}' nao foi resolvido: '{variable.DataType}'. Nenhuma alteracao foi feita.");

            item.IsCollection = variable.IsCollection;
            ConfigureServiceRequired(item, variable);
            api.Variables.Variables.Add(item);
        }
    }

    private static void ConfigureServiceRequired(Variable variable, VariableSpec spec)
    {
        if (!spec.IsServiceRequired || !variable.ContainsPropertyDefinition(ApiPlanBusinessComponentWriter.ServiceRequiredPropertyId))
        {
            return;
        }

        variable.SetPropertyValue(ApiPlanBusinessComponentWriter.ServiceRequiredPropertyId, true);
    }

    private static bool HasExpectedVariables(KBModel model, ApiPlanKbObjectNameIndex kbIndex, Procedure procedure, IReadOnlyList<VariableSpec> variables)
    {
        var currentVariables = procedure.Variables.Variables.Where(variable => !variable.IsStandard).Select(variable => variable.Name).ToArray();
        var expectedVariables = new HashSet<string>(variables.Select(variable => variable.Name), StringComparer.OrdinalIgnoreCase);
        return currentVariables.Length == expectedVariables.Count &&
            currentVariables.All(variable => expectedVariables.Contains(variable)) &&
            variables.All(variable => MatchesVariableSpec(model, kbIndex, procedure, variable));
    }

    private static bool HasExpectedVariables(KBModel model, ApiPlanKbObjectNameIndex kbIndex, API api, IReadOnlyList<VariableSpec> variables)
    {
        var currentVariables = api.Variables.Variables.Where(variable => !variable.IsStandard).Select(variable => variable.Name).ToArray();
        var expectedVariables = new HashSet<string>(variables.Select(variable => variable.Name), StringComparer.OrdinalIgnoreCase);
        return currentVariables.Length == expectedVariables.Count &&
            currentVariables.All(variable => expectedVariables.Contains(variable)) &&
            variables.All(variable => MatchesVariableSpec(model, kbIndex, api, variable));
    }

    private static bool MatchesVariableSpec(KBModel model, ApiPlanKbObjectNameIndex kbIndex, Procedure procedure, VariableSpec variable)
    {
        var current = procedure.Variables.GetVariable(variable.Name, false);
        if (current is null) return false;
        var expected = new Variable(variable.Name, procedure.Variables);
        if (!TrySetAttributeBasedOn(kbIndex, expected, variable.DataType) && !ApiPlanSdkReadRetry.Run("Tipo " + variable.DataType, () => DataType.ParseInto(model, variable.DataType, expected))) return false;
        expected.IsCollection = variable.IsCollection;
        return MatchesVariableSpec(current, expected);
    }

    private static bool MatchesVariableSpec(KBModel model, ApiPlanKbObjectNameIndex kbIndex, API api, VariableSpec variable)
    {
        var current = api.Variables.GetVariable(variable.Name, false);
        if (current is null) return false;
        var expected = new Variable(variable.Name, api.Variables);
        if (!TrySetAttributeBasedOn(kbIndex, expected, variable.DataType) && !ApiPlanSdkReadRetry.Run("Tipo " + variable.DataType, () => DataType.ParseInto(model, variable.DataType, expected))) return false;
        expected.IsCollection = variable.IsCollection;
        return MatchesVariableSpec(current, expected);
    }

    private static bool MatchesVariableSpec(Variable current, Variable expected) =>
        current.Type == expected.Type &&
        current.IsCollection == expected.IsCollection &&
        SameKbObject(current.AttributeBasedOn, expected.AttributeBasedOn) &&
        SameKbObject(current.DomainBasedOn, expected.DomainBasedOn) &&
        Equals(current.DomainKey, expected.DomainKey) &&
        SameKbObject(current.KBObject, expected.KBObject);

    private static bool SameKbObject(KBObject? current, KBObject? expected)
    {
        if (current is null || expected is null)
        {
            return current is null && expected is null;
        }

        return current.Guid == expected.Guid && string.Equals(current.Name, expected.Name, StringComparison.OrdinalIgnoreCase);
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
        var attributeName = dataType.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? dataType.Substring(prefix.Length).Trim() : dataType.Trim();
        if (!kbIndex.TryGetSingleAttribute(attributeName, out var attribute))
        {
            throw new InvalidOperationException($"B070 bloqueado: atributo base da variavel '&{variableName}' nao foi reencontrado com seguranca: '{attributeName}'. Nenhuma alteracao foi feita.");
        }

        return attribute;
    }

    private static string ExpectedProcedureReference(ApiPlan plan, string procedure)
    {
        if (string.IsNullOrWhiteSpace(plan.ModuleTarget) || string.Equals(plan.ModuleTarget, "Root Module", StringComparison.Ordinal))
        {
            return procedure;
        }

        return plan.ModuleTarget + "." + procedure;
    }

    private static string DescriptionAnnotation(ApiPlan plan, string service) => $"    [Description(\"{EscapeDescription(ResolveServiceDescription(plan, service))}\")]";

    private static string ServiceAnnotations(ApiPlan plan, string service)
    {
        var servicePlan = ResolveService(plan, service);
        var annotations = new List<string>
        {
            DescriptionAnnotation(plan, service),
        };

        if (!string.Equals(servicePlan.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
        {
            annotations.Add($"    [RestMethod({servicePlan.HttpMethod.Trim().ToUpperInvariant()})]");
        }

        annotations.Add($"    [RestPath(\"{EscapeDescription(servicePlan.RestPath.Trim())}\")]");
        annotations.Add($"    [SecurityLevel({servicePlan.ResolveSecurityLevel(plan.Security.SecurityLevel)})]");
        return string.Join(Environment.NewLine, annotations) + Environment.NewLine;
    }

    private static ApiPlanService ResolveService(ApiPlan plan, string service)
    {
        var matches = plan.Services
            .Where(item => string.Equals(item.Name, service, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (matches.Length != 1)
        {
            throw new InvalidOperationException($"B070 bloqueado: servico '{service}' nao foi reencontrado de forma unica no ApiPlan. Nenhuma alteracao foi feita.");
        }

        return matches[0];
    }

    private static string ResolveServiceDescription(ApiPlan plan, string service)
    {
        var matches = plan.ServiceDescriptions.Where(item => string.Equals(item.ServiceName, service, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (matches.Length != 1)
            throw new InvalidOperationException($"B070 bloqueado: descricao do servico '{service}' nao foi reencontrada de forma unica no ApiPlan. Nenhuma alteracao foi feita.");
        var description = matches[0].Description?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(description) || string.Equals(description, ApiPlan.UnresolvedB056ServiceDescription, StringComparison.Ordinal))
            throw new InvalidOperationException($"B070 bloqueado: descricao do servico '{service}' nao esta resolvida no ApiPlan. Nenhuma alteracao foi feita.");
        if (description.IndexOfAny(new[] { '\r', '\n' }) >= 0)
            throw new InvalidOperationException($"B070 bloqueado: descricao do servico '{service}' contem quebra de linha. Nenhuma alteracao foi feita.");
        return description;
    }

    private static string EscapeDescription(string description) => description.Replace("\\", "\\\\").Replace("\"", "\\\"");
    private static string NormalizeForComparison(string? value) => (value ?? string.Empty).Replace("\r\n", "\n").Replace("\r", "\n").Trim();

    private static bool HasService(ApiPlan plan, string name) => plan.Services.Any(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
    private static string Skeleton() => "// Genexus Open API Builder: Procedure skeleton for List.";

    private static string PreviousGeneratedSkeleton() => "// Genexus Open API Builder: Procedure skeleton for List." + Environment.NewLine + "msg(!\"Genexus Open API Builder List skeleton.\", status)";

    private static string LegacySkeleton() => "// Genexus Open API Builder B050: Procedure skeleton for List. REST behavior remains pending Sprint 6." + Environment.NewLine + "msg(!\"Genexus Open API Builder B050 List skeleton. REST behavior pending Sprint 6.\", status)";
}

internal sealed class ApiPlanListProcedureWriteResult
{
    public ApiPlanListProcedureWriteResult(
        Guid listProcedureGuid,
        Guid apiObjectGuid,
        int filters,
        int orderParts,
        int defaultPageSize,
        int maximumPageSize,
        string? removedOrphanListResponseSdtName = null)
    {
        ListProcedureGuid = listProcedureGuid;
        ApiObjectGuid = apiObjectGuid;
        Filters = filters;
        OrderParts = orderParts;
        DefaultPageSize = defaultPageSize;
        MaximumPageSize = maximumPageSize;
        RemovedOrphanListResponseSdtName = removedOrphanListResponseSdtName;
    }

    public Guid ListProcedureGuid { get; }
    public Guid ApiObjectGuid { get; }
    public int Filters { get; }
    public int OrderParts { get; }
    public int DefaultPageSize { get; }
    public int MaximumPageSize { get; }
    public string? RemovedOrphanListResponseSdtName { get; }
}
