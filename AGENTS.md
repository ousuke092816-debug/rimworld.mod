# 継承圏の制作

- 再開時は `Docs/CurrentStatus.md` を正本として読む。Progress/NextSession/ResumeCurrentは入口のみ。stage原本・固定基準は必要箇所を追加で読む。
- 通常の調査はrg、限定行、Serenaの関数・型単位の取得を使い、変更のない全ソースや全ログを繰り返し出力しない。Serena不調時はrgと限定行に戻す。
- 長い通常ログは `Tools/LogIndex` で新規の索引を作り、Summary→該当行→元ログの順で調べる。元ログは上書きしない。索引の完全復元確認とゲームの合否は別判定。
- 旧セーブ移行・実ゲーム起動・正式な証拠レビューは既存stage手順を維持。必要な独立レビュー、全原本・全field確認、保全、失敗記録を省かない。要約だけでPASSにしない。
- Sol中心。通常作業でサブエージェントを自動増殖させない。許可済み/必須の独立レビューには対象・契約・原本パスを絞った入力を渡す。原本アクセスを妨げず、全履歴の複製と重複作業を避ける。
- 単純なログ整理・報告草案・限定的なコード案は既存rimworld-local READMEの手順とInvoke-RimLocal.ps1を使う。最初にStart-RimLocal.ps1。過去の封印済みqueue/snapshotは編集しない。
- ローカル草案の採否・統合・ビルドはSolが根拠箇所と提案を見て判断する。ローカル出力を正式な証拠の代替にしない。
- ローカルモデルの正本はrimworld-local/ModelPolicy.jsonとMODEL-SELECTION.md。通常Saluki、検査不採用時Qwenへ一度切替。二つの実GGUFを確認し、使用中/不明モデルを変更しない。旧queueのpinを修復せず、変更した補助を使う依頼は新queueにする。
- 通常の入力確認・コンパイル準備はTools/Workflowのpreflight、セーブの調査箇所抽出はxml-diffを利用する。正式レビューや既存Native起動手順を置換しない。
- 意味のある作業の開始/終了にはget_usage_limitsの原JSONをworkへ保存し、Tools/Workflowのusage-record/usage-compareで工程名付きの共有枠観測を残す。細かな全コマンドごとに呼ばず、欠測・reset跨ぎは推測しない。
- 状態更新はCurrentStatusだけに集約し、入口3資料へ同文を複写しない。完成率を試験数から引き上げない。詳細証拠はstageに保存してリンクする。

導入内容・制約は `Docs/TokenEfficiency.md`、ログ索引の使用方法は `Tools/LogIndex/README.md`。
