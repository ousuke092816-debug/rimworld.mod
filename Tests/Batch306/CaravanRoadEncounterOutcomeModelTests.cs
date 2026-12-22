using System;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using Inheritance.World;

public static class CaravanRoadEncounterOutcomeModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action a, string name) { try { a(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static CaravanEncounterChoice C(CaravanEncounterTerrain t, int p, int r, int l) { return new CaravanEncounterChoice(t, p, r, l); }
    static CaravanEncounterChoice[] Choices() { return new CaravanEncounterChoice[] { C(CaravanEncounterTerrain.Ruins, 10000, 1000000, 0), C(CaravanEncounterTerrain.Road, 0, 0, 1000000), C(CaravanEncounterTerrain.Wilderness, 5000, 200, 100) }; }
    static CaravanRoadEncounterOutcomeModel Model(string id, string[] dlcs) { return new CaravanRoadEncounterOutcomeModel(id, dlcs, Choices()); }
    static string Rehash(string xml) {
        int start = xml.IndexOf('>') + 1; int end = xml.LastIndexOf("</caravanEncounter>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start); byte[] hash;
        using (SHA256 s = SHA256.Create()) hash = s.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder(); foreach (byte v in hash) b.Append(v.ToString("x2"));
        return "<caravanEncounter digest=\"" + b.ToString() + "\">" + payload + "</caravanEncounter>";
    }
    static void Main() {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<string> d = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) d.Add(names[i]);
            CaravanRoadEncounterOutcomeModel m = Model("id & <test>", d.ToArray()); string xml = m.ToXml(); CaravanRoadEncounterOutcomeModel n = CaravanRoadEncounterOutcomeModel.FromXml(xml);
            Check(xml == n.ToXml(), "roundtrip " + mask); Check(m.Digest == n.Digest, "digest " + mask); Check(n.Dlcs.Count == d.Count, "dlcs " + mask);
            Check(n.Choices.Count == 3 && n.Choices[0].Terrain == CaravanEncounterTerrain.Road && n.Choices[1].Terrain == CaravanEncounterTerrain.Wilderness && n.Choices[2].Terrain == CaravanEncounterTerrain.Ruins, "order " + mask);
            Check(n.Choices[0].ExpectedReward == 0m && n.Choices[0].ExpectedLoss == 1000000m && n.Choices[0].ExpectedNet == -1000000m, "zero " + mask);
            Check(n.Choices[1].ExpectedReward == 100m && n.Choices[1].ExpectedLoss == 50m && n.Choices[1].ExpectedNet == 50m, "middle " + mask);
            Check(n.Choices[2].ExpectedReward == 1000000m && n.Choices[2].ExpectedLoss == 0m && n.Choices[2].ExpectedNet == 1000000m, "maximum " + mask);
        }
        Reject(delegate { C((CaravanEncounterTerrain)(-1), 0, 0, 0); }, "terrain low");
        Reject(delegate { C((CaravanEncounterTerrain)3, 0, 0, 0); }, "terrain high");
        Reject(delegate { C(0, -1, 0, 0); }, "prob low"); Reject(delegate { C(0, 10001, 0, 0); }, "prob high");
        Reject(delegate { C(0, 0, -1, 0); }, "reward low"); Reject(delegate { C(0, 0, 1000001, 0); }, "reward high");
        Reject(delegate { C(0, 0, 0, -1); }, "loss low"); Reject(delegate { C(0, 0, 0, 1000001); }, "loss high");
        Check(Model(new string('x', 128), new string[0]).EncounterId.Length == 128, "id max");
        Reject(delegate { Model(new string('x', 129), new string[0]); }, "id too long");
        foreach (string id in new string[] { null, "", " ", " x", "x ", "x\u0001" }) { string value = id; Reject(delegate { Model(value, new string[0]); }, "id invalid"); }
        Reject(delegate { Model("x", null); }, "null dlcs"); Reject(delegate { Model("x", new string[] { "Anomaly" }); }, "Anomaly");
        Reject(delegate { Model("x", new string[] { null }); }, "null dlc"); Reject(delegate { Model("x", new string[] { "royalty" }); }, "case"); Reject(delegate { Model("x", new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { new CaravanRoadEncounterOutcomeModel("x", new string[0], null); }, "null choices");
        Reject(delegate { new CaravanRoadEncounterOutcomeModel("x", new string[0], new CaravanEncounterChoice[0]); }, "missing choices");
        Reject(delegate { new CaravanRoadEncounterOutcomeModel("x", new string[0], new CaravanEncounterChoice[] { null }); }, "null choice");
        Reject(delegate { new CaravanRoadEncounterOutcomeModel("x", new string[0], new CaravanEncounterChoice[] { Choices()[0], Choices()[0], Choices()[1] }); }, "duplicate choice");
        string valid = Model("abc", names).ToXml();
        string[,] mutations = {
            { "id=\"abc\"", "id=\"abc\" extra=\"1\"" }, { "<encounter ", "<bad " }, { "</encounter>", "</bad>" },
            { "<dlcs>", "<dlcs extra=\"1\">" }, { "<dlc name=\"Biotech\"", "<dlc name=\"Anomaly\"" },
            { "<dlc name=\"Biotech\"", "<dlc name=\"Royalty\"" }, { "<dlc name=\"Biotech\"", "<bad name=\"Biotech\"" },
            { "<choices>", "<choices extra=\"1\">" }, { "terrain=\"Road\"", "terrain=\"Ocean\"" },
            { "success=\"0\"", "success=\"10001\"" }, { "reward=\"0\"", "reward=\"1000001\"" },
            { "loss=\"1000000\"", "loss=\"1000001\"" }, { "success=\"0\"", "success=\"-1\"" },
            { "success=\"0\"", "success=\" 0\"" }, { "terrain=\"Road\"", "terrain=\"Ruins\"" },
            { "<choice terrain=\"Road\"", "<choice extra=\"1\" terrain=\"Road\"" },
            { "<choices>", "<choices><unexpected />" }, { "<dlcs>", "<dlcs><unexpected />" },
            { "<choices>", "<choices>text" }, { "<dlcs>", "<dlcs><!--comment-->" }
        };
        for (int i = 0; i < mutations.GetLength(0); i++) { string a = mutations[i, 0], b = mutations[i, 1]; Check(valid.Contains(a), "mutation anchor " + i); string changed = Rehash(valid.Replace(a, b)); Reject(delegate { CaravanRoadEncounterOutcomeModel.FromXml(changed); }, "rehash mutation " + i); }
        Reject(delegate { CaravanRoadEncounterOutcomeModel.FromXml(valid.Replace("id=\"abc\"", "id=\"def\"")); }, "digest mismatch");
        Reject(delegate { CaravanRoadEncounterOutcomeModel.FromXml("<!DOCTYPE caravanEncounter [<!ENTITY e 'x'>]>" + valid); }, "DTD");
        Reject(delegate { CaravanRoadEncounterOutcomeModel.FromXml(null); }, "null xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); if (failed != 0) Environment.ExitCode = 1;
    }
}
