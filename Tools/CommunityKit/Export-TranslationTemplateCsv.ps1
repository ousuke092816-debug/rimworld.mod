param([string]$OutputPath = (Join-Path $PSScriptRoot '..\..\work\codex-terra-wave22\865a-All8LocalesMatrix.csv'))
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..\..\Docs\CommunityKit\Locales'
$languages = @('ChineseTraditional','French','German','Italian','Korean','PortugueseBrazilian','Russian','Spanish')
$parts = @('Core100','Extended200')
$maps = @{}
$keysByPart = @{}
$missing = New-Object 'System.Collections.Generic.List[string]'
foreach ($part in $parts) {
    $keysByPart[$part] = New-Object 'System.Collections.Generic.SortedSet[string]' ([StringComparer]::Ordinal)
    foreach ($language in $languages) {
        $name = "${language}_${part}.xml"
        $path = Join-Path $root $name
        $map = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([StringComparer]::Ordinal)
        $maps[$name] = $map
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { $missing.Add($name); continue }
        $settings = New-Object System.Xml.XmlReaderSettings
        $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
        $settings.XmlResolver = $null
        $reader = [System.Xml.XmlReader]::Create($path, $settings)
        try {
            $doc = New-Object System.Xml.XmlDocument
            $doc.XmlResolver = $null
            $doc.Load($reader)
        } finally { $reader.Dispose() }
        if ($doc.DocumentElement.Name -cne 'LanguageData' -or $doc.DocumentElement.NamespaceURI -ne '') { throw "Invalid root: $name" }
        foreach ($node in $doc.DocumentElement.ChildNodes) {
            if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            if ($map.ContainsKey($node.Name)) { throw "Duplicate key in ${name}: $($node.Name)" }
            $map.Add($node.Name, $node.InnerText)
            [void]$keysByPart[$part].Add($node.Name)
        }
    }
}
function SafeCell([string]$value) {
    if ($value -match '^[\s\p{C}]*[=+\-@]' -or $value -match '^[\t\r\n]') { return "'" + $value }
    return $value
}
$rows = New-Object 'System.Collections.Generic.List[object]'
foreach ($part in $parts) {
    foreach ($key in $keysByPart[$part]) {
        $row = [ordered]@{ Part = (SafeCell $part); Key = (SafeCell $key) }
        foreach ($language in $languages) {
            $map = $maps["${language}_${part}.xml"]
            $value = if ($map.ContainsKey($key)) { $map[$key] } else { '' }
            $row[$language] = SafeCell $value
        }
        $rows.Add([pscustomobject]$row)
    }
}
$fullPath = [System.IO.Path]::GetFullPath($OutputPath)
[void][System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($fullPath))
$csv = @($rows | ConvertTo-Csv -NoTypeInformation)
if ($rows.Count -eq 0) { $csv = @('"Part","Key","ChineseTraditional","French","German","Italian","Korean","PortugueseBrazilian","Russian","Spanish"') }
[System.IO.File]::WriteAllLines($fullPath, [string[]]$csv, (New-Object System.Text.UTF8Encoding($true)))
Write-Output "Output: $fullPath; data rows: $($rows.Count); missing files: $($missing.Count)"
if ($missing.Count) { $missing | ForEach-Object { Write-Output "Missing: $_" }; exit 1 }
exit 0
