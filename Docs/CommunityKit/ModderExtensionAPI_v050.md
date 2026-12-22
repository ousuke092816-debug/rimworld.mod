# 拡張ポイントリファレンス v0.5.0 / Modder Extension API

## 対象と安定性 / Scope and stability

対象は RimWorld 1.7.5033 rev1153、Royalty / Ideology / Biotech / Odyssey。これは現行ソースの接点を説明する文書で、v0.5.0 の動作実測や安定した第三者向け登録 API の保証ではありません。使用する版のソースと依存関係を確認し、更新ごとに再検証してください。

## モジュール境界 / Assembly boundaries

`Inheritance.Core.dll` は共通の Def、セーブヘッダー、台帳などを持ちます。`Inheritance.World.dll` は世界側、`Inheritance.Colony.dll` はマップ側の実装を含みます。ビルド上 World と Colony はそれぞれ Core を参照し、互いを直接参照しません。自作 DLL は必要なアセンブリだけを参照し、対象モジュールの有無を依存関係で明示してください。公開型であってもすべてが互換性保証済み API とは限りません。[ビルド定義](../../Build/Build-1.7.ps1)、[Core](../../Source/Core/CoreMod.cs)、[World の例](../../Source/World/RimWorld17SphereGazetteController.cs)、[Colony の例](../../Source/Colony/RimWorld17MapComp_CityLandmarkBonus.cs)。

C# は C# 5、警告をエラーとして扱う設定を推奨基準にします。現行の `Build/Build-1.7.ps1` 自体には `/warnaserror` の指定はなく、この推奨と実設定は別です。XML の独自読取には System.Xml を使い、`XmlReaderSettings.DtdProcessing = DtdProcessing.Prohibit`、`XmlResolver = null` とします。

## Def 名と文化 / Def names and cultures

本体は `INH_` を広く使用します。通常の追加 Def と packageId は作者固有の接頭辞を使い、既存名と衝突させないでください。`INH_` は本体の集計に使われるため、単なる装飾ではありません。[実績集計](../../Source/Core/RimWorld17SphereAchievementsController.cs)。

文化キーは星墓 / Starmound、鉄樹 / Irontree、炉 / Forge、白冠 / Whitecrown、潮環 / Tidering、空標 / Skymark。その他の正準表記は還元群 / Reduction Swarm、継承圏 / Inheritance Sphere、リラ・継ぎ手 / Lira, the Inheritor、この星の家 / Home on This World です。

マップ上のランドマーク判定は例外的に `INH_Arch_StarmoundExampleAuthorMonument` のような `INH_Arch_`＋文化キー＋1文字以上の接尾辞を、大文字小文字を区別して認識します。対象は同じマップの生成済み、未破壊、プレイヤー所属の建物です。6文化は固定されており、第七文化の自動登録を意味しません。[判定実装](../../Source/Colony/RimWorld17MapComp_CityLandmarkBonus.cs)。

## 家宝コンポーネント / Heirloom component

独自 ThingDef の `comps` に `<li Class="Inheritance.Core.CompProperties_GenerationalHeirloom" />` を指定する接点があります。既存ガイドは `stackLimit` 1、`tickerType` Rare を案内しています。名前だけで固定の報酬候補へ追加されるわけではありません。入手手段と保存・読込を別途検証してください。[実装](../../Source/Core/RimWorld17ThingComp_GenerationalHeirloom.cs)、[既存ガイド](ModdingAndAddonApiGuide_JA.md)。

## 翻訳キー / Keyed translation keys

`Languages/Japanese/Keyed/` と `Languages/English/Keyed/` に対応するキーを用意し、作者固有の接頭辞で衝突を避けます。コードの `Translate()` と XML 要素名を正確に一致させ、引数の数と意味も各言語で揃えます。Def のフィールド翻訳は Keyed と別の DefInjected です。

報の特定欄では `bulletinKey` に `Title` と `Text` を付けて両方の翻訳を探します。例は `ExampleAuthor_BulletinTitle` と `ExampleAuthor_BulletinText`。キーの追加だけで記事が登録・発行されるわけではありません。[報の実装](../../Source/World/RimWorld17SphereGazetteController.cs)。

## 条件付き XML パッチ / Conditional XML patches

本体を必須とするアドオンは固有 packageId と本体依存を宣言し、本体の後に読み込みます。任意の DLC や他 MOD の Def を参照する追加ノードには、その提供元の正確な packageId を `MayRequire` に指定します。条件を対象ノードに付けても、パッチ先の XPath の存在や親要素の構造は保証されません。存在しない対象を無条件で操作せず、対象 MOD の有無に応じた条件付き操作を用意し、対象あり・なしの両方を確認してください。

```xml
<Patch>
  <Operation Class="PatchOperationAdd">
    <xpath>Defs/ThingDef[defName="ExampleAuthor_Target"]/comps</xpath>
    <value>
      <li Class="ExampleAuthor.OptionalCompProperties" MayRequire="example.author.optional" />
    </value>
  </Operation>
</Patch>
```

これは形の例です。対象 Def と `comps` が必ず存在し、型が利用可能な構成でのみ適用してください。packageId、XPath、型名を実際の配布物に合わせ、パッチ先自体が任意なら別途存在条件を設けます。依存 MOD がない場合を含めログと最終 Def を確認してください。

## 保存互換性 / SaveHeader schema v9

[SaveHeader と読込処理](../../Source/Core/CoreWorldComponent.cs)の現行値は 9。`IsCompatible` はバージョンが 9 と等しいことだけを示し、セーブ全体の妥当性やアドオン互換性を保証しません。`saveScopeId` は空でない小文字の GUID N 形式、`nextSequence` は 1 以上。`worldMode` は `vanilla` または `six-nations` です。ヘッダーや本体の永続 ID、台帳、モジュール記録を直接書き換えないでください。自作状態は固有の保存キーを使い、欠落時の初期値と更新・削除時の扱いを設計します。

バージョン欠落は 1 として読み、実装には 1〜8 から 9 への移行経路があります。ただし元データの検証が必要で、1 は有効な識別子が必要かつ旧台帳があると拒否されます。2 以降も版に応じた台帳・状態の検証があり、8 未満の供給意図や 9 未満の供給移送の不正な混入は拒否されます。9 を超える値は現行読込で未対応です。数字だけを書き換えて移行しないでください。別の実験用モデルの番号は稼働中のヘッダー仕様を変更しません。

## 配布前の確認 / Before release

対象バージョンと依存関係、Def と日英キーの衝突、XML の構文と参照を確認します。対応 DLC の有無それぞれでロードとログを確認し、コピーしたセーブで追加・保存・再読込・更新・削除を検証してください。既存セーブ移行や実機での成功は、この文書の作成だけでは確認されていません。
