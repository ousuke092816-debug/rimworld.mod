using System;
using System.Collections.Generic;
using Verse;

namespace Inheritance.World
{
    // A window owns the pages. Only translation keys and the selected page are transient.
    public sealed class LiteraryExpansionCatalog
    {
        public sealed class Page
        {
            public readonly string Title;
            private readonly List<string[]> entries = new List<string[]>();
            internal Page(string title) { Title = title; }
            internal void Add(params string[] keys) { entries.Add(keys); }

            public List<string> Read()
            {
                var lines = new List<string>();
                foreach (string[] keys in entries)
                {
                    string[] parts = Array.ConvertAll(keys, key => ReviewedContent.Text(key));
                    if (!Array.Exists(parts, String.IsNullOrEmpty))
                        lines.Add(String.Join("\n", parts));
                }
                return lines;
            }
        }

        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] CulturesJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] Species = { "Glider", "Ingestor", "MembraneShield", "PressureSpitter",
            "HardenedShell", "Carrier", "NodeCommander", "GreatReductionBed" };
        private static readonly string[] Letters = { "Spring_Arrival", "Summer_Turning", "Autumn_Crisis",
            "Winter_Recovery", "Spring_Return", "Summer_Metropolis", "Autumn_Federation", "Winter_Arbitration" };
        private readonly List<Page> pages = new List<Page>();
        public int Count { get { return pages.Count; } }
        public Page this[int index] { get { return pages[index]; } }

        private Page NewPage(string title)
        {
            Page page = new Page(title);
            pages.Add(page);
            return page;
        }

        public static LiteraryExpansionCatalog Current()
        {
            var story = RimWorld17LiraStoryTheaterController.Current;
            var home = RimWorld17HomeOnThisWorldController.Current;
            return new LiteraryExpansionCatalog(ReviewedContent.Japanese, story == null ? null : story.StoryRoute,
                home != null && home.CeremonyCompleted ? home.SettlementStyleIndex : -1);
        }

        public LiteraryExpansionCatalog(bool ja, string route, int completedStyle)
        {
            foreach (string species in Species)
            {
                string prefix = "INH_SwarmEcologyArchive40_" + species + "_";
                var page = NewPage((ja ? "還元群図鑑 · " : "Reduction Swarm · ") + ReviewedContent.Text(prefix + "Ecology_Title"));
                foreach (string part in "Ecology Membrane Journal Weakness Hunt".Split(' '))
                    Article(page, prefix + part);
            }
            AddLetters(ja, route, completedStyle);
            for (int i = 0; i < Cultures.Length; i++)
            {
                string culture = Cultures[i];
                string name = ja ? CulturesJa[i] : culture;
                var trade = NewPage((ja ? "商人の噂 · " : "Market talk · ") + name);
                var speeches = NewPage((ja ? "外交演説 · " : "Diplomacy · ") + name);
                var archives = NewPage((ja ? "観測資料 · " : "Archives · ") + name);
                for (int tier = 1; tier <= 4; tier++)
                {
                    string prefix = "INH_616a_" + culture.ToLowerInvariant() + "_L" + tier + "_";
                    trade.Add(prefix + "Welcome", prefix + "Trade", prefix + "Rumor", prefix + "Wartime");
                }
                foreach (string occasion in "Breakdown Recall TruceRequest TruceAccord AllianceOffer AllianceOath Betrayal Reckoning ReliefCall JointDefense".Split(' '))
                    Article(speeches, "INH_DiplomacySpeeches60_" + culture + "_" + occasion);
                AddArchives(archives, culture);
            }
            AddAnthologies(ja);
        }

        private static void Article(Page page, string key)
        {
            page.Add(key + "_Title", key + "_Source", key + "_Body");
        }

        private void AddLetters(bool ja, string route, int style)
        {
            if (route == "mixed_four") route = "four_fires_one_home";
            if (route == "mixed_six") route = "six_hands_home";
            if (route != "four_fires_one_home" && route != "six_hands_home" &&
                !Array.Exists(Cultures, c => c.ToLowerInvariant() == route)) return;
            var page = NewPage(ja ? "リラ・継ぎ手の手紙" : "Letters from Lira, the Inheritor");
            for (int i = 0; i < Letters.Length; i++)
            {
                if (i >= 5 && i - 5 != style) continue;
                string key = "INH_Lira615a_" + route + "_" + Letters[i];
                page.Add(key + "_Title", key + "_Body");
            }
        }

        private static void AddArchives(Page page, string culture)
        {
            const string root = "INH_OrbitalArchives48_";
            var pack = ModsConfig.OdysseyActive ? DefDatabase<RulePackDef>.GetNamedSilentFail(root + "Orbital_" + culture) : null;
            string suffix = pack == null ? "_Ground" : "_Orbital";
            if (pack == null) pack = DefDatabase<RulePackDef>.GetNamedSilentFail(root + "Ground_" + culture);
            if (pack == null) return;
            // Each archive rule has a single literal output. Do not consume gameplay RNG.
            foreach (var rule in pack.RulesImmediate)
            {
                string source = rule.Generate();
                if (String.IsNullOrEmpty(source) || !source.StartsWith(root + culture + "_", StringComparison.Ordinal) ||
                    !source.EndsWith(suffix, StringComparison.Ordinal)) continue;
                string key = source.Substring(0, source.Length - suffix.Length);
                page.Add(key + "_Title", source, key + "_Body");
            }
        }

        private void AddAnthologies(bool ja)
        {
            string[] names = ja
                ? new[] { "日常会話", "異常気象", "旅の出会い", "委任日報", "人生の節目", "都市の特産", "工房伝説", "《この星の家》憲章" }
                : new[] { "Daily conversations", "Weather", "On the road", "Outpost logs", "Milestones", "Local specialties", "Workshop legends", "Home on This World" };
            var banter = NewPage(names[0]);
            var weather = NewPage(names[1]);
            var road = NewPage(names[2]);
            var outpost = NewPage(names[3]);
            var life = NewPage(names[4]);
            var specialty = NewPage(names[5]);
            var artisan = NewPage(names[6]);
            var charter = NewPage(names[7]);
            foreach (string culture in Cultures)
            {
                Numbered(banter, "Banter_" + culture + "_", 10);
                Numbered(weather, "Weather_" + culture + "_", 6);
                Numbered(artisan, "Artisan_" + culture + "_", 6);
                foreach (string scene in "Trader Ruins Stranded Checkpoint Performers SwarmScout".Split(' '))
                    road.Add("INH_W15_Road_" + culture + "_" + scene);
                for (int tier = 1; tier <= 4; tier++)
                {
                    string prefix = "INH_W15_Specialty_" + culture + "_Tier" + tier;
                    specialty.Add(prefix + "_Craft");
                    specialty.Add(prefix + "_Cuisine");
                }
            }
            foreach (string site in "Agriculture Mining Smithing Trade Medicine".Split(' '))
                Numbered(outpost, "Outpost_" + site + "_", 8);
            foreach (string occasion in new[] {
                "WeddingVows WeddingTable WeddingThreads WeddingNames WeddingWitness WeddingShelter WeddingKeepsake WeddingPromise",
                "BirthFirstCry BirthBlanket BirthVisitors BirthNaming BirthTwoSongs BirthWelcome BirthAdoption BirthGarden",
                "FuneralFarewell FuneralSilence FuneralCloth FuneralMeal FuneralSongs FuneralJourney",
                "MemorialStone MemorialRepair MemorialFlowers MemorialNames MemorialAnniversary MemorialBench",
                "SuccessionTools SuccessionLesson SuccessionStory SuccessionHeirloom SuccessionCouncil SuccessionDeparture SuccessionHome SuccessionSphere" })
                foreach (string moment in occasion.Split(' ')) life.Add("INH_W15_Life_" + moment);
            Numbered(charter, "HomeEnd_Speech", 5);
            Numbered(charter, "HomeEnd_Charter", 6);
            Numbered(charter, "HomeEnd_Epilogue", 25);
        }

        private static void Numbered(Page page, string prefix, int count)
        {
            for (int i = 1; i <= count; i++)
                page.Add("INH_W15_" + prefix + i.ToString("00", System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
