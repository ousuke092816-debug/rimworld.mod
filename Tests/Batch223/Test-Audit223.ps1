[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$project = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$audit = Join-Path $project 'Tools\Audit-Wave5ZeroDlcAndBoundary.ps1'
$base = Join-Path $project 'work\codex-sprint-20261216-wave5\selftest-223'
$run = Join-Path $base ([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fffffff') + '-' + [guid]::NewGuid().ToString('N'))
$fixture = Join-Path $run 'fixture'
$utf8 = New-Object System.Text.UTF8Encoding($true)
foreach ($layer in @('Core','World','Colony')) {
    [void][IO.Directory]::CreateDirectory((Join-Path $fixture ('Source\' + $layer)))
}
$ui = @(
    'World/RimWorld17FactionSituationWindow.cs', 'World/RimWorld17HomeOnThisWorldController.cs',
    'World/RimWorld17SphereGazetteController.cs', 'World/RimWorld17PlayerCityTierController.cs',
    'Core/RimWorld17GeneBrowserWindow.cs', 'World/RimWorld17IntrigueAndBetrayalController.cs',
    'World/RimWorld17OccupationAndEvacuationController.cs', 'Colony/RimWorld17DelegatedRosterAndCrisisController.cs',
    'World/RimWorld17SwarmCampaignCommandController.cs', 'World/RimWorld17GenerationalLegacyArchiveController.cs',
    'World/RimWorld17DistrictEncounterAndHospitalityController.cs', 'Core/RimWorld17CampaignPresetAndBalanceController.cs'
)
foreach ($name in $ui) { [IO.File]::WriteAllText((Join-Path $fixture ('Source/' + $name)), "// empty fixture`n", $utf8) }
[IO.File]::WriteAllText((Join-Path $fixture 'Source\World\Types.cs'), "namespace Inheritance.World {`n    public class WorldOnly { }`n}`n", $utf8)
[IO.File]::WriteAllText((Join-Path $fixture 'Source\Colony\Types.cs'), "namespace Inheritance.Colony {`n    public class ColonyOnly { }`n}`n", $utf8)
$cases = @(
    @{ Name='clean'; Line='var x = 1;'; Expected=@() },
    @{ Name='supported-dlc'; Line='if (ModsConfig.BiotechActive) { }'; Expected=@('DLC/Def') },
    @{ Name='anomaly-api'; Line='if (ModsConfig.AnomalyActive) { }'; Expected=@('P1 Anomaly API','DLC/Def','Anomaly token') },
    @{ Name='anomaly-diagnostic'; Line='throw new Exception("Ludeon.RimWorld.Anomaly");'; Expected=@('Anomaly token') },
    @{ Name='strict-lookup'; Line='var d = DefDatabase<ThingDef>.GetNamed("A");'; Expected=@('P2 strict lookup','DLC/Def') },
    @{ Name='silent-unsafe'; Line='var d = DefDatabase<ThingDef>.GetNamedSilentFail("A");'; Expected=@('P2 null review','DLC/Def') },
    @{ Name='silent-guarded'; Line='var d = DefDatabase<ThingDef>.GetNamedSilentFail("A"); if (d == null) return;'; Expected=@('DLC/Def') },
    @{ Name='silent-guard-line8'; Line=('var d = DefDatabase<ThingDef>.GetNamedSilentFail("A");' + ("`n// spacer" * 7) + "`nif (d == null) return;"); Expected=@('DLC/Def') },
    @{ Name='silent-guard-line9'; Line=('var d = DefDatabase<ThingDef>.GetNamedSilentFail("A");' + ("`n// spacer" * 8) + "`nif (d == null) return;"); Expected=@('DLC/Def') },
    @{ Name='silent-unrelated-null'; Line='var d = DefDatabase<ThingDef>.GetNamedSilentFail("A"); if (other == null) return;'; Expected=@('P2 null review','DLC/Def') },
    @{ Name='dlc-type'; Line='GeneDef gene;'; Expected=@('DLC type/name') },
    @{ Name='silent-skip'; Line='if (ExcludedPack(pack)) continue;'; Expected=@('P2 rejection') },
    @{ Name='qualified-boundary'; Line='Inheritance.World.WorldOnly value;'; Expected=@('P2 boundary') },
    @{ Name='type-boundary'; Line='ColonyOnly value;'; Expected=@('P2 boundary') },
    @{ Name='comment-clean'; Line='// ModsConfig.AnomalyActive'; Expected=@() },
    @{ Name='string-boundary-clean'; Line='var s = "Inheritance.World.WorldOnly";'; Expected=@() },
    @{ Name='inline-comment-clean'; Line='var x = 1; // ModsConfig.AnomalyActive'; Expected=@() },
    @{ Name='string-api-clean'; Line='var s = "ModsConfig.AnomalyActive";'; Expected=@() },
    @{ Name='multiline-anomaly'; Line="if (ModsConfig`n    .AnomalyActive) { }"; Expected=@('P1 Anomaly API','DLC/Def','Anomaly token') },
    @{ Name='multiline-strict'; Line=('var d = DefDatabase<ThingDef>.GetNamed' + "`n" + '    ("A");'); Expected=@('P2 strict lookup','DLC/Def') }
)
$results = New-Object 'System.Collections.Generic.List[object]'
foreach ($case in $cases) {
    $inputFile = Join-Path $fixture 'Source\Core\RimWorld17Case.cs'
    [IO.File]::WriteAllText($inputFile, $case.Line + "`n", $utf8)
    Copy-Item -LiteralPath $inputFile -Destination (Join-Path $run ($case.Name + '.cs.txt'))
    $report = Join-Path $fixture 'work\codex-sprint-20261216-wave5\223-ZeroDlcAndBoundaryAudit.md'
    if (Test-Path -LiteralPath $report) { Remove-Item -LiteralPath $report }
    & $audit -ProjectRoot $fixture | Out-Null
    if (-not (Test-Path -LiteralPath $report)) { throw ('Audit did not create report: ' + $case.Name) }
    $content = [IO.File]::ReadAllLines($report)
    $actual = @($content | Where-Object { $_ -match '^\| (P[012] [^|]+|DLC/Def|DLC type/name|Anomaly token) \| Source/Core/RimWorld17Case\.cs \|' } | ForEach-Object { ($_ -split '\|')[1].Trim() })
    $missing = @($case.Expected | Where-Object { $_ -notin $actual })
    $extra = @($actual | Where-Object { $_ -notin $case.Expected })
    $result = [pscustomobject]@{ Case=$case.Name; Expected=@($case.Expected); Actual=$actual; Missing=$missing; Extra=$extra }
    $results.Add($result)
    Copy-Item -LiteralPath $report -Destination (Join-Path $run ($case.Name + '.md'))
    Write-Output ('{0}: missing=[{1}] extra=[{2}]' -f $case.Name, ($missing -join ', '), ($extra -join ', '))
}
$miss = @($results | Where-Object { $_.Missing.Count -gt 0 }).Count
$extra = @($results | Where-Object { $_.Extra.Count -gt 0 }).Count
$results | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $run 'results.json') -Encoding UTF8
Write-Output ('SELFTEST cases={0} missed_cases={1} false_positive_cases={2} evidence={3}' -f $cases.Count, $miss, $extra, $run)
if ($miss -gt 0 -or $extra -gt 0) { exit 1 }
