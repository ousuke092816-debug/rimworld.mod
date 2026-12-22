[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Join-Path ([IO.Path]::GetTempPath()) ('six-hair-test-' + [Guid]::NewGuid().ToString('N'))
$inputDir = Join-Path $root 'input'
$outputDir = Join-Path $root 'output'
$builder = Join-Path $PSScriptRoot 'Build-SixSpeciesHairPack.ps1'
$colors = @([Drawing.Color]::Red, [Drawing.Color]::Lime, [Drawing.Color]::Blue, [Drawing.Color]::Yellow)
try {
    [void](New-Item -ItemType Directory -Path $inputDir)
    foreach ($prefix in @('S','E','N')) {
        foreach ($group in 1..4) {
            $sheet = New-Object Drawing.Bitmap 1024,1024
            $graphics = [Drawing.Graphics]::FromImage($sheet)
            try {
                $graphics.Clear([Drawing.Color]::White)
                for ($q = 0; $q -lt 4; $q++) {
                    $brush = New-Object Drawing.SolidBrush $colors[$q]
                    try { $graphics.FillRectangle($brush, (($q % 2) * 512 + 156), ([Math]::Floor($q / 2) * 512 + 156), 200, 200) }
                    finally { $brush.Dispose() }
                }
                $sheet.Save((Join-Path $inputDir ("$prefix$group.png")), [Drawing.Imaging.ImageFormat]::Png)
            } finally { $graphics.Dispose(); $sheet.Dispose() }
        }
    }
    & $builder -InputDir $inputDir -OutputDir $outputDir
    $texDir = Join-Path $outputDir 'Textures\Things\Pawn\Humanlike\Hairs'
    $files = @(Get-ChildItem -LiteralPath $texDir -Filter '*.png' -File)
    if ($files.Count -ne 48) { throw "Expected 48 PNGs, got $($files.Count)." }
    for ($id = 1; $id -le 16; $id++) {
        $expected = $colors[($id - 1) % 4]
        foreach ($view in @('south','east','north')) {
            $path = Join-Path $texDir ('INH_Hair_H{0:D2}_{1}.png' -f $id,$view)
            $image = [Drawing.Bitmap]::FromFile($path)
            try {
                if ($image.Width -ne 256 -or $image.Height -ne 256) { throw "Wrong dimensions: $path" }
                if ($image.GetPixel(0,0).A -ne 0) { throw "Missing transparency: $path" }
                $pixel = $image.GetPixel(128,128)
                if ($pixel.A -ne 255 -or $pixel.R -ne $expected.R -or $pixel.G -ne $expected.G -or $pixel.B -ne $expected.B) { throw "Wrong quadrant color: $path" }
            } finally { $image.Dispose() }
        }
    }
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create((Join-Path $outputDir 'Defs\HairDefs\INH_Hairs.xml'), $settings)
    try {
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        $doc.Load($reader)
    } finally { $reader.Dispose() }
    if ($doc.DocumentElement.Name -ne 'Defs' -or $doc.SelectNodes('/Defs/HairDef').Count -ne 16) { throw 'Unexpected HairDef XML structure.' }
    for ($id = 1; $id -le 16; $id++) {
        $name = 'INH_Hair_H{0:D2}' -f $id
        if ($doc.SelectNodes("/Defs/HairDef[defName='$name']").Count -ne 1) { throw "Missing or duplicate HairDef: $name" }
    }
    Write-Host 'PASS: 48 PNGs (256x256, transparent corners, quadrant colors); 16 HairDefs parsed.'
} finally {
    if (Test-Path -LiteralPath $root) { Remove-Item -LiteralPath $root -Recurse -Force }
}
