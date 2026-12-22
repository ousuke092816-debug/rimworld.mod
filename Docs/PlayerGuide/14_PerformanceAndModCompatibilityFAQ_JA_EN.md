# パフォーマンスと他 MOD 互換 FAQ / Performance and Mod Compatibility FAQ

## はじめに / Before you start

継承圏（Inheritance Sphere）v0.5.0 向けの案内です。以下の実測は **0.4.18、Steam RimWorld 1.7.5041 rev1065、Windows の隔離 headless 環境**での結果であり、v0.5.0 やすべての環境での動作保証ではありません。

This guide is for Inheritance Sphere v0.5.0. The measurements come from **version 0.4.18 on Steam RimWorld 1.7.5041 rev1065 in an isolated Windows headless environment**; they do not guarantee results for v0.5.0 or every setup.

## ロード順 / Load order

**Q. どの順に並べる？ / What order should I use?**

Mod 一覧の上から下に、次を目安にしてください。使用しない外部 MOD は省略できます。各 MOD の依存関係や指示も確認してください。

Use the following top-to-bottom order as a starting point. Omit external mods you do not use, and check each mod's own dependencies and instructions.

1. Harmony、RimWorld Core と使用する公式 DLC / Harmony, RimWorld Core and enabled official DLC.
2. 使用する外部 MOD：Humanoid Alien Races（HAR）、Combat Extended（CE）、RimHUD、Dubs Bad Hygiene、Vanilla Expanded Framework（VEF）、必要なライブラリー / Enabled external mods: HAR, CE, RimHUD, Dubs Bad Hygiene, VEF and required libraries.
3. 継承圏 Core → 継承圏 World → 継承圏 Colony / Inheritance Sphere Core → World → Colony.

Stage 8 では継承圏の各部分に外部 MOD より後の読み込み指定があり、World と Colony は継承圏 Core より後です。外部 MOD 同士の上記掲載順が唯一の正解と検証されたわけではありません。

Stage 8 specifies that the Inheritance Sphere modules load after the listed external mods; World and Colony also load after Inheritance Sphere Core. The order among the external mods listed above has not been established as the only valid order.

## 互換性 / Compatibility

**Q. 一緒に使える？ / Can I use them together?**

Stage 8 では Harmony、HAR、RimHUD、Dubs Bad Hygiene、VEF の実物を使用し、CE と HugsLib は試験用スタブを使用しました。混成構成で保存と再読込を確認しましたが、実物 CE・HugsLib、全ロード順、長期プレイ、旧セーブ移行、画面の見た目は未確認です。CE 対応は欠落項目の補完に限り、弾薬・装甲値・発射処理の変換は対象外です。

Stage 8 used actual copies of Harmony, HAR, RimHUD, Dubs Bad Hygiene and VEF, with test stubs for CE and HugsLib. Saving and reloading were checked in the mixed setup. Actual CE and HugsLib, all load orders, long sessions, old-save migration and visual presentation remain unverified. CE support only restores certain missing fields; ammunition, armor values and projectile behavior are outside its scope.

## 性能 / Performance

**Q. 1,883 TPS は何を意味する？ / What does 1,883 TPS mean?**

Stage 9 の計測版では、4 DLC・日本語構成の総合速度が変更後 **1,883.29 TPS**（3回の中央値）でした。変更前中央値は 1,850.17 TPS です。250×250 のマップ、24都市、30,000 実 tick と日次処理などを含む60日相当の試験で、計測負荷も含みます。描画・起動・保存は分母に含みません。通常の長期連続プレイや画面のフレームレートを表す数値ではなく、実行間のばらつきも大きいため、速度向上は保証できません。

In Stage 9, the instrumented build reached **1,883.29 overall TPS**, the median of three after-change runs with four DLC and Japanese enabled; the before median was 1,850.17 TPS. The test used a 250×250 map and 24 cities, with 30,000 actual ticks plus daily processing and other work over 60 equivalent campaign days. Measurement overhead is included; rendering, startup and saving are excluded from the denominator. This is neither a normal continuous long-play benchmark nor a frame-rate measurement, and run-to-run variation prevents a promise of improvement.

**Q. 重いときは？ / What if the game slows down?**

セーブを複製し、同じ場面で有効 MOD の構成を控えて比較してください。変更は一度に一つずつ試し、元の構成に戻せるようにします。領域表示の再生成には負荷が残り、長期的なメモリの傾向は未確定です。

Back up your save, record the enabled mod list, and compare the same situation. Change one thing at a time and keep a way to restore the original setup. Territory overlay regeneration still has a cost, and long-term memory behavior remains unresolved.

## トラブルと Player.log / Troubleshooting and Player.log

**Q. 問題を調べるには？ / How do I investigate a problem?**

1. セーブを複製し、ゲーム・DLC・MOD の版とロード順、症状、再現手順を記録します。
2. 問題を再現した後、Windows のエクスプローラーのアドレス欄に `%USERPROFILE%\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios` を入力し、`Player.log` をコピーして確認します。次の起動でログが変わる可能性があるため、先にコピーを保管してください。
3. `Error`、`Exception`、`Inheritance` や関係する MOD 名を検索し、最初の関連エラーと前後の文脈を確認します。警告だけで原因を断定しないでください。
4. 共有する際は個人情報を確認し、ログのコピー、再現手順、版とロード順を添えます。セーブや MOD 構成の変更はバックアップ上で一つずつ試します。

1. Back up the save and record game, DLC and mod versions, load order, symptoms and reproduction steps.
2. After reproducing the issue on Windows, enter `%USERPROFILE%\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios` in File Explorer's address bar. Copy and inspect `Player.log` before launching again, since a later launch may change it.
3. Search for `Error`, `Exception`, `Inheritance` and relevant mod names. Read the first relevant error and surrounding context; a warning alone does not establish the cause.
4. Before sharing, check for personal information. Include a copy of the log, reproduction steps, versions and load order. Test save or mod-list changes one at a time on backups.

## 根拠 / Sources

- [Stage 8: 主要 MOD 共存検証 / Mod compatibility verification](../../work/stage8-compat-1219/ModCompatVerificationReport.md)
- [Stage 9: 長期プレイの負荷と保存互換性 / Long-run performance and save compatibility](../../work/stage9-perf-1219/LongRunPerformanceReport.md)
