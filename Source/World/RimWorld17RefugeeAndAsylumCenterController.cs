using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class RefugeeConvoyRecord : IExposable
    {
        public string culture = "starmound", city = "", status = "Arriving";
        public int adults, children, injured;
        public void ExposeData()
        {
            Scribe_Values.Look(ref culture, "INH_Refugee_Culture", "starmound");
            Scribe_Values.Look(ref city, "INH_Refugee_City", "");
            Scribe_Values.Look(ref status, "INH_Refugee_Status", "Arriving");
            Scribe_Values.Look(ref adults, "INH_Refugee_Adults", 0);
            Scribe_Values.Look(ref children, "INH_Refugee_Children", 0);
            Scribe_Values.Look(ref injured, "INH_Refugee_Injured", 0);
        }
    }

    public sealed class RimWorld17RefugeeAndAsylumCenterController : WorldComponent
    {
        private static readonly string[] Keys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private List<RefugeeConvoyRecord> convoys = new List<RefugeeConvoyRecord>();
        private List<string> history = new List<string>();
        private int cursor, rescued, rerouted, returned;
        private int lastConvoyDay = -1;
        public RimWorld17RefugeeAndAsylumCenterController(RimWorld.Planet.World world) : base(world) { }
        public static RimWorld17RefugeeAndAsylumCenterController Current { get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17RefugeeAndAsylumCenterController>(); } }
        public List<RefugeeConvoyRecord> Convoys { get { if (convoys == null) convoys = new List<RefugeeConvoyRecord>(); return convoys; } }
        public List<string> History { get { if (history == null) history = new List<string>(); return history; } }
        public int Rescued { get { return rescued; } }
        public int Rerouted { get { return rerouted; } }
        public int Returned { get { return returned; } }
        public static int Population(int adults, int children, int injured) { long n = (long)Math.Max(0, adults) + Math.Max(0, children) + Math.Max(0, injured); return (int)Math.Min(int.MaxValue, n); }
        public static int AddSaturated(int a, int b) { return (int)Math.Min(int.MaxValue, (long)Math.Max(0, a) + Math.Max(0, b)); }
        public static void ValidateDlc(string dlc) { if (String.Equals(dlc, "Anomaly", StringComparison.OrdinalIgnoreCase) || String.Equals(dlc, "Ludeon.RimWorld.Anomaly", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Anomaly is not supported", "dlc"); }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref convoys, "INH_Refugee_Convoys", LookMode.Deep);
            Scribe_Collections.Look(ref history, "INH_Refugee_History", LookMode.Value);
            Scribe_Values.Look(ref cursor, "INH_Refugee_Cursor", 0);
            Scribe_Values.Look(ref lastConvoyDay, "INH_Refugee_LastConvoyDay", -1);
            Scribe_Values.Look(ref rescued, "INH_Refugee_Rescued", 0);
            Scribe_Values.Look(ref rerouted, "INH_Refugee_Rerouted", 0);
            Scribe_Values.Look(ref returned, "INH_Refugee_Returned", 0);
            if (convoys == null) convoys = new List<RefugeeConvoyRecord>();
            if (history == null) history = new List<string>();
        }
        public bool TryReceiveConvoy()
        {
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            Map home = Find.AnyPlayerHomeMap;
            if (Current != this || Scribe.mode != LoadSaveMode.Inactive || home == null || !home.IsPlayerHome ||
                host == null || !host.IsEnabled || host.Campaign == null) return false;
            int day = host.Campaign.CurrentDay;
            if (day < 0 || day <= lastConvoyDay) return false;
            foreach (RefugeeConvoyRecord pending in Convoys)
                if (pending != null && pending.status == "Arriving") return false;
            int i = (cursor & int.MaxValue) % Keys.Length;
            RefugeeConvoyRecord r = new RefugeeConvoyRecord();
            r.culture = Keys[i]; r.city = Keys[i] + "-1"; r.adults = 5; r.children = 2; r.injured = 1;
            Convoys.Add(r);
            lastConvoyDay = day;
            cursor = cursor == int.MaxValue ? 0 : cursor + 1;
            return true;
        }

        public void ReceiveTestConvoy()
        {
            if (Prefs.DevMode) TryReceiveConvoy();
        }
        private static bool Japanese { get { return RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese; } }
        public string Resolve(RefugeeConvoyRecord r, int choice)
        {
            bool ja = Japanese;
            if (r == null || !Convoys.Contains(r) || r.status != "Arriving" || choice < 0 || choice > 2) return ja ? "対応できません。" : "Cannot resolve this convoy.";
            Map map = HomePayment.Current.Home;
            if (choice == 0 && !ConsumeFood(map)) return ja ? "保存食15が必要です。" : "Requires 15 pemmican.";
            if (choice == 1 && !HasFriendlyCity()) return ja ? "安全な友好都市がありません。" : "No safe friendly settlement is available.";
            if (choice == 2 && (map == null || ThingDefOf.Silver == null)) return ja ? "物資を届ける本拠地がありません。" : "No home map available for supplies.";
            if (choice == 2)
            {
                var plan = new Receipt707("return/" + Convoys.IndexOf(r), r.culture, null, 0).Add("Silver", 500, false, null);
                if (!PaymentBook707.Dispatch(map, plan)) return ja ? "返礼の発送を確認できません。" : "Shipment unconfirmed.";
            }
            int count = Population(r.adults, r.children, r.injured);
            if (choice == 0) { r.status = "Sheltered"; rescued = AddSaturated(rescued, count); }
            if (choice == 1) { r.status = "Rerouted"; rerouted = AddSaturated(rerouted, count); rescued = AddSaturated(rescued, count); }
            if (choice == 2) { r.status = "Returned"; returned = AddSaturated(returned, count); rescued = AddSaturated(rescued, count); }
            int gain = 0;
            if (choice == 0 && RimWorld17ExchangeWorld11.Current.Record(Exchange11.Asylum, r.culture, "convoy-" + Convoys.IndexOf(r)) == null) gain = 10;
            History.Add(r.city + " | " + r.status + " | " + count + " | +" + gain);
            while (History.Count > 25) History.RemoveAt(0);
            return ja ? "対応しました。" : "Convoy resolved.";
        }
        private static bool HasFriendlyCity()
        {
            if (Find.WorldObjects == null || Faction.OfPlayer == null) return false;
            foreach (WorldObject obj in Find.WorldObjects.AllWorldObjects)
            {
                Settlement s = obj as Settlement;
                if (s != null && s.Faction != null && !s.Faction.IsPlayer && !s.Faction.HostileTo(Faction.OfPlayer) && s.Faction.GoodwillWith(Faction.OfPlayer) >= 0) return true;
            }
            return false;
        }
        private static bool ConsumeFood(Map map)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail("Pemmican");
            return RimWorld17LiveCampaignController.CanIssue(1) && HomePayment.On(map).Pay(def, 15);
        }
    }

    public sealed class RimWorld17RefugeeAndAsylumCenterWindow : Window
    {
        private int tab;
        private Vector2 scroll;
        private string feedback = "";
        public override Vector2 InitialSize { get { return WindowUi.Size(1060f, 680f); } }
        public RimWorld17RefugeeAndAsylumCenterWindow() { doCloseX = true; doCloseButton = true; absorbInputAroundWindow = true; }
        private Vector2 viewportScroll;

        private HomePayment paymentHome;
        public override void DoWindowContents(Rect rect)
        {
            if (paymentHome == null) paymentHome = HomePayment.Capture();
            using (paymentHome.Bind())
                WindowUi.Draw(rect, ref viewportScroll, 777f, 340f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect rect)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17RefugeeAndAsylumCenterController c = RimWorld17RefugeeAndAsylumCenterController.Current;
            try
            {
                if (c == null) { WindowUi.Label(rect, ja ? "世界がありません。" : "No world available."); return; }
                if (WindowUi.ButtonText(new Rect(0, 0, 250, 32), ja ? "避難船団" : "Refugee convoys")) { tab = 0; scroll = Vector2.zero; }
                if (WindowUi.ButtonText(new Rect(255, 0, 250, 32), ja ? "支援履歴" : "Relief history")) { tab = 1; scroll = Vector2.zero; }
                WindowUi.Label(new Rect(0, 38, rect.width, 28), feedback);
                if (Verse.Prefs.DevMode && tab == 0 && WindowUi.ButtonText(new Rect(0, 70, 300, 30), ja ? "新規避難船団を受信" : "Receive refugee convoy"))
                    feedback = c.TryReceiveConvoy() ? (ja ? "避難船団を受信しました。" : "Convoy received.") :
                        (ja ? "本拠地と進行中のキャンペーンが必要です。未決船団がある間や受付済みの日は受信できません。" :
                        "Requires an active campaign and a home map. Resolve pending convoys first. One per day.");
                float choice = (rect.width - 30f) / 3f;
                Rect outer = new Rect(0, 110, rect.width, rect.height - 155);
                float height = tab == 0 ? Math.Max(outer.height, c.Convoys.Count * 105f) : Math.Max(outer.height, 50f + c.History.Count * 28f);
                WindowUi.BeginScrollView(outer, ref scroll, new Rect(0, 0, outer.width - 20, height));
                try
                {
                    if (tab == 0)
                    {
                        float y = 0;
                        foreach (RefugeeConvoyRecord r in c.Convoys)
                        {
                            if (r == null) continue;
                            string state = r.status;
                            if (ja) { if (state == "Arriving") state = "到着中"; else if (state == "Sheltered") state = "庇護中"; else if (state == "Rerouted") state = "転送済み"; else if (state == "Returned") state = "帰還済み"; }
                            WindowUi.Label(new Rect(0, y, outer.width - 20, 28), CanonicalCultureNames.Get(r.culture, ja) + " / " + r.city + " | " + (ja ? "一般 / 子供 / 負傷者: " : "Adults / children / injured: ") + r.adults + " / " + r.children + " / " + r.injured + " | " + state);
                            if (r.status == "Arriving")
                            {
                                if (WindowUi.ButtonText(new Rect(0f * (choice + 5f), y + 30, choice, 30), ja ? "一時庇護（保存食15、友好+" + 10 + "）" : "Shelter (15 pemmican, +" + 10 + ")")) feedback = c.Resolve(r, 0);
                                if (WindowUi.ButtonText(new Rect(1f * (choice + 5f), y + 30, choice, 30), "友好都市を紹介する")) feedback = c.Resolve(r, 1);
                                if (WindowUi.ButtonText(new Rect(2f * (choice + 5f), y + 30, choice, 30), "帰還を見送る")) feedback = c.Resolve(r, 2);
                            }
                            y += 105;
                        }
                    }
                    else
                    {
                        WindowUi.Label(new Rect(0, 0, outer.width - 20, 30), (ja ? "累計救済 / 転送 / 帰還: " : "People aided / rerouted / returned: ") + c.Rescued + " / " + c.Rerouted + " / " + c.Returned);
                        float y = 40; for (int i = c.History.Count - 1; i >= 0; i--) { WindowUi.Label(new Rect(0, y, outer.width - 20, 28), c.History[i]); y += 28; }
                    }
                }
                finally { Widgets.EndScrollView(); }
            }
            finally { GUI.color = Color.white; Text.Font = GameFont.Small; }
        }
    }
}
