param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
if ($args.Count -ne 0) { throw 'This fixed-scope audit does not accept arguments or DLC input.' }
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261216-wave6\277a-CrossUiIntegrationAudit.md'
$files = @(
 'Source/World/RimWorld17WorldDashboardWindow.cs',
 'Source/Colony/RimWorld17DelegatedDashboardWindow.cs',
 'Source/World/RimWorld17SixNationTreatyController.cs',
 'Source/World/RimWorld17CulturalOrderTerminalController.cs',
 'Source/Core/RimWorld17GeneBrowserWindow.cs',
 'Source/World/RimWorld17FactionSituationWindow.cs',
 'Source/World/RimWorld17HomeOnThisWorldController.cs',
 'Source/World/RimWorld17SphereGazetteController.cs',
 'Source/World/RimWorld17PlayerCityTierController.cs',
 'Source/World/RimWorld17IntrigueAndBetrayalController.cs',
 'Source/World/RimWorld17OccupationAndEvacuationController.cs',
 'Source/Colony/RimWorld17DelegatedRosterAndCrisisController.cs',
 'Source/World/RimWorld17SwarmCampaignCommandController.cs',
 'Source/World/RimWorld17GenerationalLegacyArchiveController.cs',
 'Source/World/RimWorld17DistrictEncounterAndHospitalityController.cs',
 'Source/Core/RimWorld17CampaignPresetAndBalanceController.cs',
 'Source/World/RimWorld17WorldAdapters.cs',
 'Source/World/RimWorld17LiveCampaignController.cs',
 'Tools/UiPreview/index.html'
)
$routes = @(
 @('treaties','World','RimWorld17SixNationTreatyWindow'),
 @('orders','World','RimWorld17CulturalOrderTerminalWindow'),
 @('gene','World','RimWorld17GeneBrowserWindow'),
 @('faction','World','RimWorld17FactionSituationWindow'),
 @('home','World','RimWorld17HomeOnThisWorldWindow'),
 @('gazette','World','RimWorld17SphereGazetteWindow'),
 @('city tier','World','RimWorld17PlayerCityTierWindow'),
 @('intrigue','World','RimWorld17IntrigueWindow'),
 @('occupation','World','RimWorld17OccupationAndEvacuationWindow'),
 @('roster','Colony','RimWorld17DelegatedRosterAndCrisisWindow'),
 @('swarm','World','RimWorld17SwarmCampaignCommandWindow'),
 @('legacy','World','RimWorld17GenerationalLegacyArchiveWindow'),
 @('district','World','RimWorld17DistrictEncounterAndHospitalityWindow'),
 @('preset','World','RimWorld17CampaignPresetAndBalanceWindow')
)
function Mask([string]$s) {
 $p = '(?s)//[^\r\n]*|/\*.*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*'''
 return [regex]::Replace($s, $p, [System.Text.RegularExpressions.MatchEvaluator]{ param($m) [regex]::Replace($m.Value, '[^\r\n]', ' ') })
}
function CloseBrace([string]$s,[int]$open) {
 $depth=0
 for ($i=$open; $i -lt $s.Length; $i++) {
  if ($s[$i] -eq '{') { $depth++ }
  if ($s[$i] -eq '}') { $depth--; if ($depth -eq 0) { return $i } }
 }
 throw 'Unbalanced braces in audited source.'
}
function Line([string]$s,[int]$pos) { return 1 + [regex]::Matches($s.Substring(0,$pos),"`n").Count }
function Clean([string]$s) { return $s.Trim().Replace('|','\|').Replace('`',"'") }
$texts=@{}; $masks=@{}; $hashes=@{}
$reviewed=@{
 'Source/World/RimWorld17DistrictEncounterAndHospitalityController.cs'='20CA32D5DFB579C6309BB3590A1D0CDAB73D2516D0E160A9301949A6D0734701'
 'Source/Colony/RimWorld17DelegatedDashboardWindow.cs'='F8786B1DE1E9267F479F0391E60C1CD3A2FB4125C5094EA117C5AAEBABF98D2D'
 'Source/World/RimWorld17SphereGazetteController.cs'='B52AE822D46DAEF30FEAEF7D5EC6370BB94495DD8111D231BDED9B98A0D549DC'
 'Source/World/RimWorld17SwarmCampaignCommandController.cs'='56BE1B79E7CB48917E859E09CD6FA03ECBCBC9CAB9FD8B30A1659B305B70FAB3'
 'Source/World/RimWorld17WorldAdapters.cs'='341CA3CB558C7F37EE2DA4C311279E167651C25FFCCDACB5454F1D0F299DC68B'
 'Source/Core/RimWorld17GeneBrowserWindow.cs'='D865B09E5ADC8FE295080C2684010DE130FA4683AF09A74920392563CCF5DDB4'
 'Source/Core/RimWorld17CampaignPresetAndBalanceController.cs'='BB381CEFE5EB6BB168B8C3C8D1D355456B3AB928EE68E548314F6C69E7435D40'
 'Source/Colony/RimWorld17DelegatedRosterAndCrisisController.cs'='5D81350538E0CA439D2C927E948E3F7112C287AFD45B29249FA9552A5B64A41C'
 'Source/World/RimWorld17WorldDashboardWindow.cs'='9F75DFC2CD10ECADCEB7015C5034D066AD7107DF775A2E70391C6DFEE4388354'
}
foreach ($f in $files) {
 $p=Join-Path $root $f
 if (-not (Test-Path -LiteralPath $p -PathType Leaf)) { throw "Missing required input: $f" }
 $hashes[$f]=(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash
 $texts[$f]=[IO.File]::ReadAllText($p)
 if ($f.EndsWith('.cs')) { $masks[$f]=Mask $texts[$f] }
}
$lines=New-Object 'System.Collections.Generic.List[string]'
function Add([string]$s) { $script:lines.Add($s) }
Add '# Batch 277a: 15画面クロス連動・Scribe 静的監査'
Add ''
Add '対象はプレビューの15項目：2ダッシュボード、条約・発注の2ウィンドウをまとめた1項目、12大型UI。対象16 C#ファイルと補助2 C#ファイル、画面一覧を読み取り専用で検査。画面間の到達性は静的構文上の候補であり、実行時クリックやロードの合否ではない。入力引数は一切受け付けず、対象DLC入力も受け付けない。XMLは読み込まない。'
Add ''
Add '## 起動経路：ダッシュボードからの直接構築'
Add ''
Add '| 対象 | ハブ | 検出場所 |'
Add '|---|---|---|'
foreach ($r in $routes) {
 $path=if ($r[1] -eq 'World') { $files[0] } else { $files[1] }
 $pat='\bnew\s+'+[regex]::Escape($r[2])+'\s*\('
 $matches=@([regex]::Matches($masks[$path],$pat))
 $loc=if ($matches.Count -eq 0) { '未検出（要確認）' } else { (@($matches | ForEach-Object { "$path`:$((Line $texts[$path] $_.Index))" }) -join ', ') }
 Add (('| {0} | {1} | {2} |' -f $r[0],$r[1],$loc))
}
Add ''
Add '## 読解で特定した優先確認事項'
Add ''
$changed=@($reviewed.Keys | Where-Object { $hashes[$_] -ne $reviewed[$_] })
if ($changed.Count -gt 0) {
 Add ('**警告：手動読解の基準版から変更あり。以下の所見は旧版の履歴であり、現行版の判断に使用不可。再読解が必要：** ' + ($changed -join ', '))
} else {
 Add '手動読解の関係9ファイルは読解時の SHA-256 と一致。'
}
Add ''
Add '- **P1 候補：復元順と時刻依存。** `Source/World/RimWorld17DistrictEncounterAndHospitalityController.cs:335,349,351,869,899-919,388-402`。PostLoadInit → EnsureInitialized → GetCurrentCampaignDay は LiveCampaign の CurrentRuntimeHost を読み、未準備時は TickManager または 1 にフォールバックする。保存日の欠損・0や市況欠損をこの時刻で補完し、日付・市場メモを復元するため、ホストのロード順や取得可能な時刻で結果が変わり得る。実際の旧セーブやロード順での差異は未実証。両順序・ホスト欠在・旧キー欠損を再現して確認する。'
Add '- **P2 候補：名簿起動口の余分な前提。** `Source/Colony/RimWorld17DelegatedDashboardWindow.cs:49-91`。名簿ボタンの構築自体は存在するが、ColonyMod.Current と物流 Current の両方が非nullの時だけ表示される。名簿コントローラ自体が有効でも物流がないとここから到達できない。意図された依存か確認する。'
Add '- **P2 候補：Current の静的キャッシュ。** `Source/World/RimWorld17SphereGazetteController.cs:175-187,222,225-253` と `Source/World/RimWorld17SwarmCampaignCommandController.cs:87-100,178-198`。非nullキャッシュを世界照合より先に返す。新世界インスタンスの構築／復元前後に呼ばれた場合、旧世界オブジェクトを返す可能性がある。各コンストラクタや復元での代入と実際の呼出順が必要条件であり、不具合の再現ではない。世界切替・ロード途中・失敗後の呼出を検証する。'
Add '- **言語判定：重複実装。** `Source/World/RimWorld17WorldAdapters.cs:6-10`、`Source/Colony/RimWorld17DelegatedDashboardWindow.cs:26-28`、`Source/Colony/RimWorld17DelegatedRosterAndCrisisController.cs:219-223`、`Source/Core/RimWorld17GeneBrowserWindow.cs:189-193`、`Source/Core/RimWorld17CampaignPresetAndBalanceController.cs:273-277` は同じ Japanese 接頭辞・大小無視であり、現時点で判定結果の不一致は確認していない。World/Colony ダッシュボードは構築時に言語を保持し、他画面は描画時に再判定するため、開いたまま言語変更できる環境では表示時点の差が出得る。実行時の言語切替可否は未確認。'
Add '- **Current null：検出一覧は監査対象候補。** ローカル変数に受けた場合やヘルパー経由を網羅的に証明できない。`WorldDashboardWindow.cs:64-70` のキャンペーン開始は null ガード、`DelegatedDashboardWindow.cs:85-91` の警報数は null 時 0。静的キャッシュの他世界参照は非nullでも別問題。'
Add ''
Add '上記固定の行番号・読解は当該入力版に対するもの。入力の改変後は以下の検索結果とハッシュに基づいて再読解すること。'
Add ''
Add '## Current 参照・言語判定の機械抽出'
Add ''
Add '以下は候補の索引で、各行が欠陥という意味ではない。コメント・文字列をマスクして検出。'
foreach ($f in $files) {
 if (-not $masks.ContainsKey($f)) { continue }
 $src=$texts[$f]; $ms=$masks[$f]
 $hits=@([regex]::Matches($ms,'\b(?:[A-Za-z_][\w]*\s*\.\s*Current(?:RuntimeHost)?\b|LanguageDatabase\s*\.\s*activeLanguage|RimWorld17WorldLanguageResolver\s*\.\s*Resolve\s*\()'))
 if ($hits.Count -eq 0) { continue }
 Add ''; Add ('### ' + $f)
 foreach ($h in $hits) {
  $start=$src.LastIndexOf("`n",[Math]::Max(0,$h.Index)); if ($start -lt 0) { $start=0 } else { $start++ }
  $end=$src.IndexOf("`n",$h.Index); if ($end -lt 0) { $end=$src.Length }
  Add ('- L{0}: `{1}`' -f (Line $src $h.Index),(Clean $src.Substring($start,$end-$start)))
 }
}
Add ''; Add '## ExposeData の範囲と直接呼出の機械抽出'; Add ''
Add 'メソッド本体の直接呼出一覧。間接呼出、プロパティ、外部型、ゲーム側の実行順、各fieldの意味は静的抽出だけでは証明できない。PostLoadInit 以外の相も含む。'
foreach ($f in $files) {
 if (-not $masks.ContainsKey($f)) { continue }
 $src=$texts[$f]; $ms=$masks[$f]
 $methods=@([regex]::Matches($ms,'\b(?:public|private|protected|internal)\s+(?:override\s+)?void\s+ExposeData\s*\(\s*\)\s*\{'))
 foreach ($method in $methods) {
  $open=$method.Index+$method.Length-1; $end=CloseBrace $ms $open
  $body=$ms.Substring($open,$end-$open+1)
  $calls=@([regex]::Matches($body,'\b[A-Za-z_][\w]*(?:\s*\.\s*[A-Za-z_][\w]*)*(?:\s*<[^;{}()]+>)?\s*\(') | ForEach-Object { $_.Value.TrimEnd(' ','(') } | Sort-Object -Unique)
  $phases=@([regex]::Matches($body,'\bLoadSaveMode\s*\.\s*\w+') | ForEach-Object { $_.Value } | Sort-Object -Unique)
  Add ('- `{0}:{1}-{2}`; phases: {3}; calls: {4}' -f $f,(Line $src $method.Index),(Line $src $end),$(if($phases.Count){$phases -join ', '}else{'明示なし'}),($calls -join ', '))
 }
}
Add ''; Add '## 原本 SHA-256'; Add ''
foreach ($f in $files) { Add ('- `{0}`: `{1}`' -f $f,$hashes[$f]) }
foreach ($f in $files) {
 if ((Get-FileHash -LiteralPath (Join-Path $root $f) -Algorithm SHA256).Hash -ne $hashes[$f]) { throw "Input changed during audit: $f" }
}
Add ''; Add '実機操作、セーブ再ロード、旧セーブ互換、全フィールド比較、Tier 1 最終検収は未実施。語彙ベースの抽出は漏れや誤検出を含む。'
Add '指定ビルドのログは `work/codex-277a-build.log`。Build-1.7.ps1 は C# 5 を指定するが /warnaserror+ は設定していない。ログで診断数を確認する。get_usage_limits はこのセッションに公開されず開始・終了の観測は欠測。Workflow preflight は Python の WindowsApps エイリアスを起動できず未実施。'
[IO.Directory]::CreateDirectory((Split-Path $out -Parent)) | Out-Null
[IO.File]::WriteAllLines($out,$lines,(New-Object System.Text.UTF8Encoding($false)))
Write-Output "Audit written: $out"
