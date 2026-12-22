# Web Gemini 向け実装指示書 #14：『継承圏』世界モード＆難易度プリセット・4 DLC／任意 AI 設定ハブ コントローラ＆UI（Core）

以下の仕様に従って、RimWorld 1.7（Steam **1.7.5037 rev1386** / WaylithCLR）MOD「**継承圏（Inheritance Sphere）**」の原本設計書 第 9・11・12 節の体験カスタマイズを 1 画面でわかりやすく制御できる **Core 独立の 1 ファイル完結 C# 5 ソースコード**（`WorldComponent`＋`Window`）を作成してください。

---

## 1. 出力してほしい成果物

- 配置予定パス：`C:\Inheritance\Source\Core\RimWorld17CampaignPresetAndBalanceController.cs`
- 名前空間：`namespace Inheritance.Core`
- 収録クラス（同一ファイル内）：
  1. `public sealed class InheritanceCampaignPresetConfig : IExposable`（難易度・世界置換・還元群ペース・4 DLC 連動・任意 AI 拡張スイッチの永続設定）
  2. `public sealed class RimWorld17CampaignPresetAndBalanceController : WorldComponent`
  3. `public sealed class RimWorld17CampaignPresetAndBalanceWindow : Window`
- `Build-1.7.ps1`（Core 単体ビルド！）で **警告 0 / エラー 0** でコンパイルできる省略なしの完全版コードを出力すること。

---

## 2. 厳守すべき技術・コンパイル＆依存制約ルール（超重要！）

- **アセンブリ依存制約（最重要！）**：
  - 本ファイルは **`Inheritance.Core.dll` に配置**されます。
  - **絶対に `using Inheritance.World;` や `using Inheritance.Colony;` を書かないこと！**（`Inheritance.Core` は最下層アセンブリであり、World / Colony を一切参照できません！）
- **C# 5 厳守（`/langversion:5`・`/warnaserror+`）**：`$"..."`、`?.`、`??`、`nameof(...)`、`=>`、`out var`、タプルは **一切使用禁止**。
- **RimWorld 1.7 固有注意点**：
  - コンストラクタは `public RimWorld17CampaignPresetAndBalanceController(RimWorld.Planet.World world) : base(world)`。
  - `FinalizeInit` は `public override void FinalizeInit(bool fromLoad)`。
  - `List<Map>` などジェネリック型引数を省略しないこと。
- **参照可能アセンブリ**：`Assembly-CSharp.dll`（`Verse`, `RimWorld`, `RimWorld.Planet`）、`UnityEngine.*`、`System.dll`、`System.Core.dll`、`System.Xml.dll` のみ。0-DLC 安全・簡体字禁止。
- **言語判定（Core 内で自己完結）**：
  ```csharp
  public static bool IsJapanese()
  {
      return LanguageDatabase.activeLanguage != null
          && LanguageDatabase.activeLanguage.folderName != null
          && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase);
  }
  ```

---

## 3. 機能・UI 仕様（設計書 第 9・11・12 節準拠・3 タブ構成・1020 × 680）

### A. 永続設定モデル（`InheritanceCampaignPresetConfig : IExposable`）
全 Scribe キーに `INH_PresetCfg_` プレフィックス：
1. **遊び方プリセット（ワンクリック一括適用 3 種）**：
   - **`PeacefulSettlement`（長期定住・穏やか）**：還元群ペース 0.65×、外交回復ボーナス +20%、委任拠点危機頻度 0.7×
   - **`StandardSphere`（継承圏 標準・推奨）**：すべて 1.0×（設計書標準バランス）
   - **`FrontierHard`（辺境開拓・厳格）**：還元群ペース 1.35×、外交摩擦厳格、委任拠点危機頻度 1.25×
2. **世界構成ポリシー（設計書 第 9 節）**：
   - `bool preferInheritanceWorldMode`（既定 `true`：継承圏 6 国家＋24 都市を中心に据える）
   - `bool reduceVanillaHumanFactions`（既定 `true`：バニラ人間勢力の出現を抑える方針）
   - `bool suppressVanillaInsectsAndMechs`（既定 `false`：還元群へ脅威を一本化するオプション）
   - `float swarmPacingMultiplier`（0.5〜1.8、スライダー調整）
   - `float diplomacyGainMultiplier`（0.7〜1.5、スライダー調整）
   - `float delegatedCrisisMultiplier`（0.5〜1.5、スライダー調整）
3. **4 DLC 自動連携＆モジュール状況（読み取り＋個別トグル）**：
   - `ModsConfig.RoyaltyActive` / `ModsConfig.IdeologyActive` / `ModsConfig.BiotechActive` / `ModsConfig.OdysseyActive` の実導入状態を自動検出してバッジ表示！
   - 各 DLC 連携（爵位・文化儀礼・300 遺伝子/16 異種族・軌道連携）の個別有効/無効フラグ（未導入 DLC は自動で安全グレーアウト＋「0-DLC 安全で動作中」表示）。
4. **任意ローカル AI テキスト演出拡張（設計書・将来対応フック、既定 OFF！）**：
   - `bool enableOptionalLocalAiFlavor`（既定 **`false`** — 必須ではない任意拡張であることを明記！）
   - `string optionalLocalAiEndpoint`（既定 `"http://127.0.0.1:8092/v1/chat/completions"`）
   - `bool localAiFallbackToTemplate`（既定 `true`：未起動やタイムアウト時は必ず内蔵テキストへ無音フォールバック）
   - ※ 本ファイル内ではネットワーク通信を行わず、設定保持と安全なステータス案内のみ担当すること（実通信は別層の任意プラグイン責務）。

### B. ウィンドウ UI（`RimWorld17CampaignPresetAndBalanceWindow : Window`・1020 × 680）
- **ヘッダー**：タイトル「継承圏 — 世界プリセット＆バランス設定ハブ」、現在適用中のプリセットバッジ、`[標準プリセットに戻す]` ボタン。
- **タブ 1：プリセット＆バランス調整**：3 種のプリセットカード（クリックで即適用・特徴比較表付）＋3 本のスライダー（還元群ペース／外交友好倍率／委任危機頻度）＋世界構成チェックボックス 3 種。
- **タブ 2：4 DLC 自動連携＆パック診断**：Royalty / Ideology / Biotech / Odyssey の実導入状態（緑/灰バッジ）と、導入済みパックの動作概要・0-DLC 安全保証チェックリスト。
- **タブ 3：任意ローカル AI 拡張（既定 OFF）**：オフライン完結が基本である旨の明快な説明＋将来拡張用 ON/OFF トグル・エンドポイント欄・フォールバック保証チェック。

---

## 4. 最終チェックリスト
- [ ] **`using Inheritance.World;` / `using Inheritance.Colony;` を絶対に書かないこと**（Core 単体ビルド厳守！）。
- [ ] C# 5 厳守（`??` 禁止）・`RimWorld.Planet.World` 明示・`FinalizeInit(bool fromLoad)`・`List<Map>` 等省略禁止。
- [ ] 全 Scribe キーに `INH_PresetCfg_` プレフィックス。
- [ ] `InitialSize = new Vector2(1020f, 680f)`、全 `BeginScrollView` に `try/finally`、全 `Text/GUI` 状態復元、日英バイリンガル対応、0-DLC 安全。
- [ ] 省略なしの完全な `RimWorld17CampaignPresetAndBalanceController.cs` 全文を出力すること。
