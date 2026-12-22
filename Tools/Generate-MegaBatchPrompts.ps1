$ErrorActionPreference = 'Stop'
$sprintDir = 'C:\Inheritance\work\codex-sprint-20261210'
New-Item -ItemType Directory -Path $sprintDir -Force | Out-Null

$header = @"
Language / Compiler target: C# 5 (/langversion:5) via fixed csc.exe (Build/Build-1.7.ps1, fixed 30 refs — use System.Xml ONLY, NO System.Xml.Linq!).
STRICT RULES:
1. DO NOT modify any existing 39 legacy product files, Mods/, Tests/*Smoke/, Build/Build-1.7.ps1, or any previously created unrelated model/test files.
2. Must compile cleanly with 0 warnings / 0 errors in C# 5 (/langversion:5 — no nameof, no `$"", no ?., no => expression-bodied members, no out var, no pattern matching).
3. Anomaly DLC is STRICTLY EXCLUDED everywhere. Target DLCs: Royalty / Ideology / Biotech / Odyssey.
"@

$specs = @(
    @{
        id='35'; ns='Inheritance.Core'; dir='Source\Core'; model='CultureThingAndRecipeXmlExporter.cs'; test='CultureThingAndRecipeXmlExporterTests.cs'
        a=@"
SPECIFICATION (Batch 35A — P09 Complete RimWorld 1.7 ThingDef & RecipeDef XML Exporter for all 60 Culture Items):
Create pure C# 5 `Source\Core\CultureThingAndRecipeXmlExporter.cs` (ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\Core\CultureContentCatalogueModel.cs` and `Source\Core\ResearchAndScenarioXmlExporter.cs` first.
Generate complete, valid RimWorld 1.7 `ThingDef` (Architecture buildings with `designationCategory`/`building`/`statBases`, Weapons with `weaponTags`/`verbs`, Apparel with `apparel`/`bodyPartGroups`, TradeGoods with `tradeTags`/`stackLimit`) AND crafting `RecipeDef` / `costList` / `recipeMaker` referencing exact `RequiredResearchId` for ALL 60 items across all 6 cultures, plus 100%-parity EN/JA Keyed XML and strict validator (`XmlDocument` with `DtdProcessing.Prohibit`, `XmlResolver = null`, zero Anomaly refs, zero dangling research/material refs, deterministic SHA-256 export digest).
"@
        b=@"
Implement 100+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CultureThingAndRecipeXmlExporterTests.cs` and register `Source\Core\CultureThingAndRecipeXmlExporter.cs` in `Build\Run-PureTests.ps1`.
Test all 60 items across 6 cultures x 4 kinds, valid ThingDef/RecipeDef XML structure, 100% RequiredResearchId cross-reference resolution, positive stats/costs/mass, zero Anomaly refs, 100% EN/JA Keyed parity, deterministic SHA-256 digest, and 20+ negative validation/tamper tests.
"@
    },
    @{
        id='36'; ns='Inheritance.Core'; dir='Source\Core'; model='SpeciesAppearanceManifestExporter.cs'; test='SpeciesAppearanceManifestExporterTests.cs'
        a=@"
SPECIFICATION (Batch 36A — P09 Six-Species M1..M6 Male/Female HAR Appearance Manifest & AlienRace Def XML Exporter):
Create pure C# 5 `Source\Core\SpeciesAppearanceManifestExporter.cs` (ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\Core\SixSpeciesProfileModel.cs` first.
Model and export the M1..M6 Male/Female (`Species-v10-stronger`) appearance asset manifest (body types, head types, texture path table, draw offsets, hair/skin/color channel rules, HAR `AlienRace.ThingDef_AlienRace` compatible XML draft, and 100%-parity EN/JA Keyed XML) for all 6 cultural species, strictly enforcing HAR-required boundary for species packs only, zero path traversal/duplicate texture paths, zero Anomaly refs, and deterministic SHA-256 manifest digest.
"@
        b=@"
Implement 100+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\SpeciesAppearanceManifestExporterTests.cs` and register `Source\Core\SpeciesAppearanceManifestExporter.cs` in `Build\Run-PureTests.ps1`.
Test all 6 species x Male/Female x M1..M6 asset entries, valid XML parsing (`DtdProcessing.Prohibit`), zero duplicate/unsafe paths, HAR dependency enforcement, 100% EN/JA Keyed parity, deterministic SHA-256 digest, and 20+ negative validation tests.
"@
    },
    @{
        id='37'; ns='Inheritance.Colony'; dir='Source\Colony'; model='DelegatedHealthAndTreatmentModel.cs'; test='DelegatedHealthAndTreatmentTests.cs'
        a=@"
SPECIFICATION (Batch 37A — P04 L4b/L5 Delegated Resident Health, Starvation, Medical Treatment, Death & Exclusive Corpse Ownership Model, per Docs/P04DelegatedLifePlan.md L62-63, L87-96):
Create pure C# 5 `Source\Colony\DelegatedHealthAndTreatmentModel.cs` (ZERO Verse/RimWorld/UnityEngine dependency).
Model:
- Resident health state (starvation stage, supported injury/infection severity, immunity, alive vs legitimately deceased with exclusive corpse ownership ID — NEVER silently resurrects or recreates a dead resident!).
- Explicit single-shot treatment orders (`Prepared -> Applied -> Committed / HeldUnresolved`) binding original medic pawn ID, original medicine stack ID (1 physical consumption), required medical facility flag, and treatment duration; uncertain callback exceptions isolate into `HeldUnresolved` without double-consuming medicine or double-applying healing.
- Idempotent `causeKey` replay, monotonic tick progression, strict conservation of medicine uses, and `DelegatedHealthAndTreatmentXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, `XmlResolver = null`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 110+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\DelegatedHealthAndTreatmentTests.cs` and register `Source\Colony\DelegatedHealthAndTreatmentModel.cs` in `Build\Run-PureTests.ps1`.
Test starvation progression & recovery, injury/infection treatment with medic+medicine+facility gates, callback-uncertain `HeldUnresolved` isolation (no double medicine burn / no double heal), legitimate death & exclusive corpse ownership (rejecting alive actions on corpse and never recreating pawn), idempotent cause replay, and 25+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='38'; ns='Inheritance.Colony'; dir='Source\Colony'; model='CaravanFormationAndRouteRiskModel.cs'; test='CaravanFormationAndRouteRiskTests.cs'
        a=@"
SPECIFICATION (Batch 38A — P04/P06 Caravan Formation, Escort Ratio, Ration Packing & Seasonal/Swarm Route Risk Planner):
Create pure C# 5 `Source\Colony\CaravanFormationAndRouteRiskModel.cs` (ZERO Verse/RimWorld/UnityEngine dependency).
Model:
- Pre-departure caravan manifest (human escorts, non-combatants, pack animals, cargo mass, packed ration days, medical supplies, silver, tile route segments with biome/season/Swarm threat level).
- Deterministic evaluator computing spare carry capacity, escort safety ratio, minimum food reserve margin (including winter/desert penalties), estimated travel days, risk tier (`Safe`, `Caution`, `HighRisk`, `Blocked`), and beginner-friendly EN/JA blocking/warning checklist items.
- Immutable dispatch receipt + strict `CaravanFormationXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, `XmlResolver = null`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CaravanFormationAndRouteRiskTests.cs` and register `Source\Colony\CaravanFormationAndRouteRiskModel.cs` in `Build\Run-PureTests.ps1`.
Test overload blocking, zero-human-escort blocking, insufficient ration margin under winter/desert/long-distance routes, Swarm high-threat escort escalation, EN/JA checklist parity, idempotent dispatch receipts, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='39'; ns='Inheritance.World'; dir='Source\World'; model='CitySiegeEvacuationAndRebuildModel.cs'; test='CitySiegeEvacuationAndRebuildTests.cs'
        a=@"
SPECIFICATION (Batch 39A — P05/P08 Four-Tier City Siege, Civilian Evacuation Convoy, Infrastructure Damage & Post-Reclaim Rebuild Model):
Create pure C# 5 `Source\World\CitySiegeEvacuationAndRebuildModel.cs` (ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\World\WorldDiplomacyAndGrowthModel.cs` first.
Model:
- Siege state for 4-tier cities (defense rating, garrison strength, wall/supply integrity, besieger pressure from hostile nation or Reduction Swarm).
- Explicit civilian evacuation convoy ledger (never deletes or duplicates population; tracks evacuees from besieged city to refuge city).
- Capture/fall damage recording (infrastructure tier damage without mutating historical founding records) and staged post-reclaim reconstruction orders (material/silver/days required to restore tier 1..4).
- Strict `CitySiegeRebuildXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, `XmlResolver = null`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CitySiegeEvacuationAndRebuildTests.cs` and register `Source\World\CitySiegeEvacuationAndRebuildModel.cs` in `Build\Run-PureTests.ps1`.
Test siege progression, defense victory vs city fall, civilian evacuation population conservation, reclaim & staged rebuild steps, idempotent `causeKey` replay, invalid transition rejections, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='40'; ns='Inheritance.World'; dir='Source\World'; model='SixNationTreatyAndCouncilModel.cs'; test='SixNationTreatyAndCouncilTests.cs'
        a=@"
SPECIFICATION (Batch 40A — P06/P08 Six-Nation Treaty Lifecycle & Anti-Swarm Coalition Council Voting Model):
Create pure C# 5 `Source\World\SixNationTreatyAndCouncilModel.cs` (ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\World\WorldDiplomacyAndGrowthModel.cs` first.
Model:
- Bilateral treaties (`NonAggression`, `TradePact`, `TechExchangeAccord`, `MutualDefense`, `Ceasefire`) with relation thresholds, duration days, expiration, explicit breach penalties (trust & relation hit, cooldown before re-signing), and mutual-exclusivity rules (cannot hold active `MutualDefense` while at war).
- Six-Nation Anti-Swarm Coalition Council proposals & deterministic voting (each nation votes Yes/Abstain/No based on relation, Swarm threat, and occupied cities; majority quorum passes coalition aid/relief/joint-defense resolutions).
- Strict `SixNationTreatyCouncilXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, `XmlResolver = null`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\SixNationTreatyAndCouncilTests.cs` and register `Source\World\SixNationTreatyAndCouncilModel.cs` in `Build\Run-PureTests.ps1`.
Test all 5 treaty types, signing thresholds, expiration, breach penalties & cooldowns, conflicting war/alliance rejection, 6-nation council voting & quorum outcomes across threat levels, idempotency, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='41'; ns='Inheritance.Core'; dir='Source\Core'; model='CultureIdeologyXmlExporter.cs'; test='CultureIdeologyXmlExporterTests.cs'
        a=@"
SPECIFICATION (Batch 41A — P10 Ideology Six-Culture MemeDef & PreceptDef XML Exporter + Safe Non-Ideology Fallback):
Create pure C# 5 `Source\Core\CultureIdeologyXmlExporter.cs` (ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\Core\DlcProgressionModel.cs` and `Source\Core\CultureExchangeAndStartsModel.cs` first.
Generate RimWorld 1.7 Ideology-compatible `MemeDef` (6 cultural memes + 2 shared coalition/preservation memes) and `PreceptDef` (cultural precepts/rituals) XML, 100%-parity EN/JA Keyed XML, plus a pure runtime eligibility/fallback evaluator that cleanly degrades when Ideology DLC is disabled without losing player save history, strictly excluding Anomaly, with deterministic SHA-256 digest and strict `XmlDocument` validation (`DtdProcessing.Prohibit`).
"@
        b=@"
Implement 100+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CultureIdeologyXmlExporterTests.cs` and register `Source\Core\CultureIdeologyXmlExporter.cs` in `Build\Run-PureTests.ps1`.
Test all 6 cultural memes + shared memes + precepts XML generation, Ideology-enabled vs Ideology-disabled safe fallback & history preservation, zero Anomaly refs, 100% EN/JA Keyed parity, deterministic SHA-256 digest, and 20+ negative validation tests.
"@
    },
    @{
        id='42'; ns='Inheritance.Core'; dir='Source\Core'; model='CultureTitleAndPermitModel.cs'; test='CultureTitleAndPermitTests.cs'
        a=@"
SPECIFICATION (Batch 42A — P07 Royalty Cultural Titles, Permits & Non-Royalty Graceful Degradation Model):
Create pure C# 5 `Source\Core\CultureTitleAndPermitModel.cs` (ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\Core\DlcProgressionModel.cs` first.
Model six-culture noble/civic title ladders (3 tiers per culture = 18 titles), favor progression, permit requests (envoy escort, emergency ration drop, trade tariff waiver, garrison reinforcement) with cooldowns and favor costs, Royalty-active vs Royalty-inactive graceful history preservation (never erases earned titles when Royalty is temporarily inactive, blocks Royalty-only permit execution cleanly), RimWorld 1.7 `RoyalTitleDef` XML draft export + EN/JA Keyed XML + strict state XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CultureTitleAndPermitTests.cs` and register `Source\Core\CultureTitleAndPermitModel.cs` in `Build\Run-PureTests.ps1`.
Test all 18 titles across 6 cultures, favor thresholds, permit cooldowns/costs, Royalty on/off history preservation, zero Anomaly refs, XML draft + EN/JA Keyed parity, state XML round-trip & 20+ tamper rejections.
"@
    },
    @{
        id='43'; ns='Inheritance.World'; dir='Source\World'; model='OdysseyExpeditionAndRelicModel.cs'; test='OdysseyExpeditionAndRelicTests.cs'
        a=@"
SPECIFICATION (Batch 43A — P07 Odyssey Long-Range Expedition, 6 Cultural Relics & Relay Beacon Model):
Create pure C# 5 `Source\World\OdysseyExpeditionAndRelicModel.cs` (ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\Core\DlcProgressionModel.cs` and `Source\World\WorldDiplomacyAndGrowthModel.cs` first.
Model Odyssey-enabled expedition contracts (`Prepared -> InTransit -> Resolved / Aborted`), 6 unique cultural relics (1 per culture, strictly unique ownership — NEVER duplicated!), relay beacon network links providing deterministic logistics/intel bonuses to delegated sites, safe Odyssey-disabled degradation preserving discovered relic history without granting active Odyssey-only actions, strictly excluding Anomaly, plus `OdysseyExpeditionXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\OdysseyExpeditionAndRelicTests.cs` and register `Source\World\OdysseyExpeditionAndRelicModel.cs` in `Build\Run-PureTests.ps1`.
Test expedition lifecycle, idempotent `causeKey` replay, 6 unique relics anti-duplication invariant, relay beacon bonuses, Odyssey on/off graceful degradation, zero Anomaly refs, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='44'; ns='Inheritance.Core'; dir='Source\Core'; model='GeneInheritanceAndGenepackModel.cs'; test='GeneInheritanceAndGenepackTests.cs'
        a=@"
SPECIFICATION (Batch 44A — P11 Biotech 300-Gene Inheritance, Exclusion Resolution & Genepack Extraction/Assembly Model):
Create pure C# 5 `Source\Core\GeneInheritanceAndGenepackModel.cs` (ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\Core\GeneLibraryModel.cs` and `Source\Core\GeneLibraryExpansion300.cs` first.
Model:
- Deterministic parent-A x parent-B offspring endogene inheritance across the full 300-gene & 16-xenotype catalog (seeded RNG, strict `ExclusionTag` conflict resolution, prerequisite satisfaction, metabolism bounds `[-5, +5]` audit).
- Genepack extraction from donor pawn (cooldown days, random/seeded subset extraction respecting `CanGenerateInGeneSet`, non-lethal safety check) and xenogerm assembly validation (metabolism total, complexity total, zero duplicate/conflicting exclusion tags, archite/tier rules).
- Strict `GeneInheritanceXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 110+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\GeneInheritanceAndGenepackTests.cs` and register `Source\Core\GeneInheritanceAndGenepackModel.cs` in `Build\Run-PureTests.ps1`.
Test deterministic offspring inheritance across all 16 xenotypes, exclusion tag conflict resolution, prerequisite checks, metabolism range bounds, genepack extraction cooldowns & `CanGenerateInGeneSet` filter, xenogerm assembly rejections, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='45'; ns='Inheritance.Core'; dir='Source\Core'; model='ModSettingsContractModel.cs'; test='ModSettingsContractTests.cs'
        a=@"
SPECIFICATION (Batch 45A — RimWorld 1.7 ModSettings Pure Contract + Thin `Verse.ModSettings` Adapter):
Create TWO new files (DO NOT add the `Verse.ModSettings` adapter to `Run-PureTests.ps1`!):
1. `Source\Core\ModSettingsContractModel.cs` (100% pure C# 5, ZERO Verse/RimWorld/UnityEngine dependency):
   - Immutable/validated settings snapshot covering: enable new delegated life starts (CRITICAL P04 INVARIANT per Docs/P04DelegatedLifePlan.md L85: disabling new life starts NEVER silently halts existing active delegated lives, pending recovery, rescue, or return!), alert aggregation cooldown ticks, spent-witness retirement batch cap `[1..128]`, UI language override (`Auto`/`Japanese`/`English`), event pacing mode, pause-on-starvation-danger toggle, and strict `ModSettingsXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`) + EN/JA localized labels/tooltips.
2. `Source\Core\RimWorld17ModSettingsWindow.cs` (thin RimWorld 1.7.5033 `Verse.ModSettings` + `Listing_Standard` renderer delegating all validation & defaults to `ModSettingsContractModel`, compiling with 0 warnings in `Build/Build-1.7.ps1`).
"@
        b=@"
Implement 100+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\ModSettingsContractTests.cs` and register `Source\Core\ModSettingsContractModel.cs` (NOT `RimWorld17ModSettingsWindow.cs`) in `Build\Run-PureTests.ps1`.
Test defaults, clamping/validation boundaries, the critical P04 invariant (disabling new starts still permits existing active life, recovery, rescue, and return!), EN/JA label/tooltip parity, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='46'; ns='Inheritance.Core'; dir='Source\Core'; model='MainTabAndAlertRoutingModel.cs'; test='MainTabAndAlertRoutingTests.cs'
        a=@"
SPECIFICATION (Batch 46A — RimWorld 1.7 MainTab/Alert Routing Pure Contract + Thin World/Colony HUD Bridges):
Create THREE new files (ONLY add `MainTabAndAlertRoutingModel.cs` to pure tests; DO NOT add the two RimWorld-dependent bridge files to `Run-PureTests.ps1`!):
1. `Source\Core\MainTabAndAlertRoutingModel.cs` (100% pure C# 5, ZERO Verse/RimWorld/UnityEngine dependency):
   - Deterministic routing contract unifying World Dashboard, Delegated Colony Dashboard, Alert Priority Ranking (`Critical`, `High`, `Medium`, `Low`), alert deduplication/aggregation (zero 250-tick spam), click-action target resolution (`OpenResupply`, `OpenPendingRecovery`, `OpenRescueHandover`, `OpenWorldDiplomacy`, `OpenSwarmAlert`), and EN/JA localized alert titles & tooltips.
2. `Source\World\RimWorld17MainTabBridge.cs` (thin `RimWorld.MainTabWindow` subclass opening/rendering `RimWorld17WorldDashboardWindow` / `RimWorld17DelegatedDashboardWindow` cleanly against real 1.7.5033 `Assembly-CSharp.dll`).
3. `Source\Colony\RimWorld17ColonyAlertsBridge.cs` (thin `RimWorld.Alert` subclass delegating priority, label, and explanation strictly to `MainTabAndAlertRoutingModel` with null-safe guards).
"@
        b=@"
Implement 100+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\MainTabAndAlertRoutingTests.cs` and register `Source\Core\MainTabAndAlertRoutingModel.cs` in `Build\Run-PureTests.ps1`.
Test alert priority sorting, deduplication/anti-spam aggregation, all 5 click-action targets, EN/JA parity, empty/faulted state handling, and deterministic routing digest.
"@
    },
    @{
        id='47'; ns='Inheritance.World'; dir='Source\World'; model='NativeSmokeScenarioSpecModel.cs'; test='NativeSmokeScenarioSpecTests.cs'
        a=@"
SPECIFICATION (Batch 47A — RimWorld 1.7.5033 Native Smoke Launch Verification Plan & Evidence Manifest Model):
Create pure C# 5 `Source\World\NativeSmokeScenarioSpecModel.cs` (ZERO Verse/RimWorld/UnityEngine dependency).
Model structured native-launch test plans and evidence verification rules for Steam RimWorld 1.7.5033 rev1153:
- Standard test matrix: Base-only, Royalty-only, Ideology-only, Biotech-only, Odyssey-only, All-4-DLCs (Anomaly strictly excluded!), Anomaly-rejection negative fixture, EN+JA UI render verification, Core7->Core8->Core9->Core10 save migration fixture, and P04 L1/L8/Core8 warm+cold round-trip fixtures.
- Strictly separates `PureOfflinePassed` from `NativeInGamePassed` (NEVER allows pure offline test counts to forge `NativeInGamePassed = true` or inflate completion percentage!).
- SHA-256 evidence bundle verification + strict `NativeSmokeSpecXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\NativeSmokeScenarioSpecTests.cs` and register `Source\World\NativeSmokeScenarioSpecModel.cs` in `Build\Run-PureTests.ps1`.
Test full native test matrix generation, strict separation of pure offline vs native in-game PASS, Anomaly active-mod rejection, SHA-256 evidence verification, missing-evidence rejection, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='48'; ns='Inheritance.World'; dir='Source\World'; model='FullModPackLintModel.cs'; test='FullModPackLintTests.cs'
        a=@"
SPECIFICATION (Batch 48A — Full Cross-Pack XML Linter Unifying ALL Content Exporters):
Create pure C# 5 `Source\World\FullModPackLintModel.cs` (ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\World\PreLaunchModPackAuditModel.cs`, `Source\Core\CultureThingAndRecipeXmlExporter.cs`, `Source\Core\SpeciesAppearanceManifestExporter.cs`, `Source\Core\CultureIdeologyXmlExporter.cs`, and `Source\Core\CultureTitleAndPermitModel.cs`.
Build `FullModPackLinter` that aggregates EVERY XML exporter in the repository (Genes 300, Xenotypes 16, Culture ThingDefs/RecipeDefs 60, Species HAR Profiles 6, Research & 8 Scenarios, Factions/Swarm/Incidents, Ideology Memes/Precepts, Royalty Titles) and enforces global zero DefName collision, zero dangling cross-XML reference, 100% EN/JA translation parity across EVERY exported file, zero Anomaly references, strict `XmlDocument` (`DtdProcessing.Prohibit`), and a single deterministic `FullModPackLintDigest` (SHA-256) + strict XML report codec.
"@
        b=@"
Implement 100+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\FullModPackLintTests.cs`, register `Source\World\FullModPackLintModel.cs` in `Build\Run-PureTests.ps1`, AND extend `Build\Export-ContentPacks.ps1` so running `Build\Export-ContentPacks.ps1 -OutputDir C:\Inheritance\work\generated-packs-175033` emits ALL new XML packs (ThingDefs/RecipeDefs, Species M1..M6 manifests, Research/Scenarios, Factions/Swarm/Incidents, Ideology, Royalty, and `full-lint-report.xml`) into `work\generated-packs-175033\` (NEVER touching `Mods\`) and verifies every written XML file + SHA-256!
"@
    },
    @{
        id='49'; ns='Inheritance.World'; dir='Source\World'; model='FullYearCampaignStressModel.cs'; test='FullYearCampaignStressTests.cs'
        a=@"
SPECIFICATION (Batch 49A — P13 Full-Year 365-Day Multi-Domain Campaign Stress & Determinism Harness):
Create pure C# 5 `Source\World\FullYearCampaignStressModel.cs` (ZERO Verse/RimWorld/UnityEngine dependency).
Orchestrate a deterministic 60-day / 180-day / 365-day multi-domain stress simulation combining:
- `InheritanceCampaignFacade` (6 nations, 4-tier cities, AI, district visits, envoys, Swarm threat)
- `CulturalEventDirectorEngine` (festivals, fairs, disruptions, pity relief)
- `CultureTradeEconomyModel` (periodic trading, blueprint unlocks, anti-arbitrage verification)
- `SixNationTreatyAndCouncilModel` (treaties, council resolutions)
- `CitySiegeEvacuationAndRebuildModel` (siege/evacuation/rebuild cycle)
- `SpentWitnessRetirementEngine` (periodic small-batch witness retirement & conservation check)
Verifying across checkpoints (Day 60, Day 180, Day 365): exact XML save/reload continuation determinism, zero conservation violations, zero anti-arbitrage violations, bounded XML byte growth, and deterministic `StressRunReport` with SHA-256 digest + strict XML codec.
"@
        b=@"
Implement 95+ pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\FullYearCampaignStressTests.cs` and register `Source\World\FullYearCampaignStressModel.cs` in `Build\Run-PureTests.ps1`.
Test 60-day, 180-day, and 365-day stress runs, mid-year save/reload continuation producing identical final SHA-256 digest, conservation + anti-arbitrage + cooldown invariants across the full year, scaling ratio bounds, and strict XML report round-trip & tamper rejections.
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

Write-Output ("Generated {0} mega-batch prompt files (35a..49b) in {1}" -f ($specs.Count * 2), $sprintDir)
