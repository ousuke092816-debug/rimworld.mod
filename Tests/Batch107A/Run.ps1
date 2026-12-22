$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$outDir = Join-Path $root 'work\batch107a-tests'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$exe = Join-Path $outDir 'ValidatorTests.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
& $compiler /nologo /warnaserror+ /langversion:5 /target:exe ("/out:" + $exe) /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\Core\RimWorld17DefCrossReferenceValidator.cs') (Join-Path $PSScriptRoot 'ValidatorTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Batch 107A test compilation failed.' }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$assembly.EntryPoint.Invoke($null, $null)
