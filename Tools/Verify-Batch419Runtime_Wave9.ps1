$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$bridge = Join-Path $root 'Source\World\RimWorld17GravshipExpeditionRuntimeBridge.cs'
$model = Join-Path $root 'Source\World\OrbitalGravshipExpeditionFuelModel.cs'
$out = Join-Path $root 'work\codex-sprint-20261218-wave9\419b-Verification.md'
$dll = Join-Path $root 'work\build-codex-w9\b-419b\Inheritance.World.dll'
$s = [IO.File]::ReadAllText($bridge)
$m = [IO.File]::ReadAllText($model)
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 419b verification')
$lines.Add('')
$lines.Add(('Bridge SHA256: ' + (Get-FileHash $bridge -Algorithm SHA256).Hash))
$lines.Add(('World DLL SHA256: ' + (Get-FileHash $dll -Algorithm SHA256).Hash))
function Record($name, $value) { $lines.Add(('- ' + $name + ': ' + $value)) }
foreach ($item in @(@('System.Xml.Linq','System\.Xml\.Linq'), @('Anomaly text','(?i)anomaly'), @('Forbidden C# syntax','\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b'))) {
    Record $item[0] ([regex]::Matches($s, $item[1]).Count)
}
$keys = @([regex]::Matches($s, 'Scribe_\w+\.Look\s*\([^;]*?"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
$duplicates = @($keys | Group-Object | Where-Object Count -gt 1)
Record 'Duplicate literal Scribe keys within bridge' $duplicates.Count
Record 'Scribe keys' ($keys -join ', ')
Record 'Odyssey API occurrences' ([regex]::Matches($s, 'ModsConfig\.OdysseyActive').Count)
Record 'Explicit plan null checks' ([regex]::Matches($s, 'if\s*\(plan\s*==\s*null\)').Count)
Record 'Secure XML reader settings in model' ($m -match 'DtdProcessing\s*=\s*DtdProcessing\.Prohibit' -and $m -match 'XmlResolver\s*=\s*null')
$a = [Reflection.Assembly]::ReflectionOnlyLoadFrom($dll)
$references = @($a.GetReferencedAssemblies() | ForEach-Object { $_.Name })
Record 'World DLL assembly references' ($references -join ', ')
foreach ($name in @('Inheritance.Core','Inheritance.World','Inheritance.Colony')) {
    $path = Join-Path (Split-Path $dll) ($name + '.dll')
    $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($path)
    $refs = @($assembly.GetReferencedAssemblies() | ForEach-Object { $_.Name })
    Record ($name + ' assembly references') ($refs -join ', ')
}
$lines.Add('')
$lines.Add('Scope: literal and text checks above are limited to the bridge, except the model XML settings and assembly references. They do not prove absence of simplified Chinese, all DLC hazards, tuples, or all null failures. Scribe uniqueness across serialization scopes requires further review.')
$lines.Add('DLL public type and method metadata and runtime behavior are not established by this script. A successful build resolves source references but does not by itself demonstrate runtime invocation, 0-DLC behavior, save/load compatibility, or 1.7.5037 compatibility.')
$lines.Add('Usage limits: get_usage_limits was unavailable in this session; no usage delta can be recorded.')
[IO.File]::WriteAllLines($out, $lines, (New-Object Text.UTF8Encoding($false)))
Get-Content $out -Encoding UTF8
