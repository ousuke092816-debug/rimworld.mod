$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$stage = Join-Path $root 'work\staging-mods-175036'
$textureRoot = Join-Path $stage 'Inheritance.Core\Textures\Inheritance'
$report = Join-Path $root 'work\codex-sprint-20261216-wave6\275a-CustomPngQualityAudit.md'
if (Test-Path -LiteralPath $report) { throw "Report already exists: $report" }
Add-Type -AssemblyName System.Drawing
$source = @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

public sealed class Wave6PngResult {
    public int Width, Height, BitDepth, ColorType;
    public string PixelFormat, Hash;
    public long Transparent, Partial, Opaque, CornerWhite, CornerPixels;
    public double CenterX, CenterY, OffsetX, OffsetY, OffsetDistance;
    public bool HasCenter;
}
public static class Wave6PngAudit {
    public static Wave6PngResult Inspect(string path) {
        byte[] bytes;
        using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read)) {
            if (fs.Length > Int32.MaxValue) throw new InvalidDataException("PNG too large");
            bytes = new byte[(int)fs.Length];
            int read = 0;
            while (read < bytes.Length) { int n = fs.Read(bytes, read, bytes.Length - read); if (n == 0) throw new EndOfStreamException(); read += n; }
        }
        byte[] sig = new byte[] {137,80,78,71,13,10,26,10};
        if (bytes.Length < 33) throw new InvalidDataException("Short PNG");
        for (int i = 0; i < sig.Length; i++) if (bytes[i] != sig[i]) throw new InvalidDataException("Not PNG");
        if (bytes[12] != 73 || bytes[13] != 72 || bytes[14] != 68 || bytes[15] != 82) throw new InvalidDataException("Missing IHDR");
        Wave6PngResult r = new Wave6PngResult();
        r.BitDepth = bytes[24]; r.ColorType = bytes[25];
        using (SHA256 sha = SHA256.Create()) r.Hash = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
        using (MemoryStream ms = new MemoryStream(bytes, false))
        using (Bitmap bmp = new Bitmap(ms)) {
            r.Width = bmp.Width; r.Height = bmp.Height; r.PixelFormat = bmp.PixelFormat.ToString();
            int cx = Math.Max(1, (int)Math.Ceiling(r.Width * 0.1));
            int cy = Math.Max(1, (int)Math.Ceiling(r.Height * 0.1));
            double mass = 0, sumX = 0, sumY = 0;
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, r.Width, r.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try {
                byte[] row = new byte[checked(r.Width * 4)];
                for (int y = 0; y < r.Height; y++) {
                    Marshal.Copy(IntPtr.Add(data.Scan0, checked(y * data.Stride)), row, 0, row.Length);
                    for (int x = 0; x < r.Width; x++) {
                        int i = x * 4; int a = row[i + 3];
                        if (a == 0) r.Transparent++; else if (a == 255) r.Opaque++; else r.Partial++;
                        mass += a; sumX += (double)a * x; sumY += (double)a * y;
                        if ((x < cx || x >= r.Width - cx) && (y < cy || y >= r.Height - cy)) {
                            r.CornerPixels++;
                            if (a > 0 && row[i] >= 240 && row[i + 1] >= 240 && row[i + 2] >= 240) r.CornerWhite++;
                        }
                    }
                }
            } finally { bmp.UnlockBits(data); }
            if (mass > 0) {
                r.HasCenter = true; r.CenterX = sumX / mass; r.CenterY = sumY / mass;
                r.OffsetX = (r.CenterX - (r.Width - 1) / 2.0) / r.Width * 100.0;
                r.OffsetY = (r.CenterY - (r.Height - 1) / 2.0) / r.Height * 100.0;
                r.OffsetDistance = Math.Sqrt(r.OffsetX * r.OffsetX + r.OffsetY * r.OffsetY);
            }
        }
        return r;
    }
}
'@
$compiler = New-Object System.CodeDom.Compiler.CompilerParameters
$compiler.CompilerOptions = '/langversion:5 /warnaserror+'
[void]$compiler.ReferencedAssemblies.Add('System.dll')
[void]$compiler.ReferencedAssemblies.Add('System.Drawing.dll')
Add-Type -TypeDefinition $source -CompilerParameters $compiler
$files = @(foreach ($group in @('Species','Things')) {
    Get-ChildItem -LiteralPath (Join-Path $textureRoot $group) -Filter '*.png' -File -Recurse
})
$files = @($files | Sort-Object FullName)
if ($files.Count -ne 132) { throw "Expected 132 Species/Things PNGs, found $($files.Count)" }
$results = @(
    foreach ($file in $files) {
        $r = [Wave6PngAudit]::Inspect($file.FullName)
        $after = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
        if ($after -ne $r.Hash) { throw "Input changed during audit: $($file.FullName)" }
        [pscustomobject]@{ Path = $file.FullName.Substring($textureRoot.Length + 1).Replace('\','/'); Data = $r }
    }
)
$culture = [System.Globalization.CultureInfo]::InvariantCulture
function F([double]$value) { return $value.ToString('F2', $culture) }
$totalTransparent = @($results | Where-Object { $_.Data.Transparent -eq ([long]$_.Data.Width * $_.Data.Height) }).Count
$totalOpaque = @($results | Where-Object { $_.Data.Opaque -eq ([long]$_.Data.Width * $_.Data.Height) }).Count
$rgba = @($results | Where-Object { $_.Data.BitDepth -eq 8 -and $_.Data.ColorType -eq 6 }).Count
$white = @($results | Where-Object { $_.Data.CornerWhite -gt 0 }).Count
$sb = New-Object System.Text.StringBuilder
[void]$sb.AppendLine('# Wave 6 Batch 275a: Custom PNG quality audit')
[void]$sb.AppendLine('')
[void]$sb.AppendLine(('UTC: {0}; input: `work/staging-mods-175036/Inheritance.Core/Textures/Inheritance/`; images: {1}.' -f [DateTime]::UtcNow.ToString('yyyy-MM-dd HH:mm:ss'), $results.Count))
[void]$sb.AppendLine('Scope: all 72 Species and 60 Things PNGs. The other 11 staged PNGs (8 UI and 3 About previews) are outside this 132-image scope; their visual quality is not assessed.')
[void]$sb.AppendLine('')
[void]$sb.AppendLine('## Metrics and limits')
[void]$sb.AppendLine('- RGBA32 means PNG IHDR bit depth 8, color type 6 (four 8-bit channels), independently of the System.Drawing decoded pixel format shown. Other alpha-capable PNG encodings are not RGBA32 by this definition.')
[void]$sb.AppendLine('- Transparent / partial / opaque percentages count pixels with alpha 0 / 1–254 / 255 respectively. All-transparent and all-opaque are review candidates, not automatic defects; an opaque background may be intentional.')
[void]$sb.AppendLine('- Corner white is the percentage of all pixels in the union of the four corner rectangles with RGB channels each >= 240 and alpha > 0. Each rectangle is ceil(10% width) × ceil(10% height). This is a color heuristic, not proof of a fringe; opaque white artwork and antialiased pixels can be counted, while darker fringes can be missed.')
[void]$sb.AppendLine('- Center is the alpha-weighted centroid of pixel indices; offset X/Y = (centroid - image center) / width or height × 100. Positive X is right, positive Y down; distance is sqrt(X²+Y²) in percentage-point units. Fully transparent images have no centroid. Asymmetric art, multi-view sheets and intentional composition can naturally be off-center.')
[void]$sb.AppendLine('- SHA-256 is calculated from the original PNG file bytes and rechecked against the source immediately after analysis. Measurements are automated candidates, not visual or in-game acceptance. No XML or DLC input is consumed.')
[void]$sb.AppendLine('')
[void]$sb.AppendLine(('Summary: RGBA32 {0}/132; other PNG formats {1}; all transparent {2}; all opaque {3}; corner white > 0 {4}.' -f $rgba, (132-$rgba), $totalTransparent, $totalOpaque, $white))
[void]$sb.AppendLine('')
[void]$sb.AppendLine('| Image (relative to input) | Size | IHDR depth/type | Decoded format | RGBA32 | Transparent % | Partial % | Opaque % | Corner white % (n/N) | Offset X % | Offset Y % | Distance | SHA-256 |')
[void]$sb.AppendLine('|---|---:|---:|---|---|---:|---:|---:|---:|---:|---:|---:|---|')
foreach ($item in $results) {
    $r = $item.Data; $pixels = [double]$r.Width * $r.Height
    $offsetX = 'n/a'; $offsetY = 'n/a'; $distance = 'n/a'
    if ($r.HasCenter) { $offsetX = F $r.OffsetX; $offsetY = F $r.OffsetY; $distance = F $r.OffsetDistance }
    $yes = if ($r.BitDepth -eq 8 -and $r.ColorType -eq 6) { 'yes' } else { 'no' }
    [void]$sb.AppendLine(('| `{0}` | {1}×{2} | {3}/{4} | {5} | {6} | {7} | {8} | {9} | {10} ({11}/{12}) | {13} | {14} | {15} | `{16}` |' -f $item.Path, $r.Width, $r.Height, $r.BitDepth, $r.ColorType, $r.PixelFormat, $yes, (F (100*$r.Transparent/$pixels)), (F (100*$r.Partial/$pixels)), (F (100*$r.Opaque/$pixels)), (F (100*$r.CornerWhite/$r.CornerPixels)), $r.CornerWhite, $r.CornerPixels, $offsetX, $offsetY, $distance, $r.Hash))
}
[System.IO.File]::WriteAllText($report, $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
Write-Output ("Wrote {0}; RGBA32={1}; all transparent={2}; all opaque={3}; corner white > 0={4}" -f $report, $rgba, $totalTransparent, $totalOpaque, $white)
