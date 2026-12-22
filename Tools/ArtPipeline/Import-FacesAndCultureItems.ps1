[CmdletBinding()]
param(
    [string]$FaceSheetsDir = 'C:\Inheritance\Art\FaceSheets',
    [string]$CultureSheetsDir = 'C:\Inheritance\Art\CultureExpansionSheets',
    [string]$SpeciesOutRoot = 'C:\Inheritance\Art\Processed\Textures\Inheritance\Species',
    [string]$CultureOutDir = 'C:\Inheritance\Art\Processed\Textures\Inheritance\CultureExpansion'
)

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $CultureOutDir | Out-Null
Add-Type -AssemblyName System.Drawing

Add-Type -ReferencedAssemblies @('System.Drawing') -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class FaceCultureImporter
{
    public struct BBox { public int MinX, MinY, MaxX, MaxY; public bool Valid; }

    public static BBox MeasureAlphaBBox(string pngPath)
    {
        using (var bmp = new Bitmap(pngPath))
        {
            return MeasureAlphaBBox(bmp);
        }
    }

    public static BBox MeasureAlphaBBox(Bitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height;
        var rect = new Rectangle(0, 0, w, h);
        var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] buf = new byte[w * h * 4];
        Marshal.Copy(data.Scan0, buf, 0, buf.Length);
        bmp.UnlockBits(data);

        int minX = w, minY = h, maxX = -1, maxY = -1;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (buf[(y * w + x) * 4 + 3] > 20)
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }
        return new BBox { MinX = minX, MinY = minY, MaxX = maxX, MaxY = maxY, Valid = (maxX >= minX && maxY >= minY) };
    }

    private static bool IsNearWhite(byte r, byte g, byte b, int thr)
    {
        return r >= thr && g >= thr && b >= thr && Math.Abs(r - g) <= 18 && Math.Abs(g - b) <= 18 && Math.Abs(r - b) <= 18;
    }

    // Flood-fill pure-white background from all 4 quadrant borders + clean isolated alpha 1-15 fringe
    private static Bitmap ExtractAndMatteQuadrant(Bitmap sheet, int qx, int qy, int qw, int qh)
    {
        var quad = new Bitmap(qw, qh, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(quad))
        {
            g.DrawImage(sheet, new Rectangle(0, 0, qw, qh), new Rectangle(qx, qy, qw, qh), GraphicsUnit.Pixel);
        }

        var rect = new Rectangle(0, 0, qw, qh);
        var data = quad.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        byte[] buf = new byte[qw * qh * 4];
        Marshal.Copy(data.Scan0, buf, 0, buf.Length);

        bool[] bg = new bool[qw * qh];
        var q = new Queue<int>();
        Action<int, int> trySeed = (x, y) =>
        {
            int idx = y * qw + x;
            if (bg[idx]) return;
            int o = idx * 4;
            if (IsNearWhite(buf[o + 2], buf[o + 1], buf[o + 0], 232))
            {
                bg[idx] = true;
                q.Enqueue(idx);
            }
        };

        for (int x = 0; x < qw; x++) { trySeed(x, 0); trySeed(x, qh - 1); }
        for (int y = 0; y < qh; y++) { trySeed(0, y); trySeed(qw - 1, y); }

        int[] dx = { -1, 1, 0, 0 };
        int[] dy = { 0, 0, -1, 1 };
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
                if (IsNearWhite(buf[o + 2], buf[o + 1], buf[o + 0], 226))
                {
                    bg[ni] = true;
                    q.Enqueue(ni);
                }
            }
        }

        // Clear background pixels & 1px anti-alias bright white halo touching background
        for (int i = 0; i < qw * qh; i++)
        {
            if (bg[i])
            {
                int o = i * 4;
                buf[o] = buf[o + 1] = buf[o + 2] = buf[o + 3] = 0;
            }
        }
        for (int y = 1; y < qh - 1; y++)
        {
            for (int x = 1; x < qw - 1; x++)
            {
                int idx = y * qw + x;
                if (bg[idx]) continue;
                bool touchesBg = bg[idx - 1] || bg[idx + 1] || bg[idx - qw] || bg[idx + qw];
                if (!touchesBg) continue;
                int o = idx * 4;
                byte r = buf[o + 2], gr = buf[o + 1], b = buf[o];
                int lum = (r + gr + b) / 3;
                if (lum >= 210 && Math.Abs(r - gr) <= 22 && Math.Abs(gr - b) <= 22)
                {
                    buf[o] = buf[o + 1] = buf[o + 2] = buf[o + 3] = 0;
                }
            }
        }

        Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        quad.UnlockBits(data);
        return quad;
    }

    private static void CleanIsolatedFringe(Bitmap bmp)
    {
        int w = bmp.Width, h = bmp.Height;
        var rect = new Rectangle(0, 0, w, h);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        byte[] buf = new byte[w * h * 4];
        Marshal.Copy(data.Scan0, buf, 0, buf.Length);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int o = (y * w + x) * 4;
                byte a = buf[o + 3];
                if (a == 0 || a >= 16) continue;
                bool hasSolidNeighbor = false;
                for (int ny = Math.Max(0, y - 1); ny <= Math.Min(h - 1, y + 1) && !hasSolidNeighbor; ny++)
                {
                    for (int nx = Math.Max(0, x - 1); nx <= Math.Min(w - 1, x + 1); nx++)
                    {
                        if (buf[(ny * w + nx) * 4 + 3] >= 16) { hasSolidNeighbor = true; break; }
                    }
                }
                if (!hasSolidNeighbor)
                {
                    buf[o] = buf[o + 1] = buf[o + 2] = buf[o + 3] = 0;
                }
            }
        }
        Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        bmp.UnlockBits(data);
    }

    public static void SliceFaceSheetMatchedToRef(
        string sheetPath,
        string refMalePath, string refFemalePath,
        string outM2, string outM3, string outF2, string outF3)
    {
        BBox refM = MeasureAlphaBBox(refMalePath);
        BBox refF = MeasureAlphaBBox(refFemalePath);

        using (var sheet = new Bitmap(sheetPath))
        {
            int hw = sheet.Width / 2;
            int hh = sheet.Height / 2;
            string[] outs = { outM2, outM3, outF2, outF3 };
            BBox[] refs   = { refM, refM, refF, refF };
            int[,] qpos   = { { 0, 0 }, { hw, 0 }, { 0, hh }, { hw, hh } };

            for (int i = 0; i < 4; i++)
            {
                using (var quad = ExtractAndMatteQuadrant(sheet, qpos[i, 0], qpos[i, 1], hw, hh))
                {
                    BBox srcBox = MeasureAlphaBBox(quad);
                    if (!srcBox.Valid) throw new Exception("Empty face quadrant " + i + " in " + sheetPath);

                    int srcW = srcBox.MaxX - srcBox.MinX + 1;
                    int srcH = srcBox.MaxY - srcBox.MinY + 1;
                    int refW = refs[i].MaxX - refs[i].MinX + 1;
                    int refH = refs[i].MaxY - refs[i].MinY + 1;

                    // Preserve aspect ratio, fitting cleanly into Type1's exact reference bounding box!
                    double scale = Math.Min((double)refW / srcW, (double)refH / srcH);
                    int dstW = Math.Max(1, (int)Math.Round(srcW * scale));
                    int dstH = Math.Max(1, (int)Math.Round(srcH * scale));

                    double refCenterX = (refs[i].MinX + refs[i].MaxX) * 0.5;
                    int dstX = (int)Math.Round(refCenterX - dstW * 0.5);
                    // Align bottom chin Y identically to Type1 so neck/collar fit matches 100%!
                    int dstY = refs[i].MaxY - dstH + 1;

                    using (var canvas = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
                    {
                        using (var g = Graphics.FromImage(canvas))
                        {
                            g.Clear(Color.Transparent);
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.SmoothingMode = SmoothingMode.HighQuality;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            g.DrawImage(quad,
                                new Rectangle(dstX, dstY, dstW, dstH),
                                new Rectangle(srcBox.MinX, srcBox.MinY, srcW, srcH),
                                GraphicsUnit.Pixel);
                        }
                        CleanIsolatedFringe(canvas);
                        Directory.CreateDirectory(Path.GetDirectoryName(outs[i]));
                        canvas.Save(outs[i], ImageFormat.Png);
                    }
                }
            }
        }
    }

    public static void SliceCultureSheet(string sheetPath, string[] outPaths, int targetSize, double fillRatio)
    {
        using (var sheet = new Bitmap(sheetPath))
        {
            int hw = sheet.Width / 2;
            int hh = sheet.Height / 2;
            int[,] qpos = { { 0, 0 }, { hw, 0 }, { 0, hh }, { hw, hh } };

            for (int i = 0; i < 4; i++)
            {
                using (var quad = ExtractAndMatteQuadrant(sheet, qpos[i, 0], qpos[i, 1], hw, hh))
                {
                    BBox srcBox = MeasureAlphaBBox(quad);
                    if (!srcBox.Valid) throw new Exception("Empty item quadrant " + i + " in " + sheetPath);

                    int srcW = srcBox.MaxX - srcBox.MinX + 1;
                    int srcH = srcBox.MaxY - srcBox.MinY + 1;
                    double maxDim = targetSize * fillRatio;
                    double scale = Math.Min(maxDim / srcW, maxDim / srcH);
                    int dstW = Math.Max(1, (int)Math.Round(srcW * scale));
                    int dstH = Math.Max(1, (int)Math.Round(srcH * scale));
                    int dstX = (targetSize - dstW) / 2;
                    int dstY = (targetSize - dstH) / 2;

                    using (var canvas = new Bitmap(targetSize, targetSize, PixelFormat.Format32bppArgb))
                    {
                        using (var g = Graphics.FromImage(canvas))
                        {
                            g.Clear(Color.Transparent);
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.SmoothingMode = SmoothingMode.HighQuality;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            g.DrawImage(quad,
                                new Rectangle(dstX, dstY, dstW, dstH),
                                new Rectangle(srcBox.MinX, srcBox.MinY, srcW, srcH),
                                GraphicsUnit.Pixel);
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

# 1. Slice ALL 18 FaceSheets => 72 PNGs matched pixel-for-pixel to Type1 head bounding boxes
$faceCount = 0
$speciesList = @(
    @{ Cap='Starmound';  Low='starmound'  },
    @{ Cap='Irontree';   Low='irontree'   },
    @{ Cap='Forge';      Low='forge'      },
    @{ Cap='Whitecrown'; Low='whitecrown' },
    @{ Cap='Tidering';   Low='tidering'   },
    @{ Cap='Skymark';    Low='skymark'    }
)
foreach ($sp in $speciesList) {
    $headDir = Join-Path $SpeciesOutRoot "$($sp.Low)\Head"
    foreach ($dirPair in @(@('South','south'), @('East','east'), @('North','north'))) {
        $dCap = $dirPair[0]; $dLow = $dirPair[1]
        $sheet = Join-Path $FaceSheetsDir "Face_$($sp.Cap)_$dCap.png"
        if (!(Test-Path -LiteralPath $sheet)) { throw "Missing face sheet: $sheet" }
        $refM = Join-Path $headDir "Male_AverageNormal_$dLow.png"
        $refF = Join-Path $headDir "Female_AverageNormal_$dLow.png"
        $outM2 = Join-Path $headDir "Male_Type2_$dLow.png"
        $outM3 = Join-Path $headDir "Male_Type3_$dLow.png"
        $outF2 = Join-Path $headDir "Female_Type2_$dLow.png"
        $outF3 = Join-Path $headDir "Female_Type3_$dLow.png"
        [FaceCultureImporter]::SliceFaceSheetMatchedToRef($sheet, $refM, $refF, $outM2, $outM3, $outF2, $outF3)
        $faceCount += 4
    }
}

# 2. Slice ALL 18 CultureExpansionSheets => 72 PNGs (256x256 RGBA, 88% canvas fill)
$cultureMap = @(
    @{ File='Starmound_01.png';  Items=@('INH_Food_StarmoundRation','INH_Drug_StarmoundTea','INH_Med_StarmoundSalve','INH_Mat_StarmoundCore') },
    @{ File='Starmound_02.png';  Items=@('INH_Wep_StarmoundBlade','INH_Wep_StarmoundCannon','INH_App_StarmoundCirclet','INH_App_StarmoundBelt') },
    @{ File='Starmound_03.png';  Items=@('INH_Arch_StarmoundTurret','INH_Arch_StarmoundDesk','INH_Arch_StarmoundBed','INH_Arch_StarmoundObelisk') },
    @{ File='Irontree_01.png';   Items=@('INH_Food_IrontreeLoaf','INH_Drug_IrontreeBrew','INH_Med_IrontreePoultice','INH_Mat_IrontreeHeartwood') },
    @{ File='Irontree_02.png';   Items=@('INH_Wep_IrontreeGreatbow','INH_Wep_IrontreeHatchet','INH_App_IrontreeScarf','INH_App_IrontreeBelt') },
    @{ File='Irontree_03.png';   Items=@('INH_Arch_IrontreeTurret','INH_Arch_IrontreeTable','INH_Arch_IrontreeLantern','INH_Arch_IrontreeShrine') },
    @{ File='Forge_01.png';      Items=@('INH_Food_ForgeStew','INH_Drug_ForgeTonic','INH_Med_ForgeMedkit','INH_Mat_ForgeAlloyCore') },
    @{ File='Forge_02.png';      Items=@('INH_Wep_ForgeRepeater','INH_Wep_ForgeCleaver','INH_App_ForgeGloves','INH_App_ForgeBelt') },
    @{ File='Forge_03.png';      Items=@('INH_Arch_ForgeTurret','INH_Arch_ForgeBed','INH_Arch_ForgeLamp','INH_Arch_ForgeSculpture') },
    @{ File='Whitecrown_01.png'; Items=@('INH_Food_WhitecrownRoast','INH_Drug_WhitecrownWine','INH_Med_WhitecrownBalm','INH_Mat_WhitecrownIvory') },
    @{ File='Whitecrown_02.png'; Items=@('INH_Wep_WhitecrownSword','INH_Wep_WhitecrownRifle','INH_App_WhitecrownShawl','INH_App_WhitecrownBelt') },
    @{ File='Whitecrown_03.png'; Items=@('INH_Arch_WhitecrownTurret','INH_Arch_WhitecrownBed','INH_Arch_WhitecrownHearth','INH_Arch_WhitecrownThrone') },
    @{ File='Tidering_01.png';   Items=@('INH_Food_TideringMeal','INH_Drug_TideringTea','INH_Med_TideringMedkit','INH_Mat_TideringPearl') },
    @{ File='Tidering_02.png';   Items=@('INH_Wep_TideringCutlass','INH_Wep_TideringCarbine','INH_App_TideringHat','INH_App_TideringBelt') },
    @{ File='Tidering_03.png';   Items=@('INH_Arch_TideringTurret','INH_Arch_TideringBed','INH_Arch_TideringLamp','INH_Arch_TideringFountain') },
    @{ File='Skymark_01.png';    Items=@('INH_Food_SkymarkRation','INH_Drug_SkymarkTea','INH_Med_SkymarkMedkit','INH_Mat_SkymarkGyro') },
    @{ File='Skymark_02.png';    Items=@('INH_Wep_SkymarkPistol','INH_Wep_SkymarkHalberd','INH_App_SkymarkScarf','INH_App_SkymarkBelt') },
    @{ File='Skymark_03.png';    Items=@('INH_Arch_SkymarkTurret','INH_Arch_SkymarkBed','INH_Arch_SkymarkLamp','INH_Arch_SkymarkOrrery') }
)
$itemCount = 0
foreach ($entry in $cultureMap) {
    $sheet = Join-Path $CultureSheetsDir $entry.File
    if (!(Test-Path -LiteralPath $sheet)) { throw "Missing culture sheet: $sheet" }
    $outs = [string[]]@($entry.Items | ForEach-Object { Join-Path $CultureOutDir "$_.png" })
    [FaceCultureImporter]::SliceCultureSheet($sheet, $outs, 256, 0.88)
    $itemCount += 4
}

Write-Output "IMPORT_FACES_CULTURE_OK faces=$faceCount items=$itemCount"
