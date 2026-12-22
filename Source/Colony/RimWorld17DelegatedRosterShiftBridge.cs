using System;
using System.Collections.Generic;
using RimWorld.Planet;
using Verse;

namespace Inheritance.Colony
{
    // The caller chooses staffing levels and when to advance a round.
    public sealed class RimWorld17DelegatedRosterShiftBridge : WorldComponent
    {
        private string snapshot = string.Empty;

        public RimWorld17DelegatedRosterShiftBridge(World world) : base(world) { }

        public static RimWorld17DelegatedRosterShiftBridge Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17DelegatedRosterShiftBridge>(); }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look<string>(ref snapshot, "INH_DelShift_Snapshot", string.Empty, false);
            if (snapshot == null) snapshot = string.Empty;
        }

        public static DelegatedRosterShiftAndFatigueModel Calculate(
            DelegatedRosterShiftAndFatigueModel state, int shiftCount, int emergencyCount)
        {
            if (state == null) throw new ArgumentNullException("state");
            return state.Advance(shiftCount, emergencyCount);
        }

        public static DelegatedRosterShiftAndFatigueModel ValidateSnapshot(string xml)
        {
            return DelegatedRosterShiftAndFatigueModel.FromXml(xml);
        }

        public static DelegatedRosterShiftAndFatigueModel Reconcile(
            DelegatedRosterShiftAndFatigueModel previous, IEnumerable<string> ids,
            IEnumerable<string> medicalIds, IEnumerable<string> dlcs)
        {
            if (ids == null) throw new ArgumentNullException("ids");
            if (medicalIds == null) throw new ArgumentNullException("medicalIds");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            HashSet<string> medical = new HashSet<string>(medicalIds, StringComparer.Ordinal);
            Dictionary<string, RosterMember> old = new Dictionary<string, RosterMember>(StringComparer.Ordinal);
            if (previous != null)
                foreach (RosterMember member in previous.Members) old.Add(member.Id, member);
            List<RosterMember> members = new List<RosterMember>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
            {
                if (String.IsNullOrEmpty(id) || !seen.Add(id)) throw new ArgumentException("Invalid or duplicate member id.", "ids");
                RosterMember prior;
                bool needsRest = medical.Contains(id);
                int fatigue = old.TryGetValue(id, out prior) ? prior.Fatigue : 0;
                RosterDuty duty = needsRest ? RosterDuty.MedicalRest : RosterDuty.Rest;
                if (!needsRest && prior != null && prior.Duty != RosterDuty.MedicalRest) duty = prior.Duty;
                members.Add(new RosterMember(id, fatigue, needsRest, duty));
            }
            foreach (string id in medical)
                if (!seen.Contains(id)) throw new ArgumentException("Medical member is not in the roster.", "medicalIds");
            return new DelegatedRosterShiftAndFatigueModel(previous == null ? 0 : previous.Round, members, dlcs);
        }

        public DelegatedRosterShiftAndFatigueModel State
        {
            get { return String.IsNullOrEmpty(snapshot) ? null : ValidateSnapshot(snapshot); }
        }

        public void SetState(DelegatedRosterShiftAndFatigueModel state)
        {
            if (state == null) throw new ArgumentNullException("state");
            snapshot = state.ToXml();
        }

        public void ClearState() { snapshot = string.Empty; }

        // Returns false for an unavailable or empty roster; existing state is preserved.
        public bool SynchronizeRoster(IEnumerable<string> medicalIds, IEnumerable<string> dlcs)
        {
            if (medicalIds == null) throw new ArgumentNullException("medicalIds");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<string> packs = new List<string>(dlcs);
            foreach (string pack in packs)
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "dlcs");
            RimWorld17DelegatedRosterAndCrisisController controller = RimWorld17DelegatedRosterAndCrisisController.Current;
            if (controller == null) return false;
            List<DelegatedRosterEntryRecord> entries = controller.GetAllRosterEntries();
            if (entries == null || entries.Count == 0) return false;
            List<string> ids = new List<string>();
            foreach (DelegatedRosterEntryRecord entry in entries)
            {
                if (entry == null) throw new InvalidOperationException("Null roster entry.");
                ids.Add(entry.pawnThingId);
            }
            SetState(Reconcile(State, ids, medicalIds, packs));
            return true;
        }

        public DelegatedRosterShiftAndFatigueModel Advance(int shiftCount, int emergencyCount)
        {
            DelegatedRosterShiftAndFatigueModel next = Calculate(State, shiftCount, emergencyCount);
            SetState(next);
            return next;
        }
    }
}

