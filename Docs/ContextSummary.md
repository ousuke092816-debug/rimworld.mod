# 継承圏：AI向け開発コンテキスト
- 更新：2026-12-10。詳細・進捗の正本は [CurrentStatus.md](CurrentStatus.md)、新体制手順は [WorkflowMultiAI.md](WorkflowMultiAI.md)。
- 開発基準：**RimWorld 1.7.5033 rev1153**（Steam 実装版 / WaylithCLR .NET 10.0）。製品管理番号：0.4.17。
- 言語・ビルド：C# 5 (`/langversion:5`) / XML、PowerShell + `csc.exe`（[Build-1.7.ps1](../Build/Build-1.7.ps1)）。完成・正式な1.7対応宣言を意味しない。

## 構成
- Source/Core：共通台帳、保存、モジュール管理、個体・食料・補給の管理（12ファイル）。
- Source/Colony：拠点、委任管理、移送、食料、UI（23ファイル）。
- Source/World：国家・都市・地域・収入などのワールド計画（4ファイル）。
- Mods：各モジュールのAbout、Defs、日英翻訳。
- Build：`Build-1.7.ps1`（1.7 WaylithCLR用）、`Build.ps1`（旧1.6用保存）。Tests：開発用試験。Docs：設計・進捗・検証根拠。
- Tools：`Extract-AiContext.ps1`、`Export-GeminiBugfixBundle.ps1`、`LocalAssistance/`、`LogIndex/`、`Workflow/`。
- work：個別作業・検証記録（`.gitignore` 除外対象）。過去の証拠やセーブは保全する。

## モジュールの入口と保存
- [CoreWorldComponent](../Source/Core/CoreWorldComponent.cs)：世界保存の入口。`SaveHeader`・`ExposeData()`・`CompatibilityGuard`。
- [ColonyMod](../Source/Colony/ColonyMod.cs)：`RegisterModuleLifecycle` で `ColonyService` 生成・`SaveSnapshot`・`Tick` を Core に登録。
- [WorldMod](../Source/World/WorldMod.cs)：`RegisterWorldBootstrap` で新規世界モード選択と `WorldStateComponent` を Core に登録。

## 設計変更の参照先
| 変更したい機能 | 最初に読むコード | 主な責務 |
| --- | --- | --- |
| ID・所有・在庫予約 | [CoreLedger](../Source/Core/CoreLedger.cs)、[LedgerRecords](../Source/Core/LedgerRecords.cs) | `PrepareReservation` / `BeginApplying` / `Commit` / `Abort` |
| 住民・動物の保管 | [PawnCustody](../Source/Core/PawnCustody.cs)、[DelegatedCustodyService](../Source/Colony/DelegatedCustodyService.cs) | Core 保管記録と委任地点への入出庫 |
| 直接拠点・委任・抽象輸送 | [ColonyService](../Source/Colony/ColonyService.cs)、[ColonyState](../Source/Colony/ColonyState.cs) | 拠点登録、在庫照会、輸送の予約〜到着・取消 |
| 実物輸送 | [PhysicalTransportService](../Source/Colony/PhysicalTransportService.cs)、[PhysicalCaravanAdapter](../Source/Colony/PhysicalCaravanAdapter.cs) | キャラバン・積荷・重量・損失確認 |
| 委任中の食料維持 | [DelegatedMaintenanceService](../Source/Colony/DelegatedMaintenanceService.cs)、[RationDebits](../Source/Core/RationDebits.cs) | 維持費の開始・保留・再開と食料引落し |
| 六国家・都市 | [WorldPlanner](../Source/World/WorldPlan.cs)、[WorldStateComponent](../Source/World/WorldStateComponent.cs) | 世界生成計画、`Capture`、`SettleIncomeTo` |

## 次の補給設計でたどる順序
1. [DelegatedSupplyPreviewService](../Source/Colony/DelegatedSupplyPreviewService.cs) / `DelegatedSupplyPreviewWindow`：候補食品・所有者・栄養照会。
2. [DelegatedSupplyIntentService](../Source/Colony/DelegatedSupplyIntentService.cs) / [RationSupplyIntents](../Source/Core/RationSupplyIntents.cs)：対象と個数の準備・取消。
3. [DelegatedSupplyTransferService](../Source/Colony/DelegatedSupplyTransferService.cs) / [RationSupplyTransfers](../Source/Core/RationSupplyTransfers.cs)：`Armed` / `Cancelled` と競合ガード。
4. 実配送と到着後の在庫反映は後続設計対象。

## 検証状況と現在地（2026-12-10）
- **1.7.5033 rev1153 移行開始**：`Build-1.7.ps1` により `Core` / `World` / `Colony` 全3モジュールが Steam 実装版 `1.7.5033 rev1153` に対し C# 5・診断 0 でコンパイル成功（実機起動・保存互換・UI描画はこれから検証）。
- **旧 1.7.4982 rev1280 履歴**：WarmStep2（Run-002 / Build-006）は独立レビュー 016 により制限事項付き PASS でクローズ（保管時 `becameWorldPawnTickAbs` 省略・`FoodUtility.WillEat` による既定食事制限遅延実体化はバニラ標準挙動として許容、製品3モジュール無変更）。ColdStep1 018 は `C:\Inheritance-development-complete\ColdStep1-20261210` に封印済み（旧 Temp ルート消失を受け非 Temp 化、1.7.5033 優先方針により未起動のまま保全保留）。
- **マルチAI 3段階推論ルーティング（確立済み）**：
  - **Tier 1（最難関）**：**Antigravity（Neon High）**＋必要時の **Web 版 Gemini**（方針設計・難所バグ根本分析・最終検収・GitHub/軽量 ZIP [Export-GeminiBugfixBundle.ps1](../Tools/Export-GeminiBugfixBundle.ps1) 連携）
  - **Tier 2（中間）**：**Codex CLI（`gpt-6.1-terra`）**（[Invoke-CodexTerra.ps1](../Tools/Invoke-CodexTerra.ps1) で実装・テスト・定型独立レビュー疎通確認済み）
  - **Tier 3（軽量反復）**：**ローカル AI（`rimworld-local`：通常 Saluki／フォールバック Qwen）**（ログ整理・翻訳・XML 雛形・下書き限定）

## 制約・未完事項
- 1.7.5033 実機でのセーブ/ロード・UI・HAR・4 DLC 動作確認、実配送、旧1.6互換、製品統合・1.7正式対応宣言は未完。
- 既存の通常設定、セーブ、過去の証拠、製品3モジュールの検証済み挙動を無断で破壊しない。
