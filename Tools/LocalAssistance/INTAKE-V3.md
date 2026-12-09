# 新しい補助依頼の回答受け取り

旧assist_queue.pyと旧queueは変更しない。新しい依頼で `response_intake.py` を使う。

```text
python response_intake.py --response <応答原文> --job <一件のjob.json> --finish-reason stop --reference-complete --output <未作成の結果フォルダー>
```

`--reference-complete` は当該生成のbudget/inputs/usageを調べ、入力省略なし・finishReason=stopを確認してから付ける。自己申告だけで推測しない。元の応答bytesは拒否時もOriginalResponse.binへ保存する。単独のJSON objectまたは外側だけのJSONフェンスを解析し、重複key、NaN/Infinity/桁あふれ、余分な本文、複数JSON、不正Unicode、深すぎる入れ子を拒否する。説明本文からJSONだけを拾ったり、欠けた値を補ったりしない。

翻訳の数字・置換記号・タグに加え、「一人」などの漢数字と助数詞も保守的に保持する。意味が同じでも表記を自動変換しない。変更なしの訳は空note可、変更行は400文字以内の非空note必須。コードのreasonは変更不要でも非空の理由を要求する。意味や理由の事実性をこの検査だけで証明しない。

新規依頼の指示にも、分類と制限を具体的に書く。

- XML：ResearchProjectDefは研究、RecipeDefは行為、ThingDefは物品など、当該雛形の分類を指定する。label英日70文字以内、description英日300文字以内。素材・成果物・API・効果を推測追加しない。
- 翻訳：維持費、委任拠点、装備、試作、未対応、保留、再試行等の必要な説明を削除しない。原訳と英語が食い違う場合は、実装の確認なしに片方へ揃えない。
- 限定コード：具体的な不具合がなければ変更不要。対象symbol/sourceRefはnull不可。理由と本文をSolが確認し、必要なコンパイル・境界検査を行う。

出力のCANDIDATE_REQUIRES_SOL_REVIEWは候補だけ。形式通過後でも、装備説明の削除や雛形にない骨の生産などを実際の試運転で不採用にした。旧結果を成功へ変更せず、製品へ自動統合しない。6件の試運転記録はwork/saluki-capability-reassessment-20261023/RemediationCheckpoint-001。
