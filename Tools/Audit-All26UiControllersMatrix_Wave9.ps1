param([string[]]$Dlc = @('Royalty','Ideology','Biotech','Odyssey'))
$ErrorActionPreference = 'Stop'
foreach ($d in $Dlc) { if (@('Royalty','Ideology','Biotech','Odyssey') -cnotcontains $d) { throw "Unsupported DLC: $d" } }
$root = Split-Path $PSScriptRoot -Parent
$names = @(
 'RimWorld17GeneBrowserWindow','RimWorld17FactionSituationWindow','RimWorld17HomeOnThisWorldController','RimWorld17SphereGazetteController','RimWorld17PlayerCityTierController',
 'RimWorld17IntrigueAndBetrayalController','RimWorld17OccupationAndEvacuationController','RimWorld17DelegatedRosterAndCrisisController',
 'RimWorld17SwarmCampaignCommandController','RimWorld17GenerationalLegacyArchiveController','RimWorld17DistrictEncounterAndHospitalityController','RimWorld17CampaignPresetAndBalanceController',
 'RimWorld17CaravanLogisticsPlannerController','RimWorld17TechAndMasterworkBoardController','RimWorld17WorldAtlasAndSafetyController','RimWorld17LiraStoryTheaterController',
 'RimWorld17TradeLedgerAndTariffController','RimWorld17FestivalCalendarAndPlannerController','RimWorld17RefugeeAndAsylumCenterController','RimWorld17ApprenticeshipAndBondsController','RimWorld17SixNationOfficeAndHonorController','RimWorld17DelegatedMedicalTriageController','RimWorld17DelegatedFacilityUpgradeController','RimWorld17ArchitectureBlueprintGuideController','RimWorld17OrbitalRelayAndRuinsController','RimWorld17SphereAchievementsController')
$patterns = [ordered]@{ Scribe='\bScribe_\w+\s*\.'; Size='\bInitialSize\b|new\s+Vector2\s*\('; Tabs='\b(?:TabRecord|TabDrawer|selectedTab|currentTab|activeTab)\b'; Dlc='\bModsConfig\s*\.|\b(?:GetNamed|GetNamedSilentFail)\s*\('; Gui='\b(?:BeginScrollView|EndScrollView)\s*\(|\b(?:GUI\.(?:color|enabled|backgroundColor|contentColor|matrix)|Text\.(?:Font|Anchor|WordWrap))\s*=' }
$out = Join-Path $root 'work/codex-sprint-20261218-wave9/433a-All26UiMatrixReport.md'
$report = New-Object 'System.Collections.Generic.List[string]'
@('# Batch 433a: 26 UI controller matrix','','Static source inventory; no game, save/load, DLC-off or GUI execution. Findings are evidence for review, not a PASS. File-wide matches may include non-UI state; multiline, indirect, dynamic and helper code may be missed. No-hit means not detected, not absent.','','| Controller | Source / SHA256 | Scribe matches | Size matches | Tab matches | DLC / lookup matches | GUI / scroll matches |','| --- | --- | ---: | ---: | ---: | ---: | ---: |') | ForEach-Object { $report.Add($_) }
$detail = New-Object 'System.Collections.Generic.List[string]'
foreach ($name in $names) {
 $files = @(Get-ChildItem (Join-Path $root 'Source') -Recurse -File -Filter ($name+'.cs'))
 if ($files.Count -ne 1) { throw "Expected exactly one source for $name; found $($files.Count)" }
 $file=$files[0]; $rel=$file.FullName.Substring($root.Length+1).Replace('\','/'); $lines=[IO.File]::ReadAllLines($file.FullName); $counts=@{}
 $detail.Add(''); $detail.Add('## '+$name); $detail.Add(''); $detail.Add('| Category | Line | Source |'); $detail.Add('| --- | ---: | --- |')
 foreach ($k in $patterns.Keys) { $counts[$k]=0; for ($i=0; $i -lt $lines.Length; $i++) { if ($lines[$i] -match $patterns[$k]) { $counts[$k]++; $s=$lines[$i].Trim().Replace('|','&#124;').Replace('`',"'"); $detail.Add(('| {0} | {1} | `{2}` |' -f $k,($i+1),$s)) } } }
 $report.Add(('| `{0}` | `{1}` / `{2}` | {3} | {4} | {5} | {6} | {7} |' -f $name,$rel,(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash,$counts.Scribe,$counts.Size,$counts.Tabs,$counts.Dlc,$counts.Gui))
}
@('','0-DLC behavior, all Scribe keys and their actual save-node scope, tab composition, GUI cleanup on every path and save restoration are unverified by these lexical matches. Inspect source and run native tests before asserting safety. Scribe calls spanning lines and dynamically generated keys need manual review.','', '## Evidence by source line') | ForEach-Object { $report.Add($_) }
$report.AddRange($detail)
[IO.Directory]::CreateDirectory((Split-Path $out -Parent)) | Out-Null
[IO.File]::WriteAllLines($out,$report,(New-Object Text.UTF8Encoding($false)))
Write-Output "Report: $out"
