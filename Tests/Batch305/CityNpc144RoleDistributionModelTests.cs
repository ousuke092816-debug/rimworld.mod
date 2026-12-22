using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class CityNpc144RoleDistributionModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static List<CityNpc144Entry> Entries() {
        List<CityNpc144Entry> a = new List<CityNpc144Entry>();
        for (int c = 0; c < 24; c++) for (int r = 0; r < 6; r++) a.Add(new CityNpc144Entry("city" + c.ToString("D2"), r, "npc" + c.ToString("D2") + r, 0, r - 3));
        return a;
    }
    static string Resign(string xml) {
        int start = xml.IndexOf("<distribution", StringComparison.Ordinal);
        int end = xml.IndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash.Append(b.ToString("x2"));
        return "<snapshot sha256=\"" + hash + "\">" + payload + "</snapshot>";
    }
    public static int Main() {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<string> packs = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) packs.Add(names[i]);
            CityNpc144RoleDistributionModel m = new CityNpc144RoleDistributionModel(Entries(), packs);
            string xml = m.ToXml(); CityNpc144RoleDistributionModel restored = CityNpc144RoleDistributionModel.FromXml(xml);
            Check(restored.ToXml() == xml && restored.Digest() == m.Digest(), "roundtrip " + mask);
            Check(restored.Entries.Count == 144 && restored.Dlcs.Count == packs.Count, "counts " + mask);
            for (int i = 0; i < 144; i++) { CityNpc144Entry a = m.Entries[i], b = restored.Entries[i]; Check(a.CityId == b.CityId && a.Role == b.Role && a.NpcId == b.NpcId && a.Generation == b.Generation && a.Goodwill == b.Goodwill, "fields"); }
        }
        CityNpc144RoleDistributionModel model = new CityNpc144RoleDistributionModel(Entries(), names);
        for (int c = 0; c < 24; c++) for (int r = 0; r < 6; r++) {
            string city = "city" + c.ToString("D2"); CityNpc144RoleDistributionModel next = model.Succeed(city, r, "successor", 100);
            Check(next.Entries[c * 6 + r].Generation == 1 && next.Entries[c * 6 + r].NpcId == "successor" && next.CityGoodwill(city) == -3 - (r - 3) + 100, "succession");
            Check(model.Entries[c * 6 + r].Generation == 0, "immutable");
        }
        Check(new CityNpc144Entry("a", 0, "b", 0, -100).Goodwill == -100, "minimum");
        Check(new CityNpc144Entry(new string('a', 128), 5, "b", 1000000, 100).Generation == 1000000, "maximum");
        Reject(delegate { new CityNpc144Entry(null, 0, "x", 0, 0); }, "null id");
        Reject(delegate { new CityNpc144Entry("", 0, "x", 0, 0); }, "empty id");
        Reject(delegate { new CityNpc144Entry(" a", 0, "x", 0, 0); }, "trim");
        Reject(delegate { new CityNpc144Entry(new string('a', 129), 0, "x", 0, 0); }, "long id");
        Reject(delegate { new CityNpc144Entry("a\n", 0, "x", 0, 0); }, "control");
        Reject(delegate { new CityNpc144Entry("a", -1, "x", 0, 0); }, "role low");
        Reject(delegate { new CityNpc144Entry("a", 6, "x", 0, 0); }, "role high");
        Reject(delegate { new CityNpc144Entry("a", 0, "x", -1, 0); }, "generation low");
        Reject(delegate { new CityNpc144Entry("a", 0, "x", 1000001, 0); }, "generation high");
        Reject(delegate { new CityNpc144Entry("a", 0, "x", 0, -101); }, "goodwill low");
        Reject(delegate { new CityNpc144Entry("a", 0, "x", 0, 101); }, "goodwill high");
        Reject(delegate { new CityNpc144RoleDistributionModel(null, names); }, "null entries");
        Reject(delegate { new CityNpc144RoleDistributionModel(Entries(), null); }, "null dlcs");
        Reject(delegate { new CityNpc144RoleDistributionModel(Entries(), new string[] { "Anomaly" }); }, "anomaly");
        Reject(delegate { new CityNpc144RoleDistributionModel(Entries(), new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { List<CityNpc144Entry> e = Entries(); e.RemoveAt(0); new CityNpc144RoleDistributionModel(e, names); }, "missing entry");
        Reject(delegate { List<CityNpc144Entry> e = Entries(); e[1] = e[0]; new CityNpc144RoleDistributionModel(e, names); }, "duplicate npc");
        Reject(delegate { List<CityNpc144Entry> e = Entries(); e[1] = new CityNpc144Entry("city00", 0, "unique", 0, 0); new CityNpc144RoleDistributionModel(e, names); }, "duplicate role");
        Reject(delegate { model.Succeed("unknown", 0, "new", 0); }, "unknown city");
        Reject(delegate { model.Succeed("city00", 0, "npc000", 0); }, "same successor");
        Reject(delegate { model.Succeed("city00", 0, "npc001", 0); }, "duplicate successor");
        Reject(delegate { model.CityGoodwill("unknown"); }, "unknown goodwill");
        string valid = model.ToXml();
        string[] changes = { valid.Replace("version=\"1\"", "version=\"2\""), valid.Replace("name=\"Royalty\"", "name=\"Anomaly\""), valid.Replace("role=\"0\"", "role=\"6\""), valid.Replace("generation=\"0\"", "generation=\"-1\""), valid.Replace("goodwill=\"-3\"", "goodwill=\"101\""), valid.Replace("<npc ", "<other "), valid.Replace("<npc ", "<npc extra=\"x\" "), valid.Replace("<dlc name=\"Royalty\" />", "<dlc name=\"Royalty\" /><dlc name=\"Royalty\" />") };
        foreach (string changed in changes) { string signed = Resign(changed); Reject(delegate { CityNpc144RoleDistributionModel.FromXml(signed); }, "resigned mutation"); }
        Reject(delegate { CityNpc144RoleDistributionModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + valid); }, "DTD");
        Reject(delegate { CityNpc144RoleDistributionModel.FromXml(valid.Replace("sha256=\"", "sha256=\"0")); }, "digest");
        Reject(delegate { CityNpc144RoleDistributionModel.FromXml(null); }, "null xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
