# 開発基準 — 2026年12月10日更新（1.7.5033 rev1153 移行）

## 現行基準（2026年12月10日〜）

ユーザー指示により、開発・ビルド・今後の検証基準を Steam 実装版 **RimWorld 1.7.5033 rev1153**（WaylithCLR / .NET 10.0）へ更新した。

- 基準本体：`C:\Program Files (x86)\Steam\steamapps\common\RimWorld`（`Version.txt`: `1.7.5033 rev1153`）
- `Assembly-CSharp.dll` SHA256：`ABD53DA71C9362109CA95DE3700B0FAD8CC8414718C8541738D70BCB4667A696`
- ビルドスクリプト：[Build-1.7.ps1](../Build/Build-1.7.ps1)（C# 5 `/langversion:5`・固定 `csc.exe`・30参照。`Core` / `World` / `Colony` / Smoke 3種 診断 0 ビルド確認済み）
- 対象 DLC：Royalty / Ideology / Biotech / Odyssey（Anomaly 除外を維持）
- 実機起動・保存互換・UI描画・HAR・4 DLC 進行の実検証は未完（ビルド成功を 1.7 正式対応宣言と扱わない）。

---

## 旧固定基準（2026年10月20日〜11月・履歴保全）

ユーザー指定により、開発途中のRimWorld 1.7更新への継続追従を停止する。MODの実装を先に進め、完成後にその時点の1.7との差分修正と最終互換試験をまとめて行う。この方針は過去の「最新版へ追従」という再開指示より優先する。

## 固定する本体

- RimWorld **1.7.4982 rev1280**。今回、保持済み試験環境のVersion.txtでも確認した。
- 基準Runtime: `work/rimworld17-core10-save-probe-stage-v4/Runs/base-only/Run-001/Runtime`
- Assembly-CSharp SHA256: `69CF35594DCC55D1D77CAE482887E880EC2D7C043E139D54D5C59B2DD2B940D4`
- MVID: `a46e6f45-b616-4261-bb63-a9471bf7402a`
- 静的監査: `work/rimworld17-rev4982-1280-audit-stage/AuditSeal.json`

## 以後の作業

1. コンパイル参照とゲーム試験は保持済みの固定本体を使う。Steamのインストール先が更新されても、それだけを理由に再監査・再コンパイル・全試験を繰り返さない。
2. 既存の固定Runtimeと証拠を変更しない。次の実装用環境が必要なら固定本体から分離し、参照元変更を明示した新しい構成を用意する。旧runnerの一致確認を無効化して起動しない。
3. 未完了の保存試験の結果確認、Core9からCore10への移行、P04の補給・生活維持・通常画面を順に進め、その後は制作指示書の工程へ進む。完了済みの試験は関連変更がない限り再実行しない。
4. 完成時に当時の1.7本体との差分を確認し、API・保存・HAR・通常描画・対象DLCを修正、検証する。完成前でも固定本体で発生する不具合はその場で直す。

「更新は小さいだろう」という見込みを未検証の互換性保証にはしない。対象DLCはRoyalty・Ideology・Biotech・Odyssey、Anomaly除外を維持する。通常設定・セーブ・元製品・過去の失敗資料は保全する。

今回の変更は開発方針の記録のみ。新しい本体監査、ゲーム起動、機能の完成判定は行っていない。
