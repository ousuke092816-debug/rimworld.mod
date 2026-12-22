$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$output = Join-Path $root 'work\batch123a-tests'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$exe = Join-Path $output 'Batch123ATests.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
& $compiler /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe "/out:$exe" /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\World\CampaignVictoryArcModel.cs') (Join-Path $root 'Source\World\EndgameCrisisBalanceSimulatorModel.cs') (Join-Path $PSScriptRoot 'Batch123ATests.cs')
if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $LASTEXITCODE" }
$assembly = [System.Reflection.Assembly]::LoadFile($exe)
try { $assembly.EntryPoint.Invoke($null, @()) | Out-Null }
catch { throw $_.Exception.GetBaseException() }
