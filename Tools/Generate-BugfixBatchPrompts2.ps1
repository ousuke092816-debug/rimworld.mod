$ErrorActionPreference = 'Stop'
$sprintDir = 'C:\Inheritance\work\codex-sprint-20261210'
New-Item -ItemType Directory -Path $sprintDir -Force | Out-Null

$header = @"
Language / Compiler target: C# 5 (/langversion:5) via fixed csc.exe (Build/Build-1.7.ps1, fixed 30 refs — use System.Xml ONLY, NO System.Xml.Linq!).
Installed RimWorld target: Steam RimWorld 1.7.5036 rev31 (WaylithCLR / .NET 10.0).
AUTHORITATIVE TIER-1 SPEC: Read `Docs\NativeWiringPlan175033.md` first — it defines the exact approved Tier-1 specifications for this fix batch.
STRICT RULES:
1. DO NOT modify any existing 39 legacy product files (`CoreMod.cs`, `WorldMod.cs`, `ColonyMod.cs`, etc.), `Mods/`, `Tests/*Smoke/`, or `Build/Build-1.7.ps1`.
2. Must compile cleanly with 0 warnings / 0 errors in C# 5 (/langversion:5 — no nameof, no `$"", no ?., no => expression-bodied members, no out var, no pattern matching).
3. Anomaly DLC is STRICTLY EXCLUDED everywhere. Target DLCs: Royalty / Ideology / Biotech / Odyssey.
4. Canonical JA terminology: starmound=星墓, irontree=鉄樹, forge=炉, whitecrown=白冠, tidering=潮環, skymark=空標, ReductionSwarm=還元群, InheritanceSphere=継承圏.
"@

$fix08 = @"
You are executing Tier-1 Approved Bugfix Batch FIX08 for the RimWorld 1.7 MOD "Inheritance Sphere" (C:\Inheritance).
$header

GOAL: Close BUG-009 (60 Cultural ThingDefs complete RimWorld 1.7 schema) AND implement the zero-circular-dependency 3-DLL Cross-Mod Bridge Hub (`Source\Core\RimWorld17CrossModBridgeHub.cs`) per `Docs\NativeWiringPlan175033.md` §2.1 & §3.1!

TASKS:
1. **3-DLL Cross-Mod Bridge Hub (`Source\Core\RimWorld17CrossModBridgeHub.cs`)**:
   - Create pure C# 5 `Source\Core\RimWorld17CrossModBridgeHub.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
   - Provide thread-safe/clean static registration slots so `Core`, `World`, and `Colony` NEVER need circular DLL references:
     - `Func<DlcEnvironmentSnapshot> DlcSnapshotProvider` (with safe helper `GetCurrentDlcSnapshot()` defaulting to all-false snapshot if unregistered).
     - `Func<bool> HarActiveProvider` (with safe helper `IsHarActive()` defaulting to `false`).
     - `Func<RoutingDashboard, bool> OpenDashboardHandler` (with safe helper `OpenDashboard(RoutingDashboard)`).
     - `Func<object> ColonyDashboardWindowFactory` (with safe helper `CreateColonyDashboardWindow()`).
     - `ResetForTests()` method to clear all slots deterministically in unit tests.
   - Register `Source\Core\RimWorld17CrossModBridgeHub.cs` in `Build\Run-PureTests.ps1`.

2. **BUG-009 [P0] Full RimWorld 1.7 ThingDef Schema (`Source\Core\CultureContentCatalogueModel.cs` — `ExportThingDefsXml`)**:
   - Upgrade all 60 `<ThingDef>` entries per `Docs\NativeWiringPlan175033.md` §3.1 so RimWorld 1.7 `ThingDef.ConfigErrors()` passes cleanly with ZERO missing parent/category/graphic/combat/apparel nodes:
     - **Architecture (24 items)**: `ParentName="BuildingBase"`, `<altitudeLayer>Building</altitudeLayer>`, `<passability>` (`Impassable` + `<fillPercent>1</fillPercent>` for walls/barriers/fences, `PassThroughOnly` for others), `<designationCategory>Structure</designationCategory>`, `<size>(1,1)</size>`, `<constructEffect>ConstructMetal</constructEffect>` (or `ConstructWood` for wood costs), valid `<graphicData>` with verified vanilla RimWorld 1.7 fallback `<texPath>` (matching `ArtTextureManifestBridgeModel` / `AssetPathFallbackRegistryModel`) and `<graphicClass>Graphic_Single</graphicClass>`.
     - **Weapon (12 items)**: Melee items get `ParentName="BaseMeleeWeapon_Sharp_Quality"` (or `BaseMeleeWeapon_Blunt_Quality` for hammers/mauls) + `<tools>` (at least 2 valid melee tools with `label`, `capacities`, `power`, `cooldownTime`) + `<weaponTags><li>INH_Weapon_<culture></li></weaponTags>`; Ranged items get `ParentName="BaseHumanMakeableGun"` + `<verbs><li><verbClass>Verb_Shoot</verbClass><hasStandardCommand>true</hasStandardCommand><defaultProjectile>Bullet_BoltActionRifle</defaultProjectile><warmupTime>...</warmupTime><range>...</range><soundCast>Shot_BoltActionRifle</soundCast></li></verbs>` + `<tools>` + `<weaponTags>`.
     - **Apparel (12 items)**: `ParentName="ApparelMakeableBase"`, `<apparel>` with valid `<bodyPartGroups>` (`FullHead`/`UpperHead` for helms/hoods/masks/goggles; `Feet` for boots; `Torso`/`Shoulders` for coats/armors/mantles), valid `<layers>` (`Overhead` / `Shell` / `OnSkin`), `<tags><li>INH_Apparel_<culture></li></tags>`, and bounded armor/insulation entries in `<statBases>` (`ArmorRating_Sharp`, `ArmorRating_Blunt`, `Insulation_Cold`, `Insulation_Heat`).
     - **TradeGood (12 items)**: `ParentName="ResourceBase"`, `<stackLimit>75</stackLimit>`, `<thingCategories><li>Manufactured</li></thingCategories>`, valid vanilla fallback `<graphicData>`.
   - Verify all existing tests in `Tests\PureTests\` still pass AND add/update comprehensive tests in `Tests\PureTests\Fix08CrossModAndThingDefsTests.cs` validating ALL 60 ThingDefs (including running `RimWorld17DefCrossReferenceValidator` over the exported XML -> 0 errors!) plus full `RimWorld17CrossModBridgeHub` unit tests.

VERIFICATION REQUIRED BEFORE FINISHING:
1. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1 -Filter Fix08CrossModAndThingDefsTests`` -> ALL PASS.
2. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1 -Filter CultureContent`` -> ALL PASS.
3. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175033-fix08-verify`` -> 0 warnings / 0 errors across all 6 targets.
"@

$fix09 = @"
You are executing Tier-1 Approved Bugfix Batch FIX09 for the RimWorld 1.7 MOD "Inheritance Sphere" (C:\Inheritance).
$header

GOAL: Implement the 3 missing exporters/adapters required to close BUG-023 and BUG-026 per `Docs\NativeWiringPlan175033.md` §3.2!

TASKS:
1. **8 Concrete ScenarioDefs (`Source\Core\ResearchAndScenarioXmlExporter.cs`)**:
   - Add `ExportScenarioDefsXml()` (and matching EN/JA `ExportScenarioKeyedTranslationsXml(bool japanese)`) emitting 8 valid RimWorld 1.7 `<ScenarioDef>` entries (`INH_Scenario_Starmound`, `INH_Scenario_Irontree`, `INH_Scenario_Forge`, `INH_Scenario_Whitecrown`, `INH_Scenario_Tidering`, `INH_Scenario_Skymark`, `INH_Scenario_MixedSphere`, `INH_Scenario_WandererRefugees` — matching the 8 standard starts in `CultureExchangeAndStartsModel.cs`).
   - Use ONLY valid RimWorld 1.7 XML structure (`<ScenarioDef><defName>...<label>...<description>...<scenario><name>...<summary>...<description>...<playerFaction><def>PlayerFaction</def><factionDef>PlayerColony</factionDef></playerFaction><parts>...</parts></scenario></ScenarioDef>`) with verified vanilla `ScenPartDef`s (`ConfigPage_ConfigureStartingPawns`, `PlayerPawnsArriveMethod`, `StartingThing_Defined`). Zero hyphens in defNames, zero Anomaly refs!

2. **36 Concrete RecipeDefs (`Source\Core\CultureThingAndRecipeXmlExporter.cs`)**:
   - Add `ExportRecipeDefsXml()` emitting 36 valid RimWorld 1.7 `<RecipeDef>` entries for all 36 craftable items in `SixCultureContentCatalogue.CreateStandard60()` (12 Weapons + 12 Apparel + 12 TradeGoods; Architecture 24 items are constructed directly as buildings).
   - Each `RecipeDef` has: `<defName>INH_Recipe_<ItemDefName></defName>`, `<label>`, `<description>`, `<jobString>`, `<workAmount>`, `<workSpeedStat>GeneralLaborSpeed</workSpeedStat>`, `<workSkill>Crafting</workSkill>`, `<ingredients>` matching `item.Costs`, `<products><ItemDefName>1</ItemDefName></products>`, `<researchPrerequisite>` matching `item.RequiredResearchId`, and valid vanilla `<recipeUsers>` (`TableMachining` / `FueledSmithy` / `ElectricTailoringBench` / `CraftingSpot`).

3. **Concrete RimWorld 1.7 Cultural IncidentWorker Adapter (`Source\World\RimWorld17CulturalIncidentWorker.cs`)**:
   - Create thin `RimWorld.IncidentWorker` subclass `RimWorld17CulturalIncidentWorker` in `Source\World\RimWorld17CulturalIncidentWorker.cs` (namespace `Inheritance.World`).
   - Safe fail-closed `CanFireNowSub(IncidentParms parms)` and `TryExecuteWorker(IncidentParms parms)` (sends a clean localized letter using `SendStandardLetter` with safe try/catch isolation and optional static callback hook `Action<string, IncidentParms> OnCulturalIncidentFired`).
   - Update `Source\World\FactionAndIncidentXmlExporter.cs` so all 8 cultural `<IncidentDef>` entries specify `<workerClass>Inheritance.World.RimWorld17CulturalIncidentWorker</workerClass>` (replacing the vanilla quest placeholder!).

4. **Tests (`Tests\PureTests\Fix09ScenarioRecipeIncidentTests.cs`)**:
   - Verify all 8 ScenarioDefs, all 36 RecipeDefs (checking every `<products>` target exists in the 60 ThingDefs and every `<researchPrerequisite>` exists in `ExportResearchDefsXml()`!), all 8 IncidentDefs referencing `Inheritance.World.RimWorld17CulturalIncidentWorker`, EN/JA parity, and zero Anomaly leakage.

VERIFICATION REQUIRED BEFORE FINISHING:
1. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1 -Filter Fix09ScenarioRecipeIncidentTests`` -> ALL PASS.
2. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1 -Filter FactionAndIncident`` -> ALL PASS.
3. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175033-fix09-verify`` -> 0 warnings / 0 errors across all 6 targets.
"@

$fix10 = @"
You are executing Tier-1 Approved Bugfix Batch FIX10 for the RimWorld 1.7 MOD "Inheritance Sphere" (C:\Inheritance).
$header

GOAL: Close the remaining 4 violations in `FullModPackLintModel.cs` (BUG-026 & BUG-023 final offline closure) so `FullModPackLinter.AuditStandard().Passed == true` with ZERO violations, and make `Build\Export-ContentPacks.ps1` exit 0 cleanly!

TASKS:
1. **Update `Source\World\FullModPackLintModel.cs`**:
   - Add the newly implemented exports into `AuditStandard()`:
     - `ResearchAndScenarioXmlExporter.ExportScenarioDefsXml()` + EN/JA scenario translations
     - `CultureThingAndRecipeXmlExporter.ExportRecipeDefsXml()`
   - Cross-check all internal references (`ResearchProjectDef/prerequisites`, `ResearchProjectDef/tab`, `RecipeDef/researchPrerequisite`, `RecipeDef/products/*`, `PawnKindDef/defaultFactionDef`, `PreceptDef/associatedMemes/li`, `GeneDef/displayCategory`, `ThingDef/@ParentName`).
   - Validate external vanilla RimWorld 1.7 + target 4 DLC references against an explicit curated whitelist (sharing or aligning with `RimWorld17DefCrossReferenceValidator`) — fail closed ONLY if an unrecognized/invalid external reference or Anomaly reference appears!
   - Remove the 4 old hardcoded `errors.Add("Missing required eight ScenarioDefs...")` / `"Missing RecipeDefs..."` / `"IncidentDefs require..."` / `"Reference coverage incomplete..."` stubs now that all 4 are genuinely implemented and verified!
   - Keep the honest XML comment / separation noting that offline lint passes XML/schema/reference checks while native Steam in-game loading remains a separate gate.

2. **Update `Tests\PureTests\FullModPackLintTests.cs`**:
   - Flip the expectation from `PureAssert.IsFalse(report.Passed)` to **`PureAssert.IsTrue(report.Passed)`** and **`PureAssert.AreEqual(0, report.Violations.Count)`**!
   - Add negative regression tests proving the linter still catches missing ScenarioDefs, dangling RecipeDef references, duplicate defNames, and Anomaly leakage!

3. **Update `Build\Export-ContentPacks.ps1`**:
   - Ensure `Export-ContentPacks.ps1` writes the new `ScenarioDefs` and `RecipeDefs` XMLs into the output directory (`work\generated-packs-175033\`, NEVER touching `Mods\`) and exits `0` when `FullModPackLinter.AuditStandard().Passed == true` (still exiting non-zero if any violation appears!).
   - Run `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Export-ContentPacks.ps1 -OutputDir C:\Inheritance\work\generated-packs-175033` and verify exit code `0`!

VERIFICATION REQUIRED BEFORE FINISHING:
1. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1`` (FULL unfiltered run!) -> ALL PASS (0 failed).
2. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175033-fix10-verify`` -> 0 warnings / 0 errors across all 6 targets.
3. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Test-ThreeDllCodecIsolation.ps1`` -> ALL 5 CODECS PASS.
4. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Export-ContentPacks.ps1 -OutputDir C:\Inheritance\work\generated-packs-175033`` -> exit 0!
"@

$fix11 = @"
You are executing Tier-1 Approved Bugfix Batch FIX11 for the RimWorld 1.7 MOD "Inheritance Sphere" (C:\Inheritance).
$header

GOAL: Fix all 5 real RimWorld 1.7.5036 XML bugs (TIER1-BUG-A through TIER1-BUG-E) uncovered by the Tier 1 Deep Audit (`Docs\Tier1XmlAudit100to128.md`) BEFORE native Steam launch!

TASKS (Read `Docs\Tier1XmlAudit100to128.md` and verify exact field/tag names against the installed `C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Data\` XMLs where needed!):
1. **TIER1-BUG-A [P0] (`Source\World\CultureTraderKindXmlExporter.cs`)**:
   - Remove the invalid `orbitalTraderKinds` patch from `ExportFactionPatchesXml()` (RimWorld `FactionDef` has `caravanTraderKinds` and `baseTraderKinds`, NOT `orbitalTraderKinds`; orbital traders register via `TraderKindDef.orbital = true`). Keep all 18 `TraderKindDef`s and the 12 valid `caravanTraderKinds`/`baseTraderKinds` patches. Update `Tests\PureTests\CultureTraderKindXmlExporterTests.cs` accordingly.
2. **TIER1-BUG-B [P0] (`Source\Core\CultureHairAndBeardStyleXmlExporter.cs`)**:
   - Add `MayRequire="Ludeon.RimWorld.Ideology"` to every `<Operation>` in `ExportMemePatchesXml()` so Ideology-off installs never fail XPath!
   - Check the exact Buddhist body tattoo tag spelling in installed RimWorld 1.7.5036 `Data\Ideology\Defs\StyleItemDefs\` (`TattoBodyBuddhist` vs `TattooBodyBuddhist`) and match the exact vanilla tag string! Update `Tests\PureTests\CultureHairAndBeardStyleXmlExporterTests.cs` accordingly.
3. **TIER1-BUG-C [P0] (`Source\Core\CultureNeedAndJoyXmlExporter.cs`)**:
   - Check installed RimWorld 1.7.5036 `Data\Core\Defs\Misc\RoomRoleDefs\` for exact `RoomRoleDef` `<workerClass>` convention (remove nonexistent `RoomRoleWorker_None`; omit `<workerClass>` or use verified vanilla `RoomRoleWorker` subclass!). Update `Tests\PureTests\CultureNeedAndJoyXmlExporterTests.cs` accordingly.
4. **TIER1-BUG-D [P1] (`Source\Core\RimWorld17DefCrossReferenceValidator.cs`)**:
   - Upgrade `VanillaParents` to a type-aware whitelist (`ThingDef`: `BuildingBase`, `BasePawn`, `ResourceBase`, `ApparelMakeableBase`, `BaseMeleeWeapon_Sharp_Quality`, `BaseMeleeWeapon_Blunt_Quality`, `BaseHumanMakeableGun`; `FactionDef`: `OutlanderFactionBase`; `PawnKindDef`: `InsectKindBase`; plus verified `WorldObjectDef` parents) so auditing ALL exporters together yields 0 false-positive `UNKNOWN_PARENT` errors!
5. **TIER1-BUG-E [P1] (`Source\World\OdysseyOrbitalSiteHookModel.cs`)**:
   - Verify whether `SpaceBase` and `StaticWorldObjectBase` actually exist in installed RimWorld 1.7.5036 `Data\Core\Defs` / `Data\Odyssey\Defs`. Replace any nonexistent `ParentName` with a verified installed parent OR a self-contained abstract base `INH_OrbitalRelayWorldObjectBase` / `INH_SurfaceRelayWorldObjectBase` so 0 XML inheritance errors can ever occur! Update `Tests\PureTests\OdysseyOrbitalSiteHookTests.cs` accordingly.

VERIFICATION REQUIRED BEFORE FINISHING:
1. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1`` -> ALL PASS (0 failed).
2. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175033-fix11-verify`` -> 0 warnings / 0 errors across all 6 targets.
"@

$fix12 = @"
You are executing Tier-1 Approved Bugfix Batch FIX12 for the RimWorld 1.7 MOD "Inheritance Sphere" (C:\Inheritance).
$header

GOAL: Fix all remaining runtime-safety, DLC-wiring, terminology-drift, and QuestScriptDef bugs (TIER1-BUG-F, G, I, J, K) uncovered by the Tier 1 Full Codebase Audit (`Docs\Tier1FullCodebaseAudit20261213.md`)!

TASKS:
1. **TIER1-BUG-F [P1] (`Source\World\RimWorld17WorldAdapters.cs` — `RimWorld17WorldCampaignScribeBridge.ExposeData`)**:
   - In `Scribe.mode == LoadSaveMode.Saving`, NEVER throw `InvalidOperationException` when `IsFaulted || Campaign == null` (throwing inside `ExposeData()` aborts and corrupts RimWorld's entire save pipeline!). Instead log an error via `Log.Error(...)` and preserve the last known `snapshotXml` (or `null`) cleanly, matching `RimWorld17InheritanceRuntimeHost`'s fault-safe pattern.
2. **TIER1-BUG-G [P1] (`Source\Core\RimWorld17PurePortAdapters.cs`, `Source\World\RimWorld17InheritanceRuntimeHost.cs`, `Source\World\RimWorld17WorldAdapters.cs`)**:
   - Update `RimWorld17DlcDetector.TryCapture(out DlcEnvironmentSnapshot)` to also expose/detect HAR (`ModsConfig.IsActive("erdelf.HumanoidAlienRaces")`) or helper `TryCaptureHarActive()`.
   - Update `RimWorld17InheritanceRuntimeHost` (lines 35, 60, 81) and `RimWorld17WorldCampaignScribeBridge` (lines 27, 38) so when `RimWorld17CrossModBridgeHub.DlcSnapshotProvider != null`, they call `VerifyCampaignConsistency(RimWorld17CrossModBridgeHub.GetCurrentDlcSnapshot(), RimWorld17CrossModBridgeHub.IsHarActive())` instead of the all-4-DLCs+HAR parameterless overload! (Keep clean backward compatibility for unit tests when `DlcSnapshotProvider == null`.)
3. **TIER1-BUG-I & TIER1-BUG-J [P1/P2] (Canonical Japanese Terminology Lock)**:
   - `Source\World\CulturalQuestCatalogExporter.cs` L38, 40, 43, 47-49: fix `星塚` -> `星墓`, `鍛冶` -> `炉`, `天標` -> `空標`, `還元群体` -> `還元群`.
   - `Source\World\SwarmCountermeasureResearchModel.cs` L150: fix `リダクション群体` -> `還元群`.
   - `Source\World\FactionAndIncidentXmlExporter.cs` L87: fix `還元群体` -> `還元群`.
   - Update any affected assertions in `Tests\PureTests\CulturalQuestCatalogExporterTests.cs`, `SwarmCountermeasureResearchTests.cs`, `FactionAndIncidentXmlExporterTests.cs`!
4. **TIER1-BUG-K [P1] (`Source\World\CulturalQuestCatalogExporter.cs` — `ExportQuestScriptDefs`)**:
   - Check installed RimWorld 1.7.5036 `Data\Core\Defs\QuestScriptDefs\` and ensure every exported `<QuestScriptDef>` includes valid `<questNameRules><rulesStrings><li>questName->...</li></rulesStrings></questNameRules>`, `<questDescriptionRules><rulesStrings><li>questDescription->...</li></rulesStrings></questDescriptionRules>`, and a valid non-empty `<root>` node so `QuestScriptDef.ConfigErrors()` reports 0 errors on startup!
5. **TIER1-BUG-M [P1] (`Source\World\InheritanceCampaignFacade.cs`)**:
   - Add `ResolveFaction(string faction, EncounterChannel channel, DlcEnvironmentSnapshot environment)` overload (mapping `environment.ActiveSupportedDlcs` to lowercase DLC strings instead of hardcoding all 4 DLCs!) and optional `DlcEnvironmentSnapshot environment = null, bool harAvailable = false` parameters on `CampaignSnapshotXmlCodec.Serialize` / `Deserialize` (preserving existing 1-arg overloads for backward compatibility) so partial-DLC runtimes serialize/deserialize cleanly without requiring all 4 DLCs + HAR!
6. **Full Static Gate Verification**:
   - Run `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Export-ContentPacks.ps1 -OutputDir C:\Inheritance\work\generated-packs-175033` (re-export fresh XMLs replacing any stale pre-fix files!).
   - Run `powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Audit-RimWorld17StaticGate.ps1` -> verify **P0=0, P1=0, P2=0**!

VERIFICATION REQUIRED BEFORE FINISHING:
1. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1`` -> ALL PASS (0 failed).
2. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir C:\Inheritance\work\build-175033-fix12-verify`` -> 0 warnings / 0 errors across all 6 targets.
3. Run ``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Audit-RimWorld17StaticGate.ps1`` -> P0=0, P1=0, P2=0!
"@

Set-Content -LiteralPath (Join-Path $sprintDir 'prompt-fix08.txt') -Value $fix08 -Encoding UTF8
Set-Content -LiteralPath (Join-Path $sprintDir 'prompt-fix09.txt') -Value $fix09 -Encoding UTF8
Set-Content -LiteralPath (Join-Path $sprintDir 'prompt-fix10.txt') -Value $fix10 -Encoding UTF8
Set-Content -LiteralPath (Join-Path $sprintDir 'prompt-fix11.txt') -Value $fix11 -Encoding UTF8
Set-Content -LiteralPath (Join-Path $sprintDir 'prompt-fix12.txt') -Value $fix12 -Encoding UTF8

Write-Output "Generated 5 Tier-1 follow-up bugfix prompts (fix08..fix12) in $sprintDir"
