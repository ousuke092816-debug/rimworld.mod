param([string[]]$Dlc = @())
$ErrorActionPreference = 'Stop'
foreach ($d in $Dlc) {
    if (@('Royalty','Ideology','Biotech','Odyssey') -cnotcontains $d) { throw "Unsupported DLC: $d" }
}
$root = Split-Path $PSScriptRoot -Parent
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\423b-Verification.md'
$run = Join-Path $root ('work\codex-sprint-20261218-wave9\423b-runs\' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run -Force | Out-Null
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$names = @('WorldGlobe24CityGeodesicSpacingModel','TerritoryInfluenceAndSafetyHeatmapModel','CityDistrictScalingTier1To4BlueprintModel','SixNationGrandCouncilVotingSimulationModel')
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 6 Batch 254–257 independent verification')
$lines.Add('')
$lines.Add(('UTC: ' + [DateTime]::UtcNow.ToString('u')))
$lines.Add(('Run artifacts: `' + $run + '`'))
$lines.Add('')
$lines.Add('| Batch | Model | Test | Result |')
$lines.Add('| --- | --- | --- | --- |')
$passed = 0
for ($i = 0; $i -lt 4; $i++) {
    $id = 254 + $i
    $model = Join-Path $root ('Source\World\' + $names[$i] + '.cs')
    $test = Join-Path $root ('Tests\Batch' + $id + '\' + $names[$i] + 'Tests.cs')
    $hasModel = Test-Path -LiteralPath $model -PathType Leaf
    $hasTest = Test-Path -LiteralPath $test -PathType Leaf
    $result = 'MISSING'
    if ($hasModel -and $hasTest) {
        $exe = Join-Path $run ($id.ToString() + '.exe')
        $diag = Join-Path $run ($id.ToString() + '-compile.log')
        $old = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
        try { $output = @(& $compiler /nologo /langversion:5 /warnaserror+ /target:exe "/out:$exe" /reference:System.Xml.dll $model $test 2>&1); $code = $LASTEXITCODE } finally { $ErrorActionPreference = $old }
        [IO.File]::WriteAllLines($diag, [string[]]@($output | ForEach-Object { $_.ToString() }))
        if ($code -ne 0 -or $output.Count -ne 0) { $result = 'COMPILE FAIL' }
        else { $result = 'COMPILED; execution requires a verified host and test output contract' }
    }
    $lines.Add(('| {0} | {1} | {2} | {3} |' -f $id, $hasModel, $hasTest, $result))
}
$lines.Add('')
$lines.Add('No suite is counted as passed without executing it and checking its result. Wave 6 30/30 is unverified; the other 26 suites were not rerun by this script.')
$lines.Add('The 423a investigation records that the four models and tests were not implemented pending Tier 1 specification and save-compatibility decisions.')
$lines.Add('Product build, native game behavior, save compatibility and Tier 1 acceptance are separate checks.')
$lines.Add('Usage limits tool unavailable; start and end observations are missing.')
[IO.File]::WriteAllLines($report, $lines.ToArray(), (New-Object Text.UTF8Encoding($false)))
Write-Host ('Report: ' + $report)
exit 1
