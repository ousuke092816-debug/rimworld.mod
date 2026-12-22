$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$outDir = Join-Path $root 'work\batch127a-tests'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$exe = Join-Path $outDir 'Batch127A.Tests.exe'
& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe ("/out:$exe") /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\World\NativeSmokeTestScenarioMatrixModel.cs') (Join-Path $PSScriptRoot 'Batch127ATests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Batch 127A compilation failed' }
$assembly = [Reflection.Assembly]::LoadFile($exe)
$assembly.EntryPoint.Invoke($null, @())
