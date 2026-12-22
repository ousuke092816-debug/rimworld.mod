using System;
using System.Collections.Generic;

namespace Inheritance.World
{
    internal static class VanillaReplacementPolicy
    {
        internal const string Swarm = "INH_ReductionSwarm";
        public const string MixedBandits = "INH_Faction_MixedBandits";
        internal const string Prefix = "INH_Faction_";
        internal static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        internal static readonly string[] Units = { "Glider", "Ingestor", "Carrier", "MembraneShield", "PressureSpitter", "NodeCommander", "HardenedShell", "GreatReductionBed" };
        internal static readonly string[] Surface = { "Ancients", "AncientsHostile", "Mechanoid", "Insect", Swarm };
        internal static readonly string[] Shells = { "Pirate", "Empire", "TradersGuild" };
        internal static readonly string[] Retired = {
            "OutlanderCivil", "OutlanderRough", "TribeCivil", "TribeRough", "TribeSavage",
            "TribeCannibal", "NudistTribe", "CannibalPirate", "TribeRoughNeanderthal",
            "PirateYttakin", "TribeSavageImpid", "OutlanderRoughPig", "PirateWaster",
            "OutlanderRefugee", "Beggars", "Pilgrims", "Sanguophages"
        };

        internal static int Nation(string name)
        {
            for (int i = 0; i < Nations.Length; ++i)
                if (name == Prefix + Nations[i]) return i;
            return -1;
        }

        internal static bool Managed(string name)
        {
            return Nation(name) >= 0 || name == MixedBandits || name == "Salvagers" || Array.IndexOf(Surface, name) >= 0 ||
                Array.IndexOf(Retired, name) >= 0 || Array.IndexOf(Shells, name) >= 0;
        }

        // Preserve third-party multiplicity. The native generator filters by planet layer.
        internal static List<string> Roster(IEnumerable<string> requested, Predicate<string> installed)
        {
            List<string> result = new List<string>();
            if (requested != null)
                foreach (string name in requested)
                    if (!String.IsNullOrEmpty(name) && name != "PlayerColony" && name != "PlayerTribe" &&
                        name != "GravshipCrew" && !Managed(name) && installed(name)) result.Add(name);
            foreach (string name in Nations) result.Add(Prefix + name);
            result.AddRange(Surface);
            if (installed(MixedBandits)) result.Add(MixedBandits);
            if (installed("Salvagers")) result.Add("Salvagers");
            return result;
        }

        internal static bool Threat(string faction)
        {
            return faction == "Mechanoid" || faction == "Insect" || faction == "AncientsHostile";
        }

        internal static bool Eligible(bool enemy, bool aid, bool hostile, bool ally)
        {
            if (enemy) return hostile;
            return !hostile && (!aid || ally);
        }

        internal static int UnitIndex(float power, int variant)
        {
            if (power >= 800f) return 7;
            if (power >= 400f) return 6;
            if (power >= 260f) return 5;
            if (power >= 150f) return 3 + (variant & 1);
            return power >= 90f ? 1 + (variant & 1) : 0;
        }

        internal static string Trader(int index, bool orbital)
        {
            return "INH_Trader_" + Nations[index] + (orbital ? "_Orbital" : "_Caravan");
        }
    }
}
