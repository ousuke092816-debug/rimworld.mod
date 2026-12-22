$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$outDir = Join-Path $root 'work\batch124a-tests'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$exe = Join-Path $outDir 'Batch124A.Tests.exe'
& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe ("/out:$exe") /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\Colony\DelegatedDisasterRecoveryModel.cs') (Join-Path $PSScriptRoot 'Batch124ATests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Batch 124A compilation failed' }
$assembly = [Reflection.Assembly]::LoadFile($exe)
$code = [int]$assembly.EntryPoint.Invoke($null, @())
if ($code -ne 0) { throw "Batch 124A tests failed: $code" }
