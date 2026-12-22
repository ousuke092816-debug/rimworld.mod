[CmdletBinding()]
param(
    [string]$ThingsDropDir = 'C:\Inheritance\Art\ThingsSheets',
    [string]$WornDropDir   = 'C:\Inheritance\Art\WornApparelSheets',
    [string]$ProcessedTexRoot = 'C:\Inheritance\Art\Processed\Textures',
    [int]$ThingSize = 256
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

public static class ThingsAndWornSlicer
{
    private static bool IsNearWhite(Color c, int minCh, int maxDiff)
    {
        if (c.A == 0) return true;
        int mn = Math.Min(c.R, Math.Min(c.G, c.B));
        int mx = Math.Max(c.R, Math.Max(c.G, c.B));
        return mn >= minCh && (mx - mn) <= maxDiff;
    }

    public static Bitmap ExtractSmartMatte(Bitmap sheet, int quadrant, int whiteMinCh, int whiteMaxDiff)
    {
        int hw = sheet.Width / 2;
        int hh = sheet.Height / 2;
        int ox = (quadrant % 2) * hw;
        int oy = (quadrant / 2) * hh;

        Bitmap crop = new Bitmap(hw, hh, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(crop))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(sheet, new Rectangle(0, 0, hw, hh), ox, oy, hw, hh, GraphicsUnit.Pixel);
        }

        BitmapData bd = crop.LockBits(new Rectangle(0, 0, hw, hh), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int stride = bd.Stride;
        byte[] buf = new byte[stride * hh];
        System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, buf, 0, buf.Length);

        bool[] bg = new bool[hw * hh];
        Queue<int> q = new Queue<int>();

        Action<int, int> push = delegate(int x, int y)
        {
            int idx = y * hw + x;
            if (bg[idx]) return;
            int o = y * stride + x * 4;
            Color c = Color.FromArgb(buf[o + 3], buf[o + 2], buf[o + 1], buf[o]);
            if (IsNearWhite(c, whiteMinCh, whiteMaxDiff))
            {
                bg[idx] = true;
                q.Enqueue(idx);
            }
        };

        for (int x = 0; x < hw; x++) { push(x, 0); push(x, hh - 1); }
        for (int y = 0; y < hh; y++) { push(0, y); push(hw - 1, y); }

        while (q.Count > 0)
        {
            int p = q.Dequeue();
            int x = p % hw, y = p / hw;
            if (x > 0) push(x - 1, y);
            if (x < hw - 1) push(x + 1, y);
            if (y > 0) push(x, y - 1);
            if (y < hh - 1) push(x, y + 1);
        }

        for (int y = 0; y < hh; y++)
            for (int x = 0; x < hw; x++)
                if (bg[y * hw + x])
                {
                    int o = y * stride + x * 4;
                    buf[o] = 0; buf[o + 1] = 0; buf[o + 2] = 0; buf[o + 3] = 0;
                }

        // 2-pass white-fringe cleanup along outer dark outline
        for (int pass = 0; pass < 2; pass++)
        {
            List<int> clearList = new List<int>();
            for (int y = 1; y < hh - 1; y++)
            {
                for (int x = 1; x < hw - 1; x++)
                {
                    int idx = y * hw + x;
                    if (bg[idx]) continue;
                    if (!(bg[idx - 1] || bg[idx + 1] || bg[idx - hw] || bg[idx + hw])) continue;
                    int o = y * stride + x * 4;
                    int b = buf[o], g2 = buf[o + 1], r = buf[o + 2];
                    int lum = (r * 299 + g2 * 587 + b * 114) / 1000;
                    int diff = Math.Max(r, Math.Max(g2, b)) - Math.Min(r, Math.Min(g2, b));
                    if (lum >= 214 && diff <= 22)
                    {
                        clearList.Add(idx);
                    }
                    else if (lum >= 155 && diff <= 26)
                    {
                        double t = Math.Max(0.0, Math.Min(1.0, (245.0 - lum) / 135.0));
                        buf[o + 3] = (byte)Math.Round(255.0 * t);
                        buf[o + 2] = (byte)Math.Min(r, 48);
                        buf[o + 1] = (byte)Math.Min(g2, 56);
                        buf[o] = (byte)Math.Min(b, 64);
                    }
                }
            }
            for (int i = 0; i < clearList.Count; i++)
            {
                int idx = clearList[i];
                bg[idx] = true;
                int o = (idx / hw) * stride + (idx % hw) * 4;
                buf[o] = 0; buf[o + 1] = 0; buf[o + 2] = 0; buf[o + 3] = 0;
            }
        }

        System.Runtime.InteropServices.Marshal.Copy(buf, 0, bd.Scan0, buf.Length);
        crop.UnlockBits(bd);
        return crop;
    }

    // Punch out enclosed pure-white openings (e.g. hood face window, rear goggle/mask strap gaps)
    // while preserving tiny specular glints (< minArea pixels).
    public static void ClearLargePureWhiteHoles(Bitmap b, int minArea)
    {
        int w = b.Width, h = b.Height;
        BitmapData bd = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int stride = bd.Stride;
        byte[] buf = new byte[stride * h];
        System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, buf, 0, buf.Length);

        bool[] vis = new bool[w * h];
        Queue<int> q = new Queue<int>();
        List<int> comp = new List<int>();

        for (int sy = 0; sy < h; sy++)
        {
            for (int sx = 0; sx < w; sx++)
            {
                int sIdx = sy * w + sx;
                if (vis[sIdx]) continue;
                int so = sy * stride + sx * 4;
                if (buf[so + 3] == 0) { vis[sIdx] = true; continue; }
                Color sc = Color.FromArgb(buf[so + 3], buf[so + 2], buf[so + 1], buf[so]);
                if (!IsNearWhite(sc, 244, 12)) { vis[sIdx] = true; continue; }

                comp.Clear();
                vis[sIdx] = true;
                q.Enqueue(sIdx);
                while (q.Count > 0)
                {
                    int p = q.Dequeue();
                    comp.Add(p);
                    int px = p % w, py = p / w;
                    int[] nbs = new int[] {
                        px > 0 ? p - 1 : -1,
                        px < w - 1 ? p + 1 : -1,
                        py > 0 ? p - w : -1,
                        py < h - 1 ? p + w : -1
                    };
                    for (int k = 0; k < 4; k++)
                    {
                        int np = nbs[k];
                        if (np < 0 || vis[np]) continue;
                        int no = (np / w) * stride + (np % w) * 4;
                        if (buf[no + 3] == 0) { vis[np] = true; continue; }
                        Color nc = Color.FromArgb(buf[no + 3], buf[no + 2], buf[no + 1], buf[no]);
                        if (IsNearWhite(nc, 242, 14)) { vis[np] = true; q.Enqueue(np); }
                    }
                }
                if (comp.Count >= minArea)
                {
                    for (int i = 0; i < comp.Count; i++)
                    {
                        int p = comp[i];
                        int o = (p / w) * stride + (p % w) * 4;
                        buf[o] = 0; buf[o + 1] = 0; buf[o + 2] = 0; buf[o + 3] = 0;
                    }
                }
            }
        }

        System.Runtime.InteropServices.Marshal.Copy(buf, 0, bd.Scan0, buf.Length);
        b.UnlockBits(bd);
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

    public static void SaveCentered(Bitmap src, Rectangle bounds, int targetSize, double marginRatio, string outPath)
    {
        double avail = targetSize * (1.0 - 2.0 * marginRatio);
        double scale = avail / Math.Max(bounds.Width, bounds.Height);
        int dw = Math.Max(1, (int)Math.Round(bounds.Width * scale));
        int dh = Math.Max(1, (int)Math.Round(bounds.Height * scale));
        int dx = (targetSize - dw) / 2;
        int dy = (targetSize - dh) / 2;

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

    public static void SaveBoxFitted(Bitmap src, Rectangle bounds, int dstW, int dstH, int dstX, int dstY, string outPath)
    {
        using (Bitmap dst = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(dst))
        {
            g.Clear(Color.Transparent);
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.DrawImage(src, new Rectangle(dstX, dstY, dstW, dstH), bounds, GraphicsUnit.Pixel);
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

# 1. Process 15 Cultural Things Sheets (60 PNGs)
$thingSheets = @(
    @{ Base='Arch_Starmound';  Margin=0.06; Out=@('starmound\Architecture\INH_Arch_StarmoundAnchorLamp.png','starmound\Architecture\INH_Arch_StarmoundArchive.png','starmound\Architecture\INH_Arch_StarmoundRepairBench.png','starmound\Architecture\INH_Arch_StarmoundSteleWall.png') },
    @{ Base='Arch_Irontree';   Margin=0.06; Out=@('irontree\Architecture\INH_Arch_IrontreeBed.png','irontree\Architecture\INH_Arch_IrontreeFence.png','irontree\Architecture\INH_Arch_IrontreeGreenhouse.png','irontree\Architecture\INH_Arch_IrontreeVat.png') },
    @{ Base='Arch_Forge';      Margin=0.06; Out=@('forge\Architecture\INH_Arch_ForgeAnvil.png','forge\Architecture\INH_Arch_ForgeFurnace.png','forge\Architecture\INH_Arch_ForgeGenerator.png','forge\Architecture\INH_Arch_ForgeShieldWall.png') },
    @{ Base='Arch_Whitecrown'; Margin=0.06; Out=@('whitecrown\Architecture\INH_Arch_WhitecrownFloor.png','whitecrown\Architecture\INH_Arch_WhitecrownRack.png','whitecrown\Architecture\INH_Arch_WhitecrownTable.png','whitecrown\Architecture\INH_Arch_WhitecrownWatchtower.png') },
    @{ Base='Arch_Tidering';   Margin=0.06; Out=@('tidering\Architecture\INH_Arch_TideringBasin.png','tidering\Architecture\INH_Arch_TideringPurifier.png','tidering\Architecture\INH_Arch_TideringRack.png','tidering\Architecture\INH_Arch_TideringSeawall.png') },
    @{ Base='Arch_Skymark';    Margin=0.06; Out=@('skymark\Architecture\INH_Arch_SkymarkBench.png','skymark\Architecture\INH_Arch_SkymarkFrame.png','skymark\Architecture\INH_Arch_SkymarkSignal.png','skymark\Architecture\INH_Arch_SkymarkTower.png') },

    @{ Base='Wep_01'; Margin=0.08; Out=@('starmound\Weapon\INH_Wep_StarmoundEchoGun.png','starmound\Weapon\INH_Wep_StarmoundHammer.png','irontree\Weapon\INH_Wep_IrontreeBlowgun.png','irontree\Weapon\INH_Wep_IrontreeSpear.png') },
    @{ Base='Wep_02'; Margin=0.08; Out=@('forge\Weapon\INH_Wep_ForgeMaul.png','forge\Weapon\INH_Wep_ForgeShotgun.png','whitecrown\Weapon\INH_Wep_WhitecrownBow.png','whitecrown\Weapon\INH_Wep_WhitecrownSpear.png') },
    @{ Base='Wep_03'; Margin=0.08; Out=@('tidering\Weapon\INH_Wep_TideringHarpoon.png','tidering\Weapon\INH_Wep_TideringWaterJet.png','skymark\Weapon\INH_Wep_SkymarkRifle.png','skymark\Weapon\INH_Wep_SkymarkSword.png') },

    @{ Base='Good_01'; Margin=0.09; Out=@('starmound\TradeGood\INH_Good_StarmoundSalt.png','starmound\TradeGood\INH_Good_StarmoundTablet.png','irontree\TradeGood\INH_Good_IrontreeFungus.png','irontree\TradeGood\INH_Good_IrontreeSap.png') },
    @{ Base='Good_02'; Margin=0.09; Out=@('forge\TradeGood\INH_Good_ForgeCeramic.png','forge\TradeGood\INH_Good_ForgeIron.png','whitecrown\TradeGood\INH_Good_WhitecrownMeat.png','whitecrown\TradeGood\INH_Good_WhitecrownTextile.png') },
    @{ Base='Good_03'; Margin=0.09; Out=@('tidering\TradeGood\INH_Good_TideringMembrane.png','tidering\TradeGood\INH_Good_TideringSalt.png','skymark\TradeGood\INH_Good_SkymarkFrameGood.png','skymark\TradeGood\INH_Good_SkymarkLens.png') },

    @{ Base='AppIcon_01'; Margin=0.09; Out=@('starmound\Apparel\INH_App_StarmoundArmor.png','starmound\Apparel\INH_App_StarmoundMantle.png','irontree\Apparel\INH_App_IrontreeCoat.png','irontree\Apparel\INH_App_IrontreeHood.png') },
    @{ Base='AppIcon_02'; Margin=0.09; Out=@('forge\Apparel\INH_App_ForgeArmor.png','forge\Apparel\INH_App_ForgeMask.png','whitecrown\Apparel\INH_App_WhitecrownCoat.png','whitecrown\Apparel\INH_App_WhitecrownHelm.png') },
    @{ Base='AppIcon_03'; Margin=0.09; Out=@('tidering\Apparel\INH_App_TideringCoat.png','tidering\Apparel\INH_App_TideringBoots.png','skymark\Apparel\INH_App_SkymarkCoat.png','skymark\Apparel\INH_App_SkymarkGoggles.png') }
)

$thingsRoot = Join-Path $ProcessedTexRoot 'Inheritance\Things'
$thingsCount = 0
foreach ($ts in $thingSheets) {
    $sheetPath = Find-Sheet $ThingsDropDir $ts.Base
    if ($null -eq $sheetPath) { continue }
    $bmp = [System.Drawing.Bitmap]::new($sheetPath)
    try {
        for ($q = 0; $q -lt 4; $q++) {
            $dstPath = Join-Path $thingsRoot $ts.Out[$q]
            New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dstPath) | Out-Null
            $sp = [ThingsAndWornSlicer]::ExtractSmartMatte($bmp, $q, 238, 16)
            try {
                $b = [ThingsAndWornSlicer]::AlphaBounds($sp)
                [ThingsAndWornSlicer]::SaveCentered($sp, $b, $ThingSize, [double]$ts.Margin, $dstPath)
                $thingsCount++
                Write-Host "[THINGS] Sliced $($ts.Base)[$q] -> $dstPath (src=$($b.Width)x$($b.Height))"
            } finally { $sp.Dispose() }
        }
    } finally { $bmp.Dispose() }
}

# 2. Process 9 True 3-View WornApparel Sheets (7 Body Garments x 5 BodyTypes x 3 Views + 4 Headgear x 3 Views = 117 PNGs)
$wornRoot = Join-Path $ProcessedTexRoot 'Inheritance\WornApparel'
$bodyTypes = @(
    @{ Name='Male';   SW=114; SH=134; EW=86; EH=134; BaseY=83 },
    @{ Name='Female'; SW=104; SH=130; EW=78; EH=130; BaseY=85 },
    @{ Name='Thin';   SW=96;  SH=130; EW=74; EH=130; BaseY=85 },
    @{ Name='Hulk';   SW=124; SH=138; EW=94; EH=138; BaseY=81 },
    @{ Name='Fat';    SW=126; SH=136; EW=96; EH=136; BaseY=83 }
)

$wornBodySheets = @(
    @{ Prefix='WornBody_A'; Defs=@('INH_App_StarmoundArmor','INH_App_StarmoundMantle','INH_App_IrontreeCoat','INH_App_ForgeArmor') },
    @{ Prefix='WornBody_B'; Defs=@('INH_App_WhitecrownCoat','INH_App_TideringCoat','INH_App_SkymarkCoat',$null) }
)

$wornCount = 0
foreach ($wb in $wornBodySheets) {
    foreach ($dirSpec in @(@{ Tag='South'; Suffix='south' }, @{ Tag='East'; Suffix='east' }, @{ Tag='North'; Suffix='north' })) {
        $sheetPath = Find-Sheet $WornDropDir "$($wb.Prefix)_$($dirSpec.Tag)"
        if ($null -eq $sheetPath) { continue }
        $bmp = [System.Drawing.Bitmap]::new($sheetPath)
        try {
            for ($q = 0; $q -lt 4; $q++) {
                $defName = $wb.Defs[$q]
                if ([string]::IsNullOrEmpty($defName)) { continue }
                $outDir = Join-Path $wornRoot $defName
                New-Item -ItemType Directory -Force -Path $outDir | Out-Null
                $sp = [ThingsAndWornSlicer]::ExtractSmartMatte($bmp, $q, 238, 16)
                try {
                    $b = [ThingsAndWornSlicer]::AlphaBounds($sp)
                    foreach ($bt in $bodyTypes) {
                        $w = if ($dirSpec.Suffix -eq 'east') { $bt.EW } else { $bt.SW }
                        $h = if ($dirSpec.Suffix -eq 'east') { $bt.EH } else { $bt.SH }
                        $dx = [int]((256 - $w) / 2)
                        $dy = [int]$bt.BaseY
                        $outFile = Join-Path $outDir ("${defName}_$($bt.Name)_$($dirSpec.Suffix).png")
                        [ThingsAndWornSlicer]::SaveBoxFitted($sp, $b, $w, $h, $dx, $dy, $outFile)
                        $wornCount++
                    }
                    Write-Host "[WORN-BODY] Sliced $defName ($($dirSpec.Suffix)) x5 body types (src=$($b.Width)x$($b.Height))"
                } finally { $sp.Dispose() }
            }
        } finally { $bmp.Dispose() }
    }
}

$headSpecs = @(
    @{ Def='INH_App_IrontreeHood';   SW=152; SH=152; SY=48;  EW=132; EH=152; EY=48;  EX=0 },
    @{ Def='INH_App_ForgeMask';      SW=124; SH=120; SY=68;  EW=104; EH=120; EY=68;  EX=8 },
    @{ Def='INH_App_WhitecrownHelm'; SW=136; SH=104; SY=44;  EW=124; EH=104; EY=44;  EX=2 },
    @{ Def='INH_App_SkymarkGoggles'; SW=116; SH=60;  SY=104; EW=96;  EH=62;  EY=104; EX=6 }
)

foreach ($dirSpec in @(@{ Tag='South'; Suffix='south' }, @{ Tag='East'; Suffix='east' }, @{ Tag='North'; Suffix='north' })) {
    $sheetPath = Find-Sheet $WornDropDir "WornHead_$($dirSpec.Tag)"
    if ($null -eq $sheetPath) { continue }
    $bmp = [System.Drawing.Bitmap]::new($sheetPath)
    try {
        for ($q = 0; $q -lt 4; $q++) {
            $hs = $headSpecs[$q]
            $defName = $hs.Def
            $outDir = Join-Path $wornRoot $defName
            New-Item -ItemType Directory -Force -Path $outDir | Out-Null
            $sp = [ThingsAndWornSlicer]::ExtractSmartMatte($bmp, $q, 238, 16)
            try {
                # Punch out enclosed pure-white face/strap openings on headgear
                [ThingsAndWornSlicer]::ClearLargePureWhiteHoles($sp, 250)
                $b = [ThingsAndWornSlicer]::AlphaBounds($sp)
                $w  = if ($dirSpec.Suffix -eq 'east') { $hs.EW } else { $hs.SW }
                $h  = if ($dirSpec.Suffix -eq 'east') { $hs.EH } else { $hs.SH }
                $dy = if ($dirSpec.Suffix -eq 'east') { $hs.EY } else { $hs.SY }
                $ex = if ($dirSpec.Suffix -eq 'east') { [int]$hs.EX } else { 0 }
                $dx = [int]((256 - $w) / 2) + $ex
                $outFile = Join-Path $outDir ("${defName}_$($dirSpec.Suffix).png")
                [ThingsAndWornSlicer]::SaveBoxFitted($sp, $b, $w, $h, $dx, $dy, $outFile)
                $wornCount++
                Write-Host "[WORN-HEAD] Sliced $defName ($($dirSpec.Suffix)) -> $outFile (src=$($b.Width)x$($b.Height))"
            } finally { $sp.Dispose() }
        }
    } finally { $bmp.Dispose() }
}

Write-Host "THINGS_AND_WORN_DROPIN_OK things=$thingsCount worn=$wornCount"
