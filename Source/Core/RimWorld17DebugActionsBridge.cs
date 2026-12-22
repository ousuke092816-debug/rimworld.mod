using System;
using LudeonTK;
using Verse;

namespace Inheritance.Core
{
    // Developer actions only inspect DLC flags. No world, save or NativePass is modified.
    public static class RimWorld17DebugActionsBridge
    {
        private static readonly object sync = new object();
        private static readonly DebugActionExecutionLog log = new DebugActionExecutionLog();

        private static DebugObservedState Observe(bool active)
        {
            return active ? DebugObservedState.Active : DebugObservedState.Inactive;
        }

        private static void Run(DebugActionId id)
        {
            try
            {
                DebugActionSnapshot snapshot = DebugActionSnapshot.Unknown();
                if (id == DebugActionId.DumpDlcAndAnomalyGuardStatus)
                    snapshot = new DebugActionSnapshot(Observe(ModsConfig.RoyaltyActive), Observe(ModsConfig.IdeologyActive),
                        Observe(ModsConfig.BiotechActive), Observe(ModsConfig.OdysseyActive), Observe(ModsConfig.AnomalyActive));
                lock (sync)
                {
                    DebugActionLogEntry entry = log.Execute(id, snapshot);
                    Log.Message("[Inheritance QA] " + entry.Action + ": " + entry.Summary +
                        " Sequence=" + entry.Sequence + " SHA256=" + entry.Digest);
                }
            }
            catch (Exception)
            {
                // Exception messages may contain private data; do not print them.
                Log.Message("[Inheritance QA] Diagnostic unavailable; no save changes made.");
            }
        }

        [DebugAction("Inheritance QA", "Dump pre-launch audit summary")]
        public static void DumpPreLaunchAuditSummary() { Run(DebugActionId.DumpPreLaunchAuditSummary); }

        [DebugAction("Inheritance QA", "Dump DLC and exclusion status")]
        public static void DumpDlcAndAnomalyGuardStatus() { Run(DebugActionId.DumpDlcAndAnomalyGuardStatus); }

        [DebugAction("Inheritance QA", "Dump conservation audit summary")]
        public static void DumpConservationAuditSummary() { Run(DebugActionId.DumpConservationAuditSummary); }

        [DebugAction("Inheritance QA", "Dump privacy-safe diagnostics")]
        public static void DumpDiagnosticsPrivacySafeReport() { Run(DebugActionId.DumpDiagnosticsPrivacySafeReport); }
    }
}
