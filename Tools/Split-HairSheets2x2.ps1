[CmdletBinding()]
param(
    [string]$SheetsDir = "C:\Inheritance\Art\HairSheets",
    [string]$MapPath = "C:\Inheritance\Docs\ArtDirection\HairSheets36Map.json",
    [string]$ProcessedDir = "C:\Inheritance\Art\Processed",
    [switch]$SkipStage,
    [int]$BgTolerance = 26,
    [int]$TrimEdgePx = 10
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

if (-not (Test-Path -LiteralPath $MapPath)) { throw "Hair sheet map not found: $MapPath" }
New-Item -ItemType Directory -Force -Path $SheetsDir | Out-Null

$map = Get-Content -LiteralPath $MapPath -Raw -Encoding UTF8 | ConvertFrom-Json

$csHelper = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class InheritanceHair2x2Splitter
{
    public static void SplitHairSheet(
        string srcPath,
        string[] outPaths,
        float[] maxWRatios,
        float[] maxHRatios,
        float[] centerYRatios,
        bool[] clearFaceHole,
        int trimEdgePx,
        int bgTolerance,
        int outSize)
    {
        using (var srcImg = Image.FromFile(srcPath))
        using (var srcBmp = new Bitmap(srcImg.Width, srcImg.Height, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(srcBmp))
            {
                g.DrawImage(srcImg, 0, 0, srcImg.Width, srcImg.Height);
            }

            int halfW = srcBmp.Width / 2;
            int halfH = srcBmp.Height / 2;
            int trim = Math.Max(0, Math.Min(trimEdgePx, Math.Min(halfW, halfH) / 10));

            Rectangle[] quads = new Rectangle[]
            {
                new Rectangle(trim, trim, halfW - trim * 2, halfH - trim * 2),
                new Rectangle(halfW + trim, trim, (srcBmp.Width - halfW) - trim * 2, halfH - trim * 2),
                new Rectangle(trim, halfH + trim, halfW - trim * 2, (srcBmp.Height - halfH) - trim * 2),
                new Rectangle(halfW + trim, halfH + trim, (srcBmp.Width - halfW) - trim * 2, (srcBmp.Height - halfH) - trim * 2)
            };

            for (int q = 0; q < 4; q++)
            {
                if (string.IsNullOrEmpty(outPaths[q])) continue;
                Rectangle r = quads[q];
                using (var cell = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(cell))
                    {
                        g.DrawImage(srcBmp, new Rectangle(0, 0, r.Width, r.Height), r, GraphicsUnit.Pixel);
                    }

                    FloodFillRemoveBg(cell, bgTolerance, clearFaceHole[q]);
                    Rectangle bounds = FindOpaqueBounds(cell);

                    using (var outBmp = new Bitmap(outSize, outSize, PixelFormat.Format32bppArgb))
                    {
                        using (var g = Graphics.FromImage(outBmp))
                        {
                            g.Clear(Color.Transparent);
                            g.CompositingQuality = CompositingQuality.HighQuality;
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.SmoothingMode = SmoothingMode.HighQuality;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                            if (bounds.Width > 0 && bounds.Height > 0)
                            {
                                float maxW = outSize * maxWRatios[q];
                                float maxH = outSize * maxHRatios[q];
                                float scale = Math.Min(maxW / bounds.Width, maxH / bounds.Height);
                                int dw = Math.Max(1, (int)Math.Round(bounds.Width * scale));
                                int dh = Math.Max(1, (int)Math.Round(bounds.Height * scale));
                                int dx = (outSize - dw) / 2;
                                int cy = (int)Math.Round(outSize * centerYRatios[q]);
                                int dy = Math.Max(0, Math.Min(outSize - dh, cy - (dh / 2)));

                                using (var ia = new ImageAttributes())
                                {
                                    ia.SetWrapMode(WrapMode.TileFlipXY);
                                    g.DrawImage(cell, new Rectangle(dx, dy, dw, dh), bounds.X, bounds.Y, bounds.Width, bounds.Height, GraphicsUnit.Pixel, ia);
                                }
                            }
                        }
                        string parent = System.IO.Path.GetDirectoryName(outPaths[q]);
                        if (!string.IsNullOrEmpty(parent)) System.IO.Directory.CreateDirectory(parent);
                        outBmp.Save(outPaths[q], ImageFormat.Png);
                    }
                }
            }
        }
    }

    private static bool ColorNear(Color a, Color b, int tol)
    {
        return Math.Abs(a.R - b.R) <= tol && Math.Abs(a.G - b.G) <= tol && Math.Abs(a.B - b.B) <= tol;
    }

    private static void FloodFillRemoveBg(Bitmap bmp, int tol, bool clearInteriorWhiteFace)
    {
        int w = bmp.Width, h = bmp.Height;
        Color bg = bmp.GetPixel(0, 0);
        if (bg.A < 10) return;

        bool[,] visited = new bool[w, h];
        var queue = new Queue<int>();
        Action<int, int> tryPush = (x, y) =>
        {
            if (x < 0 || y < 0 || x >= w || y >= h || visited[x, y]) return;
            Color c = bmp.GetPixel(x, y);
            if (c.A < 10 || ColorNear(c, bg, tol) || (c.R >= 245 && c.G >= 245 && c.B >= 245))
            {
                visited[x, y] = true;
                queue.Enqueue((y << 16) | x);
            }
        };

        for (int x = 0; x < w; x++) { tryPush(x, 0); tryPush(x, h - 1); }
        for (int y = 0; y < h; y++) { tryPush(0, y); tryPush(w - 1, y); }

        // For front/side hair wigs, also seed from center-lower face cutout if pure white
        if (clearInteriorWhiteFace)
        {
            int cx = w / 2;
            int cy = (int)(h * 0.56);
            for (int dy = -12; dy <= 12; dy += 4)
            {
                for (int dx = -12; dx <= 12; dx += 4)
                {
                    int sx = cx + dx, sy = cy + dy;
                    if (sx >= 0 && sy >= 0 && sx < w && sy < h)
                    {
                        Color c = bmp.GetPixel(sx, sy);
                        if (c.R >= 248 && c.G >= 248 && c.B >= 248) tryPush(sx, sy);
                    }
                }
            }
        }

        while (queue.Count > 0)
        {
            int v = queue.Dequeue();
            int x = v & 0xFFFF;
            int y = v >> 16;
            bmp.SetPixel(x, y, Color.Transparent);
            tryPush(x + 1, y);
            tryPush(x - 1, y);
            tryPush(x, y + 1);
            tryPush(x, y - 1);
        }
    }

    private static Rectangle FindOpaqueBounds(Bitmap bmp)
    {
        int minX = bmp.Width, minY = bmp.Height, maxX = -1, maxY = -1;
        for (int y = 0; y < bmp.Height; y++)
        {
            for (int x = 0; x < bmp.Width; x++)
            {
                if (bmp.GetPixel(x, y).A > 16)
                {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }
        }
        if (maxX < minX || maxY < minY) return Rectangle.Empty;
        return new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }
}
"@

if (-not ("InheritanceHair2x2Splitter" -as [type])) {
    Add-Type -TypeDefinition $csHelper -ReferencedAssemblies System.Drawing
}

function Find-SheetFile([string]$dir, [string]$sheetId) {
    $exts = @(".png", ".jpg", ".jpeg", ".bmp")
    foreach ($ext in $exts) {
        $exact = Join-Path $dir ($sheetId + $ext)
        if (Test-Path -LiteralPath $exact) { return $exact }
    }
    $match = Get-ChildItem -LiteralPath $dir -File -ErrorAction SilentlyContinue |
        Where-Object { $_.BaseName -match ("^" + [regex]::Escape($sheetId) + "($|[_ -])") -and ($exts -contains $_.Extension.ToLowerInvariant()) } |
        Sort-Object LastWriteTime -Descending |
        Select-Object -First 1
    if ($null -ne $match) { return $match.FullName }
    return $null
}

$sheetsFound = 0
$spritesWritten = 0

foreach ($entry in $map) {
    $src = Find-SheetFile $SheetsDir $entry.Sheet
    if ($null -eq $src) { continue }
    $sheetsFound++
    $outPaths = New-Object string[] 4
    $maxWs = New-Object float[] 4
    $maxHs = New-Object float[] 4
    $centerYs = New-Object float[] 4
    $clearHoles = New-Object bool[] 4

    for ($i = 0; $i -lt 4; $i++) {
        $cell = $entry.Cells[$i]
        $outPaths[$i] = Join-Path $ProcessedDir ("Textures\Inheritance\Hair\" + $cell.Culture + "\" + $cell.Gender + "_" + $cell.Dir + ".png")
        $isLongFemale = ($cell.Gender -eq "Female")
        $isSide = ($cell.Dir -eq "east")
        $isBack = ($cell.Dir -eq "north")

        # Match hairMeshSize=(1.5,1.5) over our calibrated 0.46-0.56 anime heads
        $maxWs[$i] = if ($isSide) { 0.54 } elseif ($isLongFemale) { 0.62 } else { 0.56 }
        $maxHs[$i] = if ($isLongFemale) { 0.62 } else { 0.54 }
        $centerYs[$i] = if ($isLongFemale) { 0.50 } else { 0.46 }
        $clearHoles[$i] = (-not $isBack)
        $spritesWritten++
    }

    Write-Host "[HAIR-SPLIT] $($entry.Sheet) ($(Split-Path -Leaf $src)) -> 4 sprites"
    [InheritanceHair2x2Splitter]::SplitHairSheet($src, $outPaths, $maxWs, $maxHs, $centerYs, $clearHoles, $TrimEdgePx, $BgTolerance, 256)
}

Write-Output "HAIR_SPLIT_OK sheets_found=$sheetsFound sprites_written=$spritesWritten"

if ($sheetsFound -gt 0) {
    # Build Head + Hair + Body assembly preview HTML
    $cultures = @(
        @{ Key="starmound"; Label="M1 星墓の継承者" },
        @{ Key="irontree";  Label="M2 鉄樹の民" },
        @{ Key="forge";     Label="M3 炉の氏族" },
        @{ Key="whitecrown";Label="M4 白冠の獣侯" },
        @{ Key="tidering";  Label="M5 潮環の民" },
        @{ Key="skymark";   Label="M6 空標の民" }
    )
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine('<!DOCTYPE html><html lang="ja"><head><meta charset="utf-8"><title>継承圏 アニメ髪型＋頭＋胴 組立プレビュー</title>')
    [void]$sb.AppendLine('<style>body{font-family:sans-serif;background:#1e2228;color:#eee;padding:20px}h2{border-bottom:1px solid #444;padding-bottom:6px}.row{display:flex;gap:16px;flex-wrap:wrap;margin-bottom:24px}.card{background:#2a3038;border-radius:10px;padding:12px;text-align:center;width:150px}.stage{position:relative;width:128px;height:160px;margin:0 auto;background:repeating-conic-gradient(#383f49 0% 25%,#2d333b 0% 50%) 50%/16px 16px;border-radius:6px}.body{position:absolute;left:0;top:30px;width:128px;height:128px}.head{position:absolute;left:0;top:1px;width:128px;height:128px}.hair{position:absolute;left:0;top:1px;width:128px;height:128px}.miss{color:#888;font-size:12px;line-height:160px}</style></head><body>')
    [void]$sb.AppendLine('<h1>継承圏 — 6種族 アニメ髪型＋頭＋胴 組立プレビュー</h1>')
    foreach ($c in $cultures) {
        [void]$sb.AppendLine("<h2>$($c.Label) ($($c.Key))</h2><div class=`"row`">")
        foreach ($g in @("Male","Female")) {
            foreach ($d in @("south","east","north")) {
                $bodyRel = "Textures/Inheritance/Species/$($c.Key)/Body/${g}_${d}.png"
                $headRel = "Textures/Inheritance/Species/$($c.Key)/Head/${g}_AverageNormal_${d}.png"
                $hairRel = "Textures/Inheritance/Hair/$($c.Key)/${g}_${d}.png"
                $hasB = Test-Path -LiteralPath (Join-Path $ProcessedDir $bodyRel)
                $hasH = Test-Path -LiteralPath (Join-Path $ProcessedDir $headRel)
                $hasHair = Test-Path -LiteralPath (Join-Path $ProcessedDir $hairRel)
                [void]$sb.AppendLine("<div class=`"card`"><div>$g / $d</div><div class=`"stage`">")
                if ($hasB) { [void]$sb.AppendLine("<img class=`"body`" src=`"$bodyRel`">") }
                if ($hasH) { [void]$sb.AppendLine("<img class=`"head`" src=`"$headRel`">") }
                if ($hasHair) { [void]$sb.AppendLine("<img class=`"hair`" src=`"$hairRel`">") }
                [void]$sb.AppendLine('</div></div>')
            }
        }
        [void]$sb.AppendLine('</div>')
    }
    [void]$sb.AppendLine('</body></html>')
    $asmHtml = Join-Path $ProcessedDir "Hair_Assembly_Preview.html"
    [IO.File]::WriteAllText($asmHtml, $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
    Write-Output "HAIR_ASSEMBLY_PREVIEW=$asmHtml"

    if (-not $SkipStage) {
        & powershell -NoProfile -ExecutionPolicy Bypass -File "C:\Inheritance\Tools\Stage-Mod175036.ps1" -IncludeGeneratedContent -SkipPackExport -SkipBuild
        if ($LASTEXITCODE -ne 0) { throw "Stage-Mod175036.ps1 failed ($LASTEXITCODE)" }
    }
}
