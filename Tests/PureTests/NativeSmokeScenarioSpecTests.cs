using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class NativeSmokeScenarioSpecTests
    {
        private static readonly string[] Ids = { "base", "royalty", "ideology", "biotech", "odyssey", "all-four", "anomaly-rejection", "ui-en-ja", "migration-core7-10", "p04-l1-warm", "p04-l1-cold", "p04-l8-warm", "p04-l8-cold", "p04-core8-warm", "p04-core8-cold" };
        private static readonly string[] Roles = { "log,configuration", "log,configuration", "log,configuration", "log,configuration", "log,configuration", "log,configuration", "log,configuration", "log,configuration,screenshot-en,screenshot-ja", "log,configuration,core7,core8,core9,core10", "log,configuration,before-save,after-save", "log,configuration,before-save,after-save", "log,configuration,before-save,after-save", "log,configuration,before-save,after-save", "log,configuration,before-save,after-save", "log,configuration,before-save,after-save" };
        private static readonly NativeSmokeDlc All = NativeSmokeDlc.Royalty | NativeSmokeDlc.Ideology | NativeSmokeDlc.Biotech | NativeSmokeDlc.Odyssey;
        private static readonly NativeSmokeDlc[] Dlcs = { NativeSmokeDlc.None, NativeSmokeDlc.Royalty, NativeSmokeDlc.Ideology, NativeSmokeDlc.Biotech, NativeSmokeDlc.Odyssey, All, NativeSmokeDlc.None, All, All, All, All, All, All, All, All };

        private static NativeSmokeScenarioSpecModel Complete(out Dictionary<string, byte[]> bundle)
        {
            NativeSmokeScenarioSpecModel model = new NativeSmokeScenarioSpecModel(7457);
            bundle = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (NativeSmokeScenario scenario in model.Scenarios)
            {
                model.ClaimNativePass(scenario.Id);
                foreach (string role in scenario.RequiredEvidence)
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(scenario.Id + "/" + role);
                    bundle.Add(scenario.Id + "/" + role, bytes);
                    model.AddEvidence(new NativeSmokeEvidence(scenario.Id, role, NativeSmokeScenarioSpecModel.ComputeSha256(bytes)));
                }
            }
            return model;
        }
        private static string ReplaceFirst(string text, string from, string to)
        {
            int index = text.IndexOf(from, StringComparison.Ordinal);
            if (index < 0) throw new Exception("Mutation target missing: " + from);
            return text.Substring(0, index) + to + text.Substring(index + from.Length);
        }
        private static SaveSchemaDescriptor Schema(string anomaly)
        {
            SaveSchemaDescriptor d = new SaveSchemaDescriptor { CoreVersion = 7, ColonyVersion = 1, WorldVersion = 1, RimWorldVersion = "1.7.5033" };
            string[] names = { "entities", "reservations", "operations", "pawnCustody", "rationDebits", "colonyState", "worldState" };
            foreach (string name in names) d.KnownTables.Add(name, 0);
            d.ActiveModPackageIds.Add("ludeon.rimworld");
            if (anomaly != null) d.ActiveModPackageIds.Add(anomaly);
            d.HeaderDigest = d.ComputeHeaderDigest();
            return d;
        }
        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action action) { runner.Add("native-spec/" + name, action); };
            add("matrix-count-and-version", delegate { PureAssert.AreEqual(15, new NativeSmokeScenarioSpecModel(0).Scenarios.Count); PureAssert.AreEqual("1.7.5033 rev1153", NativeSmokeScenarioSpecModel.GameVersion); });
            for (int i = 0; i < Ids.Length; i++)
            {
                int index = i;
                add("matrix-" + Ids[i], delegate {
                    NativeSmokeScenario s = new NativeSmokeScenarioSpecModel(0).Scenarios[index];
                    PureAssert.AreEqual(Ids[index], s.Id); PureAssert.AreEqual(Dlcs[index], s.Dlcs);
                    PureAssert.AreEqual(Roles[index], String.Join(",", new List<string>(s.RequiredEvidence).ToArray()));
                    PureAssert.IsFalse(String.IsNullOrWhiteSpace(s.Purpose)); PureAssert.AreEqual(0, ((int)s.Dlcs) & ~15);
                });
            }
            add("offline-count-never-claims-native", delegate { NativeSmokeScenarioSpecModel m = new NativeSmokeScenarioSpecModel(Int32.MaxValue); NativeSmokeVerification v = m.Verify(new Dictionary<string, byte[]>()); PureAssert.AreEqual(Int32.MaxValue, m.PureOfflinePassed); PureAssert.IsFalse(v.NativeInGamePassed); PureAssert.AreEqual(0, v.VerifiedScenarios); PureAssert.AreEqual(0, v.NativeEvidenceCoveragePercent); });
            add("negative-offline", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new NativeSmokeScenarioSpecModel(-1); }); });
            add("claims-alone-do-not-pass", delegate { NativeSmokeScenarioSpecModel m = new NativeSmokeScenarioSpecModel(0); foreach (string id in Ids) m.ClaimNativePass(id); PureAssert.IsFalse(m.Verify(new Dictionary<string, byte[]>()).NativeInGamePassed); });
            add("complete-evidence-is-only-a-claim", delegate { Dictionary<string, byte[]> b; NativeSmokeVerification v = Complete(out b).Verify(b); PureAssert.IsTrue(v.NativeInGamePassed); PureAssert.AreEqual(15, v.VerifiedScenarios); PureAssert.AreEqual(15, v.TotalScenarios); PureAssert.AreEqual(100, v.NativeEvidenceCoveragePercent); PureAssert.AreEqual(0, v.Errors.Count); });
            add("known-sha256-vector", delegate { PureAssert.AreEqual("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", NativeSmokeScenarioSpecModel.ComputeSha256(Encoding.ASCII.GetBytes("abc"))); });
            add("hash-null", delegate { PureAssert.Throws<ArgumentNullException>(delegate { NativeSmokeScenarioSpecModel.ComputeSha256(null); }); });
            add("verify-null", delegate { PureAssert.Throws<ArgumentNullException>(delegate { new NativeSmokeScenarioSpecModel(0).Verify(null); }); });
            add("unexpected-bundle-entry", delegate { Dictionary<string, byte[]> b; NativeSmokeScenarioSpecModel m = Complete(out b); b.Add("extra/log", new byte[] { 1 }); PureAssert.IsFalse(m.Verify(b).NativeInGamePassed); PureAssert.AreEqual(15, m.Verify(b).VerifiedScenarios); });
            add("unknown-pass", delegate { PureAssert.Throws<ArgumentException>(delegate { new NativeSmokeScenarioSpecModel(0).ClaimNativePass("anomaly"); }); });
            add("duplicate-pass", delegate { NativeSmokeScenarioSpecModel m = new NativeSmokeScenarioSpecModel(0); m.ClaimNativePass("base"); PureAssert.Throws<ArgumentException>(delegate { m.ClaimNativePass("base"); }); });
            add("unknown-role", delegate { NativeSmokeScenarioSpecModel m = new NativeSmokeScenarioSpecModel(0); PureAssert.Throws<ArgumentException>(delegate { m.AddEvidence(new NativeSmokeEvidence("base", "anomaly", new string('a', 64))); }); });
            add("duplicate-evidence", delegate { NativeSmokeScenarioSpecModel m = new NativeSmokeScenarioSpecModel(0); NativeSmokeEvidence e = new NativeSmokeEvidence("base", "log", new string('a', 64)); m.AddEvidence(e); PureAssert.Throws<ArgumentException>(delegate { m.AddEvidence(e); }); });
            string[] badHashes = { "", "abc", new string('a', 63), new string('a', 65), new string('A', 64), new string('g', 64), null };
            foreach (string bad in badHashes) { string value = bad; add("invalid-hash-" + (value ?? "null"), delegate { PureAssert.Throws<ArgumentException>(delegate { new NativeSmokeEvidence("base", "log", value); }); }); }
            string[] anomalyIds = { "ludeon.rimworld.anomaly", "LUDEON.RIMWORLD.ANOMALY", "  Ludeon.RimWorld.Anomaly  " };
            foreach (string item in anomalyIds) { string id = item; add("migration-rejects-active-" + id, delegate { PureAssert.AreEqual(MigrationDecisionKind.RejectedAnomalyPresent, new SaveSchemaMigrationAuditor().EvaluateMigration(Schema(id), 10, 1, 1).Decision); }); }
            add("migration-allows-other-mod", delegate { PureAssert.AreEqual(MigrationDecisionKind.AcceptedNoChange, new SaveSchemaMigrationAuditor().EvaluateMigration(Schema("example.anomaly"), 7, 1, 1).Decision); });
            Dictionary<string, byte[]> initial; NativeSmokeScenarioSpecModel complete = Complete(out initial);
            foreach (NativeSmokeScenario scenario in complete.Scenarios)
            {
                foreach (string role in scenario.RequiredEvidence)
                {
                    string key = scenario.Id + "/" + role;
                    add("missing-bytes-" + key, delegate { Dictionary<string, byte[]> b; NativeSmokeScenarioSpecModel m = Complete(out b); b.Remove(key); NativeSmokeVerification v = m.Verify(b); PureAssert.IsFalse(v.NativeInGamePassed); PureAssert.AreEqual(14, v.VerifiedScenarios); });
                    add("tampered-bytes-" + key, delegate { Dictionary<string, byte[]> b; NativeSmokeScenarioSpecModel m = Complete(out b); b[key] = Encoding.UTF8.GetBytes("tampered"); PureAssert.IsFalse(m.Verify(b).NativeInGamePassed); PureAssert.AreEqual(14, m.Verify(b).VerifiedScenarios); });
                    add("empty-bytes-" + key, delegate { Dictionary<string, byte[]> b; NativeSmokeScenarioSpecModel m = Complete(out b); b[key] = new byte[0]; PureAssert.IsFalse(m.Verify(b).NativeInGamePassed); });
                    add("missing-manifest-" + key, delegate { NativeSmokeScenarioSpecModel m = new NativeSmokeScenarioSpecModel(0); Dictionary<string, byte[]> b = new Dictionary<string, byte[]>(); foreach (NativeSmokeScenario s in m.Scenarios) { m.ClaimNativePass(s.Id); foreach (string r in s.RequiredEvidence) { string k = s.Id + "/" + r; if (k == key) continue; byte[] bytes = Encoding.UTF8.GetBytes(k); b.Add(k, bytes); m.AddEvidence(new NativeSmokeEvidence(s.Id, r, NativeSmokeScenarioSpecModel.ComputeSha256(bytes))); } } PureAssert.IsFalse(m.Verify(b).NativeInGamePassed); PureAssert.AreEqual(14, m.Verify(b).VerifiedScenarios); });
                }
            }
            for (int i = 0; i < 20; i++) { int count = i; add("xml-roundtrip-offline-" + count, delegate { NativeSmokeScenarioSpecModel m = new NativeSmokeScenarioSpecModel(count); string xml = NativeSmokeSpecXmlCodec.Serialize(m); NativeSmokeScenarioSpecModel copy = NativeSmokeSpecXmlCodec.Deserialize(xml); PureAssert.AreEqual(count, copy.PureOfflinePassed); PureAssert.AreEqual(xml, NativeSmokeSpecXmlCodec.Serialize(copy)); PureAssert.IsFalse(copy.Verify(new Dictionary<string, byte[]>()).NativeInGamePassed); }); }
            add("xml-complete-roundtrip", delegate { Dictionary<string, byte[]> b; NativeSmokeScenarioSpecModel m = Complete(out b); string xml = NativeSmokeSpecXmlCodec.Serialize(m); NativeSmokeScenarioSpecModel copy = NativeSmokeSpecXmlCodec.Deserialize(xml); PureAssert.AreEqual(xml, NativeSmokeSpecXmlCodec.Serialize(copy)); PureAssert.AreEqual(NativeSmokeSpecXmlCodec.StateDigest(m), NativeSmokeSpecXmlCodec.StateDigest(copy)); PureAssert.IsTrue(copy.Verify(b).NativeInGamePassed); });
            string fullXml = NativeSmokeSpecXmlCodec.Serialize(complete);
            string digest = NativeSmokeSpecXmlCodec.StateDigest(complete);
            for (int i = 0; i < 32; i++) { int index = i; add("xml-digest-tamper-" + index, delegate { char c = digest[index] == '0' ? '1' : '0'; string changed = digest.Substring(0, index) + c + digest.Substring(index + 1); PureAssert.Throws<FormatException>(delegate { NativeSmokeSpecXmlCodec.Deserialize(ReplaceFirst(fullXml, digest, changed)); }); }); }
            string[,] edits = { { "offlinePassed=\"7457\"", "offlinePassed=\"7458\"" }, { "version=\"1\"", "version=\"2\"" }, { "game=\"1.7.5033 rev1153\"", "game=\"1.6\"" }, { "offlinePassed=\"7457\"", "offlinePassed=\"-1\"" }, { "offlinePassed=\"7457\"", "offlinePassed=\"07457\"" }, { "<Pass ", "<Unknown " }, { "role=\"log\"", "role=\"other\"" }, { "scenario=\"all-four\"", "scenario=\"unknown\"" }, { "<NativeSmokeSpec ", "<NativeSmokeSpec extra=\"x\" " }, { "<NativeSmokeEnvelope ", "<NativeSmokeEnvelope extra=\"x\" " }, { "<Evidence ", "<Evidence extra=\"x\" " }, { "<Pass ", "<Pass extra=\"x\" " }, { "</NativeSmokeSpec>", "<Unknown /></NativeSmokeSpec>" }, { "</NativeSmokeSpec>", "text</NativeSmokeSpec>" }, { "<NativeSmokeSpec ", "<!--comment--><NativeSmokeSpec " } };
            for (int i = 0; i < edits.GetLength(0); i++) { int index = i; add("xml-structure-tamper-" + index, delegate { string bad = ReplaceFirst(fullXml, edits[index, 0], edits[index, 1]); PureAssert.Throws<Exception>(delegate { NativeSmokeSpecXmlCodec.Deserialize(bad); }); }); }
            add("xml-dtd-rejected", delegate { PureAssert.Throws<XmlException>(delegate { NativeSmokeSpecXmlCodec.Deserialize("<!DOCTYPE x [<!ENTITY e 'x'>]>" + fullXml); }); });
            add("xml-null-rejected", delegate { PureAssert.Throws<ArgumentNullException>(delegate { NativeSmokeSpecXmlCodec.Deserialize(null); }); });
        }
    }
}
