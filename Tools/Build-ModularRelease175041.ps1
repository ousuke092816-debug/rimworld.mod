[CmdletBinding()]
param(
    [string]$SourceStageRoot = 'C:\Inheritance\work\stage15-mega\stage',
    [string]$OutRoot = 'C:\Inheritance\work\stage15-modular',
    [string]$VersionTag = '1.1.0-rw1.7.5041',
    [string]$ModVersion = '1.1.0'
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.IO.Compression.FileSystem
$utf8 = New-Object System.Text.UTF8Encoding($false)

function Ensure-Dir([string]$path) {
    if (-not (Test-Path -LiteralPath $path)) { New-Item -ItemType Directory -Force -Path $path | Out-Null }
}

function Read-XmlSafe([string]$path) {
    $rs = New-Object System.Xml.XmlReaderSettings
    $rs.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $rs.XmlResolver = $null
    $doc = New-Object System.Xml.XmlDocument
    $doc.XmlResolver = $null
    $rd = [System.Xml.XmlReader]::Create($path, $rs)
    try { $doc.Load($rd) } finally { $rd.Close() }
    return $doc
}

function Save-XmlSafe([System.Xml.XmlDocument]$doc, [string]$path) {
    Ensure-Dir (Split-Path -Parent $path)
    $ws = New-Object System.Xml.XmlWriterSettings
    $ws.Indent = $true
    $ws.Encoding = $utf8
    $wr = [System.Xml.XmlWriter]::Create($path, $ws)
    try { $doc.Save($wr) } finally { $wr.Close() }
}

function Move-FileSafe([string]$src, [string]$dst) {
    if (-not (Test-Path -LiteralPath $src -PathType Leaf)) { return $false }
    Ensure-Dir (Split-Path -Parent $dst)
    Move-Item -LiteralPath $src -Destination $dst -Force
    return $true
}

function Move-DirSafe([string]$src, [string]$dst) {
    if (-not (Test-Path -LiteralPath $src -PathType Container)) { return $false }
    Ensure-Dir (Split-Path -Parent $dst)
    if (Test-Path -LiteralPath $dst) {
        Get-ChildItem -LiteralPath $src -Force | ForEach-Object {
            $t = Join-Path $dst $_.Name
            if ($_.PSIsContainer) { Move-DirSafe $_.FullName $t | Out-Null }
            else { Move-Item -LiteralPath $_.FullName -Destination $t -Force }
        }
        Remove-Item -LiteralPath $src -Recurse -Force
    } else {
        Move-Item -LiteralPath $src -Destination $dst -Force
    }
    return $true
}

function Split-DefsXmlByPredicate([string]$srcPath, [string]$dstKeepPath, [string]$dstMovePath, [scriptblock]$shouldMove) {
    if (-not (Test-Path -LiteralPath $srcPath -PathType Leaf)) { return }
    $doc = Read-XmlSafe $srcPath
    $keepDoc = New-Object System.Xml.XmlDocument; $keepDoc.XmlResolver = $null
    $keepRoot = $keepDoc.CreateElement('Defs'); [void]$keepDoc.AppendChild($keepRoot)
    $moveDoc = New-Object System.Xml.XmlDocument; $moveDoc.XmlResolver = $null
    $moveRoot = $moveDoc.CreateElement('Defs'); [void]$moveDoc.AppendChild($moveRoot)
    $keepCount = 0; $moveCount = 0
    foreach ($node in @($doc.DocumentElement.ChildNodes)) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        $dn = ''
        $dnNode = $node.SelectSingleNode('defName')
        if ($null -ne $dnNode) { $dn = $dnNode.InnerText.Trim() }
        if (& $shouldMove $node $dn) {
            [void]$moveRoot.AppendChild($moveDoc.ImportNode($node, $true))
            $moveCount++
        } else {
            [void]$keepRoot.AppendChild($keepDoc.ImportNode($node, $true))
            $keepCount++
        }
    }
    if ($keepCount -gt 0) { Save-XmlSafe $keepDoc $dstKeepPath } elseif (Test-Path -LiteralPath $dstKeepPath) { Remove-Item -LiteralPath $dstKeepPath -Force }
    if ($moveCount -gt 0) { Save-XmlSafe $moveDoc $dstMovePath }
}

function Split-LangXmlByPredicate([string]$srcPath, [string]$dstKeepPath, [string]$dstMovePath, [scriptblock]$shouldMove) {
    if (-not (Test-Path -LiteralPath $srcPath -PathType Leaf)) { return }
    $doc = Read-XmlSafe $srcPath
    $keepDoc = New-Object System.Xml.XmlDocument; $keepDoc.XmlResolver = $null
    $keepRoot = $keepDoc.CreateElement('LanguageData'); [void]$keepDoc.AppendChild($keepRoot)
    $moveDoc = New-Object System.Xml.XmlDocument; $moveDoc.XmlResolver = $null
    $moveRoot = $moveDoc.CreateElement('LanguageData'); [void]$moveDoc.AppendChild($moveRoot)
    $keepCount = 0; $moveCount = 0
    foreach ($node in @($doc.DocumentElement.ChildNodes)) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        if (& $shouldMove $node.LocalName) {
            [void]$moveRoot.AppendChild($moveDoc.ImportNode($node, $true))
            $moveCount++
        } else {
            [void]$keepRoot.AppendChild($keepDoc.ImportNode($node, $true))
            $keepCount++
        }
    }
    if ($keepCount -gt 0) { Save-XmlSafe $keepDoc $dstKeepPath } elseif (Test-Path -LiteralPath $dstKeepPath) { Remove-Item -LiteralPath $dstKeepPath -Force }
    if ($moveCount -gt 0) { Save-XmlSafe $moveDoc $dstMovePath }
}

function New-ModulePreview([string]$outPath, [string]$titleJa, [string]$subtitleEn, [int[]]$c1, [int[]]$c2, [string[]]$spritePaths) {
    Ensure-Dir (Split-Path -Parent $outPath)
    $bmp = New-Object System.Drawing.Bitmap(640, 360, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit

    # Upper art showcase canvas (rich deep gradient backdrop so sprites pop!)
    $topBg = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)),
        (New-Object System.Drawing.Point(640, 246)),
        [System.Drawing.Color]::FromArgb(254, [Math]::Min(255, $c2[0] + 18), [Math]::Min(255, $c2[1] + 22), [Math]::Min(255, $c2[2] + 28)),
        [System.Drawing.Color]::FromArgb(255, 16, 22, 32)
    )
    $g.FillRectangle($topBg, 0, 0, 640, 246)
    $glowBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(48, $c1[0], $c1[1], $c1[2]))
    $g.FillEllipse($glowBrush, 120, -40, 400, 280)

    # Composite real hand-painted mod sprites in a clean gallery strip
    $validSprites = @($spritePaths | Where-Object { -not [string]::IsNullOrWhiteSpace($_) -and (Test-Path -LiteralPath $_ -PathType Leaf) })
    if ($validSprites.Count -gt 0) {
        $rows = if ($validSprites.Count -gt 6) { 2 } else { 1 }
        $cols = [int][Math]::Ceiling($validSprites.Count / [double]$rows)
        $padX = 22
        $padY = if ($rows -eq 1) { 20 } else { 14 }
        $availW = 640 - $padX * 2
        $availH = 240 - $padY * 2
        $cellW = [int]($availW / $cols)
        $cellH = [int]($availH / $rows)
        $slotBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(46, 10, 14, 22))
        $slotPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(95, $c1[0], $c1[1], $c1[2]), 1.5)
        for ($i = 0; $i -lt $validSprites.Count; $i++) {
            $r = [int][Math]::Floor($i / $cols)
            $c = $i % $cols
            $cx = $padX + $c * $cellW
            $cy = $padY + $r * $cellH
            $box = [Math]::Min($cellW - 8, $cellH - 8)
            $bx = $cx + [int](($cellW - $box) / 2)
            $by = $cy + [int](($cellH - $box) / 2)
            $g.FillEllipse($slotBrush, $bx + 2, $by + 2, $box - 4, $box - 4)
            $g.DrawEllipse($slotPen, $bx + 2, $by + 2, $box - 4, $box - 4)
            $spBmp = [System.Drawing.Bitmap]::FromFile($validSprites[$i])
            try {
                $inset = [int]($box * 0.08)
                $g.DrawImage($spBmp, $bx + $inset, $by + $inset, $box - $inset * 2, $box - $inset * 2)
            } finally { $spBmp.Dispose() }
        }
        $slotBrush.Dispose(); $slotPen.Dispose()
    }

    # Lower brand bar (matching Inheritance.Core Preview.png navy + gold bar style!)
    $botBg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 16, 23, 38))
    $g.FillRectangle($botBg, 0, 246, 640, 114)
    $goldPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 222, 184, 92), 3)
    $g.DrawLine($goldPen, 0, 246, 640, 246)
    $outerPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(215, 222, 184, 92), 2)
    $g.DrawRectangle($outerPen, 1, 1, 637, 357)

    # RimWorld 1.7 badge box on right
    $badgePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(235, 222, 184, 92), 2)
    $g.DrawRectangle($badgePen, 488, 266, 130, 34)
    $titleFont = New-Object System.Drawing.Font('Meiryo UI', 19, [System.Drawing.FontStyle]::Bold)
    $subFont   = New-Object System.Drawing.Font('Segoe UI', 10.5, [System.Drawing.FontStyle]::Regular)
    $badgeFont = New-Object System.Drawing.Font('Segoe UI', 11, [System.Drawing.FontStyle]::Bold)
    $whiteB = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 242, 246, 252))
    $mutedB = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 178, 198, 222))
    $goldB  = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 246, 212, 128))
    $g.DrawString($titleJa, $titleFont, $whiteB, 22, 266)
    $g.DrawString($subtitleEn, $subFont, $mutedB, 24, 314)
    $g.DrawString('RimWorld 1.7', $badgeFont, $goldB, 504, 273)

    $topBg.Dispose(); $glowBrush.Dispose(); $botBg.Dispose(); $goldPen.Dispose(); $outerPen.Dispose(); $badgePen.Dispose()
    $titleFont.Dispose(); $subFont.Dispose(); $badgeFont.Dispose(); $whiteB.Dispose(); $mutedB.Dispose(); $goldB.Dispose(); $g.Dispose()
    $bmp.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

function Write-AddonAbout([string]$modDir, [string]$name, [string]$pkgId, [string]$desc) {
    Ensure-Dir (Join-Path $modDir 'About')
    $xml = @"
<?xml version="1.0" encoding="utf-8"?>
<ModMetaData>
  <name>$name</name>
  <author>Inheritance Team</author>
  <packageId>$pkgId</packageId>
  <modVersion>$ModVersion</modVersion>
  <supportedVersions>
    <li>1.7</li>
  </supportedVersions>
  <modDependencies>
    <li>
      <packageId>inheritance.core</packageId>
      <displayName>継承圏 — Core（必須基盤＆6種族）</displayName>
      <downloadUrl>https://github.com/ousuke092816-debug/rimworld.mod</downloadUrl>
    </li>
  </modDependencies>
  <loadAfter>
    <li>Ludeon.RimWorld</li>
    <li>Ludeon.RimWorld.Royalty</li>
    <li>Ludeon.RimWorld.Ideology</li>
    <li>Ludeon.RimWorld.Biotech</li>
    <li>Ludeon.RimWorld.Odyssey</li>
    <li>inheritance.core</li>
  </loadAfter>
  <description>$desc</description>
</ModMetaData>
"@
    [IO.File]::WriteAllText((Join-Path $modDir 'About\About.xml'), $xml, $utf8)
}

Write-Host "=== Building 7-Module Split for Inheritance Sphere $VersionTag ==="
$modsOut = Join-Path $OutRoot 'mods'
$pkgOut  = Join-Path $OutRoot 'package'
$modPkgOut = Join-Path $pkgOut 'Modules'
if (Test-Path -LiteralPath $modsOut) { Remove-Item -LiteralPath $modsOut -Recurse -Force }
if (Test-Path -LiteralPath $pkgOut)  { Remove-Item -LiteralPath $pkgOut  -Recurse -Force }
Ensure-Dir $modsOut; Ensure-Dir $pkgOut; Ensure-Dir $modPkgOut

# Copy base 3 staged mods as working copy
foreach ($m in @('Inheritance.Core', 'Inheritance.World', 'Inheritance.Colony')) {
    Copy-Item -LiteralPath (Join-Path $SourceStageRoot $m) -Destination (Join-Path $modsOut $m) -Recurse -Force
}

$coreDir     = Join-Path $modsOut 'Inheritance.Core'
$arsenalDir  = Join-Path $modsOut 'Inheritance.Arsenal'
$geneticsDir = Join-Path $modsOut 'Inheritance.Genetics'
$animalsDir  = Join-Path $modsOut 'Inheritance.Animals'
$wondersDir  = Join-Path $modsOut 'Inheritance.Wonders'
$worldDir    = Join-Path $modsOut 'Inheritance.World'
$colonyDir   = Join-Path $modsOut 'Inheritance.Colony'

foreach ($d in @($arsenalDir, $geneticsDir, $animalsDir, $wondersDir)) { Ensure-Dir $d }

# ==============================================================================
# 1. Split WORLD-owned assets out of Core so World has 0 dependency on optional add-ons
# ==============================================================================
# Move INH_Hediff_NationalHeroAura from Stage15_SpeciesAbilities.xml -> World
Split-DefsXmlByPredicate `
    (Join-Path $coreDir 'Defs\Inheritance_17\Stage15_SpeciesAbilities.xml') `
    (Join-Path $coreDir 'Defs\Inheritance_17\Stage15_SpeciesAbilities.xml') `
    (Join-Path $worldDir 'Defs\Inheritance_17\Stage15_WorldHeroHediff.xml') `
    { param($node, $dn) $dn -eq 'INH_Hediff_NationalHeroAura' }

Split-LangXmlByPredicate `
    (Join-Path $coreDir 'Languages\Japanese\DefInjected\HediffDef\Stage15_SpeciesAbilities_JA.xml') `
    (Join-Path $coreDir 'Languages\Japanese\DefInjected\HediffDef\Stage15_SpeciesAbilities_JA.xml') `
    (Join-Path $worldDir 'Languages\Japanese\DefInjected\HediffDef\Stage15_WorldHeroHediff_JA.xml') `
    { param($k) $k.StartsWith('INH_Hediff_NationalHeroAura.') }

# Move INH_Hediff_Doctrine_* (4) from Stage15_MegaWonders6.xml -> World
Split-DefsXmlByPredicate `
    (Join-Path $coreDir 'Defs\Inheritance_17\Stage15_MegaWonders6.xml') `
    (Join-Path $coreDir 'Defs\Inheritance_17\Stage15_MegaWonders6.xml') `
    (Join-Path $worldDir 'Defs\Inheritance_17\Stage15_WorldDoctrineHediffs.xml') `
    { param($node, $dn) $dn.StartsWith('INH_Hediff_Doctrine_') }

Split-LangXmlByPredicate `
    (Join-Path $coreDir 'Languages\Japanese\DefInjected\HediffDef\Stage15_WorldContent_JA.xml') `
    (Join-Path $coreDir 'Languages\Japanese\DefInjected\HediffDef\Stage15_WorldContent_JA.xml') `
    (Join-Path $worldDir 'Languages\Japanese\DefInjected\HediffDef\Stage15_WorldDoctrineHediffs_JA.xml') `
    { param($k) $k.StartsWith('INH_Hediff_Doctrine_') }

# Move INH_Music_* SongDefs from Stage15_WeatherAndAudio.xml -> World, and INH_Sfx_Ability_* -> Genetics
Split-DefsXmlByPredicate `
    (Join-Path $coreDir 'Defs\Inheritance_17\Stage15_WeatherAndAudio.xml') `
    (Join-Path $coreDir 'Defs\Inheritance_17\Stage15_WeatherAndAudio.xml') `
    (Join-Path $worldDir 'Defs\Inheritance_17\Stage15_WorldBossMusic.xml') `
    { param($node, $dn) $node.LocalName -eq 'SongDef' }

Split-DefsXmlByPredicate `
    (Join-Path $coreDir 'Defs\Inheritance_17\Stage15_WeatherAndAudio.xml') `
    (Join-Path $coreDir 'Defs\Inheritance_17\Stage15_WeatherAndAudio.xml') `
    (Join-Path $geneticsDir 'Defs\Inheritance_17\Stage15_AbilitySounds.xml') `
    { param($node, $dn) $node.LocalName -eq 'SoundDef' }

# Move World-only sounds & textures out of Core -> World
Move-DirSafe  (Join-Path $coreDir 'Sounds\Inheritance\Stage15\Music')                 (Join-Path $worldDir 'Sounds\Inheritance\Stage15\Music') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Textures\Inheritance\Stage15\INH_Vault_WorldIcon.png') (Join-Path $worldDir 'Textures\Inheritance\Stage15\INH_Vault_WorldIcon.png') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Textures\Inheritance\Stage15\INH_Vault_Chest.png')     (Join-Path $worldDir 'Textures\Inheritance\Stage15\INH_Vault_Chest.png') | Out-Null
Move-DirSafe  (Join-Path $coreDir 'Textures\Inheritance\Swarm')                       (Join-Path $worldDir 'Textures\Inheritance\Swarm') | Out-Null
# Keep Textures\Inheritance\SwarmVfx in Core (shared glowing projectile & aura VFX used by both Arsenal Tier-3 weapons and World Swarm!)
Move-DirSafe  (Join-Path $coreDir 'Textures\Inheritance\OvermindRelics')              (Join-Path $worldDir 'Textures\Inheritance\OvermindRelics') | Out-Null
Move-DirSafe  (Join-Path $coreDir 'Textures\Inheritance\WornApparel\INH_App_OvermindApexAegis') (Join-Path $worldDir 'Textures\Inheritance\WornApparel\INH_App_OvermindApexAegis') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Textures\World\Biomes\INH_Biome_ReductionHive.png') (Join-Path $worldDir 'Textures\World\Biomes\INH_Biome_ReductionHive.png') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Textures\Terrain\Surfaces\INH_HiveMembrane.png')    (Join-Path $worldDir 'Textures\Terrain\Surfaces\INH_HiveMembrane.png') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Textures\Terrain\Surfaces\INH_HiveMineralCrust.png') (Join-Path $worldDir 'Textures\Terrain\Surfaces\INH_HiveMineralCrust.png') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Textures\Things\Building\Linked\INH_HiveWall_Atlas.png') (Join-Path $worldDir 'Textures\Things\Building\Linked\INH_HiveWall_Atlas.png') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Textures\Things\Plant\INH_HiveCrystalSpire.png')    (Join-Path $worldDir 'Textures\Things\Plant\INH_HiveCrystalSpire.png') | Out-Null
foreach ($hn in @('INH_HiveNode_Inner.png', 'INH_HiveNode_Mid.png', 'INH_HiveNode_Outer.png')) {
    Move-FileSafe (Join-Path $coreDir "Textures\Inheritance\UI\$hn") (Join-Path $worldDir "Textures\Inheritance\UI\$hn") | Out-Null
}

# ==============================================================================
# 2. Populate Inheritance.Arsenal (72 Culture Items + 12 Weapons + 18 Armors + 6 Crops/Proc/Good Recipes)
# ==============================================================================
foreach ($f in @('CultureExpansion_72.xml', 'WeaponsExpansion_12.xml', 'ArmorExpansion_18.xml')) {
    Move-FileSafe (Join-Path $coreDir "Defs\Inheritance_17\$f") (Join-Path $arsenalDir "Defs\Inheritance_17\$f") | Out-Null
}
# Split MaterialsAndCrops_32.xml: keep 8 INH_Swarm_* shared base resources in Core, move Crops/Raw/Proc/Recipes to Arsenal
Split-DefsXmlByPredicate `
    (Join-Path $coreDir 'Defs\Inheritance_17\MaterialsAndCrops_32.xml') `
    (Join-Path $coreDir 'Defs\Inheritance_17\MaterialsAndCrops_32.xml') `
    (Join-Path $arsenalDir 'Defs\Inheritance_17\CulturalCropsAndRecipes.xml') `
    { param($node, $dn) -not $dn.StartsWith('INH_Swarm_') }

Split-LangXmlByPredicate `
    (Join-Path $coreDir 'Languages\Japanese\DefInjected\ThingDef\INH_MaterialsAndCrops_JA.xml') `
    (Join-Path $coreDir 'Languages\Japanese\DefInjected\ThingDef\INH_MaterialsAndCrops_JA.xml') `
    (Join-Path $arsenalDir 'Languages\Japanese\DefInjected\ThingDef\INH_CulturalCrops_JA.xml') `
    { param($k) -not $k.StartsWith('INH_Swarm_') }

Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\RecipeDef\INH_MaterialsAndCrops_Recipes_JA.xml') (Join-Path $arsenalDir 'Languages\Japanese\DefInjected\RecipeDef\INH_MaterialsAndCrops_Recipes_JA.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\ThingDef\INH_CultureExpansion72_JA.xml')         (Join-Path $arsenalDir 'Languages\Japanese\DefInjected\ThingDef\INH_CultureExpansion72_JA.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\ThingDef\INH_WeaponsExpansion12_JA.xml')         (Join-Path $arsenalDir 'Languages\Japanese\DefInjected\ThingDef\INH_WeaponsExpansion12_JA.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\ThingDef\INH_ArmorExpansion18_JA.xml')           (Join-Path $arsenalDir 'Languages\Japanese\DefInjected\ThingDef\INH_ArmorExpansion18_JA.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\HediffDef\INH_CultureExpansion72_Hediffs_JA.xml') (Join-Path $arsenalDir 'Languages\Japanese\DefInjected\HediffDef\INH_CultureExpansion72_Hediffs_JA.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\ThoughtDef\INH_CultureExpansion72_Thoughts_JA.xml') (Join-Path $arsenalDir 'Languages\Japanese\DefInjected\ThoughtDef\INH_CultureExpansion72_Thoughts_JA.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Patches\CultureFacilityLinks.xml')                                              (Join-Path $arsenalDir 'Patches\CultureFacilityLinks.xml') | Out-Null

# Move Arsenal textures
Move-DirSafe (Join-Path $coreDir 'Textures\Inheritance\CultureExpansion') (Join-Path $arsenalDir 'Textures\Inheritance\CultureExpansion') | Out-Null
Move-DirSafe (Join-Path $coreDir 'Textures\Inheritance\WeaponExpansion')  (Join-Path $arsenalDir 'Textures\Inheritance\WeaponExpansion') | Out-Null
Move-DirSafe (Join-Path $coreDir 'Textures\Inheritance\ArmorExpansion')   (Join-Path $arsenalDir 'Textures\Inheritance\ArmorExpansion') | Out-Null
$matTexSrc = Join-Path $coreDir 'Textures\Inheritance\MaterialExpansion'
if (Test-Path -LiteralPath $matTexSrc) {
    Get-ChildItem -LiteralPath $matTexSrc -Filter '*.png' -File | Where-Object { -not $_.Name.StartsWith('INH_Swarm_') } | ForEach-Object {
        Move-FileSafe $_.FullName (Join-Path $arsenalDir ("Textures\Inheritance\MaterialExpansion\" + $_.Name)) | Out-Null
    }
}
$wornSrc = Join-Path $coreDir 'Textures\Inheritance\WornApparel'
if (Test-Path -LiteralPath $wornSrc) {
    Get-ChildItem -LiteralPath $wornSrc -Directory | Where-Object { $_.Name -match '^INH_App(Daily|ApexArmor|ApexHelm)_' } | ForEach-Object {
        Move-DirSafe $_.FullName (Join-Path $arsenalDir ("Textures\Inheritance\WornApparel\" + $_.Name)) | Out-Null
    }
}

# ==============================================================================
# 3. Populate Inheritance.Genetics (6 Racial Abilities + 36 Expanded Genes + Xenotype Patch)
# ==============================================================================
Move-FileSafe (Join-Path $coreDir 'Defs\Inheritance_17\Stage15_SpeciesAbilities.xml') (Join-Path $geneticsDir 'Defs\Inheritance_17\Stage15_SpeciesAbilities.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Defs\Inheritance_17\Stage15_ExpandedGenes36.xml')  (Join-Path $geneticsDir 'Defs\Inheritance_17\Stage15_ExpandedGenes36.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\AbilityDef\Stage15_SpeciesAbilities_JA.xml') (Join-Path $geneticsDir 'Languages\Japanese\DefInjected\AbilityDef\Stage15_SpeciesAbilities_JA.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\HediffDef\Stage15_SpeciesAbilities_JA.xml')  (Join-Path $geneticsDir 'Languages\Japanese\DefInjected\HediffDef\Stage15_SpeciesAbilities_JA.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\ThingDef\Stage15_SpeciesAbilities_JA.xml')   (Join-Path $geneticsDir 'Languages\Japanese\DefInjected\ThingDef\Stage15_SpeciesAbilities_JA.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Compat\Biotech\Languages\Japanese\DefInjected\GeneCategoryDef\Stage15_ExpandedGenes36_JA.xml') (Join-Path $geneticsDir 'Compat\Biotech\Languages\Japanese\DefInjected\GeneCategoryDef\Stage15_ExpandedGenes36_JA.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Compat\Biotech\Languages\Japanese\DefInjected\GeneDef\Stage15_ExpandedGenes36_JA.xml')         (Join-Path $geneticsDir 'Compat\Biotech\Languages\Japanese\DefInjected\GeneDef\Stage15_ExpandedGenes36_JA.xml') | Out-Null
Move-DirSafe  (Join-Path $coreDir 'Textures\Inheritance\GeneIcons') (Join-Path $geneticsDir 'Textures\Inheritance\GeneIcons') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Textures\Inheritance\Stage15\INH_FrostWallTemp.png') (Join-Path $geneticsDir 'Textures\Inheritance\Stage15\INH_FrostWallTemp.png') | Out-Null
Move-DirSafe  (Join-Path $coreDir 'Sounds\Inheritance\Stage15\Sfx') (Join-Path $geneticsDir 'Sounds\Inheritance\Stage15\Sfx') | Out-Null

# Remove Stage 15 gene entries from Core's Xenotypes_16.xml and add them via Genetics Biotech patch!
$stage15XenoGenes = @(
    'INH_Gene_Ability_MemoryWeight', 'INH_Gene_SubterraneanFocus',
    'INH_Gene_Ability_RootMend',     'INH_Gene_Photosynthesis',
    'INH_Gene_Ability_ForgeOverdrive','INH_Gene_ThermalSurge',
    'INH_Gene_Ability_FrostBastion', 'INH_Gene_CryoVitality',
    'INH_Gene_Ability_TideBlink',    'INH_Gene_HydroGlide',
    'INH_Gene_Ability_SkyMark',      'INH_Gene_HighAltitudePoise'
)
$xenoPath = Join-Path $coreDir 'Defs\Inheritance_17\Xenotypes_16.xml'
if (Test-Path -LiteralPath $xenoPath) {
    $xDoc = Read-XmlSafe $xenoPath
    foreach ($li in @($xDoc.SelectNodes('/Defs/XenotypeDef/genes/li'))) {
        if ($stage15XenoGenes -contains $li.InnerText.Trim()) {
            [void]$li.ParentNode.RemoveChild($li)
        }
    }
    Save-XmlSafe $xDoc $xenoPath
}
$genLoadFolders = @'
<?xml version="1.0" encoding="utf-8"?>
<loadFolders>
  <v1.7>
    <li>/</li>
    <li IfModActive="Ludeon.RimWorld.Biotech">Compat/Biotech</li>
  </v1.7>
</loadFolders>
'@
[IO.File]::WriteAllText((Join-Path $geneticsDir 'LoadFolders.xml'), $genLoadFolders, $utf8)

$xenoPatch = @'
<?xml version="1.0" encoding="utf-8"?>
<Patch>
  <Operation Class="PatchOperationAdd">
    <xpath>Defs/XenotypeDef[defName="INH_Xeno_Starmound"]/genes</xpath>
    <value><li>INH_Gene_Ability_MemoryWeight</li><li>INH_Gene_SubterraneanFocus</li></value>
  </Operation>
  <Operation Class="PatchOperationAdd">
    <xpath>Defs/XenotypeDef[defName="INH_Xeno_Irontree"]/genes</xpath>
    <value><li>INH_Gene_Ability_RootMend</li><li>INH_Gene_Photosynthesis</li></value>
  </Operation>
  <Operation Class="PatchOperationAdd">
    <xpath>Defs/XenotypeDef[defName="INH_Xeno_Forge"]/genes</xpath>
    <value><li>INH_Gene_Ability_ForgeOverdrive</li><li>INH_Gene_ThermalSurge</li></value>
  </Operation>
  <Operation Class="PatchOperationAdd">
    <xpath>Defs/XenotypeDef[defName="INH_Xeno_Whitecrown"]/genes</xpath>
    <value><li>INH_Gene_Ability_FrostBastion</li><li>INH_Gene_CryoVitality</li></value>
  </Operation>
  <Operation Class="PatchOperationAdd">
    <xpath>Defs/XenotypeDef[defName="INH_Xeno_Tidering"]/genes</xpath>
    <value><li>INH_Gene_Ability_TideBlink</li><li>INH_Gene_HydroGlide</li></value>
  </Operation>
  <Operation Class="PatchOperationAdd">
    <xpath>Defs/XenotypeDef[defName="INH_Xeno_Skymark"]/genes</xpath>
    <value><li>INH_Gene_Ability_SkyMark</li><li>INH_Gene_HighAltitudePoise</li></value>
  </Operation>
</Patch>
'@
Ensure-Dir (Join-Path $geneticsDir 'Compat\Biotech\Patches')
[IO.File]::WriteAllText((Join-Path $geneticsDir 'Compat\Biotech\Patches\Stage15_XenotypeAbilityGenes.xml'), $xenoPatch, $utf8)

# ==============================================================================
# 4. Populate Inheritance.Animals (24 Animals: 6 Cultural + 18 Shared Planetary)
# ==============================================================================
foreach ($f in @('Stage15_Animals6.xml', 'Stage15_CommonAnimals6.xml', 'Stage15_CommonAnimals12More.xml')) {
    Move-FileSafe (Join-Path $coreDir "Defs\Inheritance_17\$f") (Join-Path $animalsDir "Defs\Inheritance_17\$f") | Out-Null
}
foreach ($p in @('Stage15_CommonAnimalsWildBiomes.xml', 'Stage15_CommonAnimals12MoreWildBiomes.xml')) {
    Move-FileSafe (Join-Path $coreDir "Patches\$p") (Join-Path $animalsDir "Patches\$p") | Out-Null
}
Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\PawnKindDef\Stage15_WorldContent_JA.xml')       (Join-Path $animalsDir 'Languages\Japanese\DefInjected\PawnKindDef\Stage15_Animals_JA.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\PawnKindDef\Stage15_CommonAnimals12More_JA.xml') (Join-Path $animalsDir 'Languages\Japanese\DefInjected\PawnKindDef\Stage15_CommonAnimals12More_JA.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\ThingDef\Stage15_CommonAnimals12More_JA.xml')    (Join-Path $animalsDir 'Languages\Japanese\DefInjected\ThingDef\Stage15_CommonAnimals12More_JA.xml') | Out-Null

# Split Stage15_WorldContent_JA.xml (ThingDef): INH_Wonder_* -> Wonders, Animal/Prod/Egg -> Animals
Split-LangXmlByPredicate `
    (Join-Path $coreDir 'Languages\Japanese\DefInjected\ThingDef\Stage15_WorldContent_JA.xml') `
    (Join-Path $wondersDir 'Languages\Japanese\DefInjected\ThingDef\Stage15_Wonders_JA.xml') `
    (Join-Path $animalsDir 'Languages\Japanese\DefInjected\ThingDef\Stage15_Animals_JA.xml') `
    { param($k) -not $k.StartsWith('INH_Wonder_') }
Remove-Item -LiteralPath (Join-Path $coreDir 'Languages\Japanese\DefInjected\ThingDef\Stage15_WorldContent_JA.xml') -Force -ErrorAction SilentlyContinue

Move-DirSafe (Join-Path $coreDir 'Textures\Inheritance\Stage15\Animals')  (Join-Path $animalsDir 'Textures\Inheritance\Stage15\Animals') | Out-Null
Move-DirSafe (Join-Path $coreDir 'Textures\Inheritance\Stage15\Products') (Join-Path $animalsDir 'Textures\Inheritance\Stage15\Products') | Out-Null

# ==============================================================================
# 5. Populate Inheritance.Wonders (6 Mega-Wonders + 3 Custom Weather Events)
# ==============================================================================
Move-FileSafe (Join-Path $coreDir 'Defs\Inheritance_17\Stage15_MegaWonders6.xml')    (Join-Path $wondersDir 'Defs\Inheritance_17\Stage15_MegaWonders6.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Defs\Inheritance_17\Stage15_WeatherAndAudio.xml') (Join-Path $wondersDir 'Defs\Inheritance_17\Stage15_WeatherEvents.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\HediffDef\Stage15_WorldContent_JA.xml')       (Join-Path $wondersDir 'Languages\Japanese\DefInjected\HediffDef\Stage15_WondersAndWeather_JA.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\GameConditionDef\Stage15_WorldContent_JA.xml') (Join-Path $wondersDir 'Languages\Japanese\DefInjected\GameConditionDef\Stage15_Weather_JA.xml') | Out-Null
Move-FileSafe (Join-Path $coreDir 'Languages\Japanese\DefInjected\IncidentDef\Stage15_WorldContent_JA.xml')      (Join-Path $wondersDir 'Languages\Japanese\DefInjected\IncidentDef\Stage15_Weather_JA.xml') | Out-Null
Move-DirSafe  (Join-Path $coreDir 'Textures\Inheritance\Stage15\Wonders')                                        (Join-Path $wondersDir 'Textures\Inheritance\Stage15\Wonders') | Out-Null

# Clean empty leftovers in Core
foreach ($d in @('Textures\Inheritance\Stage15', 'Sounds\Inheritance\Stage15', 'Sounds\Inheritance', 'Sounds')) {
    $p = Join-Path $coreDir $d
    if ((Test-Path -LiteralPath $p) -and ((Get-ChildItem -LiteralPath $p -Recurse -File).Count -eq 0)) {
        Remove-Item -LiteralPath $p -Recurse -Force
    }
}

# ==============================================================================
# 6. Write crisp About.xml + Preview.png for all 7 Modules (bump Core/World/Colony to v1.1.0)
# ==============================================================================
foreach ($m in @('Inheritance.Core', 'Inheritance.World', 'Inheritance.Colony')) {
    $ab = Join-Path $modsOut "$m\About\About.xml"
    if (Test-Path -LiteralPath $ab) {
        $txt = [IO.File]::ReadAllText($ab, $utf8)
        $txt = $txt -replace '<modVersion>[^<]+</modVersion>', "<modVersion>$ModVersion</modVersion>"
        [IO.File]::WriteAllText($ab, $txt, $utf8)
    }
}

Write-AddonAbout $arsenalDir '継承圏 — 装備＆文化品・作物拡張' 'inheritance.arsenal' `
    '6文化それぞれの新規固有品72種（食料・飲料・薬・装身具・自動タレット・家具照明・記念碑）、序盤＆決戦12武器、18種アーマー（日常服6・終盤パワーアーマー6・ヘルム6）、6文化農作物＆加工品を追加する任意拡張モジュール。（要：継承圏 Core）'
$arsenalSprites = @(
    (Join-Path $arsenalDir 'Textures\Inheritance\ArmorExpansion\INH_AppApexArmor_Starmound.png'),
    (Join-Path $arsenalDir 'Textures\Inheritance\ArmorExpansion\INH_AppApexArmor_Irontree.png'),
    (Join-Path $arsenalDir 'Textures\Inheritance\ArmorExpansion\INH_AppApexArmor_Forge.png'),
    (Join-Path $arsenalDir 'Textures\Inheritance\ArmorExpansion\INH_AppApexArmor_Whitecrown.png'),
    (Join-Path $arsenalDir 'Textures\Inheritance\ArmorExpansion\INH_AppApexArmor_Tidering.png'),
    (Join-Path $arsenalDir 'Textures\Inheritance\ArmorExpansion\INH_AppApexArmor_Skymark.png'),
    (Join-Path $arsenalDir 'Textures\Inheritance\WeaponExpansion\INH_WepT3_StarmoundLauncher.png'),
    (Join-Path $arsenalDir 'Textures\Inheritance\WeaponExpansion\INH_WepT3_IrontreePulseBow.png'),
    (Join-Path $arsenalDir 'Textures\Inheritance\WeaponExpansion\INH_WepT3_ForgePlasmaMG.png'),
    (Join-Path $arsenalDir 'Textures\Inheritance\WeaponExpansion\INH_WepT3_WhitecrownRailRifle.png'),
    (Join-Path $arsenalDir 'Textures\Inheritance\WeaponExpansion\INH_WepT3_TideringHydroCannon.png'),
    (Join-Path $arsenalDir 'Textures\Inheritance\WeaponExpansion\INH_WepT3_SkymarkBeamRifle.png')
)
New-ModulePreview (Join-Path $arsenalDir 'About\Preview.png') '継承圏 — Arsenal（装備＆文化品）' '72 Cultural Items · 12 Weapons · 18 Armors · 6 Culture Crops' @(242,165,78) @(68,38,24) $arsenalSprites

Write-AddonAbout $geneticsDir '継承圏 — 種族技＆拡張遺伝子36種' 'inheritance.genetics' `
    '6種族の固有アクティブスキル（記憶の重圧・根脈の癒し・過熱噴射・霜壁展開・潮流跳躍・高空照準＋NPC自動発動AI）と、光合成・温度スケーリング・光輪オーラ・日替わり適応など36種の高機能遺伝子を追加する任意拡張モジュール。（要：継承圏 Core）'
$geneticsSprites = @(
    (Join-Path $geneticsDir 'Textures\Inheritance\GeneIcons\INH_Ability_MemoryWeight.png'),
    (Join-Path $geneticsDir 'Textures\Inheritance\GeneIcons\INH_Ability_RootMend.png'),
    (Join-Path $geneticsDir 'Textures\Inheritance\GeneIcons\INH_Ability_ForgeOverdrive.png'),
    (Join-Path $geneticsDir 'Textures\Inheritance\GeneIcons\INH_Ability_FrostBastion.png'),
    (Join-Path $geneticsDir 'Textures\Inheritance\GeneIcons\INH_Ability_TideBlink.png'),
    (Join-Path $geneticsDir 'Textures\Inheritance\GeneIcons\INH_Ability_SkyMark.png'),
    (Join-Path $geneticsDir 'Textures\Inheritance\GeneIcons\INH_Gene_Photosynthesis.png'),
    (Join-Path $geneticsDir 'Textures\Inheritance\GeneIcons\INH_Gene_TitanFrame.png'),
    (Join-Path $geneticsDir 'Textures\Inheritance\GeneIcons\INH_Gene_HaloResonance.png'),
    (Join-Path $geneticsDir 'Textures\Inheritance\GeneIcons\INH_Gene_FeatherGlide.png'),
    (Join-Path $geneticsDir 'Textures\Inheritance\GeneIcons\INH_Gene_UnstableAdaptation.png'),
    (Join-Path $geneticsDir 'Textures\Inheritance\GeneIcons\INH_Gene_OvermindSpark.png')
)
New-ModulePreview (Join-Path $geneticsDir 'About\Preview.png') '継承圏 — Genetics（種族技＆遺伝子）' '6 Racial Active Skills · 36 Functional Biotech Genes · 43 Custom Icons' @(102,226,204) @(24,58,64) $geneticsSprites

Write-AddonAbout $animalsDir '継承圏 — 生態系＆固有動物24種' 'inheritance.animals' `
    '6文化の象徴動物6種（石甲亀・樹角鹿・溶岩犬・雪嶺白狼・潮歩ワニ・風翼鳥）と、全バイオームに棲息する惑星共通動物18種（大角牛・苔毛羊・灯尾キツネ・冠羽鳥・砂丘疾走獣・晶背ヒョウ・伝説の星光グマ等）および専用幼少期・畜産品・衣類素材を追加する任意拡張モジュール。（要：継承圏 Core）'
$animalSprites = @(
    (Join-Path $animalsDir 'Textures\Inheritance\Stage15\Animals\INH_Animal_StarlightBear_east.png'),
    (Join-Path $animalsDir 'Textures\Inheritance\Stage15\Animals\INH_Animal_FrostWolf_east.png'),
    (Join-Path $animalsDir 'Textures\Inheritance\Stage15\Animals\INH_Animal_BarkStag_east.png'),
    (Join-Path $animalsDir 'Textures\Inheritance\Stage15\Animals\INH_Animal_SkymarkRoc_east.png'),
    (Join-Path $animalsDir 'Textures\Inheritance\Stage15\Animals\INH_Animal_CrystalStalker_east.png'),
    (Join-Path $animalsDir 'Textures\Inheritance\Stage15\Animals\INH_Animal_GlacierYak_east.png'),
    (Join-Path $animalsDir 'Textures\Inheritance\Stage15\Animals\INH_Animal_StarlightBear_Baby_south.png'),
    (Join-Path $animalsDir 'Textures\Inheritance\Stage15\Animals\INH_Animal_BarkStag_Baby_south.png'),
    (Join-Path $animalsDir 'Textures\Inheritance\Stage15\Animals\INH_Animal_LanternFox_Baby_south.png'),
    (Join-Path $animalsDir 'Textures\Inheritance\Stage15\Animals\INH_Animal_CrestFowl_Baby_south.png'),
    (Join-Path $animalsDir 'Textures\Inheritance\Stage15\Animals\INH_Animal_MossSheep_Baby_south.png'),
    (Join-Path $animalsDir 'Textures\Inheritance\Stage15\Animals\INH_Animal_CoralCrab_east.png')
)
New-ModulePreview (Join-Path $animalsDir 'About\Preview.png') '継承圏 — Animals（固有動物24種）' '6 Cultural Beasts · 18 Shared Wildlife · Dedicated Baby Sprites' @(138,212,116) @(28,58,34) $animalSprites

Write-AddonAbout $wondersDir '継承圏 — 象徴ワンダー＆異常気象' 'inheritance.wonders' `
    'マップ全体へ常時バフや3200W発電をもたらす6文化の超大型《象徴ワンダー》建築6種と、3種の固有異常気象（白化胞子嵐・星墓の記憶霧・炉の熱風波）を追加する任意拡張モジュール。（要：継承圏 Core）'
$wonderSprites = @(
    (Join-Path $wondersDir 'Textures\Inheritance\Stage15\Wonders\INH_Wonder_MemorySpire.png'),
    (Join-Path $wondersDir 'Textures\Inheritance\Stage15\Wonders\INH_Wonder_GrandMotherTree.png'),
    (Join-Path $wondersDir 'Textures\Inheritance\Stage15\Wonders\INH_Wonder_DeepForgeCore.png'),
    (Join-Path $wondersDir 'Textures\Inheritance\Stage15\Wonders\INH_Wonder_FrostCathedral.png'),
    (Join-Path $wondersDir 'Textures\Inheritance\Stage15\Wonders\INH_Wonder_TidalLighthouse.png'),
    (Join-Path $wondersDir 'Textures\Inheritance\Stage15\Wonders\INH_Wonder_StarObservatory.png')
)
New-ModulePreview (Join-Path $wondersDir 'About\Preview.png') '継承圏 — Wonders（象徴建築＆気象）' '6 Colony-Wide Mega-Wonders · 3 Signature Weather Phenomena' @(166,184,248) @(36,38,76) $wonderSprites

# ==============================================================================
# 7. Package BOTH: (A) Combined All-7 Modular ZIP, and (B) 7 Individual Module ZIPs + SHA256SUMS
# ==============================================================================
$allModules = @(
    'Inheritance.Core',
    'Inheritance.Arsenal',
    'Inheritance.Genetics',
    'Inheritance.Animals',
    'Inheritance.Wonders',
    'Inheritance.World',
    'Inheritance.Colony'
)

$readmeText = @"
継承圏（Inheritance Sphere）v$ModVersion — 7 モジュール分割パック（RimWorld 1.7.5041）
================================================================================

このフォルダ内の 7 つの MOD フォルダをそのまま RimWorld の Mods/ フォルダへコピーすると、
ゲーム内の MOD 設定画面で「必要なモジュールだけ」自由に ON / OFF できます！

【必須ベース】
  1. Inheritance.Core      … 必須基盤・6種族・36顔・32髪型・体格差・赤ちゃん/子供・基本遺伝子・リラ・基本シナリオ

【任意モジュール（すべて Core のみ依存・単独でも組み合わせでも自由に ON/OFF 可能）】
  2. Inheritance.Arsenal   … 6文化新規72品・序盤/決戦12武器・18種アーマー・6文化作物＆加工品
  3. Inheritance.Genetics  … 6種族固有アクティブ技（NPC自動発動付）＆36種新規機能性遺伝子
  4. Inheritance.Animals   … 6文化動物6種＋惑星共通動物18種（計24種・全バイオーム野生出現＋伝説の星光グマ）
  5. Inheritance.Wonders   … 6文化の超大型《象徴ワンダー》建築6種＆固有異常気象3種
  6. Inheritance.World     … 6国家180〜600拠点・領土色マップ・ライブ戦線・英雄＆依頼＆国家方針・混成山賊・白化還元巣域＆原初還元王・古代継承庫・専用BGM
  7. Inheritance.Colony    … 委任拠点＆遠征兵站システム

※対応 DLC：Royalty / Ideology / Biotech / Odyssey（Anomaly 不要・完全除外）
※セーブ互換：Schema v9 維持、Harmony 不使用
"@
[IO.File]::WriteAllText((Join-Path $modsOut 'README_Modules_JA.txt'), $readmeText, $utf8)

$combinedZip = Join-Path $pkgOut ("InheritanceSphere_" + $VersionTag + "_ModularAll7.zip")
[System.IO.Compression.ZipFile]::CreateFromDirectory($modsOut, $combinedZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)

$sumLines = New-Object System.Collections.Generic.List[string]
$cHash = (Get-FileHash -LiteralPath $combinedZip -Algorithm SHA256).Hash
$cSizeKB = [Math]::Round((Get-Item -LiteralPath $combinedZip).Length / 1024.0, 1)
$sumLines.Add("$cHash  $(Split-Path -Leaf $combinedZip)  (${cSizeKB} KB)")

$summary = @()
foreach ($m in $allModules) {
    $mDir = Join-Path $modsOut $m
    $mFiles = @(Get-ChildItem -LiteralPath $mDir -Recurse -File)
    $mXmls  = @($mFiles | Where-Object { $_.Extension -ieq '.xml' })
    $mPngs  = @($mFiles | Where-Object { $_.Extension -ieq '.png' })
    # Validate XML well-formedness & zero Anomaly refs in each module
    foreach ($xf in $mXmls) {
        $null = Read-XmlSafe $xf.FullName
        $raw = [IO.File]::ReadAllText($xf.FullName, $utf8)
        if ($raw -match 'Ludeon\.RimWorld\.Anomaly') { throw "Prohibited Anomaly ref in $($xf.FullName)" }
    }
    # Create individual module ZIP (with top-level folder $m/ inside so users can unzip right into Mods/)
    $tmpWrap = Join-Path $OutRoot ("_wrap_" + $m)
    if (Test-Path -LiteralPath $tmpWrap) { Remove-Item -LiteralPath $tmpWrap -Recurse -Force }
    Copy-Item -LiteralPath $mDir -Destination (Join-Path $tmpWrap $m) -Recurse -Force
    $mZip = Join-Path $modPkgOut ("${m}_${VersionTag}.zip")
    [System.IO.Compression.ZipFile]::CreateFromDirectory($tmpWrap, $mZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
    Remove-Item -LiteralPath $tmpWrap -Recurse -Force

    $h = (Get-FileHash -LiteralPath $mZip -Algorithm SHA256).Hash
    $kb = [Math]::Round((Get-Item -LiteralPath $mZip).Length / 1024.0, 1)
    $sumLines.Add("$h  Modules/$(Split-Path -Leaf $mZip)  (${kb} KB)")
    $summary += [pscustomobject]@{ Module=$m; Files=$mFiles.Count; Xml=$mXmls.Count; Png=$mPngs.Count; ZipKB=$kb }
}

[IO.File]::WriteAllLines((Join-Path $pkgOut 'SHA256SUMS.txt'), $sumLines.ToArray(), $utf8)

$summary | Format-Table -AutoSize | Out-String | Write-Output
Write-Output "MODULAR_RELEASE_OK combined=$combinedZip sizeKB=$cSizeKB sha256=$cHash modules=7"
