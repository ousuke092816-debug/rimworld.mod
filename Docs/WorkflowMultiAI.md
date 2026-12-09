# 継承圏 マルチAI 3段階推論ルーティング運用（RimWorld 1.7.5033 基準）

更新：2026-12-10

## 1. 開発基準
- **現行基準**：Steam 実装版 **RimWorld 1.7.5033 rev1153**（WaylithCLR / .NET 10.0）
  - 参照先：`C:\Program Files (x86)\Steam\steamapps\common\RimWorld`
  - 対象 DLC：Royalty / Ideology / Biotech / Odyssey（Anomaly 除外を維持）
  - ビルド：[Build-1.7.ps1](../Build/Build-1.7.ps1)（C# 5 `/langversion:5`・固定 30 参照・`Core` / `World` / `Colony` / Smoke 3種 診断 0 確認済み）
- **旧基準の保全**：旧 `1.7.4982 rev1280` の証拠（`work/`、WarmStep2 アーカイブ、封印済み `ColdStep1-20261210`）は削除・改変せず履歴として保持する。

## 2. 推論難易度別 3段階ルーティング（厳守）

| 階層 | 担当モデル／基盤 | 割り当てる作業 | 禁止／境界 |
| --- | --- | --- | --- |
| **Tier 1（最難関・高推論）** | **Antigravity（Neon High）**<br>＋必要時の **Web 版 Gemini** | 全体アーキテクチャ設計、仕様・互換判断、難所バグの根本原因分析、タスク分解、最終コードレビュー、GitHub push・統合判断 | 下位層に任せられる反復実装や単純要約を過剰に抱えない |
| **Tier 2（中間・実務実装）** | **Codex CLI（`gpt-6.1-terra`）** | 方針確定後の C#/PowerShell 実装、テスト追加・修正、`Build-1.7.ps1` 実行、定型的な独立読み取り専用レビュー | 無許可での仕様変更・旧証拠削除は不可（Antigravity が結果検収） |
| **Tier 3（軽量・定型反復）** | **ローカル AI（`rimworld-local`）**<br>通常 Saluki／不採用時 Qwen | 長文ログの一次整理・要約、翻訳、XML 雛形、定型レポート下書き、反復ドラフト生成 | 製品直接編集・ゲーム起動・正式 PASS 判定は不可（上位層で原本照合） |

## 3. 実行コマンドリファレンス

### Tier 1 → Tier 2 委任（Codex `gpt-6.1-terra`）
```powershell
# 読み取り専用レビュー／調査
powershell -NoProfile -ExecutionPolicy Bypass -File Tools\Invoke-CodexTerra.ps1 `
  -Sandbox read-only -ReasoningEffort medium -Prompt "レビュー指示..."

# 実コード実装／修正（workspace-write）
powershell -NoProfile -ExecutionPolicy Bypass -File Tools\Invoke-CodexTerra.ps1 `
  -Sandbox workspace-write -ReasoningEffort medium -Prompt "実装指示..."
```

### Tier 1 → Tier 3 委任（ローカル AI `rimworld-local`）
- 手順正本：`C:\Users\Ousuk\Documents\Codex\2026-10-21\llm\rimworld-local\README.md`
- 起動確認：`Start-RimLocal.ps1` → 単発依頼：`Invoke-RimLocal.ps1`（ModelPolicy.json 準拠：通常 Saluki、検査不採用時 Qwen へ 1 度切替）

### 1.7.5033 ビルド検証（安全出力先指定）
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Build\Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests -OutputDir work\build-175033-test
```

### Web 版 Gemini への受け渡し（難所バグ修正・横断レビュー）
1. **GitHub 主軸**：`origin`（`https://github.com/ousuke092816-debug/rimworld.mod.git`）へ軽量ソース・定義・設計書を push（`.gitignore` で `work/`・`*.dll`・`*.zip`・`*.rws`・`LocalAI_*`・`Docs/Evidence/` は自動除外）。
2. **軽量 ZIP 併用（ログ添付用）**：
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools\Export-GeminiBugfixBundle.ps1 `
  -BugTitle "不具合タイトル" `
  -Summary "再現手順と期待動作" `
  -LogPaths "path\to\Player.log" `
  -IncludeTests
```
- 出力先：`work\gemini-bundles\inheritance-gemini-bundle-<timestamp>.zip`（テキスト限定許可リスト、バイナリ 0 件、`HANDOFF_PROMPT.md` 同梱）。
- Web 版 Gemini の修正案は Tier 2（`gpt-6.1-terra`）で適用＆ビルド確認し、Tier 1（Neon High）が最終検収する。
