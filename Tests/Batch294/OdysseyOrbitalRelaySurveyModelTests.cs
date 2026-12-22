using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.IO;
using Inheritance.World;

public static class OdysseyOrbitalRelaySurveyModelTests
{
    static int passed, failed;
    static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (ArgumentException) { Check(true, name); } catch (FormatException) { Check(true, name); } catch (XmlException) { Check(true, name); } }
    static string Hash(string s) { using (SHA256 h = SHA256.Create()) { StringBuilder b = new StringBuilder(); foreach (byte v in h.ComputeHash(Encoding.UTF8.GetBytes(s))) b.Append(v.ToString("x2")); return b.ToString(); } }
    static string Envelope(string payload) { return "<ledger digest=\"" + Hash(payload) + "\">" + payload + "</ledger>"; }
    static void Main() {
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        List<OrbitalSurveyRecovery> entries = new List<OrbitalSurveyRecovery>();
        for (int i = 0; i < cultures.Length; i++) entries.Add(new OrbitalSurveyRecovery("s" + i, "r" + i, cultures[i], i));
        for (int mask = 0; mask < 16; mask++) {
            List<string> packs = new List<string>(); for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) packs.Add(dlcs[j]);
            OdysseyOrbitalRelaySurveyModel m = new OdysseyOrbitalRelaySurveyModel(packs, entries);
            Check(m.UsesOrbitalSurvey == ((mask & 8) != 0), "orbital " + mask);
            Check(m.SurveyMethod == (((mask & 8) != 0) ? "Orbital" : "Ground"), "method " + mask);
            OdysseyOrbitalRelaySurveyModel copy = OdysseyOrbitalRelaySurveyModel.FromXml(m.ToXml());
            Check(copy.ToXml() == m.ToXml() && copy.Digest == m.Digest, "xml exact " + mask);
            Check(copy.Recoveries.Count == 6 && copy.Dlcs.Count == packs.Count, "counts " + mask);
            for (int j = 0; j < 6; j++) { OrbitalSurveyRecovery e = copy.Recoveries[j]; Check(e.SiteId == "s" + j && e.RelicId == "r" + j && e.Culture == cultures[j] && e.Tick == j, "fields " + mask + ":" + j); }
        }
        OdysseyOrbitalRelaySurveyModel empty = new OdysseyOrbitalRelaySurveyModel(new string[0], new OrbitalSurveyRecovery[0]);
        OdysseyOrbitalRelaySurveyModel added = empty.RecordRecovery(new OrbitalSurveyRecovery(new string('a', 128), "A-_.9", "Forge", Int32.MaxValue));
        Check(empty.Recoveries.Count == 0 && added.Recoveries.Count == 1, "immutable append");
        Check(OdysseyOrbitalRelaySurveyModel.FromXml(added.ToXml()).ToXml() == added.ToXml(), "boundary round trip");
        Reject(delegate { new OrbitalSurveyRecovery(null, "r", "Forge", 0); }, "null site");
        Reject(delegate { new OrbitalSurveyRecovery("", "r", "Forge", 0); }, "empty site");
        Reject(delegate { new OrbitalSurveyRecovery(new string('a', 129), "r", "Forge", 0); }, "long site");
        Reject(delegate { new OrbitalSurveyRecovery("bad space", "r", "Forge", 0); }, "bad site");
        Reject(delegate { new OrbitalSurveyRecovery("s", null, "Forge", 0); }, "null relic");
        Reject(delegate { new OrbitalSurveyRecovery("s", "r", "Anomaly", 0); }, "bad culture");
        Reject(delegate { new OrbitalSurveyRecovery("s", "r", null, 0); }, "null culture");
        Reject(delegate { new OrbitalSurveyRecovery("s", "r", "Forge", -1); }, "negative tick");
        Reject(delegate { new OdysseyOrbitalRelaySurveyModel(null, entries); }, "null packs");
        Reject(delegate { new OdysseyOrbitalRelaySurveyModel(dlcs, null); }, "null entries");
        Reject(delegate { new OdysseyOrbitalRelaySurveyModel(new string[] { "Anomaly" }, entries); }, "anomaly");
        Reject(delegate { new OdysseyOrbitalRelaySurveyModel(new string[] { null }, entries); }, "null pack");
        Reject(delegate { new OdysseyOrbitalRelaySurveyModel(new string[] { "Odyssey", "Odyssey" }, entries); }, "duplicate pack");
        Reject(delegate { new OdysseyOrbitalRelaySurveyModel(dlcs, new OrbitalSurveyRecovery[] { null }); }, "null entry");
        Reject(delegate { empty.RecordRecovery(null); }, "null append");
        Reject(delegate { added.RecordRecovery(new OrbitalSurveyRecovery(new string('a', 128), "other", "Forge", 0)); }, "duplicate site");
        Reject(delegate { added.RecordRecovery(new OrbitalSurveyRecovery("other", "A-_.9", "Forge", 0)); }, "duplicate relic");
        string xml = new OdysseyOrbitalRelaySurveyModel(new string[] { "Odyssey" }, new OrbitalSurveyRecovery[] { entries[0] }).ToXml();
        int start = xml.IndexOf("<survey", StringComparison.Ordinal); int end = xml.IndexOf("</ledger>", StringComparison.Ordinal); string payload = xml.Substring(start, end - start);
        string[] mutations = { payload.Replace("version=\"1\"", "version=\"2\""), payload.Replace("version=\"1\"", "version=\"1\" extra=\"x\""), payload.Replace("name=\"Odyssey\"", "name=\"Anomaly\""), payload.Replace("name=\"Odyssey\"", "name=\"Odyssey\" extra=\"x\""), payload.Replace("<dlc ", "<bad "), payload.Replace("culture=\"Starmound\"", "culture=\"Unknown\""), payload.Replace("tick=\"0\"", "tick=\"-1\""), payload.Replace("tick=\"0\"", "tick=\"2147483648\""), payload.Replace("site=\"s0\"", "site=\"bad space\""), payload.Replace("relic=\"r0\"", "other=\"r0\""), payload.Replace("<recovery ", "<bad "), payload.Replace("</survey>", "<unexpected /></survey>"), payload.Replace("</survey>", "<dlc name=\"Odyssey\" /></survey>"), payload.Replace("</survey>", "<recovery site=\"s0\" relic=\"r2\" culture=\"Forge\" tick=\"0\" /></survey>") };
        for (int i = 0; i < mutations.Length; i++) { string changed = Envelope(mutations[i]); int n = i; Reject(delegate { OdysseyOrbitalRelaySurveyModel.FromXml(changed); }, "rehashed mutation " + n); }
        Reject(delegate { OdysseyOrbitalRelaySurveyModel.FromXml(xml.Replace("digest=\"", "digest=\"0")); }, "digest mismatch");
        Reject(delegate { OdysseyOrbitalRelaySurveyModel.FromXml("<!DOCTYPE ledger [<!ENTITY x 'x'>]>" + xml); }, "DTD");
        Reject(delegate { OdysseyOrbitalRelaySurveyModel.FromXml(null); }, "null XML");
        Console.WriteLine("passed=" + passed + " failed=" + failed); if (failed != 0) Environment.ExitCode = 1;
    }
}
