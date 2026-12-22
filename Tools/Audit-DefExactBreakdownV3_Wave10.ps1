[CmdletBinding()]
param(
 [string]$Root = 'C:\Inheritance',
 [string]$Output = 'C:\Inheritance\work\codex-sprint-20261219-wave10\475a-DefExactBreakdownV3Report.md'
)
$ErrorActionPreference = 'Stop'
$sets = [ordered]@{ Mods='Mods'; Stage='work\staging-mods-175036'; Batch129b='work\generated-packs-175033\batch129b' }
$rows = New-Object 'System.Collections.Generic.List[object]'
$refs = New-Object 'System.Collections.Generic.List[object]'
foreach ($set in $sets.Keys) {
 $base = Join-Path $Root $sets[$set]
 if (!(Test-Path -LiteralPath $base)) { throw "Missing input: $base" }
 foreach ($file in @(Get-ChildItem -LiteralPath $base -Filter '*.xml' -File -Recurse | Sort-Object FullName)) {
  $settings = New-Object System.Xml.XmlReaderSettings
  $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
  $settings.XmlResolver = $null
  $doc = New-Object System.Xml.XmlDocument
  $doc.XmlResolver = $null
  $reader = [System.Xml.XmlReader]::Create($file.FullName,$settings)
  try { $doc.Load($reader) } finally { $reader.Dispose() }
  if ($null -eq $doc.DocumentElement -or $doc.DocumentElement.Name -ne 'Defs') { continue }
  if ($doc.OuterXml -match '(?i)anomaly') { throw "Anomaly rejected: $($file.FullName)" }
  $index = 0
  foreach ($node in $doc.DocumentElement.ChildNodes) {
   if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
   $index++
   $d = $node.SelectSingleNode('./defName')
   $name = if ($null -eq $d) { '' } else { $d.InnerText.Trim() }
   $rel = $file.FullName.Substring($Root.TrimEnd('\').Length+1)
   $rows.Add([pscustomobject]@{ Set=$set; File=$rel; Index=$index; Type=$node.Name; Name=$name; Template=$node.GetAttribute('Name') })
   if ($node.HasAttribute('ParentName')) { $refs.Add([pscustomobject]@{ Set=$set; File=$rel; Index=$index; Owner=$name; Kind='ParentName'; Target=$node.GetAttribute('ParentName') }) }
   foreach ($product in $node.SelectNodes('./products/*')) { $refs.Add([pscustomobject]@{ Set=$set; File=$rel; Index=$index; Owner=$name; Kind='products/ThingDef'; Target=$product.Name }) }
  }
 }
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 10 475a: Def inventory and scoped reference audit')
$lines.Add('')
$lines.Add('Static XML snapshot; Defs direct children only. Other document roots are skipped, including their Anomaly content. Each tree is independent. DTD prohibited, resolver disabled. No game loading, patch application, conditional DLC evaluation or inherited field resolution is performed.')
foreach ($set in $sets.Keys) {
 $items = @($rows | Where-Object { $_.Set -eq $set })
 $named = @($items | Where-Object { $_.Name })
 $lines.Add("`n## $set : elements $($items.Count), named $($named.Count)")
 $dups = @($named | Group-Object Name | Where-Object { $_.Count -gt 1 })
 $lines.Add("Duplicate defName groups (case-insensitive, all types): $($dups.Count). Cross-type groups are candidates.")
 foreach ($g in $dups) { foreach ($x in $g.Group) { $lines.Add("- $($x.Name) / $($x.Type) / $($x.File) / $($x.Index)") } }
 $templates = @{}; $things = @{}
 foreach ($x in $items) { if ($x.Template) { $templates[$x.Template] = $true }; if ($x.Name -and $x.Type -eq 'ThingDef') { $things[$x.Name] = $true } }
 $sr = @($refs | Where-Object { $_.Set -eq $set })
 $lines.Add("### References: $($sr.Count) parent and product occurrences")
 $lines.Add('Resolved means present in this tree only. Unresolved means absent from this tree, and may be supplied by vanilla, DLC, another mod or patches; it is not proof of a runtime error. Other reference fields are not checked.')
 foreach ($r in $sr) {
  $found = if ($r.Kind -eq 'ParentName') { $templates.ContainsKey($r.Target) } else { $things.ContainsKey($r.Target) }
  $status = if ($found) { 'local' } else { 'unresolved locally' }
  $lines.Add("- $status / $($r.Kind) / $($r.Target) / $($r.Owner) / $($r.File) / $($r.Index)")
 }
}
$baseline = @{}; $current = @{}
foreach ($x in $rows) { if ($x.Set -eq 'Batch129b' -and $x.Name) { $baseline[$x.Type + '|' + $x.Name] = $true }; if ($x.Set -eq 'Stage' -and $x.Name) { $current[$x.Type + '|' + $x.Name] = $true } }
foreach ($pair in @(@('Stage','Batch129b'),@('Batch129b','Stage'))) {
 $lines.Add("`n## $($pair[0]) identities absent from current $($pair[1])")
 foreach ($x in $rows) { if ($x.Set -ne $pair[0] -or !$x.Name) { continue }; $other = if ($pair[0] -eq 'Stage') { $baseline } else { $current }; if (!$other.ContainsKey($x.Type + '|' + $x.Name)) { $lines.Add("- $($x.Type) / $($x.Name) / $($x.File) / $($x.Index)") } }
}
$lines.Add('')
$lines.Add('The 688 value is a staging script comment, not an available historical identity manifest. 758 - 688 = 70 is arithmetic only; the identity breakdown cannot be established from these inputs. Current Batch129b is not the historical baseline. This audit does not claim complete reference coverage or 100% PASS.')
[IO.Directory]::CreateDirectory((Split-Path -Parent $Output)) | Out-Null
[IO.File]::WriteAllLines($Output,$lines,(New-Object System.Text.UTF8Encoding($false)))
Write-Output "Report: $Output"
