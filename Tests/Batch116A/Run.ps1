$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$output = Join-Path $root 'work\batch116a-tests'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$exe = Join-Path $output 'Batch116ATests.exe'
& $compiler /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe "/out:$exe" /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\Core\CultureContentCatalogueModel.cs') (Join-Path $root 'Source\Core\CultureSoundAndEffectRefModel.cs') (Join-Path $PSScriptRoot 'Batch116ATests.cs')
if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $LASTEXITCODE" }
$assembly = [System.Reflection.Assembly]::LoadFile($exe)
try { $assembly.EntryPoint.Invoke($null, @()) | Out-Null }
catch { throw $_.Exception.GetBaseException() }
