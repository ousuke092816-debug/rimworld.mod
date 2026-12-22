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
        id='65'; dir='Source\World'; model='WorldRouteEncounterModel.cs'; test='WorldRouteEncounterTests.cs'
        a=@"
SPECIFICATION (Batch 65A — P05/P06 World-Map Trade/Envoy Route Passage, Border Toll & Encounter Resolution Model):
Create pure C# 5 `Source\World\WorldRouteEncounterModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model multi-hop tile routes across the six nations' territories and contested Swarm borderlands:
- Border transit rules (allied free passage, neutral tariff toll, hostile ambush risk, occupied territory bypass warning)
- Deterministic seeded encounter table (friendly patrol, merchant swap, toll checkpoint, weather delay, Swarm skirmish — ZERO Anomaly encounters!)
- Safe idempotent leg resolution (`causeKey`), strict silver/cargo conservation, and `WorldRouteEncounterXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\WorldRouteEncounterTests.cs` and register `Source\World\WorldRouteEncounterModel.cs` in `Build\Run-PureTests.ps1`.
Test all border stance rules, toll silver conservation, seeded encounter determinism, Swarm vs peaceful legs, idempotent replay, zero Anomaly encounters, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='66'; dir='Source\Core'; model='CultureSupplyChainModel.cs'; test='CultureSupplyChainTests.cs'
        a=@"
SPECIFICATION (Batch 66A — P09 Six-Culture Raw-to-Finished Supply Chain DAG & Bottleneck Analyzer):
Create pure C# 5 `Source\Core\CultureSupplyChainModel.cs` (namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency).
Read `Source\Core\CultureContentCatalogueModel.cs` first.
Model the multi-stage production chains (raw resources -> intermediate components -> all 60 cultural end-products) across all 6 cultures:
- Strict DAG verification (zero recipe cycles, zero negative/zero yields, zero missing upstream inputs)
- Multi-day net production/consumption balance calculator detecting input bottlenecks and surplus exports without creating items out of thin air
- Strict `CultureSupplyChainXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CultureSupplyChainTests.cs` and register `Source\Core\CultureSupplyChainModel.cs` in `Build\Run-PureTests.ps1`.
Test all 60 items' supply chains, DAG cycle rejection, exact mass/count conservation, bottleneck detection, surplus export limits, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='67'; dir='Source\Colony'; model='ResidentSkillAssignmentModel.cs'; test='ResidentSkillAssignmentTests.cs'
        a=@"
SPECIFICATION (Batch 67A — P04 Delegated Resident Skill-Matched Assignment & Health-Gated Work Scheduler):
Create pure C# 5 `Source\Colony\ResidentSkillAssignmentModel.cs` (namespace `Inheritance.Colony`, ZERO Verse/RimWorld/UnityEngine dependency).
Model deterministic worker-to-role assignment across delegated site specializations (Farming, Mining, Crafting, Medical, Trading, Guarding):
- Preserves original resident skill values and passions read-only (NEVER resets or overwrites original skills!)
- Enforces health/starvation safety gate (starving, injured, or deceased residents are strictly excluded from labor assignment!)
- Computes deterministic shift throughput, flags understaffed critical roles (especially Medical/Guard), and exports strict `ResidentSkillAssignmentXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\ResidentSkillAssignmentTests.cs` and register `Source\Colony\ResidentSkillAssignmentModel.cs` in `Build\Run-PureTests.ps1`.
Test skill-matched assignment determinism, strict health/starvation/death exclusion, original skill immutability, understaffed role alerts, idempotent shift snapshots, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='68'; dir='Source\World'; model='CampaignVictoryArcModel.cs'; test='CampaignVictoryArcTests.cs'
        a=@"
SPECIFICATION (Batch 68A — P08/P10 Four-Path Campaign Victory Arc & Milestone Progression Model):
Create pure C# 5 `Source\World\CampaignVictoryArcModel.cs` (namespace `Inheritance.World`, ZERO Verse/RimWorld/UnityEngine dependency).
Model 4 distinct long-term campaign victory paths (strictly Anomaly-free):
1. `SixNationCoalitionUnity` (all 6 nations allied/peaceful + coalition council consensus)
2. `ReductionSwarmPurification` (Swarm frontline fully purified & containment achieved)
3. `GrandInheritanceArchive` (all 6 cultural technologies exchanged + relics/research milestones achieved)
4. `ProsperousSphereMetropolis` (direct cities + delegated network thriving at Tier 4 with sustained stability)
Track staged prerequisites, prevent premature/forged victory claims, generate EN/JA epilogue summary cards, and provide strict `CampaignVictoryXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`, SHA-256 `StateDigest`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\CampaignVictoryArcTests.cs` and register `Source\World\CampaignVictoryArcModel.cs` in `Build\Run-PureTests.ps1`.
Test all 4 victory paths, partial progress tracking, anti-forgery prerequisite enforcement, EN/JA epilogue parity, idempotent completion records, and 20+ XML round-trip & tamper rejections.
"@
    },
    @{
        id='69'; dir='Source\Core'; model='DeveloperDebugActionContract.cs'; test='DeveloperDebugActionContractTests.cs'
        a=@"
SPECIFICATION (Batch 69A — QA Debug Action Pure Contract + Thin RimWorld 1.7 Safe Debug/QA Bridge):
Create TWO new files (DO NOT add the RimWorld-dependent bridge to Run-PureTests.ps1!):
1. `Source\Core\DeveloperDebugActionContract.cs` (100% pure C# 5, namespace `Inheritance.Core`, ZERO Verse/RimWorld/UnityEngine dependency):
   - Safe QA inspection/diagnostic action registry (DumpPreLaunchAuditSummary, DumpDlcAndAnomalyGuardStatus, DumpConservationAuditSummary, DumpDiagnosticsPrivacySafeReport) strictly marked `ReadOnly = true` by default — forbids mutating live production saves or forging NativePass flags!
   - Deterministic execution log with SHA-256 audit trail & `DebugActionContractXmlCodec` (`System.Xml`, `DtdProcessing.Prohibit`).
2. `Source\Core\RimWorld17DebugActionsBridge.cs` (thin RimWorld 1.7.5033 bridge in `Inheritance.Core` invoking read-only QA diagnostic logging via `Verse.Log.Message` safely without mutating saves, compiling with 0 warnings in `Build/Build-1.7.ps1`).
"@
        b=@"
Implement 100+ fast pure C# 5 tests (`public static void Register(TestSuiteRunner runner)`) in `Tests\PureTests\DeveloperDebugActionContractTests.cs` and register `Source\Core\DeveloperDebugActionContract.cs` (NOT `RimWorld17DebugActionsBridge.cs`) in `Build\Run-PureTests.ps1`.
Test read-only safety enforcement, rejection of save-mutating or NativePass-forging actions, EN/JA action labels, audit trail determinism, and 20+ XML round-trip & tamper rejections.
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

Write-Output ("Generated {0} mega-batch v3 prompt files (65a..69b) in {1}" -f ($specs.Count * 2), $sprintDir)
