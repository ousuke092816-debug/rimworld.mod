[CmdletBinding()]
param(
    [string]$OutRoot = 'C:\Inheritance\work\stage11-modules'
)

$ErrorActionPreference = 'Stop'
foreach ($d in @($OutRoot, "$OutRoot\11a-worldgen", "$OutRoot\11a-vanilla-replace", "$OutRoot\11a-visuals-icons", "$OutRoot\11b-affiliation", "$OutRoot\11b-diplomacy-travel", "$OutRoot\11c-ui-redesign")) {
    if (-not (Test-Path -LiteralPath $d)) { New-Item -ItemType Directory -Path $d -Force | Out-Null }
}

$sharedRules = @'
【厳守制約（Stage 11 並列モジュール先行製造 / gpt-6.3-astra high）】
- 正本設計書：`C:\Inheritance\Docs\PlayerFeedbackOverhaulPlan_Stage11.md` を必ず最初に読むこと。
- **【絶対ロック】現在、裏で Stage 10B（Source\ への69件修正＋8バランス適用＆実機スモーク）が稼働中！**
  - したがって **`Source\`・`Tools\ReviewedContent\`・`Docs\CurrentStatus.md`・`Docs\ContextSummary.md`・`work\staging-mods-175036\`・`work\native-smoke-175036\`・`work\stage10b-hotfix-balance-1219\` へは1バイトも書き込まないこと（読み取り専用のみ）！**
  - 自分の担当フォルダ（下記「出力専用フォルダ」）の中だけに全ファイルを出力すること。
- RimWorld.exe は起動しないこと（実機統合と起動検証は Stage 10B 完了直後のドロップイン統合工程で行う）。
- 技術制約：
  - C# 5 厳守（`/langversion:5`・警告0・`$""` / `?.` / `??` / `nameof` / `=>` / `out var` / タプル禁止）。
  - XML は `System.Xml` のみ（`System.Xml.Linq` 禁止、`DtdProcessing.Prohibit`、`XmlResolver = null`）。
  - 3 DLL 依存方向厳守（`Core`←`World`、`Core`←`Colony`、`World`↔`Colony` 禁止）。
  - `SaveHeader.CurrentSchemaVersion = 9` 厳守（既存セーブ互換破壊ゼロ）。
  - 対象 DLC は Royalty / Ideology / Biotech / Odyssey。非対象DLCの固有名詞・要素は完全除外（0件）。
  - 正準10用語（星墓・鉄樹・炉・白冠・潮環・空標・還元群・継承圏・リラ・継ぎ手・この星の家）厳守・簡体字0・日本語UIは自然な日本語。
- 成果物には必ず：(1) 本番 `Source\` / `Tools\ReviewedContent\` へそのまま配置できるドロップイン `.cs` / `.xml`（＋必要に応じPNG）、(2) 既存クラスへの最小接続手順 `WIRING.md`、(3) 自分のフォルダ内の独立 `build\` で `/langversion:5 /warnaserror+` コンパイル＆実行し PASS（exit 0）を実証した自己完結テストハーネス、を含めること。
'@

function Write-P([string]$name, [string]$body) {
    $p = Join-Path $OutRoot ("prompt-$name.txt")
    $full = $body.Trim() + "`r`n`r`n" + $sharedRules.Trim() + "`r`n"
    [System.IO.File]::WriteAllText($p, $full, (New-Object System.Text.UTF8Encoding($false)))
}

Write-P '11a-worldgen' @'
=== Stage 11 並列モジュール 1/6：シード確定時ワールド自動生成＆気候適性6連続領土・24都市まとまり配置（#1, #2, #4, 3a） ===
出力専用フォルダ：`C:\Inheritance\work\stage11-modules\11a-worldgen\`

設計要件（PlayerFeedbackOverhaulPlan_Stage11.md Stage 11A-1 & 11A-2）：
1. **シード確定時の自動配置（`#1`）**：
   - RimWorld 1.7 の `WorldGenStep`（`WorldGenStepDef` XML + C# `WorldGenStep_InheritanceSphereTerritories : WorldGenStep`）として実装し、ワールド作成画面でシード入力→惑星生成した瞬間に 6国家の連続領土と全24都市（首都6＋都市18）が自動生成済みになること（降下地点選択画面で6国の勢力圏と24都市が見える）。
   - 従来の「開始後にボタンを押してから国を作る」手動ボタンは通常UIから外し、旧セーブ救済・DevMode限定フォールバックとする接続設計を `WIRING.md` に明記。
2. **可住陸地ほぼ全域の6連続領土分割＋気候適性優先（`#2, #4, 3a`）**：
   - 純C#5アルゴリズムモジュール `RimWorld17SeedTerritoryPartitioner.cs`（単体テスト可能）＋ RimWorld 連携 `WorldGenStep_InheritanceSphereTerritories.cs` を作成。
   - 海・極地（通行不能）・山岳通行不能・わずかな国境緩衝帯（約3〜6%程度の辺境無主地）を除く **可住陸地の約90%以上を 6国家の連結した連続領土ブロック（マルチソース重み付きBFS / Voronoi + 連結性保証パス）** へ分割。
   - 気候・地形適性スコアリング（`3a`）：星墓＝寒冷/山岳、鉄樹＝森林、炉＝乾燥/丘陵、白冠＝温帯/高原、潮環＝沿岸/温暖、空標＝草原/高地。
   - **24都市のまとまり配置（`#4`）**：各国の首都1は自国領土ブロックの重心付近、残り都市3も **必ず自国の連続領土ブロック内** に最小離間距離を保って配置（飛び地・他国領内混入＝0件を不変条件として検証！）。
3. **検証**：
   - 現行 `Source\World\` の既存都市・領土データ構造を読み取り専用で照合し、Schema v9 互換でそのままドロップインできる `.cs` と `WorldGenStepDef` XML を作成。
   - 独立単体テスト（擬似惑星グリッド 500〜2,000タイル × 10シード）を `work\stage11-modules\11a-worldgen\build\` で `/langversion:5 /warnaserror+` ビルド＆実行し、(a) 同一シード決定論一致、(b) 可住陸地カバレッジ>=90%、(c) 6国家すべて単一連結成分（飛び地0）、(d) 全24都市が必ず自国領土内に収まる、を全10シードで PASS 実証すること。
'@

Write-P '11a-vanilla-replace' @'
=== Stage 11 並列モジュール 2/6：バニラ旧勢力・Royalty帝国・メカノイド・虫の完全削除＆6国家／還元群全面置換（#3 + 回答1） ===
出力専用フォルダ：`C:\Inheritance\work\stage11-modules\11a-vanilla-replace\`

設計要件（PlayerFeedbackOverhaulPlan_Stage11.md Stage 11A-3）：
1. **バニラ勢力の完全除去＆置換**：
   - 現行 `Source\` および `Tools\ReviewedContent\` / ステージング済みXML（読み取り専用）を調査し、RimWorld 1.7（Base + Royalty + Ideology + Biotech + Odyssey）のバニラ勢力すべてを洗い出す：
     - 部族（TribeCivil / TribeRough / TribeSavage / TribeCannibal / NudistTribe 等）
     - アウトランダー（OutlanderCivil / OutlanderRough）
     - 海賊（Pirate / PirateWaster / PirateYttakin 等）
     - **Royalty 帝国（Empire）** → 削除し、Royalty 官位/爵位/クエスト導線は **6国家の官位体系** へ統合置換
     - **メカノイド（Mechanoid）＆虫（Insect）** → 削除/出現抑止し、古代・地下・襲撃・終盤脅威を **還元群（Reduction Swarm）系** へ全面置換
2. **ドロップイン成果物**：
   - XML Patch パック（`Patch_RemoveVanillaFactionsAndReplaceSwarm.xml` 等、`MayRequire` で Base 0-DLC でも Royalty/Ideology/Biotech/Odyssey 単体・全導入でも `ConfigErrors = 0` になる安全な `PatchOperationConditional` / `PatchOperationFindMod` 構成！）。
   - ワールド生成・インシデント・交易商・来訪者・援軍・襲撃を6国家＋還元群へ統一するための C# 5 ランタイム置換アダプタ（`RimWorld17VanillaFactionReplacementBridge.cs`）および既存コード接続ガイド `WIRING.md`。
   - **重要**：RimWorld 1.7 のコア処理が `Faction.OfMechanoids` / `Faction.OfInsects` / `Faction.OfEmpire` 等の null を踏んで `NullReferenceException` にならない安全な設計（`maxCountAtGameStart=0` / `requiredCountAtGameStart=0` / `hidden=true` + インシデント・サイト・クエスト・メカクラスター・虫湧きの還元群置換、または安全フォールバック）を RimWorld 1.7 実API視点で徹底設計すること！
3. **検証**：
   - 全 XML パッチを `System.Xml`（`DtdProcessing.Prohibit`, `XmlResolver=null`）で検証し、非対象DLC語 0・Base/各DLC組合せの安全条件を純C#5テストハーネスで `work\stage11-modules\11a-vanilla-replace\build\` ビルド＆実行 PASS を実証すること。
'@

Write-P '11a-visuals-icons' @'
=== Stage 11 並列モジュール 3/6：色付き国境＆半透明オーバーレイ・動的塗り替え・都市ランク別アイコンPNG＆直感インスペクタ（#6, #11, 1a, B8） ===
出力専用フォルダ：`C:\Inheritance\work\stage11-modules\11a-visuals-icons\`

設計要件（PlayerFeedbackOverhaulPlan_Stage11.md Stage 11A-4 & 11A-5）：
1. **真っ白領土の完全廃止＆見やすい色付き国境オーバーレイ（`#11`）**：
   - 現行 `Source\World\RimWorld17WorldTerritoryOverlay.cs` と `RimWorld17WorldMapLayerAdapter.cs` を読み取り専用で精査し、なぜ真っ白に見えていたかの原因を特定する。
   - 6国家固有カラー（星墓＝深藍 `#3A5A8C`、鉄樹＝深緑 `#2F6F4E`、炉＝赤銅 `#B85A32`、白冠＝淡金 `#C9B472`、潮環＝青緑 `#2A8C96`、空標＝群青 `#5E5496`、プレイヤー独立領＝暖琥珀 `#D99B26`）で、**「くっきりした国境線（外周エッジ抽出）＋地形が透ける薄い半透明ティント（α 0.14〜0.20）」**＋領土中心の **国名ラベル** を描画する完全な改善版 C# 5 コードを作成。
   - ワールドマップ右下の標準アイコン列（`PlaySettings` 相当の安全フック）へ **「領土表示切替（薄塗り＋国境 / 国境線のみ / OFF）」および「還元群圧力」トグル** を組み込む設計。
2. **動的領土塗り替え（`1a`）**：
   - 都市の占領・解放・委任拠点の建設・プレイヤー都市の位（Tier 1〜5）上昇に応じて、影響半径・支配タイルの所有権が動的に再計算され、メッシュキャッシュがダーティ更新されて国境線がリアルタイムに塗り替わる `RimWorld17DynamicTerritoryPainter.cs` を実装。
3. **都市の位別ワールドマップアイコン（`#6`）＋直感インスペクタ（`B8`）**：
   - 以下のランク別アイコン PNG（128×128 透過PNG、高コントラストで縮小しても一目で識別できるくっきりしたシルエット図形）を PowerShell/`System.Drawing` または純C# PNGエンコーダで実際に生成し、`work\stage11-modules\11a-visuals-icons\Textures\World\Inheritance\` へ保存すること：
     - `CityIcon_Capital.png`（首都：王冠付き大城塞）
     - `CityIcon_Major.png`（主要都市：双塔城壁）
     - `CityIcon_Regional.png`（地方都市：尖塔と屋根）
     - `CityIcon_Frontier.png`（辺境拠点・村：柵と哨戒塔）
     - `CityIcon_Delegated.png`（委任拠点：旗印付き駐屯砦）
     - `CityIcon_PlayerTier1.png`〜`CityIcon_PlayerTier5.png`（プレイヤー都市 Tier1開拓地→Tier5継承都市の5段階進化アイコン）
   - ランクに応じて `ExpandingIcon` を動的に返す `RimWorld17CityRankIconResolver.cs`、および都市クリック時の直感インスペクタ（国名・位・関係値・キャラバン所要日数・名物・祭事/包囲状況＋「キャラバンを送る」「外交を開く」直結ボタン）を実装。
4. **検証**：
   - 生成した全10枚PNGの寸法(128×128)・PNG IHDR・透過確認＋エッジ抽出/動的領土塗り替え/アイコン切替の C# 5 テストハーネスを `work\stage11-modules\11a-visuals-icons\build\` で `/langversion:5 /warnaserror+` ビルド＆実行 PASS を実証すること。
'@

Write-P '11b-affiliation' @'
=== Stage 11 並列モジュール 4/6：Day 1 無位・無所属スタート＆コロニー命名時「庇護下 vs 無所属」選択・領土ルール・独立建国・2aエンド整理（#7, #8, 回答2, 2a） ===
出力専用フォルダ：`C:\Inheritance\work\stage11-modules\11b-affiliation\`

設計要件（PlayerFeedbackOverhaulPlan_Stage11.md Stage 11B-1 & 11B-4）：
1. **「最初から国のトップ」バグの根治（`#7`）**：
   - 現行 `Source\World\RimWorld17SixNationOfficeAndHonorController.cs`・`RimWorld17LiveCampaignController.cs`・`RimWorld17EightScenarioPrologueRuntimeBridge.cs` 等を読み取り専用で精査し、Day 1 から国家トップ／最高位扱いになってしまう原因箇所をすべて特定する。
   - Day 1 初期状態は **全メインシナリオで「無位（Rank 0）・無所属（Affiliation = Independent）・開拓団（PlayerCityTier 1）」** に統一する外科修正案とモデルを作成。
2. **コロニー命名時の「庇護下 vs 無所属」選択ダイアログ（`#8 + 回答2`）**：
   - RimWorld 標準のコロニー名・派閥名確定タイミング（`Dialog_NamePlayerFactionAndSettlement` 完了検知／初回命名直後トリガー）に連動して開く、日本語完全対応の選択ダイアログ `RimWorld17AffiliationChoiceDialog.cs` を実装。
   - 着陸地点の統治国（緩衝帯なら最寄り国）を表示し、プレイヤーが以下を選択可能にする：
     - **選択肢1：『◯◯国の庇護下に入る（領内開拓団）』** → 保護・近い商隊・友好ボーナスを得る代わりに、定期納税／物資要請の義務あり（後から自治交渉・独立宣言も可能）。
     - **選択肢2：『無所属（独立開拓団）として進む』** → 納税・束縛ゼロの完全独立。他国領内に居座る場合は国境摩擦・自治権交渉・独立戦争イベントへ発展し、緩衝帯/辺境なら完全自由サバイバル。後から特定国への加盟や **「独立建国（第7勢力化：自治権購入 or 独立戦争勝利）」** も可能！
3. **領土統治ルール＆2a エンドゲーム整理（`A2, B6, B9, 2a`）**：
   - 庇護納税／無所属摩擦／独立建国・自治権購入の状態機械（Schema v9 既存フィールド互換・新規データは安全既定値）を `RimWorld17TerritoryGovernanceAndIndependenceController.cs` として実装。
   - `2a` エンドゲーム整理：主エンド＝《この星の家》・独立建国・6国連合、帝国削除に伴い星王脱出導線は6国最高位ルートへ置換、通常宇宙船＆Odyssey軌道脱出は「星を去る別エンド」として保持する設計＆XML/C#コードを作成。
4. **検証**：
   - 全状態遷移（Day1無位無所属→命名時庇護選択→納税/独立宣言→独立建国、および無所属貫徹→加盟→昇進、Schema v9 往復）を C# 5 テストハーネスで `work\stage11-modules\11b-affiliation\build\` ビルド＆実行 PASS 実証＋ `WIRING.md` 作成。
'@

Write-P '11b-diplomacy-travel' @'
=== Stage 11 並列モジュール 5/6：無償外交全廃＆対価外交・ワープ全廃＆キャラバン実移動都市訪問・DevMode隔離・NPC動態（#9, #10, A1, A4, A5, B7） ===
出力専用フォルダ：`C:\Inheritance\work\stage11-modules\11b-diplomacy-travel\`

設計要件（PlayerFeedbackOverhaulPlan_Stage11.md Stage 11B-2, 11B-3, 11B-4）：
1. **無償好感度アップの全廃＆対価ベース外交（`#9`）**：
   - 現行 `Source\World\RimWorld17DiplomacyWorldEventController.cs`・`RimWorld17SixNationTreatyController.cs`・`RimWorld17FactionSituationWindow.cs` 等を読み取り専用で全監査し、見返り/実コスト無しで友好度が上がるボタン・メソッドをすべてリストアップする。
   - 対価必須の外交処理 `RimWorld17ReciprocalDiplomacyService.cs` を実装：
     - 実物贈与（自マップのシルバー／特産品／食料／医薬品の実消費 or キャラバン引渡し必須・不足時は明確な理由表示で拒否）
     - 要請クエスト達成・還元群共同防戦・難民受入・捕虜/負傷者返還
     - 見返り付き協定（関税・通行権譲歩、開催費実負担、敵対国との関係悪化トレードオフ）
2. **UI ワープ訪問の全廃＆キャラバン実移動ベースの都市訪問（`#10 + A5`）**：
   - 現行 `Source\World\RimWorld17CityDistrictMapController.cs`・`RimWorld17DistrictEncounterAndHospitalityController.cs` 等を読み取り専用で精査し、UIボタン1発で他都市へ瞬間ワープする全導線を特定。
   - 通常プレイではUIワープを無効化（DevMode限定に隔離）し、**ワールドマップ上でキャラバンが対象都市タイルに実到達したときのキャラバンギズモ「都市（地区）に入る」**（および輸送ポッド／シャトル到達）からのみ入場できる `RimWorld17PhysicalCityVisitGate.cs` を実装。
   - 国別名物・相場差・固有依頼・その国の種族の移住者/職人、および敵対時の門前払い／友好時の割引＆宿泊ボーナスを連動。
3. **全デバッグ即実行ボタンの DevMode 隔離＋段階的目標導線＋NPC 6国動態（`A1, A4, B7`）**：
   - 全コントローラ内の無コスト即完了アクション（祭事・技術交換・緊急空輸・条約等）の DevMode 隔離＆実コスト化リストを作成。
   - Day 1 からの段階的目標ガイド（いまの目標1〜3件を自動生成する `RimWorld17ProgressiveGuidanceDirector.cs`）と、NPC 6国家同士の商隊・国境小競り合い・還元群包囲救援イベント可視化ロジックを実装。
4. **検証**：
   - 無償外交拒否・有償贈与成功・ワープ拒否・キャラバン到着入場成功・敵対門前払い・DevMode切替・目標進行を C# 5 テストハーネスで `work\stage11-modules\11b-diplomacy-travel\build\` ビルド＆実行 PASS 実証＋ `WIRING.md` 作成。
'@

Write-P '11c-ui-redesign' @'
=== Stage 11 並列モジュール 6/6：継承圏 UI 全面刷新（完全日本語化・29ボタン羅列廃止・6大カテゴリ左ナビ階層レイアウト）（#5） ===
出力専用フォルダ：`C:\Inheritance\work\stage11-modules\11c-ui-redesign\`

設計要件（PlayerFeedbackOverhaulPlan_Stage11.md Stage 11C）：
1. **メインタブ日本語化＆英語残留・開発者ラベル根絶（`#5`）**：
   - 現行 `Source\World\RimWorld17MainTabBridge.cs`・`RimWorld17WorldDashboardWindow.cs`・`Source\Colony\RimWorld17DelegatedDashboardWindow.cs` および `MainButtonDef` XML を読み取り専用で精査し、日本語起動時に `Inheritance Sphere` 等の英語や開発者っぽい長いボタン名が露出している箇所を全件特定。
   - 下部メインボタンを **`継承圏`**（EN: `Inheritance`）、ツールチップも自然な日本語へ統一する XML/Keyed パッチを用意。
2. **29ボタン羅列を廃止した「6大カテゴリ左サイドナビ＋右メイン領域」階層UI全面再設計**：
   - 新統合ウィンドウ `RimWorld17InheritanceHubWindow.cs`（および既存26コントローラ群を美しく格納するアダプタ構造）を実装：
     - **左サイドバー（幅 210〜230px、6大カテゴリ＋バッジ通知数）**：
       1. **ホーム**（新規作成の総合サマリー：現在の所属[無所属/庇護国]・自都市の位と次の昇格条件・**いまの目標1〜3件**・最新圏報3行・緊急アラート・主要ショートカット）
       2. **6国と外交・領土**（勢力状況・対価外交・条約・官位・国境動態・独立/加盟）
       3. **自都市と委任・輸送**（都市の位と特典・委任拠点・輸送/キャラバン計画・腐敗予測）
       4. **文化・祭事・遺物・遺伝子**（24祭事・18遺物・308遺伝子＆16ゼノタイプ図鑑・建築ガイド）
       5. **還元群と防衛**（4フェーズ警戒・脅威度・包囲救援・退避奪還）
       6. **年代記・図鑑・目標**（継承圏報アーカイブ・リラの語り・文学図鑑・《この星の家》／独立建国進捗）
     - **右メイン領域**：上部にカテゴリ内サブタブ（3〜5個、折返し・溢れ0）、下部にスクロール可能な整理済みカードUI（`EndScrollView` `finally` 100%徹底）。
     - 開発・検証用ボタンは `Prefs.DevMode` が true のときのみ控えめに表示（通常プレイでは完全非表示）。
     - Wave 20 Track B の多言語長文溢れ知見（`work\codex-astra-wave20\ui-multilingual\824a-MultilingualUiOverflowFixPlan.md` が存在すれば読み取り専用で参照）も反映し、1280×720 の `1.0x / 1.25x / 1.5x` すべてで溢れ0・重なり0を保証！
3. **検証**：
   - 全6カテゴリ×全サブタブの階層ナビ・レイアウト座標・1280×720 3倍率（1.0x/1.25x/1.5x）溢れ0・日本語Keyed網羅・DevMode非表示チェックを行う純C#5テストハーネスを `work\stage11-modules\11c-ui-redesign\build\` で `/langversion:5 /warnaserror+` ビルド＆実行 PASS 実証＋ `WIRING.md` 作成。
'@

$count = (Get-ChildItem -LiteralPath $OutRoot -Filter 'prompt-*.txt' -File).Count
Write-Host "Generated $count Stage 11 parallel module prompts in $OutRoot"
if ($count -ne 6) { throw "Expected 6 prompts, got $count" }
