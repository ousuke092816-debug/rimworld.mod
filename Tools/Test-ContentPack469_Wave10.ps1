param([string]$InputDirectory = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261219-wave10'))
$ErrorActionPreference = 'Stop'
$files = @(Get-ChildItem -LiteralPath $InputDirectory -Recurse -File -Filter '469a-FourDlcSynergyPatches_*.xml')
if ($files.Count -eq 0) {
    [Console]::Error.WriteLine('FAIL: No 469a XML input files found; verification cannot pass on empty input.')
    exit 1
}
$failed = $false
foreach ($file in $files) {
    try {
        $settings = New-Object System.Xml.XmlReaderSettings
        $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
        $settings.XmlResolver = $null
        $reader = [System.Xml.XmlReader]::Create($file.FullName, $settings)
        try {
            $doc = New-Object System.Xml.XmlDocument
            $doc.XmlResolver = $null
            $doc.Load($reader)
        } finally { $reader.Dispose() }
        if ($doc.OuterXml -match '(?i)anomaly|ludeon\.rimworld\.anomaly') { throw 'Anomaly reference rejected.' }
        Write-Output ("Parsed: " + $file.FullName)
    } catch {
        $failed = $true
        [Console]::Error.WriteLine("FAIL: $($file.FullName): $($_.Exception.Message)")
    }
}
# The missing 469a pack leaves its expected files, guard hierarchy and localization
# contract unknown. Never report PASS until those checks can be implemented.
[Console]::Error.WriteLine('FAIL: MayRequire coverage and JA/EN equivalence are not implemented; the 469a input contract is unavailable.')
exit 1
