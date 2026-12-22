param([string]$OutputPath = (Join-Path $PSScriptRoot '../../work/codex-terra-wave12/527b-Verification.md'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$run = Join-Path $root ('work/codex-terra-wave12/527b-fixture-' + [guid]::NewGuid().ToString('N'))
$toolDir = Join-Path $run 'Tools/ArtPipeline'
[IO.Directory]::CreateDirectory($toolDir) | Out-Null
[IO.Directory]::CreateDirectory((Join-Path $run 'work/staging-mods-175036')) | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Audit-BodyApparelFitAndScale.ps1') -Destination $toolDir
function New-Fixture([string]$relative, [int]$x, [int]$y, [int]$width, [int]$height, [int]$alpha) {
 $path = Join-Path $run $relative
 [IO.Directory]::CreateDirectory((Split-Path -Parent $path)) | Out-Null
 $b = New-Object System.Drawing.Bitmap 10,10
 try {
  for ($j=$y; $j -lt $y+$height; $j++) { for ($i=$x; $i -lt $x+$width; $i++) { $b.SetPixel($i,$j,[Drawing.Color]::FromArgb($alpha,255,255,255)) } }
  $b.Save($path,[Drawing.Imaging.ImageFormat]::Png)
 } finally { $b.Dispose() }
}
New-Fixture 'Art/Processed/Species/Alpha/Body/Male_south.png' 3 2 4 6 255
New-Fixture 'Art/Processed/Species/Beta/Body/Male_south.png' 3 2 4 6 255
New-Fixture 'Art/Processed/Species/Gamma/Body/Male_south.png' 1 2 8 6 255
New-Fixture 'Art/Processed/Species/Alpha/Head/Head_south.png' 2 1 3 2 1
New-Fixture 'Art/Processed/Things/Alpha/Apparel/Coat.png' 1 1 2 3 255
New-Fixture 'Art/Processed/Species/Alpha/Head/Empty.png' 0 0 0 0 0
$auditReport = Join-Path $run 'audit.md'
$checks = New-Object 'System.Collections.Generic.List[string]'
$failed = 0
function Check([string]$name, [bool]$ok) {
 if ($ok) { $script:checks.Add('PASS: ' + $name) } else { $script:checks.Add('FAIL: ' + $name); $script:failed++ }
}
try {
 & (Join-Path $toolDir 'Audit-BodyApparelFitAndScale.ps1') -OutputPath $auditReport
 $text = [IO.File]::ReadAllText($auditReport)
 Check 'six PNGs counted' ($text.Contains('PNG count: 6.'))
 Check 'normal body bounds, occupancy and centroid' ($text -match 'Alpha/Body/Male_south\.png \| 10 x 10 \| 3,2-6,7 \| 4 x 6 \| 24\.00% \| 0\.5000,0\.5000')
 Check 'oversize body bounds, occupancy and centroid' ($text -match 'Gamma/Body/Male_south\.png \| 10 x 10 \| 1,2-8,7 \| 8 x 6 \| 48\.00% \| 0\.5000,0\.5000')
 Check 'normal body scale candidate' ($text -match 'Alpha / Male_south \| 0\.4000 \| 0\.6000 \| 0\.4000 \| 1\.0000')
 Check 'oversize body scale candidate' ($text -match 'Gamma / Male_south \| 0\.8000 \| 0\.6000 \| 0\.4000 \| 0\.5000')
 Check 'translucent pixels counted' ($text -match 'Head/Head_south\.png \| 10 x 10 \| 2,1-4,2 \| 3 x 2 \| 6\.00% \| 0\.3500,0\.2000')
 Check 'apparel measured' ($text -match 'Apparel/Coat\.png \| 10 x 10 \| 1,1-2,3 \| 2 x 3 \| 6\.00% \| 0\.2000,0\.2500')
 Check 'empty image handled' ($text -match 'Head/Empty\.png \| 10 x 10 \| empty \| 0 x 0 \| 0\.00% \| n/a')
 Check 'fit limitation stated' ($text.Contains('cannot establish body/apparel fit or an offset'))
} catch { $checks.Add('FAIL: audit execution: ' + $_.Exception.Message); $failed++ }
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 527b verification')
$lines.Add('')
$lines.Add('Synthetic 10 x 10 PNGs; opaque rectangles and one alpha=1 rectangle. Inclusive pixel bounds, occupancy, normalized unweighted centroid, median width and scale candidates are checked against independently specified values.')
$lines.Add('')
foreach ($c in $checks) { $lines.Add('- ' + $c) }
$lines.Add('')
$lines.Add(('Checks: {0} passed, {1} failed.' -f ($checks.Count-$failed),$failed))
$lines.Add(('Fixture and audit output: ' + $run))
$lines.Add('The scale is a relative median-based candidate, not a definitive oversize classification or a validated worn-apparel fit. Synthetic tests do not verify real game rendering. Usage-limit tool was unavailable; no game was launched.')
[IO.Directory]::CreateDirectory((Split-Path -Parent ([IO.Path]::GetFullPath($OutputPath)))) | Out-Null
[IO.File]::WriteAllLines([IO.Path]::GetFullPath($OutputPath),$lines,(New-Object System.Text.UTF8Encoding($false)))
if ($failed -ne 0) { throw ("{0} checks failed; see {1}" -f $failed,$OutputPath) }
Write-Output ("PASS: {0} checks; {1}" -f $checks.Count,$OutputPath)
