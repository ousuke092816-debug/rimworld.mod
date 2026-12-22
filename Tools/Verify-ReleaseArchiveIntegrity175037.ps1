[CmdletBinding()]
param(
    [string]$ReleaseRoot,
    [ValidatePattern('^[0-9]+\.[0-9]+\.[0-9]+(-rc[1-9][0-9]*)?-rw[0-9]+\.[0-9]+\.[0-9]+$')]
    [string]$VersionTag = '0.8.0-rc1-rw1.7.5041'
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Drawing
Add-Type -CompilerParameters (New-Object System.CodeDom.Compiler.CompilerParameters -Property @{ CompilerOptions = '/langversion:5' }) -TypeDefinition @'
using System;
public static class ReleasePngIntegrity175037 {
    private static uint ReadUInt32(byte[] b, int p) {
        return ((uint)b[p] << 24) | ((uint)b[p + 1] << 16) | ((uint)b[p + 2] << 8) | b[p + 3];
    }
    public static void Validate(byte[] b) {
        byte[] sig = { 137, 80, 78, 71, 13, 10, 26, 10 };
        if (b.Length < 20) throw new Exception("PNG is truncated");
        for (int i = 0; i < sig.Length; i++) if (b[i] != sig[i]) throw new Exception("Invalid PNG signature");
        int pos = 8; bool first = true; bool end = false; bool imageData = false;
        while (pos < b.Length) {
            if (b.Length - pos < 12) throw new Exception("Truncated PNG chunk");
            uint length = ReadUInt32(b, pos);
            if ((long)length + 12 > b.Length - pos) throw new Exception("Truncated PNG chunk data");
            int n = (int)length;
            string type = System.Text.Encoding.ASCII.GetString(b, pos + 4, 4);
            if (first && (type != "IHDR" || n != 13)) throw new Exception("Missing PNG IHDR");
            if (!first && type == "IHDR") throw new Exception("Duplicate PNG IHDR");
            uint crc = 0xffffffff;
            for (int i = pos + 4; i < pos + 8 + n; i++) {
                crc ^= b[i];
                for (int bit = 0; bit < 8; bit++) crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xedb88320u : 0u);
            }
            if ((crc ^ 0xffffffff) != ReadUInt32(b, pos + 8 + n)) throw new Exception("PNG chunk CRC mismatch: " + type);
            if (type == "IDAT") imageData = true;
            pos += n + 12; first = false;
            if (type == "IEND") {
                if (n != 0 || !imageData || pos != b.Length) throw new Exception("Invalid PNG end");
                end = true; break;
            }
        }
        if (!end) throw new Exception("Missing PNG IEND");
    }
}
'@

$root = Split-Path $PSScriptRoot -Parent
if (!$ReleaseRoot) { $ReleaseRoot = Join-Path $root 'work\release-package-175037' }
$archivePath = Join-Path $ReleaseRoot "InheritanceSphere_$VersionTag.zip"
$reportPath = Join-Path $ReleaseRoot "ReleaseArchiveIntegrity_$VersionTag.md"
$excludedTerm = 'Anom' + 'aly'
$issues = New-Object 'System.Collections.Generic.List[string]'
$rows = New-Object 'System.Collections.Generic.List[string]'
$previewRows = New-Object 'System.Collections.Generic.List[string]'
$seen = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
$required = @('Inheritance.Core/About/About.xml', 'Inheritance.World/About/About.xml', 'Inheritance.Colony/About/About.xml', 'Inheritance.Core/LoadFolders.xml', 'Inheritance.World/LoadFolders.xml', 'Inheritance.Core/About/Preview.png', 'Inheritance.World/About/Preview.png', 'Inheritance.Colony/About/Preview.png')
$required += @('SHA256SUMS.txt','README_JA.txt','Docs/PlayerGuide_SixCultures_JA.md','Docs/SteamWorkshop_Description_JA.md','Docs/SteamWorkshop_Description_EN.md')
foreach ($mod in 'Inheritance.Core','Inheritance.World','Inheritance.Colony') { $required += "$mod/Assemblies/$mod.dll" }
$actual = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([StringComparer]::Ordinal)
$declared = New-Object 'System.Collections.Generic.Dictionary[string,string]' ([StringComparer]::Ordinal)
$fileCount = 0; $xmlCount = 0; $xmlOk = 0; $pngCount = 0; $pngOk = 0; $customCount = 0; $customOk = 0; $previewCount = 0; $previewOk = 0; $termCount = 0
$before = (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash
$zip = [System.IO.Compression.ZipFile]::OpenRead($archivePath)
try {
    foreach ($entry in $zip.Entries) {
        $name = $entry.FullName.Replace('\', '/')
        if ($name.EndsWith('/')) { continue }
        $fileCount++
        $status = New-Object 'System.Collections.Generic.List[string]'
        if (-not $seen.Add($name)) { $issues.Add("Duplicate path: $name") }
        if ($name.IndexOf($excludedTerm, [StringComparison]::OrdinalIgnoreCase) -ge 0) { $termCount++; $issues.Add("Excluded term in path: $name") }
        $data = $null; $size = 0; $hash = 'READ FAILED'
        try {
            $inputStream = $entry.Open()
            $memory = New-Object System.IO.MemoryStream
            try { $inputStream.CopyTo($memory); $data = $memory.ToArray() } finally { $inputStream.Dispose(); $memory.Dispose() }
            $size = $data.LongLength
            if ($size -ne $entry.Length) { throw "Length mismatch: declared $($entry.Length), read $size" }
            $sha = [System.Security.Cryptography.SHA256]::Create()
            try { $hash = ([BitConverter]::ToString($sha.ComputeHash($data))).Replace('-', '') } finally { $sha.Dispose() }
            $status.Add('read')
            if ($name -cmatch '(^/|:|(^|/)\.\.?(/|$))') { $issues.Add("Unsafe path: $name") }
            if ($name -ceq 'SHA256SUMS.txt') {
                $text = (New-Object Text.UTF8Encoding($false,$true)).GetString($data)
                foreach ($line in ($text.TrimEnd("`r","`n") -split '\r?\n')) {
                    if ($line -cnotmatch '^([0-9A-Fa-f]{64})  (.+)$') { $issues.Add('Malformed checksum line'); continue }
                    $key = $Matches[2]
                    if ($key -eq 'SHA256SUMS.txt' -or $declared.ContainsKey($key)) { $issues.Add("Invalid checksum entry: $key"); continue }
                    $declared.Add($key, $Matches[1])
                }
            } elseif (!$actual.ContainsKey($name)) { $actual.Add($name, $hash) }
            # Search actual decompressed bytes in common text encodings, including binary files.
            foreach ($encoding in @([Text.Encoding]::GetEncoding(28591), [Text.Encoding]::Unicode, [Text.Encoding]::BigEndianUnicode)) {
                $decoded = $encoding.GetString($data)
                $matchesFound = [regex]::Matches($decoded, [regex]::Escape($excludedTerm), [Text.RegularExpressions.RegexOptions]::IgnoreCase).Count
                if ($matchesFound -gt 0) { $termCount += $matchesFound; $issues.Add("Excluded term in $name ($($encoding.WebName)): $matchesFound") }
            }
        } catch { $issues.Add("Read failure for ${name}: $($_.Exception.Message)"); $status.Add('READ FAIL') }
        if ($name.EndsWith('.xml', [StringComparison]::OrdinalIgnoreCase)) {
            $xmlCount++
            if ($null -ne $data) {
                try {
                    $settings = New-Object System.Xml.XmlReaderSettings
                    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
                    $settings.XmlResolver = $null
                    $stream = New-Object System.IO.MemoryStream -ArgumentList (, $data)
                    $reader = [System.Xml.XmlReader]::Create($stream, $settings)
                    try {
                        while ($reader.Read()) {
                            if ($reader.Name.IndexOf($excludedTerm, [StringComparison]::OrdinalIgnoreCase) -ge 0 -or ($reader.HasValue -and $reader.Value.IndexOf($excludedTerm, [StringComparison]::OrdinalIgnoreCase) -ge 0)) { throw 'Excluded term in XML name or value' }
                            if ($reader.HasAttributes) {
                                while ($reader.MoveToNextAttribute()) {
                                    if ($reader.Name.IndexOf($excludedTerm, [StringComparison]::OrdinalIgnoreCase) -ge 0 -or $reader.Value.IndexOf($excludedTerm, [StringComparison]::OrdinalIgnoreCase) -ge 0) { throw 'Excluded term in XML attribute' }
                                }
                                [void]$reader.MoveToElement()
                            }
                        }
                    } finally { $reader.Dispose(); $stream.Dispose() }
                    $xmlOk++; $status.Add('XML OK')
                } catch { $issues.Add("XML failure for ${name}: $($_.Exception.Message)"); $status.Add('XML FAIL') }
            }
        }
        if ($name.EndsWith('.png', [StringComparison]::OrdinalIgnoreCase)) {
            $pngCount++
            $isPreview = $name -match '^Inheritance\.(Core|World|Colony)/About/Preview\.png$'
            $isCustom = $name -match '^Inheritance\.Core/Textures/Inheritance/(Species|Things)/'
            if ($isPreview) { $previewCount++ }
            if ($isCustom) { $customCount++ }
            if ($null -ne $data) {
                try {
                    [ReleasePngIntegrity175037]::Validate($data)
                    $stream = New-Object System.IO.MemoryStream -ArgumentList (, $data)
                    try { $image = [System.Drawing.Image]::FromStream($stream, $true, $true) } catch { $stream.Dispose(); throw }
                    try {
                        if ($image.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid) { throw 'Not PNG format' }
                        $width = $image.Width; $height = $image.Height
                        $bitmap = New-Object System.Drawing.Bitmap -ArgumentList $width, $height
                        try { $graphics = [System.Drawing.Graphics]::FromImage($bitmap); try { $graphics.DrawImage($image, 0, 0, $width, $height) } finally { $graphics.Dispose() } } finally { $bitmap.Dispose() }
                        if ($isPreview -and ($width -ne 640 -or $height -ne 360)) { throw "Preview size is ${width}x${height}, expected 640x360" }
                        $pngOk++; if ($isCustom) { $customOk++ }; if ($isPreview) { $previewOk++; $previewRows.Add("- ``$name``: ${width}x${height}") }
                        $status.Add("PNG ${width}x${height} OK")
                    } finally { $image.Dispose(); $stream.Dispose() }
                } catch { $issues.Add("PNG failure for ${name}: $($_.Exception.Message)"); $status.Add('PNG FAIL') }
            }
        }
        $safeName = $name.Replace('|', '\|').Replace('`', '\`')
        $rows.Add(('| `{0}` | {1} | {2} | {3} | {4} |' -f $safeName, $entry.Length, $size, $hash, ($status -join ', ')))
    }
} finally { $zip.Dispose() }
$after = (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash
if ($before -ne $after) { $issues.Add('Archive SHA-256 changed during audit') }
foreach ($path in $required) { if (-not $seen.Contains($path)) { $issues.Add("Required file missing: $path") } }
if ($customCount -lt 132 -or $customOk -ne $customCount) { $issues.Add("Expected at least 132 decoded custom PNGs; found $customCount and decoded $customOk") }
if ($previewCount -ne 3 -or $previewOk -ne 3) { $issues.Add("Expected 3 decoded previews; found $previewCount and decoded $previewOk") }
if ($pngCount -ne $pngOk) { $issues.Add("PNG decode failures: $($pngCount - $pngOk)") }
if ($xmlCount -ne $xmlOk) { $issues.Add("XML parse failures: $($xmlCount - $xmlOk)") }
if ($declared.Count -ne ($fileCount - 1)) { $issues.Add("Wrong manifest size: $($declared.Count) for $fileCount files") }
foreach ($key in $actual.Keys) {
    if (!$declared.ContainsKey($key) -or $actual[$key] -ne $declared[$key]) { $issues.Add("Missing or incorrect checksum: $key") }
}
foreach ($key in $declared.Keys) {
    if (!$actual.ContainsKey($key)) { $issues.Add("Listed file missing: $key") }
}
$result = if ($issues.Count -eq 0) { 'PASS' } else { 'FAIL' }
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Release Archive Integrity Audit')
$lines.Add('')
$lines.Add("- Result: **$result**")
$lines.Add("- UTC: $([DateTime]::UtcNow.ToString('u'))")
$lines.Add("- Archive: ``$archivePath``")
$lines.Add("- Archive SHA-256 before: ``$before``")
$lines.Add("- Archive SHA-256 after: ``$after``")
$lines.Add("- Files: $fileCount (directory entries excluded)")
$lines.Add("- SHA256SUMS.txt: $($declared.Count) listed, $($actual.Count) payload files (manifest excluded)")
$lines.Add("- XML: $xmlOk/$xmlCount parsed with System.Xml; DTD prohibited and resolver null")
$lines.Add("- PNG: $pngOk/$pngCount checked for chunk CRC and decoded and drawn with System.Drawing; custom Species/Things: $customOk/$customCount; previews: $previewOk/$previewCount")
$lines.Add("- Excluded term ($excludedTerm): $termCount encoding-specific detections in file paths and decompressed bytes (Latin-1, UTF-16 LE/BE); overlapping binary detections may count the same bytes more than once. XML names, values and attributes additionally checked after parsing.")
$lines.Add('- Per-file sizes are ZIP-declared uncompressed bytes and actual decompressed bytes; SHA-256 is over the decompressed content.')
$lines.Add('- The archive is opened read-only, without extraction. Image decode and XML parsing do not establish in-game compatibility or independent formal acceptance.')
$lines.Add(''); $lines.Add('## Previews'); $lines.Add(''); foreach ($line in $previewRows) { $lines.Add($line) }
$lines.Add(''); $lines.Add('## Issues'); $lines.Add(''); if ($issues.Count -eq 0) { $lines.Add('- None.') } else { foreach ($issue in $issues) { $lines.Add("- $issue") } }
$lines.Add(''); $lines.Add('## Complete file inventory'); $lines.Add(''); $lines.Add('| Path | Declared bytes | Read bytes | SHA-256 | Checks |'); $lines.Add('| --- | ---: | ---: | --- | --- |'); foreach ($line in $rows) { $lines.Add($line) }
[IO.File]::WriteAllLines($reportPath, $lines, (New-Object Text.UTF8Encoding($false)))
Write-Output ("{0}: files={1} xml={2}/{3} png={4}/{5} custom={6}/{7} previews={8}/{9} excluded_hits={10} report={11}" -f $result, $fileCount, $xmlOk, $xmlCount, $pngOk, $pngCount, $customOk, $customCount, $previewOk, $previewCount, $termCount, $reportPath)
if ($issues.Count -ne 0) { exit 1 }
