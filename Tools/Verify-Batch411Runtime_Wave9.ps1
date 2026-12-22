param(
    [string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-411b',
    [string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'Source\Core\RimWorld17ThoughtWorker_HomeOnThisWorldHope.cs'
$model = Join-Path $root 'Source\Core\Sphere30AchievementsEvaluationModel.cs'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\411b-Verification.md'
$dir = Split-Path $report -Parent
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$lines = New-Object 'System.Collections.Generic.List[string]'
$fail = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:fail++ }
    $script:lines.Add(('- {0}: {1} - {2}' -f $status, $name, $detail))
}
$s = [IO.File]::ReadAllText($source)
$m = [IO.File]::ReadAllText($model)
$lines.Add('# Batch 411b verification')
$lines.Add('')
$lines.Add('Scope: target worker and its directly called pure model; source-pattern checks are not whole-project or runtime proofs.')
$lines.Add('')
Check 'C# post-5 syntax markers' ($s -notmatch '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\bValueTuple\b') 'Target source scan; language version also checked by build.'
Check 'System.Xml.Linq' (($s + $m) -notmatch 'System\.Xml\.Linq') 'Worker and model.'
Check 'Anomaly references in worker' ($s -notmatch '(?i)anomaly') 'Model allows only four explicit DLC names; rejection is checked by source inspection.'
Check 'DLC whitelist' ($m -match '"Royalty", "Ideology", "Biotech", "Odyssey"' -and $m -match 'Array\.IndexOf\(Packs, pack\) < 0') 'Unknown names including Anomaly throw ArgumentException.'
Check 'Scribe' ($s -notmatch '\bScribe(?:_|\.)') 'No Scribe calls in the stateless worker, hence no worker keys.'
Check '0-DLC source path' ($s -match 'new string\[0\]' -and $s -notmatch '\bModsConfig\b|\b(?:Royalty|Ideology|Biotech|Odyssey)Active\b') 'No direct DLC API guards or calls identified; empty DLC array passed to model.'
$guards = @('p == null','p.Map == null','p.Map.mapPawns == null','p.Map.listerThings == null','Find.TickManager == null','def == null','def.stages == null')
Check 'null guards' (@($guards | Where-Object { -not $s.Contains($_) }).Count -eq 0) 'Source inspection of main dereference guards; not a live null-injection test.'
Check 'DLL dependency names in worker' ($s -notmatch 'Inheritance\.(World|Colony)') 'Worker source only; build uses Core alone for Core compilation.'
Check 'simplified Chinese' ($s -notmatch '[\u4e00-\u9fff]') 'Worker has no CJK ideographs; no linguistic project-wide audit.'
Check 'XML reader protections' ($m -match 'DtdProcessing\s*=\s*DtdProcessing\.Prohibit' -and $m -match 'XmlResolver\s*=\s*null') 'Pure model reader settings.'
Check 'model connection in worker source' ($s -match 'Sphere30AchievementsEvaluationModel\.Create\(enabledDlcs\)' -and $s -match '\.Evaluate\(day, colonists, buildings, 0, 0\)') 'Build compiles these direct calls against the model.'
$dll = Join-Path $OutputDir 'Inheritance.Core.dll'
if (Test-Path -LiteralPath $dll) {
    $bytes = [IO.File]::ReadAllBytes($dll)
    $metadata = [Text.Encoding]::ASCII.GetString($bytes)
    Check 'DLL metadata names' ($metadata.Contains('RimWorld17ThoughtWorker_HomeOnThisWorldHope') -and $metadata.Contains('CalculateStage') -and $metadata.Contains('Sphere30AchievementsEvaluationModel')) 'Names found in binary; compile probe below establishes public accessibility.'
    $probe = Join-Path $dir '411b-public-probe.cs'
    $probeDll = Join-Path $dir '411b-public-probe.dll'
    [IO.File]::WriteAllText($probe, 'using Inheritance.Core; public class Probe { public static int Run() { return RimWorld17ThoughtWorker_HomeOnThisWorldHope.CalculateStage(1, 1, 1, new string[0]); } }')
    $refs = @('System.Private.CoreLib.dll','System.Runtime.dll','System.Collections.dll','netstandard.dll','Assembly-CSharp.dll','UnityStubs.dll') | ForEach-Object { '/reference:' + (Join-Path $GamePath $_) }
    $args = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+',('/out:' + $probeDll),('/reference:' + $dll)) + $refs + @($probe)
    $old = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
    try { $diagnostics = @(& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' @args 2>&1); $code = $LASTEXITCODE } finally { $ErrorActionPreference = $old }
    Check 'public class and CalculateStage compile probe' ($code -eq 0 -and $diagnostics.Count -eq 0) ("exit=$code diagnostics=$($diagnostics -join ' | ')")
    $lines.Add(('- Core DLL SHA256: {0}' -f (Get-FileHash $dll -Algorithm SHA256).Hash))
} else { Check 'Core DLL' $false 'Missing; run dedicated build first.' }
$lines.Add('')
$lines.Add('Limitations: no live RimWorld execution, 0-DLC startup, behavioral null injection, full dependency audit, or 1.7.5037 compatibility test performed. Static scans do not prove absence of all indirect DLC API calls or Chinese language across the project.')
$lines.Add(('Result: {0} failed checks.' -f $fail))
[IO.File]::WriteAllLines($report, $lines, (New-Object Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($fail -ne 0) { exit 1 }
