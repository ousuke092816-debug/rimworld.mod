$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261218-wave9'
$build = Join-Path $root 'work\build-codex-w9\b-403b'
$report = Join-Path $out '403b-Verification.md'
$lines = New-Object 'System.Collections.Generic.List[string]'
$failures = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:failures++ }
    $script:lines.Add("- **$status** $name : $detail")
}
New-Item -ItemType Directory -Force -Path $out,$build | Out-Null
$lines.Add('# Batch 403b verification')
$lines.Add('Scope: dispatcher source, dedicated build and compiled consumer; static checks are not a live-game test.')
$src = Join-Path $root 'Source\World\RimWorld17SwarmLiberationRewardDispatcher.cs'
$code = [IO.File]::ReadAllText($src)
$log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'Build\Build-1.7.ps1') -WithWorld -WithColony -OutputDir $build 2>&1 | ForEach-Object { $_.ToString() })
$buildExit = $LASTEXITCODE
if ($buildExit -ne 0 -and ($log -join "`n") -match '(?i)used by another process|sharing violation|being used by another process') {
    Start-Sleep -Seconds 3
    $log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'Build\Build-1.7.ps1') -WithWorld -WithColony -OutputDir $build 2>&1 | ForEach-Object { $_.ToString() })
    $buildExit = $LASTEXITCODE
}
[IO.File]::WriteAllLines((Join-Path $out '403b-build.log'),[string[]]$log,(New-Object Text.UTF8Encoding($false)))
$diagnostics = @($log | Where-Object { $_ -match '(?i)\b(warning|error)\s+CS\d+' })
$buildCode = [IO.File]::ReadAllText((Join-Path $root 'Build\Build-1.7.ps1'))
Check 'Dedicated build' ($buildExit -eq 0 -and $diagnostics.Count -eq 0 -and $buildCode -match '/langversion:5') "exit=$buildExit; compiler diagnostics=$($diagnostics.Count); log: 403b-build.log. Build does not enable warnaserror."
Check 'Forbidden C# syntax' (-not [regex]::IsMatch($code,'\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\b(?:ValueTuple|Tuple)\s*<')) 'Target source scan; tuple syntax also checked by C# 5 compiler.'
Check 'XML and excluded DLC references' (-not [regex]::IsMatch($code,'(?i)System\.Xml\.Linq|\bAnomaly\b')) 'Target text scan; no XML reader exists in target.'
$nonAscii = @($code.ToCharArray() | Where-Object { [int]$_ -gt 127 }).Count
Check 'Simplified Chinese' ($nonAscii -eq 0) "Target contains $nonAscii non-ASCII characters."
$keys = @([regex]::Matches($code,'Scribe_\w+\.Look\s*\([^;]*?,\s*"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
$duplicates = @($keys | Group-Object | Where-Object Count -gt 1)
Check 'Scribe keys' ($keys.Count -eq 8 -and $duplicates.Count -eq 0) "Target keys=$($keys.Count), duplicates within class=$($duplicates.Count): $($keys -join ', ')."
Check 'DLC surface' (-not [regex]::IsMatch($code,'\bModsConfig\b|\b(?:Royalty|Ideology|Biotech|Odyssey)\s*\.')) 'No named DLC API found; accepted DLC names use an explicit allowlist. No 0-DLC execution performed.'
Check 'Null and drop guards' ($code -match 'cities\s*==\s*null' -and $code -match 'frontline\s*==\s*null' -and $code -match 'map\s*==\s*null' -and $code -match 'def\s*==\s*null' -and $code -match 'controller\s*==\s*null' -and $code -match 'Find\.LetterStack\s*==\s*null' -and $code -match 'Math\.Min\(500,\s*stackLimit\)') 'Checks named explicit guards and 500 cap; not a proof of all dereferences.'
$violations = @()
foreach ($pair in @(@('Core','Inheritance\.(World|Colony)'),@('Colony','Inheritance\.World'),@('World','Inheritance\.Colony'))) {
    foreach ($file in (Get-ChildItem (Join-Path $root ('Source\' + $pair[0])) -Filter '*.cs' -File)) {
        $content = [IO.File]::ReadAllText($file.FullName)
        if ([regex]::IsMatch($content, ('(?m)^\s*using\s+(?:\w+\s*=\s*)?' + $pair[1] + '(?:\.|\s*;)'))) { $violations += $file.FullName }
    }
}
Check 'Source dependency direction (using directives)' ($violations.Count -eq 0) "Matching files=$($violations.Count); fully qualified references and aliases elsewhere require semantic analysis."
$probe = Join-Path $out '403b-contract-probe.cs'
@'
using System.Collections.Generic;
using Inheritance.World;
public static class Batch403ContractProbe {
    public static void Contract(RimWorld17SwarmLiberationRewardDispatcher d, CitySiegeLiberationPlanModel c, ReductionSwarmFrontlineModel f, IEnumerable<string> dlcs) {
        RimWorld17SwarmLiberationRewardDispatcher.ValidateEvent(c, "city", f, "op", dlcs);
        int n = RimWorld17SwarmLiberationRewardDispatcher.NextDropCount(1, 1);
        d.Begin(c, "city", f, "op", dlcs, "Silver", n, 0);
        if (d.Dispatch()) d.ExposeData();
    }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$refs = @('System.Private.CoreLib.dll','System.Runtime.dll','Assembly-CSharp.dll','UnityStubs.dll') | ForEach-Object { '/reference:' + (Join-Path $game $_) }
$refs += '/reference:' + (Join-Path $build 'Inheritance.World.dll')
$refs += '/reference:' + (Join-Path $build 'Inheritance.Core.dll')
if ($buildExit -eq 0) {
    $probeLog = @(& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' /nologo /noconfig /nostdlib+ /target:library /langversion:5 /warnaserror+ ('/out:' + (Join-Path $out '403b-contract-probe.dll')) $refs $probe 2>&1 | ForEach-Object { $_.ToString() })
    $probeExit = $LASTEXITCODE
    [IO.File]::WriteAllLines((Join-Path $out '403b-probe.log'),[string[]]$probeLog,(New-Object Text.UTF8Encoding($false)))
    Check 'DLL public API and pure model connection' ($probeExit -eq 0 -and $probeLog.Count -eq 0) "C# 5 consumer /warnaserror+ exit=$probeExit; diagnostics=$($probeLog.Count)."
} else { Check 'DLL public API and pure model connection' $false 'Skipped: build failed.' }
$lines.Add('')
$lines.Add('Limitations: source scans cannot establish all dependency aliases, global Scribe uniqueness, DLC call safety or every null path. No actual Base game execution, save/load, input rejection test, 1.7.5037 build, or independent review was performed. Compiled consumer resolves signatures but does not execute them.')
$lines.Add('Usage observation: get_usage_limits unavailable in this session.')
$lines.Add("Failures: $failures")
[IO.File]::WriteAllLines($report,[string[]]$lines,(New-Object Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($failures -gt 0) { exit 1 }
