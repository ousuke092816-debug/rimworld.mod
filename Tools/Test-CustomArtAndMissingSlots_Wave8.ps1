$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'Audit-CustomArtAndMissingSlots_Wave8.ps1'
$base = 'C:\Inheritance\work\codex-sprint-20261218-wave8'
$fixture = Join-Path $base ('376b-fixture-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $fixture | Out-Null
$copy = Join-Path $fixture 'audit.ps1'
$original = [IO.File]::ReadAllText($source)
if (-not $original.Contains("`$root = 'C:\Inheritance'")) { throw 'Audit root assignment changed' }
$adapted = $original.Replace("`$root = 'C:\Inheritance'", ("`$root = '" + $fixture.Replace("'", "''") + "'"))
[IO.File]::WriteAllText($copy, $adapted, (New-Object Text.UTF8Encoding($true)))
Add-Type -AssemblyName System.Drawing
function Write-Png([string]$relative) {
 $p = Join-Path $fixture $relative
 New-Item -ItemType Directory -Force (Split-Path $p) | Out-Null
 $b = New-Object Drawing.Bitmap 2, 2
 try { $b.SetPixel(0,0,[Drawing.Color]::Red); $b.Save($p,[Drawing.Imaging.ImageFormat]::Png) } finally { $b.Dispose() }
}
function Write-Fixture([string]$relative,[string]$content) {
 $p = Join-Path $fixture $relative
 New-Item -ItemType Directory -Force (Split-Path $p) | Out-Null
 [IO.File]::WriteAllText($p,$content,(New-Object Text.UTF8Encoding($false)))
}
function Require([bool]$condition,[string]$message) { if (-not $condition) { throw $message }; Write-Output "PASS: $message" }
function Run-Audit {
 $output = & powershell -NoProfile -ExecutionPolicy Bypass -File $copy 2>&1
 $script:code = $LASTEXITCODE
 $script:report = [IO.File]::ReadAllText((Join-Path $fixture 'work\codex-sprint-20261218-wave8\376a-ArtAndMissingSlotsReport.md'))
 Write-Output $output
}
New-Item -ItemType Directory -Force (Join-Path $fixture 'work\staging-mods-175036') | Out-Null
Write-Png 'Mods\Inheritance.Core\Textures\Art\valid.png'
Write-Png 'Mods\Inheritance.Core\Textures\Art\facing_south.png'
Write-Png 'Mods\Inheritance.Core\Textures\Things\Pawn\Humanlike\Hairs\INH_Hair_H01_south.png'
Write-Png 'Mods\Inheritance.World\Textures\Inheritance\Swarm\Glider_south.png'
Write-Fixture 'Mods\Inheritance.Core\Textures\Art\broken.png' 'not a png'
Write-Fixture 'Mods\Inheritance.Core\Defs\test.xml' '<Defs><a><texPath>Art/valid</texPath></a><b><texPath>Art/facing</texPath></b><c><texPath>Art/missing</texPath></c></Defs>'
Run-Audit
Require ($code -eq 0) 'normal fixture completes'
Require ($report -match 'valid\.png`[^\r\n]*2x2') 'valid PNG decoded'
Require ($report -match 'broken\.png`[^\r\n]*DECODE ERROR') 'invalid PNG reported'
$unresolved = ($report -split '## Unresolved local texPath candidates')[1] -split '## XML read errors' | Select-Object -First 1
Require ($unresolved -match 'Art/missing') 'missing texPath reported'
Require ($unresolved -notmatch 'Art/valid|Art/facing') 'exact and directional references resolve'
Require ($report -match 'INH_Hair_H01_south\.png`[^\r\n]*present') 'present hair slot'
Require ($report -match 'INH_Hair_H01_east\.png`[^\r\n]*missing') 'missing hair slot'
Require ($report -match 'Glider_south\.png`[^\r\n]*present') 'present swarm slot'
Require ($report -match 'Glider_east\.png`[^\r\n]*missing') 'missing swarm slot'
Require ($report -match 'staging-mods-175036/Inheritance.Core/Textures/Things/Pawn/Humanlike/Hairs/INH_Hair_H01_south\.png`[^\r\n]*missing') 'trees checked independently'
Write-Fixture 'Mods\Inheritance.Core\Defs\bad.xml' '<!DOCTYPE Defs [<!ENTITY x "value">]><Defs><texPath>&x;</texPath></Defs>'
Run-Audit
Require ($code -ne 0 -and $report -match 'bad\.xml') 'DTD rejected with nonzero exit'
Remove-Item -LiteralPath (Join-Path $fixture 'Mods\Inheritance.Core\Defs\bad.xml')
Write-Fixture 'Mods\Inheritance.Core\Defs\excluded.xml' '<Defs><texPath>Anomaly/foo</texPath></Defs>'
Run-Audit
Require ($code -ne 0 -and $report -match 'Excluded DLC texture reference') 'excluded texture reference reported with nonzero exit'
Write-Output "FIXTURE=$fixture"
