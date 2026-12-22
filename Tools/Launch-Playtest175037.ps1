[CmdletBinding()]
param(
    [string]$GamePath = "C:\Program Files (x86)\Steam\steamapps\common\RimWorld",
    [string]$StagingModsDir = "C:\Inheritance\work\staging-mods-175036",
    [string]$RuntimeDir = "C:\Inheritance\work\native-smoke-175036\runtime",
    [string]$SaveDataDir = "C:\Inheritance\work\playtest-175037-savedata",
    [switch]$ResetSaveData,
    [switch]$SyncRuntime,
    [switch]$PrepareOnly
)

$ErrorActionPreference = "Stop"

Write-Host "=== 継承圏（Inheritance Sphere）安全・隔離プレイテスト起動ツール ==="
Write-Host "実 Steam Mods/ および通常セーブ（AppData\LocalLow）には一切触れません。"

if (-not (Test-Path -LiteralPath (Join-Path $StagingModsDir "Inheritance.Core\Assemblies\Inheritance.Core.dll"))) {
    Write-Host "[1/4] ステージングMODを生成しています..."
    & powershell -NoProfile -ExecutionPolicy Bypass -File "C:\Inheritance\Tools\Stage-Mod175036.ps1" -IncludeGeneratedContent -SkipPackExport
    if ($LASTEXITCODE -ne 0) { throw "Stage-Mod175036.ps1 failed" }
}

if ($SyncRuntime -or -not (Test-Path -LiteralPath (Join-Path $RuntimeDir "RimWorld.exe"))) {
    Write-Host "[2/4] 隔離 RimWorld 1.7 ランタイムを同期しています..."
    New-Item -ItemType Directory -Force -Path $RuntimeDir | Out-Null
    & robocopy $GamePath $RuntimeDir /MIR /MT:16 /NFL /NDL /NJH /NJS /NP /XD (Join-Path $GamePath "Mods") (Join-Path $RuntimeDir "Mods") | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy failed ($LASTEXITCODE)" }
}

Write-Host "[3/4] ステージ済み 3 MOD を隔離ランタイムへ配置しています..."
$runtimeMods = Join-Path $RuntimeDir "Mods"
New-Item -ItemType Directory -Force -Path $runtimeMods | Out-Null
foreach ($m in @("Inheritance.Core", "Inheritance.World", "Inheritance.Colony")) {
    $dst = Join-Path $runtimeMods $m
    if (Test-Path -LiteralPath $dst) { Remove-Item -LiteralPath $dst -Recurse -Force }
    Copy-Item -LiteralPath (Join-Path $StagingModsDir $m) -Destination $dst -Recurse -Force
}

if ($ResetSaveData -and (Test-Path -LiteralPath $SaveDataDir)) {
    Remove-Item -LiteralPath $SaveDataDir -Recurse -Force
}
$cfgDir = Join-Path $SaveDataDir "Config"
New-Item -ItemType Directory -Force -Path $cfgDir | Out-Null

$modsCfgPath = Join-Path $cfgDir "ModsConfig.xml"
if (-not (Test-Path -LiteralPath $modsCfgPath)) {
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
  </activeMods>
  <knownExpansions>
    <li>ludeon.rimworld.royalty</li>
    <li>ludeon.rimworld.ideology</li>
    <li>ludeon.rimworld.biotech</li>
    <li>ludeon.rimworld.odyssey</li>
  </knownExpansions>
</ModsConfigData>
"@
    [IO.File]::WriteAllText($modsCfgPath, $modsCfg, (New-Object System.Text.UTF8Encoding($false)))
}

$prefsPath = Join-Path $cfgDir "Prefs.xml"
if (-not (Test-Path -LiteralPath $prefsPath)) {
    $prefs = @"
<?xml version="1.0" encoding="utf-8"?>
<PrefsData>
  <langFolderName>Japanese (日本語)</langFolderName>
  <devMode>True</devMode>
  <screenWidth>1600</screenWidth>
  <screenHeight>900</screenHeight>
  <fullscreen>False</fullscreen>
  <uiScale>1</uiScale>
</PrefsData>
"@
    [IO.File]::WriteAllText($prefsPath, $prefs, (New-Object System.Text.UTF8Encoding($false)))
}

Write-Host "[4/4] 隔離セーブ領域: $SaveDataDir"
if ($PrepareOnly) {
    Write-Output "PLAYTEST_PREPARED_OK runtime=$RuntimeDir savedata=$SaveDataDir"
    exit 0
}

$rwExe = Join-Path $RuntimeDir "RimWorld.exe"
$playLog = Join-Path $SaveDataDir "Player.log"
Write-Host "RimWorld 1.7 を通常ウィンドウで起動します（ログ: $playLog）..."
Start-Process -FilePath $rwExe -ArgumentList @("-savedatafolder=$SaveDataDir", "-logFile", $playLog) -WorkingDirectory $RuntimeDir
Write-Output "PLAYTEST_LAUNCHED exe=$rwExe savedata=$SaveDataDir log=$playLog"
