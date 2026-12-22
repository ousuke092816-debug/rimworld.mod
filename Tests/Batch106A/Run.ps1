$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$output = Join-Path $root 'work\batch106a-tests'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$exe = Join-Path $output 'Batch106ATests.exe'
& $compiler /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe "/out:$exe" /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\World\RimWorld17QuestRewardInjectorModel.cs') (Join-Path $PSScriptRoot 'Batch106ATests.cs')
if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $LASTEXITCODE" }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
$assembly.EntryPoint.Invoke($null, $null) | Out-Null
