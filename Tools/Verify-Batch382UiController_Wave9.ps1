param([string]$Root = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
$source = Join-Path $Root 'Source\World\RimWorld17TradeLedgerAndTariffController.cs'
$dll = Join-Path $Root 'work\build-codex-w9\b-382b\Inheritance.World.dll'
$report = Join-Path $Root 'work\codex-sprint-20261218-wave9\382b-Verification.md'
$s = [IO.File]::ReadAllText($source)
$results = New-Object 'System.Collections.Generic.List[string]'
$script:failures = 0
function Check($name, [bool]$ok, $detail) {
    $state = if ($ok) { 'PASS' } else { $script:failures++; 'FAIL' }
    $results.Add("- ${state}: $name — $detail")
}
$patterns = '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\b(?:ValueTuple|Tuple)\s*<'
$hits = [regex]::Matches($s,$patterns).Count
Check 'Forbidden syntax patterns' ($hits -eq 0) "$hits matches; C# 5 compiler is the authoritative syntax check"
foreach ($p in @('System\.Xml\.Linq','(?i)anomaly')) { $n=[regex]::Matches($s,$p).Count; Check $p ($n -eq 0) "$n matches" }
$simplified = '汉语龙国关贸买卖记录历史测试产运费经济总额统计购进销价优惠购买财货据趋势'
$n = 0; foreach ($c in $simplified.ToCharArray()) { $n += [regex]::Matches($s,[regex]::Escape([string]$c)).Count }
Check 'Simplified-character screening' ($n -eq 0) "$n matches against a limited indicator list; not a complete linguistic classification"
$violations = @()
foreach ($pair in @(@('Core','Inheritance\.(World|Colony)'),@('Colony','Inheritance\.World'),@('World','Inheritance\.Colony'))) {
    foreach ($f in Get-ChildItem (Join-Path $Root ('Source\'+$pair[0])) -Filter '*.cs' -Recurse) {
        $code = [IO.File]::ReadAllText($f.FullName)
        $code = [regex]::Replace($code, '(?s)/\*.*?\*/|//[^\r\n]*|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*''', '')
        if ([regex]::IsMatch($code,$pair[1])) { $violations += $f.FullName }
    }
}
Check 'Source dependency direction' ($violations.Count -eq 0) ("$($violations.Count) files; lexical fully-qualified-name check")
$calls = [regex]::Matches($s,'Scribe_\w+\.Look\s*\(\s*ref\s+\w+\s*,\s*"([^"]+)"')
$allCalls = [regex]::Matches($s,'Scribe_\w+\.Look\s*\(').Count
$keys = @($calls | ForEach-Object { $_.Groups[1].Value })
Check 'Scribe prefix and literal coverage' ($calls.Count -eq $allCalls -and $allCalls -gt 0 -and @($keys | Where-Object { -not $_.StartsWith('INH_TradeLedger_') }).Count -eq 0) "$($calls.Count)/$allCalls calls"
$collisions = @()
foreach ($f in Get-ChildItem (Join-Path $Root 'Source') -Filter 'RimWorld17*.cs' -Recurse) {
    if ($f.FullName -eq $source) { continue }
    $text = [IO.File]::ReadAllText($f.FullName)
    foreach ($key in ($keys | Select-Object -Unique)) { if ($text -match ('"' + [regex]::Escape($key) + '"')) { $collisions += "$key in $($f.FullName)" } }
}
Check 'External Scribe key collisions' ($collisions.Count -eq 0) "$($collisions.Count) matches; identical Culture key occurs in two separate record objects"
Check 'Window size' ($s -match 'new\s+Vector2\s*\(\s*1060f\s*,\s*680f\s*\)') '1060 x 680 source declaration'
$begin=[regex]::Matches($s,'Widgets\.BeginScrollView\s*\(').Count; $end=[regex]::Matches($s,'Widgets\.EndScrollView\s*\(').Count
Check 'Scroll cleanup' ($begin -eq 1 -and $end -eq 1 -and $s -match '(?s)finally\s*\{\s*Widgets\.EndScrollView\(\)') "$begin begin, $end end; finally cleanup"
Check 'GUI cleanup' ($s -match '(?s)finally\s*\{\s*GUI\.color\s*=\s*Color\.white;\s*Text\.Font\s*=\s*GameFont\.Small;') 'finally restores white / Small'
Check 'AllPawnsDead usage' ($s -notmatch 'AllPawnsDead') 'No AllPawnsDead references'
if (Test-Path $dll) {
    $bytes=[IO.File]::ReadAllBytes($dll); $binary=[Text.Encoding]::ASCII.GetString($bytes)
    foreach ($symbol in @('CultureTradeBalanceRecord','TradeLedgerHistoryRecord','RimWorld17TradeLedgerAndTariffController','RimWorld17TradeLedgerAndTariffWindow','ExposeData','DiscountPercent','BuyPrice','Balance','RecordTransaction','RecordSampleTransaction','DoWindowContents','get_InitialSize','get_Current','get_History')) {
        Check "DLL symbol $symbol" ($binary.Contains(([char]0 + $symbol + [char]0))) 'Null-delimited metadata string; does not establish declaring type or signature'
    }
} else { Check 'Built DLL' $false 'Missing' }
$header = @('# Batch 382b verification', '', 'Scope: static source screening and DLL metadata-string presence. Build and runtime evidence are separate.', '')
$footer = @('', "Failures: $script:failures", '', 'Limitations: lexical checks cannot establish all dependency or language cases; string presence is not signature-level reflection. No native game, save/load, or controller pure-logic execution was performed. Usage-limit tool unavailable.')
[IO.File]::WriteAllLines($report, [string[]]($header + $results.ToArray() + $footer), (New-Object Text.UTF8Encoding($false)))
$results | ForEach-Object { Write-Output $_ }
if ($script:failures -ne 0) { exit 1 }
