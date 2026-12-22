param(
    [string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\build-codex-w9\b-410b'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\410b-Verification.md'
$target = Join-Path $root 'Source\Core\RimWorld17ThoughtWorker_CulturalHarmony.cs'
$source = [IO.File]::ReadAllText($target)
$lines = New-Object 'System.Collections.Generic.List[string]'
$failed = $false
function Record([string]$name, [bool]$ok, [string]$detail) {
    if (-not $ok) { $script:failed = $true }
    $status = if ($ok) { 'PASS' } else { 'FAIL' }
    $script:lines.Add("- ${name}: ${status} - $detail")
}
$lines.Add('# Batch 410b verification')
$lines.Add('Scope: the Batch 410a worker source, its compiled Core DLL, and the dedicated three-DLL build. Static checks are not a substitute for a game run.')
$lines.Add(('Worker SHA256: ' + (Get-FileHash $target -Algorithm SHA256).Hash))
$build = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'Build\Build-1.7.ps1') -GamePath $GamePath -WithWorld -WithColony -OutputDir $out 2>&1 | ForEach-Object { $_.ToString() })
$code = $LASTEXITCODE
if ($code -ne 0 -and ($build -join "`n") -match '(?i)being used by another process|sharing violation') {
    Start-Sleep -Seconds 3
    $build = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'Build\Build-1.7.ps1') -GamePath $GamePath -WithWorld -WithColony -OutputDir $out 2>&1 | ForEach-Object { $_.ToString() })
    $code = $LASTEXITCODE
}
$diagnostics = @($build | Where-Object { $_ -match '(?i)\b(warning|error)\s+(CS\d+|:)' })
Record 'Three-DLL C# 5 build' ($code -eq 0 -and $diagnostics.Count -eq 0) "exit=$code; warning/error diagnostics=$($diagnostics.Count); build script uses /langversion:5, not /warnaserror+."
foreach ($line in $build) { $lines.Add('  - ' + $line) }
$forbidden = '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\b(?:ValueTuple|Tuple)\s*[<(]'
$matchesFound = [regex]::Matches($source, $forbidden).Count
Record 'Requested modern syntax scan' ($matchesFound -eq 0) "worker textual matches=$matchesFound; compiler also checks C# 5."
foreach ($pattern in @('System\.Xml\.Linq', 'Anomaly', 'Scribe_\w+\s*\.')) {
    $count = [regex]::Matches($source, $pattern, 'IgnoreCase').Count
    Record "Worker scan $pattern" ($count -eq 0) "matches=$count; no Scribe calls means no keys in this worker."
}
$han = [regex]::Matches($source, '[\u3400-\u9fff]').Count
Record 'Worker Han characters' ($han -eq 0) "count=$han; absence establishes no simplified Chinese in this source only."
$dlc = [regex]::Matches($source, '(?i)ModsConfig|Royalty|Ideology|Biotech|Odyssey|Anomaly').Count
Record 'Worker DLC references' ($dlc -eq 0) "textual matches=$dlc; manual review required for unlisted DLC APIs and runtime behavior."
$guards = @('p == null', 'p.Map == null', 'p.Map.mapPawns == null', 'p.def == null', 'other == null', 'other.def == null', 'companions == null', 'def == null', 'def.stages == null')
$missing = @($guards | Where-Object { -not $source.Contains($_) })
Record 'Explicit null guards' ($missing.Count -eq 0) "missing=$($missing -join ', '); collection result and game execution not exercised."
$rules = @{ Core = @('Inheritance.World','Inheritance.Colony'); World = @('Inheritance.Colony'); Colony = @('Inheritance.World') }
foreach ($part in @('Core','World','Colony')) {
    if ($code -eq 0) {
        $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom((Join-Path $out "Inheritance.$part.dll"))
        $refsFound = @($assembly.GetReferencedAssemblies() | ForEach-Object { $_.Name })
        $hits = @($refsFound | Where-Object { $rules[$part] -contains $_ })
        Record "$part DLL dependency direction" ($hits.Count -eq 0) "forbidden assembly references=$($hits.Count); actual=$($refsFound -join ', ')."
    } else { Record "$part DLL dependency direction" $false 'Skipped because build failed.' }
}
if ($code -eq 0) {
    $probe = Join-Path $out 'Batch410bProbe.cs'
    $probeDll = Join-Path $out 'Batch410bProbe.dll'
    @'
using System.Collections.Generic;
using Inheritance.Core;
public static class Batch410bProbe {
    public static string Culture(string s) { return RimWorld17ThoughtWorker_CulturalHarmony.CultureForSpeciesDef(s); }
    public static int Stage(string s, IEnumerable<string> c) { return RimWorld17ThoughtWorker_CulturalHarmony.CalculateStage(s, c); }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
    $refs = @('System.Private.CoreLib.dll','System.Runtime.dll','System.Collections.dll','Assembly-CSharp.dll','UnityStubs.dll') | ForEach-Object { '/reference:' + (Join-Path $GamePath $_) }
    $args = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+',('/out:' + $probeDll),('/reference:' + (Join-Path $out 'Inheritance.Core.dll'))) + $refs + @($probe)
    $probeOutput = @(& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' @args 2>&1 | ForEach-Object { $_.ToString() })
    Record 'Compiled public API probe' ($LASTEXITCODE -eq 0 -and $probeOutput.Count -eq 0) "exit=$LASTEXITCODE; diagnostics=$($probeOutput -join ' '); worker build resolves SpeciesSocialAffinityModel references."
} else { Record 'Compiled public API probe' $false 'Skipped because build failed.' }
$lines.Add('Limitations: no actual 0-DLC game launch, dynamic null tests, semantic DLC audit, full simplified-Chinese linguistic audit, or 1.7.5037 build was performed. Anomaly input rejection is not applicable to this worker, which accepts no DLC input. Usage-limit API unavailable in this session.')
[IO.File]::WriteAllLines($report, $lines, (New-Object Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($failed) { exit 1 }
