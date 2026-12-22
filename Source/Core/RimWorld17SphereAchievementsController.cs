using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using RimWorld.Planet;

namespace Inheritance.Core
{
    public sealed class SphereAchievementProgressRecord : IExposable
    {
        public int index;
        public int achievedDay = -1;
        public bool pinned;
        public void ExposeData()
        {
            Scribe_Values.Look(ref index, "INH_Achieve_Index", 0);
            Scribe_Values.Look(ref achievedDay, "INH_Achieve_Day", -1);
            Scribe_Values.Look(ref pinned, "INH_Achieve_Pinned", false);
        }
    }

    public sealed class RimWorld17SphereAchievementsController : WorldComponent
    {
        private List<SphereAchievementProgressRecord> records = new List<SphereAchievementProgressRecord>();
        private static readonly string[] NamesEn = { "Settlement", "Building", "Culture collection", "Diplomacy", "Survival", "Inheritance" };
        private static readonly string[] NamesJa = { "開拓", "建築", "文化収集", "外交", "長期生存", "世代継承" };
        public RimWorld17SphereAchievementsController(World world) : base(world) { }
        public static RimWorld17SphereAchievementsController Current { get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17SphereAchievementsController>(); } }
        public static bool Japanese { get { return LanguageDatabase.activeLanguage != null && LanguageDatabase.activeLanguage.folderName != null && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase); } }
        public static string CategoryName(int category) { return Japanese ? NamesJa[category] : NamesEn[category]; }
        public static float Fraction(int completed, int total) { return total <= 0 ? 0f : Math.Max(0f, Math.Min  (1f, (float)completed / total)); }
        public static Sphere30AchievementsEvaluationModel EvaluateSnapshot(int day, int colonists, int buildings, int research, int items, IEnumerable<string> dlcs)
        {
            return Sphere30AchievementsEvaluationModel.Create(dlcs).Evaluate(day, colonists, buildings, research, items);
        }
        public SphereAchievementProgressRecord Record(int index)
        {
            if (index < 0 || index >= 30) throw new ArgumentOutOfRangeException("index");
            if (records == null) records = new List<SphereAchievementProgressRecord>();
            for (int i = 0; i < records.Count; i++) if (records[i] != null && records[i].index == index) return records[i];
            SphereAchievementProgressRecord r = new SphereAchievementProgressRecord(); r.index = index; records.Add(r); return r;
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref records, "INH_Achieve_Records", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && records == null) records = new List<SphereAchievementProgressRecord>();
        }
        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            if (Find.TickManager != null && Find.TickManager.TicksGame % 2500 == 0) EvaluateLiveAchievements();
        }
        public void EvaluateLiveAchievements()
        {
            Map map = Find.AnyPlayerHomeMap;
            if (map == null || Find.TickManager == null) return;
            int colonists = map.mapPawns == null ? 0 : map.mapPawns.FreeColonistsSpawned.Count;
            int buildings = 0, items = 0, research = 0;
            if (map.listerThings != null && map.listerThings.AllThings != null)
            {
                List<Thing> things = map.listerThings.AllThings;
                for (int i = 0; i < things.Count; i++)
                {
                    Thing t = things[i];
                    if (t == null || t.def == null) continue;
                    if (t is Building && t.Faction == Faction.OfPlayer) buildings++;
                    if (t.def.category == ThingCategory.Item && t.def.defName != null && t.def.defName.StartsWith("INH_", StringComparison.Ordinal) && !t.IsForbidden(Faction.OfPlayer)) items = (int)Math.Min(Int32.MaxValue, (long)items + t.stackCount);
                }
            }
            if (Find.ResearchManager != null)
            {
                List<ResearchProjectDef> defs = DefDatabase<ResearchProjectDef>.AllDefsListForReading;
                for (int i = 0; i < defs.Count; i++) if (defs[i] != null && defs[i].IsFinished) research++;
            }
            int day = Math.Max(0, Find.TickManager.TicksGame / 60000);
            Sphere30AchievementsEvaluationModel snapshot = EvaluateSnapshot(day, colonists, buildings, research, items, new string[0]);
            for (int i = 0; i < 30; i++)
            {
                SphereAchievementProgressRecord r = Record(i);
                if (r.achievedDay < 0 && snapshot.Achievements[i].AchievedDay >= 0)
                {
                    r.achievedDay = day;
                    Messages.Message((Japanese ? "実績達成：" : "Achievement unlocked: ") + CategoryName(i / 5) + " " + (i % 5 + 1), MessageTypeDefOf.PositiveEvent, false);
                }
            }
        }
        public static void OpenWindow() { if (Find.WindowStack != null) Find.WindowStack.Add(new RimWorld17SphereAchievementsWindow()); }
    }

    public sealed class RimWorld17SphereAchievementsWindow : Window
    {
        private int tab;
        private Vector2 scroll;
        public override Vector2 InitialSize { get { return WindowUi.Size(1060f, 680f); } }
        public RimWorld17SphereAchievementsWindow() { doCloseX = true; doCloseButton = true; absorbInputAroundWindow = false; }
        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect inRect)
        {
            WindowUi.Draw(inRect, ref viewportScroll, 740f, 310f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            try
            {
                RimWorld17SphereAchievementsController c = RimWorld17SphereAchievementsController.Current;
                if (c == null) return;
                bool ja = RimWorld17SphereAchievementsController.Japanese;
                if (WindowUi.ButtonText(new Rect(0, 0, 220, 32), ja ? "全実績" : "Achievements")) { tab = 0; scroll = Vector2.zero; }
                if (WindowUi.ButtonText(new Rect(225, 0, 220, 32), ja ? "記念バッジ館" : "Trophy hall")) { tab = 1; scroll = Vector2.zero; }
                Rect area = new Rect(0, 42, inRect.width, inRect.height - 92);
                float height = tab == 0 ? 30 * 38f : 320f + 30 * 30f;
                WindowUi.BeginScrollView(area, ref scroll, new Rect(0, 0, area.width - 20, height));
                try
                {
                    if (tab == 0)
                    {
                        Sphere30AchievementsEvaluationModel model = Sphere30AchievementsEvaluationModel.Create(new string[0]);
                        for (int i = 0; i < 30; i++)
                        {
                            SphereAchievementProgressRecord r = c.Record(i);
                            string state = r.achievedDay < 0 ? (ja ? "未達成" : "Locked") : (ja ? "達成日 " : "Day ") + r.achievedDay;
                            string label = RimWorld17SphereAchievementsController.CategoryName(i / 5) + " " + (i % 5 + 1) + "   " + (ja ? "目標 " : "Target ") + model.Achievements[i].Threshold + "   " + state;
                            WindowUi.Label(new Rect(0, i * 38, area.width - 160, 32), label);
                            if (r.achievedDay >= 0 && WindowUi.ButtonText(new Rect(area.width - 150, i * 38, 120, 30), r.pinned ? (ja ? "ピン解除" : "Unpin") : (ja ? "ピン留め" : "Pin"))) r.pinned = !r.pinned;
                        }
                    }
                    else
                    {
                        int total = 0;
                        for (int i = 0; i < 30; i++) if (c.Record(i).achievedDay >= 0) total++;
                        WindowUi.Label(new Rect(0, 0, 450, 30), (ja ? "総合達成率 " : "Overall ") + total + "/30");
                        Widgets.FillableBar(new Rect(0, 30, 600, 22), RimWorld17SphereAchievementsController.Fraction(total, 30));
                        for (int cat = 0; cat < 6; cat++)
                        {
                            int count = 0; for (int j = 0; j < 5; j++) if (c.Record(cat * 5 + j).achievedDay >= 0) count++;
                            WindowUi.Label(new Rect(0, 65 + cat * 36, 200, 30), RimWorld17SphereAchievementsController.CategoryName(cat) + " " + count + "/5");
                            Widgets.FillableBar(new Rect(220, 68 + cat * 36, 380, 20), RimWorld17SphereAchievementsController.Fraction(count, 5));
                        }
                        WindowUi.Label(new Rect(0, 290, 400, 30), ja ? "お気に入りトロフィー" : "Pinned trophies");
                        int row = 0; for (int i = 0; i < 30; i++) { SphereAchievementProgressRecord r = c.Record(i); if (r.pinned && r.achievedDay >= 0) { WindowUi.Label(new Rect(0, 320 + row * 30, 700, 30), "★ " + RimWorld17SphereAchievementsController.CategoryName(i / 5) + " " + (i % 5 + 1) + "   " + (ja ? "達成日 " : "Day ") + r.achievedDay); row++; } }
                    }
                }
                finally { Widgets.EndScrollView(); }
            }
            finally { GUI.color = Color.white; Text.Font = GameFont.Small; }
        }
    }
}
