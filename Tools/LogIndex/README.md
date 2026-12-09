# 通常ログの可逆索引

PowerShell 7/.NETで使用する開発ツール。製品DLLには組み込まない。
元ログを保持し、同型の行をまとめたSummaryと元行番号から必要な箇所を読む。

```powershell
pwsh -NoProfile -File Tools/LogIndex/New-RimLogIndex.ps1 -Source '<元ログ>' -OutputDirectory '<未作成の索引フォルダー>'
pwsh -NoProfile -File Tools/LogIndex/Read-RimLogIndex.ps1 -Index '<索引フォルダー>' -Source '<元ログ>'
pwsh -NoProfile -File Tools/LogIndex/Read-RimLogIndex.ps1 -Index '<索引フォルダー>' -Line 123
pwsh -NoProfile -File Tools/LogIndex/Read-RimLogIndex.ps1 -Index '<索引フォルダー>' -RestoreTo '<未作成の復元ファイル>'
```

最初にSource付きで検証し、Summary.mdで該当型と行番号を調べる。
時刻・0xアドレスを変数化しても、その全値・順序・改行・元バイトを保持する。
Templates.jsonとOccurrences.jsonlが可逆データ、Manifest.jsonが元SHA256/構成物SHA256/件数。
表示はUTF-8プレビューであり、長いプレビューは省略表示と明示する。未知の行も残す。
文字コードに依存しない正確な内容は復元バイトで確認する。

元ログ・既存の出力先は上書きしない。上限は各入力/索引ファイル64MiB、250000行。
索引が展開で上限を超えても切り捨てず失敗する。失敗した出力を完成扱いせず、別の新規先で作り直す。
構成物SHA256は事故破損の検知用で、署名ではない。原本の既知のSHA256との結合が必要。

`EXACT_LOG_BYTES_VERIFIED_ONLY` はバイト一致のみ。`NativeTestPassed` は常にfalse。
正式レビューのraw全文・XML/PE・全field照合・独立レビューは従来どおり実施する。
索引やローカルLLMの要約だけで実ゲームをPASSにしない。

調査用に文字として読む場合は、追加の `strict_decode.py --source <原本> --encoding cp932 --output <未作成フォルダー>` を使用できる。符号化はutf-8/cp932から明示する。全bytesの厳密decode→再encode一致を要求し、置換文字で不正bytesを隠さない。Original.binとDecoded.txtを別保存する。UTF8で読めないことを理由に元ログを書き直さない。7単体試験と175065bytesの実ログを確認済み。表示用の派生テキストであり、正式監査の原bytesの代替ではない。

検証：`Test-RimLogIndex.ps1 -OutputDirectory '<新規先>' [-NativeLog '<既存ログ>']`。
2026-10-23は境界・改行・バイナリ・改変・誤った成功表示の拒否と実ログ復元の35項目を確認。
