[CmdletBinding()]
param(
    [string]$ProjectRoot,
    [string]$ReportPath
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
if (-not $ProjectRoot) { $ProjectRoot = Split-Path $PSScriptRoot -Parent }
if (-not $ReportPath) { $ReportPath = Join-Path $ProjectRoot 'work\codex-sprint-20261214\RimWorld17Adapters_AuditReport.md' }
$root = [IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\', '/')
$source = Join-Path $root 'Source'
$output = [IO.Path]::GetFullPath($ReportPath)
if ($output.StartsWith(([IO.Path]::GetFullPath($source).TrimEnd('\','/') + [IO.Path]::DirectorySeparatorChar), [StringComparison]::OrdinalIgnoreCase)) { throw 'Report path must not be inside Source.' }
if (-not (Test-Path -LiteralPath $source -PathType Container)) { throw "Source directory missing: $source" }
$files = @(Get-ChildItem -LiteralPath $source -Recurse -File -Filter 'RimWorld17*.cs' | Sort-Object FullName)
if ($files.Count -eq 0) { throw 'No adapter files found; refusing to produce an empty audit.' }
$findings = New-Object 'System.Collections.Generic.List[object]'
$keys = New-Object 'System.Collections.Generic.List[object]'
$inventory = New-Object 'System.Collections.Generic.List[object]'
function Add-Finding([string]$category, [string]$path, [int]$line, [string]$detail) {
    $findings.Add([pscustomobject]@{ Category=$category; Path=$path; Line=$line; Detail=$detail })
}
function Line-At([string]$text, [int]$index) {
    return 1 + [regex]::Matches($text.Substring(0, $index), "`n").Count
}
# Replace comments and ordinary, verbatim, interpolated and character literals with
# spaces while preserving offsets and line numbers. Not a C# parser.
$lex = '(?s)//[^\r\n]*|/\*.*?\*/|\$@"(?:""|[^"])*"|@\$"(?:""|[^"])*"|@"(?:""|[^"])*"|\$"(?:\\.|[^"\\])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*'''
$syntaxRules = @(
    @{ Name='null conditional member access'; Pattern='\?\.' },
    @{ Name='null conditional element access candidate (may be nullable array type)'; Pattern='\?\[' },
    @{ Name='null coalescing (project restriction)'; Pattern='\?\?' },
    @{ Name='nameof'; Pattern='\bnameof\s*\(' },
    @{ Name='arrow (including lambda)'; Pattern='=>' },
    @{ Name='using static'; Pattern='\busing\s+static\b' },
    @{ Name='exception filter'; Pattern='\bcatch\s*\([^)]*\)\s*when\s*\(' },
    @{ Name='pattern matching candidate'; Pattern='\bis\s+[A-Za-z_][\w.<>?]*\s+[A-Za-z_]\w*\b' },
    @{ Name='out variable candidate'; Pattern='\bout\s+(?:var|[A-Za-z_]\w*(?:\.[A-Za-z_]\w*)*)\s+[A-Za-z_]\w*' },
    @{ Name='default literal candidate'; Pattern='\bdefault\s*[,;)}]' },
    @{ Name='target typed new candidate'; Pattern='\bnew\s*\(' },
    @{ Name='property initializer candidate'; Pattern='\}\s*=\s*[^=>]' },
    @{ Name='using declaration candidate'; Pattern='\busing\s+(?:var|[A-Za-z_]\w*(?:\.[A-Za-z_]\w*)*)\s+[A-Za-z_]\w*\s*=' },
    @{ Name='range operator candidate'; Pattern='\.\.' },
    @{ Name='null assignment'; Pattern='\?\?=' }
)
$dlcRules = @(
    @{ Dlc='Royalty'; Pattern='\b(?:RoyalTitleDef|RoyalTitle|Pawn_RoyaltyTracker|royalty|RoyalFavor)\b' },
    @{ Dlc='Ideology'; Pattern='\b(?:Ideo|IdeoManager|Precept|PreceptDef|Ritual|RitualDef|MemeDef|ideo|Ideology)\b' },
    @{ Dlc='Biotech'; Pattern='\b(?:GeneDef|GeneSet|Gene|Genepack|XenotypeDef|Xenotype|Pawn_GeneTracker|genes|Biotech)\b' },
    @{ Dlc='Odyssey'; Pattern='\b(?:Gravship|GravshipDef|GravEngine|PlanetLayer|Odyssey)\b' }
)
foreach ($file in $files) {
    $relative = $file.FullName.Substring($root.Length).TrimStart('\','/') -replace '\\','/'
    $before = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $text = [IO.File]::ReadAllText($file.FullName)
    $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    if ($before -ne $hash) { throw "Input changed during scan: $relative" }
    $inventory.Add([pscustomobject]@{ Path=$relative; Hash=$hash })
    $mask = [regex]::Replace($text, $lex, [System.Text.RegularExpressions.MatchEvaluator]{ param($m) [regex]::Replace($m.Value, '[^\r\n]', ' ') })
    foreach ($m in [regex]::Matches($text, $lex)) {
        if ($m.Value -match '^\$(?:@)?"|^@\$"') { Add-Finding 'CSharp' $relative (Line-At $text $m.Index) 'Interpolated string' }
    }
    foreach ($rule in $syntaxRules) {
        foreach ($m in [regex]::Matches($mask, $rule.Pattern)) { Add-Finding 'CSharp' $relative (Line-At $text $m.Index) $rule.Name }
    }
    foreach ($m in [regex]::Matches($mask, '\bSystem\s*\.\s*Xml\s*\.\s*Linq\b')) { Add-Finding 'XmlLinq' $relative (Line-At $text $m.Index) 'System.Xml.Linq reference' }
    foreach ($m in [regex]::Matches($text, '(?i)anomaly|ludeon\.rimworld\.anomaly|\b(?:CreepJoiner|EntityHolder|VoidMonolith|AnomalyResearch|KnowledgeCategoryDef|Shambler|Fleshbeast|Gorehulk|Sightstealer|Noctol|Devourer)\b')) {
        $line = Line-At $text $m.Index
        Add-Finding 'ExcludedDlc' $relative $line ('Matched text: ' + $m.Value)
    }
    # Recognize the conventional Scribe_*.Look call and split arguments using
    # balanced delimiters, not a line regex. Unresolved keys are explicit findings.
    foreach ($call in [regex]::Matches($mask, '\bScribe_\w+\s*\.\s*Look\s*(?:<[^;{}()]*>)?\s*\(')) {
        $start = $call.Index + $call.Length; $depth = 0; $commas = New-Object 'System.Collections.Generic.List[int]'; $end = -1
        for ($i = $start; $i -lt $mask.Length; $i++) {
            $c = $mask[$i]
            if ($c -eq '(' -or $c -eq '[' -or $c -eq '{') { $depth++ }
            elseif ($c -eq ')') { if ($depth -eq 0) { $end = $i; break }; $depth-- }
            elseif ($c -eq ']' -or $c -eq '}') { $depth-- }
            elseif ($c -eq ',' -and $depth -eq 0) { $commas.Add($i) }
        }
        $line = Line-At $text $call.Index
        if ($end -lt 0 -or $commas.Count -lt 1) { Add-Finding 'ScribeUnresolved' $relative $line 'Could not parse call arguments'; continue }
        $keyStart = $commas[0] + 1
        $keyEnd = if ($commas.Count -ge 2) { $commas[1] } else { $end }
        $expr = $text.Substring($keyStart, $keyEnd - $keyStart).Trim()
        if ($expr -cmatch '^"([A-Za-z0-9_]+)"$') {
            $key = $Matches[1]
            $keys.Add([pscustomobject]@{ Key=$key; Path=$relative; Line=$line })
            if ($key -cnotmatch '^(inh|inheritance)') { Add-Finding 'ScribePrefix' $relative $line ("Key: " + $key) }
        } else { Add-Finding 'ScribeUnresolved' $relative $line ("Key expression: " + ($expr -replace '\s+',' ')) }
    }
    foreach ($rule in $dlcRules) {
        foreach ($m in [regex]::Matches($mask, $rule.Pattern)) {
            # The guard test is intentionally a review hint, never a safety verdict.
            $line = Line-At $text $m.Index
            $prior = $mask.Substring(0, $m.Index) -split "`n"
            $first = [Math]::Max(0, $prior.Count - 30)
            $near = ($prior[$first..($prior.Count - 1)] -join "`n") -match ('\bModsConfig\s*\.\s*' + $rule.Dlc + 'Active\b')
            $hint = if ($near) { 'guard mentioned in previous 30 lines; control flow unverified' } else { 'no matching guard in previous 30 lines' }
            Add-Finding 'DlcReview' $relative $line ($rule.Dlc + ': ' + $m.Value + '; ' + $hint)
        }
    }
}
foreach ($group in @($keys | Group-Object -Property Key -CaseSensitive | Where-Object { $_.Count -gt 1 })) {
    $locations = @($group.Group | ForEach-Object { $_.Path + ':' + $_.Line }) -join ', '
    foreach ($item in $group.Group) { Add-Finding 'ScribeDuplicate' $item.Path $item.Line ("Key $($item.Key); occurrences: $locations") }
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# RimWorld 1.7 adapter static audit')
$lines.Add('')
$lines.Add(('Generated UTC: ' + [DateTime]::UtcNow.ToString('yyyy-MM-dd HH:mm:ss') + 'Z'))
$lines.Add(('Scope: ' + $files.Count + ' files under Source/**/RimWorld17*.cs. Source files were read only.'))
$lines.Add('')
$lines.Add('This is a lexical review aid, not a compiler, control-flow analysis, save compatibility test, or 0-DLC runtime PASS. Every DLC match requires review even when a guard is nearby. The DLC symbol list is finite; indirect calls, aliases, reflection, other symbols, branch dominance and caller guards are not proven. Text and comments are included in excluded-content matching; ordinary uses of the same word may be false positives.')
$lines.Add('')
$lines.Add('Scribe prefix policy for this audit: case-sensitive inh or inheritance. Duplicate keys are reported globally as collision candidates: separate Scribe nodes can legitimately reuse a key, while shared nodes across methods or files require manual investigation. Dynamic keys and unparsed calls require review. String literals with escapes and concatenations are treated as unresolved. Only Scribe_*.Look calls are inventoried.')
$lines.Add('')
$lines.Add('The syntax scan uses heuristic patterns and may produce false positives or miss later language constructs. In particular the requested restriction on ?? and => is stricter than the C# 5 language; => also matches lambdas. The compiler remains authoritative for actual C# 5 compatibility.')
$lines.Add('')
$categories = @('ScribeDuplicate','ScribePrefix','ScribeUnresolved','CSharp','XmlLinq','DlcReview','ExcludedDlc')
$lines.Add('## Finding counts')
$lines.Add('')
foreach ($cat in $categories) { $lines.Add(('- {0}: {1}' -f $cat, @($findings | Where-Object Category -eq $cat).Count)) }
$lines.Add(('- Literal Scribe keys: {0}' -f $keys.Count))
foreach ($cat in $categories) {
    $lines.Add(''); $lines.Add(('## ' + $cat)); $lines.Add('')
    $items = @($findings | Where-Object Category -eq $cat | Sort-Object Path,Line,Detail)
    if ($items.Count -eq 0) { $lines.Add('None detected by this rule.'); continue }
    foreach ($item in $items) {
        $safe = $item.Detail.Replace('|','\|').Replace('`','\`')
        $lines.Add(('- `{0}:{1}` - {2}' -f $item.Path, $item.Line, $safe))
    }
}
$lines.Add(''); $lines.Add('## Input inventory (SHA-256)'); $lines.Add('')
foreach ($item in $inventory) { $lines.Add(('- `{0}` `{1}`' -f $item.Path, $item.Hash)) }
$parent = Split-Path -Parent $output
if (-not (Test-Path -LiteralPath $parent -PathType Container)) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }
[IO.File]::WriteAllLines($output, $lines, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ('Audited {0} files; {1} findings; report: {2}' -f $files.Count, $findings.Count, $ReportPath)
