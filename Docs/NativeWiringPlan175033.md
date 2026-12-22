# 継承圏 — RimWorld 1.7 最終ネイティブ配線・出荷設計書（Tier 1 正本）

- 作成：2026-12-13（Tier 1 Antigravity 監査＆設計）
- 対象管理番号：**0.4.17**
- コンパイル確認済み Steam 実装版：**RimWorld 1.7.5036 rev31**（当初基準 `1.7.5033 rev1153` から Steam 自動更新済み。WaylithCLR / .NET 10.0、C# 5 `/langversion:5`、固定 30 参照、`System.Xml` のみ）
- 対象 DLC：**Royalty / Ideology / Biotech / Odyssey**（**Anomaly は全面除外**）
- 制約：本設計書は承認前フェーズの正本仕様であり、**既存 Schema 9 製品 39 ソース・`Mods/`・`Build/Build-1.7.ps1` はユーザー承認後にのみ一括配線する**。

---

## 1. Web Gemini バグ報告（BUG-001〜BUG-028）Tier 1 検収監査結果

`fix01`〜`fix07` の実装とソースコード実物を照合した結果：

| 区分 | バグ ID | 現状判定 | Tier 1 検収メモ（実ソース確認済み） |
| --- | --- | --- | --- |
| P0 | BUG-001 | **修正済・3DLL分離検証済** | `RimWorldAdapterContracts.RegisterCodecValidator`＋全ロード済みアセンブリ走査＋内部例外再送出。`Test-ThreeDllCodecIsolation.ps1` で 5 コーデック確認済。 |
| P0 | BUG-002 | **半完了（配線待ち）** | `RimWorld17InheritanceRuntimeHost` のセーブ保護・スナップショット保持・`RestoreHandlers` は実装済。`WorldMod` 起動時の `RestoreHandlers` 登録が残件。 |
| P0 | BUG-003 | **修正済** | `RimWorld17ColonyMapHost.ExcludedPack` が `modContentPack == null` を安全に `false` 扱い。 |
| P0 | BUG-004 | **修正済** | `INH_*` 4 件の `GeneCategoryDef` 出力＋300 遺伝子・16 異種族へ Biotech ゲート付き `<iconPath>` 追加。 |
| P0 | BUG-005 | **修正済** | 研究 ID をハイフンからアンダースコア（`*_basics`）へ統一し、全 60 品目参照を検証。 |
| P0 | BUG-006 | **修正済** | 独自 `MayRequire="Ludeon.RimWorld.Ideology"` 付き MemeGroup/Issue/抽象 FestivalBase を整備（※実測 1.7.5036 XML にはバニラ定義も実在確認済）。 |
| P0 | BUG-007 | **修正済（一部仮ワーカー）** | 還元群ファクション・3段階 `lifeStages` 付 PawnKindDef 5種・具象 IncidentDef 8種を整備。IncidentDef の `workerClass` は仮バニラワーカー（`baseChance=0`）のため専用アダプタ追加で完遂。 |
| P0 | BUG-008 | **修正済** | `INH_WorldObjectBase` 抽象親を追加し 28 WorldObjectDef へ適用、`expandingIconDrawSize` 除去済。 |
| P0 | **BUG-009** | **未完（要 Tier 1 仕様確定）** | `CultureContentCatalogueModel.ExportThingDefsXml` の 60 `ThingDef` が `ParentName`・カテゴリ固有ノード（`verbs`/`tools`/`apparel`/`building`/`thingCategories`）未実装のまま、汎用 Steel 画像の仮置き状態。**→ 本書 §3.1 で仕様確定、次期 `fix08` で解消。** |
| P0 | BUG-010 | **一部修正（要実機確認）** | `BasePawn` 親・HAR ゲート・humanlike race/stat/HAR ノード追加済。実 HAR 導入起動確認は実機フェーズへ。 |
| P0 | BUG-011 | **修正済** | 6 種族プロファイル XML を `Defs/SpeciesProfiles/` から `Data/SpeciesProfiles/` へ移動済。 |
| P1 | BUG-012〜016 | **修正済** | サイト不一致の事前拒否、Witness actor/引数一致検証、HeldUnresolved 解消 API、都市間裁定下限＆リプレイ実額返却、避難船団の再ルート/帰還/中断 API をすべて実装・回帰テスト済。 |
| P1 | BUG-017〜020 | **修正済** | `IExposable` 実装＆重複 `Scribe_Values` 削除、`useHitPoints` 判定、予約スタック実数合算、Alert のフレームキャッシュ・例外隔離・`OnClick` 遷移を実装済。 |
| P1 | **BUG-021** | **配線待ち（設計確定）** | `RimWorld17ColonyBootstrapBinder` 準備済。3-DLL 循環参照ゼロで接続する `RimWorld17CrossModBridgeHub` を本書 §2 で定義。 |
| P1 | BUG-022 | **モデル修正済（配線待ち）** | `VerifyCampaignConsistency(DlcEnvironmentSnapshot, bool hasHar)` 全 32 組合せ検証済。実ゲーム実行時の `ModsConfig` スナップショット注入が最終配線残件。 |
| P1 | **BUG-023** | **一部未完（残2件）** | About.xml の `modVersion`・任意 `loadAfter`・パック数整合（25/19/22）・fail-closed 出力は修正済。残件は (a) `Mods/*/About/About.xml` の `1.7 / 0.4.17` 更新（最終配線時）、(b) ScenarioDef・RecipeDef エクスポータ実装（`fix09`）。 |
| P1 | BUG-024 | **修正済** | 全 60 品目の翻訳キーを `_Description` へ統一（旧 `_Desc` 拒否テスト追加）。 |
| P1 | BUG-025 | **修正済** | 全純粋モデル登録＋`Test-ThreeDllCodecIsolation.ps1` による 3 分割 DLL 検証追加済。 |
| P1 | **BUG-026** | **一部未完（Lint 残4違反）** | 違反を 12 件 → 4 件へ削減。残 4 件（ScenarioDefs・RecipeDefs・IncidentWorker・外部参照ホワイトリスト）は本書 §3.2 の `fix09` / `fix10` で **0 違反・`Passed = true`** へ完全解消する。 |
| P2 | BUG-027 | **修正済** | 6 文化正準名称テーブル（`星墓`/`鉄樹`/`炉`/`白冠`/`潮環`/`空標`）へ統一、異種族用語 2 件も修正済。 |
| P2 | BUG-028 | **修正済** | 18 爵位すべてに `MayRequire="Ludeon.RimWorld.Royalty"` と `<tags>` を追加、6 カ国ファクションと照合済。 |

---

## 2. 循環依存ゼロの 3-DLL 最終配線アーキテクチャ（BUG-002 / BUG-021 / BUG-022 解消）

### 発見した境界制約（Batch 128A + 実ソース照合）
- `Build/Build-1.7.ps1` の参照グラフは **`Inheritance.Core.dll` ← `Inheritance.World.dll`** および **`Inheritance.Core.dll` ← `Inheritance.Colony.dll`** の 2 系統であり、**`World` と `Colony` は互いに参照しない**（プレイヤーが World 単体／Colony 単体で導入する構成にも対応）。
- そのため `RimWorld17MainTabBridge`（World 側）と `RimWorld17ColonyAlertsBridge`（Colony 側）を直接参照させず、**`Inheritance.Core` に薄い静的ブリッジハブ `RimWorld17CrossModBridgeHub`（純 C# 5・Unity/Verse 非依存）** を置く。

### 2.1 `Source/Core/RimWorld17CrossModBridgeHub.cs`（新規追加・`fix08` で作成）
提供する静的スロット：
1. `Func<DlcEnvironmentSnapshot> DlcSnapshotProvider`（既定は安全に全 DLC 無効、CoreMod が実 `ModsConfig` を登録）
2. `Func<bool> HarActiveProvider`（CoreMod が `ModsConfig.IsActive("erdelf.HumanoidAlienRaces")` を登録）
3. `Func<RoutingDashboard, bool> OpenDashboardHandler`（WorldMod が `RimWorld17MainTabBridge.Open` を登録、ColonyAlertsBridge が呼出）
4. `Func<object> ColonyDashboardWindowFactory`（ColonyMod が `() => new RimWorld17DelegatedDashboardWindow(...)` を登録、World の `RimWorld17MainTabBridge` が `as Window` で呼出）
5. `ResetForTests()`（単体テスト分離用）

### 2.2 最終配線フェーズで行う 3 ファイルの最小差分（ユーザー承認後に実施）
1. **`Source/Core/CoreMod.cs`**：
   - コンストラクタ／`LongEventHandler.ExecuteWhenFinished` にて：
     - Core コーデック 2 種（`RationSupplyDelivery`, `SpentWitnessRetirement`）を `RimWorldAdapterContracts.RegisterCodecValidator` へ登録。
     - `RimWorld17CrossModBridgeHub.DlcSnapshotProvider`（`ModsConfig.RoyaltyActive / IdeologyActive / BiotechActive / OdysseyActive`、`Anomaly` は常に無視）と `HarActiveProvider` を登録。
     - 起動ログの版表記を `Core 0.4.17` へ更新。
2. **`Source/World/WorldMod.cs`**：
   - コンストラクタにて：
     - World コーデック（`WorldDiplomacy`）を `RimWorldAdapterContracts.RegisterCodecValidator` へ登録。
     - `RimWorld17InheritanceRuntimeHost.RestoreHandlers` へ実ハンドラ再バインド処理（5 サブシステム）を登録（**BUG-002 完全解消**）。
     - `RimWorld17CrossModBridgeHub.OpenDashboardHandler = RimWorld17MainTabBridge.Open`。
     - `RimWorld17MainTabBridge.ColonyWindowFactory = () => RimWorld17CrossModBridgeHub.CreateColonyDashboardWindow() as Window`。
     - `RimWorld17MainTabBridge.WorldProjection` へ `CurrentWorld` 投影を登録。
3. **`Source/Colony/ColonyMod.cs`**：
   - コンストラクタにて：
     - Colony コーデック 2 種（`DelegatedLife`, `DelegatedRescueHandover`）を `RimWorldAdapterContracts.RegisterCodecValidator` へ登録。
     - `RimWorld17CrossModBridgeHub.ColonyDashboardWindowFactory` へライブ委任ダッシュボード生成を登録。
     - `RimWorld17ColonyAlertsBridge.AlertProvider`（`Current` からのライブアラート投影）と `RimWorld17ColonyAlertsBridge.OpenDashboard = RimWorld17CrossModBridgeHub.OpenDashboard` を登録。
4. **`Mods/Inheritance.{Core,World,Colony}/About/About.xml`**：
   - `<supportedVersions><li>1.7</li></supportedVersions>`（旧 1.6 互換維持が不要なら `1.7` 単独、併記する場合は `1.6` / `1.7`）へ更新。
   - `<modVersion>0.4.17</modVersion>`、依存 `<displayName>継承圏 — Core</displayName>`（旧 `0.4.13` 表記を解消）。

---

## 3. 残存 P0/P1 仕様ギャップの確定設計（Tier 1 決定事項 — `fix08`〜`fix10` 向け）

Codex が「仕様未確定のため仮置き」と判断した 2 大領域について、Tier 1 として正本仕様をここで確定する：

### 3.1 `BUG-009` 解消仕様：6文化×60品 `ThingDef` の種別スキーマ確定
`CultureContentCatalogueModel.ExportThingDefsXml` は `item.Kind`（4種）に応じて以下の RimWorld 1.7 正準構造を出力する：

| `CultureContentKind` | `ParentName` | `graphicData`（アート未生成時はバニラ安全フォールバック） | 必須追加ノード |
| --- | --- | --- | --- |
| `Architecture`（24品） | `BuildingBase` | 壁/柵系は `Graphic_Single`（将来 `Graphic_Linked` 対応可）、既定フォールバック `Things/Building/Linked/Wall_Atlas` または `Things/Building/Misc/DropPod` 等の単体実在パス（`ArtTextureManifestBridgeModel` 準拠） | `<altitudeLayer>Building</altitudeLayer>`, `<passability>PassThroughOnly</passability>`（防壁/遮蔽壁は `Impassable` + `<fillPercent>1</fillPercent>`）, `<designationCategory>Structure</designationCategory>`, `<size>(1,1)</size>`, `<constructEffect>ConstructMetal</constructEffect>` |
| `Weapon`（12品：近接6＋遠距離6） | 近接：`BaseMeleeWeapon_Sharp_Quality`（槌・槍系は `BaseMeleeWeapon_Blunt_Quality` / `Sharp` 適切選択）<br>遠距離：`BaseHumanMakeableGun` | `Graphic_Single`、フォールバックは近接 `Things/Item/Equipment/WeaponMelee/Mace` 等、遠距離 `Things/Item/Equipment/WeaponRanged/BoltActionRifle` 等 | `<weaponTags><li>INH_Weapon_<culture></li></weaponTags>`、近接は `<tools>` 2種（柄/打撃・刃）、遠距離は `<verbs><li><verbClass>Verb_Shoot</verbClass><defaultProjectile>Bullet_BoltActionRifle</defaultProjectile>...</li></verbs>`＋`<tools>`（バニラ実在投射物で起動エラー 0） |
| `Apparel`（12品：体防具/外套＋頭部/靴） | `ApparelMakeableBase` | `Graphic_Single`、フォールバック `Things/Pawn/Humanlike/Apparel/Jacket/Jacket` 等 | `<apparel><bodyPartGroups>`（兜/頭巾/面/ゴーグルは `FullHead`/`UpperHead`、外套/鎧は `Torso`/`Shoulders`、靴は `Feet`）、`<layers>`（`Overhead` / `Shell` / `OnSkin`）、`<tags><li>INH_Apparel_<culture></li></tags>`、`statBases` に `ArmorRating_Sharp`/`ArmorRating_Blunt`/`Insulation_Cold`/`Insulation_Heat` |
| `TradeGood`（12品） | `ResourceBase` | `Graphic_Single`、フォールバック `Things/Item/Resource/Steel` 等 | `<stackLimit>75</stackLimit>`, `<thingCategories><li>Manufactured</li></thingCategories>` |

- **重要**：全 60 品目の `texPath` 解決には `ArtTextureManifestBridgeModel` の規約を使い、カスタム PNG が未配置の段階でも**実在するバニラ 1.7 テクスチャパスで起動エラー・ピンク箱 0** を保証する。

### 3.2 `BUG-023` / `BUG-026` 解消仕様：`FullModPackLinter` 残 4 違反の完全解消
1. **8 種の `ScenarioDef` 出力（`ResearchAndScenarioXmlExporter.ExportScenarioDefsXml()`）**：
   - 6 文化開始＋混成開始＋流浪開始の 8 `ScenarioDef`（`INH_Scenario_*`）を RimWorld 1.7 標準 `<ScenarioDef><defName>...<scenario><name>...<summary>...<description>...<playerFaction>...<parts>` 形式で出力（バニラ実在 `ScenPart_ConfigPage_ConfigureStartingPawns`, `ScenPart_PlayerPawnsArriveMethod`, `ScenPart_StartingThing_Defined` 等のみ使用）。
2. **36 種の `RecipeDef` 出力（`CultureThingAndRecipeXmlExporter.ExportRecipeDefsXml()`）**：
   - 建築 24 品は `ThingDef` 自身で建設可能なため、クラフト対象 36 品（武器 12＋衣服 12＋交易品 12）に対して有効な `RecipeDef`（`INH_Recipe_<DefName>`、`recipeUsers` にバニラ実在作業台 `TableMachining` / `ElectricTailoringBench` / `FueledSmithy` / `CraftingSpot`、`researchPrerequisite` に各文化研究 ID、`ingredients`・`products`）を出力。
3. **具象 `IncidentWorker` アダプタ（`Source/World/RimWorld17CulturalIncidentWorker.cs`）**：
   - `RimWorld.IncidentWorker` 継承の薄い実アダプタを実装し、8 種の文化インシデント `IncidentDef` の `<workerClass>` を `Inheritance.World.RimWorld17CulturalIncidentWorker` へ切り替え（実行時は安全にレター送出＋`CulturalEventDirectorEngine` 通知、例外隔離）。
4. **外部バニラ/DLC 参照ホワイトリスト照合（`FullModPackLintModel.cs`）**：
   - `RimWorld17DefCrossReferenceValidator`（Batch 107A で実装済）と連携し、外部参照（バニラ `Core`＋対象 4 DLC の実在 `ParentName`/`ThingDef`/`ResearchProjectDef`/`MemeGroupDef` 等）を明示ホワイトリストで検証。
   - これにより `FullModPackLinter.AuditStandard()` が **違反 0 件・`Passed == true`** に到達し、`Build/Export-ContentPacks.ps1` が exit 0 で全パック一括生成できるようになる。

---

## 4. 132 枚アート素材パイプラインの統合計画

- **正本管理**：
  - 仕様書：[Docs/ArtDirection/Inheritance_ArtDirection.pdf](ArtDirection/Inheritance_ArtDirection.pdf)
  - 132 件 CSV：[Docs/ArtDirection/Inheritance_Prompts_132.csv](ArtDirection/Inheritance_Prompts_132.csv)
- **運用フロー（案 B・本番イラスト品質）**：
  1. ChatGPT 画像生成機能で 1 枚ずつ生成 → `C:\Inheritance\Art\Raw\<ID>.png` へ保存。
  2. `Tools/Process-ArtTextures.ps1` 実行 → 自動透過・中央配置・256×256 PNG 化 → `Art/Processed/Textures/Inheritance/...` 出力＋`QA_Preview.html`＆`TextureManifest.json` 生成。
  3. 実機ステージング時、`Art/Processed/Textures/` 内の完成済み PNG だけをステージング `Mods/` へコピーし、未完成アセットは `ArtTextureManifestBridgeModel` のバニラ安全フォールバックでピンク箱 0 を維持。

---

## 5. 実機 Steam RimWorld 1.7.5036 ネイティブ・スモーク検証手順（Go/No-Go ゲート）

最終配線・ステージング配置後に実施する 8 ケース（`NativeSmokeTestScenarioMatrixModel` 準拠）：

1. **Base のみ（EN）**：起動→タイトル→新規コロニー開始→1000 Tick 進行→セーブ→リロード（赤エラー 0）。
2. **Base のみ（JA）**：日本語 UI・設定画面・メインタブ・アラートの生キー/文字化け 0。
3. **Base + Royalty**：18 爵位・6 カ国ファクションタグ・勅許状解決エラー 0。
4. **Base + Ideology**：8 ミーム・8 プリセプト・6 スタイルカテゴリの解決エラー 0。
5. **Base + Biotech**：300 遺伝子・4 遺伝子カテゴリ・16 異種族・アイコン欠落 0。
6. **Base + Odyssey**：軌道中継サイト・古代遺物サイト解決エラー 0。
7. **全 4 DLC（Anomaly 無効・JA）**：6 国家生成→キャラバン/委任拠点→イベント発火→セーブ＆リロード→1000 Tick 耐久（赤エラー 0）。
8. **旧 Schema 9（0.4.16）セーブ互換ロード**：旧セーブ保全コピーから 0.4.17 読込、住民/都市/シルバー欠損 0。

**合格基準**：8 ケースすべての実 `Player.log` を `NativeSmokeTestScenarioMatrixModel.PlayerLogVerdictParser` および Tier 1 目視で確認し、赤エラー 0・機能動作正常を確認して初めて「1.7 ネイティブ PASS」と認定する（オフライン単体テスト件数だけで完成率を引き上げない）。
