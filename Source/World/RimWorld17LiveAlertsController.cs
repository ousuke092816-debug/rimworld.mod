using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using Verse;

namespace Inheritance.World
{
    // Clickable right-sidebar RimWorld Alerts for live Inheritance Sphere gameplay events.
    // Every alert caches its state for 60 ticks and guards all accesses with try/catch so it never spams errors.

    public sealed class RimWorld17Alert_CityUnderSiege : Alert
    {
        private int lastCheckTick = -999;
        private int cachedCount;
        private string cachedSummary = "";

        public RimWorld17Alert_CityUnderSiege()
        {
            defaultPriority = AlertPriority.High;
        }

        private void RefreshIfNeeded()
        {
            int tick = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            if (tick - lastCheckTick >= 0 && tick - lastCheckTick < 60) return;
            lastCheckTick = tick;
            cachedCount = 0;
            cachedSummary = "";
            try
            {
                RimWorld17CityDefenseAndLiberationController ctrl = RimWorld17CityDefenseAndLiberationController.Current;
                if (ctrl == null || ctrl.ActiveSieges == null || ctrl.ActiveSieges.Count == 0) return;
                cachedCount = ctrl.ActiveSieges.Count;
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                var parts = new List<string>();
                for (int i = 0; i < ctrl.ActiveSieges.Count; i++)
                {
                    ActiveCitySiegeAlert s = ctrl.ActiveSieges[i];
                    if (s == null) continue;
                    string cname = String.IsNullOrEmpty(s.cityDisplayName) ? s.cityId : s.cityDisplayName;
                    parts.Add(cname + (ja ? ("（脅威度" + s.severity + "）") : (" (severity " + s.severity + ")")));
                }
                cachedSummary = String.Join("\n", parts.ToArray());
            }
            catch { cachedCount = 0; }
        }

        public override AlertReport GetReport()
        {
            try
            {
                RefreshIfNeeded();
                return cachedCount > 0 ? AlertReport.Active : AlertReport.Inactive;
            }
            catch { return AlertReport.Inactive; }
        }

        public override string GetLabel()
        {
            RefreshIfNeeded();
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            return ja
                ? ("継承圏：都市包囲警報（" + cachedCount + "件）")
                : ("Inheritance: City Siege (" + cachedCount + ")");
        }

        public override TaggedString GetExplanation()
        {
            RefreshIfNeeded();
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            return ja
                ? ("還元群に包囲されている六国家都市があります。\nクリックして『都市防衛・救援作戦』画面を開き、スチール空輸や救援資金で解放してください。\n\n" + cachedSummary)
                : ("Six-Nation cities are besieged by the Reduction Swarm.\nClick to open City Defense & Relief and send aid.\n\n" + cachedSummary);
        }

        protected override void OnClick()
        {
            try { Find.WindowStack.Add(new RimWorld17CityDefenseWindow()); }
            catch (Exception ex) { Log.Warning("[Inheritance.World] CityUnderSiege alert click warning: " + ex.Message); }
        }
    }

    public sealed class RimWorld17Alert_ReadyCulturalQuest : Alert
    {
        private int lastCheckTick = -999;
        private int readyCount;

        public RimWorld17Alert_ReadyCulturalQuest()
        {
            defaultPriority = AlertPriority.Medium;
        }

        private void RefreshIfNeeded()
        {
            int tick = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            if (tick - lastCheckTick >= 0 && tick - lastCheckTick < 60) return;
            lastCheckTick = tick;
            readyCount = 0;
            try
            {
                RimWorld17CulturalQuestBoardController ctrl = RimWorld17CulturalQuestBoardController.Current;
                if (ctrl == null) return;
                readyCount = ctrl.CountDeliverableActiveQuests();
            }
            catch { readyCount = 0; }
        }

        public override AlertReport GetReport()
        {
            try
            {
                RefreshIfNeeded();
                return readyCount > 0 ? AlertReport.Active : AlertReport.Inactive;
            }
            catch { return AlertReport.Inactive; }
        }

        public override string GetLabel()
        {
            RefreshIfNeeded();
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            return ja
                ? ("継承圏：文化依頼 納品可能（" + readyCount + "件）")
                : ("Inheritance: Quest Ready (" + readyCount + ")");
        }

        public override TaggedString GetExplanation()
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            return ja
                ? "受注中の文化依頼に必要な物資が本拠地に揃っています。\nクリックして『文化依頼ボード』を開き、納品して報酬と友好度を受け取りましょう。"
                : "Your home colony has enough supplies to deliver an active cultural quest.\nClick to open the Cultural Quest Board and claim your reward.";
        }

        protected override void OnClick()
        {
            try { Find.WindowStack.Add(new RimWorld17CulturalQuestBoardWindow()); }
            catch (Exception ex) { Log.Warning("[Inheritance.World] ReadyCulturalQuest alert click warning: " + ex.Message); }
        }
    }

    public sealed class RimWorld17Alert_TreatyDividendReady : Alert
    {
        private int lastCheckTick = -999;
        private bool isReady;

        public RimWorld17Alert_TreatyDividendReady()
        {
            defaultPriority = AlertPriority.Medium;
        }

        private void RefreshIfNeeded()
        {
            int tick = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            if (tick - lastCheckTick >= 0 && tick - lastCheckTick < 60) return;
            lastCheckTick = tick;
            isReady = false;
            try
            {
                RimWorld17SixNationTreatyController ctrl = RimWorld17SixNationTreatyController.Current;
                if (ctrl != null && ctrl.IsDividendReady) isReady = true;
            }
            catch { isReady = false; }
        }

        public override AlertReport GetReport()
        {
            try
            {
                RefreshIfNeeded();
                return isReady ? AlertReport.Active : AlertReport.Inactive;
            }
            catch { return AlertReport.Inactive; }
        }

        public override string GetLabel()
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            return ja ? "継承圏：通商条約の配当受領可" : "Inheritance: Treaty Dividend Ready";
        }

        public override TaggedString GetExplanation()
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            return ja
                ? "締結済みの通商条約から定期配当便（シルバーと各国特産品）を受け取れます。\nクリックして『六国家条約＆合同評議会』画面を開いてください。"
                : "Your signed Trade Compacts have a dividend shipment ready.\nClick to open Six-Nation Treaties & Grand Council to claim it.";
        }

        protected override void OnClick()
        {
            try { Find.WindowStack.Add(new RimWorld17SixNationTreatyWindow()); }
            catch (Exception ex) { Log.Warning("[Inheritance.World] TreatyDividendReady alert click warning: " + ex.Message); }
        }
    }
}
