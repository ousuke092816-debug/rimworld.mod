using System;

namespace Inheritance.Core
{
    // Pure C# 5 cross-module bridge hub residing in Inheritance.Core so that
    // Inheritance.World and Inheritance.Colony never require circular DLL references.
    public static class RimWorld17CrossModBridgeHub
    {
        private static readonly object sync = new object();
        private static Func<DlcEnvironmentSnapshot> dlcSnapshotProvider;
        private static Func<bool> harActiveProvider;
        private static Func<RoutingDashboard, bool> openDashboardHandler;
        private static Func<object> colonyDashboardWindowFactory;
        private static Func<string, bool> tributeStockFree;
        public static Func<string, bool> TributeStockFree
        {
            get { lock (sync) return tributeStockFree; }
            set { lock (sync) tributeStockFree = value; }
        }

        public static Func<DlcEnvironmentSnapshot> DlcSnapshotProvider
        {
            get { lock (sync) return dlcSnapshotProvider; }
            set { lock (sync) dlcSnapshotProvider = value; }
        }

        private static Func<bool> delegatedBaseProvider;
        private static Action delegatedBaseRegistered;

        public static Func<bool> DelegatedBaseProvider
        {
            get { lock (sync) return delegatedBaseProvider; }
            set { lock (sync) delegatedBaseProvider = value; }
        }

        public static Action DelegatedBaseRegistered
        {
            get { lock (sync) return delegatedBaseRegistered; }
            set { lock (sync) delegatedBaseRegistered = value; }
        }

        public static Func<bool> HarActiveProvider
        {
            get { lock (sync) return harActiveProvider; }
            set { lock (sync) harActiveProvider = value; }
        }

        public static Func<RoutingDashboard, bool> OpenDashboardHandler
        {
            get { lock (sync) return openDashboardHandler; }
            set { lock (sync) openDashboardHandler = value; }
        }

        public static Func<object> ColonyDashboardWindowFactory
        {
            get { lock (sync) return colonyDashboardWindowFactory; }
            set { lock (sync) colonyDashboardWindowFactory = value; }
        }

        public static bool HasDlcSnapshotProvider
        {
            get { lock (sync) return dlcSnapshotProvider != null; }
        }

        public static DlcEnvironmentSnapshot GetCurrentDlcSnapshot()
        {
            Func<DlcEnvironmentSnapshot> provider;
            lock (sync) provider = dlcSnapshotProvider;
            if (provider != null)
            {
                DlcEnvironmentSnapshot snapshot = provider();
                if (snapshot != null) return snapshot;
            }
            return DlcDetectionContract.Capture(false, false, false, false, false, false);
        }

        public static bool IsHarActive()
        {
            Func<bool> provider;
            lock (sync) provider = harActiveProvider;
            return provider != null && provider();
        }

        public static bool OpenDashboard(RoutingDashboard dashboard)
        {
            if (!Enum.IsDefined(typeof(RoutingDashboard), dashboard))
                throw new ArgumentOutOfRangeException("dashboard");
            Func<RoutingDashboard, bool> handler;
            lock (sync) handler = openDashboardHandler;
            return handler != null && handler(dashboard);
        }

        public static object CreateColonyDashboardWindow()
        {
            Func<object> factory;
            lock (sync) factory = colonyDashboardWindowFactory;
            return factory == null ? null : factory();
        }

        public static void ResetForTests()
        {
            lock (sync)
            {
                dlcSnapshotProvider = null;
                harActiveProvider = null;
                openDashboardHandler = null;
                colonyDashboardWindowFactory = null;
                delegatedBaseProvider = null;
                delegatedBaseRegistered = null;
            }
        }
    }
}
