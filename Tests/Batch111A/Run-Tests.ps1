$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$outDir = Join-Path $root 'work\batch111a-tests'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$exe = Join-Path $outDir 'Batch111ATests.exe'
& $compiler /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe ('/out:' + $exe) /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\Core\CultureHediffAndBionicXmlExporter.cs') (Join-Path $PSScriptRoot 'CultureHediffAndBionicXmlExporterTests.cs')
if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $LASTEXITCODE" }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$exitCode = [int]$assembly.EntryPoint.Invoke($null, @())
if ($exitCode -ne 0) { throw "Batch 111A tests failed: $exitCode" }
