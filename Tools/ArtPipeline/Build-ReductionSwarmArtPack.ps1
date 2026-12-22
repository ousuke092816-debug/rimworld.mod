[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$SheetA,
    [Parameter(Mandatory=$true)][string]$SheetB,
    [Parameter(Mandatory=$true)][string]$SheetC,
    [Parameter(Mandatory=$true)][string]$SheetD,
    [Parameter(Mandatory=$true)][string]$NorthDir,
    [Parameter(Mandatory=$true)][string]$OutputDir,
    [ValidateRange(32,4096)][int]$Size = 512
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$names1 = @('Glider','Ingestor','MembraneShield','PressureSpitter')
$names2 = @('HardenedShell','Carrier','NodeCommander','GreatReductionBed')
$northNames = @($names1 + $names2[0..2])
$inputs = @($SheetA,$SheetB,$SheetC,$SheetD) + @($northNames | ForEach-Object { Join-Path $NorthDir ($_ + '_north.png') })
foreach ($p in $inputs) { if (-not (Test-Path -LiteralPath $p -PathType Leaf)) { throw "Input not found: $p" } }
if (Test-Path -LiteralPath $OutputDir) { throw "Output directory already exists: $OutputDir" }
$dest = [IO.Path]::GetFullPath($OutputDir)
foreach ($p in $inputs) { if ([IO.Path]::GetFullPath((Resolve-Path -LiteralPath $p).Path).StartsWith($dest + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Output directory contains an input.' } }
# Use an exclusively created staging directory; publish only after every image succeeds.
$parent = [IO.Path]::GetDirectoryName($dest)
if (-not [IO.Directory]::Exists($parent)) { throw "Output parent does not exist: $parent" }
$stage = Join-Path $parent ('.reduction-art-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($stage)
function Convert-Sprite([System.Drawing.Bitmap]$source, [System.Drawing.Rectangle]$rect, [string]$path, [double]$margin) {
    $w = $rect.Width; $h = $rect.Height
    $image = New-Object System.Drawing.Bitmap $w,$h,([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $g = [System.Drawing.Graphics]::FromImage($image)
        try { $g.DrawImage($source, (New-Object System.Drawing.Rectangle 0,0,$w,$h), $rect, [System.Drawing.GraphicsUnit]::Pixel) } finally { $g.Dispose() }
        # Only edge-connected pure white is background. Ivory and enclosed white remain intact.
        $seen = New-Object 'bool[]' ($w * $h)
        $queue = New-Object 'System.Collections.Generic.Queue[int]'
        for ($x=0; $x -lt $w; $x++) { $queue.Enqueue($x); $queue.Enqueue(($h-1)*$w+$x) }
        for ($y=0; $y -lt $h; $y++) { $queue.Enqueue($y*$w); $queue.Enqueue($y*$w+$w-1) }
        while ($queue.Count -gt 0) {
            $i = $queue.Dequeue(); if ($seen[$i]) { continue }; $seen[$i] = $true
            $x = $i % $w; $y = [int][Math]::Floor($i / $w); $c = $image.GetPixel($x,$y)
            if ($c.A -ne 0 -and -not ($c.R -eq 255 -and $c.G -eq 255 -and $c.B -eq 255)) { continue }
            $image.SetPixel($x,$y,[System.Drawing.Color]::Transparent)
            if ($x -gt 0) { $queue.Enqueue($i-1) }; if ($x -lt $w-1) { $queue.Enqueue($i+1) }
            if ($y -gt 0) { $queue.Enqueue($i-$w) }; if ($y -lt $h-1) { $queue.Enqueue($i+$w) }
        }
        $minX=$w; $minY=$h; $maxX=-1; $maxY=-1
        for ($y=0; $y -lt $h; $y++) { for ($x=0; $x -lt $w; $x++) {
            if ($image.GetPixel($x,$y).A -gt 0) { $minX=[Math]::Min($minX,$x); $maxX=[Math]::Max($maxX,$x); $minY=[Math]::Min($minY,$y); $maxY=[Math]::Max($maxY,$y) }
        } }
        if ($maxX -lt 0) { throw "Empty sprite: $path" }
        if ($minX -eq 0 -or $minY -eq 0 -or $maxX -eq $w-1 -or $maxY -eq $h-1) { throw "Sprite touches image or quadrant edge: $path" }
        $bw=$maxX-$minX+1; $bh=$maxY-$minY+1
        $scale=($Size*(1-2*$margin))/[Math]::Max($bw,$bh)
        $dw=[Math]::Max(1,[int][Math]::Floor($bw*$scale)); $dh=[Math]::Max(1,[int][Math]::Floor($bh*$scale))
        $result=New-Object System.Drawing.Bitmap $Size,$Size,([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try {
            $g=[System.Drawing.Graphics]::FromImage($result)
            try { $g.Clear([System.Drawing.Color]::Transparent); $g.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic; $g.PixelOffsetMode=[System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality; $g.DrawImage($image,(New-Object System.Drawing.Rectangle ([int](($Size-$dw)/2)),([int](($Size-$dh)/2)),$dw,$dh),(New-Object System.Drawing.Rectangle $minX,$minY,$bw,$bh),[System.Drawing.GraphicsUnit]::Pixel) } finally { $g.Dispose() }
            $result.Save($path,[System.Drawing.Imaging.ImageFormat]::Png)
        } finally { $result.Dispose() }
    } finally { $image.Dispose() }
}
try {
    $sheets=@($SheetA,$SheetB,$SheetC,$SheetD)
    for ($s=0; $s -lt 4; $s++) {
        $bitmap=New-Object System.Drawing.Bitmap (Resolve-Path -LiteralPath $sheets[$s]).Path
        try {
            if ($bitmap.Width -ne $bitmap.Height -or $bitmap.Width % 2 -ne 0) { throw "Sheet must be square with even dimensions: $($sheets[$s])" }
            $half=[int]($bitmap.Width/2); $names=if ($s % 2 -eq 0) { $names1 } else { $names2 }
            $direction=if ($s -lt 2) { 'south' } else { 'east' }
            $count=if ($s -eq 3) { 3 } else { 4 }
            for ($i=0; $i -lt $count; $i++) {
                $rect=New-Object System.Drawing.Rectangle (($i%2)*$half),([int][Math]::Floor($i/2)*$half),$half,$half
                Convert-Sprite $bitmap $rect (Join-Path $stage ($names[$i]+'_'+$direction+'.png')) 0.12
            }
        } finally { $bitmap.Dispose() }
    }
    foreach ($name in $northNames) {
        $bitmap=New-Object System.Drawing.Bitmap (Resolve-Path -LiteralPath (Join-Path $NorthDir ($name+'_north.png'))).Path
        try {
            if ($bitmap.Width -ne $bitmap.Height) { throw "North image must be square: $name" }
            $margin=if ($name -in @('Glider','Ingestor','PressureSpitter')) { 0.15 } else { 0.12 }
            Convert-Sprite $bitmap (New-Object System.Drawing.Rectangle 0,0,$bitmap.Width,$bitmap.Height) (Join-Path $stage ($name+'_north.png')) $margin
        } finally { $bitmap.Dispose() }
    }
    [IO.Directory]::Move($stage,$dest)
    Write-Output "Created 22 sprites in $dest"
} finally { if ([IO.Directory]::Exists($stage)) { [IO.Directory]::Delete($stage,$true) } }
