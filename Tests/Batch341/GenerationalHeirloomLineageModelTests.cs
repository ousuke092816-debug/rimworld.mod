using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

public static class GenerationalHeirloomLineageModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static GenerationalHeirloomLineageModel Make(string[] dlcs)
    {
        return new GenerationalHeirloomLineageModel("relic & <>", new HeirloomHolder[] { new HeirloomHolder("a", 1), new HeirloomHolder("b", 3) }, new HeirloomInscription[] { new HeirloomInscription("mark", 7) }, dlcs);
    }
    static string Signed(string payload)
    {
        using (SHA256 sha = SHA256.Create())
        {
            StringBuilder hash = new StringBuilder();
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash.Append(b.ToString("x2"));
            return "<heirloom sha256=\"" + hash + "\">" + payload + "</heirloom>";
        }
    }
    public static int Main()
    {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(names[i]);
            GenerationalHeirloomLineageModel m = Make(dlcs.ToArray());
            string xml = m.ToXml();
            GenerationalHeirloomLineageModel restored = GenerationalHeirloomLineageModel.FromXml(xml);
            Check(restored.ToXml() == xml, "round trip " + mask);
            Check(restored.Digest() == m.Digest() && restored.ResonanceBonusBasisPoints() == 170, "digest and resonance " + mask);
            Check(restored.Dlcs.Count == dlcs.Count && restored.Holders[1].Generation == 3 && restored.Inscriptions[0].Strength == 7, "fields " + mask);
        }
        Check(new HeirloomHolder("x", 1000000).Generation == 1000000, "generation maximum");
        Check(new HeirloomInscription("x", 100).Strength == 100, "strength maximum");
        Reject(delegate { new HeirloomHolder("x", 0); }, "generation zero");
        Reject(delegate { new HeirloomHolder("x", 1000001); }, "generation overflow");
        Reject(delegate { new HeirloomInscription("x", 0); }, "strength zero");
        Reject(delegate { new HeirloomInscription("x", 101); }, "strength overflow");
        foreach (string invalid in new string[] { null, "", " x", "x ", new string('x', 257), "x\u0001" })
        {
            string value = invalid;
            Reject(delegate { new HeirloomHolder(value, 1); }, "invalid id");
        }
        Reject(delegate { Make(new string[] { "Anomaly" }); }, "unsupported DLC");
        Reject(delegate { Make(new string[] { "royalty" }); }, "DLC case");
        Reject(delegate { Make(new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { new GenerationalHeirloomLineageModel("x", new HeirloomHolder[0], new HeirloomInscription[0], new string[0]); }, "empty history");
        Reject(delegate { new GenerationalHeirloomLineageModel("x", new HeirloomHolder[] { new HeirloomHolder("a", 1), new HeirloomHolder("a", 2) }, new HeirloomInscription[0], new string[0]); }, "duplicate holder");
        Reject(delegate { new GenerationalHeirloomLineageModel("x", new HeirloomHolder[] { new HeirloomHolder("a", 2), new HeirloomHolder("b", 2) }, new HeirloomInscription[0], new string[0]); }, "generation order");
        Reject(delegate { new GenerationalHeirloomLineageModel("x", new HeirloomHolder[] { new HeirloomHolder("a", 1) }, new HeirloomInscription[] { new HeirloomInscription("i", 1), new HeirloomInscription("i", 2) }, new string[0]); }, "duplicate inscription");
        List<HeirloomHolder> many = new List<HeirloomHolder>();
        for (int i = 1; i <= 102; i++) many.Add(new HeirloomHolder("h" + i, i));
        List<HeirloomInscription> marks = new List<HeirloomInscription>();
        for (int i = 0; i < 11; i++) marks.Add(new HeirloomInscription("i" + i, 100));
        Check(new GenerationalHeirloomLineageModel("x", many, new HeirloomInscription[0], new string[0]).ResonanceBonusBasisPoints() == 10000, "holder cap");
        Check(new GenerationalHeirloomLineageModel("x", many, marks, new string[0]).ResonanceBonusBasisPoints() == 20000, "total cap");
        string good = Make(new string[] { "Royalty" }).ToXml();
        string payload = good.Substring(good.IndexOf('>') + 1); payload = payload.Substring(0, payload.Length - "</heirloom>".Length);
        string[] bad = { payload.Replace("<lineage id=", "<lineage extra=\"x\" id="), payload.Replace("<dlcs>", "<dlcs extra=\"x\">"), payload.Replace("<holder id=", "<holder extra=\"x\" id="), payload.Replace("generation=\"1\"", "generation=\"01\""), payload.Replace("strength=\"7\"", "strength=\"101\""), payload.Replace("Royalty", "Anomaly"), payload.Replace("</holders>", "<extra /></holders>"), payload.Replace("<inscriptions>", "<unknown>" ).Replace("</inscriptions>", "</unknown>"), payload.Replace("<dlc>Royalty</dlc>", "<dlc>Royalty</dlc><dlc>Royalty</dlc>") };
        foreach (string mutation in bad) { string signed = Signed(mutation); Reject(delegate { GenerationalHeirloomLineageModel.FromXml(signed); }, "signed malformed payload"); }
        Reject(delegate { GenerationalHeirloomLineageModel.FromXml(good.Replace("Royalty", "Biotech")); }, "digest mismatch");
        Reject(delegate { GenerationalHeirloomLineageModel.FromXml("<!DOCTYPE heirloom [<!ENTITY x 'x'>]>" + good); }, "DTD");
        Reject(delegate { GenerationalHeirloomLineageModel.FromXml(null); }, "null XML");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
