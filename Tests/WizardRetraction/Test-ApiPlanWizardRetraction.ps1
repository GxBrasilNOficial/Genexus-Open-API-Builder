#Requires -Version 7.4
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# B108: contrato textual das preferências só na criação, do espelho e do rebaixamento
# consciente. As classes dependem do SDK do GeneXus, então o teste lê o código-fonte; o
# comportamento na IDE é coberto pelo smoke da seção 6 do plano.

$root = Join-Path $PSScriptRoot '..\..'
function Read-Source([string]$relative) {
    Get-Content -Raw -LiteralPath (Join-Path $root $relative)
}

function Assert-True {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) {
        throw "ASSERT_TRUE_FAILED: $Message"
    }
}

function Assert-Contains {
    param([string]$Text, [string]$Expected, [string]$Message)
    Assert-True ($Text.Contains($Expected, [StringComparison]::Ordinal)) $Message
}

$wizard = Read-Source 'Src\Extension\PrototypeWizardDialog.cs'
$package = Read-Source 'Src\Extension\Package.cs'
$apiPlan = Read-Source 'Src\Domain\ApiPlan.cs'
$retraction = Read-Source 'Src\Extension\Diagnostics\ApiPlanRetractionWriter.cs'
$apiWriter = Read-Source 'Src\Extension\Diagnostics\ApiPlanApiObjectWriter.cs'
$listWriter = Read-Source 'Src\Extension\Diagnostics\ApiPlanListProcedureWriter.cs'
$preflight = Read-Source 'Src\Extension\Diagnostics\ApiPlanWritePreflight.cs'
$metadata = Read-Source 'Src\Extension\Diagnostics\ApiPlanMetadataFileWriter.cs'
$localization = Read-Source 'Src\Extension\ExtensionLocalization.cs'

# 1. Seed: as preferências de geração só se aplicam na criação.
$seedStart = $wizard.IndexOf('private void ApplyWizardPreferences()', [StringComparison]::Ordinal)
Assert-True ($seedStart -ge 0) 'ApplyWizardPreferences deve existir.'
$seed = $wizard.Substring($seedStart, 4000)
$guard = $seed.LastIndexOf('if (!_snapshot.ExistingApiContract.HasExistingApi)', [StringComparison]::Ordinal)
$firstGenerationPreference = $seed.IndexOf('ApplyPreference(_generateSdtsCheck', [StringComparison]::Ordinal)
Assert-True ($guard -ge 0 -and $firstGenerationPreference -gt $guard) 'As preferências de geração devem ficar sob !HasExistingApi.'
Assert-Contains $seed '_applyBusinessComponentCheck.Checked = businessComponentApplied;' 'No reencontro, BC deve espelhar o Source.'
Assert-Contains $seed '_applyListCheck.Checked = _appliedStages.List == ApiPlanAppliedStage.Applied;' 'No reencontro, List deve espelhar o Source.'

# 2. A intenção nasce só da confirmação no Wizard.
$constructions = [regex]::Matches($wizard + $package + $retraction + $listWriter + $preflight, 'new ApiPlanRetraction\(').Count
Assert-True ($constructions -eq 1) "Só CreateRetraction do Wizard deve construir ApiPlanRetraction fora do Domain (encontradas: $constructions)."
Assert-Contains (Read-Source 'Src\Extension\ExtensionRecoveryDialog.cs') 'AcceptButton = _secondaryButton;' 'A confirmação do rebaixamento deve ter Não como padrão.'
Assert-Contains $apiPlan 'apiPlan.Retraction = selection.Retraction;' 'O ApiPlan deve receber a intenção da seleção.'

# 3. As travas de rebaixamento acidental continuam no caminho sem intenção.
Assert-True ([regex]::Matches($apiWriter, 'ThrowIfB054WouldDowngradeRestContract\(').Count -eq 2) 'A trava B054 deve continuar no preflight e no SavePreparedApiObject.'
Assert-Contains $preflight 'if (generateApiObject && !applyList && !applyBusinessComponent && apiPlan.Retraction.Any)' 'O desvio da trava B054 deve depender da intenção confirmada.'
Assert-Contains $listWriter 'var includeBusinessComponentParameters = !plan.Retraction.BusinessComponent' 'O List só larga os parâmetros REST com o rebaixamento do BC.'
Assert-Contains $listWriter '&& ApiPlanRetractionWriter.ReadBusinessComponentProcedureState(kbIndex, plan) == ApiPlanAppliedStage.Applied));' 'Sem o BC na execução, o List decide os parâmetros REST pelas Procedures.'

# 4. Rebaixamento é só Save: nenhuma exclusão.
Assert-True (-not [regex]::IsMatch($retraction, '\.Delete\(\s*\)')) 'O writer de rebaixamento não pode chamar Delete().'
Assert-Contains $retraction 'ValidateTrio(plan,' 'O preflight do rebaixamento deve conferir o trio API/Procedure.'

# 5. Ordem: Procedures rebaixadas antes do estágio do API Object no Apply do Wizard.
$retractCall = $package.IndexOf('var retractionReady = TryRetractProcedures(', [StringComparison]::Ordinal)
$apiStage = $package.IndexOf('ApiPlanTransientApiContext? wizardApiContext = null;', [StringComparison]::Ordinal)
Assert-True ($retractCall -ge 0 -and $apiStage -gt $retractCall) 'As Procedures rebaixadas devem vir antes do API Object.'
$preflightCall = $package.IndexOf('retractionPreparation = ApiPlanRetractionWriter.Preflight(', [StringComparison]::Ordinal)
$journalStart = $package.IndexOf('var journalStart = ApiPlanOperationJournalSession.Start(', $preflightCall, [StringComparison]::Ordinal)
Assert-True ($preflightCall -ge 0 -and $journalStart -gt $preflightCall) 'O preflight do rebaixamento deve rodar antes do diário e do primeiro Save.'

# 5b. Trava do trio sem intenção (smoke de 2026-11-01): o espelho do BC lê as Procedures, e o
# Apply recusa gravar o API sem parâmetros REST com Get/Create/Update ainda REST.
Assert-Contains $retraction 'var procedureState = ReadBusinessComponentProcedureState(kbIndex, plan);' 'O espelho do BC deve ler as Procedures, não só as variáveis do API Object.'
$guardCall = $package.IndexOf('ApiPlanRetractionWriter.ThrowIfApiWouldLoseBusinessComponentParameters(', [StringComparison]::Ordinal)
Assert-True ($guardCall -ge 0 -and $journalStart -gt $guardCall) 'A trava do trio sem intenção deve rodar no preflight, antes do diário.'
Assert-Contains $retraction 'if (applyBusinessComponent || plan.Retraction.BusinessComponent || !writesApiObject)' 'A trava só pode ser dispensada por BC marcado, rebaixamento confirmado ou API não gravado.'

# 5c. Confirmar o rebaixamento do BC desliga a memória do BC antes de desmarcar o Delete; sem
# isso, o refresh disparado pela troca de serviço religava o BC (smoke de 2026-11-01).
$confirmed = $wizard.IndexOf('_retractBusinessComponentConfirmed = true;', [StringComparison]::Ordinal)
$memoryOff = $wizard.IndexOf('_applyBusinessComponentWhenReady = false;', $confirmed, [StringComparison]::Ordinal)
$uncheckDelete = $wizard.IndexOf('UncheckDeleteService();', $confirmed, [StringComparison]::Ordinal)
Assert-True ($confirmed -ge 0 -and $memoryOff -gt $confirmed -and $uncheckDelete -gt $memoryOff) 'A memória do BC deve ser desligada antes de desmarcar o Delete.'

# 5d. Cenário 9 do smoke: tirar o Delete com o BC mantido. Os Events da geração com Delete são
# aceitos, e o preflight do rebaixamento antecipa a recusa de Events do writer de BC.
$bcWriter = Read-Source 'Src\Extension\Diagnostics\ApiPlanBusinessComponentWriter.cs'
Assert-Contains $bcWriter 'includeDelete: true);' 'Os Events com Delete.After devem ser aceitos quando o plano tira o Delete.'
Assert-Contains $retraction 'if (businessComponentApplied && !ApiPlanBusinessComponentWriter.HasManagedApiEvents(api, plan))' 'O preflight do rebaixamento deve antecipar a recusa de Events do writer de BC.'

# 5e. Estado misto conta como aplicado (decisão de 2026-11-01), e a trava B054 não dispara com
# Get/Create/Update em esqueleto: o API REST sobre esqueleto já está com o trio quebrado.
Assert-Contains $retraction 'var businessComponent = procedureState == ApiPlanAppliedStage.Skeleton' 'O misto deve contar como BC aplicado.'
Assert-Contains $apiWriter 'ProceduresAreBusinessComponentSkeleton(kbIndex, apiPlan) ||' 'O preflight B054 deve dispensar a trava com as Procedures em esqueleto.'
Assert-Contains $apiWriter 'if (!proceduresAreSkeleton)' 'O Save do B054 só aplica a trava com Procedures REST.'

# 5f. Rodada de UX do smoke: esqueleto exige Rules vazias, e o diálogo de rebaixamento mostra o
# Não como padrão visível (janela própria, não a MessageBox).
Assert-Contains $retraction '&& string.IsNullOrWhiteSpace(procedure.Rules.Source);' 'Esqueleto do BC deve exigir Rules vazias.'
Assert-Contains $wizard 'return ExtensionRecoveryDialog.Confirm(this, _texts, Text, message);' 'O rebaixamento deve confirmar pela janela própria com Não padrão.'

# 6. A Procedure do Delete rebaixada continua no inventário do Remover.
Assert-Contains $metadata 'ToStringArray(ApiPlanRetractionWriter.MetadataProcedureNames(apiPlan, kbIndex))' 'A metadata deve listar a Procedure do Delete retida.'

# 7. Toda frase nova do Wizard passa pelo catálogo nos dois idiomas estrangeiros.
$b108Phrases = @(
    'Existe na KB',
    'para remover, use Remover API gerada',
    'Travado: listagem divergente da geração; nada será rebaixado',
    'Travado: REST divergente da geração; nada será rebaixado',
    '*** REBAIXAMENTO CONFIRMADO *** Ao concluir, estas etapas voltam a esqueleto; nenhum objeto é apagado:',
    'Completar listagem: a Procedure do List vira esqueleto.'
)
foreach ($phrase in $b108Phrases) {
    Assert-Contains $wizard ('_texts.Translate("' + $phrase + '")') "A frase '$phrase' deve passar pelo catálogo."
    $entries = [regex]::Matches($localization, [regex]::Escape('"' + $phrase + '" =>')).Count
    Assert-True ($entries -eq 2) "A frase '$phrase' deve ter tradução em espanhol e inglês (encontradas: $entries)."
}

Write-Output 'Teste do rebaixamento do B108 concluído.'
