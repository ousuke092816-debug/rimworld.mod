# 継承圏の不具合報告

Windows の PowerShell で診断 ZIP を作成できます。ゲームを終了し、問題を再現した直後のログを使ってください。スクリプトはこのプロジェクトの `Tools` フォルダーにあります。

```powershell
& 'C:\path\to\Collect-PlayerBugReportBundle.ps1' -OutputZip "$env:USERPROFILE\Desktop\Inheritance-report.zip" -SavePath 'C:\path\to\your-save.rws'
```

パスは実際の場所に置き換えてください。セーブの情報が不要なら `-SavePath` とその値を省略できます。既存 ZIP は上書きしません。標準の保存先にログや設定がない場合は `-PlayerLog 'ログのパス' -ModsConfig '設定のパス'` を追加してください。実行が制限された場合は、信頼できる配布元のスクリプトであることを確認し、PowerShell の実行ポリシーを管理者や環境の方針に従ってください。

ZIP にはパスを置換した `Player.log` と `ModsConfig.xml`、継承圏のセーブ内スキーマ番号のみの抜粋、確認案内が入ります。セーブ全体は含まれません。セーブに対象コンポーネントや番号がない場合はその旨を記録します。

**送信前に ZIP を開いて全ファイルを確認してください。** 自動置換は完全ではありません。ログや MOD 一覧にはユーザー名、別形式のパス、メールアドレス、トークン、サーバー名などが残ることがあります。不要な情報を削除し、公開を望まない内容が残る場合は共有しないでください。ZIP の作成だけでは送信されません。

報告にはゲームと MOD のバージョン、使用中の Royalty / Ideology / Biotech / Odyssey、再現手順、期待した結果と実際の結果を添えてください。ZIP は信頼できる報告先にのみ自分で添付してください。
