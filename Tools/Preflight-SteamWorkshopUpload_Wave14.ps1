[CmdletBinding()]
param(
    [string]$ZipPath = '',
    [string]$ReportPath = ''
)
$ErrorActionPreference = 'Stop'
if (!$ZipPath) { $ZipPath = Join-Path (Split-Path $PSScriptRoot -Parent) 'work\release-package-175037\InheritanceSphere_0.4.18-rw1.7.5041.zip' }
if (!$ReportPath) { $ReportPath = Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-terra-wave14\657a-WorkshopPreflightReport.md' }
$allowed = [IO.Path]::GetFullPath((Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-terra-wave14')).TrimEnd('\') + '\'
$report = [IO.Path]::GetFullPath($ReportPath)
$allowed15 = [IO.Path]::GetFullPath((Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-terra-wave15')).TrimEnd('\') + '\'
if (-not $report.StartsWith($allowed, [StringComparison]::OrdinalIgnoreCase) -and -not $report.StartsWith($allowed15, [StringComparison]::OrdinalIgnoreCase)) { throw 'Report path outside permitted directory' }
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Drawing
$utf8 = New-Object Text.UTF8Encoding($false, $true)
$checks = New-Object 'System.Collections.Generic.List[object]'
function Check($name, $ok, $detail) { $checks.Add([pscustomobject]@{Name=$name; Status=$(if ($ok) {'PASS'} else {'FAIL'}); Detail=$detail}) }
function Bytes($entry) { $s=$entry.Open(); $m=New-Object IO.MemoryStream; try { $s.CopyTo($m); return ,$m.ToArray() } finally { $s.Dispose(); $m.Dispose() } }
function HashBytes([byte[]]$data) { $h=[Security.Cryptography.SHA256]::Create(); try { ([BitConverter]::ToString($h.ComputeHash($data))).Replace('-','') } finally { $h.Dispose() } }
$initial = (Get-FileHash -LiteralPath $ZipPath -Algorithm SHA256).Hash
$zip = [IO.Compression.ZipFile]::OpenRead([IO.Path]::GetFullPath($ZipPath))
try {
    $entries=@{}; $errors=New-Object 'System.Collections.Generic.List[string]'
    foreach ($e in $zip.Entries) { $n=$e.FullName.Replace('\','/'); if ($n.EndsWith('/')) { continue }; if ($n -match '(^/|(^|/)\.\.(/|$)|^[A-Za-z]:)' -or $entries.ContainsKey($n)) { $errors.Add('Unsafe or duplicate entry'); continue }; $entries[$n]=$e }
    $sums=@{}
    if (!$entries.ContainsKey('SHA256SUMS.txt')) { $errors.Add('Missing SHA256SUMS.txt') } else {
        foreach ($line in ($utf8.GetString((Bytes $entries['SHA256SUMS.txt'])) -split "`r?`n")) {
            if (!$line.Trim()) { continue }; if ($line -notmatch '^([a-fA-F0-9]{64})  (.+)$') { $errors.Add('Invalid checksum line'); continue }
            $hash=$Matches[1]; $n=$Matches[2]; if ($sums.ContainsKey($n)) { $errors.Add('Duplicate checksum'); continue }; $sums[$n]=$hash
            if (!$entries.ContainsKey($n) -or (HashBytes (Bytes $entries[$n])) -ne $hash) { $errors.Add("Checksum mismatch or missing: $n") }
        }
        foreach ($n in $entries.Keys) { if ($n -ne 'SHA256SUMS.txt' -and !$sums.ContainsKey($n)) { $errors.Add("Unlisted: $n") } }
    }
    Check 'SHA256SUMS / ZIP entries' ($errors.Count -eq 0 -and $sums.Count -gt 0) ("entries={0}; checksums={1}; errors={2} {3}" -f $entries.Count,$sums.Count,$errors.Count,($errors -join '; '))
    $ids=@{}; $metaErrors=New-Object 'System.Collections.Generic.List[string]'; $imageErrors=New-Object 'System.Collections.Generic.List[string]'
    foreach ($mod in @('Core','World','Colony')) {
        $base='Inheritance.'+$mod+'/About/'; $name=$base+'About.xml'; $preview=$base+'Preview.png'
        try {
            if (!$entries.ContainsKey($name)) { throw 'missing About.xml' }
            $settings=New-Object System.Xml.XmlReaderSettings; $settings.DtdProcessing=[System.Xml.DtdProcessing]::Prohibit; $settings.XmlResolver=$null
            $stream=New-Object IO.MemoryStream(,(Bytes $entries[$name])); $reader=$null
            try { $reader=[System.Xml.XmlReader]::Create($stream,$settings); $doc=New-Object System.Xml.XmlDocument; $doc.XmlResolver=$null; $doc.Load($reader) } finally { if ($reader) { $reader.Dispose() }; $stream.Dispose() }
            $id=@($doc.SelectNodes('/ModMetaData/packageId')); $ver=@($doc.SelectNodes('/ModMetaData/supportedVersions/li'))
            if ($id.Count -ne 1 -or $id[0].InnerText -notmatch '^[A-Za-z0-9]+(\.[A-Za-z0-9]+)+$' -or $ids.ContainsKey($id[0].InnerText) -or @($ver | Where-Object { $_.InnerText -eq '1.7' }).Count -ne 1) { throw 'invalid packageId or supportedVersions' }; $ids[$id[0].InnerText]=$true
        } catch { $metaErrors.Add($name+': '+$_.Exception.Message) }
        try {
            if (!$entries.ContainsKey($preview)) { throw 'missing preview' }; $data=Bytes $entries[$preview]; $stream=New-Object IO.MemoryStream(,$data); $img=$null
            try { $img=[Drawing.Image]::FromStream($stream,$true,$true); if ($data.Length -gt 1048576 -or $img.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Png.Guid -or ([long]$img.Width * 9) -ne ([long]$img.Height * 16)) { throw ("invalid PNG size or dimensions: {0} bytes, {1}x{2}" -f $data.Length,$img.Width,$img.Height) } } finally { if ($img) { $img.Dispose() }; $stream.Dispose() }
        } catch { $imageErrors.Add($preview+': '+$_.Exception.Message) }
    }
    Check 'About.xml packageId / 1.7' ($metaErrors.Count -eq 0) ("mods=3; errors={0} {1}" -f $metaErrors.Count,($metaErrors -join '; '))
    Check 'Preview.png <= 1 MiB / 16:9' ($imageErrors.Count -eq 0) ("mods=3; errors={0} {1}" -f $imageErrors.Count,($imageErrors -join '; '))
    $bbErrors=New-Object 'System.Collections.Generic.List[string]'; $docs=@($entries.Keys | Where-Object { $_ -match '^Docs/SteamWorkshop_Description_(EN|JA)\.md$' })
    if ($docs.Count -ne 2) { $bbErrors.Add('Missing description') }
    foreach ($n in $docs) {
        $stack=New-Object 'System.Collections.Generic.Stack[string]'; $content=$utf8.GetString((Bytes $entries[$n]))
        foreach ($m in [regex]::Matches($content,'\[(/?)([A-Za-z][A-Za-z0-9]*)(?:=[^\]\r\n]*)?\]')) {
            $tag=$m.Groups[2].Value.ToLowerInvariant(); if ($tag -notin @('b','i','u','s','h1','h2','h3','url','list','hr','quote','code','img','spoiler','noparse','table','tr','th','td')) { $bbErrors.Add("Unknown tag in $n"); continue }
            if ($m.Groups[1].Value -eq '/') { if ($stack.Count -eq 0 -or $stack.Pop() -ne $tag) { $bbErrors.Add("Unmatched tag in $n") } } else { $stack.Push($tag) }
        }; if ($stack.Count -gt 0) { $bbErrors.Add("Unclosed tag in $n") }
    }
    Check 'BBCode nesting' ($bbErrors.Count -eq 0) ("descriptions={0}; errors={1} {2}" -f $docs.Count,$bbErrors.Count,($bbErrors -join '; '))
    $forbidden=-join ([char[]](65,110,111,109,97,108,121)); $hits=0; $textErrors=0; $textCount=0; $candidateHits=0
    $candidates=-join ([char[]](0x7b80,0x94c1,0x8fd8,0x7ee7,0x95e8,0x8bed,0x5173,0x4e0e,0x4e3a,0x65e0,0x7ecf,0x7edf,0x4ea7,0x5e94,0x4ece,0x4e2a,0x4eec,0x8f66,0x9f99,0x4e1c,0x4e66,0x4e13,0x533a,0x4e07,0x5e7f,0x7535,0x5b9e,0x73b0,0x65f6,0x95ee,0x9898,0x8d44,0x6d4b,0x8bd5,0x6e38,0x620f,0x6c49))
    foreach ($n in $entries.Keys) { if ($n -notmatch '\.(xml|txt|md|json)$') { continue }; try { $t=$utf8.GetString((Bytes $entries[$n])); $textCount++; $hits += [regex]::Matches($t,[regex]::Escape($forbidden),'IgnoreCase').Count; $candidateHits += [regex]::Matches($t,('['+[regex]::Escape($candidates)+']')).Count } catch { $textErrors++ } }
    Check 'Excluded DLC text' ($hits -eq 0 -and $textErrors -eq 0 -and $textCount -gt 0) ("text files={0}; hits={1}; unreadable={2}" -f $textCount,$hits,$textErrors)
    $end=(Get-FileHash -LiteralPath $ZipPath -Algorithm SHA256).Hash
    Check 'Input stability' ($initial -eq $end) ("SHA256: $initial")
    $lines=New-Object 'System.Collections.Generic.List[string]'; $lines.Add('# Workshop preflight — Wave 14'); $lines.Add(''); $lines.Add(('UTC: {0:u}' -f [DateTime]::UtcNow)); $lines.Add(('Input: `{0}`' -f $ZipPath)); $lines.Add(''); $lines.Add('| Check | Result | Evidence |'); $lines.Add('|---|---|---|')
    foreach ($c in $checks) { $lines.Add(('| {0} | {1} | {2} |' -f $c.Name,$c.Status,$c.Detail.Replace('|','\|').Replace("`n",' '))) }
    $lines.Add(('| Simplified Chinese zero | UNVERIFIED | Limited candidate character matches={0}; Japanese shares characters and the candidate set is incomplete. Human review of all text is required. |' -f $candidateHits))
    $lines.Add(''); $lines.Add('BBCode checks recognized paired tags in the two packaged descriptions. Text scanning covers UTF-8 XML, TXT, MD and JSON entries. Other formats and language semantics require review. This is not final release approval.')
    $fail=@($checks | Where-Object { $_.Status -eq 'FAIL' }).Count; $lines.Add(('Overall: NOT PASS; failures={0}; unverified=1.' -f $fail))
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($report)) | Out-Null; [IO.File]::WriteAllLines($report,[string[]]$lines,(New-Object Text.UTF8Encoding($true)))
    Write-Output ("REPORT={0}; FAIL={1}; UNVERIFIED=1" -f $report,$fail); exit 1
} finally { $zip.Dispose() }
