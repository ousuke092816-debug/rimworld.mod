# 継承圏の出荷 CI 設計書

Wave 13 / Batch 634a・634b　2026-12-19　設計版 2

**出荷ボタンを押すと、通常ビルドとオフライン試験の後、固定した配布用 3 DLL とデータで全実機試験を直列に実行し、検査済み ZIP と追跡可能な証拠一式を一つずつ残す。** 候補確定前の失敗時の出荷候補は 0 件。対象は Windows の専用実行機で完結するローカル CI とする。外部への送信、Workshop 公開、Git 操作、通常セーブの更新は行わない。

本書の「現行」は読み取った実装または過去の実測、「設計」は新設する契約を示す。下記の入口、型、終了コードは実装予定。今回の検証範囲は末尾に記す。

## 1. 出荷単位と根拠

|判断点|採用する基準|根拠と区別|
|---|---|---|
|対象版|継承圏 0.4.18、Steam RimWorld 1.7.5041 rev1065、WaylithCLR / .NET 10.0、`0.4.18-rw1.7.5041`|[開発基準](../WorkflowMultiAI.md)の 1.7.5033 rev1153 は固定コンパイラと参照方針の根拠。[現況](../CurrentStatus.md)と[要約](../ContextSummary.md)の Stage 2・5 で使用した実機版を今回の出荷設定に固定。スクリプト名の末尾から版を推定しない|
|起動構成|S01〜S07 を全件実行し、Live08／09 を追加|[実機手順](../NativeSmokeTestRunbook175036.md)の第 8 項は旧セーブ。[Stage 2](../../work/stage2-legacy-save-1219/Results.md)で 7 構成、[Stage 5](../../work/stage5-scenarios-1219/EightScenariosReport.md)で S01・02・07 を実測。両記録の合算による出荷判定は禁止|
|新規開始|4 DLC 日本語 8 件と Base 日本語の対照 1 件|8 個の ScenarioDef を 9 条件で試す。同一の星墓を 2 条件で使う|
|互換性|schema 9 内の欠損 17 キー、p1／p2|[移行記録](../../work/stage2-legacy-save-1219/LegacySaveMigrationReport.md)に合わせる。他の schema 番号や全旧版の互換性は保証範囲外|
|成果物|`InheritanceSphere_0.4.18-rw1.7.5041.zip` と別置きの証拠|[配布手順](../Release/ArtAndReleaseChecklist_JA.md)に従う。画面目視、長期負荷、独立レビュー、正式検収の結果は独立した欄に残す|

対象 DLC の順序は **Royalty / Ideology / Biotech / Odyssey**。Base は追加 DLC 0 件を表す。表示名の固定辞書は [CanonicalLocalizationTermLockModel](../../Source/Core/CanonicalLocalizationTermLockModel.cs) の次の 10 対。識別子の文字列は原本どおりに保持し、日英表示への変換時だけこの辞書を使う。

|日本語|英語|日本語|英語|
|---|---|---|---|
|星墓|Starmound|鉄樹|Irontree|
|炉|Forge|白冠|Whitecrown|
|潮環|Tidering|空標|Skymark|
|還元群|Reduction Swarm|継承圏|Inheritance Sphere|
|リラ・継ぎ手|Lira, the Inheritor|この星の家|Home on This World|

## 2. 入口と完了の意味

専用機の手動ジョブ `ReleaseCandidate` を 1 回選択する。登録時に承認済みの入力一覧と出荷設定を固定し、実行時に任意のコマンド、スクリプトパス、対象ブランチ、検査省略フラグを渡せないようにする。ローカルで再現する場合の同じ入口を以下とする。

```powershell
powershell.exe -NoProfile -NonInteractive -File Tools\ReleaseCi\Invoke-ReleaseCi.ps1 -Mode Candidate -Profile rw175041
```

`Plan` は入力と計画だけ、`Replay` は保存済みの証拠の再計算だけを行う。既定値は `Plan`。`Candidate` のみ実機と梱包を許す。未信頼の変更要求を専用機で自動実行しない。CI 側の同時実行数は 1、実行中の取消による置換は無効。ジョブ終了時の表示は状態、失敗工程、最初の相違点、証拠の相対パス、候補があれば ZIP の SHA-256 とする。

```mermaid
flowchart TD
    A["版・排他・入力保全"] --> B["通常ビルドと単体試験"]
    B --> C["生成・補完・配布用 DLL 固定"]
    C --> D["S01 から S07 まで順に検査"]
    D --> E["Live08 保存と Live09 再読込"]
    E --> F["8 シナリオと Base 対照"]
    F --> G["旧セーブ p1 と p2"]
    G --> H["全記録とステージを再照合"]
    H --> I["非公開領域で ZIP 作成・検査"]
    I --> J["隔離準備と候補の確定"]
    J --> K["独立レビュー・目視・負荷・正式検収"]
    X["候補確定前に失敗・中断"] --> Y["原本保全・後続停止・候補なし"]
```

正常経路の起動数は **7 + 2 + 9 × 2 + 2 × 2 = 31**。2 回一組の試験が 12 組あり、保存側と再読込側は別プロセス。隔離準備は 0 起動。失敗時の自動再試行は 0 回。全 31 件の成功に加え、静的監査、保存比較、梱包、隔離準備の全条件がそろった状態を `CANDIDATE_VERIFIED` とする。

```mermaid
stateDiagram-v2
    [*] --> Planned
    Planned --> Running
    Running --> Failed
    Running --> Interrupted
    Running --> Sealed
    Sealed --> Interrupted
    Sealed --> CandidateVerified
    Sealed --> Failed
    CandidateVerified --> Accepted
    CandidateVerified --> Rejected
    Failed --> [*]
    Interrupted --> [*]
    Rejected --> [*]
    Accepted --> [*]
```

`Sealed` は ZIP と全証拠の目録を閉じた時点。再読取照合後だけ候補を確定する。図の `CandidateVerified` を台帳で `CANDIDATE_VERIFIED` と表す。確定後の却下では証拠と ZIP を保持し、配布を禁止する。`Accepted` には同じ ZIP ハッシュと証拠目録ハッシュに対する別担当の原本全文・全フィールド照合、[画面確認](../PlaytestChecklist175037.md)、長期負荷の記録、最終検収者の承認を全て要する。承認は別台帳への追記とし、候補生成ジョブは承認権限を持たない。欠測は `NOT_RUN`、却下は `Rejected`。どの状態でも自動公開しない。

## 3. 実装境界

### 3.1 既存コードを使う位置

|現行の型・関数|使用目的と限界|
|---|---|
|[InheritanceReleaseAuditor.AuditStandardCoreSuite](../../Source/Core/ReleaseReadinessAuditModel.cs) と `ComputeManifestBundleDigest`|モデル上の内容監査。版引数は明示する。返すダイジェストと実 ZIP の SHA-256 は別に保存|
|[ReleasePackagingPlannerModel.ValidateLoadOrder](../../Source/World/ReleasePackagingPlannerModel.cs) と `LoadFoldersXml`|前者は依存順を検査する。後者の `1.7/DLC/` は計画用。実物は補完後の Core と World の `v1.7` 配下でルートと条件付き `Compat/` の順序・条件を確認し、About、実効構成、ZIP と突合|
|[FinalReleaseReadinessV2Auditor.EvaluateGeneratedXml](../../Source/World/FinalReleaseReadinessV2Model.cs)|生成計画とディスク上の XML の突合。`EvaluateCompleteSuite` の既定経路の証拠不足を成功に変換しない|
|[NativeSmokeTestScenarioMatrixModel.Scenarios](../../Source/World/NativeSmokeTestScenarioMatrixModel.cs) と `PlayerLogVerdictParser.Parse`|純粋モデルでは単独 DLC が英語、旧セーブが Base 英語。実行表には現行の隔離スクリプトの日本語構成を採用し、差を検出する回帰試験を置く。モデルの S07 相当が掲げる新規開始・保存・再読込・1,000 ティックは S07 の起動成功から推定しない|
|[NativeSmokeMatrix.Verify](../../Tools/NativeSmokeMatrix.cs)|実際の有効フラグ、全対象 Def の ConfigErrors、`CulturalHubHint` の翻訳と件数を検査|
|[SaveSchemaMigrationAuditor.EvaluateMigration](../../Source/Core/SaveSchemaMigrationAuditModel.cs)|記述子の事前検査。引数順は source、Core、Colony、World。ゲームのヘッダー値やモジュールスタンプを位置だけで転記しない。実セーブ復元の根拠は第 7 節|

### 3.2 新設する契約

制御は `Tools/ReleaseCi` の PowerShell、判定は同配下の独立 C# 5 ライブラリ、試験は `Tests/ReleaseCi` に置く。ゲーム DLL への依存追加は 0。実機フックだけを隔離プローブとして別コンパイルする。下表の型名は新設名。

|所有者・呼出し|入力|出力・必須不変条件|
|---|---|---|
|`Invoke-ReleaseCi.ps1` / `New-RunContext`|Mode、許可済み Profile|`RunContext`。一意の runId、UTC、作業根、入力と設定のハッシュ、実行機の排他ハンドルを一度だけ作る|
|`ReleasePlan.Create(ReleaseProfile profile)`|版、必須工程、試験表、制限値|順序固定の `GateSpec[]` を持つ `ReleasePlan`。ID 重複、欠番、未知の構成を起動前に拒否|
|`Invoke-GateProcess`|実行ファイル、配列引数、作業先、期限|`ProcessReceipt`。PID、開始・終了 UTC、単調時計の経過、終了値、期限超過、原文 2 系統とハッシュ。例外でも保全|
|`StageInventory.Verify(string root, string manifestPath)`|3 MOD と最終目録|`StageReceipt`。パス集合、サイズ、SHA-256 が全件一致した時だけ stageId を発行|
|`SmokeVerifier.Check(GateSpec spec, ProcessReceipt receipt)`|設定 XML、原ログ、判定 JSON|`GateResult`。実効構成、版、ヒント 4 値、マーカー、終了値を照合|
|`ScenarioVerifier.Check(ScenarioCase spec, ScenarioSaves saves)`|定義、初期状態、日別記録、Day15・Loaded・Day16 の 3 保存物|開始人数、資源、物語、日数、都市、同時刻比較の明細|
|`LegacyVerifier.Check(LegacyCase spec, SaveSequence saves)`|原本と 3 世代の保存物、メモリ実値|欠損キーごとの実値、日次変化、同時刻比較、原本再ハッシュ|
|`FieldComparer.Compare(string before, string after)`|同じ scope・tick・日付の 2 ファイル|`FieldReport`。全行、追加・削除・変更、外部参照、埋込 XML、未解析数|
|`ArchiveVerifier.Check(StageReceipt stage, string zipPath)`|固定済み内容、配布文書、ZIP|`ArchiveReceipt`。全展開項目の照合表、画像・XML 件数、検査前後のハッシュ|
|`CandidateReducer.Decide(ReleasePlan plan, GateResult[] results)`|確定計画と同一実行の結果|順序、件数、親子のハッシュ、証拠の存在を再計算。1 項目でも不明なら候補を作らない|

### 3.3 保存形式と排他

```text
work/release-ci/<runId>/
  plan.json     inputs.json     preflight/     repo/
  build/        stage/          runtime/       scratch/
  evidence/<gateId>/<phase>/result.json
  evidence/<gateId>/<phase>/raw/
  inventory.json
  quarantine/   candidate/  （確定時だけ出現）
```

- `runId` は UTC 基本形式と GUID の N 形式をハイフンで連結。実行根は新規作成専用。`repo` は許可一覧から複製した専用ツリーとし、共有 work、通常セーブ、既存の実機環境を引き継がない。Steam 側は読取専用にする。
- ホスト単位の名前付き Mutex と排他ファイルを最初に取得。別ジョブ、既存の実機作業、所有者不明の残留プロセスがあれば開始しない。ロック放棄を検知したら孤立した作業を隔離し、勝手に解除・削除しない。停止対象は今回の Job Object 配下だけに限定する。
- 書込先は絶対化し、区切りまで含めて実行根配下か検査する。全親の再解析ポイント、別名リンク、UNC、相対脱出、代替データストリーム、末尾空白・末尾ドットを拒否。書込権は実行者だけに限定する。`/MIR` と削除は所有を確認した一時領域内に限定する。
- `inputs.json` にソース、テスト、各ツール、校閲 XML、配布文書、アート、プローブ、旧セーブ、辞書、コンパイラ、実機参照の相対名・bytes・SHA-256 を記録。コミット ID だけで入力を同一視しない。開始前、複製後、梱包直前に照合する。
- `stageId` は最終 `StagingManifest.json` の原バイトの SHA-256。生成時刻とパスを含むため別実行への再利用は禁止。内容比較用に、正規化した相対名を Ordinal 順に並べ、各行を `path<TAB>bytes<TAB>sha256<LF>` とした UTF-8 BOM なしの別ハッシュも残す。制御文字はパスに使えない。ハッシュ表記は小文字 64 桁に正規化する。
- 各工程の `result.json` を一時名で完全に書き、同じボリュームで改名。`inventory.json` には自分自身と確定印を除いた保全対象のパス・長さ・ハッシュを記録。候補の確定印にはこの目録のハッシュと ZIP ハッシュを含める。実行中のファイルを成功として読まない。
- ゲームを起動しない照合も専用の判定プロセスで行い、その終了値を記録する。実機ではラッパーとゲームの終了値を別々に保全し、両方が 0 の時だけ先へ進む。複数起動をまとめる既存スクリプトは起動ごとに分割し、判定・退避が終わるまで次を起動しない。

|`GateResult` の必須項目|型と検査|
|---|---|
|`schemaVersion, runId, gateId, phase, ordinal`|版 1、文字列 3 個、整数。予定した組が 1 回だけ出現|
|`inputId, profileId, stageId, predecessorHash`|SHA-256。先頭の親とステージ確定前の stageId だけ null を許す。親は直前の結果原文|
|`startedUtc, endedUtc, elapsedMs, exitCode, timedOut`|UTC 文字列 2 個、非負整数、終了値、真偽。未起動・強制終了による終了値不明は null として失敗|
|`status, reason, metrics, artifacts`|`PASS / FAIL / INTERRUPTED / NOT_RUN`、理由コード、数値表、証拠配列。配列要素は `role, relativePath, bytes, sha256`。必須 role 欠落、空の成功ログ、重複キー、未知の版は拒否|

## 4. ビルドから配布内容の固定まで

以下は **隔離した repo 内で将来実行する順序**。既存スクリプトにそのまま渡せない引数と固定パスの解消は第 9 節に示す。

1. **入力検査**。`Version.txt`、実機の版、固定 `C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe`、`Assembly-CSharp.dll` を含む 30 参照の名前・順序・ハッシュを設定と照合。[Workflow](../../Tools/Workflow/README.md) の `preflight` に version 1、`compile-preparation-only`、`allow_build=false`、空の builds、絶対パス・長さ・既知ハッシュの inputs を渡す。出力先は未作成。上限 256 MiB を超える実機資材は別台帳でストリーム照合し、検査対象から黙って落とさない。入力検査の成功に実機成功の意味を持たせない。
2. **通常ビルド**。[Build-1.7.ps1](../../Build/Build-1.7.ps1) に `-GamePath`、`-WithWorld -WithColony -WithSmokeTests` と明示的な `-OutputDir` を指定。既定出力は製品・テスト本体へ向くため禁止。Core を先に、World と Colony はそれぞれ Core を参照。Smoke、WorldSmoke、ColonySmoke も含む 6 DLL を記録。全コンパイルに `/langversion:5 /warnaserror+` を強制し、警告 0、エラー 0、生成物と記録ハッシュ一致を要求する。
3. **オフライン試験**。[Run-PureTests.ps1](../../Build/Run-PureTests.ps1) はフィルターなしで 1 回、[Test-ThreeDllCodecIsolation.ps1](../../Build/Test-ThreeDllCodecIsolation.ps1) は専用出力で 5 コーデックを確認。試験一覧と実行件数を記録し、0 件や一部実行を拒否。各スクリプトを別プロセスで実行し、ロード済みアセンブリの取り違えを防ぐ。
4. **生成・静的監査**。[Export-ContentPacks.ps1](../../Build/Export-ContentPacks.ps1) は自身のルート直下 `work/generated-packs-175033` だけを許す。隔離 repo の同名パスを指定し、`batch129b-verified` の実ファイル、マニフェスト、lintPassed と offlineReadinessPassed がともに true、crossRefErrorCount と violations がともに 0 を確認。Stage 5 の 180 件は `manifest.batch129b.sha256.json` の files 件数で、目録自身を加えると 181 ファイル。この値は参考値とし、現行 Export が既存の `manifest.sha256.json` も取り込むため出力は空から開始する。現行 `EvaluateGeneratedXml` は読込対象 XML を **164 件固定**とし、ロールバック計画 0 件、順序付きパスとハッシュの一覧のダイジェスト一致も要求する。MainTab、CultureTraders、IdeologyStyles の 3 パッチを含む。[静的監査](../../Tools/Audit-RimWorld17StaticGate.ps1)には `-ProjectRoot -GeneratedPacksDir -ReportJsonPath` を明示。JSON の CsFilesScanned、XmlFilesScanned が正、P0Count、P1Count、P2Count、TotalFindings が全て 0 を要求する。終了値だけでは違反を見落とす。
5. **配布物生成**。[Stage-Mod175036.ps1](../../Tools/Stage-Mod175036.ps1) へ `-OutputRoot -GeneratedPacksDir -ProcessedArtDir -IncludeGeneratedContent -SkipPackExport`。直前に検査した生成目録が同じ場合だけ再出力を省略し、`-SkipBuild` は使わない。[Build-StagedAssemblies.ps1](../../Tools/Build-StagedAssemblies.ps1) は別のソースコピーで版と配布用の表記を変換する。変換前後のソース差分と生成 DLL を保全し、通常ビルドと配布 DLL のバイト一致は要求しない。以後は配布用だけを起動・梱包する。
6. **補完は 1 回**。現行 Stage は [Enrich-StagedContent175037.ps1](../../Tools/Enrich-StagedContent175037.ps1) を内部で呼び、プレビュー作成、キー重複の整理、[校閲内容の導入](../../Tools/Install-ReviewedContent.ps1)、[代謝検査](../../Tools/Test-ExactMetabolismRebalance_Wave10.ps1) の後に目録を作る。[過去のゲート列](../../work/stage5-scenarios-1219/gates.ps1) の追加呼出しは採用しない。現行のプレビュー呼出しは存在条件付きで直後の終了値検査がない。CI では必須ツール・校閲入力の欠落、各子の異常終了、プレビュー 3 枚の生成記録不足で停止。再補完が必要なら新しい実行で最初から作り直す。
7. **固定**。`StagedMods` は Inheritance.Core、Inheritance.World、Inheritance.Colony の順。`FullContent=true`、`Files.Count=TotalStagedFiles`、全 `RelativePath / Bytes / Sha256` をディスクの逆方向からも確認。Stage は新 DLL がある場合だけコピーする。CI では `_build_dlls` の今回の 3 本が必須。各 Assemblies の同名 DLL 1 本と個別にハッシュを照合し、コピー元 Mods の旧 DLL 残留を検出する。各 About の modVersion は 0.4.18、supportedVersions に 1.7 が必須。`_build_dlls`、試験 DLL、プローブ、ソース、セーブは対象外。`NativeVerified=false` は生成直後の値のまま保存し、実機証拠は別に結ぶ。
8. **表示監査**。[Stage 5 の監査](../../work/stage5-scenarios-1219/Audit.ps1)に沿い校閲元とステージを別集計。日英 Keyed の集合差、重複、空値、引数の多重集合差、未許可文字、対象外語は各 0。DefInjected は対象 Def・フィールドごとに別検査。[Stage3TextChecks.ps1](../../Tools/Stage3TextChecks.ps1) の `Test-Stage3Text` と `Get-Stage3Slots` を用い、固定辞書に対応する表示名を照合。Stage 5 の各 2,087 キーは増減説明用の基準値とする。

### XML と C# の共通契約

XML 読取は [Read-StagedXml](../../Tools/Read-StagedXml.ps1) と同じ設定を、設定ファイル、セーブ、入れ子の文書、ZIP ストリームにも使用する。新規コードは System.Xml に統一。外部入力の直接読込を禁じ、DTD、外部実体、破損、不正な UTF-8、予算超過は失敗とする。下例は構文と文書文字数の検査部分。呼出し側がストリームを閉じる。入力バイト数を先に制限し、UTF-8 の任意の BOM だけを許し、厳密復号と XML 宣言の文字コード照合を行ってから渡す。ストリーム版の自動判別だけでは別の文字コードも受理する。

```csharp
internal static System.Xml.XmlDocument ReadXml(System.IO.Stream input, long limit)
{
    if (limit <= 0) throw new System.ArgumentOutOfRangeException("limit");
    System.Xml.XmlReaderSettings settings = new System.Xml.XmlReaderSettings();
    settings.DtdProcessing = System.Xml.DtdProcessing.Prohibit;
    settings.XmlResolver = null;
    settings.MaxCharactersInDocument = limit;
    System.Xml.XmlDocument document = new System.Xml.XmlDocument();
    document.XmlResolver = null;
    document.PreserveWhitespace = true;
    using (System.Xml.XmlReader reader = System.Xml.XmlReader.Create(input, settings))
    {
        document.Load(reader);
    }
    return document;
}
```

設計上の初期上限は XML 1 文書 67,108,864 文字、要素深度 256、埋込 8 階層、合計 134,217,728 文字。深度と埋込文書全体の予算は別の読み取り検査で DOM 構築前に確認する。展開長の加算は検査付き整数演算とし、上限を超えた文書は途中成功にしない。新規ソースでは文字列補間、条件付きアクセス、null 合体演算子、名前取得演算子、式形式メンバー、出力引数での変数宣言、タプルを禁止する。コンパイラが受理する構文も字句検査で拒否する。

## 5. S01〜S07 と Live08／09

[隔離ランナー](../../Tools/Run-IsolatedNativeSmoke175036.ps1) に `-Scenario 1` から `7` を順番に渡す。全件 `-WithFullContent`。`-GamePath` は検証済みの読取専用 Steam ルート。実行根内で `-WorkDir` の直下を runtime、`-StagingModsDir` を固定ステージ、`-SmokeBuildDir` を通常ビルド先、`-Batch129bDir` を `batch129b-verified` に束縛する。目録不在・FullContent 不成立時は実行器に渡さず、生成 XML の再コピー分岐を禁止する。最初は同期し、以後は版・参照・実行ファイルの再照合に成功した時だけ `-SkipRuntimeSync` を許す。robocopy の戻り値 0〜7 は同期後検査へ進み、8 以上は停止。各回で作り直す runtime/Mods を証拠の格納先にしない。

|工程と ScenarioName|言語|有効 DLC|追加引数|ヒント数 R/I/B/O|
|---|---|---|---|---|
|S01_Base_EN|EN|Base|なし|0/0/0/0|
|S02_Base_JA|JA|Base|なし|0/0/0/0|
|S03_Royalty|JA|Royalty|`-inh-only-royalty`|6/0/0/0|
|S04_Ideology|JA|Ideology|`-inh-only-ideology`|0/6/0/0|
|S05_Biotech|JA|Biotech|`-inh-only-biotech`|0/0/6/0|
|S06_Odyssey|JA|Odyssey|`-inh-only-odyssey`|0/0/0/6|
|S07_All4DLC_JA|JA|全 4 件|`-inh-four-dlc`|6/6/6/6|

1. `-headless -inh-smoke`、個別の `-savedatafolder` とログを使用。ModsConfig の activeMods は本体、表の DLC、3 MOD、`inheritance.smoketest` の順。knownExpansions を有効判定に使わない。Prefs と実際の読込言語を照合する。現行の行列検査は言語を証明しないため、プローブで `LanguageDatabase.activeLanguage.folderName` と読込済み PackageId 列を出力し、期待値と照合する。
2. `Tests/SmokeMod` の隔離コピーだけで DLC 検査を `NativeSmokeMatrix.Verify()` に置換し、既存ヘッダー試験を保持。置換対象ごとに 1 件の一致を要求する。[SmokeMod.cs](../../Tests/SmokeMod/Source/SmokeMod.cs) のファイル読取 1 件は現行ランナーが既に置換する。隔離コピーではさらに旧ヘッダーの文字列読取と別の保存試験分岐のファイル読取も第 4 節の方式に統一して再コンパイル。署名の変化や旧 2 択への復帰は停止。配布用 3 MOD の目録は配置後と終了後にも照合する。
3. 子の exit 0、期限内、`[INH-SMOKE] PASS exact DLC matrix`、`ConfigErrors=0`、defs 正数、表の件数、`[INH-SMOKE] ALL PASS` が全て必要。[Checklist](../../Tools/Run-NativeSmokeChecklist.ps1) が [ログ検査器](../../Tools/Verify-NativePlayerLog.ps1) で作る `scenario-0N.json` の ScenarioName、RimWorldVersion、LogSha256、InheritanceLoaded=true、RedErrorCount=0、Findings 空、Verdict=`PASS_CLEAN_LOG` を再検証する。
4. 各回の Config、原 stdout、stderr、Player.log、判定用コピー、JSON、実行引数を次の起動前に退避。Player.log がなく stdout から生成した場合は由来と変換を記録し、両方のハッシュを保つ。集約 Markdown や前回の clean.log だけで判定しない。
5. [Gameplay 実行器](../../work/native-smoke-175036/Run-GameplayE2E175037.ps1) を移植し、4 DLC 日本語で Live08 に `-quicktest -inh-gameplay-probe`、Live09 に `-inh-gameplay-reload`。共通の専用セーブ `INH_GameplayE2E.rws` を保存時と次の入力時で照合。順に `ALL_GAMEPLAY_E2E_SAVE_PASS`、`ALL_GAMEPLAY_E2E_RELOAD_PASS`、外側の `ALL_LIVE_PLAYABLE_GAMEPLAY_E2E_PASS` を要求。各 exit 0、err 0。試験用 MOD は `inheritance.defprobe` に切り替え、他系統の試験 DLL を残さない。

全実機工程で ERROR、未処理例外、FAIL、fatal、非ゼロの ConfigErrors、版違いを失敗とする。エラー数 0 と stderr が空かどうかは別々に記録する。原文から制御文字を除いた検索用コピーを作り、文字コードも保存。警告は工程・版・言語・全文パターン・許容件数を設定で固定し、新種や増加は隔離する。Stage 5 の日本語警告は 4 DLC で 28、Base で 36、儀式補完は 4 DLC 再読込時に各 14。別構成に流用しない。stderr は既知の LocalLow 出力拒否と対応するスタックを一塊で照合し、別の行が混じれば停止。生ログに対する一括除外は禁止。

## 6. 8 シナリオと対照試験

[実行器](../../work/stage5-scenarios-1219/Run-EightScenariosLiveE2E.ps1)、[固定プローブ](../../work/stage5-scenarios-1219/final/DefProbeMod.cs)、[照合器](../../work/stage5-scenarios-1219/Verify.ps1)を移植する。全行 JA、`-headless` とケース別の `-savedatafolder` を使用。各組で `-inh-scenario-probe=<ID>`、`-inh-scenario-reload=<ID>` を順に渡し、ID には `INH_Scenario_` に表の接尾辞を連結した完全な defName を使う。資源列の順は非常用食品、スチール、木材、部品、医薬品、薬草。ここでは 0.4.18 の期待値を定義 XML とは独立に固定する。

|ID|接尾辞|人数|内訳|資源 6 値|
|---|---|---:|---|---|
|E01|starmound|4|星墓|40/350/0/24/20/0|
|E02|irontree|5|鉄樹|50/200/400/0/0/35|
|E03|forge|4|炉|40/500/0/30/18/0|
|E04|whitecrown|5|白冠|50/250/300/0/20/0|
|E05|tidering|4|潮環|40/320/0/24/24/0|
|E06|skymark|4|空標|40/280/0/28/20/0|
|E07|four_fires_one_home|8|星墓・鉄樹・炉・白冠 各 2|80/420/320/28/30/0|
|E08|six_hands_home|6|六文化 各 1|60/380/260/26/26/0|
|E09|starmound|4|Base 対照、Human|40/350/0/24/20/0|

- E01〜08 は 4 DLC。`CultureScenarios.xml` の 8 定義、`INH_Scenarios_JA.xml` の名称・概要・説明、`BiotechScenarioXenotypes.xml` の 8 置換を ID で突合。候補数は人数 + 4、下限 8。全員 Human、4 DLC 側は必須ゼノタイプの多重集合まで一致させる。初期物資はマップ総数から PERSONAL を引き、0 の品目も検査。現行 Verify は定義にある品目だけを走査する。CI は表と同じ順の `MealSurvivalPack / Steel / WoodLog / ComponentIndustrial / MedicineIndustrial / MedicineHerbal` を名前で照合する。ログでは木材と部品が逆順。検査側の追加支給を禁止する。
- `stage5test`、惑星 30%、250 角、PlayerColony、Standing、リラ・継ぎ手（`INH_Storyteller_Lira`）、難易度 `DifficultyDefOf.Rough` で毎回新規開始。開始タイルはランダム選択のため実値を保存する。`probe` で `AdvanceOneDayNow` を 1 日に 1 回、`DoSingleTick` を 200 回ずつ 15 日間実行し、`Day15.rws` を保存。実 3,000 ティック。`reload` で別起動し、LoadedGame で止め `Loaded.rws`、さらに日次 1 回と実 300 ティック後に `Day16.rws` を保存。全 9 組で日次 144 回、実 29,700 ティック。自然経過 16 日や長期負荷を証明する試験には含めない。
- `[S5] PASS probe <ID>` と `[S5] PASS reload <ID>` を各 1 回、日別記録 1〜16 を順に確認。全日と再読込時に都市 24、重複 0、Def・タイル・ID・所属を照合。名簿、装備、468a の序章と歓迎状、解放数 1、同日重複と再送 0 を検査。混成の各 ID は下表の列ごとに照合する。30 日・60 日の進行はこの試験の対象外。
- `Day15` と `Loaded` は第 7 節の同時刻比較を必須とする。`INH_FestivalPlan_Scores` の 24 枠、`INH_SpoilMap_LastTick` の保存値維持を独立に検査。実測 61 件のルートを基準に、想定クラスの欠落を両側共通でも検出する。Day16 は進行を検査し、同時刻比較に混ぜない。

|ケース|歓迎状・起動入力|[StartRoute.Id](../../Source/World/RimWorld17LiveCampaignController.cs)|[StoryRoute](../../Source/World/RimWorld17LiraStoryTheaterController.cs)|[序章の scenario 属性](../../Source/World/RimWorld17LiveCampaignBridges.cs)|
|---|---|---|---|---|
|E07|`mixed_four`|`four-fires-one-home`|`four_fires_one_home`|`FrontierTradingParty`|
|E08|`mixed_six`|`six-hands-home`|`six_hands_home`|`SixCultureMixed`|

## 7. 旧セーブと同一ティックの照合

### 入力を保護し、既定値を実体で確認する

[保全記録](../../work/stage2-legacy-save-1219/origin.txt)、[実行器](../../work/stage2-legacy-save-1219/Paused.ps1)、[試験フック](../../work/stage2-legacy-save-1219/PausedProbe.cs)を基準とする。固定入力は Stage 2 の `preserved/Original.rws`、7,582,732 bytes、SHA-256 `2AD763A1B7706FB1EBB0D524392AE01D5C476518F5F4FF16C719A4E0220FC7BF`。scope は `b01e78638d7d4343b903261934721134`。出荷機には同じハッシュの読取専用保全物を別途配置する。入手不能なら旧セーブ工程を省略せず、入力検査で停止する。

1. 原本、保全コピー、p1 用、p2 用を別ファイルにし、開始前後に全て照合。現行の `Paused.ps1 -run p1` と `Paused.ps1 -run p2 -Hediff` に対応する。両試行の First・Second に `-headless`、試行別の `-savedatafolder`、`-inh-gameplay-reload -legacy-stage2` を渡す。p2 の両方に `-legacy-hediff`、両試行の Second だけに `-legacy-second` を追加。各試行は同じ原本から独立に開始し、4 DLC 日本語、星墓、schema 9、スタンプ 1/9/1、Day 3、tick 306 を確認。
2. First は LoadedGame で停止してホスト状態と下表の値を検査し、`Loaded.rws` を保存。`AdvanceOneDayNow` を 1 回実行して Day 4、日次イベント 1 件を確認し、`Migrated.rws` を保存。p2 の First のみ、日次後に出現中の自由入植者のうち thingIDNumber 最小の 1 名へ順応を追加。既存の順応に重ねず、文化値を設定しない。
3. Second は `-legacy-second` で Migrated を読み、tick 306 のまま `Rechecked.rws` を保存。`[LEGACY] PASS save` と `[LEGACY] PASS reload`、各 exit 0、err 0。p2 では対象 Human843、loadID 157、severity 1、tickAdded 306、文化値 null を確認。前記 ID はこの固定入力用とする。

全 17 件のキーに `INH_` を付ける。原本で全て欠損していることを先に確認する。Scribe は既定値を省略するので、存在数だけで復元を判定しない。

|キー接尾辞|数|期待値|
|---|---:|---|
|Logistics_ReviewDay、Live_BridgeDay、Live_LastCulture、Reviewed_LastNoticeDay|4|−1|
|Live_CultureMask、Board_CaseCursor、Theater_UnlockedStories|3|0|
|Board_NextCaseDay|1|2|
|Board_Variants、Gazette_PrintedFeatures|2|初期化済み空リスト|
|Theater_StoryRoute、Gazette_FeatureKey、Gazette_BulletinKey|3|空文字列。既存号 1 件も照合|
|Gazette_LastExtraDay、Gazette_ReportedThreat|2|−1|
|Gazette_ReportedLiberations|1|0|
|Assimilation_LocalCulture|1|p1 は対象なし。p2 で欠損のまま再読込して null|

原本から Loaded までは規定の補完、Loaded から Migrated までは日次変化と p2 の順応追加を各行で説明し、許可表にない差分を拒否。例として Board_CaseCursor は 1、Board_NextCaseDay は 16、Live_BridgeDay は 4。Stage 2 で見られた食料予測時刻の初期化は Stage 5 で修正済み。旧観測値を現在の許可表へ転記しない。

### 同時刻の比較手順

[Stage 2 の Fields.cs](../../work/stage2-legacy-save-1219/Fields.cs) と [Stage 5 の Fields.cs](../../work/stage5-scenarios-1219/Fields.cs) を別々の試験資料として保持する。対象は E01〜09 の Day15 と Loaded、p1／p2 の Migrated と Rechecked の **計 11 組**。

1. 原バイトの長さと SHA-256 を先に記録。schema、saveScopeId、ゲーム tick、キャンペーン日を照合。不一致時は比較不能として停止し、時刻を加工して合わせない。
2. `Class` が `Inheritance.` で始まる最上位部分木を全列挙。階層、同名兄弟番号、順序、属性、空要素、本文、部分木ハッシュを記録。原本別にクラス一覧も保存し、件数だけで照合しない。手紙や外側にある参照も位置・ID・値・重複度を保存する。
3. 埋込 XML は再帰的に安全読取。`CampaignSnapshot` は Base64 を厳密な UTF-8 に復号して digest を検算し、scope、seed、route、day、world、progression、visits の順で 7 項目を読む。各項目は十進の文字数、区切り文字 U+003A、指定文字数の Base64 で構成し、各値を再度厳密な UTF-8 に復号する。負の長さ、桁あふれ、末尾余り、欠落、重複を拒否する。
4. 両側の全パスの和集合を Ordinal 順に比較し、欠落と空値を区別する。前後 TSV、外部参照一覧、全差分表を保存。継承圏の追加・削除・変更・未解析・参照差は各 0。ゲーム側の経過時間、次 ID、個体状態などの変化も別表で保存し、住民・都市・所持資産の消失や未説明差分は失敗。
5. 独立担当は原本の全文、全フィールド、全ログに戻り、順序付き部分木と外部参照を再抽出する。過去の p1 は 2,484 行、p2 は 2,494 行、各 63 ルート。抽出単位の違いは定義を併記する。通常の xml-diff は別の解析系を使うため、この経路では System.Xml による全差分表を調査入口として併用する。

## 8. 梱包から候補確定まで

1. **計画をもう一度評価**。梱包前までの予定工程、31 起動、11 比較、共通の runId・inputId・profileId、固定以降共通の stageId、結果の連鎖、欠損 0 を検査。実機直後の作業用 Mods は梱包に使わない。固定ステージと配布文書の再照合に成功した場合だけ、空の `quarantine` に進む。
2. **作成**。[Build-ReleasePackage175037.ps1](../../Tools/Build-ReleasePackage175037.ps1) の `-StagingRoot -ReleaseRoot -VersionTag` を明示。`RELEASE_PACKAGE_OK` と実在する ZIP の SHA-256 を照合。ZIP 直下には 3 MOD、`Docs`、`README_JA.txt`、`SHA256SUMS.txt` を置く。Docs は `SteamWorkshop_Description_JA.md`、`SteamWorkshop_Description_EN.md`、`PlayerGuide_SixCultures_JA.md` の 3 件だけ。試験ログ、個人パス、元セーブ、実機ファイルは同梱禁止。
3. **集合と検査値**。ステージファイル数を N として、チェックサム行は **N + 4**、ディレクトリを除く ZIP 件数は **N + 5**。SHA256SUMS.txt は自分自身を含めず、各行は SHA-256、半角空白 2 個、区切りを `/` にした相対パス、LF。大小文字を無視した衝突、重複行、絶対パス、親移動、未知のパスを読取時点で拒否。全展開項目をステージおよび配布文書の入力ハッシュと突合し、README は版と生成規則から独立に照合する。
4. **読取専用検査**。[Verify-ReleaseArchiveIntegrity175037.ps1](../../Tools/Verify-ReleaseArchiveIntegrity175037.ps1) を対象パス指定で移植。現行検査器は 3 MOD のループで各 DLL のパスも必須名に追加する。CI ではさらに固定ステージの入力ハッシュと照合する。展開先を作らず全件を読み、宣言長、実読取長、ハッシュを照合。3 About.xml、3 DLL、Core と World の LoadFolders.xml、3 Preview.png を必須とする。XML は全件解析。PNG は署名、チャンク長、CRC、終端、画像復号と描画、Species／Things 132 件、640 × 360 のプレビュー 3 件を確認する。
5. **除外検査**。全パスは文字列のまま検査する。展開バイトは Latin-1 と UTF-16 LE／BE で検査する。CI では UTF-16 の開始位置を偶数・奇数の両方で調べ、文書は厳密な UTF-8 としても読み、[表示監査の拒否語](../../Tools/Stage3TextChecks.ps1)も照合する。XML は解析後の名前・値・属性も検査。`excluded_hits=0`、検査器 exit 0、判定 PASS、検査前後と作成時の ZIP ハッシュ一致を全て要求。現行検査器は報告に検索文字列を展開する。CI 用の監査報告には拒否語の原文を埋め込まず、規則 ID と件数だけを記す。
6. **隔離準備**。[Launch-Playtest175037.ps1](../../Tools/Launch-Playtest175037.ps1) に `-PrepareOnly -SyncRuntime` と明示した GamePath、StagingModsDir、RuntimeDir、SaveDataDir を渡す。試験用とは別の空の実行先で `PLAYTEST_PREPARED_OK`、3 MOD の全件一致、試験 MOD 0、実機起動 0 を確認。生成し直す分岐は無効化する。ZIP の内容確認は前段で完了させる。
7. **確定**。隔離準備までの全結果を `CandidateReducer.Decide` で再検査する。目録には ZIP の確定後の相対名とハッシュを記録し、改名前はその項目だけ一時配置先へ対応付けて照合する。目録を閉じ、検査済み ZIP と確定印を同一ボリュームの一時ディレクトリから `candidate` へ一括改名。既存先なら停止。利用側は確定印と実ハッシュの一致を毎回確認。検査失敗、容量不足、取消、書込途中のファイルは隔離したまま保全し、前回の合格候補を置換しない。

[Stage 5 の配布記録](../../work/stage5-scenarios-1219/package/ReleaseArchiveIntegrity_0.4.18-rw1.7.5041.md)では **362 + 4 = 366 行、362 + 5 = 367 件**、XML 216/216、PNG 143/143、ZIP SHA-256 は `62BC0F691C9BC29B4B16D8A87A5BAE62D15E8F4559F0AA60CCE53D4F15E24BB8`。これは比較用の過去値。圧縮時刻やビルド差を含む別実行の ZIP に同一ハッシュを強制しない。検査済みの同一ファイルを配布まで保持し、再圧縮を禁止する。

[Stage 6 の配布記録](../../work/stage6-swarm-1219/package/ReleaseArchiveIntegrity_0.4.18-rw1.7.5041.md)では **363 + 4 = 367 行、363 + 5 = 368 件**、XML 217/217、PNG 143/143。ファイル名の増分は `Inheritance.World/Languages/Japanese/DefInjected/HediffDef/SwarmLink.xml`。同じ版名でも内容は変わる。件数は毎回その実行の N から求め、他のステージの起動結果を転用しない。

## 9. 実装順序と変更箇所

以下は将来のパッチ単位。現行の共有ディレクトリに対する一括実行は禁止。各段階に対応する負例試験を通してから次へ進む。

|順|変更対象|実装指示と完了条件|
|---|---|---|
|1|`Tools/ReleaseCi` と専用実行機|Plan、排他、入力一覧、監査可能な引数配列、終了処理を先に作る。通常の作業ツリーは読取専用とし、専用ツリー外への書込試験を拒否|
|2|ビルドと生成器の CI 用呼出し|現行 Build-1.7 と Export の csc 引数には警告のエラー化がない。両方に厳格オプションを追加し、配布コピー内の Build にも伝播。コードをコンパイルする Add-Type は固定 csc 呼出しに替える。Live08／09 のプローブにも警告のエラー化を追加し、実引数を保存。Export の `BuildFullPlan('0.4.17', '1.7')` は旧計画値として記録。出荷表記と混同せず、変更時は固定ハッシュを含む生成監査を再実施|
|3|Stage、Enrich、[プレビュー作成](../../Tools/Build-WorkshopPreviews.ps1)|Stage 内の固定アートパスを `ConceptDir` から解決。Enrich 経由で `ConceptDir` と `ArchiveDir` を引き渡し、既定の共有アート出力を禁止。配布ビルドにも GamePath を伝播。補完の二重実行、旧 batch への代替を検知して停止|
|4|実機 4 系統とプローブ|既存 work のスクリプトを依存先にせず、校閲済みソースと About を管理対象へ移植。固定 root、runtime、stage、出力先を RunContext に統一。S01〜07、Live08／09、E01〜09、p1／p2 の順に切り替え、各系統の開始時は空の Mods へ固定 3 MOD と専用プローブだけを配置する。現行の Live と旧セーブの実行器は既存の配置に依存し、Stage 5 も既存先へ上書きする。CI では各起動の前後で 3 MOD の全ファイルを同じ stageId と照合する。Stage 5 の `Verify.ps1` の相対参照と [buildprobe.ps1](../../work/stage5-scenarios-1219/buildprobe.ps1) の共有ソース参照も置換し、固定プローブからビルドする。各試験が使用したプローブのソース差分と DLL ハッシュを保存|
|5|証拠比較|2 種の `Fields` を名前空間で分離し、共通読取・差分出力に接続。既存の 2 実装は同名の `Fields.Verify(string dir, string output, bool fixture)`。外部参照は親名・要素名・値の並べ替えに留まるため、完全パスと出現順も追加。ケース列挙は計画から開始し、存在するフォルダーだけを回る実装を廃止。欠番、重複、片側だけの保存を負例化|
|6|ZIP 検査、隔離準備|現行の検査器は引数なしで固定の ZIP と報告先を使う。`ArchivePath` と `ReportPath` を追加して必須化。現行の固定パス代入と報告への拒否語展開を除去。作成器の既存削除と準備時の暗黙の再生成は CI モードで例外に変更。確定前に停止する試験を行う|
|7|CI 登録|専用機に手動入口だけを登録。原本をホスト限定の保全先へ置き、通常のジョブ出力は要約、候補の場所、ハッシュだけに限定。試験資料のない新規取得環境では入力不足で止める|

### 期限、失敗の扱い、回復

|工程|現行の子プロセス期限|今回の上限計算|
|---|---:|---:|
|S01〜S07|90 秒|630 秒|
|Live08／09|180 秒|360 秒|
|E01〜09|1,200 秒|21,600 秒|
|p1／p2|180 秒|720 秒|
|合計|31 起動|23,310 秒、6 時間 28 分 30 秒|

これは各起動の待機上限の和。ビルドや同期を含む所要時間の予測には使わない。Stage 5 では 240 秒で中断した履歴があるため、短縮しない。設計初期値はジョブ全体 8 時間、子停止と証拠保全のため最後の 10 分を予約。実機以外と保全に使える余裕は計 5,490 秒。そのうち 600 秒を除く通常の処理枠は 4,890 秒。親の残時間で期限を短くした場合も中断として記録する。

|終了値|理由|対応|
|---:|---|---|
|0|要求モードの全条件成立|Plan と Replay では成功しても候補を生成しない|
|10|排他、入力、版、環境の不一致|競合先に触れず、不一致の項目と実値を記録|
|20|コンパイル、単体、生成、監査の違反|診断、出力一覧、失敗した最初の検査を固定|
|30|実機の異常、構成違い、マーカー不足|後続を未実施にし、当該ケースの Config と原ログを確保|
|40|初期状態、旧セーブ、再読込差分|前後の全保存物と全差分を保持。入力の自動修復は禁止|
|50|ZIP、隔離準備、候補確定の失敗|隔離を維持し、期限切れの既存 ZIP を拾わない|
|60|証拠不足、改変、内部例外|見かけ上成功した工程も含め出荷を拒否|
|70|期限超過、取消、実行機停止|所有プロセスの停止を確認。確認できない時は実行機を閉鎖して次の起動を禁止|

最初の失敗を主因として残し、保全失敗は別欄へ追記する。次回起動時は Candidate のうち確定印も失敗・中断の終端記録もない実行だけを中断として隔離する。Plan・Replay の正常終了や失敗記録を中断に上書きしない。再開は新しい runId で全工程を実行し、`parentRunId` で直前の試行に結ぶ。前回の途中成功の移植はしない。旧証拠に上書きや自動削除を行わない。

長いログはプロセス終了後に [LogIndex](../../Tools/LogIndex/README.md) で新規索引を作成し、Source 検証、Summary、該当行、原本全文の順に確認する。復元バイト一致と実機合否は別欄とする。使用枠の観測は開始・終了の原 JSON がある時だけ Workflow の usage-record と usage-compare を使う。欠測やリセットを推計しない。

## 10. 受入試験計画

自動試験は毎回空の作業先で行う。T01〜T10 は偽の子プロセス、複製した小規模データ、保全済み原本の読取だけで失敗点を再現する。各負例では該当理由、後続起動 0、候補 0、失敗原本ありを共通で検査する。T11 だけが専用機での新規実機試験となる。

|ID|入力・操作|期待結果|
|---|---|---|
|T01|Plan と Replay、競合 2 件、放棄されたロック、親パスの再解析ポイント|両モードで起動・候補 0。競合時の所有者は最大 1。危険な出力先は 10|
|T02|版違い、同数の参照 DLL を 1 本差替え、警告 1 件、試験 0 件|順に 10、10、20、20。配布ソースの変換後にも警告がエラーになる|
|T03|静的監査 exit 0 で P2 が 1 件、片言語の引数重複、補完 2 回、宣言外ファイル|全て 20。生成監査と最終ステージの両方で変更検出|
|T04|S03 を Base と誤認、S05 のヒント 5 件、S07 の ConfigErrors 1 件、古い成功ログを流用|全て拒否。実効構成、マーカーとログの由来を検査|
|T05|Live09 だけ欠落、E08 を二重登録して E09 を欠落、別実行の成功記録を挿入|件数が一致しても順序・識別子・親の不一致で拒否|
|T06|E02 の薬草を医薬品へ変更、E07 の経路と序章の ID を交換、都市重複、Day16 欠落、祭典 23 枠、保存時刻初期化|各 40。全子 exit 0 でも 2 クラス 29 行の既知差分を検出|
|T07|原本 1 バイト変更、共通の起動引数欠落、p2 の対象なし、tick 306 と 307、埋込末尾余り、外部参照 1 件削除|原本変更・計画上の引数不備は 10、復元違反は 40。既定値の省略だけは実値一致時に許容|
|T08|DTD、外部実体、途中で切れた XML、深さ超過、壊れた Base64|通常 XML、入れ子、ZIP 内の各読取で失敗。外部参照読取 0|
|T09|DLL 欠落、チェックサム 1 行不足、同名大小文字差、親移動、壊れた PNG、プレビュー 639 幅、対象外語 1 件|全て 50。ZIP の自己申告と実ファイルが共に改変された場合も入力目録との差で拒否|
|T10|保存直後に期限超過、検査中に ZIP 差替え、確定直前に停止、容量不足|中断は 70、改変は 50。部分ファイルが残っても確定印なし。別実行で以前の証拠を保持|
|T11|固定版・空の隔離環境で全工程を 2 回独立に実行|各 31 起動、11 組の同時刻差分 0、17 キー確認、7 構成、8 シナリオと対照、候補 1 件。計 62 起動。2 回の内容差をファイル別に説明し、独立担当が原本から再判定|

### Batch 634a の設計検証

- [独立シミュレータ](../../work/codex-astra-mega-wave13/634a-check/GateSimulation.cs) を固定 csc の `/langversion:5 /warnaserror+` でコンパイル。[Stage 5 の結果表](../../work/stage5-scenarios-1219/final/results.txt) の 18 行と件数、合成した正常列、異常列、XML 読取の計 **31 検査**が成立した。異常列は比較差分、目録不足、余分な項目、除外検出、重複、別ステージ、期限超過、p2 再読込欠落を含む。検査数と実機起動数は別の指標である。
- Stage 2 の `b/scenario-01.json` から `07` までの判定と保存済み Player.log の SHA-256 を照合し、7/7 一致。Stage 5 の [ステージ目録](../../work/stage5-scenarios-1219/final/StagingManifest.json) と配布検査報告の明細を照合し、362/362 の相対名・長さ・SHA-256 が一致、残りは第 8 節の 5 件だった。
- 設計版 1 の用語は正準 10 対と照合し、[日英監査](../../Tools/Audit-Wave5CanonicalParityAndJaEn.ps1)と[文字検査](../../Source/Core/OptionalLocalAiSanitizerModel.cs)の簡体字候補集合で検査する。ゲーム内表示用の許可漢字表には「験」など技術文書に使う日本語が未登録のため、本文への適用時に未登録字を個別確認した。配布物の許可表は変更しない。
- 今回は資料と判定例の検証まで。製品ビルド、新規の実機起動、旧セーブの再保存、ZIP の再生成・再検査、正式出荷判定は行っていない。使用枠は取得手段がなく開始・終了とも欠測。

### Batch 634b の整合検査

[検証記録](../../work/codex-astra-mega-wave13/634b-Verification.md) に現行コードとの相違、過去資料の再照合、静的検査の結果を記す。第 2 節の入口と第 3.2 節の型は引き続き設計案であり、候補確定や出荷承認の実績を示すものではない。
