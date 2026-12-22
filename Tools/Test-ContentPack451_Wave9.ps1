param(
    [string]$PackDir = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261218-wave9\content-xml'),
    [string]$Report = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261218-wave9\451b-Verification.md')
)
$ErrorActionPreference = 'Stop'
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 451b verification')
$lines.Add('')
$files = @(Get-ChildItem -LiteralPath $PackDir -Filter '451a-FourDlcSynergyPatches_*.xml' -File)
$lines.Add(('Candidate XML files: {0}' -f $files.Count))
$rejected = $false
foreach ($file in $files) {
    try {
        $settings = New-Object System.Xml.XmlReaderSettings
        $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
        $settings.XmlResolver = $null
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        $reader = [System.Xml.XmlReader]::Create($file.FullName, $settings)
        try { $doc.Load($reader) } finally { $reader.Dispose() }
        if ($doc.OuterXml -match '(?i)anomaly|ludeon\.rimworld\.anomaly') { throw 'Excluded DLC reference detected.' }
        $lines.Add(('Parsed: {0}; SHA256 {1}' -f $file.Name, (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash))
    } catch {
        $rejected = $true
        $lines.Add(('REJECTED: {0}: {1}' -f $file.Name, $_.Exception.Message))
    }
}
$lines.Add('')
$lines.Add('Result: BLOCKED / NOT PASS. Batch 451a states that no patch pack was generated and its intended behavior and integration targets remain unspecified.')
$lines.Add('Strict XML parsing and excluded-DLC screening apply only to files actually found. A zero-file result is not a pass.')
$lines.Add('defName duplicates and Mods collisions, JA/EN keys and placeholders, simplified Chinese, canonical names, and required tags: NOT VERIFIED. A pack contract and actual inputs are required to implement these checks.')
$lines.Add('Build: dedicated b-451b build exited 0 on RimWorld 1.7.5041 rev1065; no warnings or errors in output. This does not validate XML or 1.7.5037 compatibility.')
$lines.Add('Usage limits tool: unavailable.')
[IO.File]::WriteAllLines([IO.Path]::GetFullPath($Report), $lines, (New-Object System.Text.UTF8Encoding($false)))
if ($rejected) { throw 'Input rejected; see verification report.' }
throw 'Verification incomplete; see verification report.'
