param(
    [string]$ZipPath = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\release-package-175037\InheritanceSphere_0.4.17-rw1.7.5037.zip'),
    [string]$ReportPath = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261218-wave7\315a-ReleaseZipDeepAudit.md')
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Drawing
$issues = New-Object 'System.Collections.Generic.List[string]'
$rows = New-Object 'System.Collections.Generic.List[string]'
$metadata = New-Object 'System.Collections.Generic.List[string]'
$seen = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
$zipHash = (Get-FileHash -LiteralPath $ZipPath -Algorithm SHA256).Hash
$archive = [IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $ZipPath).Path)
$counts = @{ xml=0; png=0; dll=0; other=0; files=0 }
try {
    foreach ($entry in $archive.Entries) {
        if (-not $entry.Name) { continue }
        $counts.files++
        $name = $entry.FullName.Replace('\','/')
        if (-not $seen.Add($name)) { $issues.Add("Duplicate path: $name") }
        if ($name -match '(^/|^[A-Za-z]:|(^|/)\.\.(/|$))') { $issues.Add("Unsafe path: $name") }
        if ($name -match '(?i)anomaly') { $issues.Add("Forbidden Anomaly path: $name") }
        $ext = [IO.Path]::GetExtension($name).ToLowerInvariant().TrimStart('.')
        if ($counts.ContainsKey($ext)) { $counts[$ext]++ } else { $counts.other++ }
        $stream = $null; $memory = New-Object IO.MemoryStream
        try {
            $stream = $entry.Open(); $stream.CopyTo($memory); $stream.Dispose(); $stream = $null
            if ($memory.Length -ne $entry.Length) { throw 'Uncompressed length mismatch' }
            $memory.Position=0; $sha=[Security.Cryptography.SHA256]::Create()
            try { $hash=([BitConverter]::ToString($sha.ComputeHash($memory))).Replace('-','') } finally { $sha.Dispose() }
            $rows.Add(('| {0} | {1} | {2} |' -f $name.Replace('|','\|'),$memory.Length,$hash))
            if ($ext -eq 'xml') {
                $memory.Position=0
                $settings=New-Object System.Xml.XmlReaderSettings
                $settings.DtdProcessing=[System.Xml.DtdProcessing]::Prohibit; $settings.XmlResolver=$null
                $reader=[System.Xml.XmlReader]::Create($memory,$settings)
                try { $doc=New-Object System.Xml.XmlDocument; $doc.XmlResolver=$null; $doc.Load($reader) } finally { $reader.Dispose() }
                if ($doc.OuterXml -match '(?i)ludeon\.rimworld\.anomaly') { $issues.Add("Forbidden Anomaly reference: $name") }
                if ($name -match '/About/About\.xml$') {
                    $mod=$name.Split('/')[0]; $id=$doc.SelectSingleNode('/ModMetaData/packageId'); $ver=$doc.SelectSingleNode('/ModMetaData/modVersion'); $supported=$doc.SelectSingleNode('/ModMetaData/supportedVersions/li[.="1.7"]')
                    if (-not $id -or $id.InnerText -ne $mod.ToLowerInvariant() -or -not $ver -or $ver.InnerText -ne '0.4.17' -or -not $supported) { $issues.Add("Invalid About metadata: $name") }
                    $metadata.Add("- $name : packageId=$($id.InnerText), version=$($ver.InnerText), supports 1.7=$([bool]$supported)")
                }
                if ($name -match '/LoadFolders\.xml$') {
                    if (-not $doc.SelectSingleNode('/loadFolders/v1.7/li[.="/"]')) { $issues.Add("Missing root load folder: $name") }
                    foreach ($li in $doc.SelectNodes('/loadFolders/v1.7/li[@IfModActive]')) {
                        $gate=$li.GetAttribute('IfModActive'); $folder=$li.InnerText
                        if ($gate -like 'Ludeon.RimWorld.*' -and $gate -notin @('Ludeon.RimWorld.Royalty','Ludeon.RimWorld.Ideology','Ludeon.RimWorld.Biotech','Ludeon.RimWorld.Odyssey')) { $issues.Add("Forbidden DLC gate: $gate in $name") }
                        $metadata.Add("- $name : $gate => $folder")
                    }
                }
            }
            if ($ext -eq 'png') {
                $memory.Position=0; $img=[Drawing.Image]::FromStream($memory,$true,$true)
                try { if ($img.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Png.Guid -or $img.Width -lt 1 -or $img.Height -lt 1) { throw 'Invalid PNG' } } finally { $img.Dispose() }
            }
        } catch { $issues.Add("$name : $($_.Exception.Message)") } finally { if ($stream) { $stream.Dispose() }; $memory.Dispose() }
    }
} finally { $archive.Dispose() }
foreach ($mod in @('Inheritance.Core','Inheritance.World','Inheritance.Colony')) {
    foreach ($path in @("$mod/About/About.xml", "$mod/Assemblies/$mod.dll")) { if (-not $seen.Contains($path)) { $issues.Add("Missing required file: $path") } }
}
foreach ($path in @('Inheritance.Core/LoadFolders.xml','Inheritance.World/LoadFolders.xml')) { if (-not $seen.Contains($path)) { $issues.Add("Missing required file: $path") } }
foreach ($pair in @(@('files',324),@('xml',174),@('png',143),@('dll',3))) { if ($counts[$pair[0]] -ne $pair[1]) { $issues.Add("Expected $($pair[1]) $($pair[0]); found $($counts[$pair[0]])") } }
$result=if ($issues.Count) { 'FAIL' } else { 'PASS' }
$out=New-Object 'System.Collections.Generic.List[string]'
$out.Add('# Wave 7 Batch 315a: release ZIP audit')
$out.Add(''); $out.Add("Result: **$result**"); $out.Add('')
$out.Add("ZIP: ``$ZipPath``"); $out.Add("ZIP SHA-256: ``$zipHash``"); $out.Add("ZIP bytes: $((Get-Item -LiteralPath $ZipPath).Length)")
$out.Add("Counts: files=$($counts.files), XML=$($counts.xml), PNG=$($counts.png), DLL=$($counts.dll), other=$($counts.other).")
$out.Add('Method: ZIP entries read directly into memory; SHA-256 for every uncompressed file, XML parsed with DTD prohibited and resolver disabled, PNG decoded with System.Drawing. No files extracted to disk. Hashes are observed values, not compared with an independent release manifest; this does not establish provenance or runtime behavior.')
$out.Add(''); $out.Add('## Findings'); $out.Add('')
if ($issues.Count) { foreach ($issue in $issues) { $out.Add("- $issue") } } else { $out.Add('- No issues detected by these checks.') }
$out.Add(''); $out.Add('## About and LoadFolders'); $out.Add(''); foreach ($line in $metadata) { $out.Add($line) }
$out.Add(''); $out.Add('## File inventory and SHA-256'); $out.Add(''); $out.Add('| Path | Bytes | SHA-256 |'); $out.Add('|---|---:|---|'); foreach ($row in $rows) { $out.Add($row) }
New-Item -ItemType Directory -Force -Path (Split-Path $ReportPath -Parent) | Out-Null
[IO.File]::WriteAllLines($ReportPath,$out,[Text.UTF8Encoding]::new($false))
Write-Output "AUDIT_$result files=$($counts.files) xml=$($counts.xml) png=$($counts.png) dll=$($counts.dll) issues=$($issues.Count) report=$ReportPath"
if ($issues.Count) { exit 1 }
