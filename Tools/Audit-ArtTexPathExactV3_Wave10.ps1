param(
    [string]$Root = 'C:\Inheritance\work\staging-mods-175036',
    [string]$Report = 'C:\Inheritance\work\codex-sprint-20261219-wave10\477a-ArtTexPathExactV3Report.md'
)
$ErrorActionPreference = 'Stop'
if ($Root -match '(?i)(^|[\\/])anomaly([\\/]|$)') { throw 'Anomaly input is prohibited.' }
$files = @(Get-ChildItem -LiteralPath $Root -Recurse -File)
if (@($files | Where-Object { $_.FullName -match '(?i)(^|[\\/])anomaly([\\/]|$)' }).Count -gt 0) { throw 'Anomaly input is prohibited.' }
$pngs = @($files | Where-Object { $_.Extension -ieq '.png' } | Sort-Object FullName)
$refs = New-Object 'System.Collections.Generic.List[object]'
foreach ($file in @($files | Where-Object { $_.Extension -ieq '.xml' } | Sort-Object FullName)) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $doc = New-Object System.Xml.XmlDocument
    $doc.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($file.FullName, $settings)
    try { $doc.Load($reader) } finally { $reader.Dispose() }
    foreach ($node in $doc.SelectNodes('//*[local-name()="texPath"]')) {
        $refs.Add([pscustomobject]@{ File = $file.FullName; Path = $node.InnerText.Trim() })
    }
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# 477a Art texPath audit: preliminary inventory')
$lines.Add('')
$lines.Add('Status: INCOMPLETE. Local textual matching is an inventory, not a five-category determination. Vanilla, external dependencies, inherited graphics, stack-count naming, non-texPath and code references require further evidence. No unused or broken status is asserted.')
$lines.Add(('PNG physical files: {0}; texPath occurrences: {1}' -f $pngs.Count, $refs.Count))
$lines.Add('')
$lines.Add('## texPath occurrences')
foreach ($ref in $refs) {
    $path = $ref.Path.Replace('\','/').TrimStart('/')
    $found = @($pngs | Where-Object { $p = $_.FullName.Replace('\','/'); $p.EndsWith('/Textures/' + $path + '.png', [StringComparison]::OrdinalIgnoreCase) -or $p -match ('(?i)/Textures/' + [regex]::Escape($path) + '_(north|south|east|west)\.png$') })
    $lines.Add(('- `{0}` — `{1}` — local candidates: {2}' -f $ref.File, $ref.Path, $found.Count))
}
$lines.Add('')
$lines.Add('## PNG physical inventory')
foreach ($png in $pngs) { $lines.Add(('- `{0}`' -f $png.FullName)) }
[System.IO.File]::WriteAllLines($Report, $lines.ToArray(), (New-Object System.Text.UTF8Encoding($false)))
Write-Output ('Inventory written: {0} PNG, {1} texPath occurrences' -f $pngs.Count, $refs.Count)
