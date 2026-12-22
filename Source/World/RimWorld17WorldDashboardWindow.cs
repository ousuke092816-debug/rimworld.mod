using Inheritance.Core;

namespace Inheritance.World
{
    // Preserve the old constructor surface. Live language follows Verse.
    public sealed class RimWorld17WorldDashboardWindow : RimWorld17InheritanceHubWindow
    {
        public RimWorld17WorldDashboardWindow(WorldUiDashboardProjection projection)
            : base(HubKey.Powers, projection) { }
        public RimWorld17WorldDashboardWindow(WorldUiDashboardProjection projection, UiLanguage language)
            : this(projection) { }
    }
}
