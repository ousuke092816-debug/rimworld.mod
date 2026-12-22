using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

public static class WinterFoodStockpileSafetyBufferModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static WinterFoodStockpileSafetyBufferModel Model(WinterFoodSite[] sites, string[] dlcs) { return new WinterFoodStockpileSafetyBufferModel(sites, dlcs); }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</winterFoodEnvelope>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash.Append(b.ToString("x2"));
        return "<winterFoodEnvelope digest=\"" + hash + "\">" + payload + "</winterFoodEnvelope>";
    }
    public static int Main()
    {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        WinterFoodSite home = new WinterFoodSite("home", true, 60m, 2m);
        WinterFoodSite outpost = new WinterFoodSite("outpost", false, 0m, 1m);
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> packs = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) packs.Add(names[i]);
            WinterFoodStockpileSafetyBufferModel model = Model(new WinterFoodSite[] { outpost, home }, packs.ToArray());
            string xml = model.ToXml();
            WinterFoodStockpileSafetyBufferModel copy = WinterFoodStockpileSafetyBufferModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest == model.Digest, "roundtrip " + mask);
            Check(copy.Sites.Count == 2 && copy.Sites[0].Id == "home" && copy.Sites[1].Id == "outpost", "site order " + mask);
            Check(copy.Dlcs.Count == packs.Count && copy.TotalStock == 60m && copy.TotalThirtyDayNeed == 90m && copy.TotalSafetyBuffer == -30m && copy.EmergencyRationRequired, "totals " + mask);
            Check(copy.Sites[0].IsHome && copy.Sites[0].Stock == 60m && copy.Sites[0].DailyNeed == 2m && !copy.Sites[1].IsHome && copy.Sites[1].Stock == 0m && copy.Sites[1].DailyNeed == 1m, "fields " + mask);
        }
        Check(home.ThirtyDayNeed == 60m && home.SafetyBuffer == 0m && home.EmergencyDailyRation == 2m, "exact threshold");
        Check(outpost.EmergencyDailyRation == 0m && outpost.SafetyBuffer == -30m, "empty");
        WinterFoodSite surplus = new WinterFoodSite("x", true, 1000000000m, 1000000m);
        Check(surplus.ThirtyDayNeed == 30000000m && surplus.SafetyBuffer == 970000000m && surplus.EmergencyDailyRation == 1000000m, "maximum");
        Check(!Model(new WinterFoodSite[] { home }, new string[0]).EmergencyRationRequired, "no emergency");
        Check(Model(new WinterFoodSite[] { surplus, outpost }, new string[0]).EmergencyRationRequired, "local deficit despite surplus");
        Check(new WinterFoodSite("x", true, 15m, 1m).EmergencyDailyRation == 0.5m, "partial ration");
        Reject(delegate { new WinterFoodSite(null, true, 0m, 1m); }, "null id");
        Reject(delegate { new WinterFoodSite("", true, 0m, 1m); }, "empty id");
        Reject(delegate { new WinterFoodSite(" x", true, 0m, 1m); }, "whitespace id");
        Reject(delegate { new WinterFoodSite(new string('x', 129), true, 0m, 1m); }, "long id");
        Check(new WinterFoodSite(new string('x', 128), true, 0m, 1m).Id.Length == 128, "id limit");
        Reject(delegate { new WinterFoodSite("x\u0001", true, 0m, 1m); }, "invalid xml id");
        Reject(delegate { new WinterFoodSite("x", true, -1m, 1m); }, "negative stock");
        Reject(delegate { new WinterFoodSite("x", true, 1000000001m, 1m); }, "stock overflow");
        Reject(delegate { new WinterFoodSite("x", true, 0m, 0m); }, "zero need");
        Reject(delegate { new WinterFoodSite("x", true, 0m, -1m); }, "negative need");
        Reject(delegate { new WinterFoodSite("x", true, 0m, 1000001m); }, "need overflow");
        Reject(delegate { Model(null, new string[0]); }, "null sites");
        Reject(delegate { Model(new WinterFoodSite[] { home }, null); }, "null dlcs");
        Reject(delegate { Model(new WinterFoodSite[0], new string[0]); }, "no home");
        Reject(delegate { Model(new WinterFoodSite[] { home, home }, new string[0]); }, "duplicate site");
        Reject(delegate { Model(new WinterFoodSite[] { home, null }, new string[0]); }, "null site");
        Reject(delegate { Model(new WinterFoodSite[] { home, surplus }, new string[0]); }, "two homes");
        Reject(delegate { Model(new WinterFoodSite[] { home }, new string[] { "Anomaly" }); }, "anomaly");
        Reject(delegate { Model(new WinterFoodSite[] { home }, new string[] { null }); }, "null dlc");
        Reject(delegate { Model(new WinterFoodSite[] { home }, new string[] { "royalty" }); }, "case dlc");
        Reject(delegate { Model(new WinterFoodSite[] { home }, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        string good = Model(new WinterFoodSite[] { home, outpost }, names).ToXml();
        string[] mutations = {
            good.Replace("version=\"1\"", "version=\"2\""),
            good.Replace("<sites>", "<sites extra=\"1\">"),
            good.Replace("<dlcs>", "<dlcs extra=\"1\">"),
            good.Replace("name=\"Biotech\"", "name=\"Anomaly\""),
            good.Replace("name=\"Biotech\"", "name=\"Royalty\""),
            good.Replace("home=\"true\"", "home=\"TRUE\""),
            good.Replace("stock=\"60\"", "stock=\"-1\""),
            good.Replace("dailyNeed=\"2\"", "dailyNeed=\"0\""),
            good.Replace("stock=\"60\"", "stock=\"60.0\""),
            good.Replace("<sites>", "<sites><unknown />"),
            good.Replace("<dlcs>", "<dlcs><unknown />"),
            good.Replace("<site id=", "<site extra=\"x\" id="),
            good.Replace("<dlc name=", "<dlc extra=\"x\" name="),
            good.Replace("id=\"outpost\"", "id=\"home\""),
            good.Replace("home=\"false\"", "home=\"true\"")
        };
        for (int i = 0; i < mutations.Length; i++) { string changed = Rehash(mutations[i]); Reject(delegate { WinterFoodStockpileSafetyBufferModel.FromXml(changed); }, "rehashed mutation " + i); }
        Reject(delegate { WinterFoodStockpileSafetyBufferModel.FromXml(good.Replace("stock=\"60\"", "stock=\"61\"")); }, "digest mismatch");
        Reject(delegate { WinterFoodStockpileSafetyBufferModel.FromXml("<!DOCTYPE winterFoodEnvelope [<!ENTITY x 'x'>]>" + good); }, "DTD");
        Reject(delegate { WinterFoodStockpileSafetyBufferModel.FromXml(null); }, "null xml");
        Reject(delegate { WinterFoodStockpileSafetyBufferModel.FromXml(good.Replace("digest=", "extra=\"x\" digest=")); }, "envelope attribute");
        Console.WriteLine("passed=" + passed + " failed=" + failed);
        return failed == 0 ? 0 : 1;
    }
}
