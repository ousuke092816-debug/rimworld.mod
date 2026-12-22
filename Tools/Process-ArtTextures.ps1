[CmdletBinding()]
param(
    [string]$CsvPath = "",
    [string]$RawDir = "C:\Inheritance\Art\Raw",
    [string]$OutDir = "C:\Inheritance\Art\Processed",
    [int]$Size = 256,
    [switch]$AutoRemoveSolidBg = $true,
    [int]$BgTolerance = 26
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

if ([string]::IsNullOrWhiteSpace($CsvPath)) {
    $candidates = @(
        "C:\Inheritance\Docs\ArtDirection\Inheritance_Prompts_132.csv",
        (Join-Path $env:USERPROFILE "Downloads\Inheritance_Prompts_132.csv")
    )
    foreach ($c in $candidates) {
        if (Test-Path -LiteralPath $c) { $CsvPath = $c; break }
    }
}

if ([string]::IsNullOrWhiteSpace($CsvPath) -or -not (Test-Path -LiteralPath $CsvPath)) {
    throw "CSV not found. Copy Inheritance_Prompts_132.csv to C:\Inheritance\Docs\ArtDirection\ or pass -CsvPath."
}

New-Item -ItemType Directory -Force -Path $RawDir | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $OutDir "Textures") | Out-Null

# Load CSV as UTF-8
$rows = Import-Csv -LiteralPath $CsvPath -Encoding UTF8

# Map Japanese category to deterministic RimWorld folder
function Get-TargetRelativePath([object]$row) {
    if (-not [string]::IsNullOrWhiteSpace($row.TexturePath)) {
        return ($row.TexturePath.Trim() -replace '\\', '/')
    }
    $cat = switch ($row.区分) {
        "建築"   { "Architecture" }
        "武器"   { "Weapon" }
        "衣服"   { "Apparel" }
        "交易品" { "TradeGood" }
        default  { "Misc" }
    }
    $culture = $row.文化.Trim()
    $defName = $row.DefName.Trim()
    return "Inheritance/Things/$culture/$cat/$defName"
}

function Find-RawImage([string]$dir, [string]$id) {
    $exts = @(".png", ".jpg", ".jpeg", ".bmp")
    foreach ($ext in $exts) {
        $exact = Join-Path $dir ($id + $ext)
        if (Test-Path -LiteralPath $exact) { return $exact }
    }
    # Fallback: match files starting with ID followed by separator (e.g. M1-MBS_v2.png)
    $all = Get-ChildItem -LiteralPath $dir -File -ErrorAction SilentlyContinue |
        Where-Object { $_.BaseName -match ("^" + [regex]::Escape($id) + "($|[_ -])") -and ($exts -contains $_.Extension.ToLowerInvariant()) } |
        Sort-Object LastWriteTime -Descending |
        Select-Object -First 1
    if ($null -ne $all) { return $all.FullName }
    return $null
}

# C# helper compiled in-memory for fast flood-fill background removal & crisp square resize
$csHelper = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class InheritanceArtProcessor
{
    public static void ProcessImage(string srcPath, string dstPath, int targetSize, bool autoRemoveSolidBg, int tolerance)
    {
        using (var srcImg = Image.FromFile(srcPath))
        using (var srcBmp = new Bitmap(srcImg.Width, srcImg.Height, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(srcBmp))
            {
                g.DrawImage(srcImg, 0, 0, srcImg.Width, srcImg.Height);
            }

            if (autoRemoveSolidBg && !HasCornerTransparency(srcBmp))
            {
                FloodFillRemoveBackground(srcBmp, tolerance);
            }

            // Center-fit into square canvas preserving aspect ratio
            int side = Math.Max(srcBmp.Width, srcBmp.Height);
            using (var sq = new Bitmap(side, side, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(sq))
                {
                    g.Clear(Color.Transparent);
                    int ox = (side - srcBmp.Width) / 2;
                    int oy = (side - srcBmp.Height) / 2;
                    g.DrawImage(srcBmp, ox, oy, srcBmp.Width, srcBmp.Height);
                }

                using (var dst = new Bitmap(targetSize, targetSize, PixelFormat.Format32bppArgb))
                {
                    using (var g = Graphics.FromImage(dst))
                    {
                        g.Clear(Color.Transparent);
                        g.CompositingQuality = CompositingQuality.HighQuality;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        using (var ia = new ImageAttributes())
                        {
                            ia.SetWrapMode(WrapMode.TileFlipXY);
                            g.DrawImage(sq, new Rectangle(0, 0, targetSize, targetSize), 0, 0, side, side, GraphicsUnit.Pixel, ia);
                        }
                    }
                    dst.Save(dstPath, ImageFormat.Png);
                }
            }
        }
    }

    private static bool HasCornerTransparency(Bitmap bmp)
    {
        int w = bmp.Width;
        int h = bmp.Height;
        int transparentCorners = 0;
        if (bmp.GetPixel(0, 0).A < 200) transparentCorners++;
        if (bmp.GetPixel(w - 1, 0).A < 200) transparentCorners++;
        if (bmp.GetPixel(0, h - 1).A < 200) transparentCorners++;
        if (bmp.GetPixel(w - 1, h - 1).A < 200) transparentCorners++;
        return transparentCorners >= 2;
    }

    private static void FloodFillRemoveBackground(Bitmap bmp, int tol)
    {
        int w = bmp.Width;
        int h = bmp.Height;
        var visited = new bool[w * h];
        var seeds = new Point[] {
            new Point(0, 0), new Point(w - 1, 0),
            new Point(0, h - 1), new Point(w - 1, h - 1)
        };

        var rect = new Rectangle(0, 0, w, h);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        try
        {
            int bytes = Math.Abs(data.Stride) * h;
            byte[] buf = new byte[bytes];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buf, 0, bytes);
            int stride = data.Stride;

            var q = new Queue<int>();
            foreach (var s in seeds)
            {
                int idx = s.Y * stride + s.X * 4;
                byte sb = buf[idx], sg = buf[idx + 1], sr = buf[idx + 2], sa = buf[idx + 3];
                if (sa < 200) continue;
                int p = s.Y * w + s.X;
                if (visited[p]) continue;
                visited[p] = true;
                q.Enqueue(p);

                while (q.Count > 0)
                {
                    int cur = q.Dequeue();
                    int cx = cur % w;
                    int cy = cur / w;
                    int cidx = cy * stride + cx * 4;
                    buf[cidx + 3] = 0;

                    int[] nx = new int[] { cx - 1, cx + 1, cx, cx };
                    int[] ny = new int[] { cy, cy, cy - 1, cy + 1 };
                    for (int k = 0; k < 4; k++)
                    {
                        int x2 = nx[k], y2 = ny[k];
                        if (x2 < 0 || x2 >= w || y2 < 0 || y2 >= h) continue;
                        int p2 = y2 * w + x2;
                        if (visited[p2]) continue;
                        int i2 = y2 * stride + x2 * 4;
                        int db = Math.Abs(buf[i2] - sb);
                        int dg = Math.Abs(buf[i2 + 1] - sg);
                        int dr = Math.Abs(buf[i2 + 2] - sr);
                        if (db <= tol && dg <= tol && dr <= tol)
                        {
                            visited[p2] = true;
                            q.Enqueue(p2);
                        }
                    }
                }
            }
            System.Runtime.InteropServices.Marshal.Copy(buf, 0, data.Scan0, bytes);
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }
}
"@

if (-not ("InheritanceArtProcessor" -as [type])) {
    Add-Type -TypeDefinition $csHelper -ReferencedAssemblies System.Drawing
}

$processed = New-Object System.Collections.Generic.List[object]
$missing = New-Object System.Collections.Generic.List[object]
$manifest = New-Object System.Collections.Generic.List[object]

foreach ($row in $rows) {
    $id = $row.ID.Trim()
    $relNoExt = Get-TargetRelativePath $row
    $relPng = "Textures/" + $relNoExt + ".png"
    $dstPath = Join-Path $OutDir ($relPng -replace '/', '\')
    $rawFile = Find-RawImage $RawDir $id

    $status = "Missing"
    if ($null -ne $rawFile) {
        $dstParent = Split-Path -Parent $dstPath
        New-Item -ItemType Directory -Force -Path $dstParent | Out-Null
        [InheritanceArtProcessor]::ProcessImage($rawFile, $dstPath, $Size, [bool]$AutoRemoveSolidBg, $BgTolerance)
        $status = "Processed"
        $processed.Add([pscustomobject]@{
            ID = $id
            Category = $row.区分
            Culture = $row.文化
            Species = $row.種族
            Name = $row.名称
            DefName = $row.DefName
            RelPng = $relPng
            RawFile = (Split-Path -Leaf $rawFile)
        })
    } else {
        $missing.Add([pscustomobject]@{
            ID = $id
            Category = $row.区分
            Culture = $row.文化
            Name = $row.名称
            DefName = $row.DefName
            ExpectedRaw = "$id.png"
        })
    }

    $manifest.Add([pscustomobject]@{
        ID = $id
        Category = $row.区分
        Culture = $row.文化
        Name = $row.名称
        DefName = $row.DefName
        TexPath = $relNoExt
        Status = $status
    })
}

# Save JSON manifest
$manifestPath = Join-Path $OutDir "TextureManifest.json"
$manifest | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $manifestPath -Encoding UTF8

# Build QA_Preview.html (PDF Page 15 protocol: 128px / 64px / 32px + Head+Body overlay)
$doneCount = $processed.Count
$totalCount = $rows.Count
$pct = if ($totalCount -gt 0) { [math]::Round(($doneCount * 100.0) / $totalCount, 1) } else { 0 }

$sb = New-Object System.Text.StringBuilder
[void]$sb.AppendLine('<!DOCTYPE html><html lang="ja"><head><meta charset="utf-8"><title>Inheritance Art QA Preview</title>')
[void]$sb.AppendLine('<style>body{font-family:sans-serif;background:#1e2124;color:#eee;margin:20px} .stat{background:#2b3036;padding:12px 16px;border-radius:8px;margin-bottom:20px} .grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(320px,1fr));gap:14px} .card{background:#2b3036;border:1px solid #3f464f;border-radius:8px;padding:12px} .meta{font-size:12px;color:#bbb;margin-bottom:8px} .sizes{display:flex;align-items:flex-end;gap:10px;padding:10px;border-radius:6px;background:repeating-conic-gradient(#5b684f 0% 25%,#4e5a44 0% 50%) 50%/16px 16px} .sizes img{image-rendering:auto;border:1px solid rgba(255,255,255,0.2)} .overlay{position:relative;width:128px;height:128px;background:#55624a;border-radius:6px} .overlay img{position:absolute;left:0;top:0;width:128px;height:128px} .missing{font-size:12px;color:#ccc;columns:4} h2{margin-top:28px;border-bottom:1px solid #444;padding-bottom:6px}</style></head><body>')
[void]$sb.AppendLine("<h1>継承圏 アートQAプレビュー ($doneCount / $totalCount 枚・$pct%)</h1>")
[void]$sb.AppendLine("<div class='stat'>入力フォルダ: <code>$RawDir</code> ／ 出力サイズ: <code>${Size}x${Size}px PNG</code> ／ 背景自動透過: <code>$AutoRemoveSolidBg</code></div>")

# Head + Body Alignment Overlay section
$procMap = @{}
foreach ($p in $processed) { $procMap[$p.ID] = $p.RelPng }
$overlayPairs = @()
foreach ($m in @("M1","M2","M3","M4","M5","M6")) {
    foreach ($g in @("M","F")) {
        foreach ($d in @("S","E","N")) {
            $bid = "$m-${g}B$d"
            $hid = "$m-${g}H$d"
            if ($procMap.ContainsKey($bid) -and $procMap.ContainsKey($hid)) {
                $overlayPairs += [pscustomobject]@{ Label = "$m $g ($d)"; Body = $procMap[$bid]; Head = $procMap[$hid] }
            }
        }
    }
}
if ($overlayPairs.Count -gt 0) {
    [void]$sb.AppendLine("<h2>頭＋胴 合成ズレ確認（QA手順2）</h2><div class='grid'>")
    foreach ($op in $overlayPairs) {
        [void]$sb.AppendLine("<div class='card'><div class='meta'><b>$($op.Label)</b></div><div class='overlay'><img src='$($op.Body)'><img src='$($op.Head)' style='top:-20px'></div></div>")
    }
    [void]$sb.AppendLine("</div>")
}

[void]$sb.AppendLine("<h2>処理済みアセット（128px / 64px / 32px シルエット確認）</h2><div class='grid'>")
foreach ($p in $processed) {
    [void]$sb.AppendLine("<div class='card'><div class='meta'><b>$($p.ID)</b> [$($p.Category)] $($p.Species) - $($p.Name)<br><code>$($p.RelPng)</code></div><div class='sizes'><img src='$($p.RelPng)' width='128' height='128' title='128px'><img src='$($p.RelPng)' width='64' height='64' title='64px'><img src='$($p.RelPng)' width='32' height='32' title='32px'></div></div>")
}
[void]$sb.AppendLine("</div>")

[void]$sb.AppendLine("<h2>未作成リスト（残り $($missing.Count) 枚）</h2><div class='missing'>")
foreach ($m in $missing) {
    [void]$sb.AppendLine("<div><code>$($m.ExpectedRaw)</code> ($($m.Name))</div>")
}
[void]$sb.AppendLine("</div></body></html>")

$previewPath = Join-Path $OutDir "QA_Preview.html"
$sb.ToString() | Set-Content -LiteralPath $previewPath -Encoding UTF8

Write-Output "ART_PROCESS_OK processed=$doneCount missing=$($missing.Count) total=$totalCount"
Write-Output "MANIFEST=$manifestPath"
Write-Output "PREVIEW=$previewPath"
