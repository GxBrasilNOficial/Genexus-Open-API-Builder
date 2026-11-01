#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Artech.Architecture.Common.Objects;
using Artech.Genexus.Common.Objects;
using GenexusOpenApiBuilder.Extension.Domain;

namespace GenexusOpenApiBuilder.Extension.Diagnostics;

/// <summary>
/// Estado de uma etapa (List ou BC) lido do Source na KB, que é a fonte do espelho do
/// Wizard no reencontro (B108, decisão 4).
/// </summary>
internal enum ApiPlanAppliedStage
{
    /// <summary>Não há API Object próprio para ler.</summary>
    Absent = 0,

    /// <summary>A etapa não está aplicada: o Source está no contrato de esqueleto.</summary>
    Skeleton = 1,

    /// <summary>A etapa está aplicada e é reconhecida como geração da extensão.</summary>
    Applied = 2,

    /// <summary>O Source não casa nem com o esqueleto nem com a geração aplicada.</summary>
    Divergent = 3,
}

internal sealed class ApiPlanAppliedStages
{
    public static readonly ApiPlanAppliedStages Absent = new(ApiPlanAppliedStage.Absent, ApiPlanAppliedStage.Absent, false);

    public ApiPlanAppliedStages(ApiPlanAppliedStage businessComponent, ApiPlanAppliedStage list, bool deleteEndpoint)
    {
        BusinessComponent = businessComponent;
        List = list;
        DeleteEndpoint = deleteEndpoint;
    }

    public ApiPlanAppliedStage BusinessComponent { get; }

    public ApiPlanAppliedStage List { get; }

    /// <summary>O API Object expõe hoje o endpoint Delete (só existe com BC aplicado).</summary>
    public bool DeleteEndpoint { get; }
}

/// <summary>
/// B108: rebaixamento consciente de etapas aplicadas. Todas as escritas são <c>Save</c> de
/// objetos próprios já existentes — nenhuma exclusão, nenhuma mudança no diário. A ordem é a
/// da F1: Procedures rebaixadas primeiro, API Object por último. Sem
/// <see cref="ApiPlan.Retraction"/>, nada aqui é chamado e as travas B054/B070/B055 ficam como
/// estão.
/// </summary>
internal static class ApiPlanRetractionWriter
{
    public const string Stage = "Rebaixamento";

    private static readonly string[] BusinessComponentServices = { "Get", "Create", "Update" };

    public static ApiPlanAppliedStages ReadAppliedStages(KBModel model, ApiPlan plan, ApiPlanKbObjectNameIndex kbIndex)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        if (plan is null) throw new ArgumentNullException(nameof(plan));
        if (kbIndex is null) throw new ArgumentNullException(nameof(kbIndex));

        var api = FindOwnedApi(model, kbIndex, plan);
        if (api is null)
        {
            return ApiPlanAppliedStages.Absent;
        }

        var source = api.ServiceGroupSource.Source ?? string.Empty;
        var listApplied = ApiPlanListProcedureWriter.IsB070ApiObject(model, kbIndex, plan, api);
        // O BC se lê pelas Procedures, não pelas variáveis do API Object: os reconhecedores do
        // API aceitam só as variáveis da geração atual, e uma API de gerador anterior com BC
        // aplicado passava por esqueleto (defeito achado no smoke do B108, 2026-11-01).
        // O estado misto (parte em esqueleto, parte REST) conta como aplicado: nasce de um Apply
        // interrompido no meio do rebaixamento ou de edição à mão, e as duas saídas úteis são
        // reaplicar o REST (Apply comum) ou completar o rebaixamento (desmarcar com confirmação).
        // Travá-lo deixava a API sem saída pelo Wizard (decisão do mantenedor, 2026-11-01).
        var procedureState = ReadBusinessComponentProcedureState(kbIndex, plan);
        var businessComponent = procedureState == ApiPlanAppliedStage.Skeleton
            ? ApiPlanAppliedStage.Skeleton
            : ApiPlanAppliedStage.Applied;

        ApiPlanAppliedStage list;
        if (listApplied)
        {
            list = ApiPlanAppliedStage.Applied;
        }
        else
        {
            var listProcedure = FindOwnedProcedure(kbIndex, plan, "List");
            list = listProcedure is null
                || ApiPlanBusinessComponentWriter.IsProcedureSkeletonSource("B050", "List", listProcedure.ProcedurePart.Source)
                ? ApiPlanAppliedStage.Skeleton
                : ApiPlanAppliedStage.Divergent;
        }

        var deleteEndpoint = businessComponent == ApiPlanAppliedStage.Applied
            && Regex.IsMatch(source, @"\bDelete\s*\(", RegexOptions.IgnoreCase);
        return new ApiPlanAppliedStages(businessComponent, list, deleteEndpoint);
    }

    /// <summary>
    /// Get, Create e Update próprias: todas fora do esqueleto = BC aplicado; todas no esqueleto
    /// (ou ausentes) = esqueleto; mistura = divergente.
    /// </summary>
    internal static ApiPlanAppliedStage ReadBusinessComponentProcedureState(ApiPlanKbObjectNameIndex kbIndex, ApiPlan plan)
    {
        var applied = 0;
        var skeleton = 0;
        foreach (var service in BusinessComponentServices)
        {
            var procedure = FindOwnedProcedure(kbIndex, plan, service);
            if (procedure is null || IsBusinessComponentSkeleton(service, procedure))
            {
                skeleton++;
            }
            else
            {
                applied++;
            }
        }

        return applied == BusinessComponentServices.Length
            ? ApiPlanAppliedStage.Applied
            : skeleton == BusinessComponentServices.Length
                ? ApiPlanAppliedStage.Skeleton
                : ApiPlanAppliedStage.Divergent;
    }

    /// <summary>
    /// Trava do trio sem intenção (smoke do B108, 2026-11-01): um Apply que grava o API Object
    /// sem os parâmetros REST não pode deixar Get, Create ou Update com Source REST, cujo
    /// <c>parm(...)</c> deixaria de casar com a chamada. Só o rebaixamento confirmado leva essas
    /// Procedures ao esqueleto; sem ele, o Apply é recusado antes do primeiro Save.
    /// </summary>
    public static void ThrowIfApiWouldLoseBusinessComponentParameters(
        ApiPlan plan,
        ApiPlanKbObjectNameIndex kbIndex,
        bool applyBusinessComponent,
        bool writesApiObject)
    {
        if (plan is null) throw new ArgumentNullException(nameof(plan));
        if (kbIndex is null) throw new ArgumentNullException(nameof(kbIndex));
        if (applyBusinessComponent || plan.Retraction.BusinessComponent || !writesApiObject)
        {
            return;
        }

        var restProcedures = BusinessComponentServices
            .Select(service => FindOwnedProcedure(kbIndex, plan, service) is { } procedure && !IsBusinessComponentSkeleton(service, procedure) ? procedure.Name : null)
            .Where(name => name is not null)
            .ToArray();
        if (restProcedures.Length > 0)
        {
            throw new InvalidOperationException(
                $"Apply bloqueado: o API Object seria gravado sem os parametros REST, mas as Procedures '{string.Join("', '", restProcedures)}' continuam com o contrato REST. Marque Completar REST via Business Component, ou desmarque essa etapa confirmando o rebaixamento. Nenhuma alteracao foi feita.");
        }
    }

    // Esqueleto exige Source de esqueleto **e** Rules vazias: só o Source em esqueleto, com o
    // parm(...) REST ainda nas Rules, é edição à mão e conta como aplicado (smoke de 2026-11-01).
    private static bool IsBusinessComponentSkeleton(string service, Procedure procedure) =>
        ApiPlanBusinessComponentWriter.IsProcedureSkeletonSource(BusinessComponentBacklog(service), service, procedure.ProcedurePart.Source)
        && string.IsNullOrWhiteSpace(procedure.Rules.Source);

    private static string BusinessComponentBacklog(string service) => service switch
    {
        "Get" => "B051",
        "Create" => "B052",
        _ => "B053",
    };

    /// <summary>
    /// B108, decisão 2: a Procedure do Delete continua na metadata enquanto existir com posse
    /// da API, mesmo sem o endpoint. Só o Delete entra aqui: List, Get, Create e Update são
    /// obrigatórios no plano e já estão em <see cref="ApiPlan.ProcedureNames"/>.
    /// </summary>
    public static IReadOnlyList<string> ResolveRetainedProcedureNames(ApiPlan plan, ApiPlanKbObjectNameIndex? kbIndex)
    {
        if (plan is null) throw new ArgumentNullException(nameof(plan));
        if (kbIndex is null || HasService(plan, "Delete"))
        {
            return Array.Empty<string>();
        }

        var procedure = FindOwnedProcedure(kbIndex, plan, "Delete");
        return procedure is null ? Array.Empty<string>() : new[] { procedure.Name };
    }

    public static IReadOnlyList<string> MetadataProcedureNames(ApiPlan plan, ApiPlanKbObjectNameIndex? kbIndex)
    {
        var retained = ResolveRetainedProcedureNames(plan, kbIndex);
        return retained.Count == 0
            ? plan.ProcedureNames
            : plan.ProcedureNames.Concat(retained.Where(name => !plan.ProcedureNames.Contains(name, StringComparer.OrdinalIgnoreCase))).ToArray();
    }

    /// <summary>
    /// Serviços cujas Procedures voltam a esqueleto nesta execução. List, Get, Create e Update
    /// continuam no plano; o Delete só é rebaixado quando sai do plano.
    /// </summary>
    public static IReadOnlyList<string> ResolveServicesToSkeleton(ApiPlan plan)
    {
        if (plan is null) throw new ArgumentNullException(nameof(plan));
        var services = new List<string>();
        if (plan.Retraction.List)
        {
            services.Add("List");
        }

        if (plan.Retraction.BusinessComponent)
        {
            services.AddRange(BusinessComponentServices);
        }

        if (plan.Retraction.DeleteEndpoint && !HasService(plan, "Delete"))
        {
            services.Add("Delete");
        }

        return services;
    }

    /// <summary>
    /// Preflight da retração, antes do primeiro <c>Save</c>: posse do API Object e de cada
    /// Procedure, e o trio API/Procedure — cada serviço rebaixado tem de ser chamado sem
    /// parâmetros pelo Source final do API Object.
    /// </summary>
    public static ApiPlanRetractionPreparation Preflight(
        KBModel model,
        ApiPlan plan,
        ApiPlanKbObjectNameIndex kbIndex,
        bool businessComponentApplied,
        bool listApplied)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        if (plan is null) throw new ArgumentNullException(nameof(plan));
        if (kbIndex is null) throw new ArgumentNullException(nameof(kbIndex));
        if (!plan.Retraction.Any)
        {
            throw new InvalidOperationException("Rebaixamento solicitado sem intenção confirmada. Nenhuma alteracao foi feita.");
        }

        if (plan.Retraction.BusinessComponent && businessComponentApplied)
        {
            throw new InvalidOperationException("Rebaixamento bloqueado: Completar REST via Business Component foi desmarcado e marcado na mesma execução. Nenhuma alteracao foi feita.");
        }

        if (plan.Retraction.List && listApplied)
        {
            throw new InvalidOperationException("Rebaixamento bloqueado: Completar listagem foi desmarcado e marcado na mesma execução. Nenhuma alteracao foi feita.");
        }

        var api = FindOwnedApi(model, kbIndex, plan)
            ?? throw new InvalidOperationException($"Rebaixamento bloqueado: API Object proprio '{plan.ApiName}' nao foi reencontrado com seguranca. Nenhuma alteracao foi feita.");
        // As Procedures rebaixadas são gravadas antes do writer final. Toda recusa que o writer de
        // BC faria depois tem de acontecer aqui, senão o Apply grava o esqueleto e para no meio
        // (escrita parcial vista no smoke de 2026-11-01, cenário 9).
        if (businessComponentApplied && !ApiPlanBusinessComponentWriter.HasManagedApiEvents(api, plan))
        {
            throw new InvalidOperationException($"Rebaixamento bloqueado: API Object proprio '{api.Name}' possui Events divergentes da geracao REST runtime. Nenhuma alteracao foi feita.");
        }
        var procedures = new List<(string Service, Procedure Procedure)>();
        foreach (var service in ResolveServicesToSkeleton(plan))
        {
            var procedure = FindOwnedProcedure(kbIndex, plan, service);
            if (procedure is null)
            {
                if (string.Equals(service, "Delete", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                throw new InvalidOperationException($"Rebaixamento bloqueado: Procedure propria 'proc{plan.TransactionName}_API_{service}' nao foi reencontrada com seguranca. Nenhuma alteracao foi feita.");
            }

            procedures.Add((service, procedure));
        }

        var finalApiByRetraction = !businessComponentApplied && !listApplied;
        var finalSource = finalApiByRetraction
            ? ApiPlanBusinessComponentWriter.CreateB054ServiceGroupSource(plan)
            : listApplied
                ? ApiPlanListProcedureWriter.CreateB070ServiceGroupSource(plan, includeBusinessComponentParameters: businessComponentApplied)
                : ApiPlanBusinessComponentWriter.CreateB055ServiceGroupSource(plan);
        ValidateTrio(plan, procedures.Select(item => item.Service).Where(service => HasService(plan, service)), finalSource);
        return new ApiPlanRetractionPreparation(api, procedures, finalApiByRetraction);
    }

    /// <summary>
    /// O esqueleto tem Rules vazias e nenhuma variável: um serviço rebaixado só fecha o trio se
    /// o API Object o chamar sem argumentos.
    /// </summary>
    internal static void ValidateTrio(ApiPlan plan, IEnumerable<string> skeletonServices, string finalApiSource)
    {
        foreach (var service in skeletonServices)
        {
            var procedureName = $"proc{plan.TransactionName}_API_{service}";
            var pattern = @"\b" + Regex.Escape(procedureName) + @"\s*\(\s*\)\s*;";
            if (!Regex.IsMatch(finalApiSource ?? string.Empty, pattern, RegexOptions.IgnoreCase))
            {
                throw new InvalidOperationException($"Rebaixamento bloqueado: o Source final do API Object chamaria '{procedureName}' com parametros, mas a Procedure sera rebaixada a esqueleto sem parm(). Nenhuma alteracao foi feita.");
            }
        }
    }

    /// <summary>Rebaixa as Procedures pelo executor único da F2.</summary>
    public static void ExecuteProcedures(ApiPlan plan, ApiPlanRetractionPreparation preparation, ApiPlanBusyProgressSession? progress)
    {
        if (plan is null) throw new ArgumentNullException(nameof(plan));
        if (preparation is null) throw new ArgumentNullException(nameof(preparation));
        var saveSteps = preparation.Procedures
            .Select(item => CreateProcedureStep(plan, item.Service, item.Procedure))
            .ToArray();
        ApiPlanSaveStepExecutor.Execute(saveSteps, progress, null);
    }

    /// <summary>Grava o API Object no contrato B054, por último, pelo executor único da F2.</summary>
    public static void ExecuteApi(
        KBModel model,
        ApiPlan plan,
        ApiPlanRetractionPreparation preparation,
        Folder transactionFolder,
        ApiPlanBusyProgressSession? progress,
        Action<Guid>? onApiSaveCompleted = null,
        Action<Guid>? onApiPhysicalSave = null,
        Action? onApiSaveAttempted = null)
    {
        var saveSteps = new[] { CreateApiStep(model, plan, preparation, transactionFolder, onApiSaveCompleted, onApiPhysicalSave, onApiSaveAttempted) };
        ApiPlanSaveStepExecutor.Execute(saveSteps, progress, null);
    }

    private static ApiPlanSaveStep CreateApiStep(
        KBModel model,
        ApiPlan plan,
        ApiPlanRetractionPreparation preparation,
        Folder transactionFolder,
        Action<Guid>? onApiSaveCompleted = null,
        Action<Guid>? onApiPhysicalSave = null,
        Action? onApiSaveAttempted = null)
    {
        if (model is null) throw new ArgumentNullException(nameof(model));
        if (plan is null) throw new ArgumentNullException(nameof(plan));
        if (preparation is null) throw new ArgumentNullException(nameof(preparation));
        if (transactionFolder is null) throw new ArgumentNullException(nameof(transactionFolder));
        var api = preparation.Api;
        var source = ApiPlanBusinessComponentWriter.CreateB054ServiceGroupSource(plan);
        return new ApiPlanSaveStep(
            api.Name,
            "API",
            Stage,
            new GuidIdentity(api.Guid),
            PersistenceFaultPoint.ApiSave,
            () =>
            {
                api.Parent = transactionFolder;
                api.ServiceGroupSource.Source = source;
                api.Events.Source = string.Empty;
                foreach (var variable in api.Variables.Variables.Where(variable => !variable.IsStandard).ToArray())
                {
                    api.Variables.Variables.Remove(variable);
                }
            },
            () =>
            {
                onApiSaveAttempted?.Invoke();
                api.Save();
                onApiPhysicalSave?.Invoke(api.Guid);
            },
            () =>
            {
                try
                {
                    var persisted = API.Get(model, api.Guid);
                    if (persisted is null)
                    {
                        return PersistenceConfirmation.Absent("API Object não foi reencontrado pelo GUID.");
                    }

                    if (!ApiPlanBusinessComponentWriter.IsB054ServiceGroupSource(plan, ApiPlanBusinessComponentWriter.NormalizeForComparison(persisted.ServiceGroupSource.Source))
                        || persisted.Variables.Variables.Any(variable => !variable.IsStandard))
                    {
                        return PersistenceConfirmation.Divergent(persisted.Guid.ToString(), $"API Object '{api.Name}' não corresponde ao contrato B054 do rebaixamento.");
                    }

                    onApiSaveCompleted?.Invoke(persisted.Guid);
                    return PersistenceConfirmation.Confirmed(persisted.Guid.ToString());
                }
                catch (Exception exception)
                {
                    return PersistenceConfirmation.Unreadable(exception);
                }
            });
    }

    private static ApiPlanSaveStep CreateProcedureStep(ApiPlan plan, string service, Procedure procedure)
    {
        var skeleton = ApiPlanBusinessComponentWriter.CreateProcedureSkeleton(service);
        var model = procedure.Model;
        var guid = procedure.Guid;
        return new ApiPlanSaveStep(
            procedure.Name,
            "Procedure",
            Stage,
            new CompositeIdentity(
                procedure.Name,
                "Procedure",
                ApiPlanJournalRoles.RequireForProcedureName(procedure.Name, "B108"),
                procedure.Description,
                plan.TransactionGuid,
                plan.PlannedApiGuid ?? Guid.Empty),
            PersistenceFaultPoint.ProcedureSave,
            () =>
            {
                foreach (var variable in procedure.Variables.Variables.Where(variable => !variable.IsStandard).ToArray())
                {
                    procedure.Variables.Variables.Remove(variable);
                }

                procedure.Rules.Source = string.Empty;
                procedure.ProcedurePart.Source = skeleton;
            },
            procedure.Save,
            () =>
            {
                try
                {
                    var persisted = Procedure.Get(model, guid);
                    if (persisted is null)
                    {
                        return PersistenceConfirmation.Absent("Procedure não foi reencontrada pelo GUID.");
                    }

                    if (!string.Equals(ApiPlanBusinessComponentWriter.NormalizeForComparison(persisted.ProcedurePart.Source), ApiPlanBusinessComponentWriter.NormalizeForComparison(skeleton), StringComparison.Ordinal)
                        || !string.IsNullOrWhiteSpace(persisted.Rules.Source)
                        || persisted.Variables.Variables.Any(variable => !variable.IsStandard))
                    {
                        return PersistenceConfirmation.Divergent(persisted.Guid.ToString(), $"Procedure '{procedure.Name}' não ficou no esqueleto do rebaixamento.");
                    }

                    return PersistenceConfirmation.Confirmed(persisted.Guid.ToString());
                }
                catch (Exception exception)
                {
                    return PersistenceConfirmation.Unreadable(exception);
                }
            });
    }

    private static API? FindOwnedApi(KBModel model, ApiPlanKbObjectNameIndex kbIndex, ApiPlan plan)
    {
        var matches = kbIndex.FindApis(plan.ApiName);
        return matches.Count == 1 && ApiPlanApiObjectWriter.IsOwnedApiObjectForIntentionalWrite(model, kbIndex, plan, matches[0])
            ? matches[0]
            : null;
    }

    private static Procedure? FindOwnedProcedure(ApiPlanKbObjectNameIndex kbIndex, ApiPlan plan, string service)
    {
        var name = $"proc{plan.TransactionName}_API_{service}";
        var matches = kbIndex.FindProcedures(name);
        return matches.Count == 1 && ApiPlanOwnedObjectDescription.IsOwnedProcedure(matches[0].Description, name)
            ? matches[0]
            : null;
    }

    private static bool HasService(ApiPlan plan, string name) =>
        plan.Services.Any(service => string.Equals(service.Name, name, StringComparison.OrdinalIgnoreCase));
}

internal sealed class ApiPlanRetractionPreparation
{
    public ApiPlanRetractionPreparation(API api, IReadOnlyList<(string Service, Procedure Procedure)> procedures, bool apiFinalByRetraction)
    {
        Api = api ?? throw new ArgumentNullException(nameof(api));
        Procedures = procedures ?? throw new ArgumentNullException(nameof(procedures));
        ApiFinalByRetraction = apiFinalByRetraction;
    }

    public API Api { get; }

    public IReadOnlyList<(string Service, Procedure Procedure)> Procedures { get; }

    /// <summary>
    /// Nenhum writer de consumidor (BC ou List) grava o API Object nesta execução; o
    /// rebaixamento o grava como B054, por último.
    /// </summary>
    public bool ApiFinalByRetraction { get; }
}
