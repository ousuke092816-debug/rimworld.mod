[CmdletBinding()]
param(
 [string]$Root = 'C:\Inheritance',
 [string]$Output = 'C:\Inheritance\work\codex-sprint-20261218-wave9\429a-Def758vs688ExactProof.md'
)
$ErrorActionPreference = 'Stop'
$sets = [ordered]@{ Mods='Mods'; Stage='work\staging-mods-175036'; Batch129b='work\generated-packs-175033\batch129b' }
$all = New-Object 'System.Collections.Generic.List[object]'
foreach ($set in $sets.Keys) {
 $base = Join-Path $Root $sets[$set]
 if (!(Test-Path -LiteralPath $base)) { throw "Missing input: $base" }
 foreach ($file in (Get-ChildItem -LiteralPath $base -Filter '*.xml' -File -Recurse | Sort-Object FullName)) {
  $settings = New-Object System.Xml.XmlReaderSettings
  $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
  $settings.XmlResolver = $null
  $doc = New-Object System.Xml.XmlDocument
  $doc.XmlResolver = $null
  $reader = [System.Xml.XmlReader]::Create($file.FullName,$settings)
  try { $doc.Load($reader) } finally { $reader.Dispose() }
  foreach ($a in $doc.SelectNodes('//@MayRequire | //@MayRequireAnyOf | //@IfModActive | //@IfModNotActive')) { if ($a.Value -match '(?i)anomaly') { throw "Anomaly rejected: $($file.FullName)" } }
  if ($null -eq $doc.DocumentElement -or $doc.DocumentElement.Name -ne 'Defs') { continue }
  $index = 0
  foreach ($node in $doc.DocumentElement.ChildNodes) {
   if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
   $index++
   $d = $node.SelectSingleNode('./defName')
   $name = if ($null -eq $d) { '' } else { $d.InnerText.Trim() }
   $all.Add([pscustomobject]@{ Set=$set; File=$file.FullName.Substring($Root.TrimEnd('\').Length+1); Index=$index; Type=$node.Name; Name=$name; Abstract=$node.GetAttribute('Abstract') })
  }
 }
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 9 429a: Def inventory and reconciliation')
$lines.Add('')
$lines.Add('Static XML inventory: direct element children of Defs roots; named means a nonempty direct defName. Batch129b is the currently available generated pack, not an independently preserved historical snapshot. Counts do not establish runtime loading or resolved Def classes. XML is read with DTD prohibited and resolver disabled.')
foreach ($set in $sets.Keys) {
 $items = @($all | Where-Object { $_.Set -eq $set })
 $named = @($items | Where-Object { $_.Name })
 $lines.Add('')
 $lines.Add("## $set : elements $($items.Count), named $($named.Count)")
 $duplicates = @($named | Group-Object Name | Where-Object { $_.Count -gt 1 } | Sort-Object Name)
 $lines.Add("Duplicate defName groups (case-insensitive, all types): $($duplicates.Count). Locations are listed individually; cross-type collisions are candidates, not necessarily runtime conflicts.")
 $lines.Add('| defName | Type | File | Element ordinal |')
 $lines.Add('|---|---|---|---:|')
 foreach ($g in $duplicates) { foreach ($x in $g.Group) { $lines.Add("| $($x.Name) | $($x.Type) | $($x.File) | $($x.Index) |") } }
}
$baseline = @{}; foreach ($x in $all) { if ($x.Set -eq 'Batch129b' -and $x.Name) { $baseline[$x.Type + '|' + $x.Name] = $true } }
$current = @{}; foreach ($x in $all) { if ($x.Set -eq 'Stage' -and $x.Name) { $current[$x.Type + '|' + $x.Name] = $true } }
$lines.Add('')
$lines.Add('## Stage records absent by type and name from available Batch129b')
$lines.Add('| defName | Type | File | Element ordinal |')
$lines.Add('|---|---|---|---:|')
foreach ($x in $all) { if ($x.Set -eq 'Stage' -and $x.Name -and !$baseline.ContainsKey($x.Type + '|' + $x.Name)) { $lines.Add("| $($x.Name) | $($x.Type) | $($x.File) | $($x.Index) |") } }
$lines.Add('')
$lines.Add('## Batch129b records absent by type and name from Stage')
$lines.Add('| defName | Type | File | Element ordinal |')
$lines.Add('|---|---|---|---:|')
foreach ($x in $all) { if ($x.Set -eq 'Batch129b' -and $x.Name -and !$current.ContainsKey($x.Type + '|' + $x.Name)) { $lines.Add("| $($x.Name) | $($x.Type) | $($x.File) | $($x.Index) |") } }
$lines.Add('')
$lines.Add('The 688 figure is a comment in Tools/Stage-Mod175036.ps1, not a verified manifest of identities. Without proving the exact historical input and counting rules, subtraction cannot be presented as 70 added identities. This report lists observed differences and duplicate occurrences rather than asserting that conclusion.')
[IO.Directory]::CreateDirectory((Split-Path -Parent $Output)) | Out-Null
[IO.File]::WriteAllLines($Output,$lines,(New-Object System.Text.UTF8Encoding($false)))
Write-Output "Report: $Output"
