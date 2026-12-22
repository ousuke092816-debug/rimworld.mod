[CmdletBinding()]
param(
    [string]$HeirloomDropDir    = 'C:\Inheritance\Art\HeirloomSheets',
    [string]$ExtraHairDropDir   = 'C:\Inheritance\Art\HairSheetsExtra',
    [string]$StorytellerDropDir = 'C:\Inheritance\Art\StorytellerSheets',
    [string]$ProcessedTexRoot   = 'C:\Inheritance\Art\Processed\Textures'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$compiler = New-Object System.CodeDom.Compiler.CompilerParameters
$compiler.CompilerOptions = '/langversion:5 /warnaserror+'
[void]$compiler.ReferencedAssemblies.Add('System.dll')
[void]$compiler.ReferencedAssemblies.Add('System.Drawing.dll')

Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class ExtraArtSlicer
{
    private static bool IsNearWhite(Color c, int minCh, int maxDiff)
    {
        if (c.A == 0) return true;
        int mn = Math.Min(c.R, Math.Min(c.G, c.B));
        int mx = Math.Max(c.R, Math.Max(c.G, c.B));
        return mn >= minCh && (mx - mn) <= maxDiff;
    }

    public static Bitmap SmartMatteRegion(Bitmap sheet, Rectangle srcRect, int whiteMinCh, int whiteMaxDiff)
    {
        int w = srcRect.Width, h = srcRect.Height;
        Bitmap crop = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(crop))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(sheet, new Rectangle(0, 0, w, h), srcRect, GraphicsUnit.Pixel);
        }

        BitmapData bd = crop.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int stride = bd.Stride;
        byte[] buf = new byte[stride * h];
        System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, buf, 0, buf.Length);

        bool[] bg = new bool[w * h];
        Queue<int> q = new Queue<int>();
        Action<int, int> push = delegate(int x, int y)
        {
            int idx = y * w + x;
            if (bg[idx]) return;
            int o = y * stride + x * 4;
            Color c = Color.FromArgb(buf[o + 3], buf[o + 2], buf[o + 1], buf[o]);
            if (IsNearWhite(c, whiteMinCh, whiteMaxDiff)) { bg[idx] = true; q.Enqueue(idx); }
        };

        for (int x = 0; x < w; x++) { push(x, 0); push(x, h - 1); }
        for (int y = 0; y < h; y++) { push(0, y); push(w - 1, y); }
        while (q.Count > 0)
        {
            int p = q.Dequeue();
            int x = p % w, y = p / w;
            if (x > 0) push(x - 1, y);
            if (x < w - 1) push(x + 1, y);
            if (y > 0) push(x, y - 1);
            if (y < h - 1) push(x, y + 1);
        }

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (bg[y * w + x])
                {
                    int o = y * stride + x * 4;
                    buf[o] = 0; buf[o + 1] = 0; buf[o + 2] = 0; buf[o + 3] = 0;
                }

        for (int pass = 0; pass < 2; pass++)
        {
            List<int> clearList = new List<int>();
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int idx = y * w + x;
                    if (bg[idx]) continue;
                    if (!(bg[idx - 1] || bg[idx + 1] || bg[idx - w] || bg[idx + w])) continue;
                    int o = y * stride + x * 4;
                    int b = buf[o], g2 = buf[o + 1], r = buf[o + 2];
                    int lum = (r * 299 + g2 * 587 + b * 114) / 1000;
                    int diff = Math.Max(r, Math.Max(g2, b)) - Math.Min(r, Math.Min(g2, b));
                    if (lum >= 216 && diff <= 22) clearList.Add(idx);
                    else if (lum >= 165 && diff <= 26)
                    {
                        double t = Math.Max(0.0, Math.Min(1.0, (245.0 - lum) / 130.0));
                        buf[o + 3] = (byte)Math.Round(255.0 * t);
                    }
                }
            }
            for (int i = 0; i < clearList.Count; i++)
            {
                int idx = clearList[i];
                bg[idx] = true;
                int o = (idx / w) * stride + (idx % w) * 4;
                buf[o] = 0; buf[o + 1] = 0; buf[o + 2] = 0; buf[o + 3] = 0;
            }
        }

        System.Runtime.InteropServices.Marshal.Copy(buf, 0, bd.Scan0, buf.Length);
        crop.UnlockBits(bd);
        return crop;
    }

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
        if (maxX < 0) throw new InvalidOperationException("Empty sprite after matte.");
        return Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
    }

    public static void SaveCentered(Bitmap src, Rectangle bounds, int targetW, int targetH, double marginRatio, bool bottomAlign, string outPath)
    {
        double availW = targetW * (1.0 - 2.0 * marginRatio);
        double availH = targetH * (1.0 - (bottomAlign ? marginRatio : 2.0 * marginRatio));
        double scale = Math.Min(availW / bounds.Width, availH / bounds.Height);
        int dw = Math.Max(1, (int)Math.Round(bounds.Width * scale));
        int dh = Math.Max(1, (int)Math.Round(bounds.Height * scale));
        int dx = (targetW - dw) / 2;
        int dy = bottomAlign ? (targetH - dh) : ((targetH - dh) / 2);

        using (Bitmap dst = new Bitmap(targetW, targetH, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(dst))
        {
            g.Clear(Color.Transparent);
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.DrawImage(src, new Rectangle(dx, dy, dw, dh), bounds, GraphicsUnit.Pixel);
            dst.Save(outPath, ImageFormat.Png);
        }
    }

    public static void SaveHairCrownAligned(Bitmap src, Rectangle bounds, int targetSize, int crownTopY, double targetWidth, int xOffset, string outPath)
    {
        double scale = Math.Min(targetWidth / Math.Max(1, bounds.Width), (targetSize - crownTopY - 4.0) / Math.Max(1, bounds.Height));
        int dw = Math.Max(1, (int)Math.Round(bounds.Width * scale));
        int dh = Math.Max(1, (int)Math.Round(bounds.Height * scale));
        int dx = (targetSize - dw) / 2 + xOffset;
        int dy = crownTopY;

        using (Bitmap dst = new Bitmap(targetSize, targetSize, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(dst))
        {
            g.Clear(Color.Transparent);
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.DrawImage(src, new Rectangle(dx, dy, dw, dh), bounds, GraphicsUnit.Pixel);
            dst.Save(outPath, ImageFormat.Png);
        }
    }

    public static void SaveSquareIcon(Bitmap src, int size, string outPath)
    {
        using (Bitmap dst = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(dst))
        {
            g.Clear(Color.Transparent);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.DrawImage(src, new Rectangle(0, 0, size, size), new Rectangle(0, 0, src.Width, src.Height), GraphicsUnit.Pixel);
            dst.Save(outPath, ImageFormat.Png);
        }
    }
}
'@ -CompilerParameters $compiler

function Find-Sheet([string]$dir, [string]$baseName) {
    foreach ($ext in @('.png', '.jpg', '.jpeg', '.webp')) {
        $p = Join-Path $dir ($baseName + $ext)
        if (Test-Path -LiteralPath $p -PathType Leaf) { return $p }
    }
    return $null
}

# 1. Process 18 Heirlooms (5 sheets -> 18 PNGs in Inheritance\Heirlooms)
$heirloomOut = Join-Path $ProcessedTexRoot 'Inheritance\Heirlooms'
$heirloomSheets = @(
    @{ Base='Heirloom_01'; Defs=@('INH_Heirloom_StarmoundStele','INH_Heirloom_StarmoundLamp','INH_Heirloom_StarmoundSeal','INH_Heirloom_IrontreeSeed') },
    @{ Base='Heirloom_02'; Defs=@('INH_Heirloom_IrontreeRoot','INH_Heirloom_IrontreeCup','INH_Heirloom_ForgeHammer','INH_Heirloom_ForgeTongs') },
    @{ Base='Heirloom_03'; Defs=@('INH_Heirloom_ForgeGauge','INH_Heirloom_WhitecrownBrooch','INH_Heirloom_WhitecrownSignet','INH_Heirloom_WhitecrownRibbon') },
    @{ Base='Heirloom_04'; Defs=@('INH_Heirloom_TideringKnot','INH_Heirloom_TideringShell','INH_Heirloom_TideringWeight','INH_Heirloom_SkymarkLens') },
    @{ Base='Heirloom_05'; Defs=@('INH_Heirloom_SkymarkCompass','INH_Heirloom_SkymarkMarker',$null,$null) }
)
$heirloomCount = 0
foreach ($hs in $heirloomSheets) {
    $sheetPath = Find-Sheet $HeirloomDropDir $hs.Base
    if ($null -eq $sheetPath) { continue }
    New-Item -ItemType Directory -Force -Path $heirloomOut | Out-Null
    $bmp = [System.Drawing.Bitmap]::new($sheetPath)
    try {
        $hw = [int]($bmp.Width / 2); $hh = [int]($bmp.Height / 2)
        for ($q = 0; $q -lt 4; $q++) {
            $dn = $hs.Defs[$q]
            if ([string]::IsNullOrEmpty($dn)) { continue }
            $rc = New-Object System.Drawing.Rectangle (($q % 2) * $hw), ([int]([Math]::Floor($q / 2)) * $hh), $hw, $hh
            $sp = [ExtraArtSlicer]::SmartMatteRegion($bmp, $rc, 238, 16)
            try {
                $b = [ExtraArtSlicer]::AlphaBounds($sp)
                $outFile = Join-Path $heirloomOut "$dn.png"
                [ExtraArtSlicer]::SaveCentered($sp, $b, 256, 256, 0.08, $false, $outFile)
                $heirloomCount++
                Write-Host "[HEIRLOOM] Sliced $dn -> $outFile"
            } finally { $sp.Dispose() }
        }
    } finally { $bmp.Dispose() }
}

# 2. Process 16 Extra Anime Hairstyles (S5..S8, E5..E8, N5..N8 -> 48 PNGs in Inheritance\Hair\Catalog)
$hairOutDir = Join-Path $ProcessedTexRoot 'Inheritance\Hair\Catalog'
$extraHairMeta = @(
    @{ Name='H17_Starmound_SideBraid';    TopY=46; Width=152.0; EastX=-10 },
    @{ Name='H18_Starmound_SweptBack';    TopY=46; Width=148.0; EastX=-6  },
    @{ Name='H19_Irontree_HimeWave';      TopY=46; Width=154.0; EastX=-10 },
    @{ Name='H20_Irontree_SoftMash';      TopY=46; Width=150.0; EastX=-6  },
    @{ Name='H21_Forge_SidePony';         TopY=34; Width=156.0; EastX=-12 },
    @{ Name='H22_Forge_UndercutCrop';     TopY=46; Width=148.0; EastX=-6  },
    @{ Name='H23_Whitecrown_NobleChignon';TopY=44; Width=152.0; EastX=-10 },
    @{ Name='H24_Whitecrown_NobleSweep';  TopY=46; Width=152.0; EastX=-8  },
    @{ Name='H25_Tidering_TwinBuns';      TopY=30; Width=162.0; EastX=-8  },
    @{ Name='H26_Tidering_TideWave';      TopY=44; Width=150.0; EastX=-6  },
    @{ Name='H27_Skymark_AsymBob';        TopY=48; Width=150.0; EastX=-6  },
    @{ Name='H28_Skymark_WindKnot';       TopY=32; Width=148.0; EastX=-8  },
    @{ Name='H29_Sphere_LongRinglets';    TopY=46; Width=158.0; EastX=-10 },
    @{ Name='H30_Sphere_CenterBob';       TopY=48; Width=148.0; EastX=-6  },
    @{ Name='H31_Sphere_ElderLong';       TopY=46; Width=150.0; EastX=-10 },
    @{ Name='H32_Sphere_AhogeShort';      TopY=30; Width=150.0; EastX=-6  }
)
$extraHairCount = 0
foreach ($dirSpec in @(@{ Prefix='S'; Suffix='south' }, @{ Prefix='E'; Suffix='east' }, @{ Prefix='N'; Suffix='north' })) {
    for ($g = 5; $g -le 8; $g++) {
        $sheetPath = Find-Sheet $ExtraHairDropDir "$($dirSpec.Prefix)$g"
        if ($null -eq $sheetPath) { continue }
        New-Item -ItemType Directory -Force -Path $hairOutDir | Out-Null
        $bmp = [System.Drawing.Bitmap]::new($sheetPath)
        try {
            $hw = [int]($bmp.Width / 2); $hh = [int]($bmp.Height / 2)
            for ($q = 0; $q -lt 4; $q++) {
                $idx = ($g - 5) * 4 + $q
                $hm = $extraHairMeta[$idx]
                $xOff = if ($dirSpec.Suffix -eq 'east') { [int]$hm.EastX } else { 0 }
                $rc = New-Object System.Drawing.Rectangle (($q % 2) * $hw), ([int]([Math]::Floor($q / 2)) * $hh), $hw, $hh
                $sp = [ExtraArtSlicer]::SmartMatteRegion($bmp, $rc, 238, 16)
                try {
                    $b = [ExtraArtSlicer]::AlphaBounds($sp)
                    $outFile = Join-Path $hairOutDir ("INH_Hair_$($hm.Name)_$($dirSpec.Suffix).png")
                    [ExtraArtSlicer]::SaveHairCrownAligned($sp, $b, 256, [int]$hm.TopY, [double]$hm.Width, $xOff, $outFile)
                    $extraHairCount++
                    Write-Host "[HAIR-EX] Sliced $($hm.Name) ($($dirSpec.Suffix)) -> $outFile"
                } finally { $sp.Dispose() }
            }
        } finally { $bmp.Dispose() }
    }
}

# 3. Process Storyteller Lira original portrait & icon -> Inheritance\UI\Storytellers\LiraLarge.png & LiraTiny.png
$liraCount = 0
$stOutDir = Join-Path $ProcessedTexRoot 'Inheritance\UI\Storytellers'
$liraPortrait = Find-Sheet $StorytellerDropDir 'Lira_Portrait'
if ($null -ne $liraPortrait) {
    New-Item -ItemType Directory -Force -Path $stOutDir | Out-Null
    $bmp = [System.Drawing.Bitmap]::new($liraPortrait)
    try {
        $rc = New-Object System.Drawing.Rectangle 0, 0, $bmp.Width, $bmp.Height
        $sp = [ExtraArtSlicer]::SmartMatteRegion($bmp, $rc, 240, 16)
        try {
            $b = [ExtraArtSlicer]::AlphaBounds($sp)
            $outLarge = Join-Path $stOutDir 'LiraLarge.png'
            [ExtraArtSlicer]::SaveCentered($sp, $b, 720, 840, 0.04, $true, $outLarge)
            $liraCount++
            Write-Host "[LIRA] Extracted transparent portrait -> $outLarge (720x840)"
        } finally { $sp.Dispose() }
    } finally { $bmp.Dispose() }
}
$liraIcon = Find-Sheet $StorytellerDropDir 'Lira_Icon'
if ($null -ne $liraIcon) {
    New-Item -ItemType Directory -Force -Path $stOutDir | Out-Null
    $bmp = [System.Drawing.Bitmap]::new($liraIcon)
    try {
        $outTiny = Join-Path $stOutDir 'LiraTiny.png'
        [ExtraArtSlicer]::SaveSquareIcon($bmp, 128, $outTiny)
        $liraCount++
        Write-Host "[LIRA] Saved icon -> $outTiny (128x128)"
    } finally { $bmp.Dispose() }
}

Write-Host "EXTRA_ART_DROPIN_OK heirlooms=$heirloomCount extra_hair=$extraHairCount lira=$liraCount"
