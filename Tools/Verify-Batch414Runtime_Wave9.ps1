param([string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-414b')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root 'work\codex-sprint-20261218-wave9'
$bridge = Join-Path $root 'Source\Colony\RimWorld17DelegatedQuotaRuntimeBridge.cs'
$model = Join-Path $root 'Source\Colony\DelegatedColonyQuotaAndCrisisModel.cs'
$source = [IO.File]::ReadAllText($bridge)
$pure = [IO.File]::ReadAllText($model)
$results = New-Object 'System.Collections.Generic.List[string]'
$failures = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $state = 'PASS' } else { $state = 'FAIL'; $script:failures++ }
    $script:results.Add("- ${state}: ${name} -- ${detail}")
}
Check 'Bridge: System.Xml.Linq' ($source -notmatch 'System\.Xml\.Linq') 'literal scan'
Check 'Bridge: Anomaly' ($source -notmatch '(?i)anomaly') 'literal scan; model rejects unsupported DLC by allowlist'
Check 'Bridge: simplified Chinese' ($source -notmatch '[\u4e00-\u9fff]') 'no CJK ideographs in bridge; not a general language detector'
Check 'Bridge: DLC APIs' ($source -notmatch '(?i)ModsConfig|Royalty|Ideology|Biotech|Odyssey|Anomaly') 'no named DLC API tokens in bridge; static scan only'
Check 'Null guards' (($source -match 'values == null') -and ($source -match 'model == null') -and ($source -match 'snapshots == null') -and ($source -match 'Find.World == null') -and ($source -match 'Find.TickManager == null')) 'source checks; no runtime execution'
Check 'XML reader settings' (($pure -match 'DtdProcessing\s*=\s*DtdProcessing\.Prohibit') -and ($pure -match 'XmlResolver\s*=\s*null') -and ($pure -notmatch 'System\.Xml\.Linq')) 'pure model source'
$key = 'INH_DelQuota_Snapshots'
$hits = @(Get-ChildItem (Join-Path $root 'Source') -Filter '*.cs' -Recurse | Select-String -SimpleMatch -Pattern ('"' + $key + '"'))
Check 'Scribe key uniqueness' ($hits.Count -eq 1 -and $hits[0].Path -eq $bridge) "exact literal key across Source: $($hits.Count) occurrence(s); other keys not audited"
$directions = @(@('Core','Inheritance\.(World|Colony)'), @('Colony','Inheritance\.World'), @('World','Inheritance\.Colony'))
foreach ($d in $directions) {
    $matches = @(Get-ChildItem (Join-Path $root ('Source\' + $d[0])) -Filter '*.cs' -Recurse | Select-String -CaseSensitive -Pattern ('^\s*(using\s+|extern\s+alias\s+)' + $d[1]))
    Check ("Dependency source imports: " + $d[0]) ($matches.Count -eq 0) ("matching using directives: " + $matches.Count + '; DLL references checked separately')
}
foreach ($pair in @(@('Inheritance.Core.dll','Inheritance.World|Inheritance.Colony'),@('Inheritance.World.dll','Inheritance.Colony'),@('Inheritance.Colony.dll','Inheritance.World'))) {
    $path = Join-Path $OutputDir $pair[0]
    try { $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($path); $bad = @($assembly.GetReferencedAssemblies() | Where-Object { $_.Name -match ('^(' + $pair[1].Replace('.','\.') + ')$') }); Check ("DLL dependency: " + $pair[0]) ($bad.Count -eq 0) "forbidden assembly references: $($bad.Count)" } catch { Check ("DLL dependency: " + $pair[0]) $false $_.Exception.Message }
}
$probe = Join-Path $work '414b-contract-probe.cs'
@'
using System.Collections.Generic;
using Inheritance.Colony;
class ContractProbe {
    static void Check(RimWorld17DelegatedQuotaRuntimeBridge b, DelegatedColonyQuotaAndCrisisModel m, IEnumerable<string> s) {
        RimWorld17DelegatedQuotaRuntimeBridge.ValidateSnapshots(s);
        m = RimWorld17DelegatedQuotaRuntimeBridge.Synchronize(m, 0);
        m = RimWorld17DelegatedQuotaRuntimeBridge.RecordDelivery(m, "id", 1, 0);
        m = b.Get("id"); b.Put(m); m = b.Deliver("id", "id", 1);
        b.ExposeData(); b.WorldComponentTick(); b = RimWorld17DelegatedQuotaRuntimeBridge.Current;
    }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$build = [IO.File]::ReadAllText((Join-Path $root 'Build\Build-1.7.ps1'))
$block = [regex]::Match($build, '(?s)\$referenceNames\s*=\s*@\((.*?)\)').Groups[1].Value
$refs = @([regex]::Matches($block, "'([^']+\.dll)'") | ForEach-Object { '/reference:' + (Join-Path $game $_.Groups[1].Value) })
$refs += '/reference:' + (Join-Path $OutputDir 'Inheritance.Colony.dll')
$refs += '/reference:' + (Join-Path $OutputDir 'Inheritance.Core.dll')
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$diagnostics = @(& $compiler /nologo /noconfig /nostdlib+ /target:library /langversion:5 /warnaserror+ ('/out:' + (Join-Path $work '414b-contract-probe.dll')) $refs $probe 2>&1 | ForEach-Object { $_.ToString() })
$code = $LASTEXITCODE
Check 'Compiled DLL public contract' ($code -eq 0 -and $diagnostics.Count -eq 0) ("C# 5 warnaserror probe; exit=$code; diagnostics=" + ($diagnostics -join ' | '))
$report = @('# Batch 414b verification', '', 'Scope: bridge and its pure model; dependency scans cover Source and built assemblies.', '', "Built DLL SHA256: $((Get-FileHash (Join-Path $OutputDir 'Inheritance.Colony.dll') -Algorithm SHA256).Hash)", '') + $results + @('', 'Limitations: Static checks are not exhaustive semantic analysis. No actual 0-DLC game run, Scribe save/load, Anomaly input test, or automatic gameplay integration test was performed. Probe verifies callable signatures and type resolution, not runtime behavior. Build-1.7.ps1 uses /langversion:5; warnings are checked separately from its output.', '', 'Dedicated build observed: RimWorld 1.7.5041 rev1065, Core/World/Colony succeeded, no warnings or errors. The build script does not set /warnaserror+; the separate contract probe does.', '', "Failures: $failures")
$report | Set-Content -LiteralPath (Join-Path $work '414b-Verification.md') -Encoding UTF8
$results | ForEach-Object { Write-Output $_ }
if ($failures -ne 0) { exit 1 }
