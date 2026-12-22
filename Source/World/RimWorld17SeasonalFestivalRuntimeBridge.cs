using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    public sealed class RimWorld17SeasonalFestivalRuntimeBridge : WorldComponent
    {
        private static readonly string[] JapaneseNames = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] SeasonNames = { "Spring", "Summer", "Autumn", "Winter" };
        private static readonly string[] JapaneseSeasons = { "春", "夏", "秋", "冬" };
        private int lastYear = -1;
        public int LastSeason { get { return lastSeason; } }
        private int lastSeason = -1;
        private int festivalMask = -1;
        private const int PeriodBits = 127;
        private const int NoticeBit = 64;

        public RimWorld17SeasonalFestivalRuntimeBridge(RimWorld.Planet.World world) : base(world) { }

        // The calendar repeats its ten-year plan; the actual game year is retained in save state.
        public static List<CulturalFestivalEvent> CalculateSeason(int year, int season, IEnumerable<string> dlcs)
        {
            if (year < 0) throw new ArgumentOutOfRangeException("year");
            if (season < 0 || season > 3) throw new ArgumentOutOfRangeException("season");
            new CulturalFestivalSeasonPlannerModel(0, dlcs, new FestivalSeasonEntry[0]);
            CulturalFestivalCalendarModel calendar = CulturalFestivalCalendarModel.CreateDefault();
            List<CulturalFestivalEvent> result = new List<CulturalFestivalEvent>();
            foreach (CulturalFestivalEvent item in calendar.Events)
                if (item.Request.Year == year % 10 && item.Request.Season == season) result.Add(item);
            return result;
        }

        public static int SeasonIndex(Season season)
        {
            switch (season)
            {
                case Season.Spring: return 0;
                case Season.Summer: return 1;
                case Season.Fall: return 2;
                case Season.Winter: return 3;
                default: return -1;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lastYear, "INH_FestRt_LastYear", -1);
            Scribe_Values.Look(ref lastSeason, "INH_FestRt_LastSeason", -1);
            Scribe_Values.Look(ref festivalMask, "INH_FestRt_YearMask", -1);
        }

        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            if (Find.TickManager == null || Find.TickManager.TicksGame % 2500 != 0) return;
            Map home = Find.AnyPlayerHomeMap;
            if (home == null) return;
            int season = SeasonIndex(GenLocalDate.Season(home));
            int year = GenLocalDate.Year(home);
            if (season < 0 || year < 0) return;
            int shift = season * 7;
            int period = PeriodBits << shift;
            if (lastSeason < 0 || lastSeason > 3 || lastYear < 0)
            {
                lastYear = year;
                lastSeason = season;
                festivalMask = period;
                return;
            }
            if (year < lastYear) return;
            // Old saves already observed the last season. Never replay it on load.
            if (festivalMask < 0) festivalMask = PeriodBits << (lastSeason * 7);
            if (year != lastYear)
            {
                festivalMask = season == lastSeason ? period : 0;
                lastYear = year;
            }
            lastSeason = season;
            if ((festivalMask & period) == period || Find.LetterStack == null) return;
            List<CulturalFestivalEvent> festivals = CalculateSeason(year, season, new string[0]);
            int notice = NoticeBit << shift;
            if ((festivalMask & notice) == 0)
            {
                bool japanese = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                string title = japanese ? JapaneseSeasons[season] + "の祭典" : SeasonNames[season] + " festival";
                festivalMask |= notice;
                Milestones.Play(Milestone.Festival);
                try
                {
                    Find.LetterStack.ReceiveLetter(title, japanese
                        ? string.Join("・", JapaneseNames) + "が季節の訪れを祝います。"
                        : "The six cultures celebrate the new season.", LetterDefOf.PositiveEvent);
                }
                catch (Exception ex) { Log.Warning("[Inheritance-World] Festival notice: " + ex.Message); }
            }
            foreach (CulturalFestivalEvent festival in festivals)
            {
                int culture = CulturalFestivalCalendarModel.CultureIndex(festival.Request.Culture);
                int bit = 1 << (shift + culture);
                if ((festivalMask & bit) != 0) continue;
                // The external call may throw after affecting some pawns.
                festivalMask |= bit;
                try { ApplyMood(home, festival.Request.Culture); }
                catch (Exception ex)
                {
                    Log.Warning("[Inheritance-World] Festival effect " + year + "/" + season + "/" +
                        festival.Request.Culture + ": " + ex.Message);
                }
            }
        }

        private static void ApplyMood(Map home, string culture)
        {
            if (home == null || home.mapPawns == null || home.mapPawns.FreeColonistsSpawned == null) return;
            ThoughtDef thought = DefDatabase<ThoughtDef>.GetNamedSilentFail("INH_Thought_" + culture + "_FestivalJoy");
            if (thought == null) thought = DefDatabase<ThoughtDef>.GetNamedSilentFail("AttendedParty");
            if (thought == null) return;
            foreach (Pawn pawn in home.mapPawns.FreeColonistsSpawned)
                if (pawn != null && !pawn.Dead && pawn.needs != null && pawn.needs.mood != null &&
                    pawn.needs.mood.thoughts != null && pawn.needs.mood.thoughts.memories != null)
                    pawn.needs.mood.thoughts.memories.TryGainMemory(thought);
        }
    }
}
