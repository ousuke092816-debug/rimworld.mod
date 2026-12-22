param(
 [string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld',
 [string[]]$Dlc = @()
)
$ErrorActionPreference = 'Stop'
foreach ($item in $Dlc) { if ($item -cnotin @('Royalty','Ideology','Biotech','Odyssey')) { throw "Unsupported DLC: $item" } }
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261219-wave10'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$run = Join-Path $out ('476a-run-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run | Out-Null
$report = Join-Path $out '476a-ApiCompat175041V3Report.md'
$csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$version = (Get-Content -LiteralPath (Join-Path $GamePath 'Version.txt') -Raw).Trim()
if ($version -ne '1.7.5041 rev1065') { throw "Unexpected game version: $version" }
$names = @('System.Private.CoreLib.dll','System.Runtime.dll','System.Collections.dll','System.Linq.dll','System.IO.dll','System.IO.FileSystem.dll','System.Security.Cryptography.dll','System.Security.Cryptography.Primitives.dll','System.Diagnostics.Process.dll','System.ComponentModel.Primitives.dll','System.Private.Uri.dll','System.Reflection.dll','System.Console.dll','System.Runtime.Extensions.dll','System.Private.Xml.dll','System.Xml.ReaderWriter.dll','System.Xml.XmlDocument.dll','System.Xml.XPath.dll','netstandard.dll','Assembly-CSharp.dll','UnityStubs.dll','System.Xml.XmlSerializer.dll','System.ObjectModel.dll','System.Threading.dll','System.Threading.Thread.dll','System.ComponentModel.TypeConverter.dll','System.Collections.NonGeneric.dll','System.Collections.Specialized.dll','System.Runtime.InteropServices.dll','System.Numerics.Vectors.dll')
$refs = @(); foreach ($name in $names) { $p = Join-Path $GamePath $name; if (!(Test-Path -LiteralPath $p -PathType Leaf)) { throw "Missing reference: $p" }; $refs += '/reference:' + $p }
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# 476a API compatibility audit')
$lines.Add('')
$lines.Add(('Game: {0}; Assembly-CSharp SHA-256: `{1}`' -f $version,(Get-FileHash -LiteralPath (Join-Path $GamePath 'Assembly-CSharp.dll') -Algorithm SHA256).Hash))
$lines.Add(('Compiler SHA-256: `{0}`; run artifacts: `{1}`' -f (Get-FileHash -LiteralPath $csc -Algorithm SHA256).Hash,$run))
$lines.Add(('DLC input: {0}' -f ($Dlc -join ', ')))
$lines.Add('Static C# references are resolved by the compiler against the actual game metadata, including overload signatures and accessibility. Compile errors can have causes other than API incompatibility.')
$failed = $false
foreach ($part in @('Core','World','Colony')) {
 $files = @(Get-ChildItem -LiteralPath (Join-Path $root ('Source\' + $part)) -Filter '*.cs' -File | Sort-Object Name)
 if ($files.Count -eq 0) { throw "No source files: $part" }
 $dll = Join-Path $run ($part + '.dll')
 $extra = @(); if ($part -ne 'Core') { $extra += '/reference:' + (Join-Path $run 'Core.dll') }
 $args = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+',('/out:' + $dll)) + $refs + $extra + @($files | ForEach-Object { $_.FullName })
 $old = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
 try { $diag = @(& $csc @args 2>&1 | ForEach-Object { $_.ToString() }); $code = $LASTEXITCODE } finally { $ErrorActionPreference = $old }
 [IO.File]::WriteAllLines((Join-Path $run ($part + '-diagnostics.txt')), [string[]]$diag, (New-Object Text.UTF8Encoding($false)))
 $lines.Add(('## {0}: exit {1}; source files {2}; diagnostics {3}' -f $part,$code,$files.Count,$diag.Count))
 foreach ($d in $diag) { $lines.Add('    ' + $d) }
 if ($code -ne 0 -or $diag.Count -ne 0) { $failed = $true; if ($part -eq 'Core') { break } }
}
$lines.Add('')
$lines.Add('Scope: source compiled under the normal build configuration only. Reflection names, dynamically constructed calls, runtime behavior, other conditional compilation configurations, binary compatibility and DLC runtime combinations are not proven. No 5037 comparison is made.')
$lines.Add(('Result: {0}' -f $(if ($failed) { 'FAIL: inspect diagnostics' } else { 'PASS: static compilation; limitations above apply' })))
[IO.File]::WriteAllLines($report,$lines,(New-Object Text.UTF8Encoding($false)))
Write-Output "Report: $report"
if ($failed) { exit 1 }
