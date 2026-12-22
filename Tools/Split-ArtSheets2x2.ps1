[CmdletBinding()]
param(
    [string]$SheetsDir = "C:\Inheritance\Art\Sheets",
    [string]$MapPath = "C:\Inheritance\Docs\ArtDirection\Sheets60Map.json",
    [string]$RawDir = "C:\Inheritance\Art\Raw",
    [switch]$OverwriteExisting,
    [switch]$SkipPostProcess,
    [int]$BgTolerance = 28,
    [int]$TrimEdgePx = 10
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

if (-not (Test-Path -LiteralPath $MapPath)) {
    throw "Sheet map not found: $MapPath"
}
New-Item -ItemType Directory -Force -Path $SheetsDir, $RawDir | Out-Null

$map = Get-Content -LiteralPath $MapPath -Raw -Encoding UTF8 | ConvertFrom-Json

$csSplitter = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class InheritanceSheet2x2Splitter
{
    public static void SplitQuadrants(string srcPath, string[] outPaths, bool[] skipFlags, int trimEdgePx, int bgTolerance, int outSize)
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
                if (skipFlags[q] || string.IsNullOrEmpty(outPaths[q])) continue;
                Rectangle r = quads[q];
                using (var cell = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(cell))
                    {
                        g.DrawImage(srcBmp, new Rectangle(0, 0, r.Width, r.Height), r, GraphicsUnit.Pixel);
                    }

                    // Remove pure white/solid background from all four borders of this quadrant
                    FloodFillRemoveBg(cell, bgTolerance);

                    // Find tight non-transparent bounding box and recenter cleanly with ~14% margin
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
                                float targetMax = outSize * 0.78f;
                                float scale = Math.Min(targetMax / bounds.Width, targetMax / bounds.Height);
                                int dw = Math.Max(1, (int)Math.Round(bounds.Width * scale));
                                int dh = Math.Max(1, (int)Math.Round(bounds.Height * scale));
                                int dx = (outSize - dw) / 2;
                                int dy = (outSize - dh) / 2;
                                using (var ia = new ImageAttributes())
                                {
                                    ia.SetWrapMode(WrapMode.TileFlipXY);
                                    g.DrawImage(cell, new Rectangle(dx, dy, dw, dh), bounds.X, bounds.Y, bounds.Width, bounds.Height, GraphicsUnit.Pixel, ia);
                                }
                            }
                        }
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

    private static void FloodFillRemoveBg(Bitmap bmp, int tol)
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
            if (c.A < 10 || ColorNear(c, bg, tol) || (c.R >= 242 && c.G >= 242 && c.B >= 242))
            {
                visited[x, y] = true;
                queue.Enqueue((y << 16) | x);
            }
        };

        for (int x = 0; x < w; x++) { tryPush(x, 0); tryPush(x, h - 1); }
        for (int y = 0; y < h; y++) { tryPush(0, y); tryPush(w - 1, y); }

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

if (-not ("InheritanceSheet2x2Splitter" -as [type])) {
    Add-Type -TypeDefinition $csSplitter -ReferencedAssemblies System.Drawing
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

function Has-ExistingRaw([string]$rawDir, [string]$id) {
    foreach ($ext in @(".png", ".jpg", ".jpeg")) {
        if (Test-Path -LiteralPath (Join-Path $rawDir ($id + $ext))) { return $true }
    }
    return $false
}

$sheetsFound = 0
$spritesWritten = 0
$spritesSkipped = 0

foreach ($entry in $map) {
    $src = Find-SheetFile $SheetsDir $entry.Sheet
    if ($null -eq $src) { continue }
    $sheetsFound++
    $ids = @($entry.TopLeft, $entry.TopRight, $entry.BottomLeft, $entry.BottomRight)
    $outPaths = New-Object string[] 4
    $skipFlags = New-Object bool[] 4

    for ($i = 0; $i -lt 4; $i++) {
        $id = $ids[$i]
        $exists = Has-ExistingRaw $RawDir $id
        if ($exists -and -not $OverwriteExisting) {
            $skipFlags[$i] = $true
            $spritesSkipped++
        } else {
            if ($OverwriteExisting) {
                foreach ($ext in @(".png", ".jpg", ".jpeg")) {
                    $old = Join-Path $RawDir ($id + $ext)
                    if (Test-Path -LiteralPath $old) { Remove-Item -Force -LiteralPath $old }
                }
            }
            $outPaths[$i] = Join-Path $RawDir ($id + ".png")
            $skipFlags[$i] = $false
            $spritesWritten++
        }
    }

    Write-Host "[SPLIT] $($entry.Sheet) ($(Split-Path -Leaf $src)) -> $($ids -join ', ')"
    [InheritanceSheet2x2Splitter]::SplitQuadrants($src, $outPaths, $skipFlags, $TrimEdgePx, $BgTolerance, 512)
}

Write-Output "SHEET_SPLIT_OK sheets_found=$sheetsFound sprites_written=$spritesWritten sprites_kept_existing=$spritesSkipped"

if (-not $SkipPostProcess -and ($sheetsFound -gt 0)) {
    Write-Host "[POST 1/2] Running Process-ArtTextures.ps1..."
    & powershell -NoProfile -ExecutionPolicy Bypass -File "C:\Inheritance\Tools\Process-ArtTextures.ps1"
    if ($LASTEXITCODE -ne 0) { throw "Process-ArtTextures.ps1 failed ($LASTEXITCODE)" }

    Write-Host "[POST 2/2] Running Stage-Mod175036.ps1 -IncludeGeneratedContent -SkipPackExport -SkipBuild..."
    & powershell -NoProfile -ExecutionPolicy Bypass -File "C:\Inheritance\Tools\Stage-Mod175036.ps1" -IncludeGeneratedContent -SkipPackExport -SkipBuild
    if ($LASTEXITCODE -ne 0) { throw "Stage-Mod175036.ps1 failed ($LASTEXITCODE)" }
}
