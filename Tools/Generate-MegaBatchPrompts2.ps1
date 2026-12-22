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

$specs = @(
    @{
        id='50'; dir='Source\Core'; model='RuntimeTickSchedulerContract.cs'; test='RuntimeTickSchedulerContractTests.cs'
        a=@"
SPECIFICATION (Batch 50A — Real RimWorld 1.7 WorldComponent Runtime Host + Pure Tick Scheduler Contract):
Create TWO new files (DO NOT add the RimWorld-dependent WorldComponent to Run-PureTests.ps1!):
1. `Source\Core\RuntimeTickSchedulerContract.cs` (100% pure C# 5, namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency):
   - Deterministic throttled tick scheduler (`RuntimeTickSchedulerEngine`) governing World daily tick, AI update interval, Cultural Event evaluation, Swarm pressure check, and Delegated Life interval with:
     - Re-entrancy guard (`IsTickInProgress` / `IsSavingInProgress` — NEVER runs tick logic during Scribe save/load!)
     - Bounded catch-up cap per frame (`MaxCatchUpStepsPerTick`) so loading a long gap never freezes the game
     - Per-subsystem fault isolation (a faulted optional subsystem records fault diagnostics and pauses only itself without crashing vanilla tick loop)
     - Strict `RuntimeTickSchedulerXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, `XmlResolver = null`, SHA-256 `StateDigest`).
2. `Source\World\RimWorld17InheritanceRuntimeHost.cs` (namespace `Inheritance.World`, thin real `RimWorld.Planet.WorldComponent` subclass compiling cleanly against real Steam 1.7.5033 `Assembly-CSharp.dll`!):
   - Holds `RuntimeTickSchedulerEngine`, `InheritanceCampaignFacade`, `CulturalEventDirectorEngine`, and safe `Scribe_Values` persistence in `ExposeData()` with pre-save consistency validation and fail-closed load error capture.
   - Read `Source\World\WorldStateComponent.cs` and `Source\World\RimWorld17WorldAdapters.cs` first for exact 1.7.5033 signatures.
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\RuntimeTickSchedulerContractTests.cs` and register `Source\Core\RuntimeTickSchedulerContract.cs` (NOT `RimWorld17InheritanceRuntimeHost.cs`) in `Build\Run-PureTests.ps1`.
Test interval scheduling, monotonic tick checks, re-entrancy/save-in-progress blocking, bounded catch-up caps, per-subsystem fault isolation & recovery, deterministic continuation after reload, and 20+ strict XML round-trip & tamper rejections.
"@
    },
    @{
        id='51'; dir='Source\Colony'; model='DirectMapInventoryBridgeContract.cs'; test='DirectMapInventoryBridgeContractTests.cs'
        a=@"
SPECIFICATION (Batch 51A — Real RimWorld 1.7 MapComponent Direct-Colony Bridge + Pure Inventory/Research Bridge Contract):
Create TWO new files (DO NOT add the RimWorld-dependent MapComponent to Run-PureTests.ps1!):
1. `Source\Colony\DirectMapInventoryBridgeContract.cs` (100% pure C# 5, namespace `Inheritance.Colony`, ZERO Verse/RimWorld/UnityEngine dependency):
   - Pure contract projecting direct-map physical stockpile items, reserved/forbidden/in-transit exclusions, local-only manufacturing material rule (remote delegated warehouses NEVER counted as local map crafting material!), shared global research projection, and caravan-ready stock snapshots with strict `DirectMapBridgeXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
2. `Source\Colony\RimWorld17ColonyMapHost.cs` (namespace `Inheritance.Colony`, thin real `Verse.MapComponent` subclass compiling cleanly against Steam 1.7.5033 `Assembly-CSharp.dll`!):
   - Safely snapshots `map.listerThings` / `Find.ResearchManager` into `DirectMapInventoryBridgeContract` DTOs with null/destroyed/forbidden guards and zero side effects on vanilla map state.
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\DirectMapInventoryBridgeContractTests.cs` and register `Source\Colony\DirectMapInventoryBridgeContract.cs` (NOT `RimWorld17ColonyMapHost.cs`) in `Build\Run-PureTests.ps1`.
Test physical stock aggregation, reserved/forbidden/in-transit exclusion, strict remote-warehouse material isolation, shared research synchronization, caravan stock reservation without double-booking, and 20+ strict XML round-trip & tamper rejections.
"@
    },
    @{
        id='52'; dir='Source\Core'; model='GameBootstrapLifecycleContract.cs'; test='GameBootstrapLifecycleContractTests.cs'
        a=@"
SPECIFICATION (Batch 52A — Real RimWorld 1.7 GameComponent Global Lifecycle Host + Pure Bootstrap Contract):
Create TWO new files (DO NOT add the RimWorld-dependent GameComponent to Run-PureTests.ps1!):
1. `Source\Core\GameBootstrapLifecycleContract.cs` (100% pure C# 5, namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency):
   - Pure lifecycle state machine (`Uninitialized -> Bootstrapping -> Ready / FaultedReadOnly`) governing `StartedNewGame` (start route validation, 4-DLC snapshot, Anomaly exclusion check), `LoadedGame` (Core7->8->9->10 schema migration audit via `SaveSchemaMigrationAuditor`, blocking new allocations/consumption BEFORE `Ready`!), and safe `ExposeData` pre-save gate + strict `BootstrapLifecycleXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
2. `Source\Core\RimWorld17InheritanceGameHost.cs` (namespace `Inheritance.Core`, thin real `Verse.GameComponent` subclass compiling cleanly against Steam 1.7.5033 `Assembly-CSharp.dll`!):
   - Connects `StartedNewGame()`, `LoadedGame()`, `ExposeData()` to `GameBootstrapLifecycleContract`, `RimWorld17DlcDetector`, and `ModSettingsContractModel` fail-closed.
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\GameBootstrapLifecycleContractTests.cs` and register `Source\Core\GameBootstrapLifecycleContract.cs` (NOT `RimWorld17InheritanceGameHost.cs`) in `Build\Run-PureTests.ps1`.
Test all lifecycle phases, strict blocking of allocations/mutations before `Ready`, Anomaly active rejection, Core7->10 clean vs contaminated load decisions, idempotent re-entry guards, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='53'; dir='Source\World'; model='WorldObjectAndSiteXmlExporter.cs'; test='WorldObjectAndSiteXmlExporterTests.cs'
        a=@"
SPECIFICATION (Batch 53A — RimWorld 1.7 WorldObjectDef & SitePartDef XML Exporter for Cities, Delegated Sites, Districts & Odyssey Relics):
Create pure C# 5 `Source\World\WorldObjectAndSiteXmlExporter.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Generate valid RimWorld 1.7 XML for:
- 4-tier Six-Nation City `WorldObjectDef` entries (Tier 1..4 distinct visual/scale tags)
- 4 Delegated Site Specialization `WorldObjectDef` entries (`AgriculturalVillage`, `MiningOutpost`, `TradingPost`, `Waystation`)
- City District Visit, Refugee Camp, Cultural Relay Beacon, and Ancient Relic Site `SitePartDef` entries
- 100%-parity EN/JA Keyed XML + strict `XmlDocument` validator (`DtdProcessing.Prohibit`, `XmlResolver = null`, zero duplicate defNames, zero Anomaly refs, deterministic SHA-256 export digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\WorldObjectAndSiteXmlExporterTests.cs` and register `Source\World\WorldObjectAndSiteXmlExporter.cs` in `Build\Run-PureTests.ps1`.
Test all exported WorldObjectDefs & SitePartDefs, strict XML parsing, zero duplicate defNames, zero Anomaly refs, 100% EN/JA Keyed parity, deterministic SHA-256 digest, and 20+ negative validation/tamper tests.
"@
    },
    @{
        id='54'; dir='Source\Core'; model='CombatAndBuildingBalanceModel.cs'; test='CombatAndBuildingBalanceTests.cs'
        a=@"
SPECIFICATION (Batch 54A — P09/P12 Six-Culture Weapon/Apparel/Architecture Mathematical Balance Auditor):
Create pure C# 5 `Source\Core\CombatAndBuildingBalanceModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\Core\CultureContentCatalogueModel.cs` first.
Evaluate all 60 items across 6 cultures against vanilla RimWorld 1.7 tier envelopes (`Early`, `Mid`, `High`):
- Weapon DPS, armor penetration, range, cooldown, market-value-to-DPS efficiency
- Apparel sharp/blunt/heat armor, mass, insulation, work-to-make ratio
- Architecture HP, build cost, beauty/utility tier bounds, market value sanity
- TradeGoods silver-per-kg density and anti-exploit weight/value ceiling
Ensure EVERY culture has distinct strength/tradeoff profiles with ZERO overpowered outliers and ZERO dead/unusable items; export deterministic `BalanceAuditReport` + strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CombatAndBuildingBalanceTests.cs` and register `Source\Core\CombatAndBuildingBalanceModel.cs` in `Build\Run-PureTests.ps1`.
Test all 60 items passing standard balance envelopes, tier monotonicity (`Early < Mid < High` power/cost progression), culture differentiation checks, detection of injected OP weapons / zero-cost buildings / exploit trade goods, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='55'; dir='Source\Colony'; model='ResidentPolicyAndMoraleModel.cs'; test='ResidentPolicyAndMoraleTests.cs'
        a=@"
SPECIFICATION (Batch 55A — P04 Delegated Site Resident Policies, Multi-Culture Harmony, Morale & Immutable Family-Kinship Preservation Model, per Docs/P04DelegatedLifePlan.md L13, L77):
Create pure C# 5 `Source\Colony\ResidentPolicyAndMoraleModel.cs` (namespace `Inheritance.Colony`, ZERO Verse/RimWorld/UnityEngine dependency).
Model:
- Four policy axes per delegated site/resident: FoodPolicy, ApparelPolicy, MedicalPolicy, WorkSchedulePolicy, plus safe preset cloning between sites.
- Immutable family/kinship link records (`KinshipEdge`: Parent/Child/Spouse/Sibling) that NEVER get reset or dropped during custody, delegated life updates, or policy changes!
- Multi-culture resident morale calculator (accounting for food fulfillment, cultural festival/harmony bonus, overwork penalty, family separation/reunion) with deterministic daily tick updates and `ResidentPolicyMoraleXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\ResidentPolicyAndMoraleTests.cs` and register `Source\Colony\ResidentPolicyAndMoraleModel.cs` in `Build\Run-PureTests.ps1`.
Test all 4 policy axes, preset cloning, immutable family kinship preservation across updates/reloads, morale bounds `[0..100]`, multi-culture harmony & shortage breakdown warnings, idempotent day progression, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='56'; dir='Source\World'; model='NationMilitaryAndReinforcementModel.cs'; test='NationMilitaryAndReinforcementTests.cs'
        a=@"
SPECIFICATION (Batch 56A — P05/P08 Six-Nation Asymmetric Military Doctrines, Garrison Replenishment & Allied Reinforcement Dispatch Model):
Create pure C# 5 `Source\World\NationMilitaryAndReinforcementModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model:
- Each of the 6 nations' asymmetric doctrine & force composition (infantry, ranged, heavy/artillery, mobile scouts, engineers) scaled by city count and tier (1..4).
- Allied reinforcement dispatch (`Prepared -> EnRoute -> Deployed -> Returned / Lost`) gated by active `MutualDefense` or high relation, manpower conservation (dispatched garrison is subtracted from origin city — NEVER duplicated!), cooldowns, and post-battle casualty/replenishment accounting.
- Strict `NationMilitaryXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\NationMilitaryAndReinforcementTests.cs` and register `Source\World\NationMilitaryAndReinforcementModel.cs` in `Build\Run-PureTests.ps1`.
Test all 6 doctrines, strict manpower conservation during dispatch/return/casualties, alliance/relation gating, cooldown enforcement, idempotent `causeKey` replay, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='57'; dir='Source\World'; model='ReductionSwarmFrontlineModel.cs'; test='ReductionSwarmFrontlineTests.cs'
        a=@"
SPECIFICATION (Batch 57A — P08/P12 Reduction Swarm Encroachment Frontline, Bounded Adaptation & Purification Campaign Model):
Create pure C# 5 `Source\World\ReductionSwarmFrontlineModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model:
- Swarm frontline node graph (tile nodes with encroachment level `0..100`, active Swarm hive/relay strength, adjacent spread pressure).
- Bounded tactical adaptation (Swarm adapts modestly to repeated single-tactic counters with hard cap <= 35% resistance so NO player strategy is ever permanently soft-locked!).
- Coalition & player purification operations (`PreparePurification -> Execute -> Cleared / Repelled`) reducing encroachment and tracking global Swarm escalation-to-containment arc, strictly ZERO Anomaly references.
- Strict `ReductionSwarmFrontlineXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\ReductionSwarmFrontlineTests.cs` and register `Source\World\ReductionSwarmFrontlineModel.cs` in `Build\Run-PureTests.ps1`.
Test node spread determinism, bounded adaptation hard cap (never >35%), purification lifecycle & idempotency, containment victory transition, zero Anomaly refs, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='58'; dir='Source\World'; model='CulturalChronicleAndLegacyModel.cs'; test='CulturalChronicleAndLegacyTests.cs'
        a=@"
SPECIFICATION (Batch 58A — P09/P10 Deterministic Campaign Chronicle, Cultural Monuments & EN/JA Rich-Text History Model):
Create pure C# 5 `Source\World\CulturalChronicleAndLegacyModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model:
- Append-only deterministic campaign chronicle recording major historical milestones (Founding, CityTierUp, TreatySigned, SiegeDefended, CityReclaimed, RelicRecovered, TechExchanged, CoalitionVictory, GenerationalSuccession) with SHA-256 hash-chained entries (`PreviousHash -> EntryHash`), pagination/filtering by nation/culture/category, and deterministic EN + JA narrative rendering (guaranteed 100% EN/JA entry parity, zero raw exception strings).
- Strict `CulturalChronicleXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CulturalChronicleAndLegacyTests.cs` and register `Source\World\CulturalChronicleAndLegacyModel.cs` in `Build\Run-PureTests.ps1`.
Test all milestone kinds, SHA-256 hash chain integrity, idempotent `causeKey` deduplication, nation/culture/category queries, EN/JA narrative parity, monument summary generation, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='59'; dir='Source\Core'; model='BiomeAndGeneAdaptationModel.cs'; test='BiomeAndGeneAdaptationTests.cs'
        a=@"
SPECIFICATION (Batch 59A — P11/P09 Six-Species x 16-Xenotype x 300-Gene Biome Survival & Balance Envelope Matrix):
Create pure C# 5 `Source\Core\BiomeAndGeneAdaptationModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\Core\SixSpeciesProfileModel.cs` and `Source\Core\GeneLibraryExpansion300.cs` first.
Evaluate survival suitability across 6 canonical biomes (`TemperateForest`, `BorealTundra`, `AridDesert`, `TropicalSwamp`, `MountainHighland`, `PollutedWasteland`) for all 6 cultural species and all 16 xenotypes:
- Computes comfortable temp range, food efficiency, work speed factor, travel speed factor, and viability tier (`Thriving`, `Viable`, `Harsh`, `Extreme`).
- Enforces anti-softlock & anti-invincibility balance invariants (no xenotype is `Extreme` in every biome; no xenotype is effortlessly `Thriving` in all 6 biomes without tradeoff!).
- Deterministic `BiomeAdaptationMatrixReport` + strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\BiomeAndGeneAdaptationTests.cs` and register `Source\Core\BiomeAndGeneAdaptationModel.cs` in `Build\Run-PureTests.ps1`.
Test all 6 species x 6 biomes and all 16 xenotypes x 6 biomes, verify anti-softlock & anti-invincibility balance invariants, metabolism/tradeoff correlation, deterministic digests, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='60'; dir='Source\Core'; model='LocalizationGlossaryAndParityAuditor.cs'; test='LocalizationGlossaryAndParityTests.cs'
        a=@"
SPECIFICATION (Batch 60A — Full EN/JA Localization Glossary Consistency, Placeholder & Formatting Auditor):
Create pure C# 5 `Source\Core\LocalizationGlossaryAndParityAuditor.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Build a deterministic translation quality auditor checking pairs of EN/JA RimWorld Keyed XML documents (`<LanguageData>`):
- Exact 100% key set equality (missing / extra / duplicate / empty keys)
- Exact `{0}`, `{1}`, `{2}` format placeholder parity (every placeholder index in EN appears identically in JA!)
- Balanced RimWorld color/rich-text tags (`<color=...>...</color>`, `<b>...</b>`) and no unescaped control chars
- Canonical Glossary enforcement (e.g., `"Inheritance Sphere"` <-> `"継承圏"`, `"Reduction Swarm"` <-> `"還元群"`, `"Delegated"` <-> `"委任"`, `"Anomaly"` forbidden in active feature copy)
- Max UI line length warnings for narrow buttons/headers + deterministic `LocalizationAuditReport` & XML codec (`System.Xml`, `DtdProcessing.Prohibit`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\LocalizationGlossaryAndParityTests.cs` and register `Source\Core\LocalizationGlossaryAndParityAuditor.cs` in `Build\Run-PureTests.ps1`.
Run auditor across real EN/JA Keyed XMLs exported by `ContentPackExportPlanner`, `ResearchAndScenarioXmlExporter`, and `CultureThingAndRecipeXmlExporter` (confirming 0 violations!), plus 30+ negative tests for missing/extra keys, `{0}`/`{1}` placeholder mismatch, unclosed color tags, forbidden Anomaly mentions, glossary drift, and control characters.
"@
    },
    @{
        id='61'; dir='Source\World'; model='ReleasePackagingPlannerModel.cs'; test='ReleasePackagingPlannerTests.cs'
        a=@"
SPECIFICATION (Batch 61A — RimWorld 1.7 Steam/Local Distribution Packaging & LoadFolders.xml Planner):
Create pure C# 5 `Source\World\ReleasePackagingPlannerModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model the complete RimWorld 1.7.5033 modular distribution layout (Core, World, Colony, Genes, 6x Architecture, 6x Arsenal, 6x Species = all modular packs):
- Generates valid RimWorld 1.7 `LoadFolders.xml` (`<loadFolders><v1.7><li>/</li><li>1.7</li></v1.7></loadFolders>`) with conditional DLC `<li IfModActive="ludeon.rimworld.biotech">...</li>` folders ONLY for Royalty/Ideology/Biotech/Odyssey (strictly ZERO Anomaly entries!).
- Maps required Assembly DLLs (`Inheritance.Core.dll`, `Inheritance.World.dll`, `Inheritance.Colony.dll`), `About/About.xml`, `Defs/`, `Languages/`, `Patches/`, and SHA-256 release checksum manifest.
- Enforces zero cross-pack file collision, valid load-order DAG, exact version alignment (`1.7` / `0.4.17`), and strict `ReleasePackagingXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\ReleasePackagingPlannerTests.cs` and register `Source\World\ReleasePackagingPlannerModel.cs` in `Build\Run-PureTests.ps1`.
Test complete `LoadFolders.xml` generation & strict XML parsing, conditional 4-DLC entries, zero Anomaly entries, zero file collisions, load-order DAG, SHA-256 manifest determinism, and 20+ negative/tamper rejections.
"@
    },
    @{
        id='62'; dir='Source\Core'; model='DiagnosticSupportBundleModel.cs'; test='DiagnosticSupportBundleTests.cs'
        a=@"
SPECIFICATION (Batch 62A — Privacy-Safe Player Diagnostic & Save-Triage Support Report Model):
Create pure C# 5 `Source\Core\DiagnosticSupportBundleModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Model deterministic player-facing triage & bug-report export:
- Classifies failure domains (`SaveMigrationRejected`, `AnomalyModConflict`, `MissingDependencyPack`, `SpentWitnessUnresolvedHold`, `RescueHandoverLocked`, `SubsystemFaultIsolated`, `XmlIntegrityMismatch`) into beginner-friendly EN/JA recovery guidance.
- Mandatory Privacy Scrubber: redacts Windows user profile paths (`C:\Users\<name>\...` -> `<USER_PROFILE>\...`), UNC paths, and raw tokens before exporting!
- Strict `DiagnosticSupportXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `ReportDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\DiagnosticSupportBundleTests.cs` and register `Source\Core\DiagnosticSupportBundleModel.cs` in `Build\Run-PureTests.ps1`.
Test all failure classifications, EN/JA recovery guidance parity, thorough privacy scrubbing (Windows `C:\Users\Ousuk\...`, forward-slash paths, nested paths, tokens), deterministic digests, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='63'; dir='Source\World'; model='FullDistributionVerificationModel.cs'; test='FullDistributionVerificationTests.cs'
        a=@"
SPECIFICATION (Batch 63A — Complete Distribution Gate Verifying ALL Exporters, LoadFolders, Localization Parity & Packaging Together):
Create pure C# 5 `Source\World\FullDistributionVerificationModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\World\FullModPackLintModel.cs`, `Source\World\WorldObjectAndSiteXmlExporter.cs`, `Source\World\ReleasePackagingPlannerModel.cs`, `Source\Core\CombatAndBuildingBalanceModel.cs`, `Source\Core\BiomeAndGeneAdaptationModel.cs`, and `Source\Core\LocalizationGlossaryAndParityAuditor.cs`.
Combine ALL verification gates into one single deterministic `FullDistributionGate.EvaluateAll()` producing `FullDistributionGateReport` (`Passed`, per-gate summary statuses, total verified Defs/XML files/translation keys, zero Anomaly proof, `DistributionMasterDigest` SHA-256) + strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\FullDistributionVerificationTests.cs`, register `Source\World\FullDistributionVerificationModel.cs` in `Build\Run-PureTests.ps1`, AND extend `Build\Export-ContentPacks.ps1` so running `Build\Export-ContentPacks.ps1 -OutputDir C:\Inheritance\work\generated-packs-175033` ALSO writes `LoadFolders.xml`, `WorldObjectDef`/`SitePartDef` XMLs, and `distribution-gate-report.xml` into `work\generated-packs-175033\` (NEVER touching `Mods\`) and verifies every file + SHA-256!
"@
    },
    @{
        id='64'; dir='Source\World'; model='MultiYearRegressionFuzzModel.cs'; test='MultiYearRegressionFuzzTests.cs'
        a=@"
SPECIFICATION (Batch 64A — Fast Deterministic Multi-Year & Multi-Seed Cross-Domain Regression & Invariant Fuzz Harness):
Create pure C# 5 `Source\World\MultiYearRegressionFuzzModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Design a FAST (< 100 ms per multi-seed campaign run!) deterministic regression & seeded-fuzz orchestrator checking ALL cross-domain invariants across multiple seeds, start routes, and 4-DLC subsets:
- Economic anti-arbitrage (`SellPrice < BuyPrice`)
- Military manpower conservation & evacuation population conservation
- Swarm adaptation hard cap (`<= 35%`)
- Spent witness 4-disposition conservation (`Total == Live + Pending + Disposed + Unresolved`)
- Treaty mutual exclusivity & council quorum integrity
- Save/reload continuation determinism (mid-run XML round-trip yields identical final SHA-256 digest!)
- Strict `RegressionFuzzReportXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 95+ FAST (< 500 ms total!) pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\MultiYearRegressionFuzzTests.cs` and register `Source\World\MultiYearRegressionFuzzModel.cs` in `Build\Run-PureTests.ps1`.
Test multi-seed (10+ seeds) x multiple start routes x multiple DLC subsets, verify every single cross-domain invariant holds with 0 violations, verify mid-run XML reload determinism, verify injected invariant breach detection, and 20+ strict XML round-trip & tamper rejections.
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

Write-Output ("Generated {0} mega-batch v2 prompt files (50a..64b) in {1}" -f ($specs.Count * 2), $sprintDir)
