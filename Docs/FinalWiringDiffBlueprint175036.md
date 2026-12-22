# 最終ネイティブ配線 差分設計書（RimWorld 1.7.5036 rev31 / 0.4.17）

- 作成：2026-12-13（Tier 1 事前設計・ユーザー承認待ち）
- 適用条件：`fix08`〜`fix12` および `129a`/`129b` が全 PASS し、ユーザーが「最終配線して実機起動しよう」と承認した段階で適用する。
- 原則：既存 Schema 9（`SaveHeader.CurrentSchemaVersion = 9`）のセーブ互換を **一切壊さず**、最小差分で 3-DLL 新規 1.7 アダプタ群を接続する。

---

## 1. `Source/Core/CoreMod.cs`（最小追加差分）
- **変更点 A（L29 `CoreMod` コンストラクタ）**：
  - `RimWorldAdapterContracts.RegisterCodecValidator(RimWorld17BlobCodec.RationSupplyDelivery, delegate(string xml) { RationSupplyDeliveryXmlCodec.Deserialize(xml); });`
  - `RimWorldAdapterContracts.RegisterCodecValidator(RimWorld17BlobCodec.SpentWitnessRetirement, delegate(string xml) { SpentWitnessRetirementXmlCodec.ImportXml(xml); });`
  - `RimWorld17CrossModBridgeHub.DlcSnapshotProvider = delegate { DlcEnvironmentSnapshot snap; return RimWorld17DlcDetector.TryCapture(out snap) ? snap : DlcDetectionContract.Capture(false, false, false, false, false, false); };`
  - `RimWorld17CrossModBridgeHub.HarActiveProvider = delegate { return ModsConfig.IsActive("erdelf.HumanoidAlienRaces"); };`
- **変更点 B（L35 起動ログ）**：
  - `"Core 0.4.16 loaded"` → `"Core 0.4.17 loaded"`（`Verify-NativePlayerLog.ps1` の検出ログと一致）。
- **変更点 C（任意・設定画面拡張）**：
  - `DoSettingsWindowContents` 末尾にボタン 1 個追加し、新 `RimWorld17ModSettingsWindow` 設定の編集導線を提供（既存 `CoreSettings.verboseDiagnostics` はそのまま維持）。

---

## 2. `Source/World/WorldMod.cs`（最小追加差分）
- **変更点 A（L20 `WorldMod` コンストラクタ）**：
  - `RimWorldAdapterContracts.RegisterCodecValidator(RimWorld17BlobCodec.WorldDiplomacy, delegate(string xml) { WorldDiplomacyXmlCodec.Deserialize(xml); });`
  - `RimWorld17InheritanceRuntimeHost.RestoreHandlers = delegate(RuntimeTickSchedulerEngine scheduler, InheritanceCampaignFacade campaign, CulturalEventDirectorEngine director) { /* 5サブシステム再登録（BUG-002完遂） */ };`
  - `RimWorld17CrossModBridgeHub.OpenDashboardHandler = RimWorld17MainTabBridge.Open;`
  - `RimWorld17MainTabBridge.ColonyWindowFactory = delegate { return RimWorld17CrossModBridgeHub.CreateColonyDashboardWindow() as Window; };`
  - `RimWorld17MainTabBridge.WorldProjection = delegate { var world = Find.World; var host = world == null ? null : world.GetComponent<RimWorld17InheritanceRuntimeHost>(); return (host != null && host.IsEnabled && host.Campaign != null) ? RimWorld17WorldDashboardBridge.ProjectDashboard(host.Campaign) : null; };`
- **厳守事項（TIER1-BUG-L 対策）**：
  - `Mods/Inheritance.World/About/About.xml` の `<name>継承圏 — World</name>` は `RimWorld17PatchOperationsExporter.WorldModName`（`PatchOperationFindMod`）が完全一致参照しているため **絶対に変更しない**。

---

## 3. `Source/Colony/ColonyMod.cs`（最小追加差分）
- **変更点 A（L33 `ColonyMod` コンストラクタ）**：
  - `RimWorldAdapterContracts.RegisterCodecValidator(RimWorld17BlobCodec.DelegatedLife, delegate(string xml) { DelegatedLifeXmlCodec.Deserialize(xml, null); });`
  - `RimWorldAdapterContracts.RegisterCodecValidator(RimWorld17BlobCodec.DelegatedRescueHandover, delegate(string xml) { DelegatedRescueHandoverXmlCodec.ImportXml(xml); });`
  - `RimWorld17CrossModBridgeHub.ColonyDashboardWindowFactory = delegate { return new RimWorld17DelegatedDashboardWindow(null); /* 実サービス投影がある場合は接続 */ };`
  - `RimWorld17ColonyAlertsBridge.OpenDashboard = RimWorld17CrossModBridgeHub.OpenDashboard;`
  - `RimWorld17ColonyAlertsBridge.AlertProvider = delegate { return new RoutingAlert[0]; /* Current != null 時はライブ投影を返却 */ };`
- **確認**：`Inheritance.Colony.dll` は `Inheritance.World.dll` を一切参照しないため、World 未導入の Core＋Colony 単体構成でも 0 エラーで動作する。

---

## 4. `Source/Core/CoreWorldComponent.cs`（セーブ互換保護）
- `SaveHeader.CurrentSchemaVersion = 9` は **維持**（既存の全 Schema 9 実セーブをそのまま無変換ロード可能に保つ）。
- `producerVersion` のみ `"0.4.16"` → `"0.4.17"` へ更新（L15, L43）。

---

## 5. `Mods/Inheritance.{Core,World,Colony}/About/About.xml`（版整合）
- 全 3 ファイル：
  - `<supportedVersions><li>1.7</li></supportedVersions>`
  - `<modVersion>0.4.17</modVersion>`
- `World` / `Colony`：
  - `<displayName>継承圏 — Core 0.4.13</displayName>` → `<displayName>継承圏 — Core</displayName>`
  - `World` の `<name>` は必ず **`継承圏 — World`** を維持。

---

## 6. 配線後の検証コマンド（1本道）
```powershell
# 1. 全純粋テスト（無フィルタ）
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Run-PureTests.ps1
# 2. 3分割DLLコーデック分離検証
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Test-ThreeDllCodecIsolation.ps1
# 3. 静的ゲート（P0/P1/P2 = 0 確認）
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Audit-RimWorld17StaticGate.ps1
# 4. 全XMLパック出力（exit 0 確認）
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Build\Export-ContentPacks.ps1 -OutputDir C:\Inheritance\work\generated-packs-175033
# 5. 非破壊 1.7.5036 ステージング生成
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Stage-Mod175036.ps1
# 6. Steam RimWorld 1.7.5036 起動後の Player.log 自動判定
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Verify-NativePlayerLog.ps1
```
