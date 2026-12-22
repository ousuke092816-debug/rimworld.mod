param([string]$DocsPath = '', [string]$ModsPath = '', [string]$ReportPath = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (!$DocsPath) { $DocsPath = Join-Path $root 'Docs\Release' }
if (!$ModsPath) { $ModsPath = Join-Path $root 'Mods' }
if (!$ReportPath) { $ReportPath = Join-Path $root 'work\codex-sprint-20261218-wave9\430a-WorkshopDocsStrictV2Report.md' }
$allowed = [IO.Path]::GetFullPath((Join-Path $root 'work\codex-sprint-20261218-wave9')).TrimEnd('\') + '\'
$report = [IO.Path]::GetFullPath($ReportPath)
if (!$report.StartsWith($allowed, [StringComparison]::OrdinalIgnoreCase)) { throw 'Report outside Wave 9 work directory' }
New-Item -ItemType Directory -Force -Path (Split-Path $report) | Out-Null
$findings = New-Object 'System.Collections.Generic.List[string]'
$inventory = New-Object 'System.Collections.Generic.List[string]'
function Finding([string]$path, [int]$line, [string]$kind, [string]$detail) {
    $findings.Add(('- `{0}:{1}` **{2}**: {3}' -f $path, $line, $kind, $detail.Replace('`','\`')))
}
function RejectExcluded([string]$value) {
    if ($value -match '(?i)anomaly') { throw 'Excluded DLC input rejected' }
}
$files = @(Get-ChildItem -LiteralPath $DocsPath -File -Recurse) + @(Get-ChildItem -Path (Join-Path $ModsPath '*\About\About.xml') -File)
$versions = New-Object 'System.Collections.Generic.List[object]'
foreach ($f in $files) {
    $path = $f.FullName
    $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    $inventory.Add(('- `{0}` SHA256 `{1}`' -f $path, $hash))
    try { $text = [IO.File]::ReadAllText($path, (New-Object Text.UTF8Encoding($false,$true))) } catch { Finding $path 1 'READ ERROR' $_.Exception.Message; continue }
    $lines = $text -split "`r?`n"
    for ($i=0; $i -lt $lines.Count; $i++) {
        $line = $lines[$i]
        try { RejectExcluded $line } catch { Finding $path ($i+1) 'REJECTED DLC' 'Excluded DLC mention; rejected by policy.' }
        foreach ($m in [regex]::Matches($line, '(?<![\w.])v?(0\.\d+\.\d+)(?![\w.])', 'IgnoreCase')) {
            if ($f.Name -match 'FAQ' -or $f.Name -eq 'About.xml') { $versions.Add([pscustomobject]@{Path=$path;Line=$i+1;Version=$m.Groups[1].Value}) }
        }
        foreach ($m in [regex]::Matches($line, '\]\(\s*(?:<([^>]+)>|([^\s)]+))(?:\s+["''][^)]*["''])?\s*\)')) {
            $link = if ($m.Groups[1].Success) {$m.Groups[1].Value} else {$m.Groups[2].Value}
            if ($link -match '^(?:[a-z][a-z0-9+.-]*:|//|#)' ) { continue }
            $part = ($link -split '[?#]',2)[0]
            try { $target = [IO.Path]::GetFullPath((Join-Path $f.DirectoryName ([uri]::UnescapeDataString($part)))); if (!(Test-Path -LiteralPath $target)) { Finding $path ($i+1) 'BROKEN LINK' $link } } catch { Finding $path ($i+1) 'INVALID LINK' $link }
        }
        foreach ($m in [regex]::Matches($line, '[简体铁还继国这门语发关种与为无经统产应当从个们开车后里云龙东书术义专区万广电实现时问题资料测试游戏汉]')) { Finding $path ($i+1) 'SIMPLIFIED CANDIDATE' ($m.Value + ' (manual language review required)') }
    }
    if ($f.Extension -eq '.xml') {
        try {
            $settings = New-Object System.Xml.XmlReaderSettings
            $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
            $settings.XmlResolver = $null
            $reader = [System.Xml.XmlReader]::Create($path,$settings)
            try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader) } finally { $reader.Dispose() }
        } catch { Finding $path 1 'XML ERROR' $_.Exception.Message }
    }
}
$distinct = @($versions | ForEach-Object { $_.Version } | Sort-Object -Unique)
if ($distinct.Count -gt 1) { foreach ($v in $versions) { Finding $v.Path $v.Line 'VERSION CONFLICT' ('Release version ' + $v.Version + '; observed: ' + ($distinct -join ', ')) } }
$out = @('# Workshop documents strict audit v2', '', ('Files: {0}; findings: {1}' -f $files.Count,$findings.Count), '', '## Scope and limitations', '', 'All files under Docs/Release and Mods/*/About/About.xml were scanned line by line. SHA-256 identifies each input. Excluded DLC mentions trigger an exception and are recorded as rejected; other independent checks continue for a complete inventory. Release version comparison covers 0.x.y tokens in FAQ and About files, not historical version semantics. Relative inline Markdown links are checked for target existence; fragments, reference-style links, HTML/BBCode links, and remote URLs are not verified. Simplified-character matching is a candidate dictionary, not exhaustive language identification; Japanese shared characters can be false positives. Manual review remains necessary.', '', '## Inputs', '') + @($inventory) + @('', '## Findings', '')
if ($findings.Count) { $out += @($findings) } else { $out += 'No findings under the implemented rules.' }
[IO.File]::WriteAllLines($report, [string[]]$out, (New-Object Text.UTF8Encoding($true)))
Write-Output ('AUDIT files={0} findings={1} report={2}' -f $files.Count,$findings.Count,$report)
