$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$output = Join-Path $root 'work\batch74a-tests'
New-Item -ItemType Directory -Force -Path $output | Out-Null
$exe = Join-Path $output 'Batch74ATests.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
& $compiler /nologo /langversion:5 /warnaserror+ /target:exe "/out:$exe" /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\Colony\BeginnerTutorialProgressModel.cs') (Join-Path $PSScriptRoot 'BeginnerTutorialTests.cs')
if ($LASTEXITCODE -ne 0) { throw "Batch 74A compilation failed: $LASTEXITCODE" }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$exitCode = [int]$assembly.EntryPoint.Invoke($null, $null)
if ($exitCode -ne 0) { throw "Batch 74A tests failed: $exitCode" }
