[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$output = Join-Path $root 'work\codex-sprint-20261218-wave8\378a-AllWavesModelCatalogAndWiring.md'
$files = @(Get-ChildItem -Path (Join-Path $root 'Source\Core'),(Join-Path $root 'Source\World'),(Join-Path $root 'Source\Colony') -Filter '*.cs' -File -Recurse | Sort-Object FullName)
$controllers = @($files | Where-Object { $_.Name -like 'RimWorld17*.cs' })
$sources = @($files | Where-Object { $_.Name -notlike 'RimWorld17*.cs' })
function Relative($file) { $file.FullName.Substring($root.Length + 1).Replace('\','/') }
function Tokens([string]$name) {
    $name = $name -creplace '([a-z0-9])([A-Z])', '$1 $2'
    return @($name -split '[^A-Za-z0-9]+' | Where-Object { $_.Length -ge 4 -and $_ -notmatch '^(Model|Controller|RimWorld17|World|Colony|Core|Bridge|Window|Adapter|Runtime|And|The|With|Tests|Xml|Pure|System)$' } | ForEach-Object { $_.ToLowerInvariant() } | Select-Object -Unique)
}
function Domain([string]$name) {
    switch -Regex ($name) {
        'Save|Scribe|Xml|Persist|Migration|Codec' { return '保存・XML・移行' }
        'Alert|Dashboard|Sidebar|Gizmo|Dialog|Window|UI|Inspector' { return 'UI・通知' }
        'Dlc|Royalty|Ideology|Biotech|Odyssey|Gene' { return 'DLC・遺伝子' }
        'Lira|Chronicle|Story|Lore|Legacy|Memorial|Quest|Narrative' { return '物語・継承' }
        'Caravan|Logistic|Supply|Trade|Market|Econom|Resource' { return '物流・経済' }
        'Treaty|Diploma|Faction|Council|Relation|Nation|Culture' { return '外交・文化' }
        'City|District|Territory|Siege|Defense|Combat|Swarm|War' { return '都市・領域・戦闘' }
        'Health|Medical|Disease|Food|Colony|Resident|Pawn|Work' { return '入植地・住民' }
        'Test|Audit|Valid|Evidence|Smoke|Benchmark|Stress' { return '検証・監査' }
        'Def|Export|Asset|Art|Localiz|Content' { return 'コンテンツ・出力' }
        default { return '基盤・その他' }
    }
}
$controllerData = foreach ($c in $controllers) {
    [pscustomobject]@{ File=$c; Text=[IO.File]::ReadAllText($c.FullName); Tokens=@(Tokens $c.BaseName) }
}
$rows = foreach ($f in $sources) {
    $text = [IO.File]::ReadAllText($f.FullName)
    $types = @([regex]::Matches($text, '(?m)^\s*(?:public|internal)\s+(?:(?:sealed|static|abstract|partial)\s+)*(?:class|struct|enum|interface)\s+([A-Za-z_]\w*)') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
    $hits = @()
    foreach ($c in $controllerData) {
        $matched = @($types | Where-Object { $_.Length -ge 5 -and $c.Text -match ('\b' + [regex]::Escape($_) + '\b') })
        if ($matched.Count -gt 0) { $hits += ('`' + (Relative $c.File) + '` (' + (($matched | Select-Object -First 3) -join ', ') + ')') }
    }
    $tokens = @(Tokens $f.BaseName)
    $candidates = @($controllerData | ForEach-Object {
        $c = $_; $common = @($tokens | Where-Object { $c.Tokens -contains $_ })
        if ($common.Count -gt 0) { [pscustomobject]@{ Path=(Relative $c.File); Score=$common.Count; Terms=($common -join ',') } }
    } | Sort-Object @{Expression='Score';Descending=$true},Path | Select-Object -First 3)
    $external = $text -match '(?m)^\s*using\s+(Verse|RimWorld|UnityEngine)(\.|\s*;)'
    [pscustomobject]@{File=$f; Types=$types; Hits=$hits; Candidates=$candidates; Domain=(Domain $f.BaseName); External=$external}
}
$lines = New-Object 'System.Collections.Generic.List[string]'
function Add([string]$s) { $lines.Add($s) }
Add '# Wave 1〜8 モデル統合カタログと 1.7 配線設計案'
Add ''
Add '本書は現在の Source/Core・World・Colony の全 C# ファイルを走査した静的棚卸し。Wave 番号はファイルから確実に判定できないため割り当てない。名前分類と候補は機械的な仮説で、Tier 1 の仕様・保存互換判断と実機検証を要する。'
Add (('走査: C# {0} 件、RimWorld17 接続側 {1} 件、その他 {2} 件。純粋性は using 文の簡易判定であり確証ではない。' -f $files.Count,$controllers.Count,$sources.Count))
Add '対象 DLC: Royalty / Ideology / Biotech / Odyssey。実装・ゲーム実行・セーブ互換・1.7.5037 互換の検証結果ではない。'
Add ''
Add '## 優先統合ロードマップ（提案・未承認）'
Add '1. 基盤と保存境界: 既存ホスト、状態所有者、Scribe と純粋モデル間の変換・旧セーブ移行を原本で確認。読み込み失敗時の復旧と DLC 不在の扱いを決定する。'
Add '2. 読み取り表示: ダッシュボード、警報、世界概要にスナップショットを渡し、更新頻度・無効化・例外時の表示を定義する。'
Add '3. 操作系: 外交・都市・隊商の入力検証、権限、重複操作防止と結果のゲーム状態への反映を設計する。'
Add '4. 物語・DLC・長期経過: 解放条件と 4 DLC の各組合せを検証し、既存イベントとの重複やセーブ継続性を確認する。'
Add '5. 各段階で個別モデル試験、境界結合試験、既存手順による実ゲームと旧セーブの検証、Tier 1 最終検収を実施する。'
Add ''
Add '## 分類別件数（名前ベース）'
foreach ($g in ($rows | Group-Object Domain | Sort-Object Name)) { Add ('- ' + $g.Name + ': ' + $g.Count) }
Add ''
Add '## 接続側ファイル'
foreach ($c in $controllers) { Add ('- `' + (Relative $c) + '`') }
Add ''
Add '## ファイル別責務と配線'
Add '型名の一致はソース内の文字列一致であり、コメントや宣言も含む。候補はファイル名の共通語順であり、接続の存在・適合性を示さない。既存接続がなく候補が空の場合は未割当。Model 名以外も漏れ防止のため列挙する。'
Add ''
Add '| ファイル | 分類 | 宣言型 | 接続側の型名一致 | 接続候補（共通語） | 判定 |'
Add '| --- | --- | --- | --- | --- | --- |'
foreach ($r in $rows) {
    $typesText = if ($r.Types.Count) { ($r.Types -join ', ') } else { '検出なし' }
    $hitText = if ($r.Hits.Count) { $r.Hits -join '<br>' } else { '検出なし' }
    $candidateText = if ($r.Candidates.Count) { (@($r.Candidates | ForEach-Object { '`' + $_.Path + '` (' + $_.Terms + ')' }) -join '<br>') } else { '未割当' }
    $kind = if ($r.External) { 'ゲーム依存 using あり・要確認' } else { '純粋候補・要確認' }
    Add ('| `' + (Relative $r.File) + '` | ' + $r.Domain + ' | ' + $typesText + ' | ' + $hitText + ' | ' + $candidateText + ' | ' + $kind + ' |')
}
[IO.Directory]::CreateDirectory((Split-Path $output -Parent)) | Out-Null
[IO.File]::WriteAllLines($output, $lines, (New-Object Text.UTF8Encoding($true)))
Write-Host ('Catalog: {0}; files={1}; controllers={2}; other={3}' -f $output,$files.Count,$controllers.Count,$sources.Count)
