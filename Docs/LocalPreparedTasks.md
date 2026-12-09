# ローカルLLMへ渡す準備済み依頼（2026-10-24）

## 2026-10-26：実行指示を受領

ユーザーの「任せて」で文書候補24件だけ開始。v2は隔離環境からLM Studioへ接続できず、Started/Stoppedのみで回答0件のまま終了した。元queue/pin/失敗を保持し、同じ24依頼と固定packetを参照する別継続一覧 **prepared-20261026-docs-v3** を作成。通常環境のPID8812で開始し、Saluki GGUF/context32768/parallel1とAPI起動を確認した。

現行runは `C:\Users\Ousuk\Documents\Codex\2026-10-21\llm\rimworld-local\worker\runs\prepared-20261026-docs-v3`。起動記録とstdout/stderrは `work/local-prepared-20261026-launch`。生成件数/完了はrun内のFinished/Stoppedを確認し、PID記載から現在も稼働中と推測しない。MOD本体・自動再開104-salukiは停止を維持する。以下の「未実行」は準備時の履歴。

ユーザーの「作業停止」を維持し、新しく許可された**依頼準備だけ**を完了した。モデル起動・推論・ゲーム・自動再開を開始していない。予定済みタスク104-salukiも一時停止を維持する。

## 依頼内容：24件

各主題について、読みづらい説明/説明不足の指摘候補1件、短い日本語の推敲1件。原本の版・履歴・未対応・条件・否定・数値を保持する。古い機能資料の試験結果を現行1.7の合格へ移し替えない。

|主題|整理|推敲|
|---|---|---|
|現在の進捗説明|organize-01|translate-01|
|検査器の引き継ぎ|organize-02|translate-02|
|検査器の適用範囲と限界|organize-03|translate-03|
|委任住民の維持費|organize-04|translate-04|
|委任住民の食料管理|organize-05|translate-05|
|委任管理画面|organize-06|translate-06|
|補給指示|organize-07|translate-07|
|補給プレビュー|organize-08|translate-08|
|補給の受け渡し|organize-09|translate-09|
|輸送経路|organize-10|translate-10|
|HAR導入計画|organize-11|translate-11|
|ローカルLLMの担当範囲|organize-12|translate-12|

全文を無制限に渡さず、完全な行を選んだ明示抜粋を各依頼へ同梱した。推敲は合計700文字以内、整理は2600文字以内を目安とする。原本全文コピー・元ファイルhash・行番号をSourceIndex/Packetsに保存。説明不足の指摘は事実追加の承認ではなく、Solへの確認候補に留める。

## 実行先と入口

有効な新一覧：
`C:\Users\Ousuk\Documents\Codex\2026-10-21\llm\rimworld-local\worker\queues\prepared-20261024-docs-v2`

- `Queue.json`：24件、各依頼文・packet・回答schemaと固定hash。
- `Ready.json`：一覧・実行scriptの固定hash。
- `Run-Prepared.ps1`：既定は入力検査だけ。`-Execute`を明示した時だけ実行する。
- 実行成果の予定先：`worker\runs\prepared-20261024-docs-v2`。現在は未作成。
- プロジェクト側の準備記録：`work/local-prepared-20261024/PreparedQueue-v2.json`、`PreparedChecks.json`。

ユーザーが「ローカルLLMに任せて」と実行を指示したら、Solは上記Readyのhashと停止要求を確認し、この新一覧だけを明示実行する。通常の旧Resume-RimWorker.cmdは使わない（終了済み旧一覧のため）。モデル起動確認は既存Invoke-AssistPacket内のStart-RimLocal.ps1が担当する。

```powershell
# 入力確認のみ（モデルを起動しない）
& 'C:\Users\Ousuk\.cache\codex-runtimes\codex-primary-runtime\dependencies\native\powershell\pwsh.exe' -NoProfile -File 'C:\Users\Ousuk\Documents\Codex\2026-10-21\llm\rimworld-local\worker\queues\prepared-20261024-docs-v2\Run-Prepared.ps1'

# 次の明示的な実行指示を受けた後だけ、上と同じ入口へ -Execute を付ける
```

通常Saluki、形式不採用でQwenへ一度切り替えた後はQwenを維持。各依頼最大2試行・連続5保留で停止。worker.lock/STOPを尊重し、入力変更・生成途中打切り・異常で停止する。総4時間制限や未登録作業の自己追加はない。

途中停止・MaxJobs指定による部分実行では、既存runを自動上書き/自動再実行しない。Solが実終了記録を読み、済んだ依頼を除いた別の継続一覧を準備する。STOPを自動解除しない。今回は実行側の動作試運転はしていない。

## 採用と保留

回答はresponse_intake.pyで形式・ID・数字/タグ/置換記号等を検査する。生成途中の回答を補修して合格にしない。形式を通っても未採用候補であり、Solが原文と照合して判断する。

ローカルへ渡さないもの：実保存の修復、正式試験設計、実ゲーム起動、U2因果の裁定、live/同call証明、正式合否、製品統合、完成率変更。能力試験・旧104件/6件・旧queue/pinを再実行/修復しない。

準備検査では24依頼のhash・schema互換・入力長を確認し、推論を伴わない入口も正常終了した。生成品質・実モデル稼働・実行全経路を確認したという意味ではない。初期v1は出力長に対して推敲入力が大きいため不採用とし保全。実行対象はv2のみ。
