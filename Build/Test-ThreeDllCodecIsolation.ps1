param(
    [string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld',
    [string]$OutputDir = 'C:\Inheritance\work\fix07-three-dll'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
& (Join-Path $PSScriptRoot 'Build-1.7.ps1') -GamePath $GamePath -WithWorld -WithColony -OutputDir $OutputDir
# Stage the installed self-contained runtime. No game entry point is executed.
Get-ChildItem -LiteralPath $GamePath -Filter '*.dll' -File | Copy-Item -Destination $OutputDir
Copy-Item -LiteralPath (Join-Path $GamePath 'RimWorld.runtimeconfig.json') -Destination (Join-Path $OutputDir 'CodecFix.runtimeconfig.json')
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$refs = @('System.Private.CoreLib.dll', 'System.Runtime.dll', 'System.Collections.dll', 'System.Console.dll', 'System.Reflection.dll', 'Inheritance.Core.dll', 'Inheritance.World.dll', 'Inheritance.Colony.dll')
$refArgs = @($refs | ForEach-Object { '/reference:' + (Join-Path $OutputDir $_) })
& $compiler /nologo /noconfig /nostdlib+ /langversion:5 /warnaserror+ /target:exe ('/out:' + (Join-Path $OutputDir 'CodecFix.dll')) $refArgs (Join-Path $root 'Tests\ThreeDllCodecIsolation.cs')
if ($LASTEXITCODE -ne 0) { throw 'Codec isolation harness compilation failed' }
Push-Location $OutputDir
try { & dotnet exec --runtimeconfig CodecFix.runtimeconfig.json CodecFix.dll; if ($LASTEXITCODE -ne 0) { throw "Codec isolation failed with exit code $LASTEXITCODE" } }
finally { Pop-Location }
