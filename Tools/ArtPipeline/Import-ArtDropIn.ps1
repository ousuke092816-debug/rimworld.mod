[CmdletBinding()]
param(
    [string]$SwarmDropDir = 'C:\Inheritance\Art\SwarmSheets',
    [string]$HairDropDir = 'C:\Inheritance\Art\HairSheets',
    [string]$ProcessedTexRoot = 'C:\Inheritance\Art\Processed\Textures',
    [int]$SwarmSize = 512,
    [int]$HairSize = 256,
    [switch]$LoadSlicerOnly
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

public static class SmartArtSlicer
{
    private static bool IsNearWhite(Color c, int minCh, int maxDiff)
    {
        if (c.A == 0) return true;
        int mn = Math.Min(c.R, Math.Min(c.G, c.B));
        int mx = Math.Max(c.R, Math.Max(c.G, c.B));
        return mn >= minCh && (mx - mn) <= maxDiff;
    }

    public static Bitmap ExtractQuadrantSmartMatte(Bitmap sheet, int quadrant, int whiteMinChannel, int whiteMaxDiff)
    {
        return ExtractRegion(sheet, new Rectangle((quadrant % 2) * (sheet.Width/2), (quadrant / 2) * (sheet.Height/2), sheet.Width/2, sheet.Height/2), whiteMinChannel, whiteMaxDiff);
    }

    public static Bitmap ExtractRegion(Bitmap sheet, Rectangle rect, int whiteMinChannel, int whiteMaxDiff)
    {
        int hw = rect.Width;
        int hh = rect.Height;
        int ox = rect.X;
        int oy = rect.Y;

        Bitmap crop = new Bitmap(hw, hh, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(crop))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(sheet, new Rectangle(0, 0, hw, hh), ox, oy, hw, hh, GraphicsUnit.Pixel);
        }

        // Fast LockBits pixel array
        BitmapData bd = crop.LockBits(new Rectangle(0, 0, hw, hh), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int stride = bd.Stride;
        byte[] buf = new byte[stride * hh];
        System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, buf, 0, buf.Length);

        bool[] bg = new bool[hw * hh];
        Queue<int> q = new Queue<int>();

        Action<int, int> tryPush = delegate(int x, int y)
        {
            int idx = y * hw + x;
            if (bg[idx]) return;
            int o = y * stride + x * 4;
            Color c = Color.FromArgb(buf[o + 3], buf[o + 2], buf[o + 1], buf[o]);
            if (IsNearWhite(c, whiteMinChannel, whiteMaxDiff))
            {
                bg[idx] = true;
                q.Enqueue(idx);
            }
        };

        for (int x = 0; x < hw; x++) { tryPush(x, 0); tryPush(x, hh - 1); }
        for (int y = 0; y < hh; y++) { tryPush(0, y); tryPush(hw - 1, y); }

        while (q.Count > 0)
        {
            int p = q.Dequeue();
            int x = p % hw, y = p / hw;
            if (x > 0) tryPush(x - 1, y);
            if (x < hw - 1) tryPush(x + 1, y);
            if (y > 0) tryPush(x, y - 1);
            if (y < hh - 1) tryPush(x, y + 1);
        }

        // Clear all background pixels
        for (int y = 0; y < hh; y++)
        {
            for (int x = 0; x < hw; x++)
            {
                if (bg[y * hw + x])
                {
                    int o = y * stride + x * 4;
                    buf[o] = 0; buf[o + 1] = 0; buf[o + 2] = 0; buf[o + 3] = 0;
                }
            }
        }

        // 2-pass anti-alias white-fringe cleanup on edge pixels adjacent to transparent background
        for (int pass = 0; pass < 2; pass++)
        {
            List<int> soften = new List<int>();
            for (int y = 1; y < hh - 1; y++)
            {
                for (int x = 1; x < hw - 1; x++)
                {
                    int idx = y * hw + x;
                    if (bg[idx]) continue;
                    bool touchesBg = bg[idx - 1] || bg[idx + 1] || bg[idx - hw] || bg[idx + hw];
                    if (!touchesBg) continue;
                    int o = y * stride + x * 4;
                    int b = buf[o], g2 = buf[o + 1], r = buf[o + 2];
                    int lum = (r * 299 + g2 * 587 + b * 114) / 1000;
                    int diff = Math.Max(r, Math.Max(g2, b)) - Math.Min(r, Math.Min(g2, b));
                    // Only soften light neutral white-halo edge pixels (never dark charcoal outline!)
                    if (lum >= 210 && diff <= 24)
                    {
                        soften.Add(idx);
                    }
                    else if (lum >= 150 && diff <= 28)
                    {
                        // De-contaminate partial white blend against dark outline (#1F2730)
                        double t = Math.Max(0.0, Math.Min(1.0, (245.0 - lum) / 140.0));
                        buf[o + 3] = (byte)Math.Round(255.0 * t);
                        buf[o + 2] = (byte)Math.Min(r, 48);
                        buf[o + 1] = (byte)Math.Min(g2, 56);
                        buf[o] = (byte)Math.Min(b, 64);
                    }
                }
            }
            for (int i = 0; i < soften.Count; i++)
            {
                int idx = soften[i];
                bg[idx] = true;
                int x = idx % hw, y = idx / hw;
                int o = y * stride + x * 4;
                buf[o] = 0; buf[o + 1] = 0; buf[o + 2] = 0; buf[o + 3] = 0;
            }
        }

        System.Runtime.InteropServices.Marshal.Copy(buf, 0, bd.Scan0, buf.Length);
        crop.UnlockBits(bd);
        return crop;
    }

    // A polygon mask can strand faint edge pixels outside the main silhouette.
    public static void CleanClippedAlpha(Bitmap bitmap)
    {
        for (int y = 0; y < bitmap.Height; ++y)
        for (int x = 0; x < bitmap.Width; ++x)
        {
            byte a = bitmap.GetPixel(x, y).A;
            if (a == 0 || a >= 16) continue;
            bool attached = false;
            for (int row = Math.Max(0, y - 1); row <= Math.Min(bitmap.Height - 1, y + 1) && !attached; ++row)
            for (int col = Math.Max(0, x - 1); col <= Math.Min(bitmap.Width - 1, x + 1); ++col)
                if (bitmap.GetPixel(col, row).A >= 16) { attached = true; break; }
            if (!attached) bitmap.SetPixel(x, y, Color.FromArgb(0, 0, 0, 0));
        }
    }

    public static Rectangle AlphaBounds(Bitmap b)
    {
        int w = b.Width, h = b.Height;
        int minX = w, minY = h, maxX = -1, maxY = -1;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (b.GetPixel(x, y).A > 16)
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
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

    // For RimWorld 256x256 anime HairDef: align hair crown cleanly over our 6-species Head (crown y=68, center=128)
    public static void SaveHairCrownAligned(Bitmap src, Rectangle bounds, int targetSize, int crownTopY, double targetWidth, int xOffset, string outPath, double verticalScale)
    {
        double scale = Math.Min(targetWidth / Math.Max(1, bounds.Width), (targetSize - crownTopY - 4.0) / Math.Max(1, bounds.Height));
        int dw = Math.Max(1, (int)Math.Round(bounds.Width * scale));
        int dh = Math.Max(1, Math.Min(targetSize - crownTopY - 4, (int)Math.Round(bounds.Height * scale * verticalScale)));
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
}
'@ -CompilerParameters $compiler

if ($LoadSlicerOnly) { return }

function Find-Sheet([string]$dir, [string]$baseName) {
    foreach ($ext in @('.png', '.jpg', '.jpeg', '.webp')) {
        $p = Join-Path $dir ($baseName + $ext)
        if (Test-Path -LiteralPath $p -PathType Leaf) { return $p }
    }
    return $null
}

$swarmOutDir = Join-Path $ProcessedTexRoot 'Inheritance\Swarm'
New-Item -ItemType Directory -Force -Path $swarmOutDir | Out-Null

$hasAllSwarmDirs = ($null -ne (Find-Sheet $SwarmDropDir 'Swarm_East_C')) -and
                   ($null -ne (Find-Sheet $SwarmDropDir 'Swarm_East_D')) -and
                   ($null -ne (Find-Sheet $SwarmDropDir 'Swarm_North_E')) -and
                   ($null -ne (Find-Sheet $SwarmDropDir 'Swarm_North_F'))

# Clean stale partial files so single-mode and 3-view multi-mode never mix
if (-not $hasAllSwarmDirs) {
    Get-ChildItem -LiteralPath $swarmOutDir -Filter '*_south.png' -File -ErrorAction SilentlyContinue | Remove-Item -Force
} else {
    foreach ($u in @('Glider','Ingestor','MembraneShield','PressureSpitter','HardenedShell','Carrier','NodeCommander','GreatReductionBed')) {
        $staleSingle = Join-Path $swarmOutDir ("INH_Swarm_${u}.png")
        if (Test-Path -LiteralPath $staleSingle) { Remove-Item -LiteralPath $staleSingle -Force }
    }
}

$swarmGroups = @(
    @{ SheetBase='Swarm_South_A'; Suffix='south'; Units=@('Glider','Ingestor','MembraneShield','PressureSpitter') },
    @{ SheetBase='Swarm_South_B'; Suffix='south'; Units=@('HardenedShell','Carrier','NodeCommander','GreatReductionBed') },
    @{ SheetBase='Swarm_East_C';  Suffix='east';  Units=@('Glider','Ingestor','MembraneShield','PressureSpitter') },
    @{ SheetBase='Swarm_East_D';  Suffix='east';  Units=@('HardenedShell','Carrier','NodeCommander','GreatReductionBed') },
    @{ SheetBase='Swarm_North_E'; Suffix='north'; Units=@('Glider','Ingestor','MembraneShield','PressureSpitter') },
    @{ SheetBase='Swarm_North_F'; Suffix='north'; Units=@('HardenedShell','Carrier','NodeCommander','GreatReductionBed') }
)

$swarmCount = 0
foreach ($grp in $swarmGroups) {
    if (-not $hasAllSwarmDirs -and $grp.Suffix -ne 'south') { continue }
    $sheetPath = Find-Sheet $SwarmDropDir $grp.SheetBase
    if ($null -eq $sheetPath) { continue }
    $bmp = [System.Drawing.Bitmap]::new($sheetPath)
    try {
        for ($q = 0; $q -lt 4; $q++) {
            $unit = $grp.Units[$q]
            $sprite = [SmartArtSlicer]::ExtractQuadrantSmartMatte($bmp, $q, 236, 18)
            try {
                $bounds = [SmartArtSlicer]::AlphaBounds($sprite)
                if ($hasAllSwarmDirs) {
                    $outFile = Join-Path $swarmOutDir ("INH_Swarm_${unit}_$($grp.Suffix).png")
                    [SmartArtSlicer]::SaveCentered($sprite, $bounds, $SwarmSize, 0.08, $outFile)
                } else {
                    $outFile = Join-Path $swarmOutDir ("INH_Swarm_${unit}.png")
                    [SmartArtSlicer]::SaveCentered($sprite, $bounds, $SwarmSize, 0.08, $outFile)
                }
                $swarmCount++
                Write-Host "[SWARM] Sliced $unit ($($grp.Suffix), multi=$hasAllSwarmDirs) -> $outFile (src=$($bounds.Width)x$($bounds.Height))"
            } finally { $sprite.Dispose() }
        }
    } finally { $bmp.Dispose() }
}

# Process 16 Anime Hairstyles (S1..S4, E1..E4, N1..N4) if present in HairDropDir
# Per-style crownTopY & East xOffset tuned via real Steam 1.7.5041 visual inspection so tall buns/ponytails
# sit cleanly above the skull (y=68) without pushing bangs over the anime eyes!
$hairOutDir = Join-Path $ProcessedTexRoot 'Inheritance\Hair\Catalog'
$hairMeta = @(
    @{ Name='H01_Starmound_Female';  TopY=48; Width=148.0; EastX=-10 },
    @{ Name='H02_Starmound_Male';    TopY=48; Width=148.0; EastX=-6  },
    @{ Name='H03_Irontree_Female';   TopY=30; Width=152.0; EastX=-12 },
    @{ Name='H04_Irontree_Male';     TopY=42; Width=154.0; EastX=-10 },
    @{ Name='H05_Forge_Female';      TopY=30; Width=148.0; EastX=-14 },
    @{ Name='H06_Forge_Male';        TopY=36; Width=150.0; EastX=-6  },
    @{ Name='H07_Whitecrown_Female'; TopY=46; Width=152.0; EastX=-10 },
    @{ Name='H08_Whitecrown_Male';   TopY=46; Width=148.0; EastX=-6  },
    @{ Name='H09_Tidering_Female';   TopY=48; Width=154.0; EastX=-8  },
    @{ Name='H10_Tidering_Male';     TopY=46; Width=148.0; EastX=-6  },
    @{ Name='H11_Skymark_Female';    TopY=48; Width=162.0; EastX=-12 },
    @{ Name='H12_Skymark_Male';      TopY=46; Width=148.0; EastX=-6  },
    @{ Name='H13_Sphere_BraidCrown'; TopY=34; Width=152.0; EastX=-8  },
    @{ Name='H14_Sphere_ShortBob';   TopY=48; Width=148.0; EastX=-6  },
    @{ Name='H15_Sphere_LongTied';   TopY=46; Width=148.0; EastX=-12 },
    @{ Name='H16_Sphere_FluffyCurls';TopY=38; Width=156.0; EastX=-8  }
)
$hairCount = 0
foreach ($dirSpec in @(
    @{ Prefix='S'; Suffix='south' },
    @{ Prefix='E'; Suffix='east' },
    @{ Prefix='N'; Suffix='north' }
)) {
    for ($g = 1; $g -le 4; $g++) {
        $sheetPath = Find-Sheet $HairDropDir "$($dirSpec.Prefix)$g"
        if ($null -eq $sheetPath) { continue }
        New-Item -ItemType Directory -Force -Path $hairOutDir | Out-Null
        $bmp = [System.Drawing.Bitmap]::new($sheetPath)
        try {
            for ($q = 0; $q -lt 4; $q++) {
                $idx = ($g - 1) * 4 + $q
                $hm = $hairMeta[$idx]
                $hName = $hm.Name
                $xOff = if ($dirSpec.Suffix -eq 'east') { [int]$hm.EastX } else { 0 }
                $top = [int]$hm.TopY
                $width = [double]$hm.Width
                $stretch = 1.0
                if ($dirSpec.Suffix -eq 'north') {
                    if ($idx -eq 10) { $width = 193; $top = 52; $stretch = 1.19 }
                    if ($idx -eq 8) { $width = 167; $top = 52; $stretch = 1.045 }
                }
                $sprite = [SmartArtSlicer]::ExtractQuadrantSmartMatte($bmp, $q, 238, 16)
                try {
                    $bounds = [SmartArtSlicer]::AlphaBounds($sprite)
                    $outFile = Join-Path $hairOutDir ("INH_Hair_${hName}_$($dirSpec.Suffix).png")
                    [SmartArtSlicer]::SaveHairCrownAligned($sprite, $bounds, $HairSize, $top, $width, $xOff, $outFile, $stretch)
                    $hairCount++
                    Write-Host "[HAIR] Sliced $hName ($($dirSpec.Suffix)) -> $outFile (src=$($bounds.Width)x$($bounds.Height), topY=$top, xOff=$xOff)"
                } finally { $sprite.Dispose() }
            }
        } finally { $bmp.Dispose() }
    }
}

Write-Host "ART_DROPIN_OK swarm_sprites=$swarmCount hair_sprites=$hairCount"
