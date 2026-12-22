using Verse;

namespace Inheritance.World
{
    internal sealed partial class HubPresenter
    {
        partial void ShownTier(Map home, ref int shown)
        {
            var provider = RimWorld17WorldTerritoryOverlay.PlayerTier;
            if (provider == null) return;
            int tier = provider(home);
            if (tier >= 1 && tier <= 5) shown = tier;
        }
    }
}
