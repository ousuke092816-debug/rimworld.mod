$ErrorActionPreference = 'Stop'
$sprintDir = 'C:\Inheritance\work\codex-sprint-20261210'
New-Item -ItemType Directory -Path $sprintDir -Force | Out-Null

$header = @"
Language / Compiler target: C# 5 (/langversion:5) via fixed csc.exe (Build/Build-1.7.ps1, fixed 30 refs — use System.Xml ONLY, NO System.Xml.Linq!).
STRICT RULES:
1. DO NOT modify any of the 39 legacy Schema-9 product files (`CoreMod.cs`, `WorldMod.cs`, `ColonyMod.cs`, `CoreWorldComponent.cs`, etc.), `Mods/`, `Tests/*Smoke/`, or `Build/Build-1.7.ps1`.
2. Must compile cleanly with 0 warnings / 0 errors in C# 5 (/langversion:5 — no nameof, no `$"", no ?., no => expression-bodied members, no out var, no pattern matching).
3. Update corresponding unit tests in `Tests/PureTests/` to assert the fixed behavior and add regression tests proving each bug cannot recur!
4. Keep unit tests fast.
"@

$fixes = @(
    @{
        id = 'fix01'
        body = @"
GOAL: Fix Web-Gemini P0 Runtime Bugs BUG-001, BUG-002, BUG-003!

1. **BUG-001 [P0]** (`Source/Core/RimWorldAdapterContracts.cs` — `ValidateCodec` / `InvokeCodec`):
   - Problem: `Type.GetType(typeName, false)` fails when RimWorld loads `Inheritance.Core.dll`, `Inheritance.World.dll`, `Inheritance.Colony.dll` as separate assemblies in non-default load context; also `TargetInvocationException` is not unwrapped.
   - Fix:
     - Add an explicit registration table `public static void RegisterCodecValidator(RimWorld17BlobCodec codec, Action<string> validator)` (and `ClearRegisteredCodecValidators()` for tests) so World/Colony bootstraps can bind direct delegates with zero string reflection.
     - Keep reflection fallback ONLY by scanning `AppDomain.CurrentDomain.GetAssemblies()` (matching full type name across all loaded assemblies) AND explicitly unwrap `TargetInvocationException` (rethrow `ex.InnerException` if non-null) so callers always receive the real `InvalidOperationException`/`ArgumentException`.
     - Add regression tests in `Tests/PureTests/RimWorldAdapterContractTests.cs` covering delegate registration, multi-assembly fallback resolution, and unwrapped inner exception propagation.

2. **BUG-002 [P0]** (`Source/World/RimWorld17InheritanceRuntimeHost.cs` — `ExposeData` / `WorldComponentTick`):
   - Problem A: On `Scribe.mode == LoadSaveMode.LoadingVars`, `RuntimeTickSchedulerXmlCodec.Deserialize(...)` creates a fresh `RuntimeTickSchedulerEngine` whose `handlers[0..4]` are all `null`, so `WorldComponentTick()` stops doing anything forever after load!
   - Problem B: `if (IsFaulted) throw new InvalidOperationException(...)` inside `ExposeData()` aborts RimWorld's entire save pipeline.
   - Fix:
     - Store handler registration callback / handler table on `RimWorld17InheritanceRuntimeHost` and automatically re-register all handlers immediately after deserialization on load!
     - Never throw out of `ExposeData()` when `IsFaulted`; instead log an explicit error (`Log.Error(...)`), preserve the last known good snapshot XML (if available) or persist fault diagnostic marker safely without crashing RimWorld's save loop.

3. **BUG-003 [P0]** (`Source/Colony/RimWorld17ColonyMapHost.cs` — `ExcludedPack` / `Capture`):
   - Problem: `ExcludedPack` throws `InvalidOperationException` when `pack == null || String.IsNullOrEmpty(pack.PackageId)`, crashing on runtime-generated vanilla defs like `Corpse_*` or dynamic modded defs whose `modContentPack == null`.
   - Fix: Return `false` (not Anomaly-excluded; allow normal processing) when `pack == null || String.IsNullOrEmpty(pack.PackageId)` instead of throwing!
"@
    },
    @{
        id = 'fix02'
        body = @"
GOAL: Fix Web-Gemini P0/P2 XML Loader Bugs BUG-004, BUG-005, BUG-006, BUG-028!

1. **BUG-004 [P0]** (`Source/Core/GeneDefXmlExporter.cs` & `Source/Core/GeneLibraryExpansion108.cs`):
   - Emit `<GeneCategoryDef>` entries inside `<Defs>` for EVERY `INH_*` display category referenced by the exported 300 GeneDefs (with valid `defName`, `label`, `displayPriorityInXenotype`) so zero cross-reference errors occur!
   - Emit valid `<iconPath>` on ALL 300 `<GeneDef>` entries and ALL 16 `<XenotypeDef>` entries (using safe valid RimWorld Biotech-compatible texture paths like `UI/Icons/Genes/Gene_Endogene` or deterministic `Inheritance/UI/Genes/...` with Biotech fallback check documented, plus `MayRequire="Ludeon.RimWorld.Biotech"` where appropriate).

2. **BUG-005 [P0]** (`Source/Core/ResearchAndScenarioXmlExporter.cs` & `Source/Core/CultureExchangeAndStartsModel.cs`):
   - Problem: Hyphenated IDs like `starmound-basics` were emitted directly as `<defName>` and `<prerequisites><li>...</li></prerequisites>`, violating RimWorld's `[A-Za-z0-9_]+` DefName rule.
   - Fix: Normalize all ResearchProjectDef `<defName>` and `<prerequisites>` tokens to strictly `[A-Za-z0-9_]+` (replacing `-` with `_`, e.g., `INH_Research_starmound_basics` or `starmound_basics` consistently across `ResearchAndScenarioXmlExporter`, `CultureContentCatalogueModel`, `CultureThingAndRecipeXmlExporter`, and all cross-reference checks — verify zero dangling research refs across all 60 items!).

3. **BUG-006 [P0]** (`Source/Core/CultureIdeologyXmlExporter.cs`):
   - Replace non-existent `<groupDef>GroupRelation</groupDef>` with a valid self-defined `<MemeGroupDef>` (emitted in the same `<Defs>` with `MayRequire="Ludeon.RimWorld.Ideology"`) or vanilla-verified `MemeGroupDef`!
   - Replace non-existent `<iconPath>UI/Memes/Loyalist</iconPath>` with a valid vanilla Ideology icon path (e.g., `UI/Memes/Collectivist` / `UI/Memes/Structure_Ideological`).
   - Replace non-existent `ParentName="FestivalBase"` on `PreceptDef` with a self-defined abstract base `<PreceptDef Name="INH_FestivalPreceptBase" Abstract="True" MayRequire="Ludeon.RimWorld.Ideology">` AND emit required `<issue>` (backed by emitted `<IssueDef>`) and `MayRequire="Ludeon.RimWorld.Ideology"` on all Ideology defs.

4. **BUG-028 [P2]** (`Source/Core/CultureTitleAndPermitModel.cs`):
   - Add `MayRequire="Ludeon.RimWorld.Royalty"` to all exported `<RoyalTitleDef>` entries AND emit `<tags><li>INH_Title_<culture></li></tags>` so titles bind cleanly to each nation's FactionDef!

Update affected unit tests (`GeneDefXmlExporterTests.cs`, `GeneLibraryExpansion108Tests.cs`, `ResearchAndScenarioXmlExporterTests.cs`, `CultureIdeologyXmlExporterTests.cs`, `CultureTitleAndPermitTests.cs`, etc.) to assert these strict RimWorld 1.7 XML requirements!
"@
    },
    @{
        id = 'fix03'
        body = @"
GOAL: Fix Web-Gemini P0 XML Loader Bugs BUG-007, BUG-008, BUG-009, BUG-010, BUG-011!

1. **BUG-007 [P0]** (`Source/World/FactionAndIncidentXmlExporter.cs`):
   - Remove non-existent `ParentName="FactionBase"` on `INH_ReductionSwarm`; define a valid standalone `<FactionDef>` with required `<factionIconPath>` (and ensure all 6 nation `<FactionDef>`s have `<factionIconPath>` and matching `<royalTitleTags><li>INH_Title_<culture></li></royalTitleTags>` for BUG-028).
   - Add valid `<lifeStages>` to all 5 Reduction Swarm `<PawnKindDef>` entries (matching `Megaspider`/insectoid 3-stage lifecycle so `PawnKindDef.ConfigErrors()` passes and spawning never crashes!).
   - On all 8 Cultural `<IncidentDef>` entries: NEVER combine `Abstract="True"` with `<defName>`! Make them concrete `<IncidentDef>`s (remove `Abstract="True"`) with a valid `<workerClass>` (e.g., `IncidentWorker_GiveQuest` or `IncidentWorker` subclass / valid vanilla worker).

2. **BUG-008 [P0]** (`Source/World/WorldObjectAndSiteXmlExporter.cs`):
   - Remove non-existent `ParentName="Settlement"` on all 28 `<WorldObjectDef>` entries! Emit a proper self-defined `<WorldObjectDef Name="INH_WorldObjectBase" Abstract="True">` containing valid RimWorld 1.7 `WorldObjectDef` fields (`worldObjectClass`, `texture`, `expandingIcon`, `expandingIconTexture`, `expandingIconPriority`, `canHaveFaction`) and inherit from `INH_WorldObjectBase`.
   - Delete the non-existent `<expandingIconDrawSize>` tag completely!

3. **BUG-009 [P0]** (`Source/Core/CultureContentCatalogueModel.cs` — `ExportThingDefsXml`):
   - Give all 60 `<ThingDef>` entries proper kind-specific vanilla `ParentName` (`BuildingBase` for Architecture, `BaseMeleeWeapon_Sharp_Quality` or `BaseHumanMakeableGun` for Weapon, `ApparelMakeableBase` for Apparel, `ResourceBase` for TradeGood) AND valid `<graphicData>` (`texPath`, `graphicClass`) + `<thingCategories>` where required so `ThingDef.ConfigErrors()` passes cleanly!

4. **BUG-010 [P0]** (`Source/Core/SpeciesAppearanceManifestExporter.cs` — `ExportAlienRaceDefsXml`):
   - Change non-existent `ParentName="BaseHuman"` to `ParentName="BasePawn"` (with `MayRequire="erdelf.humanoidalienraces"`) and emit HAR-compatible `<alienRace><generalSettings>...</generalSettings><graphicPaths>...</graphicPaths></alienRace>` + `<statBases>` + `<race>` required structure!

5. **BUG-011 [P0]** (`Source/Core/ContentPackExportPlanner.cs` — `BuildFullPlan`):
   - Move non-`<Defs>` custom `<InheritanceSpeciesProfiles>` XML OUT of `Defs/SpeciesProfiles/...` into `Data/SpeciesProfiles/...` so RimWorld's `Defs/` XML loader never errors on a non-`<Defs>` root element!

Update all affected unit tests to strictly verify the fixed RimWorld 1.7 XML structure!
"@
    },
    @{
        id = 'fix04'
        body = @"
GOAL: Fix Web-Gemini P1 State-Machine, Deadlock, Anti-Arbitrage & Conservation Bugs BUG-012, BUG-013, BUG-014, BUG-015, BUG-016!

1. **BUG-012 [P1]** (`Source/Colony/DelegatedSupplyAndLifeCoordinator.cs` — `ExecuteSupplyAndCredit`):
   - Problem: `deliveryJournal.Prepare(...)` was called BEFORE checking `CityId == lifeEngine.SiteId`, leaking a Prepared record and exclusive lock on site mismatch.
   - Fix: Read/validate the transfer's `CityId` from `ledger` BEFORE calling `deliveryJournal.Prepare(...)` and throw `InvalidOperationException("Delivery site mismatch")` prior to mutating journal or ledger! Add regression test proving zero leaked Prepared records/locks after mismatch!

2. **BUG-013 [P1]** (`Source/Core/SpentWitnessRetirementEngine.cs` — `RecordDestroyObservationsAndAdvance` & `CommitBatch`):
   - Reject `b.Actor != actor` on initial advancement and commit!
   - On idempotent `applyCauseKey` / `commitCauseKey` replay, strictly validate that `actor`, `tick`, and (for observations) `observations` / `failureDetails` match the recorded state; throw `InvalidOperationException` on ANY conflicting replay arguments! Add regression tests!

3. **BUG-014 [P1]** (`Source/Colony/DelegatedHealthAndTreatmentModel.cs` & `Source/Colony/DelegatedLifeSimulationModel.cs`):
   - Add explicit reconciliation/resolution APIs:
     - In `DelegatedHealthAndTreatmentModel`: `ResolveHeldTreatment(string orderId, string causeKey, bool confirmedApplied, int tick, string resolutionNote)` transitioning `HeldUnresolved -> Committed` or `Cancelled` cleanly so the resident is never permanently deadlocked!
     - In `DelegatedLifeSimulationModel`: `ResolveUnresolvedMedicalCare(string causeKey, string orderId, bool confirmedConsumed, int tick)` and `ResolveUnresolvedProductionOrder(string causeKey, string orderId, bool confirmedConsumed, int tick)` releasing/finalizing `ReservedQuantity` cleanly so shared warehouse stock is never permanently frozen!
   - Preserve idempotency, XML round-trip, and conservation invariants; add regression tests!

4. **BUG-015 [P1]** (`Source/World/CultureTradeEconomyModel.cs` — `Buy`, `Sell`, `PurchaseBlueprint`):
   - Problem A: Cross-city arbitrage allowed buying cheap in City A (~0.75x MV) and selling high in City B (~1.03x–3.08x MV) for infinite silver!
   - Problem B: Idempotent replay returned `0` instead of the original transaction silver amount.
   - Fix:
     - Enforce global cross-city anti-arbitrage pricing bounds (e.g., buy multiplier floor >= 1.00 and sell multiplier ceiling <= 0.85 across ALL tiers/relations/cultures at identical scarcity, PLUS track cross-city purchase cost basis or strict sell <= 0.85 * buy floor so NO City A -> City B loop can ever yield positive silver profit under normal restock!).
     - Record each transaction's exact silver amount in the ledger/cause table and return the exact original silver amount on idempotent replay (never `0`!).
   - Add exhaustive cross-city arbitrage sweep tests AND replay return-value tests!

5. **BUG-016 [P1]** (`Source/World/CitySiegeEvacuationAndRebuildModel.cs` — `ArriveConvoy`):
   - Add `RerouteConvoy(string convoyId, string newRefugeCityId, string causeKey, int tick)` and `ReturnConvoyToOriginOrAbort(string convoyId, string causeKey, bool returnToOrigin, int tick)` so an `InTransit` convoy whose refuge city fell/is besieged can be safely redirected or resolved while maintaining 100% population conservation! Add regression tests!
"@
    },
    @{
        id = 'fix05'
        body = @"
GOAL: Fix Web-Gemini P1 RimWorld 1.7 Adapter Bugs BUG-017, BUG-018, BUG-019, BUG-020 (plus additive non-breaking RimWorld17ModBootstrapBinder for BUG-021 prep)!

1. **BUG-017 [P1]** (`Source/World/RimWorld17WorldAdapters.cs` — `RimWorld17WorldCampaignScribeBridge`):
   - Implement `Verse.IExposable` on `RimWorld17WorldCampaignScribeBridge`.
   - Remove the duplicate `Scribe_Values.Look(ref snapshotXml, "inheritanceCampaignSnapshot", null, true)` call in the `LoadingVars` branch so it runs exactly once!

2. **BUG-018 [P1]** (`Source/Core/RimWorld17PurePortAdapters.cs` — `RimWorld17ThingMetadataMapper.TryCapture`):
   - Only reject `thing.HitPoints < 0` when `thing.def != null && thing.def.useHitPoints` is `true`! (RimWorld initializes `HitPoints = -1` for items with `useHitPoints == false`.)

3. **BUG-019 [P1]** (`Source/Colony/RimWorld17ColonyMapHost.cs` — `Capture`):
   - Instead of marking the entire `thing.stackCount` reserved whenever `reservationManager.IsReserved(thing)` is true, inspect `map.reservationManager.ReservationsReadOnly` (verify exact RimWorld 1.7.5033 property/method name on `Assembly-CSharp.dll`!) and sum actual reserved stack counts for that `thing` (`r.StackCount == ReservationManager.StackCount_All` or `<= 0` -> full `thing.stackCount`, else sum capped at `thing.stackCount`).

4. **BUG-020 [P1]** (`Source/Colony/RimWorld17ColonyAlertsBridge.cs`):
   - Cache `Current()` evaluation per Unity frame (`Time.frameCount`) or tick so `GetReport()` / `GetLabel()` / `GetExplanation()` don't recompute 3x per frame!
   - Wrap provider/aggregation calls in `try/catch` returning `AlertReport.Inactive` + throttled `Log.ErrorOnce` so UI never breaks with per-frame red errors.
   - Override `OnClick()` (or verify exact 1.7.5033 `Alert` click hook) to open `RimWorld17MainTabBridge` / delegated dashboard safely!

5. **BUG-021 Prep** (WITHOUT touching legacy `CoreMod.cs` / `WorldMod.cs` / `ColonyMod.cs`!):
   - Create a thin additive static binder `Source/World/RimWorld17ModBootstrapBinder.cs` (and/or `Source/Colony/RimWorld17ColonyBootstrapBinder.cs`) that registers codec validators (`RimWorldAdapterContracts.RegisterCodecValidator`) and binds `RimWorld17MainTabBridge` / `RimWorld17ColonyAlertsBridge` cleanly via a single idempotent `InitializeAll()` entry point ready for final native wiring!
"@
    },
    @{
        id = 'fix06'
        body = @"
GOAL: Fix Web-Gemini P1/P2 Consistency, Glossary, Translation Key & DLC Bugs BUG-022, BUG-023 (code side), BUG-024, BUG-027, and Batch 60b's 2 xenotype glossary mismatches!

1. **BUG-027 [P2] + Batch 60b Xenotype Glossary Fix**:
   - Create a single canonical 6-culture Japanese/English name registry in `Inheritance.Core` (e.g., `CanonicalCultureNames` in `CultureExchangeAndStartsModel.cs` or a new small pure file `Source/Core/CanonicalCultureNames.cs` registered in `Run-PureTests.ps1`):
     - `starmound` -> `"星墓"` (unifying `"星塚"` -> `"星墓"` everywhere in `FactionAndIncidentXmlExporter.cs`, `WorldObjectAndSiteXmlExporter.cs`, etc.!)
     - `forge` -> `"炉"` (unifying `"鍛造"` / `"鍛冶"` -> `"炉"` for the canonical culture name everywhere!)
     - Also fix the 2 Xenotype labels caught by Batch 60b (`INH_Xeno_CataclysmVanguard` using `Reduction Swarm` <-> `還元群`, `INH_Xeno_SphereArbiter` using `Inheritance Sphere` <-> `継承圏`) so `LocalizationGlossaryAndParityAuditor` passes with 0 violations!

2. **BUG-024 [P1]** (`CultureContentCatalogueModel.cs` vs `CultureThingAndRecipeXmlExporter.cs`):
   - Standardize ALL 60 culture item description translation keys to `<Prefix>_Description` in BOTH exporters (zero `_Desc` vs `_Description` split!).

3. **BUG-022 [P1]** (`Source/World/InheritanceCampaignFacade.cs` — `VerifyCampaignConsistency`):
   - Accept optional/runtime `DlcEnvironmentSnapshot` and validate only the modules/features corresponding to active DLCs and HAR availability instead of hardcoding all 4 DLCs + HAR = always required!

4. **BUG-023 [P1] (Code & Export Script Side — DO NOT modify `Mods/` legacy About.xml yet!)**:
   - Make `ContentPackExportPlanner.About()` emit `<modVersion>0.4.17</modVersion>` matching `ReleasePackagingPlannerModel.ValidateAbout()`.
   - Allow optional dependencies in `<loadAfter>` inside `ReleasePackagingPlannerModel.ValidateAbout()` so it agrees 100% with `ContentPackExportPlanner`.
   - Reconcile module/pack count documentation & checks between `InheritanceModuleGraph`, `ReleasePackagingPlannerModel`, and `ContentPackExportPlanner` cleanly so all 3 agree on exact Core/World/Colony vs Content-Pack counts.
   - Update `Build/Export-ContentPacks.ps1` to emit ALL exporters (including `WorldObjectAndSiteXmlExporter`, `ScenarioDef`, `RecipeDef`) AND exit non-zero (`throw`) if `FullModPackLinter.AuditStandard().Passed == false`!
"@
    },
    @{
        id = 'fix07'
        body = @"
GOAL: Fix Web-Gemini P1 Test Blind Spots BUG-025 & BUG-026!

1. **BUG-025 [P1]** (`Build/Run-PureTests.ps1` & 3-DLL isolation verification):
   - Register ALL remaining pure C# model files that were missing from `Build/Run-PureTests.ps1` (`CultureSupplyChainModel.cs`, `CampaignVictoryArcModel.cs`, `ResidentSkillAssignmentModel.cs`, `WorldRouteEncounterModel.cs`, `ReleasePackagingPlannerModel.cs`, `DiagnosticSupportBundleModel.cs`, `DeveloperDebugActionContract.cs`, `MultiYearRegressionFuzzModel.cs`, plus any `CanonicalCultureNames.cs` added in fix06, and migrate/include any isolated pure tests if present in `Tests/Batch*` into `Tests/PureTests/`).
   - Add a real 3-assembly isolated verification test or script check (`Build/Test-ThreeDllCodecIsolation.ps1` invoked or verified during this batch!) that compiles Core, World, and Colony into 3 SEPARATE DLLs via `Build-1.7.ps1` and verifies `RimWorldAdapterContracts.ValidateCodec` works across all 3 separate DLLs (proving BUG-001 is truly dead!).

2. **BUG-026 [P1]** (`Tests/PureTests/FullModPackLintTests.cs` & `*XmlExporterTests.cs`):
   - Fix `Source/World/FullModPackLintModel.cs` (if anything remained unlinked after fix02/fix03/fix06) so `FullModPackLinter.AuditStandard()` genuinely returns `Passed == true` with 0 violations!
   - Flip `Tests/PureTests/FullModPackLintTests.cs` from `PureAssert.IsFalse(report.Passed)` to **`PureAssert.IsTrue(report.Passed)`** with `PureAssert.AreEqual(0, report.Violations.Count)`!
   - Strengthen XML exporter tests with strict RimWorld 1.7 structural assertions:
     - Regex `^[A-Za-z0-9_]+$` on EVERY `<defName>`
     - Zero non-existent parent names (`FactionBase`, `FestivalBase`, `Settlement`, `BaseHuman`)
     - Zero non-existent tags (`expandingIconDrawSize`)
     - Mandatory `<iconPath>` on every GeneDef/XenotypeDef, `<lifeStages>` on every PawnKindDef, `<graphicData>` on every ThingDef, emitted `<GeneCategoryDef>` matching every `<displayCategory>`!
"@
    }
)

foreach ($f in $fixes) {
    $id = $f.id
    $prompt = @"
You are executing Bugfix Batch $($id.ToUpperInvariant()) for the RimWorld 1.7.5033 MOD "Inheritance Sphere" (C:\Inheritance), fixing real defects discovered by Web Gemini independent audit.
$header

$($f.body)

VERIFICATION REQUIRED BEFORE FINISHING:
1. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1`` -> ALL PASS (0 failed).
2. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175033-$id-verify`` -> 0 warnings / 0 errors across all 6 targets.
3. Report every BUG-ID fixed and the exact before/after verification results.
"@
    Set-Content -LiteralPath (Join-Path $sprintDir "prompt-$id.txt") -Value $prompt -Encoding UTF8
}

Write-Output ("Generated {0} Web-Gemini P0/P1/P2 bugfix batch prompts (fix01..fix07) in {1}" -f $fixes.Count, $sprintDir)
