# 継承圏の制作

- **現行開発基準（2026-12-10〜）**：Steam 実装版 **RimWorld 1.7.5033 rev1153**（WaylithCLR / .NET 10.0）。ビルドは `Build/Build-1.7.ps1`（C# 5 `/langversion:5`・固定 `csc.exe`・30参照）。対象 DLC は Royalty / Ideology / Biotech / Odyssey（Anomaly 除外）。
- **マルチAI 3段階推論ルーティング（厳守）**：詳細手順は `Docs/WorkflowMultiAI.md` を参照。
  - **Tier 1（最難関）**：Antigravity（Neon High）＋必要時の Web 版 Gemini（GitHub `ousuke092816-debug/rimworld.mod` または `Tools/Export-GeminiBugfixBundle.ps1` の軽量 ZIP でバグ修正連携）。方針設計・仕様/セーブ互換判断・難所バグ分析・最終検収・GitHub push を担当。
  - **Tier 2（中間）**：Codex CLI（`gpt-6.1-terra` / `Tools/Invoke-CodexTerra.ps1`）。確定方針に基づく実装・テスト・ビルド検証・定型独立レビューを担当。
  - **Tier 3（軽量反復）**：ローカル AI（`rimworld-local`：通常 Saluki／不採用時 Qwen へ 1 度切替）。ログ整理・翻訳・XML 雛形・下書き限定（製品直接編集・ゲーム起動・正式 PASS 判定は不可）。
- 再開時は `Docs/ContextSummary.md` と `Docs/CurrentStatus.md` を正本として読む。Progress/NextSession/ResumeCurrentは入口のみ。stage原本・基準文書は必要箇所を追加で読む。
- 通常の調査はrg、限定行、Serenaの関数・型単位の取得を使い、変更のない全ソースや全ログを繰り返し出力しない。Serena不調時はrgと限定行に戻す。
- 長い通常ログは `Tools/LogIndex` で新規の索引を作り、Summary→該当行→元ログの順で調べる。元ログは上書きしない。索引の完全復元確認とゲームの合否は別判定。
- 旧セーブ移行・実ゲーム起動・正式な証拠レビューは既存手順を維持。必要な独立レビュー、全原本・全field確認、保全、失敗記録を省かない。要約だけでPASSにしない。
- 通常作業でサブエージェントを自動増殖させない。独立レビューには対象・契約・原本パスを絞った入力を渡す。原本アクセスを妨げず、全履歴の複製と重複作業を避ける。
- 単純なログ整理・報告草案・限定的なコード案は既存rimworld-local READMEの手順とInvoke-RimLocal.ps1を使う。最初にStart-RimLocal.ps1。過去の封印済みqueue/snapshotは編集しない。
- ローカル草案・Web Gemini 修正案の採否・統合・ビルドは上位層（Antigravity / Codex）が根拠箇所とビルド・検証結果を見て判断する。ローカル出力を正式な証拠の代替にしない。
- ローカルモデルの正本はrimworld-local/ModelPolicy.jsonとMODEL-SELECTION.md。通常Saluki、検査不採用時Qwenへ一度切替。二つの実GGUFを確認し、使用中/不明モデルを変更しない。旧queueのpinを修復せず、変更した補助を使う依頼は新queueにする。
- 通常の入力確認・コンパイル準備はTools/Workflowのpreflight、セーブの調査箇所抽出はxml-diffを利用する。正式レビューや既存Native起動手順を置換しない。
- 意味のある作業の開始/終了にはget_usage_limitsの原JSONをworkへ保存し、Tools/Workflowのusage-record/usage-compareで工程名付きの共有枠観測を残す。細かな全コマンドごとに呼ばず、欠測・reset跨ぎは推測しない。
- 状態更新はCurrentStatusとContextSummaryに集約し、入口3資料へ同文を複写しない。完成率を試験数から引き上げない。詳細証拠はstageに保存してリンクする。

導入内容・制約は `Docs/WorkflowMultiAI.md`・`Docs/TokenEfficiency.md`、ログ索引の使用方法は `Tools/LogIndex/README.md`。
