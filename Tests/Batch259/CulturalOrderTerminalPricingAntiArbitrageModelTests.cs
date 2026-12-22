using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

internal static class CulturalOrderTerminalPricingAntiArbitrageModelTests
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
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool ok, string label)
    {
        if (ok) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }

    private static void Reject(Action action, string label)
    {
        try { action(); Check(false, label + " was accepted"); }
        catch (Exception) { Check(true, label); }
    }

    private static List<TerminalPricingItem> Items()
    {
        List<TerminalPricingItem> result = new List<TerminalPricingItem>();
        for (int i = 0; i < Names.Length; i++)
            result.Add(new TerminalPricingItem(Names[i], 100f + i * 4f, i % 2 == 0, 80m + i, i % 2 == 0 ? 110m + i : 80m + i));
        return result;
    }

    private static CulturalOrderTerminalPricingAntiArbitrageModel Create(int goodwill, bool compact, decimal factor, IEnumerable<string> dlcs)
    { return new CulturalOrderTerminalPricingAntiArbitrageModel(Items(), goodwill, compact, factor, dlcs); }

    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument document = new XmlDocument();
        document.XmlResolver = null;
        document.PreserveWhitespace = true;
        using (StringReader input = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
        return document;
    }

    private static string Rehash(XmlDocument document)
    {
        string payload = document.DocumentElement.FirstChild.OuterXml;
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        document.DocumentElement.SetAttribute("sha256", hex.ToString());
        return document.OuterXml;
    }

    private static void Mutation(string original, Action<XmlDocument> change, string label)
    {
        XmlDocument document = Parse(original);
        change(document);
        string xml = Rehash(document);
        Reject(delegate { CulturalOrderTerminalPricingAntiArbitrageModel.FromXml(xml); }, "rehashed " + label);
    }

    private static XmlElement Body(XmlDocument doc) { return (XmlElement)doc.DocumentElement.FirstChild; }
    private static XmlElement Item(XmlDocument doc) { return (XmlElement)Body(doc).SelectSingleNode("Item"); }

    private static void NormalCases()
    {
        string[] actual = CulturalOrderTerminalPricingAntiArbitrageModel.CatalogueDefNames();
        Check(actual.Length == Names.Length, "catalogue length");
        for (int i = 0; i < Names.Length; i++) Check(actual[i] == Names[i], "catalogue " + i);
        actual[0] = "changed";
        Check(CulturalOrderTerminalPricingAntiArbitrageModel.CatalogueDefNames()[0] == Names[0], "catalogue defensive copy");
        int[] goodwills = { -100, 14, 15, 39, 40, 74, 75, 100 };
        int[] discounts = { 0, 0, 5, 5, 10, 10, 15, 15 };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> active = new List<string>();
            for (int d = 3; d >= 0; d--) if ((mask & (1 << d)) != 0) active.Add(Dlcs[d]);
            for (int g = 0; g < goodwills.Length; g++) for (int c = 0; c < 2; c++)
            {
                bool compact = c == 1;
                CulturalOrderTerminalPricingAntiArbitrageModel model = Create(goodwills[g], compact, 0.8m, active);
                Check(model.Count == 36 && model.DlcCount == active.Count, "counts");
                int pos = 0;
                for (int d = 0; d < 4; d++) if ((mask & (1 << d)) != 0) Check(model.GetDlc(pos++) == Dlcs[d], "DLC canonical order");
                bool all = true;
                for (int i = 0; i < 36; i++)
                {
                    TerminalPricingQuote quote = model[i];
                    int discount = discounts[g] + (compact ? 10 : 0);
                    int price = (int)Math.Round((100.0 + i * 4.0) * 1.25 * (100 - discount) / 100.0);
                    decimal sale = (i % 2 == 0 && compact ? 110m + i : 80m + i) * 0.8m;
                    bool noArbitrage = sale <= price;
                    all = all && noArbitrage;
                    Check(quote.Item.DefName == Names[i] && quote.Culture == Cultures[i / 6], "identity and culture");
                    Check(quote.DiscountPercent == discount && quote.PurchaseSilver == price, "discount and price");
                    Check(quote.Quality == (i % 2 != 0 ? "None" : compact ? "Good" : "Normal"), "quality");
                    Check(quote.SaleSilver == sale && quote.Profit == sale - price && quote.NoArbitrage == noArbitrage, "sale and profit");
                }
                Check(model.AllNoArbitrage == all, "aggregate no arbitrage");
                string xml = model.ToXml();
                CulturalOrderTerminalPricingAntiArbitrageModel restored = CulturalOrderTerminalPricingAntiArbitrageModel.FromXml(xml);
                Check(restored.ToXml() == xml && restored.Digest == model.Digest, "exact XML round trip");
                Check(restored.Goodwill == goodwills[g] && restored.TradeCompact == compact && restored.SaleFactor == 0.8m, "round trip settings");
            }
        }
        List<TerminalPricingItem> special = Items();
        special[0] = new TerminalPricingItem(Names[0], 0f, false, 0m, 0m);
        special[1] = new TerminalPricingItem(Names[1], 1f, false, 0m, 0m);
        special[2] = new TerminalPricingItem(Names[2], 1.01f, false, 0m, 0m);
        special[3] = new TerminalPricingItem(Names[3], 10f, false, 0m, 0m);
        special[4] = new TerminalPricingItem(Names[4], 2f, false, 0m, 0m);
        special[5] = new TerminalPricingItem(Names[5], 10000000f, true, 10000000m, 10000000m);
        CulturalOrderTerminalPricingAntiArbitrageModel edge = new CulturalOrderTerminalPricingAntiArbitrageModel(special, 75, true, 10m, new string[0]);
        Check(edge[0].PurchaseSilver == 188 && edge[1].PurchaseSilver == 188, "fallback and midpoint rounding");
        Check(edge[2].PurchaseSilver == 60 && edge[3].PurchaseSilver == 60 && edge[4].PurchaseSilver == 60, "minimum price");
        Check(edge[5].PurchaseSilver == 9375000 && edge[5].SaleSilver == 100000000m && !edge.AllNoArbitrage, "maximum values and arbitrage");
        Check(CulturalOrderTerminalPricingAntiArbitrageModel.FromXml(edge.ToXml()).ToXml() == edge.ToXml(), "edge XML round trip");
        Check(Create(-100, false, 0m, new string[0]).AllNoArbitrage, "zero sale factor");
        List<TerminalPricingItem> equal = Items();
        equal[0] = new TerminalPricingItem(Names[0], 100f, false, 125m, 125m);
        Check(new CulturalOrderTerminalPricingAntiArbitrageModel(equal, 0, false, 1m, new string[0])[0].NoArbitrage, "zero profit allowed");
        List<TerminalPricingItem> reversed = Items(); reversed.Reverse();
        Check(new CulturalOrderTerminalPricingAntiArbitrageModel(reversed, 0, false, 1m, new string[0])[0].Item.DefName == Names[0], "input order canonicalized");
    }

    private static void InvalidInputs()
    {
        Reject(delegate { new TerminalPricingItem(null, 1f, false, 1m, 1m); }, "null name");
        Reject(delegate { new TerminalPricingItem(" ", 1f, false, 1m, 1m); }, "empty name");
        Reject(delegate { new TerminalPricingItem("Anomaly", 1f, false, 1m, 1m); }, "unknown item");
        float[] badFloats = { -1f, Single.NaN, Single.PositiveInfinity, Single.NegativeInfinity, 10000001f };
        foreach (float value in badFloats) Reject(delegate { new TerminalPricingItem(Names[0], value, false, 1m, 1m); }, "invalid base " + value);
        Reject(delegate { new TerminalPricingItem(Names[0], 1f, true, -1m, 1m); }, "negative normal");
        Reject(delegate { new TerminalPricingItem(Names[0], 1f, true, 10000001m, 1m); }, "large normal");
        Reject(delegate { new TerminalPricingItem(Names[0], 1f, true, 1m, -1m); }, "negative good");
        Reject(delegate { new TerminalPricingItem(Names[0], 1f, true, 1m, 10000001m); }, "large good");
        Reject(delegate { new TerminalPricingItem(Names[0], 1f, false, 1m, 2m); }, "quality mismatch");
        Reject(delegate { new CulturalOrderTerminalPricingAntiArbitrageModel(null, 0, false, 1m, Dlcs); }, "null catalogue");
        Reject(delegate { new CulturalOrderTerminalPricingAntiArbitrageModel(Items(), 0, false, 1m, null); }, "null DLCs");
        Reject(delegate { Create(-101, false, 1m, Dlcs); }, "goodwill below range");
        Reject(delegate { Create(101, false, 1m, Dlcs); }, "goodwill above range");
        Reject(delegate { Create(0, false, -0.01m, Dlcs); }, "factor below range");
        Reject(delegate { Create(0, false, 10.01m, Dlcs); }, "factor above range");
        List<TerminalPricingItem> missing = Items(); missing.RemoveAt(0);
        Reject(delegate { new CulturalOrderTerminalPricingAntiArbitrageModel(missing, 0, false, 1m, Dlcs); }, "missing item");
        List<TerminalPricingItem> duplicate = Items(); duplicate.Add(duplicate[0]);
        Reject(delegate { new CulturalOrderTerminalPricingAntiArbitrageModel(duplicate, 0, false, 1m, Dlcs); }, "duplicate item");
        List<TerminalPricingItem> nulled = Items(); nulled[0] = null;
        Reject(delegate { new CulturalOrderTerminalPricingAntiArbitrageModel(nulled, 0, false, 1m, Dlcs); }, "null item");
        Reject(delegate { Create(0, false, 1m, new string[] { "Anomaly" }); }, "Anomaly DLC");
        Reject(delegate { Create(0, false, 1m, new string[] { "royalty" }); }, "case sensitive DLC");
        Reject(delegate { Create(0, false, 1m, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { Create(0, false, 1m, new string[] { null }); }, "null DLC");
        Reject(delegate { Create(0, false, 1m, new string[] { " " }); }, "blank DLC");
        Reject(delegate { CulturalOrderTerminalPricingAntiArbitrageModel.FromXml(null); }, "null XML");
        Reject(delegate { CulturalOrderTerminalPricingAntiArbitrageModel.FromXml(" "); }, "blank XML");
        Reject(delegate { CulturalOrderTerminalPricingAntiArbitrageModel.FromXml(new string('x', 100001)); }, "oversized XML");
    }

    private static void XmlCases()
    {
        string xml = Create(76, true, 0.8m, Dlcs).ToXml();
        Check(Rehash(Parse(xml)) == xml, "independent payload hash matches");
        XmlDocument validEdit = Parse(xml); Body(validEdit).SetAttribute("goodwill", "77");
        string changed = Rehash(validEdit);
        Check(CulturalOrderTerminalPricingAntiArbitrageModel.FromXml(changed).Goodwill == 77, "rehash permits valid edit; hash is not authentication");
        Reject(delegate { CulturalOrderTerminalPricingAntiArbitrageModel.FromXml(xml.Replace("goodwill=\"76\"", "goodwill=\"77\"")); }, "unhashed edit");
        Reject(delegate { CulturalOrderTerminalPricingAntiArbitrageModel.FromXml("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///C:/secret'>]>" + xml); }, "DTD injection");
        Mutation(xml, delegate(XmlDocument d) { Body(d).SetAttribute("version", "2"); }, "version");
        Mutation(xml, delegate(XmlDocument d) { Body(d).RemoveAttribute("version"); }, "missing version");
        Mutation(xml, delegate(XmlDocument d) { Body(d).SetAttribute("extra", "x"); }, "extra body attribute");
        Mutation(xml, delegate(XmlDocument d) { Body(d).SetAttribute("goodwill", "101"); }, "goodwill high");
        Mutation(xml, delegate(XmlDocument d) { Body(d).SetAttribute("goodwill", "-101"); }, "goodwill low");
        Mutation(xml, delegate(XmlDocument d) { Body(d).SetAttribute("goodwill", "bad"); }, "goodwill syntax");
        Mutation(xml, delegate(XmlDocument d) { Body(d).SetAttribute("compact", "maybe"); }, "compact syntax");
        Mutation(xml, delegate(XmlDocument d) { Body(d).SetAttribute("saleFactor", "10.1"); }, "factor range");
        Mutation(xml, delegate(XmlDocument d) { Body(d).SetAttribute("saleFactor", "NaN"); }, "factor syntax");
        Mutation(xml, delegate(XmlDocument d) { Item(d).SetAttribute("def", "Anomaly"); }, "unknown item");
        Mutation(xml, delegate(XmlDocument d) { Item(d).RemoveAttribute("def"); }, "missing item attribute");
        Mutation(xml, delegate(XmlDocument d) { Item(d).SetAttribute("extra", "x"); }, "extra item attribute");
        Mutation(xml, delegate(XmlDocument d) { Item(d).SetAttribute("base", "NaN"); }, "NaN base");
        Mutation(xml, delegate(XmlDocument d) { Item(d).SetAttribute("base", "-1"); }, "negative base");
        Mutation(xml, delegate(XmlDocument d) { Item(d).SetAttribute("quality", "no"); }, "quality syntax");
        Mutation(xml, delegate(XmlDocument d) { Item(d).SetAttribute("quality", "false"); }, "inconsistent quality values");
        Mutation(xml, delegate(XmlDocument d) { Item(d).SetAttribute("normal", "-1"); }, "negative normal");
        Mutation(xml, delegate(XmlDocument d) { Item(d).SetAttribute("good", "10000001"); }, "excess good");
        Mutation(xml, delegate(XmlDocument d) { Item(d).AppendChild(d.CreateTextNode("x")); }, "item text");
        Mutation(xml, delegate(XmlDocument d) { Body(d).RemoveChild(Item(d)); }, "missing item");
        Mutation(xml, delegate(XmlDocument d) { Body(d).AppendChild(Item(d).CloneNode(true)); }, "duplicate item");
        Mutation(xml, delegate(XmlDocument d) { Body(d).AppendChild(d.CreateElement("Unknown")); }, "unknown element");
        Mutation(xml, delegate(XmlDocument d) { Body(d).AppendChild(d.CreateComment("x")); }, "comment child");
        Mutation(xml, delegate(XmlDocument d) { ((XmlElement)Body(d).SelectSingleNode("Dlc")).SetAttribute("name", "Anomaly"); }, "Anomaly DLC");
        Mutation(xml, delegate(XmlDocument d) { ((XmlElement)Body(d).SelectSingleNode("Dlc")).SetAttribute("name", "Ideology"); }, "duplicate DLC");
        Mutation(xml, delegate(XmlDocument d) { ((XmlElement)Body(d).SelectSingleNode("Dlc")).SetAttribute("extra", "x"); }, "extra DLC attribute");
        Mutation(xml, delegate(XmlDocument d) { Body(d).AppendChild(Body(d).SelectSingleNode("Dlc").CloneNode(true)); }, "too many DLCs");
        Mutation(xml, delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); }, "extra envelope attribute");
        Mutation(xml, delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("Unexpected")); }, "extra envelope child");
    }

    public static int Main()
    {
        try { NormalCases(); InvalidInputs(); XmlCases(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
