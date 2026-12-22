$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$out = Join-Path $root 'work\batch128a\Batch128ATests.exe'
New-Item -ItemType Directory -Force -Path (Split-Path $out) | Out-Null
& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' /nologo /langversion:5 /warnaserror+ /target:exe ('/out:' + $out) /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\Core\PreWireLegacyCompatibilityAuditModel.cs') (Join-Path $PSScriptRoot 'Batch128ATests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Batch128A compilation failed.' }
$assembly = [Reflection.Assembly]::LoadFrom($out)
if ([int]$assembly.EntryPoint.Invoke($null, $null) -ne 0) { throw 'Batch128A tests failed.' }
