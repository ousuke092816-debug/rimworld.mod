using System;
using Inheritance.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class RimWorld17MainTabBridge : MainTabWindow
    {
        public static Func<WorldUiDashboardProjection> WorldProjection;
        public static Func<Window> ColonyWindowFactory;
        private HubPresenter presenter;
        public override Vector2 InitialSize { get { return HubPresenter.Size; } }
        public override void PreOpen()
        {
            base.PreOpen();
            presenter = new HubPresenter(HubKey.Overview, null);
        }
        public override void DoWindowContents(Rect rect)
        {
            if (presenter == null) presenter = new HubPresenter(HubKey.Overview, null);
            presenter.Draw(rect, doCloseButton);
        }
        public static bool Open(RoutingDashboard dashboard)
        {
            if (Find.WindowStack == null) return false;
            if (dashboard != RoutingDashboard.World && dashboard != RoutingDashboard.Colony)
                throw new ArgumentOutOfRangeException("dashboard");
            Find.WindowStack.Add(new RimWorld17InheritanceHubWindow(
                dashboard == RoutingDashboard.Colony ? HubKey.Sites : HubKey.Overview, null));
            return true;
        }
    }
}
