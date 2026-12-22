$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$src = Join-Path $root 'Source\Core\RimWorld17ThingComp_GenerationalHeirloom.cs'
$out = Join-Path $root 'work\codex-sprint-20261218-wave9\408b-Verification.md'
$build = Join-Path $root 'work\build-codex-w9\b-408b'
$lines = New-Object 'System.Collections.Generic.List[string]'
function Note([string]$s) { $script:lines.Add($s) }
function Check([string]$name, [bool]$ok, [string]$detail) { if ($ok) { $state = 'PASS' } else { $state = 'FAIL'; $script:failed = $true }; Note ('- ' + $name + ': ' + $state + ' — ' + $detail) }
$failed = $false
$text = [IO.File]::ReadAllText($src)
Note '# Batch 408b verification'
Note ('Source SHA256: ' + (Get-FileHash $src -Algorithm SHA256).Hash)
Note 'Scope: the Batch 408a component; dependencies and assemblies checked as described below.'
$bad = [regex]::Matches($text, '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\bSystem\.ValueTuple\b')
Check 'Forbidden syntax indicators' ($bad.Count -eq 0) ("matches=$($bad.Count); compiler checks C# 5; regex is not a complete tuple parser")
foreach ($pattern in @('System\.Xml\.Linq','Anomaly','[简体龙门国这为与]')) {
 $hits = [regex]::Matches($text, $pattern, [Text.RegularExpressions.RegexOptions]::IgnoreCase).Count
 Check ("Source pattern " + $pattern) ($hits -eq 0) ("matches=$hits; Chinese check is a limited character sample")
}
$keys = @([regex]::Matches($text, 'Scribe_\w+\.Look\s*\(\s*ref\s+\w+\s*,\s*"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
$dups = @($keys | Group-Object | Where-Object Count -gt 1)
Check 'Scribe keys within component' ($keys.Count -eq 4 -and $dups.Count -eq 0) ("keys=$($keys -join ', '); duplicates=$($dups.Count)")
Check 'Null guard indicators' ($text.Contains('parent == null') -and $text.Contains('holder != null') -and $text.Contains('holderIds == null') -and $text.Contains('holderNames == null') -and $text.Contains('inscriptions == null')) 'parent, traversal and post-load lists; static inspection only'
$apiHits = [regex]::Matches($text, '\b(Royalty|Ideology|Biotech|Odyssey|Anomaly|ModsConfig|DLCDef)\b').Count
Check 'DLC API indicators in component' ($apiHits -eq 0) ("matches=$apiHits; static search is not a proof of 0-DLC runtime safety")
$buildScript = Join-Path $root 'Build\Build-1.7.ps1'
$log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir $build 2>&1 | ForEach-Object { $_.ToString() })
$exit = $LASTEXITCODE
if ($exit -ne 0 -and (($log -join "`n") -match 'being used by another process|sharing violation')) { Start-Sleep -Seconds 3; $log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir $build 2>&1 | ForEach-Object { $_.ToString() }); $exit = $LASTEXITCODE }
$diagnostics = @($log | Where-Object { $_ -match '(?i)\b(warning|error)\s+CS\d+' })
Check 'Dedicated C# 5 build' ($exit -eq 0 -and $diagnostics.Count -eq 0) ("exit=$exit; compiler diagnostics=$($diagnostics.Count); zero warnings is equivalent to warnaserror for this build")
Note '```text'
foreach ($line in $log) { Note $line }
Note '```'
# Reflection-only loading can inspect metadata without executing game code, when the host resolves the runtime.
try {
 $dll = Join-Path $build 'Inheritance.Core.dll'
 $asm = [Reflection.Assembly]::ReflectionOnlyLoadFrom($dll)
 $type = $asm.GetType('Inheritance.Core.CompGenerationalHeirloom', $true)
 $names = @($type.GetMethods([Reflection.BindingFlags]'Public,Instance,Static,DeclaredOnly') | ForEach-Object Name)
 $expected = @('CalculateInheritanceCount','ValidateDlcEnvironment','RecordHolder','AddInscription','CompTickRare','PostExposeData','CompInspectStringExtra')
 $missing = @($expected | Where-Object { $_ -notin $names })
 Check 'DLL public methods' ($missing.Count -eq 0) ("missing=$($missing -join ', ')")
} catch { $failed = $true; Note ('- DLL public methods: UNVERIFIED — ' + $_.Exception.Message) }
Check 'Pure model source connection' ($text -match 'new ZeroDlcFallbackCapabilityModel' -and $text -match 'model\.Resolve\("heirloom"\)') 'C# compilation resolves source references to Core ZeroDlcFallbackCapabilityModel; heirloom-specific Colony model is not connected.'
Note '- Dependency direction: the build passes only Core as a reference to World and Colony and no project DLL as a reference to Core. This does not rule out reflection or textual references.'
Note '- Anomaly rejection: component delegates to Core model allowlist; not exercised in a running game.'
Note '- Runtime, save/reload, all simplified Chinese detection and full API safety are not established by these checks.'
Note '- Usage limit snapshots unavailable: get_usage_limits tool absent.'
[IO.File]::WriteAllLines($out, $lines, (New-Object Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($failed) { exit 1 }
