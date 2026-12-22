$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$output = Join-Path $root 'work\batch73a-safety'
New-Item -ItemType Directory -Force -Path $output | Out-Null
$exe = Join-Path $output 'Batch73ASafetyTests.exe'
& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe ('/out:' + $exe) /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll (Join-Path $root 'Source\World\SafeModStagingDeployModel.cs') (Join-Path $PSScriptRoot 'Batch73ASafetyTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Batch 73A safety compilation failed.' }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
if ([int]$assembly.EntryPoint.Invoke($null, $null) -ne 0) { throw 'Batch 73A safety tests failed.' }
