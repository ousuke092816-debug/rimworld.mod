# Tier 1 RimWorld 1.7.5036 XML＆契約 深掘り監査レポート（Batch 100A〜128A）

- 実施日：2026-12-13（Tier 1 Antigravity 実ソース直接監査）
- 対象：Batch 100A〜128A で新設された XML エクスポータおよび中核検証モデル

---

## 発見した実ゲーム起動赤エラー要因＆実 Steam 1.7.5036 原本照合結果（2026-12-13 完了）

| ID | 重大度 | 該当ソース＆行 | 実 Steam 1.7.5036 原本照合結果 | 対応ステータス |
| --- | --- | --- | --- | --- |
| **TIER1-BUG-A** | **P0** | `Source/World/CultureTraderKindXmlExporter.cs` L112 | **実バグ確定**：1.7.5036 `Factions_Misc.xml` に `orbitalTraderKinds` は存在しない（`caravanTraderKinds` / `baseTraderKinds` / `visitorTraderKinds` のみ）。 | **修正＆150/150 PASS 済**（12 パッチ化） |
| **TIER1-BUG-B** | **P0** | `Source/Core/CultureHairAndBeardStyleXmlExporter.cs` L23, L79 | **L79 実バグ確定 / L23 原本一致**：L23 `TattoBodyBuddhist` は実 1.7.5036 `Data/Ideology/Defs/TattooDefs/TattooDefs.xml:339` のバニラ表記と完全一致。L79 `<Operation>` に `MayRequire="Ludeon.RimWorld.Ideology"` 欠落を修正＋`RimWorld17PatchOperationsExporter` で正当な DLC `MayRequire` を許可。 | **修正＆229/229 + 185/185 PASS 済** |
| **TIER1-BUG-C** | **誤検知解除** | `Source/Core/CultureNeedAndJoyXmlExporter.cs` L65 | **実 1.7.5036 で正当確認**：`Data/Core/Defs/Rooms/RoomRoles.xml:7` に `<workerClass>RoomRoleWorker_None</workerClass>` が実在。修正不要（166/166 PASS 維持）。 | **検証済・正当** |
| **TIER1-BUG-D** | **P1** | `Source/Core/RimWorld17DefCrossReferenceValidator.cs` L40-46 | **実バグ確定**：型別 `VanillaTypedParents` に `FactionDef/OutlanderFactionBase`, `PawnKindDef/InsectKindBase`, `WorldObjectDef/StaticWorldObjectBase`, `WorldObjectDef/SpaceBase` を追加。 | **修正＆197/197 PASS 済** |
| **TIER1-BUG-E** | **誤検知解除** | `Source/World/OdysseyOrbitalSiteHookModel.cs` L102 | **実 1.7.5036 で正当確認**：`StaticWorldObjectBase`（Core `WorldObjects.xml:29`）・`SpaceBase`（Odyssey `WorldObjects.xml:22`）・`World/WorldObjects/Expanding/SettlementPlatform`（Odyssey `WorldObjects.xml:53`）すべて実在。 | **検証済・正当** |
| **TIER1-BUG-N (新発見)** | **P0** | `Source/Core/CultureContentCatalogueModel.cs` L200-226 | **実 1.7.5036 照合で発見**：フォールバックテクスチャ `SculptureSmallAbstractA` / `ComponentIndustrial/ComponentIndustrial` が Core に不在。Core 実在の `Things/Building/Misc/DropBeacon`・`Things/Pawn/Humanlike/Apparel/Duster/Duster`・`Things/Item/Resource/ComponentIndustrial`（`Graphic_StackCount`）へ修正。 | **修正＆67/67 PASS 済** |
| **TIER1-BUG-O (新発見)** | **P1** | `Source/World/NativeSmokeTestScenarioMatrixModel.cs` L73-89 | **Batch 127B テストで検出**：マーカー無しの無関係テキストが `PlayerLogVerdict.Pass` になる偽合格バグ。RimWorld 実行マーカー必須化へ修正。 | **修正＆138/138 PASS 済** |

---

## 良好確認済み（問題なし）
- `Source/Core/ArtTextureManifestBridgeModel.cs`（Batch 100A）：132 アセット（72 種族レイヤー＋60 アイテム）が `Docs/ArtDirection/Inheritance_Prompts_132.csv` と 100% 一致、バニラフォールバックも健全。
- `Source/Core/CultureThoughtAndMoodXmlExporter.cs`（Batch 110A）：30 `ThoughtDef` の構造・`durationDays`/`stackLimit`/`stages`・EN/JA 対訳・正準訳語（`星墓`/`炉`/`還元群`/`継承圏`）すべて良好。
- `Source/Core/CultureHediffAndBionicXmlExporter.cs`（Batch 111A）：18 `HediffDef` の `HediffWithComps`/`capMods`/`statOffsets`・控えめなバランス・EN/JA 対訳すべて良好。
- `Source/Core/CultureBackstoryXmlExporter.cs`（Batch 112A）：48 `BackstoryDef` の `[PAWN_nameDef]` 記法・`skillGains`・`spawnCategories`・EN/JA 対訳すべて良好。
- `Source/World/FactionAndIncidentXmlExporter.cs`：`INH_Faction_<Culture>` が `CultureTraderKindXmlExporter` の `faction` 参照と完全一致確認済み。
