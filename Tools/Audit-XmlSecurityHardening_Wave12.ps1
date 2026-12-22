Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'work\codex-terra-wave12\536a-XmlSecurityHardeningReport.md'
$utf8 = New-Object System.Text.UTF8Encoding($false, $true)
$source = @(Get-ChildItem (Join-Path $root 'Source') -File -Recurse | Sort-Object FullName)
$xmls = @(Get-ChildItem (Join-Path $root 'Tools\ReviewedContent') -File -Recurse | Where-Object { $_.Extension -ieq '.xml' } | Sort-Object FullName)
$lines = New-Object 'System.Collections.Generic.List[string]'
$issues = New-Object 'System.Collections.Generic.List[string]'
$inventory = New-Object 'System.Collections.Generic.List[string]'
$linq = 0; $bom = 0; $controls = 0; $invalid = 0; $parse = 0; $readers = 0
function Read-SafeXml([string]$text, [long]$limit) {
    $s = New-Object System.Xml.XmlReaderSettings
    $s.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $s.XmlResolver = $null
    $s.MaxCharactersInDocument = $limit
    $sr = New-Object System.IO.StringReader($text)
    try { $r = [System.Xml.XmlReader]::Create($sr, $s); try { while ($r.Read()) {} } finally { $r.Dispose() } } finally { $sr.Dispose() }
}
foreach ($f in $source) {
    $rel = $f.FullName.Substring($root.Length + 1)
    try { $text = $utf8.GetString([IO.File]::ReadAllBytes($f.FullName)) } catch { $issues.Add("Source encoding unreadable: $rel"); continue }
    $rows = $text -split "`n"
    for ($i = 0; $i -lt $rows.Length; $i++) {
        $row = $rows[$i]
        if ($row -match 'System\s*\.\s*Xml\s*\.\s*Linq|\bXDocument\b|\bXElement\b') { $linq++; $inventory.Add(('{0}:{1}: LINQ candidate' -f $rel, ($i+1))) }
        if ($row -match '\bXmlReader\s*\.\s*Create\s*\(|\bXmlTextReader\b|\bXmlValidatingReader\b|\bXmlSerializer\b|\bLoadXml\s*\(|\.\s*Load\s*\(|\bDeserialize\s*\(|\bXmlDocument\b|\bXPathDocument\b|\bDtdProcessing\b|\bXmlResolver\b|\bMaxCharactersInDocument\b') {
            $readers++; $inventory.Add(('{0}:{1}: {2}' -f $rel, ($i+1), $row.Trim()))
        }
    }
}
foreach ($f in $xmls) {
    $rel = $f.FullName.Substring($root.Length + 1)
    $bytes = [IO.File]::ReadAllBytes($f.FullName)
    try { $text = $utf8.GetString($bytes) } catch { $invalid++; $issues.Add("Invalid UTF-8: $rel"); continue }
    $start = 0
    if ($text.Length -gt 0 -and $text[0] -eq [char]0xFEFF) { $start = 1 }
    $embedded = $text.IndexOf([char]0xFEFF, $start)
    if ($embedded -ge 0) { $bom++; $issues.Add("Embedded BOM: $rel offset $embedded") }
    $bad = [regex]::Match($text, '[\x00-\x08\x0B\x0C\x0E-\x1F\x7F-\x9F]')
    if ($bad.Success) { $controls++; $issues.Add("Control character: $rel offset $($bad.Index)") }
    try { $content = if ($start -eq 1) { $text.Substring(1) } else { $text }; Read-SafeXml $content 67108864 } catch { $parse++; $issues.Add("XML parse failure: $rel : $($_.Exception.Message)") }
}
$fixtures = @(
    @{ Name='DTD'; Text='<!DOCTYPE a [<!ENTITY x "value">]><a>&x;</a>'; Limit=1024 },
    @{ Name='External entity'; Text='<!DOCTYPE a [<!ENTITY x SYSTEM "file:///missing">]><a>&x;</a>'; Limit=1024 },
    @{ Name='Control'; Text=('<a>' + [char]1 + '</a>'); Limit=1024 },
    @{ Name='Oversize'; Text=('<a>' + ('x' * 2048) + '</a>'); Limit=128 }
)
$fixtureFailures = 0
foreach ($case in $fixtures) { $rejected = $false; try { Read-SafeXml $case.Text $case.Limit } catch { $rejected = $true }; if (-not $rejected) { $fixtureFailures++; $issues.Add("Fixture accepted: $($case.Name)") } }
try { [void]$utf8.GetString([byte[]](0xC3,0x28)); $fixtureFailures++; $issues.Add('Fixture accepted: invalid UTF-8') } catch [System.Text.DecoderFallbackException] { }
$lines.Add('# XML security audit - Wave 12 Batch 536a')
$lines.Add('')
$lines.Add(('UTC: {0:o}' -f [DateTime]::UtcNow))
$lines.Add(('Source files scanned: {0}; XML files scanned: {1}' -f $source.Count, $xmls.Count))
$lines.Add(('XML source candidate lines: {0}; System.Xml.Linq / XDocument / XElement lexical hits: {1}' -f $readers, $linq))
$lines.Add(('Reviewed XML files with invalid UTF-8: {0}; embedded BOM: {1}; control characters: {2}; parse failures: {3}' -f $invalid, $bom, $controls, $parse))
$lines.Add(('Audit reader negative fixtures: {0}/5 rejected' -f (5-$fixtureFailures)))
$lines.Add('Leading UTF-8 BOM is permitted; embedded U+FEFF is flagged. Control counts are per file; XML parsing additionally checks XML character legality.')
$lines.Add('')
$lines.Add('## Scope and limitations')
$lines.Add('Overall source security verdict: INCONCLUSIVE; individual reader configuration and payload bounds have not been verified.')
$lines.Add('Source inspection is lexical, not a call graph or data-flow proof. Candidate lines include declarations, writes, comments and indirect calls; inspect each reader, settings object and input provenance manually. A nearby setting does not prove that a reader uses it. LoadXml and deserialization candidates need individual review. No claim of universal DTD prohibition, resolver configuration or payload bounds is made. The fixture results exercise the audit reader, not production entry points. Source encoding failures are listed as issues. Concurrent changes can affect this snapshot.')
$lines.Add('')
$lines.Add('## Issues')
if ($issues.Count -eq 0) { $lines.Add('None detected by the checks above.') } else { foreach ($issue in $issues) { $lines.Add('- ' + $issue) } }
$lines.Add('')
$lines.Add('## Reviewed XML inventory')
foreach ($f in $xmls) { $lines.Add('- ' + $f.FullName.Substring($root.Length + 1)) }
$lines.Add('')
$lines.Add('## Source candidate inventory')
$lines.Add('```text')
foreach ($item in $inventory) { $lines.Add($item.Replace('```','[backticks]')) }
$lines.Add('```')
[IO.Directory]::CreateDirectory((Split-Path -Parent $out)) | Out-Null
[IO.File]::WriteAllLines($out, $lines, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ("Report: {0}; issues: {1}; source candidates: {2}" -f $out, $issues.Count, $readers)
if ($issues.Count -gt 0 -or $linq -gt 0) { exit 1 }
exit 2 # Source-level proof remains incomplete.
