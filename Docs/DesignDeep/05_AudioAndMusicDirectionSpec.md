# 継承圏の音楽と効果音の設計

Wave 13 · Batch 633a（633b 照合改訂） ｜ 2026-12-19 ｜ 実装用の決定仕様 ｜ 対象は本体および Royalty / Ideology / Biotech / Odyssey

**音で区別するのは、誰の暮らしか、何が近づいたか、操作が届いたかの三つ。** 星墓なら石琴の余韻、還元群なら膜が張る気配、新聞なら一枚の紙が返る音で伝える。危険度、成功、失敗、解放条件は、音を切っても画面と手紙だけで判定できるようにする。

初版は本体の選曲に委ねる任意の楽曲集と、継承圏の確定した出来事に添える短い単発音を分離する。楽曲の強制割り込み、常時再生、個体ごとの常駐音源、音響用セーブ項目はすべて **0**。以下の「現行」「照合」は読解または静的検査の結果。「採用」「新設」と音楽・音量の数値は制作指示であり、収録済み音源の測定値ではない。

## 1. 正本と実装の境界

| 根拠 | 現行の事実 | 実装時の扱い |
|---|---|---|
| [開発基準](../DevelopmentBaseline.md)、[ビルド](../../Build/Build-1.7.ps1) | Steam 1.7.5033 rev1153、WaylithCLR / .NET 10.0、固定 csc.exe、30参照 | 基準版を維持。追加分は C# 5。隔離検査では `/warnaserror+` を明示する。現行ビルドの引数にこの指定はない。参照追加なし |
| [再開要約](../ContextSummary.md)、[現況](../CurrentStatus.md) の Stage 5・6 と手元の Version.txt | 継承圏 0.4.18、schema 9、Steam 1.7.5041 rev1065 | 今回の本体 XML と API の照合対象。基準版の動作証明には使わない |
| [文化別参照表](../../Source/Core/CultureSoundAndEffectRefModel.cs)、[60品目](../../Source/Core/CultureContentCatalogueModel.cs) | `CultureSoundAndEffectRegistry` は候補を持つ。ゲーム資産をロードしない | 制作監査に限定。装備や交易品を選ぶたびに建築音を鳴らさない |
| [通知の解決](../../Source/Core/SoundAndVisualCueMappingModel.cs) | `SoundAndVisualCueMappingModel` は呼び出し側が渡す在庫から ID を選ぶ。Source 内で両モデルを使う再生処理は確認できない | 下記の5用途に限定。追加音は別表で管理する |
| [補完処理](../../Tools/Enrich-StagedContent175037.ps1) 238–256行、生成先の Arsenal 各 XML | 遠距離6品目の verb に `soundCast` を設定する | 発射の責任は既存 verb に残す |
| [配置処理](../../Tools/Stage-Mod175036.ps1)、[配布処理](../../Tools/Build-ReleasePackage175037.ps1) | Mods と Tools/ReviewedContent の調査で独自の SoundDef・SongDef 要素と ogg・wav・mp3・flac は各0件。配置工程は画像を処理し、配布工程は配置済み3モジュールを再帰コピーする | 新しい音源の同梱と検査を明示的に追加する。既存の画像処理で運ばれると仮定しない |

### 1.1 候補表を監査する手順

`Entries` はキーの Ordinal 順。建築24、武器12、衣類12、交易品12で60、これに `INH_Ritual_` 6件と `INH_Event_SwarmOmen`、`INH_Event_SwarmRaidPressure` を加えて **68件**。品目だけを `HasExactItemCoverage` に渡し、欠落・余分・重複を拒否する。儀式は各文化名を付けた PreceptDef 6件、事件は上記の IncidentDef 2件に絞って照合する。`CultureIdeology.xml` の `INH_Ritual_Coalition` と `INH_Ritual_Preservation` は対象外で、接頭辞だけで数えない。音と Fleck の名前集合は分けて `FindMissingReferences` に渡す。同名の DamageDef で Smoke を満たしてはならない。

| 品目の defName | 参照表の音 | 補完後の soundCast | 判断 |
|---|---|---|---|
| INH_Wep_StarmoundEchoGun | Shot_Shotgun | Shot_AssaultRifle | 補完値を維持 |
| INH_Wep_IrontreeBlowgun | Bow_Recurve | Bow_Small | 補完値を維持 |
| INH_Wep_ForgeShotgun | Shot_Shotgun | Shot_Shotgun | 一致 |
| INH_Wep_WhitecrownBow | Bow_Recurve | Bow_Large | 補完値を維持 |
| INH_Wep_TideringWaterJet | Shot_Shotgun | Shot_HeavySMG | 補完値を維持 |
| INH_Wep_SkymarkRifle | Shot_SniperRifle | Shot_SniperRifle | 一致 |

差異4件を既知の対照表として固定し、増減は再審査する。既存のテストは候補表の値を固定している。実際の発射音を変更する場合は補完処理、生成結果、実在検査、聴取記録を同じ変更で更新する。近接6品目は命中の材質判定に任せる。

手元の本体の `Data/Core/Defs/SoundDefs` と `Effects` 配下で、型直下の defName を重複除去すると SoundDef 594、FleckDef 100。候補の異なる名前は音9、Fleck 4で欠落0。儀式の `RitualConclusion_Positive` は Core の Ritual_SoundDefs.xml にあるが、context は MapOnly で、参照表の RequiredDlc は `Ludeon.RimWorld.Ideology`。儀式への適用条件を守り、季節祭や世界画面の代用音にしない。実行時の有効化、パッチ適用後の定義、録音の存在、聴感は別々に検査する。

## 2. 6文化の作曲指示

音色の出典は[採用済みの日本語原文](../../Tools/ReviewedContent/Inheritance.World/Languages/Japanese/Keyed/Stage3_CuratedLore300_JA.xml)。表の番号は `INH_Lore300_Flavor_` の末尾。文化の順序は [CulturalFestivalCalendarModel](../../Source/World/CulturalFestivalCalendarModel.cs) に合わせる。現行の `CultureIndex` は表の英字名と大小文字まで一致する場合だけ受理する。新設の音響窓口では対応する全小文字キーも受け付け、表の英字名に変換してから照合する。表示文から推測しない。

| 番号・文化・出典 | 拍子・毎分拍数・小節数 | 主題の最初の1小節 | 音色と演奏指示 | 短い合図の聴き分け |
|---|---|---|---|---|
| 0 星墓（Starmound）004 | 4/4・72・48 | D4 A4 E4 休 | 夜の石琴。硬い石と木の撥を交互にし、石工の一打は2巡目だけ裏拍へ置く | 石の2打を420 ms離し、残響を最後まで残す |
| 1 鉄樹（Irontree）012 | 6/8・60・80 | D3×2 F3 A3×2 G3 | 深根笛。低い息と木の胴鳴りを重ね、足裏に伝わる拍を中域の倍音でも示す | 息を先に出し、低い2拍を木で受ける |
| 2 炉（Forge）020 | 5/4・90・48 | D4 F4 休 E4 D4 | 金属歌。熱した板が冷める間に第2倍音を15セント下げる。3拍と2拍に分ける | 乾いた短打2回、間を空けて下降する板の響き |
| 3 白冠（Whitecrown）028 | 3/4・72・64 | A4 G4 D4 | 回廊の笛。終止だけ反対側の壁から戻す。原音から310 ms後、12 dB下で1回 | 下行した最後の音だけが遠くで返る |
| 4 潮環（Tidering）038 | 6/8・72・96 | D4 E4 A4 G4×2 E4 | 水琴。水量の違う器を使い、フレーズの間で片方だけ8セント上げ、次の注水で戻す | 3粒の上行音の下で水面が一度揺れる |
| 5 空標（Skymark）045 | 4/4・84・56 | D5 休 A5 E5 | 星笛。第一音と応答の間に空白を作る。高域を細くし、近い息と遠い笛の距離を変える | 一吹き、明確な無音、上の五度から短い返答 |

A4 は440 Hz。6/8では付点四分音符を1拍、表の音符1個を八分音符とする。他は四分音符を1拍かつ1個とする。×2は倍の長さ。6曲とも「小節数 × 小節の拍数 × 60 ÷ 毎分拍数」で **160秒**。導入20秒、主題40秒、生活音を交えた変奏60秒、再現20秒、余韻20秒。区間は編集の目安で、拍の途中に切れ目を作らない。冒頭8秒以内に主楽器を出す。6曲の合計は16分で、最後の2秒に減衰を収める。ループ接続は不要。

**共通の旋律**は D–A–E。継承圏（Inheritance Sphere）の合図として、各曲の再現部に1回だけ置く。リラ・継ぎ手（Lira, the Inheritor）は日記の風と口笛（`INH_Lore300_Lira_038`）でこの3音を受け渡す。声の台詞は入れない。この星の家（Home on This World）の到達音では石琴と深根笛、板と回廊の笛、水琴と星笛の順に各組が D、A、E を1音ずつ担当する。最初の低い D を保続し、最後はその余韻だけを残す。6曲を同時に再生せず、2.4秒の専用音源にまとめる。

### 2.1 選曲と出来事の分離

- 長い6曲は独立した任意の音楽パックに入れる。各1件の `SongDef` を通常枠に登録し、選曲・空白・戦闘への移行は本体に委ねる。特定文化で開始してもその曲の再生を約束しない。季節祭では参加文化に対応する短い合図を選び、消音や競合時は省く。
- 本体の `Data/Core/Defs/Misc/SongDefs/Songs_Gameplay.xml` と `Songs_Tension.xml` を構造の照合先とする。通常枠は昼夜制限を設けず、緊張枠、タイトル、終幕には追加しない。登録用 volume 初期値は0.65。これは定義の係数であり、音源のラウドネス値とは別に試聴調整する。
- 季節祭の短い合図は曲の冒頭を機械的に切らず、表の右端から各1.8秒で作る。条約の印、日記の口笛、到達音も単発の SoundDef。短い旋律には後述の音楽消音条件も適用する。楽曲集を外しても参照切れを起こさない。

## 3. 還元群（Reduction Swarm）の音響

[造形原則](../ArtDirection/ChatGPT_ReductionSwarm_8Units_4Sheets_2x2.md)に沿い、回収が進むほど周囲の細かい音が整っていく印象を作る。材料は薄膜、乾いた鉱片、空気を含んだ水の3層。音源内で広帯域の擦過音が消え、狭い共鳴だけが残る。本体の環境音にはフィルターを掛けない。悲鳴、虫の羽音、粘液音、機械警報、爆発を流用しない。候補表の Explosion_Smoke と Explosion_Bomb は監査対象に留める。

### 3.1 どの値を音に使うか

| 現行の入力 | 値の意味 | 採用する出力 |
|---|---|---|
| [CulturalEventDirectorModel.cs](../../Source/World/CulturalEventDirectorModel.cs) の `CulturalEventTriggerContext.SwarmThreatIndex` | 20以上で兆候、50以上で襲撃圧力が候補。75以上で後者は MajorCrisis | 抽選や予測では無音。事件成功時だけ候補を提出 |
| [司令部](../../Source/World/RimWorld17SwarmCampaignCommandController.cs) の GetCurrentStage() | 脅威値0–249、250–499、500–749、750–1000の4段階。初期120 | 走査成功時の応答を選ぶ。段階上昇だけで襲撃音を出さない |
| [事件の実行](../../Source/World/RimWorld17CulturalIncidentWorker.cs) と [波の管理](../../Source/World/RimWorld17SwarmDoctrineWaveCoordinator.cs) | 自拠点マップ、配置数、CompletedWaves と NextAllowedTick が関係する。配置後にも処理が続く | 後述の成功条件を全て満たした1波につき1件。人数や出現セルの数は使わない |
| [大還元床の相](../../Source/Core/RimWorld17HediffComp_SwarmBossCorePhase.cs) の CalculatePhase | 健康割合は有限の0–1に限定し、範囲外は例外。0.75以上で1、0.50以上で2、0.25以上で3、残りは4。境界値は健康側 | 初版は相による自動再生0。生成直後・回復・読み込みによる誤通知を防ぐ |

[日次処理](../../Source/World/RimWorld17LiveCampaignController.cs)は司令部の第4段階で襲撃の points を少なくとも6001に引き上げる。一方、事件実行側の pressure はキャンペーンの脅威値を0–100に制限して得る。どちらからも個体の出現や勝敗を推定しない。`ExecuteFrontierEscalationSimulation` の脅威加算（最大120、上限1000）と段階上昇の手紙には既存の通知だけを使う。

**走査の4段階**は `Scan1` から `Scan4` まで各600 ms。第1段階は膜の摩擦1回、第2は180 ms遅れの鉱片を足す。第3は0、140、280 msの3打、第4は4打を100 ms間隔で置き、末尾に低い残響を残す。音量を上げず密度で区別する。走査の再使用待ちは既存の5日を尊重し、観測値が100で増分0でも走査記録が確定すれば成功扱いとする。

**自動音は2種**。兆候 `Omen` は900 ms、膜が吸い付くように共鳴が1本に収束する。襲撃 `Wave` は1200 ms、鉱片の二連打を250 ms隔て、膜の低い響きで閉じる。方角や距離を装わない共通の画面音とし、マップ外の個体位置を漏らさない。都市包囲は既存の手紙で知らせ、Wave を流用しない。

### 3.2 8種の標本音

対応は [Formation と ResolveKind](../../Source/World/RimWorld17SwarmEightUnitSpawnerAdapter.cs) および`RimWorld17SwarmCampaignCommandWindow.BuildCodexEntries` が設定する `SwarmEcologyEntry.Code` と `UnlockObservationLevel` に従う。出現数の上限は128、大還元床は編成あたり最大1。代替の PawnKindDef が使われる可能性もあるため、計画中の ID と実在の個体を同一視しない。初版の標本音は図鑑で明示的に試聴したときだけ鳴らす。

| ID・名称 | 対策解放時の観測値 | 音源の長さ | 収録と編集の指定 |
|---|---:|---:|---|
| Glider 滑走体 | 25 | 420 ms | 滑らかな石の上で薄紙を一度滑らせ、末尾を軽く上げる |
| Ingestor 摂取体 | 25 | 680 ms | 細粒が器に落ちる音を短くし、4枚の鉱片が閉じる音へつなぐ |
| MembraneShield 膜盾体 | 50 | 620 ms | 膜を引く音の後、2枚目を80 ms遅らせて重ねる |
| PressureSpitter 圧噴体 | 50 | 740 ms | 先に空気を300 ms絞り、水粒を一度放つ。実射の予告には使わない |
| HardenedShell 硬化殻体 | 75 | 560 ms | 大小の陶板をずらして重ね、乾いた低音を1回 |
| Carrier 担送体 | 75 | 800 ms | 荷が移るように同じ擦過音を長短2回、中央に寄せる |
| NodeCommander 節指揮体 | 100 | 860 ms | 3枚の薄板の共鳴を徐々に同じ周期へそろえる |
| GreatReductionBed 大還元床 | 100 | 1200 ms | 膜と石の低音が広がった後、高い倍音を順に引く |

既存の解放値は**対策の表示条件**。新設する試聴にも同じ条件を採用する。選択行の変更では標本音を出さず、詳細欄に「試聴」「Listen」を設ける。未解放時には必要値を示し、未知 ID や音源欠落時には操作を無効にする。図鑑の閲覧と対策表示は維持する。

## 4. 入力から再生までの契約

```mermaid
flowchart TD
    A[事件や条約の成功地点] --> B[World の入力変換]
    U[画面で確定した操作] --> B
    B --> C{世界と設定は有効か}
    C -->|いいえ| S[追加音を破棄]
    C -->|はい| D[Core の AudioDirector]
    I[本体定義と有効パックの検査] --> F[既存5用途の解決表]
    I --> G[専用音の許可表]
    F --> P[監査記録のみ]
    G --> D
    D --> H{期限と競合の判定}
    H -->|不採用| S
    H -->|採用| J[World の単発再生]
    A --> K[既存の手紙と表示]
    U --> K
    M[任意の楽曲集] --> N[本体の通常選曲]
```

### 4.1 新設する型と依存方向

この節の音響型とそのメソッドは新設する。`AudioCueSpec` は定数表の1行、`AudioDecision` は採用した要求とその行を保持する読み取り専用の Core 型とする。ファイルは原則として型名と同名とする。Core の次の純粋型はゲーム本体を参照しない。World から Core への依存だけで完結し、Colony に再生器を複製しない。

| 配置・型 | 公開契約 | 保証 |
|---|---|---|
| Core / `AudioCueRequest` | 読み取り専用の Kind、CultureIndex、Variant、ScopeId、EventKey、CreatedMs、EarliestMs、ExpiresMs | Kind は専用列挙。文化なしは−1、文化ありは0–5。時刻は long。識別子は内部固定値と整数だけで最大128文字。画面文、共同体名、Pawn 参照を渡さない |
| Core / `AudioCueCatalog` | `TryGet(AudioCueRequest request, out AudioCueSpec spec)` | 既知種別と値域から定数表を引く。Spec は定義名、経路、優先度、長さ、再使用待ち、代替方針を保持。不明値は false |
| Core / `AudioDirector` | `Offer(AudioCueRequest request)`、`TryTake(long nowMs, out AudioDecision decision)`、`Reset()` | 決定に乱数・表示言語・フレーム番号を使わない。出力は1回取り出すと消費。失敗を入力元へ返送しない |
| World / `RimWorld17AudioInventory` | `Build()`、`Invalidate()` | 読み込み完了後に `RimWorld17LiveCampaignController.ActivePacks()`、型別の定義、出所、素材の有効性を検査。検証済み ID と本体オブジェクトの対応を世界ごとに保有 |
| World / `RimWorld17AudioBridge` | `TryOffer`、`Update`、`Clear` | 入力の正規化と時計、現在の世界とマップ、消音、競合を管理。メインスレッド以外からは受け付けない |
| World / `RimWorld17AudioSink` | `TryPlay(AudioDecision decision)` | 選択済みの1件だけを送る。直前にスコープ、消音、実体を再確認。不適合なら破棄し同一操作で再試行しない |
| World / `RimWorld17LiveCampaignController.Audio.cs` | 既存 partial に非保存フィールド1個と `WorldComponentUpdate()` を追加 | 既存コントローラー単位で所有。新規 WorldComponent を保存対象に加えない。既存の ExposeData、日次処理、台帳を変更しない |

現在の世界の `CoreWorldComponent` と `RimWorld17LiveCampaignController.CurrentRuntimeHost` がともに存在し、それぞれの `IsReady` と `IsEnabled` が真で、コントローラーが同じ世界に属する場合だけ受け付ける。初回は在庫と基準状態を作り、過去の通知を走査しない。読み込み中、世界交代、互換性拒否、無効化では保留・既読集合・時刻・本体参照を破棄する。静的イベントへの永続購読は0。更新の停止中も古い世界を静的に保持しない。通常の保存中は発音を止め、保留を捨て、同一世界の既読は維持する。

### 4.2 既存の5用途を壊さない

`ActivePacks()` の文字列を `Royalty`、`Ideology`、`Biotech`、`Odyssey` の完全一致で同名の `CuePack` に変換し、有効なものだけを重複なく渡す。Core は暗黙であり、EnabledPacks に入れると例外になる。現在の `CuePack` に独自パックの値はない。独自素材を Core 由来と偽って登録しない。以下は本体資産を使う**新しい監査用の対応案**。実際に解決した ID でも、右列で既存処理が担当する音を再送しない。

| CueEvent | Sound の代表候補 / Core 代替 | 実行時の担当 |
|---|---|---|
| WeaponFire | Shot_AssaultRifle / Shot_Shotgun | verb。代表値で武器ごとの音を上書きしない |
| ConstructionComplete | Building_Complete / Building_Complete | 本体の完成処理 |
| TreatySigned | LetterArrive_Good / TinyBell | 手紙。専用の印は時間を離して1回 |
| SiegeAlert | LetterArrive_BadUrgent / TinyBell | 本体 `StandardLetters.xml` の `ThreatSmall` の手紙。通知がない場合も音だけで警報を捏造しない |
| SeasonalFestival | LetterArrive_Good / TinyBell | 季節の手紙と専用の短い旋律1回 |

各行の Icon と IconFallback は初期監査用に Core の `UI/Icons/Options/OptionsAudio` を共通使用する。根拠は OptionCategories.xml の texPath。音響設定でのみ表示し、ゲーム中の都市や条約の図柄には置換しない。Sound と Icon は別々に `Resolve` し、`UsedFallback` も別々に記録する。各種別の代替が Core 由来かつ Available であることは構築の必須条件。条件を満たせなければそのモデルを組み立てず、既存表示と本体音を維持する。専用表の結果と混同しない。

在庫は最大10,000件、キーは種別と大文字小文字を区別した ID。ID は1–256文字、ASCII 英数字と `_`、`-`、`.`、区切りの `/` に限定し、空区間、単独の点、二連の点による移動を拒否する。5行の欠落・重複を禁止し、列挙値と並びを維持する。専用表ではさらに既知 ID の完全一致を必須にする。

## 5. 接続点と UI の音

### 5.1 どこで1件を確定するか

| 現行のクラスとメソッド | 新設の呼び出し位置 | EventKey の構成と抑止条件 |
|---|---|---|
| `RimWorld17LiveCampaignController.EvaluateAndFireCulturalEvents`、`RimWorld17CulturalIncidentWorker.TryExecuteWorker` | 呼び出し側で Worker 実行前に波数を控え、成功後の RecordNotice(day) の直後に提出。兆候は該当 ID の成功、襲撃はさらに実行前に `CanStart(Find.TickManager.TicksGame)` が真で、同じ管理器で CompletedWaves が1増え、対象が自拠点、配置数が正のとき | 兆候は `targetMap.uniqueID` と `ev.EventId`、襲撃はマップ ID と完了波数。対象外の事件、手動での Worker 単独実行、失敗戻りでは無音 |
| [季節祭](../../Source/World/RimWorld17SeasonalFestivalRuntimeBridge.cs) の WorldComponentTick | 手紙と ApplyMood の反復を終え lastYear、lastSeason を更新した後だけ | 実年と季節。初回記録、同じ季節、年だけの更新、空の祭典集合、日次の同名事件は無音 |
| [条約](../../Source/World/RimWorld17SixNationTreatyController.cs) の SignTreaty | 正常経路末尾の return msg 直前。HasTreaty が未締結から締結へ変化したことを確かめる | 文化キーと条約種別。文字列の内容や手紙の成否で判定しない。却下・再署名は追加音0 |
| [都市防衛](../../Source/World/RimWorld17CityDefenseAndLiberationController.cs) の TriggerNextCitySiegeAlert | activeSieges.Add 後に危険通知として競合処理にだけ登録 | cityId と startedDay。表示更新、一覧巡回、ロードでは0件 |
| 司令部の ExecuteSensorSweep | SENSOR_SWEEP の AddOperationRecord 完了後に GetCurrentStage() を取得 | キャンペーン日。待機中の早期 return では0件。言語別報告を解析しない |
| 日次処理と同じクラスの TriggerNextLiraSignatureEvent | Worker 成功と IncidentsTriggered 加算の後だけ | 拠点 ID、実行した defName、加算後の IncidentsTriggered。カーソルは失敗時にも進むためキーにしない |
| [到達儀式](../../Source/World/RimWorld17HomeOnThisWorldController.cs) の EnactHomelandCeremonyInternal | 完了記録、憲章3件、記念記録、祝賀の手紙の処理後、true を返す直前 | 世界内で1回。isEarlyDevRun が真なら抑止。既に完了したセーブは無音 |

Worker 内の `OnCulturalIncidentFired` は静的な Action フィールドで、引数に完了波数を含まない。上書きも二重購読もしない。`LastSpawnedSwarmCount` は静的値なので同じ同期呼び出しの直後だけ補助条件として読み、遅延キューには持ち込まない。入れ子実行時は外側と内側の追加音を抑止する。配置処理は内部例外を捕捉してリストを返す場合があるため、件数だけで成功にしない。波の確定後に部隊制御の生成が失敗しても Worker が true を返す場合がある。Wave は配置と波の記録を知らせる音で、部隊の行動開始や手紙の受信は保証しない。音響側から配置、手紙、報酬、再使用待ちを再実行する経路は設けない。

季節祭は2,500ティックごとの確認で暦の `year % 10` を参照し、標準暦は10年 × 4季 × 6文化の240件。各季に6件を処理する。短い旋律は **実年** を使った `((year % 6) * 4 + season) % 6` で選ぶ。季節は春0から冬3。これは暦上の割当で、初回記録や季節の飛び越しを補完再生しない。0年春から順に星墓、鉄樹、炉、白冠、翌春が潮環、翌夏が空標。6季ごとに全文化が1回ずつ巡る。将来の疎な暦では選んだ番号から循環順に探し、参加文化の最初の1件だけを使う。既存の手紙件数と心情効果を変更しない。

```mermaid
sequenceDiagram
    participant L as 日次処理
    participant W as 事件実行
    participant C as 波の管理
    participant A as 音響窓口
    participant S as 本体再生
    L->>C: 実行前の波数を読む
    L->>W: 襲撃を実行
    opt 配置数が正
        W->>C: CommitDeployedWave
    end
    W-->>L: 成否
    alt 成功かつ波数増加と配置を確認
        L->>A: 記録後に1件提出
        A->>A: 既読と期限とマップを照合
        opt 再生可能
            A->>S: 単発音を1回送る
        end
    else 不成立
        L->>L: 追加音を作らず既存処理を続行
    end
```

### 5.2 操作音の担当表

| 操作 | 採用音・長さ | 発音条件と代替 |
|---|---|---|
| [主タブ](../../Source/World/RimWorld17MainTabBridge.cs)の開閉、開始文化切替、地図切替 | 本体の標準音 | WindowUi.ButtonText は既定の sound を true のまま Widgets.ButtonText に渡す。Messages、Window の既存経路を維持。追加0件 |
| [新聞](../../Source/World/RimWorld17SphereGazetteController.cs)の号を選び直す | Paper、120 ms。折り目を指で押さえる音 | RimWorld17SphereGazetteWindow で ButtonInvisible が成立し、selectedIssueIndex 更新前後の号の issueNumber が異なる場合のみ。代替 PageChange |
| 司令部のタブ変更、図鑑の行変更 | Select、80 ms。陶片を布に置く音 | activeTab または selectedCodexIndex が変わった場合のみ。代替 Tick_Low |
| 図鑑の試聴 | 3.2 の標本音 | 独立ボタンの確定1回につき1件。欠落時は無音 |
| 走査、条約 | Scan1–4、Seal 320 ms | 操作直後のボタン音とは時間を分ける。Seal は石の上で筆を止める音。失敗では出さない |
| 取消、資源不足、未解放、重複操作 | 既存の拒否表示と標準音 | エラー音の重ね掛けなし。説明を隠さない |
| ホバー、スクロール、Layout、Repaint、初期選択、プログラムによる選択修正 | 無音 | 再描画から発音を推定しない。キー操作も同じ確定処理を通す |

Paper、Select、試聴は同じ操作の本体確定音と重ねない。標準音を分離できない操作ではこれらの専用音も代替音も抑止する。Scan、Seal は成功した結果の通知として第5.3節の遅延を適用する。`Widgets.ButtonInvisible(rect, false)` の引数をすべての音の消音保証として扱わない。試聴を除く追加操作音には「操作音を減らす」「Reduce interface sounds」を設ける。初期値はオフ。短い旋律用の「出来事の旋律」「Event melodies」は初期値オン。両方とも初版は世界を開いている間の設定として画面に明記し、[設定の保存契約](../../Source/Core/ModSettingsContractModel.cs)を変更しない。

### 5.3 時間、優先順位、停止

時刻は単調増加の実時間をミリ秒に変換する。ティックは出来事の識別にだけ使う。以下は追加音だけの制限。表の開始と失効は入力時刻からの差で、開始以上・失効未満で再生できる。再使用待ちは最後に送った時刻から同種全体に適用する。

| 種別 | 優先度 | 開始 / 失効 ms | 再使用待ち ms | 備考 |
|---|---:|---:|---:|---|
| 包囲 | 100 | 即時 | 0 | 追加再生なし。危険通知の時間帯を確保 |
| Wave | 95 | 700 / 1800 | 8000 | 成功確定からの遅延。手紙音は再送しない |
| Home | 85 | 900 / 3000 | 世界内1回 | 危険と重なれば捨てる |
| Omen | 75 | 700 / 1800 | 12000 | 襲撃確定なら捨てる |
| 標本の試聴 | 65 | 0 / 180 | 1500 | 連打で予約を積まない |
| Scan、Seal | 55 | それぞれ180 / 650、700 / 1400 | 各1000 | 操作結果の確認 |
| Lira、季節祭 | 40 | 900 / 2400 | 共有30000 | 同時刻なら Lira を先にする |
| Paper、Select | 20 | 0 / 120 | 共有100 | 頻繁な操作を間引く |

1. 入力時に現在の世界と対象マップを検査し、世界内の種別・ScopeId・EventKey の一致で重複を落とす。Paper、Select、試聴だけは入力成立ごとの通し番号を含める。第5.1節の成功通知には同節のキーを使う。直近256件の固定長 FIFO とし、波数・祭典の実年と季節・到達済みフラグは別に最後の値を保持する。消音中の出来事を解除後に再提示しない。
2. 保留は32件。優先度の高い順、同点なら作成時刻の早い順、さらに同点なら種別の固定順位（Scan、Seal の順、Lira、季節祭の順、Paper、Select の順）で選ぶ。種別も同じなら EventKey、ScopeId の順に Ordinal 比較する。あふれたら新着を含めた最下位を破棄する。毎フレーム全件ソートせず、固定配列を走査する。
3. 包囲または Wave の入力から2500 msは低い優先度の音を破棄する。包囲時は Wave も抑止し、同時なら手紙を優先する。危険通知の終了時刻は保留配列の外に種別ごとに保持し、入力順にかかわらず既存の保留と新着の双方に適用する。既に始まった単発音は途中で切らない。失効した音を戦闘後に再生しない。
4. 更新1回に送る追加音は最大1件。操作用と演出用は各1声、合計最大2声。送信後は採用したクリップの終了予定まで同じ枠を再使用しない。代替音には代替先の長さを使い、長さが不明なら送らない。Paper と Select は操作用、それ以外は演出用。候補が塞がれている間は期限内だけ保留する。速度変更で再生速度を変えない。
5. ここでの一時停止はゲーム時間の停止を指す。一時停止中も Paper、Select、試聴、Scan、Seal は許可。Wave、Omen、Home、Lira、季節祭は停止開始時に保留を捨て、停止中も受け付けない。包囲と Wave の危険時間は無音時も記録する。マップ切替、対象消滅、設定変更、時計の逆行では該当保留を破棄する。世界画面ではマップ指定の音を出さない。走査や新聞のような画面操作に拠点の位置情報を持ち込まない。
6. `Prefs.VolumeUI` が0なら追加の画面音を新たに送らない。短い旋律（季節祭、Lira、Home）にはさらに `Prefs.VolumeMusic` と出来事の旋律設定、Wave と Omen には `Prefs.VolumeGame` の消音も適用する。「操作音を減らす」は Paper、Select、Seal、Scan を抑止する。本体側の最終音量を二重に乗算しない。実際の経路で対象スライダーの消音が効かない音は出荷対象から外す。

**実装例の期待値**　時刻0 msで季節祭、100 msで Wave、300 msで包囲が確定した場合、季節祭は100 ms、Wave は300 msで破棄する。2800 msまで追加音を抑え、同時刻の新しい新聞選択は許可する。包囲が来なければ Wave は800 ms以上1900 ms未満に1回だけ送れる。どちらでも既存の手紙は残す。

## 6. 音源、配置、定義

### 6.1 納品表

新しい短音は `Inheritance.World/Sounds/Inheritance/` 以下に配置し、拡張子を除いた `Inheritance/区分/名前` を clipPath にする。定義名は `INH_Audio_区分_名前`。下表の空白区切りの名前を各1ファイルに展開する。文化名と標本 ID は第2、3節の英字表記を使う。音源1個に SoundDef 1件、subSounds 1件、AudioGrain_Clip 1件。`subSounds/li` の onCamera を有効にし、SoundDef 直下の maxVoices と maxSimultaneous は各1、ピッチは固定する。

| 区分 | 名前 | 件数 | 合計秒 |
|---|---|---:|---:|
| Festival | Starmound Irontree Forge Whitecrown Tidering Skymark | 6 | 10.80 |
| Specimen | Glider Ingestor MembraneShield PressureSpitter HardenedShell Carrier NodeCommander GreatReductionBed | 8 | 5.88 |
| Swarm | Scan1 Scan2 Scan3 Scan4 Omen Wave | 6 | 4.50 |
| UI | Paper Select Seal | 3 | 0.52 |
| Story | Lira Home | 2 | 3.90 |
| **短音合計** | Lira は1.5秒、Home は2.4秒 | **25** | **25.60** |

別配布の `Inheritance.Music` は `Sounds/Inheritance/Songs/文化名.ogg` と `Defs/SongDefs/INH_CultureSongs.xml` に6曲を置く。定義名は `INH_Song_` と文化名の連結。長短ともに定義からは Sounds と拡張子を除く。例として星墓の短音は `INH_Audio_Festival_Starmound`、パスは `Inheritance/Festival/Starmound`。大文字小文字も一致させる。音楽パックは独立導入とし、既存3モジュールの必須依存にしない。

**制作基準**は48 kHz、24 bit PCM 保管、納品は Ogg Vorbis。短音はモノラル、平均96 kbpsを目標とし、長曲はステレオ、平均160 kbpsを目標とする。長曲は積分値 −21 LUFS ±1、全素材で真のピークは −2 dBTP 以下。短音は短すぎる区間での積分値を合否に使わず、Paper・Select・Scan・Seal −12、季節祭・Lira・Home・標本・Omen −8、Wave −6 dBTP を個別の上限とする。冒頭に2–5 ms、末尾に少なくとも10 msの減衰処理を含める。演出音の頭で操作音を覆わないよう、本体と合わせて調整する。

**容量判断**は平均ビットレートから長曲19,200,000 B、短音307,200 B。圧縮後の音源合計は22 MiBを上限とする。全短音を32 bit浮動小数点に展開した標本部分は4,915,200 B。長曲6件を同条件で一括展開すると368,640,000 Bに達する。独自の長曲先読みと AudioClip の静的保持を禁止する。本体の読み込み方式は実測する。楽曲集有無による同一場面の常駐メモリー増分が64 MiBを超えたら楽曲集の公開を止める。短音は別に判定する。

### 6.2 配置と実行の順序

1. 新設する制作台帳には ID、型、相対パス、制作者、利用条件、原録音の保管先、版、SHA-256、長さ、チャンネル数、測定値を記録する。利用条件が不明な素材は同梱しない。本体の音源は複製せず ID 参照だけにする。
2. 将来の配置工程では、短音と Def を同じ許可表から新規の配置先へ出力する。任意の楽曲集は別の出力先にする。パスの逸脱、リンク、同名異大小、余分な音源、対応 Def 欠落、復号不能を拒否する。配布 ZIP を展開して再度件数とハッシュを比較する。検証用 DLL と録音原本を配布しない。
3. XML は System.Xml のみ。すべての XmlReaderSettings に `DtdProcessing = DtdProcessing.Prohibit`、`XmlResolver = null` を設定する。XmlDocument にも `XmlResolver = null`。新しい定義検査は1文書1,048,576文字まで。既存の CultureSoundAndEffectRefXmlCodec は65,536文字、CueMappingXmlCodec は4,000,000文字の上限を維持する。両方の version 1 と正規形の完全一致を維持する。どちらの XML も Def として配置しない。ハッシュ一致だけで出所を認めない。
4. 実行時は `DefDatabase<SoundDef>.GetNamedSilentFail` と所有元の照合を先に行う。短音の明示クリップは読み込み完了後に1回だけ検査する。フォルダー型の本体音を単一パスで判定しない。ID が存在しても素材を確認できない場合は Available を立てない。本体の手紙音や選曲は横取りしない。
5. 採用した画面音は `PlayOneShotOnCamera` に単発で渡す。将来位置音を導入する場合だけ有効なセルと現在のマップを検証し、`SoundInfo.InMap` と `PlayOneShot` を使う。同じ決定を両経路に渡さない。失敗は種別と ID ごとに世界あたり警告1回、全体32件まで。記録は理由と内部 ID のみで、保存本文や利用者入力を含めない。

## 7. リスクと復旧

| リスク | 観測する兆候 | 対処と復旧単位 |
|---|---|---|
| 警報と旋律の競合 | 襲撃直後に祝賀音が続く | 同じ更新の危険入力を先に評価し、保留中の旋律を削除。次回の祭典から再開 |
| UI の多重入力 | 同じ号を開いても連続音が出る | 入力成立と変更前後の ID を同時に検査。経路が不明なら該当操作の追加音を停止 |
| 版差、他の追加要素による定義の置換 | 所有元、型、素材が不一致 | 当該行を無効化。Core 代替を許すのは Paper と Select だけ。標本、事件、旋律は無音 |
| 保存状態や乱数への干渉 | 同じ入力列で翌日の事件、資源、都市状態が変わる | 音響側で乱数を引かない。本体再生まで含め差異が出れば送信を停止し、既存表示で続行 |
| セーブ復元直後の再通知 | 過去の到達・条約・波が鳴る | 初期化で履歴を再提出しない。世界ごとの所有と成功地点の呼び出しを再検査 |
| 容量超過、欠落音源 | 起動時の読込エラー、メモリー増加 | 破損した Def と素材を必ず組で除外して再生成。読み込み前の不良は再生時の例外処理で救済できない |
| 消音や難聴で情報が失われる | 音を切ると操作結果や脅威を区別できない | 日英の手紙、文字、段階番号、選択枠を常に残す。方向、音高、色だけに意味を持たせない |

全体の切り戻しは、追加の送信を止め、旧版の World と対になる配布物に戻し、任意の楽曲集を外す。音響専用の保存項目、Thing、Hediff、進行条件を追加しない。セーブの直接編集は不要とする設計であり、実際の旧版復帰は複製セーブで検証してから案内する。

## 8. 検証計画と出荷判定

### 8.1 初版（633a）の読み取りと独立検査

- 16入力を Tools/Workflow の preflight で照合した。固定 csc.exe の `/langversion:5 /warnaserror+` で純粋モデルと [Batch192](../../Tests/Batch192/SoundAndVisualCueMappingModelTests.cs) を隔離コンパイルし、5,687件成功、失敗0。60品目の完全一致、68候補と本体 XML の型別照合は別の検査で実施した。[参照表テスト](../../Tests/PureTests/CultureSoundAndEffectRefTests.cs)は期待値の確認に使用した。
- 1.7.5041 の30参照で WorldComponentUpdate、SoundDef と SongDef の検索、画面・位置の単発再生呼び出し、3種の音量取得、時刻、素材検索の型を独立コンパイルで確認した。ゲームのコードは実行していない。型の確認だけでは素材の探索結果、音量経路、音の重なりを証明できない。
- 独立計算で標準暦の120季を通し、選択は各文化20回。各曲160秒、短音25件で25.60秒、非圧縮時の短音標本4,915,200 Bを確認した。音源の実測値ではない。
- 今回の作業記録は `work/codex-astra-mega-wave13/633a-audio/`。製品の変更、楽曲制作、起動、聴取、旧セーブ移行、配布物の合否判定は今回の範囲外。

### 8.2 実装後の受け入れ試験

| ID | 入力と試験操作 | 採用条件 |
|---|---|---|
| A01 | 候補表を60品目、6儀式、2事件に分け、欠落、重複、別型の同名、大小文字違いを投入 | 正常68件。変異を全件検出。発射音は第1節の一致2・差異4を再現 |
| A02 | 4種の有効組合せ16通り × 出所5種 × 在庫3状態 × 5用途 × 2種別 | 2,400判定で利用可能かつ有効な主候補だけを選ぶ。代替欠落、Core の明示指定、重複は構築時に拒否 |
| A03 | 2種類の既存 XML に DTD、外部参照、ダイジェスト不一致、余分な属性、上限超過を投入 | すべて拒否。正規形は往復一致。ダイジェストを再計算した妥当な変更は CueMappingXmlCodec が受理するため、採用時は別途台帳と比較する。固定参照表は Write() の出力と1文字でも異なれば拒否する。新規定義では区分と名前の組合せも照合 |
| A04 | 0–29年の120季、初期化、同季再確認、年だけの更新、参加文化欠落 | 純粋な選択は各文化20回。初回が0年春なら初回0件、残る119季の候補は星墓19件、他各20件。各季の再生は最大1件。10年境界でも実年で循環。手紙と心情の処理数は不変 |
| A05 | 脅威値0、249、250、499、500、749、750、1000と健康割合0、0.25、0.50、0.75、1 | 段階は順に1、1、2、2、3、3、4、4。相は4、3、2、1、1。段階変化単独の襲撃音0 |
| A06 | 配置0、1、128、上限超過、波数不変、失敗戻り、同じ波の再提出、マップ転換 | 成功確定の1波だけ1件。失敗と重複は0。配置数や報酬に差異0 |
| A07 | 日英で新聞、司令部、図鑑、条約、儀式を操作。各操作の後に100回再描画。観測値は各解放値の直前と同値 | 確定操作ごとに最大1件。再描画で0。未解放試聴0。消音でも全情報が読める |
| A08 | 同時に包囲・Wave・季節祭・到達を提出。入力順を全24通り変更。さらに1更新に1,000件、期限の前後1 msと同値、一時停止と速度変更 | 包囲優先で追加0。通常時は保留32以内、追加2声以内。期限同値は破棄。同時4件は全順序で同じ結果 |
| A09 | 楽曲集の有無、UI・ゲーム・音楽の各0と通常値、ヘッドホン、モノラル、低音量で比較 | 各消音条件を厳守。6文化を無作為順に各2回聴き、事前に見本を聴いた3人が各10/12以上識別。兆候と襲撃の取り違え0 |
| A10 | 基準版と検査対象版を分け、本体のみと4種併用、日英、旧セーブ複製で有効・無効を比較 | 同一ティックの schema 9 の既存フィールド差分0。旧通知の再生0。再読込後の新規事件だけ発音。原本は保全 |
| A11 | 25短音と6曲の復号、ZIP再展開、30分の通常操作、128個体時の負荷を測定 | 欠落・重複・読込エラー0。第6節の容量内。定常待機時の追加割り当て0 B/更新、音響判定の99パーセンタイル0.5 ms以下。本体の復号時間は別記 |

**実装順**は、純粋な判定と試験、再生を伴わない接続確認、短音25件、任意の楽曲集6件とする。A01–08 を先に満たし、A09–11 は既存の実機検証手順で別途記録する。版、パック、言語、入力列、原ログ、失敗と再試験、測定値を残す。短音と楽曲集の出荷判定を分け、未確認の経路は有効にしない。
