param(
 [string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld',
 [string]$BaselinePath = 'C:\Inheritance\work\native-smoke-175036\runtime',
 [string[]]$Dlc = @('Royalty','Ideology','Biotech','Odyssey')
)
$ErrorActionPreference = 'Stop'
foreach ($d in $Dlc) { if ($d -notin @('Royalty','Ideology','Biotech','Odyssey')) { throw "Unsupported DLC: $d" } }
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261218-wave8'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$run = Join-Path $out ('369a-run-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run | Out-Null
$report = Join-Path $out '369a-Steam175041CompatAudit.md'
$build = Get-Content (Join-Path $root 'Build\Build-1.7.ps1') -Raw
$block = [regex]::Match($build, '(?s)\$referenceNames\s*=\s*@\((.*?)\)')
if (-not $block.Success) { throw 'Cannot find reference list' }
$names = @([regex]::Matches($block.Groups[1].Value, "'([^']+\.dll)'") | ForEach-Object { $_.Groups[1].Value })
if ($names.Count -ne 30 -or ($names -match 'Anomaly')) { throw 'Unexpected reference list' }
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$versions = @(@{ Label='current'; Path=$GamePath; Expected='1.7.5041 rev1065' }, @{ Label='baseline'; Path=$BaselinePath; Expected='1.7.5037 rev1386' })
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Steam 1.7.5041 compatibility audit (369a)')
$lines.Add('')
$lines.Add('Read-only input inspection; compiler outputs are isolated in this directory. Compilation uses /langversion:5 /warn:4 /warnaserror+ and the 30 references from Build-1.7.ps1. DLC input is restricted to Royalty, Ideology, Biotech, Odyssey.')
$lines.Add('Diagnostics cover APIs bound by the C# compiler, including Obsolete warnings, subject to compiler suppression, conditional compilation, and build errors. Reflection, runtime behavior and binary compatibility are not proven. /warnaserror+ converts warnings into errors.')
$lines.Add('')
foreach ($v in $versions) {
 $versionFile = Join-Path $v.Path 'Version.txt'
 if (!(Test-Path -LiteralPath $versionFile)) { throw "Missing version file: $versionFile" }
 $actual = (Get-Content -LiteralPath $versionFile -Raw).Trim()
 if ($actual -ne $v.Expected) { throw "Unexpected $($v.Label) version: $actual" }
 $lines.Add("## $($v.Label): $actual")
 $lines.Add("Path: $($v.Path)")
 $refs = @()
 foreach ($name in $names) {
  $path = Join-Path $v.Path $name
  if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing reference: $path" }
  $refs += '/reference:' + $path
 }
 foreach ($part in @('Core','World','Colony')) {
  $sources = @(Get-ChildItem (Join-Path $root "Source\$part") -Recurse -Filter '*.cs' -File | Sort-Object FullName | ForEach-Object { $_.FullName })
  if (!$sources.Count) { throw "No sources in $part" }
  $dll = Join-Path $run ("369a-$($v.Label)-$part.dll")
  $args = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warn:4','/warnaserror+','/optimize+',('/out:'+$dll)) + $refs
  if ($part -ne 'Core') { $args += '/reference:' + (Join-Path $run ("369a-$($v.Label)-Core.dll")) }
  $args += $sources
  $ErrorActionPreference = 'Continue'
  $diag = @(& $compiler @args 2>&1 | ForEach-Object { $_.ToString() })
  $exitCode = $LASTEXITCODE
  $ErrorActionPreference = 'Stop'
  $lines.Add("### $part`: $($sources.Count) source files; compiler exit $exitCode")
  $lines.Add('```text')
  if ($diag.Count) { foreach ($line in $diag) { $lines.Add($line) } } else { $lines.Add('(no diagnostics)') }
  $lines.Add('```')
 }
}
$lines.Add('## Reference file comparison')
$lines.Add('SHA-256 comparison identifies changed files, not API-level changes. Identical hashes imply identical files.')
$lines.Add('| Reference | 5037 SHA-256 | 5041 SHA-256 | Same |')
$lines.Add('|---|---|---|---|')
foreach ($name in $names) {
 $old = (Get-FileHash -LiteralPath (Join-Path $BaselinePath $name) -Algorithm SHA256).Hash
 $new = (Get-FileHash -LiteralPath (Join-Path $GamePath $name) -Algorithm SHA256).Hash
 $lines.Add("| $name | $old | $new | $($old -eq $new) |")
}
$lines.Add('## Source suppression and explicit Obsolete / XML LINQ markers')
$hits = @(Get-ChildItem (Join-Path $root 'Source\Core'),(Join-Path $root 'Source\World'),(Join-Path $root 'Source\Colony') -Recurse -Filter '*.cs' -File | Select-String -Pattern '#\s*pragma\s+warning','Obsolete','System\.Xml\.Linq')
if ($hits.Count) { $lines.Add('```text'); foreach ($hit in $hits) { $lines.Add($hit.ToString()) }; $lines.Add('```') } else { $lines.Add('No textual markers found.') }
[IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
Write-Output "Report: $report"
