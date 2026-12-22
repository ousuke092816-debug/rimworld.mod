[CmdletBinding()]
param(
    [ValidateRange(1, 7)]
    [int]$Scenario = 1,
    [string]$GamePath = "C:\Program Files (x86)\Steam\steamapps\common\RimWorld",
    [string]$StagingModsDir = "C:\Inheritance\work\staging-mods-175036",
    [string]$Batch129bDir = "C:\Inheritance\work\generated-packs-175033\batch129b",
    [string]$SmokeBuildDir = "C:\Inheritance\work\build-175036-wired-verify",
    [string]$WorkDir = "C:\Inheritance\work\native-smoke-175036",
    [switch]$WithFullContent,
    [switch]$SkipRuntimeSync,
    [int]$TimeoutSeconds = 90
)

$ErrorActionPreference = "Stop"
$projectRoot = Split-Path $PSScriptRoot -Parent
$runtimeDir = Join-Path $WorkDir "runtime"
New-Item -ItemType Directory -Force -Path $WorkDir, $runtimeDir | Out-Null

# 1. Sync isolated RimWorld 1.7.5041 runtime (never modifies Steam install)
if (-not $SkipRuntimeSync -or -not (Test-Path -LiteralPath (Join-Path $runtimeDir "RimWorld.exe"))) {
    Write-Host "[1/5] Syncing isolated RimWorld 1.7.5041 runtime to $runtimeDir ..."
    $rcArgs = @($GamePath, $runtimeDir, "/MIR", "/MT:16", "/NFL", "/NDL", "/NJH", "/NJS", "/NP", "/XD", (Join-Path $GamePath "Mods"), (Join-Path $runtimeDir "Mods"))
    & robocopy @rcArgs | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy failed with exit code $LASTEXITCODE" }
}

# 2. Populate isolated runtime/Mods from staged 1.7.5041 build
Write-Host "[2/5] Staging Mods into isolated runtime (WithFullContent=$WithFullContent)..."
$runtimeMods = Join-Path $runtimeDir "Mods"
if (Test-Path -LiteralPath $runtimeMods) { Remove-Item -LiteralPath $runtimeMods -Recurse -Force }
New-Item -ItemType Directory -Force -Path $runtimeMods | Out-Null

foreach ($m in @("Inheritance.Core", "Inheritance.World", "Inheritance.Colony")) {
    Copy-Item -LiteralPath (Join-Path $StagingModsDir $m) -Destination (Join-Path $runtimeMods $m) -Recurse -Force
}

# Mount Inheritance.Smoke for automated -inh-smoke verification & clean exit
$smokeDst = Join-Path $runtimeMods "Inheritance.Smoke"
Copy-Item -LiteralPath (Join-Path $projectRoot "Tests\SmokeMod") -Destination $smokeDst -Recurse -Force
New-Item -ItemType Directory -Force -Path (Join-Path $smokeDst "Assemblies") | Out-Null
Copy-Item -LiteralPath (Join-Path $SmokeBuildDir "Inheritance.Smoke.dll") -Destination (Join-Path $smokeDst "Assemblies\Inheritance.Smoke.dll") -Force
$smokeAboutPath = Join-Path $smokeDst "About\About.xml"
if (Test-Path -LiteralPath $smokeAboutPath) {
    $sa = Get-Content -LiteralPath $smokeAboutPath -Raw -Encoding UTF8
    $sa = $sa -replace '<li>1\.6</li>', '<li>1.7</li>'
    Set-Content -LiteralPath $smokeAboutPath -Value $sa -Encoding UTF8
}

function Copy-FileSafe([string]$src, [string]$dst) {
    if (-not (Test-Path -LiteralPath $src)) { throw "Missing batch129b artifact: $src" }
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dst) | Out-Null
    Copy-Item -LiteralPath $src -Destination $dst -Force
}

# An enriched stage already contains the generated packs. Recopying batch129b
# would reset the staged genes, xenotypes, equipment and scenarios.
$manifestPath = Join-Path $StagingModsDir 'StagingManifest.json'
$manifest = if (Test-Path -LiteralPath $manifestPath) { Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json }
if ($WithFullContent -and $manifest.FullContent) {
    foreach ($entry in $manifest.Files) {
        $copy = Join-Path $runtimeMods $entry.RelativePath
        if ((Get-FileHash -LiteralPath $copy).Hash -ne $entry.Sha256) { throw "Staged file changed: $copy" }
    }
    Write-Host "Verified $($manifest.Files.Count) staged files in isolated runtime."
} elseif ($WithFullContent) {
    $coreDst = Join-Path $runtimeMods "Inheritance.Core"
    $worldDst = Join-Path $runtimeMods "Inheritance.World"

    # Core Defs (including DLC-gated via MayRequire)
    $cultures = @("Forge", "Irontree", "Skymark", "Starmound", "Tidering", "Whitecrown")
    foreach ($c in $cultures) {
        Copy-FileSafe (Join-Path $Batch129bDir "Inheritance.Architecture.$c\Defs\ThingDefs\Inheritance_Architecture_$c.xml") (Join-Path $coreDst "Defs\Inheritance_17\Architecture_$c.xml")
        Copy-FileSafe (Join-Path $Batch129bDir "Inheritance.Arsenal.$c\Defs\ThingDefs\Inheritance_Arsenal_$c.xml") (Join-Path $coreDst "Defs\Inheritance_17\Arsenal_$c.xml")
        Copy-FileSafe (Join-Path $Batch129bDir "Inheritance.Architecture.$c\Languages\English\Keyed\Inheritance_Content_${c}_Keys.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Arch_${c}_Keys.xml")
        Copy-FileSafe (Join-Path $Batch129bDir "Inheritance.Architecture.$c\Languages\Japanese\Keyed\Inheritance_Content_${c}_Keys.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Arch_${c}_Keys.xml")
        Copy-FileSafe (Join-Path $Batch129bDir "Inheritance.Arsenal.$c\Languages\English\Keyed\Inheritance_Content_${c}_Keys.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Arsenal_${c}_Keys.xml")
        Copy-FileSafe (Join-Path $Batch129bDir "Inheritance.Arsenal.$c\Languages\Japanese\Keyed\Inheritance_Content_${c}_Keys.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Arsenal_${c}_Keys.xml")
        Copy-FileSafe (Join-Path $Batch129bDir "Inheritance.Species.$c\Languages\English\Keyed\Inheritance_Species_${c}_Keys.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Species_${c}_Keys.xml")
        Copy-FileSafe (Join-Path $Batch129bDir "Inheritance.Species.$c\Languages\Japanese\Keyed\Inheritance_Species_${c}_Keys.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Species_${c}_Keys.xml")
    }
    Copy-FileSafe (Join-Path $Batch129bDir "Inheritance.Genes\Defs\GeneDefs\Inheritance_Genes_300.xml") (Join-Path $coreDst "Defs\Inheritance_17\Genes_300.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Inheritance.Genes\Defs\XenotypeDefs\Inheritance_Xenotypes_16.xml") (Join-Path $coreDst "Defs\Inheritance_17\Xenotypes_16.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Inheritance.Genes\Languages\English\Keyed\Inheritance_Genes_Keys.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Genes_Keys.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Inheritance.Genes\Languages\Japanese\Keyed\Inheritance_Genes_Keys.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Genes_Keys.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Inheritance.Genes\Languages\English\Keyed\Inheritance_Xenotypes_Keys.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Xenotypes_Keys.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Inheritance.Genes\Languages\Japanese\Keyed\Inheritance_Xenotypes_Keys.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Xenotypes_Keys.xml")

    Copy-FileSafe (Join-Path $Batch129bDir "CultureCatalogue\Recipes.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureRecipes.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Research\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureResearch.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Research\Scenarios.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureScenarios.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Ideology\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureIdeology.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Style\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureStyles.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Royalty\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureTitles.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Thoughts\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureThoughts.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Hediffs\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureHediffs.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Backstories\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureBackstories.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "NeedAndJoy\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureNeedAndJoy.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "ArtTale\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\CultureArtAndTales.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Appearance\Defs.xml") (Join-Path $coreDst "Defs\Inheritance_17\SpeciesHarOptional.xml")

    # Core Patches & Languages
    Copy-FileSafe (Join-Path $Batch129bDir "Patches\IdeologyStyles.xml") (Join-Path $coreDst "Patches\IdeologyStyles.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Research\Languages\English.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Research.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Research\Languages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Research.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Research\ScenarioLanguages\English.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Scenarios.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Research\ScenarioLanguages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Scenarios.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Ideology\Keyed\English.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Ideology.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Ideology\Keyed\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Ideology.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Royalty\Languages\English.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_Royalty.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Royalty\Languages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_Royalty.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "ArtTale\Languages\English.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_ArtTale.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "ArtTale\Languages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_ArtTale.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "RichLore\Keyed\English.xml") (Join-Path $coreDst "Languages\English\Keyed\INH_RichLore.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "RichLore\Keyed\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\Keyed\INH_RichLore.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Thoughts\Languages\English.xml") (Join-Path $coreDst "Languages\English\DefInjected\ThoughtDef\INH_Thoughts.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Thoughts\Languages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\DefInjected\ThoughtDef\INH_Thoughts.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Hediffs\Languages\English.xml") (Join-Path $coreDst "Languages\English\DefInjected\HediffDef\INH_Hediffs.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Hediffs\Languages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\DefInjected\HediffDef\INH_Hediffs.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Backstories\Languages\English.xml") (Join-Path $coreDst "Languages\English\DefInjected\BackstoryDef\INH_Backstories.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Backstories\Languages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\DefInjected\BackstoryDef\INH_Backstories.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "NeedAndJoy\JoyLanguages\English.xml") (Join-Path $coreDst "Languages\English\DefInjected\JoyKindDef\INH_JoyKinds.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "NeedAndJoy\JoyLanguages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\DefInjected\JoyKindDef\INH_JoyKinds.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "NeedAndJoy\RoomRoleLanguages\English.xml") (Join-Path $coreDst "Languages\English\DefInjected\RoomRoleDef\INH_RoomRoles.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "NeedAndJoy\RoomRoleLanguages\Japanese.xml") (Join-Path $coreDst "Languages\Japanese\DefInjected\RoomRoleDef\INH_RoomRoles.xml")

    # World Defs, Patches & Languages
    Copy-FileSafe (Join-Path $Batch129bDir "Faction\Defs.xml") (Join-Path $worldDst "Defs\Inheritance_17\FactionsAndIncidents.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "WorldObjects\Defs.xml") (Join-Path $worldDst "Defs\Inheritance_17\WorldObjectsAndSites.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Traders\Defs.xml") (Join-Path $worldDst "Defs\Inheritance_17\CultureTraders.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Quests\Defs.xml") (Join-Path $worldDst "Defs\Inheritance_17\CulturalQuests.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "SwarmResearch\Defs.xml") (Join-Path $worldDst "Defs\Inheritance_17\SwarmResearch.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "OdysseyRelays\Defs.xml") (Join-Path $worldDst "Defs\Inheritance_17\OdysseyRelays.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Patches\MainTab.xml") (Join-Path $worldDst "Patches\MainTab.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Patches\CultureTraders.xml") (Join-Path $worldDst "Patches\CultureTraders.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Faction\Languages\English.xml") (Join-Path $worldDst "Languages\English\Keyed\INH_Factions.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Faction\Languages\Japanese.xml") (Join-Path $worldDst "Languages\Japanese\Keyed\INH_Factions.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "WorldObjects\Languages\English.xml") (Join-Path $worldDst "Languages\English\Keyed\INH_WorldObjects.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "WorldObjects\Languages\Japanese.xml") (Join-Path $worldDst "Languages\Japanese\Keyed\INH_WorldObjects.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Quests\Languages\English.xml") (Join-Path $worldDst "Languages\English\Keyed\INH_Quests.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Quests\Languages\Japanese.xml") (Join-Path $worldDst "Languages\Japanese\Keyed\INH_Quests.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "SwarmResearch\Languages\English.xml") (Join-Path $worldDst "Languages\English\Keyed\INH_SwarmResearch.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "SwarmResearch\Languages\Japanese.xml") (Join-Path $worldDst "Languages\Japanese\Keyed\INH_SwarmResearch.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Diplomacy\Keyed\English.xml") (Join-Path $worldDst "Languages\English\Keyed\INH_Diplomacy.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Diplomacy\Keyed\Japanese.xml") (Join-Path $worldDst "Languages\Japanese\Keyed\INH_Diplomacy.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Traders\Languages\English.xml") (Join-Path $worldDst "Languages\English\DefInjected\TraderKindDef\INH_Traders.xml")
    Copy-FileSafe (Join-Path $Batch129bDir "Traders\Languages\Japanese.xml") (Join-Path $worldDst "Languages\Japanese\DefInjected\TraderKindDef\INH_Traders.xml")
}

# The historical probe accepts only Base or all four expansions. Compile a
# private copy with the exact matrix assertion, retaining all header tests.
if ($WithFullContent -and $manifest.FullContent) {
    $src = Join-Path $smokeDst 'Source\SmokeMod.cs'
    $probe = [IO.File]::ReadAllText($src)
    $start = $probe.IndexOf('bool fourDlc = GenCommandLine.')
    $end = $probe.IndexOf('Require(!ModsConfig.', $start)
    if ($start -lt 0 -or $end -le $start) { throw 'Unexpected SmokeMod DLC check' }
    $probe = $probe.Substring(0,$start) + 'NativeSmokeMatrix.Verify(); ' + $probe.Substring($end)
    $probe = $probe.Replace('var savedXml = new XmlDocument(); savedXml.Load(path);',
        'var savedXml = new XmlDocument(); savedXml.XmlResolver = null; using (var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) savedXml.Load(reader);')
    [IO.File]::WriteAllText($src, $probe)
    $build = [IO.File]::ReadAllText((Join-Path $projectRoot 'Build\Build-1.7.ps1'))
    $refs = [regex]::Matches(($build -split '\$compilerReferences =')[0], "'([^']+\.dll)'") |
        ForEach-Object { $_.Groups[1].Value } | Where-Object { $_ -notmatch '\\' } | Select-Object -Unique
    if ($refs.Count -ne 30) { throw "Unexpected reference count: $($refs.Count)" }
    $options = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+',"/out:$smokeDst\Assemblies\Inheritance.Smoke.dll")
    foreach ($ref in $refs) { $options += "/reference:$runtimeDir\$ref" }
    foreach ($mod in 'Inheritance.Core','Inheritance.World') { $options += "/reference:$runtimeMods\$mod\Assemblies\$mod.dll" }
    $options += @(Get-ChildItem "$smokeDst\Source\*.cs" | ForEach-Object FullName)
    $options += "$PSScriptRoot\NativeSmokeMatrix.cs"
    & 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' @options
    if ($LASTEXITCODE) { throw "Isolated matrix probe compilation failed" }
}

# 3. Prepare isolated SaveData / Config for the requested Scenario (1..7)
$scenarioMap = @{
    1 = @{ Code = "S01_Base_EN";    Lang = "English";           Dlcs = @() }
    2 = @{ Code = "S02_Base_JA";    Lang = "Japanese (日本語)";  Dlcs = @() }
    3 = @{ Code = "S03_Royalty";    Lang = "Japanese (日本語)";  Dlcs = @("ludeon.rimworld.royalty") }
    4 = @{ Code = "S04_Ideology";   Lang = "Japanese (日本語)";  Dlcs = @("ludeon.rimworld.ideology") }
    5 = @{ Code = "S05_Biotech";    Lang = "Japanese (日本語)";  Dlcs = @("ludeon.rimworld.biotech") }
    6 = @{ Code = "S06_Odyssey";    Lang = "Japanese (日本語)";  Dlcs = @("ludeon.rimworld.odyssey") }
    7 = @{ Code = "S07_All4DLC_JA"; Lang = "Japanese (日本語)";  Dlcs = @("ludeon.rimworld.royalty", "ludeon.rimworld.ideology", "ludeon.rimworld.biotech", "ludeon.rimworld.odyssey") }
}
$sc = $scenarioMap[$Scenario]
$saveDataDir = Join-Path $WorkDir ("savedata-s0" + $Scenario)
$cfgDir = Join-Path $saveDataDir "Config"
New-Item -ItemType Directory -Force -Path $cfgDir | Out-Null

$activeIds = @("ludeon.rimworld") + $sc.Dlcs + @("inheritance.core", "inheritance.world", "inheritance.colony", "inheritance.smoketest")
$activeXml = ($activeIds | ForEach-Object { "<li>$_</li>" }) -join ""
$modsCfg = '<?xml version="1.0" encoding="utf-8"?><ModsConfigData><version>1.7.5041 rev1065</version><activeMods>' + $activeXml + '</activeMods><knownExpansions><li>ludeon.rimworld.royalty</li><li>ludeon.rimworld.ideology</li><li>ludeon.rimworld.biotech</li><li>ludeon.rimworld.odyssey</li></knownExpansions></ModsConfigData>'
[IO.File]::WriteAllText((Join-Path $cfgDir "ModsConfig.xml"), $modsCfg, (New-Object System.Text.UTF8Encoding($false)))

$prefsXml = '<?xml version="1.0" encoding="utf-8"?><PrefsData><langFolderName>' + $sc.Lang + '</langFolderName><screenWidth>1280</screenWidth><screenHeight>720</screenHeight><fullscreen>False</fullscreen><uiScale>1</uiScale></PrefsData>'
[IO.File]::WriteAllText((Join-Path $cfgDir "Prefs.xml"), $prefsXml, (New-Object System.Text.UTF8Encoding($false)))

# 4. Launch isolated RimWorld 1.7.5041 with -inh-smoke (WaylithCLR emits full Player log to stdout)
$logFile = Join-Path $WorkDir ("raw-s0" + $Scenario + "-Player.log")
$rawStdout = Join-Path $WorkDir ("raw-s0" + $Scenario + "-stdout.log")
$rawStderr = Join-Path $WorkDir ("raw-s0" + $Scenario + "-stderr.log")
foreach ($p in @($logFile, $rawStdout, $rawStderr)) { if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Force } }

Write-Host "[3/5] Launching isolated RimWorld 1.7.5041 Scenario $Scenario ($($sc.Code))..."
$exePath = Join-Path $runtimeDir "RimWorld.exe"
$extraFlags = if ($Scenario -eq 7) { " -inh-four-dlc" } else { "" }
if ($Scenario -in 3..6 -and $WithFullContent -and $manifest.FullContent) {
    $extraFlags = ' -inh-only-' + $sc.Dlcs[0].Split('.')[-1]
}
$argStr = '-headless -logFile "' + $logFile + '" "-savedatafolder=' + $saveDataDir + '" -inh-smoke' + $extraFlags
$proc = Start-Process -FilePath $exePath -ArgumentList $argStr -WorkingDirectory $runtimeDir -RedirectStandardOutput $rawStdout -RedirectStandardError $rawStderr -WindowStyle Hidden -PassThru
$null = $proc.Handle
$exited = $proc.WaitForExit($TimeoutSeconds * 1000)
if (-not $exited) {
    try { $proc.Kill() } catch {}
    Write-Warning "RimWorld.exe did not exit within $TimeoutSeconds seconds (killed cleanly)."
} else {
    $proc.WaitForExit()
    Write-Host "[4/5] RimWorld.exe exit=$($proc.ExitCode)"
}

if (-not (Test-Path -LiteralPath $logFile)) {
    if (Test-Path -LiteralPath $rawStdout) {
        $rawText = [IO.File]::ReadAllText($rawStdout, [Text.Encoding]::UTF8)
        $cleanText = [regex]::Replace($rawText, '\x1b\[[0-9;]*[A-Za-z]', '') -replace '\x00', ''
        [IO.File]::WriteAllText($logFile, $cleanText, (New-Object Text.UTF8Encoding($false)))
    } else {
        throw "Expected Player.log or stdout log was not created for Scenario $Scenario"
    }
}

# 5. Evaluate and record evidence
Write-Host "[5/5] Verifying Player.log and updating NativeSmokeSummary.md..."
& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot "Run-NativeSmokeChecklist.ps1") -Scenario $Scenario -LogPath $logFile -EvidenceDir $WorkDir
$checkExit = $LASTEXITCODE
if (-not $exited -or $proc.ExitCode -ne 0) { exit 1 }
if (!(Select-String -LiteralPath $logFile -SimpleMatch '[INH-SMOKE] ALL PASS' -Quiet)) { exit 1 }
exit $checkExit
