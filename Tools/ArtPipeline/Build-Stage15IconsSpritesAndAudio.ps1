[CmdletBinding()]
param(
    [string]$TexRoot = 'C:\Inheritance\Art\Processed\Textures',
    [string]$SoundRoot = 'C:\Inheritance\Art\Processed\Sounds'
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function Ensure-Dir([string]$path) {
    if (-not (Test-Path -LiteralPath $path)) { New-Item -ItemType Directory -Force -Path $path | Out-Null }
}

function Save-Png([System.Drawing.Bitmap]$bmp, [string]$path) {
    Ensure-Dir (Split-Path -Parent $path)
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

function New-Canvas([int]$w, [int]$h) {
    $bmp = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::FromArgb(0, 0, 0, 0))
    return ,@($bmp, $g)
}

function Draw-BadgeIcon([string]$outPath, [int[]]$c1, [int[]]$c2, [string]$shape, [int]$seed) {
    $pair = New-Canvas 128 128
    $bmp = $pair[0]; $g = $pair[1]
    $rect = New-Object System.Drawing.Rectangle(14, 14, 100, 100)
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(14, 14)),
        (New-Object System.Drawing.Point(114, 114)),
        [System.Drawing.Color]::FromArgb(245, $c1[0], $c1[1], $c1[2]),
        [System.Drawing.Color]::FromArgb(245, $c2[0], $c2[1], $c2[2])
    )
    $rimPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(235, [Math]::Min(255, $c1[0]+70), [Math]::Min(255, $c1[1]+70), [Math]::Min(255, $c1[2]+70)), 4)
    $darkPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(230, 14, 18, 24), 4)

    # Hexagonal or circular emblem backdrop
    if (($seed % 2) -eq 0) {
        $pts = New-Object System.Drawing.PointF[] 6
        for ($i = 0; $i -lt 6; $i++) {
            $ang = ([Math]::PI / 3.0) * $i - ([Math]::PI / 6.0)
            $pts[$i] = New-Object System.Drawing.PointF([float](64 + 50 * [Math]::Cos($ang)), [float](64 + 50 * [Math]::Sin($ang)))
        }
        $g.FillPolygon($bgBrush, $pts)
        $g.DrawPolygon($darkPen, $pts)
        $ptsIn = New-Object System.Drawing.PointF[] 6
        for ($i = 0; $i -lt 6; $i++) {
            $ang = ([Math]::PI / 3.0) * $i - ([Math]::PI / 6.0)
            $ptsIn[$i] = New-Object System.Drawing.PointF([float](64 + 44 * [Math]::Cos($ang)), [float](64 + 44 * [Math]::Sin($ang)))
        }
        $g.DrawPolygon($rimPen, $ptsIn)
    } else {
        $g.FillEllipse($bgBrush, $rect)
        $g.DrawEllipse($darkPen, $rect)
        $g.DrawEllipse($rimPen, 19, 19, 90, 90)
    }

    $fg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(245, 246, 250, 255))
    $fgPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(245, 246, 250, 255), 5)
    $accent = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(220, [Math]::Min(255, $c1[0]+95), [Math]::Min(255, $c1[1]+95), [Math]::Min(255, $c1[2]+95)))

    switch ($shape) {
        'rings' {
            $g.DrawEllipse($fgPen, 36, 36, 56, 56)
            $g.DrawEllipse($fgPen, 48, 48, 32, 32)
            $g.FillEllipse($fg, 58, 58, 12, 12)
        }
        'leaf' {
            $g.FillEllipse($fg, 44, 34, 40, 60)
            $g.DrawLine($darkPen, 64, 34, 64, 96)
            $g.DrawLine($darkPen, 64, 54, 48, 66)
            $g.DrawLine($darkPen, 64, 68, 80, 56)
        }
        'flame' {
            $p = @(
                (New-Object System.Drawing.PointF(64, 28)),
                (New-Object System.Drawing.PointF(88, 66)),
                (New-Object System.Drawing.PointF(76, 94)),
                (New-Object System.Drawing.PointF(52, 94)),
                (New-Object System.Drawing.PointF(40, 66))
            )
            $g.FillPolygon($fg, $p)
            $g.FillEllipse($accent, 54, 62, 20, 26)
        }
        'crystal' {
            $p = @(
                (New-Object System.Drawing.PointF(64, 26)),
                (New-Object System.Drawing.PointF(86, 58)),
                (New-Object System.Drawing.PointF(64, 100)),
                (New-Object System.Drawing.PointF(42, 58))
            )
            $g.FillPolygon($fg, $p)
            $g.DrawLine($darkPen, 64, 26, 64, 100)
            $g.DrawLine($darkPen, 42, 58, 86, 58)
        }
        'wave' {
            $g.DrawArc($fgPen, 32, 42, 34, 34, 180, 180)
            $g.DrawArc($fgPen, 62, 42, 34, 34, 0, 180)
            $g.DrawArc($fgPen, 38, 58, 52, 28, 190, 160)
        }
        'crosshair' {
            $g.DrawEllipse($fgPen, 38, 38, 52, 52)
            $g.DrawLine($fgPen, 64, 26, 64, 46)
            $g.DrawLine($fgPen, 64, 82, 64, 102)
            $g.DrawLine($fgPen, 26, 64, 46, 64)
            $g.DrawLine($fgPen, 82, 64, 102, 64)
            $g.FillEllipse($accent, 58, 58, 12, 12)
        }
        'wing' {
            $p1 = @((New-Object System.Drawing.PointF(30, 50)),(New-Object System.Drawing.PointF(62, 62)),(New-Object System.Drawing.PointF(42, 86)))
            $p2 = @((New-Object System.Drawing.PointF(98, 50)),(New-Object System.Drawing.PointF(66, 62)),(New-Object System.Drawing.PointF(86, 86)))
            $g.FillPolygon($fg, $p1); $g.FillPolygon($fg, $p2)
            $g.FillEllipse($accent, 56, 44, 16, 40)
        }
        'shield' {
            $p = @(
                (New-Object System.Drawing.PointF(40, 34)),
                (New-Object System.Drawing.PointF(88, 34)),
                (New-Object System.Drawing.PointF(88, 68)),
                (New-Object System.Drawing.PointF(64, 98)),
                (New-Object System.Drawing.PointF(40, 68))
            )
            $g.FillPolygon($fg, $p)
            $g.DrawLine($darkPen, 64, 38, 64, 92)
        }
        'star' {
            $pts = New-Object System.Drawing.PointF[] 10
            for ($i = 0; $i -lt 10; $i++) {
                $r = if (($i % 2) -eq 0) { 34 } else { 15 }
                $ang = ([Math]::PI / 5.0) * $i - ([Math]::PI / 2.0)
                $pts[$i] = New-Object System.Drawing.PointF([float](64 + $r * [Math]::Cos($ang)), [float](64 + $r * [Math]::Sin($ang)))
            }
            $g.FillPolygon($fg, $pts)
        }
        'bolt' {
            $p = @(
                (New-Object System.Drawing.PointF(70, 26)),
                (New-Object System.Drawing.PointF(42, 66)),
                (New-Object System.Drawing.PointF(62, 66)),
                (New-Object System.Drawing.PointF(54, 102)),
                (New-Object System.Drawing.PointF(86, 58)),
                (New-Object System.Drawing.PointF(66, 58))
            )
            $g.FillPolygon($fg, $p)
        }
        'cross' {
            $g.FillRectangle($fg, 54, 32, 20, 64)
            $g.FillRectangle($fg, 32, 54, 64, 20)
        }
        'dna' {
            $g.DrawArc($fgPen, 38, 28, 52, 36, 0, 180)
            $g.DrawArc($fgPen, 38, 64, 52, 36, 180, 180)
            $g.DrawLine($fgPen, 46, 46, 82, 82)
            $g.DrawLine($fgPen, 82, 46, 46, 82)
        }
        default {
            $g.DrawRectangle($fgPen, 42, 42, 44, 44)
            $g.FillEllipse($accent, 52, 52, 24, 24)
        }
    }

    $bgBrush.Dispose(); $rimPen.Dispose(); $darkPen.Dispose(); $fg.Dispose(); $fgPen.Dispose(); $accent.Dispose(); $g.Dispose()
    Save-Png $bmp $outPath
}

# 1. Generate all 43 Gene & Ability Icons (7 Abilities + 36 Expanded Genes)
$iconDir = Join-Path $TexRoot 'Inheritance\GeneIcons'
$iconSpecs = @(
    @('INH_Ability_MemoryWeight', @(195,155,75), @(95,70,35), 'rings'),
    @('INH_Ability_RootMend', @(75,175,95), @(30,90,45), 'leaf'),
    @('INH_Ability_ForgeOverdrive', @(230,105,45), @(130,38,22), 'flame'),
    @('INH_Ability_FrostBastion', @(135,205,245), @(55,105,155), 'crystal'),
    @('INH_Ability_TideBlink', @(55,185,195), @(22,90,110), 'wave'),
    @('INH_Ability_SkyMark', @(225,215,155), @(110,105,70), 'crosshair'),
    @('INH_Ability_FeatherGlide', @(190,210,245), @(85,105,150), 'wing'),

    @('INH_Gene_Photosynthesis', @(90,185,80), @(40,105,35), 'leaf'),
    @('INH_Gene_CryoVitality', @(130,205,245), @(55,105,150), 'crystal'),
    @('INH_Gene_ThermalSurge', @(230,115,50), @(135,45,25), 'flame'),
    @('INH_Gene_HydroGlide', @(50,185,195), @(24,95,115), 'wave'),
    @('INH_Gene_SubterraneanFocus', @(175,145,85), @(85,68,38), 'rings'),
    @('INH_Gene_HighAltitudePoise', @(220,205,150), @(105,98,68), 'crosshair'),

    @('INH_Gene_TitanFrame', @(185,130,75), @(95,60,32), 'shield'),
    @('INH_Gene_NimbleFrame', @(95,195,180), @(40,105,98), 'wing'),
    @('INH_Gene_StoneCarapace', @(145,145,155), @(68,72,80), 'shield'),
    @('INH_Gene_UnstoppableCharge', @(215,95,70), @(115,38,28), 'bolt'),
    @('INH_Gene_BattleAdrenaline', @(225,70,80), @(125,25,35), 'bolt'),
    @('INH_Gene_RegenMarrow', @(85,190,120), @(35,100,60), 'cross'),

    @('INH_Gene_HaloResonance', @(245,215,120), @(145,115,45), 'star'),
    @('INH_Gene_FeatherGlide', @(175,205,245), @(75,100,150), 'wing'),
    @('INH_Gene_HarmonicCharm', @(225,140,185), @(125,60,95), 'star'),
    @('INH_Gene_ArchivalMind', @(120,165,235), @(50,78,135), 'rings'),
    @('INH_Gene_PsychicBastion', @(155,120,230), @(75,50,135), 'shield'),
    @('INH_Gene_ArtisanHands', @(215,165,85), @(115,80,35), 'star'),

    @('INH_Gene_MineralDigestion', @(95,180,155), @(42,95,82), 'dna'),
    @('INH_Gene_SwarmChitin', @(75,195,215), @(35,88,110), 'crystal'),
    @('INH_Gene_ResonancePulse', @(165,95,220), @(78,38,125), 'rings'),
    @('INH_Gene_UnstableAdaptation', @(205,105,195), @(95,42,105), 'dna'),
    @('INH_Gene_BioluminescentBlood', @(85,220,210), @(35,115,115), 'cross'),
    @('INH_Gene_OvermindSpark', @(225,75,110), @(55,175,205), 'star'),

    @('INH_Gene_TirelessCraft', @(125,175,215), @(55,88,120), 'bolt'),
    @('INH_Gene_MasterChef', @(225,175,95), @(125,88,38), 'flame'),
    @('INH_Gene_GreenThumb', @(80,185,95), @(35,98,45), 'leaf'),
    @('INH_Gene_FieldSurgeon', @(95,205,165), @(40,110,85), 'cross'),
    @('INH_Gene_CaravanStrider', @(195,155,95), @(95,72,40), 'wave'),
    @('INH_Gene_NobleBearing', @(235,195,115), @(135,95,45), 'star'),

    @('INH_Gene_SunlightSensitivity', @(110,85,125), @(55,40,68), 'crosshair'),
    @('INH_Gene_BrittleBones', @(145,80,85), @(75,35,40), 'crystal'),
    @('INH_Gene_HeavySlumber', @(85,95,135), @(42,48,75), 'rings'),
    @('INH_Gene_ColdBlooded', @(85,125,145), @(40,62,78), 'wave'),
    @('INH_Gene_ClumsyFingers', @(135,105,85), @(68,50,38), 'shield'),
    @('INH_Gene_SolitarySoul', @(95,105,120), @(48,54,65), 'dna')
)

$idx = 0
foreach ($s in $iconSpecs) {
    Draw-BadgeIcon (Join-Path $iconDir ($s[0] + '.png')) $s[1] $s[2] $s[3] $idx
    $idx++
}

# 2. Six Cultural Animals (3 directions: south, east, north) + 6 Product Icons
$animalDir = Join-Path $TexRoot 'Inheritance\Stage15\Animals'
$prodDir = Join-Path $TexRoot 'Inheritance\Stage15\Products'
$animalSpecs = @(
    @{ Name='INH_Animal_StoneTortoise'; Body=@(138,128,108); Accent=@(218,185,105); Kind='tortoise'; Prod='INH_Prod_StoneScale'; Shape='shield' },
    @{ Name='INH_Animal_BarkStag';      Body=@(112,86,62);   Accent=@(125,195,95);  Kind='stag';     Prod='INH_Prod_BarkTruffle'; Shape='leaf' },
    @{ Name='INH_Animal_EmberHound';    Body=@(72,62,64);    Accent=@(245,120,48);  Kind='hound';    Prod='INH_Prod_EmberPelt'; Shape='flame' },
    @{ Name='INH_Animal_FrostWolf';     Body=@(225,235,248); Accent=@(120,195,245); Kind='wolf';     Prod='INH_Prod_FrostFleece'; Shape='crystal' },
    @{ Name='INH_Animal_TideDrake';      Body=@(46,125,135);  Accent=@(110,235,225); Kind='drake';    Prod='INH_Prod_TideEgg'; Shape='wave' },
    @{ Name='INH_Animal_SkymarkRoc';     Body=@(235,228,205); Accent=@(225,195,115); Kind='roc';      Prod='INH_Prod_SkyPlume'; Shape='wing' },
    @{ Name='INH_Animal_SphereOx';       Body=@(104,76,56);   Accent=@(232,216,182); Kind='ox';       Prod='INH_Prod_MossWool'; Shape='shield' },
    @{ Name='INH_Animal_MossSheep';      Body=@(176,204,162); Accent=@(236,242,226); Kind='sheep';    Prod='INH_Prod_MossWool'; Shape='leaf' },
    @{ Name='INH_Animal_LanternFox';     Body=@(224,126,64);  Accent=@(255,232,120); Kind='fox';      Prod='INH_Prod_CrystalFur'; Shape='flame' },
    @{ Name='INH_Animal_CrestFowl';      Body=@(236,216,184); Accent=@(218,74,64);   Kind='fowl';     Prod='INH_Prod_MossWool'; Shape='wing' },
    @{ Name='INH_Animal_DuneStrider';    Body=@(202,168,116); Accent=@(142,102,62);  Kind='strider';  Prod='INH_Prod_MossWool'; Shape='bolt' },
    @{ Name='INH_Animal_CrystalStalker'; Body=@(68,82,106);   Accent=@(102,238,242); Kind='stalker';  Prod='INH_Prod_CrystalFur'; Shape='crystal' },
    @{ Name='INH_Animal_AmberBoar';      Body=@(96,64,46);    Accent=@(235,168,58);  Kind='boar';     Prod='INH_Prod_CoralChitin'; Shape='shield' },
    @{ Name='INH_Animal_GlowMoth';       Body=@(218,236,242); Accent=@(112,232,216); Kind='moth';     Prod='INH_Prod_CoralChitin'; Shape='wing' },
    @{ Name='INH_Animal_GlacierYak';     Body=@(224,234,244); Accent=@(138,162,192); Kind='ox';       Prod='INH_Prod_CoralChitin'; Shape='crystal' },
    @{ Name='INH_Animal_MireHippo';      Body=@(92,98,86);    Accent=@(148,164,122); Kind='tortoise'; Prod='INH_Prod_CoralChitin'; Shape='shield' },
    @{ Name='INH_Animal_PebbleRabbit';   Body=@(186,176,162); Accent=@(238,232,222); Kind='fox';      Prod='INH_Prod_CoralChitin'; Shape='star' },
    @{ Name='INH_Animal_SpireGoat';      Body=@(198,194,186); Accent=@(118,108,98);  Kind='stag';     Prod='INH_Prod_CoralChitin'; Shape='bolt' },
    @{ Name='INH_Animal_CoralCrab';      Body=@(224,96,78);   Accent=@(252,188,136); Kind='tortoise'; Prod='INH_Prod_CoralChitin'; Shape='crystal' },
    @{ Name='INH_Animal_SableOwl';       Body=@(64,56,52);    Accent=@(242,202,94);  Kind='roc';      Prod='INH_Prod_CoralChitin'; Shape='wing' },
    @{ Name='INH_Animal_CinderScorpion'; Body=@(82,42,36);    Accent=@(245,112,48);  Kind='stalker';  Prod='INH_Prod_CoralChitin'; Shape='flame' },
    @{ Name='INH_Animal_CanopyApe';      Body=@(108,112,122); Accent=@(224,228,236); Kind='hound';    Prod='INH_Prod_CoralChitin'; Shape='star' },
    @{ Name='INH_Animal_BorealElk';      Body=@(118,88,62);   Accent=@(226,204,162); Kind='stag';     Prod='INH_Prod_CoralChitin'; Shape='leaf' },
    @{ Name='INH_Animal_StarlightBear';  Body=@(36,44,78);    Accent=@(242,224,148); Kind='stalker';  Prod='INH_Prod_CoralChitin'; Shape='star' }
)

foreach ($a in $animalSpecs) {
    Draw-BadgeIcon (Join-Path $prodDir ($a.Prod + '.png')) $a.Accent $a.Body $a.Shape 1
    foreach ($dir in @('south', 'east', 'north')) {
        $pair = New-Canvas 256 256
        $bmp = $pair[0]; $g = $pair[1]
        $bodyBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, $a.Body[0], $a.Body[1], $a.Body[2]))
        $accBrush  = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, $a.Accent[0], $a.Accent[1], $a.Accent[2]))
        $outPen    = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 22, 24, 30), 6)
        $eyeBrush  = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 242, 165))
        $shadow    = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(65, 10, 12, 18))

        $g.FillEllipse($shadow, 46, 178, 164, 42)
        if ($dir -eq 'east') {
            # Side profile facing right
            $g.FillEllipse($bodyBrush, 52, 92, 140, 92); $g.DrawEllipse($outPen, 52, 92, 140, 92)
            # Legs
            $g.FillRectangle($bodyBrush, 72, 166, 20, 42); $g.DrawRectangle($outPen, 72, 166, 20, 42)
            $g.FillRectangle($bodyBrush, 148, 166, 20, 42); $g.DrawRectangle($outPen, 148, 166, 20, 42)
            # Head on right
            $g.FillEllipse($bodyBrush, 162, 66, 60, 52); $g.DrawEllipse($outPen, 162, 66, 60, 52)
            $g.FillEllipse($eyeBrush, 198, 82, 10, 10)
            # Tail / crest / wings
            if ($a.Kind -eq 'tortoise') {
                $g.FillEllipse($accBrush, 68, 98, 108, 66); $g.DrawEllipse($outPen, 68, 98, 108, 66)
            } elseif ($a.Kind -eq 'stag' -or $a.Kind -eq 'ox') {
                $g.DrawLine($outPen, 188, 68, 212, 34); $g.DrawLine($outPen, 188, 68, 166, 38)
                $g.FillEllipse($accBrush, 196, 24, 20, 20); $g.FillEllipse($accBrush, 158, 28, 18, 18)
            } elseif ($a.Kind -eq 'roc' -or $a.Kind -eq 'fowl') {
                $wp = @((New-Object System.Drawing.PointF(78, 118)),(New-Object System.Drawing.PointF(158, 98)),(New-Object System.Drawing.PointF(44, 62)))
                $g.FillPolygon($accBrush, $wp); $g.DrawPolygon($outPen, $wp)
            } elseif ($a.Kind -eq 'fox') {
                $tp = @((New-Object System.Drawing.PointF(54, 134)),(New-Object System.Drawing.PointF(18, 96)),(New-Object System.Drawing.PointF(42, 152)))
                $g.FillPolygon($bodyBrush, $tp); $g.DrawPolygon($outPen, $tp)
                $g.FillEllipse($accBrush, 10, 82, 26, 26)
            } elseif ($a.Kind -eq 'stalker') {
                $sp = @((New-Object System.Drawing.PointF(86, 94)),(New-Object System.Drawing.PointF(112, 54)),(New-Object System.Drawing.PointF(138, 94)))
                $g.FillPolygon($accBrush, $sp); $g.DrawPolygon($outPen, $sp)
            } else {
                $tp = @((New-Object System.Drawing.PointF(54, 134)),(New-Object System.Drawing.PointF(22, 104)),(New-Object System.Drawing.PointF(42, 152)))
                $g.FillPolygon($accBrush, $tp); $g.DrawPolygon($outPen, $tp)
                $g.FillEllipse($accBrush, 92, 104, 56, 26)
            }
        } else {
            # Front (south) or Back (north)
            $g.FillEllipse($bodyBrush, 68, 76, 120, 124); $g.DrawEllipse($outPen, 68, 76, 120, 124)
            $g.FillRectangle($bodyBrush, 82, 174, 24, 38); $g.DrawRectangle($outPen, 82, 174, 24, 38)
            $g.FillRectangle($bodyBrush, 150, 174, 24, 38); $g.DrawRectangle($outPen, 150, 174, 24, 38)
            if ($a.Kind -eq 'tortoise') {
                $g.FillEllipse($accBrush, 82, 92, 92, 86); $g.DrawEllipse($outPen, 82, 92, 92, 86)
            } elseif ($a.Kind -eq 'roc') {
                $g.FillEllipse($accBrush, 42, 96, 42, 74); $g.DrawEllipse($outPen, 42, 96, 42, 74)
                $g.FillEllipse($accBrush, 172, 96, 42, 74); $g.DrawEllipse($outPen, 172, 96, 42, 74)
            } else {
                $g.FillEllipse($accBrush, 96, 102, 64, 52)
            }
            $headY = if ($dir -eq 'south') { 52 } else { 42 }
            $g.FillEllipse($bodyBrush, 92, $headY, 72, 62); $g.DrawEllipse($outPen, 92, $headY, 72, 62)
            if ($a.Kind -eq 'stag') {
                $g.DrawLine($outPen, 106, $headY, 84, $headY - 26); $g.DrawLine($outPen, 150, $headY, 172, $headY - 26)
                $g.FillEllipse($accBrush, 74, $headY - 34, 20, 20); $g.FillEllipse($accBrush, 162, $headY - 34, 20, 20)
            }
            if ($dir -eq 'south') {
                $g.FillEllipse($eyeBrush, 108, $headY + 24, 12, 12)
                $g.FillEllipse($eyeBrush, 136, $headY + 24, 12, 12)
            }
        }
        $bodyBrush.Dispose(); $accBrush.Dispose(); $outPen.Dispose(); $eyeBrush.Dispose(); $shadow.Dispose(); $g.Dispose()
        Save-Png $bmp (Join-Path $animalDir ($a.Name + '_' + $dir + '.png'))
    }
}

# 3. Six Cultural Mega-Wonders (512x512 architectural monuments) + Vault Icon + Vault Chest + Frost Wall
$wonderDir = Join-Path $TexRoot 'Inheritance\Stage15\Wonders'
$wonderSpecs = @(
    @{ Name='INH_Wonder_MemorySpire';     Base=@(86,78,70);   Glow=@(235,198,110); Style='spire' },
    @{ Name='INH_Wonder_GrandMotherTree'; Base=@(78,56,42);   Glow=@(110,210,105); Style='tree' },
    @{ Name='INH_Wonder_DeepForgeCore';   Base=@(58,54,60);   Glow=@(250,120,48);  Style='forge' },
    @{ Name='INH_Wonder_FrostCathedral';  Base=@(175,198,225);Glow=@(140,220,255); Style='cathedral' },
    @{ Name='INH_Wonder_TidalLighthouse'; Base=@(44,105,118); Glow=@(115,240,235); Style='lighthouse' },
    @{ Name='INH_Wonder_StarObservatory'; Base=@(92,98,125);  Glow=@(245,232,175); Style='dome' }
)

foreach ($w in $wonderSpecs) {
    $pair = New-Canvas 512 512
    $bmp = $pair[0]; $g = $pair[1]
    $baseB = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, $w.Base[0], $w.Base[1], $w.Base[2]))
    $glowB = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(240, $w.Glow[0], $w.Glow[1], $w.Glow[2]))
    $auraB = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(65, $w.Glow[0], $w.Glow[1], $w.Glow[2]))
    $pen   = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 24, 28, 36), 8)
    $rimP  = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(230, $w.Glow[0], $w.Glow[1], $w.Glow[2]), 5)

    # Outer ceremonial plinth & soft glow
    $g.FillEllipse($auraB, 56, 76, 400, 380)
    $g.FillEllipse($baseB, 96, 136, 320, 290); $g.DrawEllipse($pen, 96, 136, 320, 290)
    $g.DrawEllipse($rimP, 114, 154, 284, 254)

    switch ($w.Style) {
        'spire' {
            $p = @((New-Object System.Drawing.PointF(256, 44)),(New-Object System.Drawing.PointF(324, 340)),(New-Object System.Drawing.PointF(188, 340)))
            $g.FillPolygon($baseB, $p); $g.DrawPolygon($pen, $p)
            $g.FillEllipse($glowB, 224, 118, 64, 64); $g.DrawEllipse($pen, 224, 118, 64, 64)
        }
        'tree' {
            $g.FillRectangle($baseB, 220, 220, 72, 150); $g.DrawRectangle($pen, 220, 220, 72, 150)
            $g.FillEllipse($glowB, 118, 72, 276, 210); $g.DrawEllipse($pen, 118, 72, 276, 210)
            $g.FillEllipse($auraB, 156, 108, 200, 140)
        }
        'forge' {
            $g.FillRectangle($baseB, 146, 128, 220, 240); $g.DrawRectangle($pen, 146, 128, 220, 240)
            $g.FillEllipse($glowB, 186, 174, 140, 140); $g.DrawEllipse($pen, 186, 174, 140, 140)
        }
        'cathedral' {
            $p1 = @((New-Object System.Drawing.PointF(256, 48)),(New-Object System.Drawing.PointF(346, 220)),(New-Object System.Drawing.PointF(346, 360)),(New-Object System.Drawing.PointF(166, 360)),(New-Object System.Drawing.PointF(166, 220)))
            $g.FillPolygon($baseB, $p1); $g.DrawPolygon($pen, $p1)
            $g.FillPolygon($glowB, @((New-Object System.Drawing.PointF(256, 112)),(New-Object System.Drawing.PointF(302, 232)),(New-Object System.Drawing.PointF(256, 330)),(New-Object System.Drawing.PointF(210, 232))))
        }
        'lighthouse' {
            $p = @((New-Object System.Drawing.PointF(216, 86)),(New-Object System.Drawing.PointF(296, 86)),(New-Object System.Drawing.PointF(330, 368)),(New-Object System.Drawing.PointF(182, 368)))
            $g.FillPolygon($baseB, $p); $g.DrawPolygon($pen, $p)
            $g.FillEllipse($glowB, 206, 56, 100, 100); $g.DrawEllipse($pen, 206, 56, 100, 100)
        }
        'dome' {
            $g.FillEllipse($baseB, 136, 98, 240, 240); $g.DrawEllipse($pen, 136, 98, 240, 240)
            $g.DrawArc($rimP, 112, 134, 288, 170, 0, 360)
            $g.FillEllipse($glowB, 212, 172, 88, 88); $g.DrawEllipse($pen, 212, 172, 88, 88)
        }
    }
    $baseB.Dispose(); $glowB.Dispose(); $auraB.Dispose(); $pen.Dispose(); $rimP.Dispose(); $g.Dispose()
    Save-Png $bmp (Join-Path $wonderDir ($w.Name + '.png'))
}

# Ancient Vault World Icon (256x256)
$stage15Tex = Join-Path $TexRoot 'Inheritance\Stage15'
Draw-BadgeIcon (Join-Path $stage15Tex 'INH_Vault_WorldIcon.png') @(235,195,95) @(45,62,88) 'star' 0

# Ancient Vault Sealed Reliquary Chest (256x256)
$pair = New-Canvas 256 256; $bmp = $pair[0]; $g = $pair[1]
$b1 = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 58, 72, 92))
$b2 = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 232, 192, 95))
$b3 = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(245, 95, 235, 245))
$pn = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 18, 22, 30), 7)
$g.FillRectangle($b1, 32, 68, 192, 128); $g.DrawRectangle($pn, 32, 68, 192, 128)
$g.FillRectangle($b2, 32, 116, 192, 28); $g.DrawRectangle($pn, 32, 116, 192, 28)
$g.FillEllipse($b3, 102, 104, 52, 52); $g.DrawEllipse($pn, 102, 104, 52, 52)
$b1.Dispose(); $b2.Dispose(); $b3.Dispose(); $pn.Dispose(); $g.Dispose()
Save-Png $bmp (Join-Path $stage15Tex 'INH_Vault_Chest.png')

# Temporary Frost Bastion Wall (256x256)
$pair = New-Canvas 256 256; $bmp = $pair[0]; $g = $pair[1]
$fb1 = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(230, 140, 215, 250))
$fb2 = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(215, 225, 248, 255))
$fpn = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 55, 118, 168), 6)
$pIce = @(
    (New-Object System.Drawing.PointF(30, 224)),(New-Object System.Drawing.PointF(54, 52)),
    (New-Object System.Drawing.PointF(108, 26)),(New-Object System.Drawing.PointF(152, 62)),
    (New-Object System.Drawing.PointF(196, 36)),(New-Object System.Drawing.PointF(228, 224))
)
$g.FillPolygon($fb1, $pIce); $g.DrawPolygon($fpn, $pIce)
$g.FillPolygon($fb2, @((New-Object System.Drawing.PointF(84, 212)),(New-Object System.Drawing.PointF(112, 56)),(New-Object System.Drawing.PointF(152, 212))))
$fb1.Dispose(); $fb2.Dispose(); $fpn.Dispose(); $g.Dispose()
Save-Png $bmp (Join-Path $stage15Tex 'INH_FrostWallTemp.png')

# 4. Synthesize 2 Atmospheric Loop BGM WAVs + 6 Racial Ability SFX WAVs (22050Hz 16-bit PCM mono)
function Write-Wav([string]$path, [double[]]$samples, [int]$sampleRate = 22050) {
    Ensure-Dir (Split-Path -Parent $path)
    $numSamples = $samples.Length
    $dataSize = $numSamples * 2
    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter($ms)
    $bw.Write([System.Text.Encoding]::ASCII.GetBytes('RIFF'))
    $bw.Write([int](36 + $dataSize))
    $bw.Write([System.Text.Encoding]::ASCII.GetBytes('WAVE'))
    $bw.Write([System.Text.Encoding]::ASCII.GetBytes('fmt '))
    $bw.Write([int]16)
    $bw.Write([int16]1)
    $bw.Write([int16]1)
    $bw.Write([int]$sampleRate)
    $bw.Write([int]($sampleRate * 2))
    $bw.Write([int16]2)
    $bw.Write([int16]16)
    $bw.Write([System.Text.Encoding]::ASCII.GetBytes('data'))
    $bw.Write([int]$dataSize)
    for ($i = 0; $i -lt $numSamples; $i++) {
        $v = [Math]::Max(-0.95, [Math]::Min(0.95, $samples[$i]))
        $bw.Write([int16]([Math]::Round($v * 32767.0)))
    }
    $bw.Flush()
    [IO.File]::WriteAllBytes($path, $ms.ToArray())
    $bw.Dispose(); $ms.Dispose()
}

$sr = 22050
$musicDir = Join-Path $SoundRoot 'Inheritance\Stage15\Music'
$sfxDir   = Join-Path $SoundRoot 'Inheritance\Stage15\Sfx'

# BGM 1: INH_Music_HiveDomain (32s eerie crystalline ambient loop in D minor)
$dur1 = 32.0; $n1 = [int]($sr * $dur1)
$buf1 = New-Object double[] $n1
$arp1 = @(293.66, 349.23, 440.0, 523.25, 587.33, 523.25, 440.0, 329.63)
for ($i = 0; $i -lt $n1; $i++) {
    $t = $i / [double]$sr
    $env = 1.0
    if ($t -lt 1.0) { $env = $t } elseif ($t -gt ($dur1 - 1.0)) { $env = $dur1 - $t }
    # Deep sub drone + choir fifth + shimmering crystalline arpeggio
    $drone = 0.28 * [Math]::Sin(2.0 * [Math]::PI * 73.42 * $t) + 0.16 * [Math]::Sin(2.0 * [Math]::PI * 110.0 * $t)
    $pad = 0.14 * [Math]::Sin(2.0 * [Math]::PI * 146.83 * $t + 0.4 * [Math]::Sin(0.5 * $t)) + 0.10 * [Math]::Sin(2.0 * [Math]::PI * 220.0 * $t)
    $step = [int]([Math]::Floor($t * 2.0)) % $arp1.Length
    $localT = ($t * 2.0) - [Math]::Floor($t * 2.0)
    $bellEnv = [Math]::Exp(-4.5 * $localT)
    $bell = 0.18 * $bellEnv * ([Math]::Sin(2.0 * [Math]::PI * $arp1[$step] * $t) + 0.35 * [Math]::Sin(2.0 * [Math]::PI * ($arp1[$step] * 2.0) * $t))
    $buf1[$i] = $env * ($drone + $pad + $bell) * 0.65
}
Write-Wav (Join-Path $musicDir 'INH_Music_HiveDomain.wav') $buf1 $sr

# BGM 2: INH_Music_OvermindBoss (32s dramatic driving orchestral-synth boss loop in C minor)
$dur2 = 32.0; $n2 = [int]($sr * $dur2)
$buf2 = New-Object double[] $n2
$bass2 = @(65.41, 65.41, 77.78, 73.42, 65.41, 65.41, 98.00, 87.31)
$lead2 = @(261.63, 311.13, 392.00, 369.99, 392.00, 466.16, 523.25, 392.00)
for ($i = 0; $i -lt $n2; $i++) {
    $t = $i / [double]$sr
    $env = 1.0
    if ($t -lt 0.6) { $env = $t / 0.6 } elseif ($t -gt ($dur2 - 0.6)) { $env = ($dur2 - $t) / 0.6 }
    $bar = [int]([Math]::Floor($t / 2.0)) % $bass2.Length
    $bf = $bass2[$bar]
    $beatT = ($t * 4.0) - [Math]::Floor($t * 4.0)
    $pulse = [Math]::Exp(-5.0 * $beatT)
    # Driving rhythmic bass + taiko kick + brass fifth + urgent crystal lead
    $kick = 0.34 * [Math]::Exp(-18.0 * $beatT) * [Math]::Sin(2.0 * [Math]::PI * (95.0 - 55.0 * $beatT) * $beatT)
    $sawBass = 0.24 * (0.6 + 0.4 * $pulse) * ([Math]::Sin(2.0 * [Math]::PI * $bf * $t) + 0.5 * [Math]::Sin(2.0 * [Math]::PI * ($bf * 2.0) * $t) + 0.25 * [Math]::Sin(2.0 * [Math]::PI * ($bf * 3.0) * $t))
    $leadIdx = [int]([Math]::Floor($t * 4.0)) % $lead2.Length
    $lf = $lead2[$leadIdx]
    $lead = 0.16 * [Math]::Exp(-3.2 * $beatT) * ([Math]::Sin(2.0 * [Math]::PI * $lf * $t) + 0.4 * [Math]::Sin(2.0 * [Math]::PI * ($lf * 1.5) * $t))
    $choir = 0.12 * [Math]::Sin(2.0 * [Math]::PI * 261.63 * $t) + 0.10 * [Math]::Sin(2.0 * [Math]::PI * 311.13 * $t)
    $buf2[$i] = $env * ($kick + $sawBass + $lead + $choir) * 0.72
}
Write-Wav (Join-Path $musicDir 'INH_Music_OvermindBoss.wav') $buf2 $sr

# 6 Racial Ability SFX (0.9s each)
$sfxSpecs = @(
    @('INH_Sfx_Ability_MemoryWeight', 140.0, 55.0, 'sweep'),
    @('INH_Sfx_Ability_RootMend', 440.0, 660.0, 'chime'),
    @('INH_Sfx_Ability_ForgeOverdrive', 190.0, 95.0, 'blast'),
    @('INH_Sfx_Ability_FrostBastion', 880.0, 1320.0, 'crystal'),
    @('INH_Sfx_Ability_TideBlink', 320.0, 980.0, 'whoosh'),
    @('INH_Sfx_Ability_SkyMark', 740.0, 1480.0, 'lock')
)
foreach ($sx in $sfxSpecs) {
    $durS = 0.85; $ns = [int]($sr * $durS)
    $sb = New-Object double[] $ns
    $f0 = [double]$sx[1]; $f1 = [double]$sx[2]
    for ($i = 0; $i -lt $ns; $i++) {
        $t = $i / [double]$sr
        $p = $t / $durS
        $env = [Math]::Sin([Math]::Min(1.0, $t / 0.03) * [Math]::PI / 2.0) * [Math]::Exp(-4.2 * $p)
        $f = $f0 + ($f1 - $f0) * $p
        $sig = [Math]::Sin(2.0 * [Math]::PI * $f * $t) + 0.45 * [Math]::Sin(2.0 * [Math]::PI * ($f * 1.5) * $t)
        if ($sx[3] -eq 'blast') { $sig += 0.35 * [Math]::Sin(2.0 * [Math]::PI * 52.0 * $t) }
        $sb[$i] = $env * $sig * 0.55
    }
    Write-Wav (Join-Path $sfxDir ($sx[0] + '.wav')) $sb $sr
}

Write-Output "STAGE15_ASSETS_OK icons=$($iconSpecs.Count) animals=18 products=6 wonders=6 extra=3 bgm=2 sfx=6"
