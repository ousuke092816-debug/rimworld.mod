# 継承圏 v0.5.0 — 既知事項とFAQ / Known issues and FAQ

## 日本語

**状態：最終アート投入前のシステム先行RCです。** 仮の画像や未完成の見た目が残る場合があります。正式完成版を意味しません。画面の目視確認、長期プレイ、他MODとの全組合せ、Tier 1最終検収は未完了です。

### DLCと動作

| 構成 | 遊び方と注意 |
|---|---|
| 本体のみ（0 DLC） | 継承圏の基本システムを利用できます。DLCを必要とする内容は利用できません。 |
| 1〜3 DLC | 有効なDLCに対応する内容だけが追加されます。欠けているDLCの内容は表示・利用できない場合があります。組合せごとの実機動作は保証されません。 |
| 4 DLC（Royalty、Ideology、Biotech、Odyssey） | 各DLCに対応する内容を利用できます。全機能や他MODとの共存を保証するものではありません。 |

既存の隔離テストは主に旧版0.4.18の本体のみと4 DLCを対象としています。DLCの途中追加・削除前にもセーブを別に保管してください。

### 導入：Steam 1.7.5041

1. SteamでRimWorldを更新し、ゲームのタイトル画面で1.7.5041を確認します。既存セーブをバックアップします。
2. 入手した配布物の案内に従い、手動配布なら展開した各MODフォルダーをゲームの `Mods` フォルダーに置きます。各フォルダー直下に `About` があることを確認し、二重に入れ子にしないでください。Workshop版なら購読後にダウンロード完了を待ちます。同じMODの手動版とWorkshop版は同時に有効化しないでください。
3. MOD画面で本体と使用するDLCを有効にし、継承圏のCore、World、Colonyを有効化します。順序の警告を確認して再起動し、まず新しいゲームで動作を確かめます。

### セーブは引き継げますか？

保存形式はSchema v9です。同じSchema番号だけでは、異なるMOD版・DLC構成・他MOD間の互換性は保証できません。旧セーブ移行は限定的な検証のみで、すべての旧セーブは未検証です。更新前のセーブとMOD構成をコピーし、更新後は別名で保存してください。問題が出たら元の構成とバックアップに戻し、上書きしないでください。MODを途中で外したセーブの安全性も保証できません。

### UIが見切れます

1280×720を目安に、まず **1.0x** を試してください。文字を大きくしたい場合は **1.25x**、さらに必要なら **1.5x** を試し、見切れたら倍率を下げるか解像度を上げてください。スクロールや省略表示のツールチップも確認してください。旧版の隔離headless検査では3倍率を模擬しましたが、実画面・マウス操作の検収ではありません。

### 他MODとのロード順・不具合

本体と有効なDLCを先に置き、他MODの必須依存と各MODの順序指示に従ってください。継承圏は **Core → World / Colony** の順を目安にし、ゲームの警告を優先してください。競合が疑われる場合はセーブを保全し、新規ゲームで継承圏と必須項目だけにして再現を確認し、他MODを少しずつ戻します。順序変更やMOD削除を既存セーブに試す前には必ず複製してください。旧版の限定的な共存試験は全MODや全順序の互換保証ではありません。

### Player.logと報告

Windowsでは問題を再現した直後、ゲームを終了して `%USERPROFILE%\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Player.log` をコピーしてください。次の起動で内容が変わる場合があるため、先にコピーします。フォルダーはエクスプローラーのアドレス欄に貼り付けて開けます。ログやセーブにユーザー名、パス、個人情報が含まれる場合があるので、共有前に確認してください。安全に共有できる場所へ、必要ならセーブのコピーも添付します。

```text
件名：
継承圏の版／入手元：
RimWorldの版（タイトル画面）：
OS／言語／解像度／UI倍率：
有効なDLC：
有効なMODとロード順：
新規／既存セーブ、更新前の構成：
再現手順：
期待した結果／実際の結果：
発生頻度／最初に発生した時期：
Player.log、スクリーンショット、セーブの添付可否：
```

## English

**Status: a systems-first release candidate before final art integration.** Placeholder or unfinished visuals may remain; this is not a declaration of final completion. Visual inspection, long-term play, every mod combination, and final Tier 1 acceptance remain outstanding.

### DLC matrix

| Setup | What to expect |
|---|---|
| Base game, 0 DLC | Core systems are available; content requiring a DLC is unavailable. |
| 1–3 DLC | Only content associated with enabled DLC can be available. Content requiring missing DLC may be hidden or unavailable. Runtime behavior for every combination is not guaranteed. |
| All 4: Royalty, Ideology, Biotech, Odyssey | DLC-specific content can be available. This does not guarantee every feature or compatibility with other mods. |

Existing isolated tests primarily cover version 0.4.18 with base only and all four DLC. Back up saves before changing the DLC configuration.

### Installation: Steam 1.7.5041

1. Update RimWorld through Steam and check for 1.7.5041 on the title screen. Back up existing saves.
2. Follow the distribution instructions. For a manual package, extract each mod folder into the game's `Mods` folder; each folder should contain `About` directly, without an extra nested folder. For a Workshop copy, subscribe and wait for the download. Do not enable manual and Workshop copies of the same mod together.
3. Enable the base game, your DLC, and the Core, World and Colony modules in the Mods menu. Check load-order warnings, restart, and first try a new game.

### Can I keep my save?

The save format is Schema v9. A matching schema number alone does not guarantee compatibility across mod versions, DLC configurations or other mods. Old-save migration has only limited testing; not every old save has been verified. Copy your save and record your mod configuration before updating, then save under a new name. If there is a problem, restore the original configuration and backup without overwriting it. Removing a mod from an existing save is also not guaranteed safe.

### UI scaling

At approximately 1280×720, start with **1.0x**. Try **1.25x** for larger text, or **1.5x** if needed. If content is clipped, reduce the scale or increase resolution. Check scrolling and tooltips for truncated text. An isolated headless test of an older version simulated all three scales; it was not a visual or mouse interaction acceptance test.

### Other mods and troubleshooting

Load the base game and enabled DLC first, then follow each mod's dependencies and ordering instructions. As a starting point, place **Core before World and Colony** and follow in-game warnings. If a conflict is suspected, preserve the save, reproduce on a new game with only these modules and required dependencies, then add other mods back gradually. Copy an existing save before testing changes to its mod list or order. Limited coexistence tests of an older version do not guarantee compatibility with all mods or load orders.

### Player.log and bug report

On Windows, reproduce the problem, exit the game, then copy `%USERPROFILE%\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Player.log`. Copy it before the next launch can change it. Paste the folder path into File Explorer's address bar. Logs and saves can contain usernames, paths or other personal information; review them before sharing. Attach the log and, if appropriate, a copy of the save through a place you trust.

```text
Title:
Inheritance version and source:
RimWorld version from title screen:
OS / language / resolution / UI scale:
Enabled DLC:
Enabled mods and load order:
New or existing save; configuration before update:
Steps to reproduce:
Expected result / actual result:
Frequency / when first observed:
Player.log, screenshots and save available to attach:
```
