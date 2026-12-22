using System;
using System.Collections.Generic;
using System.Globalization;
using Inheritance.Core;
using RimWorld;
using Verse;

namespace Inheritance.World
{
    public sealed partial class RimWorld17LiveCampaignController
    {
        private const int TributeCost = 100;
        private bool payingTribute;
        private int refundMapId = -1;
        private List<Thing> tributeRefund = new List<Thing>();

        private void ExposeTributeRefund()
        {
            Scribe_Values.Look(ref refundMapId, "INH_Tribute_RefundMap", -1);
            Scribe_Collections.Look(ref tributeRefund, "INH_Tribute_Refund", LookMode.Deep);
            if (tributeRefund == null) tributeRefund = new List<Thing>();
        }

        private sealed class TributeLine
        {
            internal Thing Source;
            internal int Count, Before;
            internal IntVec3 Cell;
            internal string Id;
        }

        private sealed class TributeQuote
        {
            internal InheritanceCampaignFacade Campaign;
            internal string City, Nation, Cause;
            internal Map Home;
            internal int MapId;
            internal long Tick;
            internal bool Used;
            internal readonly List<TributeLine> Lines = new List<TributeLine>();
        }

        private static bool HomeAvailable(Map home, int id)
        {
            return id >= 0 && home != null && home.uniqueID == id && Find.Maps != null && Find.Maps.Contains(home) &&
                home.IsPlayerHome && home.listerThings != null && home.reservationManager != null &&
                home.physicalInteractionReservationManager != null && Faction.OfPlayer != null;
        }

        private static bool Unclaimed(Thing t, Map home)
        {
            CoreWorldComponent core = Find.World == null ? null : Find.World.GetComponent<CoreWorldComponent>();
            string id = t.GetUniqueLoadID();
            if (core == null || !core.IsReady || core.SupplyTransfers == null || String.IsNullOrEmpty(id) ||
                core.SupplyTransfers.HasActiveForNative(id) || core.SupplyTransfers.HasActiveForFood(id) ||
                home.physicalInteractionReservationManager.IsReserved(t)) return false;
            foreach (var r in home.reservationManager.ReservationsReadOnly)
                if (r.Target.Thing == t) return false;
            Func<string, bool> free = RimWorld17CrossModBridgeHub.TributeStockFree;
            if (free == null) return !ModsConfig.IsActive("inheritance.colony");
            return free(id);
        }

        private static bool FreeSilver(Thing t, Map home)
        {
            return t != null && !t.Destroyed && t.Spawned && t.Map == home && ThingDefOf.Silver != null &&
                t.def == ThingDefOf.Silver && t.stackCount > 0 && (t.Faction == null || t.Faction == Faction.OfPlayer) &&
                !t.IsForbidden(Faction.OfPlayer) && Unclaimed(t, home);
        }

        private static bool CanTake(TributeQuote q, TributeLine line)
        {
            return HomeAvailable(q.Home, q.MapId) && FreeSilver(line.Source, q.Home) &&
                line.Id == line.Source.GetUniqueLoadID() && line.Count > 0 && line.Before >= line.Count &&
                line.Source.Position == line.Cell && line.Source.stackCount == line.Before;
        }

        private static bool PlanSilver(TributeQuote q)
        {
            if (!HomeAvailable(q.Home, q.MapId) || ThingDefOf.Silver == null) return false;
            int left = TributeCost;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Thing t in q.Home.listerThings.ThingsOfDef(ThingDefOf.Silver))
            {
                if (!FreeSilver(t, q.Home)) continue;
                string id = t.GetUniqueLoadID();
                if (String.IsNullOrEmpty(id) || !seen.Add(id)) continue;
                int take = Math.Min(left, t.stackCount);
                q.Lines.Add(new TributeLine { Source = t, Count = take, Id = id, Before = t.stackCount, Cell = t.Position });
                left -= take;
                if (left == 0) return true;
            }
            return false;
        }

        // The journal pair is durable. A quote never obtains a replacement ID on replay.
        private static long TributeSequence(string cause, long maximum)
        {
            if (String.IsNullOrEmpty(cause)) return maximum;
            if (cause.StartsWith("envoy-dip:", StringComparison.Ordinal)) cause = cause.Substring(10);
            if (!cause.StartsWith("ui-tribute-", StringComparison.Ordinal)) return maximum;
            if (cause.EndsWith("-enter", StringComparison.Ordinal)) cause = cause.Substring(0, cause.Length - 6);
            long n;
            if (Int64.TryParse(cause.Substring(cause.LastIndexOf('-') + 1), NumberStyles.None,
                CultureInfo.InvariantCulture, out n)) return Math.Max(maximum, n);
            return maximum;
        }

        private static string NewTributeCause(InheritanceCampaignFacade campaign)
        {
            long n = 0;
            foreach (VisitOperation v in campaign.Visits.Journal) n = TributeSequence(v.Cause, n);
            foreach (WorldGrowthOperation op in campaign.World.Journal) n = TributeSequence(op.Cause, n);
            if (n == Int64.MaxValue) return null;
            return "ui-tribute-" + campaign.CurrentTick.ToString(CultureInfo.InvariantCulture) +
                "-" + (n + 1).ToString(CultureInfo.InvariantCulture);
        }

        private static bool Booked(TributeQuote q)
        {
            foreach (VisitOperation v in q.Campaign.Visits.Journal)
                if (v.Cause == q.Cause || v.Cause == q.Cause + "-enter") return true;
            foreach (WorldGrowthOperation op in q.Campaign.World.Journal)
                if (op.Cause == "envoy-dip:" + q.Cause) return true;
            return false;
        }

        private static bool MarketOpen(TributeQuote q, out string session)
        {
            session = null;
            InheritanceCampaignFacade c = q.Campaign;
            if (RimWorld17TerritoryGovernanceAndIndependenceController.Active) return false;
            string player = GetPlayerNationId(c);
            DistrictAccessReport a = c.Visits.EvaluateAccess(c.World, player, q.City, q.Tick);
            if (!a.EntryAllowed || a.HostNationId == player || !a.AccessibleDistricts.Contains(CityDistrictKind.MarketSquare) ||
                (q.Nation != null && q.Nation != a.HostNationId)) return false;
            q.Nation = a.HostNationId;
            VisitOperation active = null;
            foreach (VisitOperation v in c.Visits.Journal)
            {
                if (v.Kind == "enter" && v.A == "player-envoy-" + q.City) active = v;
                if (active != null && (v.Kind == "depart" || v.Kind == "expel") && v.A == active.Id) active = null;
            }
            if (active == null) return Prefs.DevMode;
            if (!Prefs.DevMode && !RimWorld17ExchangeWorld11.OnSite(q.Nation)) return false;
            if (active.B != player || active.C != q.Nation || active.D != q.City) return false;
            session = active.Id;
            return true;
        }

        private bool ReturnTribute(TributeQuote q)
        {
            if (tributeRefund.Count == 0) return true;
            foreach (Map map in Find.Maps)
            {
                if (!HomeAvailable(map, refundMapId)) continue;
                for (int i = tributeRefund.Count - 1; i >= 0; i--)
                {
                    Thing t = tributeRefund[i];
                    IntVec3 cell = q == null ? map.Center : q.Lines[i].Cell;
                    try
                    {
                        if (t == null || t.Destroyed || t.Spawned || t.holdingOwner != null ||
                            GenPlace.TryPlaceThing(t, cell, map, ThingPlaceMode.Near)) tributeRefund.RemoveAt(i);
                    }
                    catch (Exception ex)
                    {
                        if (t != null && (t.Destroyed || t.Spawned || t.holdingOwner != null)) tributeRefund.RemoveAt(i);
                        Log.Warning("[Inheritance-World] Silver return interrupted " + ex.Message);
                    }
                }
                break;
            }
            if (tributeRefund.Count == 0) refundMapId = -1;
            return tributeRefund.Count == 0;
        }

        public void ConfirmTribute(string city, Action<string> report)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            string denied = ja ? "外国の市場と、本拠地の使用可能な銀100が必要です。" :
                "Requires a foreign market and 100 available silver on the home map.";
            try
            {
                RimWorld17InheritanceRuntimeHost host = CurrentRuntimeHost;
                if (payingTribute || Current != this || Scribe.mode != LoadSaveMode.Inactive || Find.WindowStack == null ||
                    host == null || !host.IsEnabled || host.Campaign == null)
                { report(denied); return; }
                if (!ReturnTribute(null))
                { report(ja ? "元の本拠地への銀の返却待ちです。" : "Silver awaits return to the original home."); return; }
                Map home = Find.CurrentMap;
                if (home == null || !home.IsPlayerHome) home = Find.AnyPlayerHomeMap;
                if (home == null) { report(denied); return; }
                TributeQuote q = new TributeQuote { Campaign = host.Campaign, City = city, Tick = host.Campaign.CurrentTick,
                    Home = home, MapId = home.uniqueID };
                string session;
                if (!MarketOpen(q, out session) || !PlanSilver(q)) { report(denied); return; }
                q.Cause = NewTributeCause(q.Campaign);
                if (q.Cause == null || Booked(q)) { report(denied); return; }
                string prompt = ja ? "本拠地 #{0} の銀100を {1} に貢物として納めますか？" :
                    "Pay 100 silver from home map #{0} as tribute to {1}?";
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(String.Format(prompt, q.MapId, q.City),
                    delegate { report(PayTribute(q, ja)); }));
            }
            catch (Exception ex) { report(denied + " " + ex.Message); }
        }

        private string PayTribute(TributeQuote q, bool ja)
        {
            string denied = ja ? "条件が変わったか、確認済みです。支払はありません。" :
                "Conditions changed or already confirmed. No new payment.";
            if (payingTribute || q.Used || tributeRefund.Count != 0) return denied;
            q.Used = true;
            payingTribute = true;
            bool paid = false;
            bool attempted = false;
            try
            {
                RimWorld17InheritanceRuntimeHost host = CurrentRuntimeHost;
                string session;
                if (Current != this || Scribe.mode != LoadSaveMode.Inactive || host == null || !host.IsEnabled ||
                    host.Campaign != q.Campaign || q.Campaign.CurrentTick != q.Tick || Booked(q) ||
                    !MarketOpen(q, out session)) return denied;
                foreach (TributeLine line in q.Lines)
                    if (!CanTake(q, line)) return denied;
                refundMapId = q.MapId;
                foreach (TributeLine line in q.Lines)
                {
                    if (!CanTake(q, line)) throw new InvalidOperationException("Silver unavailable");
                    if (line.Count == line.Before)
                    {
                        tributeRefund.Add(line.Source);
                        line.Source.DeSpawn();
                    }
                    else tributeRefund.Add(line.Source.SplitOff(line.Count));
                }
                int held = 0;
                for (int i = 0; i < q.Lines.Count; i++)
                {
                    TributeLine line = q.Lines[i];
                    Thing part = tributeRefund[i];
                    if (part == null || part.Spawned || part.Destroyed || part.holdingOwner != null ||
                        part.def != ThingDefOf.Silver || part.stackCount != line.Count || !Unclaimed(part, q.Home) ||
                        (line.Count < line.Before && (!FreeSilver(line.Source, q.Home) ||
                        line.Source.stackCount != line.Before - line.Count)))
                        throw new InvalidOperationException("Unexpected split");
                    held += part.stackCount;
                }
                if (held != TributeCost || Current != this || CurrentRuntimeHost != host || !host.IsEnabled ||
                    host.Campaign != q.Campaign || q.Campaign.CurrentTick != q.Tick || Scribe.mode != LoadSaveMode.Inactive ||
                    !HomeAvailable(q.Home, q.MapId) || Booked(q) ||
                    !MarketOpen(q, out session)) throw new InvalidOperationException("Tribute changed");
                InheritanceCampaignFacade c = q.Campaign;
                if (session == null)
                    session = c.Visits.EnterCity(c.World, q.Cause + "-enter", "player-envoy-" + q.City,
                        GetPlayerNationId(c), q.City, q.Tick).Id;
                attempted = true;
                c.Visits.ExecuteEnvoyAction(c.World, q.Cause, session, EnvoyActionKind.SubmitTribute,
                    CityDistrictKind.MarketSquare, null, TributeCost, q.Tick);
                paid = true;
            }
            catch (Exception ex)
            {
                if (attempted)
                    foreach (WorldGrowthOperation op in q.Campaign.World.Journal)
                        if (op.Cause == "envoy-dip:" + q.Cause) paid = true;
                Log.Warning("[Inheritance-World] Tribute " + q.Cause + " " + ex.Message);
            }
            finally
            {
                try
                {
                    if (paid)
                    {
                        List<Thing> spent = tributeRefund;
                        tributeRefund = new List<Thing>();
                        foreach (Thing t in spent)
                        {
                            try { t.Destroy(DestroyMode.Vanish); }
                            catch (Exception ex) { Log.Error("[Inheritance-World] Spent silver " + q.Cause + " " + ex.Message); }
                        }
                    }
                    else ReturnTribute(q);
                    if (tributeRefund.Count == 0) refundMapId = -1;
                }
                finally { payingTribute = false; }
            }
            if (tributeRefund.Count != 0)
                return ja ? "銀の返却待ちです。貢物を再度開いてください。" : "Silver held for return. Reopen tribute.";
            if (!paid) return denied;
            return ja ? "貢物として銀100を納めました。" : "Paid 100 silver as tribute.";
        }
    }
}
