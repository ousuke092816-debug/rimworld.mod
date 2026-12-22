$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$output = Join-Path $root 'work\batch112a'
New-Item -ItemType Directory -Force -Path $output | Out-Null
$exe = Join-Path $output 'CultureBackstoryTests.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
& $compiler /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe ("/out:" + $exe) /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\Core\CultureBackstoryXmlExporter.cs') (Join-Path $PSScriptRoot 'CultureBackstoryXmlExporterTests.cs')
if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $LASTEXITCODE" }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$result = [int]$assembly.EntryPoint.Invoke($null, @())
if ($result -ne 0) { throw "Batch 112A tests failed: $result" }
