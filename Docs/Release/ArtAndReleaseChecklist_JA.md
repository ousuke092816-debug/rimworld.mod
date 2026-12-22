# 継承圏（Inheritance Sphere）残アート追加＆Steam Workshop 公開手順チェックリスト

## 1. すでに完成・自動配線済みのアート（132 / 132 枚 + 立ち絵・バナー）
- **60 文化アイテム**（6 文化 × 建築 4 / 武器 2 / 衣服 2 / 交易品 2）：`Art/Processed/` → 自動配線・実機 0 エラー確認済
- **72 種族素体パーツ**（6 種族 × 男女 × 頭/胴 × 3 方向・バニラ服適合キャリブレーション済）：自動配線済
- **6 種族円形ゼノタイプアイコン**：`Textures/Inheritance/UI/Xenotypes/INH_Xeno_*.png`（自動生成）
- **ストーリーテラー《リラ・継ぎ手》立ち絵**：`LiraLarge.png` / `LiraTiny.png`（自動生成）
- **3 MOD Steam Workshop プレビュー（640×360）**：`Art/Processed/WorkshopPreviews/Inheritance.{Core,World,Colony}_Preview.png`（自動生成＆ステージング済）

---

## 2. 今後ユーザーがアートを作成したら 1 コマンドで組み込める項目

### A. 6 種族アニメ髪型 12 種（9 枚の 2×2 シート `H01`〜`H09`）
1. プロンプト集：[Docs/ArtDirection/ChatGPT_AnimeHair_12Styles_9Sheets_2x2.md](../ArtDirection/ChatGPT_AnimeHair_12Styles_9Sheets_2x2.md)
2. 生成した 9 枚の PNG を `C:\Inheritance\Art\HairSheets\` へ保存。
3. 以下の 2 コマンドを実行するだけで自動切り出し・透過・`SpeciesAnimeHairDefs.xml` 自動配線が完了します：
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Split-HairSheets2x2.ps1
   powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Stage-Mod175036.ps1 -IncludeGeneratedContent
   ```

### B. 還元群 7 ユニット＋大還元床（オリジナル見た目制作後）
- ローカル AI 草案のプロンプト下書き参照先：`work/local-strata-batch-20261214/outputs/R05_Swarm_7Units_ArtPrompts_2x2.md`
- 7 ユニット（滑走体・摂取体・膜盾体・圧射体・凝殻体・運搬体・大還元床）の見た目が決まり次第、現行の 5 `PawnKindDef` を 7 ユニットへ差し替え・専用テクスチャ配線します。

---

## 3. 安全・隔離プレイテストの起動方法（実 Steam 環境は無変更）
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Launch-Playtest175037.ps1
```
- 実ゲームの画面で以下を目視確認できます：
  1. ストーリーテラー選択画面の《リラ・継ぎ手》＆ 8 シナリオ
  2. ワールドマップの 24 都市＋3D 領土オーバーレイ（文化圏／支配圏／安全度／OFF）
  3. 都市タブからの **地区マップ入場**（Tier 1 村 vs Tier 4 首都ダブル商人・アニメ種族 NPC・現地外交交渉・安全帰還）
  4. **10 大外交 3 択レター**・**12 文化依頼ボード**・**6 大協働技術交流**・**都市包囲防衛＆解放**・**リラの年代記**・**4 DLC 統合ハブ**・**委任拠点ドロップポッド**

---

## 4. Steam Workshop 配布用 ZIP の生成方法
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Build-ReleasePackage175037.ps1
```
- 出力先：`work/release-package-175037/InheritanceSphere_0.4.18-rw1.7.5041.zip`（3 MOD・3 `Preview.png`・日英紹介文・攻略ガイド・`SHA256SUMS.txt` 同梱）
- Workshop 紹介文コピー元：
  - 日本語：[SteamWorkshop_Description_JA.md](SteamWorkshop_Description_JA.md)
  - 英語：[SteamWorkshop_Description_EN.md](SteamWorkshop_Description_EN.md)
