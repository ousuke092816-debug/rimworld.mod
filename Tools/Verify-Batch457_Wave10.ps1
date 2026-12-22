param([string]$Root = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
$out = Join-Path $Root 'work\codex-sprint-20261219-wave10'
$build = Join-Path $Root 'work\build-codex-w10\b-457b'
$source = Join-Path $Root 'Source\World\RimWorld17Incident_TideringTradeConvoy.cs'
$report = Join-Path $out '457b-Verification.md'
New-Item -ItemType Directory -Force $out | Out-Null
$results = New-Object 'System.Collections.Generic.List[string]'
$script:failures = 0
function Check($name, [bool]$ok, $detail) {
    $state = if ($ok) { 'PASS' } else { $script:failures++; 'FAIL' }
    $results.Add("- ${state}: $name — $detail")
}
try {
    $s = [IO.File]::ReadAllText($source)
    $hash = (Get-FileHash $source -Algorithm SHA256).Hash
    $bad = '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\b(?:ValueTuple|Tuple)\s*<' 
    Check 'Forbidden syntax screening' (-not [regex]::IsMatch($s,$bad)) 'Lexical screening; compiler is authoritative for C# 5 syntax.'
    Check 'Anomaly and System.Xml.Linq source references' (-not [regex]::IsMatch($s,'(?i)anomaly|System\.Xml\.Linq')) 'Target source only.'
    $indicators = '汉语龙国关贸买卖记录历史测试产运费经济总额统计购进销价优惠购买财货据趋势'
    $n = 0; foreach ($c in $indicators.ToCharArray()) { $n += [regex]::Matches($s,[regex]::Escape([string]$c)).Count }
    Check 'Simplified Chinese indicator screening' ($n -eq 0) "$n matches in a limited indicator list; not comprehensive language identification."
    $game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
    $compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
    $buildText = [IO.File]::ReadAllText((Join-Path $Root 'Build\Build-1.7.ps1'))
    $block = [regex]::Match($buildText, '(?s)\$referenceNames\s*=\s*@\((.*?)\)').Groups[1].Value
    $refs = @([regex]::Matches($block,"'([^']+\.dll)'") | ForEach-Object { '/reference:' + (Join-Path $game $_.Groups[1].Value) })
    if ($refs.Count -ne 30) { throw 'Could not read the 30 build references.' }
    $strictDll = Join-Path $out '457b-strict-world.dll'
    $sources = @(Get-ChildItem (Join-Path $Root 'Source\World') -Filter '*.cs' -File | Sort-Object Name | ForEach-Object FullName)
    $argsC = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+',('/out:'+$strictDll),('/reference:'+(Join-Path $build 'Inheritance.Core.dll'))) + $refs + $sources
    $diag = @(& $compiler @argsC 2>&1 | ForEach-Object { $_.ToString() }); $code = $LASTEXITCODE
    Check 'C# 5 strict World compilation' ($code -eq 0 -and $diag.Count -eq 0) "exit=$code diagnostics=$($diag.Count) $($diag -join ' ')"
    $allowed = @{ Core=@(); World=@('Inheritance.Core'); Colony=@('Inheritance.Core') }
    foreach ($part in @('Core','World','Colony')) {
        $dll = Join-Path $build ('Inheritance.'+$part+'.dll')
        $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($dll)
        $own = @($assembly.GetReferencedAssemblies() | Where-Object { $_.Name -like 'Inheritance.*' } | ForEach-Object { $_.Name })
        $invalid = @($own | Where-Object { $_ -notin $allowed[$part] })
        Check "$part DLL dependencies" ($invalid.Count -eq 0) ("Inheritance references: " + ($own -join ', '))
    }
    $runtime = Get-ChildItem 'C:\Program Files\dotnet\shared\Microsoft.NETCore.App' -Directory | Sort-Object Name -Descending | Select-Object -First 1
    if ($null -eq $runtime) { throw 'dotnet runtime missing' }
    $helper = Join-Path $out '457b-metadata.cs'
    $helperExe = Join-Path $out '457b-metadata.dll'
    $helperSource = @'
using System;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
class MetadataCheck {
    static int Main(string[] args) {
        using (FileStream stream = File.OpenRead(args[0]))
        using (PEReader pe = new PEReader(stream)) {
            MetadataReader m = pe.GetMetadataReader();
            foreach (TypeDefinitionHandle h in m.TypeDefinitions) {
                TypeDefinition t = m.GetTypeDefinition(h);
                if (m.GetString(t.Namespace) == "Inheritance.World" && m.GetString(t.Name) == "RimWorld17Incident_TideringTradeConvoy") { Console.WriteLine("TYPE_FOUND"); return 0; }
            }
        }
        return 1;
    }
}
'@
    [IO.File]::WriteAllText($helper,$helperSource)
    $netRefs = @(Get-ChildItem $runtime.FullName -Filter '*.dll' | ForEach-Object { try { [Reflection.AssemblyName]::GetAssemblyName($_.FullName) | Out-Null; '/reference:' + $_.FullName } catch {} })
    $helperArgs = @('/nologo','/noconfig','/nostdlib+','/target:exe','/langversion:5','/warnaserror+',('/out:'+$helperExe),$helper) + $netRefs
    $helperDiag = @(& $compiler @helperArgs 2>&1 | ForEach-Object { $_.ToString() })
    if ($LASTEXITCODE -ne 0 -or $helperDiag.Count -ne 0) { throw ('Metadata helper compile failed: ' + ($helperDiag -join ' ')) }
    $config = '{"runtimeOptions":{"tfm":"net' + $runtime.Name.Split('.')[0] + '.0","framework":{"name":"Microsoft.NETCore.App","version":"' + $runtime.Name + '"}}}'
    [IO.File]::WriteAllText((Join-Path $out '457b-metadata.runtimeconfig.json'),$config)
    $found = @(& dotnet $helperExe (Join-Path $build 'Inheritance.World.dll')); $metadataCode = $LASTEXITCODE
    Check 'World DLL type definition' ($metadataCode -eq 0 -and $found -contains 'TYPE_FOUND') 'ECMA-335 TypeDef namespace and name in dedicated build.'
    Check 'DLC allowlist source' ($s -match 'dlc != "Royalty"' -and $s -match 'dlc != "Ideology"' -and $s -match 'dlc != "Biotech"' -and $s -match 'dlc != "Odyssey"' -and $s -match 'throw new ArgumentException\("Unsupported DLC\."') 'Static inspection only; no runtime rejection test.'
    Check 'Target source unchanged during verification' ((Get-FileHash $source -Algorithm SHA256).Hash -eq $hash) "SHA256=$hash"
} catch { $script:failures++; $results.Add('- FAIL: verification exception: ' + $_.Exception.ToString()) }
$status = if ($script:failures -eq 0) { 'PASS' } else { 'FAIL' }
$lines = @('# Batch 457b verification', '', "Result: $status", '', 'Scope: target source, strict World compilation, and dedicated build DLL metadata.', '') + $results.ToArray() + @('', "Failures: $script:failures", '', 'Limits: simplified Chinese screening uses a limited indicator list. No game runtime or save/load testing. Usage-limit tool unavailable.')
[IO.File]::WriteAllLines($report,[string[]]$lines,(New-Object Text.UTF8Encoding($false)))
$results | ForEach-Object { Write-Output $_ }
if ($script:failures -ne 0) { exit 1 }
exit 0
