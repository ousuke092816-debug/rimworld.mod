using System;
using System.Collections.Generic;
using Inheritance.Core;
using Verse;

namespace Inheritance.Colony
{
    [StaticConstructorOnStartup]
    public static class RimWorld17DelegatedTerritory
    {
        static RimWorld17DelegatedTerritory()
        {
            RimWorld17TerritoryBridge.CollectDelegatedTiles = Collect;
        }

        private static void Collect(List<int> tiles)
        {
            ColonyService service = ColonyMod.Current;
            if (service != null) service.ReadTerritoryTiles(tiles);
        }
    }

    public sealed partial class ColonyService
    {
        internal void ReadTerritoryTiles(List<int> tiles)
        {
            if (!core.IsReady) return;
            foreach (BaseRecord site in state.bases)
                if (site != null && site.mode == BaseMode.Delegated && site.tile >= 0 &&
                    !String.IsNullOrEmpty(site.cityId)) tiles.Add(site.tile);
        }
    }
}