[h1]Inheritance Sphere — Official FAQ, Compatibility Guide & Release Notes (v0.4.18)[/h1]
Thank you for playing [b]Inheritance Sphere[/b]!
This pinned thread covers Frequently Asked Questions (FAQ), required load order and mod compatibility, troubleshooting with a bug report template, and the initial release notes for [b]v0.4.18[/b].

[hr][/hr]

[h2]Frequently Asked Questions (FAQ)[/h2]

[b]Q1. Which RimWorld version is supported?[/b]
[b]Steam RimWorld 1.7.5041 rev1065[/b] — Base startup in English and Japanese, plus startup, save and reload in Japanese with all four supported DLCs.

[b]Q2. Are any official DLCs required?[/b]
[b]No DLCs are required (0-DLC safe).[/b]
If you have [b]Royalty, Ideology, Biotech, or Odyssey[/b] installed, their corresponding content unlocks automatically.

[b]Q3. What is the difference between the 3 packs (Core / World / Colony)?[/b]
Inheritance Sphere is structured into three modular packs:
[list]
[*][b]Inheritance.Core[/b]: The required foundation pack (6 cultures, races, items, gene framework, and shared systems).
[*][b]Inheritance.World[/b]: Adds planet-scale systems (6 nations, 24 cities, 6×6 diplomacy, [i]Inheritance Sphere Gazette[/i] newspaper, covert ops & betrayal investigations, occupation governance / evacuation & recapture ledger, and the settlement endgame [i]Home on This World[/i]).
[*][b]Inheritance.Colony[/b]: Expands multi-settlement management and strategic choices (multi-base delegation dashboard, colonist/animal transfer roster, and 3-choice strategic crises).
[/list]

[b]Q4. Can I add this mod mid-save? Can I safely remove it mid-save?[/b]
[list]
[*][b]A new world/save is strongly recommended[/b] so you can fully experience the 24-city placement, 6-nation territory overlays, and all 8 custom scenarios.
[*][b]Adding mid-save[/b]: Designed not to crash on load when added to an existing save. To activate the planetary features on an existing world, please back up your save first and use [b]"Re-sync 24 World Cities"[/b] from the World Dashboard.
[*][b]Removing mid-save[/b]: [b]Not recommended.[/b] Due to how RimWorld handles custom Defs and WorldComponents, removing large content mods from an ongoing save is unsafe.
[/list]

[b]Q5. Which languages are supported?[/b]
Both [b]English and Japanese[/b] are supported.

[b]Q6. Is Humanoid Alien Races (HAR) required?[/b]
[b]No.[/b] The races operate using Biotech's xenotype framework. A dedicated compatibility layer is also included if you run HAR alongside this mod.

[b]Q7. Is it compatible with other large mods (world gen, faction overhauls, QoL)?[/b]
All internal definitions strictly use the custom [b]INH_[/b] prefix, ensuring high compatibility with most furniture, QoL, and UI mods. When pairing with major world-generation or total faction-replacement mods, use the [b]World Mode setting (Inheritance-Focused / Vanilla Coexistence)[/b] in Mod Settings to tune how the world is populated.

[b]Q8. Who are the 6 cultures, the storyteller, and the main threat?[/b]
Six canonical cultures shape the planet:
[list]
[*][b]Starmound[/b] / [b]Irontree[/b] / [b]Forge[/b] / [b]Whitecrown[/b] / [b]Tidering[/b] / [b]Skymark[/b]
[/list]
Guided by the custom storyteller [b]Lira, the Inheritor[/b], you will navigate six-nation diplomacy, internal betrayals, and the encroaching [b]Reduction Swarm[/b] as you work toward the settlement endgame.

[b]Q9. What visuals and UIs are currently implemented, and what is on the roadmap?[/b]
Here is an honest breakdown of what is live in [b]v0.4.18[/b] and what is coming next:
[list]
[*][b]Implemented in v0.4.18[/b]: 60 dedicated item PNGs across the 6 cultures, anime-style race appearances for all 6 races (72 assets total covering male/female heads, bodies, and icons), and dedicated UI suites (300-Gene Browser, Six-Nation Situation & 6×6 Diplomacy, [i]Home on This World[/i], [i]Inheritance Sphere Gazette[/i], Player City L1–L4, Covert Ops & Betrayal Investigation Bureau, Occupation & Evacuation/Recapture Ledger, and Delegation Roster & 3-Choice Crises).
[*][b]Planned Upcoming Updates[/b]: Dedicated anime hairstyles for all 6 races, custom sprite replacements for the Reduction Swarm, and further event expansions.
[/list]

[b]Q10. What should I do if the 24 cities don't appear after adding mid-save, or if something looks off?[/b]
First, double-check that your load order matches the required order below. If you added the mod to an existing save and the 24 cities are missing, run [b]"Re-sync 24 World Cities"[/b] from the World Dashboard. If issues persist, please submit a report using the template below.

[hr][/hr]

[h2]Compatibility & Required Load Order Guide[/h2]

[h3]Required Load Order[/h3]
Please place the packs in this exact order in your mod manager:
[olist]
[*][b]Core[/b] (RimWorld base game)
[*]Installed Official DLCs ([b]Royalty[/b] / [b]Ideology[/b] / [b]Biotech[/b] / [b]Odyssey[/b])
[*][b]Inheritance.Core[/b] (Required foundation)
[*][b]Inheritance.World[/b] (Planet, 6 nations, 24 cities, diplomacy, newspaper, betrayal investigations, occupation/evacuation, settlement endgame)
[*][b]Inheritance.Colony[/b] (Multi-base delegation dashboard, colonist/animal transfer roster, 3-choice strategic crises)
[/olist]

[h3]Mod Compatibility Notes[/h3]
[list]
[*][b]Furniture, QoL & UI Mods[/b]: Strict use of the [b]INH_[/b] prefix minimizes naming and patch conflicts.
[*][b]Humanoid Alien Races (HAR)[/b]: Not required (runs via Biotech xenotypes); includes a built-in compatibility layer when HAR is active.
[*][b]Major World-Gen & Faction Overhaul Mods[/b]: Adjust the [b]World Mode setting (Inheritance-Focused / Vanilla Coexistence)[/b] in Mod Settings when running alongside heavy world or faction replacement mods.
[*][b]Optional DLCs[/b] — Royalty / Ideology / Biotech / Odyssey.
[/list]

[hr][/hr]

[h2]Troubleshooting & Bug Report Template[/h2]

[h3]Quick Checklist Before Reporting[/h3]
[olist]
[*]Confirm you are running [b]RimWorld 1.7[/b] and using the exact load order: [b]Core → Official DLCs → Inheritance.Core → Inheritance.World → Inheritance.Colony[/b].
[*]If added mid-save, try running [b]"Re-sync 24 World Cities"[/b] in the World Dashboard.
[*]If a mod conflict is suspected, please test whether the issue reproduces with only the 3 Inheritance Sphere packs enabled if possible.
[/olist]

[h3]Bug Report Template (Copy & Paste)[/h3]
[code]
[RimWorld Version] e.g. 1.7.5041 rev1065
[Active Official DLCs] e.g. Royalty / Ideology / Biotech / Odyssey (or "0-DLC")
[Load Order (including relevant mods)]
1. Core
2. ...
3. Inheritance.Core
4. Inheritance.World
5. Inheritance.Colony

[Save Type] New World / Added Mid-Save
[Issue Description & Steps to Reproduce]
1. 
2. 
3. 

[Relevant Player.log Error Excerpt]
(Paste the red error lines here, or share a Pastebin/Gist link for longer logs)
[/code]

[hr][/hr]

[h2]Initial Release Notes: v0.4.18 (Change Notes)[/h2]
[b]Release Version[/b]: v0.4.18
[b]Steam RimWorld 1.7.5041 rev1065[/b] — Base startup in English and Japanese, plus startup, save and reload in Japanese with all four supported DLCs.

[h3]Highlights[/h3]
[list]
[*][b]3-Pack Architecture & 0-DLC Safety[/b]: Initial release across [b]Inheritance.Core[/b], [b]Inheritance.World[/b], and [b]Inheritance.Colony[/b]. Runs safely with 0 DLCs and automatically unlocks integrated content for Royalty, Ideology, Biotech, and Odyssey.
[*][b]6 Cultures, Storyteller & Threat[/b]: Features Starmound, Irontree, Forge, Whitecrown, Tidering, and Skymark; 8 custom scenarios; storyteller [b]Lira, the Inheritor[/b]; and the [b]Reduction Swarm[/b] threat.
[*][b]Planet, Nations & Settlement Endgame (Inheritance.World)[/b]: 24-city world placement and 6-nation territory overlays, 6×6 diplomacy, newspaper system, player city L1–L4 progression, Covert Ops & Betrayal Investigation Bureau, Occupation & Evacuation/Recapture Ledger, and the settlement endgame, plus the mid-save "Re-sync 24 World Cities" utility.
[*][b]Multi-Base Delegation & Strategic Crises (Inheritance.Colony)[/b]: Multi-settlement delegation dashboard, colonist/animal transfer roster, and 3-choice strategic crisis events.
[*][b]Custom Art & Dedicated UI Suite[/b]: 60 culture-specific item PNGs, 72 anime-style race appearance assets across 6 races (male/female heads, bodies, and icons), and full custom UI panels including the 300-Gene Browser.
[*][b]Localization & Compatibility[/b]: English and Japanese, strict [b]INH_[/b] prefixing, Biotech xenotype architecture with HAR compatibility layer, and World Mode settings (Inheritance-Focused / Vanilla Coexistence).
[/list]

[h3]Upcoming Roadmap[/h3]
[list]
[*]Dedicated anime hairstyles for all 6 races
[*]Custom sprite replacements for the Reduction Swarm
[*]Further event expansions
[/list]
