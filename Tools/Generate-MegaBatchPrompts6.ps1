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
5. Canonical Japanese culture/system terminology MUST stay consistent: starmound=星墓, irontree=鉄樹, forge=炉, whitecrown=白冠, tidering=潮環, skymark=空標, ReductionSwarm=還元群, InheritanceSphere=継承圏.
6. Any RimWorld XML Def emitted MUST use valid [A-Za-z0-9_]+ defNames (no hyphens), valid vanilla 1.7 ParentNames or local abstract bases, and proper MayRequire attributes for DLC-only defs.
"@

$specs = @(
    @{
        id='100'; dir='Source\Core'; model='ArtTextureManifestBridgeModel.cs'; test='ArtTextureManifestBridgeTests.cs'
        a=@"
SPECIFICATION (Batch 100A — 132-Asset Art Direction Manifest & Vanilla Fallback Bridge):
Create pure C# 5 `Source\Core\ArtTextureManifestBridgeModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Model the exact 132-asset visual catalog defined in `Docs\ArtDirection\Inheritance_Prompts_132.csv` (6 cultures x [12 species Body/Head layers = 72] + 6 cultures x [4 Arch + 2 Wep + 2 App + 2 Good = 10 items = 60] = 132).
Include:
- Canonical `ArtAssetEntry` records (AssetId `M1-MBS..M6-G02`, CultureKey, Category, DefName, TargetTexPath, SafeVanillaFallbackTexPath, ExpectedResolutionPx, IsRecolorableGrayscale, Status).
- Deterministic CSV/manifest parser (no external libs, handles quoted fields) and readiness evaluator (`ArtTextureReadinessReport`: counts per culture/category, missing list, zero-pink-box fallback resolution guaranteeing every DefName resolves to either a verified custom PNG or an existing vanilla RimWorld 1.7 texPath).
- Strict XML codec (`ArtTextureManifestXmlCodec`, `System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\ArtTextureManifestBridgeTests.cs` and register `Source\Core\ArtTextureManifestBridgeModel.cs` in `Build\Run-PureTests.ps1`.
Test all 132 canonical entries (72 species + 60 items), per-culture counts (22 each), CSV parsing edge cases, fallback resolution never returning empty/invalid paths, readiness percentage calculation, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='101'; dir='Source\World'; model='RimWorld17WorldMapLayerAdapter.cs'; test='RimWorld17WorldMapLayerAdapterTests.cs'
        a=@"
SPECIFICATION (Batch 101A — World Map Overlay & Territory Ring Projection Model):
Create pure C# 5 `Source\World\RimWorld17WorldMapLayerAdapter.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Provide a pure, zero-allocation-friendly projection model for the RimWorld 1.7 world map overlay layer:
- Computes territory influence rings around cultural cities (tier 1..4 radii, color RGBA hex per canonical 6-culture palette), caravan/supply route polylines with active convoy markers, Reduction Swarm threat front arcs, and clickable tile hit-testing with zoom-level LOD filtering (Macro / Regional / Tactical).
- Include dirty-flag invalidation (`WorldLayerRevision`) so rendering only rebuilds geometry when campaign state hash changes, plus strict XML snapshot codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\RimWorld17WorldMapLayerAdapterTests.cs` and register `Source\World\RimWorld17WorldMapLayerAdapter.cs` in `Build\Run-PureTests.ps1`.
Test 6-culture palettes, tier radii scaling, LOD filtering, convoy polyline interpolation, swarm front arcs, dirty-flag caching, tile hit-test priority, and XML round-trip/tamper checks.
"@
    },
    @{
        id='102'; dir='Source\Colony'; model='RimWorld17ColonyWorkTabAdapter.cs'; test='RimWorld17ColonyWorkTabAdapterTests.cs'
        a=@"
SPECIFICATION (Batch 102A — Delegated Colony Work Tab & Shift Projection Adapter):
Create pure C# 5 `Source\Colony\RimWorld17ColonyWorkTabAdapter.cs` (namespace `Inheritance.Colony`, ZERO Verse/RimWorld/UnityEngine dependency).
Build a sortable UI table projection model for delegated colony resident schedules & work priorities:
- Maps resident skill levels, passion flags, health/fatigue caps, and role assignments into 1..4 manual priority cells across WorkTypes (Doctoring, Growing, Cooking, Crafting, Construction, Mining, Hauling, Research, Guarding).
- Supports deterministic auto-balancing (ensures every critical duty has coverage without overbooking fatigued/injured pawns), column sorting (Name, Efficiency, Fatigue, Priority), EN/JA column headers & hover tooltips, and strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\RimWorld17ColonyWorkTabAdapterTests.cs` and register `Source\Colony\RimWorld17ColonyWorkTabAdapter.cs` in `Build\Run-PureTests.ps1`.
Test priority bounds (0..4), auto-balance coverage guarantees, injured/fatigued exclusions, sorting stability, EN/JA headers, idempotent edits, and XML round-trip/tamper rejections.
"@
    },
    @{
        id='103'; dir='Source\Core'; model='RimWorld17ModSettingsPersistenceModel.cs'; test='RimWorld17ModSettingsPersistenceTests.cs'
        a=@"
SPECIFICATION (Batch 103A — Mod Settings Persistence, Clamping & Migration Model):
Create pure C# 5 `Source\Core\RimWorld17ModSettingsPersistenceModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Design the complete persistent settings model backing `RimWorld17ModSettingsWindow`:
- Options: SwarmIntensityMultiplier (0.25..3.0), DelegatedTickStride (60..2500), TradeRestockDays (2..15), EnableWorldOverlay (bool), EnableAlerts (bool), EnableDiagnosticLogging (bool), PreferredLanguageMode (Auto/EN/JA), UiCompactMode (bool), AutoPauseOnCrisisLetter (bool), MaxActiveConvoyRoutes (1..24), SchemaVersion.
- Include Preset profiles (StorytellerCalm, StandardInheritance, HardcoreSwarm), strict clamp-on-load sanitizer, Schema v1->v2 migration preserving user choices, diff summary between current & defaults, and strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\RimWorld17ModSettingsPersistenceTests.cs` and register `Source\Core\RimWorld17ModSettingsPersistenceModel.cs` in `Build\Run-PureTests.ps1`.
Test all presets, out-of-range clamp behavior (NaN/Infinity/negative/extreme values), v1->v2 migration, reset-to-defaults, diff detection, and 20+ XML round-trip & malformed/DTD rejections.
"@
    },
    @{
        id='104'; dir='Source\World'; model='RimWorld17CaravanFormationBridge.cs'; test='RimWorld17CaravanFormationBridgeTests.cs'
        a=@"
SPECIFICATION (Batch 104A — Caravan Formation, Mass Capacity & Trade Settlement Bridge):
Create pure C# 5 `Source\World\RimWorld17CaravanFormationBridge.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Bridge RimWorld caravan cargo/pawn snapshots with cultural trade & supply logistics:
- Computes total carry capacity (pawns + pack animals minus injury/weather penalties), item mass totals, travel days vs food nutrition days (with spoilage buffer), overload rejection, silver balance validation, and idempotent settlement receipts (`causeKey`) preventing double-credit/double-debit on save/reload.
- Strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\RimWorld17CaravanFormationBridgeTests.cs` and register `Source\World\RimWorld17CaravanFormationBridge.cs` in `Build\Run-PureTests.ps1`.
Test mass limits, overload refusal, food days & starvation warnings, pack animal bonuses, idempotent settlement replays returning original silver delta, and XML round-trip/tamper checks.
"@
    },
    @{
        id='105'; dir='Source\Colony'; model='RimWorld17MedicalAlertProjection.cs'; test='RimWorld17MedicalAlertProjectionTests.cs'
        a=@"
SPECIFICATION (Batch 105A — Colony Medical Triage & Treatment Backlog Alert Projection):
Create pure C# 5 `Source\Colony\RimWorld17MedicalAlertProjection.cs` (namespace `Inheritance.Colony`, ZERO Verse/RimWorld/UnityEngine dependency).
Project delegated colony medical states into prioritized RimWorld 1.7 alerts & jump-target lists:
- Categories: AcuteBleeding, UntreatedDisease, UnresolvedTreatmentHold, MedicineShortage, DoctorOverload.
- Deterministic severity sorting (Critical > High > Normal), deduplication per resident ID, cooldown suppression of flapping alerts, clickable target resolution (residentId + siteId), EN/JA alert label & multiline explanation formatting, and strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\RimWorld17MedicalAlertProjectionTests.cs` and register `Source\Colony\RimWorld17MedicalAlertProjection.cs` in `Build\Run-PureTests.ps1`.
Test all 5 alert categories, severity ranking, duplicate suppression, flap cooldown, unresolved hold surfacing, EN/JA explanations, and XML round-trip/tamper rejections.
"@
    },
    @{
        id='106'; dir='Source\World'; model='RimWorld17QuestRewardInjectorModel.cs'; test='RimWorld17QuestRewardInjectorTests.cs'
        a=@"
SPECIFICATION (Batch 106A — DLC-Gated Cultural Quest Reward Generator & Fairness Model):
Create pure C# 5 `Source\World\RimWorld17QuestRewardInjectorModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Build a deterministic quest reward bundle generator across all 6 cultures & 4 target DLCs (Royalty, Ideology, Biotech, Odyssey — strictly excluding Anomaly):
- Generates 3 balanced player-choice reward bundles per quest tier (Early/Mid/High/Endgame): e.g. Goodwill/RoyalFavor (only if Royalty active), CulturalBlueprint + TradeGoods, XenotypeRecruit/Genepack (only if Biotech active), OrbitalBeacon/RelicFragment (only if Odyssey/Ideology active).
- Enforces strict market-value budget bounds (no runaway silver/wealth spikes), deterministic seed reproducibility, and strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\RimWorld17QuestRewardInjectorTests.cs` and register `Source\World\RimWorld17QuestRewardInjectorModel.cs` in `Build\Run-PureTests.ps1`.
Test all 16 DLC toggle combinations, strict Anomaly prohibition, 3-choice distinctness, value budget caps across all tiers, seed determinism, and XML round-trip/tamper checks.
"@
    },
    @{
        id='107'; dir='Source\Core'; model='RimWorld17DefCrossReferenceValidator.cs'; test='RimWorld17DefCrossReferenceValidatorTests.cs'
        a=@"
SPECIFICATION (Batch 107A — Strict RimWorld 1.7 XML Def Cross-Reference & Schema Validator):
Create pure C# 5 `Source\Core\RimWorld17DefCrossReferenceValidator.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Implement a real `System.Xml.XmlDocument`-based offline RimWorld 1.7 XML loader validator (`DtdProcessing.Prohibit`):
- Accepts a dictionary of XML documents (`path -> xmlContent`).
- Validates EVERY `<Defs>` document:
  1. Root element MUST be `<Defs>` for any path under `Defs/`.
  2. Every concrete Def MUST have valid `<defName>` matching `^[A-Za-z0-9_]+$` (no hyphens, no spaces) and NO duplicate `<defName>` per Def type.
  3. Any `Abstract="True"` Def MUST NOT have a `<defName>`.
  4. Every `ParentName` MUST resolve either to a local `Name="..."` abstract Def in the set OR a curated whitelist of verified vanilla RimWorld 1.7 abstract parent names (e.g. `BuildingBase`, `BasePawn`, `ResourceBase`, `ApparelMakeableBase`, `BaseMeleeWeapon_Sharp_Quality`, `BaseHumanMakeableGun`, etc. — explicitly rejecting invalid names like `BaseHuman`, `FestivalBase`, `Settlement`, `FactionBase`).
  5. Cross-checks `<displayCategory>` -> defined `GeneCategoryDef` or vanilla whitelist, `<prerequisites>/<li>` -> defined `ResearchProjectDef` or vanilla whitelist, `<iconPath>` / `<graphicData>/<texPath>` non-empty where required, `<lifeStages>` present on `PawnKindDef`, and ZERO Anomaly package/def references.
- Returns deterministic `XmlCrossRefAuditReport` with structured errors & SHA-256 digest.
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\RimWorld17DefCrossReferenceValidatorTests.cs` and register `Source\Core\RimWorld17DefCrossReferenceValidator.cs` in `Build\Run-PureTests.ps1`.
Test valid full multi-file packs passing with 0 errors AND explicitly test detection of every single BUG-004..BUG-011 regression pattern (hyphen defName, Abstract+defName, missing GeneCategoryDef, missing iconPath, missing lifeStages, bad ParentName BaseHuman/FestivalBase/Settlement/FactionBase, non-Defs root under Defs/, Anomaly leakage, duplicate defNames, DTD injection).
"@
    },
    @{
        id='108'; dir='Source\Colony'; model='RimWorld17LetterAndMessageFeedModel.cs'; test='RimWorld17LetterAndMessageFeedTests.cs'
        a=@"
SPECIFICATION (Batch 108A — Throttled RimWorld Letter & Message Feed Model):
Create pure C# 5 `Source\Colony\RimWorld17LetterAndMessageFeedModel.cs` (namespace `Inheritance.Colony`, ZERO Verse/RimWorld/UnityEngine dependency).
Manage player-facing RimWorld Letters (right-side stack) and Messages (top-left transient text):
- Severity levels: PositiveEvent, NeutralEvent, ThreatSmall, ThreatBig, Death.
- Anti-spam deduplication by `(category, subjectId)` with configurable tick cooldowns, max queue cap with priority eviction (never dropping ThreatBig/Death), click-to-jump lookTarget payloads, EN/JA formatted titles & bodies, read/dismiss tracking, and strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\RimWorld17LetterAndMessageFeedTests.cs` and register `Source\Colony\RimWorld17LetterAndMessageFeedModel.cs` in `Build\Run-PureTests.ps1`.
Test deduplication, cooldown expiry, priority eviction under flood (1000 events), ThreatBig preservation, dismiss/read state, EN/JA formatting, and XML round-trip/tamper rejections.
"@
    },
    @{
        id='109'; dir='Source\World'; model='RimWorld17WorldInspectorTabModel.cs'; test='RimWorld17WorldInspectorTabTests.cs'
        a=@"
SPECIFICATION (Batch 109A — World Object Inspector Pane View Model):
Create pure C# 5 `Source\World\RimWorld17WorldInspectorTabModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Build the inspector tab view model for clicking any cultural city, refuge site, or Reduction Swarm stronghold on the RimWorld 1.7 world map:
- Displays city tier (1..4), culture canonical name (EN/JA), population, garrison strength, siege/evacuation status, goodwill & diplomatic stance, trade restock countdown days, active decrees/permits, and available contextual action buttons (Dispatch Caravan, Request Aid, Evacuate, Negotiate Truce, Launch Counterattack) with explicit disabled-reason tooltips when preconditions fail.
- Strict XML snapshot codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\RimWorld17WorldInspectorTabTests.cs` and register `Source\World\RimWorld17WorldInspectorTabModel.cs` in `Build\Run-PureTests.ps1`.
Test all 6 cultures, tiers 1..4, besieged/fallen/rebuilding states, button enablement rules & EN/JA disabled reasons, swarm stronghold view, and XML round-trip/tamper checks.
"@
    },
    @{
        id='110'; dir='Source\Core'; model='CultureThoughtAndMoodXmlExporter.cs'; test='CultureThoughtAndMoodXmlExporterTests.cs'
        a=@"
SPECIFICATION (Batch 110A — Cultural ThoughtDef & Mood Memory XML Exporter):
Create pure C# 5 `Source\Core\CultureThoughtAndMoodXmlExporter.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Export valid RimWorld 1.7 `<Defs>` XML containing 24 `ThoughtDef` entries (4 per culture x 6 cultures: Festival Joy, Ancestral Architecture Pride, Cultural Hospitality, Crisis/Evacuation Resolve) plus 6 sphere-wide situational/memory thoughts (Swarm Dread, Sphere Solidarity, Delegated Supply Relief, etc.) = 30 `ThoughtDef`s total.
- Every `<defName>` strictly `INH_Thought_[A-Za-z0-9_]+`, bounded `durationDays` (0.5..15), bounded `baseMoodEffect` (-12..+12), valid `stackLimit` (1..3), clean `<stages><li><label>...<description>...<baseMoodEffect>...</li></stages>`, plus full EN & JA `DefInjected/ThoughtDef/` XML export!
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CultureThoughtAndMoodXmlExporterTests.cs` and register `Source\Core\CultureThoughtAndMoodXmlExporter.cs` in `Build\Run-PureTests.ps1`.
Test all 30 ThoughtDefs parse via `System.Xml.XmlDocument`, valid defName regex, mood effect & duration bounds, zero duplicate defNames, 100% EN/JA parity, canonical JA terminology (`星墓`/`炉`/`還元群`/`継承圏`), and deterministic digest.
"@
    },
    @{
        id='111'; dir='Source\Core'; model='CultureHediffAndBionicXmlExporter.cs'; test='CultureHediffAndBionicXmlExporterTests.cs'
        a=@"
SPECIFICATION (Batch 111A — Cultural Adaptation & Augmentation HediffDef XML Exporter):
Create pure C# 5 `Source\Core\CultureHediffAndBionicXmlExporter.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Export valid RimWorld 1.7 `<Defs>` XML containing 18 `HediffDef` entries (3 per culture x 6 cultures: signature physiological/crafted adaptations such as mineral plating conditioning, symbiotic sap immunity, thermal forge callus, winter pelt insulation, gill-membrane endurance, altitude optics focus).
- Valid `INH_Hediff_[A-Za-z0-9_]+` defNames, valid vanilla `hediffClass` (`HediffWithComps` / `Hediff`), balanced bounded `statOffsets`/`capMods` (no overpowered god-mode modifiers), `isBad=false` where beneficial, clean `<stages>`, and full EN & JA `DefInjected/HediffDef/` XML export!
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CultureHediffAndBionicXmlExporterTests.cs` and register `Source\Core\CultureHediffAndBionicXmlExporter.cs` in `Build\Run-PureTests.ps1`.
Test all 18 HediffDefs XML structure, balanced stat bounds, valid defNames, zero Anomaly references, 100% EN/JA parity, canonical JA terminology, and deterministic digest.
"@
    },
    @{
        id='112'; dir='Source\Core'; model='CultureBackstoryXmlExporter.cs'; test='CultureBackstoryXmlExporterTests.cs'
        a=@"
SPECIFICATION (Batch 112A — 48 Cultural BackstoryDef XML Exporter):
Create pure C# 5 `Source\Core\CultureBackstoryXmlExporter.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Export valid RimWorld 1.7 `<Defs>` XML containing 48 `BackstoryDef` entries (6 cultures x [4 Childhood + 4 Adulthood] = 48).
- Each entry has valid `INH_Backstory_[A-Za-z0-9_]+`, `slot` (`Childhood` or `Adulthood`), `title`, `titleShort`, `description` using `{PAWN_nameDef}` RimWorld grammar tokens cleanly, `spawnCategories` (`INH_BackstoryCat_<culture>`), balanced `skillGains` (-3..+5, net sum bounded), valid vanilla `workDisables` flags, plus full EN & JA `DefInjected/BackstoryDef/` XML export!
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CultureBackstoryXmlExporterTests.cs` and register `Source\Core\CultureBackstoryXmlExporter.cs` in `Build\Run-PureTests.ps1`.
Test all 48 BackstoryDefs (24 Childhood + 24 Adulthood), balanced skill gains, valid RimWorld grammar tokens, zero duplicate defNames, 100% EN/JA parity, canonical JA culture terms, and deterministic digest.
"@
    },
    @{
        id='113'; dir='Source\Core'; model='CultureHairAndBeardStyleXmlExporter.cs'; test='CultureHairAndBeardStyleXmlExporterTests.cs'
        a=@"
SPECIFICATION (Batch 113A — Ideology-Gated Cultural Style Category & Hair/Tattoo Defs Exporter):
Create pure C# 5 `Source\Core\CultureHairAndBeardStyleXmlExporter.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Export valid RimWorld 1.7 `<Defs>` XML for cultural visual style categories:
- 6 `StyleCategoryDef` entries (`MayRequire="Ludeon.RimWorld.Ideology"`) mapping each culture to curated vanilla-safe Hair/Beard/Tattoo tags and ThingStyle overrides so Ideology styling stations and cultural pawns automatically look cohesive without missing-texture errors.
- Includes EN & JA `DefInjected/StyleCategoryDef/` XML export and strict non-Ideology omission check (returns empty/gated cleanly when Ideology is disabled).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CultureHairAndBeardStyleXmlExporterTests.cs` and register `Source\Core\CultureHairAndBeardStyleXmlExporter.cs` in `Build\Run-PureTests.ps1`.
Test all 6 StyleCategoryDefs, mandatory `MayRequire="Ludeon.RimWorld.Ideology"`, valid defName regex, safe vanilla style references, EN/JA parity, and DLC-off safety.
"@
    },
    @{
        id='114'; dir='Source\World'; model='CultureTraderKindXmlExporter.cs'; test='CultureTraderKindXmlExporterTests.cs'
        a=@"
SPECIFICATION (Batch 114A — 18 Cultural TraderKindDef XML Exporter):
Create pure C# 5 `Source\World\CultureTraderKindXmlExporter.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Export valid RimWorld 1.7 `<Defs>` XML containing 18 `TraderKindDef` entries (6 cultures x 3 trader types: `Caravan`, `Base`, `Orbital`):
- Every trader stocks silver (`StockGenerator_SingleDef`), its culture's signature TradeGoods/Weapons/Apparel (`INH_Good_*`, `INH_Wep_*`, `INH_App_*`), balanced vanilla staples (Medicine, Components, Food/Textiles), and respects valid `commonality`, `orbital`, `requestable`, and `faction` links (`INH_Faction_<culture>`).
- Includes anti-arbitrage price multiplier bounds (`priceMultiplier` consistent with `CultureTradeEconomyModel`) and full EN & JA `DefInjected/TraderKindDef/` XML export!
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CultureTraderKindXmlExporterTests.cs` and register `Source\World\CultureTraderKindXmlExporter.cs` in `Build\Run-PureTests.ps1`.
Test all 18 TraderKindDefs (6 Caravan + 6 Base + 6 Orbital), valid defName regex, every stocked `INH_*` defName matching `CultureContentCatalogueModel`, valid `StockGenerator_*` classes, EN/JA parity, and zero Anomaly items.
"@
    },
    @{
        id='115'; dir='Source\Core'; model='CultureNeedAndJoyXmlExporter.cs'; test='CultureNeedAndJoyXmlExporterTests.cs'
        a=@"
SPECIFICATION (Batch 115A — Cultural Recreation JoyKindDef & RoomRoleDef XML Exporter):
Create pure C# 5 `Source\Core\CultureNeedAndJoyXmlExporter.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Export valid RimWorld 1.7 `<Defs>` XML for cultural recreation & communal architecture:
- 6 `JoyKindDef` entries (one signature pastime per culture, e.g. Archive Meditation, Botanical Tending, Forge Fellowship, Beast-Tale Gathering, Tide-Salt Soaking, Horizon Signalling) + 6 `RoomRoleDef` entries (cultural communal halls referencing valid vanilla worker classes or safe base roles) with balanced joy gain rates & EN/JA `DefInjected` XML!
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CultureNeedAndJoyXmlExporterTests.cs` and register `Source\Core\CultureNeedAndJoyXmlExporter.cs` in `Build\Run-PureTests.ps1`.
Test all 6 JoyKindDefs and 6 RoomRoleDefs, valid defNames, valid vanilla worker class names, balanced joy curves, 100% EN/JA parity, and deterministic XML digest.
"@
    },
    @{
        id='116'; dir='Source\Core'; model='CultureSoundAndEffectRefModel.cs'; test='CultureSoundAndEffectRefTests.cs'
        a=@"
SPECIFICATION (Batch 116A — Verified Vanilla SoundDef & FleckDef Mapping Registry):
Create pure C# 5 `Source\Core\CultureSoundAndEffectRefModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Create a single verified registry mapping all 60 cultural items (`INH_Arch_*`, `INH_Wep_*`, `INH_App_*`, `INH_Good_*`) and 6 cultural rituals + Reduction Swarm events to verified vanilla RimWorld 1.7 `SoundDef` and `FleckDef` names (e.g. `MeleeHit_Metal`, `Shot_Shotgun`, `Shot_SniperRifle`, `Bow_Recurve`, `Interact_Hammer`, `Building_Complete`, `Fleck_DustPuff`, `Fleck_SmokePuff`, etc.).
- Guarantee zero missing-sound/missing-fleck red errors at runtime, audit every item DefName for complete 60/60 coverage, and provide strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CultureSoundAndEffectRefTests.cs` and register `Source\Core\CultureSoundAndEffectRefModel.cs` in `Build\Run-PureTests.ps1`.
Test 60/60 item coverage, 6/6 ritual coverage, whitelist validation rejecting typos/Anomaly sound defs, deterministic lookup, and XML round-trip/tamper rejections.
"@
    },
    @{
        id='117'; dir='Source\World'; model='ReductionSwarmRaidPatternModel.cs'; test='ReductionSwarmRaidPatternTests.cs'
        a=@"
SPECIFICATION (Batch 117A — Reduction Swarm Raid Composition & Escalation Curve Model):
Create pure C# 5 `Source\World\ReductionSwarmRaidPatternModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model tactical raid composition for `INH_ReductionSwarm` across Early (35..800 pts), Mid (801..2500 pts), Late (2501..6000 pts), and Endgame (6001..10000 pts):
- Uses the 5 canonical swarm PawnKindDefs (`INH_Swarm_*`) with point costs, role caps (Scouts, Striker, Breacher, HiveGuard, Catalyst), arrival modes (EdgeWalkIn, SplitPincer, BreacherAssault, DropPodCenter — gated by raid points), and mandatory breather cooldown ticks after major waves so players never suffer unfair back-to-back wipeouts.
- Strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\ReductionSwarmRaidPatternTests.cs` and register `Source\World\ReductionSwarmRaidPatternModel.cs` in `Build\Run-PureTests.ps1`.
Test raid point budget accuracy (never exceeding 105% of points), Early-game drop-pod/breacher exclusion, breather cooldown enforcement, deterministic seed composition, and XML round-trip/tamper checks.
"@
    },
    @{
        id='118'; dir='Source\Colony'; model='DelegatedEducationAndChildcareModel.cs'; test='DelegatedEducationAndChildcareTests.cs'
        a=@"
SPECIFICATION (Batch 118A — Biotech-Aware Delegated Childcare & Youth Mentorship Model):
Create pure C# 5 `Source\Colony\DelegatedEducationAndChildcareModel.cs` (namespace `Inheritance.Colony`, ZERO Verse/RimWorld/UnityEngine dependency).
Model youth care & schooling inside delegated colonies when Biotech is active (and clean no-op / adult-apprentice fallback when Biotech is inactive):
- Tracks youth age stages (Baby 0..2, Child 3..12, Teen 13..17), learning need satisfaction (0..100), growth moment tiers (0..8) granting bounded trait/passion milestones, mentor workload caps (max 3 pupils per adult tutor), food/safety priority guarantees, and strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\DelegatedEducationAndChildcareTests.cs` and register `Source\Colony\DelegatedEducationAndChildcareModel.cs` in `Build\Run-PureTests.ps1`.
Test Biotech-on vs Biotech-off behavior, growth tier progression 0..8, tutor capacity caps, learning need decay & recovery, idempotent `causeKey`, and XML round-trip/tamper rejections.
"@
    },
    @{
        id='119'; dir='Source\World'; model='OdysseyOrbitalSiteHookModel.cs'; test='OdysseyOrbitalSiteHookTests.cs'
        a=@"
SPECIFICATION (Batch 119A — Odyssey DLC Orbital Station, Gravship & High-Altitude Trade Hook):
Create pure C# 5 `Source\World\OdysseyOrbitalSiteHookModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model Odyssey DLC integration (`Ludeon.RimWorld.Odyssey`):
- 6 cultural orbital relay / gravship dock sites (one per culture, with orbital fuel cost, vacuum hazard rating, high-value blueprint/lens/ceramic exchange bonuses, and orbital swarm interception events).
- When `hasOdyssey == false`, deterministically falls back to high-altitude surface relay outposts with zero broken references or missing defs!
- Also exports valid `MayRequire="Ludeon.RimWorld.Odyssey"` `WorldObjectDef` XML templates + strict state XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\OdysseyOrbitalSiteHookTests.cs` and register `Source\World\OdysseyOrbitalSiteHookModel.cs` in `Build\Run-PureTests.ps1`.
Test Odyssey-on orbital docking/fuel/interception, Odyssey-off graceful surface fallback, XML `MayRequire="Ludeon.RimWorld.Odyssey"` presence, valid defName regex, zero Anomaly refs, and XML round-trip/tamper checks.
"@
    },
    @{
        id='120'; dir='Source\Core'; model='SaveSchemaV10MigrationModel.cs'; test='SaveSchemaV10MigrationTests.cs'
        a=@"
SPECIFICATION (Batch 120A — Schema 9 (0.4.16) to Schema 10 (1.7.5033 / 0.4.17) Save Migration Engine):
Create pure C# 5 `Source\Core\SaveSchemaV10MigrationModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Build a zero-data-loss forward migration engine transforming legacy Schema-9 XML snapshots into Schema-10 RimWorld 1.7.5033 XML:
- Preserves EVERY entity ID, pawn record, city record, diplomatic goodwill, silver ledger, and inventory quantity with explicit conservation assertions (`BeforeCount == AfterCount`, `BeforeSilver == AfterSilver`).
- Upgrades legacy fields (adds missing `ModVersion=0.4.17`, migrates hyphenated research IDs to underscore `INH_Research_*` matching BUG-005 fix, migrates `_Desc` keys to `_Description`, initializes default `DlcEnvironmentSnapshot`, preserves rollback backup hash).
- Supports dry-run diff mode, idempotent re-migration of already-v10 saves (no-op), rejection of unknown future schema (>10) or DTD/corrupt XML (`DtdProcessing.Prohibit`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\SaveSchemaV10MigrationTests.cs` and register `Source\Core\SaveSchemaV10MigrationModel.cs` in `Build\Run-PureTests.ps1`.
Test full Schema 9 -> 10 migration preserving 100% of pawns/cities/silver/items, research hyphen-to-underscore upgrade, dry-run non-mutation, idempotent v10 no-op, future-version rejection (>10), rollback verification, and DTD/tamper rejections.
"@
    },
    @{
        id='121'; dir='Source\Core'; model='ZeroAllocationTickBudgetModel.cs'; test='ZeroAllocationTickBudgetTests.cs'
        a=@"
SPECIFICATION (Batch 121A — Multi-Layer Tick Budget & 60-FPS TPS Guardrail Engine):
Create pure C# 5 `Source\Core\ZeroAllocationTickBudgetModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Model per-tick work scheduling and TPS protection across World, DelegatedColony, Logistics, Diplomacy, and Alert layers:
- Enforces configurable per-tick work-unit budgets (e.g. max 120 work units/tick), slices heavy periodic updates (12 cities x 200 residents) across staggered tick buckets (`entityIndex % stride`), tracks p50/p95/p99 simulated tick load, detects budget overruns & defers non-critical UI/alert refreshes gracefully without ever dropping state invariants or starving any bucket!
- Strict XML telemetry codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\ZeroAllocationTickBudgetTests.cs` and register `Source\Core\ZeroAllocationTickBudgetModel.cs` in `Build\Run-PureTests.ps1`.
Test 12-city / 200-resident staggered scheduling over 10,000 ticks verifying zero starvation (every entity updated exact expected count), peak budget compliance, graceful overload deferral, and XML round-trip/tamper checks.
"@
    },
    @{
        id='122'; dir='Source\Core'; model='DeterministicReplayAndHashAuditModel.cs'; test='DeterministicReplayAndHashAuditTests.cs'
        a=@"
SPECIFICATION (Batch 122A — Bit-Exact Deterministic Command Stream & Save/Reload Hash Verifier):
Create pure C# 5 `Source\Core\DeterministicReplayAndHashAuditModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Build a deterministic campaign command journal & replay auditor:
- Records timestamped domain commands (`CommandSeq`, `Tick`, `Actor`, `CommandType`, `PayloadCanonical`, `ExpectedPostHash`).
- Executes two independent runs: Run A continuous (0..5000 ticks) vs Run B interrupted by multiple serialize -> reload cycles at arbitrary tick boundaries, asserting bit-exact SHA-256 state hash equality at every checkpoint AND exact first-divergence diagnostics when a deliberate perturbation is injected!
- Strict XML journal codec (`System.Xml`, `DtdProcessing.Prohibit`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\DeterministicReplayAndHashAuditTests.cs` and register `Source\Core\DeterministicReplayAndHashAuditModel.cs` in `Build\Run-PureTests.ps1`.
Test continuous vs multi-reload bit-exact hash parity across 500+ commands, single-bit perturbation detection pinpointing exact `CommandSeq`, out-of-order rejection, and XML round-trip/tamper checks.
"@
    },
    @{
        id='123'; dir='Source\World'; model='EndgameCrisisBalanceSimulatorModel.cs'; test='EndgameCrisisBalanceSimulatorTests.cs'
        a=@"
SPECIFICATION (Batch 123A — 10-Year Multi-Culture Economy & Crisis Balance Simulator):
Create pure C# 5 `Source\World\EndgameCrisisBalanceSimulatorModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Simulate 10-year (600-day) campaign trajectories for all 6 cultural starts across Calm/Standard/Hardcore settings:
- Tracks player silver growth curve (asserting zero exponential arbitrage explosion per BUG-015 fix), food/medicine sustainability, city siege & rebuild recovery rates, swarm escalation vs defense parity, and victory arc reachability (proving every one of the 6 cultures can win within reasonable years without soft-lock!).
- Emits deterministic `BalanceAuditReport` with per-culture KPIs, outlier warnings, and strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\EndgameCrisisBalanceSimulatorTests.cs` and register `Source\World\EndgameCrisisBalanceSimulatorModel.cs` in `Build\Run-PureTests.ps1`.
Test all 6 cultural starts across 3 difficulty presets (18 full 10-year simulations kept super fast < 250ms total), zero silver exploit detection, zero soft-locks, reproducibility across identical seeds, and XML round-trip/tamper rejections.
"@
    },
    @{
        id='124'; dir='Source\Colony'; model='DelegatedDisasterRecoveryModel.cs'; test='DelegatedDisasterRecoveryTests.cs'
        a=@"
SPECIFICATION (Batch 124A — Compound Disaster & Reservation Deadlock Recovery Model):
Create pure C# 5 `Source\Colony\DelegatedDisasterRecoveryModel.cs` (namespace `Inheritance.Colony`, ZERO Verse/RimWorld/UnityEngine dependency).
Model compound colony crises (simultaneous Raid + ToxicFallout + SolarFlare + ColdSnap + MedicineDepletion + HeldUnresolved treatments/orders):
- Enforces strict survival invariants: stocks NEVER go negative, reserved quantities NEVER exceed on-hand quantities, every HeldUnresolved order has an explicit bounded resolution path (`CommitWithEvidence` or `CancelAndReleaseReservation`), emergency rationing prioritizes injured/children, and post-crisis reconciliation audits zero leaked locks!
- Strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\DelegatedDisasterRecoveryTests.cs` and register `Source\Colony\DelegatedDisasterRecoveryModel.cs` in `Build\Run-PureTests.ps1`.
Test compound 5-way disaster scenarios, unresolved order release preventing BUG-014 style deadlocks, non-negative stock conservation, zero reservation leaks, idempotent recovery commands, and XML round-trip/tamper rejections.
"@
    },
    @{
        id='125'; dir='Source\Core'; model='LocalizationKeyCoverageGateModel.cs'; test='LocalizationKeyCoverageGateTests.cs'
        a=@"
SPECIFICATION (Batch 125A — Full-Mod EN/JA Localization Parity, Placeholder & Glossary Gate):
Create pure C# 5 `Source\Core\LocalizationKeyCoverageGateModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Build a strict XML localization auditor (`System.Xml.XmlDocument`, `DtdProcessing.Prohibit`) scanning EN and JA `Keyed` + `DefInjected` XML files:
- Verifies 100% EN <-> JA key set equality (reports exact missing/extra keys).
- Verifies identical `{0}`, `{1}`, `{PAWN_nameDef}` format placeholder sets between EN and JA values.
- Rejects empty strings, `TODO`/`FIXME`/`TBD` stubs, mojibake/replacement char `\uFFFD`, and forbidden legacy terminology drifts (`星塚` instead of `星墓`, `鍛造`/`鍛冶` culture name instead of `炉` where culture title is expected).
- Returns deterministic `LocalizationGateReport` with SHA-256 digest.
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\LocalizationKeyCoverageGateTests.cs` and register `Source\Core\LocalizationKeyCoverageGateModel.cs` in `Build\Run-PureTests.ps1`.
Test real outputs from all Core/World XML exporters (`CultureContentXmlExporter`, `CultureIdeologyXmlExporter`, `CultureThoughtAndMoodXmlExporter`, `CultureHediffAndBionicXmlExporter`, `CultureBackstoryXmlExporter`, `CultureTraderKindXmlExporter`, etc.) passing with 0 violations, PLUS negative tests catching missing keys, `{0}` mismatch, TODO stubs, and `星塚` drift!
"@
    },
    @{
        id='126'; dir='Source\Core'; model='SteamWorkshopPublishingPackModel.cs'; test='SteamWorkshopPublishingPackTests.cs'
        a=@"
SPECIFICATION (Batch 126A — Steam Workshop Publishing Package & BBCode Metadata Generator):
Create pure C# 5 `Source\Core\SteamWorkshopPublishingPackModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Generate deterministic Steam Workshop publishing metadata for RimWorld 1.7.5033 (`0.4.17`):
- Structured `WorkshopReleaseSpec` for `Inheritance.Core`, `Inheritance.World`, `Inheritance.Colony` (PackageId, SupportedVersion `1.7`, ModVersion `0.4.17`, LoadOrder rules, Royalty/Ideology/Biotech/Odyssey optional compatibility matrix, explicit Anomaly-not-required notice, preview image spec 640x360).
- Renders clean, balanced-tag Steam BBCode descriptions in BOTH Japanese and English (`[h1]`, `[b]`, `[list]`, `[*]`), validates zero unclosed BBCode tags, zero fabricated metrics, and strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\SteamWorkshopPublishingPackTests.cs` and register `Source\Core\SteamWorkshopPublishingPackModel.cs` in `Build\Run-PureTests.ps1`.
Test all 3 mod packages, balanced BBCode tag verification, EN/JA rendering, 1.7 / 0.4.17 version assertions, Anomaly exclusion wording, and XML round-trip/tamper checks.
"@
    },
    @{
        id='127'; dir='Source\World'; model='NativeSmokeTestScenarioMatrixModel.cs'; test='NativeSmokeTestScenarioMatrixTests.cs'
        a=@"
SPECIFICATION (Batch 127A — Steam RimWorld 1.7.5033 Native Smoke-Test Matrix & Player.log Verdict Engine):
Create pure C# 5 `Source\World\NativeSmokeTestScenarioMatrixModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Define the official native Steam RimWorld 1.7.5033 rev1153 verification matrix (NOT claiming native PASS offline — strictly generating test plans and parsing real `Player.log` evidence!):
- 8 mandatory smoke scenarios: (1) Base-only EN, (2) Base-only JA, (3) +Royalty, (4) +Ideology, (5) +Biotech, (6) +Odyssey, (7) All-4-DLCs JA NewGame+Save+Reload+1000TickSoak, (8) Legacy Schema-9 Save Upgrade Load.
- Strict `PlayerLogVerdictParser`: scans real log text for `XML error`, `Could not resolve cross-reference`, `Config error`, `NullReferenceException`, `MissingMethodException`, `TypeLoadException`, `InvalidOperationException`, `Exception ticking`, and produces honest PASS/FAIL verdict (defaulting to `NotExecuted` when log is empty, NEVER fabricating PASS!).
- Strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\NativeSmokeTestScenarioMatrixTests.cs` and register `Source\World\NativeSmokeTestScenarioMatrixModel.cs` in `Build\Run-PureTests.ps1`.
Test all 8 scenario definitions, honest `NotExecuted` default, detection of every RimWorld red-error signature in synthetic logs, clean log PASS only when required startup & tick markers exist, and XML round-trip/tamper checks.
"@
    },
    @{
        id='128'; dir='Source\Core'; model='PreWireLegacyCompatibilityAuditModel.cs'; test='PreWireLegacyCompatibilityAuditTests.cs'
        a=@"
SPECIFICATION (Batch 128A — Final Native Wiring Readiness & 3-DLL Boundary Compatibility Contract):
Create pure C# 5 `Source\Core\PreWireLegacyCompatibilityAuditModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Model and verify the exact pre-wiring contract needed before touching the 3 legacy entrypoints (`CoreMod.cs`, `WorldMod.cs`, `ColonyMod.cs`) and `Mods/*/About/About.xml`:
- Lists every required bootstrap binding (CodecValidator registration for BUG-001, RuntimeHost handler re-binder for BUG-002, MainTab/Alerts/Settings delegates for BUG-021, About.xml 1.7 / 0.4.17 upgrades for BUG-023), verifies assembly dependency DAG (`Core` <- `World` <- `Colony`, zero circular references, zero `Type.GetType` cross-DLL assumptions), and produces a step-by-step deterministic `NativeWiringChecklistReport`!
- Strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 digest).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\PreWireLegacyCompatibilityAuditTests.cs` and register `Source\Core\PreWireLegacyCompatibilityAuditModel.cs` in `Build\Run-PureTests.ps1`.
Test DAG cycle rejection, missing-binding detection, 3-DLL boundary isolation contract, checklist completeness for BUG-001/002/021/023, and XML round-trip/tamper checks.
"@
    },
    @{
        id='129'; dir='Source\World'; model='GrandMasterReleaseAuditV4Model.cs'; test='GrandMasterReleaseAuditV4Tests.cs'
        a=@"
SPECIFICATION (Batch 129A — Grand Master Release Audit v4 Unifying All 129 Batches, Art 132 Manifest, XML Cross-Refs & Native Readiness):
Create pure C# 5 `Source\World\GrandMasterReleaseAuditV4Model.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\World\GrandSuiteAuditV3Model.cs`, `Source\Core\ArtTextureManifestBridgeModel.cs`, `Source\Core\RimWorld17DefCrossReferenceValidator.cs`, `Source\Core\LocalizationKeyCoverageGateModel.cs`, `Source\Core\SaveSchemaV10MigrationModel.cs`, `Source\World\EndgameCrisisBalanceSimulatorModel.cs`, `Source\Core\PreWireLegacyCompatibilityAuditModel.cs`, and `Source\World\NativeSmokeTestScenarioMatrixModel.cs`.
Build `GrandMasterReleaseAuditV4.EvaluateAll()` uniting EVERY offline gate into one deterministic `GrandMasterReleaseAuditV4Report` with:
- OfflineGatePassed (bool), ArtCoverageSummary (132 assets + fallback safety), XmlCrossRefErrorCount (must be 0), LocalizationParityViolations (must be 0), SaveMigrationVerified (bool), BalanceSimulationPassed (bool), AnomalyZeroVerified (bool), PreWireChecklistReady (bool), AND explicit honest `NativeSteam175033Verified = false` flag (never inflating offline PASS to native PASS!).
- Deterministic SHA-256 `GrandMasterV4Digest` + strict XML codec (`System.Xml`, `DtdProcessing.Prohibit`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\GrandMasterReleaseAuditV4Tests.cs`, register `Source\World\GrandMasterReleaseAuditV4Model.cs` in `Build\Run-PureTests.ps1`, AND extend `Build\Export-ContentPacks.ps1` so running `Build\Export-ContentPacks.ps1 -OutputDir C:\Inheritance\work\generated-packs-175033` ALSO writes ThoughtDefs, HediffDefs, BackstoryDefs, StyleCategoryDefs, TraderKindDefs, JoyKind/RoomRoleDefs, Odyssey WorldObjectDefs, Steam Workshop EN/JA BBCode docs, and `grand-master-audit-v4.xml` into `work\generated-packs-175033\` (NEVER touching `Mods\`) and validates every exported XML file through `RimWorld17DefCrossReferenceValidator` with 0 errors!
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

    $testClassFilter = [System.IO.Path]::GetFileNameWithoutExtension($s.test)
    if ($id -ne '129') {
        $promptB = @"
You are implementing Batch ${id}B for the RimWorld 1.7.5033 MOD "Inheritance Sphere" (C:\Inheritance).
$header

STRICT PARALLEL-SAFE SCOPE (CRITICAL — 8 B-batches run in parallel!):
1. `$($s.dir)\$($s.model)` is ALREADY registered in `Build\Run-PureTests.ps1`! DO NOT edit `Build\Run-PureTests.ps1`!
2. Edit/create ONLY `Tests\PureTests\$($s.test)` (and minimal bugfix in `$($s.dir)\$($s.model)` ONLY if tests expose a genuine defect).

$($s.b)

FAST VERIFICATION REQUIRED BEFORE FINISHING (runs in < 3 seconds, zero file lock contention):
1. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1 -Filter $testClassFilter`` -> ALL PASS (0 failed, 100+ tests).
(Do NOT run the unfiltered Run-PureTests.ps1 or full 6-target Build-1.7.ps1 unless you modified `$($s.dir)\$($s.model)`; the outer runner runs full verification after all parallel batches finish.)
"@
    } else {
        $promptB = @"
You are implementing Batch ${id}B for the RimWorld 1.7.5033 MOD "Inheritance Sphere" (C:\Inheritance).
$header

STRICT SCOPE:
Edit/create ONLY `Tests\PureTests\$($s.test)`, `Build\Run-PureTests.ps1` (to register `Source\World\GrandMasterReleaseAuditV4Model.cs`), `Build\Export-ContentPacks.ps1`, and minimal bugfix in `$($s.dir)\$($s.model)` ONLY if tests expose a genuine defect.

$($s.b)

VERIFICATION REQUIRED BEFORE FINISHING:
1. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1`` -> ALL PASS (0 failed).
2. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175033-batch${id}b-verify`` -> 0 warnings / 0 errors across all 6 targets.
"@
    }

    Set-Content -LiteralPath (Join-Path $sprintDir "prompt-${id}a.txt") -Value $promptA -Encoding UTF8
    Set-Content -LiteralPath (Join-Path $sprintDir "prompt-${id}b.txt") -Value $promptB -Encoding UTF8
}

Write-Output ("Generated {0} mega-batch v6 prompt files (100a..129b) in {1}" -f ($specs.Count * 2), $sprintDir)
