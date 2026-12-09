# 制作時の読み込み量を抑える運用（2026-10-23）

## 導入したもの

- RTK 1.0.1は既設のまま使用。通常のコマンド出力を圧縮し、不明点だけ元出力へ戻る。
- [可逆ログ索引](../Tools/LogIndex/README.md)を追加。繰り返し行・時刻・アドレスをまとめて調べ、必要な元行へ移る。全値・元バイト・行順・改行は保存する。
- 制作状況の正本を[CurrentStatus.md](CurrentStatus.md)へ一本化。Progress/NextSession/ResumeCurrentは入口に変更。旧4資料はHistory/20261023-token-efficiencyへ原文とSHA256付きで保管。
- [作業指示](../AGENTS.md)に、限定検索、重複読み込みの回避、Sol中心、通常サブエージェントの抑制、既存ローカルLLMへの限定委任を設定。
- ローカルworkerのNew-BulkQueueとUpdate-LocalReportsは正本を参照するよう更新。過去queue/封印済みsnapshotには触れない。今回workerは起動していない。

## 確認できた効果

実ログ1873行・175726bytesを132型に整理し、人間向けSummaryは17080bytes（約90.3％減）。元バイトへの完全復元も確認した。
これは**表示用テキストのバイト数**で、保存容量の削減率やCodex全体のトークン・5時間枠の節約率ではない。
可逆索引は全値を別途保持するため、索引全体が元ログより大きくなる場合もある。

ログツールの検証は35項目成功。空ファイル、末尾改行なし、日本語、混合改行、BOM、不正UTF-8、改変、順序変更、上書き拒否、誤ったNative成功表示の拒否、実ログの完全復元を含む。
証拠は作業ルートの `work/token-efficiency-implementation-20261023/LogTests-001/Result.json`。
正式なゲーム試験を新たに実施したという意味ではない。

## SerenaとCodex設定

Serena 2.1.0をゲームと別の専用環境に導入。C#参照は[project.yml](../.serena/project.yml)で読み取り専用、公開ツールは初期説明・型一覧・関数検索・参照検索の4つに限定する。
起動は[専用スクリプト](../Tools/Serena/Start-ReadOnlySerena.ps1)。専用Serena設定側も公開ツールを同じ4つに制限する。
MCPクライアントから4ツールだけの公開、初期説明、実ソースModuleCatalogue.csの型一覧、Require関数本文の取得を確認した。
このプロジェクトには.sln/.csprojがなく初期索引の待機警告が出るが、上記の取得は成功した。ファイル横断の参照検索の完全性は未確認。空の結果を「参照なし」と断定せずrgでも確認する。
試験は `work/token-efficiency-implementation-20261023/Serena-Test-004.log`。先行試行の失敗も同フォルダーに保持。
依存する.NET 10ランタイムも専用フォルダー内。Windowsのパス長を避けるため状態フォルダーは短いパスを使用する。
プロジェクトの親作業ルート `.codex/config.toml` に登録。全体設定には、このフォルダーを明示するtrust登録だけを追加した。連携・スキルの変更はこの作業フォルダー内に限定する。Codexで反映するには再読み込みが必要になる場合がある。
現在のチャットでSerenaツールが再読み込みされたことまでは確認していない。接続前でもログ索引と引き継ぎルールは利用可能。

既存のユーザー設定は `service_tier = "default"`（Standard）、Sol/low。今回これを変更していない。現在のチャットにUI側の上書きがあるかは設定ファイルだけでは確認できない。

設定根拠：[OpenAI公式設定リファレンス](https://learn.chatgpt.com/docs/config-file/config-reference)、[Serena公式Codex接続案内](https://oraios.github.io/serena/02-usage/030_clients.html)。

## 維持する判定手順

旧セーブ移行、実ゲーム起動、正式レビューは既存stageの原本・全field・独立確認の手順を維持する。LLMの要約、Serenaの抽出、ログ索引の一致確認は正式なNative PASSを代行しない。
LLMLingua等の情報を落とす圧縮は証拠用途に導入しない。

## 追加導入（2026-10-23）

この作業フォルダーで文書・PDF・表計算・スライド・テンプレート・可視化・Chromeの7プラグインと、Blender/node_replの2サーバーを無効化。関係のない30スキルも明示的に外し、スキル一覧上限を2000tokensに設定した。
画像生成、ブラウザー/コンピューター操作、レビュー用の既存手順は維持する。アートや文書工程では必要なものをプロジェクト内だけ再有効化する。
当初はフォルダー設定がCLIに読まれていなかった。ユーザー設定へこの作業フォルダーだけを明示登録した後、CLIでBlender/node_replが無効、Serenaが有効になることを確認。現在チャットのツール一覧とスキル一覧の再読込までは未確認。

[Workflow補助](../Tools/Workflow/README.md)で、入力の保全・ハッシュ照合・任意の確認済みコンパイルを一括化し、XML全差分と原行位置の抽出、共有利用枠の工程別観測を追加した。
37自己試験と7統合確認に成功。既知のPrepared原本を照合したが、coldのSource/build/Runtime/Nativeは未実施のまま。

ローカルモデルはSaluki IQ2 Mix MTPとQwen IQ4_XSを同じ短い3課題で比較。両方3/3通過、今回の応答はSalukiの方が速かったため通常の候補・整理・限定コード案はSalukiを優先する。不採用時はQwenへ一度切替。結果は小標本であり、広い品質同等性や長文の性能は未確定。
正本はrimworld-local/ModelPolicy.jsonとMODEL-SELECTION.md。各モデルの出力、速度、C#5コンパイルと振る舞い確認は `work/token-efficiency-phase2-20261023/ModelComparison-002/` に保持する。

Salukiの制作補助用設定をModelRuntime.jsonへ保存。RX 9070 XT約16GBでcontext32768・GPU max・parallel1・非思考・temperature0.1を使用する。既存Flash Attention/KV GPU/MTPを維持。LM Studio GUI全体の既定値を書き換えたものではない。
InputLimits.jsonで省略時の資料上限をログ/報告10000文字、コード案20000文字、文章候補3000文字に分けた。小さい明示上限は優先し、打ち切りをbudget.jsonへ記録する。Qwenのcontext8192は維持し、8kモデルへ6000文字超の資料は送らない。
