using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    // Storyteller Lira's Settlement Chronicle & Milestone Director (Design Doc Sec. 9 & Sec. 13).
    // Tracks long-term non-escape settlement milestones, fires one-time commemorative letters + drop pods,
    // and persists unlocked entries via standard WorldComponent.ExposeData (Schema-9 safe).
    public sealed class RimWorld17ChronicleDirector : WorldComponent
    {
        public sealed class MilestoneSpec
        {
            public readonly string Id;
            public readonly string TitleJa;
            public readonly string TitleEn;
            public readonly string BodyJa;
            public readonly string BodyEn;
            public readonly string RewardDef;
            public readonly int RewardCount;
            public readonly int RewardSilver;

            public MilestoneSpec(string id, string titleJa, string titleEn, string bodyJa, string bodyEn, string rewDef, int rewCnt, int silver)
            {
                Id = id;
                TitleJa = titleJa;
                TitleEn = titleEn;
                BodyJa = bodyJa;
                BodyEn = bodyEn;
                RewardDef = rewDef;
                RewardCount = rewCnt;
                RewardSilver = silver;
            }
        }

        private static readonly MilestoneSpec[] Milestones = new MilestoneSpec[]
        {
            new MilestoneSpec("first_season",
                "年代記：最初の季節を越えて（15日目）", "Chronicle: First Season Survived (Day 15)",
                "リラ・継ぎ手より：最初の厳しい季節を越え、あなたの拠点に確かな暮らしの灯がともりました。ささやかな祝賀の物資を届けます。",
                "From Lira: Your settlement weathered its first season and lit a steady hearth. Please accept this modest commemorative drop.",
                "Pemmican", 40, 180),
            new MilestoneSpec("year_one",
                "年代記：最初の四季（1年目・60日目）", "Chronicle: First Full Year (Day 60)",
                "リラ・継ぎ手より：一年という節目を迎えた拠点を、周辺諸国の旅人たちも頼もしく語っています。",
                "From Lira: A full year has passed. Travelers across neighboring territories now speak warmly of your resilient home.",
                "MedicineIndustrial", 5, 320),
            new MilestoneSpec("year_three",
                "年代記：六国家に知られる拠点（3年目・180日目）", "Chronicle: Known Across Six Nations (Year 3)",
                "リラ・継ぎ手より：三年の歳月があなたの拠点を継承圏の重要な中堅拠点へと育て上げました。",
                "From Lira: Three years of steady stewardship have established your colony as a recognized pillar of the Inheritance Sphere.",
                "ComponentIndustrial", 5, 500),
            new MilestoneSpec("year_five",
                "年代記：次世代へ継ぐ故郷（5年目・300日目）", "Chronicle: Homeland for Next Generations (Year 5)",
                "リラ・継ぎ手より：五年の歴史が石と木と人の記憶に刻まれました。ここはもう、去るべき辺境ではなく受け継ぐべき故郷です。",
                "From Lira: Five years of shared history are now etched into stone and memory. This is no frontier to flee, but a homeland to inherit.",
                "Plasteel", 45, 650),
            new MilestoneSpec("first_district_visit",
                "年代記：初めての都市地区訪問", "Chronicle: First City District Visit",
                "リラ・継ぎ手より：あなたの使節が初めて他国の市場・行政区へ足を踏み入れました。ここから交易と対話の道が広がります。",
                "From Lira: Your envoy set foot in a neighboring nation's market and civic district for the first time — opening a road of trade and dialogue.",
                "MedicineHerbal", 10, 150),
            new MilestoneSpec("first_quest_completed",
                "年代記：初めての文化依頼達成", "Chronicle: First Cultural Quest Fulfilled",
                "リラ・継ぎ手より：最初の文化依頼を見事に果たしました。確かな信頼の積み重ねが、やがて六国家の未来をつなぎます。",
                "From Lira: You fulfilled your first cultural commission. Steady trust like this weaves the future of all six nations.",
                "MealSurvivalPack", 8, 200),
            new MilestoneSpec("first_alliance",
                "年代記：初めての正式同盟締結", "Chronicle: First Formal Alliance",
                "リラ・継ぎ手より：他国との間に揺るぎない同盟が結ばれました。孤立した拠点は今、確かな隣人を得ました。",
                "From Lira: A steadfast alliance has been forged with a neighboring nation. Your settlement no longer stands alone.",
                "Gold", 25, 350),
            new MilestoneSpec("first_delegated_base",
                "年代記：初めての委任拠点開設", "Chronicle: First Delegated Outpost",
                "リラ・継ぎ手より：新たな委任拠点が開かれ、多拠点の補給網が動き出しました。一つの拠点から、ひとつの地域圏へ。",
                "From Lira: Your first delegated outpost is active, starting a regional logistics network across the frontier.",
                "Steel", 120, 220)
        };

        private List<string> unlockedMilestoneIds = new List<string>();
        private List<string> sentSeasonalFestivalKeys = new List<string>();
        public int UnlockedCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Milestones.Length; i++)
                    if (IsUnlocked(Milestones[i].Id)) count++;
                return count;
            }
        }
        public int SeasonalFestivalsSentCount { get { return sentSeasonalFestivalKeys == null ? 0 : sentSeasonalFestivalKeys.Count; } }
        public string LastUnlockedId { get; private set; }
        public string LastSeasonalKey { get; private set; }

        public RimWorld17ChronicleDirector(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17ChronicleDirector Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17ChronicleDirector>(); }
        }

        public static MilestoneSpec[] AllMilestones { get { return Milestones; } }

        public bool IsUnlocked(string id)
        {
            return unlockedMilestoneIds != null && !String.IsNullOrEmpty(id) && unlockedMilestoneIds.Contains(id);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref unlockedMilestoneIds, "inhChronicleUnlockedIds", LookMode.Value);
            if (unlockedMilestoneIds == null) unlockedMilestoneIds = new List<string>();
            Scribe_Collections.Look(ref sentSeasonalFestivalKeys, "inhChronicleSeasonalKeys", LookMode.Value);
            if (sentSeasonalFestivalKeys == null) sentSeasonalFestivalKeys = new List<string>();
            string last = LastUnlockedId;
            string lastSeason = LastSeasonalKey;
            Scribe_Values.Look(ref last, "inhChronicleLastId", null);
            Scribe_Values.Look(ref lastSeason, "inhChronicleLastSeasonKey", null);
            LastUnlockedId = last;
            LastSeasonalKey = lastSeason;
        }

        internal static Season FestivalSeason(Map home)
        {
            Season season = GenLocalDate.Season(home);
            if (season == Season.Undefined || season == Season.PermanentSummer) return Season.Summer;
            if (season == Season.PermanentWinter) return Season.Winter;
            return season;
        }

        public bool TriggerSeasonalFestivalIfDue(bool forceCurrentSeason)
        {
            if (forceCurrentSeason && !Verse.Prefs.DevMode) return false;
            Map home = Find.AnyPlayerHomeMap;
            if (Current != this || home == null || Find.TickManager == null) return false;

            int year = GenLocalDate.Year(home);
            Season season = FestivalSeason(home);

            string key = year.ToString(System.Globalization.CultureInfo.InvariantCulture) + "-" + season.ToString();
            if (sentSeasonalFestivalKeys.Contains(key)) return false;
            if (!forceCurrentSeason && Find.TickManager.TicksGame < 60000) return false;

            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            string title, body, giftDef;
            int giftCnt, silver;
            switch (season)
            {
                case Season.Spring:
                    title = ja ? "リラの季節便：春の芽吹きと碑文磨き" : "Lira's Seasonal Letter: Spring Sprouting & Stele Polish";
                    body = ja
                        ? "春の風が吹き始め、鉄樹の苗床と星墓の碑庭で新年の手入れが始まりました。あなたの拠点にも健やかな春の訪れを祝う薬草と保存食を届けます。"
                        : "Spring winds stir the Irontree nurseries and Starmound courts. Lira sends herbal remedies and rations to bless your new growing season.";
                    giftDef = "MedicineHerbal"; giftCnt = 8; silver = 120;
                    break;
                case Season.Summer:
                    title = ja ? "リラの季節便：夏の熔鉱祭と運河点検" : "Lira's Seasonal Letter: Summer Furnace & Canal Festival";
                    body = ja
                        ? "夏の日差しの下、炉の鍛冶場では大熔鉱祭が、潮環の運河では増水期の水門点検が行われています。活動的な夏を支える鋼材と化学燃料を贈ります。"
                        : "Under summer skies, Forge clans hold the Great Smelting while Tidering inspects its sluices. Receive steel and chemfuel for the busy season.";
                    giftDef = "Chemfuel"; giftCnt = 45; silver = 140;
                    break;
                case Season.Fall:
                    title = ja ? "リラの季節便：秋の澄天観測と冬備え" : "Lira's Seasonal Letter: Autumn Clear Skies & Harvest";
                    body = ja
                        ? "秋風が澄み渡り、空標の観測塔は星図を更新し、白冠の街道隊は越冬の備蓄を進めています。収穫の感謝と越冬準備の保存食をお届けします。"
                        : "Crisp autumn air clears Skymark's lenses as Whitecrown stocks winter waystations. Accept these preserved rations for the coming cold.";
                    giftDef = "Pemmican"; giftCnt = 45; silver = 140;
                    break;
                default:
                    title = ja ? "リラの季節便：冬の越冬朗読と焚火交歓" : "Lira's Seasonal Letter: Winter Hearth & Archive Tales";
                    body = ja
                        ? "厳しい冬の夜、星墓の地下記憶庫や白冠の哨戒所では温かい焚火を囲んで先人の物語が語られます。越冬を支える医薬品と祝賀シルバーを届けます。"
                        : "Through winter nights, warm hearths gather storytellers across Starmound vaults and Whitecrown lodges. Receive clinical supplies for the frost.";
                    giftDef = "MedicineIndustrial"; giftCnt = 3; silver = 160;
                    break;
            }

            PaymentBook707 book = PaymentBook707.Current;
            if (book == null) return false;
            Receipt707 plan = new Receipt707("B11-S-" + key, key, null, 0);
            plan.Title = title;
            plan.Body = body;
            plan.Add("Silver", silver, false, null).Add(giftDef, giftCnt, false, null);
            Receipt707 row = book.Open(plan);
            return row != null && DispatchSeason(row, home);
        }

        public void EvaluateDailyMilestones(InheritanceCampaignFacade campaign)
        {
            if (campaign == null) return;
            int day = campaign.CurrentDay;
            ResumeShipments();
            if (day >= 15) NotifyMilestoneFlag("first_season");
            if (day >= 60) NotifyMilestoneFlag("year_one");
            if (day >= 180) NotifyMilestoneFlag("year_three");
            if (day >= 300) NotifyMilestoneFlag("year_five");
            var live = RimWorld17LiveCampaignController.Current;
            if (live != null && live.NoticeAvailable(day)) TriggerSeasonalFestivalIfDue(false);

            // Check if player reached Allied stance (>=75 goodwill) with any nation
            if (!IsUnlocked("first_alliance") && campaign.World != null)
            {
                string[] keys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
                string player = RimWorld17LiveCampaignController.GetPlayerNationId(campaign);
                for (int i = 0; i < keys.Length; i++)
                {
                    if (String.Equals(keys[i], player, StringComparison.OrdinalIgnoreCase)) continue;
                    try
                    {
                        if (RimWorld17TerritoryGovernanceAndIndependenceController.Active)
                        {
                            int actual;
                            if (!RimWorld17TerritoryGovernanceAndIndependenceController.ReadGoodwill(keys[i], out actual) || actual < 75) continue;
                            NotifyMilestoneFlag("first_alliance");
                            break;
                        }
                        DiplomacyRelationSnapshot rel = campaign.World.GetRelation(player, keys[i]);
                        if (rel != null && (rel.Goodwill >= 75 || rel.Stance == DiplomacyStance.Allied))
                        {
                            NotifyMilestoneFlag("first_alliance");
                            break;
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Error("[Inheritance] chronicle alliance day=" + campaign.CurrentDay + " nation=" + keys[i] + " " + ex);
                    }
                }
            }
            NotifyMilestoneFlag("first_delegated_base");
        }

        public bool NotifyMilestoneFlag(string milestoneId)
        {
            if (String.IsNullOrEmpty(milestoneId) || IsUnlocked(milestoneId)) return false;
            if (milestoneId == "first_delegated_base")
            {
                Func<bool> exists = RimWorld17CrossModBridgeHub.DelegatedBaseProvider;
                if (this != Current || exists == null || !exists()) return false;
            }
            MilestoneSpec spec = FindSpec(milestoneId);
            if (spec == null) return false;

            if (Current != this) return false;
            PaymentBook707 book = PaymentBook707.Current;
            if (book == null) return false;
            Receipt707 plan = new Receipt707("B11-M-" + spec.Id, spec.Id, null, 0);
            plan.Add("Silver", spec.RewardSilver, false, null).Add(spec.RewardDef, spec.RewardCount, false, null);
            Receipt707 row = book.Open(plan);
            if (row == null || row.History) return false;
            unlockedMilestoneIds.Add(spec.Id);
            LastUnlockedId = spec.Id;
            row.History = true;
            row.Run(Find.AnyPlayerHomeMap, null);
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            SendNotice(row, ja ? spec.TitleJa : spec.TitleEn, ja ? spec.BodyJa : spec.BodyEn);
            return true;
        }

        private static MilestoneSpec FindSpec(string id)
        {
            for (int i = 0; i < Milestones.Length; i++)
            {
                if (String.Equals(Milestones[i].Id, id, StringComparison.Ordinal)) return Milestones[i];
            }
            return null;
        }

        private static void SendNotice(Receipt707 row, string title, string body)
        {
            row.Notify(delegate
            {
                RimWorld17LiveCampaignController live = RimWorld17LiveCampaignController.Current;
                int day = RimWorld17LiraStoryTheaterController.ResolveCurrentCampaignDay();
                if (Find.LetterStack == null || (live != null && !live.NoticeAvailable(day))) return;
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                if (live != null) live.RecordNotice(day);
                Find.LetterStack.ReceiveLetter(new TaggedString(title),
                    new TaggedString(body + "\n\n" + row.Status(ja)), LetterDefOf.PositiveEvent);
            });
        }

        private bool DispatchSeason(Receipt707 row, Map home)
        {
            if (row.History || sentSeasonalFestivalKeys.Contains(row.Terms) || !row.Run(home, null)) return false;
            sentSeasonalFestivalKeys.Add(row.Terms);
            LastSeasonalKey = row.Terms;
            row.History = true;
            SendNotice(row, row.Title, row.Body);
            return true;
        }

        internal void ResumeShipments()
        {
            Map home = Find.AnyPlayerHomeMap;
            PaymentBook707 book = PaymentBook707.Current;
            if (Current != this || home == null || book == null) return;
            foreach (Receipt707 r in book.Snapshot())
            {
                if (r == null || r.Key == null || r.Block != null || (r.Complete && r.Paid && r.History) || book.Get(r.Key) != r) continue;
                if (r.Key.StartsWith("B11-S-", StringComparison.Ordinal)) DispatchSeason(r, home);
                else if (r.History && (r.Key.StartsWith("B11-M-", StringComparison.Ordinal) ||
                    (r.Key.StartsWith("B09-", StringComparison.Ordinal) && r.Paid))) r.Run(home, null);
            }
        }
    }

    // Read-only Chronicle viewer window showing achieved and upcoming settlement milestones.
    public sealed class RimWorld17ChronicleWindow : Window
    {
        private Vector2 scroll;
        public override Vector2 InitialSize { get { return WindowUi.Size(820f, 580f); } }

        public RimWorld17ChronicleWindow()
        {
            doCloseX = true;
            absorbInputAroundWindow = false;
        }

        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect inRect)
        {
            WindowUi.Draw(inRect, ref viewportScroll, 720f, 330f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17ChronicleDirector dir = RimWorld17ChronicleDirector.Current;

            float y = 0f;
            Text.Font = GameFont.Medium;
            WindowUi.Label(new Rect(0, y, inRect.width, 32f), ja ? "リラの継承年代記（マイルストーン記録）" : "Lira's Settlement Chronicle (Milestones)");
            Text.Font = GameFont.Small;
            y += 36f;

            int unlocked = dir == null ? 0 : dir.UnlockedCount;
            WindowUi.Label(new Rect(0, y, inRect.width, 24f),
                (ja ? "達成済みマイルストーン：" : "Unlocked Milestones: ") + unlocked + " / " + RimWorld17ChronicleDirector.AllMilestones.Length);
            y += 28f;

            PaymentBook707 book = PaymentBook707.Current;
            Receipt707[] receipts = book == null ? new Receipt707[0] : book.Snapshot();
            Rect area = new Rect(0, y, inRect.width, Math.Max(0f, inRect.height - y));
            float viewW = Math.Max(1f, area.width - 20f);
            float viewH = Math.Max(area.height, RimWorld17ChronicleDirector.AllMilestones.Length * 76f + receipts.Length * 48f + 16f);
            WindowUi.BeginScrollView(area, ref scroll, new Rect(0, 0, viewW, viewH));
            try
            {
                float cy = 0f;
                foreach (RimWorld17ChronicleDirector.MilestoneSpec m in RimWorld17ChronicleDirector.AllMilestones)
                {
                    bool done = dir != null && dir.IsUnlocked(m.Id);
                    string badge = done ? (ja ? "[達成済] " : "[Unlocked] ") : (ja ? "[未達成] " : "[Locked] ");
                    WindowUi.Label(new Rect(0, cy, viewW, 24f), badge + (ja ? m.TitleJa : m.TitleEn));
                    cy += 24f;
                    WindowUi.Label(new Rect(14f, cy, Math.Max(1f, viewW - 14f), 42f), ja ? m.BodyJa : m.BodyEn);
                    cy += 50f;
                }
                foreach (Receipt707 r in receipts)
                {
                    if (r == null) continue;
                    bool check = r.Block != null && r.Block.StartsWith("dispatch ", StringComparison.Ordinal);
                    WindowUi.Label(new Rect(0, cy, check ? viewW - 150f : viewW, 46f), r.Status(ja));
                    if (check && WindowUi.ButtonText(new Rect(viewW - 146f, cy, 144f, 28f),
                        ja ? "着地照合" : "Check landing"))
                        r.ConfirmLanding(Find.AnyPlayerHomeMap);
                    cy += 48f;
                }
            }
            finally { Widgets.EndScrollView(); }
        }
    }
}
