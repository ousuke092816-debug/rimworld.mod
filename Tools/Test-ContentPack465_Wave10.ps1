[CmdletBinding()]
param(
    [string]$InputDirectory,
    [string]$Report,
    [string[]]$Dlc = @()
)
$ErrorActionPreference = 'Stop'
if (-not $InputDirectory) { $InputDirectory = Join-Path $PSScriptRoot '..\work\codex-sprint-20261219-wave10\content-xml' }
if (-not $Report) { $Report = Join-Path $PSScriptRoot '..\work\codex-sprint-20261219-wave10\465b-Verification.md' }
$results = New-Object 'System.Collections.Generic.List[string]'
$failed = 0
function Check([bool]$ok, [string]$message) {
    if ($ok) { $results.Add("- PASS: $message") }
    else { $script:failed++; $results.Add("- FAIL: $message") }
}
try {
    foreach ($item in $Dlc) {
        if ($item -notin @('Royalty', 'Ideology', 'Biotech', 'Odyssey')) { throw "Rejected DLC: $item" }
    }
    Check $true 'DLC input allowlist'
    $documents = @{}
    foreach ($kind in @('Defs', 'Keyed_JA', 'Keyed_EN')) {
        $path = Join-Path $InputDirectory "465a-TideringQuests_$kind.xml"
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { Check $false "Missing $kind"; continue }
        $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        $settings = New-Object System.Xml.XmlReaderSettings
        $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
        $settings.XmlResolver = $null
        $reader = [System.Xml.XmlReader]::Create($path, $settings)
        try {
            $doc = New-Object System.Xml.XmlDocument
            $doc.XmlResolver = $null
            $doc.Load($reader)
        } finally { $reader.Dispose() }
        $documents[$kind] = $doc
        Check $true "$kind XML parsed; SHA256 $hash"
        Check ($doc.OuterXml -notmatch '(?i)anomaly|ludeon\.rimworld\.anomaly') "$kind excludes Anomaly references"
    }
    if ($documents.ContainsKey('Defs')) {
        $doc = $documents['Defs']
        Check ($doc.DocumentElement.Name -ceq 'Defs') 'Defs root'
        $quests = @($doc.SelectNodes('/Defs/QuestScriptDef'))
        Check ($quests.Count -eq 6) "Six QuestScriptDef entries (actual $($quests.Count))"
        $names = @($quests | ForEach-Object { $_.SelectSingleNode('defName') } | Where-Object { $_ -and $_.InnerText.Trim() } | ForEach-Object { $_.InnerText.Trim() })
        Check ($names.Count -eq 6 -and @($names | Select-Object -Unique).Count -eq 6) 'Six unique nonempty quest defNames'
    }
    foreach ($kind in @('Keyed_JA', 'Keyed_EN')) {
        if (-not $documents.ContainsKey($kind)) { continue }
        $doc = $documents[$kind]
        Check ($doc.DocumentElement.Name -ceq 'LanguageData') "$kind root"
        $entries = @($doc.DocumentElement.ChildNodes | Where-Object { $_.NodeType -eq [System.Xml.XmlNodeType]::Element })
        $keys = @($entries | ForEach-Object { $_.Name })
        Check ($entries.Count -eq 12 -and @($keys | Select-Object -Unique).Count -eq 12 -and @($entries | Where-Object { -not $_.InnerText.Trim() }).Count -eq 0) "$kind has 12 unique nonempty entries"
    }
    if ($documents.ContainsKey('Keyed_JA') -and $documents.ContainsKey('Keyed_EN')) {
        $ja = @($documents['Keyed_JA'].DocumentElement.ChildNodes | Where-Object { $_.NodeType -eq [System.Xml.XmlNodeType]::Element } | ForEach-Object { $_.Name } | Sort-Object)
        $en = @($documents['Keyed_EN'].DocumentElement.ChildNodes | Where-Object { $_.NodeType -eq [System.Xml.XmlNodeType]::Element } | ForEach-Object { $_.Name } | Sort-Object)
        Check (($ja -join "`n") -ceq ($en -join "`n")) 'JA/EN key sets match'
    }
    Check $false 'Quest mechanics, reference resolution, translation use, DLC matrix and in-game execution require independent verification; this static gate cannot certify them'
} catch {
    Check $false ("Exception: " + $_.Exception.Message)
}
$status = if ($failed -eq 0) { 'PASS' } else { 'FAIL' }
$lines = @('# 465b Verification', '', "Overall: **$status** ($failed failed checks)", '', 'Static checks:', '') + $results.ToArray()
[System.IO.File]::WriteAllLines([System.IO.Path]::GetFullPath($Report), $lines, (New-Object System.Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($failed -ne 0) { exit 1 }
exit 0
