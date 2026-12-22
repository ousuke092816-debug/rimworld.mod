# 継承圏の保存版 9 から 10 への無損失移行と長期後方互換

Wave 13 · Batch 629a・629b 照合改訂 ｜ 2026-12-19 ｜ 実装判断書

**決定**　Core の保存版だけを 10 に上げ、食品移送の実行準備を記録する必須台帳を一つ加える。既存の移送責任が何件あっても、変換時の新台帳は空とする。最初の新版保存は別名とし、旧版で再開する経路は保存しておいた原本に限定する。新しい食品移送、決済、責任解除を移行処理に含めない。

本書の「現行」は製品ソースの 0.4.18、保存版 9 を指す。「提案」は今後の変更契約である。今回の実測は末尾の独立 XML 検査に限る。製品への組込み、ゲームでの版 10 の保存・読込、出荷判定は未実施。

## 1. 採用根拠と互換の単位

| 判断に使う原本 | 設計に反映する内容 |
|---|---|
| [CoreArchitecture §8](../CoreArchitecture.md#8-保存版と移行) | 旧状態の複製、連続変換、参照と所有の照合、別ファイル保存、未対応版の拒否 |
| [Core9 移送責任](../P04DelegatedSupplyTransfers.md)・[実物補給の前提](../P04SupplyTransferImplementationGate.md) | 未確定の解除は責任を残す。過去の証拠と現在の食品の適格性を分ける |
| [Core10 Prepared 試作](../P04Core10PreparedModel.md) | 空台帳から開始し、明示要求だけが Prepared を作る。証拠の全項目を一対一照合し、故障後は取得済み台帳からの書込みも止める |
| [初回起動の失敗記録](../RimWorld17Migration.md)・[保存呼出し元](../P04SaveCallerSafety.md) | 初期化の実行スレッドと対象世界を確認する。保存要求の受付とファイルの完成を区別する |
| [ContextSummary](../ContextSummary.md)・[CurrentStatus](../CurrentStatus.md) 冒頭、[旧セーブ照合](../../work/stage2-legacy-save-1219/LegacySaveMigrationReport.md) | Stage 2 は同じ版 9 の追加キー 17 件、Stage 5 は版 9 の 9 例で同一時刻の比較。版をまたぐ成功件数には算入しない |

開発基準は [WorkflowMultiAI](../WorkflowMultiAI.md) の Steam 1.7.5033 rev1153、WaylithCLR、.NET 10.0。上記 Stage 2・5 の実測環境は 1.7.5041 rev1065。両者は別の検証列とし、ゲーム版・参照 DLL・製品版・保存版を別々に記録する。対象 DLC は Royalty / Ideology / Biotech / Odyssey。既存の世界から必要な DLC や所有モジュールが失われた場合は、該当データを捨てて続行しない。

| 版の軸 | 現行 | 提案 | 実装上の制約 |
|---|---|---|---|
| `SaveHeader.CurrentSchemaVersion` と [Core の ModuleDef](../../Mods/Inheritance.Core/Defs/ModuleDefs.xml) | 9 / 9 | 10 / 10 | 同じ配布単位で変更する。片方だけでは `ModuleCatalogue.Current()` が拒否する |
| `ModuleCatalogue.Protocol`、[World](../../Mods/Inheritance.World/Defs/ModuleDefs.xml)・[Colony](../../Mods/Inheritance.Colony/Defs/ModuleDefs.xml) の保存版 | 2、1、1 | 2、1、1 | Core に従って一括加算しない。Colony の登録引数も 1 |
| `LedgerState.formatVersion`、意図・移送の `format` | 各 1 | 各 1 | 既存の要求文字列、証拠の計算式、列挙値、型名を維持 |
| `producerVersion`、`gameVersion` | 0.4.18、実行環境の値 | 配布時の実値 | 互換判定の分岐に使わない。元値を移行記録に残す |

### 混用を防ぐ境界

[SaveSchemaV10MigrationModel](../../Source/Core/SaveSchemaV10MigrationModel.cs) は `InheritanceSnapshot` の 6 表と銀量を保護する交換形式用である。研究 ID、翻訳キー、`rollbackBackupHash` の変換を実セーブへ移植しない。[SaveMigrationSchema9To10DryRunModel](../../Source/Core/SaveMigrationSchema9To10DryRunModel.cs) は `save` の属性と単独 DLC を扱い、入力 10 を `DryRun` に渡せない。ゲーム保存の版は Core の子要素にある。

[SaveMigrationForwardCompatModel](../../Source/Core/SaveMigrationForwardCompatModel.cs) は 10 を未知とする旧読取側の対照試験、[SaveSchemaV1ToV9MigrationPlannerModel](../../Source/Core/SaveSchemaV1ToV9MigrationPlannerModel.cs) は版列の照合に用いる。[SaveSchemaMigrationAuditor](../../Source/Core/SaveSchemaMigrationAuditModel.cs) の `deliveryProofs` は監査記述子上の名前である。これらの成功をネイティブ保存の変換証明にしない。試作の元ディレクトリ `work/p04-core10-prepared-integration-stage-v2` は今回の作業環境で確認できなかった。以下の新規ラベル、履歴文字列、列の名前は本提案で固定する。未公開試作の保存物は個別の形式照合を済ませるまで受理しない。

## 2. 現行の読み書きと破損しやすい境界

[CoreWorldComponent.cs](../../Source/Core/CoreWorldComponent.cs#L342) の `ExposeData` と [ModuleLifecycle.cs](../../Source/Core/ModuleLifecycle.cs#L82) が所有する直下ラベルを次に示す。対象は `li` の `Class` が `Inheritance.Core.CoreWorldComponent` の要素。版 9 の直下ラベルは 9 種。表の行数は直下の物理要素数を意味しない。文字列が null のときなど、出力されないラベルがある。

| Scribe ラベル | 現行の表現と検証対象 | 版 10 への引継ぎ |
|---|---|---|
| `inheritanceHeader` | `SaveHeader`。`schemaVersion, saveScopeId, nextSequence, producerVersion, gameVersion, worldMode, moduleStamps, migrations` | §3 の許可差分だけを反映 |
| `inheritanceLedger` | [LedgerState](../../Source/Core/LedgerRecords.cs#L178)。`entities, reservations, operations` と `formatVersion`、`entityCount, reservationCount, operationCount` | 順序、全列、各件数、参照先、履歴を保存。`VerifyCounts` は `uncheckedLoad` を解除するので複製前に原件数を別途採取 |
| `inheritanceWorldPayload` | [WorldStateComponent.Bootstrap](../../Source/World/WorldStateComponent.cs#L48) が読む文字列。`vanilla` は非空禁止、`six-nations` は必須 | 外側の文字列と内部 XML の双方を比較。`schema=1, planVersion=1`、地形・計画指紋、国家 6、都市 24、占領・収入・首都を検証。再生成しない |
| `inheritanceModulePayloadCount`、`inheritanceModulePayloads` | 版 4 以降。`ModulePayload` は `owner, version, data`。所有者重複・空データを拒否 | 元の宣言、登録済み処理、保存された版を三者照合。`inheritance.colony` の内部 XML は下記参照 |
| `inheritancePawnCustody` | [PawnCustody](../../Source/Core/PawnCustody.cs#L491) の `pawns, residents, transfers, residentCount, transferCount`。版 5 以降 | 個体 ID、所属、入出庫証、マップ端点、版 6 からの隊列端点、保管場所を維持。実体を再生成しない |
| `inheritanceRationDebits` | [RationDebits](../../Source/Core/RationDebits.cs#L543) の `spent, debits, debitCount, spentCount`。Scribe は版 7 以降 | 使用済み実物、個体・日、明細・件数、需要、証拠を維持。再控除しない |
| `inheritanceRationSupplyIntents` | [RationSupplyIntents](../../Source/Core/RationSupplyIntents.cs#L433)。版 8 以降。`format, recordCount, records` | 非予約の Prepared / Cancelled、元入庫証、準備・取消証を保持 |
| `inheritanceRationSupplyTransfers` | [RationSupplyTransfers](../../Source/Core/RationSupplyTransfers.cs#L342)。版 9 以降。`format, recordCount, records` | Armed / Cancelled、意図、準備・解除の証拠、履歴上の食品情報を保持。空でも必須 |

[ColonyService](../../Source/Colony/ColonyService.cs#L23) は `schema=1` と同じ scope を要求する。`bases, stocks, transports, people, animals, physical, returns, maintenance` の 8 表と各件数、各 maintenance 行の `controls/controlCount` まで比較する。Colony 所有の実体があるのに payload が欠ければ拒否する。`SaveSnapshot` が拠点 0・共同体なしで null を返す経路では、元 payload の他の表に内容が残っていれば保存を止める。

**Core の外側も対象にする。** [RimWorld17InheritanceRuntimeHost](../../Source/World/RimWorld17InheritanceRuntimeHost.cs#L53) は独立した WorldComponent で、`inheritanceRuntimeEnabled, inheritanceRuntimeScheduler, inheritanceRuntimeCampaign, inheritanceRuntimeDirector, inheritanceRuntimeFault` を持つ。稼働中の scheduler、campaign、director を各 codec で再検証する。現行は故障時に直前の状態を保存し得るので、移行の初回保存では故障を拒否する。Game・World・Map・Thing・Hediff の各保存主体を型と親の ID、同型内の出現順で一覧化し、`INH_` を含む全ラベル、埋込 XML、値の省略を照合する。既知のクラス数を固定上限にしない。

### 現行で読込だけでも起こり得る変更

1. `LoadingVars` は参照の読込前である。`FinalizeInit(fromLoad)` はマップの相互参照解決より早い。現行の読込は `WorldComponentUpdate` と `CompatibilityGuard.GameComponentUpdate` から `CheckCompatibilityAfterLoad` に合流する。
2. [Initialize](../../Source/Core/CoreWorldComponent.cs#L200) は元のヘッダー、モジュール、台帳、保管、食料を検証する。[CoreLedger.Recover](../../Source/Core/CoreLedger.cs#L314) は事前状態が合う Applying を Prepared に戻し `recoveryCount` を 1 増やす。Prepared または Applying の事前状態が合わない場合は NeedsReconciliation へ送る。意図・移送の `Restore` は既存証の参照や確定済みの取消・解除段階を復元し得る。
3. World の `Bootstrap` は生成途中の実体化や未適用の占領を進め得る。Colony のコンストラクターは Planning、Departing、Arriving、Cancelling の完了処理と実物輸送・返送の復元を呼ぶ。これらを変換の妥当性確認用に呼び出すと、変換前後の比較が成立しない。
4. 現行の `SaveModules` は登録処理から表を作り直し、`UpdateProducer` は導入中の宣言でスタンプを入れ替える。元の所有者証明をこの後で検証すると、欠損を見逃し得る。

## 3. 変換契約と長期互換

### 3.1 版 9 から許可する差分は 4 種類

変換直前を A、変換直後を B、通常の復旧処理後を C、初回別名保存を D、別プロセスで同一ティックに読み直した状態を E とする。A と B の間は通常処理を停止する。

| 番号 | 相対パス | A | B |
|---|---|---|---|
| 1 | `inheritanceHeader/schemaVersion` | 9 | 10 |
| 2 | `inheritanceHeader/moduleStamps/li[packageId='inheritance.core']/schemaVersion` | 9 が 1 件 | 同じ位置で 10 |
| 3 | `inheritanceHeader/migrations/li` | 過去履歴を順序どおり保持 | 末尾に `9->10:prepared-supply-executions` を 1 回追加 |
| 4 | `inheritanceRationSupplyExecutions` | 存在数 0 | 直下末尾に次の空台帳を 1 件追加 |

```xml
<inheritanceRationSupplyExecutions>
  <format>1</format>
  <recordCount>0</recordCount>
  <records />
</inheritanceRationSupplyExecutions>
```

版 1～9 の原入力に新台帳、新しい操作接頭辞 `supply-execution-prepare/`、同じ移行履歴のいずれかがあれば矛盾として拒否する。版 10 で必須台帳の欠落・重複・null・未知要素・不正件数を検出したら拒否する。空の `records` と欠落を区別し、`format` と `recordCount` は既定値でも強制保存する。新規作成した版 10 は履歴 0 件でよい。移行済みならこの履歴は 1 件だけ。版 10 の再読込では台帳を検証してそのまま用い、空に戻さない。異なる旧版履歴を削除・並べ替えしない。版 10 の履歴は空、または既存履歴に続く上記の終端 1 件とする。移行試行では A と外部記録により履歴の脱落を検出する。単独の版 10 で履歴全体を空にされた場合、履歴だけから新規作成と区別する保証はない。

### 3.2 無損失の判定式

- **原本**　処理前、コピー直後、全試行後の原本と保全コピーのバイト長・SHA-256 が一致する。XML の改行、空要素表記や文字参照の正規化と区別する。原本のバイト列を再生成しない。
- **変換**　B の 4 差分を検証した後、比較用の複製からその 4 差分だけを逆投影し、A と全項目が一致すること。`M(M(A)) = M(A)`、同じ A から独立に作った B も一致すること。逆投影をダウングレード用保存機能として公開しない。
- **識別子**　`saveScopeId` は空でない小文字 32 桁の GUID 表現。`inh:<scope>:<kind>:<sequence>` の末尾は先頭ゼロなしの正整数。全 entity の通番は種別をまたいで一意、`nextSequence` は最大通番より大きく、欠番を詰めない。entity が 0 件の場合の最大通番は 0。`long.MaxValue` のときは値を保ち、新規採番を事前拒否する。変換時の採番、時計進行、乱数消費は各 0。
- **資産**　entity ごとの `quantity, revision, authority, binding, status, owner, controller, custody` と全履歴、予約ごとの lot・量・開閉証、操作ごとの要求・ダイジェスト・結果・事前状態を比較する。物資は品目、所有、保管場所、系譜別に checked 集計も行う。個体・物体の `GetUniqueLoadID()`、実際の所有者、保管・マップ・隊列間の重複所属を検査する。[OnMap と HeldExclusively](../../Source/Core/PawnCustody.cs#L112) はいずれも WorldPawns 未登録を要求する。[InCaravan](../../Source/Core/PawnCustody.cs#L129) は未出現、該当隊列の直接保有、所属隊列がちょうど 1、かつ WorldPawns 登録済みを要求する。この登録を二重所有に数えない。合計が同じでも ID 交換や一行の重複と他行の欠落は不合格。
- **比較手順**　要素は親パス、名前空間、名前、同名兄弟の順番で対応させ、属性、本文、空値、null、配列順を比較する。ID 別の索引を併用し、重複の時点で停止する。値の比較は `StringComparison.Ordinal`、数値は型と不変カルチャーを固定する。埋込文字列は復号した文字列と内部全項目を別に照合する。差分表には対象 ID、パス、旧値、新値、根拠、段階を残す。ハッシュだけで全項目の照合を代替しない。
- **復旧と再保存**　B から C は既存の復旧規則と一対一に対応する差分だけを認める。証拠の ID、前後の段階、理由、数量、影響範囲を記録する。C から D は実際の `producerVersion, gameVersion` 更新、既知の既定値省略、検証済み件数の出力だけを別枠で照合する。初回移行は原則同じモジュール集合で行い、スタンプの暗黙消失を許さない。D と E は同一時刻、同じ構成で全保護項目の説明できない差分 0。ゲーム全体のバイト一致を要求しない。

### 3.3 入力別ルート

| 原版 | 正規の入口と条件 | 実装規則 |
|---|---|---|
| ヘッダーなし | 現行は ledger もなければ初期化の分岐を持つ | 新規世界と、既存世界に初めて導入する場合を識別する。後者は関連データの残存 0 を確認し `vanilla` 固定。孤立した台帳・payload・実行証があれば拒否 |
| 1 | 版ラベル省略時の Scribe 既定も 1。正しい scope、ledger なし | 最小ヘッダー形状だけを認め、同じ scope、空の台帳、通番 1 から開始。新版ヘッダーの版だけを消したものは拒否 |
| 2、3 | [ExposeData](../../Source/Core/CoreWorldComponent.cs#L118) は 2 から `worldMode` を読む。2 は `vanilla` 限定。3 から `six-nations` も有効 | 元の台帳とスタンプを検証し、モードを選び直さない。旧 2 でラベル省略を確認した場合だけ検証用の像で `vanilla` を補い記録する。明示された空・不正値は拒否 |
| 4、5、6 | 4 はモジュール表、5 は人物保管、6 は隊列端点 | 導入済みの表は元の版で検証。6 は食料表を Scribe で読まず、現行の空の食料状態を検証する。後世の表の混入を拒否 |
| 7、8 | 7 は食料控除、8 は非予約意図 | 版 8 の元意図は現行どおり復元前に Validate を通す。8 未満の意図ノードと `supply-intent/`、`supply-cancel/` を拒否。9 未満の移送ノードと `supply-transfer-arm/`、`supply-transfer-disarm/` を拒否 |
| 9 | 全必須表、元の Core スタンプ 9 | 検証後に §3.1 を一度だけ実施 |
| 10 | 全必須表、新台帳、Core スタンプ 10 | 検証のみ。Prepared が存在しても暗黙実行しない |
| 0、負数、11 以上、不正整数 | 非対応 | ヘッダー読取段階で停止。既定値への置換、降格、再保存を禁止 |

**旧経路の修正が先決。** [MigrateOne](../../Source/Core/CoreWorldComponent.cs#L52)、[MigrateTwo](../../Source/Core/CoreWorldComponent.cs#L45) から MigrateEight はそれぞれ末尾が `8->9:armed-supply-transfers` の履歴を付け、`new SaveHeader` の既定版と `UpdateProducer` に依存する。定数だけを 10 に上げると版 9 の検証境界を飛び越える。`BuildLegacyNine` では出力版を明示的に 9 に固定し、元の所有者照合後にだけ、中間表現用スタンプの Core 版を 9 にする。版 1 にはスタンプがないため、検証済みの導入構成から初めて作成し、Core だけは 9 に固定する。旧 8 経路の履歴文字列と既定値を保持し、存在しなかった表だけを段階に従って空で生成する。元版 s が 1～9 のとき追加履歴は `10 - s` 件。中間ファイルは保存しない。

将来追加する `ISaveMigrationStep` の `FromVersion, ToVersion, ValidateSource, Transform, ValidateTarget` を版ごとに固定する。起動時に各辺が 1 版差、出発版の重複 0、対応範囲の欠落 0 を確認する。判定順は Core 版、各所有者の版、表の形式、個別項目。未知の永続項目は所有者が同じ表現で読み書きできる契約を持つまで停止する。第三者の領域は解釈も編集もしない。公開した Def 名、packageId、型名、Scribe ラベルの改名には旧名の読取表、衝突拒否、新名だけの書出し、旧名と新名の同時出現試験を付ける。版 11 以降も版 9 の読取器と固定入力を残す。

## 4. 読込の順序と公開境界

```mermaid
flowchart TD
    A["原本を保全し作業コピーを開く"] --> B["生のラベルと版を採取"]
    B --> C{"原版"}
    C -->|"1 から 8"| D["旧版の検証と版 9 の候補作成"]
    D --> E["版 9 の全表と所有者を検証"]
    C -->|"9"| E
    C -->|"10"| G["版 10 の全表と証拠を検証"]
    C -->|"ヘッダーなし"| N["残存データを調べ初期導入を判定"]
    N -->|"正常"| U["版 10 の新規初期化。移行履歴なし"]
    N -->|"孤立データあり"| X
    C -->|"対象外"| X["拒否を記録し保存と更新を停止"]
    E --> F["4 差分を適用し逆投影を照合"]
    F --> G
    G --> H["復旧の差分を記録し World と Colony を復元"]
    H --> I{"全所有者と実体の照合成立"}
    I -->|"成立・旧版からの移行"| J["別名保存と再読込検査"]
    I -->|"成立・通常の版 10 直読"| K
    I -->|"成立・検査用の再読込"| R["E の照合結果を元の試行に返す"]
    I -->|"不成立"| X
    J -->|"成功"| K["新版を採用"]
    J -->|"失敗"| X
    X --> L["旧構成と保全コピーから再開"]
```

図の各検証・復元で例外が出た場合も拒否へ合流する。既存の `blockReason` を最初の失敗から保持し、`RejectIncompatibleWorld` の停止・メニュー復帰は一度だけ発行する。次表は追加予定の契約である。共通処理は Core に置き、World と Colony の検証メソッドは各アセンブリに追加する。

| 担当 | 提案する呼出し契約 | 実装上の禁止事項と検査 |
|---|---|---|
| `SaveShapeReader.Capture` | `LoadingVars` の `Scribe.loader.curXmlParent` から `SourceShape` を採取 | 単一要素の存在数、属性、必須値、版外の表、未知列、重複を Scribe の既定値適用前に検出。初期化済みの参照を存在証明にしない |
| `SaveMigrationCoordinator.TryInitialize` | 世界ごとの状態を Waiting、Checking、Restoring、Ready の順に進め、どの段階でも故障時は Faulted に固定 | ゲーム側と世界側の二つの Update が来ても一度しか採用しない。待機時に `initialized` を立てない。失敗後の再入禁止 |
| `NativeSaveCandidate.Capture` | 元ヘッダー、宣言、ledger、保管・食料・意図・移送の検証用像、文字列、元件数を保持 | 可変リストと証拠行は深く複製する。実体、`ThingOwner`、`Pawn` は参照と ID の照合だけを行い、複製・再収容しない |
| `LegacyToNineAdapter.BuildLegacyNine`、`NineToTenStep.Transform` | 旧版から 9、9 から 10 の純粋変換。10 直読は後者を通らない | 入力の変更、時刻取得、`Issue`、`Commit`、物体移動、`UpdateProducer` を呼ばない |
| `SaveInvariantVerifier.Compare` | `SourceShape`、A、B、全差分を受け、§3 の許可集合と照合 | 不一致を 1 件でも検出したら採用不可。失敗箇所と全差分を保存 |
| `RationSupplyExecutions`、`ExecutionProofValidator` | `IExposable` と履歴検証を分離。`ValidateHistorical` は §5 の一対一照合 | 版 10 の必須表を失った場合、読取不能を空と解釈しない |
| `WorldStateComponent.ValidateSnapshot`、`ColonyService.ValidateSnapshot` | 既存登録口に読取専用の検証処理を追加し、元 XML と候補の照会専用ビューを渡す | 初期化や未完了処理の実行を分離する。検証だけの段階で `AssertWriteAccess` が必要な既存の復元口を呼ばない |
| `MigrationSaveGuard`、`MigrationReceipt` | 保存要求 ID、元版、scope、ティック、構成、入出力ハッシュ、差分記録と完成状態を結合 | 記録はゲーム外の試行別ファイル。保存要求時点で成功扱いせず、原本の上書きを許可しない |

### 初期化と復旧の手順

1. `LoadingVars` では新台帳参照を null に戻し、必須表の有無を独立に記録する。`ResolvingCrossRefs` と `PostLoadInit` の間は採番・更新を禁止する。`PostLoadInit` が履歴を空リストに置き換える前の形状を使う。読込中は元の版、初回の別名保存では採用後の版で Scribe の分岐を決める。
2. 新規世界の `FinalizeInit(false)` も、`CoreMod.MainThreadId`、現在スレッド、`Find.World`、当該 component の一致を確認できなければ Update へ遅延する。`LongEventHandler.AnyEventNowOrWaiting` が偽、プレイ場面、`Scribe.mode` が Inactive、参照解決済みを全て満たすまで待つ。初回試作で発生した worker 上の固定スレッド違反を、検証の無効化で回避しない。
3. 版 1 は最小形状と scope を検証してから台帳を導入する。版 2 以降は導入済みの表について元の宣言のまま `ValidateModulePayloads`、[CoreLedger.Validate](../../Source/Core/CoreLedger.cs#L355)、保管・食料・意図・移送と外部の読み取り専用検証を行う。`ModuleCatalogue.ValidateSaved` の使用者集合は provider、actor、六国家の World である。payload だけを持つ owner は別途照合する。`LedgerState.Copy()` は保存件数を複製しないため、原件数と実数を先に照合する。
4. 版 9・10 で既存の `Restore` が認める証拠参照の補完が必要なら、検証専用の別コピーでのみ復旧を予行し、元証から一意に導けることを確認する。`owner.SupplyIntentsForValidation` などの現行参照を候補用の読取ビューへ切り出す。生の A は維持し、復旧差分は変換差分に混ぜない。修復不能な孤立証は拒否する。
5. §3 の変換と全件照合を終えた後で、候補内部に限定して `Recover`、意図の `Restore/Validate`、移送の `Restore/Validate`、実行台帳の照合を順に行う。[AllowsWrite](../../Source/Core/CoreWorldComponent.cs#L190) は ledger の参照同一性を要求する。検証後に候補を内部の ledger に結び、外部公開を閉じたまま bootstrap 中だけ `bootstrapActor` を一時許可し、`finally` で解除する。World の後に `RestoreModules` を owner の序数順で実行する。復旧予行との一致を確認する。
6. `IsReady` は既存の ledger、`blockReason`、`worldValidated`、`modulesValidated` に加えて実行台帳の存在・健全性とメモリー上の変換・復旧完了を要求する。ファイル採用の完了は別に管理する。外部利用者へ公開する前に実体を再照合する。移行時は Ready と通常書込の許可を分離する。別プロセスでの E の照合完了まで、取得済み参照からの書込みを含め通常更新を停止し、`updateWorld`、`UpdateModules`、独立ホストの tick、通常の手動・自動保存を抑止する。初回別名保存だけは専用の要求 ID で許可する。E の検査用読込は外部の試行記録で識別し、再移行も再予約もしない。新規作成と通常の版 10 読込は別名移行を要求しない。
7. 復元中に実体を変更した後の失敗では、同じゲーム内で巻き戻したと宣言しない。以後の書込みを閉じ、候補世界を破棄して保全コピーから再開する。台帳に対する一括採用と、ファイルシステムやゲーム全体の原子性を区別する。

## 5. 版 10 の実行準備台帳

**履歴を移すことと新しい実行を要求することを分ける。** 明示要求は移行完了後の別機能とし、実物移送の実装と無関係に無効化できるようにする。次の 14 列は本設計の `RationSupplyExecutionRecord` である。試作資料にいう証拠 14 項目との名前の同一性は仮定しない。

| 列名 | 永続型 | 必須の関係 |
|---|---|---|
| `scope, actor, applyCause` | string × 3 | ヘッダーと同一 scope、登録 owner、前後の空白・制御文字なしの 1～128 文字。actor と原因の組を一意にする |
| `transfer, transferDigest, intent, intentDigest` | string × 4 | 元の移送責任 ID と固定値、元意図 ID と固定値。両者の actor・scope・元入庫・対象が一致 |
| `armOp, armDigest` | string × 2 | 元の arm 操作 ID と台帳上の要求ダイジェスト。確定済みで結果 ID が transfer に一致 |
| `operation, lease` | string × 2 | 今回の操作と結果。entity の種別は順に operation と lease。操作行の `kind` は `create`。元証や他行の ID を再利用しない |
| `preparedTick, phase, digest` | Int64、string、string | 0 以上、元の arm 時刻以後。`Prepared` のみ。固定要求と照合する |

`digest` は [RationSupplyIntents.Hash](../../Source/Core/RationSupplyIntents.cs#L107) に `ration-supply-execution-v1, scope, actor, applyCause, transfer, transferDigest, intent, intentDigest, armOp, armDigest, preparedTick, phase` の順で渡す。先頭は領域を識別する固定文字列。時刻は不変カルチャーの十進表現。各値は UTF-16 コード単位の長さと区切り文字を付け、全体を UTF-8 とし SHA-256 の小文字 64 桁にする。採番後に決まる operation と lease は対応する `OperationRecord.id` と `OperationRecord.result` に直接照合する。既存の arm・disarm の式や台帳の `Request` は変更しない。操作行の `digest` は [CoreLedger.Request](../../Source/Core/CoreLedger.cs#L137) の結果に対するハッシュである。実行行の `digest` は操作行の `specification.identity` に照合する。各行の `armDigest` は arm 操作行の `digest`、`transferDigest` は移送行の `digest` にそれぞれ照合する。

```mermaid
sequenceDiagram
    participant C as Colony
    participant J as 実行準備台帳
    participant T as 移送責任
    participant L as CoreLedger
    C->>J: 明示要求 actor と applyCause と transfer
    J->>J: 既存要求と全証拠を照合
    alt 同一要求
        J-->>C: 既存の識別子を返す
    else 新規要求
        J->>T: Armed と確定済みの元証を確認
        J->>J: 現在の実物と競合と時計を再確認
        J->>L: NewOperationId と PrepareCreate
        L-->>J: operation と lease
        J->>J: 行を追加し双方向に検証
        J-->>C: Prepared を返す
    end
```

- **初回**　新規要求は元意図が有効、移送が Armed、解除要求なし、元証確定、現在の対象と食品が一致する場合だけ許す。採番直前に世界・スレッド・ティック・`nextSequence` を再確認し、通番が `long.MaxValue - 2` を超えていれば開始しない。`PrepareCreate` には `supply-execution-prepare/` と `applyCause` を連結した原因、`kind=lease`、`identityKey=digest`、外部参照なしの仕様を渡す。[PrepareCreate](../../Source/Core/CoreLedger.cs#L182) 後は操作 entity が Active、操作行が Prepared、結果の lease が Allocated、revision 0 となる。[未確定の lease](../../Source/Core/RationSupplyTransfers.cs#L243) の IdentityKey と CustodyId は両方 null。外部参照のない `before` は結果 1 行だけとし、指紋も確認する。増分は ID 2、entity 2、操作 1、実行行 1、移動した食品 0。`Commit` は呼ばない。
- **再要求**　同一 actor・原因・元証の組なら時計や現在の食品を選び直さず既存行を返す。増分は全て 0。原因の使い回し、同じ移送への別原因は拒否。移行と再読込では明示要求自体を呼ばない。
- **排他**　実行行と元責任、専用接頭辞の操作を双方向に突合する。各行について 14 列を台帳・元証・直接読取と比較し、件数だけが一致する重複、逆向きの孤立証を拒否する。`CancelBeforeMove`、意図取消、`ResumeProof` の解除経路、`CoreLedger.Abort / BeginApplying / Commit` から実行中の責任を崩せないようにする。実行行と解除要求・解除証の併存、実行操作の Prepared 以外は復旧前に拒否し、Recover による正常化を許さない。専用原因を通常 API が作成することも拒否する。従来どおり同一意図の Cancelled 履歴は複数可。Armed 間では都市、対象、供給元、食品を役割横断で排他する。
- **故障**　最初の採番以降の例外は最初の例外、採番済み ID、最後に到達した手順を保持し Faulted とする。ID の巻戻し、例外後の自動再試行、再保存を禁止。`CoreWorldComponent.AllowsWrite` と [CoreLedger.Gate](../../Source/Core/CoreLedger.cs#L63) の双方で同じ健全性判定を使い、古い ledger 参照にも適用する。書込み中は内部の当該要求だけを通し、再入を拒否する。
- **履歴の読込**　現在の隊列や食品が消えていても、正しい過去の移送責任は保持する。新規要求時の実物照合を過去の証明条件へ加えない。実行行のない移送では未確定の disarm は Armed のまま。確定済み解除証がある場合に限り、既存 `Restore` の範囲で段階を復元する。

## 6. 安全な XML とファイル保全

製品と検査器は C# 5、`/langversion:5`、`/warnaserror+` を満たす。製品ビルド時は [Build-1.7.ps1](../../Build/Build-1.7.ps1) の固定コンパイラ・参照構成と照合し、警告のエラー扱いを別途確認する。XML は `System.Xml` のみを使う。外側の保存ファイルと内側の XML 文字列に同じ読取方針を適用し、`XmlSerializer` にも設定済みの `XmlReader` を渡す。

```csharp
internal static XmlReaderSettings CreateSettings(long limit)
{
    if (limit < 1L) throw new ArgumentOutOfRangeException("limit");
    XmlReaderSettings settings = new XmlReaderSettings();
    settings.DtdProcessing = DtdProcessing.Prohibit;
    settings.XmlResolver = null;
    settings.MaxCharactersInDocument = limit;
    settings.IgnoreWhitespace = false;
    return settings;
}
```

`XmlDocument` 使用時も `XmlResolver = null` とし、比較時は `PreserveWhitespace = true`。埋込 XML は一度だけ復号し、未知属性、未知要素、重複する単一要素、不正な名前空間、列挙外の値、末尾の別文書を拒否する。通常の Scribe に渡す前の原本検査と、各所有者が復元する際の検証を両方実施する。既定値の省略は版別の許可表で判定する。

独立検査の外側上限は 134,217,728 文字。製品の初期検査予算案は外側も同値、埋込 1 文書 33,554,432 文字、深さ 256。文字数とファイルのバイト数を混同しない。今回の最大 Core 部分木は約 1,570 万文字であり、小さな交換形式の上限を一律に流用できない。上限超過時は経路、観測値、上限を通知し、切捨てず原本を保全して停止する。長期保存の実測で上限を再評価する。製品では全ファイルの DOM 複製を常用せず、外側は逐次読取、所有する部分だけを比較対象とする。

### 初回保存と切戻し

| 手順 | 成立条件 | 失敗時の扱い |
|---|---|---|
| 1. 原本を固定 | 元ファイル、保全コピー、作業コピー、付随資料、構成一覧、版・ハッシュを試行単位で記録。コピーの照合後に作業コピーだけを開く | 読取中の変化、パスの別名・リンク、既存の出力先を検出したら中止 |
| 2. 保存を予約 | 同じ保存先ディレクトリに一意な新規名を予約。原本・保全先とファイルの同一性が重ならないことを確認。通常保存、上書き、自動保存、終了時保存、改名、再入を制御 | 拒否した要求で成功表示、周期の消費、終了、元ファイル削除を行わない |
| 3. 書出し | `IsReady`、故障なし、`RationMutation` なし、意図・移送・実行の書込みなし。各件数と全証拠を照合し、別名の一時ファイルへ保存 | 空き容量不足、例外、未完了は失敗として保存記録を残す。原本は維持 |
| 4. 完成を確認 | ファイルを閉じ、再読取した版、scope、tick、全項目、SHA-256 を要求と結合。同一ボリューム内で既存ファイルを置換せず確定。別プロセスで E を検査 | `SaveGame` の戻りだけで成功を通知しない。再起動時に未完了記録を検出したら自動採用しない |
| 5. 採用または復旧 | 採用後も原本を保管。復旧時は旧ゲーム・旧 MOD・元 DLC 構成と原本の新しい作業コピーを使う | 版 10 の進行は旧版に反映されないと通知。版の数字だけを書き戻さない |

[保存入口の試作](../P04NativeSaveEntryStage.md) と [完了検証](../P04SaveCallerSafety.md) は通常 UI、外部からの直接書込み、電源断まで含めた一括保証を提供しない。これらの接続を終えるまでは隔離した移行手順だけを有効にする。原本の保持期間に自動削除期限を設けない。

## 7. 実装順とリスク管理

| 順番 | 作業単位と変更候補 | 防止する障害・完了の目安 |
|---|---|---|
| 1 | 版 9 の保存形状と旧版比較器を先に固定。`SaveHeader` の明示版生成、`ModuleCatalogue` の元版照合を切り出す | 原版の偽装と宣言の上書きを防ぐ。版 9 の読取回帰差分 0 |
| 2 | `CoreWorldComponent.ExposeData / Initialize` を採取・検証・復旧・公開に分割。`ModuleLifecycle` と両アダプターに読取専用の検査口を追加 | 相互参照の未解決、誤った世界での採番、二重初期化を防ぐ。故障注入時の公開 0 |
| 3 | [RationSupplyTransfers.cs](../../Source/Core/RationSupplyTransfers.cs#L80) の版 9 固定判定 **3 か所** を分ける。`Core` は現行版かつ Ready のみ、`CheckHistory` と `Validate` は明示的に 9 または 10 のみ | 旧版の検査は可能にし、未知の将来版は拒否。単純な下限制約にしない |
| 4 | 実行準備台帳と二重の書込防止を追加し、`SaveHeader` と Core の ModuleDef を同時に更新。移行の初回別名保存を接続 | 必須表の欠落、古い参照からの書込み、保存完了前の成功表示を防ぐ |
| 5 | 旧 [SupplyTransferProbe](../../Tests/ColonySmoke/Source/SupplyTransferProbe.cs#L98) の 9 固定の期待値を旧版対照用に残し、新版専用の試験を別に用意 | 旧試験の期待値を一括変更して回帰を隠さない。新版保存と別プロセス再読を独立に検証 |

診断は `phase, code, sourceVersion, targetVersion, owner, path, expected, actual, requestId` を必須とする。例として `VERSION_UNSUPPORTED` は適合する読取版の案内、`MISSING_OWNER` は元構成の復元、`PROOF_MISMATCH` は証拠を保全して停止、`OUTPUT_INCOMPLETE` は未採用の出力を隔離する。失敗理由を後の例外で上書きしない。対象箇所別の[変更案](../../work/codex-astra-mega-wave13/629a-check/PatchPlan.md)を併記した。

## 8. テスト計画と合否

以下は実装後の必須ケース。試験結果は 1 件ずつ入力の版・構成、原本と副本のハッシュ、実行版、期待値、実測、差分、終了値、ログ、失敗した試行も含めて残す。

| ID | 入力・操作 | 期待値 |
|---|---|---|
| T01 | 入力 1～10 の各版を 2 回ずつ独立変換。1 の版省略、部分的に欠けたヘッダー、未知版も用意 | 正常 20 試行で履歴増分は §3.3 どおり、10 直読の増分 0。未知版と不完全な入力は保存 0 |
| T02 | 9 の必須表を一つずつ欠落・重複させ、件数、スコープ、別種間の通番再利用、予約量、binding、宣言版を個別に改変 | 元の不整合を変換前に拒否。空への置換、採番、更新は各 0 |
| T03 | 1～9 に新台帳・専用操作・新履歴を個別に混入。10 で台帳なし、空と null の混同、重複、未定義 phase、件数違反、履歴重複、実行操作の Applying、解除要求との併存 | 誤受理 0。正しい新規 10 と移行済み 10 は両方読める |
| T04 | 意図 Prepared / Cancelled、Armed、解除準備中、解除確定、同一意図の複数解除履歴、食品消失、別 actor の競合 | A から B では Armed の責任数不変。B から C の Armed 減少は確定済み解除証による Cancelled への復元分に限る。履歴は残り、現在不適格なら新規要求だけを拒否。未確定証の暗黙 Commit 0 |
| T05 | 実行行 2 件の各 14 列を 1 列ずつ改変。さらに 1 行重複かつ 1 行欠落、逆向き孤立、元証交換 | 少なくとも単独改変 28 件を全拒否。件数の一致だけでは通らない |
| T06 | 初回明示要求、同一要求の反復、別原因の再要求、保存・別プロセス再読・再要求、取消・中断・確定の試行 | 初回だけ ID が 2 増加。以降増分 0。実行証 1、責任保持、実物移動 0 |
| T07 | 通番が `long.MaxValue - 2`、`long.MaxValue - 1`、`long.MaxValue`、採番直前の時計・通番変化、採番 1 件後、Prepare 後、行追加後、照合中に失敗を注入。取得済み参照で再度書込み | 残り 2 ID なら発行後に上限、残り 1・0 なら発行 0。採番前の拒否は副作用 0。採番後は状態を保全し書込・保存を拒否。再入成功 0 |
| T08 | Applying の事前状態一致・不一致、未完了占領、各輸送段階、隊列 1 件と WorldPawns 登録の正常例、未登録・複数隊列・保管との重複の異常例、マップ・保管の個体と食料明細 | 異常例は採用 0。正常例は A と B の業務差分 0。B と C の復旧だけ記録。再読時に同じ効果を二重計上しない |
| T09 | World・Colony の不足、payload だけの所有者、未知属性、DTD、外部実体、巨大入力、改行、空文字、型名衝突 | 未対応状態で保存 0。空文字と null の入替え 0。既存の文字列を二重に復号しない |
| T10 | [Stage 2 の 17 キー](../../work/stage2-legacy-save-1219/LegacySaveMigrationReport.md) の既定値、非既定値、旧原本 1 ファイルで対象のある 16 キーと、順応を付与した別試行での残り 1 キー、食料予測時刻、祭典得点、日次境界 | XML 上の省略と復元した値を両方検査。次回案件日は 2、リストは空、順応の未指定は null。日次更新の重複 0 |
| T11 | worker での生成、参照未解決、二重 Update、別世界の参照、通常保存と自動保存の競合、容量不足、保存中断、改名衝突 | 待機から採用は 1 回。失敗時の原本変更・成功通知・未完了出力の採用 0 |
| T12 | Base、各単独 DLC 4 通り、全 4 DLC の 6 構成 × 日本語・英語 × 2 世界モード | 1 ゲーム版につき 24 組。各組で旧版入力、新版別名保存、別プロセス再読、再保存を照合。8 開始シナリオと Base 星墓の 9 例も別に回帰確認 |
| T13 | 既存の旧版 4 原保存と付随資料、人物保管・Colony・実物輸送の多段保存、100 回の再読込と保存の反復 | 原本の出所を確認し全項目比較。履歴肥大、未説明の ID 増、所有の重複、数量損失は各 0。所要時間と最大メモリーを入力規模別に残す |

**採用条件**　警告・エラー 0、全必須ケースに期待値と実測あり、保護対象の未説明差分 0、異常系の誤受理 0、原本変更 0、未完了保存の採用 0。実ゲーム試験は既存の隔離・直列起動手順を使用し、原本、全項目、全ログ、失敗記録を独立に照合する。試験未実施、資料欠落、検査器の失敗を成功へ繰り入れない。

## 9. 今回の独立検査

[検査器](../../work/codex-astra-mega-wave13/629a-check/Projection.cs) は C# 5、警告をエラー扱いでコンパイルし、外部のゲーム DLL を参照せずに実行した。入力は保存済みファイルを読取専用で開き、Core の XML 部分木の複製だけをメモリー上で変換した。[入力別の記録](../../work/codex-astra-mega-wave13/629a-check/observations.tsv) と [検査手順](../../work/codex-astra-mega-wave13/629a-check/PatchPlan.md) を参照。

| 指標 | 実測 |
|---|---|
| 入力 | Stage 2 原本 1、Stage 5 の Day15 9、人物保管 6、Colony 3、実物輸送 5、六国家 3。計 27 ファイル、異なる SHA-256 が 27 |
| 世界モード | `vanilla` 24、`six-nations` 3 |
| XML 上の件数 | entity 延べ 418、操作延べ 213、保管住民延べ 6、補給移送 0。各保存時点の合算であり、固有の資産数とは区別する |
| Core 部分木の `OuterXml.Length` | 1,905～15,699,661 文字 |
| 4 差分の逆投影、2 回目の適用、入力ハッシュの再照合 | 各 27 / 27 一致 |
| 1 入力につき 12 種類の破損を注入 | 計 324 / 324 を想定した理由で拒否 |

この検査は版 9 とそこから作った空台帳付き版 10 の構造に限定した。補給移送の記録は全件空であり、非空の Armed、実行準備、参照解決、所有の実地確認、Scribe の出力、復旧処理、全モジュールの意味検証は実測に含まれない。初回の製品受入れでは T04～T08 を省略できない。

## 10. 表示名の固定

表示名をセーブの識別子にしない。言語変更で scope、文化キー、Def 名、操作原因、証拠は変化しない。画面と試験資料では次の対応を用いる。

| 日本語 | 英語 | 日本語 | 英語 |
|---|---|---|---|
| 星墓 | Starmound | 鉄樹 | Irontree |
| 炉 | Forge | 白冠 | Whitecrown |
| 潮環 | Tidering | 空標 | Skymark |
| 還元群 | Reduction Swarm | 継承圏 | Inheritance Sphere |
| リラ・継ぎ手 | Lira, the Inheritor | この星の家 | Home on This World |

