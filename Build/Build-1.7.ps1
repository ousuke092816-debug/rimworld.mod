param(
    [string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld',
    [string]$CompilerPath = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe',
    [string]$OutputDir,
    [switch]$WithWorld,
    [switch]$WithColony,
    [switch]$WithSmokeTests
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
if (-not (Test-Path -LiteralPath $CompilerPath -PathType Leaf)) { throw "C# compiler not found: $CompilerPath" }
if (-not (Test-Path -LiteralPath $GamePath -PathType Container)) { throw "RimWorld 1.7 directory not found: $GamePath" }

$versionFile = Join-Path $GamePath 'Version.txt'
$gameVersion = if (Test-Path -LiteralPath $versionFile) { (Get-Content -LiteralPath $versionFile -Raw).Trim() } else { 'UNKNOWN' }
$engineDll = Join-Path $GamePath 'Assembly-CSharp.dll'
if (-not (Test-Path -LiteralPath $engineDll -PathType Leaf)) {
    throw "RimWorld 1.7 WaylithCLR root Assembly-CSharp.dll not found under: $GamePath"
}

$referenceNames = @(
    'System.Private.CoreLib.dll',
    'System.Runtime.dll',
    'System.Collections.dll',
    'System.Linq.dll',
    'System.IO.dll',
    'System.IO.FileSystem.dll',
    'System.Security.Cryptography.dll',
    'System.Security.Cryptography.Primitives.dll',
    'System.Diagnostics.Process.dll',
    'System.ComponentModel.Primitives.dll',
    'System.Private.Uri.dll',
    'System.Reflection.dll',
    'System.Console.dll',
    'System.Runtime.Extensions.dll',
    'System.Private.Xml.dll',
    'System.Xml.ReaderWriter.dll',
    'System.Xml.XmlDocument.dll',
    'System.Xml.XPath.dll',
    'netstandard.dll',
    'Assembly-CSharp.dll',
    'UnityStubs.dll',
    'System.Xml.XmlSerializer.dll',
    'System.ObjectModel.dll',
    'System.Threading.dll',
    'System.Threading.Thread.dll',
    'System.ComponentModel.TypeConverter.dll',
    'System.Collections.NonGeneric.dll',
    'System.Collections.Specialized.dll',
    'System.Runtime.InteropServices.dll',
    'System.Numerics.Vectors.dll'
)

$compilerReferences = @(foreach ($name in $referenceNames) {
    $path = Join-Path $GamePath $name
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "RimWorld 1.7 reference not found: $path" }
    '/reference:' + $path
})

function Resolve-TargetDll([string]$DefaultRelative, [string]$FlatFileName) {
    if ([string]::IsNullOrWhiteSpace($OutputDir)) {
        $full = Join-Path $projectRoot $DefaultRelative
    } else {
        $full = Join-Path $OutputDir $FlatFileName
    }
    New-Item -ItemType Directory -Path (Split-Path $full -Parent) -Force | Out-Null
    return $full
}

function Invoke-CscBuild([string]$Label, [string]$OutDll, [string[]]$ExtraRefs, [string[]]$Sources) {
    if ($Sources.Count -eq 0) { throw "No source files found for $Label" }
    $args = @('/nologo', '/nostdlib+', '/target:library', '/langversion:5', '/optimize+', ('/out:' + $OutDll)) + $compilerReferences + $ExtraRefs + $Sources
    $rspFile = $OutDll + '.rsp'
    $rspLines = foreach ($a in $args) {
        if ($a -match '\s') { '"' + ($a -replace '"', '\"') + '"' } else { $a }
    }
    [IO.File]::WriteAllLines($rspFile, [string[]]$rspLines, (New-Object System.Text.UTF8Encoding($false)))
    $prevEap = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $diag = @(& $CompilerPath '/noconfig' ('@' + $rspFile) 2>&1 | ForEach-Object { $_.ToString() })
        $code = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $prevEap
        if (Test-Path -LiteralPath $rspFile) { Remove-Item -LiteralPath $rspFile -Force -ErrorAction SilentlyContinue }
    }
    foreach ($line in $diag) { Write-Output $line }
    if ($code -ne 0) { throw ("$Label build failed (exit $code): " + ($diag -join "`n")) }
    $hash = (Get-FileHash -LiteralPath $OutDll -Algorithm SHA256).Hash
    Write-Output ("Built {0}: {1} (SHA256={2})" -f $Label, $OutDll, $hash)
}

Write-Output ("Target RimWorld: {0} ({1})" -f $gameVersion, $GamePath)
Write-Output ("Assembly-CSharp SHA256: {0}" -f (Get-FileHash -LiteralPath $engineDll -Algorithm SHA256).Hash)
Write-Output ("Compiler SHA256: {0}" -f (Get-FileHash -LiteralPath $CompilerPath -Algorithm SHA256).Hash)

$coreDll = Resolve-TargetDll 'Mods\Inheritance.Core\Assemblies\Inheritance.Core.dll' 'Inheritance.Core.dll'
$coreSources = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Source\Core') -Filter '*.cs' -File | Sort-Object Name | ForEach-Object FullName)
Invoke-CscBuild 'Core' $coreDll @() $coreSources

$worldDll = $null
if ($WithWorld) {
    $worldDll = Resolve-TargetDll 'Mods\Inheritance.World\Assemblies\Inheritance.World.dll' 'Inheritance.World.dll'
    $worldSources = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Source\World') -Filter '*.cs' -File | Sort-Object Name | ForEach-Object FullName)
    Invoke-CscBuild 'World' $worldDll @('/reference:' + $coreDll) $worldSources
}

$colonyDll = $null
if ($WithColony) {
    $colonyDll = Resolve-TargetDll 'Mods\Inheritance.Colony\Assemblies\Inheritance.Colony.dll' 'Inheritance.Colony.dll'
    $colonySources = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Source\Colony') -Filter '*.cs' -File | Sort-Object Name | ForEach-Object FullName)
    Invoke-CscBuild 'Colony' $colonyDll @('/reference:' + $coreDll) $colonySources
}

if ($WithSmokeTests) {
    $smokeDll = Resolve-TargetDll 'Tests\SmokeMod\Assemblies\Inheritance.Smoke.dll' 'Inheritance.Smoke.dll'
    $smokeSources = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Tests\SmokeMod\Source') -Filter '*.cs' -File | Sort-Object Name | ForEach-Object FullName)
    Invoke-CscBuild 'SmokeMod' $smokeDll @('/reference:' + $coreDll) $smokeSources

    if ($WithWorld -and $worldDll) {
        $worldSmokeDll = Resolve-TargetDll 'Tests\WorldSmoke\Assemblies\Inheritance.WorldSmoke.dll' 'Inheritance.WorldSmoke.dll'
        $worldSmokeSources = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Tests\WorldSmoke\Source') -Filter '*.cs' -File | Sort-Object Name | ForEach-Object FullName)
        Invoke-CscBuild 'WorldSmoke' $worldSmokeDll @(('/reference:' + $coreDll), ('/reference:' + $worldDll)) $worldSmokeSources
    }

    if ($WithColony -and $colonyDll) {
        $colonySmokeDll = Resolve-TargetDll 'Tests\ColonySmoke\Assemblies\Inheritance.ColonySmoke.dll' 'Inheritance.ColonySmoke.dll'
        $colonySmokeSources = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Tests\ColonySmoke\Source') -Filter '*.cs' -File | Sort-Object Name | ForEach-Object FullName)
        Invoke-CscBuild 'ColonySmoke' $colonySmokeDll @(('/reference:' + $coreDll), ('/reference:' + $colonyDll)) $colonySmokeSources
    }
}
