[CmdletBinding()]
param(
    [string]$ConceptDir = "C:\Inheritance\Art\Concepts\Species-v11-anime",
    [string]$StagingRoot = "C:\Inheritance\work\staging-mods-175036",
    [string]$ArchiveDir = "C:\Inheritance\Art\Processed\WorkshopPreviews"
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force -Path $ArchiveDir | Out-Null

function Build-PreviewCard([string]$outPath, [string[]]$imageFiles, [string]$titleJa, [string]$subtitleEn, [System.Drawing.Color]$accent) {
    $w = 640; $h = 360
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::ClearTypeGridFit

    # Deep navy-slate background gradient
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)),
        (New-Object System.Drawing.Point($w, $h)),
        ([System.Drawing.Color]::FromArgb(255, 18, 24, 38)),
        ([System.Drawing.Color]::FromArgb(255, 34, 46, 68))
    )
    $g.FillRectangle($bgBrush, 0, 0, $w, $h)
    $bgBrush.Dispose()

    # Draw clean vertical anime character panels side-by-side (crop female upper bust region cleanly)
    $count = $imageFiles.Count
    $panelW = [int]($w / $count)
    for ($i = 0; $i -lt $count; $i++) {
        $p = Join-Path $ConceptDir $imageFiles[$i]
        if (-not (Test-Path -LiteralPath $p)) { continue }
        $src = [System.Drawing.Image]::FromFile($p)
        try {
            # Clean right-side anime bust crop (exact face & bust, zero neighboring arm bleed)
            $sx = [int]($src.Width * 0.765)
            $sy = [int]($src.Height * 0.085)
            $sw = [int]($src.Width * 0.228)
            $sh = [int]($src.Height * 0.435)
            $srcRect = New-Object System.Drawing.Rectangle($sx, $sy, $sw, $sh)
            $dstRect = New-Object System.Drawing.Rectangle(($i * $panelW), 0, ($panelW + 1), 266)
            $g.DrawImage($src, $dstRect, $srcRect, [System.Drawing.GraphicsUnit]::Pixel)
        } finally {
            $src.Dispose()
        }
        if ($i -gt 0) {
            $sepPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(140, 230, 215, 170), 2)
            $g.DrawLine($sepPen, ($i * $panelW), 0, ($i * $panelW), 270)
            $sepPen.Dispose()
        }
    }

    # Lower banner overlay gradient
    $bannerBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 215)),
        (New-Object System.Drawing.Point(0, $h)),
        ([System.Drawing.Color]::FromArgb(0, 12, 16, 28)),
        ([System.Drawing.Color]::FromArgb(250, 12, 16, 28))
    )
    $g.FillRectangle($bannerBrush, 0, 215, $w, ($h - 215))
    $bannerBrush.Dispose()

    # Accent line & top-right RimWorld 1.7 badge
    $accBrush = New-Object System.Drawing.SolidBrush($accent)
    $g.FillRectangle($accBrush, 20, 266, 600, 3)

    $badgeBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(230, 18, 26, 44))
    $g.FillRectangle($badgeBrush, 495, 282, 126, 30)
    $badgePen = New-Object System.Drawing.Pen($accent, 2)
    $g.DrawRectangle($badgePen, 495, 282, 126, 30)
    $badgeFont = New-Object System.Drawing.Font("Yu Gothic UI", 11, [System.Drawing.FontStyle]::Bold)
    $whiteBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $g.DrawString("RimWorld 1.7", $badgeFont, $whiteBrush, 506, 287)

    # Title & subtitle
    $titleFont = New-Object System.Drawing.Font("Yu Gothic UI", 22, [System.Drawing.FontStyle]::Bold)
    $subFont   = New-Object System.Drawing.Font("Yu Gothic UI", 11, [System.Drawing.FontStyle]::Regular)
    $shadowBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(210, 0, 0, 0))
    $subBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 215, 226, 244))

    $g.DrawString($titleJa, $titleFont, $shadowBrush, 24, 280)
    $g.DrawString($titleJa, $titleFont, $whiteBrush, 22, 278)
    $g.DrawString($subtitleEn, $subFont, $subBrush, 24, 322)

    # Outer frame border
    $framePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(180, $accent.R, $accent.G, $accent.B), 3)
    $g.DrawRectangle($framePen, 1, 1, $w - 3, $h - 3)

    $parent = Split-Path -Parent $outPath
    if ($parent) { New-Item -ItemType Directory -Force -Path $parent | Out-Null }
    $bmp.Save($outPath, [System.Drawing.Imaging.ImageFormat]::Png)

    $framePen.Dispose(); $subBrush.Dispose(); $shadowBrush.Dispose(); $subFont.Dispose(); $titleFont.Dispose()
    $whiteBrush.Dispose(); $badgeFont.Dispose(); $badgePen.Dispose(); $badgeBrush.Dispose(); $accBrush.Dispose()
    $g.Dispose(); $bmp.Dispose()
}

$allSix = @("M1-Starmound-v11.png","M2-Irontree-v11.png","M3-Forge-v11.png","M4-Whitecrown-v11.png","M5-Tidering-v11.png","M6-Skymark-v11.png")
$worldTri = @("M1-Starmound-v11.png","M4-Whitecrown-v11.png","M6-Skymark-v11.png")
$colonyTri = @("M2-Irontree-v11.png","M3-Forge-v11.png","M5-Tidering-v11.png")

$cards = @(
    @{ Mod="Inheritance.Core";   Imgs=$allSix;    Title="継承圏 — Core";   Sub="Inheritance Sphere | 6 Cultures · 16 Xenotypes · 300 Genes · 66 Items"; Color=[System.Drawing.Color]::FromArgb(255, 228, 188, 92) },
    @{ Mod="Inheritance.World";  Imgs=$worldTri;  Title="継承圏 — World";  Sub="Six Nations · 24 Cities · Playable Districts · Territory Overlay · Lira"; Color=[System.Drawing.Color]::FromArgb(255, 112, 186, 242) },
    @{ Mod="Inheritance.Colony"; Imgs=$colonyTri; Title="継承圏 — Colony"; Sub="Multi-Colony Delegation · Ration Logistics · Specialty Drop Pods"; Color=[System.Drawing.Color]::FromArgb(255, 124, 214, 152) }
)

foreach ($c in $cards) {
    $archPath = Join-Path $ArchiveDir ($c.Mod + "_Preview.png")
    Build-PreviewCard $archPath $c.Imgs $c.Title $c.Sub $c.Color
    $stageAbout = Join-Path (Join-Path $StagingRoot $c.Mod) "About\Preview.png"
    if (Test-Path -LiteralPath (Split-Path -Parent $stageAbout)) {
        Copy-Item -LiteralPath $archPath -Destination $stageAbout -Force
    }
}
Write-Host "WORKSHOP_PREVIEWS_OK count=3 dir=$ArchiveDir"
