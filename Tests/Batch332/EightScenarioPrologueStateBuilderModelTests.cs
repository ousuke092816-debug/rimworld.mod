using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class EightScenarioPrologueStateBuilderModelTests
{
    static int passed, failed;
    static readonly string[] nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    static readonly string[] scenarios = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "SixCultureMixed", "FrontierTradingParty" };
    static readonly string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static PrologueSnapshot Make(string scenario, IList<string> ds, bool eligible, bool introduced)
    {
        List<PrologueResource> resources = new List<PrologueResource>(); resources.Add(new PrologueResource("Steel", 1)); resources.Add(new PrologueResource("Wood", 1000000));
        List<PrologueRelation> relations = new List<PrologueRelation>(); List<PrologueCity> cities = new List<PrologueCity>();
        for (int i = 0; i < nations.Length; i++) { relations.Add(new PrologueRelation(nations[i], i == 0 ? -100 : 100)); for (int t = 1; t <= 4; t++) cities.Add(new PrologueCity(nations[i], t, i * 4 + t - 1)); }
        return new PrologueSnapshot(scenario, ds, resources, relations, cities, eligible, introduced);
    }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1; int end = xml.LastIndexOf("</state>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start); byte[] bytes = Encoding.UTF8.GetBytes(payload); StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) { foreach (byte b in sha.ComputeHash(bytes)) hash.Append(b.ToString("x2")); }
        return "<state sha256=\"" + hash + "\">" + payload + "</state>";
    }
    public static int Main()
    {
        for (int s = 0; s < 8; s++) for (int mask = 0; mask < 16; mask++) for (int flags = 0; flags < 4; flags++)
        {
            List<string> ds = new List<string>(); for (int d = 0; d < 4; d++) if ((mask & (1 << d)) != 0) ds.Add(dlcs[d]);
            bool eligible = (flags & 1) != 0, introduced = (flags & 2) != 0;
            PrologueSnapshot p = Make(scenarios[s], ds, eligible, introduced); string xml = EightScenarioPrologueStateBuilderModel.Serialize(p); PrologueSnapshot q = EightScenarioPrologueStateBuilderModel.Deserialize(xml);
            Check(q.Scenario == scenarios[s] && q.Dlcs.Count == ds.Count && q.Resources.Count == 2 && q.Relations.Count == 6 && q.Cities.Count == 24 && q.IntroduceLira == (eligible && !introduced), "matrix");
            Check(xml == EightScenarioPrologueStateBuilderModel.Serialize(q), "roundtrip");
            Check(EightScenarioPrologueStateBuilderModel.Digest(p) == EightScenarioPrologueStateBuilderModel.Digest(q), "digest");
        }
        Reject(delegate { new PrologueResource(null, 1); }, "null id");
        Reject(delegate { new PrologueResource("", 1); }, "empty id");
        Reject(delegate { new PrologueResource(new string('a', 129), 1); }, "long id");
        Check(new PrologueResource(new string('a', 128), 1).Id.Length == 128, "id boundary");
        Reject(delegate { new PrologueResource("bad id", 1); }, "invalid id");
        Reject(delegate { new PrologueResource("x", 0); }, "quantity low");
        Reject(delegate { new PrologueResource("x", 1000001); }, "quantity high");
        Reject(delegate { new PrologueRelation("Starmound", -101); }, "relation low");
        Reject(delegate { new PrologueRelation("Starmound", 101); }, "relation high");
        Reject(delegate { new PrologueRelation("Unknown", 0); }, "nation");
        Reject(delegate { new PrologueCity("Forge", 0, 0); }, "tier low");
        Reject(delegate { new PrologueCity("Forge", 5, 0); }, "tier high");
        Reject(delegate { new PrologueCity("Forge", 1, -1); }, "tile low");
        Check(new PrologueCity("Forge", 4, int.MaxValue).Tile == int.MaxValue, "tile high");
        Reject(delegate { Make("unknown", new string[0], false, false); }, "scenario");
        Reject(delegate { Make(null, new string[0], false, false); }, "null scenario");
        Reject(delegate { Make("Forge", new string[] { "Anomaly" }, false, false); }, "unsupported dlc");
        Reject(delegate { Make("Forge", new string[] { "Royalty", "Royalty" }, false, false); }, "duplicate dlc");
        Reject(delegate { Make("Forge", new string[] { "royalty" }, false, false); }, "dlc case");
        Reject(delegate { Make("Forge", null, false, false); }, "null collection");
        Reject(delegate { EightScenarioPrologueStateBuilderModel.Deserialize(null); }, "null xml");
        Reject(delegate { EightScenarioPrologueStateBuilderModel.Deserialize(""); }, "empty xml");
        Reject(delegate { EightScenarioPrologueStateBuilderModel.Deserialize(new string('x', 1000001)); }, "xml size");
        string valid = EightScenarioPrologueStateBuilderModel.Serialize(Make("Forge", dlcs, true, false));
        string[] mutations = { valid.Replace("<prologue ", "<prologue extra=\"1\" "), valid.Replace("<dlcs>", "<dlcs extra=\"1\">"), valid.Replace("<resource ", "<resource extra=\"1\" "), valid.Replace("<relation ", "<relation extra=\"1\" "), valid.Replace("<city ", "<city extra=\"1\" "), valid.Replace("<dlcs>", "<dlcs><unknown />"), valid.Replace("<resources>", "<resources><unknown />"), valid.Replace("<relations>", "<relations><unknown />"), valid.Replace("<cities>", "<cities><unknown />"), valid.Replace("id=\"Royalty\"", "id=\"Anomaly\"") };
        foreach (string mutation in mutations) { string changed = Rehash(mutation); Reject(delegate { EightScenarioPrologueStateBuilderModel.Deserialize(changed); }, "rehashed mutation"); }
        Reject(delegate { EightScenarioPrologueStateBuilderModel.Deserialize(valid.Replace("<state ", "<state extra=\"1\" ")); }, "root attribute");
        Reject(delegate { EightScenarioPrologueStateBuilderModel.Deserialize(valid.Replace("scenario=\"Forge\"", "scenario=\"Starmound\"")); }, "digest mismatch");
        Reject(delegate { EightScenarioPrologueStateBuilderModel.Deserialize("<!DOCTYPE state [<!ENTITY x 'x'>]>" + valid); }, "DTD");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
