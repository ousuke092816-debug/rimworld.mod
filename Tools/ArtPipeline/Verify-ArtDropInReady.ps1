[CmdletBinding()]
param([string]$ReportPath)
$ErrorActionPreference = 'Stop'
if (-not $ReportPath) { $ReportPath = Join-Path $PSScriptRoot '../../work/codex-terra-wave14/643a-ArtPipelineGreenReport.md' }
$report = [IO.Path]::GetFullPath($ReportPath)
$dir = Split-Path -Parent $report
[IO.Directory]::CreateDirectory($dir) | Out-Null
$run = Join-Path $dir ('643a-fixtures-' + [guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($run) | Out-Null
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Art pipeline verification')
$lines.Add('')
$lines.Add('Synthetic fixtures exercise the builders, measurement audit, and PNG gate. These checks do not establish artistic quality or in-game fit.')
$failed = 0
function Invoke-Check([string]$name, [string]$script, [string[]]$arguments, [int]$expected) {
 $log = Join-Path $run ($name + '.log')
 $all = @('-NoProfile','-ExecutionPolicy','Bypass','-File',(Join-Path $PSScriptRoot $script)) + $arguments
 & powershell.exe @all *> $log
 $code = $LASTEXITCODE
 $ok = $code -eq $expected
 if (-not $ok) { $script:failed++ }
 $script:lines.Add(('- {0}: {1} (exit {2}, expected {3}; log: {4})' -f $name,$(if($ok){'PASS'}else{'FAIL'}),$code,$expected,$log))
}
try {
 Invoke-Check 'hair-builder' 'Test-SixSpeciesHairPack.ps1' @() 0
 Invoke-Check 'reduction-builder' 'Test-ReductionSwarmArtPack.ps1' @() 0
 Invoke-Check 'body-apparel-audit' 'Test-BodyApparelFitAndScale.ps1' @('-OutputPath',(Join-Path $run 'audit-test.md')) 0
 $project = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
 Invoke-Check 'actual-body-apparel-audit' 'Audit-BodyApparelFitAndScale.ps1' @('-OutputPath',(Join-Path $run 'actual-body-apparel.md')) 0
 Invoke-Check 'actual-staged-pngs' 'Test-AllModPngTextures.ps1' @('-Directory',(Join-Path $project 'work/staging-mods-175036'),'-ReportPath',(Join-Path $run 'actual-staged-pngs.md')) 0
 Add-Type -AssemblyName System.Drawing
 foreach ($kind in @('rgb','opaque','transparent','fringe')) {
  $folder = Join-Path $run $kind
  [IO.Directory]::CreateDirectory($folder) | Out-Null
  $format = if ($kind -eq 'rgb') { [Drawing.Imaging.PixelFormat]::Format24bppRgb } else { [Drawing.Imaging.PixelFormat]::Format32bppArgb }
  $b = New-Object Drawing.Bitmap 8,8,$format
  try {
   $g = [Drawing.Graphics]::FromImage($b)
   try { $g.Clear([Drawing.Color]::Red) } finally { $g.Dispose() }
   if ($kind -eq 'transparent' -or $kind -eq 'fringe') { $b.SetPixel(0,0,[Drawing.Color]::Transparent) }
   if ($kind -eq 'fringe') { for ($y=0;$y -lt 3;$y++) { for ($x=0;$x -lt 3;$x++) { $b.SetPixel($x,$y,[Drawing.Color]::Transparent) } }; $b.SetPixel(0,0,[Drawing.Color]::FromArgb(5,255,0,0)) }
   $b.Save((Join-Path $folder 'fixture.png'),[Drawing.Imaging.ImageFormat]::Png)
  } finally { $b.Dispose() }
  $expected = if ($kind -eq 'transparent') { 0 } else { 1 }
  $gateReport = Join-Path $run ($kind + '.md')
  Invoke-Check ('png-' + $kind) 'Test-AllModPngTextures.ps1' @('-Directory',$folder,'-ReportPath',$gateReport,'-ExpectedWidth','8','-ExpectedHeight','8') $expected
  $content = [IO.File]::ReadAllText($gateReport)
  $needle = switch ($kind) { 'rgb' {'fully opaque'} 'opaque' {'fully opaque'} 'fringe' {'isolated alpha'} default {'Result: PASS'} }
  if (-not $content.Contains($needle)) { $failed++; $lines.Add(('- png-{0} diagnostic: FAIL (missing {1})' -f $kind,$needle)) }
 }
} catch { $failed++; $lines.Add(('- Harness error: ' + $_.Exception.ToString())) }
$lines.Add('')
$lines.Add(('- Result: {0}; failures: {1}' -f $(if($failed){'FAIL'}else{'PASS'}),$failed))
$lines.Add(('- Evidence: ' + $run))
$lines.Add('- Usage-limit tool unavailable in this environment. No game was launched.')
[IO.File]::WriteAllLines($report,$lines,(New-Object Text.UTF8Encoding($false)))
if ($failed) { throw "Verification failed; see $report" }
Write-Output "PASS: $report"
