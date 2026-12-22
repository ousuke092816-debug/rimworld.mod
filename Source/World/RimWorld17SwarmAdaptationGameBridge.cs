using System;
using System.Collections.Generic;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    // Records confirmed operations supplied by the caller; it does not infer combat events.
    public sealed class RimWorld17SwarmAdaptationGameBridge : WorldComponent
    {
        public const int MaximumHistory = 128;
        private List<string> tactics = new List<string>();
        private List<string> operationIds = new List<string>();
        private string researchXml = String.Empty;

        public RimWorld17SwarmAdaptationGameBridge(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17SwarmAdaptationGameBridge Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17SwarmAdaptationGameBridge>(); }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref tactics, "INH_SwarmAdapt_Tactics", LookMode.Value);
            Scribe_Collections.Look(ref operationIds, "INH_SwarmAdapt_OperationIds", LookMode.Value);
            Scribe_Values.Look(ref researchXml, "INH_SwarmAdapt_Research", String.Empty);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (tactics == null) tactics = new List<string>();
                if (operationIds == null) operationIds = new List<string>();
                if (researchXml == null) researchXml = String.Empty;
                ValidateHistory(tactics);
                if (operationIds.Count != tactics.Count) throw new InvalidOperationException("Invalid operation history.");
                HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (string id in operationIds) { ValidateTactic(id); if (!ids.Add(id)) throw new InvalidOperationException("Duplicate operation history."); }
                if (researchXml.Length != 0) SwarmCountermeasureResearchModel.LoadXml(researchXml);
            }
        }

        public int HistoryCount { get { return tactics == null ? 0 : tactics.Count; } }

        public void RecordOperation(PurificationOperation operation)
        {
            if (operation == null) throw new ArgumentNullException("operation");
            if (operation.Force != PurificationForce.Player || operation.Status == PurificationStatus.Prepared)
                throw new ArgumentException("A completed player operation is required.", "operation");
            ValidateTactic(operation.Tactic);
            ValidateTactic(operation.Id);
            if (tactics == null) tactics = new List<string>();
            if (operationIds == null) operationIds = new List<string>();
            if (operationIds.Contains(operation.Id)) throw new InvalidOperationException("Operation already recorded.");
            if (tactics.Count == MaximumHistory) { tactics.RemoveAt(0); operationIds.RemoveAt(0); }
            tactics.Add(operation.Tactic);
            operationIds.Add(operation.Id);
        }

        public void SetResearch(SwarmCountermeasureResearchModel research)
        {
            if (research == null) throw new ArgumentNullException("research");
            researchXml = research.SaveXml();
        }

        public int ResistanceFor(string tactic)
        {
            SwarmCountermeasureResearchModel research = String.IsNullOrEmpty(researchXml) ? new SwarmCountermeasureResearchModel() : SwarmCountermeasureResearchModel.LoadXml(researchXml);
            return CalculateResistance(tactics, tactic, research);
        }

        public int TacticalBonusPercent
        {
            get { return String.IsNullOrEmpty(researchXml) ? 0 : SwarmCountermeasureResearchModel.LoadXml(researchXml).TacticalBonusPercent; }
        }

        public static int CalculateResistance(IList<string> history, string tactic, SwarmCountermeasureResearchModel research)
        {
            ValidateTactic(tactic);
            if (research == null) throw new ArgumentNullException("research");
            ValidateHistory(history);
            ReductionSwarmFrontlineModel model = new ReductionSwarmFrontlineModel();
            if (history != null)
            {
                for (int i = 0; i < history.Count; i++)
                {
                    string id = "op" + i.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    model.AddNode(i, 1, 0, 0);
                    model.PreparePurification(id, i, PurificationForce.Player, history[i], 1);
                    model.Execute(id);
                }
            }
            return SwarmCountermeasureResearchModel.ApplyAdaptationReduction(model.ResistanceFor(tactic), research.AdaptationReductionPercent);
        }

        public static void ValidateHistory(IList<string> history)
        {
            if (history == null) return;
            if (history.Count > MaximumHistory) throw new ArgumentException("History limit exceeded.", "history");
            foreach (string tactic in history) ValidateTactic(tactic);
        }

        public static void ValidateTactic(string tactic)
        {
            if (String.IsNullOrEmpty(tactic) || tactic.Length > 64) throw new ArgumentException("Invalid tactic.", "tactic");
            if (tactic.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported DLC.", "tactic");
            foreach (char c in tactic)
                if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '-' && c != '_' && c != '.')
                    throw new ArgumentException("Invalid tactic.", "tactic");
        }
    }
}
