[CmdletBinding()]
param(
    [string]$DailyHelmDir = 'C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms',
    [string]$PowerSuitDir = 'C:\Inheritance\Art\ArmorExpansionSheets\PowerSuits',
    [string]$ProcessedTexRoot = 'C:\Inheritance\Art\Processed\Textures'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

Add-Type -ReferencedAssemblies @('System.Drawing') -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class ArmorExpansionSlicer
{
    private static bool IsNearWhite(byte r, byte g, byte b, int thr, int maxDiff)
    {
        return r >= thr && g >= thr && b >= thr
            && Math.Abs(r - g) <= maxDiff && Math.Abs(g - b) <= maxDiff && Math.Abs(r - b) <= maxDiff;
    }

    public static Bitmap ExtractSmartMatte(Bitmap sheet, int quadIndex)
    {
        int qw = sheet.Width / 2, qh = sheet.Height / 2;
        int qx = (quadIndex % 2) * qw, qy = (quadIndex / 2) * qh;

        var quad = new Bitmap(qw, qh, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(quad))
            g.DrawImage(sheet, new Rectangle(0, 0, qw, qh), new Rectangle(qx, qy, qw, qh), GraphicsUnit.Pixel);

        var rect = new Rectangle(0, 0, qw, qh);
        var data = quad.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        byte[] buf = new byte[qw * qh * 4];
        Marshal.Copy(data.Scan0, buf, 0, buf.Length);

        bool[] bg = new bool[qw * qh];
        var q = new Queue<int>();
        Action<int, int> seed = (x, y) =>
        {
            int idx = y * qw + x;
            if (bg[idx]) return;
            int o = idx * 4;
            if (IsNearWhite(buf[o + 2], buf[o + 1], buf[o], 234, 16)) { bg[idx] = true; q.Enqueue(idx); }
        };
        for (int x = 0; x < qw; x++) { seed(x, 0); seed(x, qh - 1); }
        for (int y = 0; y < qh; y++) { seed(0, y); seed(qw - 1, y); }

        int[] dx = { -1, 1, 0, 0 }, dy = { 0, 0, -1, 1 };
        while (q.Count > 0)
        {
            int cur = q.Dequeue();
            int cx = cur % qw, cy = cur / qw;
            for (int d = 0; d < 4; d++)
            {
                int nx = cx + dx[d], ny = cy + dy[d];
                if (nx < 0 || nx >= qw || ny < 0 || ny >= qh) continue;
                int ni = ny * qw + nx;
                if (bg[ni]) continue;
                int o = ni * 4;
                if (IsNearWhite(buf[o + 2], buf[o + 1], buf[o], 228, 18)) { bg[ni] = true; q.Enqueue(ni); }
            }
        }

        for (int i = 0; i < qw * qh; i++)
            if (bg[i]) { int o = i * 4; buf[o] = buf[o + 1] = buf[o + 2] = buf[o + 3] = 0; }

        for (int y = 1; y < qh - 1; y++)
        {
            for (int x = 1; x < qw - 1; x++)
            {
                int idx = y * qw + x;
                if (bg[idx]) continue;
                if (!(bg[idx - 1] || bg[idx + 1] || bg[idx - qw] || bg[idx + qw])) continue;
                int o = idx * 4;
                byte r = buf[o + 2], gr = buf[o + 1], b = buf[o];
                int lum = (r + gr + b) / 3;
                if (lum >= 212 && Math.Abs(r - gr) <= 22 && Math.Abs(gr - b) <= 22)
                    buf[o] = buf[o + 1] = buf[o + 2] = buf[o + 3] = 0;
            }
        }

        Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        quad.UnlockBits(data);
        return quad;
    }

    public static void ClearLargePureWhiteHoles(Bitmap b, int minArea)
    {
        int w = b.Width, h = b.Height;
        var bd = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int stride = bd.Stride;
        byte[] buf = new byte[stride * h];
        Marshal.Copy(bd.Scan0, buf, 0, buf.Length);

        bool[] vis = new bool[w * h];
        var q = new Queue<int>();
        var comp = new List<int>();
        for (int sy = 0; sy < h; sy++)
        {
            for (int sx = 0; sx < w; sx++)
            {
                int sIdx = sy * w + sx;
                if (vis[sIdx]) continue;
                int so = sy * stride + sx * 4;
                if (buf[so + 3] == 0) { vis[sIdx] = true; continue; }
                if (!IsNearWhite(buf[so + 2], buf[so + 1], buf[so], 244, 12)) { vis[sIdx] = true; continue; }

                comp.Clear();
                vis[sIdx] = true;
                q.Enqueue(sIdx);
                while (q.Count > 0)
                {
                    int p = q.Dequeue();
                    comp.Add(p);
                    int px = p % w, py = p / w;
                    int[] nbs = { px > 0 ? p - 1 : -1, px < w - 1 ? p + 1 : -1, py > 0 ? p - w : -1, py < h - 1 ? p + w : -1 };
                    for (int k = 0; k < 4; k++)
                    {
                        int np = nbs[k];
                        if (np < 0 || vis[np]) continue;
                        int no = (np / w) * stride + (np % w) * 4;
                        if (buf[no + 3] == 0) { vis[np] = true; continue; }
                        if (IsNearWhite(buf[no + 2], buf[no + 1], buf[no], 240, 14)) { vis[np] = true; q.Enqueue(np); }
                    }
                }
                if (comp.Count >= minArea)
                {
                    for (int i = 0; i < comp.Count; i++)
                    {
                        int p = comp[i];
                        int o = (p / w) * stride + (p % w) * 4;
                        buf[o] = buf[o + 1] = buf[o + 2] = buf[o + 3] = 0;
                    }
                }
            }
        }
        Marshal.Copy(buf, 0, bd.Scan0, buf.Length);
        b.UnlockBits(bd);
    }

    private static void CleanIsolatedFringe(Bitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height;
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        byte[] buf = new byte[w * h * 4];
        Marshal.Copy(data.Scan0, buf, 0, buf.Length);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int o = (y * w + x) * 4;
                byte a = buf[o + 3];
                if (a == 0 || a >= 16) continue;
                bool ok = false;
                for (int ny = Math.Max(0, y - 1); ny <= Math.Min(h - 1, y + 1) && !ok; ny++)
                    for (int nx = Math.Max(0, x - 1); nx <= Math.Min(w - 1, x + 1); nx++)
                        if (buf[(ny * w + nx) * 4 + 3] >= 16) { ok = true; break; }
                if (!ok) buf[o] = buf[o + 1] = buf[o + 2] = buf[o + 3] = 0;
            }
        Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        bmp.UnlockBits(data);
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

    public static void SaveCentered(Bitmap src, Rectangle bounds, int size, double fill, string outPath)
    {
        double scale = (size * fill) / Math.Max(bounds.Width, bounds.Height);
        int dw = Math.Max(1, (int)Math.Round(bounds.Width * scale));
        int dh = Math.Max(1, (int)Math.Round(bounds.Height * scale));
        int dx = (size - dw) / 2, dy = (size - dh) / 2;
        using (var dst = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(dst))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.DrawImage(src, new Rectangle(dx, dy, dw, dh), bounds, GraphicsUnit.Pixel);
            }
            CleanIsolatedFringe(dst);
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            dst.Save(outPath, ImageFormat.Png);
        }
    }

    public static void SaveBoxFitted(Bitmap src, Rectangle bounds, int dstW, int dstH, int dstX, int dstY, string outPath)
    {
        using (var dst = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(dst))
            {
                g.Clear(Color.Transparent);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.DrawImage(src, new Rectangle(dstX, dstY, dstW, dstH), bounds, GraphicsUnit.Pixel);
            }
            CleanIsolatedFringe(dst);
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            dst.Save(outPath, ImageFormat.Png);
        }
    }
}
'@

$iconRoot = Join-Path $ProcessedTexRoot 'Inheritance\ArmorExpansion'
$wornRoot = Join-Path $ProcessedTexRoot 'Inheritance\WornApparel'
New-Item -ItemType Directory -Force -Path $iconRoot, $wornRoot | Out-Null

$bodyTypes = @(
    @{ Name='Male';   SW=114; SH=134; EW=86; EH=134; BaseY=83 },
    @{ Name='Female'; SW=104; SH=130; EW=78; EH=130; BaseY=85 },
    @{ Name='Thin';   SW=96;  SH=130; EW=74; EH=130; BaseY=85 },
    @{ Name='Hulk';   SW=124; SH=138; EW=94; EH=138; BaseY=81 },
    @{ Name='Fat';    SW=126; SH=136; EW=96; EH=136; BaseY=83 }
)

$cultures = @('Starmound','Irontree','Forge','Whitecrown','Tidering','Skymark')
$iconCount = 0; $wornCount = 0

# 1. Daily Tunics (6) + Apex Power Armors (6) => 12 icons + 180 worn body PNGs
$bodyItems = @()
foreach ($c in $cultures) {
    $bodyItems += @{ Sheet=(Join-Path $DailyHelmDir "Daily_$c.png"); Def="INH_AppDaily_$c"; DW=-4; DH=-2; DY=2 }
    $bodyItems += @{ Sheet=(Join-Path $PowerSuitDir "ApexArmor_$c.png"); Def="INH_AppApexArmor_$c"; DW=8; DH=6; DY=-2 }
}

foreach ($item in $bodyItems) {
    if (!(Test-Path -LiteralPath $item.Sheet)) { throw "Missing sheet: $($item.Sheet)" }
    $bmp = [System.Drawing.Bitmap]::new($item.Sheet)
    try {
        # Q0 = Ground Icon
        $sp0 = [ArmorExpansionSlicer]::ExtractSmartMatte($bmp, 0)
        try {
            $b0 = [ArmorExpansionSlicer]::AlphaBounds($sp0)
            [ArmorExpansionSlicer]::SaveCentered($sp0, $b0, 256, 0.86, (Join-Path $iconRoot "$($item.Def).png"))
            $iconCount++
        } finally { $sp0.Dispose() }

        # Q1=South, Q2=East, Q3=North
        $outDir = Join-Path $wornRoot $item.Def
        $views = @(@{ Q=1; Suf='south' }, @{ Q=2; Suf='east' }, @{ Q=3; Suf='north' })
        foreach ($v in $views) {
            $sp = [ArmorExpansionSlicer]::ExtractSmartMatte($bmp, $v.Q)
            try {
                $b = [ArmorExpansionSlicer]::AlphaBounds($sp)
                foreach ($bt in $bodyTypes) {
                    $baseW = if ($v.Suf -eq 'east') { $bt.EW } else { $bt.SW }
                    $baseH = if ($v.Suf -eq 'east') { $bt.EH } else { $bt.SH }
                    $w = $baseW + $item.DW
                    $h = $baseH + $item.DH
                    $dx = [int]((256 - $w) / 2)
                    $dy = [int]($bt.BaseY + $item.DY)
                    $outFile = Join-Path $outDir "$($item.Def)_$($bt.Name)_$($v.Suf).png"
                    [ArmorExpansionSlicer]::SaveBoxFitted($sp, $b, $w, $h, $dx, $dy, $outFile)
                    $wornCount++
                }
            } finally { $sp.Dispose() }
        }
    } finally { $bmp.Dispose() }
}

# 2. Apex Power-Armor Helmets (6) => 6 icons + 18 worn headgear PNGs (with enclosed pure-white horn/face cutouts!)
foreach ($c in $cultures) {
    $sheetPath = Join-Path $DailyHelmDir "ApexHelm_$c.png"
    if (!(Test-Path -LiteralPath $sheetPath)) { throw "Missing helm sheet: $sheetPath" }
    $defName = "INH_AppApexHelm_$c"
    $bmp = [System.Drawing.Bitmap]::new($sheetPath)
    try {
        # Q0 = Ground Icon
        $sp0 = [ArmorExpansionSlicer]::ExtractSmartMatte($bmp, 0)
        try {
            [ArmorExpansionSlicer]::ClearLargePureWhiteHoles($sp0, 220)
            $b0 = [ArmorExpansionSlicer]::AlphaBounds($sp0)
            [ArmorExpansionSlicer]::SaveCentered($sp0, $b0, 256, 0.86, (Join-Path $iconRoot "$defName.png"))
            $iconCount++
        } finally { $sp0.Dispose() }

        # Q1=South, Q2=East, Q3=North
        $outDir = Join-Path $wornRoot $defName
        $views = @(
            @{ Q=1; Suf='south'; W=142; H=134; Y=48; EX=0 },
            @{ Q=2; Suf='east';  W=128; H=134; Y=48; EX=2 },
            @{ Q=3; Suf='north'; W=142; H=134; Y=48; EX=0 }
        )
        foreach ($v in $views) {
            $sp = [ArmorExpansionSlicer]::ExtractSmartMatte($bmp, $v.Q)
            try {
                [ArmorExpansionSlicer]::ClearLargePureWhiteHoles($sp, 220)
                $b = [ArmorExpansionSlicer]::AlphaBounds($sp)
                $dx = [int]((256 - $v.W) / 2) + [int]$v.EX
                $outFile = Join-Path $outDir "${defName}_$($v.Suf).png"
                [ArmorExpansionSlicer]::SaveBoxFitted($sp, $b, $v.W, $v.H, $dx, $v.Y, $outFile)
                $wornCount++
            } finally { $sp.Dispose() }
        }
    } finally { $bmp.Dispose() }
}

Write-Output "IMPORT_ARMOR18_OK icons=$iconCount worn=$wornCount"
