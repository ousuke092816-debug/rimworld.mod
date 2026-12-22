using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Inheritance.Colony
{
    public sealed class RimWorld17MapComp_HospitalityDistrictTracker : MapComponent
    {
        private const int Interval = 2500;
        private const int Capacity = 10000;
        private string ledgerXml = "";
        private HospitalityDistrictVisitorLedgerModel ledger;

        public RimWorld17MapComp_HospitalityDistrictTracker(Map map) : base(map) { }

        public static HospitalityDistrictVisitorLedgerModel CreateLedger(int capacity, IEnumerable<string> dlcs, IEnumerable<HospitalityDistrictVisitor> visitors)
        {
            return new HospitalityDistrictVisitorLedgerModel(capacity, dlcs, visitors);
        }

        public static int CalculateSatisfaction(int comfort, int food, int welcome)
        {
            return new HospitalityDistrictVisitor("test", "unknown", "none", comfort, food, welcome, 0, 0).Satisfaction;
        }

        public HospitalityDistrictVisitorLedgerModel Ledger
        {
            get
            {
                if (ledger == null) ledger = CreateLedger(Capacity, new string[0], new HospitalityDistrictVisitor[0]);
                return ledger;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving) ledgerXml = Ledger.ToXml();
            Scribe_Values.Look(ref ledgerXml, "INH_HospMap_Ledger", "");
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                ledger = String.IsNullOrEmpty(ledgerXml) ? null : HospitalityDistrictVisitorLedgerModel.FromXml(ledgerXml);
            }
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();
            if (map == null || map.mapPawns == null || Find.TickManager == null || Find.TickManager.TicksGame % Interval != 0) return;
            IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
            if (pawns == null) return;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (!IsVisitor(pawn)) continue;
                Observe(pawn, null);
            }
        }

        private bool IsVisitor(Pawn pawn)
        {
            return Faction.OfPlayer != null && pawn != null && pawn.Spawned && pawn.Map == map && !pawn.Dead && pawn.RaceProps != null && pawn.RaceProps.Humanlike && pawn.Faction != null && pawn.Faction != Faction.OfPlayer && !pawn.HostileTo(Faction.OfPlayer) && !pawn.IsPrisoner;
        }

        // Call only after a real gift exchange has occurred; no item is created or consumed here.
        public bool RecordGift(Pawn visitor, string gift)
        {
            if (!IsVisitor(visitor)) return false;
            HospitalityDistrictVisitor.Text(gift, "gift");
            return Observe(visitor, gift);
        }

        private bool Observe(Pawn pawn, string gift)
        {
            string id = pawn.GetUniqueLoadID();
            if (String.IsNullOrEmpty(id)) return false;
            List<HospitalityDistrictVisitor> people = new List<HospitalityDistrictVisitor>(Ledger.Visitors);
            int index = people.FindIndex(delegate(HospitalityDistrictVisitor v) { return v.Id == id; });
            if (index < 0 && people.Count >= Capacity) return false;
            string culture = pawn.Faction.def == null ? "unknown" : pawn.Faction.def.defName;
            if (String.IsNullOrWhiteSpace(culture)) culture = "unknown";
            string recordedGift = gift;
            if (recordedGift == null) recordedGift = index < 0 ? "none" : people[index].Gift;
            int score = 50;
            if (pawn.needs != null && pawn.needs.mood != null)
            {
                float mood = pawn.needs.mood.CurLevelPercentage;
                if (!Single.IsNaN(mood) && !Single.IsInfinity(mood)) score = Math.Max(0, Math.Min(100, (int)(mood * 100f)));
            }
            HospitalityDistrictVisitor updated = new HospitalityDistrictVisitor(id, culture, recordedGift, score, score, score, 0, 0);
            if (index < 0) people.Add(updated); else people[index] = updated;
            ledger = CreateLedger(Capacity, Ledger.Dlcs, people);
            return true;
        }
    }
}

