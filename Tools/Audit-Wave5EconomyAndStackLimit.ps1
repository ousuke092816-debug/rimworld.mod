param(
    [string]$SourceRoot = (Join-Path (Split-Path $PSScriptRoot -Parent) 'Source'),
    [string]$ReportPath = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261216-wave5\224-EconomyAndStackLimitAudit.md'),
    [string[]]$Dlc = @('Royalty', 'Ideology', 'Biotech', 'Odyssey')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$root = [IO.Path]::GetFullPath((Split-Path $PSScriptRoot -Parent))
$source = [IO.Path]::GetFullPath($SourceRoot)
$report = [IO.Path]::GetFullPath($ReportPath)
$allowed = @('Royalty', 'Ideology', 'Biotech', 'Odyssey')
foreach ($item in $Dlc) {
    if ($allowed -cnotcontains $item) { throw "Unsupported DLC: $item" }
}
if ($source -notlike ($root + '\*') -or -not (Test-Path -LiteralPath $source -PathType Container)) { throw 'SourceRoot must be an existing directory under the workspace.' }
$work = [IO.Path]::GetFullPath((Join-Path $root 'work')) + '\'
if (-not $report.StartsWith($work, [StringComparison]::OrdinalIgnoreCase) -or $report.StartsWith($source + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'ReportPath must be under work and outside SourceRoot.' }
$files = @(Get-ChildItem -LiteralPath $source -Filter 'RimWorld17*.cs' -File -Recurse | Sort-Object FullName)
if ($files.Count -eq 0) { throw 'No matching source files.' }
$data = @{}
foreach ($file in $files) {
    $relative = 'Source/' + $file.FullName.Substring($source.Length + 1).Replace('\','/')
    $data[$relative] = @{ Lines = [IO.File]::ReadAllLines($file.FullName); Hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash }
}
$checks = @(
    @{ Name='Silver / payment'; Pattern='(?i)\bsilver\b|silver(?:fee|cost|price|spent|total|amount|available)|(?:consume|count|pay)\w*(?:silver|resource|thing|item)' },
    @{ Name='Drop pod'; Pattern='DropPodUtility\s*\.\s*DropThingsNear\s*\(' },
    @{ Name='Stack construction and limits'; Pattern='\bstackCount\b|\bstackLimit\b|MaxDropPodBatchItems|MaxDropStackChunk|SilverSafeStackLimit' },
    @{ Name='Debit and object creation'; Pattern='\.SplitOff\s*\(|\.Destroy\s*\(|ThingMaker\s*\.\s*MakeThing\s*\(' },
    @{ Name='Repeat / completion state'; Pattern='(?i)\b(?:claim|claimed|complete|completed|cooldown|receipt|reward|dividend|settle|settlement)\w*\b' },
    @{ Name='Amount, boundary and overflow'; Pattern='(?i)\b(?:amount|count|cost|fee|price|remaining|remain|total|delta|checked)\w*\b' }
)
$hits = @{}
foreach ($check in $checks) {
    $found = New-Object 'System.Collections.Generic.List[object]'
    foreach ($path in ($data.Keys | Sort-Object)) {
        $lines = $data[$path].Lines
        for ($i=0; $i -lt $lines.Length; $i++) {
            if ($lines[$i] -match $check.Pattern) { $found.Add([pscustomobject]@{Path=$path; Line=$i+1; Code=$lines[$i].Trim()}) }
        }
    }
    $hits[$check.Name] = $found
}
function Locate([string]$path, [string]$literal) {
    if (-not $data.ContainsKey($path)) { throw "Review anchor file missing: $path" }
    $lines = $data[$path].Lines
    $matches = @(for ($i=0; $i -lt $lines.Length; $i++) { if ($lines[$i].Contains($literal)) { $i } })
    if ($matches.Count -ne 1) { throw "Review anchor changed or ambiguous: $path :: $literal" }
    return [pscustomobject]@{Path=$path; Line=$matches[0]+1; Code=$lines[$matches[0]].Trim()}
}
function Esc([string]$s) { return $s.Replace('|','\|').Replace('`','\`') }
$findings = New-Object 'System.Collections.Generic.List[object]'
function Finding([string]$priority, [string]$title, [string]$path, [string]$anchor, [string]$evidence, [string]$recommendation) {
    $loc = Locate $path $anchor
    $findings.Add([pscustomobject]@{Priority=$priority; Title=$title; Location=$loc; Evidence=$evidence; Recommendation=$recommendation})
}
Finding 'P1' '注文代金の喪失と成功表示' 'Source/World/RimWorld17CulturalOrderTerminalController.cs' 'ConsumeHomeSilver(home, price);' '178行付近で先に徴収し、配送例外を捕捉後も注文数と支出を更新して成功を返す。配送が投入前に失敗する場合に代金を失う。途中投入後の結果は未確認。' '取引IDと保留状態を設け、投入結果を確定し、未投入なら返金または再配送可能にする。途中投入も冪等に照合する。'
Finding 'P1' '文化依頼の報酬喪失' 'Source/World/RimWorld17CulturalQuestBoardController.cs' 'st.completed = true;' '資材消費後、配送呼び出し前に完了を確定する。配送例外なら再実行時に完了済みとして拒否され、未投入報酬が失われ得る。' '消費・完了・配送を取引ID付き保留にし、配送済みを照合して未投入分のみ再試行可能にする。'
Finding 'P1' '配当配送失敗でもクールダウン' 'Source/World/RimWorld17SixNationTreatyController.cs' 'lastDividendDay = CurrentDay();' '配送例外を警告だけで捕捉し、日付と回数を更新して受領成功を返す。投入前の失敗では配当が失われ得る。' '投入確認前に受領確定せず、途中成功を含む取引ID付き保留を保存して冪等に再開する。'
Finding 'P2' '500枚上限をDef上限だけで分割' 'Source/World/RimWorld17SixNationTreatyController.cs' 'int silverLimit = Math.Max(1, ThingDefOf.Silver.stackLimit);' '配当は最大6か国×140=840。SilverのDef上限が500を超える環境では1スタックが500を超え得る。現行Def値と実機挙動は本監査で未確認。' '要求された500と有効なDef上限の小さい方を上限に分割し、合計個数も保存する。'
Finding 'P2' '負の決済額を成功扱い' 'Source/World/RimWorld17DistrictEncounterAndHospitalityController.cs' 'if (amount <= 0)' 'TryConsumeColonySilverは負額でもtrueを返す。呼出元の負額到達性は別途検証が必要で、現時点で不正利得は立証していない。' '負額を拒否し、0の可否を契約として明示する。呼出元・復元値の境界テストを追加する。'
$support = @(
    (Locate 'Source/World/RimWorld17CulturalOrderTerminalController.cs' 'DropPodUtility.DropThingsNear(spot, home, new List<Thing> { item }'),
    (Locate 'Source/World/RimWorld17CulturalOrderTerminalController.cs' 'totalOrdersPlaced++;'),
    (Locate 'Source/World/RimWorld17CulturalQuestBoardController.cs' 'if (st.completed) return ja'),
    (Locate 'Source/World/RimWorld17CulturalQuestBoardController.cs' 'DropPodUtility.DropThingsNear(dropSpot, homeMap, rewards'),
    (Locate 'Source/World/RimWorld17SixNationTreatyController.cs' 'DropPodUtility.DropThingsNear(spot, home, bundle'),
    (Locate 'Source/World/RimWorld17SixNationTreatyController.cs' 'Log.Warning("[Inheritance.World] ClaimTradeDividends drop warning:'),
    (Locate 'Source/World/RimWorld17SixNationTreatyController.cs' 'int silverTotal = compacts * 140;'),
    (Locate 'Source/World/RimWorld17DistrictEncounterAndHospitalityController.cs' 'int silverCost = this.currentEncounter.Option1SilverCost;')
)
$out = New-Object 'System.Collections.Generic.List[string]'
$out.Add('# Batch 224a: シルバー決済・配送静的監査')
$out.Add('')
$out.Add(('生成 UTC: {0:u}。現行ソース {1} ファイル、検索項目 {2}、候補 {3} 件。' -f [DateTime]::UtcNow,$files.Count,$checks.Count,$findings.Count))
$out.Add('対象は Source 以下の全 RimWorld17*.cs。Tests と work の隔離コピー・提案は現行製品ソースではないため除外。各原本の SHA-256 と検索結果を以下に記載する。')
$out.Add('検索は行単位の文字列照合で、コメントや文字列リテラルも含む。候補は手動レビュー用の固定アンカーを再検証するものであり、全経路の意味解析・安全性証明ではない。アンカーが変化した場合は停止し再レビューを要する。')
$out.Add('500 は本依頼のスタック当たり上限として検査。配送呼び出し全体を500個以下にする規約まで成立するとは判定しない。配送APIの原子性、実行時Def、セーブ復旧、ゲーム内再現、販売価格、他MODは未検証。')
$out.Add('')
$out.Add('## 候補（重大度は静的評価、要 Tier 1 検証）')
$out.Add('')
$out.Add('| 優先度 | 内容 | ファイル:行 | 根拠コード抜粋と条件 | 推奨修正 |')
$out.Add('|---|---|---|---|---|')
foreach ($f in $findings) { $out.Add(('| {0} | {1} | `{2}:{3}` | `{4}` — {5} | {6} |' -f $f.Priority,(Esc $f.Title),$f.Location.Path,$f.Location.Line,(Esc $f.Location.Code),(Esc $f.Evidence),(Esc $f.Recommendation))) }
$out.Add('')
$out.Add('関連する呼び出し・状態の根拠:')
foreach ($h in $support) { $out.Add(('- `{0}:{1}` `{2}`' -f $h.Path,$h.Line,(Esc $h.Code))) }
$out.Add('')
$out.Add('## 検査項目とヒット数')
$out.Add('')
$out.Add('| 項目 | 該当行数 |')
$out.Add('|---|---:|')
foreach ($check in $checks) { $out.Add(('| {0} | {1} |' -f $check.Name,$hits[$check.Name].Count)) }
$out.Add('')
$out.Add('0件の P0 は検索で安全が証明されたことを意味しない。無限増殖・二重受領・負値の全入力空間や配送失敗後の状態は静的文字列検索のみでは確定できない。')
$out.Add('例: CaravanFormationBridge は負の初期残高を拒否し、決済キーの再利用を検査し、残高更新に checked を使用する。一方、これは他の経路の安全性を保証しない。')
$out.Add('')
$out.Add('## 配送呼び出し一覧')
$out.Add('')
foreach ($h in $hits['Drop pod']) { $out.Add(('- `{0}:{1}` `{2}`' -f $h.Path,$h.Line,(Esc $h.Code))) }
$out.Add('')
$out.Add('## 原本一覧・SHA-256')
$out.Add('')
foreach ($path in ($data.Keys | Sort-Object)) { $out.Add(('- `{0}` `{1}`' -f $path,$data[$path].Hash)) }
$out.Add('')
$out.Add('## 検索ヒット原文索引')
foreach ($check in $checks) {
    $out.Add('')
    $out.Add(('### {0}' -f $check.Name))
    $out.Add('')
    foreach ($h in $hits[$check.Name]) { $out.Add(('- `{0}:{1}` `{2}`' -f $h.Path,$h.Line,(Esc $h.Code))) }
}
foreach ($file in $files) {
    $relative = 'Source/' + $file.FullName.Substring($source.Length + 1).Replace('\','/')
    if ((Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash -ne $data[$relative].Hash) { throw "Source changed during audit: $relative" }
}
$parent = Split-Path -Parent $report
if (-not (Test-Path -LiteralPath $parent)) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }
[IO.File]::WriteAllLines($report, $out, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ('Files={0}; checks={1}; findings={2}; report={3}' -f $files.Count,$checks.Count,$findings.Count,$report)
