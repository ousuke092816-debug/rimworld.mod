$ErrorActionPreference = 'Stop'
$sprintDir = 'C:\Inheritance\work\codex-sprint-20261210'
New-Item -ItemType Directory -Path $sprintDir -Force | Out-Null

$header = @"
Language / Compiler target: C# 5 (/langversion:5) via fixed csc.exe (Build/Build-1.7.ps1, fixed 30 refs — use System.Xml ONLY, NO System.Xml.Linq!).
STRICT RULES:
1. DO NOT modify any existing 39 legacy product files, Mods/, Tests/*Smoke/, Build/Build-1.7.ps1, or any previously created unrelated model/test files.
2. Must compile cleanly with 0 warnings / 0 errors in C# 5 (/langversion:5 — no nameof, no `$"", no ?., no => expression-bodied members, no out var, no pattern matching).
3. Anomaly DLC is STRICTLY EXCLUDED everywhere. Target DLCs: Royalty / Ideology / Biotech / Odyssey.
4. Keep unit tests fast (< 400 ms total per new test file) while remaining thorough and deterministic.
"@

$specs = @(
    @{
        id='80'; dir='Source\Colony'; model='GenerationalSuccessionModel.cs'; test='GenerationalSuccessionTests.cs'
        a=@"
SPECIFICATION (Batch 80A — Generational Succession, Aging, Mentorship & Immutable Kinship Lineage Model):
Create pure C# 5 `Source\Colony\GenerationalSuccessionModel.cs` (namespace `Inheritance.Colony`, ZERO Verse/RimWorld/UnityEngine dependency).
Model multi-generational delegated colonies: biological age progression, mentorship pairings (bounded skill transfer to apprentices without mutating mentor base skills), elder retirement transitions, legitimate natural death with exclusive corpse ID (never resurrecting/recreating dead pawns), immutable lineage/family tree links, and strict `GenerationalSuccessionXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\GenerationalSuccessionTests.cs` and register `Source\Colony\GenerationalSuccessionModel.cs` in `Build\Run-PureTests.ps1`.
Test aging progression, mentorship caps, retirement, legitimate death & exclusive corpse handling, immutable kinship lineage, idempotent `causeKey`, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='81'; dir='Source\World'; model='DynamicRegionalMarketModel.cs'; test='DynamicRegionalMarketTests.cs'
        a=@"
SPECIFICATION (Batch 81A — Seasonal Harvest, Wartime Scarcity & Anti-Arbitrage Dynamic Regional Market Model):
Create pure C# 5 `Source\World\DynamicRegionalMarketModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model seasonal supply/demand shifts (BumperHarvest, Normal, WinterShortage, SiegeScarcity) across all 6 nations' regional markets while strictly enforcing global cross-city anti-arbitrage (`MaxRegionalSellPrice < MinRegionalBuyPrice` across any simultaneous city pair so infinite silver loops remain impossible!). Include deterministic price curve snapshots and `DynamicRegionalMarketXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\DynamicRegionalMarketTests.cs` and register `Source\World\DynamicRegionalMarketModel.cs` in `Build\Run-PureTests.ps1`.
Test all 4 market states across 6 nations, exhaustive pairwise cross-city anti-arbitrage invariants, deterministic seasonal transitions, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='82'; dir='Source\World'; model='IntelligenceAndTrustModel.cs'; test='IntelligenceAndTrustTests.cs'
        a=@"
SPECIFICATION (Batch 82A — Six-Nation Reconnaissance, Swarm Early-Warning & Long-Term Diplomatic Trust Model):
Create pure C# 5 `Source\World\IntelligenceAndTrustModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model recon missions yielding deterministic early warnings for Reduction Swarm waves and neighbor troop movements, plus long-term diplomatic trust scores (`0..100`) updated by treaty fulfillment vs breach penalties, decay/recovery rates, and strict `IntelligenceTrustXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\IntelligenceAndTrustTests.cs` and register `Source\World\IntelligenceAndTrustModel.cs` in `Build\Run-PureTests.ps1`.
Test recon dispatch/completion, Swarm early-warning lead days, trust score bounds `[0..100]`, breach penalty decay, idempotent `causeKey`, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='83'; dir='Source\Core'; model='BlueprintCraftQualityModel.cs'; test='BlueprintCraftQualityTests.cs'
        a=@"
SPECIFICATION (Batch 83A — Cultural Blueprint Licensing, Workshop Mastery & Deterministic Craft Quality Distribution Model):
Create pure C# 5 `Source\Core\BlueprintCraftQualityModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Model RimWorld quality tiers (`Awful`, `Poor`, `Normal`, `Good`, `Excellent`, `Masterwork`, `Legendary`) deterministically from artisan skill (`0..20`), cultural workshop tier (`1..3`), blueprint unlock verification, and seeded roll; enforce strict probability normalization (sum == 1.0 within 1e-4f), blueprint gating (cannot craft locked cultural blueprint), and `BlueprintCraftQualityXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\BlueprintCraftQualityTests.cs` and register `Source\Core\BlueprintCraftQualityModel.cs` in `Build\Run-PureTests.ps1`.
Test probability normalization across skills 0..20 x tiers 1..3, blueprint lock gating, seeded determinism, higher-skill monotonicity, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='84'; dir='Source\Colony'; model='DelegatedSeasonalHazardModel.cs'; test='DelegatedSeasonalHazardTests.cs'
        a=@"
SPECIFICATION (Batch 84A — P04 Delegated Site Seasonal Hazards: ColdSnap, HeatWave, ToxicFallout, Drought & Blight Safety Model):
Create pure C# 5 `Source\Colony\DelegatedSeasonalHazardModel.cs` (namespace `Inheritance.Colony`, ZERO Verse/RimWorld/UnityEngine dependency).
Model seasonal hazards affecting delegated sites (additional fuel/food/medicine drain, outdoor labor pause recommendations, non-lethal early-warning grace periods before health escalation, zero Anomaly hazards) with exact supply conservation, EN/JA hazard alert cards, and `DelegatedSeasonalHazardXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\DelegatedSeasonalHazardTests.cs` and register `Source\Colony\DelegatedSeasonalHazardModel.cs` in `Build\Run-PureTests.ps1`.
Test all 5 hazard kinds, supply consumption caps (never negative), outdoor pause triggers, EN/JA alert parity, idempotent day advancement, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='85'; dir='Source\Colony'; model='ConvoyScheduleOptimizerModel.cs'; test='ConvoyScheduleOptimizerTests.cs'
        a=@"
SPECIFICATION (Batch 85A — Multi-Site Conflict-Free Scheduled Convoy Planner & Bottleneck Detector):
Create pure C# 5 `Source\Colony\ConvoyScheduleOptimizerModel.cs` (namespace `Inheritance.Colony`, ZERO Verse/RimWorld/UnityEngine dependency).
Model conflict-free periodic convoy dispatch planning across direct cities and delegated sites: matches surplus suppliers to deficit sites respecting caravan weight/slot caps, winter travel time multipliers, zero double-allocation of physical stock or caravans, deficit bottleneck alerts, and strict `ConvoyScheduleXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\ConvoyScheduleOptimizerTests.cs` and register `Source\Colony\ConvoyScheduleOptimizerModel.cs` in `Build\Run-PureTests.ps1`.
Test surplus-to-deficit matching, zero double-booking of stock/caravans, winter delay buffering, unserviced deficit alerts, determinism, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='86'; dir='Source\Core'; model='SpeciesSocialAffinityModel.cs'; test='SpeciesSocialAffinityTests.cs'
        a=@"
SPECIFICATION (Batch 86A — Six-Species & 16-Xenotype Multi-Culture Social Affinity & Harmony Curve Model):
Create pure C# 5 `Source\Core\SpeciesSocialAffinityModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Model deterministic social compatibility and multi-culture harmony across all 6 cultural species and 16 xenotypes: baseline affinity matrix, shared-festival / joint-work harmony improvement, bounded friction penalties (never causing permanent unrecoverable breakdown spirals!), and `SpeciesSocialAffinityXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\SpeciesSocialAffinityTests.cs` and register `Source\Core\SpeciesSocialAffinityModel.cs` in `Build\Run-PureTests.ps1`.
Test symmetry/bounds across all 6x6 species pairs and 16 xenotypes, festival mitigation curves, bounded friction caps, determinism, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='87'; dir='Source\World'; model='RefugeeAndResettlementModel.cs'; test='RefugeeAndResettlementTests.cs'
        a=@"
SPECIFICATION (Batch 87A — War/Swarm Refugee Hosting, Prisoner Exchange & Post-Liberation Resettlement Model):
Create pure C# 5 `Source\World\RefugeeAndResettlementModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model refugee intake from besieged/occupied cities, shelter/food capacity checks, diplomatic goodwill rewards, prisoner exchange agreements, and post-liberation voluntary return/resettlement with STRICT population conservation (`TotalTracked == Hosted + Returned + Resettled + Lost` — zero duplication or disappearance!) and `RefugeeResettlementXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\RefugeeAndResettlementTests.cs` and register `Source\World\RefugeeAndResettlementModel.cs` in `Build\Run-PureTests.ps1`.
Test refugee intake, capacity blocking, prisoner exchange, post-liberation return, strict population conservation across all transitions, idempotent `causeKey`, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='88'; dir='Source\Core'; model='CultureArtAndTaleXmlExporter.cs'; test='CultureArtAndTaleXmlExporterTests.cs'
        a=@"
SPECIFICATION (Batch 88A — RimWorld 1.7 Culture TaleDef & RulePackDef Art/Monument Grammar XML Exporter):
Create pure C# 5 `Source\Core\CultureArtAndTaleXmlExporter.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Export valid RimWorld 1.7 `<Defs>` containing 6 cultural `<RulePackDef>` monument/art grammar packs and 8 `<TaleDef>` milestone tales (defName strictly `[A-Za-z0-9_]+`, valid `taleClass`, `type`, `rulePack/rulesStrings`), plus 100%-parity EN/JA Keyed XML, zero Anomaly refs, strict `XmlDocument` (`DtdProcessing.Prohibit`), and deterministic SHA-256 digest.
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CultureArtAndTaleXmlExporterTests.cs` and register `Source\Core\CultureArtAndTaleXmlExporter.cs` in `Build\Run-PureTests.ps1`.
Test all 6 RulePackDefs + 8 TaleDefs XML structure, `[A-Za-z0-9_]+` defNames, zero Anomaly refs, 100% EN/JA Keyed parity, deterministic SHA-256 digest, and 20+ negative validation tests.
"@
    },
    @{
        id='89'; dir='Source\World'; model='CulturalQuestCatalogExporter.cs'; test='CulturalQuestCatalogExporterTests.cs'
        a=@"
SPECIFICATION (Batch 89A — 12 Cultural/Coalition/Swarm Quest Lifecycle Model & RimWorld 1.7 QuestScriptDef XML Exporter):
Create pure C# 5 `Source\World\CulturalQuestCatalogExporter.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model 12 canonical quests (6 culture quests, 3 six-nation coalition quests, 3 Reduction Swarm purification quests — strictly ZERO Anomaly quests!) with lifecycle (`Offered -> Accepted -> Completed / Failed / Expired`), single-payout idempotency (`causeKey`), valid RimWorld 1.7 `<QuestScriptDef>` XML draft export (`[A-Za-z0-9_]+` defNames, `rootSelectionWeight`, `expireDaysRange`), 100%-parity EN/JA Keyed XML, and strict state XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CulturalQuestCatalogExporterTests.cs` and register `Source\World\CulturalQuestCatalogExporter.cs` in `Build\Run-PureTests.ps1`.
Test all 12 quests lifecycle, no double-reward payout, expiration, valid QuestScriptDef XML, EN/JA parity, zero Anomaly refs, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='90'; dir='Source\World'; model='SphereGovernanceCapacityModel.cs'; test='SphereGovernanceCapacityTests.cs'
        a=@"
SPECIFICATION (Batch 90A — Direct-City Hub Governance & Uncapped Delegated Network Efficiency Curve Model, per Docs/P04DelegatedLifePlan.md L17):
Create pure C# 5 `Source\World\SphereGovernanceCapacityModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model administrative coordination between direct player cities (2..3 typical) and many delegated sites WITHOUT enforcing an arbitrary hard site cap! Compute soft logistics overhead curve, relay hub bonuses, tax/upkeep summaries, and beginner-friendly EN/JA capacity guidance + strict `SphereGovernanceXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\SphereGovernanceCapacityTests.cs` and register `Source\World\SphereGovernanceCapacityModel.cs` in `Build\Run-PureTests.ps1`.
Test 1..20+ delegated sites (proving no hard cap blocks expansion!), smooth overhead monotonicity, relay bonuses, EN/JA guidance parity, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='91'; dir='Source\World'; model='SwarmCountermeasureResearchModel.cs'; test='SwarmCountermeasureResearchTests.cs'
        a=@"
SPECIFICATION (Batch 91A — Reduction Swarm Countermeasure Research, Anti-Adaptation Tech & Non-Anomaly Salvage Model):
Create pure C# 5 `Source\World\SwarmCountermeasureResearchModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model a 6-node non-Anomaly countermeasure research tree against Reduction Swarm (sensor sweeps, hardened bulkheads, purifier relays, coalition comms, carapace disruptors, core neutralizer) unlocking bounded tactical counter-bonuses (capped so combat stays meaningful), valid RimWorld 1.7 `ResearchProjectDef` XML (`[A-Za-z0-9_]+` defNames, acyclic DAG, non-overlapping view coordinates), EN/JA Keyed XML, and strict state XML codec (`System.Xml`, `DtdProcessing.Prohibit`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\SwarmCountermeasureResearchTests.cs` and register `Source\World\SwarmCountermeasureResearchModel.cs` in `Build\Run-PureTests.ps1`.
Test all 6 countermeasure nodes, acyclic DAG, bounded combat bonuses, zero Anomaly refs, `[A-Za-z0-9_]+` XML, EN/JA parity, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='92'; dir='Source\Core'; model='FourDlcSynergyMatrixModel.cs'; test='FourDlcSynergyMatrixTests.cs'
        a=@"
SPECIFICATION (Batch 92A — Complete 16-Combination Four-DLC Synergy & Graceful Degradation Auditor):
Create pure C# 5 `Source\Core\FourDlcSynergyMatrixModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\Core\DlcProgressionModel.cs` first.
Evaluate ALL 16 combinations of `(Royalty, Ideology, Biotech, Odyssey)` plus `Anomaly` rejection checks (32 total states):
- Verifies Base-only works with zero required DLCs
- Verifies each DLC activates its exact feature set (Royalty titles/permits, Ideology memes/precepts, Biotech 300 genes/16 xenotypes, Odyssey expeditions/relics) and pairwise synergies cleanly
- Verifies disabling any previously active DLC preserves historical progress without crashing or blocking saves
- Strictly rejects Anomaly dependency everywhere; exports `FourDlcMatrixReport` + strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\FourDlcSynergyMatrixTests.cs` and register `Source\Core\FourDlcSynergyMatrixModel.cs` in `Build\Run-PureTests.ps1`.
Test all 16 valid DLC combinations + all 16 Anomaly-active guard states, DLC toggle-off history preservation, pairwise synergies, deterministic digest, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='93'; dir='Source\Core'; model='AssetPathFallbackRegistryModel.cs'; test='AssetPathFallbackRegistryTests.cs'
        a=@"
SPECIFICATION (Batch 93A — RimWorld 1.7 Texture/Icon/Audio Path Registry & Vanilla Safe-Fallback Auditor):
Create pure C# 5 `Source\Core\AssetPathFallbackRegistryModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Build a deterministic asset-path registry scanning exported XML `<iconPath>`, `<texPath>`, `<factionIconPath>`, `<expandingIconTexture>`, `<texture>` tags:
- Validates relative path safety (no `..`, no backslashes, no empty paths, no control chars, no file extensions like `.png` in RimWorld texPaths!)
- Maps unshipped custom asset paths cleanly to verified vanilla RimWorld 1.7 fallback paths when running in placeholder/smoke mode so RimWorld NEVER throws red `Could not load UnityEngine.Texture2D` errors!
- Strict `AssetFallbackRegistryXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\AssetPathFallbackRegistryTests.cs` and register `Source\Core\AssetPathFallbackRegistryModel.cs` in `Build\Run-PureTests.ps1`.
Scan real XMLs exported by Gene/Faction/WorldObject/Culture exporters, verify path syntax (no `.png`, no backslashes, no `..`), verify vanilla fallback resolution, and 20+ negative/tamper tests.
"@
    },
    @{
        id='94'; dir='Source\Colony'; model='ThirtyMinutePlaythroughContract.cs'; test='ThirtyMinutePlaythroughContractTests.cs'
        a=@"
SPECIFICATION (Batch 94A — P04 Beginner First-30-Minutes End-to-End Playthrough & Save/Reload Contract):
Create pure C# 5 `Source\Colony\ThirtyMinutePlaythroughContract.cs` (namespace `Inheritance.Colony`, ZERO Verse/RimWorld/UnityEngine dependency).
Compose our real P04 pure engines (`RationSupplyDeliveryJournal`, `DelegatedLifeEngine`, `DelegatedSupplyAndLifeCoordinator`, `DelegatedHealthAndTreatmentModel`, `DelegatedRescueHandoverEngine`, `SpentWitnessRetirementEngine`, `BeginnerTutorialProgressModel`) into a deterministic step-by-step playthrough contract executing:
Step 1 Register custody -> Step 2 Detect shortage -> Step 3 Personal resupply + XML reload -> Step 4 Delegated life interval + XML reload -> Step 5 Medical care + XML reload -> Step 6 Alternate rescue handover + XML reload -> Step 7 Spent witness small-batch retirement + conservation audit!
Assert zero double-credit, zero conservation violation, and byte-exact reload continuity at every single step!
"@
        b=@"
Implement 95+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\ThirtyMinutePlaythroughContractTests.cs` and register `Source\Colony\ThirtyMinutePlaythroughContract.cs` in `Build\Run-PureTests.ps1`.
Test full 7-step playthrough with XML save/reload injected between EVERY step, verify idempotent replay at every checkpoint, verify fault/mismatch abort leaves zero leaked locks, and verify deterministic final digest.
"@
    },
    @{
        id='95'; dir='Source\Core'; model='ModLoadOrderCompatibilityModel.cs'; test='ModLoadOrderCompatibilityTests.cs'
        a=@"
SPECIFICATION (Batch 95A — RimWorld 1.7 Active Mod Load-Order, Dependency & Conflict Guard Model):
Create pure C# 5 `Source\Core\ModLoadOrderCompatibilityModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Evaluate an ordered list of active RimWorld `packageId`s (e.g., `ludeon.rimworld`, optional `brrainz.harmony`, optional `ludeon.rimworld.royalty/ideology/biotech/odyssey`, optional `erdelf.humanoidalienraces`, `inheritance.core`, `inheritance.world`, `inheritance.colony`, `inheritance.genes`, culture/species packs):
- Detects wrong order (e.g. `inheritance.colony` before `inheritance.core`, `inheritance.species.*` before HAR or without HAR)
- Detects missing required dependencies, duplicate packageIds, legacy 1.6 duplicate packs, and `ludeon.rimworld.anomaly` presence (clear warning/exclusion policy)
- Produces beginner-friendly EN/JA load-order repair suggestions + deterministic `ModLoadOrderReport` & XML codec (`System.Xml`, `DtdProcessing.Prohibit`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\ModLoadOrderCompatibilityTests.cs` and register `Source\Core\ModLoadOrderCompatibilityModel.cs` in `Build\Run-PureTests.ps1`.
Test valid load orders (Core-only, Core+Colony, Full 4-DLC + HAR), inverted orders, missing Core/HAR, duplicate IDs, Anomaly detection, EN/JA repair suggestion parity, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='96'; dir='Source\Core'; model='TooltipBreakdownProjectionModel.cs'; test='TooltipBreakdownProjectionTests.cs'
        a=@"
SPECIFICATION (Batch 96A — Transparent EN/JA Numeric Formula Breakdown & InfoCard Tooltip Projection Model):
Create pure C# 5 `Source\Core\TooltipBreakdownProjectionModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Build deterministic EN/JA breakdown projectors explaining WHY key game numbers equal what they do:
- Trade price breakdown (Base MV -> Tier factor -> Relation tariff -> Cultural discount -> Scarcity -> Final Price + Anti-arbitrage spread check)
- Daily ration demand breakdown (Base need -> Species/Gene metabolism multiplier -> Activity/Hazard factor -> Final Nutrition/day)
- Gene xenogerm metabolism & complexity sum breakdown
- Defense/Swarm wave power breakdown
Guarantees exact arithmetic reconciliation (`sum/product of breakdown lines == displayed final value`), 100% EN/JA line parity, and deterministic SHA-256 digest.
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\TooltipBreakdownProjectionTests.cs` and register `Source\Core\TooltipBreakdownProjectionModel.cs` in `Build\Run-PureTests.ps1`.
Test all 4 breakdown types, arithmetic reconciliation accuracy, extreme/zero/negative-metabolism edge cases, 100% EN/JA parity, and deterministic digest.
"@
    },
    @{
        id='97'; dir='Source\Core'; model='ReleaseDocsGeneratorModel.cs'; test='ReleaseDocsGeneratorTests.cs'
        a=@"
SPECIFICATION (Batch 97A — Fact-Checked EN/JA Steam Workshop Description, Module Guide & Release Notes Generator):
Create pure C# 5 `Source\Core\ReleaseDocsGeneratorModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Generate deterministic, strictly fact-checked EN and JA release documentation directly from live catalog models (never hardcoding stale numbers!):
- Exact live counts (300 genes, 16 xenotypes, 60 culture items, 6 species, 8 start routes, 4 supported DLCs, Anomaly strictly excluded, HAR required only for Species packs, version `0.4.17`, target RimWorld `1.7.5033`)
- Honest verification status section explicitly separating offline pure tests from pending native in-game verification
- Built-in fact-check validator rejecting any doc that mentions Anomaly as supported, claims fake native PASS, or disagrees with live catalog counts!
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\ReleaseDocsGeneratorTests.cs` and register `Source\Core\ReleaseDocsGeneratorModel.cs` in `Build\Run-PureTests.ps1`.
Test EN & JA Steam Workshop page + module installation table + release notes generation, exact live-count matching, anti-exaggeration validator, EN/JA section parity, and deterministic SHA-256 digest.
"@
    },
    @{
        id='98'; dir='Source\Core'; model='NativeLogAndSaveDiffModel.cs'; test='NativeLogAndSaveDiffTests.cs'
        a=@"
SPECIFICATION (Batch 98A — RimWorld 1.7 Player.log Error Classifier & Deterministic Save XML Diff Analyzer):
Create pure C# 5 `Source\Core\NativeLogAndSaveDiffModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Build offline QA tooling models for upcoming Steam RimWorld 1.7.5033 native launch tests:
1. `NativeLogClassifier`: parses RimWorld log lines into structured buckets (`ConfigError`, `XmlInheritanceError`, `CrossReferenceError`, `TextureMissingError`, `NullReferenceException`, `ScribeError`, `ShutdownAllocationWarning`, `BenignInfo`) with privacy-safe path redaction and pass/fail gate (`ZeroRedErrors`).
2. `SaveXmlDiffAnalyzer`: compares two save XML snapshots (`Before` vs `After` replay) via `XmlDocument` (`DtdProcessing.Prohibit`), reporting exact XPath-level added/removed/changed attributes & elements so warm/cold replay equivalence can be audited cleanly!
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\NativeLogAndSaveDiffTests.cs` and register `Source\Core\NativeLogAndSaveDiffModel.cs` in `Build\Run-PureTests.ps1`.
Test all log error categories, privacy redaction, pass/fail gating, exact XML diff detection (added/removed/changed attributes & nodes, identical replay -> 0 diffs), DTD/XXE rejection, and deterministic report digest.
"@
    },
    @{
        id='99'; dir='Source\World'; model='GrandSuiteAuditV3Model.cs'; test='GrandSuiteAuditV3Tests.cs'
        a=@"
SPECIFICATION (Batch 99A — Grand Suite Audit v3 Unifying All 99 Batches, All Exporters, Asset Fallbacks & 4-DLC Matrix):
Create pure C# 5 `Source\World\GrandSuiteAuditV3Model.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\World\FinalReleaseReadinessV2Model.cs`, `Source\Core\FourDlcSynergyMatrixModel.cs`, `Source\Core\AssetPathFallbackRegistryModel.cs`, `Source\Core\CultureArtAndTaleXmlExporter.cs`, `Source\World\CulturalQuestCatalogExporter.cs`, `Source\World\SwarmCountermeasureResearchModel.cs`, and `Source\Core\ReleaseDocsGeneratorModel.cs`.
Build `GrandSuiteAuditV3.EvaluateAll()` uniting EVERY single gate (ReleaseReadinessV2 + 4-DLC 16-combo matrix + AssetPath fallback scan + Art/Tale XML + 12 Quests XML + Swarm Countermeasure Research XML + ReleaseDocs fact-check + strict `NativeInGameVerified = false` honesty flag) into one deterministic `GrandSuiteAuditV3Report` with SHA-256 `GrandMasterDigest` + strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\GrandSuiteAuditV3Tests.cs`, register `Source\World\GrandSuiteAuditV3Model.cs` in `Build\Run-PureTests.ps1`, AND extend `Build\Export-ContentPacks.ps1` so running `Build\Export-ContentPacks.ps1 -OutputDir C:\Inheritance\work\generated-packs-175033` ALSO writes Art/Tale XMLs, QuestScriptDef XMLs, Swarm Countermeasure Research XMLs, EN/JA Release Docs, and `grand-suite-audit-v3.xml` into `work\generated-packs-175033\` (NEVER touching `Mods\`) and verifies every file + SHA-256!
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

Write-Output ("Generated {0} mega-batch v5 prompt files (80a..99b) in {1}" -f ($specs.Count * 2), $sprintDir)
