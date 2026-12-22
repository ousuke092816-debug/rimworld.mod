using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class NationOfficeStatusRecord : IExposable
    {
        public Pawn pawn;
        public string nation;
        public int rank;
        public int honor;
        public int lastCharterTick = -1;
        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "INH_Office_Pawn");
            Scribe_Values.Look(ref nation, "INH_Office_Nation");
            Scribe_Values.Look(ref rank, "INH_Office_Rank", 0);
            Scribe_Values.Look(ref honor, "INH_Office_Honor", 0);
            Scribe_Values.Look(ref lastCharterTick, "INH_Office_LastCharterTick", -1);
        }
    }

    public sealed class RimWorld17SixNationOfficeAndHonorController : WorldComponent
    {
        public static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private List<NationOfficeStatusRecord> records = new List<NationOfficeStatusRecord>();
        public RimWorld17SixNationOfficeAndHonorController(RimWorld.Planet.World world) : base(world) { }
        public static RimWorld17SixNationOfficeAndHonorController Current { get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17SixNationOfficeAndHonorController>(); } }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref records, "INH_Office_Records", LookMode.Deep);
            if (records == null) records = new List<NationOfficeStatusRecord>();
        }
        public static int PromotionCost(int rank) { return rank >= 0 && rank < 3 ? (rank + 1) * 10 : 0; }
        public static int CooldownRemaining(int now, int last)
        {
            if (last < 0) return 0;
            return (int)Math.Max  (0L, Math.Min(600000L, 600000L - ((long)now - last)));
        }
        public NationOfficeStatusRecord GetRecord(Pawn pawn, string nation)
        {
            SixNationPublicOfficeHonorModel.ValidateNation(nation);
            if (pawn == null) throw new ArgumentNullException("pawn");
            if (records == null) records = new List<NationOfficeStatusRecord>();
            foreach (NationOfficeStatusRecord item in records)
                if (item != null && item.pawn == pawn && item.nation == nation) return item;
            NationOfficeStatusRecord record = new NationOfficeStatusRecord();
            record.pawn = pawn; record.nation = nation; records.Add(record); return record;
        }
        public void ReportMerit(Pawn pawn, string nation)
        {
            if (Prefs.DevMode) CreditPayment(pawn, nation);
        }
        internal void CreditPayment(Pawn pawn, string nation)
        {
            if (!RimWorld17TerritoryGovernanceAndIndependenceController.MayServe(nation)) return;
            NationOfficeStatusRecord r = GetRecord(pawn, nation);
            r.honor = (int)Math.Min(Int32.MaxValue, Math.Max(0L, (long)r.honor) + 5L);
        }
        public bool Promote(Pawn pawn, string nation)
        {
            NationOfficeStatusRecord r = GetRecord(pawn, nation);
            if (RimWorld17TerritoryGovernanceAndIndependenceController.Active && !RimWorld17TerritoryGovernanceAndIndependenceController.Instance.State.CanPromote(nation, RimWorld17TerritoryGovernanceAndIndependenceController.Tick, r.rank, r.honor)) return false;
            int cost = PromotionCost(r.rank);
            if (cost == 0 || r.honor < cost) return false;
            r.honor -= cost; r.rank++;
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (Find.LetterStack != null)
                Find.LetterStack.ReceiveLetter(new TaggedString(ja ? "公的役職への昇任" : "Public office promotion"),
                    new TaggedString(pawn.LabelShort + (ja ? " が " : " was promoted in ") + CanonicalCultureNames.Get(nation.ToLowerInvariant(), ja) + (ja ? " の公的役職に昇任しました。" : ".")), LetterDefOf.PositiveEvent, new LookTargets(pawn));
            return true;
        }
        public bool CallCharter(Pawn pawn, string nation)
        {
            if (!RimWorld17TerritoryGovernanceAndIndependenceController.MayServe(nation)) return false;
            NationOfficeStatusRecord r = GetRecord(pawn, nation);
            Map map = Find.AnyPlayerHomeMap;
            if (r.rank < 1 || map == null || Find.TickManager == null || CooldownRemaining(Find.TickManager.TicksGame, r.lastCharterTick) > 0) return false;
            ThingDef steel = DefDatabase<ThingDef>.GetNamedSilentFail("Steel");
            ThingDef medicine = DefDatabase<ThingDef>.GetNamedSilentFail("MedicineIndustrial");
            string[] crafts = { "Gold", "WoodLog", "ComponentIndustrial", "Cloth", "Chemfuel", "Plasteel" };
            int index = Array.IndexOf(Nations, nation);
            ThingDef craft = DefDatabase<ThingDef>.GetNamedSilentFail(crafts[index]);
            if (steel == null || medicine == null || craft == null) return false;
            List<Thing> things = new List<Thing>();
            AddStacks(things, steel, 300); AddStacks(things, medicine, 50); AddStacks(things, craft, 150);
            IntVec3 spot = DropCellFinder.TradeDropSpot(map);
            if (!spot.IsValid || !spot.InBounds(map)) return false;
            DropPodUtility.DropThingsNear(spot, map, things, 110, false, false, true, false);
            r.lastCharterTick = Find.TickManager.TicksGame; return true;
        }
        private static void AddStacks(List<Thing> list, ThingDef def, int count)
        {
            int limit = Math.Max(1, Math.Min(500, def.stackLimit));
            while (count > 0)
            {
                int amount = Math.Min(limit, count);
                Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
                thing.stackCount = amount; list.Add(thing); count -= amount;
            }
        }
    }

    public sealed class RimWorld17SixNationOfficeAndHonorWindow : Window
    {
        private int tab;
        private int selectedPawn;
        private Vector2 scroll;
        private string notice = "";
        public override Vector2 InitialSize { get { return WindowUi.Size(1060f, 680f); } }
        public RimWorld17SixNationOfficeAndHonorWindow() { doCloseX = true; doCloseButton = true; absorbInputAroundWindow = false; }
        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect inRect)
        {
            WindowUi.Draw(inRect, ref viewportScroll, 760f, 350f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17SixNationOfficeAndHonorController controller = RimWorld17SixNationOfficeAndHonorController.Current;
            if (controller == null) { WindowUi.Label(inRect, ja ? "ワールドがありません。" : "No world available."); return; }
            if (WindowUi.ButtonText(new Rect(0, 0, 220, 32), ja ? "公的役職と名誉" : "Offices and honor")) tab = 0;
            if (WindowUi.ButtonText(new Rect(230, 0, 220, 32), ja ? "勅許支援" : "Charter support")) tab = 1;
            if (RimWorld17TerritoryGovernanceAndIndependenceController.Active && RimWorld17TerritoryGovernanceAndIndependenceController.Instance.State.Chosen &&
                WindowUi.ButtonText(new Rect(460, 0, 220, 32), "所属と自治")) RimWorld17TerritoryGovernanceAndIndependenceController.Instance.Open();
            Map map = Find.AnyPlayerHomeMap;
            if (map == null || map.mapPawns == null || map.mapPawns.FreeColonistsSpawnedCount == 0)
            { WindowUi.Label(new Rect(0, 45, inRect.width, 30), ja ? "本拠地に入植者がいません。" : "No colonists on the home map."); return; }
            List<Pawn> pawns = map.mapPawns.FreeColonistsSpawned;
            selectedPawn = Math.Max(0, Math.Min(selectedPawn, pawns.Count - 1));
            Pawn pawn = pawns[selectedPawn];
            if (WindowUi.ButtonText(new Rect(0, 42, 300, 32), (ja ? "対象: " : "Colonist: ") + pawn.LabelShort)) selectedPawn = (selectedPawn + 1) % pawns.Count;
            WindowUi.Label(new Rect(320, 42, inRect.width - 320, 32), ModsConfig.RoyaltyActive ? (ja ? "Royalty 有効・公的役職は独立" : "Royalty active; public offices are independent") : (ja ? "基本ゲーム・公的役職" : "Base game public offices"));
            Rect viewport = new Rect(0, 85, inRect.width, inRect.height - 145);
            Rect content = new Rect(0, 0, viewport.width - 20, 6 * 70);
            WindowUi.BeginScrollView(viewport, ref scroll, content);
            try
            {
                for (int i = 0; i < RimWorld17SixNationOfficeAndHonorController.Nations.Length; i++)
                {
                    string nation = RimWorld17SixNationOfficeAndHonorController.Nations[i];
                    NationOfficeStatusRecord r = controller.GetRecord(pawn, nation);
                    float y = i * 70f;
                    if (!RimWorld17TerritoryGovernanceAndIndependenceController.MayServe(nation))
                    {
                        WindowUi.Label(new Rect(0, y, content.width, 32), CanonicalCultureNames.Get(nation.ToLowerInvariant(), ja) +
                            (r.rank == 0 ? "　無位" : "　休職中") + "　｜　加盟後、2日目以降に納付の功績で昇任できます。");
                        continue;
                    }
                    string[] ranks = ja ? new string[] { "無位", "実務官", "地域代官", "評議会代表" } : new string[] { "Unranked", "Officer", "Regional deputy", "Council representative" };
                    string rank = r.rank >= 0 && r.rank < ranks.Length ? ranks[r.rank] : "?";
                    WindowUi.Label(new Rect(0, y, content.width - 430, 30), CanonicalCultureNames.Get(nation.ToLowerInvariant(), ja) + "  " + rank + "  " + (ja ? "名誉: " : "Honor: ") + r.honor);
                    if (tab == 0)
                    {
                        if (Prefs.DevMode && WindowUi.ButtonText(new Rect(content.width - 425, y, 190, 32), ja ? "公的功績を報告 (+5)" : "Report merit (+5)")) controller.ReportMerit(pawn, nation);
                        if (WindowUi.ButtonText(new Rect(content.width - 230, y, 230, 32), (ja ? "昇任申請 " : "Apply for promotion ") + RimWorld17SixNationOfficeAndHonorController.PromotionCost(r.rank))) notice = controller.Promote(pawn, nation) ? (ja ? "昇任しました。" : "Promoted.") : (ja ? "名誉が不足、または最高位です。" : "Insufficient honor or maximum rank.");
                    }
                    else
                    {
                        int left = Find.TickManager == null ? 0 : RimWorld17SixNationOfficeAndHonorController.CooldownRemaining(Find.TickManager.TicksGame, r.lastCharterTick);
                        WindowUi.Label(new Rect(content.width - 425, y, 190, 32), (ja ? "残り日数: " : "Days remaining: ") + (left / 60000f).ToString("0.0"));
                        if (WindowUi.ButtonText(new Rect(content.width - 230, y, 230, 32), ja ? "勅許支援を要請" : "Request charter support")) notice = controller.CallCharter(pawn, nation) ? (ja ? "支援を手配しました。" : "Support dispatched.") : (ja ? "階級、待機時間、拠点を確認してください。" : "Check rank, cooldown and home map.");
                    }
                }
            }
            finally { Widgets.EndScrollView(); GUI.color = Color.white; Text.Font = GameFont.Small; }
            WindowUi.Label(new Rect(0, inRect.height - 55, inRect.width, 30), notice);
        }
    }
}
