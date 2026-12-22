[CmdletBinding()]
param(
    [string]$ProjectRoot,
    [string]$ReportPath
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
if (-not $ProjectRoot) { $ProjectRoot = Split-Path $PSScriptRoot -Parent }
$root = [IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\', '/')
if (-not $ReportPath) { $ReportPath = Join-Path $root 'work\codex-sprint-20261214-wave2\PureCSharpCodeQuality_AuditReport.md' }
$report = [IO.Path]::GetFullPath($ReportPath)
$workPrefix = [IO.Path]::GetFullPath((Join-Path $root 'work')).TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
if (-not $report.StartsWith($workPrefix, [StringComparison]::OrdinalIgnoreCase)) { throw 'Report must be inside work.' }
$sourceDirs = @('Source\Core', 'Source\World', 'Source\Colony')
$files = @()
foreach ($dir in $sourceDirs) {
    $path = Join-Path $root $dir
    if (-not (Test-Path -LiteralPath $path -PathType Container)) { throw "Missing source directory: $path" }
    $files += @(Get-ChildItem -LiteralPath $path -Recurse -File -Filter '*.cs')
}
$files = @($files | Sort-Object FullName)
if ($files.Count -eq 0) { throw 'No source files found.' }
$testDir = Join-Path $root 'Tests'
if (-not (Test-Path -LiteralPath $testDir -PathType Container)) { throw 'Tests directory missing.' }
$testFiles = @(Get-ChildItem -LiteralPath $testDir -Recurse -File -Filter '*.cs' | Sort-Object FullName)
if ($testFiles.Count -eq 0) { throw 'No test files found.' }
function Relative([string]$path) { return $path.Substring($root.Length + 1).Replace('\', '/') }
function LineNumber([string]$text, [int]$offset) { return 1 + [regex]::Matches($text.Substring(0, $offset), "`n").Count }
# Lexical masking preserves byte-independent character offsets and newlines; this is not a C# parser.
$lex = '(?s)//[^\r\n]*|/\*.*?\*/|\$@"(?:""|[^"])*"|@\$"(?:""|[^"])*"|@"(?:""|[^"])*"|\$"(?:\\.|[^"\\])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*'''
$mask = [Text.RegularExpressions.MatchEvaluator]{ param($m) [regex]::Replace($m.Value, '[^\r\n]', ' ') }
$rules = @(
    @{Name='null conditional'; Pattern='\?\.'},
    @{Name='null coalescing'; Pattern='\?\?'},
    @{Name='nameof'; Pattern='\bnameof\s*\('},
    @{Name='arrow (including lambda)'; Pattern='=>'},
    @{Name='out var'; Pattern='\bout\s+var\s+@?[A-Za-z_]\w*'},
    @{Name='named tuple declaration candidate'; Pattern='\(\s*(?:[A-Za-z_]\w*(?:\s*<[^()]+>)?(?:\[\])?\s+[A-Za-z_]\w*\s*,\s*)+[A-Za-z_]\w*(?:\s*<[^()]+>)?(?:\[\])?\s+[A-Za-z_]\w*\s*\)\s+(?!where\b)[A-Za-z_]\w*'},
    @{Name='System.Xml.Linq'; Pattern='\bSystem\s*\.\s*Xml\s*\.\s*Linq\b'},
    @{Name='empty catch'; Pattern='\bcatch\s*(?:\([^()]*\)\s*)?\{\s*\}'}
)
$findings = New-Object 'System.Collections.Generic.List[object]'
$models = New-Object 'System.Collections.Generic.List[object]'
$xmlFiles = New-Object 'System.Collections.Generic.List[object]'
$hashes = @{}
foreach ($file in $files) {
    $rel = Relative $file.FullName
    $before = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $text = [IO.File]::ReadAllText($file.FullName)
    $after = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    if ($before -ne $after) { throw "Source changed while reading: $rel" }
    $hashes[$file.FullName] = $before
    $code = [regex]::Replace($text, $lex, $mask)
    foreach ($token in [regex]::Matches($text, $lex)) {
        if ($token.Value -match '^(\$@"|@\$"|\$")') {
            $findings.Add([pscustomobject]@{Category='interpolated string'; Path=$rel; Line=(LineNumber $text $token.Index); Text=$token.Value.Split("`n")[0].Trim()})
        }
    }
    foreach ($rule in $rules) {
        foreach ($m in [regex]::Matches($code, $rule.Pattern)) {
            $findings.Add([pscustomobject]@{Category=$rule.Name; Path=$rel; Line=(LineNumber $text $m.Index); Text=($m.Value -replace '\s+', ' ').Trim()})
        }
    }
    # Search raw text as requested: comments and rejection tests are reported too.
    foreach ($m in [regex]::Matches($text, 'Anomaly', [Text.RegularExpressions.RegexOptions]::IgnoreCase)) {
        $line = (LineNumber $text $m.Index)
        $lineText = ($text -split "`n")[$line - 1].Trim()
        $findings.Add([pscustomobject]@{Category='Anomaly mention (context review)'; Path=$rel; Line=$line; Text=$lineText})
    }
    foreach ($m in [regex]::Matches($code, '\b(?:class|struct)\s+([A-Za-z_]\w*Model)\b')) {
        $models.Add([pscustomobject]@{Name=$m.Groups[1].Value; Path=$rel; Line=(LineNumber $text $m.Index)})
    }
    $settings = [regex]::Matches($code, '\bnew\s+XmlReaderSettings\s*(?:\(\s*\))?')
    if ($settings.Count -gt 0) {
        $xmlFiles.Add([pscustomobject]@{Path=$rel; Lines=(($settings | ForEach-Object { LineNumber $text $_.Index }) -join ', '); Count=$settings.Count; Dtd=($code -match '\bDtdProcessing\s*=\s*(?:System\s*\.\s*Xml\s*\.\s*)?DtdProcessing\s*\.\s*Prohibit\b'); Resolver=($code -match '\bXmlResolver\s*=\s*null\b')})
    }
}
# Build identifier-to-test-file index. A mention is evidence of a reference, not execution or coverage.
$testIndex = @{}
foreach ($file in $testFiles) {
    $testText = [IO.File]::ReadAllText($file.FullName)
    $testCode = [regex]::Replace($testText, $lex, $mask)
    $seen = New-Object 'System.Collections.Generic.HashSet[string]'
    foreach ($m in [regex]::Matches($testCode, '\b[A-Za-z_]\w*Model\b')) { [void]$seen.Add($m.Value) }
    foreach ($name in $seen) {
        if (-not $testIndex.ContainsKey($name)) { $testIndex[$name] = New-Object 'System.Collections.Generic.List[string]' }
        $testIndex[$name].Add((Relative $file.FullName))
    }
}
$out = New-Object 'System.Collections.Generic.List[string]'
$out.Add('# Pure C# code quality static audit')
$out.Add('')
$out.Add(('- Generated UTC: {0}' -f [DateTime]::UtcNow.ToString('u')))
$out.Add(('- Scope: all {0} .cs files recursively under Source/Core, Source/World and Source/Colony, including RimWorld17 adapters. Test reference inventory: {1} .cs files recursively under Tests.' -f $files.Count, $testFiles.Count))
$out.Add('- Sources are read only. This is a lexical screening, not a parser, a coverage measurement, a test run, DLC acceptance verification, or a compatibility judgment.')
$out.Add('- `??` and lambda arrows are legal in C# 5 but included under the requested project restrictions; arrow results include lambdas. Named tuple declarations are heuristic and other tuple forms are not screened. Interpolated string expressions are masked, so nested expressions need manual review.')
$out.Add('- Raw Anomaly matches include comments, diagnostics and explicit rejection; a mention is not by itself evidence of acceptance. Canonical names and all possible alternate XML APIs are not semantically verified.')
$out.Add('')
$out.Add('## Findings')
foreach ($name in @('interpolated string') + @($rules | ForEach-Object { $_.Name }) + @('Anomaly mention (context review)')) {
    $items = @($findings | Where-Object { $_.Category -eq $name } | Sort-Object Path, Line)
    $out.Add(('### {0}: {1}' -f $name, $items.Count))
    if ($items.Count -eq 0) { $out.Add('- None detected.') }
    foreach ($item in $items) {
        $sample = ($item.Text -replace '\|', '\|').Replace('`', "'")
        if ($sample.Length -gt 240) { $sample = $sample.Substring(0, 240) + '...' }
        $out.Add(('- `{0}:{1}` - `{2}`' -f $item.Path, $item.Line, $sample))
    }
    $out.Add('')
}
$out.Add('## XmlReaderSettings inventory')
$out.Add('File-level lexical indicators only: Yes does not establish that each instance receives the setting, or that it is not later changed. Review each construction and its data flow. Other ways of constructing settings are not counted.')
$out.Add('')
$out.Add('| File | Construction lines | Count | Prohibit found in file | Resolver null found in file |')
$out.Add('| --- | --- | ---: | --- | --- |')
foreach ($item in $xmlFiles) { $out.Add(('| `{0}` | {1} | {2} | {3} | {4} |' -f $item.Path, $item.Lines, $item.Count, $item.Dtd, $item.Resolver)) }
$out.Add('')
$out.Add('## Model test reference inventory')
$out.Add('Scope: class/struct declarations whose name ends in Model. Evidence is an exact identifier in non-comment, non-string text of Tests/**/*.cs. No reference means a potentially untested model, not proof that no test exists; reflection, aliases, indirect tests and tests outside Tests are missed. A reference does not prove execution, assertions, coverage or success. Duplicate names in namespaces are not disambiguated.')
$out.Add('')
$unreferenced = @($models | Where-Object { -not $testIndex.ContainsKey($_.Name) } | Sort-Object Path, Line)
$referenced = @($models | Where-Object { $testIndex.ContainsKey($_.Name) } | Sort-Object Path, Line)
$out.Add(('### No direct test identifier found: {0}' -f $unreferenced.Count))
foreach ($item in $unreferenced) { $out.Add(('- `{0}` - `{1}:{2}`' -f $item.Name, $item.Path, $item.Line)) }
$out.Add('')
$out.Add(('### Identifier found in test source: {0}' -f $referenced.Count))
foreach ($item in $referenced) { $out.Add(('- `{0}` - `{1}:{2}`; references: {3}' -f $item.Name, $item.Path, $item.Line, (($testIndex[$item.Name] | ForEach-Object { '`' + $_ + '`' }) -join ', '))) }
$out.Add('')
# Re-enumerate as well as re-hash so changes or additions do not silently invalidate the report.
$finalFiles = @()
foreach ($dir in $sourceDirs) { $finalFiles += @(Get-ChildItem -LiteralPath (Join-Path $root $dir) -Recurse -File -Filter '*.cs') }
if ($finalFiles.Count -ne $files.Count) { throw 'Source file count changed during audit; rerun.' }
foreach ($file in $finalFiles) {
    if (-not $hashes.ContainsKey($file.FullName) -or (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash -ne $hashes[$file.FullName]) { throw "Source changed during audit: $($file.FullName)" }
}
$out.Add('Source file list and SHA-256 values were unchanged between read and final verification.')
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($report)) | Out-Null
[IO.File]::WriteAllLines($report, $out, (New-Object Text.UTF8Encoding($true)))
Write-Host ("Report: {0}; source files: {1}; findings: {2}; models without direct test identifier: {3}" -f $report, $files.Count, $findings.Count, $unreferenced.Count)
