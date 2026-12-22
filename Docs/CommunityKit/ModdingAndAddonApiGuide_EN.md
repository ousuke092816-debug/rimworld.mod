# Modding and add-on API guide

This guide describes the current source for RimWorld 1.7.5033 rev1153 and Royalty / Ideology / Biotech / Odyssey. These are observed integration points, not a stable registration API or a save compatibility guarantee. Give your mod a unique packageId and unique Def names, declare the base mod as a dependency, and load it first. Before release, check loading, display, saving and reloading in your target environment.

## Names and the six cultures

The base mod uses `INH_*` extensively. Include an author-specific identifier in additions and avoid collisions. Items beginning with `INH_` also enter an achievement count ([source](../../Source/Core/RimWorld17SphereAchievementsController.cs)). Prefixes can have behavioral effects.

The six culture names are Starmound, Irontree, Forge, Whitecrown, Tidering and Skymark. You can add items and buildings associated with these cultures; no seventh-culture registration mechanism was found. Fixed arrays and individual lists require implementation changes before a seventh culture could participate in cities, the gazette or rewards.

Use the canonical names Reduction Swarm, Inheritance Sphere, Lira, the Inheritor, and Home on This World.

## City landmarks and architecture

The [map component](../../Source/Colony/RimWorld17MapComp_CityLandmarkBonus.cs) matches a case-sensitive prefix such as `INH_Arch_Starmound` followed by at least one character. For example, a building named `INH_Arch_StarmoundExampleAuthorMonument` can qualify. It must be spawned on the map, player-owned, undestroyed and in the Building category. The component refreshes roughly every 2500 ticks.

For each culture the multiplier is 1 for zero buildings, otherwise `1 + min(count, 10) * 0.02 + (represented cultures - 1) * 0.01`. These are the component's Comfort, Beauty and Insulation values; they do not imply automatic application to every game stat. The [architecture guide](../../Source/Core/RimWorld17ArchitectureBlueprintGuideController.cs) also scans `INH_Arch_` names.

City atlas text is separate. The [atlas](../../Source/World/RimWorld17WorldAtlasAndSafetyController.cs) accepts the six fixed culture keys and city numbers 1 through 4, then reads `INH_445a_<lowercase culture key>_L<number>_Landmark`, `_Specialty` and `_Lore`. Adding a building does not register a new city or atlas text.

## Inheritance Sphere gazette

The [gazette source](../../Source/World/RimWorld17SphereGazetteController.cs) stores Japanese and English article fields and a `bulletinKey` in `GazetteIssueRecord`. The Reduction Swarm column looks up the key with `Title` and `Text` appended and adds the text when both exist. For example, supply `ExampleAuthor_BulletinTitle` and `ExampleAuthor_BulletinText` in Keyed XML for each language for the key `ExampleAuthor_Bulletin`. Keys alone do not publish an issue or select the key. No public third-party article registration mechanism was found; custom integration requires separate code and compatibility testing. Existing publication logic may set the key again.

## Artisan heirlooms

Use the [existing heirloom definitions](../../Tools/ReviewedContent/Inheritance.Core/Defs/Inheritance_17/449a-SixCultureHeirlooms_Defs.xml) as a reference. Create a unique ThingDef, set `stackLimit` to 1 and `tickerType` to `Rare`, and add this to `comps`:

```xml
<li Class="Inheritance.Core.CompProperties_GenerationalHeirloom" />
```

The [component](../../Source/Core/RimWorld17ThingComp_GenerationalHeirloom.cs) searches up to 16 holder levels on a rare tick and records an ID when it differs from the immediately preceding holder. The transfer count is the number of holder records minus one; `AddInscription` adds nonduplicate inscriptions. Records are saved. Naming a Def `INH_Heirloom_*` alone does not add it to rewards: the [quest board](../../Source/World/RimWorld17CulturalQuestBoardController.cs) uses fixed lists for the six cultures. Provide your own acquisition route.

## Verification

1. Check Def names, translation keys, dependencies, Japanese and English text, XML well-formedness and references.
2. In the intended DLC configurations, check game logs, building ownership and counts, heirloom holder history and gazette display.
3. Test save and reload on a copy, and examine the effect of updates and removal. Do not promise untested compatibility.

Build custom C# as C# 5. Read XML with System.Xml and set `XmlReaderSettings.DtdProcessing` to `Prohibit` and `XmlResolver` to `null`.
