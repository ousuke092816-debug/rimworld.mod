function Read-StagedXml([string]$Path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $doc = New-Object System.Xml.XmlDocument
    $doc.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create([IO.Path]::GetFullPath($Path), $settings)
    try { $doc.Load($reader) } finally { $reader.Dispose() }
    return ,$doc
}
