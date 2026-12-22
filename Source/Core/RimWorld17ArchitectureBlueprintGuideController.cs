using System;
using System.Collections.Generic;
using System.Text;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.Core
{
    public sealed class ArchitectureWishlistRecord : IExposable
    {
        public string defName;
        public int count = 1;
        public void ExposeData()
        {
            Scribe_Values.Look(ref defName, "INH_ArchGuide_DefName");
            Scribe_Values.Look(ref count, "INH_ArchGuide_Count", 1);
        }
    }

    public sealed class RimWorld17ArchitectureBlueprintGuideController : WorldComponent
    {
        private List<ArchitectureWishlistRecord> records = new List<ArchitectureWishlistRecord>();
        public RimWorld17ArchitectureBlueprintGuideController(World world) : base(world) { }
        public static RimWorld17ArchitectureBlueprintGuideController Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17ArchitectureBlueprintGuideController>(); }
        }
        public List<ArchitectureWishlistRecord> Records
        {
            get { if (records == null) records = new List<ArchitectureWishlistRecord>(); return records; }
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref records, "INH_ArchGuide_Records", LookMode.Deep);
            if (records == null) records = new List<ArchitectureWishlistRecord>();
        }
        public void Add(string defName)
        {
            if (String.IsNullOrEmpty(defName) || !defName.StartsWith("INH_Arch_", StringComparison.Ordinal)) return;
            foreach (ArchitectureWishlistRecord record in Records)
                if (record != null && record.defName == defName && record.count > 0) { if (record.count < Int32.MaxValue) record.count++; return; }
            Records.Add(new ArchitectureWishlistRecord { defName = defName, count = 1 });
        }
        public static long AddCost(long total, int amount, int count)
        {
            if (total < 0 || amount < 0 || count < 0) throw new ArgumentOutOfRangeException();
            long cost = (long)amount * count;
            return total > Int64.MaxValue - cost ? Int64.MaxValue : total + cost;
        }
        public static float Coverage(long required, long available)
        {
            if (required <= 0) return 1f;
            if (available <= 0) return 0f;
            return (float)Math.Min(1.0, (double)available / required);
        }
        public static void ValidateDlc(string dlc)
        {
            if (dlc != "Core" && dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC", "dlc");
        }
    }

    public sealed class RimWorld17ArchitectureBlueprintGuideWindow : Window
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] CulturesJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private int tab;
        private int culture = -1;
        private readonly List<ThingDef> guideDefs = new List<ThingDef>();
        private Vector2 scroll;
        public override Vector2 InitialSize { get { return WindowUi.Size(1080f, 680f); } }
        public RimWorld17ArchitectureBlueprintGuideWindow() { doCloseX = true; doCloseButton = false; absorbInputAroundWindow = false; }
        private static bool Japanese { get { return LanguageDatabase.activeLanguage != null && LanguageDatabase.activeLanguage.folderName != null && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase); } }
        private static string T(string ja, string en) { return Japanese ? ja : en; }
        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect rect)
        {
            WindowUi.Draw(rect, ref viewportScroll, 776f, 350f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect rect)
        {
            try
            {
                if (WindowUi.ButtonText(new Rect(0, 0, 210, 32), T("建築図鑑", "Architecture guide"))) { tab = 0; scroll = Vector2.zero; }
                if (WindowUi.ButtonText(new Rect(215, 0, 210, 32), T("建築計画", "Wishlist"))) { tab = 1; scroll = Vector2.zero; }
                RimWorld17ArchitectureBlueprintGuideController controller = RimWorld17ArchitectureBlueprintGuideController.Current;
                if (controller == null) { WindowUi.Label(new Rect(0, 45, rect.width, 30), T("ワールドがありません", "No world available")); return; }
                if (tab == 0) DrawGuide(rect, controller); else DrawWishlist(rect, controller);
            }
            finally { GUI.color = Color.white; Text.Font = GameFont.Small; }
        }
        private void DrawGuide(Rect rect, RimWorld17ArchitectureBlueprintGuideController controller)
        {
            if (WindowUi.ButtonText(new Rect(0, 40, 100, 30), T("すべて", "All"))) culture = -1;
            for (int i = 0; i < Cultures.Length; i++)
                if (WindowUi.ButtonText(new Rect(105 + i * ((rect.width - 105) / 6f), 40, (rect.width - 105) / 6f - 5, 30), Japanese ? CulturesJa[i] : Cultures[i])) culture = i;
            guideDefs.Clear();
            string prefix = culture < 0 ? null : "INH_Arch_" + Cultures[culture];
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
                if (def != null && def.category == ThingCategory.Building && def.defName != null && def.defName.StartsWith("INH_Arch_", StringComparison.Ordinal) && (prefix == null || def.defName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))) guideDefs.Add(def);
            Rect view = new Rect(0, 0, rect.width - 20, Math.Max(rect.height - 85, guideDefs.Count * 150f));
            WindowUi.BeginScrollView(new Rect(0, 78, rect.width, rect.height - 78), ref scroll, view);
            try
            {
                float y = 0;
                foreach (ThingDef def in guideDefs)
                {
                    WindowUi.Label(new Rect(0, y, view.width - 200, 28), def.LabelCap);
                    WindowUi.Label(new Rect(0, y + 28, view.width - 200, 55), def.description == null ? "" : def.description);
                    WindowUi.Label(new Rect(0, y + 84, view.width - 200, 55), CostText(def) + "  |  " + T("作業量", "Work") + ": " + Work(def) + "  |  " + T("本拠地", "Home") + ": " + CountThings(def, true));
                    if (WindowUi.ButtonText(new Rect(view.width - 190, y + 5, 180, 32), T("★建築計画に追加", "★ Add to wishlist"))) controller.Add(def.defName);
                    y += 150;
                }
            }
            finally { Widgets.EndScrollView(); }
        }
        private static string CostText(ThingDef def)
        {
            StringBuilder b = new StringBuilder();
            if (def.costList != null) foreach (ThingDefCountClass cost in def.costList)
                if (cost != null && cost.thingDef != null) { if (b.Length > 0) b.Append(", "); b.Append(cost.thingDef.label); b.Append(": "); b.Append(cost.count); }
            return b.Length == 0 ? T("材料なし", "No fixed materials") : b.ToString();
        }
        private static float Work(ThingDef def)
        {
            if (def.statBases != null) foreach (StatModifier stat in def.statBases) if (stat != null && stat.stat == StatDefOf.WorkToBuild) return stat.value;
            return StatDefOf.WorkToBuild.defaultBaseValue;
        }
        private static long CountThings(ThingDef def, bool buildings)
        {
            Map map = Find.AnyPlayerHomeMap;
            if (map == null || map.listerThings == null || def == null) return 0;
            long total = 0;
            foreach (Thing thing in map.listerThings.ThingsOfDef(def))
                if (thing != null && thing.def == def && thing.Spawned && (!buildings || thing.Faction == Faction.OfPlayer)) total += buildings ? 1 : Math.Max(0, thing.stackCount);
            return total;
        }
        private void DrawWishlist(Rect rect, RimWorld17ArchitectureBlueprintGuideController controller)
        {
            long steel = 0, component = 0;
            foreach (ArchitectureWishlistRecord record in controller.Records)
            {
                if (record == null || String.IsNullOrEmpty(record.defName) || record.count <= 0) continue;
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(record.defName);
                if (def == null || def.category != ThingCategory.Building || !record.defName.StartsWith("INH_Arch_", StringComparison.Ordinal) || def.costList == null) continue;
                foreach (ThingDefCountClass cost in def.costList)
                {
                    if (cost == null || cost.thingDef == null || cost.count < 0) continue;
                    if (cost.thingDef.defName == "Steel") steel = RimWorld17ArchitectureBlueprintGuideController.AddCost(steel, cost.count, record.count);
                    if (cost.thingDef.defName == "ComponentIndustrial") component = RimWorld17ArchitectureBlueprintGuideController.AddCost(component, cost.count, record.count);
                }
            }
            DrawBalance(45, rect.width, T("スチール", "Steel"), steel, CountThings(DefDatabase<ThingDef>.GetNamedSilentFail("Steel"), false));
            DrawBalance(100, rect.width, T("コンポーネント", "Component"), component, CountThings(DefDatabase<ThingDef>.GetNamedSilentFail("ComponentIndustrial"), false));
            Rect view = new Rect(0, 0, rect.width - 20, Math.Max(rect.height - 165, controller.Records.Count * 40f));
            WindowUi.BeginScrollView(new Rect(0, 160, rect.width, rect.height - 160), ref scroll, view);
            try
            {
                float y = 0;
                for (int i = 0; i < controller.Records.Count; i++)
                {
                    ArchitectureWishlistRecord record = controller.Records[i];
                    if (record == null) continue;
                    ThingDef def = String.IsNullOrEmpty(record.defName) ? null : DefDatabase<ThingDef>.GetNamedSilentFail(record.defName);
                    WindowUi.Label(new Rect(0, y, view.width - 160, 32), (def == null ? T("建築物が見つかりません", "Building unavailable") : def.label) + " × " + record.count);
                    if (WindowUi.ButtonText(new Rect(view.width - 150, y, 140, 30), T("1件削除", "Remove one"))) { if (record.count > 1) record.count--; else { controller.Records.RemoveAt(i); i--; } }
                    y += 40;
                }
            }
            finally { Widgets.EndScrollView(); }
        }
        private static void DrawBalance(float y, float width, string label, long required, long stock)
        {
            WindowUi.Label(new Rect(0, y, width, 25), label + ": " + T("必要 ", "Required ") + required + " / " + T("在庫 ", "Stock ") + stock + " / " + (stock >= required ? T("余剰 ", "Surplus ") + (stock - required) : T("不足 ", "Short ") + (required - stock)));
            Widgets.FillableBar(new Rect(0, y + 27, width - 20, 18), RimWorld17ArchitectureBlueprintGuideController.Coverage(required, stock));
        }
    }
}

