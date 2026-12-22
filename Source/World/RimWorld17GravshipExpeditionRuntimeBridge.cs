using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    // A persisted planning bridge. Planning does not launch a vehicle or consume resources.
    public sealed class RimWorld17GravshipExpeditionRuntimeBridge : WorldComponent
    {
        private string planXml;
        private bool groundMode;

        public RimWorld17GravshipExpeditionRuntimeBridge(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17GravshipExpeditionRuntimeBridge Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17GravshipExpeditionRuntimeBridge>(); }
        }

        public bool GroundMode { get { return groundMode; } }
        public bool HasPlan { get { return !String.IsNullOrEmpty(planXml); } }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref planXml, "INH_GravExp_PlanXml", null);
            Scribe_Values.Look(ref groundMode, "INH_GravExp_GroundMode", false);
        }

        // Ground mode uses the same caller-supplied planning coefficients; Odyssey is
        // supplied to the pure model solely to satisfy its orbital-only contract.
        public static OrbitalGravshipExpeditionFuelModel CreatePlan(IEnumerable<string> dlcs,
            IEnumerable<OrbitalCargo> cargo, decimal capacity, decimal fuelAvailable,
            decimal distance, decimal baseFuelPerDistance, decimal fuelPerMassDistance,
            decimal baseRisk, decimal riskPerMass, decimal riskLimit, out bool ground)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<string> packs = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string pack in dlcs)
            {
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(pack)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                packs.Add(pack);
            }
            ground = !seen.Contains("Odyssey");
            if (ground) packs.Add("Odyssey");
            return new OrbitalGravshipExpeditionFuelModel(packs, cargo, capacity, fuelAvailable,
                distance, baseFuelPerDistance, fuelPerMassDistance, baseRisk, riskPerMass, riskLimit);
        }

        public static IList<OrbitalCargo> CalculateCargo(OrbitalGravshipExpeditionFuelModel plan)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            return plan.OptimizeCargo();
        }

        public void SetPlan(OrbitalGravshipExpeditionFuelModel plan, bool ground)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            if (!ground && !Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseOdyssey()) throw new InvalidOperationException("Odyssey integration is off.");
            string xml = plan.ToXml();
            OrbitalGravshipExpeditionFuelModel.FromXml(xml);
            planXml = xml;
            groundMode = ground;
        }

        public OrbitalGravshipExpeditionFuelModel GetPlan()
        {
            if (!HasPlan) return null;
            return OrbitalGravshipExpeditionFuelModel.FromXml(planXml);
        }

        public void ClearPlan()
        {
            planXml = null;
            groundMode = false;
        }
    }
}
