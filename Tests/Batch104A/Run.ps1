$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$output = Join-Path $root 'work\batch104a-tests'
New-Item -ItemType Directory -Force -Path $output | Out-Null
$exe = Join-Path $output 'Batch104ATests.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
& $compiler /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe ('/out:' + $exe) /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\World\RimWorld17CaravanFormationBridge.cs') (Join-Path $PSScriptRoot 'Batch104ATests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Batch 104A compilation failed.' }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
if ([int]$assembly.EntryPoint.Invoke($null, $null) -ne 0) { throw 'Batch 104A tests failed.' }
