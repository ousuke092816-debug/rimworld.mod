# Steam RimWorld 1.7.5036 実機スモーク検証ランブック（8シナリオ）

- 対象：Steam 実装版 **RimWorld 1.7.5036 rev31**（WaylithCLR / .NET 10.0）
- 対象 MOD：`Inheritance.Core` / `Inheritance.World` / `Inheritance.Colony`（管理番号 `0.4.17`）
- 対象 DLC：Royalty / Ideology / Biotech / Odyssey（**Anomaly は必ず無効**）

---

## 事前準備（1回だけ）
1. オフライン全ゲート通過を確認：
   - `Build/Run-PureTests.ps1`（全件 PASS・失敗 0）
   - `Build/Test-ThreeDllCodecIsolation.ps1`（5 コーデック PASS）
   - `Tools/Audit-RimWorld17StaticGate.ps1`（P0=0 / P1=0 / P2=0）
   - `Build/Export-ContentPacks.ps1 -OutputDir C:\Inheritance\work\generated-packs-175033`（exit 0）
2. 非破壊ステージング生成：
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Stage-Mod175036.ps1
   ```
3. `work/staging-mods-175036/` 配下の 3 フォルダを RimWorld テスト用 Mods フォルダへ配置（既存セーブ・既存設定は必ずバックアップ保全）。

---

## 8シナリオ実行手順（各シナリオ終了直後に1コマンドで証拠保存）

各シナリオでゲームを終了したら、すぐ以下の番号（`1`〜`8`）で判定＆証拠保存を実行する：
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Run-NativeSmokeChecklist.ps1 -Scenario 1
```

| # | シナリオ | 有効 DLC | 言語 | ゲーム内確認項目 |
|---:|---|---|---|---|
| 1 | `S01_Base_EN` | なし | EN | タイトル赤エラー0 → 新規入植 → 1000 Tick → セーブ＆リロード |
| 2 | `S02_Base_JA` | なし | JA | 設定画面・メインタブ・アラートに翻訳生キー・文字化けなし |
| 3 | `S03_Royalty` | Royalty | JA | 18 爵位・6 カ国ファクションタグ・勅許状のロード赤エラー 0 |
| 4 | `S04_Ideology` | Ideology | JA | 8 ミーム・8 プリセプト・6 様式カテゴリ・ミームパッチ赤エラー 0 |
| 5 | `S05_Biotech` | Biotech | JA | 300 遺伝子・4 カテゴリ・16 異種族・アイコン表示赤エラー 0 |
| 6 | `S06_Odyssey` | Odyssey | JA | 軌道中継サイト・古代遺物サイト解決エラー 0 |
| 7 | `S07_All4DLC_JA` | 4 DLC 全部 | JA | Anomaly 無効、6 国家生成・キャラバン・委任拠点・イベント・セーブ＆リロード・1000 Tick |
| 8 | `S08_Schema9Upgrade` | 旧セーブ準拠 | JA | 旧 Schema 9（0.4.16）保全コピーを 0.4.17 でロードし住民・都市・シルバー欠損 0 |

進捗一覧の確認：
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Run-NativeSmokeChecklist.ps1 -Status
```
証拠は `work/native-smoke-175036/NativeSmokeSummary.md` および `scenario-01..08.json` へ自動集約される。
