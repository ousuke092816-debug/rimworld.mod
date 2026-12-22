param(
    [string]$ProjectRoot = (Split-Path $PSScriptRoot -Parent),
    [string]$ReportPath,
    [string[]]$Dlc = @('Royalty', 'Ideology', 'Biotech', 'Odyssey')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
foreach ($item in $Dlc) {
    if (@('Royalty', 'Ideology', 'Biotech', 'Odyssey') -cnotcontains $item) { throw "Unsupported DLC: $item" }
}
$root = [IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\')
if (-not $ReportPath) { $ReportPath = Join-Path $root 'work\codex-sprint-20261216-wave5\226-CanonicalParityAndJaEnAudit.md' }
$report = [IO.Path]::GetFullPath($ReportPath)
$workRoot = [IO.Path]::GetFullPath((Join-Path $root 'work')).TrimEnd('\') + '\'
if (-not $report.StartsWith($workRoot, [StringComparison]::OrdinalIgnoreCase)) { throw 'Report must be inside work.' }
$sourceDir = Join-Path $root 'Source'
$releaseDir = Join-Path $root 'Docs\Release'
if (-not (Test-Path -LiteralPath $sourceDir -PathType Container) -or -not (Test-Path -LiteralPath $releaseDir -PathType Container)) { throw 'Missing Source or Docs/Release.' }
$source = @(Get-ChildItem -LiteralPath $sourceDir -Filter 'RimWorld17*.cs' -Recurse -File | Sort-Object FullName)
$docs = @(Get-ChildItem -LiteralPath $releaseDir -Filter '*.md' -File | Sort-Object FullName)
if ($source.Count -eq 0 -or $docs.Count -eq 0) { throw 'An audit input group is empty.' }
$files = @($source) + @($docs)
$canonical = [ordered]@{
    '星墓'='Starmound'; '鉄樹'='Irontree'; '炉'='Forge'; '白冠'='Whitecrown'; '潮環'='Tidering'; '空標'='Skymark'
    '碑原評議会'='Stelefield Council'; '根海共同体'='Rootsea Commonwealth'; '炉路氏族連盟'='Forgeroad Clan League'; '白冠諸侯盟約'='Whitecrown Compact'; '潮衡水務連邦'='Tidebalance Hydro-Federation'; '遠標観測同盟'='Farbeacon Observatory League'
    '第一碑庭'='First Stele Court'; '万根の庭'='Garden of Ten Thousand Roots'; '千炉環'='Thousand-Hearth Ring'; '白冠の座'='Seat of Whitecrown'; '分水の都'='City of Divided Waters'; '灯群台'='Lantern Array'
    '還元群'='Reduction Swarm'; '継承圏'='Inheritance Sphere'; 'リラ・継ぎ手'='Lira, the Inheritor'; 'この星の家'='Home on This World'
}
# Deliberately conservative: characters distinctive of simplified Chinese, not all Han.
# Exclude characters also used in ordinary Japanese; this is a finite candidate list, not a language classifier.
$simplified = '这为们没个发实选进过还应对关开闭产龙风门长东无从时说话让动电线组继传变类资级觉观标环铁树归众联议协权战场护备务启项优预设满员总览监测检验构获爱'
$results = New-Object 'System.Collections.Generic.List[object]'
$counts = [ordered]@{ CanonicalPairs = 0; TernaryPairs = 0; PlaceholderPairs = 0; SimplifiedCharacters = 0; ReleaseNationFields = 0 }
function Add-Finding($severity, $kind, $path, $line, $snippet, $recommendation) {
    $results.Add([pscustomobject]@{Severity=$severity; Kind=$kind; Path=$path; Line=$line; Snippet=$snippet.Trim(); Recommendation=$recommendation})
}
function Get-LineNumber([string]$text, [int]$index) { return 1 + ([regex]::Matches($text.Substring(0, $index), "`n")).Count }
function Get-Placeholders([string]$s) { $items = @([regex]::Matches($s, '(?<!\{)\{\d+(?:,[^}:]+)?(?::[^}]+)?\}(?!\})') | ForEach-Object { $_.Value } | Sort-Object); return ($items -join ',') }
function Escape-Cell([string]$s) { return ($s -replace '\|', '\|' -replace '\r?\n', ' ' -replace '`', "'") }
$literal = '"((?:\\.|[^"\\\r\n])*)"'
$pairPattern = '(?=(' + $literal + '\s*(?:,|:)\s*' + $literal + '))'
$ternaryPattern = '(?i)\b(?:ja|japanese|isJapanese\(\))\s*\?\s*' + $literal + '\s*:\s*' + $literal
$records = New-Object 'System.Collections.Generic.List[object]'
foreach ($file in $files) {
    $relative = $file.FullName.Substring($root.Length + 1).Replace('\','/')
    $before = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $text = [IO.File]::ReadAllText($file.FullName, [Text.Encoding]::UTF8)
    $lines = [regex]::Split($text, '\r?\n')
    foreach ($m in [regex]::Matches($text, $pairPattern)) {
        $ja = $m.Groups[2].Value; $en = $m.Groups[3].Value
        if ($canonical.Contains($ja) -and $en -notmatch '[\u3040-\u30ff\u3400-\u9fff]' -and $en -match '[A-Za-z]' -and $en -cnotmatch '^[A-Z]{2,4}$') {
            $counts.CanonicalPairs++
            if ($en -cne $canonical[$ja]) { Add-Finding 'P1' '正準名の対不一致' $relative (Get-LineNumber $text $m.Index) $m.Groups[1].Value ("表示名を「{0} / {1}」に統一し、旧キーやセーブ互換は Tier 1 で判断。" -f $ja,$canonical[$ja]) }
        }
    }
    foreach ($m in [regex]::Matches($text, $ternaryPattern)) {
        $counts.TernaryPairs++; $counts.PlaceholderPairs++
        $ja = $m.Groups[1].Value; $en = $m.Groups[2].Value
        $line = Get-LineNumber $text $m.Index
        if ((Get-Placeholders $ja) -cne (Get-Placeholders $en)) { Add-Finding 'P1' '日英プレースホルダー不一致' $relative $line $m.Value '引数番号・書式を両言語で照合し、意図的な差異は個別確認。' }
        if ($en -match '[\u3040-\u30ff\u3400-\u9fff]' -or ($ja -notmatch '[\u3040-\u30ff\u3400-\u9fff]' -and $ja -match '[A-Za-z]')) { Add-Finding 'P2' '日英言語候補' $relative $line $m.Value '両分岐が意図した言語か確認し、必要なら翻訳する。' }
    }
    for ($i=0; $i -lt $lines.Length; $i++) {
        $lineText = $lines[$i]
        foreach ($ch in ($lineText.ToCharArray() | Select-Object -Unique)) {
            if ($simplified.IndexOf($ch) -ge 0) { $counts.SimplifiedCharacters++; Add-Finding 'P2' '簡体字候補' $relative ($i+1) $lineText ("「{0}」の文脈と言語を確認し、必要なら日本語表記へ修正。" -f $ch) }
        }
        # Explicit release nation/capital fields; no attempt to infer arbitrary prose or IDs.
        if ($file.DirectoryName -eq $releaseDir -and $lineText -match '(?:国家|首都|Nation|Capital)\s*[：:]') {
            $counts.ReleaseNationFields++
            foreach ($m in [regex]::Matches($lineText, '(?i)(?:Nation|Capital):\s*\[b\]([^\[(]+)')) {
                $value = $m.Groups[1].Value.Trim()
                if (@($canonical.Values) -cnotcontains $value) { Add-Finding 'P1' 'リリース国家・首都候補' $relative ($i+1) $lineText '該当文化の正準国家・首都名と照合する。' }
            }
        }
    }
    $after = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    if ($before -ne $after) { throw "Input changed during audit: $relative" }
    $records.Add([pscustomobject]@{Path=$relative; Hash=$before; Lines=$lines.Length})
}
$out = New-Object 'System.Collections.Generic.List[string]'
$out.Add('# Wave 5 Batch 226a: 正準名・日英静的監査')
$out.Add('')
$out.Add(('実行 UTC: {0}  | 対象: C# {1} ファイル、Release Markdown {2} ファイル、計 {3} ファイル。' -f [DateTime]::UtcNow.ToString('yyyy-MM-dd HH:mm:ss'),$source.Count,$docs.Count,$files.Count))
$out.Add('検査項目は 5 種: 正準名リテラル対、日英三項式の言語候補、同プレースホルダー、有限の簡体字候補文字、リリース文書の明示国家・首都欄。')
$out.Add(('検査回数: 正準名対 {0}、日英三項式 {1}、プレースホルダー対 {2}、簡体字候補ヒット {3}、明示欄 {4}。' -f $counts.CanonicalPairs,$counts.TernaryPairs,$counts.PlaceholderPairs,$counts.SimplifiedCharacters,$counts.ReleaseNationFields))
$out.Add(('検出候補: P0={0}, P1={1}, P2={2}。候補であり、文脈・影響度は個別確認が必要。' -f @($results | Where-Object Severity -eq 'P0').Count,@($results | Where-Object Severity -eq 'P1').Count,@($results | Where-Object Severity -eq 'P2').Count))
$out.Add('')
$out.Add('## 判定方法と限界')
$out.Add('全対象を UTF-8 として読み、監査の前後に各ファイルの SHA-256 を比較。正準表は依頼の10名称と Release/SteamWorkshop_Description_{JA,EN}.md の国家・首都対応を採用。日英の隣接文字列対（カンマまたはコロン）で日本語が完全一致した箇所を照合する。2～4字の大文字のみの英語は短縮表示として除外する。')
$out.Add('簡体字は有限の候補文字のみであり、日本語の旧字体・常用文字やコード識別子を誤検出し得る。網羅的な簡体字ゼロの証明ではない。日英対称性はリテラル三項式とその書式引数のみで、配列、別文、関数呼び出し、翻訳キー、意味の等価性は未判定。国家名抽出も明示欄と既知の日本語に隣接する英語に限定し、未知の架空名ゼロは証明できない。コメント・互換用別名も候補に含まれ得る。')
$out.Add('XML は読み込まず、ゲーム起動・セーブ互換・DLC 実行・最終検収は対象外。DLC 引数は4種のみ受理。成果物は製品への修正指示ではなく Tier 1 向けの静的レビュー証拠。')
$out.Add('')
$out.Add('## 正準対応表')
$out.Add('| 日本語 | English |'); $out.Add('|---|---|')
foreach ($key in $canonical.Keys) { $out.Add(('| {0} | {1} |' -f $key,$canonical[$key])) }
$out.Add('')
$out.Add('## P0 / P1 / P2 候補（全件）')
$out.Add('| 優先度 | 種別 | ファイル:行 | 根拠抜粋 | 推奨修正案 |'); $out.Add('|---|---|---|---|---|')
foreach ($f in $results) { $out.Add(('| {0} | {1} | `{2}:{3}` | `{4}` | {5} |' -f $f.Severity,$f.Kind,$f.Path,$f.Line,(Escape-Cell $f.Snippet),(Escape-Cell $f.Recommendation))) }
if ($results.Count -eq 0) { $out.Add('| — | 検出なし | 全対象 | 上記の有限な規則のヒットなし | 対象外の方式は別途確認 |') }
$out.Add('')
$out.Add('## 対象原本と SHA-256')
$out.Add('| パス | 行数 | SHA-256 |'); $out.Add('|---|---:|---|')
foreach ($rec in $records) { $out.Add(('| `{0}` | {1} | `{2}` |' -f $rec.Path,$rec.Lines,$rec.Hash)) }
$parent = Split-Path $report -Parent
New-Item -ItemType Directory -Path $parent -Force | Out-Null
[IO.File]::WriteAllText($report, (($out -join "`r`n") + "`r`n"), (New-Object Text.UTF8Encoding($true)))
Write-Output ("Report: {0}; inputs={1}; P0={2}; P1={3}; P2={4}" -f $report,$files.Count,@($results | Where-Object Severity -eq 'P0').Count,@($results | Where-Object Severity -eq 'P1').Count,@($results | Where-Object Severity -eq 'P2').Count)
