# 拡張 MOD と API ガイド

対象は RimWorld 1.7.5033 rev1153、Royalty / Ideology / Biotech / Odyssey。以下は現行ソースから確認できる接点であり、安定版の登録 API やセーブ互換性の保証ではありません。自分の MOD に固有の packageId と Def 名を使い、本体を依存先として先に読み込んでください。配布前に対象環境でロード、表示、保存と再読込を確認してください。

## 名前と六文化

本体は `INH_*` を広く使用します。追加分には作者固有の識別子を含め、既存 Def と衝突させないでください。`INH_` で始まるアイテムは実績集計の対象にもなります（[実装](../../Source/Core/RimWorld17SphereAchievementsController.cs)）。接頭辞には機能上の意味があります。

文化キーは星墓（Starmound）、鉄樹（Irontree）、炉（Forge）、白冠（Whitecrown）、潮環（Tidering）、空標（Skymark）の六つです。新しい品や建物をこの六文化に追加できますが、第七文化の登録機構は確認できません。固定配列や個別の一覧を拡張する実装変更なしに、第七文化が都市、報、報酬へ統合されるとは想定しないでください。

正準表記：還元群（Reduction Swarm）、継承圏（Inheritance Sphere）、リラ・継ぎ手（Lira, the Inheritor）、この星の家（Home on This World）。

## 都市ランドマークと建築

[マップ側の実装](../../Source/Colony/RimWorld17MapComp_CityLandmarkBonus.cs)は `INH_Arch_Starmound` などの文化名に続く文字を持つ Def 名を大文字小文字を区別して判定します。例えば `INH_Arch_StarmoundExampleAuthorMonument` の建物は対象になり得ます。実際の集計対象は同じマップに生成済みで、プレイヤー所属、未破壊の Building です。約 2500 tick ごとに更新します。

文化ごとの建物数による倍率は、0 件なら 1、それ以外は `1 + min(件数, 10) * 0.02 + (存在する文化数 - 1) * 0.01`。これは同実装の Comfort / Beauty / Insulation の値で、任意のゲーム内ステータスに必ず適用されるという意味ではありません。建築案内も `INH_Arch_` を走査します（[実装](../../Source/Core/RimWorld17ArchitectureBlueprintGuideController.cs)）。

都市一覧のランドマーク文章は別機構です。[都市表示](../../Source/World/RimWorld17WorldAtlasAndSafetyController.cs)は固定の六文化と都市番号 1〜4 を検査し、`INH_445a_<小文字文化キー>_L<番号>_Landmark`、`_Specialty`、`_Lore` を参照します。独自建物を追加しても新しい都市や文章は自動登録されません。

## 継承圏報

[報の実装](../../Source/World/RimWorld17SphereGazetteController.cs)の `GazetteIssueRecord` は日英の記事欄と `bulletinKey` を保持します。還元群欄の表示はキーに `Title` と `Text` を付けて翻訳を取得し、両方が存在するときに追加します。例えばキー `ExampleAuthor_Bulletin` に対し、日英それぞれの Keyed XML に `ExampleAuthor_BulletinTitle` と `ExampleAuthor_BulletinText` を用意します。ただし翻訳キーを置くだけでは発行やキーの選択は行われません。公開された第三者向け記事登録機構は確認できず、独自連携には別途コードと互換性検証が必要です。既存の発行処理はキーを設定し直す場合があります。

## 名工家宝

[家宝定義](../../Tools/ReviewedContent/Inheritance.Core/Defs/Inheritance_17/449a-SixCultureHeirlooms_Defs.xml)を参考に、固有の ThingDef を作り `stackLimit` を 1、`tickerType` を `Rare` とし、`comps` に次を追加できます。

```xml
<li Class="Inheritance.Core.CompProperties_GenerationalHeirloom" />
```

[コンポーネント](../../Source/Core/RimWorld17ThingComp_GenerationalHeirloom.cs)は保持者を rare tick に最大 16 階層まで探し、直前と異なる ID を記録します。継承数は保持記録数から 1 を引いた値で、銘文は `AddInscription` で重複を除いて追加できます。記録はセーブされます。`INH_Heirloom_` の命名だけでは家宝報酬には入りません。[依頼盤](../../Source/World/RimWorld17CulturalQuestBoardController.cs)の候補は六文化ごとの固定一覧です。独自の入手手段を設けてください。

## 確認手順

1. Def 名、翻訳キー、依存関係、日英テキストを照合し、XML の整形式と参照先を確認する。
2. 該当 DLC の有無を含む構成でゲームログ、建物の所属と集計、家宝の保持履歴、報の表示を確認する。
3. セーブをコピーして保存・再読込を試し、更新や削除の影響を調べる。未検証の互換性を保証しない。

独自 C# は C# 5 で組み、XML の読取には System.Xml を使い、`XmlReaderSettings` の `DtdProcessing` を `Prohibit`、`XmlResolver` を `null` にしてください。
