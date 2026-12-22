using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class PlayerCityTierUpgradeGateModelTests
{
    private static int passed, failed;
    private static void Check(bool condition, string name)
    {
        if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (System.Xml.XmlException) { Check(true, name); }
        catch (InvalidOperationException) { Check(true, name); }
    }
    private static PlayerCityTierUpgradeGateRule[] Rules()
    {
        return new PlayerCityTierUpgradeGateRule[] {
            new PlayerCityTierUpgradeGateRule(2, 10, 20, 30, 40),
            new PlayerCityTierUpgradeGateRule(3, 10, 20, 30, 40),
            new PlayerCityTierUpgradeGateRule(4, 10, 20, 30, 40),
            new PlayerCityTierUpgradeGateRule(5, 10, 20, 30, 40) };
    }
    private static PlayerCityTierUpgradeGateModel Make(int tier, int p, int d, int t, int c, IEnumerable<string> dlcs)
    {
        return new PlayerCityTierUpgradeGateModel(tier, p, d, t, c, Rules(), dlcs);
    }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf(" digest=\"", StringComparison.Ordinal);
        int end = xml.IndexOf('"', start + 9);
        string payload = xml.Remove(start, end - start + 1);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder digest = new StringBuilder();
        foreach (byte b in hash) digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return payload.Insert(payload.IndexOf('>'), " digest=\"" + digest + "\"");
    }
    public static int Main()
    {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int i = 3; i >= 0; i--) if ((mask & (1 << i)) != 0) dlcs.Add(names[i]);
            for (int tier = 1; tier <= 5; tier++)
            {
                PlayerCityTierUpgradeGateModel m = Make(tier, 10, 20, 30, 40, dlcs);
                Check(m.CanUpgrade == (tier < 5), "threshold tier " + tier);
                string xml = m.ToXml();
                PlayerCityTierUpgradeGateModel restored = PlayerCityTierUpgradeGateModel.FromXml(xml);
                Check(restored.ToXml() == xml && restored.Digest() == m.Digest(), "roundtrip " + mask + "/" + tier);
                Check(restored.Tier == tier && restored.Population == 10 && restored.Defense == 20 && restored.Trade == 30 && restored.CultureReputation == 40 && restored.Rules.Count == 4 && restored.Dlcs.Count == dlcs.Count, "fields");
                if (tier < 5) { PlayerCityTierUpgradeGateModel next = m.Upgrade(); Check(next.Tier == tier + 1 && next.Population == 10 && next.ToXml() == PlayerCityTierUpgradeGateModel.FromXml(next.ToXml()).ToXml(), "upgrade"); }
                else Reject(delegate { m.Upgrade(); }, "maximum tier");
            }
        }
        for (int tier = 1; tier <= 4; tier++)
        {
            int[][] values = { new int[] { 9,20,30,40 }, new int[] { 10,19,30,40 }, new int[] { 10,20,29,40 }, new int[] { 10,20,30,39 } };
            foreach (int[] v in values) { PlayerCityTierUpgradeGateModel m = Make(tier,v[0],v[1],v[2],v[3],names); Check(!m.CanUpgrade,"below threshold"); Reject(delegate { m.Upgrade(); },"blocked upgrade"); }
            Check(Make(tier,11,21,31,41,names).CanUpgrade,"above threshold");
            Check(Make(tier,Int32.MaxValue,Int32.MaxValue,Int32.MaxValue,Int32.MaxValue,names).CanUpgrade,"max values");
        }
        Check(!Make(1,0,0,0,0,new string[0]).CanUpgrade,"zero values");
        for (int i = 0; i < 4; i++)
        {
            int[] v = { 0,0,0,0 }; v[i] = -1;
            Reject(delegate { Make(1,v[0],v[1],v[2],v[3],names); },"negative model value");
            Reject(delegate { new PlayerCityTierUpgradeGateRule(2,v[0],v[1],v[2],v[3]); },"negative rule value");
        }
        Reject(delegate { Make(0,0,0,0,0,names); },"tier low");
        Reject(delegate { Make(6,0,0,0,0,names); },"tier high");
        Reject(delegate { new PlayerCityTierUpgradeGateRule(1,0,0,0,0); },"rule tier low");
        Reject(delegate { new PlayerCityTierUpgradeGateRule(6,0,0,0,0); },"rule tier high");
        Reject(delegate { new PlayerCityTierUpgradeGateModel(1,0,0,0,0,null,names); },"null rules");
        Reject(delegate { new PlayerCityTierUpgradeGateModel(1,0,0,0,0,Rules(),null); },"null dlcs");
        Reject(delegate { new PlayerCityTierUpgradeGateModel(1,0,0,0,0,new PlayerCityTierUpgradeGateRule[0],names); },"missing rules");
        Reject(delegate { new PlayerCityTierUpgradeGateModel(1,0,0,0,0,new PlayerCityTierUpgradeGateRule[] { Rules()[0], Rules()[0] },names); },"duplicate rule");
        Reject(delegate { new PlayerCityTierUpgradeGateModel(1,0,0,0,0,new PlayerCityTierUpgradeGateRule[] { null },names); },"null rule");
        foreach (string bad in new string[] { "Anomaly", "royalty", "", "Other", null }) { string value = bad; Reject(delegate { Make(1,0,0,0,0,new string[] { value }); },"invalid DLC"); }
        Reject(delegate { Make(1,0,0,0,0,new string[] { "Royalty", "Royalty" }); },"duplicate DLC");
        string good = Make(1,10,20,30,40,names).ToXml();
        string[] mutations = {
            good.Replace(" tier=\"1\"", " tier=\"1\" extra=\"x\""),
            good.Replace("<Rule tier=\"2\"", "<Rule extra=\"x\" tier=\"2\""),
            good.Replace("<Dlc name=\"Royalty\"", "<Dlc extra=\"x\" name=\"Royalty\""),
            good.Replace("<Rule tier=\"2\"", "<Unknown tier=\"2\""),
            good.Replace("<Dlc name=\"Royalty\" />", "<Dlc name=\"Anomaly\" />"),
            good.Replace(" tier=\"1\"", " tier=\"01\""),
            good.Replace(" population=\"10\"", " population=\"-1\""),
            good.Replace("<Dlc name=\"Royalty\" />", "<Dlc name=\"Royalty\"><Extra /></Dlc>"),
            good.Replace("</PlayerCityTierUpgradeGate>", "<Extra /></PlayerCityTierUpgradeGate>") };
        foreach (string mutation in mutations) { Check(mutation != good,"mutation applied"); string forged = Rehash(mutation); Reject(delegate { PlayerCityTierUpgradeGateModel.FromXml(forged); },"rehashed mutation"); }
        Reject(delegate { PlayerCityTierUpgradeGateModel.FromXml(good.Replace("tier=\"1\"", "tier=\"2\"")); },"stale digest");
        Reject(delegate { PlayerCityTierUpgradeGateModel.FromXml("<!DOCTYPE PlayerCityTierUpgradeGate [<!ENTITY x 'test'>]>" + good); },"DTD");
        Reject(delegate { PlayerCityTierUpgradeGateModel.FromXml(null); },"null XML");
        Reject(delegate { PlayerCityTierUpgradeGateModel.FromXml(""); },"empty XML");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
