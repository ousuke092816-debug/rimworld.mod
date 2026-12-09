# 継承圏 — 制作の現在地（2026年12月10日更新）

## 2026-12-10 開発基準更新・新開発体制への移行

ユーザー指示により、開発・検証基準を Steam 実装版 **RimWorld 1.7.5033 rev1153**（WaylithCLR / .NET 10.0）へ移行し、マルチAI 3段階推論ルーティング体制（[WorkflowMultiAI.md](WorkflowMultiAI.md)）へ切り替えた。

- **新ビルド検証（1.7.5033 rev1153）**：[Build-1.7.ps1](../Build/Build-1.7.ps1)（C# 5 `/langversion:5`・固定 `csc.exe`・30参照）により、`Core` / `World` / `Colony` および Smoke 3種（計6ターゲット）の診断 0 コンパイル成功を確認。実機起動・保存互換・UI描画・4 DLC 動作確認はこれから実施（完成・1.7正式対応宣言は未完、製品管理番号 **0.4.17**・完成率見積もり据え置き）。
- **マルチAI 3段階ルーティング**：Tier 1 最難関＝Antigravity（Neon High）＋必要時の Web 版 Gemini（GitHub `ousuke092816-debug/rimworld.mod` および [Export-GeminiBugfixBundle.ps1](../Tools/Export-GeminiBugfixBundle.ps1)）、Tier 2 中間＝Codex CLI（`gpt-6.1-terra` / [Invoke-CodexTerra.ps1](../Tools/Invoke-CodexTerra.ps1)）、Tier 3 軽量＝ローカル AI（`rimworld-local`：通常 Saluki／フォールバック Qwen）。
- **旧基準 1.7.4982 rev1280 の保全**：WarmStep2（Run-002 / Build-006、独立レビュー 016 制限付き PASS）アーカイブおよび ColdStep1 018 封印環境は未改変のまま履歴保全。

---

### 履歴記録（2026年10月27日〜11月時点）

このファイルが制作状況の正本。2026-10-23に[読み込み量を抑える運用](TokenEfficiency.md)を導入した。ゲーム側の進捗・試験判定は下記から変更していない。入口3資料の同文複写は終了。

2026-11-13 09:41:09 UTC、ユーザーの停止依頼により automation-3 を **PAUSED** に変更し、保存状態を確認した。承認済み改善は未完で、再開点は下記の最新stageに保持している。

2026-11-09：ユーザーの明示依頼で、この新チャット向け自動フォローアップ `automation-3`（継承圏の承認済み改善を継続）をACTIVE/15分で新規作成した。その後ユーザー依頼で一時停止し、再開依頼を受け **ACTIVE** に戻した後、2026-11-10のユーザー依頼で **PAUSED** にした。その後、2026-11-11 13:00:56 UTC更新の実設定は **ACTIVE** と確認した。変更操作主体はチャット上未確認。一時停止の更新時に名前・指示が文字化けしたため、再開時に会話中の元指示と名前を復元し、ACTIVE・15分・通知設定・対象chatと文字化けのない保存状態を確認した。継承圏に重複する有効設定は作成時にはなかった。旧104-salukiは削除済みのまま。毎回本書から最新stageを読み、完了済み作業を再実行せず、承認済み改善と最終報告の完了後に停止する。通常の実行通知は抑制する設定 `failed_runs_only`。ユーザーの報告方針は意味のある完成・失敗・判断依頼のみ、作業中・変化なしの定期報告なし。既存の保全・独立レビュー・試験手順・固定基準・完成率と未達判定を維持する。

**2026-10-26の「制作を続けて」で制作を再開。自動再開104-salukiの実設定は2026-10-27確認時点でACTIVE/15分（今回設定変更なし）。** 以前の「一時停止」記載から実設定が変わっているため、現在は実設定を基準にする。[ローカル文書24件](LocalPreparedTasks.md)はprepared-20261026-docs-v3の終了記録で24/24終了、形式候補21/保留3、全件Sol確認待ち。旧v2の接続失敗・回答0件を保持し、完了済み生成を再実行しない。製品や完成率はこの候補数から変更しない。

追加で連携/スキルをプロジェクト内で絞り、[準備・XML差分・消費観測](../Tools/Workflow/README.md)を導入。37自己試験・7統合確認。初期のモデル比較3課題から、後述の能力再評価へ進んだ。四DLC coldは実施して失敗を記録済み。製品の完成率は据え置く。

Salukiのcontextを32768へ拡張。入力は用途別に候補3000・ログ/報告10000・コード案20000文字。20項目と長文の末尾到達を確認し、ログ整理の根拠なし推測への指示も補強。記録は作業ルートwork/saluki-context32k-20261023。製品工程の進捗は変更なし。

追加した補助の[実動確認](AssistanceVerification.md)を実施。101自己試験と5境界拒否確認、実ログ全1,873行の復元、65終了記録の来歴、固定Prepared入力のhash、実台帳のXML調査、読み取り専用の関数本文取得を確認。翻訳の「一人→1人」による保守的な保留とSerena初期索引の待機警告を記録。初回の確認スクリプトの誤りも保全して別試行で訂正。稼働中の一覧・製品を変更せず、新しいcold/Native成功とは扱わない。

開発基準は **RimWorld1.7.4982 rev1280固定**、更新追従は完成後。製品 **0.4.17**、全体約20％（15〜25％）・P04約60％の従来見積もりを維持。試験件数や草案数から完成率を上げない。[全体工程](OverallProgress.md)／[固定基準](DevelopmentBaseline.md)。

## 今回完了したこと

**Royalty・Ideology・Biotech・Odyssey有効の実ゲームで、非空の補給準備・同原因再実行・競合操作拒否を確認し、Rootと独立担当の原本レビューを完了した。** Anomalyは無効。

- Native17484正常exit0、wrapper20276完全終了0。新Runtime2698を1コピーだけ用意し、元Runtime2696・通常設定/セーブ・12保全根・過去証拠を保持。両担当がNative後の現物も照合。
- 専用fixture3体をArmed保存前に生成し、元72体→75体。生成段階のallocator65→79と、Prepared作成79→81を区別。最終entity80/op40/Prepared1。
- 同原因replay2回・競合拒否5経路。Armed→Preparedは厳密な追加差分、Prepared→Replayは全Core・全75Pawn・全Caravanの完全一致。食品6個/HP50/元source所有者を保持し、実配送はしない。
- 最初の外部監査は既存community revision2→5で失敗。公開登録3操作の各revision・独立fingerprint・spec参照・commitを証明したV2監査を追加。Armed前だけの正確な変更として承認し、他の旧ledger全fieldは完全一致。元失敗・全保存・旧Verifier/Sealを保持し、ゲーム再実行・原本修復はしていない。
- 純粋試験は入力境界25項目と登録revision証明11項目。Build Attempt004成功、最初のcompile失敗と中間版も保全。

正式checkpoint：`work/rimworld17-four-dlc-fresh-prepared-stage/WarmPreparedCheckpoint-20261022.json` **784DAC9F…**。Root **570AEA3A…**／独立 **E1A5294B…**／外部 **58B93820…**／登録証明の独立レビュー **68905D45…**。

## 検証の限界

raw1873行（Ordinal405種類）とprivate全文copyを両担当が確認。ERROR0、WARN259（shutdown allocation247を含む）。描画やメモリー解放の正常性を意味しない。private原本はAppContainer閉鎖後に再読取できず、閉鎖前capturedOriginalと一致する封印済み全文copyで結合した。

生成前72Pawnの内容や全Colony/全世界の完全一致、全proof specificationの包括監査、cold読込、実配送、通常UI/HAR描画、DLC固有進行、旧1.6互換、製品統合と1.7正式対応宣言は未完。

## 次の作業

[196・PolicyのDef型付き照合](../../../work/rimworld17-policy-def-origin-stage/NextSession-196.md)で保存済み374件から確認した2型をSource-019で網羅し、固定32参照でビルド成功。次はPolicyと在庫の追加観測の独立レビュー。実測は未実施。

[195・在庫グループのDef来歴](../../../work/rimworld17-policy-def-origin-stage/NextSession-195.md)をSource-018に追加し、固定32参照でビルド成功。グループ・既定薬・候補薬の所属と型付きDefDatabase、初期化前後の参照を別XMLに記録する。残りはPolicyのThingDef以外の型付き照合、独立レビューと実測。

[194・PolicyのDef来歴の試験ソース](../../../work/rimworld17-policy-def-origin-stage/NextSession-194.md)を実装し、Source-017を固定32参照でビルドした。別XMLに前後のパックID・ルートとThingDefの参照一致を記録する。残りは在庫グループと他のDef型、独立レビューおよび実測。

193の採取位置確認で、Source-015のPolicy値3148行が前後一致し、食品 `MealSurvivalPack` のPolicy内参照番号も一致した。既存の採取が参照同一性を含む範囲を特定し、追加対象を同時点のDefDatabase・fixtureとの参照照合とロード元パックに絞った。

[193・Def来歴の追加観測仕様](../../../work/rimworld17-policy-active-mod-list-stage/NextSession-193.md)を保存。固定版のPEでDefの公開ロード元フィールドとパックのID・ルート取得子を確認し、Policy・在庫グループの参照照合を設計した。実行時の観測は未実施。

192の追加照合で、実行時の在庫グループ `InventoryStockGroupDef/Medicine` の既定薬と候補順が固定RuntimeのCore XMLと一致。型を含む照合が必要で、ロード元パックと前後のDef参照は未記録。Policyと在庫グループの追加観測項目を同じstageに保存した。

最新は[192・PolicyのDef観測](../../../work/rimworld17-policy-active-mod-list-stage/NextSession-192.md)。Source-015の保存済みPolicyではDef名の投影374行が前後一致。試験用食品 `MealSurvivalPack` の宣言を固定Runtime内のゲーム本体Coreに確認した。実行時のDefのロード元と参照同一性は未確認。NativePass=false、LiveGraphBound=false。

最新は[191・四DLC試験用の有効MOD一覧ガード](../../../work/rimworld17-policy-active-mod-list-stage/NextSession-191.md)。Source-016で12件を要素・順序ごとに照合し、固定コンパイラで受理2件・拒否16件を確認。C#5・固定32参照でのビルドとガード変更の独立静的レビューを完了した。Source-015の記録から旧Guard通過は確認できたが、Guard時点のID列は要素別に記録されていない。次は既存Policy観測で対象Defをロード元MODまで追える範囲を確定する。NativePass=false、LiveGraphBound=false。

**四DLC cold試験を実施し、Native22836/wrapper26676はphase1で失敗（両exit1）。** Root V2・独立監査と `work/rimworld17-four-dlc-prepared-cold-stage/ColdFailureCheckpoint-20261023.json` を保存。台帳とPrepared表は一致するが、fixture3体とCaravan111が非一致。75ID/72体完全一致・全age不変・食品6/HP50保持。replay未到達。失敗を合格へ修復せず、原因調査と修正はSaluki能力試験後に進める。

能力評価後、固定本体を静的に調べ、psyfocusの初回設定、携行薬設定の作成、参照リストのnull→空化、StoryStateの人口登録を確認した。新規fixtureのArmed前に公開APIで初期化する候補はC#5/固定32参照でコンパイルのみ成功。独立候補レビューも完了し原因対応を支持するが、新規性・所有権・全DLC・主スレッド等のcaller条件と完全な監査が必要と指摘した。正式な新Source/ゲーム起動の承認ではない。詳細 `work/four-dlc-cold-initialization-investigation-20261023/NextSession.md`。ゲーム未実行。

- MOD識別子の選択調査は `work/rimworld17-policy-u4-call-observation-stage/NextSession-190.md` で完了。固定1.7.4982本体では、形式不正でも登録済みで設定の有効IDと一致すれば選択を通り得る。Source015四DLCの設定12件と対応するAbout.xmlは全件形式適合、読込ログにも同じ12件を確認。この問題で製品3モジュールの修正は不要。新しい試験用Guardでは `|` 連結比較を順序付きの要素比較へ変更する案。旧試験は保持、形式不正MODの実起動やGuard時点の実IDは未観測。
- 先行 `work/rimworld17-policy-u4-call-observation-stage/NextSession-189.md` では、固定本体のInit内で形式不一致の非空IDが保持され得ることを確認。残りは実RunningModsと版・時点間同一性、load/Def解決、依存認証・取得実装・実call・外部来歴・安全取得。先行168のenum Pawn値も未証明。ゲーム起動条件未充足、NativePass/LiveGraphBound=false、製品0.4.17・完成率据え置き。
- 先行するpostrun原本保全は `work/rimworld17-policy-wire-order-stage/NextSession-011.md`／PostRunPhysicalCheckpoint015。Root・独立が各30根/protected141、Runtime2700/SaveData264、失敗payload54、実PEとprivate copyを確認。旧collectorのafter不明はFAILEDのまま。新Native/collector再実行なし。
- raw/時刻調査は `work/rimworld17-policy-wire-order-stage/NextSession-010.md`。Source015の指定raw2fileを独立確認し、Steam・互換version・画像・終了時allocation警告を未解決として記録。準備→再実行の1イベント差は実時間値として保持し、固定本体が条件次第でポーズ中も更新しうる構造を静的確認（今回の数値因果は未測定）。失敗した旧collectorをPASSにせず現物保全を確認する新readonly候補は独立静的審査中。NativePass=false・全field/世界因果は未完。
- raw確認の詳細は `work/rimworld17-policy-wire-order-stage/NextSession-009.md`。前回の利用上限で中断したraw確認を再開し、Rootが247件の終了時メモリー警告の原本値とframe、private log全文copyを照合。独立raw原本レビューを依頼中。準備→再実行は各752512 XML eventを全項目比較し、実セーブ原本の操作時間値1か所の差を記録（除外なし・原因調査中）。これは限定確認であり、描画/メモリーの正常性やNativePassは未証明。ゲーム/collector/差分再生成はしていない。
- 開始点とraw分類は `work/rimworld17-policy-wire-order-stage/NextSession-007.md`／RootNavigationRawPartialReview015。新両静的承認後、184原本pinとfresh実host全417rowを厳密確認し、新readonly開始点を一度記録した。旧収集失敗は保持。既存raw1874行を文法分類し19headerの意味を読み始めたが、全frame/原本の正式意味レビューは途中。**ゲーム/collector/差分再生成なし・NativePass=false。** 次は残raw/private原本と全差分fieldの因果・包括保全を両担当で確認する。
- 再利用判断は `work/rimworld17-policy-wire-order-stage/NextSession-006.md`／RootReadonlyFailureReceipt015。独立担当も旧collector閉鎖失敗を確認しFAILを維持。174pin・全7差分の全文copy/hash/件数とRawIndex復元一致を確認し、既存データを新readonly原本監査のnavigationとして条件付き再利用可能と判断した。**collector/差分の再生成は不要。** 未知PIDは特定不能、後観測で遡及PASSにしない。次は失敗summary/全原本pinとfresh実host全閉鎖を束縛する新原本監査契約へ。NativePass/包括意味監査は未完。
- 失敗記録は `work/rimworld17-policy-wire-order-stage/NextSession-005.md`。新readonly collectorを両静的承認後に一度実行し全7保存差分を取得したが、最後のhost確認でPowerShell命令行が欠測し **FAIL_OR_INCONCLUSIVE/exit1**。全54file約3.12GBと失敗summaryを保全し、同じ差分を再生成しない。後の別host確認は全閉鎖を示すが元欠測を遡及PASSにしない。元不明PIDは特定不能で、独立失敗レビューを依頼済み。次は取得済み原本の再利用条件と新readonly監査契約へ。ゲーム再起動/copyなし・NativePass=false。
- 前回のwire確認は `work/rimworld17-policy-wire-order-stage/NextSession-004.md`／NativeSidecarCheckpoint015。Source015を新両静的/両現物レビュー後にRoot actual AppContainerで一度実行し、Native18484/wrapper10612が七保存・25証拠へ到達して正常exit0、実host全閉鎖。新sidecarは旧sealed strict検査をexit0で通り、両担当が全metadata/10member/raw label/順/参照・前後phase以外bytes一致を原本確認した。**出力順修正の実wire一致だけを確認。NativePass/LiveGraphBoundはfalse。** copy/Nativeを繰り返さず、現在のSource015 raw/XML/PE/全field/全保存差分/全保全の新readonly原本監査へ進む。Source014拒否と全旧証拠は保持。
- 起動時点は `work/rimworld17-policy-wire-order-stage/NextSession-003.md`。Source015の両現物31spec/protected141と新launch両静的レビューが完了し、実host game0/wrapper0後にRoot actual AppContainer wrapper015を一度呼び出して終了待ち。**再copy/再起動禁止。Native合格は未判定。** 再開時は実プロセスとRun001の原本statusから進む。
- 準備時点は `work/rimworld17-policy-wire-order-stage/NextSession-002.md`。Source015の新preparerを両静的レビュー後に一度実行し、専用Runtime2700を1コピー準備してexit0。元F11/Source014全stageを含む31spec/protected141等を保全し、Root現物確認は完了、独立現物確認を依頼中。**copy/preparerを反復しない。新Nativeは未起動・NativePass=false。** 次は両現物の受領と新launch controllerの両静的承認へ。
- 先行Source015は `work/rimworld17-policy-wire-order-stage/NextSession-001.md`／RootSourceContract015。Source015はfield出力順の1置換と専用stageの1置換だけで、他17単位不変。固定32/C#5 compileexit0、実raw由来48fixture・24順列をstrict検査し1受理/23拒否、独立確認も完了。取得draft001の出力契約source誤結合は別draft002へ訂正し、旧版を保持。両静的レビューを束縛するauthoring限定sealを作成。**Runtime未準備・新Native未実施・NativePass=false。** 次は新準備controllerの両静的レビューから進む。Source014の拒否や未完の正式原本監査をこのoffline結果で合格にしない。
- 前回Source014は `work/rimworld17-policy-membership-caller-stage/NextSession-003.md`／NativeSidecarFailureCheckpoint014。新controllerのRoot・独立静的レビュー後、実host/wrapper0を確認し、Root実AppContainerでSource014を一度実行した。Native26080/wrapper39244は七保存・25証拠へ到達し正常exit0、保全error0、private rawコピーと実host全閉鎖を記録。**ただし閉鎖後の厳密sidecar検査はexit2で拒否。** 実出力のfield順がfoodRestrictions,id,label,filter、封印済み期待値がfoodRestrictions,filter,id,labelで一致しない。元出力・封印期待値・拒否結果を保持し、順の例外や差替えで合格へ直さない。新しいproducer修正候補と独立原因レビューへ進む。一Runtime2700・今回Native・準備・旧Source013 Native36716を反復しない。NativeStarted=trueだがNativePass/LiveGraphBound=false。新raw/XML/PE/全fieldの両正式レビューとloaded由来/shared内部/同call・U2/U4/U5は未完。
- 旧observer型を保持し、新規fixtureの初期化はArmed以前にだけ行う。cold側は新生成・配送・新Prepared作成を禁止し、既存原因のreplayだけを許す。
- 新しい入力→Before→Replayの全Core/Pawn/Caravanを厳密比較。全保存差分は別記録。field例外や証明の修復で一致させない。
- Source/build/静的Root・独立レビュー→Runtime1コピー→prepared現物レビュー→host0/先行wrapper0→Root AppContainer直列→wrapper全閉鎖/privateコピー→原本raw/XML/PEの正式レビューを維持する。

旧warm・完了済みDLCなし試験・空表移行matrixを単純に再実行しない。新規初期化fixtureの試験は別stage・別証明にする。

## 保持した先行成果と制作方針

DLCなし取消cold **1305CAEB…**、Prepared stable cold **4A3E40C5…**、warm **F2F3E3D…**、空表Core9→10 matrix **7FDA4965…** はそのまま保全。旧1.6住民入りRun001〜004/certificate不一致、元warm→初回cold完全一致失敗は未解決記録を維持。

六文化HAR種族・建築・武器の個別導入、六国家と還元群、外交・地域・四段階都市・首都・占領/退避/奪還、六文化＋混成開始、定住・直接2〜3都市＋多数委任、約300遺伝子、外観M1〜M6男女Species-v10-stronger、Sol中心を維持。

## ローカルLLM

追加104件は98候補・6保留で正常終了（queue_done）。[Saluki能力再評価・担当判断](SalukiCapabilityReport.md)を完了。Saluki72回答、Qwen選択12回答、別条件の思考6回答と、既存29件の原本照合を記録。曖昧なlong-01は除外。通常の短い文案はSalukiを継続するが、正式な試験設計・移行・実ゲーム・証拠監査・統合はSolに残す。実GGUFは配布元SHA256と一致。

新回答検査器と厳密な文字コード確認を追加し、18単体試験・5 CLI境界確認、実raw175065bytesの可逆照合を完了。旧104終了記録は全hash不変。新6件の試運転は形式候補5/保留1だが、意味で不採用の案も残るため自動採用しない。詳細 `work/saluki-capability-reassessment-20261023/RemediationCheckpoint-001` と [新検査器の指示](../Tools/LocalAssistance/INTAKE-V3.md)。新しい推論は終了済み。旧CurrentPlanの完了一覧を再開しない。

[改善点修正](AssistanceRemediationPlan.md)の残りは四DLCの新caller実装と正式な再検証等。保全走査は一Runtime2700ファイル/約1.09GBの全hashを約3.70秒と実測し、同じ入力内の重複2750参照も確認。1回/キャッシュ影響あり、全保全時間や節約量は未測定で、検査の省略はしていない。Serenaの30秒待機は導入済み依存の固定処理まで調査し、未確認の設定変更はせず4読取ツール/rg代替を維持。自動フォローアップ `104-saluki` は評価を反復せず、残る改善と報告を終えて停止する。

導入履歴：旧160件も処理終了、151草案の形式検査通過・9件Label format保留。[追加104件](LocalAdditionalAssignments.md)は草案整理54・翻訳17・XML雛形18・試験ケース6・限定C#案3・HAR素材台帳6。初回失敗と全成果を保持し、正式レビューの代替にはしていない。旧監査提案の人数/Armed基準の誤りも不採用として保全。[運用](LocalAssistance.md)／[旧一括依頼](LocalBulkAssignment.md)。

直前の引き継ぎ資料はDocs/Historyへ保存。通常設定・セーブ・過去ZIP・全旧証拠を削除していない。
今回の[確認済み制作報告](../../../work/rimworld17-four-dlc-fresh-prepared-stage/CompletionReport-Checked.md)はローカル草案をSolが原本と照合・修正したもの。草案と採否記録も保持。










