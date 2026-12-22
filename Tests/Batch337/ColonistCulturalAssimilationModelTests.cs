using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

public static class ColonistCulturalAssimilationModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static ColonistCulturalAssimilationModel Make(int a, int h, int l, bool p) { return new ColonistCulturalAssimilationModel("pawn", "Starmound", p, a, h, l, new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" }); }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf('<', 1); int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload)); StringBuilder digest = new StringBuilder();
            foreach (byte b in bytes) digest.Append(b.ToString("x2"));
            return "<snapshot digest=\"" + digest + "\">" + payload + "</snapshot>";
        }
    }
    public static int Main()
    {
        ColonistCulturalAssimilationModel m = Make(50, 50, 50, false);
        Check(m.ColonistId == "pawn" && m.OriginCulture == "Starmound" && !m.IsPrisoner, "identity");
        Check(m.Dlcs.Count == 4 && m.Dlcs[0] == "Biotech" && m.Dlcs[3] == "Royalty", "sorted DLC");
        Reject(delegate { m.Dlcs.Add("Royalty"); }, "readonly DLC");
        for (int mask = 0; mask < 16; mask++)
        {
            string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" }; List<string> dlcs = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(names[i]);
            ColonistCulturalAssimilationModel x = new ColonistCulturalAssimilationModel("p", "c", false, 0, 100, 0, dlcs);
            string xml = x.ToXml(); ColonistCulturalAssimilationModel y = ColonistCulturalAssimilationModel.FromXml(xml);
            Check(y.ToXml() == xml && y.Dlcs.Count == dlcs.Count && y.HomesicknessMood == -10, "DLC roundtrip " + mask);
        }
        int[] values = { 0, 1, 19, 20, 24, 25, 39, 40, 49, 50, 59, 80, 99, 100 };
        foreach (bool prisoner in new bool[] { false, true }) foreach (int contact in values) foreach (int support in values)
        {
            ColonistCulturalAssimilationModel x = Make(50, 50, 50, prisoner).AdvanceDay(contact, support);
            int gain = (contact + support) / 40; if (prisoner) gain /= 2;
            Check(x.Assimilation == 50 + gain && x.Homesickness == 50 - support / 20 + (100 - contact) / 50 && x.Loyalty == 50, "day");
        }
        foreach (int quality in values)
        {
            ColonistCulturalAssimilationModel x = m.ParticipateInRitual(quality);
            Check(x.Assimilation == 50 + quality / 25 && x.Homesickness == 50 - quality / 20 && x.Loyalty == 50 + (quality - 50) / 10, "ritual");
        }
        Check(Make(100, 0, 100, false).AdvanceDay(100, 100).Assimilation == 100, "day upper clamp");
        Check(Make(0, 0, 0, false).AdvanceDay(100, 100).Homesickness == 0, "day lower clamp");
        Check(Make(0, 100, 0, false).AdvanceDay(0, 0).Homesickness == 100, "day upper home clamp");
        Check(Make(100, 0, 100, false).ParticipateInRitual(100).Loyalty == 100, "ritual upper clamp");
        Check(Make(0, 0, 0, false).ParticipateInRitual(0).Loyalty == 0, "ritual lower clamp");
        Check(m.Assimilation == 50 && m.Homesickness == 50 && m.Loyalty == 50, "immutable");
        foreach (int bad in new int[] { -1, 101, Int32.MinValue, Int32.MaxValue })
        {
            Reject(delegate { Make(bad, 0, 0, false); }, "bad assimilation"); Reject(delegate { Make(0, bad, 0, false); }, "bad homesickness"); Reject(delegate { Make(0, 0, bad, false); }, "bad loyalty");
            Reject(delegate { m.AdvanceDay(bad, 0); }, "bad contact"); Reject(delegate { m.AdvanceDay(0, bad); }, "bad support"); Reject(delegate { m.ParticipateInRitual(bad); }, "bad quality");
        }
        foreach (string bad in new string[] { null, "", " ", " x", "x ", "x\u0001" })
        {
            Reject(delegate { new ColonistCulturalAssimilationModel(bad, "c", false, 0, 0, 0, new string[0]); }, "bad id");
            Reject(delegate { new ColonistCulturalAssimilationModel("p", bad, false, 0, 0, 0, new string[0]); }, "bad culture");
        }
        Reject(delegate { new ColonistCulturalAssimilationModel("p", "c", false, 0, 0, 0, null); }, "null DLC");
        foreach (string bad in new string[] { null, "", "Anomaly", "royalty", "Royalty ", "Unknown" }) Reject(delegate { new ColonistCulturalAssimilationModel("p", "c", false, 0, 0, 0, new string[] { bad }); }, "unsupported DLC");
        Reject(delegate { new ColonistCulturalAssimilationModel("p", "c", false, 0, 0, 0, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        string normal = m.ToXml(); ColonistCulturalAssimilationModel round = ColonistCulturalAssimilationModel.FromXml(normal);
        Check(round.ToXml() == normal && round.IntegrityDigest() == m.IntegrityDigest() && round.ColonistId == m.ColonistId && round.OriginCulture == m.OriginCulture && round.IsPrisoner == m.IsPrisoner && round.Assimilation == m.Assimilation && round.Homesickness == m.Homesickness && round.Loyalty == m.Loyalty, "full roundtrip");
        string[] mutations = { "version=\"2\"", "colonist=\" \"", "culture=\" \"", "prisoner=\"maybe\"", "assimilation=\"101\"", "homesickness=\"-1\"", "loyalty=\"101\"" };
        string[] originals = { "version=\"1\"", "colonist=\"pawn\"", "culture=\"Starmound\"", "prisoner=\"false\"", "assimilation=\"50\"", "homesickness=\"50\"", "loyalty=\"50\"" };
        for (int i = 0; i < mutations.Length; i++) { string mutated = Rehash(normal.Replace(originals[i], mutations[i])); Reject(delegate { ColonistCulturalAssimilationModel.FromXml(mutated); }, "rehash attribute"); }
        foreach (string replacement in new string[] { "<dlc>Anomaly</dlc>", "<dlc>Unknown</dlc>", "<dlc extra=\"1\">Biotech</dlc>", "<other>Biotech</other>", "<dlc><nested /></dlc>", "<dlc>Royalty</dlc>" })
        { string mutated = Rehash(normal.Replace("<dlc>Biotech</dlc>", replacement)); Reject(delegate { ColonistCulturalAssimilationModel.FromXml(mutated); }, "rehash element"); }
        Reject(delegate { ColonistCulturalAssimilationModel.FromXml(normal.Replace("loyalty=\"50\"", "loyalty=\"51\"")); }, "digest mismatch");
        Reject(delegate { ColonistCulturalAssimilationModel.FromXml("<!DOCTYPE snapshot [<!ENTITY e 'x'>]>" + normal); }, "DTD");
        Reject(delegate { ColonistCulturalAssimilationModel.FromXml(null); }, "null xml"); Reject(delegate { ColonistCulturalAssimilationModel.FromXml(""); }, "empty xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
