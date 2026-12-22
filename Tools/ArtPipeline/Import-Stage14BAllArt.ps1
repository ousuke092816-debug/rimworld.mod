$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$csharp = @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class Stage14BArtSlicer {
    public static Bitmap RemoveWhiteBackground(Bitmap src) {
        int w = src.Width, h = src.Height;
        Bitmap dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(dst)) {
            g.DrawImage(src, 0, 0, w, h);
        }
        bool[,] bg = new bool[w, h];
        Queue<int> q = new Queue<int>();
        Action<int, int> tryEnq = (x, y) => {
            if (x < 0 || y < 0 || x >= w || y >= h || bg[x, y]) return;
            Color c = dst.GetPixel(x, y);
            int maxC = Math.Max(c.R, Math.Max(c.G, c.B));
            int minC = Math.Min(c.R, Math.Min(c.G, c.B));
            if (c.A < 20 || (minC >= 232 && (maxC - minC) <= 22)) {
                bg[x, y] = true;
                q.Enqueue((y << 16) | x);
            }
        };
        for (int x = 0; x < w; x++) { tryEnq(x, 0); tryEnq(x, h - 1); }
        for (int y = 0; y < h; y++) { tryEnq(0, y); tryEnq(w - 1, y); }
        while (q.Count > 0) {
            int v = q.Dequeue();
            int x = v & 0xFFFF, y = v >> 16;
            tryEnq(x + 1, y); tryEnq(x - 1, y); tryEnq(x, y + 1); tryEnq(x, y - 1);
        }
        for (int y = 0; y < h; y++) {
            for (int x = 0; x < w; x++) {
                if (bg[x, y]) {
                    dst.SetPixel(x, y, Color.FromArgb(0, 0, 0, 0));
                }
            }
        }
        // Defringe 1-pixel bright anti-aliased edge adjacent to transparent background
        List<int> clearList = new List<int>();
        for (int y = 1; y < h - 1; y++) {
            for (int x = 1; x < w - 1; x++) {
                if (bg[x, y]) continue;
                if (!(bg[x - 1, y] || bg[x + 1, y] || bg[x, y - 1] || bg[x, y + 1])) continue;
                Color c = dst.GetPixel(x, y);
                int minC = Math.Min(c.R, Math.Min(c.G, c.B));
                int maxC = Math.Max(c.R, Math.Max(c.G, c.B));
                if (minC >= 205 && (maxC - minC) <= 26) {
                    clearList.Add((y << 16) | x);
                }
            }
        }
        foreach (int v in clearList) {
            dst.SetPixel(v & 0xFFFF, v >> 16, Color.FromArgb(0, 0, 0, 0));
        }
        // Clamp any faint alpha < 18 to 0 (PNG quality gate rule)
        for (int y = 0; y < h; y++) {
            for (int x = 0; x < w; x++) {
                Color c = dst.GetPixel(x, y);
                if (c.A > 0 && c.A < 18) dst.SetPixel(x, y, Color.FromArgb(0, 0, 0, 0));
            }
        }
        return dst;
    }

    public static Rectangle FindOpaqueBounds(Bitmap bmp) {
        int minX = bmp.Width, minY = bmp.Height, maxX = -1, maxY = -1;
        for (int y = 0; y < bmp.Height; y++) {
            for (int x = 0; x < bmp.Width; x++) {
                if (bmp.GetPixel(x, y).A >= 18) {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }
        }
        if (maxX < minX) return new Rectangle(0, 0, bmp.Width, bmp.Height);
        return new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    public static Bitmap SliceQuad(Bitmap sheet, int col, int row, int margin) {
        int cw = sheet.Width / 2, ch = sheet.Height / 2;
        Rectangle src = new Rectangle(col * cw + margin, row * ch + margin, cw - margin * 2, ch - margin * 2);
        Bitmap quad = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(quad)) {
            g.DrawImage(sheet, new Rectangle(0, 0, src.Width, src.Height), src, GraphicsUnit.Pixel);
        }
        Bitmap clean = RemoveWhiteBackground(quad);
        quad.Dispose();
        return clean;
    }

    public static Bitmap FitToBox(Bitmap sprite, int outW, int outH, int boxX, int boxY, int boxW, int boxH, bool alignBottom) {
        Rectangle b = FindOpaqueBounds(sprite);
        double sx = (double)boxW / b.Width;
        double sy = (double)boxH / b.Height;
        double scale = Math.Min(sx, sy);
        int dw = Math.Max(1, (int)Math.Round(b.Width * scale));
        int dh = Math.Max(1, (int)Math.Round(b.Height * scale));
        int dx = boxX + (boxW - dw) / 2;
        int dy = alignBottom ? (boxY + boxH - dh) : (boxY + (boxH - dh) / 2);

        Bitmap dst = new Bitmap(outW, outH, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(dst)) {
            g.Clear(Color.Transparent);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(sprite, new Rectangle(dx, dy, dw, dh), b, GraphicsUnit.Pixel);
        }
        for (int y = 0; y < outH; y++) {
            for (int x = 0; x < outW; x++) {
                Color c = dst.GetPixel(x, y);
                if (c.A > 0 && c.A < 18) dst.SetPixel(x, y, Color.FromArgb(0, 0, 0, 0));
            }
        }
        return dst;
    }

    public static Bitmap FitCentered(Bitmap sprite, int outSize, int padding) {
        return FitToBox(sprite, outSize, outSize, padding, padding, outSize - padding * 2, outSize - padding * 2, false);
    }

    public static Bitmap Rotate90CCW(Bitmap sprite) {
        Bitmap copy = (Bitmap)sprite.Clone();
        copy.RotateFlip(RotateFlipType.Rotate270FlipNone);
        return copy;
    }
}
'@
Add-Type -TypeDefinition $csharp -ReferencedAssemblies System.Drawing

$texRoot = 'C:\Inheritance\Art\Processed\Textures\Inheritance'
$totalSaved = 0

function Save-Png([System.Drawing.Bitmap]$bmp, [string]$path) {
    $dir = [IO.Path]::GetDirectoryName($path)
    if (!(Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    $script:totalSaved++
}

# ---------------------------------------------------------------------------
# 1. Overmind Boss Sheet (South | East | North | World Core Icon)
# ---------------------------------------------------------------------------
$bossSheetPath = 'C:\Inheritance\Art\SwarmBossSheet\Swarm_Overmind_Boss.png'
$bossSheet = [System.Drawing.Bitmap]::new($bossSheetPath)
$bSouth = [Stage14BArtSlicer]::SliceQuad($bossSheet, 0, 0, 10)
$bEast  = [Stage14BArtSlicer]::SliceQuad($bossSheet, 1, 0, 10)
$bNorth = [Stage14BArtSlicer]::SliceQuad($bossSheet, 0, 1, 10)
$bIcon  = [Stage14BArtSlicer]::SliceQuad($bossSheet, 1, 1, 10)
$bossSheet.Dispose()

Save-Png ([Stage14BArtSlicer]::FitCentered($bSouth, 512, 22)) (Join-Path $texRoot 'Swarm\INH_Swarm_Overmind_south.png')
Save-Png ([Stage14BArtSlicer]::FitCentered($bEast,  512, 22)) (Join-Path $texRoot 'Swarm\INH_Swarm_Overmind_east.png')
Save-Png ([Stage14BArtSlicer]::FitCentered($bNorth, 512, 22)) (Join-Path $texRoot 'Swarm\INH_Swarm_Overmind_north.png')
Save-Png ([Stage14BArtSlicer]::FitCentered($bIcon,  256, 12)) (Join-Path $texRoot 'UI\INH_HiveCore_WorldIcon.png')
$bSouth.Dispose(); $bEast.Dispose(); $bNorth.Dispose(); $bIcon.Dispose()

# ---------------------------------------------------------------------------
# 2. Overmind Heart, Ultimate Ranged, Projectile, Ultimate Melee
# ---------------------------------------------------------------------------
$relicSheetPath = 'C:\Inheritance\Art\SwarmBossSheet\Overmind_Heart_And_Weapon.png'
$relicSheet = [System.Drawing.Bitmap]::new($relicSheetPath)
$rHeart  = [Stage14BArtSlicer]::SliceQuad($relicSheet, 0, 0, 10)
$rCannon = [Stage14BArtSlicer]::SliceQuad($relicSheet, 1, 0, 10)
$rProj0  = [Stage14BArtSlicer]::SliceQuad($relicSheet, 0, 1, 10)
$rProj   = [Stage14BArtSlicer]::Rotate90CCW($rProj0)
$rBlade  = [Stage14BArtSlicer]::SliceQuad($relicSheet, 1, 1, 10)
$relicSheet.Dispose(); $rProj0.Dispose()

Save-Png ([Stage14BArtSlicer]::FitCentered($rHeart,  256, 16)) (Join-Path $texRoot 'OvermindRelics\INH_Swarm_OvermindHeart.png')
Save-Png ([Stage14BArtSlicer]::FitCentered($rCannon, 256, 14)) (Join-Path $texRoot 'OvermindRelics\INH_Wep_OvermindApexCannon.png')
Save-Png ([Stage14BArtSlicer]::FitCentered($rProj,   256, 18)) (Join-Path $texRoot 'OvermindRelics\INH_Proj_OvermindApexBeam.png')
Save-Png ([Stage14BArtSlicer]::FitCentered($rBlade,  256, 14)) (Join-Path $texRoot 'OvermindRelics\INH_Wep_OvermindApexBlade.png')
$rHeart.Dispose(); $rCannon.Dispose(); $rProj.Dispose(); $rBlade.Dispose()

# ---------------------------------------------------------------------------
# 3. Overmind Ultimate Armor (Icon + 5 BodyTypes x 3 Views = 15 worn PNGs)
# ---------------------------------------------------------------------------
$armorSheetPath = 'C:\Inheritance\Art\SwarmBossSheet\Overmind_ApexArmor.png'
$armorSheet = [System.Drawing.Bitmap]::new($armorSheetPath)
$aIcon  = [Stage14BArtSlicer]::SliceQuad($armorSheet, 0, 0, 10)
$aSouth = [Stage14BArtSlicer]::SliceQuad($armorSheet, 1, 0, 10)
$aEast  = [Stage14BArtSlicer]::SliceQuad($armorSheet, 0, 1, 10)
$aNorth = [Stage14BArtSlicer]::SliceQuad($armorSheet, 1, 1, 10)
$armorSheet.Dispose()

Save-Png ([Stage14BArtSlicer]::FitCentered($aIcon, 256, 14)) (Join-Path $texRoot 'OvermindRelics\INH_App_OvermindApexAegis.png')
$aIcon.Dispose()

# Proven RimWorld 1.7 ApexArmor worn body boxes (from Import-ArmorExpansion18.ps1)
$bodyBoxes = @{
    'Male'   = @{ south = @(68, 92, 120, 126); east = @(76, 92, 104, 126); north = @(68, 92, 120, 126) }
    'Female' = @{ south = @(72, 94, 112, 124); east = @(78, 94, 100, 124); north = @(72, 94, 112, 124) }
    'Thin'   = @{ south = @(76, 92, 104, 126); east = @(82, 92,  92, 126); north = @(76, 92, 104, 126) }
    'Hulk'   = @{ south = @(52, 84, 152, 138); east = @(64, 84, 128, 138); north = @(52, 84, 152, 138) }
    'Fat'    = @{ south = @(56, 88, 144, 132); east = @(66, 88, 124, 132); north = @(56, 88, 144, 132) }
}
foreach ($bt in $bodyBoxes.Keys) {
    $b = $bodyBoxes[$bt]
    foreach ($dir in @('south','east','north')) {
        $sp = if ($dir -eq 'south') { $aSouth } elseif ($dir -eq 'east') { $aEast } else { $aNorth }
        $r = $b[$dir]
        $out = [Stage14BArtSlicer]::FitToBox($sp, 256, 256, $r[0], $r[1], $r[2], $r[3], $false)
        Save-Png $out (Join-Path $texRoot ("WornApparel\INH_App_OvermindApexAegis\INH_App_OvermindApexAegis_{0}_{1}.png" -f $bt, $dir))
    }
}
$aSouth.Dispose(); $aEast.Dispose(); $aNorth.Dispose()

# ---------------------------------------------------------------------------
# 4. 6 Species Baby & Child Faces + Swaddles + Fitted Child Body + Child Daily Tunics
# ---------------------------------------------------------------------------
$cultures = @(
    @{ Key = 'starmound';  Cap = 'Starmound' },
    @{ Key = 'irontree';   Cap = 'Irontree' },
    @{ Key = 'forge';      Cap = 'Forge' },
    @{ Key = 'whitecrown'; Cap = 'Whitecrown' },
    @{ Key = 'tidering';   Cap = 'Tidering' },
    @{ Key = 'skymark';    Cap = 'Skymark' }
)

foreach ($c in $cultures) {
    $k = $c.Key
    $cap = $c.Cap

    # 4a. Measure reference adult Type1 head bounds for exact eye/chin/hair alignment
    $refBounds = @{}
    foreach ($dir in @('south','east','north')) {
        $refPath = Join-Path $texRoot ("Species\{0}\Head\Female_AverageNormal_{1}.png" -f $k, $dir)
        $refBmp = [System.Drawing.Bitmap]::new($refPath)
        $refBounds[$dir] = [Stage14BArtSlicer]::FindOpaqueBounds($refBmp)
        $refBmp.Dispose()
    }

    $faceSheetPath = "C:\Inheritance\Art\BabyChildSheets\Faces\ChildFace_$cap.png"
    $fSheet = [System.Drawing.Bitmap]::new($faceSheetPath)
    $cfSouth = [Stage14BArtSlicer]::SliceQuad($fSheet, 0, 0, 10)
    $cfEast  = [Stage14BArtSlicer]::SliceQuad($fSheet, 1, 0, 10)
    $cfNorth = [Stage14BArtSlicer]::SliceQuad($fSheet, 0, 1, 10)
    $bfSouth = [Stage14BArtSlicer]::SliceQuad($fSheet, 1, 1, 10)
    $fSheet.Dispose()

    foreach ($dir in @('south','east','north')) {
        $rb = $refBounds[$dir]
        # Child head: matches adult head bounds closely (slightly softer round fit)
        $cSrc = if ($dir -eq 'south') { $cfSouth } elseif ($dir -eq 'east') { $cfEast } else { $cfNorth }
        $cOut = [Stage14BArtSlicer]::FitToBox($cSrc, 256, 256, $rb.X, $rb.Y, $rb.Width, $rb.Height, $true)
        Save-Png $cOut (Join-Path $texRoot ("Species\{0}\Head\Child_{1}.png" -f $k, $dir))

        # Baby head: chubby rosy front (Bottom-Right) for South, matching East/North
        $bSrc = if ($dir -eq 'south') { $bfSouth } elseif ($dir -eq 'east') { $cfEast } else { $cfNorth }
        $bOut = [Stage14BArtSlicer]::FitToBox($bSrc, 256, 256, $rb.X, $rb.Y, $rb.Width, $rb.Height, $true)
        Save-Png $bOut (Join-Path $texRoot ("Species\{0}\Head\Baby_{1}.png" -f $k, $dir))
    }
    $cfSouth.Dispose(); $cfEast.Dispose(); $cfNorth.Dispose(); $bfSouth.Dispose()

    # 4b. 6 Cultural Baby Swaddles (Body/Baby_{south,east,north}.png)
    $swSheetPath = "C:\Inheritance\Art\BabyChildSheets\Swaddles\Swaddle_$cap.png"
    $swSheet = [System.Drawing.Bitmap]::new($swSheetPath)
    $swSouth = [Stage14BArtSlicer]::SliceQuad($swSheet, 0, 0, 10)
    $swEast  = [Stage14BArtSlicer]::SliceQuad($swSheet, 1, 0, 10)
    $swNorth = [Stage14BArtSlicer]::SliceQuad($swSheet, 0, 1, 10)
    $swSheet.Dispose()

    # RimWorld baby swaddle oval centered cleanly below head collar
    Save-Png ([Stage14BArtSlicer]::FitToBox($swSouth, 256, 256, 72, 74, 112, 134, $false)) (Join-Path $texRoot ("Species\{0}\Body\Baby_south.png" -f $k))
    Save-Png ([Stage14BArtSlicer]::FitToBox($swEast,  256, 256, 80, 74,  96, 134, $false)) (Join-Path $texRoot ("Species\{0}\Body\Baby_east.png"  -f $k))
    Save-Png ([Stage14BArtSlicer]::FitToBox($swNorth, 256, 256, 72, 74, 112, 134, $false)) (Join-Path $texRoot ("Species\{0}\Body\Baby_north.png" -f $k))
    $swSouth.Dispose(); $swEast.Dispose(); $swNorth.Dispose()

    # 4c. Fitted Child Base Body (Body/Child_{south,east,north}.png) — slim enough so zero adult body peeks past vanilla Apparel_KidShirt!
    foreach ($dir in @('south','east','north')) {
        $srcBodyPath = Join-Path $texRoot ("Species\{0}\Body\Female_{1}.png" -f $k, $dir)
        $srcBody = [System.Drawing.Bitmap]::new($srcBodyPath)
        $box = if ($dir -eq 'east') { @(92, 106, 72, 96) } else { @(86, 106, 84, 96) }
        $childBody = [Stage14BArtSlicer]::FitToBox($srcBody, 256, 256, $box[0], $box[1], $box[2], $box[3], $false)
        $srcBody.Dispose()
        Save-Png $childBody (Join-Path $texRoot ("Species\{0}\Body\Child_{1}.png" -f $k, $dir))
    }

    # 4d. Child-sized Cultural Daily Tunics (INH_AppDaily_<Cap>_Child_{south,east,north}.png)
    $dailySheetPath = "C:\Inheritance\Art\ArmorExpansionSheets\DailyAndHelms\Daily_$cap.png"
    if (Test-Path -LiteralPath $dailySheetPath) {
        $dSheet = [System.Drawing.Bitmap]::new($dailySheetPath)
        $dSouth = [Stage14BArtSlicer]::SliceQuad($dSheet, 1, 0, 10)
        $dEast  = [Stage14BArtSlicer]::SliceQuad($dSheet, 0, 1, 10)
        $dNorth = [Stage14BArtSlicer]::SliceQuad($dSheet, 1, 1, 10)
        $dSheet.Dispose()

        Save-Png ([Stage14BArtSlicer]::FitToBox($dSouth, 256, 256, 82, 102, 92, 104, $false)) (Join-Path $texRoot ("WornApparel\INH_AppDaily_{0}\INH_AppDaily_{0}_Child_south.png" -f $cap))
        Save-Png ([Stage14BArtSlicer]::FitToBox($dEast,  256, 256, 88, 102, 80, 104, $false)) (Join-Path $texRoot ("WornApparel\INH_AppDaily_{0}\INH_AppDaily_{0}_Child_east.png"  -f $cap))
        Save-Png ([Stage14BArtSlicer]::FitToBox($dNorth, 256, 256, 82, 102, 92, 104, $false)) (Join-Path $texRoot ("WornApparel\INH_AppDaily_{0}\INH_AppDaily_{0}_Child_north.png" -f $cap))
        $dSouth.Dispose(); $dEast.Dispose(); $dNorth.Dispose()
    }
}

Write-Output "IMPORT_STAGE14B_OK saved=$totalSaved"
