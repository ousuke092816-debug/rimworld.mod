<#
.SYNOPSIS
  Build 16 three-view hair sprites from S1-S4, E1-E4 and N1-N4 PNG sheets.
.DESCRIPTION
  Supply -InputDir containing S1.png through N4.png and an explicit, empty
  -OutputDir. Outputs Textures/Things/Pawn/Humanlike/Hairs and Defs/HairDefs.
  Border-connected pure white becomes transparent; enclosed white is retained.
  Each style uses one scale for all views, fitting within 224x224, horizontally
  centered and bottom-aligned at y=240. Review artwork and alignment in game.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$InputDir,
    [Parameter(Mandatory=$true)][string]$OutputDir
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$compiler = New-Object System.CodeDom.Compiler.CompilerParameters
$compiler.CompilerOptions = '/langversion:5 /warnaserror+'
[void]$compiler.ReferencedAssemblies.Add('System.dll')
[void]$compiler.ReferencedAssemblies.Add('System.Drawing.dll')
Add-Type -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

public static class SixHairPixels
{
    public static Bitmap Extract(Bitmap sheet, int quadrant)
    {
        int ox = (quadrant % 2) * 512, oy = (quadrant / 2) * 512;
        Bitmap b = new Bitmap(512, 512, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(sheet, new Rectangle(0, 0, 512, 512), ox, oy, 512, 512, GraphicsUnit.Pixel);
        }
        bool[] seen = new bool[512 * 512];
        Queue<int> q = new Queue<int>();
        for (int i = 0; i < 512; i++) { Add(b, seen, q, i, 0); Add(b, seen, q, i, 511); Add(b, seen, q, 0, i); Add(b, seen, q, 511, i); }
        while (q.Count > 0)
        {
            int p = q.Dequeue(), x = p % 512, y = p / 512;
            b.SetPixel(x, y, Color.Transparent);
            if (x > 0) Add(b, seen, q, x - 1, y);
            if (x < 511) Add(b, seen, q, x + 1, y);
            if (y > 0) Add(b, seen, q, x, y - 1);
            if (y < 511) Add(b, seen, q, x, y + 1);
        }
        return b;
    }
    private static void Add(Bitmap b, bool[] seen, Queue<int> q, int x, int y)
    {
        int p = y * 512 + x;
        if (seen[p]) return;
        Color c = b.GetPixel(x, y);
        if (c.A == 0 || (c.R == 255 && c.G == 255 && c.B == 255)) { seen[p] = true; q.Enqueue(p); }
    }
    public static Rectangle Bounds(Bitmap b)
    {
        int l = 512, t = 512, r = -1, d = -1;
        for (int y = 0; y < 512; y++) for (int x = 0; x < 512; x++)
            if (b.GetPixel(x, y).A != 0) { l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); d = Math.Max(d, y); }
        if (r < 0) throw new InvalidOperationException("Empty quadrant.");
        if (l == 0 || t == 0 || r == 511 || d == 511) throw new InvalidOperationException("Artwork touches a quadrant edge.");
        return Rectangle.FromLTRB(l, t, r + 1, d + 1);
    }
    public static void Save(Bitmap b, Rectangle bounds, double scale, string path)
    {
        int w = Math.Max(1, (int)Math.Round(bounds.Width * scale));
        int h = Math.Max(1, (int)Math.Round(bounds.Height * scale));
        using (Bitmap output = new Bitmap(256, 256, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(output))
        {
            g.Clear(Color.Transparent);
            g.CompositingMode = CompositingMode.SourceCopy;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(b, new Rectangle((256 - w) / 2, 240 - h, w, h), bounds, GraphicsUnit.Pixel);
            output.Save(path, ImageFormat.Png);
        }
    }
}
'@ -CompilerParameters $compiler

$inputPath = (Resolve-Path -LiteralPath $InputDir).ProviderPath
$outPath = [IO.Path]::GetFullPath($OutputDir)
if (Test-Path -LiteralPath $outPath) {
    if (-not (Test-Path -LiteralPath $outPath -PathType Container)) { throw 'OutputDir must be a directory.' }
    if (@(Get-ChildItem -LiteralPath $outPath -Force).Count -ne 0) { throw 'OutputDir must be empty.' }
}
if ($outPath.TrimEnd('\') -ieq $inputPath.TrimEnd('\')) { throw 'InputDir and OutputDir must differ.' }
$sheets = @{}
try {
    foreach ($prefix in @('S','E','N')) {
        foreach ($n in 1..4) {
            $name = "$prefix$n"
            $path = Join-Path $inputPath "$name.png"
            $img = [Drawing.Bitmap]::new($path)
            $sheets[$name] = $img
            if ($img.Width -ne 1024 -or $img.Height -ne 1024 -or $img.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Png.Guid) { throw "Invalid 1024x1024 PNG: $path" }
        }
    }
    $sprites = @{}
    for ($id = 1; $id -le 16; $id++) {
        $group = [int][Math]::Floor(($id - 1) / 4) + 1
        $quad = ($id - 1) % 4
        foreach ($prefix in @('S','E','N')) {
            $key = '{0:D2}{1}' -f $id,$prefix
            $sprite = [SixHairPixels]::Extract($sheets["$prefix$group"], $quad)
            $sprites[$key] = $sprite
            try { [void][SixHairPixels]::Bounds($sprite) } catch { throw "Invalid quadrant $prefix$group / H$('{0:D2}' -f $id): $_" }
        }
    }
    $texDir = Join-Path $outPath 'Textures\Things\Pawn\Humanlike\Hairs'
    $defDir = Join-Path $outPath 'Defs\HairDefs'
    [void](New-Item -ItemType Directory -Force -Path $texDir,$defDir)
    $settings = New-Object System.Xml.XmlWriterSettings
    $settings.Indent = $true
    $settings.Encoding = New-Object System.Text.UTF8Encoding($false)
    $writer = [System.Xml.XmlWriter]::Create((Join-Path $defDir 'INH_Hairs.xml'), $settings)
    try {
        $writer.WriteStartDocument(); $writer.WriteStartElement('Defs')
        for ($id = 1; $id -le 16; $id++) {
            $max = 0
            foreach ($prefix in @('S','E','N')) {
                $b = [SixHairPixels]::Bounds($sprites[('{0:D2}{1}' -f $id,$prefix)])
                $max = [Math]::Max($max, [Math]::Max($b.Width, $b.Height))
            }
            $scale = 224.0 / $max
            $base = 'INH_Hair_H{0:D2}' -f $id
            foreach ($view in @(@('S','south'),@('E','east'),@('N','north'))) {
                $sprite = $sprites[('{0:D2}{1}' -f $id,$view[0])]
                [SixHairPixels]::Save($sprite, [SixHairPixels]::Bounds($sprite), $scale, (Join-Path $texDir ($base + '_' + $view[1] + '.png')))
            }
            $writer.WriteStartElement('HairDef')
            $writer.WriteElementString('defName', $base)
            $writer.WriteElementString('label', ('hair H{0:D2}' -f $id))
            $writer.WriteElementString('texPath', ('Things/Pawn/Humanlike/Hairs/' + $base))
            $writer.WriteStartElement('hairTags'); $writer.WriteElementString('li', 'Urban'); $writer.WriteEndElement()
            $writer.WriteEndElement()
        }
        $writer.WriteEndElement(); $writer.WriteEndDocument()
    } finally { $writer.Dispose() }
    Write-Host "Created 48 PNGs and 16 HairDefs in $outPath"
} finally {
    if ($sprites) { foreach ($item in $sprites.Values) { $item.Dispose() } }
    foreach ($item in $sheets.Values) { $item.Dispose() }
}
