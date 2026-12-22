[CmdletBinding()]
param(
    [string]$PackPath,
    [string]$ReportPath,
    [string]$BuildEvidencePath
)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Split-Path $PSScriptRoot -Parent)).TrimEnd('\')
if (-not $PackPath) { $PackPath = Join-Path $root 'Docs\DotSubagentPack_20261215.md' }
if (-not $ReportPath) { $ReportPath = Join-Path $root 'work\codex-sprint-20261215-wave4\DotPackReadiness_Report.md' }
if (-not $BuildEvidencePath) { $BuildEvidencePath = Join-Path $root 'work\codex-sprint-20261215-wave4\DotPackReadiness_BuildEvidence.json' }
$workRoot = [IO.Path]::GetFullPath((Join-Path $root 'work')).TrimEnd('\') + '\'
$reportFull = [IO.Path]::GetFullPath($ReportPath)
if (-not $reportFull.StartsWith($workRoot, [StringComparison]::OrdinalIgnoreCase)) { throw 'Report must be inside work.' }
if ((Test-Path -LiteralPath $reportFull) -and ((Get-Item -LiteralPath $reportFull).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'Report cannot be a link.' }
$pack = [IO.File]::ReadAllLines([IO.Path]::GetFullPath($PackPath), [Text.Encoding]::UTF8)
$tasks = @{}
$current = $null
foreach ($line in $pack) {
    if ($line -match '^### `(?<id>DOT-\d{2})` \[Tier (?<tier>[12])\] (?<title>.+)$') {
        $id = $Matches.id
        if ($tasks.ContainsKey($id)) { throw "Duplicate task heading: $id" }
        $current = [pscustomobject]@{ Id = $id; Tier = $Matches.tier; Title = $Matches.title; Paths = @() }
        $tasks[$id] = $current
    } elseif ($line.StartsWith('## ')) {
        $current = $null
    } elseif ($null -ne $current -and $line -match '^\- \*\*.*Exclusive.*\*\*') {
        if ($current.Paths.Count -ne 0) { throw "Duplicate assignment: $($current.Id)" }
        $paths = @([regex]::Matches($line, '`([^`]+)`') | ForEach-Object { $_.Groups[1].Value })
        if ($paths.Count -eq 0) { throw "No assignment paths: $($current.Id)" }
        foreach ($path in $paths) {
            if ($path -notmatch '^(Source|Tests|Tools|Docs|work)\\[A-Za-z0-9_.\\-]+$' -or $path -match '(^|\\)\.\.?($|\\)') { throw "Invalid assignment path: $path" }
        }
        $current.Paths = $paths
    }
}
if ($tasks.Count -ne 24) { throw "Expected 24 tasks; found $($tasks.Count)." }
foreach ($n in 1..24) {
    $id = 'DOT-{0:00}' -f $n
    if (-not $tasks.ContainsKey($id) -or $tasks[$id].Paths.Count -eq 0) { throw "Missing task or assignment: $id" }
}

$buildState = 'NOT VERIFIED'
$buildDetail = 'No build evidence found.'
$build = $null
if (Test-Path -LiteralPath $BuildEvidencePath -PathType Leaf) {
    try {
        $build = Get-Content -LiteralPath $BuildEvidencePath -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($build.schema -ne 1 -or $null -eq $build.exitCode -or $null -eq $build.warnings -or $null -eq $build.errors -or $null -eq $build.sources -or $null -eq $build.artifacts) { throw 'Incomplete build evidence.' }
        $buildState = 'FAILED OR INCOMPLETE'
        $buildDetail = 'Exit {0}; warnings {1}; errors {2}; completed {3}.' -f $build.exitCode, $build.warnings, $build.errors, $build.completedUtc
        if ($build.exitCode -eq 0 -and $build.warnings -eq 0 -and $build.errors -eq 0 -and $build.targetsComplete -eq $true -and $build.sourcesStable -eq $true) {
            $buildState = 'SUCCEEDED AT BUILD TIME'
            $staleReasons = New-Object 'System.Collections.Generic.List[string]'
            $buildScript = Join-Path $root 'Build\Build-1.7.ps1'
            if ((Get-FileHash -LiteralPath $buildScript -Algorithm SHA256).Hash -ne $build.buildScriptHash) { $staleReasons.Add('build script changed') }
            $currentSources = @(foreach ($part in @('Core','World','Colony')) { Get-ChildItem -LiteralPath (Join-Path $root ('Source\' + $part)) -File -Filter '*.cs' | ForEach-Object { $_.FullName.Substring($root.Length + 1) } }) | Sort-Object
            $recordedSources = @($build.sources | ForEach-Object { $_.path } | Sort-Object)
            if (($currentSources -join "`n") -cne ($recordedSources -join "`n")) { $staleReasons.Add('source file list changed') }
            foreach ($entry in @($build.sources) + @($build.artifacts)) {
                $full = Join-Path $root $entry.path
                if (-not (Test-Path -LiteralPath $full -PathType Leaf) -or (Get-FileHash -LiteralPath $full -Algorithm SHA256).Hash -ne $entry.sha256) { $staleReasons.Add('changed or missing: ' + $entry.path) }
            }
            if ($staleReasons.Count) { $buildState = 'STALE'; $buildDetail += ' ' + ($staleReasons -join '; ') + '.' }
        }
    } catch {
        $buildState = 'NOT VERIFIED'
        $buildDetail = 'Build evidence could not be validated: ' + $_.Exception.Message
        $build = $null
    }
}

$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Dot pack readiness audit')
$lines.Add('')
$lines.Add(('Generated UTC: {0}' -f [DateTime]::UtcNow.ToString('o')))
$lines.Add(('Pack: `{0}`; SHA256 `{1}`.' -f [IO.Path]::GetFullPath($PackPath), (Get-FileHash -LiteralPath $PackPath -Algorithm SHA256).Hash))
$lines.Add('')
$lines.Add('## Build evidence')
$lines.Add('')
$lines.Add(('- Overall Core / World / Colony build: **{0}**. {1}' -f $buildState, $buildDetail))
$lines.Add(('- Evidence: `{0}`. The auditor reads evidence and never launches a build.' -f [IO.Path]::GetFullPath($BuildEvidencePath)))
$lines.Add('- C# inclusion refers only to the three project source directories in the recorded build. Test files and scripts are not compiled by this build. File presence and compilation do not prove behavior, integration, or acceptance.')
$lines.Add('')
$lines.Add('## Assigned paths and generated outputs')
$lines.Add('')
$lines.Add('| Task | Tier | Present assigned | Missing assigned | Build scope |')
$lines.Add('| --- | --- | ---: | ---: | --- |')
$details = New-Object 'System.Collections.Generic.List[string]'
$unstarted = New-Object 'System.Collections.Generic.List[string]'
$partial = New-Object 'System.Collections.Generic.List[string]'
foreach ($n in 1..24) {
    $id = 'DOT-{0:00}' -f $n
    $task = $tasks[$id]
    $assigned = @($task.Paths | Where-Object { $_ -notmatch '^work\\' })
    $present = 0
    $compiled = New-Object 'System.Collections.Generic.List[string]'
    $details.Add(('### {0} - {1}' -f $id, $task.Title))
    $details.Add('')
    foreach ($path in $task.Paths) {
        $full = Join-Path $root $path
        $isDir = $path.EndsWith('\')
        $exists = if ($isDir) { Test-Path -LiteralPath $full -PathType Container } else { Test-Path -LiteralPath $full -PathType Leaf }
        $kind = if ($path -match '^work\\') { 'generated output' } else { 'assigned file' }
        if ($exists -and $kind -eq 'assigned file') { $present++ }
        $state = if ($exists) { 'present' } else { 'missing' }
        $extra = ''
        if ($exists -and $isDir) { $extra = ' (directory existence only; contents not inspected)' }
        if ($exists -and $path -match '^Source\\(Core|World|Colony)\\[^\\]+\.cs$') {
            $record = @(if ($null -ne $build) { $build.sources | Where-Object { $_.path -ieq $path } })
            if ($buildState -eq 'SUCCEEDED AT BUILD TIME' -and $record.Count -eq 1) { $compiled.Add('included') } else { $compiled.Add('unverified') }
        }
        $details.Add(('- {0}: `{1}` - **{2}**{3}' -f $kind, $path, $state, $extra))
    }
    $details.Add('')
    if ($assigned.Count -eq 0) { throw "No assigned files: $id" }
    if ($present -eq 0) { $unstarted.Add($id) } elseif ($present -lt $assigned.Count) { $partial.Add($id) }
    $scope = if ($compiled.Count -eq 0) { 'not established' } else { ($compiled | Sort-Object -Unique) -join ', ' }
    $lines.Add(('| {0} | {1} | {2} | {3} | {4} |' -f $id, $task.Tier, $present, ($assigned.Count - $present), $scope))
}
$lines.Add('')
$lines.Add('## Remaining gaps')
$lines.Add('')
$lines.Add(('- No assigned files present - unstarted candidates ({0}): {1}.' -f $unstarted.Count, ($(if ($unstarted.Count) { $unstarted -join ', ' } else { 'none' }))))
$lines.Add(('- Some assigned files missing ({0}): {1}.' -f $partial.Count, ($(if ($partial.Count) { $partial -join ', ' } else { 'none' }))))
$lines.Add('- These are exact-path observations, not proof that work has not begun. Alternative implementations, test results, output contents, and final integration are not assessed. Generated outputs do not count as assigned files.')
$lines.Add('')
$lines.Add('## Path details')
$lines.Add('')
foreach ($line in $details) { $lines.Add($line) }
$parent = Split-Path $reportFull -Parent
if (-not (Test-Path -LiteralPath $parent -PathType Container)) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }
[IO.File]::WriteAllLines($reportFull, $lines, (New-Object Text.UTF8Encoding($true)))
Write-Output ('Report: ' + $reportFull)
Write-Output ('Tasks: 24; unstarted candidates: {0}; partial: {1}; build: {2}' -f $unstarted.Count, $partial.Count, $buildState)
