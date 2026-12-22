param(
    [string]$Path = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261218-wave9\424a-InheritanceCurated300_JA.xml')
)
$ErrorActionPreference = 'Stop'

# A finite denylist is a screening aid, not proof that text is Japanese.
function Test-Content([string]$Text) {
    if ($Text -match '[说们这为]') { throw 'Simplified-character screening match.' }
    if ($Text -match '(?i)anomaly|アノマリー') { throw 'Excluded DLC term.' }
}

try {
    $caught = $false
    try { Test-Content ([string][char]0x8BF4) } catch { $caught = $true }
    if (-not $caught) { throw 'Synthetic simplified-character injection was accepted.' }
    Write-Output 'Synthetic simplified-character injection: rejected.'
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { throw "Input XML missing: $Path" }
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create((Resolve-Path -LiteralPath $Path).Path, $settings)
    $doc = New-Object System.Xml.XmlDocument
    $doc.XmlResolver = $null
    try { $doc.Load($reader) } finally { $reader.Dispose() }
    if ($doc.DocumentElement.Name -cne 'LanguageData') { throw 'Expected LanguageData root.' }
    $keys = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    $count = 0
    foreach ($node in $doc.DocumentElement.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        $count++
        if (-not $keys.Add($node.Name)) { throw "Duplicate key: $($node.Name)" }
        if ($node.Attributes.Count -ne 0 -or @($node.ChildNodes | Where-Object { $_.NodeType -eq [System.Xml.XmlNodeType]::Element }).Count -ne 0) { throw "Invalid keyed entry: $($node.Name)" }
        Test-Content $node.InnerText
        if ($node.Name -match '(?i)anomaly') { throw 'Excluded DLC key.' }
    }
    if ($count -ne 300) { throw "Expected 300 entries; found $count." }
    throw 'INCOMPLETE: independent expected-key manifest and comprehensive language, DLC and canonical-name review are required.'
} catch {
    [Console]::Error.WriteLine('FAIL: ' + $_.Exception.Message)
    exit 1
}
