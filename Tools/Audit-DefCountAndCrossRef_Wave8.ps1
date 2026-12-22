$ErrorActionPreference = 'Stop'
$root = 'C:\Inheritance'
$out = Join-Path $root 'work\codex-sprint-20261218-wave8\373a-DefCountAndCrossRefAudit.md'
$sets = @('Mods','work\staging-mods-175036')
$records = New-Object System.Collections.Generic.List[object]
$refs = New-Object System.Collections.Generic.List[object]
$files = @{}
foreach ($set in $sets) {
  $base = Join-Path $root $set
  $xmlFiles = @(Get-ChildItem -LiteralPath $base -Filter '*.xml' -File -Recurse | Sort-Object FullName)
  $files[$set] = $xmlFiles.Count
  foreach ($file in $xmlFiles) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $doc = New-Object System.Xml.XmlDocument
    $doc.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($file.FullName, $settings)
    try { $doc.Load($reader) } finally { $reader.Dispose() }
    foreach ($a in $doc.SelectNodes('//@MayRequire | //@MayRequireAnyOf')) { if ($a.Value -match '(?i)anomaly') { throw "Anomaly dependency rejected: $($file.FullName)" } }
    if ($doc.DocumentElement.Name -ne 'Defs') { continue }
    foreach ($node in $doc.DocumentElement.ChildNodes) {
      if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
      $def = $node.SelectSingleNode('./defName')
      $name = if ($null -ne $def) { $def.InnerText.Trim() } else { '' }
      $rel = $file.FullName.Substring($root.Length + 1)
      $records.Add([pscustomobject]@{ Set=$set; File=$rel; Type=$node.Name; Name=$name; Abstract=$node.GetAttribute('Abstract') })
      foreach ($leaf in $node.SelectNodes('.//*[not(*)]')) {
        $value = $leaf.InnerText.Trim()
        if ($leaf.Name -ne 'defName' -and $value -match '^INH_[A-Za-z0-9_]+$') { $refs.Add([pscustomobject]@{ Set=$set; File=$rel; Owner=$name; Field=$leaf.Name; Value=$value }) }
      }
    }
  }
}
$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# Wave 8 Batch 373a: Def static audit')
$lines.Add('')
$lines.Add('Method: all XML files in both trees parsed read-only with System.Xml, DTD prohibited and resolver disabled. Def count means direct element children of a document whose root is Defs, including abstract or unnamed entries; patches and translations are not counted. Trees are separate snapshots, not additive.')
foreach ($set in $sets) {
 $items = @($records | Where-Object { $_.Set -eq $set })
 $lines.Add('')
 $named = @($items | Where-Object { $_.Name }); $lines.Add("## $set : $($files[$set]) XML files, $($items.Count) Def elements, $($named.Count) named")
 $lines.Add('')
 $lines.Add('| Type | Count |')
 $lines.Add('|---|---:|')
 foreach ($g in ($items | Group-Object Type | Sort-Object Name)) { $lines.Add("| $($g.Name) | $($g.Count) |") }
 $lines.Add('')
 $lines.Add('| File | Type | Count |')
 $lines.Add('|---|---|---:|')
 foreach ($g in ($items | Group-Object File,Type | Sort-Object Name)) { $x=$g.Group[0]; $lines.Add("| $($x.File) | $($x.Type) | $($g.Count) |") }
 $lines.Add('')
 $lines.Add('### Def inventory (type, name, source)')
 foreach ($x in ($items | Sort-Object File,Type,Name)) { $lines.Add("- $($x.Type) / $($x.Name) / $($x.File) / Abstract=$($x.Abstract)") }
 $known=@{}; foreach ($x in $items) { if ($x.Name) { $known[$x.Name]=$true } }
 $missing=@($refs | Where-Object { $_.Set -eq $set -and -not $known.ContainsKey($_.Value) })
 $lines.Add('')
 $lines.Add("### Candidate unresolved INH_ leaf values: $($missing.Count)")
 $lines.Add('This is a conservative lexical inventory, not a complete typed cross-reference validator: leaf strings may be non-Def values, and external/vanilla references, patches, inheritance, list keys and conditional DLC resolution are not validated.')
 foreach ($x in $missing) { $lines.Add("- $($x.File) / $($x.Owner) / $($x.Field) = $($x.Value)") }
}
$lines.Add('')
$lines.Add('## 758 versus 688')
$lines.Add('Stage-Mod175036.ps1 describes 688 as the generated batch129b content, before later staging additions and replacements. The per-file and per-Def inventory above is the current snapshot; the historic baseline and subsequent changes must be compared by Def identity before attributing the numeric difference. The present 760 elements include two unnamed abstract templates, leaving 758 named elements. A subtraction alone does not establish 70 additions; the full identity reconciliation remains incomplete.')
$lines.Add('')
$lines.Add('Build: Build-1.7.ps1 -WithWorld -WithColony, dedicated work/build-codex-w8/b-373a; exit 0, no compiler diagnostics, RimWorld 1.7.5041 rev1065.')
[IO.Directory]::CreateDirectory((Split-Path $out)) | Out-Null
[IO.File]::WriteAllLines($out, $lines, (New-Object System.Text.UTF8Encoding($false)))
Write-Output "Report: $out"
