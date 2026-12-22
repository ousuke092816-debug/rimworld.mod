# v0.5.0 アート最終工程ランブック

この文書は全システム完了後に実施する作業手順であり、実施済みの証拠ではない。各チェックは担当者・日時・入力と出力のパス・結果・証拠を残してから記入する。失敗や未実施はそのまま記録し、修正後に該当工程から再検証する。

## 1. 着手条件と保全

- [ ] システム完了、対象版、依存関係、実機検証担当と独立レビュー担当を確認する。対象は Royalty / Ideology / Biotech / Odyssey。
- [ ] 正準表記は星墓・鉄樹・炉・白冠・潮環・空標・還元群・継承圏・リラ・継ぎ手・この星の家を使う。
- [ ] 入力原画と現行成果物の一覧、件数、SHA-256 を保存し、書き込み可能な新規作業領域と復元手順を用意する。並行作業中の領域は変更しない。
- [ ] 下記コマンドは `C:\Inheritance` を起点とし、例のパスを実際の専用作業領域に置き換える。出力先は入力と分け、既存成果物を上書きしない。
- [ ] 原画の使用権、種族対応、シルエット、方向、透過、欠損の有無を確認し、採否を記録する。

## 2. 6種族 × 16髪型

- [ ] 星墓・鉄樹・炉・白冠・潮環・空標の各種族について、各16型の南・東・北の原画を揃える。各種族の入力フォルダーに `S1.png`〜`S4.png`、`E1.png`〜`E4.png`、`N1.png`〜`N4.png` を置く。各シートは1024×1024 PNG、2×2区画で左上・右上・左下・右下の順に4型を配置する。
- [ ] 各区画に余白を設け、空画像や区画端への接触を除く。外周に連結する純白は透明化され、囲まれた白は残る。意図した白と輪郭を出力で確認する。
- [ ] 種族ごとに異なる空の出力先を指定し、6回実行する。例：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/ArtPipeline/Build-SixSpeciesHairPack.ps1 -InputDir work/art-final/input/starmound -OutputDir work/art-final/output/starmound
```

- [ ] 各回の終了コード、48枚の256×256 PNG、16 HairDef、型と方向の対応を記録する。合計は6組、96型、288枚。生成器は毎回同じ `INH_Hair_H01`〜`H16` を使うため、6組をそのまま統合しない。
- [ ] 種族別の一意な defName・texPath・ファイル名、種族への適用方法と翻訳を現行定義に照らして設計し、参照先の一致と重複なしを検証する。生成器だけでは種族制限を保証しない。画像の切れ、縮尺、頭部との位置、左右反転を目視する。

## 3. 還元群8体

- [ ] A・B を南、C・D を東の2×2正方シートとして用意する。A/C の区画順は Glider、Ingestor、MembraneShield、PressureSpitter。B/D は HardenedShell、Carrier、NodeCommander、GreatReductionBed の順。ただし D の最後の区画は使わない。
- [ ] 最初の7体の `名前_north.png` を別フォルダーに揃える。8体目は南のみであり、不足方向を推測して生成しない。シートは偶数辺の正方形、北画像も正方形とし、各画像に余白を設ける。
- [ ] 出力親を先に作成し、存在しない出力先を指定する。例：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/ArtPipeline/Build-ReductionSwarmArtPack.ps1 -SheetA work/art-final/input/A.png -SheetB work/art-final/input/B.png -SheetC work/art-final/input/C.png -SheetD work/art-final/input/D.png -NorthDir work/art-final/input/north -OutputDir work/art-final/output/swarm
```

- [ ] 終了コードと22枚（7体×3方向＋1体×1方向）を記録する。既定サイズは512×512。外周連結の純白除去、余白、方向、画質、各定義の参照と実際に必要な方向を確認する。不足があれば仕様を確定し原画から修正する。PNG検査器は `_south` など方向接尾辞を持つ名前に南・東・北の3枚を要求するため、この南のみの8体目はそのままでは不足2枚として失敗する。単方向を許容する定義と参照を確認し、検査器の例外方式を担当者が確定するまで対象を未検証とする。画像を複製して合格させない。

## 4. 体格・装備フィット

- [ ] `work/codex-terra-wave12/527a-BodyApparelFitMeasurements.md` の全行を原本として確認する。168枚は `Art/Processed` と当時のステージの両方を含む測定数であり、168種類の固有画像や修正済み枚数を意味しない。対象パスごとに現行版との対応と差分を記録する。
- [ ] 測定は alpha > 0 の画素、外接矩形、占有率、重心を示す。候補倍率は種族間の相対幅からの提案であり、実測 drawSize や装備位置ではない。装備の単体画像から着用時のずれを確定しない。
- [ ] 現行の親定義、描画経路、着用画像、向き、現在の drawSize を別途確認し、画像ごとに修正要否・根拠・変更前後を台帳化する。必要な画像のみ作業用複製で調整し、意図した種族の輪郭を保持する。
- [ ] 男女・南東北の身体と頭部、装備の組合せを照合し、境界、重なり、頭部接合、透明縁を確認する。元の168行それぞれを対象外・変更なし・変更ありに分類し、欠落を残さない。
- [ ] 修正後に新規レポート先を指定して監査を再実行し、入力先と件数が現在の成果物に対応するか確認する。この監査は固定の2ルートを読むため、隔離コピーだけを評価する目的に流用しない。固定入力と投入物の対応を確認できなければ結果は投入物の証拠にならず、専用の安全な検証方法を確定するまで未検証とする。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/ArtPipeline/Audit-BodyApparelFitAndScale.ps1 -OutputPath work/art-final/evidence/body-audit.md
```

## 5. 投入と機械検証

- [ ] 採用済み画像と定義を隔離ステージへ投入し、パス・大文字小文字・一意性・参照・画像数を照合する。変更一覧と各 SHA-256 を保存する。
- [ ] 出力先を明示して検証する。下記は合成試験に加え固定のステージと実画像を読むため、対象が現行投入物と一致することを先に確認する。固定ステージが投入物と一致しない場合、統合検査の固定ステージ部分は投入物の証拠にならない。固定領域を変更せず、専用の安全な検証方法を確定するまで未検証とする。レポートと生成ログの全項目、終了コードを確認する。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/ArtPipeline/Verify-ArtDropInReady.ps1 -ReportPath work/art-final/evidence/pipeline.md
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Tools/ArtPipeline/Test-AllModPngTextures.ps1 -Directory work/art-final/stage -ReportPath work/art-final/evidence/png.md
```

- [ ] PNG検査の対象数、形式、透過、孤立した薄いアルファ画素、エラーを確認する。サイズが混在する場合は用途別に検査し、期待寸法を指定する。異常は修正後に再検査する。
- [ ] 機械検査の成功は視覚品質や実機フィットの証明ではない。定義検証、配布物検査と既存の旧セーブ移行手順を別途実施し、原本と失敗記録を保全する。

## 6. Vulkan 実機目視と最終検収

- [ ] 実機試験は別工程として既存の Native 起動・保全手順に従い、対象版、GPU、ドライバー、Vulkan 使用の根拠、DLC、導入物のハッシュを記録する。起動前後のログと保存データを保全する。
- [ ] 6種族の16髪型を各方向・男女頭部で確認し、着用装備との干渉、拡大縮小、透明縁、切れ、反転を撮影する。還元群8体は存在する各方向と動作・重なりを確認する。
- [ ] 身体・頭部・着用装備を男女・方向別に照合し、問題の画像、再現条件、変更前後の画面を残す。エラーや警告も原ログに紐付ける。確認できない組合せは未検証と記録する。
- [ ] 指摘修正後は対象の機械検証と実機確認を再実施し、独立レビューで全原本・全フィールド・全対象の証拠を確認する。Tier 1 が仕様、互換性、残課題と配布物を最終検収する。
- [ ] 最終台帳に担当、日時、コマンド、終了コード、対象件数、成果物と原ログのパス、SHA-256、失敗・再試行、未検証範囲、採否を記す。全条件が揃うまで完了としない。
