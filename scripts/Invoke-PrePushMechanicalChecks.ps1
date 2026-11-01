#requires -Version 7.4

[CmdletBinding()]
param(
    [switch]$AsJson,
    [switch]$Fetch
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not $AsJson) {
    throw 'Este checker requer -AsJson.'
}

$repositoryRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'B128-ReferenceTokenizer.ps1')
. (Join-Path $PSScriptRoot 'B129-SatelliteChecks.ps1')

function Invoke-ExternalProcess {
    param(
        [Parameter(Mandatory)] [string]$FileName,
        [Parameter(Mandatory)] [string[]]$Arguments,
        [Parameter(Mandatory)] [string]$WorkingDirectory,
        [hashtable]$Environment = @{}
    )

    $info = [System.Diagnostics.ProcessStartInfo]::new()
    $info.FileName = $FileName
    $info.WorkingDirectory = $WorkingDirectory
    $info.UseShellExecute = $false
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.StandardOutputEncoding = [System.Text.Encoding]::UTF8
    $info.StandardErrorEncoding = [System.Text.Encoding]::UTF8
    foreach ($argument in $Arguments) { [void]$info.ArgumentList.Add($argument) }
    # Variáveis só do processo filho; o ambiente do checker não muda.
    foreach ($key in $Environment.Keys) { $info.Environment[[string]$key] = [string]$Environment[$key] }
    $process = [System.Diagnostics.Process]::new()
    $process.StartInfo = $info
    [void]$process.Start()
    $stdoutTask = $process.StandardOutput.ReadToEndAsync()
    $stderrTask = $process.StandardError.ReadToEndAsync()
    $process.WaitForExit()
    [System.Threading.Tasks.Task]::WaitAll(@($stdoutTask, $stderrTask))
    return [pscustomobject]@{
        ExitCode = $process.ExitCode
        StdOut = $stdoutTask.Result
        StdErr = $stderrTask.Result
    }
}

function ConvertTo-SanitizedText {
    param([AllowNull()] [string]$Text)
    if ($null -eq $Text) { return '' }
    $value = $Text -replace '(?im)(password|pwd|token|api[_-]?key|authorization)\s*[:=]\s*[^\s]+', '$1=<redacted>'
    $value = $value -replace '(?i)(https?://)[^\s/@:]+:[^\s/@]+@', '$1<redacted>@'
    return ($value -replace '(?i)bearer\s+[^\s]+', 'Bearer <redacted>').Trim()
}

function New-Check {
    param(
        [string]$Name,
        [ValidateSet('passed', 'failed', 'environmentBlocked', 'skipped')] [string]$Status,
        [string]$Summary,
        [AllowNull()] [object]$Evidence
    )
    return [ordered]@{ name = $Name; status = $Status; summary = $Summary; evidence = $Evidence }
}

function Get-GitStatusSnapshot {
    param([string]$WorkingDirectory)
    $result = Invoke-ExternalProcess -FileName 'git' -Arguments @('status', '--porcelain=v1', '-z', '--untracked-files=normal') -WorkingDirectory $WorkingDirectory
    if ($result.ExitCode -ne 0) { throw "git status falhou: $(ConvertTo-SanitizedText ($result.StdErr + $result.StdOut))" }
    $parts = @($result.StdOut -split [string][char]0)
    $entries = [System.Collections.Generic.List[string]]::new()
    for ($index = 0; $index -lt $parts.Count; $index++) {
        $part = $parts[$index]
        if ([string]::IsNullOrEmpty($part)) { continue }
        $xy = if ($part.Length -ge 2) { $part.Substring(0, 2) } else { '??' }
        $path = if ($part.Length -ge 4) { $part.Substring(3) } else { $part }
        $record = "$xy`t$path"
        if ($xy[0] -in @('R', 'C') -or $xy[1] -in @('R', 'C')) {
            $index++
            if ($index -lt $parts.Count) { $record = "$record`t$($parts[$index])" }
        }
        $entries.Add($record)
    }
    return @($entries | Sort-Object -Unique)
}

function Get-FailureKind {
    param([string]$Output, [ValidateSet('restore', 'build')] [string]$Phase)
    $text = ConvertTo-SanitizedText $Output
    if ($Phase -eq 'restore' -and $text -match '(?i)(lock file.*(inconsistent|out of date)|NU1004|--locked-mode)') { return 'lockFileInconsistent' }
    if ($text -match '(?i)(NU1301|unable to load the service index|no such host|name or service not known|network.*(unavailable|error)|timed out|proxy|connection.*(refused|reset))') { return 'networkOrFeedUnavailable' }
    if ($text -match '(?i)(NETSDK[0-9]+|SDK.*(not found|could not be found)|A compatible installed .NET SDK)') { return 'sdkUnavailable' }
    if ($Phase -eq 'build') { return 'compilationOrBuildFailure' }
    return 'restoreFailure'
}

function Add-DiagnosticWarnings {
    param([string]$Output)
    foreach ($line in @($Output -split "`r?`n")) {
        $trimmedLine = $line.Trim()
        if ([string]::IsNullOrWhiteSpace($trimmedLine)) { continue }
        if ($trimmedLine -match '(?i)^(?<count>\d+)\s+(warning|aviso)') {
            if ([int]$Matches['count'] -eq 0) { continue }
        }
        if ($trimmedLine -match '(?i)\b(warning|aviso)\b') {
            $warnings.Add($trimmedLine)
        }
    }
}

function Get-ManualRequirements {
    param([string]$WorkingDirectory, [string]$CurrentFront)
    $patch = Invoke-ExternalProcess -FileName 'git' -Arguments @('diff', '--no-ext-diff', 'origin/main..HEAD') -WorkingDirectory $WorkingDirectory
    $worktreePatch = Invoke-ExternalProcess -FileName 'git' -Arguments @('diff', '--no-ext-diff') -WorkingDirectory $WorkingDirectory
    $paths = Invoke-ExternalProcess -FileName 'git' -Arguments @('diff', '--name-only', '-z', 'origin/main..HEAD') -WorkingDirectory $WorkingDirectory
    $worktreePaths = Invoke-ExternalProcess -FileName 'git' -Arguments @('diff', '--name-only', '-z') -WorkingDirectory $WorkingDirectory
    if ($patch.ExitCode -ne 0 -or $worktreePatch.ExitCode -ne 0 -or $paths.ExitCode -ne 0 -or $worktreePaths.ExitCode -ne 0) { return @() }
    # CurrentFront só é preenchido para spike B000-B006. Fora disso a lista vazia é o contrato, não omissão.
    if ([string]::IsNullOrWhiteSpace($CurrentFront)) { return @() }
    $frontPattern = [regex]::Escape($CurrentFront)
    if (($patch.StdOut + $worktreePatch.StdOut) -notmatch "(?i)\b($frontPattern)\b") { return @() }
    $allPaths = @(
        (@($paths.StdOut -split [string][char]0) + @($worktreePaths.StdOut -split [string][char]0)) |
            Where-Object { -not [string]::IsNullOrWhiteSpace($_) } |
            Sort-Object -Unique
    )
    $requirements = [System.Collections.Generic.List[object]]::new()
    foreach ($path in $allPaths) {
        $isRelevant = $path -match '^(Src|Tests|Tools|scripts)/' -or $path -match '^Docs/Implementation/B00[0-6].*\.md$' -or $path -in @('CHANGELOG.md', 'Docs/STATUS_ATUAL_E_PROXIMO_PASSO.md', 'Docs/Foundation/24-PLANO_IMPLEMENTACAO_REAL_POR_SPRINTS.md', 'AGENTS.md') -or $path -match '^Docs/Foundation/'
        if ($isRelevant) {
            $requirements.Add([ordered]@{
                path = $path
                reason = 'O patch menciona a frente vigente explicitamente declarada na próxima ação.'
                requiredHumanCheck = 'Confirmar os gates de encerramento e a coerência documental aplicáveis ao escopo alterado.'
            })
        }
    }
    return @($requirements)
}

function Get-AddedLineNumbers {
    param([AllowNull()] [string]$DiffOutput)
    $numbers = [System.Collections.Generic.List[int]]::new()
    if ([string]::IsNullOrWhiteSpace($DiffOutput)) { return @() }
    $newLine = 0
    foreach ($raw in @($DiffOutput -split "`n")) {
        $line = $raw.TrimEnd("`r")
        if ($line -match '^@@\s+-\d+(?:,\d+)?\s+\+(\d+)(?:,\d+)?\s+@@') {
            $newLine = [int]$Matches[1]
            continue
        }
        if ($line.StartsWith('+++') -or $line.StartsWith('---')) { continue }
        if ($line.StartsWith('+')) { $numbers.Add($newLine); $newLine++; continue }
        if ($line.StartsWith('-')) { continue }
        if ($line.StartsWith(' ')) { $newLine++; continue }
    }
    return @($numbers)
}

function Get-SectionRange {
    param([string[]]$Lines, [string]$HeadingPattern, [string]$EndPattern)
    for ($i = 0; $i -lt $Lines.Count; $i++) {
        if ($Lines[$i] -match $HeadingPattern) {
            $start = $i + 1
            $end = $Lines.Count
            for ($j = $i + 1; $j -lt $Lines.Count; $j++) {
                if ($Lines[$j] -match $EndPattern) { $end = $j; break }
            }
            return @($start, $end)
        }
    }
    return $null
}

function Get-SubsectionRange {
    param([string[]]$Lines, [string]$Heading, [int]$BlockStart, [int]$BlockEnd)
    for ($i = $BlockStart - 1; $i -lt $BlockEnd; $i++) {
        if ($Lines[$i] -match ('^' + [regex]::Escape($Heading) + '\s*$')) {
            $start = $i + 1
            $end = $BlockEnd
            for ($j = $i + 1; $j -lt $BlockEnd; $j++) {
                if ($Lines[$j] -match '^#') { $end = $j; break }
            }
            return @($start, $end)
        }
    }
    return $null
}

function Get-EvidenceDocWarnings {
    param([string]$RepositoryRoot)

    $warnings = [System.Collections.Generic.List[string]]::new()
    $checkpointRel = 'Docs/STATUS_ATUAL_E_PROXIMO_PASSO.md'
    $changelogRel = 'CHANGELOG.md'

    foreach ($file in @($checkpointRel, $changelogRel)) {
        $abs = Join-Path $RepositoryRoot $file
        if (-not (Test-Path -LiteralPath $abs -PathType Leaf)) { continue }
        $interval = Invoke-ExternalProcess -FileName 'git' -Arguments @('diff', '--unified=0', 'origin/main..HEAD', '--', $file) -WorkingDirectory $RepositoryRoot
        $worktree = Invoke-ExternalProcess -FileName 'git' -Arguments @('diff', '--unified=0', '--', $file) -WorkingDirectory $RepositoryRoot
        if ($interval.ExitCode -ne 0 -or $worktree.ExitCode -ne 0) { continue }

        $added = [System.Collections.Generic.HashSet[int]]::new()
        foreach ($n in @(Get-AddedLineNumbers $interval.StdOut)) { if ($n -gt 0) { [void]$added.Add($n) } }
        foreach ($n in @(Get-AddedLineNumbers $worktree.StdOut)) { if ($n -gt 0) { [void]$added.Add($n) } }
        if ($added.Count -eq 0) { continue }

        $lines = @(Get-Content -LiteralPath $abs)

        if ($file -eq $checkpointRel) {
            $range = Get-SectionRange -Lines $lines -HeadingPattern '^## Próxima ação única\s*$' -EndPattern '^## '
            if ($null -ne $range) {
                $hit = @($added | Where-Object { $_ -ge $range[0] -and $_ -le $range[1] } | Select-Object -First 1)
                if ($hit.Count -gt 0) {
                    $warnings.Add('evidence-doc-required:checkpoint — a seção `## Próxima ação única` do checkpoint foi tocada; confira a régua `B124` (documento 15 §18.2). Fora do piso G1–G6, registre no item a frase fixa `B124: sem documento dedicado porque <motivo objetivo>`; este aviso não bloqueia push.')
                }
            }
        }
        else {
            $unreleasedStart = -1
            for ($i = 0; $i -lt $lines.Count; $i++) { if ($lines[$i] -match '^## \[Unreleased\]\s*$') { $unreleasedStart = $i + 1; break } }
            if ($unreleasedStart -gt 0) {
                $unreleasedEnd = $lines.Count
                for ($i = $unreleasedStart; $i -lt $lines.Count; $i++) { if ($lines[$i] -match '^# \[0\.1\.0-') { $unreleasedEnd = $i; break } }
                foreach ($kind in @('Validated', 'Fixed')) {
                    $sub = Get-SubsectionRange -Lines $lines -Heading ('### ' + $kind) -BlockStart $unreleasedStart -BlockEnd $unreleasedEnd
                    if ($null -ne $sub) {
                        $hit = @($added | Where-Object { $_ -ge $sub[0] -and $_ -le $sub[1] } | Select-Object -First 1)
                        if ($hit.Count -gt 0) {
                            if ($kind -eq 'Validated') {
                                $warnings.Add('evidence-doc-required:validated — entrada em `### Validated` de `[Unreleased]` tocada; se a entrada cita sessão de campo como prova, o documento dedicado é devido até o fechamento (plano `B124` §3.5); este aviso não bloqueia push.')
                            }
                            else {
                                $warnings.Add('evidence-doc-required:fixed — entrada em `### Fixed` de `[Unreleased]` tocada; se a entrada cita sessão de campo como prova, o documento dedicado é devido até o fechamento (plano `B124` §3.5); este aviso não bloqueia push.')
                            }
                        }
                    }
                }
            }
        }
    }
    return @($warnings)
}

function Get-B128ReferenceCheck {
    param()
    if ($null -eq $gitContext.behind) {
        return [pscustomobject]@{ status = 'skipped'; summary = 'origin/main não pôde ser avaliada; consulte git.remoteBase.'; evidence = [ordered]@{ reason = 'notEvaluated/remoteBaseUnavailable' } }
    }
    if ([int]$gitContext.behind -gt 0) {
        return [pscustomobject]@{ status = 'skipped'; summary = 'origin/main está à frente; as referências não foram comparadas.'; evidence = [ordered]@{ reason = 'notEvaluated/remoteBehind'; behind = $gitContext.behind } }
    }
    try {
        $baseTree = Get-B128TreeCandidates -RepositoryRoot $repositoryRoot -Reference 'origin/main'
        $headTree = Get-B128TreeCandidates -RepositoryRoot $repositoryRoot -Reference 'HEAD'
        $excess = @(Get-B128ExcessCandidates -BaseCandidates $baseTree.Candidates -HeadCandidates $headTree.Candidates)
        $findings = [System.Collections.Generic.List[object]]::new()
        $environmentFindings = [System.Collections.Generic.List[object]]::new()
        foreach ($candidate in $excess) {
            if ($candidate.kind -eq 'mobile') {
                if (-not $candidate.validSyntax) { $findings.Add([ordered]@{ path = $candidate.path; line = $candidate.line; reference = $candidate.raw; reason = 'nova referência numérica por linha móvel tem localização inválida' }) }
                else { $findings.Add([ordered]@{ path = $candidate.path; line = $candidate.line; reference = $candidate.raw; reason = 'aumenta a contagem global de referências numéricas por linha móvel' }) }
                continue
            }
            $validation = Test-B128FixedReference -RepositoryRoot $repositoryRoot -Candidate $candidate
            if ($validation.environmentBlocked) { $environmentFindings.Add([ordered]@{ path = $candidate.path; line = $candidate.line; reference = $candidate.raw; reason = $validation.reason }) }
            elseif (-not $validation.valid) { $findings.Add([ordered]@{ path = $candidate.path; line = $candidate.line; reference = $candidate.raw; reason = $validation.reason }) }
        }
        $evidence = [ordered]@{ baseDocumentsWithCandidates = $baseTree.Documents; headDocumentsWithCandidates = $headTree.Documents; baseCandidates = $baseTree.Candidates.Count; headCandidates = $headTree.Candidates.Count; excessCandidates = $excess.Count; findings = @($findings); environmentFindings = @($environmentFindings) }
        if ($environmentFindings.Count -gt 0) { return [pscustomobject]@{ status = 'environmentBlocked'; summary = 'Não foi possível validar um ou mais endereços C# fixos novos.'; evidence = $evidence } }
        if ($findings.Count -gt 0) { return [pscustomobject]@{ status = 'failed'; summary = 'Há citação móvel nova ou endereço C# fixo inválido em Docs/.'; evidence = $evidence } }
        return [pscustomobject]@{ status = 'passed'; summary = 'Não aumentaram as referências móveis reconhecidas; endereços fixos excedentes são válidos no histórico.'; evidence = $evidence }
    }
    catch {
        return [pscustomobject]@{ status = 'environmentBlocked'; summary = 'Falha ao ler ou comparar as árvores Git para referências C#.'; evidence = [ordered]@{ reason = ConvertTo-SanitizedText $_.Exception.Message } }
    }
}

function Get-B128ChangelogWarnings {
    try { $diff = Invoke-B128GitBytes -Repository $repositoryRoot -Arguments @('diff', '--unified=1', 'origin/main..HEAD', '--', 'Docs') }
    catch { return @('b128-changelog-warning-incomplete: falha ao iniciar a leitura do diff commitado de Docs/; avisos de linha do CHANGELOG não foram avaliados.') }
    return @(Get-B128ChangelogWarningsFromDiff -ExitCode $diff.ExitCode -Bytes $diff.Bytes)
}

$checks = [System.Collections.Generic.List[object]]::new()
$warnings = [System.Collections.Generic.List[string]]::new()
$commands = [System.Collections.Generic.List[object]]::new()
$environmentBlocked = $false
$failed = $false
$workingTreeDirty = $false
$remoteFetchStatus = if ($Fetch) { 'notRun' } else { 'notRequested' }
$remoteReadiness = if ($Fetch) { 'pending' } else { 'unverified' }
$pushReadiness = 'readyLocal'
$gitContext = [ordered]@{ branch = $null; ahead = $null; behind = $null; baseRef = 'origin/main'; workingTreeDirty = $false; preexistingChanges = @(); newNonIgnoredChanges = @() }
# null só quando o check satélite não chegou a rodar (falha do próprio checker).
$satelliteRefs = $null

try {
    $gitContext.preexistingChanges = @(Get-GitStatusSnapshot -WorkingDirectory $repositoryRoot)
    $workingTreeDirty = $gitContext.preexistingChanges.Count -gt 0
    $gitContext.workingTreeDirty = $workingTreeDirty
    if ($workingTreeDirty) {
        $warnings.Add('A working tree já possuía alterações não ignoradas antes da execução; push requer revisão humana.')
        $checks.Add((New-Check 'git.statusPre' 'skipped' 'A working tree já estava suja antes da execução.' $gitContext.preexistingChanges))
    }
    else {
        $checks.Add((New-Check 'git.statusPre' 'passed' 'A working tree estava limpa antes da execução.' $null))
    }
    if ($Fetch) {
        $fetchResult = Invoke-ExternalProcess -FileName 'git' -Arguments @('fetch', 'origin') -WorkingDirectory $repositoryRoot
        $commands.Add([ordered]@{ command = 'git fetch origin'; exitCode = $fetchResult.ExitCode; output = ConvertTo-SanitizedText ($fetchResult.StdOut + $fetchResult.StdErr) })
        if ($fetchResult.ExitCode -eq 0) { $remoteFetchStatus = 'succeeded'; $remoteReadiness = 'confirmed'; $checks.Add((New-Check 'git.fetch' 'passed' 'origin atualizado.' $null)) }
        else { $remoteFetchStatus = 'failed'; $remoteReadiness = 'unverified'; $environmentBlocked = $true; $checks.Add((New-Check 'git.fetch' 'environmentBlocked' 'Não foi possível atualizar origin.' (ConvertTo-SanitizedText ($fetchResult.StdOut + $fetchResult.StdErr)))) }
    }

    $branch = Invoke-ExternalProcess -FileName 'git' -Arguments @('branch', '--show-current') -WorkingDirectory $repositoryRoot
    $gitContext.branch = $branch.StdOut.Trim()
    if ($branch.ExitCode -ne 0) { $environmentBlocked = $true; $checks.Add((New-Check 'git.branch' 'environmentBlocked' 'Não foi possível identificar a branch atual.' (ConvertTo-SanitizedText $branch.StdErr))) }
    elseif ($gitContext.branch -ne 'main') { $failed = $true; $checks.Add((New-Check 'git.branch' 'failed' "A branch atual deve ser main; encontrada '$($gitContext.branch)'." $null)) }
    else { $checks.Add((New-Check 'git.branch' 'passed' 'A branch atual é main.' $null)) }

    $revision = Invoke-ExternalProcess -FileName 'git' -Arguments @('rev-list', '--left-right', '--count', 'origin/main...HEAD') -WorkingDirectory $repositoryRoot
    if ($revision.ExitCode -ne 0) { $environmentBlocked = $true; $checks.Add((New-Check 'git.remoteBase' 'environmentBlocked' 'origin/main não está disponível para comparação.' (ConvertTo-SanitizedText ($revision.StdOut + $revision.StdErr)))) }
    else {
        $counts = @($revision.StdOut.Trim() -split '\s+')
        $gitContext.behind = [int]$counts[0]
        $gitContext.ahead = [int]$counts[1]
        if ($gitContext.behind -gt 0) { $failed = $true; $checks.Add((New-Check 'git.remoteBase' 'failed' "A main local está $($gitContext.behind) commit(s) atrás de origin/main." $gitContext)) }
        else { $checks.Add((New-Check 'git.remoteBase' 'passed' "Comparação concluída: $($gitContext.ahead) à frente e $($gitContext.behind) atrás." $gitContext)) }
    }

    $b128Check = Get-B128ReferenceCheck
    $checks.Add((New-Check 'docs.csharpLineReferences' $b128Check.status $b128Check.summary $b128Check.evidence))
    if ($b128Check.status -eq 'failed') { $failed = $true }
    elseif ($b128Check.status -eq 'environmentBlocked') { $environmentBlocked = $true }

    foreach ($diffSpec in @(
        [ordered]@{ Name = 'git.diffInterval'; Arguments = @('diff', '--check', 'origin/main..HEAD'); Summary = 'O diff contra origin/main não contém erro de whitespace.' },
        [ordered]@{ Name = 'git.diffWorkingTree'; Arguments = @('diff', '--check'); Summary = 'O diff da working tree não contém erro de whitespace.' }
    )) {
        $diff = Invoke-ExternalProcess -FileName 'git' -Arguments $diffSpec.Arguments -WorkingDirectory $repositoryRoot
        $output = ConvertTo-SanitizedText ($diff.StdOut + $diff.StdErr)
        $commands.Add([ordered]@{ command = "git $($diffSpec.Arguments -join ' ')"; exitCode = $diff.ExitCode; output = $output })
        if ($diff.ExitCode -eq 0) { $checks.Add((New-Check $diffSpec.Name 'passed' $diffSpec.Summary $null)) }
        else { $failed = $true; $checks.Add((New-Check $diffSpec.Name 'failed' $diffSpec.Summary.Replace('não contém', 'contém') $output)) }
    }

    $listed = Invoke-ExternalProcess -FileName 'git' -Arguments @('ls-files', '-z', '--', 'Tools', 'scripts') -WorkingDirectory $repositoryRoot
    $parseTargets = [System.Collections.Generic.List[string]]::new()
    if ($listed.ExitCode -eq 0) {
        foreach ($relativePath in @($listed.StdOut -split [string][char]0)) { if ($relativePath -match '\.ps1$') { $parseTargets.Add((Join-Path $repositoryRoot $relativePath)) } }
    }
    else { $environmentBlocked = $true; $checks.Add((New-Check 'powershell.parse' 'environmentBlocked' 'Não foi possível obter os scripts versionados.' (ConvertTo-SanitizedText $listed.StdErr))) }
    if (-not $parseTargets.Contains($PSCommandPath)) { $parseTargets.Add($PSCommandPath) }
    if (-not $environmentBlocked) {
        $parseErrors = [System.Collections.Generic.List[string]]::new()
        foreach ($target in $parseTargets) {
            $errors = $null
            [void][System.Management.Automation.Language.Parser]::ParseFile($target, [ref]$null, [ref]$errors)
            foreach ($error in @($errors)) { $parseErrors.Add("${target}:$($error.Extent.StartLineNumber): $($error.Message)") }
        }
        if ($parseErrors.Count -eq 0) { $checks.Add((New-Check 'powershell.parse' 'passed' "Parse concluído para $($parseTargets.Count) script(s)." @($parseTargets))) }
        else { $failed = $true; $checks.Add((New-Check 'powershell.parse' 'failed' 'Há erro de parse em scripts PowerShell.' @($parseErrors))) }
    }

    foreach ($unitTest in @(
        [ordered]@{ Name = 'tests.serviceSourceContract'; RelativePath = 'Tests\ServiceSourceContract\Test-ApiPlanServiceSourceContract.ps1'; Command = 'pwsh -NoProfile -File Tests/ServiceSourceContract/Test-ApiPlanServiceSourceContract.ps1'; Passed = 'Teste unitário do parser Service Source concluído.'; Failed = 'Teste unitário do parser Service Source falhou.'; Missing = 'Teste unitário do parser Service Source não encontrado.' },
        [ordered]@{ Name = 'tests.metadataIntegrity'; RelativePath = 'Tests\MetadataIntegrity\Test-ApiPlanMetadataIntegrity.ps1'; Command = 'pwsh -NoProfile -File Tests/MetadataIntegrity/Test-ApiPlanMetadataIntegrity.ps1'; Passed = 'Teste unitário da integridade B067 concluído.'; Failed = 'Teste unitário da integridade B067 falhou.'; Missing = 'Teste unitário da integridade B067 não encontrado.' },
        [ordered]@{ Name = 'tests.apiObjectOwnership'; RelativePath = 'Tests\ApiObjectOwnership\Test-ApiPlanApiObjectOwnership.ps1'; Command = 'pwsh -NoProfile -File Tests/ApiObjectOwnership/Test-ApiPlanApiObjectOwnership.ps1'; Passed = 'Teste unitário da posse B087 do API Object concluído.'; Failed = 'Teste unitário da posse B087 do API Object falhou.'; Missing = 'Teste unitário da posse B087 do API Object não encontrado.' },
        [ordered]@{ Name = 'tests.ownedObjectDescription'; RelativePath = 'Tests\OwnershipDescriptions\Test-ApiPlanOwnedObjectDescription.ps1'; Command = 'pwsh -NoProfile -File Tests/OwnershipDescriptions/Test-ApiPlanOwnedObjectDescription.ps1'; Passed = 'Teste unitário das descrições canônicas e legadas de ownership concluído.'; Failed = 'Teste unitário das descrições canônicas e legadas de ownership falhou.'; Missing = 'Teste unitário das descrições canônicas e legadas de ownership não encontrado.' },
        [ordered]@{ Name = 'tests.generatedApiRemovalPlan'; RelativePath = 'Tests\GeneratedApiRemoval\Test-ApiPlanGeneratedApiRemovalPlan.ps1'; Command = 'pwsh -NoProfile -File Tests/GeneratedApiRemoval/Test-ApiPlanGeneratedApiRemovalPlan.ps1'; Passed = 'Teste unitário do plano de remoção B086 concluído.'; Failed = 'Teste unitário do plano de remoção B086 falhou.'; Missing = 'Teste unitário do plano de remoção B086 não encontrado.' },
        [ordered]@{ Name = 'tests.scanProbe'; RelativePath = 'Tests\ScanProbe\Test-ApiPlanScanProbe.ps1'; Command = 'pwsh -NoProfile -File Tests/ScanProbe/Test-ApiPlanScanProbe.ps1'; Passed = 'Teste unitário do probe de medição B082 concluído.'; Failed = 'Teste unitário do probe de medição B082 falhou.'; Missing = 'Teste unitário do probe de medição B082 não encontrado.' },
        [ordered]@{ Name = 'tests.persistenceCore'; RelativePath = 'Tests\PersistenceProbe\Test-ApiPlanPersistenceCore.ps1'; Command = 'pwsh -NoProfile -File Tests/PersistenceProbe/Test-ApiPlanPersistenceCore.ps1'; Passed = 'Teste unitário do seam de persistência B111/F2 concluído.'; Failed = 'Teste unitário do seam de persistência B111/F2 falhou.'; Missing = 'Teste unitário do seam de persistência B111/F2 não encontrado.' },
        [ordered]@{ Name = 'tests.persistenceExecutor'; RelativePath = 'Tests\PersistenceProbe\Test-ApiPlanSaveStepExecutor.ps1'; Command = 'pwsh -NoProfile -File Tests/PersistenceProbe/Test-ApiPlanSaveStepExecutor.ps1'; Passed = 'Teste unitário do executor de persistência B111/F2 concluído.'; Failed = 'Teste unitário do executor de persistência B111/F2 falhou.'; Missing = 'Teste unitário do executor de persistência B111/F2 não encontrado.' },
        [ordered]@{ Name = 'tests.persistenceSeamCoverage'; RelativePath = 'Tests\PersistenceProbe\Test-ApiPlanPersistenceSeamCoverage.ps1'; Command = 'pwsh -NoProfile -File Tests/PersistenceProbe/Test-ApiPlanPersistenceSeamCoverage.ps1'; Passed = 'Sentinela de cobertura do seam de persistência B111/F2 concluída.'; Failed = 'Sentinela de cobertura do seam de persistência B111/F2 falhou.'; Missing = 'Sentinela de cobertura do seam de persistência B111/F2 não encontrada.' },
        [ordered]@{ Name = 'tests.operationJournalSchema'; RelativePath = 'Tests\OperationJournal\Test-ApiPlanOperationJournalSchema.ps1'; Command = 'pwsh -NoProfile -File Tests/OperationJournal/Test-ApiPlanOperationJournalSchema.ps1'; Passed = 'Teste do schema V1 e da serialização canônica do diário B111/F3 concluído.'; Failed = 'Teste do schema V1 e da serialização canônica do diário B111/F3 falhou.'; Missing = 'Teste do schema V1 e da serialização canônica do diário B111/F3 não encontrado.' },
        [ordered]@{ Name = 'tests.operationJournalCheckpoints'; RelativePath = 'Tests\OperationJournal\Test-ApiPlanOperationJournalCheckpoints.ps1'; Command = 'pwsh -NoProfile -File Tests/OperationJournal/Test-ApiPlanOperationJournalCheckpoints.ps1'; Passed = 'Teste da matriz de checkpoints do diário B111/F3 concluído.'; Failed = 'Teste da matriz de checkpoints do diário B111/F3 falhou.'; Missing = 'Teste da matriz de checkpoints do diário B111/F3 não encontrado.' },
        [ordered]@{ Name = 'tests.operationJournalGate'; RelativePath = 'Tests\OperationJournal\Test-ApiPlanOperationJournalGate.ps1'; Command = 'pwsh -NoProfile -File Tests/OperationJournal/Test-ApiPlanOperationJournalGate.ps1'; Passed = 'Teste da precedência de diagnóstico do gate estendido do diário B111/F3 concluído.'; Failed = 'Teste da precedência de diagnóstico do gate estendido do diário B111/F3 falhou.'; Missing = 'Teste da precedência de diagnóstico do gate estendido do diário B111/F3 não encontrado.' },
        [ordered]@{ Name = 'tests.operationJournalReceipts'; RelativePath = 'Tests\OperationJournal\Test-ApiPlanOperationJournalReceipts.ps1'; Command = 'pwsh -NoProfile -File Tests/OperationJournal/Test-ApiPlanOperationJournalReceipts.ps1'; Passed = 'Teste do transporte de recibos e inventário para o diário B111/F3 concluído.'; Failed = 'Teste do transporte de recibos e inventário para o diário B111/F3 falhou.'; Missing = 'Teste do transporte de recibos e inventário para o diário B111/F3 não encontrado.' },
        [ordered]@{ Name = 'tests.journalFrontierSentinel'; RelativePath = 'Tests\OperationJournal\Test-ApiPlanJournalFrontierSentinel.ps1'; Command = 'pwsh -NoProfile -File Tests/OperationJournal/Test-ApiPlanJournalFrontierSentinel.ps1'; Passed = 'Sentinela da fronteira do API Object e da identidade composta B111/F3 concluída.'; Failed = 'Sentinela da fronteira do API Object e da identidade composta B111/F3 falhou.'; Missing = 'Sentinela da fronteira do API Object e da identidade composta B111/F3 não encontrada.' },
        [ordered]@{ Name = 'tests.generatedApiRemovalPreflight'; RelativePath = 'Tests\GeneratedApiRemoval\Test-ApiPlanGeneratedApiRemovalPreflight.ps1'; Command = 'pwsh -NoProfile -File Tests/GeneratedApiRemoval/Test-ApiPlanGeneratedApiRemovalPreflight.ps1'; Passed = 'Teste unitário do preflight B086 antes do primeiro Delete concluído.'; Failed = 'Teste unitário do preflight B086 antes do primeiro Delete falhou.'; Missing = 'Teste unitário do preflight B086 antes do primeiro Delete não encontrado.' },
        [ordered]@{ Name = 'tests.b082Etapa2Safety'; RelativePath = 'Tests\GeneratedApiRemoval\Test-ApiPlanB082Etapa2Safety.ps1'; Command = 'pwsh -NoProfile -File Tests/GeneratedApiRemoval/Test-ApiPlanB082Etapa2Safety.ps1'; Passed = 'Teste textual da B082 Etapa 2 (guarda, abort, Preview→Remove, Folder) concluído.'; Failed = 'Teste textual da B082 Etapa 2 (guarda, abort, Preview→Remove, Folder) falhou.'; Missing = 'Teste textual da B082 Etapa 2 não encontrado.' },
        [ordered]@{ Name = 'tests.b082Etapa1BIndex'; RelativePath = 'Tests\GeneratedApiRemoval\Test-ApiPlanB082Etapa1BIndex.ps1'; Command = 'pwsh -NoProfile -File Tests/GeneratedApiRemoval/Test-ApiPlanB082Etapa1BIndex.ps1'; Passed = 'Teste textual da B082 Etapa 1B (índice Nível B no Remover) concluído.'; Failed = 'Teste textual da B082 Etapa 1B (índice Nível B no Remover) falhou.'; Missing = 'Teste textual da B082 Etapa 1B não encontrado.' },
        [ordered]@{ Name = 'tests.orphanMetadataRecovery'; RelativePath = 'Tests\OrphanMetadataRecovery\Test-ApiPlanOrphanMetadataRecovery.ps1'; Command = 'pwsh -NoProfile -File Tests/OrphanMetadataRecovery/Test-ApiPlanOrphanMetadataRecovery.ps1'; Passed = 'Teste do contrato da recuperação de metadata órfã B115 concluído.'; Failed = 'Teste do contrato da recuperação de metadata órfã B115 falhou.'; Missing = 'Teste do contrato da recuperação de metadata órfã B115 não encontrado.' },
        [ordered]@{ Name = 'tests.operationJournalRecovery'; RelativePath = 'Tests\OperationJournal\Test-ApiPlanRecovery.ps1'; Command = 'pwsh -NoProfile -File Tests/OperationJournal/Test-ApiPlanRecovery.ps1'; Passed = 'Teste da reidratação e da autorização de recuperação B111/F3 concluído.'; Failed = 'Teste da reidratação e da autorização de recuperação B111/F3 falhou.'; Missing = 'Teste da reidratação e da autorização de recuperação B111/F3 não encontrado.'; EnvironmentBlocked = 'Ambiente sem DLL Release ou instalação GeneXus legível para a recuperação B111/F3.' },
        [ordered]@{ Name = 'tests.removalQueue'; RelativePath = 'Tests\GeneratedApiRemoval\Test-ApiPlanRemovalQueue.ps1'; Command = 'pwsh -NoProfile -File Tests/GeneratedApiRemoval/Test-ApiPlanRemovalQueue.ps1'; Passed = 'Teste da fila de remoção por passadas B111/F3 concluído.'; Failed = 'Teste da fila de remoção por passadas B111/F3 falhou.'; Missing = 'Teste da fila de remoção por passadas B111/F3 não encontrado.'; EnvironmentBlocked = 'Ambiente sem DLL Release ou instalação GeneXus legível para a fila de remoção B111/F3.' },
        [ordered]@{ Name = 'tests.generatedApiRemovalResilience'; RelativePath = 'Tests\GeneratedApiRemoval\Test-ApiPlanGeneratedApiRemovalResilience.ps1'; Command = 'pwsh -NoProfile -File Tests/GeneratedApiRemoval/Test-ApiPlanGeneratedApiRemovalResilience.ps1'; Passed = 'Teste da remoção resiliente à ordem e do relatório parcial concluído.'; Failed = 'Teste da remoção resiliente à ordem e do relatório parcial falhou.'; Missing = 'Teste da remoção resiliente à ordem e do relatório parcial não encontrado.' },
        [ordered]@{ Name = 'tests.transactionSyncComparer'; RelativePath = 'Tests\TransactionSync\Test-ApiPlanTransactionSyncComparer.ps1'; Command = 'pwsh -NoProfile -File Tests/TransactionSync/Test-ApiPlanTransactionSyncComparer.ps1'; Passed = 'Teste unitário do diff B085 de sincronização concluído.'; Failed = 'Teste unitário do diff B085 de sincronização falhou.'; Missing = 'Teste unitário do diff B085 de sincronização não encontrado.' },
        [ordered]@{ Name = 'tests.transactionSyncFieldSelection'; RelativePath = 'Tests\TransactionSync\Test-ApiPlanTransactionSyncFieldSelection.ps1'; Command = 'pwsh -NoProfile -File Tests/TransactionSync/Test-ApiPlanTransactionSyncFieldSelection.ps1'; Passed = 'Teste unitário da seleção ordenada de campos B085 concluído.'; Failed = 'Teste unitário da seleção ordenada de campos B085 falhou.'; Missing = 'Teste unitário da seleção ordenada de campos B085 não encontrado.' },
        [ordered]@{ Name = 'tests.transactionSyncSdtMemberSequenceMatcher'; RelativePath = 'Tests\TransactionSync\Test-ApiPlanTransactionSyncSdtMemberSequenceMatcher.ps1'; Command = 'pwsh -NoProfile -File Tests/TransactionSync/Test-ApiPlanTransactionSyncSdtMemberSequenceMatcher.ps1'; Passed = 'Teste unitário do reencontro de SDT com inclusões selecionadas concluído.'; Failed = 'Teste unitário do reencontro de SDT com inclusões selecionadas falhou.'; Missing = 'Teste unitário do reencontro de SDT com inclusões selecionadas não encontrado.' },
        [ordered]@{ Name = 'tests.applicationFinalReport'; RelativePath = 'Tests\ApplicationFinalReport\Test-ApiPlanApplicationFinalReport.ps1'; Command = 'pwsh -NoProfile -File Tests/ApplicationFinalReport/Test-ApiPlanApplicationFinalReport.ps1'; Passed = 'Teste unitário do relatório final B081 concluído.'; Failed = 'Teste unitário do relatório final B081 falhou.'; Missing = 'Teste unitário do relatório final B081 não encontrado.' },
        [ordered]@{ Name = 'tests.collisionUx'; RelativePath = 'Tests\CollisionUx\Test-ApiPlanCollisionConflict.ps1'; Command = 'pwsh -NoProfile -File Tests/CollisionUx/Test-ApiPlanCollisionConflict.ps1'; Passed = 'Teste unitário da UX residual B083 de conflitos concluído.'; Failed = 'Teste unitário da UX residual B083 de conflitos falhou.'; Missing = 'Teste unitário da UX residual B083 de conflitos não encontrado.' },
        [ordered]@{ Name = 'tests.transactionFolderReuse'; RelativePath = 'Tests\TransactionFolder\Test-ApiPlanTransactionFolderReusePolicy.ps1'; Command = 'pwsh -NoProfile -File Tests/TransactionFolder/Test-ApiPlanTransactionFolderReusePolicy.ps1'; Passed = 'Teste unitário do reuso de Folder com aviso concluído.'; Failed = 'Teste unitário do reuso de Folder com aviso falhou.'; Missing = 'Teste unitário do reuso de Folder com aviso não encontrado.' },
        [ordered]@{ Name = 'tests.wizardPreferences'; RelativePath = 'Tests\WizardPreferences\Test-PrototypeWizardPreferences.ps1'; Command = 'pwsh -NoProfile -File Tests/WizardPreferences/Test-PrototypeWizardPreferences.ps1'; Passed = 'Teste unitário das preferências do wizard concluído.'; Failed = 'Teste unitário das preferências do wizard falhou.'; Missing = 'Teste unitário das preferências do wizard não encontrado.' },
        [ordered]@{ Name = 'tests.wizardRetraction'; RelativePath = 'Tests\WizardRetraction\Test-ApiPlanWizardRetraction.ps1'; Command = 'pwsh -NoProfile -File Tests/WizardRetraction/Test-ApiPlanWizardRetraction.ps1'; Passed = 'Teste do rebaixamento consciente do B108 concluído.'; Failed = 'Teste do rebaixamento consciente do B108 falhou.'; Missing = 'Teste do rebaixamento consciente do B108 não encontrado.' },
        [ordered]@{ Name = 'tests.wizardNavigation'; RelativePath = 'Tests\WizardNavigation\Test-PrototypeWizardBusinessComponentNavigationPolicy.ps1'; Command = 'pwsh -NoProfile -File Tests/WizardNavigation/Test-PrototypeWizardBusinessComponentNavigationPolicy.ps1'; Passed = 'Teste unitário da navegação do wizard concluído.'; Failed = 'Teste unitário da navegação do wizard falhou.'; Missing = 'Teste unitário da navegação do wizard não encontrado.' },
        [ordered]@{ Name = 'tests.wizardContractCreateRequired'; RelativePath = 'Tests\WizardContract\Test-PrototypeWizardCreateRequiredPrimaryKeyOptional.ps1'; Command = 'pwsh -NoProfile -File Tests/WizardContract/Test-PrototypeWizardCreateRequiredPrimaryKeyOptional.ps1'; Passed = 'Teste unitário do contrato de wizard CreateRequired concluído.'; Failed = 'Teste unitário do contrato de wizard CreateRequired falhou.'; Missing = 'Teste unitário do contrato de wizard CreateRequired não encontrado.' },
        [ordered]@{ Name = 'tests.wizardContractAutonumberCompositeKey'; RelativePath = 'Tests\WizardContract\Test-PrototypeWizardAutonumberCompositeKey.ps1'; Command = 'pwsh -NoProfile -File Tests/WizardContract/Test-PrototypeWizardAutonumberCompositeKey.ps1'; Passed = 'Teste unitário de autonumeração e chave composta concluído.'; Failed = 'Teste unitário de autonumeração e chave composta falhou.'; Missing = 'Teste unitário de autonumeração e chave composta não encontrado.' },
        [ordered]@{ Name = 'tests.wizardContractGenerationStateReader'; RelativePath = 'Tests\WizardContract\Test-ApiPlanGenerationStateReaderGetAllIndex.ps1'; Command = 'pwsh -NoProfile -File Tests/WizardContract/Test-ApiPlanGenerationStateReaderGetAllIndex.ps1'; Passed = 'Teste unitário do leitor de estado de geração concluído.'; Failed = 'Teste unitário do leitor de estado de geração falhou.'; Missing = 'Teste unitário do leitor de estado de geração não encontrado.' },
        [ordered]@{ Name = 'tests.kbIndexReuse'; RelativePath = 'Tests\KbIndexReuse\Test-ApiPlanKbIndexReuse.ps1'; Command = 'pwsh -NoProfile -File Tests/KbIndexReuse/Test-ApiPlanKbIndexReuse.ps1'; Passed = 'Teste unitário da reutilização do índice da KB concluído.'; Failed = 'Teste unitário da reutilização do índice da KB falhou.'; Missing = 'Teste unitário da reutilização do índice da KB não encontrado.' },
        [ordered]@{ Name = 'tests.writePreflightScope'; RelativePath = 'Tests\WritePreflight\Test-ApiPlanWritePreflightScope.ps1'; Command = 'pwsh -NoProfile -File Tests/WritePreflight/Test-ApiPlanWritePreflightScope.ps1'; Passed = 'Teste unitário do escopo de preflight de escrita concluído.'; Failed = 'Teste unitário do escopo de preflight de escrita falhou.'; Missing = 'Teste unitário do escopo de preflight de escrita não encontrado.' },
        [ordered]@{ Name = 'tests.writeBlockMessage'; RelativePath = 'Tests\WritePreflight\Test-ApiPlanWriteBlockMessage.ps1'; Command = 'pwsh -NoProfile -File Tests/WritePreflight/Test-ApiPlanWriteBlockMessage.ps1'; Passed = 'Mensagem de bloqueio B110 validada.'; Failed = 'Mensagem de bloqueio B110 falhou.'; Missing = 'Teste de mensagem B110 ausente.' },
        [ordered]@{ Name = 'tests.existingNamePolicy'; RelativePath = 'Tests\WritePreflight\Test-ApiPlanExistingNamePolicy.ps1'; Command = 'pwsh -NoProfile -File Tests/WritePreflight/Test-ApiPlanExistingNamePolicy.ps1'; Passed = 'Renomeação B110 validada.'; Failed = 'Renomeação B110 falhou.'; Missing = 'Teste de renomeação ausente.' },
        [ordered]@{ Name = 'tests.contractProvenance'; RelativePath = 'Tests\WritePreflight\Test-ApiPlanContractProvenance.ps1'; Command = 'pwsh -NoProfile -File Tests/WritePreflight/Test-ApiPlanContractProvenance.ps1'; Passed = 'Proveniência e gatilho T2 validados.'; Failed = 'Proveniência/T2 falhou.'; Missing = 'Teste de proveniência ausente.' },
        [ordered]@{ Name = 'tests.reconstructedAcknowledgement'; RelativePath = 'Tests\WritePreflight\Test-ReconstructedContractAcknowledgement.ps1'; Command = 'pwsh -NoProfile -File Tests/WritePreflight/Test-ReconstructedContractAcknowledgement.ps1'; Passed = 'Confirmação T2 validada.'; Failed = 'Confirmação T2 falhou.'; Missing = 'Teste de confirmação T2 ausente.' },
        [ordered]@{ Name = 'tests.b110Preflight'; RelativePath = 'Tests\WritePreflight\Test-ApiPlanB110Preflight.ps1'; Command = 'pwsh -NoProfile -File Tests/WritePreflight/Test-ApiPlanB110Preflight.ps1'; Passed = 'Código de bloqueio B110 validado.'; Failed = 'Código de bloqueio B110 falhou.'; Missing = 'Teste do código de bloqueio B110 ausente.' },
        [ordered]@{ Name = 'tests.writePreflightHierarchicalStructure'; RelativePath = 'Tests\WritePreflight\Test-ApiPlanWritePreflightHierarchicalStructure.ps1'; Command = 'pwsh -NoProfile -File Tests/WritePreflight/Test-ApiPlanWritePreflightHierarchicalStructure.ps1'; Passed = 'Teste unitário do preflight hierárquico de subnível sem nome concluído.'; Failed = 'Teste unitário do preflight hierárquico de subnível sem nome falhou.'; Missing = 'Teste unitário do preflight hierárquico de subnível sem nome não encontrado.' },
        [ordered]@{ Name = 'tests.writePreflightBusinessComponentGuard'; RelativePath = 'Tests\WritePreflight\Test-ApiPlanWritePreflightBusinessComponentGuard.ps1'; Command = 'pwsh -NoProfile -File Tests/WritePreflight/Test-ApiPlanWritePreflightBusinessComponentGuard.ps1'; Passed = 'Teste unitário da guarda B055 de Business Component concluído.'; Failed = 'Teste unitário da guarda B055 de Business Component falhou.'; Missing = 'Teste unitário da guarda B055 de Business Component não encontrado.' },
        [ordered]@{ Name = 'tests.businessComponentWriterVariableContract'; RelativePath = 'Tests\BusinessComponentWriter\Test-ApiPlanBusinessComponentWriterVariableContract.ps1'; Command = 'pwsh -NoProfile -File Tests/BusinessComponentWriter/Test-ApiPlanBusinessComponentWriterVariableContract.ps1'; Passed = 'Teste unitário do contrato de variáveis do writer Business Component concluído.'; Failed = 'Teste unitário do contrato de variáveis do writer Business Component falhou.'; Missing = 'Teste unitário do contrato de variáveis do writer Business Component não encontrado.' },
        [ordered]@{ Name = 'tests.listProcedureReencounterPolicy'; RelativePath = 'Tests\ListProcedure\Test-ApiPlanListProcedureReencounterPolicy.ps1'; Command = 'pwsh -NoProfile -File Tests/ListProcedure/Test-ApiPlanListProcedureReencounterPolicy.ps1'; Passed = 'Teste unitário do reencontro B070 de List concluído.'; Failed = 'Teste unitário do reencontro B070 de List falhou.'; Missing = 'Teste unitário do reencontro B070 de List não encontrado.' },
        [ordered]@{ Name = 'tests.requiredMemberSemantics'; RelativePath = 'Tests\RequiredSemantics\Test-RequiredMemberSemanticsConsistency.ps1'; Command = 'pwsh -NoProfile -File Tests/RequiredSemantics/Test-RequiredMemberSemanticsConsistency.ps1'; Passed = 'Teste unitário da coerência semântica de Required concluído.'; Failed = 'Teste unitário da coerência semântica de Required falhou.'; Missing = 'Teste unitário da coerência semântica de Required não encontrado.' },
        [ordered]@{ Name = 'tests.openApiContractMarks'; RelativePath = 'Tests\OpenApiContract\Test-ApiPlanOpenApiContractMarks.ps1'; Command = 'pwsh -NoProfile -File Tests/OpenApiContract/Test-ApiPlanOpenApiContractMarks.ps1'; Passed = 'Teste unitário das marcações do contrato OpenAPI concluído.'; Failed = 'Teste unitário das marcações do contrato OpenAPI falhou.'; Missing = 'Teste unitário das marcações do contrato OpenAPI não encontrado.' },
        [ordered]@{ Name = 'tests.openApiClientContractValidity'; RelativePath = 'Tests\OpenApiContract\Test-OpenApiClientContractValidity.ps1'; Command = 'pwsh -NoProfile -File Tests/OpenApiContract/Test-OpenApiClientContractValidity.ps1'; Passed = 'Teste unitário da validade do contrato de cliente OpenAPI concluído.'; Failed = 'Teste unitário da validade do contrato de cliente OpenAPI falhou.'; Missing = 'Teste unitário da validade do contrato de cliente OpenAPI não encontrado.' },
        [ordered]@{ Name = 'tests.generationBaseline'; RelativePath = 'Tests\GenerationBaseline\Test-ApiPlanGenerationBaseline.ps1'; Command = 'pwsh -NoProfile -File Tests/GenerationBaseline/Test-ApiPlanGenerationBaseline.ps1'; Passed = 'Teste unitário da linha de base de geração (Fase 0) concluído.'; Failed = 'Teste unitário da linha de base de geração (Fase 0) falhou.'; Missing = 'Teste unitário da linha de base de geração (Fase 0) não encontrado.'; EnvironmentBlocked = 'Ambiente sem DLL Release ou instalação GeneXus legível para a linha de base offline.' },
        [ordered]@{ Name = 'tests.transactionStructure'; RelativePath = 'Tests\TransactionStructure\Test-TransactionStructureReader.ps1'; Command = 'pwsh -NoProfile -File Tests/TransactionStructure/Test-TransactionStructureReader.ps1'; Passed = 'Teste unitário da leitura hierárquica B095 concluído.'; Failed = 'Teste unitário da leitura hierárquica B095 falhou.'; Missing = 'Teste unitário da leitura hierárquica B095 não encontrado.'; EnvironmentBlocked = 'Ambiente sem DLL Release ou instalação GeneXus legível para a leitura hierárquica B095.' },
        [ordered]@{ Name = 'tests.sdtHierarchicalPlan'; RelativePath = 'Tests\SdtHierarchicalPlan\Test-ApiPlanSdtHierarchicalPlan.ps1'; Command = 'pwsh -NoProfile -File Tests/SdtHierarchicalPlan/Test-ApiPlanSdtHierarchicalPlan.ps1'; Passed = 'Teste unitário do plano de SDT hierárquico B096 concluído.'; Failed = 'Teste unitário do plano de SDT hierárquico B096 falhou.'; Missing = 'Teste unitário do plano de SDT hierárquico B096 não encontrado.'; EnvironmentBlocked = 'Ambiente sem DLL Release ou instalação GeneXus legível para o plano de SDT hierárquico B096.' },
        [ordered]@{ Name = 'tests.businessComponentHierarchical'; RelativePath = 'Tests\BusinessComponentHierarchical\Test-ApiPlanBusinessComponentHierarchical.ps1'; Command = 'pwsh -NoProfile -File Tests/BusinessComponentHierarchical/Test-ApiPlanBusinessComponentHierarchical.ps1'; Passed = 'Teste unitário do Source BC hierárquico B097 concluído.'; Failed = 'Teste unitário do Source BC hierárquico B097 falhou.'; Missing = 'Teste unitário do Source BC hierárquico B097 não encontrado.'; EnvironmentBlocked = 'Ambiente sem DLL Release ou instalação GeneXus legível para o Source BC hierárquico B097.' },
        [ordered]@{ Name = 'tests.listHierarchical'; RelativePath = 'Tests\ListHierarchical\Test-ApiPlanListHierarchical.ps1'; Command = 'pwsh -NoProfile -File Tests/ListHierarchical/Test-ApiPlanListHierarchical.ps1'; Passed = 'Teste unitário do List hierárquico B098 concluído.'; Failed = 'Teste unitário do List hierárquico B098 falhou.'; Missing = 'Teste unitário do List hierárquico B098 não encontrado.'; EnvironmentBlocked = 'Ambiente sem DLL Release ou instalação GeneXus legível para o List hierárquico B098.' },
        [ordered]@{ Name = 'tests.wizardHierarchical'; RelativePath = 'Tests\WizardHierarchical\Test-ApiPlanHierarchicalWizardSelection.ps1'; Command = 'pwsh -NoProfile -File Tests/WizardHierarchical/Test-ApiPlanHierarchicalWizardSelection.ps1'; Passed = 'Teste unitário da seleção hierárquica do Wizard B099a concluído.'; Failed = 'Teste unitário da seleção hierárquica do Wizard B099a falhou.'; Missing = 'Teste unitário da seleção hierárquica do Wizard B099a não encontrado.'; EnvironmentBlocked = 'Ambiente sem DLL Release ou instalação GeneXus legível para a seleção hierárquica do Wizard B099a.' },
        [ordered]@{ Name = 'tests.wizardLifecycle'; RelativePath = 'Tests\WizardLifecycle\Test-ApiPlanWizardHierarchicalLifecycle.ps1'; Command = 'pwsh -NoProfile -File Tests/WizardLifecycle/Test-ApiPlanWizardHierarchicalLifecycle.ps1'; Passed = 'Teste unitário do ciclo de vida hierárquico do Wizard (Fase 7) concluído.'; Failed = 'Teste unitário do ciclo de vida hierárquico do Wizard (Fase 7) falhou.'; Missing = 'Teste unitário do ciclo de vida hierárquico do Wizard (Fase 7) não encontrado.' },
        [ordered]@{ Name = 'tests.metadataHierarchical'; RelativePath = 'Tests\MetadataHierarchical\Test-ApiPlanMetadataLevels.ps1'; Command = 'pwsh -NoProfile -File Tests/MetadataHierarchical/Test-ApiPlanMetadataLevels.ps1'; Passed = 'Teste unitário da metadata hierárquica B099b concluído.'; Failed = 'Teste unitário da metadata hierárquica B099b falhou.'; Missing = 'Teste unitário da metadata hierárquica B099b não encontrado.'; EnvironmentBlocked = 'Ambiente sem DLL Release ou instalação GeneXus legível para a metadata hierárquica B099b.' },
        [ordered]@{ Name = 'tests.wizardContractNoAcceptRuleReader'; RelativePath = 'Tests\WizardContract\Test-PrototypeWizardNoAcceptRuleReader.ps1'; Command = 'pwsh -NoProfile -File Tests/WizardContract/Test-PrototypeWizardNoAcceptRuleReader.ps1'; Passed = 'Teste unitário da leitura de regras NoAccept concluído.'; Failed = 'Teste unitário da leitura de regras NoAccept falhou.'; Missing = 'Teste unitário da leitura de regras NoAccept não encontrado.' },
        [ordered]@{ Name = 'tests.wizardContractNoAcceptRequestEligibility'; RelativePath = 'Tests\WizardContract\Test-NoAcceptRequestEligibilityContract.ps1'; Command = 'pwsh -NoProfile -File Tests/WizardContract/Test-NoAcceptRequestEligibilityContract.ps1'; Passed = 'Teste unitário da elegibilidade de requests NoAccept concluído.'; Failed = 'Teste unitário da elegibilidade de requests NoAccept falhou.'; Missing = 'Teste unitário da elegibilidade de requests NoAccept não encontrado.' },
        [ordered]@{ Name = 'tests.wizardContractExistingApiFilters'; RelativePath = 'Tests\WizardContract\Test-PrototypeWizardExistingApiFilters.ps1'; Command = 'pwsh -NoProfile -File Tests/WizardContract/Test-PrototypeWizardExistingApiFilters.ps1'; Passed = 'Teste unitário dos filtros e restauração de API existente do wizard concluído.'; Failed = 'Teste unitário dos filtros e restauração de API existente do wizard falhou.'; Missing = 'Teste unitário dos filtros e restauração de API existente do wizard não encontrado.' },
        [ordered]@{ Name = 'tests.wizardContractServiceSourceParsing'; RelativePath = 'Tests\WizardContract\Test-PrototypeWizardServiceSourceParsing.ps1'; Command = 'pwsh -NoProfile -File Tests/WizardContract/Test-PrototypeWizardServiceSourceParsing.ps1'; Passed = 'Teste unitário do parser de Service Source do wizard concluído.'; Failed = 'Teste unitário do parser de Service Source do wizard falhou.'; Missing = 'Teste unitário do parser de Service Source do wizard não encontrado.' },
        [ordered]@{ Name = 'tests.extensionAssemblyInventory'; RelativePath = 'Tests\ExtensionAssemblyInventory\Test-ExtensionAssemblyInventory.ps1'; Command = 'pwsh -NoProfile -File Tests/ExtensionAssemblyInventory/Test-ExtensionAssemblyInventory.ps1'; Passed = 'Teste unitário do inventário offline da assembly concluído.'; Failed = 'Teste unitário do inventário offline da assembly falhou.'; Missing = 'Teste unitário do inventário offline da assembly não encontrado.' },
        [ordered]@{ Name = 'tests.installationBatPathHandling'; RelativePath = 'Tests\Installation\Test-InstallExtensionBatPathHandling.ps1'; Command = 'pwsh -NoProfile -File Tests/Installation/Test-InstallExtensionBatPathHandling.ps1'; Passed = 'Teste unitário do tratamento de caminhos dos BATs concluído.'; Failed = 'Teste unitário do tratamento de caminhos dos BATs falhou.'; Missing = 'Teste unitário do tratamento de caminhos dos BATs não encontrado.' },
        [ordered]@{ Name = 'tests.extensionLanguage'; RelativePath = 'Tests\Localization\Test-ExtensionLanguage.ps1'; Command = 'pwsh -NoProfile -File Tests/Localization/Test-ExtensionLanguage.ps1'; Passed = 'Teste unitário da resolução do idioma da extensão concluído.'; Failed = 'Teste unitário da resolução do idioma da extensão falhou.'; Missing = 'Teste unitário da resolução do idioma da extensão não encontrado.' },
        [ordered]@{ Name = 'tests.extensionOutputLocalization'; RelativePath = 'Tests\Localization\Test-ExtensionOutputLocalization.ps1'; Command = 'pwsh -NoProfile -File Tests/Localization/Test-ExtensionOutputLocalization.ps1'; Passed = 'Teste unitário da localização do Output da extensão concluído.'; Failed = 'Teste unitário da localização do Output da extensão falhou.'; Missing = 'Teste unitário da localização do Output da extensão não encontrado.' },
        [ordered]@{ Name = 'tests.outputLocalizationSelfConsistency'; RelativePath = 'Tests\Localization\Test-ExtensionOutputLocalizationSelfConsistency.ps1'; Command = 'pwsh -NoProfile -File Tests/Localization/Test-ExtensionOutputLocalizationSelfConsistency.ps1'; Passed = 'Catálogo de saída exercido contra si mesmo: sem recorte entre entradas e sem Source duplicado.'; Failed = 'Catálogo de saída inconsistente consigo mesmo: alguma entrada recorta outra, ou há Source duplicado.'; Missing = 'Teste de auto-consistência do catálogo de saída não encontrado.' },
        [ordered]@{ Name = 'tests.issueForms'; RelativePath = 'Tests\IssueForms\Test-GitHubIssueFormsYaml.ps1'; Command = 'pwsh -NoProfile -File Tests/IssueForms/Test-GitHubIssueFormsYaml.ps1'; Passed = 'Teste unitário dos YAML / Issue Forms do GitHub concluído.'; Failed = 'Teste unitário dos YAML / Issue Forms do GitHub falhou.'; Missing = 'Teste unitário dos YAML / Issue Forms do GitHub não encontrado.'; EnvironmentBlocked = 'Ambiente sem python3/pyyaml para parse real dos YAML / Issue Forms.' },
        [ordered]@{ Name = 'tests.textPatch'; RelativePath = 'Tests\TextPatch\Test-ApplyTextPatch.ps1'; Command = 'pwsh -NoProfile -File Tests/TextPatch/Test-ApplyTextPatch.ps1'; Passed = 'Teste unitário da edição textual ancorada B122 concluído.'; Failed = 'Teste unitário da edição textual ancorada B122 falhou.'; Missing = 'Teste unitário da edição textual ancorada B122 não encontrado.' },
        [ordered]@{ Name = 'tests.b128ReferenceTokenizer'; RelativePath = 'Tests\PrePushChecker\Test-B128ReferenceTokenizer.ps1'; Command = 'pwsh -NoProfile -File Tests/PrePushChecker/Test-B128ReferenceTokenizer.ps1'; Passed = 'Teste do tokenizer compartilhado de referências C# B128 concluído.'; Failed = 'Teste do tokenizer compartilhado de referências C# B128 falhou.'; Missing = 'Teste do tokenizer compartilhado de referências C# B128 não encontrado.' }
    )) {
        $testPath = Join-Path $repositoryRoot $unitTest.RelativePath
        if (Test-Path -LiteralPath $testPath -PathType Leaf) {
            $testResult = Invoke-ExternalProcess -FileName 'pwsh' -Arguments @('-NoProfile', '-File', $testPath) -WorkingDirectory $repositoryRoot
            $testOutput = ConvertTo-SanitizedText ($testResult.StdOut + $testResult.StdErr)
            $commands.Add([ordered]@{ command = $unitTest.Command; exitCode = $testResult.ExitCode; output = $testOutput })
            if ($testResult.ExitCode -eq 0) { $checks.Add((New-Check $unitTest.Name 'passed' $unitTest.Passed $testOutput)) }
            elseif ($testResult.ExitCode -eq 2) {
                $environmentBlocked = $true
                $blockedSummary = if ($unitTest.Contains('EnvironmentBlocked')) { $unitTest.EnvironmentBlocked } else { "Ambiente incompleto para o check $($unitTest.Name)." }
                $checks.Add((New-Check $unitTest.Name 'environmentBlocked' $blockedSummary $testOutput))
            }
            else { $failed = $true; $checks.Add((New-Check $unitTest.Name 'failed' $unitTest.Failed $testOutput)) }
        }
        else {
            $failed = $true
            $checks.Add((New-Check $unitTest.Name 'failed' $unitTest.Missing $testPath))
        }
    }

    # B129 — guarda da D15: Package.cs não pode conter #if.
    $packageSource = Join-Path $repositoryRoot 'Src\Extension\Package.cs'
    if (-not (Test-Path -LiteralPath $packageSource -PathType Leaf)) {
        $failed = $true
        $checks.Add((New-Check 'source.packageNoIfDirective' 'failed' 'Src/Extension/Package.cs não encontrado.' ([ordered]@{ kind = 'packageSourceMissing' })))
    }
    else {
        $ifLines = @(Get-B129IfDirectiveLines -Lines @(Get-Content -LiteralPath $packageSource))
        if ($ifLines.Count -eq 0) { $checks.Add((New-Check 'source.packageNoIfDirective' 'passed' 'Package.cs não contém diretiva #if (D15).' $null)) }
        else {
            $failed = $true
            $checks.Add((New-Check 'source.packageNoIfDirective' 'failed' 'Package.cs contém diretiva #if, proibida pela D15.' ([ordered]@{ kind = 'ifDirectiveFound'; lines = $ifLines })))
        }
    }

    $dotnetStatus = @{}
    foreach ($dotnetSpec in @(
        [ordered]@{ Name = 'dotnet.restore'; Phase = 'restore'; Arguments = @('restore', 'Src\GenexusOpenApiBuilder.sln', '--locked-mode'); Command = 'dotnet restore Src\GenexusOpenApiBuilder.sln --locked-mode' },
        [ordered]@{ Name = 'dotnet.build'; Phase = 'build'; Arguments = @('build', 'Src\GenexusOpenApiBuilder.sln', '--configuration', 'Release', '--no-restore'); Command = 'dotnet build Src\GenexusOpenApiBuilder.sln --configuration Release --no-restore' }
    )) {
        $commandResult = Invoke-ExternalProcess -FileName 'dotnet' -Arguments $dotnetSpec.Arguments -WorkingDirectory $repositoryRoot
        $output = ConvertTo-SanitizedText ($commandResult.StdOut + $commandResult.StdErr)
        Add-DiagnosticWarnings -Output $output
        $commands.Add([ordered]@{ command = $dotnetSpec.Command; exitCode = $commandResult.ExitCode; output = $output })
        if ($commandResult.ExitCode -eq 0) { $dotnetStatus[$dotnetSpec.Name] = 'passed'; $checks.Add((New-Check $dotnetSpec.Name 'passed' "$($dotnetSpec.Phase) concluído." $null)); continue }
        $kind = Get-FailureKind -Output $output -Phase $dotnetSpec.Phase
        $status = if ($kind -in @('networkOrFeedUnavailable', 'sdkUnavailable')) { 'environmentBlocked' } else { 'failed' }
        if ($status -eq 'environmentBlocked') { $environmentBlocked = $true } else { $failed = $true }
        $dotnetStatus[$dotnetSpec.Name] = $status
        $checks.Add((New-Check $dotnetSpec.Name $status "$($dotnetSpec.Phase) falhou: $kind." $output))
    }

    # B129 — paridade dos itens Compile avaliados. Roda sempre: só avalia, não depende de restore.
    $srcRoot = Join-Path $repositoryRoot 'Src'
    $parityProjects = [ordered]@{
        canonical = 'Src\Extension\GenexusOpenApiBuilder.Extension.csproj'
        satellite = 'Src\Extension\GenexusOpenApiBuilder.Extension.Gx18u13.csproj'
    }
    $presentProjects = @($parityProjects.Keys | Where-Object { Test-Path -LiteralPath (Join-Path $repositoryRoot $parityProjects[$_]) -PathType Leaf })
    if ($presentProjects.Count -eq 0) {
        $checks.Add((New-Check 'msbuild.compileSetParity' 'skipped' 'Nenhum dos dois .csproj da extensão existe.' ([ordered]@{ kind = 'projectsAbsent' })))
    }
    elseif ($presentProjects.Count -eq 1) {
        $failed = $true
        $checks.Add((New-Check 'msbuild.compileSetParity' 'failed' 'Só um dos dois .csproj da extensão existe.' ([ordered]@{ kind = 'projectMissing'; present = $presentProjects })))
    }
    else {
        $parityEvidence = [ordered]@{ kind = $null; targetFrameworks = [ordered]@{}; itemCounts = [ordered]@{} }
        $parityPaths = @{}
        $parityProblem = $null
        foreach ($projectName in $parityProjects.Keys) {
            $projectPath = $parityProjects[$projectName]
            $propertyResult = Invoke-ExternalProcess -FileName 'dotnet' -Arguments @('msbuild', $projectPath, '-getProperty:TargetFramework', '-getProperty:TargetFrameworks') -WorkingDirectory $repositoryRoot
            # stdout de sucesso não entra em commands: o JSON do -getItem tem ~100 KB. Em falha, entra inteiro.
            $commands.Add([ordered]@{ command = "dotnet msbuild $projectPath -getProperty:TargetFramework -getProperty:TargetFrameworks"; exitCode = $propertyResult.ExitCode; output = ConvertTo-SanitizedText $(if ($propertyResult.ExitCode -eq 0) { $propertyResult.StdErr } else { $propertyResult.StdOut + $propertyResult.StdErr }) })
            if ($propertyResult.ExitCode -ne 0) { $parityProblem = [ordered]@{ project = $projectName; result = $propertyResult; classification = Get-B129FailureClassification -StdOut $propertyResult.StdOut -StdErr $propertyResult.StdErr -RepositoryRoot $repositoryRoot }; break }
            $target = Get-B129TargetFramework $propertyResult.StdOut
            if (-not $target.Readable) { $parityProblem = [ordered]@{ project = $projectName; result = $propertyResult; classification = [pscustomobject]@{ Kind = 'unreadableOutput'; Status = 'failed' } }; break }
            $parityEvidence.targetFrameworks[$projectName] = $target.Target

            $itemResult = Invoke-ExternalProcess -FileName 'dotnet' -Arguments @('msbuild', $projectPath, '-getItem:Compile', '-p:Configuration=Release', "-p:TargetFramework=$($target.Target)") -WorkingDirectory $repositoryRoot
            $commands.Add([ordered]@{ command = "dotnet msbuild $projectPath -getItem:Compile -p:Configuration=Release -p:TargetFramework=$($target.Target)"; exitCode = $itemResult.ExitCode; output = ConvertTo-SanitizedText $(if ($itemResult.ExitCode -eq 0) { $itemResult.StdErr } else { $itemResult.StdOut + $itemResult.StdErr }) })
            if ($itemResult.ExitCode -ne 0) { $parityProblem = [ordered]@{ project = $projectName; result = $itemResult; classification = Get-B129FailureClassification -StdOut $itemResult.StdOut -StdErr $itemResult.StdErr -RepositoryRoot $repositoryRoot }; break }
            $items = Get-B129CompileItems -Text $itemResult.StdOut -SrcRoot $srcRoot
            if (-not $items.Readable) { $parityProblem = [ordered]@{ project = $projectName; result = $itemResult; classification = [pscustomobject]@{ Kind = 'unreadableOutput'; Status = 'failed' } }; break }
            $parityPaths[$projectName] = $items.Paths
            $parityEvidence.itemCounts[$projectName] = $items.Paths.Count
        }
        if ($null -ne $parityProblem) {
            $parityEvidence.kind = $parityProblem.classification.Kind
            $parityEvidence.project = $parityProblem.project
            $parityEvidence.output = ConvertTo-SanitizedText ($parityProblem.result.StdOut + $parityProblem.result.StdErr)
            if ($parityProblem.classification.Status -eq 'environmentBlocked') { $environmentBlocked = $true } else { $failed = $true }
            $checks.Add((New-Check 'msbuild.compileSetParity' $parityProblem.classification.Status "A avaliação dos itens Compile falhou: $($parityProblem.classification.Kind)." $parityEvidence))
        }
        else {
            $comparison = Compare-B129CompileSets -CanonicalPaths $parityPaths['canonical'] -SatellitePaths $parityPaths['satellite']
            if ($comparison.Passed) {
                $parityEvidence.Remove('kind')
                $checks.Add((New-Check 'msbuild.compileSetParity' 'passed' 'Os itens Compile avaliados dos projetos canônico e satélite são equivalentes.' $parityEvidence))
            }
            else {
                $failed = $true
                $parityEvidence.kind = 'parityMismatch'
                $parityEvidence.onlyCanonical = $comparison.OnlyCanonical
                $parityEvidence.onlySatellite = $comparison.OnlySatellite
                $parityEvidence.forbiddenInCanonical = $comparison.ForbiddenInCanonical
                $parityEvidence.forbiddenInSatellite = $comparison.ForbiddenInSatellite
                $parityEvidence.duplicates = $comparison.Duplicates
                $paritySummary = 'Os itens Compile avaliados divergem entre os projetos canônico e satélite.'
                if ($comparison.ForbiddenInCanonical.Count -gt 0) { $paritySummary += ' O projeto canônico compila código de Line.Gx18u13; pela D46, ao criar Line.* o canônico passa a EnableDefaultCompileItems=false e importa Compile.Shared.props.' }
                $checks.Add((New-Check 'msbuild.compileSetParity' 'failed' $paritySummary $parityEvidence))
            }
        }
    }

    # B129 — build da DLL satélite U13. Precedência: contrato do .props, falha canônica, estado das refs.
    $satelliteProjectDirectory = Join-Path $repositoryRoot 'Src\Extension'
    $satelliteLibDirectory = Join-Path $repositoryRoot 'Src\Lib\Gx18u13'
    $contract = Test-B129ReferencesContract -PropsPath (Join-Path $satelliteProjectDirectory 'Lib.Gx18u13.References.props') -ProjectDirectory $satelliteProjectDirectory -LibDirectory $satelliteLibDirectory
    $refsState = Get-B129SatelliteRefsState -Contract $contract -LibDirectory $satelliteLibDirectory
    $satelliteRefs = $refsState.State
    $satelliteEvidence = [ordered]@{
        kind = $null
        refsState = $refsState.State
        refsExpected = @($contract.ExpectedFiles | ForEach-Object { [System.IO.Path]::GetRelativePath($repositoryRoot, $_).Replace('\', '/') })
        refsMissing = @($refsState.Missing | ForEach-Object { [System.IO.Path]::GetRelativePath($repositoryRoot, $_).Replace('\', '/') })
    }
    if (-not $contract.Valid) {
        $failed = $true
        $satelliteEvidence.kind = 'propsContractViolation'
        $satelliteEvidence.violations = $contract.Violations
        $checks.Add((New-Check 'dotnet.buildSatellite' 'failed' 'O Lib.Gx18u13.References.props viola o contrato D34; o satélite não foi compilado.' $satelliteEvidence))
    }
    elseif ($dotnetStatus['dotnet.restore'] -ne 'passed') {
        $satelliteEvidence.kind = 'canonicalRestoreFailed'
        $checks.Add((New-Check 'dotnet.buildSatellite' 'skipped' 'O restore canônico falhou; o satélite não foi compilado.' $satelliteEvidence))
    }
    elseif ($dotnetStatus['dotnet.build'] -ne 'passed') {
        $satelliteEvidence.kind = 'canonicalBuildFailed'
        $checks.Add((New-Check 'dotnet.buildSatellite' 'skipped' 'O build canônico falhou; o satélite não foi compilado.' $satelliteEvidence))
    }
    elseif ($refsState.State -eq 'absent') {
        $satelliteEvidence.kind = 'satelliteRefsAbsent'
        $checks.Add((New-Check 'dotnet.buildSatellite' 'skipped' 'Src/Lib/Gx18u13 não existe neste clone; a compilação da DLL satélite U13 não foi verificada.' $satelliteEvidence))
    }
    elseif ($refsState.State -eq 'incomplete') {
        $environmentBlocked = $true
        $satelliteEvidence.kind = 'satelliteRefsIncomplete'
        $checks.Add((New-Check 'dotnet.buildSatellite' 'environmentBlocked' 'Src/Lib/Gx18u13 existe, mas falta referência pinada. Repetir não resolve: repopule a pasta a partir da instalação U13 (D44).' $satelliteEvidence))
    }
    else {
        $satelliteCommand = 'dotnet build Src\GenexusOpenApiBuilder.Gx18u13.sln --configuration Release -nodeReuse:false -tl:off'
        $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
        $satelliteResult = Invoke-ExternalProcess -FileName 'dotnet' -Arguments @('build', 'Src\GenexusOpenApiBuilder.Gx18u13.sln', '--configuration', 'Release', '-nodeReuse:false', '-tl:off') -WorkingDirectory $repositoryRoot -Environment @{ DOTNET_CLI_UI_LANGUAGE = 'en' }
        $stopwatch.Stop()
        $satelliteOutput = ConvertTo-SanitizedText ($satelliteResult.StdOut + $satelliteResult.StdErr)
        $commands.Add([ordered]@{ command = "DOTNET_CLI_UI_LANGUAGE=en $satelliteCommand"; exitCode = $satelliteResult.ExitCode; output = $satelliteOutput })
        # A saída do satélite não passa por Add-DiagnosticWarnings: só pelo classificador B129.
        $satelliteWarnings = Get-B129SatelliteWarnings -Output $satelliteOutput
        foreach ($entry in $satelliteWarnings.Warnings) { $warnings.Add($entry) }
        $satelliteEvidence.knownWarnings = $satelliteWarnings.KnownWarnings
        $satelliteEvidence.headerLanguage = $satelliteWarnings.HeaderLanguage
        $satelliteEvidence.warningOccurrences = $satelliteWarnings.Occurrences
        $satelliteEvidence.unknownWarningGroups = $satelliteWarnings.UnknownGroups
        $satelliteEvidence.durationMs = $stopwatch.ElapsedMilliseconds
        if ($satelliteResult.ExitCode -eq 0) {
            $satelliteEvidence.Remove('kind')
            $checks.Add((New-Check 'dotnet.buildSatellite' 'passed' 'Build Release da solution satélite U13 concluído.' $satelliteEvidence))
        }
        else {
            $classification = Get-B129FailureClassification -StdOut $satelliteResult.StdOut -StdErr $satelliteResult.StdErr -RepositoryRoot $repositoryRoot
            $satelliteEvidence.kind = $classification.Kind
            $satelliteSummary = switch ($classification.Kind) {
                'fileLocked' { 'Arquivo em uso no build satélite. Rode dotnet build-server shutdown e repita; se persistir com a IDE GeneXus aberta, feche-a (causa 1 da seção «Build local da extensão» do AGENTS.md).' }
                'accessDenied' { 'Acesso negado no build satélite. Pare e reporte; repetir não resolve (causa 2 da seção «Build local da extensão» do AGENTS.md).' }
                default { "Build Release da solution satélite U13 falhou: $($classification.Kind)." }
            }
            if ($classification.Status -eq 'environmentBlocked') { $environmentBlocked = $true } else { $failed = $true }
            $checks.Add((New-Check 'dotnet.buildSatellite' $classification.Status $satelliteSummary $satelliteEvidence))
        }
    }
}
catch {
    $environmentBlocked = $true
    $checks.Add((New-Check 'checker.execution' 'environmentBlocked' 'O checker não conseguiu concluir sua execução.' (ConvertTo-SanitizedText $_.Exception.Message)))
}
finally {
    try {
        $postStatus = Get-GitStatusSnapshot -WorkingDirectory $repositoryRoot
        $gitContext.newNonIgnoredChanges = @($postStatus | Where-Object { $_ -notin $gitContext.preexistingChanges })
        if ($gitContext.newNonIgnoredChanges.Count -gt 0) { $failed = $true; $checks.Add((New-Check 'git.statusPost' 'failed' 'O checker deixou mudanças novas não ignoradas.' $gitContext.newNonIgnoredChanges)) }
        else { $checks.Add((New-Check 'git.statusPost' 'passed' 'O checker não deixou mudanças novas não ignoradas.' $null)) }
    }
    catch { $environmentBlocked = $true; $checks.Add((New-Check 'git.statusPost' 'environmentBlocked' 'Não foi possível comparar o status Git final.' (ConvertTo-SanitizedText $_.Exception.Message))) }
}

$currentFront = $null
$checkpoint = Join-Path $repositoryRoot 'Docs\STATUS_ATUAL_E_PROXIMO_PASSO.md'
if (Test-Path -LiteralPath $checkpoint -PathType Leaf) {
    $checkpointText = Get-Content -LiteralPath $checkpoint -Raw
    $nextAction = [regex]::Match($checkpointText, '(?ms)^## Próxima ação única\s*(?<content>.*?)(?=^## |\z)')
    if ($nextAction.Success) {
        # Recorte deliberado: só spikes B000-B006. Ampliar para B097+ faria todo commit do checkpoint sair incomplete.
        $front = [regex]::Match($nextAction.Groups['content'].Value, '\b(B00[0-6])\b')
        if ($front.Success) { $currentFront = $front.Value }
    }
}
$manualRequired = @(Get-ManualRequirements -WorkingDirectory $repositoryRoot -CurrentFront $currentFront)
foreach ($evidenceWarning in @(Get-EvidenceDocWarnings -RepositoryRoot $repositoryRoot)) { $warnings.Add($evidenceWarning) }
foreach ($changelogWarning in @(Get-B128ChangelogWarnings)) { $warnings.Add($changelogWarning) }
$incompleteReasons = [System.Collections.Generic.List[string]]::new()
if ($workingTreeDirty) { $incompleteReasons.Add('workingTreeDirty') }
if ($manualRequired.Count -gt 0) { $incompleteReasons.Add('manualRequired') }
$incomplete = $incompleteReasons.Count -gt 0
if ($environmentBlocked) { $overallStatus = 'environmentBlocked'; $exitCode = 2; $pushReadiness = 'environmentBlocked' }
elseif ($failed) { $overallStatus = 'failed'; $exitCode = 1; $pushReadiness = 'blocked' }
elseif ($incomplete) { $overallStatus = 'incomplete'; $exitCode = 3; $pushReadiness = 'blocked' }
else { $overallStatus = 'passed'; $exitCode = 0; $pushReadiness = if ($Fetch) { 'readyRemote' } else { 'readyLocal' } }
$localReadiness = if ($overallStatus -eq 'passed') { 'ready' } else { 'blocked' }

[ordered]@{
    status = $overallStatus
    exitCode = $exitCode
    pushReadiness = $pushReadiness
    localReadiness = $localReadiness
    remoteReadiness = $remoteReadiness
    remoteFetchStatus = $remoteFetchStatus
    gitContext = $gitContext
    satelliteRefs = $satelliteRefs
    commands = @($commands)
    checks = @($checks)
    warnings = @($warnings)
    incompleteReasons = @($incompleteReasons)
    manualRequired = @($manualRequired)
    notCovered = @('Referências legadas deslocadas permanecem sem migração e sem alerta se não aumentarem globalmente.', 'Prosa sem padrão reconhecível, variantes Markdown/HTML fora da gramática e linhas em arquivos fora de Docs/ ficam fora da detecção.', 'Arquivo.cs(linha,coluna) e Arquivo.cs:line N ficam fora da detecção.', 'A heurística CHANGELOG pode ter falsos negativos, inclusive referências sem CHANGELOG adjacente, e falsos positivos.', 'O check não prova que o texto citado descreve corretamente o comportamento semântico do código.', 'Validação funcional na IDE GeneXus, acesso a KB, instalação de DLL e scripts em Tools não são executados.', 'manualRequired e workingTreeDirty exigem revisão humana; não comprovam fechamento semântico.', 'currentFront/manualRequired só reconhecem spike B000-B006 vigente no checkpoint; lista vazia com próxima ação B007+ é esperada e não substitui a revisão semântica.', 'aviso de evidência (evidence-doc-required:*) não comprova fechamento semântico.', 'Sem Src/Lib/Gx18u13, a compilação da DLL satélite U13 não é verificada (check skipped).', 'satelliteRefs=complete indica referências pinadas presentes, não a identidade U13 delas; proveniência fica com a D31 no corte.', 'A paridade compara itens Compile avaliados, só no primeiro alvo de cada projeto; não cobre targets de geração, flags de compilação, recurso .package, carimbo GxLine nem PackageCompatibility.', 'Em máquina sem o targeting pack net471, o restore do satélite pode depender do feed.', '-nodeReuse:false não encerra o VBCSCompiler; só dotnet build-server shutdown cobre os dois processos da causa 1 do AGENTS.md, e o checker não o executa.', 'Só o Lib.Gx18u13.References.props é validado; Reference declarado direto no csproj satélite não passa pelo contrato D34.', 'Na fixture do meta-teste, o multi-alvo do canônico vem de TargetFrameworks declarado, não do SDK GeneXus.', 'A guarda de #if lê por linha e não distingue comentário nem string.', 'Divergência de comportamento do SDK U13 em runtime não é coberta por gate de build.')
} | ConvertTo-Json -Depth 8

exit $exitCode
