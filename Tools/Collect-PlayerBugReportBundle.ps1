[CmdletBinding()]
param(
    [string]$PlayerLog = (Join-Path $env:USERPROFILE 'AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Player.log'),
    [string]$ModsConfig = (Join-Path $env:USERPROFILE 'AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Config\ModsConfig.xml'),
    [string]$SavePath,
    [Parameter(Mandatory=$true)][string]$OutputZip
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function New-SafeReader([string]$Path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    return [System.Xml.XmlReader]::Create($Path, $settings)
}
function Hide-Paths([string]$Text) {
    # Replace whole paths, including file names; no claim of complete anonymization.
    $Text = [regex]::Replace($Text, '(?i)(?:[a-z]:[\\/]|\\\\)[^\s<>"''|]+', '[PATH]')
    $Text = [regex]::Replace($Text, '(?<![\w:])/(?:Users|home|mnt|var|tmp|opt|Applications)/[^\s<>"''|]+', '[PATH]')
    return $Text
}
function Add-Text($Archive, [string]$Name, [string]$Text) {
    $entry = $Archive.CreateEntry($Name)
    $writer = New-Object System.IO.StreamWriter($entry.Open(), (New-Object System.Text.UTF8Encoding($false)))
    try { $writer.Write($Text) } finally { $writer.Dispose() }
}
foreach ($p in @($PlayerLog, $ModsConfig)) {
    if (-not (Test-Path -LiteralPath $p -PathType Leaf)) { throw 'A required input file is missing. Check PlayerLog and ModsConfig.' }
}
if ($SavePath -and -not (Test-Path -LiteralPath $SavePath -PathType Leaf)) { throw 'The selected save file is missing.' }
$out = [IO.Path]::GetFullPath($OutputZip)
if ([IO.File]::Exists($out) -or [IO.Directory]::Exists($out)) { throw 'Output already exists; choose a new ZIP path.' }
$reader = New-SafeReader $ModsConfig
try { while ($reader.Read()) {} } finally { $reader.Dispose() }
$log = Hide-Paths ([IO.File]::ReadAllText((Resolve-Path -LiteralPath $PlayerLog).Path))
$config = Hide-Paths ([IO.File]::ReadAllText((Resolve-Path -LiteralPath $ModsConfig).Path))
$header = "Inheritance Sphere save header`nStatus: no save selected`n"
if ($SavePath) {
    $reader = New-SafeReader $SavePath
    $versions = New-Object 'System.Collections.Generic.List[string]'
    try {
        $componentDepth = -1
        while ($reader.Read()) {
            if ($reader.NodeType -eq [Xml.XmlNodeType]::Element -and $reader.GetAttribute('Class') -eq 'Inheritance.Core.CoreWorldComponent') { $componentDepth = $reader.Depth }
            elseif ($componentDepth -ge 0 -and $reader.NodeType -eq [Xml.XmlNodeType]::EndElement -and $reader.Depth -eq $componentDepth) { $componentDepth = -1 }
            elseif ($componentDepth -ge 0 -and $reader.NodeType -eq [Xml.XmlNodeType]::Element -and $reader.LocalName -eq 'schemaVersion') {
                $value = $reader.ReadString()
                if ($value -notmatch '^\d{1,9}$') { throw 'Invalid save schema value.' }
                $versions.Add($value)
            }
        }
    } finally { $reader.Dispose() }
    if ($versions.Count -eq 0) { $header = "Inheritance Sphere save header`nStatus: component or schema not found`n" }
    else { $header = "Inheritance Sphere save header`nSchema versions: $($versions -join ', ')`n" }
}
$stream = $null
try {
    $stream = [IO.File]::Open($out, [IO.FileMode]::CreateNew, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
    $archive = New-Object System.IO.Compression.ZipArchive($stream, [IO.Compression.ZipArchiveMode]::Create, $true)
    try {
        Add-Text $archive 'Player.log' $log
        Add-Text $archive 'ModsConfig.xml' $config
        Add-Text $archive 'InheritanceSaveHeader.txt' $header
        Add-Text $archive 'REVIEW.txt' "Review all files for personal information before sharing. Automatic path removal is incomplete. No full save is included.`n"
    } finally { $archive.Dispose() }
} catch {
    if ($stream) { $stream.Dispose(); $stream = $null; [IO.File]::Delete($out) }
    throw
} finally { if ($stream) { $stream.Dispose() } }
Write-Host "Created ZIP: $out"
Write-Host 'Review every file for private information before sharing.'
