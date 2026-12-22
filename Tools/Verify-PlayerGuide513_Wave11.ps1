[CmdletBinding()]
param(
    [string]$JaPath,
    [string]$EnPath,
    [string]$ReportPath
)
$ErrorActionPreference = 'Stop'
if (-not $JaPath) { $JaPath = Join-Path $PSScriptRoot '../Docs/PlayerGuide/03_TwentyFourCitiesAndTradeAtlas_JA.md' }
if (-not $EnPath) { $EnPath = Join-Path $PSScriptRoot '../Docs/PlayerGuide/03_TwentyFourCitiesAndTradeAtlas_EN.md' }
if (-not $ReportPath) { $ReportPath = Join-Path $PSScriptRoot '../work/codex-terra-wave11/513b-Verification.md' }
$utf8 = New-Object System.Text.UTF8Encoding($false, $true)
$issues = New-Object 'System.Collections.Generic.List[string]'
$details = New-Object 'System.Collections.Generic.List[string]'
$terms = @(
    @('星墓','Starmound'), @('鉄樹','Irontree'), @('炉','Forge'),
    @('白冠','Whitecrown'), @('潮環','Tidering'), @('空標','Skymark'),
    @('還元群','Reduction Swarm'), @('継承圏','Inheritance Sphere'),
    @('リラ・継ぎ手','Lira, the Inheritor'), @('この星の家','Home on This World')
)
# A finite candidate set: Japanese shared characters intentionally omitted.
$simplified = '[汉语龙门风云铁还继说这为东乐书车长术实传录遗产历现过时样缝剂纹丝档仪组净扫洁关处递辉护库义险质营场升叠错异属认证灭复师药热优选达进众权仅临视络统踪杀敌伤坏运设须对获际劳层尔拥项连细伟夺疗责约惊挥费宝亲变动线态围团结务饰导码电蓝声灵兽绘块诊锤资报员链个们则从应该让战军两开闭问间观测经级释业习惯杂计议验]'
$excluded = '(?i)(?<![a-z])anomal(?:y|ous)(?![a-z])|アノマリー|異常存在|肉塊獣|(?<![a-z])(?:shamblers?|fleshbeasts?|monoliths?)(?![a-z])|(?<![a-z])void\s+(?:provocation|awakening)(?![a-z])'
$aliases = '(?i:星塚|星墳|鉄の樹|鉄木|鍛冶場|白い冠|潮の環|空の標|還元群体|還元の群れ|継承領域|Star\s+Mound|Iron\s+Tree|White\s+Crown|Tide\s+Ring|Sky\s+Mark|Reduction\s+Swarms|Inheritance\s+Circle)'
$expected = @(
    @('# 24都市と交易の旅','## 都市とランドマーク','## 地区を訪ねる','## 季節と市況','## 自分の都市を育てる'),
    @('# The 24 Cities and Trade Atlas','## Cities and landmarks','## Visit a district','## Seasons and the market','## Grow your own city')
)
$bodies = @()
$paths = @($JaPath,$EnPath)
for ($i = 0; $i -lt 2; $i++) {
    $path = [IO.Path]::GetFullPath($paths[$i])
    try { $body = [IO.File]::ReadAllText($path, $utf8) } catch { $issues.Add("Input unreadable: $path"); $body = '' }
    $bodies += $body
    if (Test-Path -LiteralPath $path -PathType Leaf) { $details.Add(('- {0}: SHA-256 `{1}`' -f $path,(Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash)) }
    $simpleHits = [regex]::Matches($body,$simplified).Count
    $excludedHits = [regex]::Matches($body,$excluded).Count
    $aliasHits = [regex]::Matches($body,$aliases).Count
    $details.Add(('- {0}: simplified candidates={1}; excluded candidates={2}; known aliases={3}' -f @('JA','EN')[$i],$simpleHits,$excludedHits,$aliasHits))
    if ($simpleHits) { $issues.Add("$path : simplified-character candidates: $simpleHits") }
    if ($excludedHits) { try { throw 'Excluded DLC input rejected.' } catch { $issues.Add("$path : $($_.Exception.Message) hits=$excludedHits") } }
    if ($aliasHits) { $issues.Add("$path : known noncanonical aliases: $aliasHits") }
    $headings = @([regex]::Matches($body,'(?m)^#{1,6}\s+.+?\s*$') | ForEach-Object { $_.Value.Trim() })
    if (($headings -join "`n") -cne ($expected[$i] -join "`n")) { $issues.Add("$path : heading sequence differs from required outline") }
    # This guide uses plain ATX headings and inline links; reject unsupported Markdown constructs.
    if ($body -match '(?m)^\s*(?:```|~~~|\[[^\]]+\]:|<a\s)' -or $body -match '\]\[[^\]]*\]') { $issues.Add("$path : unsupported Markdown construct requires manual review") }
    $links = [regex]::Matches($body,'(?<!!)\[[^\]\r\n]+\]\((?<target>[^\s()]+)(?:\s+"[^"]*")?\)')
    $linkLike = [regex]::Matches($body,'(?<!!)\[[^\]\r\n]+\]\(')
    if ($links.Count -ne $linkLike.Count) { $issues.Add("$path : malformed or unsupported inline link") }
    foreach ($link in $links) {
        $target = $link.Groups['target'].Value
        if ($target -match '^(https?://|mailto:)') { if (-not [Uri]::IsWellFormedUriString($target,[UriKind]::Absolute)) { $issues.Add("$path : invalid external link") }; continue }
        if ($target -match '^[a-zA-Z][a-zA-Z0-9+.-]*:') { $issues.Add("$path : unsupported link scheme"); continue }
        $parts = $target -split '#',2
        $file = $path
        if ($parts[0]) { $file = [IO.Path]::GetFullPath((Join-Path (Split-Path $path) ([Uri]::UnescapeDataString($parts[0])))) }
        if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { $issues.Add("$path : missing link target $target"); continue }
        if ($parts.Count -gt 1) {
            $fragment = [Uri]::UnescapeDataString($parts[1])
            $targetText = [IO.File]::ReadAllText($file,$utf8)
            $slugs = @([regex]::Matches($targetText,'(?m)^#{1,6}\s+(.+?)\s*$') | ForEach-Object { (($_.Groups[1].Value.ToLowerInvariant() -replace '[^\p{L}\p{Nd}_\-\s]','') -replace '\s','-') })
            if (-not $fragment -or $fragment -cnotin $slugs) { $issues.Add("$path : unresolved fragment $target") }
        }
    }
    $details.Add(('- {0}: headings={1}; inline links={2}' -f @('JA','EN')[$i],$headings.Count,$links.Count))
}
for ($t = 0; $t -lt $terms.Count; $t++) {
    $jaCount = [regex]::Matches($bodies[0],[regex]::Escape($terms[$t][0])).Count
    $enCount = [regex]::Matches($bodies[1],'(?<![A-Za-z])' + [regex]::Escape($terms[$t][1]) + '(?![A-Za-z])',[Text.RegularExpressions.RegexOptions]::None).Count
    $details.Add(('- {0} / {1}: JA={2}, EN={3}' -f $terms[$t][0],$terms[$t][1],$jaCount,$enCount))
    if (($jaCount -gt 0) -ne ($enCount -gt 0)) { $issues.Add("Canonical term presence mismatch: $($terms[$t][0])") }
    if ($t -lt 6 -and ($jaCount -eq 0 -or $enCount -eq 0)) { $issues.Add("Required nation name missing: $($terms[$t][0])") }
}
$status = if ($issues.Count) { 'FAIL' } else { 'PASS' }
$report = @('# Batch 513b player guide verification','',"Result: **$status**",'', '## Scope and limits','', 'Both guides were read as strict UTF-8. Simplified-character and excluded-DLC checks use finite candidate patterns; shared Japanese/Chinese characters and unlisted variants cannot be classified by character alone. Canonical checks require the six nation names, compare presence of all ten pairs, and reject known aliases; absence of a term is not proof of semantic equivalence. The exact paired headings enforce the chapter outline, not translation accuracy. Inline local paths and basic heading fragments are checked; external links are syntax-checked only, not fetched. Reference links, HTML anchors and fenced blocks are rejected. This is not a full CommonMark parser or a game/content correctness review. Usage limits API was unavailable; begin/end observations are missing.', '', '## Evidence','') + @($details) + @('', '## Findings','')
if ($issues.Count) { $report += @($issues | ForEach-Object { '- ' + $_ }) } else { $report += '- None within the stated checks.' }
$reportDir = Split-Path ([IO.Path]::GetFullPath($ReportPath))
[IO.Directory]::CreateDirectory($reportDir) | Out-Null
[IO.File]::WriteAllText([IO.Path]::GetFullPath($ReportPath), ($report -join "`r`n") + "`r`n", $utf8)
Write-Output "$status : $ReportPath ($($issues.Count) findings)"
if ($issues.Count) { exit 1 }
exit 0
