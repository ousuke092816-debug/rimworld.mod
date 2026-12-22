# 翻訳貢献ガイド / Translation contribution guide v0.5.0

## 日本語

1. `Docs/CommunityKit/Locales/` の対象言語 XML と既存訳を確認し、担当範囲と疑問点を共有します。`Tools/CommunityKit/Export-TranslationTemplateCsv.ps1` を実行すると、`work/codex-terra-wave22/865a-All8LocalesMatrix.csv` にキー別8言語対照表ができます。空欄は未収録または欠落を意味します。XML が欠けると終了コード 1 です。
2. CSV は UTF-8 BOM 付き、カンマ区切りです。表計算ソフトではテキストとして読み込み、キーを変更せず担当言語の値を提案してください。数式実行を防ぐため危険な先頭文字を持つセルにはアポストロフィを付けています。これは保護用であり、XML の翻訳文にコピーしないでください。TSV が必要ならタブ区切りとして保存し、同じ保護を維持してください。CSV/TSV は自動的に XML へ反映されません。
3. `{0}`、`{NAME}`、`[PAWN]` などの置換記号は綴り・個数を維持し、文法に必要なら順序だけ調整します。XML のキーと構造を維持し、`&` や `<` は XML でエスケープします。改行も確認してください。
4. 正準10名称は [TranslationGlossary_Master.csv](TranslationGlossary_Master.csv) の承認済み表記を参照し、勝手に改名しないでください。リラ・継ぎ手は一つの名称です。既存訳と文化文脈も確認し、繁体字訳には簡体字を使わないでください。
5. 対象ファイル、キー、変更前後、理由と未解決事項を添え、管理者にレビューを依頼します。XML に反映した後、リポジトリのルートから次を実行します。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tools\CommunityKit\Test-All8CommunityLocales.ps1 -ReportPath work\translation-check.md
$LASTEXITCODE
```

終了コード 0 は検査通過、1 は欠落・不一致等を示します。全16ファイルが必要です。検査は波括弧トークンなどの一部のみを対象とし、意味、全記号、用語、画面表示、ゲーム内挙動を保証しません。レポートと人手確認結果を添えて提出してください。

## English

1. Review the target XML and existing translations in `Docs/CommunityKit/Locales/`; coordinate the scope and questions. Run `Tools/CommunityKit/Export-TranslationTemplateCsv.ps1` to create `work/codex-terra-wave22/865a-All8LocalesMatrix.csv`, with eight language columns by part and key. Empty cells may indicate missing content. Missing input files produce exit code 1.
2. The CSV uses UTF-8 with BOM and comma separators. Import as text, keep keys unchanged, and propose values in your language. An apostrophe is prefixed to potentially executable spreadsheet cells; it is an export safeguard and must not be copied into XML text. For TSV, export as tab-separated text while retaining that protection. CSV/TSV edits do not update XML automatically.
3. Preserve the spelling and number of placeholders such as `{0}`, `{NAME}`, and `[PAWN]`; reorder only as grammar requires. Preserve XML keys and structure, escape XML special characters such as `&` and `<`, and check meaningful line breaks.
4. Use the ten approved names in [TranslationGlossary_Master.csv](TranslationGlossary_Master.csv) consistently; Lira, the Inheritor is one name. Check existing translations and cultural context. Use traditional characters for the Traditional Chinese translation.
5. Submit the file, key, before and after text, rationale, and open questions for maintainer review. After applying changes to XML, run the command above from the repository root and include the report and human review. Exit code 0 means the scripted checks passed; 1 indicates findings, including missing files. All 16 files are required. The checker covers only some tokens and cannot establish meaning, complete placeholder preservation, glossary fidelity, visual layout, or in-game behavior.
