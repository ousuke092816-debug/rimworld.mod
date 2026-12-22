param([Parameter(Mandatory=$true,Position=0)][string]$Path)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
function Read-XmlSafe([System.IO.TextReader]$InputReader) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($InputReader, $settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader); return ,$doc }
    finally { $reader.Dispose(); $InputReader.Dispose() }
}
$full = (Resolve-Path -LiteralPath $Path).ProviderPath
if ([IO.Path]::GetExtension($full) -ine '.rws') { throw 'Input must have a .rws extension.' }
$stream = New-Object System.IO.FileStream($full, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
$doc = Read-XmlSafe (New-Object System.IO.StreamReader($stream, $true))
if ($doc.DocumentElement.Name -ne 'savegame') { throw 'Not a RimWorld savegame XML document.' }
$source = Join-Path (Split-Path $PSScriptRoot -Parent) 'Source'
$expected = @{}
$known = @{}
foreach ($f in Get-ChildItem -LiteralPath $source -Filter '*.cs' -Recurse) {
    $s = [IO.File]::ReadAllText($f.FullName)
    $ns = [regex]::Match($s, 'namespace\s+(Inheritance\.(?:Core|World|Colony))\b')
    if ($ns.Success) {
        foreach ($m in [regex]::Matches($s, '\bclass\s+(\w+)\s*:\s*(WorldComponent|GameComponent|MapComponent)\b')) { $expected[$ns.Groups[1].Value + '.' + $m.Groups[1].Value] = $m.Groups[2].Value }
    }
    foreach ($m in [regex]::Matches($s, '"(INH_[A-Za-z0-9_]+)"')) { $known[$m.Groups[1].Value] = $true }
}
$nodes = $doc.SelectNodes("//*[local-name()='components']/*[@Class and starts-with(@Class,'Inheritance.')]")
$found = @{}
foreach ($n in $nodes) { $c = $n.GetAttribute('Class'); if (-not $found.ContainsKey($c)) { $found[$c] = 0 }; $found[$c]++ }
$header = $doc.SelectNodes("//*[local-name()='components']/*[@Class='Inheritance.Core.CoreWorldComponent']/inheritanceHeader/schemaVersion")
' # Save inspection'.Trim()
''
'- Input: ' + $full
'- Schema: ' + $(if ($header.Count -eq 1) { $header[0].InnerText } else { 'unavailable or ambiguous (' + $header.Count + ')' })
'- Registry: source-derived component declarations; map components are per map and may be absent.'
'- Components: ' + $nodes.Count + ' instances; ' + $expected.Count + ' expected types'
''
'## Component presence'
foreach ($name in ($expected.Keys | Sort-Object)) { $count = 0; if ($found.ContainsKey($name)) { $count = $found[$name] }; '- ' + $name + ' (' + $expected[$name] + '): ' + $count }
foreach ($name in ($found.Keys | Sort-Object)) { if (-not $expected.ContainsKey($name)) { '- Unregistered component: ' + $name + ' (' + $found[$name] + ')' } }
''
'## Campaign and treaties'
$campaigns = $doc.SelectNodes("//*[local-name()='components']/*[@Class='Inheritance.World.RimWorld17InheritanceRuntimeHost']/inheritanceRuntimeCampaign")
if ($campaigns.Count -eq 1 -and $campaigns[0].InnerText) {
    try {
        $outer = Read-XmlSafe (New-Object IO.StringReader($campaigns[0].InnerText))
        if ($outer.DocumentElement.Name -ne 'CampaignSnapshot') { throw 'Unexpected snapshot root' }
        $raw = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($outer.DocumentElement.InnerText))
        $pos = 0; $parts = @()
        for ($i = 0; $i -lt 7; $i++) { $colon = $raw.IndexOf(':', $pos); if ($colon -lt 0) { throw 'Invalid frame' }; $len = [int]::Parse($raw.Substring($pos, $colon - $pos)); if ($len -lt 0 -or $colon + 1 + $len -gt $raw.Length) { throw 'Invalid frame length' }; $parts += [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($raw.Substring($colon + 1, $len))); $pos = $colon + 1 + $len }
        if ($pos -ne $raw.Length) { throw 'Extra snapshot data' }
        $world = Read-XmlSafe (New-Object IO.StringReader($parts[4]))
        $cityCount = $world.SelectSingleNode('/*/cityCount')
        if ($null -eq $cityCount) { throw 'cityCount missing' }
        '- Cities: ' + $cityCount.InnerText + ' (saved campaign world cityCount; expected 24)'
        '- Snapshot digest: not validated by this inspector.'
    } catch { '- Cities: unavailable (snapshot decode failed: ' + $_.Exception.Message + ')' }
} else { '- Cities: unavailable (campaign snapshot absent or ambiguous)' }
$treaty = $doc.SelectNodes("//*[local-name()='components']/*[@Class='Inheritance.World.RimWorld17SixNationTreatyController']")
if ($treaty.Count -eq 1) { $list = $treaty[0].SelectSingleNode('INH_Treaty_SignedKeys'); if ($null -eq $list) { '- Treaties: key absent (default may be empty)' } else { '- Treaties: ' + $list.SelectNodes('li').Count + ' (saved signed keys)' } } else { '- Treaties: unavailable (controller absent or ambiguous)' }
''
'## Key observations'
'- Unknown means absent from literal INH_ strings in current source; generated keys and older versions can be valid.'
$unknown = @{}; $duplicates = @()
foreach ($n in $nodes) {
    $counts = @{}
    foreach ($child in $n.ChildNodes) { if ($child.NodeType -ne [Xml.XmlNodeType]::Element) { continue }; $key = $child.Name; if ($key.StartsWith('INH_')) { if (-not $known.ContainsKey($key)) { $unknown[$key] = $true }; if (-not $counts.ContainsKey($key)) { $counts[$key] = 0 }; $counts[$key]++ } }
    foreach ($k in $counts.Keys) { if ($counts[$k] -gt 1) { $duplicates += ($n.GetAttribute('Class') + '/' + $k + ': ' + $counts[$k]) } }
}
if ($unknown.Count -eq 0) { '- Unknown top-level INH_ keys: none' } else { foreach ($k in ($unknown.Keys | Sort-Object)) { '- Unknown top-level key: ' + $k } }
if ($duplicates.Count -eq 0) { '- Duplicate top-level INH_ keys per component: none' } else { foreach ($d in $duplicates) { '- Duplicate: ' + $d } }
'- These observations do not validate all values, nested keys, references, or save compatibility.'
'\n' | Out-Null
