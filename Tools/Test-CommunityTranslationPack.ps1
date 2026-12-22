[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$ReferenceRoot,
    [Parameter(Mandatory=$true)][string]$TranslationRoot
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
function Read-Pack([string]$root) {
    $root = [IO.Path]::GetFullPath($root).TrimEnd('\','/')
    if (-not (Test-Path -LiteralPath $root -PathType Container)) { throw "Missing directory: $root" }
    $map = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([StringComparer]::Ordinal)
    $files = @(Get-ChildItem -LiteralPath $root -Recurse -File -Filter '*.xml')
    if ($files.Count -eq 0) { throw "No XML files: $root" }
    foreach ($file in $files) {
        $relative = $file.FullName.Substring($root.Length).TrimStart('\','/').Replace('\','/')
        if ($relative -match '(?i)anomaly') { throw "Unsupported content: $relative" }
        $settings = New-Object System.Xml.XmlReaderSettings
        $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
        $settings.XmlResolver = $null
        $reader = [System.Xml.XmlReader]::Create($file.FullName, $settings)
        try {
            $doc = New-Object System.Xml.XmlDocument
            $doc.XmlResolver = $null
            $doc.Load($reader)
        } finally { $reader.Dispose() }
        if ($null -eq $doc.DocumentElement -or $doc.DocumentElement.Name -cne 'LanguageData') { throw "Expected LanguageData: $relative" }
        $parts = $relative.Split('/')
        if ($parts[0] -ceq 'Keyed') { $kind = 'Keyed' }
        elseif ($parts[0] -ceq 'DefInjected' -and $parts.Length -ge 3) { $kind = 'DefInjected/' + $parts[1] }
        else { throw "Unexpected translation path: $relative" }
        foreach ($node in $doc.DocumentElement.ChildNodes) {
            if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            $id = $kind + '|' + $node.Name
            if ($map.ContainsKey($id)) { throw "Duplicate key: $id" }
            $map.Add($id, $node.InnerText)
        }
    }
    if ($map.Count -eq 0) { throw "No translation keys: $root" }
    return ,$map
}
function Tokens([string]$value) {
    $matches = [regex]::Matches($value, '(?<!\{)\{(?:\d+(?:,[^}:]+)?(?::[^}]+)?|[A-Za-z_][A-Za-z0-9_]*)\}(?!\})|\[[A-Z][A-Z0-9_]*\]')
    return (@($matches | ForEach-Object { $_.Value } | Sort-Object) -join '|')
}
try {
    $reference = Read-Pack $ReferenceRoot
    $translation = Read-Pack $TranslationRoot
    $issues = New-Object 'System.Collections.Generic.List[string]'
    foreach ($key in $reference.Keys) {
        if (-not $translation.ContainsKey($key)) { $issues.Add("Missing: $key"); continue }
        if ([string]::IsNullOrWhiteSpace($translation[$key])) { $issues.Add("Empty: $key") }
        if ((Tokens $reference[$key]) -cne (Tokens $translation[$key])) { $issues.Add("Placeholder mismatch: $key") }
    }
    foreach ($key in $translation.Keys) { if (-not $reference.ContainsKey($key)) { $issues.Add("Extra: $key") } }
    if ($issues.Count -gt 0) { $issues | Sort-Object | ForEach-Object { Write-Host $_ }; Write-Host "FAIL: $($issues.Count) issue(s)"; exit 1 }
    Write-Host "PASS: $($reference.Count) keys"
    exit 0
} catch { Write-Error $_; exit 1 }
