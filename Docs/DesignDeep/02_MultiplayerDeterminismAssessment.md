# 継承圏のマルチプレイ互換性と決定論の評価

Wave 13 / Batch 630a・630b 照合改訂　設計決定 2026-12-19　製品 0.4.18　Core schema 9

## 1. 採用判断

**現行版の同期プレイは非対応と判定する。** 同じ保存を二台に配っても、片側で施設画面を表示するだけで保存対象が増え得る。さらに、描画更新に結び付いた決済、表示中の地図を使う定期記事、操作時の抽選と原因 ID がある。通信を足すだけでは解消しない。製品への差分適用、互換版の配布、実機合格は本評価に含めない。

初版は **一つのプレイヤー勢力、同一世界、全地図共通の同期時計、ホストが準備した保存から参加** に限定する。全員が同じ確定命令を同じ順で一度実行する。各自の新規世界生成、地図ごとの独立進行、途中での設定変更、異なる言語の同時参加、管理用の強制進行は閉じる。単機は現行動作を維持する。対応外構成で同期を要求された場合は開始前に理由を返す。黙って各端末の単機処理に切り替えない。

| 評価指標 | 意味 |
|---|---|
| 6 群の P0、3 群の P1 | §8 の未解消リスク。P0 が 1 群でも残る構成は同期を有効にしない |
| 11 / 1 / 6 | 直接の RNG 参照 / 無作為な向き / GUID 生成の出現箇所。実際の呼出しは分岐で変わる |
| 5 件から 0 件 | 施設の読み取り試験で追加されたレコードの合計。後者は未適用案 |
| 580 回中の順序差 0 | スケジューラ単体で 120,000 ティック、途中復元 50 回。ゲーム内の副作用は試験外 |
| 0 セッション | 本バッチの実機マルチプレイ実績。外部同期基盤の対応版と API は未検証 |

### 基準と証拠の範囲

- 指定開発基準は Steam 1.7.5033 rev1153、WaylithCLR / .NET 10.0、[Build-1.7.ps1](../../Build/Build-1.7.ps1) の固定コンパイラと 30 参照。Core のみを共通参照とし World と Colony を相互参照させない。追加コードは C# 5、検証時は `/langversion:5 /warnaserror+`。既存ビルドに後者の指定はない。
- [ContextSummary](../ContextSummary.md) と [CurrentStatus](../CurrentStatus.md) の Stage 5 は Steam 1.7.5041 rev1065。4 DLC の 8 開始と Base の星墓 1 件、計 18 起動。同一ティックの継承圏データは各 61 件、比較行は 2,440–2,515 行で差分 0 という既存の単機記録。版を混在させず、同時入力、片側だけの描画、再読込の翌ティックを別に試す。
- 不変の原則は [Core 共通契約 §1–2](../CoreArchitecture.md) に従う。恒久 ID、所有者の一意性、実物と抽象の二重更新禁止、同一原因の再適用防止、元個体の保持、未導入モジュールの分離を維持する。保存欄の現行値は [CoreWorldComponent.cs](../../Source/Core/CoreWorldComponent.cs) と [ModuleLifecycle.cs](../../Source/Core/ModuleLifecycle.cs) を優先する。
- DLC のビットは `RimWorld17LiveCampaignController.EvaluateAndFireCulturalEvents` と同じ Royalty = 1、Ideology = 2、Biotech = 4、Odyssey = 8。Base = 0、全有効 = 15。DLC の有無と各モジュールの有無は独立して照合する。

### 調査を再現する単位

`Source/Core`、`Source/World`、`Source/Colony` 直下の `*.cs` を対象とした。並行作業中のため作業ツリーの内容で固定した。初回 454 本から追加 10 本を含む第 2 回 464 本へ更新。初回の 454 本は第 2 回照合時に内容変更なし。第 2 回の相対パス、バイト長、SHA-256 の配列を空白なし JSON にした SHA-256 は `9493cfc8c1ca3e79dd19e8d907e1154234b010e57cd0ebf7ab01b64d4f3af94b`。以下はソース上の一致箇所の集計で、コメント等を除く構文解析や到達性の証明ではない。

| 対象 | ファイル | WorldComponent / MapComponent | WorldComponentTick 上書き | Window 系 | ButtonText | Scribe | Rand | Rot4 | GUID | CurrentMap | 生成配置系 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Core | 151 | 4 / 0 | 1 | 4 | 15 | 227 | 0 | 0 | 1 | 0 | 0 |
| World | 211 | 42 / 0 | 14 | 30 | 207 | 472 | 5 | 1 | 0 | 9 | 35 |
| Colony | 102 | 9 / 4 | 3 | 12 | 77 | 81 | 6 | 0 | 5 | 7 | 3 |
| 計 | 464 | 55 / 4 | 18 | 46 | 299 | 780 | 11 | 1 | 6 | 16 | 38 |

型は直接継承宣言、Window 系は Window と MainTabWindow。呼出しは `Widgets.ButtonText(`、`Scribe_*.Look`、`Rand.Range` と `Rand.Value`、`Rot4.Random`、`Guid.NewGuid(`、`Find.CurrentMap` を出現ごとに集計した。生成配置系は `PawnGenerator.GeneratePawn`、`DropPodUtility.DropThingsNear`、`GenPlace.TryPlaceThing`、`RCellFinder.TryFindRandomPawnEntryCell`、`CellFinder.TryFindRandomEdgeCellWith`、`CellFinder.RandomClosewalkCellNear` の 6 種。38 件は内部抽選の監査候補である。単語 `Multiplayer`、`SyncMethod`、`RegisterSyncMethod`、`SyncWorker`、`SyncField` の一致は計 0。外部パッチの存否はこの検索の対象外。

## 2. 現在の進行経路と分岐点

```mermaid
flowchart TD
    WU[WorldComponentUpdate] --> C[CheckCompatibilityAfterLoad]
    GU[CompatibilityGuard.GameComponentUpdate] --> C
    C --> I[Initialize と復旧]
    I --> B[六国家のみ World 復元、続いて RestoreModules]
    B --> R{IsReady}
    R -->|成立| L[WorldStateComponent.Tick]
    L --> M[UpdateModules と ColonyService.Tick]
    R -->|不整合| X[停止とメニュー復帰]
    WT[WorldComponentTick] --> H[RimWorld17InheritanceRuntimeHost]
    H --> S[RuntimeTickSchedulerEngine]
    S --> D[日次と文化イベント]
    WT --> V[LiveCampaign と個別 Controller]
    V --> D
    UI[各端末の描画と操作] -->|現行の直接呼出し| V
    UI -->|現行の直接呼出し| M
    UI -->|照会中の追加| F[実績と施設の保存リスト]
    D --> N[地図上の生成と勢力関係]
    M --> N
```

| 現行クラスと入口 | 確認した動作 | 同期化するときの契約 |
|---|---|---|
| `SaveHeader.EnsureInitialized`、`CoreWorldComponent.FinalizeInit` | 未読込で scope が空なら GUID を作る。新規は初期化、読込時の台帳公開は相互参照の完了を待つ | 同一の初期保存を配布。参加端末で scope の再生成を禁止 |
| `CoreWorldComponent.CheckCompatibilityAfterLoad`、`CompatibilityGuard` | World と Game の Update 双方が入口。vanilla は `worldValidated` が初めから真で、World の Bootstrap は通らない。長い処理の待機中やプレイ場面外では戻る。準備後も呼ぶたびに World、各モジュールの順で更新 | 初期化と進行を分離。全員の復元完了までゲーム時計を止める。描画の頻度に進行を依存させない |
| `WorldMod` からの `CoreWorldComponent.RegisterWorldBootstrap`と `WorldStateComponent.Tick` | 新規モードは設定と起動オプションに依存。六国家では未適用の占領がなく、全都市が未精算かつ時刻が 60,000 で割り切れる時に収入処理 | 59,999 から 60,001 まで描画更新がなければ境界を見落とせる。各論理ティックで既存の判定式を一度だけ評価。占領保留時の収入を勝手に前倒ししない |
| `ModuleLifecycle.cs`、`ColonyMod`、`ColonyService.Tick` | 復元・保存は owner の Ordinal 順、更新は登録順。期限到来の抽象便、実物便、委任帰還、維持費の順。補給と競合する到着は保留 | 更新も owner 順に固定。既存の段階順と保留の規則を保持。同着時は確定済みの輸送 ID、なければ一意な cause 順 |
| `RimWorld17LiveCampaignController.WorldComponentTick` | 初回にフラグを立てて自動開始を一度試す。Core 未準備のまま試すと再試行を逃し得る。有効時の内容更新は絶対時刻の 2,500 刻み。都市同期は別の `planetCitiesSynced` で制御し、有効化時や有効な状態での再呼出しでも実行 | Core 準備と全員の合意後に開始判定を一度実行。生成済み都市を ID で照合。手動開始と競合させない |
| `RimWorld17InheritanceRuntimeHost.WorldComponentTick` | 有効時かつ Scribe 非動作時に Scheduler を進める。旧来の World 台帳とは別の Campaign と Director を保持 | Campaign と旧台帳を別々に比較。二系統の進行を合算しない。外側の制御で同一ティックの二重呼出しを防ぐ |
| `RimWorld17SphereGazetteController`、`RimWorld17IntrigueAndBetrayalController`、`RimWorld17DelegatedRosterAndCrisisController` | 独自の時計、採番、履歴を持つ。Scheduler を止めても各入口が残る | 個別 Tick を登録台帳に載せる。統括処理へ移した入口は元の自動呼出しを同期時だけ抑止 |
| `RimWorld17ColonySpoilageForecastBridge.MapComponentTick` | 読込時は lastTick を保持するが、復元後の初回 Tick は通常の 2,500 間隔を待たず `lastTick = now` の後に Capture を試す | 予測キャッシュの再計算と保存時刻の進行を分離。再参加端末だけが翌ティックで lastTick を進めない |

### 既存スケジューラの正確な意味

[RuntimeTickSchedulerContract.cs](../../Source/Core/RuntimeTickSchedulerContract.cs) は最も早い期限を選び、同時なら列挙値の小さい順。各回の上限は [LiveCampaignController](../../Source/World/RimWorld17LiveCampaignController.cs) の生成時に 5。期限の起点は有効化時刻で、絶対時刻の剰余を使う旧収入処理とは異なる。

| 同着順 | 系統 | 間隔 | 現行の BindLiveHandlers |
|---:|---|---:|---|
| 0 | WorldDaily | 60,000 | 1 日進行、内容更新、外交・年代記・防衛への通知、カウンタ更新 |
| 1 | AiUpdate | 2,500 | LastHeartbeatTick を更新 |
| 2 | CulturalEvent | 60,000 | EvaluateAndFireCulturalEvents で通知枠、Director、Incident を処理 |
| 3 | SwarmPressure | 2,500 | LastHeartbeatTick を更新 |
| 4 | DelegatedLife | 250 | LastHeartbeatTick を更新。Colony の維持費処理は別経路 |

起点 0、全 5 系統を登録して連続実行した場合、最初の 60,000 で 1 + 24 + 1 + 24 + 240 = **290 回**。0 から一度に 60,000 を渡すと初回 5 回、同じ時刻をもう一度渡すとさらに 5 回進む。追い付きの全 58 回を片側の描画で消化してはならない。通常は連続ティックのみ受理し、飛び越しは欠落命令を含む共通地点から復元する。

ハンドラが例外を外へ出すとその系統のカーソルは止まり、他系統は進める。日次側には例外を内部で捕捉して戻る箇所もあり、その場合は成功同様にカーソルが進む。同期時は個別の失敗を固定エラー番号で記録し、次の副作用に入る前に全体を停止する。Host の `IsFaulted` は `LoadError` の有無だけを示す。`RuntimeTickSchedulerEngine.Tick` は例外を記録して同じ呼出し内の選択を続けるため、戻った後の `GetFault` 5 件の検査では遅い。同期時は各通知の失敗を呼出し元へ伝え、最初の失敗で Scheduler のループを抜け、後続の個別 Tick も実行しない。部分適用後の `Resume` は禁止する。

## 3. 実装する同期境界

### 3.1 組み込み位置

次表は新設する型。外部同期基盤の具体的なメソッド名は仮定しない。既存 3 DLL に外部 DLL の型を公開しない。任意導入の接続 DLL だけが外部の同期命令登録、参加者識別、共通時計、停止、保存配布を扱う。最初は全地図の共通時計を提供できる組合せだけを許可する。

| 配置と新設型 | 入力と戻り値 | 必須の検査 |
|---|---|---|
| Core / `ISphereSyncPort` | `Submit(byte[] intent)`、`Stop(int reason)`。確定通知は `Accept(byte[] frame)` | UI から Submit のみ。送信者を接続層が認定し、確定列の受信側だけが Accept を呼べる |
| 接続 DLL / `SphereMultiplayerAdapter` | 参加者リスト、開始時の設定、順序付きフレーム | 認定済みホストが一括確定。外部基盤が順序を確定する場合はその順を採用し、独自の再送で二重実行しない |
| Core / `SphereSessionManifest` | 版と設定の正規バイト列、初期保存のハッシュ | 全員が一致するまで進行不可。欠落した必須機能、未知の版、同じ ID の重複は拒否 |
| Core / `SphereTickDriver` | `ApplyTick(long tick, byte[] frame)` | スレッドはゲーム本体の実行スレッドに限定。未準備、保存中、再入、欠番、確定前の入力を拒否 |
| Core / `SphereCommandRegistry` | opcode と所有モジュール、読取・検査・適用の各処理 | 二重登録を拒否。World と Colony は自分の処理だけ登録。未導入の型を復号しない |
| Core / `SphereDrawV1` | scope、seed、用途、イベント ID、抽選項目、上限 | §4 の入力だけで決まる抽選。UI に結果の決定権を渡さない |
| World / `WorldSyncCommands`、Colony / `ColonySyncCommands` | 正規 ID と期待状態を受け、結果番号と確定証 ID を返す | 各サービスの検査、所有権、排他、既存の再開処理を経由する |
| Core / `SphereCheckpoint` | tick、確定列の末尾、各領域のハッシュ、保存本体の識別子 | 通信側の再参加用記録。schema 9 に欄を増やさない。状態を照会しても永続値を変えない |

**開始時に固定する値** は本体版と rev、実行環境、接続 DLL と同期基盤の版、ロード順を含む packageId と DLL の SHA-256、Defs と翻訳の内容、DLC マスク、他種族対応の有効値、worldMode、scope、世界 seed と persistentRandomValue、開始経路、全地図 ID、実効設定、言語とカルチャ、命令表・抽選規則の版。World の enableForNewWorld、Colony の physical / custody / maintenance / delegated の設定と起動オプションによる上書きも含む。同期中は設定画面からの変更を次の開始まで保留。単機の検証用起動オプションを受け付けない。

### 3.2 一つの操作が確定するまで

```mermaid
sequenceDiagram
    participant U as 操作者の画面
    participant A as 接続層
    participant H as ホストの順序確定
    participant P as 全端末の実行層
    participant S as 既存サービス
    U->>A: 対象IDと期待状態と希望操作
    A->>H: 認定済み参加者と入力番号
    H->>H: 重複照合と適用tickの確定
    H->>P: 同じ確定列を全員に配布
    P->>P: scopeと順序と所有と現在値を検査
    alt 有効な初回操作
        P->>S: 対象を再解決して一度適用
        S-->>P: 結果番号と確定証
    else 重複または競合
        P->>P: 既存結果の返却または競合拒否
    end
    P->>H: 末尾番号と状態ハッシュ
    H-->>U: 確定後に表示を更新
```

1. ホストは開始ごとに新しい 16 バイトのセッション ID を一度だけ確定して配布する。参加者番号は非負の Int32 でセッション内再利用なし。各参加者の入力番号は 1 始まりの正の Int64。再送では同じ番号と同じ内容を使う。ホストもこの入口を通す。
2. 命令本体は版と opcode 各 16 ビット、scope 32 桁の小文字 ASCII、セッション ID、参加者番号、入力番号、対象別の期待値、パラメータ。すべての多バイト値はリトルエンディアン。可変長値は 32 ビット符号付きバイト長と厳密な UTF-8。省略可能値だけ長さ −1 が null、0 は空。ID は最大 256 バイト、配列は最大 256 要素、1 命令は 64 KiB 以下。重複 ID、範囲外、末尾余剰、無効な文字列は復号前後で拒否。値を表示用文字列から戻さない。
3. ホストは締め切った入力を次の未確定ティックへ割り当てる。自前で順序を決める場合は同じ tick 内で参加者番号、入力番号の昇順。全体通番を 1 から付け、空の tick にも確定印を付ける。受信時刻で各端末が並べ直さない。欠番は保留、停止中は全員が再開するまで未確定のまま。取消可能なのは採番前の画面入力だけ。採番後は番号を飛ばさず同一内容を再送する。
4. キーはセッション ID、参加者番号、入力番号。内容ハッシュには版、scope、opcode、期待値、パラメータを含める。同じキーと内容なら記録が残る限り前の結果を返し、記録内の内容違いは通信違反で停止。参加者ごとに連続受理番号を保持し、末尾以下で結果が残っていない番号は内容にかかわらず期限切れとする。結果は直近 1,024 件まで保持し、復元時は空から始める。次番号が飛べば先行分を待つ。業務上の拒否も一度確定し、再試行には新番号を要求する。
5. 各端末で実行直前に再検査。対象消失、消費可能量不足、改訂違いは副作用なしの固定結果とする。最初の命令で残高が変われば次の命令は更新後の残高で判定する。重複判定より前に `CoreLedger.NewOperationId` を呼ぶと nextSequence と台帳を消費するので禁止。抽象予約は `PrepareReservation`、`BeginApplying`、`Commit` の既存契約に従う。拒否時に適用中の実物を機械的に Abort しない。
6. 既存の原因文字列には従来の接頭辞と、確定キーと scope の長さ付き表現から得た SHA-256 の先頭 16 バイトを小文字 32 桁で使う。損失の ActionCause は接頭辞なし。既存の原因を改名しない。異なる要求と衝突したら停止する。再開は記録済みの cause、transferId、食料引落しの `RationDebitSnapshot.Id` を使い、新しい原因で同じ荷を作らない。

### 3.3 毎ティックの順序

同期モード専用に次の実行順を固定する。元の入口と二重に進めない。各コンポーネントを一括して反射呼出しせず、対象ごとに現在の本体処理を一つのメソッドに抜き出す。

1. 復元完了、Scribe 非動作、前回末尾、全地図の準備を照合。初回は保存済みの末尾を基準にする。前回と同じ tick かつ同じフレームなら処理済みとして戻る。内容違い、巻き戻り、欠落は停止。
2. 確定命令を通番順に適用。手動の祭典がその日の通知枠を使った場合は、その後の自動処理が再検査する。
3. 旧 World の収入、Core 登録モジュールの順に進行。続いて有効な RuntimeHost の Scheduler を一度進める。日次内部と文化イベント内部の `UpdateReviewedContent` は通知枠、lastBridgeDay、同日の対象 ID で多重効果を防ぐ。
4. `WorldComponentTick` 上書き 18 本のうち、既処理の Host を除く 17 本を Core、World、Colony の順、各モジュール内は完全型名 Ordinal 順で実行する。全導入時の内訳とする。未導入の処理は登録しない。LiveCampaign の開始判定は初期化時に分離する。Map は uniqueID 昇順、同一 Map 内は完全型名順。MapComponent 4 型のうち `MapComponentTick` 上書きは `RimWorld17ColonySpoilageForecastBridge`、`RimWorld17MapComp_CityLandmarkBonus`、`RimWorld17MapComp_HospitalityDistrictTracker` の 3 本。`RimWorld17ColonyMapHost.Capture` は照会であり定期実行に加えない。本体側の標準処理との相対位置を接続層で固定できない構成は対象外。
5. 予約、物資、所有、生成結果、エラーを検査し、通番と tick を同時確定。保存、再参加、比較はその後だけ許す。フレーム時間や端末別の実測負荷で順序・頻度を変更しない。

## 4. 抽選（RNG）と候補順

### 4.1 直接参照の全経路

| 現行経路 | 字面 / 1 回の直接抽選 | 判定と移行 |
|---|---|---|
| [IntrigueAndBetrayalController](../../Source/World/RimWorld17IntrigueAndBetrayalController.cs) の PickTargetNation、TriggerNewSuspicionCase | 5 / 成立時 4 | 2,500 刻み、10 日以上経過で自動判定。進行中 2 件未満で自動生成、全体上限 3。対象は未使用国、空なら全候補から 1 回、行為 5 種、兆候 3 種、真偽は現行 0.35 以上。nextCaseSerial 由来の案件 ID に 4 つの別項目を結ぶ |
| [DelegatedRosterAndCrisisController](../../Source/Colony/RimWorld17DelegatedRosterAndCrisisController.cs) の EvaluatePeriodicCrisis | 2 / 0 または 2 | 初回基準設定後 420,000 刻み。休止中と危機中の地点を除外。候補なしなら抽選なし。地点と種類 3 種を nextCrisisSeq 由来の ID で別々に選ぶ |
| 同 TriggerTestCrisis | 3 / 2 | 通常候補と全地点への代替は排他的。手動試験ボタンと受信側 opcode を同期時は閉じる |
| 同 ResolveCrisisOptionA | 1 / 0 または 1 | 対象を再検索し、有効な場合だけ判定。成功率は 45 + 15 × 入植者の合計 + 5 × 動物の合計 を 45–95 に制限。既存の float による「以下」の判定を v1 では Int32 の「未満」に変更 |
| [SwarmEightUnitSpawnerAdapter](../../Source/World/RimWorld17SwarmEightUnitSpawnerAdapter.cs) の Spawn | Rot4 1 / 徒歩で生成できた個体ごと | 徒歩の侵入セル探索、半径 0–24 のセル列、Pawn 生成、向き、ポッド分岐を一連の同期処理とする。上限 128 体。生成途中の失敗で再度全隊を生成しない |

### 4.2 v1 抽選仕様（Int32）

保存済みの出来事や [CulturalEventDirectorModel](../../Source/World/CulturalEventDirectorModel.cs) の既存 `roll-v1`、[WorldPlanner](../../Source/World/WorldPlan.cs) の `world-plan-1` を再抽選しない。後者の tile 整列と距離同点時の tile 順を保持する。新方式は同期セッションの未決定の選択だけに適用する。単機の将来結果と同じになる保証はない。

- 順序固定の 6 文字列は `inh-mp-v1`、saveScopeId、保存済みの世界 seed、用途、イベント ID、抽選項目。各文字列に UTF-8 バイト長を Int32 little endian で前置する。末尾に上限 n と再試行番号 0–63 を Int32 で足す。SHA-256 の先頭 4 バイトを符号なし little endian の u とする。
- 1 ≦ n ≦ 2,147,483,647。64 ビットで L = floor(2³² / n) × n とし、u が L 未満なら u mod n、他は再試行番号だけ進める。64 回すべて棄却なら全体停止。時刻、言語、描画頻度、接続者、再送番号は種に加えない。
- 用途 `intrigue` の項目は `nation`、`act`、`sign`、`truth`。真は n = 10,000 の値が 3,500 以上。用途 `crisis` の項目は `site` と `type`。用途 `crisis.a` の `success` は n = 10,000 で値が成功率 × 100 未満。再試行しても同じ危機の結果は変えない。国は `NationId` で使用中の国を除いて `CultureKey`、地点は siteId の Ordinal 順。候補の長さを n とし、行為は n = 5、兆候と危機種別は n = 3。自動生成では次の連番から `INT-{0:000}` または `CRISIS_{0}` を InvariantCulture で仮決定し、生成確定時だけ一度増分する。空候補と代替は上表に従う。除外集合、整列後の ID 列と n を診断用に記録する。
- 再現ベクトルは scope `0123456789abcdef0123456789abcdef`、seed `seed`、用途 `crisis.a`、項目 `success`、n = 10,000。試験用イベント ID を順に `0`、`1`、`2` とすると **6499、3355、9275**。実ゲームでは保存済みの危機 ID を使う。

### 4.3 本体が所有する抽選

本体の擬似ランダム生成器（RNG）を使う処理は、純粋モデルの抽選と分離する。同期基盤が管理する RNG の実行範囲で、全員が同じ tick、同じ地図、同じ順で Incident、PawnGenerator、配置、DropPod を実行する。独自にグローバル RNG を初期化したり、一連の本体処理を一律に巻き戻したりしない。描画専用の抽選は別の局所値に限定し、共有 RNG の消費を 0 にする。

`RimWorld17CulturalQuestBoardController` の侵入セルと訪問者、`RimWorld17SwarmLiberationRewardDispatcher` の pendingId、remaining、completed、`Hediff_SwarmLink` の credited を重点比較する。作成順、Thing ID、位置、向き、スタック量、付与済み印が一致するまで生成を伴う機能を有効にしない。途中失敗は確認済み地点から全員で復帰する。ホストだけで生成して他端末に生成した総量だけ送る方式は採用しない。

## 5. Scribe、復旧、途中参加

### 5.1 保存の所有者と検査

| 保存所有者 | 既存の欄と復元契約 | 破損時と同期時の扱い |
|---|---|---|
| SaveHeader | `inheritanceHeader` の schemaVersion、saveScopeId、nextSequence、producerVersion、gameVersion、worldMode、moduleStamps、migrations | schema 9、空でない小文字 N 形式 GUID、正の連番。世代と採番履歴を揃える。未知版や欠落を新規世界として救済しない |
| CoreLedger | `inheritanceLedger`。実体、予約、操作と確定結果。ID は `inh:<saveScopeId>:<kind>:<sequence>` | 操作の前後、改訂、残量、所有者を検証。Prepared / Applying / NeedsReconciliation を一律に再実行しない |
| Core と World | `inheritanceWorldPayload` は Core が持つ文字列。六国家で World が必須、読込時は WorldStateComponent.Bootstrap が復元 | vanilla で非空、六国家で必須内容がない場合は拒否。WorldPlan の生成による埋め合わせは禁止 |
| Core と Colony | schema 4 から `inheritanceModulePayloadCount` と `inheritanceModulePayloads`。各 owner / version / data。Colony 登録版 1 | owner と stamp、リスト長、重複、必要モジュールを検査。拠点 0 かつ communityId が null で Colony の保存値が null になる正規経路は許す |
| PawnCustody | schema 5 から `inheritancePawnCustody`。Core は IThingHolder | 元 Pawn、保管容器、binding、地図、WorldPawns、キャラバンの重複を照合。名前から再生成しない |
| 食料と補給 | 現行の出力は 7 以上で `inheritanceRationDebits`、8 以上で `inheritanceRationSupplyIntents`、9 以上で `inheritanceRationSupplyTransfers` | 元の stamp と台帳を検証し、Recover、意図の Restore と検証、移管の Restore と検証の順。旧版の新欄混入と cause の偽装を拒否 |
| RuntimeHost | `inheritanceRuntimeEnabled`、`inheritanceRuntimeScheduler`、`inheritanceRuntimeCampaign`、`inheritanceRuntimeDirector`、`inheritanceRuntimeFault` | LoadingVars で有効かつ保存障害なしのとき XML 3 本を復号。通常は `WorldMod` 登録の `RestoreHandlers` で再結合。未登録なら保持済みハンドラに戻り、最低 1 本あれば登録検査を通る。同期版は有効時に復元先へ結合した 5 本を要求し、旧参照への代替は禁止 |
| 個別 Controller と Map | `INH_Live_BridgeDay`、`INH_Reviewed_LastNoticeDay`、`inhLiraEventCursor`、`INH_Intrigue_nextCaseSerial`、`INH_DelRoster_NextCrisisSeq`、`INH_Gazette_TickAccumulator`、`INH_SpoilMap_LastTick` など | Core と Host だけが一致しても参加を許可しない。各リスト、既読・報酬・通知・休止・採番・時刻まで比較する |

**保存ヘッダーの欠落。** 現行の `CoreWorldComponent.Initialize` はヘッダーだけが欠けて台帳があれば拒否する。両方がなければ新規ヘッダーと台帳を生成する経路がある。同期参加では復元前に両ノードを検査し、片方でも欠ければ採番前に拒否する。単機の旧保存移行とは入口を分ける。

**旧保存の扱い。** schema 1–8 はホストの隔離コピーを既存の単機移行経路で一度だけ変換する。1 の台帳混入、2–3 の台帳欠落、4 以降の payload 所有、5 以降の個体、6–7 の食料検査、8 の供給意図を原本と突合する。特に現行の schema 6 分岐は rations を検査する一方、Scribe の当該欄は 7 以上で出力される。6 に新しい必須 XML 欄を加えない。旧版 8 以下の移管ノードや arm / disarm 原因、7 以下の意図ノードや供給・取消原因は拒否する。原本保全、全 field 確認、独立レビュー、失敗記録を維持する。参加端末で移行し直さない。

**保存可能な境界。** Core の IsReady、RationMutation が偽、供給意図と移管の IsWriting が偽、全命令の適用完了、Scheduler の Tick と保存が非実行、未解決の同期障害 0 を要求する。保存開始後は既存の BeginSaving と finally の EndSaving を維持する。保管記録の合計などを同期してから SaveModules、World 保存の順。異常時の Host は直前の XML と fault を保存し得るので、ファイルが書けても再参加用には昇格させない。保存時のリスト長の再計算や整列で次の更新順が変わらないことも検査する。

**XML の境界。** 追加実装は System.Xml のみ。すべての XmlReaderSettings に `DtdProcessing = DtdProcessing.Prohibit` と `XmlResolver = null` を設定し、XmlDocument を使う場合も XmlResolver を null にする。既存 Scheduler は 16,384 文字、版 1、17 フィールド、StateDigest と正規形式への再符号化一致を要求する。他の既存 payload に同じ長さ上限を流用しない。新規の同期付帯 XML は 1,048,576 文字以下、深さ 16 以下、未知の要素、余分な XML attribute、重複、負のリスト長、不正な ID、末尾の余剰を拒否。外部入力の型名からオブジェクトを作らない。

### 5.2 再参加の手順

```mermaid
stateDiagram-v2
    [*] --> Frozen
    Frozen --> LoadCopy: 版と初期保存が一致
    LoadCopy --> Restore: 相互参照を解決
    Restore --> Compare: 所有と全ハンドラを検査
    Compare --> Playing: 全員の状態が一致
    Playing --> Sealed: tick末尾で保存を確定
    Sealed --> Playing: 同期を再開
    Sealed --> LoadCopy: 途中参加と再配布
    Compare --> Halted: 不一致
    Playing --> Halted: 欠番または部分適用
    Halted --> LoadCopy: 全員で直前の確定保存へ戻る
```

- 初版は参加時に全員を一度停止し、同じ確定保存を全員が読み直す。保存本体と、セッション ID、tick、確定通番、各参加者の末尾番号、命令表の版、領域別ハッシュを持つ付帯記録を一組とする。保存本体の SHA-256 で両者を結ぶ。片方だけ新しい場合はその組を破棄する。
- 再参加は未確定の送信を処理し終えた境界で行う。同一セッションでは末尾の次から採番する。障害で過去の確定保存へ巻き戻す場合は別セッションに切り替え、旧セッションから遅着した命令を一律拒否する。差分調査の再生は隔離コピー上で元の確定キーを使う。
- 保存時刻までの確定操作は再送されても適用しない。復元後は各参加者の末尾以下を拒否できるので過去の結果キャッシュは必須でない。未確定の画面入力は破棄し、各画面を最新の照会結果から再構成。保留業務は既存の再開 ID に限る。付帯記録を失ったら同じセッションへの再接続は禁止し、検査済みの単機保存から別セッションを開始する。
- LoadingVars で旧参照を外し、相互参照の解決中は命令禁止。PostLoadInit でキャッシュ再構築を予約し、長い処理と地図相互参照の完了後に Core の検証と登録先の世界一致を確認する。`WorldMod.CurrentWorld`、`ColonyMod.Current`、各 cachedCurrent、閉包が旧世界を参照していたら開始しない。再読込だけで都市、物資、収入、通知を追加しない。
- `autoActivationChecked` と `planetCitiesSynced` は LiveCampaign の Scribe 対象外。初回配布と再参加を区別し、付帯記録に開始判定済み印を保存する。再参加で開始を再試行せず、都市は ID と配置の一致を確認してから同期済みに戻す。差異があれば停止する。
- 同一ティック、次の 1、250、2,500、60,000 ティックで連続側と比較。食料予測は復元直後だけ Capture を許し、lastTick は通常の期限に達したときのみ進める。祭典は `INH_FestivalPlan_Scores` が初期状態から 24 要素であること、読込後の不足補完が片側だけに起きないことを検査する。

## 6. UI から出る命令と照会の分割

画面のタブ、スクロール、選択中の行、文字入力途中、確認ダイアログ、領域表示の切替は各端末に残す。描画処理に保存用リストの初期化、採番、抽選、物資消費、通知履歴の更新を許さない。表示名の並びは自由だが行番号、翻訳済み文字列、Pawn や Thing の参照、Window、delegate を送信しない。以下の opcode と送信欄は新設案。現行メソッドの入力とは区別する。範囲内でも未登録の値は拒否する。

| opcode | 現行の入口 | 送る値と実行時の再検査 |
|---|---|---|
| 1 | `RimWorld17MainTabBridge`、`RimWorld17WorldDashboardWindow`、`RimWorld17FactionSituationWindow` から ActivateCampaign | ホスト限定。文化キー、期待する未開始状態。既に開始済みなら都市を再配置しない。経路は 3 画面とも同一命令へ |
| 2 | `RimWorld17SphereAchievementsWindow` の pinned 変更 | 実績番号 0–29、期待値、希望値。達成済みだけ可。反転命令を送らない |
| 10 | `RimWorld17FestivalCalendarAndPlannerController.Hold` | season 0–3、culture 0–5、mapId、想定日。現行 `Hold(int season, int culture)` は `Find.AnyPlayerHomeMap` を使用。同期時は指定の自勢力本拠地・通知枠・禁止外の銀 100 を検査。全候補を ID 順にしてから消費対象と記録者を選ぶ。主催 +6、客 +3 は関係変更の要求値。得点 +9、履歴上限 25 を維持 |
| 11–14 | InvestigateCaseByEnvoy / InvestigateCaseByNetwork / ResolveFalseFlagCorrection / ResolveConfirmedBetrayal | caseId、期待する段階、選択肢、支払元地図。調査費と真偽、対象国、重複解決を再検査。報償の配置先を固定 |
| 20–22 | AssignPawnToSite / UnassignPawn / ResumeSuspendedSite | siteId、該当時は pawnThingId と現在の配置先。生存、勢力、既存配置、休止状態を確認 |
| 23–25 | ResolveCrisisOptionA / ResolveCrisisOptionB / ResolveCrisisOptionC | crisisId、期待する siteId、必要な地図と費用明細。既決は拒否。A は §4 に従い、失敗時は既存の配列順でその地点の最後の 1 名を外す。無人なら地点を休止。B は主品と代替の順に全量を先に確保。C も同じ危機を二度終了しない |
| 26 | `RimWorld17DelegatedFacilityUpgradeController.TryUpgrade` | siteId、期待 tier、mapId。現行は `TryUpgrade(int index)` が支払検査前に Record を呼ぶ。同期時は `SiteId` で index に逆引きし、指定地図と支払を検査してから作成。1 から 2 は鋼 60 と銀 80、2 から 3 は鋼 120 と銀 180。3 は拒否。支払不能時のレコード追加 0 |
| 30 | `ColonyMod.DoSettingsWindowContents` と `RimWorld17DelegatedDashboardWindow` の `RimWorld17LiveColonyBridge.RegisterAllPlayerMaps` から `RegisterDirectMap` | ホスト限定。自勢力の地図 ID を昇順に検査。既登録地図の二重作成禁止 |
| 31 | `TransportDraft.Submit` | 発着拠点 ID、人・動物別の load ID 列、積荷 ID と積載量・食料区分。再解決後に予約する |
| 32–33 | `TransportCommandController.Dispatch` / `Route` | 便の cause と期待段階。32 は `DispatchPhysical` と `StartPhysicalRoute` を同じ命令内で順に実行。途中失敗は停止。33 は移動中の経路再開だけで、再出発させない |
| 34 | `TransportCommandController.AcceptLoss` から `AcceptPhysicalLoss` | TripCause、Shipment、Previous、Observation、Counts と期待段階。後述の再観察を必須化 |
| 40–42 | CustodyWindow から `CustodyCommandController` 経由の StoreLocalPawn / ReleaseLocalPawn / ResumeLocalCustody | baseId、元 Pawn の load ID または entityId、再開だけ transferId。実物輸送との予約競合、復帰セル、所有を確認 |
| 43–46 | DelegatedCustodyWindow から `DelegatedCustodyCommandController` 経由の RegisterDelegatedSiteAtCaravan / StoreDelegatedPawn / ReleaseDelegatedPawn / ResumeDelegatedCustody | caravanId、tile、cityId、元個体、登録時の検証済み名称、再開時の transferId。移動中や別キャラバンを拒否 |
| 50–53 | DelegatedMaintenanceWindow の StartDelegatedMaintenance / StopDelegatedMaintenance / ResumeDelegatedMaintenance / ResumeDelegatedRations | 50 は cityId と resident.EntityId、51・52 は schedule.Id、53 は debit.Id。休止・再開の状態、食料引落し、補給移管との排他を再検査 |

**未登録操作は閉じる。** `TransportCommandController` の Cancel / Deliver / Recheck、委任画面の `CreateNextDelegatedBase` は未登録。該当便の完了・復旧にこれらが必要なら、予約を含む関連操作を一括で閉じる。AdvanceOneDayNow は Campaign を直接 1 日進め、Scheduler の時計を進めない。ToggleInheritanceOnlyWorldMode、TriggerNextLiraSignatureEvent、手動の疑惑・危機生成、未登録の外交、取引、地区、書き込みを伴う物語画面も同期時は無効にする。画面、キーボード操作、設定、別画面のショートカット、受信側の全部で同じ許可表を引く。読み取りの純粋性を証明できない画面は開かない。

### 実装時に見落としやすい五つの経路

1. **描画による保存変更。** [施設画面](../../Source/Colony/RimWorld17DelegatedFacilityUpgradeController.cs) の Tier、TotalTier、TotalSteel、TotalSilver が Record を呼び、空の records に最大 5 件を追加する。照会は 630a の未適用差分で新設する `FindRecord(int index)` だけにして未作成なら tier 1、投資 0 を返す。[実績画面](../../Source/Core/RimWorld17SphereAchievementsController.cs) も描画中に Record を最大 30 件作れる。未作成は achievedDay = −1、pinned = false の表示値で返す。作成は実績評価または確定命令に限る。
2. **表示地図の混入。** [新聞](../../Source/World/RimWorld17SphereGazetteController.cs) の ResolveSeasonLabels は表示中の地図の季節を取り、SelectFeature が季節に応じて加点し printed を更新する。定期記事では現在の地図を見ず、既存の 60 日周期の代替計算を常用する。ReviewedContent.Text の有無による候補除外は合意済みキー集合へ置換。施設、キャラバン計画、地区、文化注文、外交協定は明示した地図を再解決し、消失時は拒否。物語の ResolveCurrentSeasonKey は用途を分ける。食料 Alert の閲覧地図は表示専用に保つ。別途 `Find.AnyPlayerHomeMap` は 28 ファイル 47 か所。表示中の地図と同一視せず、操作では mapId を使い、自動処理では対象となる本拠地から uniqueID 最小を選ぶ。
3. **ローカライズされた保存値。** 委任の siteName、aptitudeBadge、outcomeSummary には言語分岐がある。初版は同一言語・同一翻訳を必須にし、これらの値も比較する。次版で siteId、結果番号、書式パラメータへ変更するときは旧文を保持する読込契約と移行試験を別に作る。照会側だけの翻訳差を理由に保存値を比較対象から外さない。
4. **GUID を作り直す危険。** [輸送](../../Source/Colony/TransportCommands.cs) は表示用の LabelCap 順と、提出時の人・動物・荷の Ordinal 順を既に分けている。これを維持し、order/、custody-ui/、delegated-command/、maintenance-command/ と [損失確認](../../Source/Colony/PhysicalLossService.cs) の計 5 か所で確定キーから原因を作る。現行 `PhysicalLossPreview` の `ActionCause` は readonly で、コンストラクタ内で GUID を作る。同期版では Colony 内部に確定原因を受ける生成経路を追加し、画面の Preview は送らない。初回は scope、便、直近の確定証と Previous を直接照合し、`ObserveLoss` の結果と Counts を再検査してから同じ原因で `AcceptPhysicalLoss` を呼ぶ。現行の初回検査は直近の確定証を観察ハッシュに含める。既存原因なら Previous と Counts を照合して既発行の確定証を返す。Counts は積荷順で、配送品は実測残量、`journeySupply` は当初量。移動用食料の消費を配送損失に含めない。
5. **都市へのカメラ移動。** `RimWorld17WorldDashboardWindow` や `RimWorld17FactionSituationWindow` の `FocusCityOnWorldMap` 呼出しは、`RimWorld17LiveCampaignController.TryGetCityTile` で有効なキャッシュがなければ `SyncPlanetCities` に到達する。これは全都市を走査し、勢力の生成、都市への勢力設定、勢力を決められない都市の除去、新規配置を伴い得る。同期版は開始・復元時に既存都市の Def 名と都市 ID を一意に照合し、地図位置の読み取り専用索引を作る。カメラ移動は索引だけを引き、未登録なら移動せず戻る。ダッシュボードの手動同期は閉じる。都市変更は全員の確定処理だけに限り、変更後に索引を更新する。

## 7. 差分の検出と停止

同じ tick で同じ確定列を消化した直後の状態を比較する。親ハッシュは形式版、scope、tick、末尾通番、以下の固定順の領域名と SHA-256 を長さ付きで連結して計算する。文字列は §3.2 の形式、各項目は定義した幅、真偽値は 0 / 1 の 1 バイト。float と double は保存契約の精度でビット列を比較し、非有限値は拒否。実物の重量判定で差が生じても比較時に丸めて隠さない。

| 順 | 領域 | 最初の相違を追う値 |
|---:|---|---|
| 1 | Core | Header の全欄、stamp、全実体の ID・改訂・物量・権限・binding、予約、操作段階、原因、確定証 |
| 2 | 所有と補給 | 保管 Pawn の ID と唯一の所在、移管端点、食料 debit、intent、transfer の相互参照、残量と段階 |
| 3 | World と Colony | 国、都市、首都、占領履歴、収入区間、拠点、全輸送の状態、積荷と損失、委任と維持費 |
| 4 | Runtime | 5 系統の間隔・カーソル・障害、LastObservedTick、上限、Campaign の整合値、Director の履歴、DLC と通知枠 |
| 5 | 個別保存 | すべての Controller、MapComponent、Hediff 等の保存欄。公告・記事の順、実績、祭典、危機、疑惑、還元群の付与済み印を含む |
| 6 | 本体の副作用 | 地図別の実体 ID、Def、stackCount、セル、向き、勢力、関係値、生成と消滅の順、記憶・通知・報酬、取得可能な共有 RNG の状態 |

集合は一意性を確認しキーの Ordinal 順、Int32 型の ID は昇順。履歴、抽選候補、実行待ち列、積荷と残量の対応は順序を保存する。保存 XML の生バイト差と意味上の差を別に記録し、未知欄を黙って捨てない。表示用のスクロール位置、開いている画面、領域表示、実時間の性能値は除外。比較のために ExposeData やレコードを作る getter を呼ばない。

- 通常は 2,500 ティックごと、保存前後、参加完了、物資移動・生成直後に比較する。検証時は毎ティックの命令と変更領域を直近 4,096 ティック分保持する。保存原本、確定列、初回不一致の親・子ハッシュ、最初の異なる ID と欄、版と設定を保存する。
- 不一致では入力と時計を止める。全員の最後の一致地点から同一命令列で再生し、最初の相違を毎ティックで特定する。後で再一致し得るため、終点だけの一致で途中を除外しない。部分成功した物資を加減して帳尻を合わせない。
- 復帰できない場合は接続を終了し、未変更の単機原本と確定済み保存を残す。同期用の設定だけを外して単機読込を検査する。変更のある保存で旧 DLL へ一律に戻さない。

## 8. リスクと実装順

P0 は全体の開始阻害、P1 は該当機能の開放阻害。初版でも P1 の経路を隔離できなければ全体を止める。各段階は単機の回帰試験と該当する §9 の確認を済ませてから次へ進める。

| 順 | 優先度 | 失敗例 | 実装と完了基準 |
|---:|---|---|---|
| 1 | P0 | 参加端末ごとに scope、DLC、設定が異なる | Manifest と保存配布を実装。異なる 1 欄ごとに開始前拒否 |
| 2 | P0 | 収入境界の欠落、二重更新、自動開始の取り逃し | 初期化と TickDriver を分離。全 18 個の WorldComponentTick 上書きと Map 側の入口を分類し、同じ tick の二重適用 0 |
| 3 | P0 | 閲覧だけで保存内容が変化、表示地図で記事が変化 | 施設、実績、記事、予測、都市照会を修正。許可した全画面の無操作試験で変更 0 |
| 4 | P0 | 同時決済、再送、別原因による二重予約 | CommandRegistry と実行時検査。拒否時の台帳採番 0、同じ確定証の二重発行 0 |
| 5 | P0 | 自動抽選、生成、同点の並びが異なる | DrawV1 と本体の同期文脈。11 参照と向き 1 か所を解決し、生成配置 38 候補の到達性と順序を照合 |
| 6 | P0 | 復元後の旧参照、部分適用、復旧時の重複 | 保存境界、障害停止、全領域比較を実装。故障注入時の継続 0、再参加後の差分 0 |
| 7 | P1 | 同じ文章キーでも保存文が異なる | 言語固定を検査。混在許可には保存済み表示文の移行と日英交差試験を要求 |
| 8 | P1 | 地図別時計や独立勢力が所有規則を破る | 初版では該当構成を拒否。地図間の確定順と勢力別権限が定義されるまで閉鎖 |
| 9 | P1 | 追加モジュールや新しい UI が許可表を迂回 | ビルドごとに宣言・操作・保存欄の増減を比較し、分類漏れ 0。未登録の更新は接続前に拒否 |

## 9. 試験計画と今回の実測

### 9.1 実施済みの独立試験

作業領域は `work/codex-astra-mega-wave13/630a/`。本体の起動、製品ビルド、セーブ変更は行っていない。初回の直接実行はアクセス拒否となり、コンパイル済みの試験コードを PowerShell のプロセス内で実行した。ゲーム側のランタイムとの同一性は主張しない。

| 試験 | 対象と方法 | 実測 |
|---|---|---|
| 静的棚卸し | audit.py、second/pins.json、second/matches.tsv。並行追加を別採取 | 第 2 回 464 本。§1 のファイル以外の集計は初回と同じ |
| 連続対再読込 | Replay.cs に製品の RuntimeTickSchedulerContract.cs を直接含めて C# 5 でコンパイル。両側とも記録用の 5 ハンドラを登録。片側は 2,500 刻みの 48 回と 59,999、60,001 で XML 往復と再結合 | 120,000 ティック。全 580 呼出しの期限・系統順、50 地点の再符号化、最終 digest の相違 0 |
| 追い付き・障害 | 60,000 へ飛び、同時刻で再呼出し。保存中の呼出しと日次例外を別試験 | 5 + 5、合計 58 回で 290 件。保存中 0 件。日次カーソルは 0 で停止、他は 289 件進行。DTD 入力を拒否 |
| Int32 による抽選案 | ja-JP で 0–9,999 の順、en-US で逆順にイベント ID を評価 | 10,000 組で差分 0。分布や本体の RNG 消費は未測定 |
| 施設の照会 | proposal.py で現行と差分案の照会メソッドを抽出し、ReadProbe.cs で保存レコードの最小代替型を使用 | 集計 1,000 周後の追加は現行 5 件、提案 0 件。1 地点を tier 2 にした合計は両方 6、鋼 60、銀 80 |
| 差分の適合 | facility-read.diff を git apply --check で検査 | 対象に適合。未適用。地図選択、支払、UI 同期を含む製品試験は別途必要 |

630b で同一の入力を再検査し、独立試験を再実行した。さらに `work/codex-astra-mega-wave13/630b/FaultProbe.cs` で 60,000 の日次処理だけを失敗させた。同じ Tick 内に AiUpdate、CulturalEvent、SwarmPressure、DelegatedLife の 4 本すべてが動いた。§2 の停止設計と V07 はこの 4 件を 0 件にするための要件である。

スケジューラの最終 StateDigest は `269ca4950571f4465033c4cfc45f83c519cd0f535923676e5da1f60a8db4788f`。ハンドラ本体の状態や台帳を含まない。試験の再実施では入力を別の新規作業先へ固定し、Tools/Workflow の preflight 後に固定 csc.exe で `/langversion:5 /warnaserror+` を指定する。Replay.cs の追加参照ソースは上記 Scheduler と CanonicalLocalizationTermLockModel.cs。設計書パスをコマンドラインで渡すと末尾の 10 組も照合する。

### 9.2 実装後の受入試験

以下は未実施。指定開発基準と Stage 5 の版で結果を混ぜない。外部同期基盤の適合を確認できない版は「未対応」として記録する。実機・旧保存の正式確認は既存の隔離起動、原本保全、全欄比較、独立レビューに従う。

| ID | 入力と操作 | 合格基準 |
|---|---|---|
| V01 | Core、Core + World、Core + Colony、3 モジュールの 4 構成 × DLC 16 マスク = 64 構成。版・DLL 順・設定・翻訳を 1 項目ずつ違わせる | 同一構成では登録表が一致。未導入型への参照 0。不一致は最初の命令より前に拒否 |
| V02 | 空の施設・実績を片側だけ 1,000 回描画。全許可画面でタブ、閉じる、スクロール、キャンセル。反対半球の本拠地を別々に表示。片側だけ都市位置をキャッシュ済み・未登録の両方で検索し、カメラ移動を試す | 都市の追加・削除・勢力変更、保存リスト追加、採番、共有 RNG 消費、記事と季節の差分が各 0 |
| V03 | 59,999 / 60,000 / 60,001、開始 tick 17、描画 0 / 1 / 5 回、休止、同一 tick 再送、未適用の占領あり・なし | 収入と Campaign の各期限が独立して正しい。二重日次 0。保留は解除前に決済されない |
| V04 | 同じ銀 100 へ 2 人が祭典を申請。施設の同じ tier に同時申請。受信順を逆転、再送、内容差替え、期待値の陳腐化を注入 | 祭典成功 1、銀の消費 100、得点 9、通知 1 枠。施設上昇 1 段。拒否分の物資・採番変化 0 |
| V05 | 疑惑が 0 / 1 / 2 / 3 件の自動・手動境界、危機候補 0 / 1 / 全件、抽選値 3499 / 3500、成功率 45 / 95 の直前と境界 | 生成結果・採番・成否・結果履歴が一致。空候補と無効命令の抽選 0。手動試験命令は拒否 |
| V06 | 同一 Pawn を輸送と保管で競合。出発後の経路開始失敗、移動用食料だけの消費、Previous 差替え、出庫先閉塞、損失確認後の残量変化、補給移管中、維持費再開を注入 | 元個体の所有先は 1、二重予約・二重引落し 0。古い確認を拒否。出発の再実行 0。配送品ごとに当初量が残量と確定損失の合計に一致。移動用食料だけの減少で損失確定 0 |
| V07 | schema 1–8 の隔離移行と 9 の再開。ヘッダーと台帳の片方・両方欠落、stamp 改変、連番異常、DTD、ハンドラ 1 本欠落、同着時の日次例外、保存中の再入 | 正常系は次の 60,000 まで全領域一致。不正系は原本変更 0、操作解禁 0、例外後の同着処理 0 |
| V08 | 還元群の徒歩とポッド、生成上限前後、セル不足、生成途中失敗、死亡通知再入、報酬途中保存 | 同じ個体 ID・セル・向き・残量。二重加算 0。部分適用は停止して確定地点から全員復帰 |
| V09 | 2 人と 4 人、8 開始 × Base / 全有効 × 同一言語の日英 2 通り × 参加規模 2 通り = 64 セッションを対象版ごとに実施。各 15 日、途中保存と再参加後にさらに 1 日 | 1 セッション 960,000 ティック、計 61,440,000 論理ティック / 版。全比較地点で差分 0。異言語混在は別の拒否試験 |
| V10 | 途中切断、同じ保存の再配布、付帯記録違い、直前の確定命令再送、巻き戻し後の旧命令遅着、障害後の単機復帰 | 旧命令の再適用 0、不一致の黙認 0、単機で付帯記録への依存 0。初回差分と失敗記録を保持 |

**公開基準** は対象版ごとに P0 残件 0、P1 の未隔離経路 0、V01–V10 の必須項目に未実施 0、同期差分 0、重複適用 0、原本改変 0。独立試験の実績を製品の完成率や同期対応の証明に換算しない。

## 10. 表示語の固定

[CanonicalLocalizationTermLockModel](../../Source/Core/CanonicalLocalizationTermLockModel.cs) の順序を使用する。通信上の識別は文化キー、Def 名、恒久 ID に限定し、表示語を比較キーにしない。

| 番号 | 日本語 | English |
|---|---|---|
| T01 | 星墓 | Starmound |
| T02 | 鉄樹 | Irontree |
| T03 | 炉 | Forge |
| T04 | 白冠 | Whitecrown |
| T05 | 潮環 | Tidering |
| T06 | 空標 | Skymark |
| T07 | 還元群 | Reduction Swarm |
| T08 | 継承圏 | Inheritance Sphere |
| T09 | リラ・継ぎ手 | Lira, the Inheritor |
| T10 | この星の家 | Home on This World |
