using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

internal static class GenePackExtractionAndRegrowthCycleModelTests
{
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " (accepted)"); }
        catch (Exception ex) { Check(ex is T, name + " (" + ex.GetType().Name + ")"); }
    }

    private static GenePackExtractionAndRegrowthCycleModel Make(string[] dlcs, int capacity)
    {
        return new GenePackExtractionAndRegrowthCycleModel(dlcs,
            new ExtractionCycleGene[] { new ExtractionCycleGene("z", 2.25m), new ExtractionCycleGene("a", 1.5m) },
            new ExtractionCycleDonor[] { new ExtractionCycleDonor("z", 5), new ExtractionCycleDonor("a", 0) },
            new ExtractionCyclePack[] { new ExtractionCyclePack("p", new string[] { "z", "a" }) }, capacity);
    }

    private static XmlDocument Parse(string xml)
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

    private static string Hash(string text)
    {
        using (SHA256 sha = SHA256.Create())
        {
            StringBuilder result = new StringBuilder();
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(text))) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return result.ToString();
        }
    }

    private static string Rehash(XmlDocument doc)
    {
        doc.DocumentElement.RemoveAttribute("sha256");
        string hash = Hash(doc.OuterXml);
        doc.DocumentElement.SetAttribute("sha256", hash);
        return doc.OuterXml;
    }

    private static void MutateReject(string xml, string name, Action<XmlDocument> mutation)
    {
        XmlDocument doc = Parse(xml);
        mutation(doc);
        string changed = Rehash(doc);
        XmlDocument check = Parse(changed);
        string digest = check.DocumentElement.GetAttribute("sha256");
        check.DocumentElement.RemoveAttribute("sha256");
        Check(digest == Hash(check.OuterXml), name + " recomputed digest");
        try { GenePackExtractionAndRegrowthCycleModel.FromXml(changed); Check(false, name + " (accepted)"); }
        catch (Exception ex) { Check(ex is FormatException || ex is ArgumentException, name + " (" + ex.GetType().Name + ")"); }
    }

    private static XmlElement Element(XmlDocument d, string path) { return (XmlElement)d.SelectSingleNode(path); }

    private static void Run()
    {
        string[] all = new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" };
        GenePackExtractionAndRegrowthCycleModel model = Make(all, 3);
        Check(String.Join(",", model.Dlcs) == "Biotech,Ideology,Odyssey,Royalty", "sorted DLCs");
        Check(model.Genes[0].Id == "a" && model.Donors[0].Id == "a", "sorted catalog and donors");
        Check(String.Join(",", model.Packs[0].GeneIds) == "a,z", "sorted pack genes");
        Check(model.BankCapacity == 3 && model.FreeSlots == 2, "capacity");
        Check(model.MarketValue("p") == 3.75m, "sum market value");
        Check(model.Donors[1].RemainingDays(0) == 5 && model.Donors[1].RemainingDays(4) == 1, "remaining days");
        Check(!model.Donors[1].IsReady(4) && model.Donors[1].IsReady(5) && model.Donors[1].IsReady(6), "readiness boundary");
        Check(model.Donors[1].RemainingDays(5) == 0 && model.Donors[1].RemainingDays(Int32.MaxValue) == 0, "remaining boundary");
        GenePackExtractionAndRegrowthCycleModel next = model.Extract("z", "q", new string[] { "z" }, 5, 2);
        Check(next.Packs.Count == 2 && next.FreeSlots == 1 && next.MarketValue("q") == 2.25m, "extract pack");
        Check(next.Donors[1].NextAvailableDay == 7 && !next.Donors[1].IsReady(6) && next.Donors[1].IsReady(7), "extract cooldown");
        Check(model.Packs.Count == 1 && model.Donors[1].NextAvailableDay == 5, "snapshot unchanged");
        GenePackExtractionAndRegrowthCycleModel zero = model.Extract("a", "q", new string[] { "a" }, 0, 0);
        Check(zero.Donors[0].IsReady(0), "zero cooldown");
        Check(model.Extract("a", "q", new string[] { "a" }, Int32.MaxValue, 0).Donors[0].NextAvailableDay == Int32.MaxValue, "maximum day");
        Reject<OverflowException>(delegate { model.Extract("a", "q", new string[] { "a" }, Int32.MaxValue, 1); }, "cooldown overflow");
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int i = 0; i < all.Length; i++) if ((mask & (1 << i)) != 0) dlcs.Add(all[i]);
            GenePackExtractionAndRegrowthCycleModel variant = Make(dlcs.ToArray(), 2);
            Check(variant.Dlcs.Count == dlcs.Count, "DLC subset " + mask);
            if ((mask & 4) != 0) Check(variant.Extract("a", "q", new string[] { "a" }, 0, 1).Packs.Count == 2, "Biotech enabled " + mask);
            else Reject<InvalidOperationException>(delegate { variant.Extract("a", "q", new string[] { "a" }, 0, 1); }, "Biotech missing " + mask);
            Check(GenePackExtractionAndRegrowthCycleModel.FromXml(variant.ToXml()).ToXml() == variant.ToXml(), "DLC subset XML " + mask);
        }
        Reject<ArgumentException>(delegate { Make(new string[] { "Anomaly" }, 2); }, "excluded DLC");
        Reject<ArgumentException>(delegate { Make(new string[] { "biotech" }, 2); }, "DLC case");
        Reject<ArgumentException>(delegate { Make(new string[] { "Biotech", "Biotech" }, 2); }, "duplicate DLC");
        Reject<ArgumentNullException>(delegate { Make(null, 2); }, "null DLC list");
        Reject<ArgumentException>(delegate { new ExtractionCycleGene(" ", 0m); }, "blank gene ID");
        Reject<ArgumentNullException>(delegate { new ExtractionCycleGene(null, 0m); }, "null gene ID");
        Reject<ArgumentException>(delegate { new ExtractionCycleGene(" a", 0m); }, "untrimmed ID");
        Reject<XmlException>(delegate { new ExtractionCycleGene("a\u0001", 0m); }, "invalid XML character");
        Reject<ArgumentOutOfRangeException>(delegate { new ExtractionCycleGene("a", -0.01m); }, "negative value");
        Check(new ExtractionCycleGene("a", 0m).MarketValue == 0m, "zero value");
        Reject<ArgumentOutOfRangeException>(delegate { new ExtractionCycleDonor("a", -1); }, "negative next day");
        Reject<ArgumentOutOfRangeException>(delegate { new ExtractionCycleDonor("a", 0).IsReady(-1); }, "negative ready day");
        Reject<ArgumentOutOfRangeException>(delegate { new ExtractionCycleDonor("a", 0).RemainingDays(-1); }, "negative remaining day");
        Reject<ArgumentNullException>(delegate { new ExtractionCyclePack("p", null); }, "null pack genes");
        Reject<ArgumentException>(delegate { new ExtractionCyclePack("p", new string[0]); }, "empty pack");
        Reject<ArgumentException>(delegate { new ExtractionCyclePack("p", new string[] { "a", "a" }); }, "duplicate pack gene");
        List<string> ids = new List<string>(); List<ExtractionCycleGene> genes = new List<ExtractionCycleGene>();
        for (int i = 0; i < 301; i++) { string id = "g" + i.ToString("D3", CultureInfo.InvariantCulture); ids.Add(id); genes.Add(new ExtractionCycleGene(id, 0m)); }
        Check(new ExtractionCyclePack("p", ids.GetRange(0, 300)).GeneIds.Count == 300, "300 pack genes");
        Reject<ArgumentException>(delegate { new ExtractionCyclePack("p", ids); }, "301 pack genes");
        Check(new GenePackExtractionAndRegrowthCycleModel(new string[0], genes.GetRange(0, 300), new ExtractionCycleDonor[0], new ExtractionCyclePack[0], 0).FreeSlots == 0, "300 catalog genes zero capacity");
        Reject<ArgumentException>(delegate { new GenePackExtractionAndRegrowthCycleModel(new string[0], genes, new ExtractionCycleDonor[0], new ExtractionCyclePack[0], 0); }, "301 catalog genes");
        Reject<ArgumentException>(delegate { new GenePackExtractionAndRegrowthCycleModel(new string[0], new ExtractionCycleGene[0], new ExtractionCycleDonor[0], new ExtractionCyclePack[0], 0); }, "empty catalog");
        Reject<ArgumentNullException>(delegate { new GenePackExtractionAndRegrowthCycleModel(all, null, new ExtractionCycleDonor[0], new ExtractionCyclePack[0], 0); }, "null catalog");
        Reject<ArgumentNullException>(delegate { new GenePackExtractionAndRegrowthCycleModel(all, genes, null, new ExtractionCyclePack[0], 0); }, "null donors");
        Reject<ArgumentNullException>(delegate { new GenePackExtractionAndRegrowthCycleModel(all, genes, new ExtractionCycleDonor[0], null, 0); }, "null packs");
        Reject<ArgumentOutOfRangeException>(delegate { Make(all, -1); }, "negative capacity");
        Reject<ArgumentException>(delegate { Make(all, 0); }, "over capacity");
        Reject<ArgumentException>(delegate { new GenePackExtractionAndRegrowthCycleModel(all, new ExtractionCycleGene[] { null }, new ExtractionCycleDonor[0], new ExtractionCyclePack[0], 0); }, "null gene");
        Reject<ArgumentException>(delegate { new GenePackExtractionAndRegrowthCycleModel(all, new ExtractionCycleGene[] { genes[0], genes[0] }, new ExtractionCycleDonor[0], new ExtractionCyclePack[0], 0); }, "duplicate gene");
        Reject<ArgumentException>(delegate { new GenePackExtractionAndRegrowthCycleModel(all, genes, new ExtractionCycleDonor[] { null }, new ExtractionCyclePack[0], 0); }, "null donor");
        Reject<ArgumentException>(delegate { new GenePackExtractionAndRegrowthCycleModel(all, genes, new ExtractionCycleDonor[] { new ExtractionCycleDonor("a", 0), new ExtractionCycleDonor("a", 1) }, new ExtractionCyclePack[0], 0); }, "duplicate donor");
        Reject<ArgumentException>(delegate { new GenePackExtractionAndRegrowthCycleModel(all, genes, new ExtractionCycleDonor[0], new ExtractionCyclePack[] { null }, 1); }, "null pack");
        Reject<ArgumentException>(delegate { new GenePackExtractionAndRegrowthCycleModel(all, genes, new ExtractionCycleDonor[0], new ExtractionCyclePack[] { new ExtractionCyclePack("p", new string[] { "unknown" }) }, 1); }, "unknown pack gene");
        Reject<ArgumentException>(delegate { model.MarketValue("missing"); }, "unknown market pack");
        Reject<ArgumentException>(delegate { model.Extract("missing", "q", new string[] { "a" }, 0, 0); }, "unknown donor");
        Reject<InvalidOperationException>(delegate { model.Extract("z", "q", new string[] { "a" }, 4, 0); }, "regrowing donor");
        Reject<InvalidOperationException>(delegate { Make(all, 1).Extract("a", "q", new string[] { "a" }, 0, 0); }, "full bank");
        Reject<ArgumentException>(delegate { model.Extract("a", "p", new string[] { "a" }, 0, 0); }, "duplicate extracted pack");
        Reject<ArgumentException>(delegate { model.Extract("a", "q", new string[] { "missing" }, 0, 0); }, "unknown extracted gene");
        Reject<ArgumentOutOfRangeException>(delegate { model.Extract("a", "q", new string[] { "a" }, -1, 0); }, "negative extract day");
        Reject<ArgumentOutOfRangeException>(delegate { model.Extract("a", "q", new string[] { "a" }, 0, -1); }, "negative cooldown");
        GenePackExtractionAndRegrowthCycleModel overflow = new GenePackExtractionAndRegrowthCycleModel(all, new ExtractionCycleGene[] { new ExtractionCycleGene("a", Decimal.MaxValue), new ExtractionCycleGene("b", 1m) }, new ExtractionCycleDonor[0], new ExtractionCyclePack[] { new ExtractionCyclePack("p", new string[] { "a", "b" }) }, 1);
        Reject<OverflowException>(delegate { overflow.MarketValue("p"); }, "market sum overflow");

        string xml = model.ToXml();
        GenePackExtractionAndRegrowthCycleModel round = GenePackExtractionAndRegrowthCycleModel.FromXml(xml);
        Check(round.ToXml() == xml && round.Digest() == model.Digest(), "complete canonical XML roundtrip");
        Check(round.BankCapacity == model.BankCapacity && round.FreeSlots == model.FreeSlots && round.MarketValue("p") == model.MarketValue("p"), "roundtrip derived values");
        Check(round.Genes[0].Id == "a" && round.Genes[0].MarketValue == 1.5m && round.Genes[1].Id == "z" && round.Genes[1].MarketValue == 2.25m, "roundtrip all genes");
        Check(round.Donors[0].Id == "a" && round.Donors[0].NextAvailableDay == 0 && round.Donors[1].Id == "z" && round.Donors[1].NextAvailableDay == 5, "roundtrip all donors");
        Check(round.Packs[0].Id == "p" && String.Join(",", round.Packs[0].GeneIds) == "a,z" && String.Join(",", round.Dlcs) == "Biotech,Ideology,Odyssey,Royalty", "roundtrip packs and DLCs");
        GenePackExtractionAndRegrowthCycleModel escaped = new GenePackExtractionAndRegrowthCycleModel(new string[] { "Biotech" }, new ExtractionCycleGene[] { new ExtractionCycleGene("a<&\"", 0.0001m) }, new ExtractionCycleDonor[] { new ExtractionCycleDonor("d<&", Int32.MaxValue) }, new ExtractionCyclePack[] { new ExtractionCyclePack("p<&", new string[] { "a<&\"" }) }, 1);
        Check(GenePackExtractionAndRegrowthCycleModel.FromXml(escaped.ToXml()).ToXml() == escaped.ToXml(), "escaped identifiers roundtrip");
        Reject<NotSupportedException>(delegate { ((IList<string>)model.Dlcs).Add("Biotech"); }, "read-only DLCs");
        Reject<NotSupportedException>(delegate { ((IList<string>)model.Packs[0].GeneIds).Add("a"); }, "read-only pack genes");
        XmlDocument noHash = Parse(xml); noHash.DocumentElement.RemoveAttribute("sha256");
        Check(Hash(noHash.OuterXml) == model.Digest(), "independent canonical SHA256");
        XmlDocument validChange = Parse(xml); Element(validChange, "/cycle/genes/gene[@id='a']").SetAttribute("value", "7");
        Check(GenePackExtractionAndRegrowthCycleModel.FromXml(Rehash(validChange)).MarketValue("p") == 9.25m, "valid rehashed edit accepted");
        Reject<ArgumentNullException>(delegate { GenePackExtractionAndRegrowthCycleModel.FromXml(null); }, "null XML");
        Reject<ArgumentException>(delegate { GenePackExtractionAndRegrowthCycleModel.FromXml(" "); }, "blank XML");
        Reject<FormatException>(delegate { GenePackExtractionAndRegrowthCycleModel.FromXml(xml.Replace("capacity=\"3\"", "capacity=\"4\"")); }, "unrehashed edit");
        Reject<XmlException>(delegate { GenePackExtractionAndRegrowthCycleModel.FromXml("<!DOCTYPE cycle [<!ENTITY x 'x'>]>" + xml); }, "internal DTD");
        Reject<XmlException>(delegate { GenePackExtractionAndRegrowthCycleModel.FromXml("<!DOCTYPE cycle SYSTEM 'file:///C:/missing.dtd'>" + xml); }, "external DTD");
        MutateReject(xml, "bad version", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("version", "2"); });
        MutateReject(xml, "negative capacity", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("capacity", "-1"); });
        MutateReject(xml, "excess pack capacity", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("capacity", "0"); });
        MutateReject(xml, "extra root attribute", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); });
        MutateReject(xml, "missing root attribute", delegate(XmlDocument d) { d.DocumentElement.RemoveAttribute("version"); });
        MutateReject(xml, "excluded DLC XML", delegate(XmlDocument d) { Element(d, "/cycle/dlcs/dlc").SetAttribute("name", "Anomaly"); });
        MutateReject(xml, "duplicate DLC XML", delegate(XmlDocument d) { Element(d, "/cycle/dlcs").AppendChild(Element(d, "/cycle/dlcs/dlc").CloneNode(true)); });
        MutateReject(xml, "gene negative value", delegate(XmlDocument d) { Element(d, "/cycle/genes/gene").SetAttribute("value", "-1"); });
        MutateReject(xml, "gene invalid value", delegate(XmlDocument d) { Element(d, "/cycle/genes/gene").SetAttribute("value", "NaN"); });
        MutateReject(xml, "gene missing value", delegate(XmlDocument d) { Element(d, "/cycle/genes/gene").RemoveAttribute("value"); });
        MutateReject(xml, "gene extra attribute", delegate(XmlDocument d) { Element(d, "/cycle/genes/gene").SetAttribute("extra", "x"); });
        MutateReject(xml, "duplicate gene XML", delegate(XmlDocument d) { Element(d, "/cycle/genes").AppendChild(Element(d, "/cycle/genes/gene").CloneNode(true)); });
        MutateReject(xml, "negative donor next", delegate(XmlDocument d) { Element(d, "/cycle/donors/donor").SetAttribute("next", "-1"); });
        MutateReject(xml, "overflow donor next", delegate(XmlDocument d) { Element(d, "/cycle/donors/donor").SetAttribute("next", "2147483648"); });
        MutateReject(xml, "unknown gene reference", delegate(XmlDocument d) { Element(d, "/cycle/packs/pack/gene").SetAttribute("id", "unknown"); });
        MutateReject(xml, "duplicate pack gene XML", delegate(XmlDocument d) { Element(d, "/cycle/packs/pack").AppendChild(Element(d, "/cycle/packs/pack/gene").CloneNode(true)); });
        MutateReject(xml, "duplicate pack XML", delegate(XmlDocument d) { Element(d, "/cycle/packs").AppendChild(Element(d, "/cycle/packs/pack").CloneNode(true)); });
        MutateReject(xml, "empty pack XML", delegate(XmlDocument d) { XmlElement p = Element(d, "/cycle/packs/pack"); while (p.HasChildNodes) p.RemoveChild(p.FirstChild); });
        MutateReject(xml, "unexpected element", delegate(XmlDocument d) { Element(d, "/cycle/genes").AppendChild(d.CreateElement("unexpected")); });
        MutateReject(xml, "unexpected gene child", delegate(XmlDocument d) { Element(d, "/cycle/genes/gene").AppendChild(d.CreateElement("x")); });
        MutateReject(xml, "unexpected section attribute", delegate(XmlDocument d) { Element(d, "/cycle/genes").SetAttribute("x", "1"); });
        MutateReject(xml, "missing section", delegate(XmlDocument d) { d.DocumentElement.RemoveChild(Element(d, "/cycle/donors")); });
        MutateReject(xml, "section reordered", delegate(XmlDocument d) { d.DocumentElement.PrependChild(Element(d, "/cycle/genes")); });
        MutateReject(xml, "comment in section", delegate(XmlDocument d) { Element(d, "/cycle/genes").AppendChild(d.CreateComment("x")); });
        MutateReject(xml, "namespaced gene", delegate(XmlDocument d) { Element(d, "/cycle/genes").AppendChild(d.CreateElement("gene", "urn:test")); });
    }

    public static int Main()
    {
        try { Run(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
