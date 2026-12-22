using System;
using System.Collections.Generic;
using System.Linq;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    // Live RimWorld 1.7 Cooperative Tech Exchange Pact controller (Design Doc Sec. 8 & Sec. 15).
    // Links the 6 bilateral cultural exchange ResearchProjectDefs to real Six-Nation diplomacy:
    // signing a pact unlocks the real ResearchProjectDef via Find.ResearchManager and drops a starter prototype kit.
    public sealed class RimWorld17TechExchangeController : WorldComponent
    {
        public sealed class ExchangePactSpec
        {
            public readonly string ResearchDefName;
            public readonly string CultureA;
            public readonly string CultureB;
            public readonly string TitleJa;
            public readonly string TitleEn;
            public readonly string SummaryJa;
            public readonly string SummaryEn;
            public readonly string UnlockThingDef;
            public readonly bool DropAsItem;
            public readonly int RequiredGoodwill;
            public readonly int SilverFee;

            public ExchangePactSpec(
                string researchDef, string cA, string cB,
                string titleJa, string titleEn, string sumJa, string sumEn,
                string unlockThing, bool dropAsItem, int reqGoodwill, int silverFee)
            {
                ResearchDefName = researchDef;
                CultureA = cA;
                CultureB = cB;
                TitleJa = titleJa;
                TitleEn = titleEn;
                SummaryJa = sumJa;
                SummaryEn = sumEn;
                UnlockThingDef = unlockThing;
                DropAsItem = dropAsItem;
                RequiredGoodwill = reqGoodwill;
                SilverFee = silverFee;
            }
        }

        private static readonly ExchangePactSpec[] Pacts = new ExchangePactSpec[]
        {
            new ExchangePactSpec(
                "INH_ExchangeResearch_repair_barricade", "starmound", "irontree",
                "協働技術：補修防壁（星墓×鉄樹）", "Cooperative Tech: Self-Mending Barricade (Starmound × Irontree)",
                "石造外殻と共生鉱物苔を融合した高耐久防壁の設計図を共有します。",
                "Share blueprints for high-durability masonry barricades reinforced by symbiotic moss.",
                "INH_Exch_RepairBarricade", false, 10, 150),
            new ExchangePactSpec(
                "INH_ExchangeResearch_firing_emplacement", "forge", "skymark",
                "協働技術：観測連動射撃陣地（炉×空標）", "Cooperative Tech: Spotted Firing Emplacement (Forge × Skymark)",
                "装甲遮蔽と測距照明を組み合わせた要塞射撃陣地を解禁します。",
                "Unlock illuminated armored firing shelters with optical rangefinding.",
                "INH_Exch_FiringEmplacement", false, 10, 150),
            new ExchangePactSpec(
                "INH_ExchangeResearch_heavy_forged_fortress_door", "starmound", "forge",
                "協働技術：重鍛造要塞扉（星墓×炉）", "Cooperative Tech: Heavy Forged Fortress Door (Starmound × Forge)",
                "攻城破壊に耐える重装甲の要塞隔壁扉を解禁します。",
                "Unlock heavy forged bulkhead doors built to resist siege breakers.",
                "INH_Exch_HeavyForgedFortressDoor", false, 10, 150),
            new ExchangePactSpec(
                "INH_ExchangeResearch_purifying_cultivation_tank", "irontree", "tidering",
                "協働技術：浄水栽培槽（鉄樹×潮環）", "Cooperative Tech: Purifying Cultivation Tank (Irontree × Tidering)",
                "共生栽培と浄水循環を統合した屋内栽培灯付き設備を解禁します。",
                "Unlock indoor sunlit hydroponic cultivation tanks with water purification.",
                "INH_Exch_PurifyingCultivationTank", false, 10, 150),
            new ExchangePactSpec(
                "INH_ExchangeResearch_coastal_scout_gear", "whitecrown", "tidering",
                "協働技術：沿岸斥候装具（白冠×潮環）", "Cooperative Tech: Coastal Scout Gear (Whitecrown × Tidering)",
                "防寒毛皮と防滴布地を組み合わせた高機動外套を解禁し試作品1着を贈呈します。",
                "Unlock lightweight cold-and-spray scout coats and receive one prototype garment.",
                "INH_Exch_CoastalScoutGear", true, 10, 150),
            new ExchangePactSpec(
                "INH_ExchangeResearch_observation_patrol_tower", "whitecrown", "skymark",
                "協働技術：観測哨戒塔（白冠×空標）", "Cooperative Tech: Observation Patrol Tower (Whitecrown × Skymark)",
                "街道防衛と広域光学監視を融合した長距離照明哨戒塔を解禁します。",
                "Unlock long-range illuminated observation towers for frontier defense.",
                "INH_Exch_ObservationPatrolTower", false, 10, 150)
        };

        private List<string> signedPactResearchDefs = new List<string>();
        public int SignedPactCount { get { return signedPactResearchDefs == null ? 0 : signedPactResearchDefs.Count; } }

        public RimWorld17TechExchangeController(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17TechExchangeController Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17TechExchangeController>(); }
        }

        public static ExchangePactSpec[] AllPacts { get { return Pacts; } }

        public bool IsPactSigned(string researchDefName)
        {
            return signedPactResearchDefs != null && !String.IsNullOrEmpty(researchDefName) && signedPactResearchDefs.Contains(researchDefName);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref signedPactResearchDefs, "inhSignedExchangePacts", LookMode.Value);
            if (signedPactResearchDefs == null) signedPactResearchDefs = new List<string>();
        }

        public int GetCultureGoodwill(string cultureKey)
        {
            int goodwill;
            return TryGetCultureGoodwill(cultureKey, out goodwill) ? goodwill : 0;
        }

        internal static bool TryGetCultureGoodwill(string cultureKey, out int goodwill)
        {
            if (RimWorld17TerritoryGovernanceAndIndependenceController.Active) return RimWorld17TerritoryGovernanceAndIndependenceController.ReadGoodwill(cultureKey, out goodwill);
            goodwill = 0;
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null || host.Campaign.World == null ||
                host.Campaign.StartRoute == null || String.IsNullOrEmpty(host.Campaign.StartRoute.Id) ||
                String.IsNullOrEmpty(cultureKey)) return false;
            string route = host.Campaign.StartRoute.Id.ToLowerInvariant();
            string player = RimWorld17LiveCampaignController.GetPlayerNationId(host.Campaign);
            if (route != player && route != "four-fires-one-home" && route != "six-hands-home") return false;
            string other = cultureKey.ToLowerInvariant();
            if (other == player)
            {
                goodwill = 100;
                return true;
            }
            try
            {
                DiplomacyRelationSnapshot rel = host.Campaign.World.GetRelation(player, other);
                if (rel == null) return false;
                goodwill = rel.Goodwill;
                return true;
            }
            catch (Exception) { return false; }
        }

        private static bool Read(string nation, out int value)
        {
            if (RimWorld17TerritoryGovernanceAndIndependenceController.Active) return RimWorld17TerritoryGovernanceAndIndependenceController.ReadGoodwill(nation, out value);
            value = 0;
            string player = PaymentBook707.Player();
            if (player == null) return false;
            if (player == nation) { value = 100; return true; }
            try
            {
                DiplomacyRelationSnapshot r = RimWorld17LiveCampaignController.CurrentRuntimeHost.Campaign.World.GetRelation(player, nation);
                if (r == null) return false;
                value = r.Goodwill;
                return true;
            }
            catch { return false; }
        }

        internal int Quote(string id, out int a, out int b)
        {
            a = b = 0;
            ExchangePactSpec p = FindSpec(id);
            if (Current != this || p == null) return -1;
            PaymentBook707 book = PaymentBook707.Current;
            Receipt707 prior = book == null ? null : book.Get("B09-" + id);
            bool known = Read(p.CultureA, out a) && Read(p.CultureB, out b);
            if (prior != null && (prior.Research || prior.Returning || prior.Block != null)) return prior.Price;
            if (!known) return -1;
            return a >= p.RequiredGoodwill && b >= p.RequiredGoodwill ? Math.Max(1, p.SilverFee / 2) : Math.Max(1, p.SilverFee);
        }

        private static bool Finish(ResearchProjectDef p)
        {
            if (p == null || Find.ResearchManager == null) return false;
            if (!p.IsFinished)
            {
                try { Find.ResearchManager.FinishProject(p, false, null, false); }
                catch (Exception e) { Log.Warning(p.defName + " " + e.Message); }
            }
            return p.IsFinished;
        }

        // Legacy calls have no price consent. Only repair a signed project.
        public string SignExchangePact(string researchDefName, bool waiveFeeForFriendly)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (Current != this || FindSpec(researchDefName) == null || !IsPactSigned(researchDefName))
                return ja ? "未締結。新規締結には費用を確認してください。" : "Unsigned. Confirm the fee to sign.";
            if (!Finish(DefDatabase<ResearchProjectDef>.GetNamedSilentFail(researchDefName)))
                return ja ? "締結済み。研究復旧保留。" : "Signed. Research repair pending.";
            return ja ? "締結済み。研究確認済み。" : "Signed. Research verified.";
        }

        internal string Confirm(string id, int quoted, int homeId, bool ja)
        {
            ExchangePactSpec p = FindSpec(id);
            PaymentBook707 book = PaymentBook707.Current;
            Map home = Find.AnyPlayerHomeMap;
            ResearchProjectDef project = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(id);
            if (Current != this || p == null || book == null || project == null || Find.ResearchManager == null)
                return ja ? "研究を確認できません。" : "Research unavailable.";
            string key = "B09-" + id;
            Receipt707 prior = book.Get(key);
            if (IsPactSigned(id))
            {
                string check = SignExchangePact(id, false);
                return prior == null ? check : check + " " + prior.Status(ja);
            }
            if (home == null || home.uniqueID != homeId) return ja ? "拠点を再確認してください。" : "Check the home map.";
            int a, b;
            bool resume = prior != null && (prior.Research || prior.Returning || prior.Block != null);
            int price = resume ? prior.Price : Quote(id, out a, out b);
            if (!resume && (price < 0 || price != quoted))
                return ja ? "費用を再確認してください。" : "Confirm the updated fee.";
            if (prior == null) { string status11 = RimWorld17ExchangeWorld11.Prepare(key, 24); if (status11 != null) return status11; }
            Receipt707 plan = new Receipt707(key, p.CultureA + "/" + p.CultureB, "Silver", price);
            if (p.DropAsItem) plan.Add(p.UnlockThingDef, 1, false, null);
            else plan.Add("Steel", 45, false, null).Add("ComponentIndustrial", 2, false, null);
            Receipt707 r = book.Open(plan);
            if (r == null) return ja ? "協定条件不一致" : "Pact terms changed";
            r.Run(home, delegate { return Finish(project); });
            if (r.Paid && r.Research && project.IsFinished && !r.History)
            {
                if (!IsPactSigned(id)) signedPactResearchDefs.Add(id);
                r.History = true;
                r.Notify(delegate
                {
                    if (Find.LetterStack != null) Find.LetterStack.ReceiveLetter(
                        new TaggedString(ja ? p.TitleJa : p.TitleEn),
                        new TaggedString((ja ? "協定締結。 " : "Signed. ") + r.Status(ja)), LetterDefOf.PositiveEvent);
                });
            }
            return r.Status(ja);
        }

        internal static ExchangePactSpec FindSpec(string defName)
        {
            for (int i = 0; i < Pacts.Length; i++)
            {
                if (String.Equals(Pacts[i].ResearchDefName, defName, StringComparison.Ordinal)) return Pacts[i];
            }
            return null;
        }
    }

    public sealed class RimWorld17TechExchangeWindow : Window
    {
        private Vector2 scroll;
        private string feedback;
        private string pendingQuote;
        public override Vector2 InitialSize { get { return WindowUi.Size(880f, 620f); } }

        public RimWorld17TechExchangeWindow()
        {
            doCloseX = true;
            absorbInputAroundWindow = false;
        }

        private Vector2 viewportScroll;

        private HomePayment paymentHome;
        public override void DoWindowContents(Rect inRect)
        {
            if (paymentHome == null) paymentHome = HomePayment.Capture();
            using (paymentHome.Bind())
                WindowUi.Draw(inRect, ref viewportScroll, 840f, 415f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17TechExchangeController ctrl = RimWorld17TechExchangeController.Current;

            float y = 0f;
            Text.Font = GameFont.Medium;
            WindowUi.Label(new Rect(0, y, inRect.width, 32f), ja ? "六文化・協働技術交流（全 6 種）" : "Six-Culture Cooperative Tech Exchange (6 Pacts)");
            Text.Font = GameFont.Small;
            y += 36f;

            if (ctrl == null)
            {
                WindowUi.Label(new Rect(0, y, inRect.width, 26f), ja ? "技術交流機能が利用できません。" : "Tech exchange controller unavailable.");
                return;
            }

            WindowUi.Label(new Rect(0, y, inRect.width, 24f),
                (ja ? "締結済み協働研究：" : "Signed Pacts: ") + ctrl.SignedPactCount + " / " + RimWorld17TechExchangeController.AllPacts.Length);
            y += 26f;

            if (!String.IsNullOrEmpty(feedback))
            {
                WindowUi.Label(new Rect(0, y, inRect.width, 26f), feedback);
                y += 28f;
            }

            Rect listRect = new Rect(0, y, inRect.width, Math.Max(0f, inRect.height - y));
            float viewW = Math.Max(1f, listRect.width - 20f);
            float viewH = Math.Max(listRect.height, RimWorld17TechExchangeController.AllPacts.Length * 78f);
            WindowUi.BeginScrollView(listRect, ref scroll, new Rect(0, 0, viewW, viewH));
            try
            {
                float cy = 0f;
                foreach (RimWorld17TechExchangeController.ExchangePactSpec p in RimWorld17TechExchangeController.AllPacts)
                {
                    float rowTop = cy;
                    float lineWidth = viewW - 210f;
                    bool signed = ctrl.IsPactSigned(p.ResearchDefName);
                    int gwA, gwB;
                    int fee = ctrl.Quote(p.ResearchDefName, out gwA, out gwB);
                    Map home = Find.AnyPlayerHomeMap;
                    string cA = CanonicalCultureNames.Get(p.CultureA, ja);
                    string cB = CanonicalCultureNames.Get(p.CultureB, ja);

                    WindowUi.Label(new Rect(0, cy, lineWidth, 24f),
                        (signed ? (ja ? "[解禁済] " : "[Unlocked] ") : (ja ? "[未締結] " : "[Available] ")) + (ja ? p.TitleJa : p.TitleEn));
                    cy += 24f;
                    WindowUi.Label(new Rect(0, cy, lineWidth, 22f), ja ? p.SummaryJa : p.SummaryEn);
                    cy += 22f;
                    WindowUi.Label(new Rect(0, cy, lineWidth, 22f),
                        cA + ": " + gwA + " / " + cB + ": " + gwB +
                        (fee < 0 ? " (?)" : (ja ? " ｜ 銀 " : " | Silver ") + (signed ? 0 : fee)));

                    string button = signed ? (ja ? "再確認" : "Verify") :
                        (ja ? "新規締結・精算再開" : "Sign / resume settlement");
                    if (WindowUi.ButtonText(new Rect(viewW - 198f, rowTop + 17f, 198f, 32f), button))
                    {
                        string quote = p.ResearchDefName + "/" + fee + "/" + (home == null ? -1 : home.uniqueID);
                        if (!signed && quote != pendingQuote)
                        {
                            pendingQuote = quote;
                            feedback = (ja ? "確認後、もう一度押してください。銀 " : "Press again to confirm. Silver ") + fee;
                        }
                        else
                        {
                            pendingQuote = null;
                            feedback = ctrl.Confirm(p.ResearchDefName, fee, home == null ? -1 : home.uniqueID, ja);
                        }
                    }
                    cy = rowTop + 78f;
                    Widgets.DrawLineHorizontal(0, cy - 6f, viewW);
                }
            }
            finally { Widgets.EndScrollView(); }
        }
    }
}
