param([string]$OutputPath = (Join-Path $PSScriptRoot '../../work/codex-terra-wave12/527a-BodyApparelFitMeasurements.md'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$compiler = New-Object System.CodeDom.Compiler.CompilerParameters
$compiler.CompilerOptions = '/langversion:5 /warnaserror+'
[void]$compiler.ReferencedAssemblies.Add('System.Drawing.dll')
Add-Type -CompilerParameters $compiler -TypeDefinition @'
using System;
using System.Drawing;
public sealed class ArtMeasurement {
 public int W,H,X0,Y0,X1,Y1,N; public double CX,CY;
 public static ArtMeasurement Read(string path) {
  ArtMeasurement r = new ArtMeasurement();
  using (Bitmap b = new Bitmap(path)) {
   r.W=b.Width; r.H=b.Height; r.X0=r.W; r.Y0=r.H; r.X1=-1; r.Y1=-1;
   double sx=0, sy=0;
   for(int y=0;y<r.H;y++) for(int x=0;x<r.W;x++) {
    if(b.GetPixel(x,y).A==0) continue;
    r.N++; sx+=x+0.5; sy+=y+0.5;
    if(x<r.X0) r.X0=x; if(x>r.X1) r.X1=x;
    if(y<r.Y0) r.Y0=y; if(y>r.Y1) r.Y1=y;
   }
   if(r.N>0) { r.CX=sx/r.N/r.W; r.CY=sy/r.N/r.H; }
  }
  return r;
 }
}
'@
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$roots = @('Art/Processed','work/staging-mods-175036')
$rows = @()
foreach ($r in $roots) {
 $base = Join-Path $root $r
 if (!(Test-Path -LiteralPath $base)) { throw "Missing input: $base" }
 $files = @(Get-ChildItem -LiteralPath $base -Recurse -File -Filter '*.png' | Where-Object { $_.FullName -match '[\\/](Species[\\/][^\\/]+[\\/](Body|Head)|Things[\\/][^\\/]+[\\/]Apparel)[\\/]' } | Sort-Object FullName)
 foreach ($f in $files) {
  $m = [ArtMeasurement]::Read($f.FullName)
  $rel = $f.FullName.Substring($root.Length + 1).Replace('\','/')
  $match = [regex]::Match($rel, '(?i)/(?:Species|Things)/([^/]+)/(Body|Head|Apparel)/([^/]+)\.png$')
  if (!$match.Success) { throw "Unclassified: $rel" }
  $rows += [pscustomobject]@{ Root=$r; Path=$rel; Species=$match.Groups[1].Value; Kind=$match.Groups[2].Value; Name=$match.Groups[3].Value; M=$m }
 }
}
if ($rows.Count -eq 0) { throw 'No input PNG files found.' }
$out = New-Object 'System.Collections.Generic.List[string]'
$out.Add('# Body and apparel pixel audit')
$out.Add('')
$out.Add('Inputs are read only. PNG count: ' + $rows.Count + '. Alpha > 0 defines a visible pixel, including translucent edge pixels. Coordinates start at the upper left; bounding box endpoints are inclusive. Centroids are unweighted pixel centers, normalized to canvas dimensions. Occupancy is visible pixel count / canvas area.')
$out.Add('')
$out.Add('## Measurements')
$out.Add('')
$out.Add('| PNG | Canvas | Bounds x0,y0-x1,y1 | Box w x h | Visible / canvas | Centroid x,y |')
$out.Add('|---|---:|---:|---:|---:|---:|')
foreach($row in $rows) {
 $m=$row.M
 if($m.N -eq 0) { $bounds='empty'; $size='0 x 0'; $center='n/a' } else { $bounds=('{0},{1}-{2},{3}' -f $m.X0,$m.Y0,$m.X1,$m.Y1); $size=('{0} x {1}' -f ($m.X1-$m.X0+1),($m.Y1-$m.Y0+1)); $center=('{0:F4},{1:F4}' -f $m.CX,$m.CY) }
 $out.Add(('| {0} | {1} x {2} | {3} | {4} | {5:F2}% | {6} |' -f $row.Path,$m.W,$m.H,$bounds,$size,(100.0*$m.N/($m.W*$m.H)),$center))
}
$out.Add('')
$out.Add('## Relative body scale candidates')
$out.Add('')
$out.Add('Processed bodies are compared with the median normalized bounding-box width of all six species for the same sex and direction. Candidate uniform scale = min(1, median width / observed width); this is a relative artwork-normalization proposal, not a measured game drawSize. Height and centroids are reported to expose shape and alignment differences. Multiply an independently verified current drawSize by the candidate scale on both axes; no absolute drawSize is inferred.')
$out.Add('')
$out.Add('| Species / body | Width fraction | Height fraction | Median width | Candidate scale | Center x,y |')
$out.Add('|---|---:|---:|---:|---:|---:|')
$bodies=@($rows | Where-Object { $_.Root -eq 'Art/Processed' -and $_.Kind -eq 'Body' -and $_.M.N -gt 0 })
foreach($group in ($bodies | Group-Object Name | Sort-Object Name)) {
 $widths=@($group.Group | ForEach-Object { ($_.M.X1-$_.M.X0+1)/[double]$_.M.W } | Sort-Object)
 $n=$widths.Count; if($n % 2) { $median=$widths[[int][math]::Floor($n/2)] } else { $median=($widths[$n/2-1]+$widths[$n/2])/2 }
 foreach($row in ($group.Group | Sort-Object Species)) {
  $m=$row.M; $w=($m.X1-$m.X0+1)/[double]$m.W; $h=($m.Y1-$m.Y0+1)/[double]$m.H; $scale=[math]::Min(1.0,$median/$w)
  $out.Add(('| {0} / {1} | {2:F4} | {3:F4} | {4:F4} | {5:F4} | {6:F4},{7:F4} |' -f $row.Species,$row.Name,$w,$h,$median,$scale,$m.CX,$m.CY))
 }
}
$out.Add('')
$out.Add('## Interpretation and limits')
$out.Add('')
$out.Add('The staged species definitions use bodyTypeGraphicPaths; the apparel definitions reference Graphic_Single item textures. These item images are not paired directional worn textures, so their box differences cannot establish body/apparel fit or an offset. No absolute correction or current drawSize is asserted from these files. Parent definitions, renderer behavior, worn graphics, and in-game placement need separate verification. The median is an internal comparison, not an external anatomical or vanilla target; it cannot prove a body is too large. Normalizing width can alter intentional silhouettes and does not correct offsets. Empty images are reported explicitly. Art and staging are measured separately and may change during concurrent work.')
$out.Add('')
$out.Add('Usage-limit observations: unavailable in this execution environment. No game was launched.')
$dir=Split-Path -Parent ([IO.Path]::GetFullPath($OutputPath)); [IO.Directory]::CreateDirectory($dir) | Out-Null
[IO.File]::WriteAllLines([IO.Path]::GetFullPath($OutputPath), $out, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ("Wrote {0} PNG measurements to {1}" -f $rows.Count,$OutputPath)
