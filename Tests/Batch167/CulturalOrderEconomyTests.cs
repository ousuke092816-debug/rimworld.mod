using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class CulturalOrderEconomyTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Names = {
        "INH_Wep_StarmoundHammer", "INH_Wep_StarmoundEchoGun", "INH_App_StarmoundArmor", "INH_App_StarmoundMantle", "INH_Good_StarmoundTablet", "INH_Good_StarmoundSalt",
        "INH_Wep_IrontreeSpear", "INH_Wep_IrontreeBlowgun", "INH_App_IrontreeCoat", "INH_App_IrontreeHood", "INH_Good_IrontreeSap", "INH_Good_IrontreeFungus",
        "INH_Wep_ForgeMaul", "INH_Wep_ForgeShotgun", "INH_App_ForgeArmor", "INH_App_ForgeMask", "INH_Good_ForgeIron", "INH_Good_ForgeCeramic",
        "INH_Wep_WhitecrownSpear", "INH_Wep_WhitecrownBow", "INH_App_WhitecrownHelm", "INH_App_WhitecrownCoat", "INH_Good_WhitecrownTextile", "INH_Good_WhitecrownMeat",
        "INH_Wep_TideringHarpoon", "INH_Wep_TideringWaterJet", "INH_App_TideringCoat", "INH_App_TideringBoots", "INH_Good_TideringSalt", "INH_Good_TideringMembrane",
        "INH_Wep_SkymarkSword", "INH_Wep_SkymarkRifle", "INH_App_SkymarkGoggles", "INH_App_SkymarkCoat", "INH_Good_SkymarkLens", "INH_Good_SkymarkFrameGood"
    };
    private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

    private static void Check(bool condition, string message)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + message); }
    }
    private static void Reject(Action action, string message)
    {
        try { action(); Check(false, message + " accepted"); }
        catch (ArgumentException) { Check(true, message); }
        catch (FormatException) { Check(true, message); }
        catch (OverflowException) { Check(true, message); }
        catch (XmlException) { Check(true, message); }
    }
    private static CulturalOrderQuoteInput Input(string name, float value, decimal resale, int goodwill, bool compact, bool quality)
    { return new CulturalOrderQuoteInput(name, value, resale, goodwill, compact, quality); }
    private static List<CulturalOrderQuoteInput> Inputs(float value, decimal resale, int goodwill, bool compact, bool quality)
    {
        List<CulturalOrderQuoteInput> result = new List<CulturalOrderQuoteInput>();
        foreach (string name in Names) result.Add(Input(name, value, resale, goodwill, compact, quality));
        return result;
    }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument document = new XmlDocument();
        document.XmlResolver = null;
        using (StringReader sr = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(sr, settings)) document.Load(reader);
        return document;
    }
    private static string Hash(string value)
    {
        using (SHA256 sha = SHA256.Create())
        {
            StringBuilder result = new StringBuilder();
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(value))) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return result.ToString();
        }
    }
    private static string Mutate(string xml, Action<XmlDocument> mutation)
    {
        XmlDocument doc = Parse(xml);
        mutation(doc);
        XmlElement root = doc.DocumentElement;
        root.SetAttribute("sha256", Hash(root.FirstChild.OuterXml));
        return doc.OuterXml;
    }
    private static XmlElement Payload(XmlDocument doc) { return (XmlElement)doc.DocumentElement.FirstChild; }
    private static XmlElement First(XmlDocument doc) { return (XmlElement)Payload(doc).FirstChild; }
    private static void RejectMutation(string xml, string label, Action<XmlDocument> mutation)
    {
        string changed = Mutate(xml, mutation);
        XmlDocument check = Parse(changed);
        Check(check.DocumentElement.GetAttribute("sha256") == Hash(check.DocumentElement.FirstChild.OuterXml), label + " independently rehashed");
        Reject(delegate { CulturalOrderEconomyModel.FromXml(changed); }, label);
    }

    private static void NormalCases()
    {
        string[] copy = CulturalOrderEconomyModel.CatalogueDefNames();
        Check(copy.Length == 36, "catalogue count");
        for (int i = 0; i < Names.Length; i++) Check(copy[i] == Names[i], "catalogue " + i);
        copy[0] = "changed";
        Check(CulturalOrderEconomyModel.CatalogueDefNames()[0] == Names[0], "catalogue defensive copy");
        for (int goodwill = -100; goodwill <= 100; goodwill++)
        for (int compact = 0; compact < 2; compact++)
        for (int quality = 0; quality < 2; quality++)
        {
            List<CulturalOrderQuoteInput> inputs = Inputs(200f, 200m, goodwill, compact != 0, quality != 0);
            inputs.Reverse();
            CulturalOrderEconomyModel model = new CulturalOrderEconomyModel(inputs);
            int discount = goodwill >= 75 ? 15 : goodwill >= 40 ? 10 : goodwill >= 15 ? 5 : 0;
            if (compact != 0) discount += 10;
            int expected = (int)Math.Round(250.0 * (1.0 - discount / 100.0));
            string expectedQuality = quality == 0 ? "None" : compact == 0 ? "Normal" : "Good";
            Check(model.Count == 36 && model.AllNoProfitUnderAssumptions, "complete profitable boundary " + goodwill);
            for (int i = 0; i < 36; i++)
            {
                CulturalOrderQuote q = model[i];
                Check(q.Input.DefName == Names[i] && q.Culture == Cultures[i / 6], "canonical order and culture " + i);
                Check(q.DiscountPercent == discount && q.PurchaseSilver == expected, "price and discount " + goodwill);
                Check(q.Quality == expectedQuality && q.AssumedResaleSilver == 120m && q.Margin == expected - 120m && q.NoProfitUnderAssumptions, "quality and margin");
            }
        }
        CulturalOrderEconomyModel low = new CulturalOrderEconomyModel(Inputs(0f, 100m, 0, false, false));
        CulturalOrderEconomyModel one = new CulturalOrderEconomyModel(Inputs(1f, 100m, 0, false, false));
        CulturalOrderEconomyModel floor = new CulturalOrderEconomyModel(Inputs(2f, 100m, 0, false, false));
        Check(low[0].PurchaseSilver == 250 && one[0].PurchaseSilver == 250, "fallback at 0 and 1");
        Check(floor[0].PurchaseSilver == 60 && floor[0].Margin == 0m && floor[0].NoProfitUnderAssumptions, "floor and zero margin");
        CulturalOrderEconomyModel loss = new CulturalOrderEconomyModel(Inputs(2f, 101m, 0, false, false));
        Check(loss[0].Margin == -0.6m && !loss[0].NoProfitUnderAssumptions && !loss.AllNoProfitUnderAssumptions, "negative margin");
        Check(new CulturalOrderEconomyModel(Inputs(50f, 0m, 0, false, false))[0].PurchaseSilver == 62, "midpoint even down");
        Check(new CulturalOrderEconomyModel(Inputs(54f, 0m, 0, false, false))[0].PurchaseSilver == 68, "midpoint even up");
        Check(new CulturalOrderEconomyModel(Inputs(10000000f, 10000000m, 100, true, true))[0].PurchaseSilver == 9375000, "maximum inputs");
    }
    private static void InvalidCases()
    {
        Reject(delegate { new CulturalOrderEconomyModel(null); }, "null collection");
        Reject(delegate { new CulturalOrderEconomyModel(new List<CulturalOrderQuoteInput>()); }, "empty collection");
        List<CulturalOrderQuoteInput> missing = Inputs(200f, 0m, 0, false, false); missing.RemoveAt(0);
        Reject(delegate { new CulturalOrderEconomyModel(missing); }, "missing item");
        List<CulturalOrderQuoteInput> duplicate = Inputs(200f, 0m, 0, false, false); duplicate[1] = duplicate[0];
        Reject(delegate { new CulturalOrderEconomyModel(duplicate); }, "duplicate item");
        List<CulturalOrderQuoteInput> withNull = Inputs(200f, 0m, 0, false, false); withNull[0] = null;
        Reject(delegate { new CulturalOrderEconomyModel(withNull); }, "null item");
        string excluded = "Ano" + "maly";
        foreach (string name in new string[] { null, "", " ", "unknown", Names[0].ToLowerInvariant(), excluded, "INH_" + excluded })
        { string n = name; Reject(delegate { Input(n, 1f, 0m, 0, false, false); }, "invalid name"); }
        foreach (float v in new float[] { -1f, 10000001f, Single.NaN, Single.PositiveInfinity, Single.NegativeInfinity })
        { float x = v; Reject(delegate { Input(Names[0], x, 0m, 0, false, false); }, "invalid base"); }
        foreach (decimal v in new decimal[] { -0.01m, 10000000.01m })
        { decimal x = v; Reject(delegate { Input(Names[0], 1f, x, 0, false, false); }, "invalid resale"); }
        foreach (int v in new int[] { -101, 101, Int32.MinValue, Int32.MaxValue })
        { int x = v; Reject(delegate { Input(Names[0], 1f, 0m, x, false, false); }, "invalid goodwill"); }
        foreach (string xml in new string[] { null, "", " ", "<", new string('x', 100001), "<" + excluded + "/>" })
        { string x = xml; Reject(delegate { CulturalOrderEconomyModel.FromXml(x); }, "invalid XML"); }
    }
    private static void XmlCases()
    {
        List<CulturalOrderQuoteInput> inputs = new List<CulturalOrderQuoteInput>();
        for (int i = 0; i < Names.Length; i++) inputs.Add(Input(Names[i], i + 0.125f, i * 0.25m, i - 18, i % 2 == 0, i % 3 == 0));
        CulturalOrderEconomyModel original = new CulturalOrderEconomyModel(inputs);
        string xml = original.ToXml();
        CulturalOrderEconomyModel restored = CulturalOrderEconomyModel.FromXml(xml);
        Check(restored.ToXml() == xml && restored.Digest == original.Digest && restored.Count == original.Count, "exact XML round trip");
        for (int i = 0; i < 36; i++)
        {
            CulturalOrderQuote a = original[i]; CulturalOrderQuote b = restored[i];
            Check(a.Input.DefName == b.Input.DefName && a.Input.BaseMarketValue == b.Input.BaseMarketValue && a.Input.ResaleMarketValue == b.Input.ResaleMarketValue && a.Input.Goodwill == b.Input.Goodwill && a.Input.TradeCompact == b.Input.TradeCompact && a.Input.HasQuality == b.Input.HasQuality, "all input fields round trip " + i);
            Check(a.Culture == b.Culture && a.DiscountPercent == b.DiscountPercent && a.PurchaseSilver == b.PurchaseSilver && a.AssumedResaleSilver == b.AssumedResaleSilver && a.Margin == b.Margin && a.Quality == b.Quality && a.NoProfitUnderAssumptions == b.NoProfitUnderAssumptions, "all output fields round trip " + i);
        }
        Reject(delegate { CulturalOrderEconomyModel.FromXml(xml.Replace("sha256=\"", "sha256=\"0")); }, "digest tamper");
        RejectMutation(xml, "version", delegate(XmlDocument d) { Payload(d).SetAttribute("version", "2"); });
        RejectMutation(xml, "extra payload attribute", delegate(XmlDocument d) { Payload(d).SetAttribute("extra", "1"); });
        RejectMutation(xml, "extra item attribute", delegate(XmlDocument d) { First(d).SetAttribute("extra", "1"); });
        RejectMutation(xml, "missing item attribute", delegate(XmlDocument d) { First(d).RemoveAttribute("base"); });
        RejectMutation(xml, "invalid def", delegate(XmlDocument d) { First(d).SetAttribute("def", "unknown"); });
        RejectMutation(xml, "excluded def", delegate(XmlDocument d) { First(d).SetAttribute("def", "Ano" + "maly"); });
        RejectMutation(xml, "duplicate def", delegate(XmlDocument d) { First(d).SetAttribute("def", Names[1]); });
        RejectMutation(xml, "negative base", delegate(XmlDocument d) { First(d).SetAttribute("base", "-1"); });
        RejectMutation(xml, "infinite base", delegate(XmlDocument d) { First(d).SetAttribute("base", "INF"); });
        RejectMutation(xml, "negative resale", delegate(XmlDocument d) { First(d).SetAttribute("resale", "-1"); });
        RejectMutation(xml, "excess resale", delegate(XmlDocument d) { First(d).SetAttribute("resale", "10000001"); });
        RejectMutation(xml, "invalid goodwill", delegate(XmlDocument d) { First(d).SetAttribute("goodwill", "101"); });
        RejectMutation(xml, "invalid compact", delegate(XmlDocument d) { First(d).SetAttribute("compact", "maybe"); });
        RejectMutation(xml, "invalid quality", delegate(XmlDocument d) { First(d).SetAttribute("quality", "maybe"); });
        RejectMutation(xml, "missing item", delegate(XmlDocument d) { Payload(d).RemoveChild(First(d)); });
        RejectMutation(xml, "duplicate element", delegate(XmlDocument d) { Payload(d).AppendChild(First(d).CloneNode(true)); });
        RejectMutation(xml, "extra element", delegate(XmlDocument d) { Payload(d).AppendChild(d.CreateElement("Extra")); });
        RejectMutation(xml, "nested element", delegate(XmlDocument d) { First(d).AppendChild(d.CreateElement("Extra")); });
        RejectMutation(xml, "item text", delegate(XmlDocument d) { First(d).InnerText = "text"; });
        RejectMutation(xml, "payload text", delegate(XmlDocument d) { Payload(d).AppendChild(d.CreateTextNode("text")); });
        string validChange = Mutate(xml, delegate(XmlDocument d) { First(d).SetAttribute("goodwill", "0"); });
        Check(CulturalOrderEconomyModel.FromXml(validChange)[0].Input.Goodwill == 0, "matching digest is not authentication");
        Reject(delegate { CulturalOrderEconomyModel.FromXml("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///C:/missing'>]>" + xml); }, "DTD external entity");
        Reject(delegate { CulturalOrderEconomyModel.FromXml("<!DOCTYPE CulturalOrderEnvelope [<!ENTITY e 'value'>]>" + xml); }, "DTD internal entity");
    }
    public static int Main()
    {
        try { NormalCases(); InvalidCases(); XmlCases(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
