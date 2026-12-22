using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

internal static class Architecture24BlueprintWishlistModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception e) { Check(e is ArgumentException || e is FormatException || e is System.Xml.XmlException || e is OverflowException, name + " exception " + e.GetType().Name); } }
    static Architecture24Material M(string id, int amount) { return new Architecture24Material(id, amount); }
    static Architecture24Blueprint B(string id, string dlc, int count, params Architecture24Material[] items) { return new Architecture24Blueprint(id, dlc, count, items); }
    static Architecture24BlueprintWishlistModel Model(Architecture24Blueprint[] b, Architecture24Material[] i) { return new Architecture24BlueprintWishlistModel(b, i); }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf("<wishlist", StringComparison.Ordinal);
        int end = xml.IndexOf("</architecture24>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        string digest;
        using (SHA256 sha = SHA256.Create()) digest = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
        return "<architecture24 sha256=\"" + digest + "\">" + payload + "</architecture24>";
    }
    static void Main()
    {
        string[] dlcs = { "Core", "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string dlc in dlcs) { Architecture24Blueprint b = B("b", dlc, 1, M("steel", 1)); Check(b.RequiredDlc == dlc, "dlc " + dlc); }
        for (int mask = 0; mask < 16; mask++)
        {
            List<Architecture24Blueprint> list = new List<Architecture24Blueprint>();
            for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) list.Add(B("b" + j, dlcs[j + 1], j + 1, M("steel", 2)));
            Architecture24BlueprintWishlistModel v = Model(list.ToArray(), new Architecture24Material[] { M("steel", 3), M("wood", 7) });
            string xml = v.ToXml(); Architecture24BlueprintWishlistModel copy = Architecture24BlueprintWishlistModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest() == v.Digest(), "roundtrip " + mask);
            long need = 0; for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) need += 2 * (j + 1);
            Check(copy.Calculate()[0].Required == need && copy.Calculate()[0].Available == 3 && copy.Calculate()[0].Shortage == Math.Max(0, need - 3) && copy.Calculate()[0].Surplus == Math.Max(0, 3 - need), "balance " + mask);
            Check(copy.Calculate()[1].Id == "wood" && copy.Calculate()[1].Surplus == 7, "inventory only " + mask);
        }
        Architecture24BlueprintWishlistModel sorted = Model(new Architecture24Blueprint[] { B("z", "Core", 2, M("z", 3), M("a", 4)), B("a", "Biotech", 1, M("a", 2)) }, new Architecture24Material[] { M("z", 6), M("a", 12) });
        Check(sorted.Blueprints[0].Id == "a" && sorted.Blueprints[1].Materials[0].Id == "a" && sorted.Inventory[0].Id == "a", "sorting");
        Check(sorted.Calculate()[0].Required == 10 && sorted.Calculate()[0].Surplus == 2 && sorted.Calculate()[1].Shortage == 0, "aggregation and equality");
        Check(Model(new Architecture24Blueprint[0], new Architecture24Material[0]).Calculate().Count == 0, "empty");
        List<Architecture24Blueprint> max = new List<Architecture24Blueprint>(); for (int j = 0; j < 24; j++) max.Add(B("b" + j, "Core", 1, M("x", 1)));
        Check(Model(max.ToArray(), new Architecture24Material[0]).Blueprints.Count == 24, "24 accepted"); max.Add(B("overflow", "Core", 1, M("x", 1)));
        Reject(delegate { Model(max.ToArray(), new Architecture24Material[0]); }, "25 rejected");
        Check(M(new string('a', 128), 0).Amount == 0, "id max and zero inventory");
        Check(M("a_Z-9.", Int32.MaxValue).Amount == Int32.MaxValue, "id charset and max amount");
        Check(Model(new Architecture24Blueprint[] { B("big", "Core", Int32.MaxValue, M("x", Int32.MaxValue)) }, new Architecture24Material[0]).Calculate()[0].Required == (long)Int32.MaxValue * Int32.MaxValue, "large multiplication");
        Reject(delegate { M(null, 0); }, "null id"); Reject(delegate { M("", 0); }, "empty id"); Reject(delegate { M(new string('x', 129), 0); }, "long id"); Reject(delegate { M("a b", 0); }, "invalid id"); Reject(delegate { M("x", -1); }, "negative amount");
        Reject(delegate { B("x", "Anomaly", 1, M("x", 1)); }, "Anomaly"); Reject(delegate { B("x", null, 1, M("x", 1)); }, "null dlc"); Reject(delegate { B("x", "core", 1, M("x", 1)); }, "dlc case"); Reject(delegate { B("x", "Core", 0, M("x", 1)); }, "zero count"); Reject(delegate { B("x", "Core", -1, M("x", 1)); }, "negative count");
        Reject(delegate { B("x", "Core", 1, null); }, "null materials"); Reject(delegate { B("x", "Core", 1); }, "empty materials"); Reject(delegate { B("x", "Core", 1, M("x", 0)); }, "zero cost"); Reject(delegate { B("x", "Core", 1, M("x", 1), M("x", 2)); }, "duplicate cost"); Reject(delegate { B("x", "Core", 1, new Architecture24Material[] { null }); }, "null cost");
        Reject(delegate { Model(null, new Architecture24Material[0]); }, "null blueprints"); Reject(delegate { Model(new Architecture24Blueprint[0], null); }, "null inventory"); Reject(delegate { Model(new Architecture24Blueprint[] { null }, new Architecture24Material[0]); }, "null blueprint");
        Reject(delegate { Model(new Architecture24Blueprint[] { B("x", "Core", 1, M("x", 1)), B("x", "Core", 1, M("x", 1)) }, new Architecture24Material[0]); }, "duplicate blueprint"); Reject(delegate { Model(new Architecture24Blueprint[0], new Architecture24Material[] { M("x", 0), M("x", 1) }); }, "duplicate inventory");
        Reject(delegate { Architecture24BlueprintWishlistModel.FromXml(null); }, "null xml");
        string good = Model(new Architecture24Blueprint[] { B("house", "Royalty", 2, M("steel", 5)) }, new Architecture24Material[] { M("steel", 3) }).ToXml();
        string[] mutations = { good.Replace("version=\"1\"", "version=\"2\""), good.Replace("dlc=\"Royalty\"", "dlc=\"Anomaly\""), good.Replace("count=\"2\"", "count=\"0\""), good.Replace("count=\"2\"", "count=\"02\""), good.Replace("amount=\"5\"", "amount=\"0\""), good.Replace("id=\"house\"", "id=\"bad id\""), good.Replace("<inventory>", "<inventory extra=\"x\">"), good.Replace("<inventory>", "<other>" ).Replace("</inventory>", "</other>"), good.Replace("<blueprint ", "<unknown ").Replace("</blueprint>", "</unknown>"), good.Replace("<material id=\"steel\" amount=\"5\" />", "<material id=\"steel\" amount=\"5\"><extra /></material>"), good.Replace("<inventory>", "<inventory><unexpected />") };
        for (int j = 0; j < mutations.Length; j++) { string changed = Rehash(mutations[j]); Check(changed != good, "mutation applied " + j); Reject(delegate { Architecture24BlueprintWishlistModel.FromXml(changed); }, "rehashed mutation " + j); }
        Reject(delegate { Architecture24BlueprintWishlistModel.FromXml(good.Replace("count=\"2\"", "count=\"3\"")); }, "digest mismatch");
        Reject(delegate { Architecture24BlueprintWishlistModel.FromXml("<!DOCTYPE architecture24 [<!ENTITY x 'test'>]>" + good); }, "DTD");
        Console.WriteLine("passed=" + passed + " failed=" + failed); if (failed != 0) Environment.ExitCode = 1;
    }
}
