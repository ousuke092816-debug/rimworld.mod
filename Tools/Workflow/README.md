# 制作補助の一括確認・XML差分・消費記録

Python 3.10以降の標準ライブラリーのみ。PowerShellからはInvoke-RimWorkflow.ps1を使用できる。
製品のC#やセーブ形式には組み込まない。出力は常に新規先に作り、旧証拠を上書きしない。

## 試験の準備

`rim_workflow.py preflight --manifest <manifest.json> --workspace <作業ルート> --output <作業ルート/work/未作成フォルダー>`

manifestの例。入力・スクリプトは絶対パス、sha256は事前に確認した値を入れる。

```json
{
  "version": 1,
  "stage": "compile-preparation-only",
  "inputs": [{"path":"C:/workspace/work/stage/Source.cs","sha256":"既知のSHA256","bytes":123}],
  "allow_build": false,
  "builds": []
}
```

入力のSHA256/サイズ確認→原文コピー照合→変更の再確認をまとめる。結果はResult.json、短い入口はSummary.md。
不足・改変・重複・リンク経由・既存出力先を拒否する。各入力上限256MiB。

ビルドする場合は、Solが**コンパイル専用スクリプトの内容と引数を先に確認**する。
同スクリプトをinputsに加え、allow_buildをtrueにし、buildsへ `{"script":"絶対パス/Build.ps1","args":[],"timeout_seconds":120}` を記す。
その後だけ `--execute-build --pwsh <PowerShell7実行ファイル>` を追加する。
引数は配列で渡し、シェルの文字列評価はしない。非ゼロ終了・タイムアウト・入力変化で停止し、後続ビルドを実行しない。
スクリプトはコードを実行するため、ゲーム起動やRuntimeコピーを行うRunSmoke等を登録しない。
この補助自身にゲーム起動機能はないが、スクリプト内容の安全性まで自動証明するものではない。

結果がINPUTS_AND_BUILD_VERIFIED_ONLYでも、正式レビューやゲーム試験の合格ではない。
既存stageのSource/API確認、独立レビュー、Runtime現物確認、直列Native起動、原本全文レビューは従来どおり実施する。

## セーブ/XMLの差分

`rim_workflow.py xml-diff --before <元XML/rws> --after <比較XML/rws> --output <未作成フォルダー>`

両原文コピー・SHA256・行/列・属性・要素順・本文・空白・コメント・処理命令を使って調査箇所を整理する。
解析イベントはEvents.sqliteへ保存し、**全差分**をDifferences.jsonlへ出す。Summaryの最大12件は入口のみ。
DTD/外部実体や不正XMLは失敗し、部分出力を成功扱いしない。元ファイルは書き換えない。

XMLパーサーは改行、文字参照、CDATAなどの表記を正規化する。XMLイベント一致と元bytes一致を別々に報告する。
イベント差分ゼロでもbytesが異なればXML_EVENTS_EQUAL_BYTES_DIFFER。保存の厳密一致やゲーム互換のPASSには使わない。
同名要素は兄弟順で対応させるため、挿入で後続差分が多くなる場合がある。ゲームIDの推測対応や無視するfieldの設定はしない。
原本の場所・行番号と全文コピーから、従来の厳密比較へ戻って確認する。

## 作業別の消費観測

作業開始/終了にCodexのget_usage_limitsツールを読み、返ったJSONをwork内の別ファイルへ保存する。

```text
rim_workflow.py usage-record --raw <開始時のツールJSON> --label <工程名-begin> --output <開始記録フォルダー>
rim_workflow.py usage-record --raw <終了時のツールJSON> --label <工程名-end> --output <終了記録フォルダー>
rim_workflow.py usage-compare --before <開始記録フォルダー内に生成された日時名.json> --after <終了記録フォルダー内に生成された日時名.json> --output <未作成の比較.json>
```

JSON本体とツールのcontentラッパーの両方を受け付ける。APIキー・非公開エンドポイント・画面の推測値は使わない。
記録は既存枠のusedPercent、残量、window/reset、ラベルと記録UTC。欠測はnull。
同じ枠・reset時刻で増えた値だけを**パーセントポイントの観測差**として報告する。リセット跨ぎ、減少、欠測は比較不能。
全チャットで共有される枠なので他作業・丸めも影響する。専用トークン数や正確なクレジット代、節約率に換算しない。
記録UTCはファイル取り込み時であり、元API呼び出し時刻を自動復元しない。原本を取得した区切りで直ちに記録する。
細かい全コマンドではなく、実装・調査・正式レビューなど意味のある区切りで使用する。

## 検証

`python test_workflow.py --output <未作成の試験フォルダー>`。
2026-10-23は37自己試験に通過。別途、隔離したC#5ビルド、失敗時の後続停止、既知の27MB Prepared入力、既存MOD XMLで7項目を確認。
証拠は作業ルート `work/token-efficiency-phase2-20261023/`。正式なNative試験は実施していない。
