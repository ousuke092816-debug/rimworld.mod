using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.IO;
using Inheritance.World;

public static class CityLandmarkAndArchitectureSynergyModelTests
{
    static int passed, failed;
    static string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    static string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static List<LandmarkArchitectureBonus> Entries()
    {
        List<LandmarkArchitectureBonus> list = new List<LandmarkArchitectureBonus>();
        foreach (string c in cultures) for (int t = 0; t <= 4; t++) list.Add(new LandmarkArchitectureBonus(c, t, t * 100m, t * 20m, t * 10m));
        return list;
    }
    static string Rehash(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
        using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
        string payload = doc.DocumentElement.FirstChild.OuterXml;
        using (SHA256 sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload)); StringBuilder b = new StringBuilder();
            foreach (byte v in hash) b.Append(v.ToString("x2"));
            doc.DocumentElement.SetAttribute("digest", b.ToString());
        }
        return doc.OuterXml;
    }
    public static int Main()
    {
        CityLandmarkAndArchitectureSynergyModel m = new CityLandmarkAndArchitectureSynergyModel(Entries(), packs);
        foreach (string c in cultures) for (int t = 1; t <= 4; t++)
        {
            LandmarkArchitectureBonus b = m.Combined(c, t);
            Check(b.Culture == c && b.Tier == t && b.Comfort == t * 100m && b.Beauty == t * 20m && b.Insulation == t * 10m, c + t);
        }
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlc = new List<string>(); for (int i = 3; i >= 0; i--) if ((mask & (1 << i)) != 0) dlc.Add(packs[i]);
            CityLandmarkAndArchitectureSynergyModel x = new CityLandmarkAndArchitectureSynergyModel(Entries(), dlc);
            string xml = x.ToXml(); CityLandmarkAndArchitectureSynergyModel y = CityLandmarkAndArchitectureSynergyModel.FromXml(xml);
            Check(y.ToXml() == xml && y.Digest() == x.Digest(), "roundtrip " + mask);
            int n = 0; for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) { Check(y.Dlc[n] == packs[i], "dlc order"); n++; }
            Check(y.Entries.Count == 30 && y.Dlc.Count == n, "counts");
            for (int i = 0; i < 30; i++) { LandmarkArchitectureBonus a = x.Entries[i], b = y.Entries[i]; Check(a.Culture == b.Culture && a.Tier == b.Tier && a.Comfort == b.Comfort && a.Beauty == b.Beauty && a.Insulation == b.Insulation, "fields"); }
        }
        List<LandmarkArchitectureBonus> cap = Entries(); cap[0] = new LandmarkArchitectureBonus(cultures[0], 0, 500m, 500m, 500m);
        LandmarkArchitectureBonus capped = new CityLandmarkAndArchitectureSynergyModel(cap, packs).Combined(cultures[0], 4);
        Check(capped.Comfort == 500m && capped.Beauty == 500m && capped.Insulation == 500m, "cap");
        Check(new LandmarkArchitectureBonus(cultures[0], 0, 0m, 500m, 0m).Beauty == 500m, "boundaries");
        Reject(delegate { new LandmarkArchitectureBonus(null, 0, 0, 0, 0); }, "null culture");
        Reject(delegate { new LandmarkArchitectureBonus("bad", 0, 0, 0, 0); }, "unknown culture");
        foreach (int t in new int[] { -1, 5 }) { int v = t; Reject(delegate { new LandmarkArchitectureBonus(cultures[0], v, 0, 0, 0); }, "tier"); Reject(delegate { m.Combined(cultures[0], v); }, "combined tier"); }
        Reject(delegate { m.Combined(cultures[0], 0); }, "combined zero");
        Reject(delegate { m.Combined("bad", 1); }, "combined culture");
        foreach (decimal v in new decimal[] { -0.01m, 500.01m }) { decimal z = v; Reject(delegate { new LandmarkArchitectureBonus(cultures[0], 0, z, 0, 0); }, "comfort range"); Reject(delegate { new LandmarkArchitectureBonus(cultures[0], 0, 0, z, 0); }, "beauty range"); Reject(delegate { new LandmarkArchitectureBonus(cultures[0], 0, 0, 0, z); }, "insulation range"); }
        Reject(delegate { new CityLandmarkAndArchitectureSynergyModel(null, packs); }, "null entries");
        Reject(delegate { new CityLandmarkAndArchitectureSynergyModel(Entries(), null); }, "null dlc");
        List<LandmarkArchitectureBonus> missing = Entries(); missing.RemoveAt(0); Reject(delegate { new CityLandmarkAndArchitectureSynergyModel(missing, packs); }, "missing");
        List<LandmarkArchitectureBonus> duplicate = Entries(); duplicate.Add(duplicate[0]); Reject(delegate { new CityLandmarkAndArchitectureSynergyModel(duplicate, packs); }, "duplicate");
        List<LandmarkArchitectureBonus> nul = Entries(); nul[0] = null; Reject(delegate { new CityLandmarkAndArchitectureSynergyModel(nul, packs); }, "null entry");
        foreach (string p in new string[] { "Anomaly", "royalty", "", null }) { string bad = p; Reject(delegate { new CityLandmarkAndArchitectureSynergyModel(Entries(), new string[] { bad }); }, "invalid dlc"); }
        Reject(delegate { new CityLandmarkAndArchitectureSynergyModel(Entries(), new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        string good = m.ToXml();
        string[] mutations = {
            good.Replace("version=\"1\"", "version=\"2\""),
            good.Replace("version=\"1\"", "version=\"1\" extra=\"x\""),
            good.Replace("name=\"Royalty\"", "name=\"Anomaly\""),
            good.Replace("name=\"Royalty\"", "name=\"Royalty\" extra=\"x\""),
            good.Replace("culture=\"Starmound\"", "culture=\"Unknown\""),
            good.Replace("tier=\"0\"", "tier=\"5\""),
            good.Replace("comfort=\"0\"", "comfort=\"501\""),
            good.Replace("beauty=\"0\"", "beauty=\"-1\""),
            good.Replace("insulation=\"0\"", "insulation=\"no\""),
            good.Replace("<bonus ", "<unknown ").Replace("</bonus>", "</unknown>"),
            good.Replace("<dlc name=\"Royalty\" />", "<dlc name=\"Royalty\"><x /></dlc>"),
            good.Replace("<dlc name=\"Royalty\" />", "<dlc name=\"Royalty\" /><dlc name=\"Royalty\" />")
        };
        for (int i = 0; i < mutations.Length; i++) { string changed = mutations[i]; Check(changed != good, "mutation applied " + i); string hashed = Rehash(changed); Reject(delegate { CityLandmarkAndArchitectureSynergyModel.FromXml(hashed); }, "rehashed mutation " + i); }
        Reject(delegate { CityLandmarkAndArchitectureSynergyModel.FromXml(good.Replace("comfort=\"0\"", "comfort=\"1\"")); }, "digest mismatch");
        Reject(delegate { CityLandmarkAndArchitectureSynergyModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + good); }, "DTD");
        Reject(delegate { CityLandmarkAndArchitectureSynergyModel.FromXml(null); }, "null xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
