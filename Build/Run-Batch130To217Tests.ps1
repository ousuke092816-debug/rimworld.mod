$ErrorActionPreference = 'Stop'
if ($args.Count -ne 0) { throw 'This runner accepts no arguments.' }
$root = Split-Path $PSScriptRoot -Parent
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$summary = Join-Path $root 'work\codex-sprint-20261215-wave4\Batch130To217_Summary.md'
$runDir = Join-Path $root ('work\batch130to217-runs\' + [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ') + '-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $runDir -Force | Out-Null
$hostScript = Join-Path $runDir 'Invoke-Test.ps1'
$hostCode = @'
param([string]$Executable)
$ErrorActionPreference = 'Stop'
try {
    $entry = [Reflection.Assembly]::LoadFrom($Executable).EntryPoint
    if ($null -eq $entry -or $entry.ReturnType -ne [int]) { throw 'Expected an integer Main entry point' }
    if ($entry.GetParameters().Count -eq 0) { $code = [int]$entry.Invoke($null, $null) }
    elseif ($entry.GetParameters().Count -eq 1 -and $entry.GetParameters()[0].ParameterType -eq [string[]]) {
        $parameters = New-Object object[] 1
        $parameters.SetValue([string[]]@(), 0)
        $code = [int]$entry.Invoke($null, $parameters)
    } else { throw 'Unsupported Main signature' }
    exit $code
} catch { [Console]::Error.WriteLine($_.Exception.ToString()); exit 1 }
'@
[IO.File]::WriteAllText($hostScript, $hostCode, (New-Object Text.UTF8Encoding($false)))
$wave1 = @(
    'Source\World\CitySpecialtyMarketModel.cs', 'Source\World\LiraSeasonalChronicleModel.cs',
    'Source\Core\CultureBackstoryAndNamingModel.cs', 'Source\World\CulturalQuestEconomyModel.cs',
    'Source\World\CooperativeTechExchangeGraphModel.cs', 'Source\World\CitySiegeLiberationPlanModel.cs',
    'Source\World\FourDlcLiveHubContractModel.cs', 'Source\Colony\DelegatedSpecialtyLogisticsModel.cs',
    'Source\World\TenDiplomacyEventMatrixModel.cs', 'Source\World\TerritoryBiomeClusteringModel.cs',
    'Source\World\ReductionSwarmSevenUnitModel.cs', 'Source\World\WorkshopPackageAuditModel.cs'
)
# Every test is its own executable. New or removed test files fail closed until mapped here.
$suites = [ordered]@{
    'Tests\PureTests\CitySpecialtyMarket130bTests.cs' = @('Source\World\CitySpecialtyMarketModel.cs')
    'Tests\PureTests\LiraSeasonalChronicleTests.cs' = @('Source\World\LiraSeasonalChronicleModel.cs')
    'Tests\PureTests\CitySiegeLiberationPlanTests.cs' = @('Source\World\CitySiegeLiberationPlanModel.cs')
    'Tests\PureTests\FourDlcLiveHubContractTests.cs' = @('Source\World\FourDlcLiveHubContractModel.cs')
    'Tests\PureTests\Batch137bSpecialtyLogisticsTests.cs' = @('Source\Colony\DelegatedSpecialtyLogisticsModel.cs')
    'Tests\PureTests\Batch139BTerritoryTests.cs' = @('Source\World\TerritoryBiomeClusteringModel.cs')
    'Tests\PureTests\ReductionSwarmSevenUnit140bTests.cs' = @('Source\World\ReductionSwarmSevenUnitModel.cs')
    'Tests\PureTests\WorkshopPackageAuditModelTests.cs' = @('Source\World\WorkshopPackageAuditModel.cs')
    'Tests\Batch132\CultureBackstoryAndNamingModelTests.cs' = @('Source\Core\CultureBackstoryAndNamingModel.cs')
    'Tests\Batch133B\CulturalQuestEconomyTests.cs' = @('Source\World\CulturalQuestEconomyModel.cs')
    'Tests\Batch134\CooperativeTechExchangeGraphModelTests.cs' = @('Source\World\CooperativeTechExchangeGraphModel.cs')
    'Tests\Batch138B\TenDiplomacyEventMatrixTests.cs' = @('Source\World\TenDiplomacyEventMatrixModel.cs')
    'Tests\Batch144\EdgeCaseFuzzSuiteTests.cs' = $wave1
    'Tests\Batch144\TenYearCampaignIntegrationTests.cs' = $wave1
    'Tests\Batch146\XenotypeMetabolismBalanceTests.cs' = @('Source\Core\XenotypeMetabolismBalanceModel.cs')
    'Tests\Batch147\CulturalArsenalTacticalProfileModelTests.cs' = @('Source\Core\CulturalArsenalTacticalProfileModel.cs')
    'Tests\Batch148\DistrictEconomyTests.cs' = @('Source\World\CityDistrictEconomyFlowModel.cs')
    'Tests\Batch149\MultiYearDiplomacyStabilityTests.cs' = @('Source\World\MultiYearDiplomacyStabilityModel.cs')
    'Tests\Batch150\SaveMigrationForwardCompatTests.cs' = @('Source\Core\SaveMigrationForwardCompatModel.cs')
    'Tests\Batch151\ModLoadOrderDiagnosticsModelTests.cs' = @('Source\Core\ModLoadOrderDiagnosticsModel.cs')
    'Tests\Batch152\TradeCaravanScheduleModelTests.cs' = @('Source\World\TradeCaravanScheduleModel.cs')
    'Tests\Batch153\AlliedReinforcementScoreModelTests.cs' = @('Source\World\AlliedReinforcementScoreModel.cs')
    'Tests\Batch154\ProsperityVictoryArcAuditTests.cs' = @('Source\World\ProsperityVictoryArcAuditModel.cs')
    'Tests\Batch155\Batch155Tests.cs' = @('Source\Core\BackstoryTraitCompatibilityModel.cs')
    'Tests\Batch156\SeasonalFoodAndHeatingModelTests.cs' = @('Source\Colony\SeasonalFoodAndHeatingModel.cs')
    'Tests\Batch157\WorkshopMetadataValidationTests.cs' = @('Source\Core\WorkshopMetadataValidationModel.cs')
    'Tests\Batch158\OpeningLetterAndMilestoneDirectorModelTests.cs' = @('Source\World\OpeningLetterAndMilestoneDirectorModel.cs')
    'Tests\Batch159\OdysseyOrbitalRelayNetworkTests.cs' = @('Source\World\OdysseyOrbitalRelayNetworkModel.cs')
    'Tests\Batch160\ArtAssetManifestAndAtlasModelTests.cs' = @('Source\Core\ArtAssetManifestAndAtlasModel.cs')
    'Tests\Batch161\DelegatedIncidentRecoveryTests.cs' = @('Source\Colony\DelegatedIncidentRecoveryModel.cs')
    'Tests\Batch164\TwentyYearGrandCampaignStressTests.cs' = @(
        'Source\Core\XenotypeMetabolismBalanceModel.cs', 'Source\Core\CulturalArsenalTacticalProfileModel.cs',
        'Source\World\CityDistrictEconomyFlowModel.cs', 'Source\World\MultiYearDiplomacyStabilityModel.cs',
        'Source\Core\SaveMigrationForwardCompatModel.cs', 'Source\Core\ModLoadOrderDiagnosticsModel.cs',
        'Source\World\TradeCaravanScheduleModel.cs', 'Source\World\AlliedReinforcementScoreModel.cs',
        'Source\World\ProsperityVictoryArcAuditModel.cs', 'Source\Core\BackstoryTraitCompatibilityModel.cs',
        'Source\Colony\SeasonalFoodAndHeatingModel.cs', 'Source\Core\WorkshopMetadataValidationModel.cs',
        'Source\World\OpeningLetterAndMilestoneDirectorModel.cs', 'Source\World\OdysseyOrbitalRelayNetworkModel.cs',
        'Source\Core\ArtAssetManifestAndAtlasModel.cs', 'Source\Colony\DelegatedIncidentRecoveryModel.cs',
        'Source\World\SixNationTreatyAndCouncilBalanceModel.cs', 'Source\World\CulturalOrderEconomyModel.cs',
        'Source\World\LiveSidebarAlertModel.cs'
    )
    'Tests\Batch164\SecurityAndTamperFuzzTests.cs' = @(
        'Source\Core\XenotypeMetabolismBalanceModel.cs', 'Source\Core\CulturalArsenalTacticalProfileModel.cs',
        'Source\World\CityDistrictEconomyFlowModel.cs', 'Source\World\MultiYearDiplomacyStabilityModel.cs',
        'Source\Core\SaveMigrationForwardCompatModel.cs', 'Source\Core\ModLoadOrderDiagnosticsModel.cs',
        'Source\World\TradeCaravanScheduleModel.cs', 'Source\World\AlliedReinforcementScoreModel.cs',
        'Source\World\ProsperityVictoryArcAuditModel.cs', 'Source\Core\BackstoryTraitCompatibilityModel.cs',
        'Source\Colony\SeasonalFoodAndHeatingModel.cs', 'Source\Core\WorkshopMetadataValidationModel.cs',
        'Source\World\OpeningLetterAndMilestoneDirectorModel.cs', 'Source\World\OdysseyOrbitalRelayNetworkModel.cs',
        'Source\Core\ArtAssetManifestAndAtlasModel.cs', 'Source\Colony\DelegatedIncidentRecoveryModel.cs',
        'Source\World\SixNationTreatyAndCouncilBalanceModel.cs', 'Source\World\CulturalOrderEconomyModel.cs',
        'Source\World\LiveSidebarAlertModel.cs'
    )
    'Tests\Batch166\Batch166Tests.cs' = @('Source\World\SixNationTreatyAndCouncilBalanceModel.cs')
    'Tests\Batch167\CulturalOrderEconomyTests.cs' = @('Source\World\CulturalOrderEconomyModel.cs')
    'Tests\Batch168\LiveSidebarAlertModelTests.cs' = @('Source\World\LiveSidebarAlertModel.cs')
    'Tests\Batch169\Full24CultureSeasonAndMutatedXmlTests.cs' = $wave1
    'Tests\Batch172\TradeRouteGraphTests.cs' = @('Source\World\SixNationTradeRouteGraphModel.cs')
    'Tests\Batch173\CityDevelopmentRecoveryTests.cs' = @('Source\World\CityDevelopmentRecoveryModel.cs')
    'Tests\Batch174\CulturalFestivalCalendarModelTests.cs' = @('Source\World\CulturalFestivalCalendarModel.cs')
    'Tests\Batch175\GeneSynergyAndComboValidatorModelTests.cs' = @('Source\Core\GeneSynergyAndComboValidatorModel.cs')
    'Tests\Batch176\WeaponArmorBalanceMatrixTests.cs' = @('Source\Core\WeaponArmorBalanceMatrixModel.cs')
    'Tests\Batch177\DelegatedWorkforceAllocationModelTests.cs' = @('Source\Colony\DelegatedWorkforceAllocationModel.cs')
    'Tests\Batch178\DelegatedWarehouseInventoryTests.cs' = @('Source\Colony\DelegatedWarehouseInventoryModel.cs')
    'Tests\Batch179\InterColonyConvoyLedgerTests.cs' = @('Source\Colony\InterColonyConvoyLedgerModel.cs')
    'Tests\Batch180\ReductionSwarmInvasionFrontTests.cs' = @('Source\World\ReductionSwarmInvasionFrontModel.cs')
    'Tests\Batch181\SiegeRefugeeIntegrationModelTests.cs' = @('Source\World\SiegeRefugeeIntegrationModel.cs')
    'Tests\Batch182\ScenarioBalanceTests.cs' = @('Source\Core\ScenarioBalanceAndPacingModel.cs')
    'Tests\Batch183\StorytellerLiraPacingCurveModelTests.cs' = @('Source\World\StorytellerLiraPacingCurveModel.cs')
    'Tests\Batch184\RoyalTitlePrivilegeMatrixModelTests.cs' = @('Source\Core\RoyalTitlePrivilegeMatrixModel.cs')
    'Tests\Batch185\IdeologyCompatibilityModelTests.cs' = @('Source\Core\IdeologyCompatibilityModel.cs')
    'Tests\Batch186\OdysseyRelicExpeditionLootModelTests.cs' = @('Source\World\OdysseyRelicExpeditionLootModel.cs')
    'Tests\Batch187\LocalizationCompletenessContractModelTests.cs' = @('Source\Core\LocalizationCompletenessContractModel.cs')
    'Tests\Batch188\SaveSnapshotCompressionAuditModelTests.cs' = @('Source\Core\SaveSnapshotCompressionAuditModel.cs')
    'Tests\Batch189\Batch189Tests.cs' = @('Source\World\SixNationDiplomaticMemoryModel.cs')
    'Tests\Batch190\InheritanceStarGrandGoalModelTests.cs' = @('Source\World\InheritanceStarGrandGoalModel.cs')
    'Tests\Batch191\DelegatedMedicalTriageTests.cs' = @('Source\Colony\DelegatedMedicalTriageModel.cs')
    'Tests\Batch192\SoundAndVisualCueMappingModelTests.cs' = @('Source\Core\SoundAndVisualCueMappingModel.cs')
    'Tests\Batch193\WorldMapTerritoryBorderModelTests.cs' = @('Source\World\WorldMapTerritoryBorderModel.cs')
    'Tests\Batch194\ModCompatibilityPreflightTests.cs' = @('Source\Core\ModCompatibilityPreflightModel.cs')
    'Tests\Batch195\LongTermSilverBalanceTests.cs' = @('Source\World\LongTermSilverBalanceModel.cs')
}
# Wave 3 integration suites reuse the independently mapped Wave 3 sources.
$wave3 = @($suites.Keys | Where-Object { $_ -match '^Tests\\Batch(17[2-9]|18[0-9]|19[0-5])\\' } | ForEach-Object { $suites[$_] } | Select-Object -Unique)
$suites['Tests\Batch199\ThirtyYearCivilizationStressTests.cs'] = $wave3
$suites['Tests\Batch200\Wave3MutatedXmlAndSecurityFuzzTests.cs'] = $wave3
$suites['Tests\Batch202\GeneSearchFilterModelTests.cs'] = @('Source\Core\GeneSearchFilterModel.cs')
$suites['Tests\Batch203\InterStateWarFrontlineEngineModelTests.cs'] = @('Source\World\InterStateWarFrontlineEngineModel.cs')
$suites['Tests\Batch204\IntrigueEvidenceAndFalseFlagModelTests.cs'] = @('Source\World\IntrigueEvidenceAndFalseFlagModel.cs')
$suites['Tests\Batch205\OccupationGovernanceSnapshotModelTests.cs'] = @('Source\World\OccupationGovernanceSnapshotModel.cs')
$suites['Tests\Batch206\PlayerCityEvacuationAndRecaptureModelTests.cs'] = @('Source\World\PlayerCityEvacuationAndRecaptureModel.cs')
$suites['Tests\Batch207\HomeOnThisWorldCharterModelTests.cs'] = @('Source\World\HomeOnThisWorldCharterModel.cs')
$suites['Tests\Batch208\Batch208bTests.cs'] = @('Source\World\InheritanceSphereBulletinModel.cs')
$suites['Tests\Batch209\PlayerSettlementFourTierTests.cs'] = @('Source\World\PlayerSettlementFourTierModel.cs')
$suites['Tests\Batch210\DistrictPersistentMarketLedgerTests.cs'] = @('Source\World\DistrictPersistentMarketLedgerModel.cs')
$suites['Tests\Batch211\LiraSharedCrisisBudgetModelTests.cs'] = @('Source\World\LiraSharedCrisisBudgetModel.cs')
$suites['Tests\Batch212\NoEmpireRoyaltyProgressionModelTests.cs'] = @('Source\Core\NoEmpireRoyaltyProgressionModel.cs')
$suites['Tests\Batch213\EnemyReplacementReachabilityTests.cs'] = @('Source\World\EnemyReplacementReachabilityModel.cs')
$suites['Tests\Batch214\OptionalLocalAiSanitizerModelTests.cs'] = @('Source\Core\OptionalLocalAiSanitizerModel.cs')
$suites['Tests\Batch215\DelegatedTransferCrisisModelTests.cs'] = @('Source\Colony\DelegatedTransferCrisisModel.cs')
$suites['Tests\Batch216\ModularDependencyMatrixModelTests.cs'] = @('Source\Core\ModularDependencyMatrixModel.cs')
$suites['Tests\Batch217\SixNation15PairMonteCarloModelTests.cs'] = @('Source\World\SixNation15PairMonteCarloModel.cs')
$results = New-Object 'System.Collections.Generic.List[object]'
$problems = New-Object 'System.Collections.Generic.List[string]'
$total = [Diagnostics.Stopwatch]::StartNew()
$originalLocation = Get-Location
try {
    Set-Location -LiteralPath $root
    $found = @(Get-ChildItem -LiteralPath (Join-Path $root 'Tests') -Directory | Where-Object {
        $_.Name -match '^Batch(\d{3})[A-Za-z]*$' -and [int]$Matches[1] -ge 130 -and [int]$Matches[1] -le 217
    } | ForEach-Object { Get-ChildItem -LiteralPath $_.FullName -Filter '*.cs' -Recurse -File } | ForEach-Object { $_.FullName.Substring($root.Length + 1) })
    $found += @($suites.Keys | Where-Object { $_ -like 'Tests\PureTests\*' -and (Test-Path -LiteralPath (Join-Path $root $_) -PathType Leaf) })
    foreach ($file in $found) { if (-not $suites.Contains($file)) { $problems.Add("Unmapped test source: $file") } }
    foreach ($file in $suites.Keys) { if ($file -notin $found) { $problems.Add("Missing mapped test source: $file") } }
    if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) { $problems.Add("Compiler missing: $compiler") }
    $index = 0
    foreach ($test in $suites.Keys) {
        $index++
        $watch = [Diagnostics.Stopwatch]::StartNew()
        $name = '{0:D2}-{1}' -f $index, [IO.Path]::GetFileNameWithoutExtension($test)
        $log = Join-Path $runDir ($name + '.log')
        $exe = Join-Path $runDir ($name + '.exe')
        $inputList = @($test) + @($suites[$test])
        $manifest = New-Object 'System.Collections.Generic.List[string]'
        $state = 'FAIL'
        $detail = ''
        $hash = 'unavailable'
        try {
            foreach ($relative in $inputList) {
                $path = Join-Path $root $relative
                if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing input: $relative" }
                $manifest.Add(('{0}  {1}' -f (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant(), $relative))
            }
            $manifestText = ($manifest -join "`n") + "`n"
            $sha = [Security.Cryptography.SHA256]::Create()
            try { $hash = ([BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($manifestText)))).Replace('-', '').ToLowerInvariant() } finally { $sha.Dispose() }
            [IO.File]::WriteAllText((Join-Path $runDir ($name + '.inputs.txt')), $manifestText, (New-Object Text.UTF8Encoding($false)))
            $arguments = @('/nologo', '/langversion:5', '/warnaserror+', '/target:exe', ('/out:' + $exe), '/reference:System.dll', '/reference:System.Core.dll', '/reference:System.Xml.dll') + @($inputList | ForEach-Object { Join-Path $root $_ })
            $savedPreference = $ErrorActionPreference
            try {
                $ErrorActionPreference = 'Continue'
                $compileOutput = @(& $compiler @arguments 2>&1 | ForEach-Object { $_.ToString() })
                $compileCode = $LASTEXITCODE
            } finally { $ErrorActionPreference = $savedPreference }
            [IO.File]::WriteAllText($log, (($compileOutput -join "`r`n") + "`r`n"), (New-Object Text.UTF8Encoding($false)))
            if ($compileCode -ne 0) { throw "Compilation failed (exit $compileCode); see log" }
            try {
                $ErrorActionPreference = 'Continue'
                $testOutput = @(& powershell.exe -NoProfile -ExecutionPolicy Bypass -File $hostScript $exe 2>&1 | ForEach-Object { $_.ToString() })
                $code = $LASTEXITCODE
            } finally { $ErrorActionPreference = $savedPreference }
            [IO.File]::AppendAllText($log, (($testOutput -join "`r`n") + "`r`n"), (New-Object Text.UTF8Encoding($false)))
            if ($code -ne 0) {
                $failureLine = ($testOutput | Where-Object { $_ -match '(?i)^\s*fail(?:ed)?\s*:' } | Select-Object -First 1)
                if (-not $failureLine) { $failureLine = ($testOutput | Where-Object { $_.Trim() } | Select-Object -Last 1) }
                throw "Test failed (exit $code): $failureLine; see log"
            }
            foreach ($line in $manifest) {
                $parts = $line -split '  ', 2
                if ((Get-FileHash -LiteralPath (Join-Path $root $parts[1]) -Algorithm SHA256).Hash.ToLowerInvariant() -ne $parts[0]) { throw "Input changed during run: $($parts[1])" }
            }
            $state = 'PASS'
            $detail = (($testOutput | Where-Object { $_.Trim() } | Select-Object -Last 1) -replace '\|', '/')
        } catch {
            $detail = $_.Exception.ToString() -replace '[\r\n|]+', ' '
            [IO.File]::AppendAllText($log, "`r`n" + $_.Exception.ToString() + "`r`n", (New-Object Text.UTF8Encoding($false)))
        }
        $watch.Stop()
        $results.Add([pscustomobject]@{ Test=$test; State=$state; Seconds=$watch.Elapsed.TotalSeconds; Hash=$hash; Detail=$detail; Log=$log })
        Write-Host ('{0} {1} ({2:N2}s) {3}' -f $state, $test, $watch.Elapsed.TotalSeconds, $detail)
    }
} catch { $problems.Add($_.Exception.ToString()) }
finally { Set-Location -LiteralPath $originalLocation; $total.Stop() }
$passed = @($results | Where-Object State -eq 'PASS').Count
$failed = @($results | Where-Object State -eq 'FAIL').Count
if ($results.Count -ne $suites.Count) { $problems.Add('The runner did not complete all mapped suites.') }
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 130-217 test summary')
$lines.Add('')
$lines.Add(('- UTC: {0:o}' -f [DateTime]::UtcNow))
$lines.Add(('- Suites: {0}; PASS: {1}; FAIL: {2}; runner errors: {3}; elapsed: {4:N2}s' -f $results.Count, $passed, $failed, $problems.Count, $total.Elapsed.TotalSeconds))
$lines.Add(('- Compiler: `{0}`; SHA-256: `{1}`' -f $compiler, $(if (Test-Path -LiteralPath $compiler) { (Get-FileHash -LiteralPath $compiler -Algorithm SHA256).Hash.ToLowerInvariant() } else { 'unavailable' })))
$lines.Add(('- Runner SHA-256: `{0}`' -f (Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash.ToLowerInvariant()))
$lines.Add(('- Logs and per-file input manifests: `{0}`' -f $runDir))
$lines.Add('- Input hash: SHA-256 of UTF-8 manifest lines `file-sha256  relative-path` in compile order, each terminated by LF.')
$lines.Add('- Each suite is compiled separately and its integer Main is invoked in an isolated PowerShell process. Exit 0 is required.')
$lines.Add('- Scope: C# test files in Tests/Batch130 through Tests/Batch217, including letter-suffixed batch directories, plus the eight Wave 1 standalone tests in Tests/PureTests identified by the Batch 145 evidence.')
$lines.Add('')
$lines.Add('| Suite | Result | Seconds | Input SHA-256 | Detail |')
$lines.Add('| --- | --- | ---: | --- | --- |')
foreach ($result in $results) { $lines.Add(('| {0} | {1} | {2:N2} | `{3}` | {4} |' -f $result.Test, $result.State, $result.Seconds, $result.Hash, $result.Detail)) }
if ($problems.Count -gt 0) { $lines.Add(''); $lines.Add('## Runner errors'); foreach ($problem in $problems) { $lines.Add('- ' + ($problem -replace '[\r\n]+', ' ')) } }
New-Item -ItemType Directory -Path (Split-Path $summary -Parent) -Force | Out-Null
[IO.File]::WriteAllLines($summary, $lines, (New-Object Text.UTF8Encoding($false)))
if ($failed -gt 0 -or $problems.Count -gt 0 -or $results.Count -eq 0) { exit 1 }
exit 0
