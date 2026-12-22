param([string]$Root = 'C:\Inheritance')
$ErrorActionPreference = 'Stop'
$out = Join-Path $Root 'work\codex-sprint-20261218-wave9'
$build = Join-Path $Root 'work\build-codex-w9\b-417b'
New-Item -ItemType Directory -Force $out | Out-Null
$report = New-Object 'System.Collections.Generic.List[string]'
$report.Add('# Batch 417b verification')
$failed = $false
function Record([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $state = 'PASS' } else { $state = 'FAIL'; $script:failed = $true }
    $script:report.Add(('- {0}: {1} — {2}' -f $name, $state, $detail))
}
$src = Join-Path $Root 'Source\Colony\RimWorld17PrisonerParoleRuntimeBridge.cs'
$model = Join-Path $Root 'Source\Colony\PrisonerParoleAndRansomOfferModel.cs'
$s = [IO.File]::ReadAllText($src)
$m = [IO.File]::ReadAllText($model)
$log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $Root 'Build\Build-1.7.ps1') -WithWorld -WithColony -OutputDir $build 2>&1 | ForEach-Object { $_.ToString() })
$code = $LASTEXITCODE
if ($code -ne 0 -and (($log -join "`n") -match 'being used by another process|sharing violation|used by another process')) {
    Start-Sleep -Seconds 3
    $log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $Root 'Build\Build-1.7.ps1') -WithWorld -WithColony -OutputDir $build 2>&1 | ForEach-Object { $_.ToString() })
    $code = $LASTEXITCODE
}
$log | Set-Content -Encoding UTF8 (Join-Path $out '417b-build.log')
Record 'Dedicated build' ($code -eq 0 -and ($log -join "`n") -notmatch '(?i)\b(warning|error)\s+[A-Z]+\d+') ('exit=' + $code + '; see 417b-build.log; build uses /langversion:5')
$forbidden = [regex]::Matches($s, '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\bSystem\.Xml\.Linq\b|\bAnomaly\b', 'IgnoreCase')
Record 'Bridge forbidden syntax / Xml.Linq / Anomaly' ($forbidden.Count -eq 0) ('matches=' + $forbidden.Count + '; lexical scan of bridge')
$keys = @([regex]::Matches($s, '"(INH_ParoleRt_[^"]+)"') | ForEach-Object { $_.Groups[1].Value })
$duplicates = @($keys | Group-Object | Where-Object Count -gt 1)
Record 'Scribe keys' ($keys.Count -eq 5 -and $duplicates.Count -eq 0) ('bridge keys=' + $keys.Count + '; duplicate=' + $duplicates.Count + '; per bridge only')
$dlc = [regex]::Matches($s, '\b(ModsConfig|Royalty|Ideology|Biotech|Odyssey|Anomaly)\b', 'IgnoreCase')
Record 'Bridge DLC API scan' ($dlc.Count -eq 0) ('matches=' + $dlc.Count + '; lexical scan, not a live 0-DLC test')
Record 'Null guards' ($s -match 'offer == null' -and $s -match 'prisoner == null' -and $s -match 'faction == null' -and $s -match 'offers == null' -and $s -match 'Find.World == null') 'Guard patterns present; behavior not exercised in game'
Record 'Model XML settings' ($m -match 'DtdProcessing\s*=\s*DtdProcessing\.Prohibit' -and $m -match 'XmlResolver\s*=\s*null') 'Source pattern check'
$dirs = @{ Core = '^\s*using\s+Inheritance\.(World|Colony)\b'; Colony = '^\s*using\s+Inheritance\.World\b'; World = '^\s*using\s+Inheritance\.Colony\b' }
foreach ($dir in $dirs.Keys) {
    $hits = @(Get-ChildItem (Join-Path $Root ('Source\' + $dir)) -Filter '*.cs' -File | Select-String -Pattern $dirs[$dir])
    Record ($dir + ' dependency source scan') ($hits.Count -eq 0) ('matches=' + $hits.Count + '; textual namespace scan')
}
$probe = Join-Path $out '417b-contract-probe.cs'
@'
using System.Collections.Generic;
using Inheritance.Colony;
using RimWorld;
using Verse;
public static class ContractProbe {
    public static void Check(RimWorld17PrisonerParoleRuntimeBridge b, Pawn p, Faction f, IEnumerable<string> d) {
        PrisonerParoleAndRansomOfferModel m = RimWorld17PrisonerParoleRuntimeBridge.Assess("p", "f", 1, 1, 1, 1, 1, 1, true, d);
        bool a = RimWorld17PrisonerParoleRuntimeBridge.Accepted(m, 1);
        ParoleRuntimeOffer o = b.CreateOffer(p, f, 1, 1, 1, 1, 1, true, d);
        a = b.ResolveOffer(o, 1);
        if (a) o.ExposeData();
    }
}
'@ | Set-Content -Encoding UTF8 $probe
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$refNames = @('System.Private.CoreLib.dll','System.Runtime.dll','System.Collections.dll','Assembly-CSharp.dll','UnityStubs.dll')
$refs = @($refNames | ForEach-Object { '/reference:' + (Join-Path $game $_) }) + @(('/reference:' + (Join-Path $build 'Inheritance.Colony.dll')), ('/reference:' + (Join-Path $build 'Inheritance.Core.dll')))
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$args = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+',('/out:' + (Join-Path $out '417b-contract-probe.dll'))) + $refs + @($probe)
$diag = @(& $compiler @args 2>&1 | ForEach-Object { $_.ToString() }); $probeExit = $LASTEXITCODE
$diag | Set-Content -Encoding UTF8 (Join-Path $out '417b-probe.log')
Record 'Compiled public API contract' ($probeExit -eq 0) ('exit=' + $probeExit + '; probe links built DLL and model; see 417b-probe.log')
$report.Add('')
$report.Add('- NOT VERIFIED: Simplified Chinese absence; no language classifier or character inventory was applied.')
$report.Add('- NOT VERIFIED: Runtime 0-DLC behavior, Anomaly rejection, global Scribe collisions, and complete binary dependency graph.')
$report.Add('Scope: source scans are heuristic and cannot prove absence of all simplified Chinese, all dependency violations, or all unsafe DLC calls. Runtime, save/reload, Anomaly rejection, and 1.7.5037 compatibility were not tested. Build output is checked for warnings; the project build does not enable /warnaserror+.')
$report.Add('Usage limits tool unavailable; no usage delta inferred.')
$report | Set-Content -Encoding UTF8 (Join-Path $out '417b-Verification.md')
$report | ForEach-Object { Write-Output $_ }
if ($failed) { exit 1 }
exit 2 # Incomplete coverage must not be reported as a full pass.
