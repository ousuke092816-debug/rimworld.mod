param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$audit = Join-Path $root 'Tools\Audit-Wave5EconomyAndStackLimit.ps1'
$base = Join-Path $root 'work\codex-sprint-20261216-wave5\selftest-224'
$run = Join-Path $base ([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fffffff') + '-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run -Force | Out-Null
$utf8 = New-Object System.Text.UTF8Encoding($false)
$fixtures = @{
    'RimWorld17CulturalOrderTerminalController.cs' = @('ConsumeHomeSilver(home, price);', 'DropPodUtility.DropThingsNear(spot, home, new List<Thing> { item }', 'totalOrdersPlaced++;')
    'RimWorld17CulturalQuestBoardController.cs' = @('st.completed = true;', 'if (st.completed) return ja', 'DropPodUtility.DropThingsNear(dropSpot, homeMap, rewards')
    'RimWorld17SixNationTreatyController.cs' = @('lastDividendDay = CurrentDay();', 'int silverLimit = Math.Max(1, ThingDefOf.Silver.stackLimit);', 'DropPodUtility.DropThingsNear(spot, home, bundle', 'Log.Warning("[Inheritance.World] ClaimTradeDividends drop warning:', 'int silverTotal = compacts * 140;')
    'RimWorld17DistrictEncounterAndHospitalityController.cs' = @('if (amount <= 0)', 'int silverCost = this.currentEncounter.Option1SilverCost;')
}
function New-Fixture([string]$name, [bool]$violation) {
    $dir = Join-Path $run $name
    $world = Join-Path $dir 'World'
    New-Item -ItemType Directory -Path $world -Force | Out-Null
    foreach ($entry in $fixtures.GetEnumerator()) {
        # The anchors are comments only: this input has no executable behavior.
        $lines = @('namespace Fixture { class ' + $entry.Key.Replace('.cs','') + ' { } }') + @($entry.Value | ForEach-Object { '// ' + $_ })
        [IO.File]::WriteAllLines((Join-Path $world $entry.Key), [string[]]$lines, $utf8)
    }
    if ($violation) {
        # Independent violation: accepts a negative payment and creates a 1000-item stack.
        $lines = @('namespace Fixture { class RimWorld17IndependentViolation {', 'public bool Pay(int amount) { if (amount < 0) return true; return true; }', 'public int stackCount = 1000;', '} }')
        [IO.File]::WriteAllLines((Join-Path $world 'RimWorld17IndependentViolation.cs'), [string[]]$lines, $utf8)
    }
    return $dir
}
function Invoke-Audit([string]$source, [string]$report) {
    & $audit -SourceRoot $source -ReportPath $report | Out-Null
    return [IO.File]::ReadAllText($report, [Text.Encoding]::UTF8)
}
function Candidate-Lines([string]$report) {
    return @($report -split "`r?`n" | Where-Object { $_ -match '^\| P[0-9] \|' })
}
function Expect-Error([scriptblock]$action, [string]$expected) {
    try { & $action | Out-Null } catch {
        if ($_.Exception.Message -like ('*' + $expected + '*')) { return }
        throw "Unexpected error: $($_.Exception.Message)"
    }
    throw "Expected error was not raised: $expected"
}
$normal = New-Fixture 'normal' $false
$bad = New-Fixture 'violation' $true
$normalReport = Invoke-Audit $normal (Join-Path $run 'normal.md')
$normalRepeat = Invoke-Audit $normal (Join-Path $run 'normal-repeat.md')
$badReport = Invoke-Audit $bad (Join-Path $run 'violation.md')
$normalCandidates = @(Candidate-Lines $normalReport)
$badCandidates = @(Candidate-Lines $badReport)
if ($normalCandidates.Count -ne 5 -or $badCandidates.Count -ne 5) { throw 'Unexpected candidate count: inspect the audit contract and reports.' }
$normalStable = ($normalReport -replace '(?m)^.*UTC:.*$', '<timestamp>') -ceq ($normalRepeat -replace '(?m)^.*UTC:.*$', '<timestamp>')
if (-not $normalStable) { throw 'Repeated audit reports differ beyond the UTC generation line.' }
if ($badReport -notmatch 'Source/World/RimWorld17IndependentViolation\.cs:3') { throw 'Stack search index failed to include the violation line.' }
$detected = @($badCandidates | Where-Object { $_ -match 'RimWorld17IndependentViolation' }).Count
$falsePositives = $normalCandidates.Count
$falseNegatives = 1 - [Math]::Min(1, $detected)
Expect-Error { & $audit -SourceRoot $normal -ReportPath (Join-Path $run 'anomaly.md') -Dlc @('Anomaly') } 'Unsupported DLC'
Expect-Error { & $audit -SourceRoot $normal -ReportPath (Join-Path $normal 'inside.md') } 'ReportPath must be under work and outside SourceRoot'
$missing = New-Fixture 'missing-anchor' $false
$anchorFile = Join-Path $missing 'World\RimWorld17CulturalOrderTerminalController.cs'
$contents = [IO.File]::ReadAllText($anchorFile).Replace('ConsumeHomeSilver(home, price);', 'removed anchor')
[IO.File]::WriteAllText($anchorFile, $contents, $utf8)
Expect-Error { & $audit -SourceRoot $missing -ReportPath (Join-Path $run 'missing.md') } 'Review anchor changed or ambiguous'
$duplicate = New-Fixture 'duplicate-anchor' $false
$anchorFile = Join-Path $duplicate 'World\RimWorld17CulturalOrderTerminalController.cs'
[IO.File]::AppendAllText($anchorFile, "`r`n// ConsumeHomeSilver(home, price);`r`n", $utf8)
Expect-Error { & $audit -SourceRoot $duplicate -ReportPath (Join-Path $run 'duplicate.md') } 'Review anchor changed or ambiguous'
$result = [ordered]@{ normalExpected = 0; normalActual = $normalCandidates.Count; falsePositiveCandidates = $falsePositives; violationCases = 1; violationCasesDetectedAsCandidates = $detected; falseNegativeCases = $falseNegatives; violationPresentInSearchIndex = $true; repeatIdenticalExceptTimestamp = $normalStable; anomalyRejected = $true; reportInsideSourceRejected = $true; missingAnchorRejected = $true; duplicateAnchorRejected = $true; runDirectory = $run }
$json = $result | ConvertTo-Json
[IO.File]::WriteAllText((Join-Path $run 'result.json'), $json, $utf8)
Write-Output $json
if ($falsePositives -ne 0 -or $falseNegatives -ne 0) { throw 'FAIL: zero false positives and zero false negatives was not achieved; see result.json and reports.' }
