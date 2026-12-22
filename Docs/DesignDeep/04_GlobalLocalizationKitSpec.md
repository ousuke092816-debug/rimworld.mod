# 継承圏 多言語コミュニティ翻訳キット設計書

Wave 13 / Batch 632a ・ 632b 整合改訂版 2 ・ 2026-12-19

## 1. 採用方針

翻訳者が編集するのは、指定された一言語の訳文だけとする。保守者は完成した日英の配布木から原文と表示条件を抽出し、承認済みの訳を元の三つの MOD に戻す。追加 DLL、独立した翻訳 MOD、セーブ項目、翻訳者による配布先の指定は不要。出荷の単位は **一言語の全対象** とする。途中の訳はキット内に保存でき、既に公開した言語の一部を黙って英語に戻すことはできない。

| 判断項目 | 決定 |
| --- | --- |
| 対象 | 繁體中文・韓国語・ドイツ語・フランス語・スペイン語・ロシア語。日英は原文と回帰検査の基準 |
| 初版の範囲 | Keyed、翻訳可能と確認した DefInjected、規則リスト内の表示文。画面に直接書かれた文は別台帳で追跡する |
| 表示名 | 10 語の日英対応を固定。追加言語では英語の正準表記をそのまま埋め込む。固有名の別訳は作らない |
| 依存関係 | Core 必須。World と Colony の有無を分離。DLC は Royalty / Ideology / Biotech / Odyssey。HAR は独立した任意条件 |
| 互換性 | schema 9 のまま。defName、キー、文化 ID、列挙値、保存済みの名前、乱数列を変えない |
| 公開条件 | 静的検査、原文と訳文の独立校閲、対象版での実機確認を別々に記録。初版の表示範囲は「翻訳データ対応」と明記する |

以下の実測値は固定した標本の再現値。新しいクラス、ファイル、コマンド、閾値は実装仕様であり、現行製品への適用は行っていない。

## 2. 原本と実測

[開発基準](../DevelopmentBaseline.md) と [運用](../WorkflowMultiAI.md) の基準は Steam 1.7.5033 rev1153、WaylithCLR / .NET 10.0、固定 csc.exe、C# 5、製品参照 30 件。[ContextSummary](../ContextSummary.md) と [CurrentStatus](../CurrentStatus.md) の 12 月 19 日 Stage 5 には 0.4.18、Steam 1.7.5041 rev1065 の記録がある。両者の版を別の属性として記録し、ある版で得た結果をもう一方に転用しない。

再集計元は `work/stage5-scenarios-1219/package/InheritanceSphere_0.4.18-rw1.7.5041.zip`。SHA-256 は `62BC0F691C9BC29B4B16D8A87A5BAE62D15E8F4559F0AA60CCE53D4F15E24BB8`。入力照合後のコピーから、三つの MOD の Languages 配下にある XML 156 件を System.Xml で読み取った。可変の作業中フォルダーは集計に使わない。

### 2.1 件数の定義（Stage 5）

次表は `LanguageData` 直下の要素数。DefInjected の同一性は MOD、読込先、型、完全な要素名の一致で判定した。ファイル名を変えても同じフィールドになる。

| 所属・読込先 | Keyed 各言語 | 英 DefInjected | 日 DefInjected 延べ | 日 DefInjected 一意 |
| --- | ---: | ---: | ---: | ---: |
| Core 直下 | 1,075 | 288 | 877 | 781 |
| World 直下 | 777 | 18 | 186 | 186 |
| Colony 直下 | 235 | 0 | 0 | 0 |
| Core / Compat/Biotech | 0 | 0 | 670 | 670 |
| Core / Compat/Ideology | 0 | 0 | 40 | 40 |
| Core / Compat/Royalty | 0 | 0 | 36 | 36 |
| Core / Compat/HAR | 0 | 0 | 6 | 6 |
| World / Compat/Odyssey | 0 | 0 | 14 | 14 |
| 合計 | 2,087 | 306 | 1,829 | 1,733 |

- Keyed は各 50 ファイル。日英で所属・キー・引数の差は 0。引数なし 1,936 行、1 個 71 行、2 個 25 行、3 個 54 行、5 個 1 行。引数を持つ 151 行、計 288 出現を試験に使う。追加 6 言語で 12,522 行。
- 英語の注入 306 件は全て日本語側にもある。日本語だけの一意な 1,427 件は Def 本文まで戻って調べる。英語の注入ファイルだけからキットを作ると、この全数を落とす。
- 一意な 1,733 件のうち RulePackDef の 6 親が 12 個、QuestScriptDef の 24 親が 24 個の `li` を持つ。親 30 件を子 36 件に置き換えると候補は 1,739 件。**全条件の和集合で 1 言語 3,826 行、6 言語 22,956 行** が既存 XML 由来の見積り。親と子を二重計上しない。未注入の Def、型の適否、直接描画の文を調べた後に公開分母を確定する。

### 2.2 最初に解消する衝突

Core の日本語で次の 96 組は各 2 文が異なる。全組に英語の注入が一つあり、同じ Def の明示フィールドと英語の文字列が一致した。ファイル順で実際にどちらが表示されるかは未検証。

| 型 | [Stage のコピー](../../Tools/Stage-Mod175036.ps1) | [補完時の生成](../../Tools/Enrich-StagedContent175037.ps1) | 件数 |
| --- | --- | --- | ---: |
| HediffDef | INH_Hediffs.xml | INH_Hediffs_JA.xml | label 18、description 18 |
| ThoughtDef | INH_Thoughts.xml | INH_Thoughts_JA.xml | stages.0.label 30、stages.0.description 30 |

初回移行では英語 Def を原文とし、対応する英語注入の一致を必須とする。日本語の参考文には日英対で出力された左列を採用し、右列も出典とハッシュ付きで保存する。理由は同じ生成単位の英訳と一対一で追跡できるため。例えば `INH_Hediff_Starmound_MineralPlating.label` は二つのファイルから一つの翻訳行にまとまる。

移行表には 96 件を個別に登録し、型・パス・両値のハッシュ・原文・採用元を固定する。表外の重複、三つ目の所有者、片側だけの更新は停止。将来の日英生成工程では右列の該当要素だけを生成対象から外し、空のファイルは出さない。異なる値を捨てる前に全組の文意と効果を独立確認する。**移行表で抽出は可能、配布木の重複が 0 になるまで公開は不可**。既存の配布候補を直接直さない。

再集計用の補助資料は `work/codex-astra-mega-wave13/632a-check/` の `measure.ps1`、`details.ps1`、`pairs.ps1`、`conflicts.csv`。この CSV は所在一覧であり、承認済み移行表には使わない。

### 2.3 Stage 6 との照合

同じ MOD 版・本体版の `work/stage6-swarm-1219/package/InheritanceSphere_0.4.18-rw1.7.5041.zip`（SHA-256 `D93529C94B97152CE930BE010B7B460828A6A1F26067F3A4DB2E17B98A77194B`）を別標本とする。三つの MOD の XML は 216 件から 217 件になった。Core の Stage1.xml、World の [Stage1Swarm.xml](../../Tools/ReviewedContent/Inheritance.World/Defs/Inheritance_17/Stage1Swarm.xml) が変わり、World 直下の日本語注入に [SwarmLink.xml](../../Tools/ReviewedContent/Inheritance.World/Languages/Japanese/DefInjected/HediffDef/SwarmLink.xml) が加わった。現行の校閲元 43 ファイルは Stage 6 の同一相対パスと全件バイト一致。版番号だけで台帳を共有しない。

| 指標 | Stage 5 | Stage 6 |
| --- | ---: | ---: |
| Languages XML | 156 | 157 |
| World 直下の日本語注入 | 186 | 188 |
| 日本語注入 延べ / 一意 / 日本語のみ一意 | 1,829 / 1,733 / 1,427 | 1,831 / 1,735 / 1,429 |
| 子に分けた後の注入候補 | 1,739 | 1,741 |
| 候補行 1 言語 / 6 言語 | 3,826 / 22,956 | 3,828 / 22,968 |

増分は `INH_Hediff_SwarmLink` の label と description。英語は Def 本文から取得する。日英 Keyed、英語注入、規則リストの内訳、§2.2 の衝突数は同じ。いずれも公開分母の確定前の値である。

## 3. 現行の接続点と限界

| 原本 | 現行契約 | キットでの扱い |
| --- | --- | --- |
| [Stage-Mod175036](../../Tools/Stage-Mod175036.ps1) 手順 3、3b、4、5 | Mods のコピー、生成パック、補完の後で三つの MOD の全ファイルを列挙 | 完成後の不変コピーを抽出元とする。将来の統合位置は補完成功後、手順 5 の前 |
| [Enrich-StagedContent175037](../../Tools/Enrich-StagedContent175037.ps1) 末尾 | RichLore と Genes / Arch / Arsenal の重複を整理。GeneDesc は RichLore の値をパックに移す。校閲分の設置と代謝検証が続く | 合流前の両方に訳を置かない。最終所有者と内容を再読込 |
| [Install-ReviewedContent](../../Tools/Install-ReviewedContent.ps1) | 現物は XML 43、Def 90、日英各 676 キー。4 種の案内パッチ処理を検査 | 追加言語は別の入力木。過去の Stage 3 表にある 42 ファイルや現在の固定数を追加言語の分母にしない |
| [Audit-Stage3JaEnParity](../../Tools/Audit-Stage3JaEnParity.ps1) | 日英 Keyed を MOD・引数・連番で照合。注入文には文字検査 | 既存の日英判定を維持。設置後の全言語に日本語用漢字表を適用しない。既存スクリプトは入出力先が固定なので隔離した日英工程でのみ利用 |
| [LocalizationKeyCoverageGateModel](../../Source/Core/LocalizationKeyCoverageGateModel.cs) / [LocalizationGlossaryAndParityAuditor](../../Source/Core/LocalizationGlossaryAndParityAuditor.cs) | 前者は各 MOD 直下の日英、後者は日英 XML 対・引数・装飾・3 語対を監査 | 既存のテストを残す。Compat と 6 言語の合否は別に計算 |
| [LocalizationCompletenessContractModel](../../Source/Core/LocalizationCompletenessContractModel.cs) / [LocalizationDefInjectedKeyParityModel](../../Source/Core/LocalizationDefInjectedKeyParityModel.cs) | 前者は申告フィールドを 6 構成で評価。後者は 4 DLC 名とキーで日英を照合 | ビット割当を共有。Base を架空の DLC に割り振らない。全条件と型・階層は新台帳が持つ |
| [CanonicalLocalizationTermLockModel](../../Source/Core/CanonicalLocalizationTermLockModel.cs) | ValidateLocale は日英だけ。LocalizationLockEntry は 4 DLC 限定で語と引数を検査 | ValidateCanonicalTerm で 10 対を固定し、文章中の位置と追加言語の検査は独立させる |
| [Build-ReleasePackage175037](../../Tools/Build-ReleasePackage175037.ps1) / [Verify-ReleaseArchiveIntegrity175037](../../Tools/Verify-ReleaseArchiveIntegrity175037.ps1) | 前者は全件数と SHA-256 を照合。後者は ZIP、必須物、XML、画像などを検査 | マニフェスト確定後の追記は禁止。完成 ZIP の訳文を再抽出して照合する |

## 4. 全体構成

```mermaid
flowchart TD
    A["確定した日英の三つの MOD"] --> B["入力ハッシュと所有者を照合"]
    D["Defs・Patches・LoadFolders"] --> B
    B --> C["原文台帳と表示条件を固定"]
    T["正準語・文字表・規則の版"] --> C
    C --> E["言語別の作業票"]
    E --> F["翻訳者が訳文を提出"]
    F --> G["安全な読込と自動検証"]
    C --> G
    G -->|不一致| H["行別の診断と差戻し"]
    H --> E
    G -->|一致| I["独立校閲と承認記録"]
    I --> J["隔離先に言語 XML を生成"]
    J --> K["全構成の再読込と原文照合"]
    K --> L["全件ハッシュ確定と配布検査"]
    L --> M["別工程で実機確認と公開判断"]
```

### 4.1 言語と配置

言語 ID はキット内で固定する。フォルダー名は導入済み本体の `Data/Core/Languages` にある言語書庫の先頭名に合わせる。括弧付き表示名や地域コードからの推測はしない。初回公開時には実機上で各フォルダーのキーが選ばれることを確認する。

| ID | フォルダー | 訳文の規則と重点確認 |
| --- | --- | --- |
| zh-Hant | ChineseTraditional | 繁體中文。承認済み繁體字・共通字と句読点を使用。日本語用文字表の流用禁止 |
| ko | Korean | ハングルは NFC。英語固定名に続く助詞、行折返し、字形を確認 |
| de | German | 固有名を複合語で変形しない。長い名詞とボタン幅を確認 |
| fr | French | アポストロフィ、句読点前の空白、性数の一致を確認。必要な保護空白を維持 |
| es-ES | Spanish | 初版はスペイン向け。SpanishLatin への複製禁止。疑問符、命令形、性数を確認 |
| ru | Russian | キリル文字。固定名を格変化させず周囲の名詞で調整。数詞の 1、2、5、11、21 を確認 |

書出し先は `Inheritance.<Mod>/<root>/Languages/<folder>/Keyed/INH_Community.xml` または `.../DefInjected/<DefType>/INH_Community.xml`。直下では root を省略する。空グループは作らない。型と root は信頼済み台帳から得る。既存パスがあれば新規生成を中止する。

| MOD | root | 有効条件 |
| --- | --- | --- |
| Core / World / Colony | 直下 | 該当 MOD が有効 |
| Core | Compat/Royalty、Compat/Ideology、Compat/Biotech | 各 `Ludeon.RimWorld.<DLC>` が有効 |
| Core | Compat/HAR | `erdelf.HumanoidAlienRaces` が有効 |
| World | Compat/Odyssey | `Ludeon.RimWorld.Odyssey` が有効 |

実際の `LoadFolders.xml` の v1.7 を照合し、未知の条件、重複ルート、想定外の配置を拒否する。読込条件と表示条件は分ける。例として World の `INH_HubHint_Odyssey` は直下 Keyed に残す。[案内パッチ](../../Tools/ReviewedContent/Inheritance.World/Patches/INH_FourDlcHub.xml) と [表示側](../../Source/World/RimWorld17FourDlcHubController.cs) による参照を追い、対象がない構成で案内を出さない。キー末尾だけで Compat に移動しない。

Core と World は v1.7 の明示指定を必須とする。Colony は両標本とも LoadFolders.xml がなく、[既存の Get-Folders](../../Tools/Audit-DlcFieldLevelLocalization175037.ps1) と同じく直下のみを使う。条件のパッケージ ID は前後空白を除き ToLowerInvariant で比較する。キー、型名、defName、出力パスにはこの変換を適用しない。

HAR では Core の `Defs/Inheritance_17/SpeciesHarOptional.xml` の宣言型は `AlienRace.ThingDef_AlienRace`、条件は `erdelf.humanoidalienraces`。一方、注入先は `Compat/HAR` の `ThingDef` で、種族の label が 6 件ある。台帳には宣言型と注入先型を別々に保持する。defName と条件の一致だけで型の互換性を認定しない。対象版で注入先と有効フィールドが確認できるまで 6 件を SOURCE_UNRESOLVED として保持し、公開を止める。

### 4.2 原文台帳の作成

1. 読取専用のマニフェストと実ファイル集合・長さ・ハッシュを比較する。全内容を含む入力だけを採る。読込終了時にも再比較する。ZIP 標本を使う場合は先に書庫全体を固定し、展開せずに読む。
2. Keyed は直下の要素名をそのまま採る。日英で所属も大文字小文字も一致させる。異なるファイルや MOD で同一キーが同時に有効になる場合は拒否。大文字小文字だけの衝突も別に検出する。
3. DefInjected は有効な Def の型・defName と表示可能なフィールドを起点にし、日英の注入を外部結合する。[既存の抽出](../../Tools/Audit-DlcFieldLevelLocalization175037.ps1) の label、labelFemale、description、letterText 等に、型別の対象表と規則リストを加える。数値、ID、画像パス、クラス名は対象外とし、除外理由を保存する。未分類の末端は保留し、分母から消さない。
4. `MayRequire` は全条件、`MayRequireAnyOf` はいずれかを要求し、祖先から子まで全ての判定を重ねる。継承・パッチ適用結果やリスト順を静的に確定できない場合は `SOURCE_UNRESOLVED` とする。対象版の確定済みフィールド一覧と突合するまで公開しない。注入先が存在しない構成に注入を出さない。
5. 英語注入が一意ならその表示値、なければ確定した英語 Def 値を採用する。異なる両値は根拠を記録し校閲する。日本語は参考列。原文の欠落を参考列で補わない。英語のない日本語注入も原文解決まで保持する。
6. `INH_Thought_Starmound_FestivalJoy.stages.0.label` の 0 はリストの先頭。要素名内の番号は固定する。`INH_Art_Starmound.rulePack.rulesStrings` のような親は子ごとに分ける。各 `li` の先頭から最初の `->` までを固定し、右辺だけを渡す。親の型、子の順序、左辺、参照記号を保存する。未知の文法は保留する。親の InnerText で連結しない。
7. `INH_Lore300_` は World に Flavor / City / Trade / Diplo / Lira / Craft の各 001〜050 を要求する。総数だけで判定しない。説明用の文脈として画面、呼出元、引数の意味、表示幅、直前直後の行を添える。

## 5. キットの契約

将来の実装は `Tools/GlobalLocalizationKit/` に置く独立した C# 5 ツールとする。製品への参照追加は 0 件。文字列と配列を明示し、比較には StringComparer.Ordinal、数値には InvariantCulture を使う。公開 DTO は sealed、プロパティの設定は private、入力コレクションを複製して読み取り専用で公開する。コンパイル条件は `/langversion:5 /warnaserror+`。

用語検証は製品 DLL を読み込まず、ツールのビルド入力に既存の CanonicalLocalizationTermLockModel.cs を含める。原本のハッシュを記録し、複製した用語表だけで自己照合しない。

### 5.1 ファイルの所有権

| 相対パス | 編集者 | 内容 |
| --- | --- | --- |
| manifest.xml | 保守者の生成器 | schema、キット版、MOD 版、本体版と revision、対象言語、原本・規則・台帳のハッシュ、件数 |
| catalog.xml | 生成器 | 全行の身元、出典、英語、日本語、引数、用語、文脈、適用条件、sourceHash |
| policy/terms.xml、policy/characters.xml | 用語・文字校閲者 | 10 語の対応、文中の固定箇所、言語別許可表、禁止表の版と根拠 |
| guide.md、changes.xml | 生成器 | 編集手順と用例。追加、変更、廃止、移動、保留を前版と比較 |
| targets/&lt;id&gt;.xml | 当該言語の翻訳者 | 既存行の訳文だけ。欠けた行は草稿扱い。空欄で既存訳を削除できない |
| reviews/&lt;id&gt;.xml | 保守者が管理する独立校閲記録 | 言語 ID、行 ID、原文・訳文・規則のハッシュ、訳者 ID、校閲者 ID、判定、根拠、UTC。投稿物の外に置く |
| diagnostics.xml、coverage.xml | 検証器 | 言語・構成・種類別の分母、結果、失敗行。配布 MOD に入れない |

翻訳者は guide と changes を確認し、自言語の対象 XML だけを提出する。原文の誤りは行 ID を添えて別に報告する。保守者は自分の固定済み台帳と比較し、投稿に同梱されたポリシーや承認を信用しない。訳者名の公開は本人が選んだ表記だけとする。

### 5.2 行の身元と更新規則

- 読取用の表示 ID は `Mod/root/kind/type/key/part`。例は `World/Base/Keyed/-/INH_WorldLocation/-`。型のない箇所と単一文の part は `-`。リストの part は 0 起点の子番号。root は Base または Compat の末尾名。構成要素内に区切り文字を認めない。ファイルと行番号は出典として別に持つ。
- 論理的な衝突検査では所属と root を取り除き、同時に有効になる Keyed のキー、DefInjected の型と完全なフィールド名を比較する。リストは親単位で所有者を確定してから子に分ける。
- ハッシュ入力は形式版を先頭に置き、各文字列を UTF-8 のバイト数を表す 4 バイト符号なしビッグエンディアン整数と値の順に連結する。配列には先に同形式で個数を書く。改行は LF、文字は NFC、空白は保持。ファイル自体の SHA-256 は変換前のバイト列で別に計算する。出力は小文字 64 桁。
- `sourceHash` は形式版、表示 ID、英語、参考日本語、読込条件、表示条件、文脈 ID、引数列、装飾構造、固定語列、規則左辺の順。条件は固定順の全構成に対応する 0/1 列。訳の承認は言語 ID、表示 ID、sourceHash、訳文ハッシュ、規則ハッシュに結び付ける。配布時刻や絶対パスは論理ハッシュに入れない。
- 同じ ID と原文・規則で訳も同じなら承認を引き継ぐ。原文・条件・用語指定の変更は再校閲、訳だけの変更は訳の再校閲、ID の変更は新規行。廃止行は履歴のみに残す。類似文やファイル移動から ID を推測しない。原本が更新された提出は自動上書きせず、改めて差分を作る。

次は編集票の抜粋。実運用では export が `sourceHash` を埋める。例示のハッシュは書式を示すダミーで、照合時には拒否する。

```xml
<Target schema="1" locale="de">
  <Row id="World/Base/Keyed/-/INH_WorldLocation/-" sourceHash="0000000000000000000000000000000000000000000000000000000000000000">
    <Text>Weltkoordinate {0}</Text>
  </Row>
  <Row id="World/Base/Keyed/-/INH_Culture_forge/-" sourceHash="0000000000000000000000000000000000000000000000000000000000000000">
    <Text>Kultur von [[T02]]</Text>
  </Row>
</Target>
```

照合・校閲後の `Inheritance.World/Languages/German/Keyed/INH_Community.xml` の該当部分は次の形になる。行 ID、ハッシュ、編集用の記号は製品へ渡さない。

```xml
<LanguageData>
  <INH_Culture_forge>Kultur von Forge</INH_Culture_forge>
  <INH_WorldLocation>Weltkoordinate {0}</INH_WorldLocation>
</LanguageData>
```

### 5.3 クラスと障害時の責任

以下は新設する型とメソッドの契約。検証失敗は行単位で収集し、信頼できない入力、資源上限、原本の変化では直ちに処理を止める。

| クラスとメソッド | 引数と戻り値 | 不変条件・主な診断 |
| --- | --- | --- |
| KitXmlReader.Read | Stream、XmlProfile を受け XmlDocument を返す | §7 の上限・構造・文字を検査。XML_UNSAFE |
| LocaleRegistry.Require | string id を受け LocaleSpec を返す | 6 ID と 6 フォルダーが一対一。LOCALE_UNKNOWN |
| LoadPlanBuilder.Build | SourceSnapshot を受け LoadPlan を返す | 構成ごとの有効 root と条件を固定。GATE_UNKNOWN |
| CatalogBuilder.Extract | SourceSnapshot、LoadPlan、MigrationMap を受け Catalog を返す | 所有者・型・注入先を追跡。OWNER_CONFLICT、SOURCE_UNRESOLVED |
| RuleListCodec.Split / Join | XmlElement と RulePart の読取専用一覧を相互変換 | 子数・位置・文法を往復保持。RULE_SHAPE |
| TermLockCompiler.Bind | CatalogRow、TermMap を受け LockedText を返す | 必須語の ID と回数を固定。TERM_UNBOUND |
| SubmissionReader.Read | Stream、LocaleSpec、Catalog を受け Submission を返す | ID の重複、余分な行、古い原文を拒否。ROW_DUP、ROW_EXTRA、ROW_STALE |
| RowValidator.Check | CatalogRow、TargetRow、Policy を受け Issue の一覧を返す | 引数・固定語・文字・書式を検査。§6 参照 |
| CoverageEvaluator.Evaluate | Catalog、Submission、ReviewSet、LoadPlan を受け CoverageReport を返す | 未承認、欠落、無効な注入、保留を別計数 |
| LanguageWriter.Emit | ApprovedCatalog、LocaleSpec、NewDirectory を受け OutputIndex を返す | 一時先のみ。生成前後の行集合と訳文を照合。ROUNDTRIP |
| KitRunner.Run | string[] args を受け int を返す | 全工程の結果を集約し、失敗時に配布候補を作らない |

`Issue` は code、severity、locale、configuration、rowId、相対ファイル、行、列、expected、actual を持つ。禁止文字は符号位置、禁止語は規則番号、未信頼の値はハッシュで示す。診断順は言語、構成、ID、code、行、列の順。出力件数が 10,000 に達したら検査打切りを記録し、完全検査の扱いにしない。

## 6. 用語ロックと文面の検証

### 6.1 正準 10 語

| ID | 日本語 | English | 適用対象 |
| --- | --- | --- | --- |
| T00 | 星墓 | Starmound | 文化 |
| T01 | 鉄樹 | Irontree | 文化 |
| T02 | 炉 | Forge | 文化 |
| T03 | 白冠 | Whitecrown | 文化 |
| T04 | 潮環 | Tidering | 文化 |
| T05 | 空標 | Skymark | 文化 |
| T06 | 還元群 | Reduction Swarm | 集団名 |
| T07 | 継承圏 | Inheritance Sphere | 作品名・固有名 |
| T08 | リラ・継ぎ手 | Lira, the Inheritor | 人物の正式名 |
| T09 | この星の家 | Home on This World | 固有の題名 |

起動時に 0〜9 の全対を `ValidateCanonicalTerm` で照合する。大文字小文字、半角空白、読点、中点も固定する。60 の言語・用語の組合せは同じ英語表から展開し、翻訳者による上書きは許さない。

1. `INH_Culture_` の 6 キーは文化 ID と T00〜T05 を明示的に結ぶ。文章中では日英の完全表記を長い語から検出し、候補範囲を文脈と照合する。英単語は境界を確認し、所有格の接尾辞を範囲から外す。単独の「炉」を設備名まで機械的に置換しない。
2. 用語担当が行ごとに出現位置、ID、出現回数、普通名詞と判断した根拠を固定する。日英で対応が曖昧な箇所、略称、重なる候補は TERM_UNBOUND。正式名の一部だけを別名として登録しない。
3. 編集票には `[[T02]]` の形で固定箇所を示す。文法に応じた並べ替えは可能。ID 別の出現回数、装飾の内外、規則リストの子は維持する。トークンの欠落、重複、未知の ID、固定語の手入力による二重化、不可視文字で分割した表記は TERM_LOCK。
4. 書出し時に正準表を一度だけ展開する。再読込した表示文を展開予定値と序数比較し、編集用トークンの残存を検出する。語義や別訳の併記は母語校閲で確認する。通常の単語一致だけで意味の一致を認定しない。

Stage 6 の `INH_Hediff_SwarmLink.description` は日英とも T06 を 1 回含む。一方、label は日本語だけに T06 があり、英語は `swarm link`。後者は TERM_UNBOUND とし、対応関係と採用する固定範囲を校閲記録に残すまで自動展開しない。

### 6.2 引数、装飾、文字

| 検査 | 合格条件 | 診断 |
| --- | --- | --- |
| 引数 | 左から一度走査し、波括弧で囲まれた数字列または ASCII 識別子を切り出す。綴りと回数が多重集合で同じ。順序変更可。片括弧、空、入れ子、未対応の書式は拒否 | SLOT_MISMATCH |
| 装飾 | XML 復号後に原文が使う許可済みタグだけをスタックで照合。対、属性値、入れ子、引数と固定語を包む範囲を維持。実 XML の子要素を訳文に入れない | MARKUP |
| 制御文 | 明示改行と文字としてのバックスラッシュ付き改行記号を区別。規則の記号、参照、数値の意味を保つ。未対応の構文は抽出時に停止 | RULE_SHAPE |
| 文字 | 生の文字列と XML 復号値を検査。厳密な UTF-8、NFC、許可済みの字種と記号を要求。壊れたサロゲート、置換文字、不可視の方向制御、ゼロ幅文字、内部 BOM、文字化けを拒否 | CHAR_POLICY |
| 内容 | 全空白、未翻訳印、編集用の残骸、対象外語を拒否。ファイル名・属性・値・診断にも禁止表を適用する | CONTENT_BLOCKED |
| 校閲 | 固定語と引数を除いて英語と同文の行、意味のある数値が変わった行は保留。単位記号等で同文が妥当な場合だけ行と原文ハッシュに理由を記録 | REVIEW_REQUIRED |

文字表の初期値は [Stage3TextChecks](../../Tools/Stage3TextChecks.ps1) と [日本語の許可表](../../Tools/Stage3JapaneseKanji.txt) を日英の既存検査に限定して使う。繁體中文は母語校閲済みの繁體字・共通字の集合を Unicode 符号位置で別管理する。簡体字専用の字形は全言語で拒否し、日中共通字と日本語の字体は言語別に審査する。韓国語および欧州 4 言語の初版では漢字を許可しない。全言語で正準英語、引数と規定の記号を許可する。

未登録の漢字は保留し、似た字への自動変換や一括許可はしない。共有字だけで書かれた文の語法は符号位置から判定できないため、繁體中文は全行を母語話者が確認する。表を追加した場合は差分、根拠、承認者、版を記録して全言語を再検査する。禁止規則は個別免除不可。

## 7. 安全な入出力と判定

### 7.1 読込境界

投稿は一言語一ファイルの XML のみ受理する。ZIP、パッチ、スクリプト、任意の出力パスは受け付けない。投稿名を出力名に使わず、信頼済みルート下の通常ファイルだけを読む。絶対パスの持込み、親参照、代替データストリーム、リンク、再解析ポイント、大小文字だけが異なるパスを拒否する。入力は一度だけメモリに取り込み、同じバイト列からハッシュと解析結果を得る。

初期上限を投稿 8 MiB、台帳 32 MiB、各 20,000 論理行、XML の深さ 16（根を 1 とする）、訳文 1 行 16,384 UTF-16 単位、属性 1 要素 16 個とする。上限を超えたら分割方針を版管理し、切り捨てない。XML は System.Xml のみで処理し、原本、規則、承認票、投稿、出力再読込を含む全経路で次の設定を使用する。引数は信頼済みの読込種別から選ぶ。

```csharp
private static XmlReaderSettings CreateSettings(long characterLimit)
{
    if (characterLimit <= 0 || characterLimit > 33554432L)
        throw new ArgumentOutOfRangeException("characterLimit");
    XmlReaderSettings settings = new XmlReaderSettings();
    settings.DtdProcessing = DtdProcessing.Prohibit;
    settings.XmlResolver = null;
    settings.MaxCharactersInDocument = characterLimit;
    settings.MaxCharactersFromEntities = 1024L;
    settings.CheckCharacters = true;
    settings.ConformanceLevel = ConformanceLevel.Document;
    return settings;
}
```

バイト上限と厳密な UTF-8 を確認後、XmlReader の逐次読込で深さ、行数、節の種類、属性を先に制限する。XmlDocument を使う場合はその XmlResolver も null にして、同じ設定の新しいリーダーから読み込む。外部参照、名前空間、処理命令、コメント、CDATA、未知の要素・属性は投稿で拒否する。Target の子は Row、Row の子は Text 一つ、Text は文字データだけとする。XML 宣言を許す場合は UTF-8 に限る。文字参照の復号後にも禁止表を適用する。

書出しは XmlWriter、UTF-8 BOM なし、LF、固定インデント。信頼済みのキーを XmlConvert.VerifyNCName で確認し、本文は WriteString で一度だけエスケープする。ファイルと親要素は序数順、リストは原本順。出力を再読込してから新規の確定先へ同一ボリューム内で移す。中断時は失敗記録と一時先を保全し、公開先を変更しない。

### 7.2 コマンドと承認

以下は将来の CLI 契約。作業ルートは実行ごとに新規とし、既存の入力木を出力先に指定できない。

```text
Kit.exe export --source frozen --policy policy --out kit-001
Kit.exe validate --kit kit-001 --locale de --input incoming/de.xml --mode draft --out check-001
Kit.exe validate --kit kit-001 --locale de --input incoming/de.xml --mode release --reviews approved/de.xml --out check-002
Kit.exe emit --source frozen --kit kit-001 --approved check-002 --out overlay-001
Kit.exe verify --source frozen --kit kit-001 --approved check-002 --overlay overlay-001 --out audit-001
```

- export は読取専用の台帳と各言語の作業票を生成する。各 Row の ID と原文ハッシュを埋め、Text は空にする。固定語と引数を含む編集用の原文を台帳に添える。draft では空欄と未提出を未着手として報告し、入力済みの行には全規則を適用する。draft の成功から emit へは進めない。
- release は全行と独立校閲を要求し、訳者と承認者の同一性を排除する。承認済み出力には検証した訳文、入力のハッシュ一覧、校閲参照を含める。emit は管理下の原本・規則・承認台帳と再突合し、投稿者の成功フラグを受け付けない。
- verify は管理側の承認記録から期待する行集合と展開済みの訳文を再構成し、合成後の XML と照合する。複数言語では承認済み入力と overlay の組を言語ごとに渡す。指定言語以外の差分 0、余分な要素 0 を要求する。未公開で今回対象外の言語は合成しない。
- 終了値は 0 が指定モード完了、2 が引数・版の不一致、3 が入力境界違反、4 が原文・訳文の不一致、5 が承認・網羅不足、6 が入出力・再現性の失敗。異なる障害が混在した場合は 3、6、2、4、5 の順で優先する。未処理例外から正常終了しない。

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> Checked : 自動検査を通過
    Checked --> Draft : 校閲差戻し
    Checked --> Approved : 独立校閲を記録
    Approved --> Stale : 原文または規則が更新
    Stale --> Draft : 差分を反映
    Approved --> Verified : 全行を生成して再照合
    Verified --> Published : 配布検査と実機確認
    Published --> Withdrawn : 不具合を確認
    Withdrawn --> Draft : 修正版を別版で作成
```

### 7.3 網羅率と公開条件

構成は Royalty 1、Ideology 2、Biotech 4、Odyssey 8 のビット和 0〜15、HAR 無・有、Core 単独 / Core と World / Core と Colony / 全 3 MOD の順に列挙する。1 言語 128 構成、追加分 768 構成、日英を含め 1,024 構成の静的評価となる。これは依存関係を検査する組合せ数であり、全組合せの実機動作を保証しない。外部依存で成立しない場合は根拠付きで別集計し、成功数に加えない。

一つの言語は全構成で同じ XML を配る。各注入行について root の読込条件と注入先フィールドの有効条件を全構成で突合する。条件が一致する配置を表現できなければ SOURCE_UNRESOLVED とし、構成ごとに別の XML を仮定して合格にしない。公開候補には既に公開した全言語と今回の対象言語を含める。未公開の他言語は未完成として別集計する。

| 指標 | 算式または条件 |
| --- | --- |
| 必須集合 R | 当該構成で読み込む Keyed と、実在し翻訳対象と確定した注入フィールドの行 ID の和集合 |
| 生成前の承認集合 B | R のうち現行ハッシュと合致し、自動検査と独立校閲を通った行。release は B と R の一致を要求 |
| 完了集合 A | B のうち出力再読込で一致した行。verify で確定 |
| 網羅率 | 言語・構成・MOD・種類ごとに A の件数を R の件数で割る。R が空なら対象なし。丸めず集合の完全一致を要求 |
| 公開を止める項目 | 欠落、空欄、余分な行、競合、保留、無効な注入、用語・引数・文字違反、未承認、出力差分が各 0 件であること |
| 一覧性 | 全条件の和集合でも未到達行と欠落を照合。構成の合算で同じ行を何度も進捗に算入しない |

この承認率と網羅率は追加言語に適用する。日英の 256 評価は原文の整合性、読込条件、衝突、意図しない変更の回帰検査とする。英語は Def 本文から得られる表示値も照合対象に含め、追加言語の承認票を日英に要求しない。

## 8. 表示処理とセーブ互換

[OverviewWindow.DoWindowContents](../../Source/World/WorldMod.cs) は `INH_WorldLocation` にタイル番号を渡し、文化 ID からキーを合成する。[ReviewedContent.Lore](../../Source/World/RimWorld17ReviewedContent.cs) は表示時に添字を 50 件周期で 001〜050 に変換する。Text は言語未初期化、TryTranslate 失敗、空白時に呼出元の代替文を返す。Lore の本文が空なら見出しを含め空になる。画面にキーが出なかったことだけで翻訳成功としない。

一方、[World の言語判定](../../Source/World/RimWorld17WorldAdapters.cs)、[Colony の画面](../../Source/Colony/RimWorld17DelegatedDashboardWindow.cs)、[Core の設定](../../Source/Core/RimWorld17ModSettingsWindow.cs) には日英の分岐がある。調査時の `LanguageDatabase.activeLanguage` を含む C# ファイルは Core 5、World 3、Colony 10。これは調査の入口であり、未翻訳文の数ではない。

| 場面 | 初版 | 次の実装で固定する動作 |
| --- | --- | --- |
| Keyed | 既存の翻訳呼出を使用 | 表示時にキーと引数を解決。未解決時は検証済みの英語原文を同じ引数で表示し、診断を一度だけ記録 |
| DefInjected | 元の型と読込先を維持 | 読込済み Def の表示値を使用。表示値から defName を逆算しない |
| 直接描画・手動の日英選択 | 現行の代替表示を保ち、画面・メソッド・文・表示幅を台帳化 | 文全体を所属 MOD の新しい Keyed に移す。単語の文字列連結を廃止し、文法順は訳文で指定 |
| 設定・保存 | [SettingsLanguage](../../Source/Core/ModSettingsContractModel.cs) の Auto / Japanese / English と現行の巡回順を維持 | Auto の表示だけを有効言語に追従させ、明示選択は維持。選択範囲を他画面へ無断で広げない |
| 記録・再読込 | 保存済みの固有名、自由入力、履歴本文を維持 | 既存 ID と添字がある箇所だけ再解決。表示言語変更で保存内容を更新しない。表示キャッシュは言語と版を区別 |

画面台帳にはリテラル、動的キー、翻訳関数、列挙値からの名前、警告、ツールチップ、見出しを含める。移行後は日英にも同時にキーを追加して再抽出する。全画面を対象とする対応表記は未移行 0、表示欠落 0、実機目視完了まで使わない。

## 9. リスクと対策

| リスク | 検出と対策 | 不合格時 |
| --- | --- | --- |
| 日英生成や並列処理の途中で原文が変わる | 前後で全件ハッシュと件数を比較。入力と出力を別ルートにする | その回を隔離し、確定後に新規抽出 |
| 同じキーの二重所有、古い訳の混入 | §2.2 の移行表、行単位のハッシュ、全構成での所有者検査 | 対象言語を公開せず衝突の両出典を記録 |
| 普通名詞の誤固定、語形の破損 | 文脈に結び付けた固定範囲、母語校閲、書出し後の文字列比較 | 用語指定を訂正して再校閲 |
| 文字検査で共通字を誤判定 | 言語別の文字表、復号後検査、繁體中文の全行校閲 | 未知の文字は保留。自動置換しない |
| 条件外の注入、規則の破損 | 条件ごとの Def 照合、子要素ごとの往復比較、規則の実表示確認 | 対象構成と行を示して停止 |
| 長文、欠けた字形、意味の逆転 | 文字数増加を事前警告し、実際の幅・折返し・否定・数値を確認 | 原文を削らず訳を再調整。必要なら画面変更を別案件化 |
| 不正投稿、旧版への差替え | §7 の読込制限、管理側の版と承認照合、生成先の限定 | 投稿を隔離し原本を維持 |
| 保存や設定の破損 | 同一 tick で継承圏の全保存フィールドを照合 | 直前の検証済み配布版に戻し、失敗記録を保持 |

## 10. テスト計画と実装順

### 10.1 自動試験

新規の `Tests/GlobalLocalizationKit/` で各失敗を独立させる。既存の [Batch331](../../Tests/Batch331/CanonicalLocalizationTermLockModelTests.cs)、[Batch311](../../Tests/Batch311/LocalizationDefInjectedKeyParityModelTests.cs)、[Batch187](../../Tests/Batch187/LocalizationCompletenessContractModelTests.cs) は契約の回帰確認に使う。

| ID | 入力・操作 | 期待結果 |
| --- | --- | --- |
| G01 | §2 の両 ZIP をハッシュで識別して個別に再抽出 | §2.3 の全数と日英 Keyed 各 2,087、英語注入一意 306 を再現。校閲元 43 / 90 / 676 は Stage 6 と照合 |
| G02 | 移行前、移行表あり、移行後、未知の重複 1 件を順に投入 | 初回 96 組検出、表ありは抽出のみ、移行後は競合 0、未知分は OWNER_CONFLICT |
| G03 | 10 語 × 6 言語で正例、欠落、重複、別 ID の 4 通り | 240 件中 60 件受理、180 件拒否。普通名詞の炉と文化名の炉を別試験にする |
| G04 | 引数あり 151 行の順序変更、各出現を一つずつ削除、括弧破損 | 引数の多重集合と装飾範囲が同じなら受理。削除 288 通りと破損を拒否 |
| G05 | 30 親 36 子を往復し、子順、左辺、子数を個別変更 | 無変更で構造一致。変更は RULE_SHAPE |
| G06 | 6 群各 50 件を照合。001 を削除し別群へ移す。添字 -1、0、49、50 を照合 | 群の移動を拒否。順に 050、001、050、001 を解決 |
| G07 | 移行済みの正例で 128 構成 × 8 言語。各 Compat の有無、World 無効、複合条件を反転 | 1,024 評価を記録。無効な注入と同時所有 0。別に未知条件で GATE_UNKNOWN、HAR の型対応未確認で 6 件保留、配置と有効条件の不一致で公開停止 |
| G08 | 文字表の許可・禁止境界、文字参照、分解形、ゼロ幅文字、対象外語を検査器内で生成 | 許可例だけ受理。復号や正規化を経由した違反を検出。禁止値は報告に残さない |
| G09 | 共通読込器で深さ 16 / 17、投稿で DTD、外部参照、8 MiB と 1 バイト超過、未知属性、リンクを試す | 深さ制限は 16 まで。投稿は深さにかかわらず Text 内の子要素を拒否。上限内の正例のみ受理。外部読込、配布先の変更は 0 |
| G10 | 同じ提出を順不同で 2 回生成。原文、訳、規則、承認者を一つずつ変更 | 同一条件では言語 XML と論理ハッシュが一致。変更時の承認流用 0 |
| G11 | 未承認 1 行、空欄 1 行、廃止行 1 行、他言語混入、途中停止を個別投入 | draft と release の終了値を区別。未完成の公開物 0 |
| G12 | ZIP 作成後に 1 行差替え、1 ファイル追加、言語ディレクトリ誤記を模擬 | 全例を配布検査または再抽出で拒否。元の三つの MOD への書込み 0 |

### 10.2 将来の実機検収

静的検査を通った版だけを別工程で直列に確認する。追加 6 言語ごとに Base、4 種の単独、全 4 種の計 36 構成を用意し、HAR 有効時は対応する固定環境で各言語に 1 構成を追加する。既存の日英試験は別に維持する。これは将来の計画であり、本設計作業では実行していない。

- 各言語の新規開始、文化名、設定、都市の座標、警告、案内、規則から作る文、新聞、旅日記、年代記を確認する。画面幅 1,280 と 1,920、UI 倍率 1.0 と 1.25 を基本とし、切れ、重なり、文字欠け、意図しない代替表示を記録する。
- Base と全 4 種で日英の既存セーブを保全し、複製から各言語へ切替え、別プロセスで再読込する。構成を変えず同一 tick で全対象フィールド、文化 ID、添字、保存名を比較する。保存差分 0、未解決キー 0、当 MOD 起因の翻訳警告 0 を要求する。
- 外部由来の警告も記録し、全原本と失敗試行を保全する。対象言語の訳者と別の校閲者、実機記録の独立確認者を記録する。集計のみで正式合格にしない。

### 10.3 実装の分割と復旧

1. **台帳を作る。** 読取専用の export と G01、G02、G05 を先行させる。96 組の移行と未分類フィールドの解決を日英工程で完了する。
2. **投稿を検証する。** 用語表、文字表、作業票、差分、承認を実装し、G03、G04、G06、G08、G09、G11 を通す。6 言語で同じ小標本を往復してから全件へ広げる。
3. **生成を接続する。** 将来の Stage 手順 4e/4f 後、手順 5 の前に承認済み overlay を合成する。指定時は IncludeGeneratedContent 有効、補完スクリプトの実行成功、固定した日英原本との全件一致を要求する。現行は補完スクリプトがなくても手順 5 に進めるので、FullContent だけでは判定しない。指定なしなら現行動作を保持し、公開済み言語を欠く版は配布しない。手順 5 では RelativePath、Bytes、Sha256、TotalStagedFiles、FullContent の現行契約を維持し、NativeVerified は false のままとする。G07、G10、G12 と既存の配布検査を通す。
4. **言語単位で公開する。** §10.2 の証拠と配布 ZIP のハッシュを固定する。公開済み言語に問題が出た場合は、同じ原本と適合する直前の承認版で新規に再生成する。適合版がない場合は前回の配布一式へ戻す。セーブ、既存証拠、原本を復旧処理で書き換えない。
