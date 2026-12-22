$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261218-wave9'
$build = Join-Path $root 'work\build-codex-w9\b-416b'
New-Item -ItemType Directory -Force $out,$build | Out-Null
$lines = New-Object 'System.Collections.Generic.List[string]'
$script:failed = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    $status = 'PASS'; if (-not $ok) { $status = 'FAIL'; $script:failed++ }
    $script:lines.Add("- $status ${name}: $detail")
}
$lines.Add('# Batch 416b verification')
$src = Join-Path $root 'Source\Colony\RimWorld17ColonySpoilageForecastBridge.cs'
$code = [IO.File]::ReadAllText($src)
$log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'Build\Build-1.7.ps1') -WithWorld -WithColony -OutputDir $build 2>&1 | ForEach-Object { $_.ToString() })
$exit = $LASTEXITCODE
if ($exit -ne 0 -and ($log -join "`n") -match '(?i)used by another process|sharing violation|being used by another process') {
    Start-Sleep -Seconds 3
    $log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'Build\Build-1.7.ps1') -WithWorld -WithColony -OutputDir $build 2>&1 | ForEach-Object { $_.ToString() })
    $exit = $LASTEXITCODE
}
[IO.File]::WriteAllLines((Join-Path $out '416b-build.log'),[string[]]$log,(New-Object Text.UTF8Encoding($false)))
$diagnostics = @($log | Where-Object { $_ -match '(?i)\b(warning|error)\s+CS\d+' })
$buildCode = [IO.File]::ReadAllText((Join-Path $root 'Build\Build-1.7.ps1'))
Check 'Dedicated build' ($exit -eq 0 -and $diagnostics.Count -eq 0 -and $buildCode -match '/langversion:5') "exit=$exit; compiler diagnostics=$($diagnostics.Count); 416b-build.log; build does not set warnaserror."
Check 'C# syntax' (-not [regex]::IsMatch($code,'\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\b(?:ValueTuple|Tuple)\s*<')) 'Target scan; compiler enforces C# 5.'
Check 'XML' ($code -notmatch 'System\.Xml\.Linq|XmlReader') 'No LINQ XML or XML reader in target.'
Check 'Anomaly rejection' ($code -match 'ludeon\.rimworld\.anomaly' -and $code -match 'throw new ArgumentException' -and $code -notmatch 'using\s+RimWorld\.Anomaly') 'Explicit package rejection exists; literal mentions are present; runtime rejection not exercised.'
$nonAscii = @($code.ToCharArray() | Where-Object { [int]$_ -gt 127 }).Count
Check 'Simplified Chinese' ($nonAscii -eq 0) "Target non-ASCII characters=$nonAscii."
$key = 'INH_SpoilMap_LastTick'
$hits = @(Get-ChildItem (Join-Path $root 'Source') -Recurse -Filter '*.cs' | Select-String -SimpleMatch $key)
Check 'Scribe key' ($hits.Count -eq 1 -and $code -match 'Scribe_Values\.Look\(ref lastTick,\s*"INH_SpoilMap_LastTick"') "Exact key occurrences in Source=$($hits.Count); dynamic keys not covered."
Check 'DLC API scan' ($code -notmatch '\bModsConfig\b|\b(?:Royalty|Ideology|Biotech|Odyssey)\s*\.') 'No named DLC API detected in target; Base game execution not performed.'
Check 'Null guards' ($code -match 'lots == null' -and $code -match 'map == null' -and $code -match 'pawn == null' -and $code -match 'thing == null' -and $code -match 'bridge == null' -and $code -match 'Find.TickManager == null') 'Selected guards present; not exhaustive.'
$violations = @()
foreach ($pair in @(@('Core','Inheritance\.(World|Colony)'),@('Colony','Inheritance\.World'),@('World','Inheritance\.Colony'))) {
    foreach ($file in (Get-ChildItem (Join-Path $root ('Source\' + $pair[0])) -Filter '*.cs' -File)) {
        if ([regex]::IsMatch([IO.File]::ReadAllText($file.FullName), ('(?m)^[ \t]*(?:using[ \t]+(?:\w+[ \t]*=[ \t]*)?|(?:public|private|internal|protected)[ \t]+[^;=\r\n]*\b)' + $pair[1]))) { $violations += $file.FullName }
    }
}
Check 'Dependency source scan' ($violations.Count -eq 0) "Using/declaration matches=$($violations.Count); aliases and indirect dependencies are not proven."
if ($violations.Count -gt 0) { $lines.Add('  Candidates: ' + ($violations -join '; ')) }
$probe = Join-Path $out '416b-contract-probe.cs'
@'
using System.Collections.Generic;
using Inheritance.Colony;
public static class Batch416ContractProbe {
    public static void Check(RimWorld17ColonySpoilageForecastBridge b, RimWorld17ColonySpoilageForecastAlert a, IEnumerable<StorageForecastLot> lots, IEnumerable<string> dlcs) {
        ColonyStorageAndSpoilageForecastModel m = RimWorld17ColonySpoilageForecastBridge.Calculate(lots, dlcs, 1m, 60, 15, 3);
        m = b.Forecast; m = b.Capture(); b.ExposeData(); b.MapComponentTick();
        a.GetReport(); a.GetLabel(); a.GetExplanation();
        if (m == null) return;
    }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$refs = @('System.Private.CoreLib.dll','System.Runtime.dll','Assembly-CSharp.dll','UnityStubs.dll') | ForEach-Object { '/reference:' + (Join-Path $game $_) }
$refs += '/reference:' + (Join-Path $build 'Inheritance.Colony.dll')
$refs += '/reference:' + (Join-Path $build 'Inheritance.Core.dll')
if ($exit -eq 0) {
    $plog = @(& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' /nologo /noconfig /nostdlib+ /target:library /langversion:5 /warnaserror+ ('/out:' + (Join-Path $out '416b-contract-probe.dll')) $refs $probe 2>&1 | ForEach-Object { $_.ToString() })
    $pexit = $LASTEXITCODE
    [IO.File]::WriteAllLines((Join-Path $out '416b-probe.log'),[string[]]$plog,(New-Object Text.UTF8Encoding($false)))
    Check 'Public API and pure model signatures' ($pexit -eq 0 -and $plog.Count -eq 0) "C# 5 consumer /warnaserror+ exit=$pexit; diagnostics=$($plog.Count)."
} else { Check 'Public API and pure model signatures' $false 'Skipped: build failed.' }
$lines.Add('')
$lines.Add('Limits: Static checks do not prove all null paths, DLC safety, dependency aliases or Scribe uniqueness. No actual game, 0-DLC, save/load, runtime input rejection, 1.7.5037 compatibility, or independent review was performed. The consumer compiles but does not execute. get_usage_limits unavailable.')
$lines.Add("Failures: $script:failed")
[IO.File]::WriteAllLines((Join-Path $out '416b-Verification.md'),[string[]]$lines,(New-Object Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($script:failed -gt 0) { exit 1 }
