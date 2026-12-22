# 翻訳スターターガイド

対象は Royalty / Ideology / Biotech / Odyssey です。正準名称は `TranslationGlossary_Master.csv` の指定を参照してください。現時点の CSV は指定された10名称のみで、全 UI 用語の索引ではありません。

各モジュールの `Languages/English` を参照し、翻訳先言語の `Keyed` と `DefInjected` の構造、XML 要素名、キーを維持してください。要素の値を翻訳し、`{0}` や `{NAME}`、`[PAWN]` のような置換記号は文字と個数を維持します。XML の特殊文字は XML としてエスケープします。

モジュールごとに次を実行します。参照と翻訳はそれぞれ言語ディレクトリです。

```powershell
powershell -NoProfile -File Tools\Test-CommunityTranslationPack.ps1 -ReferenceRoot <参照ディレクトリ> -TranslationRoot <翻訳ディレクトリ>
```

この検証は XML 構文、キーの重複・欠落・余分、空の値と一部の置換記号を確認します。翻訳の意味、表示、全種類の記号、ゲーム内動作は人手で別途確認してください。
