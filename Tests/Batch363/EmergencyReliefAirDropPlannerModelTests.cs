using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class EmergencyReliefAirDropPlannerModelTests
{
    private static int passed, failed;
    private static void Check(bool condition, string name)
    {
        if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (Exception e) { Check(e is ArgumentException || e is FormatException || e is System.Xml.XmlException || e is OverflowException || e is NotSupportedException, name + ": " + e.GetType().Name); }
    }
    private static EmergencyReliefAirDropPlannerModel.Drop Drop(string id, string city, string transport, int cargo, decimal accuracy, decimal loss)
    { return new EmergencyReliefAirDropPlannerModel.Drop(id, city, transport, cargo, accuracy, loss); }
    private static EmergencyReliefAirDropPlannerModel Plan(string[] dlcs, params EmergencyReliefAirDropPlannerModel.Drop[] drops)
    { return new EmergencyReliefAirDropPlannerModel(dlcs, drops); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        string payload = xml.Substring(start, xml.Length - start - "</relief>".Length);
        StringBuilder hex = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hex.Append(b.ToString("x2"));
        return "<relief digest=\"" + hex + "\">" + payload + "</relief>";
    }
    public static int Main()
    {
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(all[i]);
            foreach (string transport in new string[] { "Pod", "Shuttle" })
            {
                EmergencyReliefAirDropPlannerModel p = Plan(dlcs.ToArray(), Drop("b", "City & <Home>", transport, 100, 0.8m, 0.25m), Drop("a", "Town", transport, 10, 1m, 0m));
                Check(p.ExpectedDelivered == 70m && p.ExpectedLost == 25m && p.ExpectedMissed == 15m, "probabilities " + mask + transport);
                Check(p.Drops[0].Id == "a" && p.Dlcs.Count == dlcs.Count, "order " + mask + transport);
                string xml = p.ToXml();
                EmergencyReliefAirDropPlannerModel copy = EmergencyReliefAirDropPlannerModel.FromXml(xml);
                Check(copy.ToXml() == xml && copy.Digest() == p.Digest(), "roundtrip " + mask + transport);
                Check(copy.Drops[1].City == "City & <Home>" && copy.Drops[1].Transport == transport && copy.Drops[1].Cargo == 100 && copy.Drops[1].Accuracy == 0.8m && copy.Drops[1].LossRate == 0.25m, "fields " + mask + transport);
            }
        }
        foreach (decimal a in new decimal[] { 0m, 1m }) foreach (decimal l in new decimal[] { 0m, 1m })
        {
            EmergencyReliefAirDropPlannerModel.Drop d = Drop("x", "c", "Pod", Int32.MaxValue, a, l);
            Check(d.ExpectedDelivered + d.ExpectedLost + d.ExpectedMissed == Int32.MaxValue, "boundary conservation");
            Check(d.ExpectedDelivered == Int32.MaxValue * (1m - l) * a, "boundary delivery");
        }
        Reject(delegate { Drop(null, "c", "Pod", 1, 0m, 0m); }, "null id");
        Reject(delegate { Drop(" ", "c", "Pod", 1, 0m, 0m); }, "empty id");
        Reject(delegate { Drop(" x", "c", "Pod", 1, 0m, 0m); }, "untrimmed id");
        Reject(delegate { Drop("x", null, "Pod", 1, 0m, 0m); }, "null city");
        Reject(delegate { Drop("x", "c\u0001", "Pod", 1, 0m, 0m); }, "invalid XML character");
        Reject(delegate { Drop("x", "c", "pod", 1, 0m, 0m); }, "transport");
        Reject(delegate { Drop("x", "c", "Pod", 0, 0m, 0m); }, "zero cargo");
        Reject(delegate { Drop("x", "c", "Pod", -1, 0m, 0m); }, "negative cargo");
        Reject(delegate { Drop("x", "c", "Pod", 1, -0.01m, 0m); }, "accuracy low");
        Reject(delegate { Drop("x", "c", "Pod", 1, 1.01m, 0m); }, "accuracy high");
        Reject(delegate { Drop("x", "c", "Pod", 1, 0m, -0.01m); }, "loss low");
        Reject(delegate { Drop("x", "c", "Pod", 1, 0m, 1.01m); }, "loss high");
        EmergencyReliefAirDropPlannerModel.Drop valid = Drop("x", "c", "Pod", 1, 0.5m, 0.25m);
        Reject(delegate { new EmergencyReliefAirDropPlannerModel(null, new[] { valid }); }, "null DLCs");
        Reject(delegate { new EmergencyReliefAirDropPlannerModel(all, null); }, "null drops");
        Reject(delegate { Plan(new string[0]); }, "empty drops");
        Reject(delegate { Plan(new string[0], null); }, "null drop");
        Reject(delegate { Plan(new string[0], valid, valid); }, "duplicate drop");
        Reject(delegate { Plan(new[] { "Royalty", "Royalty" }, valid); }, "duplicate DLC");
        Reject(delegate { Plan(new[] { "Anomaly" }, valid); }, "excluded DLC");
        Reject(delegate { Plan(new[] { "Unknown" }, valid); }, "unknown DLC");
        Reject(delegate { Plan(new[] { (string)null }, valid); }, "null DLC");
        EmergencyReliefAirDropPlannerModel model = Plan(new[] { "Royalty" }, valid);
        Reject(delegate { model.Drops.Add(valid); }, "immutable drops");
        Reject(delegate { model.Dlcs.Add("Biotech"); }, "immutable DLCs");
        Reject(delegate { EmergencyReliefAirDropPlannerModel.FromXml(null); }, "null XML");
        string original = model.ToXml();
        string[] mutations = {
            original.Replace("version=\"1\"", "version=\"2\""),
            original.Replace("version=\"1\"", "other=\"1\""),
            original.Replace("<plan ", "<plan extra=\"1\" "),
            original.Replace("name=\"Royalty\"", "name=\"Anomaly\""),
            original.Replace("name=\"Royalty\"", "name=\"Unknown\""),
            original.Replace("<dlc ", "<dlc extra=\"1\" "),
            original.Replace("<dlcs>", "<dlcs extra=\"1\">"),
            original.Replace("<drops>", "<drops extra=\"1\">"),
            original.Replace("transport=\"Pod\"", "transport=\"Bad\""),
            original.Replace("cargo=\"1\"", "cargo=\"0\""),
            original.Replace("accuracy=\"0.5\"", "accuracy=\"1.1\""),
            original.Replace("lossRate=\"0.25\"", "lossRate=\"2\""),
            original.Replace("id=\"x\"", "id=\"\""),
            original.Replace("city=\"c\"", "city=\" c\""),
            original.Replace("<drop ", "<drop extra=\"1\" "),
            original.Replace("<drop ", "<bad "),
            original.Replace("<dlc name=\"Royalty\" />", "<dlc name=\"Royalty\" /><dlc name=\"Royalty\" />"),
            original.Replace("</drops>", "<unexpected /></drops>")
        };
        for (int i = 0; i < mutations.Length; i++)
        {
            int index = i;
            Check(mutations[index] != original, "mutation applied " + index);
            Reject(delegate { EmergencyReliefAirDropPlannerModel.FromXml(Rehash(mutations[index])); }, "rehashed mutation " + index);
        }
        Reject(delegate { EmergencyReliefAirDropPlannerModel.FromXml(original.Replace("city=\"c\"", "city=\"d\"")); }, "digest mismatch");
        Reject(delegate { EmergencyReliefAirDropPlannerModel.FromXml("<!DOCTYPE relief [<!ENTITY x 'bad'>]>" + original); }, "DTD");
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
