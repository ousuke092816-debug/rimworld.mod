$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261218-wave9'
$build = Join-Path $root 'work\build-codex-w9\b-418b'
$report = Join-Path $out '418b-Verification.md'
New-Item -ItemType Directory -Force $out,$build | Out-Null
$lines = New-Object 'System.Collections.Generic.List[string]'
$script:failures = 0
function Check([string]$name,[bool]$ok,[string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:failures++ }
    $script:lines.Add("- **$status** $name : $detail")
}
$lines.Add('# Batch 418b verification')
$lines.Add('Scope: bridge source and dedicated 1.7 build. Static checks are not a live-game test.')
$source = Join-Path $root 'Source\Colony\RimWorld17XenotypeCrossInheritanceBridge.cs'
$code = [IO.File]::ReadAllText($source)
$log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'Build\Build-1.7.ps1') -WithWorld -WithColony -OutputDir $build 2>&1 | ForEach-Object { $_.ToString() })
$exitCode = $LASTEXITCODE
if ($exitCode -ne 0 -and ($log -join "`n") -match '(?i)used by another process|sharing violation|being used by another process') {
    Start-Sleep -Seconds 3
    $log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'Build\Build-1.7.ps1') -WithWorld -WithColony -OutputDir $build 2>&1 | ForEach-Object { $_.ToString() })
    $exitCode = $LASTEXITCODE
}
[IO.File]::WriteAllLines((Join-Path $out '418b-build.log'),[string[]]$log,(New-Object Text.UTF8Encoding($false)))
$diagnostics = @($log | Where-Object { $_ -match '(?i)\b(warning|error)\s+CS\d+' })
$buildCode = [IO.File]::ReadAllText((Join-Path $root 'Build\Build-1.7.ps1'))
Check 'Dedicated build' ($exitCode -eq 0 -and $diagnostics.Count -eq 0 -and $buildCode.Contains('/langversion:5')) "exit=$exitCode; C# diagnostics=$($diagnostics.Count); /langversion:5; build does not enable /warnaserror+. See 418b-build.log."
Check 'Forbidden syntax' (-not [regex]::IsMatch($code,'\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\b(?:ValueTuple|Tuple)\s*<')) 'Target source scan; C# 5 compiler also checks syntax.'
Check 'XML and excluded DLC' (-not [regex]::IsMatch($code,'(?i)System\.Xml\.Linq|\bAnomaly\b')) 'Target text scan: no XML reader or excluded DLC reference.'
$nonAscii = @($code.ToCharArray() | Where-Object { [int]$_ -gt 127 }).Count
Check 'Simplified Chinese' ($nonAscii -eq 0) "Target contains $nonAscii non-ASCII characters."
$keys = @([regex]::Matches($code,'Scribe_\w+\.Look\s*\([^;]*?,\s*"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
$keyHits = @(Get-ChildItem (Join-Path $root 'Source') -Recurse -Filter '*.cs' -File | Select-String -SimpleMatch 'INH_XenoCross_Evaluations')
Check 'Scribe key' ($keys.Count -eq 1 -and $keyHits.Count -eq 1) "Target keys=$($keys.Count); source lines containing key=$($keyHits.Count). Dynamic keys and serialization scopes are not analyzed."
Check 'DLC and null guards' ($code -match 'enabledDlc\s*==\s*null' -and $code -match 'snapshot\s*==\s*null' -and $code -match '!ModsConfig\.BiotechActive' -and $code -match 'Unsupported DLC' -and -not [regex]::IsMatch($code,'\b(?:Pawn_GeneTracker|GeneDef|XenotypeDef)\b')) 'Explicit input guards, DLC allowlist and BiotechActive gate found; no named gene APIs. No Base execution performed.'
$violations = @()
foreach ($pair in @(@('Core','Inheritance\.(World|Colony)'),@('Colony','Inheritance\.World'),@('World','Inheritance\.Colony'))) {
    foreach ($file in (Get-ChildItem (Join-Path $root ('Source\' + $pair[0])) -Recurse -Filter '*.cs' -File)) {
        $text = [IO.File]::ReadAllText($file.FullName)
        $text = [regex]::Replace($text, '(?s)/\*.*?\*/|//[^\r\n]*|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*''', ' ')
        if ([regex]::IsMatch($text,$pair[1] + '(?:\.|\b)')) { $violations += $file.FullName }
    }
}
Check 'Dependency direction text scan' ($violations.Count -eq 0) "Matching source files=$($violations.Count): $($violations -join ', '); comments and literals excluded; indirect aliases are not analyzed."
$probe = Join-Path $out '418b-contract-probe.cs'
@'
using System.Collections.Generic;
using Inheritance.Core;
using Inheritance.Colony;
public static class Batch418Probe {
    public static HybridOffspringDistribution Contract(RimWorld17XenotypeCrossInheritanceBridge b, HybridOffspringSnapshot s, IEnumerable<string> d) {
        RimWorld17XenotypeCrossInheritanceBridge.ValidateDlc(d);
        HybridOffspringDistribution x = RimWorld17XenotypeCrossInheritanceBridge.Calculate(s);
        int n = b.Evaluations;
        b.ExposeData();
        if (n < 0) return x;
        return b.Evaluate(s);
    }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$refs = @('System.Private.CoreLib.dll','System.Runtime.dll','Assembly-CSharp.dll','UnityStubs.dll') | ForEach-Object { '/reference:' + (Join-Path $game $_) }
$refs += '/reference:' + (Join-Path $build 'Inheritance.Colony.dll')
$refs += '/reference:' + (Join-Path $build 'Inheritance.Core.dll')
if ($exitCode -eq 0) {
    $probeLog = @(& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' /nologo /noconfig /nostdlib+ /target:library /langversion:5 /warnaserror+ ('/out:' + (Join-Path $out '418b-contract-probe.dll')) $refs $probe 2>&1 | ForEach-Object { $_.ToString() })
    $probeExit = $LASTEXITCODE
    [IO.File]::WriteAllLines((Join-Path $out '418b-probe.log'),[string[]]$probeLog,(New-Object Text.UTF8Encoding($false)))
    Check 'Compiled public API and model types' ($probeExit -eq 0 -and $probeLog.Count -eq 0 -and $code -match 'GeneInheritanceAndHybridOffspringModel\.Calculate\(snapshot\)') "C# 5 consumer /warnaserror+ exit=$probeExit; diagnostics=$($probeLog.Count); source calls pure model."
} else { Check 'Compiled public API and model types' $false 'Skipped because build failed.' }
$lines.Add('')
$lines.Add('Limitations: scans do not prove all null paths, 0-DLC runtime safety, Scribe uniqueness across dynamic keys, or all dependency aliases. No real game, save/load, 1.7.5037 build, or independent review was performed. The consumer is compiled but not executed. Anomaly rejection follows the allowlist; it was not executed.')
$lines.Add('Usage observation: get_usage_limits unavailable in this session.')
$lines.Add("Failures: $script:failures")
[IO.File]::WriteAllLines($report,[string[]]$lines,(New-Object Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($script:failures -gt 0) { exit 1 }
