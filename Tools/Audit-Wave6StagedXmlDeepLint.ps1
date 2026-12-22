[CmdletBinding()]
param(
    [string]$StageRoot = 'C:\Inheritance\work\staging-mods-175036',
    [string]$GameDataRoot = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Data',
    [string]$ReportPath = 'C:\Inheritance\work\codex-sprint-20261216-wave6\274a-StagedXmlDeepLint.md',
    [string[]]$Dlc = @('Royalty','Ideology','Biotech','Odyssey'),
    [double]$ExtremeCost = 100000
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$allowed = @('Royalty','Ideology','Biotech','Odyssey')
foreach ($d in $Dlc) { if ($allowed -cnotcontains $d) { throw "Unsupported DLC: $d" } }
if ($ExtremeCost -le 0 -or [double]::IsNaN($ExtremeCost) -or [double]::IsInfinity($ExtremeCost)) { throw 'ExtremeCost must be finite and positive.' }
$stage = [IO.Path]::GetFullPath($StageRoot).TrimEnd('\')
$data = [IO.Path]::GetFullPath($GameDataRoot).TrimEnd('\')
$report = [IO.Path]::GetFullPath($ReportPath)
$workspace = [IO.Path]::GetFullPath((Split-Path $PSScriptRoot -Parent)).TrimEnd('\')
if (-not $report.StartsWith(($workspace + '\work\'), [StringComparison]::OrdinalIgnoreCase)) { throw 'Report must be under workspace work directory.' }
foreach ($root in @($stage,$data)) {
    if ($report.Equals($root, [StringComparison]::OrdinalIgnoreCase) -or $report.StartsWith(($root + '\'), [StringComparison]::OrdinalIgnoreCase)) { throw 'Report cannot be written inside an input tree.' }
}
if ($report -match '(?i)^C:\\Inheritance\\work\\(?:staging-mods-175036|local-strata-batch[^\\]*)(?:\\|$)') { throw 'Report cannot be written under a protected work tree.' }
for ($parent = Split-Path $report -Parent; $parent -and (Test-Path -LiteralPath $parent); $parent = Split-Path $parent -Parent) {
    if (((Get-Item -LiteralPath $parent -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw 'Report path contains a reparse point.' }
}
if (!(Test-Path -LiteralPath $stage -PathType Container) -or !(Test-Path -LiteralPath $data -PathType Container)) { throw 'Missing input directory.' }
if (Test-Path -LiteralPath $report) { throw 'Report already exists; preserve prior evidence.' }

function Read-SafeXml([string]$Path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($Path, $settings)
    try {
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        $doc.Load($reader)
        return ,$doc
    } finally { $reader.Dispose() }
}
function Rel([string]$Path, [string]$Root) { return $Path.Substring($Root.Length).TrimStart('\').Replace('\','/') }
function Loc([System.Xml.XmlNode]$Node) {
    $parts = New-Object 'System.Collections.Generic.List[string]'
    while ($null -ne $Node -and $Node.NodeType -eq [System.Xml.XmlNodeType]::Element) {
        $index = 1; $p = $Node.PreviousSibling
        while ($null -ne $p) { if ($p.NodeType -eq [System.Xml.XmlNodeType]::Element -and $p.LocalName -ceq $Node.LocalName) { $index++ }; $p = $p.PreviousSibling }
        $parts.Insert(0, ($Node.LocalName + '[' + $index + ']')); $Node = $Node.ParentNode
    }
    return '/' + ($parts -join '/')
}
function Gate([System.Xml.XmlNode]$Node, [string[]]$FolderGate) {
    $set = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
    foreach ($x in $FolderGate) { [void]$set.Add($x) }
    while ($null -ne $Node -and $Node.NodeType -eq [System.Xml.XmlNodeType]::Element) {
        if ($Node.LocalName -ceq 'match' -and $Node.ParentNode -is [System.Xml.XmlElement] -and $Node.ParentNode.GetAttribute('Class') -ceq 'PatchOperationFindMod') {
            foreach ($mod in @($Node.ParentNode.SelectNodes('mods/li'))) {
                foreach ($x in $allowed) { if ($mod.InnerText.Trim() -ceq $x) { [void]$set.Add($x) } }
            }
        }
        foreach ($attr in @('MayRequire','MayRequireAnyOf','IfModActive')) {
            if ($Node.HasAttribute($attr)) {
                $v = $Node.GetAttribute($attr)
                if ($v -match '(?i)(?:Ludeon\.RimWorld\.)?Anomaly') { throw "Anomaly DLC input rejected: $v" }
                # AnyOf is deliberately not treated as a guaranteed gate.
                if ($attr -ne 'MayRequireAnyOf') { foreach ($x in $allowed) { if ($v -match ('(?i)(?:^|[,\s])Ludeon\.RimWorld\.' + $x + '(?:$|[,\s])')) { [void]$set.Add($x) } } }
            }
        }
        $Node = $Node.ParentNode
    }
    return ,$set
}
function New-Index { return ,(New-Object 'System.Collections.Generic.Dictionary[string,object]' ([StringComparer]::Ordinal)) }
function Add-Index($Index, [string]$Key, $Value) {
    if ([string]::IsNullOrWhiteSpace($Key)) { return }
    if (!$Index.ContainsKey($Key)) { $Index.Add($Key, (New-Object 'System.Collections.Generic.List[object]')) }
    $Index[$Key].Add($Value)
}
$findings = New-Object 'System.Collections.Generic.List[object]'
function Finding([string]$Kind,[string]$File,[string]$Location,[string]$Detail) {
    $findings.Add([pscustomobject]@{ Kind=$Kind; File=$File; Location=$Location; Detail=$Detail })
}
$stageFiles = @(Get-ChildItem -LiteralPath $stage -Recurse -File -Filter '*.xml' | Sort-Object FullName)
if ($stageFiles.Count -eq 0) { throw 'No staged XML files found.' }
$initialHashes = @{}
foreach ($f in $stageFiles) { $initialHashes[$f.FullName] = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash }
$docs = New-Object 'System.Collections.Generic.List[object]'
$folderGates = @{}
foreach ($f in $stageFiles) {
    $relative = Rel $f.FullName $stage
    try { $doc = Read-SafeXml $f.FullName } catch { Finding 'XML parse error' $relative '/' $_.Exception.Message; continue }
    foreach ($a in @($doc.SelectNodes('//@MayRequire | //@MayRequireAnyOf | //@IfModActive | //@IfModNotActive'))) {
        if ($a.Value -match '(?i)(?:Ludeon\.RimWorld\.)?Anomaly') { throw "Anomaly DLC input rejected in $relative : $($a.Value)" }
    }
    $docs.Add([pscustomobject]@{ File=$f; Relative=$relative; Doc=$doc })
    if ($f.Name -ieq 'LoadFolders.xml') {
        foreach ($li in @($doc.SelectNodes('/loadFolders/v1.7/li[@IfModActive]'))) {
            $gate = Gate $li @()
            if ($gate.Count -gt 0) {
                $folder = [IO.Path]::GetFullPath((Join-Path $f.DirectoryName $li.InnerText.Trim())).TrimEnd('\')
                $folderGates[$folder] = @($gate)
            }
        }
    }
}
function Folder-Gates([string]$Path) {
    $out = New-Object 'System.Collections.Generic.List[string]'
    foreach ($key in $folderGates.Keys) { if ($Path.StartsWith(($key + '\'), [StringComparison]::OrdinalIgnoreCase)) { foreach ($g in $folderGates[$key]) { $out.Add($g) } } }
    return ,$out.ToArray()
}
$names = New-Index
$defs = New-Index
$officialCount = 0
foreach ($pack in (@('Core') + $Dlc)) {
    $defsDir = Join-Path (Join-Path $data $pack) 'Defs'
    if (!(Test-Path -LiteralPath $defsDir -PathType Container)) { throw "Missing official definitions: $defsDir" }
    foreach ($f in @(Get-ChildItem -LiteralPath $defsDir -Recurse -File -Filter '*.xml')) {
        $doc = Read-SafeXml $f.FullName; $officialCount++
        $folderGate = if ($pack -eq 'Core') { @() } else { @($pack) }
        foreach ($node in @($doc.SelectNodes('/Defs/*'))) {
            # Other official packs contain conditional cross-DLC entries. Do not index
            # entries requiring the excluded pack, even when present outside its folder.
            if (@($node.Attributes | Where-Object { $_.Name -in @('MayRequire','MayRequireAnyOf','IfModActive','IfModNotActive') -and $_.Value -match '(?i)(?:Ludeon\.RimWorld\.)?Anomaly' }).Count -gt 0) { continue }
            $g = Gate $node $folderGate
            $entry = [pscustomobject]@{ Node=$node; File=('official/' + $pack + '/' + (Rel $f.FullName $defsDir)); Gate=$g; Official=$true }
            if ($node.HasAttribute('Name')) { Add-Index $names $node.GetAttribute('Name') $entry }
            $dn = $node.SelectSingleNode('defName'); if ($null -ne $dn) { Add-Index $defs $dn.InnerText.Trim() $entry }
        }
    }
}
foreach ($item in $docs) {
    $fg = Folder-Gates $item.File.FullName
    foreach ($node in @($item.Doc.SelectNodes('/Defs/* | //value/*[defName]'))) {
        $entry = [pscustomobject]@{ Node=$node; File=$item.Relative; Gate=(Gate $node $fg); Official=$false }
        if ($node.HasAttribute('Name')) { Add-Index $names $node.GetAttribute('Name') $entry }
        $dn = $node.SelectSingleNode('defName'); if ($null -ne $dn) { Add-Index $defs $dn.InnerText.Trim() $entry }
    }
}
$textureRoots = @()
foreach ($dir in @(Get-ChildItem -LiteralPath $stage -Recurse -Directory -Filter Textures)) { $textureRoots += $dir.FullName }
foreach ($pack in (@('Core') + $Dlc)) { $p = Join-Path (Join-Path $data $pack) 'Textures'; if (Test-Path -LiteralPath $p -PathType Container) { $textureRoots += $p } }
$textures = New-Index
foreach ($root in $textureRoots) {
    foreach ($f in @(Get-ChildItem -LiteralPath $root -Recurse -File | Where-Object { $_.Extension -imatch '^\.(png|jpg|jpeg|tga|dds)$' })) {
        $relativeTexture = Rel $f.FullName $root
        $key = $relativeTexture.Substring(0, $relativeTexture.Length - $f.Extension.Length)
        Add-Index $textures $key $f.FullName
    }
}
$edges = New-Index
$recipeCount = 0; $pathCount = 0; $parentCount = 0; $defCount = 0; $costCount = 0
foreach ($item in $docs) {
    $fg = Folder-Gates $item.File.FullName
    foreach ($node in @($item.Doc.SelectNodes('//*[@ParentName]'))) {
        $parentCount++; $name = $node.GetAttribute('ParentName'); $loc = Loc $node; $g = Gate $node $fg
        if (!$names.ContainsKey($name)) { Finding 'Parent unresolved' $item.Relative $loc $name; continue }
        $compatible = @($names[$name] | Where-Object { $_.Node.LocalName -ceq $node.LocalName })
        if ($compatible.Count -eq 0) { Finding 'Parent type mismatch' $item.Relative $loc $name; continue }
        $available = $false
        foreach ($candidate in $compatible) { $ok = $true; foreach ($d in $candidate.Gate) { if (!$g.Contains($d)) { $ok = $false } }; if ($ok) { $available = $true } }
        if (!$available) { Finding 'Parent DLC gate candidate' $item.Relative $loc ($name + ' requires ' + (($compatible | ForEach-Object { @($_.Gate) -join '+' }) -join ' or ')) }
    }
    foreach ($dn in @($item.Doc.SelectNodes('/Defs/*/defName | //value/*/defName'))) {
        $defCount++; $n = $dn.InnerText.Trim()
        if ($n -cnotmatch '^[A-Za-z_][A-Za-z0-9_]*$') { Finding 'defName pattern' $item.Relative (Loc $dn) $n }
    }
    foreach ($node in @($item.Doc.SelectNodes('//*'))) {
        $loc = $null
        if ($node.LocalName -imatch '(texPath|iconPath)$' -and !$node.HasChildNodes) { continue }
        if ($node.LocalName -imatch '(texPath|iconPath)$' -and $node.SelectNodes('*').Count -eq 0) {
            $pathCount++; $v = $node.InnerText.Trim().Replace('\','/'); $found = $false
            if ($v -and $v -notmatch '(^/|\.\.|:)' ) {
                if ($v -imatch '\.(png|jpg|jpeg|tga|dds)$') { $v = $v.Substring(0, $v.LastIndexOf('.')) }
                foreach ($key in @($v,($v+'_north'),($v+'_south'),($v+'_east'),($v+'_west'))) { if ($textures.ContainsKey($key)) { $found = $true } }
            }
            if (!$found) { Finding 'Texture unresolved (bundles unknown)' $item.Relative (Loc $node) $v }
        }
        if ($node.LocalName -ceq 'costList') {
            foreach ($cost in @($node.SelectNodes('*'))) {
                $costCount++; $number = 0.0; $raw = $cost.InnerText.Trim()
                $valid = [double]::TryParse($raw, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref]$number)
                if (!$valid -or [double]::IsNaN($number) -or [double]::IsInfinity($number)) { Finding 'Cost nonnumeric' $item.Relative (Loc $cost) $raw }
                elseif ($number -lt 0) { Finding 'Cost negative' $item.Relative (Loc $cost) $raw }
                elseif ($number -ge $ExtremeCost) { Finding 'Cost extreme candidate' $item.Relative (Loc $cost) $raw }
            }
        }
        # Only exact references to indexed DLC-gated defNames: text leaves and cost/product element names.
        $refs = New-Object 'System.Collections.Generic.List[string]'
        if ($node.SelectNodes('*').Count -eq 0) { $refs.Add($node.InnerText.Trim()) }
        if ($null -ne $node.ParentNode -and $node.ParentNode.LocalName -in @('costList','products')) { $refs.Add($node.LocalName) }
        foreach ($ref in $refs) {
            if (!$defs.ContainsKey($ref)) { continue }
            $all = @($defs[$ref]); if (@($all | Where-Object { $_.Gate.Count -eq 0 }).Count -gt 0) { continue }
            $g = Gate $node $fg; $safe = $false
            foreach ($target in $all) { $ok = $true; foreach ($d in $target.Gate) { if (!$g.Contains($d)) { $ok = $false } }; if ($ok) { $safe = $true } }
            if (!$safe) { Finding 'MayRequire candidate' $item.Relative (Loc $node) ($ref + ' (definitions: ' + (($all | ForEach-Object { @($_.Gate) -join '+' } | Select-Object -Unique) -join ', ') + ')') }
        }
    }
    foreach ($recipe in @($item.Doc.SelectNodes('/Defs/RecipeDef | //value/RecipeDef'))) {
        $recipeCount++; $dn = $recipe.SelectSingleNode('defName'); $rname = if ($dn) { $dn.InnerText.Trim() } else { '(unnamed)' }
        foreach ($ingredient in @($recipe.SelectNodes('ingredients/li/filter/thingDefs/li'))) {
            foreach ($product in @($recipe.SelectNodes('products/*'))) {
                $from = $ingredient.InnerText.Trim(); $to = $product.LocalName
                Add-Index $edges $from ([pscustomobject]@{ To=$to; Recipe=$rname; File=$item.Relative; Location=(Loc $recipe) })
            }
        }
    }
}
# Enumerate edges that can reach their source; this reports all cycle-participating edges,
# including self-loops, without treating an ordinary ingredient/product chain as an error.
foreach ($from in @($edges.Keys | Sort-Object)) {
    foreach ($edge in $edges[$from]) {
        $todo = New-Object 'System.Collections.Generic.Stack[string]'; $todo.Push($edge.To)
        $visited = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal); $cycle = $false
        while ($todo.Count -gt 0) {
            $current = $todo.Pop(); if ($current -ceq $from) { $cycle = $true; break }
            if (!$visited.Add($current) -or !$edges.ContainsKey($current)) { continue }
            foreach ($next in $edges[$current]) { $todo.Push($next.To) }
        }
        if ($cycle) { Finding 'Recipe cycle candidate' $edge.File $edge.Location ($from + ' -> ' + $edge.To + ' via ' + $edge.Recipe) }
    }
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 274a: staged XML static deep audit')
$lines.Add(''); $lines.Add('Static candidates only; not an in-game ConfigErrors run or final acceptance.')
$lines.Add('')
$lines.Add(('- Staged XML: {0} discovered, {1} parsed; official Defs XML parsed: {2}.' -f $stageFiles.Count,$docs.Count,$officialCount))
$lines.Add(('- DLC indexed: {0}; core included; excluded DLC input is rejected.' -f ($Dlc -join ', ')))
$lines.Add(('- Checks: {0} ParentName, {1} defName, {2} texture/icon paths, {3} cost entries, {4} RecipeDef.' -f $parentCount,$defCount,$pathCount,$costCount,$recipeCount))
$lines.Add(('- defName heuristic: ASCII `^[A-Za-z_][A-Za-z0-9_]*$`; extreme cost threshold: >= {0} (heuristic, not engine limit).' -f $ExtremeCost))
$lines.Add('- Locations are element XPath with same-name sibling indices. DLC folder gates use staged v1.7 LoadFolders, explicit ancestor gates and recognized PatchOperationFindMod match branches; MayRequireAnyOf is not assumed sufficient.')
$lines.Add('- Parent lookup includes staged and installed Core/selected DLC XML; exact name and XML tag required. Load order, patches, inheritance merges and mod interactions are not simulated.')
$lines.Add('- Parent type mismatches are candidates: a mod-provided derived Def class can legitimately inherit from a differently named base XML element; this audit does not resolve CLR inheritance.')
$lines.Add('- Texture lookup covers loose files in staged/official Textures folders, exact or directional suffixes; packed vanilla assets cannot be inspected here. Unresolved is not proof of missing asset; graphic classes, casing and DLC activation need native review.')
$lines.Add('- Recipe graph includes explicit `ingredients/li/filter/thingDefs/li` -> `products/*` edges from staged RecipeDef only; a cycle is a gameplay review candidate, not necessarily ConfigErrors. Category filters, inherited/patch-generated recipes and vanilla recipes are outside coverage.')
$lines.Add('- MayRequire detection checks exact leaf values and cost/product keys against indexed staged and official DLC-gated defNames; it is heuristic and may include unrelated text. Fields, class references, patches, gated inheritance and other mod dependencies require separate review.')
$lines.Add('- Every staged XML is parsed, including translations, About, patches and load folders; semantic checks apply only where the stated patterns occur. No source XML was modified.')
$lines.Add(''); $lines.Add('## Counts')
if ($findings.Count -eq 0) { $lines.Add('- No candidates under these rules.') }
foreach ($group in @($findings | Group-Object Kind | Sort-Object Name)) { $lines.Add(('- {0}: {1}' -f $group.Name,$group.Count)) }
foreach ($kind in @('XML parse error','Parent unresolved','Parent type mismatch','Parent DLC gate candidate','defName pattern','Texture unresolved (bundles unknown)','Recipe cycle candidate','Cost nonnumeric','Cost negative','Cost extreme candidate','MayRequire candidate')) {
    if (@($findings | Where-Object { $_.Kind -eq $kind }).Count -eq 0) { $lines.Add(('- {0}: 0' -f $kind)) }
}
$lines.Add(''); $lines.Add('## Findings')
foreach ($group in @($findings | Group-Object Kind | Sort-Object Name)) {
    $lines.Add(''); $lines.Add(('### {0} ({1})' -f $group.Name,$group.Count))
    foreach ($f in @($group.Group | Sort-Object File,Location,Detail)) {
        $detail = ($f.Detail -replace '[\r\n]+',' ' -replace '\|','\|')
        $lines.Add(('- `{0}` `{1}`: {2}' -f $f.File,$f.Location,$detail))
    }
}
$lines.Add(''); $lines.Add('## Staged input inventory (SHA-256)')
foreach ($f in $stageFiles) {
    $finalHash = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash
    if ($initialHashes[$f.FullName] -cne $finalHash) { throw "Staged input changed during audit: $($f.FullName)" }
    $lines.Add(('- `{0}` `{1}`' -f (Rel $f.FullName $stage),$finalHash.ToLowerInvariant()))
}
if (@(Get-ChildItem -LiteralPath $stage -Recurse -File -Filter '*.xml').Count -ne $stageFiles.Count) { throw 'Staged XML inventory changed during audit.' }
New-Item -ItemType Directory -Path (Split-Path $report -Parent) -Force | Out-Null
[IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ("Parsed $($docs.Count)/$($stageFiles.Count); candidates $($findings.Count); report $report")
