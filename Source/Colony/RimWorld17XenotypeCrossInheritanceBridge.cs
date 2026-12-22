using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.Colony
{
    // The pure model describes a policy distribution, not vanilla inheritance.
    public sealed class RimWorld17XenotypeCrossInheritanceBridge : WorldComponent
    {
        private int evaluations;

        public RimWorld17XenotypeCrossInheritanceBridge(World world) : base(world) { }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref evaluations, "INH_XenoCross_Evaluations", 0);
        }

        public int Evaluations { get { return evaluations; } }

        public static void ValidateDlc(IEnumerable<string> enabledDlc)
        {
            if (enabledDlc == null) throw new ArgumentNullException("enabledDlc");
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in enabledDlc)
            {
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "enabledDlc");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "enabledDlc");
            }
        }

        public static HybridOffspringDistribution Calculate(HybridOffspringSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            ValidateDlc(snapshot.EnabledDlc);
            return GeneInheritanceAndHybridOffspringModel.Calculate(snapshot);
        }

        // Null means unavailable; no Biotech types or pawn gene tracker are touched.
        public HybridOffspringDistribution Evaluate(HybridOffspringSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            ValidateDlc(snapshot.EnabledDlc);
            if (!Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseBiotech()) return null;
            HybridOffspringDistribution result = Calculate(snapshot);
            if (evaluations < Int32.MaxValue) evaluations++;
            return result;
        }
    }
}
