using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    // Live RimWorld 1.7 Six-Nation Cultural Trade Caravan & Allied Military Aid controller.
    // Dispatches REAL native RimWorld TraderCaravanArrival (using each nation's anime-species Faction
    // + cultural TraderKindDef) and REAL RaidFriendly allied reinforcements to the player's home map!
    public sealed class RimWorld17CultureCaravanVisitorController : WorldComponent
    {
        private static readonly string[] CultureKeys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] PascalNames = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

        private const int CaravanCooldownTicks = 240000; // 4 days
        private const int AidCooldownTicks = 300000;     // 5 days

        private int lastCaravanTick = -240000;
        private int lastAidTick = -300000;

        public int CaravansSummonedCount { get; private set; }
        public int AlliedAidCalledCount { get; private set; }
        public string LastCaravanCulture { get; private set; }
        public string LastAidCulture { get; private set; }

        public RimWorld17CultureCaravanVisitorController(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17CultureCaravanVisitorController Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17CultureCaravanVisitorController>(); }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lastCaravanTick, "inhCaravanLastTick", -240000);
            Scribe_Values.Look(ref lastAidTick, "inhAlliedAidLastTick", -300000);
            int cCnt = CaravansSummonedCount, aCnt = AlliedAidCalledCount;
            string cLast = LastCaravanCulture, aLast = LastAidCulture;
            Scribe_Values.Look(ref cCnt, "inhCaravansSummonedCount", 0);
            Scribe_Values.Look(ref aCnt, "inhAlliedAidCalledCount", 0);
            Scribe_Values.Look(ref cLast, "inhLastCaravanCulture", null);
            Scribe_Values.Look(ref aLast, "inhLastAidCulture", null);
            CaravansSummonedCount = cCnt;
            AlliedAidCalledCount = aCnt;
            LastCaravanCulture = cLast;
            LastAidCulture = aLast;
        }

        public string RequestCulturalTradeCaravan(string cultureKey)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            Map home = Find.AnyPlayerHomeMap;
            if (home == null)
                return ja ? "招致先のプレイヤー拠点マップが存在しません。" : "No player home map available.";

            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            if (now - lastCaravanTick < CaravanCooldownTicks)
            {
                float rem = (CaravanCooldownTicks - (now - lastCaravanTick)) / 60000f;
                return ja
                    ? ("次の文化商隊招致まであと約 " + rem.ToString("0.0", CultureInfo.InvariantCulture) + " 日お待ちください。")
                    : ("Next cultural trade caravan request ready in ~" + rem.ToString("0.0", CultureInfo.InvariantCulture) + " days.");
            }

            string ck = NormalizeCulture(cultureKey);
            string pascal = ToPascal(ck);
            string cName = CanonicalCultureNames.Get(ck, ja);

            Faction faction = FindCultureFaction(pascal);
            if (faction == null)
                return ja ? (cName + " の勢力が見つかりません。先にキャンペーンを開始してください。") : (cName + " faction not found. Activate campaign first.");
            if (faction.HostileTo(Faction.OfPlayer))
                return ja ? (cName + " とは敵対中のため商隊を招致できません。") : ("Cannot invite a caravan from hostile nation " + cName + ".");

            TraderKindDef tk = DefDatabase<TraderKindDef>.GetNamedSilentFail("INH_Trader_" + pascal + "_Caravan");
            if (tk == null || tk.orbital)
                return ja ? "文化商隊の定義が見つかりません。" : "Cultural caravan definition unavailable.";

            IncidentDef incDef = DefDatabase<IncidentDef>.GetNamedSilentFail("TraderCaravanArrival");
            if (incDef == null || incDef.Worker == null)
                return ja ? "キャラバン到着イベント定義が見つかりません。" : "TraderCaravanArrival incident def unavailable.";

            string pending11 = RimWorld17ExchangeWorld11.Prepare("trade-caravan/" + ck, 12); if (pending11 != null) return pending11;
            try
            {
                IncidentParms parms = StorytellerUtility.DefaultParmsNow(incDef.category, home);
                parms.target = home;
                parms.faction = faction;
                parms.traderKind = tk;
                parms.forced = true;

                bool ok = incDef.Worker.TryExecute(parms);
                if (!ok)
                    return ja ? (cName + " の商隊はいま出発できません（天候・地形条件）。") : (cName + " caravan could not arrive right now.");

                lastCaravanTick = now;
                CaravansSummonedCount++;
                LastCaravanCulture = ck;
                Log.Message("[Inheritance-World] Cultural trade caravan arrived from " + ck + " (traderKind=" + (tk == null ? "default" : tk.defName) + ")");
                return ja
                    ? (cName + "の商隊がまもなく到着します。")
                    : ("Summoned a " + cName + " cultural trade caravan! Traders are arriving at your map edge.");
            }
            catch (Exception ex)
            {
                Log.Warning("[Inheritance-World] Cultural trade caravan request failed: " + ex.Message);
                return ja ? "商隊を招くことができませんでした。" : "Trade caravan request failed.";
            }
        }

        public string RequestAlliedMilitaryAid(string cultureKey, bool bypassGoodwillForTesting)
        {
            if (bypassGoodwillForTesting && !Verse.Prefs.DevMode) return "開発者モード専用です。";
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            Map home = Find.AnyPlayerHomeMap;
            if (home == null)
                return ja ? "援軍の派遣先プレイヤー拠点がありません。" : "No player home map available.";

            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            if (now - lastAidTick < AidCooldownTicks)
            {
                float rem = (AidCooldownTicks - (now - lastAidTick)) / 60000f;
                return ja
                    ? ("次の同盟援軍要請まであと約 " + rem.ToString("0.0", CultureInfo.InvariantCulture) + " 日必要です。")
                    : ("Next allied military aid available in ~" + rem.ToString("0.0", CultureInfo.InvariantCulture) + " days.");
            }

            string ck = NormalizeCulture(cultureKey);
            string pascal = ToPascal(ck);
            string cName = CanonicalCultureNames.Get(ck, ja);

            Faction faction = FindCultureFaction(pascal);
            if (faction == null)
                return ja ? (cName + " の勢力が見つかりません。") : (cName + " faction not found.");
            if (faction.HostileTo(Faction.OfPlayer))
                return ja ? (cName + " とは敵対中のため援軍を要請できません。") : ("Cannot call aid from hostile nation " + cName + ".");

            if (!bypassGoodwillForTesting && !RimWorld17TerritoryGovernanceAndIndependenceController.Covered(ck))
            {
                RimWorld17TechExchangeController tc = RimWorld17TechExchangeController.Current;
                int gw = tc != null ? tc.GetCultureGoodwill(ck) : 0;
                if (gw < 50 && faction.PlayerGoodwill < 50)
                {
                    return ja
                        ? ("同盟援軍の要請には " + cName + " との友好度 50 以上が必要です（現在 " + Math.Max(gw, faction.PlayerGoodwill) + "）。")
                        : ("Allied military aid requires goodwill >= 50 with " + cName + " (current: " + Math.Max(gw, faction.PlayerGoodwill) + ").");
                }
            }

            IncidentDef aidDef = DefDatabase<IncidentDef>.GetNamedSilentFail("RaidFriendly");
            if (aidDef == null || aidDef.Worker == null)
                return ja ? "同盟援軍イベント定義が見つかりません。" : "RaidFriendly incident def unavailable.";

            string pending11 = RimWorld17ExchangeWorld11.Prepare("aid/" + ck, 6); if (pending11 != null) return pending11;
            try
            {
                IncidentParms parms = StorytellerUtility.DefaultParmsNow(aidDef.category, home);
                parms.target = home;
                parms.faction = faction;
                parms.points = Math.Max(350f, parms.points);
                parms.forced = true;

                bool ok = aidDef.Worker.TryExecute(parms);
                if (!ok)
                    return ja ? (cName + " の援軍をただいま派遣できません。") : (cName + " reinforcements could not deploy right now.");

                lastAidTick = now;
                AlliedAidCalledCount++;
                LastAidCulture = ck;
                Log.Message("[Inheritance-World] Allied military reinforcements deployed from " + ck + " (points=" + parms.points + ")");
                return ja
                    ? (cName + " の同盟防衛援軍が出動しました！拠点防衛のため駆けつけています。")
                    : (cName + " allied reinforcements have deployed to defend your colony!");
            }
            catch (Exception ex)
            {
                Log.Warning("[Inheritance-World] Allied military aid failed: " + ex.Message);
                return ja ? "援軍を呼べませんでした。" : "Allied aid request failed.";
            }
        }

        private static Faction FindCultureFaction(string pascal)
        {
            FactionDef fd = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_" + pascal);
            return fd == null || Find.FactionManager == null ? null : Find.FactionManager.FirstFactionOfDef(fd);
        }

        private static string NormalizeCulture(string c)
        {
            if (!String.IsNullOrEmpty(c))
            {
                string l = c.Trim().ToLowerInvariant();
                if (Array.IndexOf(CultureKeys, l) >= 0) return l;
            }
            return "starmound";
        }

        private static string ToPascal(string c)
        {
            int i = Array.IndexOf(CultureKeys, c);
            return i >= 0 ? PascalNames[i] : "Starmound";
        }
    }
}
