[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$work = Join-Path $root 'work\codex-terra-wave12'
[void][IO.Directory]::CreateDirectory($work)
$testDir = Join-Path $work ('526b-test-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($testDir)
$north = Join-Path $testDir 'north'
[void][IO.Directory]::CreateDirectory($north)
$names1 = @('Glider','Ingestor','MembraneShield','PressureSpitter')
$names2 = @('HardenedShell','Carrier','NodeCommander','GreatReductionBed')
$expected = @{}
$sheets = @()
function Color-For([int]$index) {
    return [System.Drawing.Color]::FromArgb(255, (40 + $index * 9), (60 + $index * 7), (80 + $index * 5))
}
function Paint-Sprite($graphics, [int]$x, [int]$y, $color) {
    $brush = New-Object System.Drawing.SolidBrush $color
    try { $graphics.FillRectangle($brush, $x + 8, $y + 8, 16, 16) } finally { $brush.Dispose() }
}
for ($s = 0; $s -lt 4; $s++) {
    $bitmap = New-Object System.Drawing.Bitmap 64,64,([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        try {
            $graphics.Clear([System.Drawing.Color]::Transparent)
            $names = if ($s % 2 -eq 0) { $names1 } else { $names2 }
            $direction = if ($s -lt 2) { 'south' } else { 'east' }
            for ($i = 0; $i -lt 4; $i++) {
                $color = Color-For ($s * 4 + $i)
                Paint-Sprite $graphics (($i % 2) * 32) ([int][Math]::Floor($i / 2) * 32) $color
                if ($s -ne 3 -or $i -lt 3) { $expected[$names[$i] + '_' + $direction + '.png'] = $color }
            }
        } finally { $graphics.Dispose() }
        $path = Join-Path $testDir ('sheet' + $s + '.png')
        $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
        $sheets += $path
    } finally { $bitmap.Dispose() }
}
$northNames = @($names1 + $names2[0..2])
for ($i = 0; $i -lt $northNames.Count; $i++) {
    $color = Color-For (16 + $i)
    $bitmap = New-Object System.Drawing.Bitmap 32,32,([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    try {
        $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
        try { $graphics.Clear([System.Drawing.Color]::Transparent); Paint-Sprite $graphics 0 0 $color } finally { $graphics.Dispose() }
        $file = $northNames[$i] + '_north.png'
        $bitmap.Save((Join-Path $north $file), [System.Drawing.Imaging.ImageFormat]::Png)
        $expected[$file] = $color
    } finally { $bitmap.Dispose() }
}
$output = Join-Path $testDir 'output'
& (Join-Path $PSScriptRoot 'Build-ReductionSwarmArtPack.ps1') -SheetA $sheets[0] -SheetB $sheets[1] -SheetC $sheets[2] -SheetD $sheets[3] -NorthDir $north -OutputDir $output -Size 64
$files = @(Get-ChildItem -LiteralPath $output -File)
if ($files.Count -ne 22 -or $expected.Count -ne 22) { throw "Expected 22 files; got $($files.Count)." }
foreach ($file in $files) {
    if (-not $expected.ContainsKey($file.Name)) { throw "Unexpected file: $($file.Name)" }
    $bitmap = New-Object System.Drawing.Bitmap $file.FullName
    try {
        if ($bitmap.Width -ne 64 -or $bitmap.Height -ne 64) { throw "Incorrect dimensions: $($file.Name)" }
        foreach ($point in @(@(0,0),@(63,0),@(0,63),@(63,63))) {
            if ($bitmap.GetPixel($point[0],$point[1]).A -ne 0) { throw "Background is not transparent: $($file.Name)" }
        }
        $actual = $bitmap.GetPixel(32,32); $color = $expected[$file.Name]
        if ($actual.A -ne 255 -or $actual.R -ne $color.R -or $actual.G -ne $color.G -or $actual.B -ne $color.B) { throw "Sprite mapping or opacity mismatch: $($file.Name)" }
    } finally { $bitmap.Dispose() }
}
Write-Output "PASS: 22 expected PNG files; 64x64; transparent corners; opaque color and quadrant/direction mapping. Fixtures: $testDir"
