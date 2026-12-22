using System;
using System.Text;
using System.Security.Cryptography;
using Inheritance.World;

public static class InterFactionBorderSkirmishResolverModelTests
{
    static int passed, failed;
    static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    static readonly string[] Packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    static void Check(bool condition, string label) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + label); } }
    static void Reject(Action action, string label) { try { action(); Check(false, label); } catch (Exception) { Check(true, label); } }
    static InterFactionBorderSkirmishResolverModel Make(string[] packs, int[] values, string a, string b) { return new InterFactionBorderSkirmishResolverModel(packs, values, a, b); }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf("<Skirmish", StringComparison.Ordinal);
        int end = xml.IndexOf("</Envelope>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) { foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash.Append(b.ToString("x2")); }
        return "<Envelope digest=\"" + hash + "\">" + payload + "</Envelope>";
    }
    public static int Main()
    {
        int[] values = { 100, 200, 300, 400, 500, 600 };
        for (int mask = 0; mask < 16; mask++)
        {
            System.Collections.Generic.List<string> packs = new System.Collections.Generic.List<string>();
            for (int k = 0; k < 4; k++) if ((mask & (1 << k)) != 0) packs.Add(Packs[k]);
            for (int a = 0; a < 6; a++) for (int b = 0; b < 6; b++) if (a != b)
            {
                InterFactionBorderSkirmishResolverModel m = Make(packs.ToArray(), values, Nations[a], Nations[b]);
                InterFactionBorderSkirmishResolverModel n = m.ResolveRound();
                Check(n.Round == 1 && m.Round == 0 && n.Strength[a] == values[a] - Math.Min(values[a], Math.Max(1, values[b] / 10)) && n.Strength[b] == values[b] - Math.Min(values[b], Math.Max(1, values[a] / 10)), "round");
                for (int i = 0; i < 6; i++) if (i != a && i != b) Check(n.Strength[i] == values[i], "other nation");
                string xml = n.Serialize();
                Check(InterFactionBorderSkirmishResolverModel.Deserialize(xml).Serialize() == xml, "roundtrip");
            }
        }
        InterFactionBorderSkirmishResolverModel small = Make(new string[0], new int[] { 1, 1000000, 1, 1, 1, 1 }, Nations[0], Nations[1]).ResolveRound();
        Check(small.Strength[0] == 0 && small.Strength[1] == 999999 && small.Ceasefire, "minimum and maximum");
        Reject(delegate { small.ResolveRound(); }, "ceasefire");
        InterFactionBorderSkirmishResolverModel equal = Make(new string[0], new int[] { 10, 10, 10, 10, 10, 10 }, Nations[0], Nations[1]);
        for (int i = 0; i < 8; i++) equal = equal.ResolveRound();
        Check(equal.Strength[0] == 2 && equal.Ceasefire, "20 percent boundary");
        Reject(delegate { Make(null, values, Nations[0], Nations[1]); }, "null packs");
        Reject(delegate { Make(new string[0], null, Nations[0], Nations[1]); }, "null strengths");
        Reject(delegate { Make(new string[0], new int[5], Nations[0], Nations[1]); }, "count");
        Reject(delegate { Make(new string[0], new int[] { 0, 1, 1, 1, 1, 1 }, Nations[0], Nations[1]); }, "zero");
        Reject(delegate { Make(new string[0], new int[] { 1000001, 1, 1, 1, 1, 1 }, Nations[0], Nations[1]); }, "too large");
        Reject(delegate { Make(new string[0], values, Nations[0], Nations[0]); }, "same nation");
        Reject(delegate { Make(new string[0], values, null, Nations[1]); }, "null nation");
        Reject(delegate { Make(new string[0], values, "unknown", Nations[1]); }, "unknown nation");
        Reject(delegate { Make(new string[] { "Anomaly" }, values, Nations[0], Nations[1]); }, "unsupported DLC");
        Reject(delegate { Make(new string[] { "Royalty", "Royalty" }, values, Nations[0], Nations[1]); }, "duplicate DLC");
        Reject(delegate { Make(new string[] { null }, values, Nations[0], Nations[1]); }, "null DLC");
        Reject(delegate { equal.Strength[0] = 5; }, "read only");
        string good = Make(new string[] { "Royalty" }, values, Nations[0], Nations[1]).Serialize();
        string[] changes = { good.Replace("version=\"1\"", "version=\"2\""), good.Replace("<Dlc>", "<Dlc extra=\"1\">"), good.Replace("<Pack>Royalty</Pack>", "<Pack>Anomaly</Pack>"), good.Replace("name=\"Forge\"", "name=\"Bad\""), good.Replace("initial=\"100\"", "initial=\"0\""), good.Replace("strength=\"100\"", "strength=\"101\""), good.Replace("</Nations>", "<Extra /></Nations>"), good.Replace("round=\"0\"", "round=\"-1\""), good.Replace("<Pack>", "<Other>").Replace("</Pack>", "</Other>") };
        foreach (string change in changes) { string mutated = Rehash(change); Reject(delegate { InterFactionBorderSkirmishResolverModel.Deserialize(mutated); }, "rehashed mutation"); }
        Reject(delegate { InterFactionBorderSkirmishResolverModel.Deserialize(good.Replace("digest=\"", "digest=\"0")); }, "digest");
        Reject(delegate { InterFactionBorderSkirmishResolverModel.Deserialize("<!DOCTYPE Envelope [<!ENTITY x 'x'>]>" + good); }, "DTD");
        Reject(delegate { InterFactionBorderSkirmishResolverModel.Deserialize(null); }, "null XML");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
