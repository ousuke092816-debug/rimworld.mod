$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261218-wave9'
$build = Join-Path $root 'work\build-codex-w9\b-415b'
$report = Join-Path $out '415b-Verification.md'
$lines = New-Object 'System.Collections.Generic.List[string]'
$failures = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:failures++ }
    $script:lines.Add("- **$status** $name : $detail")
}
New-Item -ItemType Directory -Force -Path $out,$build | Out-Null
$lines.Add('# Batch 415b verification')
$lines.Add('Scope: bridge source, dedicated build and compiled consumer; static checks are not a live-game test.')
$src = Join-Path $root 'Source\Colony\RimWorld17DelegatedRosterShiftBridge.cs'
$code = [IO.File]::ReadAllText($src)
$log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'Build\Build-1.7.ps1') -WithWorld -WithColony -OutputDir $build 2>&1 | ForEach-Object { $_.ToString() })
$buildExit = $LASTEXITCODE
if ($buildExit -ne 0 -and ($log -join "`n") -match '(?i)used by another process|sharing violation|being used by another process') {
    Start-Sleep -Seconds 3
    $log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'Build\Build-1.7.ps1') -WithWorld -WithColony -OutputDir $build 2>&1 | ForEach-Object { $_.ToString() })
    $buildExit = $LASTEXITCODE
}
[IO.File]::WriteAllLines((Join-Path $out '415b-build.log'),[string[]]$log,(New-Object Text.UTF8Encoding($false)))
$diagnostics = @($log | Where-Object { $_ -match '(?i)\b(warning|error)\s+CS\d+' })
$buildCode = [IO.File]::ReadAllText((Join-Path $root 'Build\Build-1.7.ps1'))
Check 'Dedicated build' ($buildExit -eq 0 -and $diagnostics.Count -eq 0 -and $buildCode -match '/langversion:5') "exit=$buildExit; compiler diagnostics=$($diagnostics.Count); log: 415b-build.log. Build does not enable warnaserror."
Check 'Forbidden C# syntax' (-not [regex]::IsMatch($code,'\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\b(?:ValueTuple|Tuple)\s*<')) 'Target source scan; tuple syntax also checked by C# 5 compiler.'
Check 'XML and excluded DLC references' (-not [regex]::IsMatch($code,'(?i)System\.Xml\.Linq|\bAnomaly\b')) 'Target text scan; no XML reader exists in target.'
$nonAscii = @($code.ToCharArray() | Where-Object { [int]$_ -gt 127 }).Count
Check 'Simplified Chinese' ($nonAscii -eq 0) "Target contains $nonAscii non-ASCII characters."
$keys = @([regex]::Matches($code,'"INH_DelShift_Snapshot"'))
$keyFiles = @(Get-ChildItem (Join-Path $root 'Source') -Recurse -Filter '*.cs' -File | Where-Object { [IO.File]::ReadAllText($_.FullName).Contains('INH_DelShift_Snapshot') })
Check 'Scribe key' ($keys.Count -eq 1 -and $keyFiles.Count -eq 1) "Key occurrences=$($keys.Count); files containing key=$($keyFiles.Count); dynamic keys not covered."
Check 'DLC surface' (-not [regex]::IsMatch($code,'\bModsConfig\b|\b(?:Royalty|Ideology|Biotech|Odyssey)\s*\.')) 'No named DLC API in target; no Base game execution.'
Check 'Null guards' ($code -match 'Find\.World == null' -and $code -match 'state == null' -and $code -match 'ids == null' -and $code -match 'medicalIds == null' -and $code -match 'dlcs == null' -and $code -match 'controller == null' -and $code -match 'entries == null' -and $code -match 'entry == null' -and $code -match 'snapshot == null') 'Named guards only; not exhaustive.'
$violations = @()
foreach ($pair in @(@('Core','Inheritance\.(World|Colony)'),@('Colony','Inheritance\.World'),@('World','Inheritance\.Colony'))) {
    foreach ($file in (Get-ChildItem (Join-Path $root ('Source\' + $pair[0])) -Filter '*.cs' -File)) {
        $content = [IO.File]::ReadAllText($file.FullName)
        if ([regex]::IsMatch($content, ('(?m)^\s*using\s+(?:\w+\s*=\s*)?' + $pair[1] + '(?:\.|\s*;)'))) { $violations += $file.FullName }
    }
}
Check 'Source dependency direction (using directives)' ($violations.Count -eq 0) "Matching files=$($violations.Count); fully qualified references and aliases elsewhere require semantic analysis."
$probe = Join-Path $out '415b-contract-probe.cs'
@'
using System.Collections.Generic;
using Inheritance.Colony;
public static class Batch415ContractProbe {
    public static void Contract(RimWorld17DelegatedRosterShiftBridge b, DelegatedRosterShiftAndFatigueModel m, IEnumerable<string> ids) {
        RimWorld17DelegatedRosterShiftBridge current = RimWorld17DelegatedRosterShiftBridge.Current;
        m = RimWorld17DelegatedRosterShiftBridge.Calculate(m, 1, 0);
        m = RimWorld17DelegatedRosterShiftBridge.ValidateSnapshot(m.ToXml());
        m = RimWorld17DelegatedRosterShiftBridge.Reconcile(m, ids, ids, ids);
        b.SetState(m); m = b.State; b.SynchronizeRoster(ids, ids); b.Advance(1, 0); b.ExposeData(); b.ClearState();
    }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$refs = @('System.Private.CoreLib.dll','System.Runtime.dll','System.Collections.dll','Assembly-CSharp.dll','UnityStubs.dll') | ForEach-Object { '/reference:' + (Join-Path $game $_) }
$refs += '/reference:' + (Join-Path $build 'Inheritance.Colony.dll')
$refs += '/reference:' + (Join-Path $build 'Inheritance.Core.dll')
if ($buildExit -eq 0) {
    $probeLog = @(& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' /nologo /noconfig /nostdlib+ /target:library /langversion:5 /warnaserror+ ('/out:' + (Join-Path $out '415b-contract-probe.dll')) $refs $probe 2>&1 | ForEach-Object { $_.ToString() })
    $probeExit = $LASTEXITCODE
    [IO.File]::WriteAllLines((Join-Path $out '415b-probe.log'),[string[]]$probeLog,(New-Object Text.UTF8Encoding($false)))
    Check 'DLL public API and pure model connection' ($probeExit -eq 0 -and $probeLog.Count -eq 0) "C# 5 consumer /warnaserror+ exit=$probeExit; diagnostics=$($probeLog.Count)."
} else { Check 'DLL public API and pure model connection' $false 'Skipped: build failed.' }
$lines.Add('')
$lines.Add('Limitations: source scans cannot establish all dependency aliases, global Scribe uniqueness, DLC call safety or every null path. No actual Base game execution, save/load, input rejection test, 1.7.5037 build, or independent review was performed. Compiled consumer resolves signatures but does not execute them.')
$lines.Add('Usage observation: get_usage_limits unavailable in this session.')
$lines.Add("Failures: $failures")
[IO.File]::WriteAllLines($report,[string[]]$lines,(New-Object Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($failures -gt 0) { exit 1 }
