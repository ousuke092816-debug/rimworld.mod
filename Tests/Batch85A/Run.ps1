$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$output = Join-Path $root 'work\batch85a-tests'
New-Item -ItemType Directory -Force -Path $output | Out-Null
$exe = Join-Path $output 'Batch85ATests.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
& $compiler /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe ('/out:' + $exe) /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\Colony\ConvoyScheduleOptimizerModel.cs') (Join-Path $PSScriptRoot 'Batch85ATests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Batch 85A compilation failed.' }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$code = [int]$assembly.EntryPoint.Invoke($null, $null)
if ($code -ne 0) { throw 'Batch 85A tests failed.' }
