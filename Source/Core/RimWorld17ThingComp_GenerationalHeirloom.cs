using System;
using System.Collections.Generic;
using System.Text;
using Verse;

namespace Inheritance.Core
{
    public sealed class CompProperties_GenerationalHeirloom : CompProperties
    {
        public CompProperties_GenerationalHeirloom() { compClass = typeof(CompGenerationalHeirloom); }
    }

    public sealed class CompGenerationalHeirloom : ThingComp
    {
        private List<string> holderIds = new List<string>();
        private List<string> holderNames = new List<string>();
        private List<string> inscriptions = new List<string>();
        private int transfers;

        public int InheritanceCount { get { return transfers; } }
        public IList<string> HolderNames { get { return holderNames.AsReadOnly(); } }
        public IList<string> Inscriptions { get { return inscriptions.AsReadOnly(); } }

        public static int CalculateInheritanceCount(int holderCount)
        {
            if (holderCount < 0) throw new ArgumentOutOfRangeException("holderCount");
            return Math.Max(0, holderCount - 1);
        }

        public static bool ValidateDlcEnvironment(IEnumerable<string> dlcs)
        {
            ZeroDlcFallbackCapabilityModel model = new ZeroDlcFallbackCapabilityModel(dlcs,
                new ZeroDlcCapability[] { new ZeroDlcCapability("heirloom", new string[0], "enabled", "fallback") });
            return model.Resolve("heirloom").Enabled;
        }

        public bool RecordHolder(string id, string displayName)
        {
            ZeroDlcFallbackCapabilityModel.CheckText(id, "id");
            ZeroDlcFallbackCapabilityModel.CheckText(displayName, "displayName");
            if (holderIds.Count > 0 && holderIds[holderIds.Count - 1] == id) return false;
            holderIds.Add(id);
            holderNames.Add(displayName);
            transfers = CalculateInheritanceCount(holderIds.Count);
            return true;
        }

        public bool AddInscription(string inscription)
        {
            ZeroDlcFallbackCapabilityModel.CheckText(inscription, "inscription");
            if (inscriptions.Contains(inscription)) return false;
            inscriptions.Add(inscription);
            return true;
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            IThingHolder holder = parent == null ? null : parent.ParentHolder;
            for (int depth = 0; holder != null && depth < 16; depth++)
            {
                Pawn pawn = holder as Pawn;
                if (pawn != null)
                {
                    string id = pawn.GetUniqueLoadID();
                    string name = pawn.LabelShort;
                    if (!String.IsNullOrWhiteSpace(id) && !String.IsNullOrWhiteSpace(name)) RecordHolder(id.Trim(), name.Trim());
                    break;
                }
                IThingHolder next = holder.ParentHolder;
                if (next == holder) break;
                holder = next;
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Collections.Look(ref holderIds, "INH_Heirloom_holderIds", LookMode.Value);
            Scribe_Collections.Look(ref holderNames, "INH_Heirloom_holderNames", LookMode.Value);
            Scribe_Collections.Look(ref inscriptions, "INH_Heirloom_inscriptions", LookMode.Value);
            Scribe_Values.Look(ref transfers, "INH_Heirloom_transfers", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (holderIds == null) holderIds = new List<string>();
                if (holderNames == null) holderNames = new List<string>();
                if (inscriptions == null) inscriptions = new List<string>();
                int count = Math.Min(holderIds.Count, holderNames.Count);
                if (holderIds.Count > count) holderIds.RemoveRange(count, holderIds.Count - count);
                if (holderNames.Count > count) holderNames.RemoveRange(count, holderNames.Count - count);
                transfers = CalculateInheritanceCount(count);
            }
        }

        public override string CompInspectStringExtra()
        {
            StringBuilder text = new StringBuilder();
            text.Append("Heirloom transfers: ").Append(transfers);
            if (holderNames.Count > 0) text.Append("\nHolders: ").Append(String.Join(" → ", holderNames.ToArray()));
            if (inscriptions.Count > 0) text.Append("\nInscriptions: ").Append(String.Join(", ", inscriptions.ToArray()));
            return text.ToString();
        }
    }
}
