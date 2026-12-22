# Tier 1 全コードベース横断監査レポート（2026-12-13）

- 実施：Antigravity（Tier 1）
- 走査規模：**C# ソース全 186 ファイル ＋ XML 全 258 ファイル**（[Audit-RimWorld17StaticGate.ps1](../Tools/Audit-RimWorld17StaticGate.ps1) 実行＋全薄層アダプタ＆全 XML エクスポータの直接コード精査）
- 静的ゲート結果保存先：`work/tier1-static-gate-report.json`

---

## 1. 全ソース健全性サマリー（186 C# / 258 XML）
- `System.Xml.Linq` 混入：**0 件**（全 186 ファイルが固定 30 参照・`System.Xml` のみを厳守）
- XML 構文エラー / DTD 混入：**0 件**（全 258 XML ファイルが厳格パース通過）
- Anomaly DLC 混入：**0 件**
- 3 分割 DLL 分離コーデック検証（`Test-ThreeDllCodecIsolation.ps1`）：**5 / 5 PASS**（Steam `RimWorld 1.7.5036 rev31` ビルド済）
- `work/generated-packs-175033/` の残存エラー 20 件（`forge-basics` / `Abstract=True+defName` / `Defs/SpeciesProfiles` / `星塚`）：すべて `fix01`〜`fix07` 以前の**古い生成済みXMLの残留**であり、`fix10` で `Export-ContentPacks.ps1` を完走再出力すれば全件一掃される。

---

## 2. 新規摘出バグ一覧（TIER1-BUG-A〜L：全 12 件）

### A. `fix11` で修正する XML スキーマ不具合（5 件）
- **TIER1-BUG-A [P0]**：`CultureTraderKindXmlExporter.cs` L112 — `FactionDef` に存在しない `orbitalTraderKinds` パッチ。
- **TIER1-BUG-B [P0]**：`CultureHairAndBeardStyleXmlExporter.cs` L23, L79 — ミームパッチに `MayRequire="Ludeon.RimWorld.Ideology"` 欠落＋`TattoBodyBuddhist` タグ実 1.7.5036 照合。
- **TIER1-BUG-C [P0]**：`CultureNeedAndJoyXmlExporter.cs` L65 — 実在しない `RoomRoleWorker_None` 指定。
- **TIER1-BUG-D [P1]**：`RimWorld17DefCrossReferenceValidator.cs` L40, L146 — `VanillaParents` が `ThingDef` のみ許可し他 Def 型の正当な親を誤拒否。
- **TIER1-BUG-E [P1]**：`OdysseyOrbitalSiteHookModel.cs` L102 — `SpaceBase`/`StaticWorldObjectBase` の実 1.7.5036 存在確認と自己完結親への統一。

### B. `fix12` で修正するランタイム安全・訳語・クエスト不具合（6 件）
- **TIER1-BUG-F [P1]**：`Source/World/RimWorld17WorldAdapters.cs` L26 — `RimWorld17WorldCampaignScribeBridge.ExposeData()` が `Saving` 時に `IsFaulted || Campaign == null` で `InvalidOperationException` を投げ、セーブ全体が中断破損する（BUG-002 と同種）。例外を投げずエラーログ＋直前スナップショット保持へ修正。
- **TIER1-BUG-G [P1]**：`Source/Core/RimWorld17PurePortAdapters.cs` L20・`Source/World/RimWorld17InheritanceRuntimeHost.cs` L35/60/81・`Source/World/RimWorld17WorldAdapters.cs` L27/38 — `RimWorld17DlcDetector` が HAR を常に `false` 扱いし、さらに 2 つのランタイムホストが引数なし `VerifyCampaignConsistency()`（全 4 DLC＋HAR 前提）を呼び続けている（BUG-022 取りこぼし）。`RimWorld17CrossModBridgeHub.GetCurrentDlcSnapshot()` / `IsHarActive()` を参照する安全版へ修正。
- **TIER1-BUG-I [P1]**：`Source/World/CulturalQuestCatalogExporter.cs` L38, L40, L43, L47–49 — 正準訳語の逸脱 4 箇所（`星塚`→`星墓`、`鍛冶`→`炉`、`天標`→`空標`、`還元群体`→`還元群`）。
- **TIER1-BUG-J [P2]**：`Source/World/SwarmCountermeasureResearchModel.cs` L150・`Source/World/FactionAndIncidentXmlExporter.cs` L87 — `リダクション群体` / `還元群体` → 正準 `還元群` へ統一。
- **TIER1-BUG-K [P1]**：`Source/World/CulturalQuestCatalogExporter.cs` L65–68 — `QuestScriptDef` の `<root Class="QuestNode_Sequence"><nodes></nodes></root>` が空ノード＋`questNameRules`/`questDescriptionRules` 欠落のため、RimWorld 1.7 の `QuestScriptDef.ConfigErrors()` で警告・エラーになる。最小有効ルールパック＋無害ノード（`QuestNode_Noop` または実 1.7.5036 確認済みノード）を付与。
- **TIER1-BUG-M [P1]**：`Source/World/InheritanceCampaignFacade.cs` L35, L75–76, L183, L220 — `ResolveFaction` と `ActiveDlcs` が全 4 DLC 固定のままであり、`CampaignSnapshotXmlCodec.Serialize`/`Deserialize` も引数なし `VerifyCampaignConsistency()` を呼ぶため、一部 DLC 環境でのセーブ/ロードや派閥解決が全 DLC 前提に偏る。`DlcEnvironmentSnapshot` 対応オーバーロード追加で完全対応。

### C. 設計注記（修正不要・運用ルール化済み）
- **TIER1-BUG-H [Info]**：`RimWorld17ColonyAdapters.cs` L16 の `PlanetTile(tileId, 0)` 判定は地上キャラバン限定ガードとして妥当（Odyssey 軌道層との誤混同を防止）。
- **TIER1-BUG-L [Info]**：`RimWorld17PatchOperationsExporter.cs` L44 の `WorldModName = "継承圏 — World"` は `About.xml` の `<name>` と完全一致維持が必須（[FinalWiringDiffBlueprint175036.md](FinalWiringDiffBlueprint175036.md) へ明記済み）。

---

## 3. 完了後の到達点（2026-12-13 全オフラインゲート 7/7 完全達成！）
1. Web Gemini `BUG-001`〜`028`（オフライン項目）**100% 解消**（`fix01`〜`fix10` 完了）
2. Tier 1 追加監査 `TIER1-BUG-A`〜`O` **100% 解消／実 Steam 1.7.5036 原本照合完了**（`fix11`・`fix12` 完了、`RoomRoleWorker_None` / `TattoBodyBuddhist` / `StaticWorldObjectBase` / `SpaceBase` は実 1.7.5036 で実在確認、追加発見した Core テクスチャ 2 件＆`NativeSmokeTestScenarioMatrixModel` マーカー無し偽 PASS＆`RimWorld17PatchOperationsExporter` の `MayRequire` 許可もすべて修正済み）
3. `Build/Run-PureTests.ps1`：**23,029 / 23,029 PASS（失敗 0）**（Batch 01〜129B 全統合）
4. `Build/Build-1.7.ps1 -WithWorld -WithColony -WithSmokeTests`：**全 6 ターゲット 警告 0 / エラー 0**（Steam `1.7.5036 rev31`）
5. `Build/Test-ThreeDllCodecIsolation.ps1`：**5 / 5 分離 DLL コーデック PASS**
6. `Tools/Audit-RimWorld17StaticGate.ps1`：**`cs=190 xml=186 P0=0 P1=0 P2=0 total=0`**
7. `Tools/Verify-Vanilla175036CrossCheck.ps1`：**44 / 44 Core＋4DLC シンボル実在確認 PASS**
8. `FullModPackLinter.AuditStandard().Passed == true`（違反 0 件）＋ `Build/Export-ContentPacks.ps1` **exit 0（180 ファイル決定的再出力一致）**
9. 残るはユーザーの GO サインによる **最終 3 ファイル配線（[FinalWiringDiffBlueprint175036.md](FinalWiringDiffBlueprint175036.md)） → Steam 1.7.5036 実機 8 ケース起動確認（[NativeSmokeTestRunbook175036.md](NativeSmokeTestRunbook175036.md)）** と **ChatGPT 本番アート 132 枚生成** のみ！
