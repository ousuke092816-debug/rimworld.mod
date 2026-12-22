param([string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld')
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$exe = Join-Path $root 'work\batch116a-tests\Batch116ATests.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw 'Run Batch116A/Run.ps1 first.' }
[void][System.Reflection.Assembly]::LoadFile($exe)
$sounds = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
$flecks = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
foreach ($folder in @('SoundDefs', 'Effects')) {
    $path = Join-Path $GamePath ('Data\Core\Defs\' + $folder)
    foreach ($file in (Get-ChildItem -LiteralPath $path -Filter '*.xml' -File)) {
        $settings = New-Object System.Xml.XmlReaderSettings
        $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
        $settings.XmlResolver = $null
        $reader = [System.Xml.XmlReader]::Create($file.FullName, $settings)
        try {
            $doc = New-Object System.Xml.XmlDocument
            $doc.XmlResolver = $null
            $doc.Load($reader)
            foreach ($node in $doc.SelectNodes('/Defs/SoundDef[defName]')) { [void]$sounds.Add($node.SelectSingleNode('defName').InnerText) }
            foreach ($node in $doc.SelectNodes('/Defs/FleckDef[defName]')) { [void]$flecks.Add($node.SelectSingleNode('defName').InnerText) }
        } finally { $reader.Dispose() }
    }
}
$missing = [Inheritance.Core.CultureSoundAndEffectRegistry]::FindMissingReferences($sounds, $flecks)
$version = (Get-Content -LiteralPath (Join-Path $GamePath 'Version.txt') -Raw).Trim()
Write-Output "Installed RimWorld: $version"
Write-Output "Core concrete names: $($sounds.Count) SoundDefs, $($flecks.Count) FleckDefs"
if ($missing.Count -ne 0) { throw ('Missing or wrong-type references: ' + ($missing -join ', ')) }
Write-Output 'All registry references found in Core XML; actual loaded database and target version must be verified separately.'
