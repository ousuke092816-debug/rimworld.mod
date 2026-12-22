using System;
using System.Collections.Generic;
using System.Globalization;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    internal sealed partial class Delivery11 : IExposable
    {
        public Delivery11() { }
        public void ExposeData()
        {
            Scribe_Values.Look(ref Id, "id");
            Scribe_Values.Look(ref Player, "player");
            Scribe_Values.Look(ref Target, "target");
            Scribe_Values.Look(ref Rival, "rival");
            Scribe_Values.Look(ref Kind, "kind", Exchange11.None);
            Scribe_Values.Look(ref Due, "due", -1L);
            Scribe_Values.Look(ref PenaltyApplied, "loss");
        }
    }

    public sealed partial class RimWorld17ExchangeWorld11 : WorldComponent, IDiplomacyPort11
    {
        private List<Delivery11> pending = new List<Delivery11>();
        private HashSet<string> spent = new HashSet<string>();
        private List<string> concessions = new List<string>();
        private long sequence;
        private RimWorld17ReciprocalDiplomacyService service;
        private HomePayment account;
        private int retryAt;
        public RimWorld17ExchangeWorld11(RimWorld.Planet.World world) : base(world) { }

        internal static RimWorld17ExchangeWorld11 Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17ExchangeWorld11>(); }
        }

        internal static InheritanceCampaignFacade Campaign
        {
            get
            {
                var h = RimWorld17LiveCampaignController.CurrentRuntimeHost;
                return h == null || !h.IsEnabled ? null : h.Campaign;
            }
        }

        private RimWorld17ReciprocalDiplomacyService Service
        {
            get
            {
                if (service == null) service = new RimWorld17ReciprocalDiplomacyService(this, pending, spent);
                return service;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref opened, "inh11CurrentVisit");
            Scribe_Values.Look(ref openedCity, "inh11CurrentCity");
            Scribe_Values.Look(ref visitSerial, "inh11VisitSerial");
            Scribe_Collections.Look(ref preparations, "inh11Prepare", LookMode.Deep);
            if (preparations == null) preparations = new List<Preparation11>();
            Scribe_Values.Look(ref sequence, "inh11DeliverySerial");
            Scribe_Collections.Look(ref pending, "inh11Pending", LookMode.Deep);
            Scribe_Collections.Look(ref spent, "inh11Receipts", LookMode.Value);
            Scribe_Collections.Look(ref concessions, "inh11Terms", LookMode.Value);
            Scribe_Values.Look(ref visit, "inh11Arrival");
            Scribe_Values.Look(ref stayUntil, "inh11StayUntil");
            if (pending == null) pending = new List<Delivery11>();
            if (spent == null) spent = new HashSet<string>();
            if (concessions == null) concessions = new List<string>();
            service = null;
        }

        bool IDiplomacyPort11.CanChange(string target, int amount)
        {
            try
            {
                var w = Campaign.World;
                int value;
                if (Independent)
                {
                    Faction f = NationalFaction(target);
                    if (f == null || f.IsPlayer) return false;
                    value = f.GoodwillWith(Faction.OfPlayer);
                }
                else value = w.GetRelation(PaymentBook707.Player(), target).Goodwill;
                return !w.IsFaulted && (amount > 0 ? value < 100 : value + amount >= -100);
            }
            catch (Exception) { return false; }
        }

        bool IDiplomacyPort11.Enemies(string a, string b)
        {
            return Campaign.World.GetRelation(a, b).Stance == DiplomacyStance.Hostile;
        }

        int IDiplomacyPort11.Available(string item)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(item);
            return def == null || account == null ? 0 : account.Count(def);
        }

        bool IDiplomacyPort11.Pay(string item, int count)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(item);
            return def != null && account != null && account.Pay(def, count);
        }

        bool IDiplomacyPort11.ChangeOnce(string id, string nation, int amount)
        {
            var c = Campaign;
            string player = PaymentBook707.Player();
            string cause = "inh11-" + id;
            if (player == Settler)
            {
                if (spent.Contains(cause)) return true;
                var faction = NationalFaction(nation);
                if (faction == null || faction.IsPlayer) return false;
                int value = faction.GoodwillWith(Faction.OfPlayer);
                if (amount < 0 && value + amount < -100) return false;
                if (value < 100 || amount < 0)
                {
                    faction.TryAffectGoodwillWith(Faction.OfPlayer, amount, false, false, null, null);
                    int difference = faction.GoodwillWith(Faction.OfPlayer) - value;
                    if (amount < 0 ? difference > amount : difference <= 0) return false;
                }
                spent.Add(cause);
                return true;
            }
            foreach (var op in c.World.DiplomacyJournal)
                if (op.Cause == cause)
                    return ((op.NationA == nation && op.NationB == player) || (op.NationB == nation && op.NationA == player))
                        && op.NewGoodwill == Math.Max(-100, Math.Min(100, op.OldGoodwill + amount));
            var old = c.World.GetRelation(player, nation);
            if (amount < 0 && old.Goodwill + amount < -100) return false;
            int next = old.Goodwill + amount;
            bool truce = old.Stance == DiplomacyStance.Truce && c.CurrentTick < old.TruceUntilTick;
            var stance = truce ? DiplomacyStance.Truce : old.Stance == DiplomacyStance.Hostile ? DiplomacyStance.Hostile :
                next >= 75 ? DiplomacyStance.Allied : next >= 20 ? DiplomacyStance.NonAggression :
                next >= -20 ? DiplomacyStance.Neutral : DiplomacyStance.Tense;
            c.World.ChangeDiplomacy(cause, player, nation, stance, amount, truce ? old.TruceUntilTick - c.CurrentTick : 0L, c.CurrentTick);
            if (c.World.GetRelation(player, nation).LastCause != cause) return false;
            try
            {
                var def = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_" + Nations11.Pascal(Nations11.Index(nation)));
                var f = def == null ? null : Find.FactionManager.FirstFactionOfDef(def);
                if (f != null && !f.IsPlayer) f.TryAffectGoodwillWith(Faction.OfPlayer, amount, false, false, null, null);
            }
            catch (Exception ex) { Log.Warning("[INH11] " + ex.Message); }
            return true;
        }

        internal static int Surcharge(string nation)
        {
            var w = Current;
            return w == null ? 0 : (w.concessions.Contains("Tariff/" + nation) ? 10 : 0) +
                (w.concessions.Contains("Passage/" + nation) ? 5 : 0);
        }

        internal static void Menu(string nation)
        {
            var instance = Current;
            if (instance == null || Campaign == null || Nations11.Index(nation) < 0) return;
            var options = new List<FloatMenuOption>();
            var home = HomePayment.Capture();
            for (int n = 1; n <= (int)Exchange11.Rival; n++)
            {
                Exchange11 kind = (Exchange11)n;
                if (kind == Exchange11.Rival)
                {
                    foreach (string other in Nations11.Keys)
                        if (other != nation && other != PaymentBook707.Player() && ((IDiplomacyPort11)instance).Enemies(nation, other))
                            instance.Option(options, home, nation, kind, other);
                }
                else instance.Option(options, home, nation, kind, null);
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void Option(List<FloatMenuOption> options, HomePayment home, string nation, Exchange11 kind, string rival)
        {
            var q = RimWorld17ReciprocalDiplomacyService.Quote(kind, nation);
            string name = q.Label;
            var def = DefDatabase<ThingDef>.GetNamedSilentFail(q.Item);
            if (kind == Exchange11.Specialty && def != null) name = def.label;
            if (rival != null) name = Nations11.Names[Nations11.Index(rival)] + "との関係が6悪化（シルバー）";
            if (kind == Exchange11.Tariff) name += "・以後の特注価格に10％加算";
            if (kind == Exchange11.Passage) name += "・以後の特注価格に通行料5％加算";
            string label = name + " × " + q.Count + "　友好度 +" + q.Gain + "（" + q.Delay / 2500 + "時間後）";
            options.Add(new FloatMenuOption(label, delegate
            {
                string error = Submit(home, nation, kind, rival);
                Messages.Message(error == null ? "発送しました。到着後に友好度が変わります。" : error,
                    error == null ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput, false);
            }));
        }

        private string Submit(HomePayment home, string target, Exchange11 kind, string rival)
        {
            if (Current != this || Campaign == null || Scribe.mode != LoadSaveMode.Inactive || home == null || home.Home == null ||
                sequence == Int64.MaxValue || account != null) return "支払元の本拠地を確認してください。";
            if (concessions.Contains(kind + "/" + target)) return "すでに譲歩済みです。";
            foreach (Delivery11 row in pending)
                if (row != null && row.Target == target) return "先の発送が届くまでお待ちください。";
            account = home;
            try
            {
                return Service.Send(PaymentBook707.Player(), target, kind, rival, Find.TickManager.TicksGame, ++sequence);
            }
            finally { account = null; }
        }

        // Called only from the transaction owner after a successful handover, never from the UI.
        internal string Record(Exchange11 kind, string nation, string receipt)
        {
            if (Current != this || Campaign == null || Scribe.mode != LoadSaveMode.Inactive) return "外交記録を確認できません。";
            return Service.Completed(PaymentBook707.Player(), nation, kind, receipt, Find.TickManager.TicksGame);
        }

        public override void WorldComponentTick()
        {
            int now = Find.TickManager.TicksGame;
            if (now % 250 != 0 || Campaign == null || Scribe.mode != LoadSaveMode.Inactive) return;
            Rest(now);
            if (now > 0 && now % 300000 == 0 && RimWorld17RefugeeAndAsylumCenterController.Current != null)
                RimWorld17RefugeeAndAsylumCenterController.Current.TryReceiveConvoy();
            if (pending.Count == 0 || now < retryAt) return;
            try
            {
                for (int i = 0, remaining = pending.Count; remaining > 0 && i < pending.Count; remaining--)
                {
                    var row = pending[i];
                    if (row.Due > now || !Service.Deliver(row, PaymentBook707.Player(), now)) { i++; continue; }
                    // Only monotonic paid shipment IDs can retire. Preserve event receipts and unfinished deliveries.
                    long serial;
                    if (row.Id.StartsWith("shipment-", StringComparison.Ordinal) &&
                        Int64.TryParse(row.Id.Substring(9), out serial) && serial > 0 && serial <= sequence && row.Id == "shipment-" + serial)
                    {
                        spent.Remove(row.Id);
                        spent.Remove("inh11-" + row.Id + "-gain");
                        spent.Remove("inh11-" + row.Id + "-loss");
                    }
                    if (row.Kind == Exchange11.Tariff || row.Kind == Exchange11.Passage)
                        concessions.Add(row.Kind + "/" + row.Target);
                    Messages.Message(Nations11.Names[Nations11.Index(row.Target)] + "との外交手続きが完了しました。", MessageTypeDefOf.PositiveEvent, false);
                    RimWorld17LiveCampaignController.Current.RefreshTerritoryOverlay();
                }
            }
            catch (Exception ex)
            {
                retryAt = now + 60000;
                Log.Warning("[INH11] " + ex.Message);
            }
        }
    }
}

