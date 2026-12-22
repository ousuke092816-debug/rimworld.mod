[CmdletBinding()]
param(
    [string]$MaterialSheetsDir = 'C:\Inheritance\Art\MaterialExpansionSheets',
    [string]$WeaponSheetsDir   = 'C:\Inheritance\Art\WeaponExpansionSheets',
    [string]$MaterialOutDir    = 'C:\Inheritance\Art\Processed\Textures\Inheritance\MaterialExpansion',
    [string]$WeaponOutDir      = 'C:\Inheritance\Art\Processed\Textures\Inheritance\WeaponExpansion'
)

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $MaterialOutDir, $WeaponOutDir | Out-Null
Add-Type -AssemblyName System.Drawing

Add-Type -ReferencedAssemblies @('System.Drawing') -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class MaterialWeaponSlicer
{
    private static bool IsNearWhite(byte r, byte g, byte b, int thr)
    {
        return r >= thr && g >= thr && b >= thr && Math.Abs(r - g) <= 18 && Math.Abs(g - b) <= 18 && Math.Abs(r - b) <= 18;
    }

    private static Bitmap ExtractAndMatte(Bitmap sheet, int qx, int qy, int qw, int qh)
    {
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
            if (IsNearWhite(buf[o + 2], buf[o + 1], buf[o + 0], 232)) { bg[idx] = true; q.Enqueue(idx); }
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
                if (IsNearWhite(buf[o + 2], buf[o + 1], buf[o + 0], 226)) { bg[ni] = true; q.Enqueue(ni); }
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
                if (lum >= 210 && Math.Abs(r - gr) <= 22 && Math.Abs(gr - b) <= 22)
                    buf[o] = buf[o + 1] = buf[o + 2] = buf[o + 3] = 0;
            }
        }

        Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        quad.UnlockBits(data);
        return quad;
    }

    private static void CleanIsolatedFringe(Bitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height;
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        byte[] buf = new byte[w * h * 4];
        Marshal.Copy(data.Scan0, buf, 0, buf.Length);
        for (int y = 0; y < h; y++)
        {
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
        }
        Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        bmp.UnlockBits(data);
    }

    public static void SliceSheet(string sheetPath, string[] outPaths, int size, double fill)
    {
        using (var sheet = new Bitmap(sheetPath))
        {
            int hw = sheet.Width / 2, hh = sheet.Height / 2;
            int[,] pos = { { 0, 0 }, { hw, 0 }, { 0, hh }, { hw, hh } };
            for (int i = 0; i < 4; i++)
            {
                using (var q = ExtractAndMatte(sheet, pos[i, 0], pos[i, 1], hw, hh))
                {
                    var d = q.LockBits(new Rectangle(0, 0, hw, hh), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    byte[] buf = new byte[hw * hh * 4];
                    Marshal.Copy(d.Scan0, buf, 0, buf.Length);
                    q.UnlockBits(d);

                    int minX = hw, minY = hh, maxX = -1, maxY = -1;
                    for (int y = 0; y < hh; y++)
                        for (int x = 0; x < hw; x++)
                            if (buf[(y * hw + x) * 4 + 3] > 20)
                            {
                                if (x < minX) minX = x; if (x > maxX) maxX = x;
                                if (y < minY) minY = y; if (y > maxY) maxY = y;
                            }
                    if (maxX < minX) throw new Exception("Empty quadrant " + i + " in " + sheetPath);

                    int sw = maxX - minX + 1, sh = maxY - minY + 1;
                    double scale = Math.Min((size * fill) / sw, (size * fill) / sh);
                    int dw = Math.Max(1, (int)Math.Round(sw * scale));
                    int dh = Math.Max(1, (int)Math.Round(sh * scale));
                    int dx = (size - dw) / 2, dy = (size - dh) / 2;

                    using (var canvas = new Bitmap(size, size, PixelFormat.Format32bppArgb))
                    {
                        using (var g = Graphics.FromImage(canvas))
                        {
                            g.Clear(Color.Transparent);
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.SmoothingMode = SmoothingMode.HighQuality;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            g.DrawImage(q, new Rectangle(dx, dy, dw, dh), new Rectangle(minX, minY, sw, sh), GraphicsUnit.Pixel);
                        }
                        CleanIsolatedFringe(canvas);
                        Directory.CreateDirectory(Path.GetDirectoryName(outPaths[i]));
                        canvas.Save(outPaths[i], ImageFormat.Png);
                    }
                }
            }
        }
    }
}
'@

$matSheets = @(
    @{ File='SwarmDrops_01.png';   Items=@('INH_Swarm_CrystalShard','INH_Swarm_BioMembrane','INH_Swarm_HardShellPlate','INH_Swarm_HealingGland') },
    @{ File='SwarmDrops_02.png';   Items=@('INH_Swarm_ResonanceCore','INH_Swarm_BroodCore','INH_Swarm_RefinedAlloy','INH_Swarm_RefinedGel') },
    @{ File='Crop_Starmound.png';  Items=@('INH_Plant_Stargrain','INH_Plant_Stargrain_Immature','INH_Crop_Stargrain','INH_Proc_StargrainFlour') },
    @{ File='Crop_Irontree.png';   Items=@('INH_Plant_SapBerry','INH_Plant_SapBerry_Immature','INH_Crop_SapBerry','INH_Proc_EmeraldSyrup') },
    @{ File='Crop_Forge.png';      Items=@('INH_Plant_EmberRoot','INH_Plant_EmberRoot_Immature','INH_Crop_EmberRoot','INH_Proc_EmberSpice') },
    @{ File='Crop_Whitecrown.png'; Items=@('INH_Plant_FrostBerry','INH_Plant_FrostBerry_Immature','INH_Crop_FrostBerry','INH_Proc_FrostExtract') },
    @{ File='Crop_Tidering.png';   Items=@('INH_Plant_PearlKelp','INH_Plant_PearlKelp_Immature','INH_Crop_PearlKelp','INH_Proc_KelpFiber') },
    @{ File='Crop_Skymark.png';    Items=@('INH_Plant_WindMint','INH_Plant_WindMint_Immature','INH_Crop_WindMint','INH_Proc_WindEssence') }
)
$matCount = 0
foreach ($m in $matSheets) {
    $p = Join-Path $MaterialSheetsDir $m.File
    if (!(Test-Path -LiteralPath $p)) { continue }
    $outs = [string[]]@($m.Items | ForEach-Object { Join-Path $MaterialOutDir "$_.png" })
    [MaterialWeaponSlicer]::SliceSheet($p, $outs, 256, 0.88)
    $matCount += 4
}

$wepSheets = @(
    @{ File='Weapons_Tier1_01.png'; Items=@('INH_WepT1_StarmoundSling','INH_WepT1_IrontreeShortbow','INH_WepT1_ForgePistol','INH_WepT1_WhitecrownCarbine') },
    @{ File='Weapons_Mixed_02.png'; Items=@('INH_WepT1_TideringHarpoon','INH_WepT1_SkymarkCarbine','INH_WepT3_StarmoundLauncher','INH_WepT3_IrontreePulseBow') },
    @{ File='Weapons_Tier3_03.png'; Items=@('INH_WepT3_ForgePlasmaMG','INH_WepT3_WhitecrownRailRifle','INH_WepT3_TideringHydroCannon','INH_WepT3_SkymarkBeamRifle') }
)
$wepCount = 0
foreach ($w in $wepSheets) {
    $p = Join-Path $WeaponSheetsDir $w.File
    if (!(Test-Path -LiteralPath $p)) { continue }
    $outs = [string[]]@($w.Items | ForEach-Object { Join-Path $WeaponOutDir "$_.png" })
    [MaterialWeaponSlicer]::SliceSheet($p, $outs, 256, 0.90)
    $wepCount += 4
}

Write-Output "IMPORT_MAT_WEP_OK materials=$matCount weapons=$wepCount"
