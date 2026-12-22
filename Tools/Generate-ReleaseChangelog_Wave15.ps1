$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root 'Docs\CurrentStatus.md'
$output = Join-Path $root 'work\codex-terra-wave15'
$status = [System.IO.File]::ReadAllText($source, [System.Text.Encoding]::UTF8)
# Curated bilingual summaries are emitted only while their source anchors remain present.
$anchors = @('InheritanceSphere_0.4.17-rw1.7.5037.zip', '全 29 系統', 'Stage 6　継承圏 0.4.18', '継承圏報の48記事', '出典300件', '旧セーブ独立照合', '長期負荷・目視・Tier 1 検収は未実施')
foreach ($anchor in $anchors) {
    if (-not $status.Contains($anchor)) { throw "Source anchor missing: $anchor" }
}
$ja = @'
# 継承圏 変更履歴

対象：Royalty / Ideology / Biotech / Odyssey。以下は制作状況に基づく整理案です。

## v0.4.17
- 世界とコロニーの操作画面を拡充し、交易、祭典、難民支援、医療、施設管理などを接続。
- 29系統について保存と再読込の実行記録があります。

## v0.4.18
- 継承圏報、24都市の名所、8シナリオ、24祭典、6文化の依頼や刻印付き家宝を接続。
- 還元群の8種と中枢4段階を接続し、戦闘時の通知、撃破記録、報酬と解放号外の順序を修正。
- 記事、見聞録、リラの語りと名工伝承を追加し、日英キーを照合。
- 食料予測の保存時刻と祭典得点表の初期化を修正。旧セーブの限定試験で継承圏データの再読込を照合。
- Steam 1.7.5041 rev1065 の限定実行と配布候補の整合性を確認。ゲーム側の警告や途中失敗は原記録に残っています。

## v0.5.0 RC に向けて
- RC の内容と公開は未確定です。画面目視、長期負荷、Tier 1 最終検収が残っています。
- 旧セーブは限定試験の結果であり、あらゆるセーブの互換性を保証するものではありません。

出典：Docs/CurrentStatus.md（2026-12-19 の記録）。
'@
$en = @'
# Inheritance Sphere changelog

Scope: Royalty / Ideology / Biotech / Odyssey. This is a curated draft based on the development status.

## v0.4.17
- Expanded world and colony screens, connecting trade, festivals, refugee support, medical care, and facility management.
- Save and reload runs were recorded for 29 systems.

## v0.4.18
- Connected the sphere news, landmarks in 24 cities, 8 scenarios, 24 festivals, requests from 6 cultures, and inscribed heirlooms.
- Connected eight Reduction Swarm types and four core stages; corrected combat notifications, defeat records, rewards, and the order of liberation bulletins.
- Added articles, travel accounts, Lira's narration, and master artisan lore, and checked Japanese and English keys.
- Fixed food forecast save timing and festival score initialization. A limited legacy-save test compared reloaded Inheritance Sphere data.
- Recorded limited runs on Steam 1.7.5041 rev1065 and checked release-candidate package integrity. Game warnings and intermediate failures remain in the original records.

## Toward v0.5.0 RC
- RC contents and release are undecided. Visual inspection, long-duration load testing, and final Tier 1 acceptance remain outstanding.
- The legacy-save result is limited to the test performed and does not guarantee compatibility with every save.

Source: Docs/CurrentStatus.md (records dated 2026-12-19).
'@
$utf8 = New-Object System.Text.UTF8Encoding($false)
foreach ($body in @($ja, $en)) {
    if ($body -match '(?i)Anomaly') { throw 'Excluded DLC detected in output.' }
    # This detects a selected set of simplified-only characters, not all Chinese usage.
    if ($body -match '[汉语龙国门体简变过这为与后发爱]') { throw 'Simplified character detected in output.' }
}
New-Item -ItemType Directory -Force -Path $output | Out-Null
[System.IO.File]::WriteAllText((Join-Path $output '690a-Changelog_JA.md'), $ja + "`n", $utf8)
[System.IO.File]::WriteAllText((Join-Path $output '690a-Changelog_EN.md'), $en + "`n", $utf8)
Write-Output 'PASS: generated bilingual curated changelogs; source anchors and output checks passed.'
