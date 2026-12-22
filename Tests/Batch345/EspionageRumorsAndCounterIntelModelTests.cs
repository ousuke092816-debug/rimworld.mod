using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class EspionageRumorsAndCounterIntelModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static string Sign(string payload) {
        using (SHA256 sha = SHA256.Create()) {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2"));
            return "<snapshot sha256=\"" + b.ToString() + "\">" + payload + "</snapshot>";
        }
    }
    static EspionageRumorsAndCounterIntelModel Make(int c, bool dbl) {
        return new EspionageRumorsAndCounterIntelModel(new string[] { "Odyssey", "Royalty", "Biotech", "Ideology" },
            new EspionageAgent[] { new EspionageAgent("z", 8000, 6000, 4000, dbl), new EspionageAgent("a", 0, 0, 0, false) }, c);
    }
    public static int Main() {
        EspionageRumorsAndCounterIntelModel m = Make(5000, true);
        Check(m.Dlcs.Count == 4 && m.Dlcs[0] == "Biotech" && m.Dlcs[3] == "Royalty", "DLC ordering");
        Check(m.Agents.Count == 2 && m.Agents[0].Id == "a", "agent ordering");
        EspionageAssessment a = m.Assess("z", 4000, 3665, 4332);
        Check(a.RumorTruthProbability == 5000, "truth"); Check(a.CaptureProbability == 3666, "capture");
        Check(a.DetectionProbability == 4333, "detection"); Check(a.Captured && a.DoubleAgentExposed, "below thresholds");
        a = m.Assess("z", 4000, 3666, 4333); Check(!a.Captured && !a.DoubleAgentExposed, "equal thresholds");
        Check(!Make(5000, false).Assess("z", 4000, 0, 0).DoubleAgentExposed, "non double agent");
        EspionageRumorsAndCounterIntelModel lo = new EspionageRumorsAndCounterIntelModel(new string[0], new EspionageAgent[] { new EspionageAgent("x", 10000, 10000, 0, true) }, 0);
        a = lo.Assess("x", 0, 0, 0); Check(a.RumorTruthProbability == 5000 && a.CaptureProbability == 0 && a.DetectionProbability == 0 && !a.Captured && !a.DoubleAgentExposed, "zero probabilities");
        EspionageRumorsAndCounterIntelModel hi = new EspionageRumorsAndCounterIntelModel(new string[0], new EspionageAgent[] { new EspionageAgent("x", 0, 0, 10000, true) }, 10000);
        a = hi.Assess("x", 10000, 9999, 9999); Check(a.RumorTruthProbability == 5000 && a.CaptureProbability == 10000 && a.DetectionProbability == 10000 && a.Captured && a.DoubleAgentExposed, "maximum probabilities");
        for (int mask = 0; mask < 16; mask++) {
            string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" }; List<string> ds = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) ds.Add(names[i]);
            EspionageRumorsAndCounterIntelModel n = new EspionageRumorsAndCounterIntelModel(ds, new EspionageAgent[0], mask);
            Check(EspionageRumorsAndCounterIntelModel.FromXml(n.ToXml()).ToXml() == n.ToXml(), "DLC roundtrip " + mask);
        }
        string xml = m.ToXml(); EspionageRumorsAndCounterIntelModel copy = EspionageRumorsAndCounterIntelModel.FromXml(xml);
        Check(copy.ToXml() == xml && copy.Digest() == m.Digest(), "full XML roundtrip");
        Check(copy.CounterIntel == 5000 && copy.Agents[1].Network == 8000 && copy.Agents[1].Reliability == 6000 && copy.Agents[1].Exposure == 4000 && copy.Agents[1].DoubleAgent, "all fields roundtrip");
        Reject(delegate { new EspionageAgent(null, 0, 0, 0, false); }, "null id");
        Reject(delegate { new EspionageAgent("", 0, 0, 0, false); }, "empty id");
        Reject(delegate { new EspionageAgent(" x", 0, 0, 0, false); }, "trim id");
        Reject(delegate { new EspionageAgent(new string('a', 129), 0, 0, 0, false); }, "long id");
        Check(new EspionageAgent(new string('a', 128), 0, 10000, 0, false).Id.Length == 128, "max id");
        Reject(delegate { new EspionageAgent("x\u0001", 0, 0, 0, false); }, "invalid XML id");
        Reject(delegate { new EspionageAgent("x", -1, 0, 0, false); }, "network low");
        Reject(delegate { new EspionageAgent("x", 10001, 0, 0, false); }, "network high");
        Reject(delegate { new EspionageAgent("x", 0, -1, 0, false); }, "reliability low");
        Reject(delegate { new EspionageAgent("x", 0, 10001, 0, false); }, "reliability high");
        Reject(delegate { new EspionageAgent("x", 0, 0, -1, false); }, "exposure low");
        Reject(delegate { new EspionageAgent("x", 0, 0, 10001, false); }, "exposure high");
        Reject(delegate { new EspionageRumorsAndCounterIntelModel(null, new EspionageAgent[0], 0); }, "null dlcs");
        Reject(delegate { new EspionageRumorsAndCounterIntelModel(new string[0], null, 0); }, "null agents");
        Reject(delegate { new EspionageRumorsAndCounterIntelModel(new string[] { "Anomaly" }, new EspionageAgent[0], 0); }, "unsupported DLC");
        Reject(delegate { new EspionageRumorsAndCounterIntelModel(new string[] { "Royalty", "Royalty" }, new EspionageAgent[0], 0); }, "duplicate DLC");
        Reject(delegate { new EspionageRumorsAndCounterIntelModel(new string[0], new EspionageAgent[] { null }, 0); }, "null agent");
        Reject(delegate { new EspionageRumorsAndCounterIntelModel(new string[0], new EspionageAgent[] { m.Agents[0], m.Agents[0] }, 0); }, "duplicate agent");
        Reject(delegate { Make(-1, true); }, "counter low"); Reject(delegate { Make(10001, true); }, "counter high");
        Reject(delegate { m.Assess("unknown", 0, 0, 0); }, "unknown agent");
        Reject(delegate { m.Assess("z", -1, 0, 0); }, "prior low"); Reject(delegate { m.Assess("z", 10001, 0, 0); }, "prior high");
        Reject(delegate { m.Assess("z", 0, -1, 0); }, "capture roll low"); Reject(delegate { m.Assess("z", 0, 10000, 0); }, "capture roll high");
        Reject(delegate { m.Assess("z", 0, 0, -1); }, "detection roll low"); Reject(delegate { m.Assess("z", 0, 0, 10000); }, "detection roll high");
        string payload = xml.Substring(xml.IndexOf('>') + 1); payload = payload.Substring(0, payload.Length - "</snapshot>".Length);
        string[] mutants = {
            payload.Replace("version=\"1\"", "version=\"2\""), payload.Replace("counterIntel=\"5000\"", "counterIntel=\"05000\""),
            payload.Replace("counterIntel=\"5000\"", "counterIntel=\"10001\""), payload.Replace("name=\"Biotech\"", "name=\"Anomaly\""),
            payload.Replace("name=\"Biotech\"", "name=\"Royalty\""), payload.Replace("doubleAgent=\"true\"", "doubleAgent=\"True\""),
            payload.Replace("network=\"8000\"", "network=\"-1\""), payload.Replace("reliability=\"6000\"", "reliability=\"10001\""),
            payload.Replace("exposure=\"4000\"", "exposure=\"4001\" extra=\"x\""), payload.Replace("id=\"z\"", "id=\"a\""),
            payload.Replace("<dlc name=\"Biotech\" />", "<bad />"), payload.Replace("<agent id=\"z\"", "<agent extra=\"1\" id=\"z\""),
            payload.Replace("<espionage ", "<espionage extra=\"x\" "), payload.Replace("<dlc name=\"Biotech\" />", "<dlc name=\"Biotech\">text</dlc>")
        };
        for (int i = 0; i < mutants.Length; i++) { string mutated = mutants[i]; Check(mutated != payload, "mutation applied " + i); Reject(delegate { EspionageRumorsAndCounterIntelModel.FromXml(Sign(mutated)); }, "signed mutation " + i); }
        Reject(delegate { EspionageRumorsAndCounterIntelModel.FromXml(xml.Replace("sha256=\"", "sha256=\"0")); }, "digest mismatch");
        Reject(delegate { EspionageRumorsAndCounterIntelModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'test'>]>" + xml); }, "DTD");
        Reject(delegate { EspionageRumorsAndCounterIntelModel.FromXml(null); }, "null XML");
        Console.WriteLine("passed=" + passed + " failed=" + failed); return failed == 0 ? 0 : 1;
    }
}
