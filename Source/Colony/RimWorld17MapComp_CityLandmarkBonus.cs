using System;
using System.Collections.Generic;
using Verse;
using RimWorld;
using Inheritance.Core;

namespace Inheritance.Colony
{
    public sealed class LandmarkMapBonus
    {
        public int Count { get; private set; }
        public float Comfort { get; private set; }
        public float Beauty { get; private set; }
        public float Insulation { get; private set; }

        internal LandmarkMapBonus(int count, float comfort, float beauty, float insulation)
        {
            Count = count; Comfort = comfort; Beauty = beauty; Insulation = insulation;
        }
    }

    public sealed class RimWorld17MapComp_CityLandmarkBonus : MapComponent
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Prefixes = Array.ConvertAll(Cultures, name => "INH_Arch_" + name);
        private readonly int[] counts = new int[6];
        private int lastTick = -1;

        public RimWorld17MapComp_CityLandmarkBonus(Map map) : base(map) { }

        // Each building adds 2%; each other represented culture adds 1% synergy.
        // The building contribution is capped at ten and diversity at five.
        public static LandmarkMapBonus CalculateBonus(int count, int representedCultures)
        {
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            if (representedCultures < 0 || representedCultures > 6 || (count > 0 && representedCultures == 0))
                throw new ArgumentOutOfRangeException("representedCultures");
            float multiplier = count == 0 ? 1f : 1f + Math.Min(count, 10) * 0.02f + (representedCultures - 1) * 0.01f;
            return new LandmarkMapBonus(count, multiplier, multiplier, multiplier);
        }

        public static int CultureIndex(string defName)
        {
            if (defName == null) return -1;
            for (int i = 0; i < Cultures.Length; i++)
            {
                string prefix = Prefixes[i];
                if (defName.Length > prefix.Length && defName.StartsWith(prefix, StringComparison.Ordinal)) return i;
            }
            return -1;
        }

        public LandmarkMapBonus GetBonus(string culture)
        {
            int index = Array.IndexOf(Cultures, culture);
            if (index < 0) throw new ArgumentException("Unknown culture.", "culture");
            int represented = 0;
            for (int i = 0; i < counts.Length; i++) if (counts[i] > 0) represented++;
            return CalculateBonus(counts[index], represented);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            for (int i = 0; i < counts.Length; i++)
            {
                Scribe_Values.Look(ref counts[i], "INH_LandmarkMap_" + Cultures[i], 0);
                if (Scribe.mode == LoadSaveMode.PostLoadInit && counts[i] < 0) counts[i] = 0;
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit) lastTick = -1;
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();
            if (Find.TickManager == null) return;
            int now = Find.TickManager.TicksGame;
            if (lastTick >= 0 && now >= lastTick && now - lastTick < 2500) return;
            if (Refresh())
            {
                lastTick = now;
                if (map.IsPlayerHome) ApplyResidence();
            }
        }

        public void ApplyResidence()
        {
            if (map == null || !map.IsPlayerHome || map.mapPawns == null) return;
            HediffDef assimilation = DefDatabase<HediffDef>.GetNamedSilentFail("INH_Hediff_CulturalAssimilation");
            if (assimilation == null) return;
            int dominant = 0;
            for (int i = 1; i < counts.Length; i++) if (counts[i] > counts[dominant]) dominant = i;
            string culture = counts[dominant] == 0 ? null : Cultures[dominant].ToLowerInvariant();
            foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            {
                if (pawn == null || pawn.Dead || pawn.health == null || pawn.needs == null || pawn.needs.mood == null) continue;
                var status = pawn.health.hediffSet.GetFirstHediffOfDef(assimilation) ?? pawn.health.AddHediff(assimilation);
                var comp = status == null ? null : status.TryGetComp<HediffComp_CulturalAssimilation>();
                if (comp != null) comp.SetLocalCulture(culture);
            }
        }

        public string Report()
        {
            string result = "";
            foreach (string culture in Cultures)
            {
                var bonus = GetBonus(culture);
                result += " " + culture + "=" + bonus.Count + "x" + bonus.Comfort.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            }
            return result;
        }

        public bool Refresh()
        {
            if (map == null || map.listerThings == null || map.listerThings.AllThings == null) return false;
            int[] next = new int[6];
            List<Thing> things = map.listerThings.AllThings;
            for (int i = 0; i < things.Count; i++)
            {
                Thing thing = things[i];
                if (thing == null || thing.def == null || thing.def.category != ThingCategory.Building ||
                    thing.Destroyed || !thing.Spawned || thing.Map != map || thing.Faction != Faction.OfPlayer) continue;
                int index = CultureIndex(thing.def.defName);
                if (index < 0) continue;
                if (thing.def.modContentPack != null && String.Equals(thing.def.modContentPack.PackageId, "ludeon.rimworld.anomaly", StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Anomaly content is unsupported.");
                if (next[index] < Int32.MaxValue) next[index]++;
            }
            Array.Copy(next, counts, counts.Length);
            return true;
        }
    }
}
