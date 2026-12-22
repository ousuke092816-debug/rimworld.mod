using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Threading;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class DeveloperDebugActionContractTests
    {
        private static readonly DebugActionId[] Actions = {
            DebugActionId.DumpPreLaunchAuditSummary, DebugActionId.DumpDlcAndAnomalyGuardStatus,
            DebugActionId.DumpConservationAuditSummary, DebugActionId.DumpDiagnosticsPrivacySafeReport
        };
        private const string Zero = "0000000000000000000000000000000000000000000000000000000000000000";

        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("debug-actions/catalog-and-immutable-view", Catalog);
            runner.Add("debug-actions/public-surface-is-read-only", Surface);
            runner.Add("debug-actions/unknown-snapshot", delegate {
                DebugActionSnapshot s = DebugActionSnapshot.Unknown();
                CheckSnapshot(s, DebugObservedState.Unknown, DebugObservedState.Unknown, DebugObservedState.Unknown, DebugObservedState.Unknown, DebugObservedState.Unknown);
            });
            runner.Add("debug-actions/empty-roundtrip", delegate {
                DebugActionExecutionLog log = new DebugActionExecutionLog();
                PureAssert.AreEqual(Zero, log.Digest);
                string xml = DebugActionContractXmlCodec.Serialize(log);
                PureAssert.AreEqual(xml, DebugActionContractXmlCodec.Serialize(DebugActionContractXmlCodec.Deserialize(xml)));
            });
            runner.Add("debug-actions/null-serialize", delegate { PureAssert.Throws<ArgumentNullException>(delegate { DebugActionContractXmlCodec.Serialize(null); }); });
            runner.Add("debug-actions/null-deserialize", delegate { PureAssert.Throws<ArgumentNullException>(delegate { DebugActionContractXmlCodec.Deserialize(null); }); });
            runner.Add("debug-actions/null-snapshot-does-not-append", delegate {
                DebugActionExecutionLog log = new DebugActionExecutionLog();
                PureAssert.Throws<ArgumentNullException>(delegate { log.Execute(Actions[0], null); });
                PureAssert.AreEqual(0, log.Entries.Count); PureAssert.AreEqual(Zero, log.Digest);
            });
            runner.Add("debug-actions/chain-and-order", Chain);
            runner.Add("debug-actions/culture-independent", Culture);
            runner.Add("debug-actions/dtd-rejected", delegate {
                PureAssert.Throws<XmlException>(delegate { DebugActionContractXmlCodec.Deserialize("<!DOCTYPE DebugActionLog [<!ENTITY x 'x'>]><DebugActionLog>&x;</DebugActionLog>"); });
            });
            runner.Add("debug-actions/oversized-xml-rejected", delegate {
                PureAssert.Throws<FormatException>(delegate { DebugActionContractXmlCodec.Deserialize(new string('x', 1048577)); });
            });
            runner.Add("debug-actions/capacity-is-atomic", Capacity);

            int[] invalidIds = { -1, 4, 5, 99, Int32.MinValue, Int32.MaxValue };
            foreach (int value in invalidIds)
            {
                int id = value;
                runner.Add("debug-actions/reject-action-" + id, delegate {
                    DebugActionExecutionLog log = new DebugActionExecutionLog();
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { log.Execute((DebugActionId)id, DebugActionSnapshot.Unknown()); });
                    PureAssert.AreEqual(0, log.Entries.Count); PureAssert.AreEqual(Zero, log.Digest);
                });
            }
            for (int field = 0; field < 5; field++)
            {
                int position = field;
                runner.Add("debug-actions/invalid-snapshot-field-" + position, delegate {
                    DebugObservedState[] states = { DebugObservedState.Unknown, DebugObservedState.Unknown, DebugObservedState.Unknown, DebugObservedState.Unknown, DebugObservedState.Unknown };
                    states[position] = (DebugObservedState)99;
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new DebugActionSnapshot(states[0], states[1], states[2], states[3], states[4]); });
                });
            }
            for (int action = 0; action < Actions.Length; action++)
            {
                int a = action;
                runner.Add("debug-actions/definition-" + a, delegate {
                    DebugActionDefinition d = DeveloperDebugActionRegistry.Actions[a];
                    PureAssert.AreEqual(Actions[a], d.Id); PureAssert.IsTrue(d.ReadOnly);
                });
                runner.Add("debug-actions/no-forged-pass-" + a, delegate {
                    DebugActionLogEntry e = new DebugActionExecutionLog().Execute(Actions[a], DebugActionSnapshot.Unknown());
                    PureAssert.IsFalse(e.Summary.Contains("NativePass"));
                    PureAssert.IsFalse(e.Summary.Contains("PASS"));
                    PureAssert.IsTrue(e.Summary.Contains("unavailable") || e.Summary.Contains("not verified"));
                });
                for (int mask = 0; mask < 16; mask++)
                {
                    int m = mask;
                    runner.Add("debug-actions/roundtrip-" + a + "-" + m, delegate { RoundTrip(Actions[a], m); });
                }
            }
            RegisterTampering(runner);
        }

        private static void Catalog()
        {
            PureAssert.AreEqual(Actions.Length, DeveloperDebugActionRegistry.Actions.Count);
            PureAssert.AreEqual(Actions.Length, Enum.GetValues(typeof(DebugActionId)).Length);
            IList<DebugActionDefinition> list = DeveloperDebugActionRegistry.Actions;
            PureAssert.Throws<NotSupportedException>(delegate { list.Clear(); });
            DebugActionExecutionLog log = new DebugActionExecutionLog();
            IList<DebugActionLogEntry> entries = log.Entries;
            PureAssert.Throws<NotSupportedException>(delegate { entries.Add(null); });
            PureAssert.AreEqual(0, log.Entries.Count);
        }

        private static void Surface()
        {
            Type[] immutable = { typeof(DebugActionDefinition), typeof(DebugActionSnapshot), typeof(DebugActionLogEntry) };
            foreach (Type type in immutable)
            {
                foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                    PureAssert.IsNull(property.GetSetMethod());
                PureAssert.AreEqual(0, type.GetFields(BindingFlags.Public | BindingFlags.Instance).Length);
            }
            MethodInfo execute = typeof(DebugActionExecutionLog).GetMethod("Execute");
            ParameterInfo[] parameters = execute.GetParameters();
            PureAssert.AreEqual(2, parameters.Length);
            PureAssert.AreEqual(typeof(DebugActionId), parameters[0].ParameterType);
            PureAssert.AreEqual(typeof(DebugActionSnapshot), parameters[1].ParameterType);
        }

        private static DebugObservedState State(int mask, int bit)
        { return (mask & (1 << bit)) == 0 ? DebugObservedState.Inactive : DebugObservedState.Active; }

        private static void CheckSnapshot(DebugActionSnapshot s, DebugObservedState r, DebugObservedState i, DebugObservedState b, DebugObservedState o, DebugObservedState x)
        {
            PureAssert.AreEqual(r, s.Royalty); PureAssert.AreEqual(i, s.Ideology);
            PureAssert.AreEqual(b, s.Biotech); PureAssert.AreEqual(o, s.Odyssey); PureAssert.AreEqual(x, s.ExcludedDlc);
        }

        private static void RoundTrip(DebugActionId id, int mask)
        {
            DebugObservedState r = State(mask, 0), i = State(mask, 1), b = State(mask, 2), o = State(mask, 3);
            DebugObservedState x = (DebugObservedState)(mask % 3);
            DebugActionExecutionLog log = new DebugActionExecutionLog();
            DebugActionLogEntry entry = log.Execute(id, new DebugActionSnapshot(r, i, b, o, x));
            string xml = DebugActionContractXmlCodec.Serialize(log);
            DebugActionExecutionLog decoded = DebugActionContractXmlCodec.Deserialize(xml);
            PureAssert.AreEqual(xml, DebugActionContractXmlCodec.Serialize(decoded));
            PureAssert.AreEqual(1, decoded.Entries.Count); PureAssert.AreEqual(id, decoded.Entries[0].Action);
            CheckSnapshot(decoded.Entries[0].Snapshot, r, i, b, o, x);
            PureAssert.AreEqual(entry.Summary, decoded.Entries[0].Summary);
            PureAssert.AreEqual(entry.Digest, decoded.Digest); PureAssert.AreEqual(Zero, decoded.Entries[0].PreviousDigest);
        }

        private static DebugActionExecutionLog Sample()
        {
            DebugActionExecutionLog log = new DebugActionExecutionLog();
            log.Execute(Actions[0], DebugActionSnapshot.Unknown());
            log.Execute(Actions[1], new DebugActionSnapshot(DebugObservedState.Active, DebugObservedState.Inactive, DebugObservedState.Unknown, DebugObservedState.Active, DebugObservedState.Inactive));
            return log;
        }

        private static void Chain()
        {
            DebugActionExecutionLog a = Sample(), b = Sample();
            PureAssert.AreEqual(DebugActionContractXmlCodec.Serialize(a), DebugActionContractXmlCodec.Serialize(b));
            PureAssert.AreEqual(1, a.Entries[0].Sequence); PureAssert.AreEqual(2, a.Entries[1].Sequence);
            PureAssert.AreEqual(Zero, a.Entries[0].PreviousDigest);
            PureAssert.AreEqual(a.Entries[0].Digest, a.Entries[1].PreviousDigest);
            PureAssert.AreEqual(a.Entries[1].Digest, a.Digest); PureAssert.AreEqual(64, a.Digest.Length);
            DebugActionExecutionLog reverse = new DebugActionExecutionLog();
            reverse.Execute(Actions[1], a.Entries[1].Snapshot); reverse.Execute(Actions[0], a.Entries[0].Snapshot);
            PureAssert.AreNotEqual(a.Digest, reverse.Digest);
        }

        private static void Culture()
        {
            CultureInfo original = Thread.CurrentThread.CurrentCulture;
            try {
                Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("en-US"); string en = DebugActionContractXmlCodec.Serialize(Sample());
                Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ja-JP"); PureAssert.AreEqual(en, DebugActionContractXmlCodec.Serialize(Sample()));
                Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR"); PureAssert.AreEqual(en, DebugActionContractXmlCodec.Serialize(Sample()));
            } finally { Thread.CurrentThread.CurrentCulture = original; }
        }

        private static void Capacity()
        {
            DebugActionExecutionLog log = new DebugActionExecutionLog();
            DebugActionSnapshot snapshot = DebugActionSnapshot.Unknown();
            for (int i = 0; i < DebugActionExecutionLog.MaximumEntries; i++) log.Execute(Actions[0], snapshot);
            string digest = log.Digest;
            PureAssert.Throws<InvalidOperationException>(delegate { log.Execute(Actions[0], snapshot); });
            PureAssert.AreEqual(DebugActionExecutionLog.MaximumEntries, log.Entries.Count); PureAssert.AreEqual(digest, log.Digest);
        }

        private static void RegisterTampering(TestSuiteRunner runner)
        {
            string xml = DebugActionContractXmlCodec.Serialize(Sample());
            string firstDigest = Sample().Entries[0].Digest;
            string[,] replacements = {
                { "version=\"1\"", "version=\"2\"" }, { "version=\"1\"", "version=\"01\"" },
                { "<DebugActionLog", "<Other" }, { "</DebugActionLog>", "</Other>" },
                { "sequence=\"1\"", "sequence=\"0\"" }, { "sequence=\"2\"", "sequence=\"1\"" },
                { "sequence=\"1\"", "sequence=\"01\"" }, { "action=\"DumpPreLaunchAuditSummary\"", "action=\"SaveGame\"" },
                { "action=\"DumpPreLaunchAuditSummary\"", "action=\"NativePass\"" },
                { "action=\"DumpPreLaunchAuditSummary\"", "action=\"DumpConservationAuditSummary\"" },
                { "action=\"DumpPreLaunchAuditSummary\"", "action=\"0\"" },
                { "royalty=\"Unknown\"", "royalty=\"Active\"" }, { "ideology=\"Unknown\"", "ideology=\"Inactive\"" },
                { "biotech=\"Unknown\"", "biotech=\"Active\"" }, { "odyssey=\"Unknown\"", "odyssey=\"Inactive\"" },
                { "excludedDlc=\"Unknown\"", "excludedDlc=\"Active\"" },
                { "royalty=\"Unknown\"", "royalty=\"unknown\"" }, { "ideology=\"Unknown\"", "ideology=\"1\"" },
                { "biotech=\"Unknown\"", "biotech=\"Bogus\"" }, { "odyssey=\"Unknown\"", "odyssey=\"\"" },
                { "previous=\"" + Zero + "\"", "previous=\"" + firstDigest + "\"" },
                { "digest=\"" + firstDigest + "\"", "digest=\"" + Zero + "\"" },
                { "unavailable; no audit was run.", "PASS; native audit passed." },
                { "unavailable; no audit was run.", "available; no audit was run." },
                { "<Entry ", "<Entry extra=\"1\" " }, { "<DebugActionLog ", "<DebugActionLog extra=\"1\" " },
                { "</Entry>", "</Entry> " }, { "</DebugActionLog>", "<!--x--></DebugActionLog>" },
                { "<Entry ", "<Entry xmlns=\"urn:other\" " },
                { "version=\"1\"", "version='1'" }, { "<DebugActionLog", "<?xml version=\"1.0\"?><DebugActionLog" },
                { "sequence=\"1\"", "sequence=\"-1\"" }, { "royalty=\"Unknown\"", "royalty=\"99\"" }
            };
            for (int i = 0; i < replacements.GetLength(0); i++)
            {
                int index = i; string oldValue = replacements[i, 0], newValue = replacements[i, 1];
                runner.Add("debug-actions/tamper-" + index, delegate {
                    PureAssert.IsTrue(xml.Contains(oldValue));
                    string changed = xml.Replace(oldValue, newValue);
                    PureAssert.AreNotEqual(xml, changed);
                    bool rejected = false;
                    try { DebugActionContractXmlCodec.Deserialize(changed); }
                    catch (FormatException) { rejected = true; }
                    catch (XmlException) { rejected = true; }
                    PureAssert.IsTrue(rejected);
                });
            }
        }
    }
}
