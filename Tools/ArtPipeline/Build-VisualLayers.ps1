[CmdletBinding()]
param([string]$ProcessedTexRoot='C:\Inheritance\Art\Processed\Textures')
$ErrorActionPreference='Stop'
. "$PSScriptRoot\Import-ArtDropIn.ps1" -LoadSlicerOnly -ProcessedTexRoot $ProcessedTexRoot
$iconDir=Join-Path $ProcessedTexRoot 'Inheritance\UI\Genes'
New-Item -ItemType Directory -Path $iconDir -Force | Out-Null
$sheet=[Drawing.Bitmap]::new((Resolve-Path "$PSScriptRoot\..\..\Art\VisualSheets\gene.png").Path)
try {
    if($sheet.Width -ne 1230 -or $sheet.Height -ne 1278){throw 'Unexpected gene atlas size'}
    $xs=0,322,611,919,1230
    $ys=0,355,661,954,1278
    $names='Shield','Strength','Feather','Leaf','Fire','Ice','Water','Food','Eye','Ear','Mind','Health','Craft','Aim','Travel','Energy'
    for($i=0;$i -lt 16;$i++){
        $x=$i%4; $y=[int][Math]::Floor($i/4)
        $area=[Drawing.Rectangle]::FromLTRB($xs[$x],$ys[$y],$xs[$x+1],$ys[$y+1])
        $icon=[SmartArtSlicer]::ExtractRegion($sheet,$area,235,20)
        try {
            $bounds=[SmartArtSlicer]::AlphaBounds($icon)
            [SmartArtSlicer]::SaveCentered($icon,$bounds,128,0.045,(Join-Path $iconDir ($names[$i]+'.png')))
        } finally { $icon.Dispose() }
    }
} finally { $sheet.Dispose() }

# Extract ear/leaf/horn silhouettes at native coordinates. Preserve source heads.
$regions=@{
    whitecrown=@{
        south='38,50 218,50 218,159 178,156 172,116 159,101 142,94 128,91 114,94 97,101 84,116 78,156 38,159'
        north='38,50 218,50 218,159 178,156 172,119 156,104 142,97 128,95 114,97 100,104 84,119 78,156 38,159'
        east='43,34 190,34 190,92 166,90 148,96 129,114 122,113 116,99 95,102 87,135 89,161 42,161'
    }
    irontree=@{
        south='47,100 78,103 83,123 91,134 88,150 77,162 47,162'
        north='47,100 78,103 84,128 80,154 47,154'
        east='94,111 111,111 122,119 122,151 114,153 96,136'
    }
    skymark=@{
        south='44,120 78,125 89,133 97,153 91,161 44,165'
        north='44,120 78,125 90,135 87,157 44,165'
        east='51,128 104,132 123,136 136,147 131,165 111,166 51,153'
    }
    tidering=@{
        south='50,106 79,117 89,132 87,169 50,176'
        north='50,108 84,118 91,139 86,172 50,177'
        east='58,109 100,116 118,126 127,144 123,156 105,178 58,169'
    }
}
foreach($race in $regions.Keys){
    $dest=Join-Path $ProcessedTexRoot "Inheritance\Features\$race"
    New-Item -ItemType Directory -Force -Path $dest | Out-Null
    foreach($sex in 'Female','Male'){
        foreach($dir in 'south','north','east'){
            $src=[Drawing.Bitmap]::new((Join-Path $ProcessedTexRoot "Inheritance\Species\$race\Head\$($sex)_AverageNormal_$dir.png"))
            $dst=[Drawing.Bitmap]::new(256,256)
            $g=[Drawing.Graphics]::FromImage($dst)
            $path=[Drawing.Drawing2D.GraphicsPath]::new()
            try {
                if($src.Width -ne 256 -or $src.Height -ne 256){throw "Head size $race"}
                $points=[Drawing.Point[]]@($regions[$race][$dir].Split(' ') | ForEach-Object {
                    $xy=$_.Split(','); [Drawing.Point]::new([int]$xy[0],[int]$xy[1])
                })
                $path.AddPolygon($points)
                if($dir -ne 'east' -and $race -ne 'whitecrown'){
                    $path.AddPolygon([Drawing.Point[]]@($points | ForEach-Object {[Drawing.Point]::new((256-$_.X),$_.Y)}))
                }
                $g.SetClip($path)
                $g.DrawImageUnscaled($src,0,0)
                [SmartArtSlicer]::CleanClippedAlpha($dst)
                $dst.Save((Join-Path $dest "$($sex)_$dir.png"),[Drawing.Imaging.ImageFormat]::Png)
            } finally {$path.Dispose();$g.Dispose();$dst.Dispose();$src.Dispose()}
        }
    }
}
Write-Host 'VISUAL_LAYERS_OK gene icons=16 head features=24'
