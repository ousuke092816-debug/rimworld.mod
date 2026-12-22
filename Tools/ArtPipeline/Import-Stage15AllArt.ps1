[CmdletBinding()]
param(
    [string]$SheetsRoot = 'C:\Inheritance\Art\Stage15Sheets',
    [string]$OutTexRoot = 'C:\Inheritance\Art\Processed\Textures\Inheritance\Stage15'
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$cs = @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class Stage15ArtImporter
{
    public static Bitmap SliceAndClean(Bitmap sheet, int col, int row, int outSize, float fillFrac)
    {
        int cw = sheet.Width / 2;
        int ch = sheet.Height / 2;
        int sx = col * cw;
        int sy = row * ch;

        var cell = new Bitmap(cw, ch, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(cell))
        {
            g.DrawImage(sheet, new Rectangle(0, 0, cw, ch), new Rectangle(sx, sy, cw, ch), GraphicsUnit.Pixel);
        }

        // Flood-fill background removal from all 4 edges (white / near-white backdrop)
        var visited = new bool[cw * ch];
        var q = new Queue<int>();
        Action<int, int> tryEnq = (x, y) => {
            if (x < 0 || y < 0 || x >= cw || y >= ch) return;
            int idx = y * cw + x;
            if (visited[idx]) return;
            Color c = cell.GetPixel(x, y);
            if (c.A < 20 || (c.R >= 232 && c.G >= 232 && c.B >= 232 && Math.Abs(c.R - c.G) < 18 && Math.Abs(c.R - c.B) < 18))
            {
                visited[idx] = true;
                q.Enqueue(idx);
            }
        };
        for (int x = 0; x < cw; x++) { tryEnq(x, 0); tryEnq(x, ch - 1); }
        for (int y = 0; y < ch; y++) { tryEnq(0, y); tryEnq(cw - 1, y); }

        while (q.Count > 0)
        {
            int idx = q.Dequeue();
            int x = idx % cw;
            int y = idx / cw;
            cell.SetPixel(x, y, Color.FromArgb(0, 0, 0, 0));
            tryEnq(x + 1, y); tryEnq(x - 1, y); tryEnq(x, y + 1); tryEnq(x, y - 1);
        }

        // Soft 1px white-fringe defringing along transparent edges
        for (int y = 1; y < ch - 1; y++)
        {
            for (int x = 1; x < cw - 1; x++)
            {
                Color c = cell.GetPixel(x, y);
                if (c.A == 0) continue;
                bool touchesBg = cell.GetPixel(x - 1, y).A == 0 || cell.GetPixel(x + 1, y).A == 0 ||
                                 cell.GetPixel(x, y - 1).A == 0 || cell.GetPixel(x, y + 1).A == 0;
                if (touchesBg && c.R >= 210 && c.G >= 210 && c.B >= 210)
                {
                    int lum = (c.R + c.G + c.B) / 3;
                    int newA = Math.Max(0, Math.Min(c.A, (255 - lum) * 5));
                    cell.SetPixel(x, y, Color.FromArgb(newA, c.R, c.G, c.B));
                }
            }
        }

        // Compute tight bounding box
        int minX = cw, minY = ch, maxX = -1, maxY = -1;
        for (int y = 0; y < ch; y++)
        {
            for (int x = 0; x < cw; x++)
            {
                if (cell.GetPixel(x, y).A > 18)
                {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }
        }

        var dst = new Bitmap(outSize, outSize, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(dst))
        {
            g.Clear(Color.FromArgb(0, 0, 0, 0));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (maxX >= minX && maxY >= minY)
            {
                int bw = maxX - minX + 1;
                int bh = maxY - minY + 1;
                float target = outSize * fillFrac;
                float scale = Math.Min(target / bw, target / bh);
                int dw = Math.Max(1, (int)Math.Round(bw * scale));
                int dh = Math.Max(1, (int)Math.Round(bh * scale));
                int dx = (outSize - dw) / 2;
                int dy = (outSize - dh) / 2;
                g.DrawImage(cell, new Rectangle(dx, dy, dw, dh), new Rectangle(minX, minY, bw, bh), GraphicsUnit.Pixel);
            }
        }
        cell.Dispose();
        return dst;
    }
}
'@
Add-Type -TypeDefinition $cs -ReferencedAssemblies System.Drawing

function Save-CleanCell([string]$sheetPath, [int]$col, [int]$row, [string]$outPath, [int]$size, [float]$fill = 0.84) {
    if (-not (Test-Path -LiteralPath $sheetPath -PathType Leaf)) {
        Write-Warning "Missing sheet: $sheetPath"
        return $false
    }
    $sheet = [System.Drawing.Bitmap]::FromFile($sheetPath)
    try {
        $res = [Stage15ArtImporter]::SliceAndClean($sheet, $col, $row, $size, $fill)
        try {
            $dir = Split-Path -Parent $outPath
            if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
            $res.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)
        } finally { $res.Dispose() }
    } finally { $sheet.Dispose() }
    return $true
}

$saved = 0
$animalOut = Join-Path $OutTexRoot 'Animals'
$prodOut   = Join-Path $OutTexRoot 'Products'
$wonderOut = Join-Path $OutTexRoot 'Wonders'

$culturalAnimals = @(
    @('01_INH_Animal_StoneTortoise.png', 'INH_Animal_StoneTortoise', 'INH_Prod_StoneScale'),
    @('02_INH_Animal_BarkStag.png',      'INH_Animal_BarkStag',      'INH_Prod_BarkTruffle'),
    @('03_INH_Animal_EmberHound.png',    'INH_Animal_EmberHound',    'INH_Prod_EmberPelt'),
    @('04_INH_Animal_FrostWolf.png',     'INH_Animal_FrostWolf',     'INH_Prod_FrostFleece'),
    @('05_INH_Animal_TideDrake.png',     'INH_Animal_TideDrake',     'INH_Prod_TideEgg'),
    @('06_INH_Animal_SkymarkRoc.png',    'INH_Animal_SkymarkRoc',    'INH_Prod_SkyPlume')
)
foreach ($c in $culturalAnimals) {
    $sp = Join-Path $SheetsRoot ("AnimalsCultural\" + $c[0])
    if (Save-CleanCell $sp 0 0 (Join-Path $animalOut ($c[1] + '_south.png')) 256 0.84) { $saved++ }
    if (Save-CleanCell $sp 1 0 (Join-Path $animalOut ($c[1] + '_east.png'))  256 0.84) { $saved++ }
    if (Save-CleanCell $sp 0 1 (Join-Path $animalOut ($c[1] + '_north.png')) 256 0.84) { $saved++ }
    if (Save-CleanCell $sp 1 1 (Join-Path $prodOut   ($c[2] + '.png'))       128 0.82) { $saved++ }
}

$commonAnimals = @(
    @('01_INH_Animal_SphereOx.png',       'INH_Animal_SphereOx',       $null),
    @('02_INH_Animal_MossSheep.png',      'INH_Animal_MossSheep',      $null),
    @('03_INH_Animal_LanternFox.png',     'INH_Animal_LanternFox',     $null),
    @('04_INH_Animal_CrestFowl.png',      'INH_Animal_CrestFowl',      $null),
    @('05_INH_Animal_DuneStrider.png',    'INH_Animal_DuneStrider',    $null),
    @('06_INH_Animal_CrystalStalker.png', 'INH_Animal_CrystalStalker', $null),
    @('07_INH_Animal_AmberBoar.png',      'INH_Animal_AmberBoar',      $null),
    @('08_INH_Animal_GlowMoth.png',       'INH_Animal_GlowMoth',       $null),
    @('09_INH_Animal_GlacierYak.png',     'INH_Animal_GlacierYak',     $null),
    @('10_INH_Animal_MireHippo.png',      'INH_Animal_MireHippo',      $null),
    @('11_INH_Animal_PebbleRabbit.png',   'INH_Animal_PebbleRabbit',   $null),
    @('12_INH_Animal_SpireGoat.png',      'INH_Animal_SpireGoat',      $null),
    @('13_INH_Animal_CoralCrab.png',      'INH_Animal_CoralCrab',      'INH_Prod_CoralChitin'),
    @('14_INH_Animal_SableOwl.png',       'INH_Animal_SableOwl',       $null),
    @('15_INH_Animal_CinderScorpion.png', 'INH_Animal_CinderScorpion', $null),
    @('16_INH_Animal_CanopyApe.png',      'INH_Animal_CanopyApe',      $null),
    @('17_INH_Animal_BorealElk.png',      'INH_Animal_BorealElk',      $null),
    @('18_INH_Animal_StarlightBear.png',  'INH_Animal_StarlightBear',  $null)
)
foreach ($c in $commonAnimals) {
    $sp = Join-Path $SheetsRoot ("AnimalsCommon\" + $c[0])
    if (Save-CleanCell $sp 0 0 (Join-Path $animalOut ($c[1] + '_south.png')) 256 0.84) { $saved++ }
    if (Save-CleanCell $sp 1 0 (Join-Path $animalOut ($c[1] + '_east.png'))  256 0.84) { $saved++ }
    if (Save-CleanCell $sp 0 1 (Join-Path $animalOut ($c[1] + '_north.png')) 256 0.84) { $saved++ }
    if ($c[2]) {
        if (Save-CleanCell $sp 1 1 (Join-Path $prodOut ($c[2] + '.png')) 128 0.82) { $saved++ }
    }
}

$wA = Join-Path $SheetsRoot 'WondersAndVault\01_Wonders_A.png'
if (Save-CleanCell $wA 0 0 (Join-Path $wonderOut 'INH_Wonder_MemorySpire.png')     512 0.88) { $saved++ }
if (Save-CleanCell $wA 1 0 (Join-Path $wonderOut 'INH_Wonder_GrandMotherTree.png') 512 0.88) { $saved++ }
if (Save-CleanCell $wA 0 1 (Join-Path $wonderOut 'INH_Wonder_DeepForgeCore.png')   512 0.88) { $saved++ }
if (Save-CleanCell $wA 1 1 (Join-Path $wonderOut 'INH_Wonder_FrostCathedral.png')  512 0.88) { $saved++ }

$wB = Join-Path $SheetsRoot 'WondersAndVault\02_Wonders_B.png'
if (Save-CleanCell $wB 0 0 (Join-Path $wonderOut 'INH_Wonder_TidalLighthouse.png') 512 0.88) { $saved++ }
if (Save-CleanCell $wB 1 0 (Join-Path $wonderOut 'INH_Wonder_StarObservatory.png') 512 0.88) { $saved++ }
if (Save-CleanCell $wB 0 1 (Join-Path $OutTexRoot 'INH_Vault_Chest.png')           256 0.86) { $saved++ }
if (Save-CleanCell $wB 1 1 (Join-Path $OutTexRoot 'INH_FrostWallTemp.png')         256 0.86) { $saved++ }

$wC = Join-Path $SheetsRoot 'WondersAndVault\03_VaultWorldIcon.png'
if (Save-CleanCell $wC 0 0 (Join-Path $OutTexRoot 'INH_Vault_WorldIcon.png')       256 0.86) { $saved++ }

# Optional Baby Animal Sheets (24 animals x 3 directions -> *_Baby_{south,east,north}.png)
$babyAnimals = @(
    @('01_INH_Animal_StoneTortoise_Baby.png',  'INH_Animal_StoneTortoise'),
    @('02_INH_Animal_BarkStag_Baby.png',       'INH_Animal_BarkStag'),
    @('03_INH_Animal_EmberHound_Baby.png',     'INH_Animal_EmberHound'),
    @('04_INH_Animal_FrostWolf_Baby.png',      'INH_Animal_FrostWolf'),
    @('05_INH_Animal_TideDrake_Baby.png',      'INH_Animal_TideDrake'),
    @('06_INH_Animal_SkymarkRoc_Baby.png',     'INH_Animal_SkymarkRoc'),
    @('07_INH_Animal_SphereOx_Baby.png',       'INH_Animal_SphereOx'),
    @('08_INH_Animal_MossSheep_Baby.png',      'INH_Animal_MossSheep'),
    @('09_INH_Animal_LanternFox_Baby.png',     'INH_Animal_LanternFox'),
    @('10_INH_Animal_CrestFowl_Baby.png',      'INH_Animal_CrestFowl'),
    @('11_INH_Animal_DuneStrider_Baby.png',    'INH_Animal_DuneStrider'),
    @('12_INH_Animal_CrystalStalker_Baby.png', 'INH_Animal_CrystalStalker'),
    @('13_INH_Animal_AmberBoar_Baby.png',      'INH_Animal_AmberBoar'),
    @('14_INH_Animal_GlowMoth_Baby.png',       'INH_Animal_GlowMoth'),
    @('15_INH_Animal_GlacierYak_Baby.png',     'INH_Animal_GlacierYak'),
    @('16_INH_Animal_MireHippo_Baby.png',      'INH_Animal_MireHippo'),
    @('17_INH_Animal_PebbleRabbit_Baby.png',   'INH_Animal_PebbleRabbit'),
    @('18_INH_Animal_SpireGoat_Baby.png',      'INH_Animal_SpireGoat'),
    @('19_INH_Animal_CoralCrab_Baby.png',      'INH_Animal_CoralCrab'),
    @('20_INH_Animal_SableOwl_Baby.png',       'INH_Animal_SableOwl'),
    @('21_INH_Animal_CinderScorpion_Baby.png', 'INH_Animal_CinderScorpion'),
    @('22_INH_Animal_CanopyApe_Baby.png',      'INH_Animal_CanopyApe'),
    @('23_INH_Animal_BorealElk_Baby.png',      'INH_Animal_BorealElk'),
    @('24_INH_Animal_StarlightBear_Baby.png',  'INH_Animal_StarlightBear')
)
$babySaved = 0
foreach ($b in $babyAnimals) {
    $sp = Join-Path $SheetsRoot ("AnimalsBaby\" + $b[0])
    if (-not (Test-Path -LiteralPath $sp -PathType Leaf)) { continue }
    if (Save-CleanCell $sp 0 0 (Join-Path $animalOut ($b[1] + '_Baby_south.png')) 256 0.78) { $saved++; $babySaved++ }
    if (Save-CleanCell $sp 1 0 (Join-Path $animalOut ($b[1] + '_Baby_east.png'))  256 0.78) { $saved++; $babySaved++ }
    if (Save-CleanCell $sp 0 1 (Join-Path $animalOut ($b[1] + '_Baby_north.png')) 256 0.78) { $saved++; $babySaved++ }
}

Write-Output "IMPORT_STAGE15_OK saved=$saved baby_sprites=$babySaved"
