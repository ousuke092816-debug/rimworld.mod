using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

internal static class AlliedReinforcementScoreModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] DlcNames = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static readonly string[] Roles = { "HeavyInfantry", "Medic", "Engineer", "HonorGuard", "Amphibious", "Sniper" };

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }

    private static void Reject(Action action, string label)
    {
        try { action(); failed++; Console.WriteLine("FAIL: accepted " + label); }
        catch (Exception) { passed++; }
    }

    private static AlliedReinforcementScoreModel Make(string id, int culture, int points, int threat, int goodwill, IEnumerable<string> dlcs)
    {
        return new AlliedReinforcementScoreModel(id, (AlliedReinforcementCulture)culture, points, threat, goodwill, dlcs);
    }

    private static string[] Subset(int mask)
    {
        List<string> values = new List<string>();
        for (int i = 0; i < DlcNames.Length; i++) if ((mask & (1 << i)) != 0) values.Add(DlcNames[i]);
        return values.ToArray();
    }

    private static XmlDocument Load(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument();
        doc.XmlResolver = null;
        using (StringReader input = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
        return doc;
    }

    private static string Redigest(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        root.RemoveAttribute("sha256");
        string payload = doc.OuterXml;
        StringBuilder digest = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
        {
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload)))
                digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        }
        root.SetAttribute("sha256", digest.ToString());
        return doc.OuterXml;
    }

    private static void RejectXml(string xml, string label)
    {
        Reject(delegate { AlliedReinforcementScoreModel.FromXml(xml); }, label);
    }

    private static void NormalCases()
    {
        for (int culture = 0; culture < 6; culture++)
        {
            for (int mask = 0; mask < 16; mask++)
            {
                AlliedReinforcementScoreModel model = Make("request_1", culture, 1000, 50, 10, Subset(mask));
                Check(model.Culture == (AlliedReinforcementCulture)culture, "culture");
                Check(model.TotalPoints == 1500 && model.GoodwillCost == 3 && model.GoodwillAfter == 7, "scaling and goodwill");
                Check(model.Allocations.Count == 3 && model.Allocations[0].Role == Roles[culture] && model.Allocations[0].Points == 900, "primary role");
                Check(model.Allocations[1].Role == "LineInfantry" && model.Allocations[1].Points == 375, "line role");
                Check(model.Allocations[2].Role == "Support" && model.Allocations[2].Points == 225, "support role");
                string xml = model.ToXml();
                AlliedReinforcementScoreModel restored = AlliedReinforcementScoreModel.FromXml(xml);
                Check(restored.ToXml() == xml && restored.Digest == model.Digest, "exact XML round trip");
                Check(restored.RequestId == model.RequestId && restored.Culture == model.Culture && restored.BasePoints == model.BasePoints && restored.ThreatPercent == model.ThreatPercent && restored.GoodwillBefore == model.GoodwillBefore && restored.GoodwillAfter == model.GoodwillAfter && restored.TotalPoints == model.TotalPoints && restored.GoodwillCost == model.GoodwillCost, "round trip all scalar fields");
                Check(String.Join(",", new List<string>(restored.Dlcs).ToArray()) == String.Join(",", new List<string>(model.Dlcs).ToArray()), "round trip DLCs");
                for (int i = 0; i < 3; i++) Check(restored.Allocations[i].Role == model.Allocations[i].Role && restored.Allocations[i].Points == model.Allocations[i].Points, "round trip allocation");
            }
        }
        AlliedReinforcementScoreModel sorted = Make("a", 0, 1, 0, 1, DlcNames);
        Check(String.Join(",", new List<string>(sorted.Dlcs).ToArray()) == "Biotech,Ideology,Odyssey,Royalty", "DLC order");
        Reject(delegate { sorted.Dlcs.Add("Royalty"); }, "mutable DLC view");
        Reject(delegate { sorted.Allocations.Clear(); }, "mutable allocation view");
        for (int total = 1; total <= 500; total++)
        {
            AlliedReinforcementScoreModel m = Make("rounding", 0, total, 0, 1, new string[0]);
            int[] weights = { 60, 25, 15 };
            int[] expected = new int[3];
            int[] remainder = new int[3];
            int sum = 0;
            for (int i = 0; i < 3; i++) { expected[i] = total * weights[i] / 100; remainder[i] = total * weights[i] % 100; sum += expected[i]; }
            for (int i = 0; i < 3; i++)
            {
                int rank = 0;
                for (int j = 0; j < 3; j++) if (remainder[j] > remainder[i] || (remainder[j] == remainder[i] && j < i)) rank++;
                if (rank < total - sum) expected[i]++;
                Check(m.Allocations[i].Points == expected[i], "largest remainder " + total);
            }
        }
        AlliedReinforcementScoreModel max = Make(new string('x', 128), 5, 10000, 300, 100, new string[0]);
        Check(max.TotalPoints == 40000 && max.GoodwillCost == 80 && max.GoodwillAfter == 20, "upper numeric bounds");
        Check(Make("min", 0, 1, 1, 1, new string[0]).TotalPoints == 2, "threat ceiling");
        Check(Make("exact", 0, 500, 0, 1, new string[0]).GoodwillAfter == 0, "exact goodwill");
        Check(Make("next", 0, 501, 0, 2, new string[0]).GoodwillCost == 2, "cost ceiling");
    }

    private static void InvalidInputs()
    {
        string[] none = new string[0];
        Reject(delegate { Make(null, 0, 1, 0, 1, none); }, "null id");
        Reject(delegate { Make("", 0, 1, 0, 1, none); }, "empty id");
        Reject(delegate { Make(" ", 0, 1, 0, 1, none); }, "blank id");
        Reject(delegate { Make(new string('x', 129), 0, 1, 0, 1, none); }, "long id");
        Reject(delegate { Make("bad/id", 0, 1, 0, 1, none); }, "id character");
        string excluded = String.Concat("Ano", "maly");
        Reject(delegate { Make("prefix" + excluded.ToLowerInvariant(), 0, 1, 0, 1, none); }, "excluded identifier");
        Reject(delegate { Make("id", -1, 1, 0, 1, none); }, "culture below range");
        Reject(delegate { Make("id", 6, 1, 0, 1, none); }, "culture above range");
        Reject(delegate { Make("id", 0, 0, 0, 1, none); }, "points below range");
        Reject(delegate { Make("id", 0, 10001, 0, 100, none); }, "points above range");
        Reject(delegate { Make("id", 0, 1, -1, 1, none); }, "threat below range");
        Reject(delegate { Make("id", 0, 1, 301, 1, none); }, "threat above range");
        Reject(delegate { Make("id", 0, 1, 0, -1, none); }, "goodwill below range");
        Reject(delegate { Make("id", 0, 1, 0, 101, none); }, "goodwill above range");
        Reject(delegate { Make("id", 0, 1, 0, 0, none); }, "insufficient goodwill");
        Reject(delegate { Make("id", 0, 501, 0, 1, none); }, "insufficient goodwill at cost boundary");
        Reject(delegate { Make("id", 0, 1, 0, 1, null); }, "null DLC list");
        Reject(delegate { Make("id", 0, 1, 0, 1, new string[] { null }); }, "null DLC");
        Reject(delegate { Make("id", 0, 1, 0, 1, new string[] { "" }); }, "empty DLC");
        Reject(delegate { Make("id", 0, 1, 0, 1, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { Make("id", 0, 1, 0, 1, new string[] { "royalty" }); }, "noncanonical DLC");
        Reject(delegate { Make("id", 0, 1, 0, 1, new string[] { excluded }); }, "excluded DLC");
        RejectXml(null, "null XML");
        RejectXml("", "empty XML");
        RejectXml(new string('x', 16385), "oversized XML");
    }

    private static void XmlCases()
    {
        string valid = Make("request", 2, 1000, 50, 10, DlcNames).ToXml();
        XmlDocument doc = Load(valid);
        Check(Redigest(doc) == valid, "independent digest reproduction");
        string[] attributes = { "version", "id", "culture", "basePoints", "threatPercent", "goodwill" };
        string[] bad = { "2", "", "6", "0", "301", "0" };
        for (int i = 0; i < attributes.Length; i++)
        {
            doc = Load(valid); doc.DocumentElement.SetAttribute(attributes[i], bad[i]);
            RejectXml(doc.OuterXml, "changed " + attributes[i] + " with stale digest");
            RejectXml(Redigest(doc), "invalid " + attributes[i] + " with recomputed digest");
            doc = Load(valid); doc.DocumentElement.RemoveAttribute(attributes[i]);
            RejectXml(Redigest(doc), "missing " + attributes[i] + " with recomputed digest");
        }
        doc = Load(valid); doc.DocumentElement.SetAttribute("extra", "x");
        RejectXml(Redigest(doc), "extra attribute with recomputed digest");
        doc = Load(valid); doc.DocumentElement.FirstChild.Attributes[0].Value = "";
        RejectXml(Redigest(doc), "empty DLC with recomputed digest");
        doc = Load(valid); doc.DocumentElement.FirstChild.Attributes[0].Value = String.Concat("Ano", "maly");
        RejectXml(Redigest(doc), "excluded DLC with recomputed digest");
        doc = Load(valid); doc.DocumentElement.AppendChild(doc.DocumentElement.FirstChild.CloneNode(true));
        RejectXml(Redigest(doc), "duplicate DLC with recomputed digest");
        doc = Load(valid); ((XmlElement)doc.DocumentElement.FirstChild).SetAttribute("extra", "x");
        RejectXml(Redigest(doc), "extra DLC attribute with recomputed digest");
        doc = Load(valid); doc.DocumentElement.FirstChild.AppendChild(doc.CreateElement("Unexpected"));
        RejectXml(Redigest(doc), "nested DLC element with recomputed digest");
        doc = Load(valid); doc.DocumentElement.AppendChild(doc.CreateElement("Unexpected"));
        RejectXml(Redigest(doc), "unexpected element with recomputed digest");
        doc = Load(valid); doc.DocumentElement.SetAttribute("basePoints", "01000");
        RejectXml(Redigest(doc), "noncanonical number with recomputed digest");
        doc = Load(valid); doc.DocumentElement.SetAttribute("culture", "forge");
        RejectXml(Redigest(doc), "noncanonical culture with recomputed digest");
        doc = Load(valid); doc.DocumentElement.SetAttribute("sha256", new string('0', 64));
        RejectXml(doc.OuterXml, "digest mismatch");
        RejectXml("<!DOCTYPE AlliedReinforcement [<!ENTITY x 'value'>]>" + valid, "DTD injection");
        RejectXml(valid.Replace("request", "&external;"), "undeclared entity");
        doc = Load(valid); doc.DocumentElement.SetAttribute("basePoints", "1001");
        string legitimateChange = Redigest(doc);
        Check(AlliedReinforcementScoreModel.FromXml(legitimateChange).BasePoints == 1001, "recomputed valid payload remains valid");
    }

    public static int Main()
    {
        try { NormalCases(); InvalidInputs(); XmlCases(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
