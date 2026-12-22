# Codex CLI 向け 追加武器 12 種（序盤量産 6 種 ＋ 決戦兵器 6 種 ＝ 3 シート）生成ハンドオフ指示書

この文書は **RimWorld 1.7 MOD『継承圏（Inheritance Sphere）』**（`C:\Inheritance`）に、
1. **序盤〜工業未満の量産武器 6 種（Tier 1）**
2. **チャージライフル超えの対還元群決戦兵器 6 種（Tier 3）**
の計 12 武器を追加するための完全アート仕様書です。

> **並列作業安全ルール**：
> - 書き込み先は新規フォルダ `C:\Inheritance\Art\WeaponExpansionSheets\` のみ（全 3 ファイル）。
> - 既存フォルダやコード・`work\` 配下は一切変更しないこと。
> - 3 枚の画像生成と保存のみを行い、完了後に報告すること。

---

## 0. 統一画風・技術仕様（全 3 シート厳守）

- **画風リファレンス**：`C:\Inheritance\Art\CultureExpansionSheets\Whitecrown_02.png`・`Starmound_02.png`・`Forge_02.png` と **完全統一**。
- **サイズ**：1024×1024 正方形、2×2 グリッド（左上＝1、右上＝2、左下＝3、右下＝4）、100% 純白背景 `#FFFFFF`、広い白余白、均一な濃スレート主線 `#1F2730`、2 段階セル塗り＋ハイライト。
- **武器の向き**：全 12 武器とも **水平〜やや右斜め上向き（砲口／穂先が右上・右方向）** に統一。
- **禁止**：手・人物・床影・枠線・区切り線・文字・ラベル・マズルフラッシュ。
- **Tier 1 と Tier 3 の見た目格差**：
  - **Tier 1（序盤量産 6 種）**：実用的で素朴・軽量な入門火器／弓／投銛（過度な発光や装飾を抑え、日常の道具感）。
  - **Tier 3（決戦兵器 6 種）**：各文化の最高意匠＋**還元群のシアン発光結晶（`#7FE3E0`）** を組み込んだ圧倒的存在感のハイテク決戦兵器！

---

## シート 1：`C:\Inheritance\Art\WeaponExpansionSheets\Weapons_Tier1_01.png`（序盤量産 4 種）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld early-game practical weapon sprites angled right/upper-right on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching C:\Inheritance\Art\CultureExpansionSheets\Whitecrown_02.png line art (#1F2730 thick outline, clean 2-tone cel-shading). NO hands, NO bodies, NO muzzle flashes, NO shadows, NO grid lines, NO text.
QUADRANTS (Simple, humble, rugged early-game mass-produced weapons):
- Top-Left (Starmound Gravel Sling-Carbine / INH_WepT1_StarmoundSling): Simple compact dark-slate and wood mechanical sling-rifle with leather strap and small stone-pellet chute, subtle brass band.
- Top-Right (Irontree Sapling Shortbow / INH_WepT1_IrontreeShortbow): Compact nimble curved brown ironwood hunter's shortbow wrapped with plain hemp cord and two tiny green sprout leaves on the limb.
- Bottom-Left (Forge Single-Shot Pistol / INH_WepT1_ForgePistol): Rugged blocky forged-iron break-action single-shot sidearm with simple wooden grip and copper barrel band.
- Bottom-Right (Whitecrown Snow Hunting Carbine / INH_WepT1_WhitecrownCarbine): Plain pale-timber and simple steel bolt-action frontier hunting carbine with modest crimson leather cheek-wrap.
```

---

## シート 2：`C:\Inheritance\Art\WeaponExpansionSheets\Weapons_Mixed_02.png`（序盤量産 2 種 ＋ 決戦兵器 2 種）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld weapon sprites angled right/upper-right on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching C:\Inheritance\Art\CultureExpansionSheets\Whitecrown_02.png line art (#1F2730 thick outline, clean 2-tone cel-shading). NO hands, NO bodies, NO muzzle flashes, NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Tidering Hand-Thrown Harpoon / INH_WepT1_TideringHarpoon): Simple lightweight wooden-shafted coastal throwing harpoon with modest barbed sea-teal steel tip and coiled hemp rope loop (humble early-game weapon).
- Top-Right (Skymark Light Signal Carbine / INH_WepT1_SkymarkCarbine): Compact lightweight olive-and-aluminum scout single-shot carbine with plain iron sights and canvas sling (humble early-game weapon).
- Bottom-Left (Starmound Starquake Resonance Launcher / INH_WepT3_StarmoundLauncher — ENDGAME APEX): Magnificent heavy dark-basalt and gleaming gold anti-armor cannon inlaid with a glowing turquoise-cyan Reduction Swarm resonance crystal core (#7FE3E0) and twin harmonic stabilizer rings.
- Bottom-Right (Irontree Emerald Crystal Pulse-Bow / INH_WepT3_IrontreePulseBow — ENDGAME APEX): Majestic high-tech living-ironwood compound bow fused with radiant emerald-and-cyan bio-mineral crystal limbs (#7FE3E0) and glowing energy bowstring.
```

---

## シート 3：`C:\Inheritance\Art\WeaponExpansionSheets\Weapons_Tier3_03.png`（決戦兵器 4 種）
```text
Generate a 1024x1024 clean 2x2 grid of 4 isolated high-detail 2D anime RimWorld ENDGAME APEX high-tech weapon sprites angled right/upper-right on 100% pure flat solid white background (#FFFFFF) with generous white margins, matching C:\Inheritance\Art\CultureExpansionSheets\Whitecrown_02.png line art (#1F2730 thick outline, clean 2-tone cel-shading). Each weapon fuses its culture's signature motif with luminous turquoise-cyan Reduction Swarm crystal technology (#7FE3E0). NO hands, NO bodies, NO muzzle flashes, NO shadows, NO grid lines, NO text.
QUADRANTS:
- Top-Left (Forge Crucible Plasma Heavy MG / INH_WepT3_ForgePlasmaMG): Massive blackened-steel and copper twin-cooled rotary plasma heavy machine gun glowing with superheated ember-orange coils and a cyan crystal power drum.
- Top-Right (Whitecrown Silver Piercing Rail-Rifle / INH_WepT3_WhitecrownRailRifle): Regal elongated frost-silver and carved ivory-horn electromagnetic railgun sniper cannon with crimson crest trim and glowing cyan-blue magnetic acceleration rails.
- Bottom-Left (Tidering Abyssal Hydro-Cutter Cannon / INH_WepT3_TideringHydroCannon): Sleek sea-teal and pearl-white high-pressure hydro-plasma cutter cannon with dual glowing turquoise crystal compression tanks and coral-gold focusing nozzle.
- Bottom-Right (Skymark Astrolabe Beam Rifle / INH_WepT3_SkymarkBeamRifle): Ultra-refined ivory-alloy and gleaming brass optical laser rifle featuring spinning miniature brass-ring collimator optics and a radiant cyan prism barrel core.
```
