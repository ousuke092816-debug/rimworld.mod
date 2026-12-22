param([string]$RunRoot = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$base = Join-Path $root 'work\codex-sprint-20261218-wave9'
if (!$RunRoot) { $RunRoot = Join-Path $base ('430b-fixtures-' + [guid]::NewGuid().ToString('N')) }
$allowed = [IO.Path]::GetFullPath($base).TrimEnd('\') + '\'
$RunRoot = [IO.Path]::GetFullPath($RunRoot)
if (!$RunRoot.StartsWith($allowed, [StringComparison]::OrdinalIgnoreCase)) { throw 'RunRoot outside Wave 9 work directory' }
if (Test-Path -LiteralPath $RunRoot) { throw 'RunRoot already exists' }
New-Item -ItemType Directory -Path $RunRoot | Out-Null
$audit = Join-Path $PSScriptRoot 'Audit-WorkshopDocsStrictV2_Wave9.ps1'
$utf8 = New-Object Text.UTF8Encoding($false)
$results = New-Object 'System.Collections.Generic.List[string]'
$failed = 0
function Put([string]$path, [string]$content) {
    $dir = Split-Path $path -Parent
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
    [IO.File]::WriteAllText($path, $content, $utf8)
}
function Case([string]$name, [string]$faq, [string]$about, [string]$extra, [string]$expected, [int]$count) {
    $case = Join-Path $RunRoot $name
    $docs = Join-Path $case 'docs'
    $mods = Join-Path $case 'mods'
    Put (Join-Path $docs 'FAQ.md') $faq
    Put (Join-Path $mods 'Sample\About\About.xml') $about
    if ($extra) { Put (Join-Path $docs 'target file.md') $extra }
    $report = Join-Path $case 'report.md'
    try {
        & $audit -DocsPath $docs -ModsPath $mods -ReportPath $report | Out-Null
        $text = [IO.File]::ReadAllText($report)
        $actual = [regex]::Matches($text, '(?m)^- `[^\r\n]+` \*\*[^*]+\*\*:').Count
        $hits = if ($expected) { [regex]::Matches($text, ('\*\*' + [regex]::Escape($expected) + '\*\*')).Count } else { 0 }
        if ($actual -ne $count -or ($expected -and $hits -eq 0)) { throw "expected total=$count kind=$expected; actual total=$actual kindHits=$hits" }
        $results.Add("PASS $name findings=$actual")
    } catch {
        $script:failed++
        $results.Add("FAIL $name $($_.Exception.Message)")
    }
}
$about = '<ModMetaData><name>Sample</name><version>0.4.17</version></ModMetaData>'
Case '01-clean' 'Release 0.4.17' $about '' '' 0
Case '02-faq-version-conflict' 'Release 0.4.16' $about '' 'VERSION CONFLICT' 2
Case '03-relative-missing' '[missing](missing.md)' $about '' 'BROKEN LINK' 1
Case '04-simplified-candidate' ([string][char]0x7B80) $about '' 'SIMPLIFIED CANDIDATE' 1
Case '05-relative-encoded-existing' '[existing](target%20file.md#part)' $about 'target' '' 0
Case '06-dtd-prohibited' 'Release 0.4.17' '<!DOCTYPE ModMetaData [<!ENTITY x "value">]><ModMetaData>&x;</ModMetaData>' '' 'XML ERROR' 1
Case '07-excluded-dlc' 'Anomaly' $about '' 'REJECTED DLC' 1
$results | ForEach-Object { Write-Output $_ }
Write-Output ("RESULT passed={0} failed={1} fixtures={2}" -f (7-$failed), $failed, $RunRoot)
if ($failed) { exit 1 }
