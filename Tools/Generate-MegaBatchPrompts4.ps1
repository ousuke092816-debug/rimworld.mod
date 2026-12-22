$ErrorActionPreference = 'Stop'
$sprintDir = 'C:\Inheritance\work\codex-sprint-20261210'
New-Item -ItemType Directory -Path $sprintDir -Force | Out-Null

$header = @"
Language / Compiler target: C# 5 (/langversion:5) via fixed csc.exe (Build/Build-1.7.ps1, fixed 30 refs — use System.Xml ONLY, NO System.Xml.Linq!).
STRICT RULES:
1. DO NOT modify any existing 39 legacy product files, Mods/, Tests/*Smoke/, Build/Build-1.7.ps1, or any previously created unrelated model/test files.
2. Must compile cleanly with 0 warnings / 0 errors in C# 5 (/langversion:5 — no nameof, no `$"", no ?., no => expression-bodied members, no out var, no pattern matching).
3. Anomaly DLC is STRICTLY EXCLUDED everywhere. Target DLCs: Royalty / Ideology / Biotech / Odyssey.
4. Keep unit tests fast (< 500 ms total per new test file) while remaining thorough and deterministic.
"@

# Pinpoint fix batch for the 2 xenotype glossary mismatches caught by Batch 60b
$prompt60fix = @"
You are implementing Batch 60FIX for the RimWorld 1.7.5033 MOD "Inheritance Sphere" (C:\Inheritance).
$header

GOAL: Fix the 1 failing pure test detected at the end of Batch 60b:
`FAIL Localization planned exports all pairs clean: Inheritance.Genes/Languages/LANG/Keyed/Inheritance_Xenotypes_Keys.xml: PAIR/INH_XenotypeLabel_INH_Xeno_CataclysmVanguard:GlossaryMismatch Reduction Swarm / 還元群; PAIR/INH_XenotypeLabel_INH_Xeno_SphereArbiter:GlossaryMismatch Inheritance Sphere / 継承圏;`

Inspect `Source\Core\GeneLibraryExpansion300.cs` (or `GeneLibraryExpansion108.cs` / `180.cs`), `Source\Core\ContentPackExportPlanner.cs`, and `Source\Core\LocalizationGlossaryAndParityAuditor.cs` to align the Japanese/English xenotype display labels for `INH_Xeno_CataclysmVanguard` (using canonical `Reduction Swarm` <-> `還元群`) and `INH_Xeno_SphereArbiter` (using canonical `Inheritance Sphere` <-> `継承圏`) so ALL glossary parity tests pass cleanly without breaking any existing test!

VERIFICATION REQUIRED BEFORE FINISHING:
1. Run `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1` -> ALL PASS (0 failed).
2. Run `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175033-batch60fix-verify` -> 0 warnings / 0 errors across all 6 targets.
"@
Set-Content -LiteralPath (Join-Path $sprintDir 'prompt-60fix.txt') -Value $prompt60fix -Encoding UTF8

$specs = @(
    @{
        id='70'; dir='Source\Core'; model='RichLoreLocalizationModel.cs'; test='RichLoreLocalizationTests.cs'
        a=@"
SPECIFICATION (Batch 70A — Rich EN/JA Lore & Encyclopedia Localization Generator for 60 Culture Items, 16 Xenotypes & 300 Genes):
Create pure C# 5 `Source\Core\RichLoreLocalizationModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\Core\CultureContentCatalogueModel.cs`, `Source\Core\GeneLibraryExpansion300.cs`, and `Source\Core\LocalizationGlossaryAndParityAuditor.cs` first.
Generate rich, natural, player-facing EN and JA encyclopedia descriptions (weaving each culture's aesthetic, tactical strength, and tradeoff — NOT raw mechanical tag dumps!) for all 60 cultural items, all 16 xenotypes, and all 300 genes:
- Exports valid RimWorld 1.7 `<LanguageData>` EN & JA Keyed XML documents.
- Guarantees 100% PASS through `LocalizationGlossaryAndParityAuditor` (exact key parity, exact `{0}` placeholder parity, canonical glossary terms `"Inheritance Sphere"`<->`"継承圏"` and `"Reduction Swarm"`<->`"還元群"`, zero Anomaly mentions, zero control chars, deterministic SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\RichLoreLocalizationTests.cs` and register `Source\Core\RichLoreLocalizationModel.cs` in `Build\Run-PureTests.ps1`.
Test all 60 items + 16 xenotypes + 300 genes rich EN/JA coverage, pass `LocalizationGlossaryAndParityAuditor` with 0 violations, verify zero raw tag-dump strings, zero Anomaly mentions, deterministic SHA-256 digest, and 20+ negative validation tests.
"@
    },
    @{
        id='71'; dir='Source\World'; model='DiplomacyAndEventTextBankModel.cs'; test='DiplomacyAndEventTextBankTests.cs'
        a=@"
SPECIFICATION (Batch 71A — Six-Nation Diplomacy Dialogue, 8 Cultural Event Letters, 8 Start Intros & 4 Victory Epilogues EN/JA Text Bank):
Create pure C# 5 `Source\World\DiplomacyAndEventTextBankModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\World\WorldDiplomacyAndGrowthModel.cs`, `Source\World\CulturalEventDirectorModel.cs`, `Source\World\CampaignVictoryArcModel.cs`, and `Source\Core\LocalizationGlossaryAndParityAuditor.cs` first.
Provide rich, personality-distinct EN/JA text entries covering:
- 6 nations x 8 diplomatic situations (Greeting, TradeOffer, TreatySigned, Warning, WarDeclared, Ceasefire, ReinforcementArrived, Gratitude) = 48 dialogue pairs
- 8 cultural event notification letters (Title + Body)
- 8 start route opening arrival letters
- 4 campaign victory epilogues
Exports valid EN & JA `<LanguageData>` Keyed XML verified with `LocalizationGlossaryAndParityAuditor` (0 violations, exact `{0}`/`{1}` placeholder parity, zero Anomaly mentions, deterministic SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\DiplomacyAndEventTextBankTests.cs` and register `Source\World\DiplomacyAndEventTextBankModel.cs` in `Build\Run-PureTests.ps1`.
Test all 48 diplomacy dialogues + 8 event letters + 8 start intros + 4 epilogues, verify 0 `LocalizationGlossaryAndParityAuditor` violations, `{0}`/`{1}` placeholder formatting with sample arguments, deterministic SHA-256 digest, and negative tamper checks.
"@
    },
    @{
        id='72'; dir='Source\World'; model='RimWorld17PatchOperationsExporter.cs'; test='RimWorld17PatchOperationsExporterTests.cs'
        a=@"
SPECIFICATION (Batch 72A — Non-Destructive RimWorld 1.7 PatchOperation XML Generator):
Create pure C# 5 `Source\World\RimWorld17PatchOperationsExporter.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\World\FactionReplacementAndSwarmModel.cs` first.
Generate valid, non-destructive RimWorld 1.7 `<Patch>` XML documents using `PatchOperationFindMod`, `PatchOperationConditional`, `PatchOperationAdd`, and `PatchOperationReplace` for:
1. Vanilla faction replacement rules (safe conditional patches gated on `Inheritance.World` without mutating core vanilla files directly)
2. MainTab button injection (`MainButtonDef` for Inheritance Sphere dashboard)
3. Conditional 4-DLC patches (`Royalty`, `Ideology`, `Biotech`, `Odyssey` ONLY — strictly ZERO `Anomaly` / `ludeon.rimworld.anomaly` patch operations!)
Includes strict XML & XPath syntax validator (`XmlDocument` with `DtdProcessing.Prohibit`, `XmlResolver = null`, no malformed XPath predicates, deterministic SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\RimWorld17PatchOperationsExporterTests.cs` and register `Source\World\RimWorld17PatchOperationsExporter.cs` in `Build\Run-PureTests.ps1`.
Test all generated `<Patch>` XML documents, valid `PatchOperation*` class attributes, non-empty valid XPaths, conditional 4-DLC gating, strict Anomaly exclusion, deterministic digests, and 20+ negative/malformed XPath & tamper rejections.
"@
    },
    @{
        id='73'; dir='Source\World'; model='SafeModStagingDeployModel.cs'; test='SafeModStagingDeployTests.cs'
        a=@"
SPECIFICATION (Batch 73A — Safe Mods/ Staging Deployment, Backup Verification & Atomic Rollback Planner):
Create pure C# 5 `Source\World\SafeModStagingDeployModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model safe deployment from `work/generated-packs-175033/` into target RimWorld `Mods/` directories WITHOUT touching any legacy 39 C# files or sealed archives:
- Computes deterministic file-level diff plan (`Add`, `Update`, `Unchanged`, `ForbiddenOverwrite`)
- Strictly rejects path traversal (`..`), absolute paths outside staging root, overwriting protected legacy paths, or deploying unverified/mismatched SHA-256 artifacts
- Generates an explicit pre-deploy backup manifest & rollback plan (`BackupManifest -> DeployPlan -> RollbackVerification`) so any failed deploy can restore byte-exact original state
- Strict `SafeModStagingXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\SafeModStagingDeployTests.cs` and register `Source\World\SafeModStagingDeployModel.cs` in `Build\Run-PureTests.ps1`.
Test diff planning, path-traversal blocking, protected-legacy-file blocking, SHA-256 mismatch blocking, rollback verification restoring exact baseline digest, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='74'; dir='Source\Colony'; model='BeginnerTutorialProgressModel.cs'; test='BeginnerTutorialProgressTests.cs'
        a=@"
SPECIFICATION (Batch 74A — P04 Beginner 7-Step Onboarding & Guided Action Tracker):
Create pure C# 5 `Source\Colony\BeginnerTutorialProgressModel.cs` (namespace `Inheritance.Colony`, ZERO Verse/RimWorld/UnityEngine dependency).
Model a non-intrusive, skippable 7-step beginner guide aligned with `Docs/P04DelegatedLifePlan.md`:
1. `InspectFrozenCustody` -> 2. `ObserveRationShortage` -> 3. `ExecuteFirstPersonalResupply` -> 4. `ResumeHeldMaintenance` -> 5. `ScheduleDelegatedLifeStart` -> 6. `VerifyAlternateRescueEligibility` -> 7. `VisitAlliedCityDistrict`
- Supports explicit step completion (idempotent on `causeKey`), dismiss/re-enable without ever blocking core gameplay or recovery actions, EN/JA beginner-friendly step cards (CurrentMode / WhyItMatters / NextClick), and strict `BeginnerTutorialXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\BeginnerTutorialProgressTests.cs` and register `Source\Colony\BeginnerTutorialProgressModel.cs` in `Build\Run-PureTests.ps1`.
Test all 7 steps in-order & out-of-order completion, idempotent `causeKey`, dismiss/re-enable preserving completed progress, EN/JA card parity, non-blocking guarantee, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='75'; dir='Source\World'; model='DiplomaticGiftAndFavorModel.cs'; test='DiplomaticGiftAndFavorTests.cs'
        a=@"
SPECIFICATION (Batch 75A — Six-Nation Diplomatic Gifts, Cultural Preference Bonuses & Ceasefire Reparations Model):
Create pure C# 5 `Source\World\DiplomaticGiftAndFavorModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model diplomatic gift valuation & favor mechanics across all 6 nations:
- Cultural preference multipliers (each nation values specific cultural trade/craft categories higher and rejects forbidden/insulting categories!)
- Diminishing returns per quadrum to prevent trivial instant-ally silver spam
- Explicit War -> Ceasefire reparation silver calculation scaled by war duration, occupied cities, and relation deficit
- Strict idempotent `causeKey` ledger, silver/item conservation, relation clamping `[-100, +100]`, and `DiplomaticGiftFavorXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\DiplomaticGiftAndFavorTests.cs` and register `Source\World\DiplomaticGiftAndFavorModel.cs` in `Build\Run-PureTests.ps1`.
Test all 6 nations' cultural gift preferences, rejected contraband gifts, quadrum diminishing returns, ceasefire reparation math, relation clamping, idempotent replay, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='76'; dir='Source\Colony'; model='DelegatedInfrastructureAndFuelModel.cs'; test='DelegatedInfrastructureAndFuelTests.cs'
        a=@"
SPECIFICATION (Batch 76A — P04 Delegated Site Infrastructure Upgrades, Power/Fuel Balance & Winter Heating Safety Model):
Create pure C# 5 `Source\Colony\DelegatedInfrastructureAndFuelModel.cs` (namespace `Inheritance.Colony`, ZERO Verse/RimWorld/UnityEngine dependency).
Model physical infrastructure at delegated sites (`Warehouse`, `Infirmary`, `Workshop`, `PerimeterWall`, `HeatingPlant`, `RelayTower`):
- Staged upgrades (Tier 1..3) requiring real local physical materials + shared player research + worker days
- Daily power/fuel consumption scaled by season/ambient temperature (winter heating multiplier), generating early low-fuel/hypothermia alerts before shutdown
- Strict material & fuel conservation (never negative fuel, never builds from remote warehouses), idempotent `causeKey` upgrades, and `DelegatedInfrastructureXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\DelegatedInfrastructureAndFuelTests.cs` and register `Source\Colony\DelegatedInfrastructureAndFuelModel.cs` in `Build\Run-PureTests.ps1`.
Test all 6 infrastructure types, Tier 1..3 upgrade material/research gates, winter heating multiplier & fuel exhaustion alerts, exact conservation, idempotent replay, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='77'; dir='Source\World'; model='SwarmWaveTacticalSimulatorModel.cs'; test='SwarmWaveTacticalSimulatorTests.cs'
        a=@"
SPECIFICATION (Batch 77A — P08/P12 Reduction Swarm Tactical Wave Defense & Attrition Simulator):
Create pure C# 5 `Source\World\SwarmWaveTacticalSimulatorModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\World\FactionReplacementAndSwarmModel.cs` and `Source\World\ReductionSwarmFrontlineModel.cs` first.
Model deterministic tactical wave resolution when Reduction Swarm assaults a direct city, allied city, or delegated outpost:
- Combines wave composition (5 Swarm roles), Swarm adaptation resistance (strictly capped <= 35%), defender garrison, wall/turret tier, and allied reinforcements
- Produces deterministic battle outcome (`DecisiveVictory`, `CostlyVictory`, `TacticalRetreat`, `Overrun`), defender/attacker casualties (exact manpower conservation — casualties <= deployed force!), infrastructure damage, and non-Anomaly salvage rewards
- Strict idempotent `causeKey` battle ledger & `SwarmWaveSimulatorXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\SwarmWaveTacticalSimulatorTests.cs` and register `Source\World\SwarmWaveTacticalSimulatorModel.cs` in `Build\Run-PureTests.ps1`.
Test all 5 Swarm roles, <=35% adaptation cap enforcement, reinforcement impact, all 4 battle outcomes, exact casualty conservation, zero Anomaly rewards, deterministic seeded replays, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='78'; dir='Source\Core'; model='CommandGizmoContractModel.cs'; test='CommandGizmoContractTests.cs'
        a=@"
SPECIFICATION (Batch 78A — RimWorld 1.7 Command/Gizmo & Confirmation Dialog Pure Contract + Thin Colony Bridge):
Create TWO new files (DO NOT add the RimWorld-dependent bridge to Run-PureTests.ps1!):
1. `Source\Core\CommandGizmoContractModel.cs` (100% pure C# 5, namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency):
   - Pure descriptor model for player-facing map/world gizmo buttons (`OpenDelegatedDashboard`, `PreparePersonalResupply`, `InitiateRescueHandover`, `RetireSpentWitnessBatch`, `OpenWorldDiplomacy`) with localized EN/JA label, tooltip, enabled/disabled state + beginner-friendly disabled reason, and mandatory confirmation-dialog text for irreversible actions (L8 rescue handover & Core8 witness retirement)!
2. `Source\Colony\RimWorld17GizmoAndDialogBridge.cs` (namespace `Inheritance.Colony`, thin RimWorld 1.7.5033 bridge converting `GizmoActionDescriptor` into real `Verse.Command_Action` + `Verse.Dialog_MessageBox.CreateConfirmation(...)` safely with null guards, compiling with 0 warnings against real 1.7.5033 `Assembly-CSharp.dll`!).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CommandGizmoContractTests.cs` and register `Source\Core\CommandGizmoContractModel.cs` (NOT `RimWorld17GizmoAndDialogBridge.cs`) in `Build\Run-PureTests.ps1`.
Test all 5 gizmo descriptors, disabled-reason enforcement (never raw exceptions), mandatory confirmation flags on irreversible actions, EN/JA label/tooltip/dialog parity, and deterministic digest.
"@
    },
    @{
        id='79'; dir='Source\World'; model='FinalReleaseReadinessV2Model.cs'; test='FinalReleaseReadinessV2Tests.cs'
        a=@"
SPECIFICATION (Batch 79A — Final Cross-Suite Release Readiness v2 Auditor Unifying All 79 Batches):
Create pure C# 5 `Source\World\FinalReleaseReadinessV2Model.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\World\FullDistributionVerificationModel.cs`, `Source\Core\RichLoreLocalizationModel.cs`, `Source\World\DiplomacyAndEventTextBankModel.cs`, `Source\World\RimWorld17PatchOperationsExporter.cs`, and `Source\World\SafeModStagingDeployModel.cs`.
Build `FinalReleaseReadinessV2Auditor.EvaluateCompleteSuite()` unifying ALL distribution gates:
- FullDistributionGate (genes/xenotypes/culture/species/research/scenarios/factions/swarm/incidents/ideology/royalty/worldObjects/LoadFolders/balance/biome)
- RichLoreLocalizationModel & DiplomacyAndEventTextBankModel (0 `LocalizationGlossaryAndParityAuditor` violations!)
- RimWorld17PatchOperationsExporter (all `<Patch>` XML valid & Anomaly-free!)
- SafeModStagingDeployModel (staging plan clean & legacy-protected!)
- Explicit separation of `OfflineReadinessPassed` vs `NativeInGameVerified = false` (honest status reporting!)
- Deterministic `ReleaseV2MasterDigest` (SHA-256) + strict XML report codec (`System.Xml`, `DtdProcessing.Prohibit`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\FinalReleaseReadinessV2Tests.cs`, register `Source\World\FinalReleaseReadinessV2Model.cs` in `Build\Run-PureTests.ps1`, AND extend `Build\Export-ContentPacks.ps1` so running `Build\Export-ContentPacks.ps1 -OutputDir C:\Inheritance\work\generated-packs-175033` ALSO writes the rich lore Keyed XMLs, diplomacy/event text bank XMLs, `<Patch>` XMLs, and `final-release-v2-audit.xml` into `work\generated-packs-175033\` (NEVER touching `Mods\`) and verifies every file + SHA-256!
"@
    }
)

foreach ($s in $specs) {
    $id = $s.id
    $promptA = @"
You are implementing Batch ${id}A for the RimWorld 1.7.5033 MOD "Inheritance Sphere" (C:\Inheritance).
$header

$($s.a)

VERIFICATION REQUIRED BEFORE FINISHING:
1. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175033-batch${id}a-verify`` -> 0 warnings / 0 errors across all 6 targets.
2. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1`` -> ALL PASS (0 failed).
"@

    $promptB = @"
You are implementing Batch ${id}B for the RimWorld 1.7.5033 MOD "Inheritance Sphere" (C:\Inheritance).
$header

STRICT SCOPE:
Edit/create ONLY the test file (`Tests\PureTests\$($s.test)`), `Build\Run-PureTests.ps1` (if registration needed), any explicitly requested export script, and minimal bugfix in `$($s.dir)\$($s.model)` ONLY if tests expose a genuine defect.

$($s.b)

VERIFICATION REQUIRED BEFORE FINISHING:
1. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1`` -> ALL PASS (0 failed).
2. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175033-batch${id}b-verify`` -> 0 warnings / 0 errors across all 6 targets.
"@

    Set-Content -LiteralPath (Join-Path $sprintDir "prompt-${id}a.txt") -Value $promptA -Encoding UTF8
    Set-Content -LiteralPath (Join-Path $sprintDir "prompt-${id}b.txt") -Value $promptB -Encoding UTF8
}

Write-Output ("Generated 60fix + {0} mega-batch v4 prompt files (70a..79b) in {1}" -f ($specs.Count * 2), $sprintDir)
