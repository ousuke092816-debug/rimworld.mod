$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$outDir = Join-Path $root 'work\batch125a-tests'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$exe = Join-Path $outDir ('Batch125A-' + [Guid]::NewGuid().ToString('N') + '.exe')
& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe ("/out:$exe") /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\Core\LocalizationKeyCoverageGateModel.cs') (Join-Path $PSScriptRoot 'LocalizationGateTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Batch 125A compilation failed' }
$assembly = [Reflection.Assembly]::LoadFile($exe)
$arguments = New-Object object[] 1
$arguments[0] = [string[]]@($outDir, (Join-Path $root 'Mods'))
$assembly.EntryPoint.Invoke($null, $arguments)
