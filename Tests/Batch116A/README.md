# Batch 116A registry contract

`CultureSoundAndEffectRegistry` holds 60 exact catalog items, six culture ritual IDs from the Ideology exporter, and the existing `INH_Event_SwarmOmen` and `INH_Event_SwarmRaidPressure` incident IDs. `HasExactItemCoverage` detects missing, additional and duplicate IDs. `FindMissingReferences` checks separate caller-provided sets of loaded SoundDef and FleckDef names; callers must check it before consuming references. Ritual entries carry `Ludeon.RimWorld.Ideology` as their content requirement. All sound and fleck references selected here are in Core.

Mappings are provisional presentation choices. For example, the water jet uses the shotgun sound as a fallback; generic construction completion sounds for apparel and goods are placeholders. The sound context and visual suitability require native integration and review. This registry does not emit RimWorld Defs, modify existing assets, or connect the references to gameplay. It cannot guarantee zero errors in the actual game or for other mods.

`CultureSoundAndEffectRefXmlCodec` accepts only its canonical fixed-registry document with an internally computed SHA-256. DTDs and oversized inputs are rejected. The digest is an integrity check, not authentication. It does not establish that game definitions exist.

Run `Run.ps1` for the fast C# 5 test and `VerifyVanilla.ps1` for typed name verification against installed Core XML. The latter checks the installed files, not the runtime DefDatabase. On 2026-12-12 the installed files were 1.7.5036 rev31; target 1.7.5033 rev1153 was unavailable.
