$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$root = Split-Path $PSScriptRoot -Parent
$wave6 = Join-Path $root 'work\codex-sprint-20261216-wave6'
$output = Join-Path $root 'work\codex-sprint-20261218-wave8\367a-Wave6GapClosureAudit.md'
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 6 欠落テストとセルフテスト監査')
$lines.Add('')
$lines.Add(('監査日時 UTC: {0:u}。入力は読み取り専用。' -f [DateTime]::UtcNow))
foreach ($file in @('279a-Wave6TestSummary.md','276b-Verification.md')) {
    $path = Join-Path $wave6 $file
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing input: $path" }
    $lines.Add(('- 原本 `{0}` SHA-256 `{1}`' -f $path, (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash))
}
$lines.Add('')
$lines.Add('## 未発見 8 件')
$lines.Add('279a は Batch242〜271 の C# を探索し、250〜257 を未発見と記録。下記の名前は各 b 指示原本から抽出した予定パスであり、発見済みファイルではない。各 b 報告はモデル未作成のためテスト未作成・未実行と明記している。過去の未作成理由と現在の存在は区別する。')
$lines.Add('')
$lines.Add('| Batch | 指定テスト | 指定モデル現在 | 過去の根拠 |')
$lines.Add('| --- | --- | --- | --- |')
foreach ($i in 250..257) {
    $prompt = [IO.File]::ReadAllText((Join-Path $wave6 ("prompt-${i}b.txt")))
    $testMatch = [regex]::Match($prompt, 'Tests\\Batch' + $i + '\\[A-Za-z0-9]+Tests\.cs')
    $modelMatch = [regex]::Match($prompt, 'Source\\(?:Core|World)\\[A-Za-z0-9]+\.cs')
    if (-not $testMatch.Success -or -not $modelMatch.Success) { throw "Prompt paths missing: $i" }
    $test = $testMatch.Value; $model = $modelMatch.Value
    $report = Join-Path $wave6 ("${i}b-report.md")
    if (-not (Test-Path -LiteralPath $report -PathType Leaf)) { throw "Report missing: $report" }
    $testState = if (Test-Path -LiteralPath (Join-Path $root $test) -PathType Leaf) { '存在' } else { '不存在' }
    $modelState = if (Test-Path -LiteralPath (Join-Path $root $model) -PathType Leaf) { '存在' } else { '不存在' }
    $lines.Add(('| {0} | `{1}`：{2} | `{3}`：{4} | `{5}b-report.md` |' -f $i,$test,$testState,$model,$modelState,$i))
}
$lines.Add('')
$lines.Add('各 a 報告を参照して仕様と依存を確定し、Tier 1 に設計・セーブ互換判断を依頼する。モデルが用意された後、各 b 指示の正常・境界・拒否・XML 変異・DTD を含む 35 件以上を独立テストし、C# 5 /warnaserror+ で実行する。未作成を探索規則の不具合や PASS と扱わない。')
$lines.Add('')
$lines.Add('## Batch 276b の 3 失敗')
$lines.Add('根拠: `Tests/Batch276/Test-WorkshopShipReadiness.ps1` の各変異と `Tools/Audit-Wave6WorkshopShipReadiness.ps1` の文書検査。記録済み 4 PASS / 3 FAIL は今回の再実行結果ではない。')
$lines.Add('')
$lines.Add('1. **FAQ 版の矛盾**: 監査は必須語 `0.4.17` の存在だけを確認するため、追記した `Release version: 0.4.18` と共存しても失敗しない。修正案: FAQ のリリース版を明示した欄だけを抽出し、期待版と全候補を比較して別版があれば `文書要素 <ファイル名>` の新規 FAIL に版と位置を記録する。RimWorld の `1.7` や過去履歴の版は区別し、複数表記・版欠落・正常例を試す。')
$lines.Add('2. **相対リンク**: BBCode と必須語しか検査せず、Markdown リンク先の解決処理がない。修正案: 文書中の Markdown リンクを構文として抽出し、外部 URL・アンカーを区別、相対パスを文書所在から正規化して存在を確認する。欠落時に文書名を含む新規 FAIL と対象を記録する。コードブロック、画像、エスケープ、断片、URL エンコード、パス脱出も試験する。')
$lines.Add('3. **簡体字検出**: UTF-8 と対象外 DLC の検査はあるが言語検査はない。修正案: 簡体字固有文字・既知語の明示辞書と文脈レビューを組み合わせ、候補位置を文書名を含む新規 FAIL に記録する。試験用の U+7B80 U+4F53 U+5B57 を検出し、日本語の共有漢字を誤拒否しない例も追加する。有限辞書だけで全ての簡体字を保証できないため、人手確認を残す。')
$lines.Add('')
$lines.Add('検証時は監査器とテストを Wave 8 作業領域に複製し、出力先制約と fixture パスをその領域に変更する。元の fixture、原本、旧出力を変更しない。各変異を一件ずつ適用し、ベースラインとの差分で新規 FAIL を確認し復元する。4 既存 PASS と 3 検出の計 7 件を再実行し、追加の正常・異常ケースも記録する。公開可否・実機・Tier 1 検収は別判定。')
$lines.Add('')
$lines.Add('## 専用ビルド')
$lines.Add('指定 `work/build-codex-w8/b-367a` で Core / World は成功、Colony は CS0101 で失敗。`Source/Colony/DelegatedMedicalTriageModel.cs:13` と `Source/Colony/ColonyMedicalTriageAndQuarantineModel.cs:12` の `Inheritance.Colony.MedicalTriagePatient` 重複。0 errors は未達。製品コードの改修は本監査の範囲外であり、競合作業の状況と型の利用箇所を確認した上で担当者が解消し、指定ビルドを再実行する。実参照 1.7.5041 rev1065。')
$lines.Add('使用量取得ツールは利用不可のため開始・終了の観測は欠測。')
$null = New-Item -ItemType Directory -Force -Path (Split-Path $output -Parent)
[IO.File]::WriteAllText($output, (($lines -join "`r`n") + "`r`n"), (New-Object Text.UTF8Encoding($true)))
Write-Output "Report: $output"
