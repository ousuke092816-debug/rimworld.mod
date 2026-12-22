$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$output = Join-Path $root 'work\batch82a-tests'
New-Item -ItemType Directory -Force -Path $output | Out-Null
$exe = Join-Path $output 'Batch82ATests.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
& $compiler /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe ('/out:' + $exe) /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\World\IntelligenceAndTrustModel.cs') (Join-Path $PSScriptRoot 'IntelligenceAndTrustTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Batch 82A compilation failed.' }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$assembly.EntryPoint.Invoke($null, $null) | Out-Null
