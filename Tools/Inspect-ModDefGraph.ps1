param(
    [string]$InputRoot = (Join-Path $PSScriptRoot '..\work\staging-mods-175036'),
    [string]$OutputPath = (Join-Path $PSScriptRoot '..\work\codex-terra-wave14\662a-ModDefDependencyGraph.md')
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $InputRoot).Path.TrimEnd('\')
$files = @(Get-ChildItem -LiteralPath $root -Recurse -File -Filter '*.xml' | Sort-Object FullName)
$defs = New-Object 'System.Collections.Generic.List[object]'
$filesWithDefs = 0
foreach ($file in $files) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($file.FullName, $settings)
    try {
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        $doc.Load($reader)
    } finally { $reader.Dispose() }
    if ($null -eq $doc.DocumentElement) { continue }
    $nodes = @()
    if ($doc.DocumentElement.Name -eq 'Defs') { $filesWithDefs++; $nodes = @($doc.DocumentElement.ChildNodes) }
    elseif ($doc.DocumentElement.Name -eq 'Patch') { $nodes = @($doc.SelectNodes('//value/*[defName and (../preceding-sibling::xpath[normalize-space(.)="Defs" or normalize-space(.)="/Defs"])]')) }
    foreach ($node in $nodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        $nameNode = $node.SelectSingleNode('./defName')
        $name = if ($null -ne $nameNode) { $nameNode.InnerText.Trim() } else { '' }
        $defs.Add([pscustomobject]@{ Id = $defs.Count; Type = $node.Name; Name = $name; Template = $node.GetAttribute('Name'); Parent = $node.GetAttribute('ParentName'); Abstract = $node.GetAttribute('Abstract'); File = $file.FullName.Substring($root.Length + 1); Node = $node })
    }
}
$byTemplate = @{}
$targets = @('ThingDef','XenotypeDef','IncidentDef','FactionDef','ResearchProjectDef')
$byName = @{}
foreach ($d in $defs) {
    if ($d.Template) { if (-not $byTemplate.ContainsKey($d.Template)) { $byTemplate[$d.Template] = New-Object 'System.Collections.Generic.List[object]' }; $byTemplate[$d.Template].Add($d) }
    if ($d.Name -and $targets -contains $d.Type) { if (-not $byName.ContainsKey($d.Name)) { $byName[$d.Name] = New-Object 'System.Collections.Generic.List[object]' }; $byName[$d.Name].Add($d) }
}
$parents = New-Object 'System.Collections.Generic.List[object]'
$refs = New-Object 'System.Collections.Generic.List[object]'
foreach ($d in $defs) {
    if ($d.Parent) {
        if ($byTemplate.ContainsKey($d.Parent)) { foreach ($p in $byTemplate[$d.Parent]) { $parents.Add([pscustomobject]@{ From=$d.Id; To=$p.Id; Name=$d.Parent }) } }
        else { $parents.Add([pscustomobject]@{ From=$d.Id; To=-1; Name=$d.Parent }) }
    }
    if ($targets -notcontains $d.Type) { continue }
    foreach ($leaf in $d.Node.SelectNodes('.//*[not(*)]')) {
        if ($leaf.Name -eq 'defName') { continue }
        $value = $leaf.InnerText.Trim()
        if ($byName.ContainsKey($value)) {
            $parts = New-Object 'System.Collections.Generic.List[string]'
            $cursor = $leaf
            while ($null -ne $cursor -and $cursor -ne $d.Node) { $parts.Insert(0,$cursor.Name); $cursor = $cursor.ParentNode }
            foreach ($target in $byName[$value]) { $refs.Add([pscustomobject]@{ From=$d.Id; To=$target.Id; Path=($parts -join '/'); Value=$value }) }
        }
    }
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Mod Def dependency graph')
$lines.Add('')
$lines.Add(('XML files: {0}; Defs-root files: {1}; definition elements: {2}; named definitions: {3}.' -f $files.Count,$filesWithDefs,$defs.Count,@($defs | Where-Object { $_.Name }).Count))
$lines.Add('Definitions include abstract templates, conditional files and direct patch additions to Defs; no patch application, inheritance expansion, DLC activation or game loading is simulated. IDs are local to this report.')
$lines.Add('ParentName matches local Name attributes; missing parents are external or unresolved, and duplicate names can produce multiple candidate edges. Reference edges are lexical candidates: a leaf value exactly matches a local defName of one of the five selected types. They may include false positives, omit external references and inherited or patched values, and do not establish runtime validity.')
$lines.Add('')
$lines.Add('## Definition inventory')
$lines.Add('')
$lines.Add('| ID | Type | defName | Name | ParentName | Abstract | File |')
$lines.Add('|---:|---|---|---|---|---|---|')
foreach ($d in $defs) { $lines.Add(('| {0} | {1} | {2} | {3} | {4} | {5} | {6} |' -f $d.Id,$d.Type,$d.Name,$d.Template,$d.Parent,$d.Abstract,$d.File)) }
$lines.Add('')
$lines.Add(('## ParentName edges ({0})' -f $parents.Count))
$lines.Add('')
$lines.Add('| Child ID | Parent ID | Parent Name |')
$lines.Add('|---:|---:|---|')
foreach ($e in $parents) { $to = if ($e.To -lt 0) { 'external/unresolved' } else { [string]$e.To }; $lines.Add(('| {0} | {1} | {2} |' -f $e.From,$to,$e.Name)) }
$lines.Add('')
$lines.Add('```mermaid')
$lines.Add('graph LR')
foreach ($e in $parents) { if ($e.To -ge 0) { $lines.Add(('  d{0} --> d{1}' -f $e.From,$e.To)) } else { $lines.Add(('  d{0} -.-> x{0}["external or unresolved"]' -f $e.From)) } }
$lines.Add('```')
$lines.Add('')
$lines.Add(('## Reference candidates ({0})' -f $refs.Count))
$lines.Add('')
$lines.Add('| Source ID | Target ID | XML path | Value |')
$lines.Add('|---:|---:|---|---|')
foreach ($e in $refs) { $lines.Add(('| {0} | {1} | {2} | {3} |' -f $e.From,$e.To,$e.Path,$e.Value)) }
$lines.Add('')
$lines.Add('```mermaid')
$lines.Add('graph LR')
foreach ($e in @($refs | Sort-Object From,To -Unique)) { $lines.Add(('  d{0} --> d{1}' -f $e.From,$e.To)) }
$lines.Add('```')
$destination = [System.IO.Path]::GetFullPath($OutputPath)
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($destination)) | Out-Null
[System.IO.File]::WriteAllLines($destination, $lines, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ('PASS xml={0} def_files={1} definitions={2} parents={3} references={4} output={5}' -f $files.Count,$filesWithDefs,$defs.Count,$parents.Count,$refs.Count,$destination)
