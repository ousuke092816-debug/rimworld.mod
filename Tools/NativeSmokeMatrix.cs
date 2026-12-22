using System;
using Verse;
using Inheritance.World;

namespace Inheritance.Smoke
{
    internal static class NativeSmokeMatrix
    {
        internal static void Verify()
        {
            string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
            bool[] enabled = { ModsConfig.RoyaltyActive, ModsConfig.IdeologyActive,
                ModsConfig.BiotechActive, ModsConfig.OdysseyActive };
            int[] counts = new int[4];
            int checkedDefs = 0;
            foreach (var mod in LoadedModManager.RunningModsListForReading)
            {
                if (mod.PackageId != "inheritance.core" && mod.PackageId != "inheritance.world" &&
                    mod.PackageId != "inheritance.colony") continue;
                foreach (Def def in mod.AllDefs)
                {
                    checkedDefs++;
                    foreach (string error in def.ConfigErrors())
                        throw new InvalidOperationException("Config error in " + def.defName + " " + error);
                    var hint = def.GetModExtension<CulturalHubHint>();
                    if (hint == null) continue;
                    int index = Array.IndexOf(names, hint.key.Substring("INH_HubHint_".Length));
                    if (index < 0 || !hint.key.CanTranslate() || String.IsNullOrEmpty(hint.key.Translate().ToString()))
                        throw new InvalidOperationException("Unresolved hub hint " + def.defName);
                    counts[index]++;
                }
            }
            if (checkedDefs == 0) throw new InvalidOperationException("No mod defs loaded");
            for (int i = 0; i < names.Length; i++)
            {
                bool expected = GenCommandLine.CommandLineArgPassed("inh-four-dlc") ||
                    GenCommandLine.CommandLineArgPassed("inh-only-" + names[i].ToLowerInvariant());
                if (enabled[i] != expected || counts[i] != (expected ? 6 : 0))
                    throw new InvalidOperationException(names[i] + " active=" + enabled[i] + " hints=" + counts[i]);
            }
            Log.Message("[INH-SMOKE] PASS exact DLC matrix, ConfigErrors=0 defs=" + checkedDefs +
                " hints(R/I/B/O)=" + String.Join("/", counts));
        }
    }
}
