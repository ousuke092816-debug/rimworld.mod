[CmdletBinding()]
param(
    [switch]$PrepareOnly,
    [ValidateSet('All','Glider','Ingestor','MembraneShield','PressureSpitter','HardenedShell','Carrier','NodeCommander','GreatReductionBed','OvermindBoss')]
    [string]$SwarmUnit = 'All',
    [ValidateRange(1, 8)]
    [int]$CountPerType = 3,
    [string]$StagingModsDir = 'C:\Inheritance\work\s12cs',
    [string]$RuntimeDir = 'C:\Inheritance\work\visual-capture-runtime',
    [string]$DemoDataDir = 'C:\Inheritance\work\swarm-battle-demo-data'
)

$ErrorActionPreference = 'Stop'
$gameSrc = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'

# Avoid DLL lock if another demo window is currently open in $RuntimeDir
$baseRuntime = $RuntimeDir
$suffix = 1
while (@(Get-Process -Name RimWorld -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq "$RuntimeDir\RimWorld.exe" }).Count -gt 0) {
    $suffix++
    $RuntimeDir = "$baseRuntime-live$suffix"
}

# 1. Sync isolated runtime & staged mods
if (!(Test-Path "$RuntimeDir\RimWorld.exe")) {
    New-Item -ItemType Directory -Force -Path $RuntimeDir | Out-Null
    & robocopy $gameSrc $RuntimeDir /MIR /MT:16 /NFL /NDL /NJH /NJS /NP /XD "$gameSrc\Mods" "$RuntimeDir\Mods" | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Runtime sync failed ($LASTEXITCODE)" }
}
$modsDir = Join-Path $RuntimeDir 'Mods'
New-Item -ItemType Directory -Force -Path $modsDir | Out-Null
foreach ($m in @('Inheritance.Core', 'Inheritance.World', 'Inheritance.Colony')) {
    $dst = Join-Path $modsDir $m
    if (Test-Path $dst) { Remove-Item $dst -Recurse -Force }
    Copy-Item (Join-Path $StagingModsDir $m) $dst -Recurse -Force
}

# 2. Build VisualCaptureMod (with -inh-battle-demo)
$vcDir = Join-Path $modsDir 'Inheritance.VisualCapture'
New-Item -ItemType Directory -Force -Path "$vcDir\About", "$vcDir\Assemblies" | Out-Null
$aboutXml = @"
<?xml version="1.0" encoding="utf-8"?>
<ModMetaData>
  <name>Inheritance Visual Capture (Test Only)</name>
  <author>Antigravity</author>
  <packageId>inheritance.visualcapture</packageId>
  <supportedVersions><li>1.7</li></supportedVersions>
  <description>Interactive Swarm battle demo and visual capture harness.</description>
</ModMetaData>
"@
[System.IO.File]::WriteAllText("$vcDir\About\About.xml", $aboutXml, (New-Object System.Text.UTF8Encoding($false)))

$refNames = @(
    'System.Private.CoreLib.dll','System.Runtime.dll','System.Collections.dll','System.Linq.dll',
    'System.IO.dll','System.IO.FileSystem.dll','System.Security.Cryptography.dll','System.Security.Cryptography.Primitives.dll',
    'System.Diagnostics.Process.dll','System.ComponentModel.Primitives.dll','System.Private.Uri.dll','System.Reflection.dll',
    'System.Console.dll','System.Runtime.Extensions.dll','System.Private.Xml.dll','System.Xml.ReaderWriter.dll',
    'System.Xml.XmlDocument.dll','System.Xml.XPath.dll','netstandard.dll','Assembly-CSharp.dll','UnityStubs.dll',
    'System.Xml.XmlSerializer.dll','System.ObjectModel.dll','System.Threading.dll','System.Threading.Thread.dll',
    'System.ComponentModel.TypeConverter.dll','System.Collections.NonGeneric.dll','System.Collections.Specialized.dll',
    'System.Runtime.InteropServices.dll','System.Numerics.Vectors.dll'
)
$refs = @(foreach ($rn in $refNames) { "/reference:$gameSrc\$rn" }) + @(
    "/reference:$StagingModsDir\Inheritance.Core\Assemblies\Inheritance.Core.dll",
    "/reference:$StagingModsDir\Inheritance.World\Assemblies\Inheritance.World.dll"
)
$vcSrc = Join-Path $PSScriptRoot 'VisualCaptureMod\VisualCaptureMod.cs'
$vcDll = "$vcDir\Assemblies\Inheritance.VisualCapture.dll"
& $csc /nologo /nostdlib+ /noconfig /target:library /langversion:5 /warn:4 /warnaserror+ /out:$vcDll $refs $vcSrc
if ($LASTEXITCODE -ne 0) { throw "VisualCaptureMod compile failed ($LASTEXITCODE)" }

# 3. Configure isolated SaveData (Japanese, 4 DLC, 1600x900 windowed, DevMode ON so user can inspect freely)
$cfgDir = Join-Path $DemoDataDir 'Config'
New-Item -ItemType Directory -Force -Path $cfgDir | Out-Null
$modsCfg = @"
<?xml version="1.0" encoding="utf-8"?>
<ModsConfigData>
  <version>1.7.5041 rev1065</version>
  <activeMods>
    <li>ludeon.rimworld</li>
    <li>ludeon.rimworld.royalty</li>
    <li>ludeon.rimworld.ideology</li>
    <li>ludeon.rimworld.biotech</li>
    <li>ludeon.rimworld.odyssey</li>
    <li>inheritance.core</li>
    <li>inheritance.world</li>
    <li>inheritance.colony</li>
    <li>inheritance.visualcapture</li>
  </activeMods>
  <knownExpansions>
    <li>ludeon.rimworld.royalty</li>
    <li>ludeon.rimworld.ideology</li>
    <li>ludeon.rimworld.biotech</li>
    <li>ludeon.rimworld.odyssey</li>
  </knownExpansions>
</ModsConfigData>
"@
$prefsXml = @"
<?xml version="1.0" encoding="utf-8"?>
<PrefsData>
  <volumeGame>0.65</volumeGame>
  <volumeMusic>0.15</volumeMusic>
  <volumeAmbient>0.2</volumeAmbient>
  <screenWidth>1600</screenWidth>
  <screenHeight>900</screenHeight>
  <fullscreen>False</fullscreen>
  <uiScale>1</uiScale>
  <langFolderName>Japanese (日本語)</langFolderName>
  <devMode>False</devMode>
  <runInBackground>True</runInBackground>
</PrefsData>
"@
[System.IO.File]::WriteAllText("$cfgDir\ModsConfig.xml", $modsCfg, (New-Object System.Text.UTF8Encoding($false)))
[System.IO.File]::WriteAllText("$cfgDir\Prefs.xml", $prefsXml, (New-Object System.Text.UTF8Encoding($false)))

Write-Host "SWARM_BATTLE_DEMO_PREPARED_OK unit=$SwarmUnit countPerType=$CountPerType"
if (!$PrepareOnly) {
    Start-Process -FilePath "$RuntimeDir\RimWorld.exe" -ArgumentList @(
        "-savedatafolder=$DemoDataDir",
        "-logFile", "$DemoDataDir\Player.log",
        "-quicktest",
        "-inh-battle-demo",
        "-inh-battle-unit=$SwarmUnit",
        "-inh-battle-count=$CountPerType"
    ) -WorkingDirectory $RuntimeDir
    Write-Host "SWARM_BATTLE_DEMO_LAUNCHED unit=$SwarmUnit countPerType=$CountPerType"
}
