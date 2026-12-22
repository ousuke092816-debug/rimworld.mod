[CmdletBinding()]
param(
    [string]$ProcessedTexRoot = 'C:\Inheritance\Art\Processed\Textures'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$compiler = New-Object System.CodeDom.Compiler.CompilerParameters
$compiler.CompilerOptions = '/langversion:5 /warnaserror+'
[void]$compiler.ReferencedAssemblies.Add('System.dll')
[void]$compiler.ReferencedAssemblies.Add('System.Drawing.dll')

Add-Type -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class WornApparelFitter
{
    public static Rectangle AlphaBounds(Bitmap b)
    {
        int w = b.Width, h = b.Height;
        int minX = w, minY = h, maxX = -1, maxY = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (b.GetPixel(x, y).A > 16)
                {
                    if (x < minX) minX = x; if (x > maxX) maxX = x;
                    if (y < minY) minY = y; if (y > maxY) maxY = y;
                }
        if (maxX < 0) return new Rectangle(0, 0, w, h);
        return Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
    }

    public static Bitmap RenderFitted(Bitmap src, int dstW, int dstH, int dstX, int dstY, bool darkenBack, bool cutFaceWindow)
    {
        Rectangle sb = AlphaBounds(src);
        Bitmap dst = new Bitmap(256, 256, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(dst))
        {
            g.Clear(Color.Transparent);
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.DrawImage(src, new Rectangle(dstX, dstY, dstW, dstH), sb, GraphicsUnit.Pixel);
        }

        if (darkenBack)
        {
            for (int y = 0; y < 256; y++)
            {
                for (int x = 0; x < 256; x++)
                {
                    Color c = dst.GetPixel(x, y);
                    if (c.A == 0) continue;
                    // Slightly deepen back-view shading so north view reads distinctly from south
                    int r = (int)(c.R * 0.88);
                    int g2 = (int)(c.G * 0.88);
                    int b = (int)(c.B * 0.89);
                    dst.SetPixel(x, y, Color.FromArgb(c.A, r, g2, b));
                }
            }
        }

        if (cutFaceWindow)
        {
            // Open a clean oval face window over the anime eyes/mouth (center 128,136, rx=40, ry=34)
            // while keeping the outer hood rim intact!
            for (int y = 96; y <= 178; y++)
            {
                for (int x = 80; x <= 176; x++)
                {
                    double dx = (x - 128.0) / 42.0;
                    double dy = (y - 138.0) / 34.0;
                    if (dx * dx + dy * dy <= 1.0)
                    {
                        Color c = dst.GetPixel(x, y);
                        // Clear the cream/brown placeholder interior inside the hood opening
                        int lum = (c.R * 299 + c.G * 587 + c.B * 114) / 1000;
                        bool isGreenRim = (c.G > c.R + 12) && (c.G > c.B + 12);
                        bool isDarkOutline = lum < 45;
                        if (!isGreenRim && !isDarkOutline)
                            dst.SetPixel(x, y, Color.Transparent);
                    }
                }
            }
        }

        return dst;
    }

    public static void SavePng(Bitmap b, string path)
    {
        b.Save(path, ImageFormat.Png);
    }
}
'@ -CompilerParameters $compiler

. "$PSScriptRoot\Import-ArtDropIn.ps1" -LoadSlicerOnly -ProcessedTexRoot $ProcessedTexRoot
$sheetDir = Join-Path $PSScriptRoot '..\..\Art\VisualSheets'
$wornRoot = Join-Path $ProcessedTexRoot 'Inheritance\WornApparel'
New-Item -ItemType Directory -Force -Path $wornRoot | Out-Null

# 7 Body/Shell garments fitted to exact 6-species body bounds (Male: w=104,y=84..215; Female: w=94,y=87..213; East: w=73..81)
$bodyGarments = @(
    @{ Def='INH_App_StarmoundArmor';  Src='Inheritance\Things\starmound\Apparel\INH_App_StarmoundArmor.png';   WMod=1.08; HMod=1.02; YOff=0 },
    @{ Def='INH_App_StarmoundMantle'; Src='Inheritance\Things\starmound\Apparel\INH_App_StarmoundMantle.png';  WMod=1.10; HMod=1.04; YOff=-2 },
    @{ Def='INH_App_IrontreeCoat';    Src='Inheritance\Things\irontree\Apparel\INH_App_IrontreeCoat.png';      WMod=1.12; HMod=1.04; YOff=-2 },
    @{ Def='INH_App_ForgeArmor';      Src='Inheritance\Things\forge\Apparel\INH_App_ForgeArmor.png';           WMod=1.08; HMod=1.02; YOff=0 },
    @{ Def='INH_App_WhitecrownCoat';  Src='Inheritance\Things\whitecrown\Apparel\INH_App_WhitecrownCoat.png';  WMod=1.12; HMod=1.05; YOff=-2 },
    @{ Def='INH_App_TideringCoat';    Src='Inheritance\Things\tidering\Apparel\INH_App_TideringCoat.png';      WMod=1.08; HMod=1.04; YOff=0 },
    @{ Def='INH_App_SkymarkCoat';     Src='Inheritance\Things\skymark\Apparel\INH_App_SkymarkCoat.png';        WMod=1.12; HMod=1.02; YOff=-2 }
)

$bodyTypes = @(
    @{ Name='Male';   SouthW=108; SouthH=132; EastW=82; EastH=132; BaseY=84 },
    @{ Name='Female'; SouthW=98;  SouthH=128; EastW=74; EastH=128; BaseY=86 },
    @{ Name='Thin';   SouthW=92;  SouthH=128; EastW=70; EastH=128; BaseY=86 },
    @{ Name='Hulk';   SouthW=118; SouthH=136; EastW=88; EastH=136; BaseY=82 },
    @{ Name='Fat';    SouthW=120; SouthH=134; EastW=92; EastH=134; BaseY=84 }
)

function Get-GarmentView([int]$index, [int]$row) {
    $columns = if ($index -lt 4) { 4 } else { 3 }
    $file = if ($index -lt 4) { 'garmentsA.png' } else { 'garmentsB.png' }
    $col = if ($index -lt 4) { $index } else { $index - 4 }
    $atlas = [Drawing.Bitmap]::new((Join-Path $sheetDir $file))
    try {
        $w = [int][math]::Floor($atlas.Width / $columns)
        $h = [int][math]::Floor($atlas.Height / 2)
        $area = [Drawing.Rectangle]::new(($w*$col), ($h*$row), $w, $h)
        return [SmartArtSlicer]::ExtractRegion($atlas, $area, 239, 16)
    } finally { $atlas.Dispose() }
}

$totalPngs = 0
foreach ($g in $bodyGarments) {
    $srcPath = Join-Path $ProcessedTexRoot $g.Src
    if (!(Test-Path -LiteralPath $srcPath)) { continue }
    $outDir = Join-Path $wornRoot $g.Def
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null
    $srcBmp = [System.Drawing.Bitmap]::new($srcPath)
    $side = $back = $null
    try {
        $column = [array]::IndexOf($bodyGarments,$g)
        $side = Get-GarmentView $column 0
        $back = Get-GarmentView $column 1
        foreach ($bt in $bodyTypes) {
            $sw = [int][Math]::Round($bt.SouthW * $g.WMod)
            $sh = [int][Math]::Round($bt.SouthH * $g.HMod)
            $ew = [int][Math]::Round($bt.EastW  * $g.WMod)
            $eh = [int][Math]::Round($bt.EastH  * $g.HMod)
            $sy = $bt.BaseY + $g.YOff

            $bSouth = [WornApparelFitter]::RenderFitted($srcBmp, $sw, $sh, [int]((256 - $sw)/2), $sy, $false, $false)
            try { [WornApparelFitter]::SavePng($bSouth, (Join-Path $outDir "$($g.Def)_$($bt.Name)_south.png")); $totalPngs++ } finally { $bSouth.Dispose() }

            $bEast = [WornApparelFitter]::RenderFitted($side, $ew, $eh, [int]((256 - $ew)/2), $sy, $false, $false)
            try { [WornApparelFitter]::SavePng($bEast, (Join-Path $outDir "$($g.Def)_$($bt.Name)_east.png")); $totalPngs++ } finally { $bEast.Dispose() }

            $bNorth = [WornApparelFitter]::RenderFitted($back, $sw, $sh, [int]((256 - $sw)/2), $sy, $true, $false)
            try { [WornApparelFitter]::SavePng($bNorth, (Join-Path $outDir "$($g.Def)_$($bt.Name)_north.png")); $totalPngs++ } finally { $bNorth.Dispose() }
        }
    } finally {
        if ($side) { $side.Dispose() }
        if ($back) { $back.Dispose() }
        $srcBmp.Dispose()
    }
}

# 4 Overhead headgear fitted to exact 6-species head bounds (x=68..187, y=68..187)
$headGarments = @(
    @{ Def='INH_App_IrontreeHood';    Src='Inheritance\Things\irontree\Apparel\INH_App_IrontreeHood.png';     SW=146; SH=142; SY=54; CutFace=$true },
    @{ Def='INH_App_ForgeMask';       Src='Inheritance\Things\forge\Apparel\INH_App_ForgeMask.png';           SW=120; SH=116; SY=72; CutFace=$false },
    @{ Def='INH_App_WhitecrownHelm';  Src='Inheritance\Things\whitecrown\Apparel\INH_App_WhitecrownHelm.png'; SW=130; SH=90;  SY=52; CutFace=$false },
    @{ Def='INH_App_SkymarkGoggles';  Src='Inheritance\Things\skymark\Apparel\INH_App_SkymarkGoggles.png';    SW=110; SH=42;  SY=120; CutFace=$false }
)

# Left, top, width, height in the 256px head canvas. Atlas order follows $headGarments.
$placements = @{
    east = @(@(53,51,120,148),@(74,69,124,120),@(62,53,137,88),@(72,120,118,40))
    north = @(@(55,54,146,142),@(66,71,124,116),@(63,52,130,90),@(67,125,122,23))
}
foreach ($h in $headGarments) {
    $srcPath = Join-Path $ProcessedTexRoot $h.Src
    if (!(Test-Path -LiteralPath $srcPath)) { continue }
    $outDir = Join-Path $wornRoot $h.Def
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null
    $srcBmp = [System.Drawing.Bitmap]::new($srcPath)
    try {
        $bSouth = [WornApparelFitter]::RenderFitted($srcBmp, $h.SW, $h.SH, [int]((256 - $h.SW)/2), $h.SY, $false, $h.CutFace)
        try { [WornApparelFitter]::SavePng($bSouth, (Join-Path $outDir "$($h.Def)_south.png")); $totalPngs++ } finally { $bSouth.Dispose() }

        $slot = [array]::IndexOf($headGarments,$h)
        foreach ($direction in 'east','north') {
            $sheet = [Drawing.Bitmap]::new((Join-Path $sheetDir "gear$direction.png"))
            try { $part = [SmartArtSlicer]::ExtractQuadrantSmartMatte($sheet,$slot,238,16) }
            finally { $sheet.Dispose() }
            $box = $placements[$direction][$slot]
            try { $piece = [WornApparelFitter]::RenderFitted($part,$box[2],$box[3],$box[0],$box[1],$false,$false) }
            finally { $part.Dispose() }
            try { [WornApparelFitter]::SavePng($piece,(Join-Path $outDir "$($h.Def)_$direction.png")); $totalPngs++ }
            finally { $piece.Dispose() }
        }
    } finally { $srcBmp.Dispose() }
}

Write-Host "WORN_APPAREL_OK count=$totalPngs dir=$wornRoot"
