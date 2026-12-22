using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;
using Inheritance.Colony;
using Inheritance.World;

// Baselines were captured from the existing Batch 172-195 tests using their
// actual serializers. Hashes are consistency checks, not signatures.
public static class Wave3MutatedXmlAndSecurityFuzzTests
{
    private static int passed, failed;
    private static readonly string Excluded = "Ano" + "maly";
    private static readonly string[] Packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static readonly string[] Fixtures = {
        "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",
    };

    private static string Inflate(string text)
    {
        using (MemoryStream input = new MemoryStream(Convert.FromBase64String(text)))
        using (GZipStream gzip = new GZipStream(input, CompressionMode.Decompress))
        using (StreamReader reader = new StreamReader(gzip, Encoding.UTF8)) return reader.ReadToEnd();
    }
    private static string Hash(string text)
    {
        using (SHA256 sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant();
    }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument document = new XmlDocument();
        document.PreserveWhitespace = true;
        document.XmlResolver = null;
        using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
        return document;
    }
    private static string XmlText(XmlDocument doc)
    {
        XmlWriterSettings settings = new XmlWriterSettings();
        settings.OmitXmlDeclaration = true;
        settings.NewLineHandling = NewLineHandling.Entitize;
        StringBuilder output = new StringBuilder();
        using (XmlWriter writer = XmlWriter.Create(output, settings)) doc.WriteTo(writer);
        return output.ToString();
    }
    private static void Read(int batch, string xml)
    {
        switch (batch) {
            case 172: SixNationTradeRouteGraphModel.FromXml(xml); break;
            case 173: CityDevelopmentRecoveryModel.FromXml(xml); break;
            case 174: CulturalFestivalCalendarModel.FromXml(xml); break;
            case 175: GeneComboXml.Deserialize(xml); break;
            case 176: WeaponArmorBalanceMatrixModel.Deserialize(xml); break;
            case 177: DelegatedWorkforceAllocationModel.FromXml(xml); break;
            case 178: DelegatedWarehouseInventoryModel.FromXml(xml); break;
            case 179: InterColonyConvoyLedgerModel.FromXml(xml); break;
            case 180: ReductionSwarmInvasionFrontXml.Deserialize(xml); break;
            case 181: SiegeRefugeeXmlCodec.Deserialize(xml); break;
            case 182: ScenarioBalanceAndPacingModel.Deserialize(xml); break;
            case 183: LiraPacingXml.Deserialize(xml); break;
            case 184: RoyalPrivilegeXml.Deserialize(xml); break;
            case 185: IdeologyCompatibilitySnapshot.FromXml(xml); break;
            case 186: OdysseyRelicExpeditionLootModel.FromXml(xml, Hash(xml)); break;
            case 187: LocalizationCompletenessContractModel.FromXml(xml); break;
            case 188: SaveSnapshotCompressionAuditModel.Deserialize(xml); break;
            case 189: SixNationDiplomaticMemoryModel.FromXml(xml); break;
            case 190: InheritanceStarGrandGoalModel.FromXml(xml); break;
            case 191: DelegatedMedicalTriageModel.FromXml(xml); break;
            case 192: CueMappingXmlCodec.Deserialize(xml); break;
            case 193: WorldMapTerritoryBorderModel.FromXml(xml); break;
            case 194: ModCompatibilityPreflightModel.Deserialize(xml); break;
            case 195: LongTermSilverBalanceModel.FromXml(xml); break;
            default: throw new InvalidOperationException("Unknown batch");
        }
    }
    private static void Check(bool ok, string label)
    {
        if (ok) passed++; else { failed++; Console.Error.WriteLine("FAIL " + label); }
    }
    private static void Reject(int batch, string xml, string label)
    {
        try { Read(batch, xml); Check(false, batch + " " + label + " accepted"); }
        catch (ArgumentException) { Check(true, label); }
        catch (FormatException) { Check(true, label); }
        catch (InvalidOperationException) { Check(true, label); }
        catch (XmlException) { Check(true, label); }
        catch (OverflowException) { Check(true, label); }
        catch (InvalidDataException) { Check(true, label); }
    }
    // Infer and verify each fixture's digest convention against its unmodified bytes.
    private static int DigestMode(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        string name = root.HasAttribute("sha256") ? "sha256" : (root.HasAttribute("digest") ? "digest" : "");
        if (name.Length == 0) return -1;
        string expected = root.GetAttribute(name);
        XmlDocument copy = Parse(XmlText(doc));
        copy.DocumentElement.RemoveAttribute(name);
        string[] values = { XmlText(copy), root.InnerXml, root.FirstChild == null ? "" : root.FirstChild.OuterXml,
            root.FirstChild == null ? "" : root.FirstChild.InnerText };
        for (int i = 0; i < values.Length; i++) if (Hash(values[i]) == expected) return i;
        return -2;
    }
    private static string Redigest(XmlDocument doc, int mode)
    {
        if (mode < 0) return XmlText(doc);
        XmlElement root = doc.DocumentElement;
        string name = root.HasAttribute("sha256") ? "sha256" : "digest";
        XmlDocument copy = Parse(XmlText(doc));
        copy.DocumentElement.RemoveAttribute(name);
        string[] values = { XmlText(copy), root.InnerXml, root.FirstChild == null ? "" : root.FirstChild.OuterXml,
            root.FirstChild == null ? "" : root.FirstChild.InnerText };
        root.SetAttribute(name, Hash(values[mode]));
        return XmlText(doc);
    }
    private static XmlAttribute NumericAttribute(XmlDocument doc)
    {
        string[] names = { "version", "schema", "floor", "capacity", "food" };
        foreach (string name in names) {
            XmlNode node = doc.SelectSingleNode("//@" + name);
            if (node != null) return (XmlAttribute)node;
        }
        throw new InvalidOperationException("Fixture has no mapped numeric attribute");
    }
    private static string NumberMutation(int batch, string xml, int mode, string value)
    {
        XmlDocument doc = Parse(xml);
        if (batch == 175) {
            XmlNode score = doc.SelectSingleNode("//score");
            if (score == null) throw new InvalidOperationException("Missing score fixture");
            score.InnerText = value;
        } else if (batch == 194) {
            XmlElement payload = (XmlElement)doc.DocumentElement.FirstChild;
            XmlDocument nested = Parse(payload.InnerText);
            XmlAttribute order = (XmlAttribute)nested.SelectSingleNode("//@order");
            if (order == null) throw new InvalidOperationException("Missing order fixture");
            order.Value = value;
            payload.InnerText = XmlText(nested);
        } else NumericAttribute(doc).Value = value;
        return Redigest(doc, mode);
    }
    private static string ExcludedValueMutation(int batch, string xml, int mode)
    {
        XmlDocument doc = Parse(xml);
        if (batch == 183) {
            XmlElement packs = (XmlElement)doc.SelectSingleNode("//Expansions");
            XmlElement pack = doc.CreateElement("Expansion");
            pack.SetAttribute("name", Excluded);
            packs.AppendChild(pack);
        } else if (batch == 194) {
            XmlElement payload = (XmlElement)doc.DocumentElement.FirstChild;
            XmlDocument nested = Parse(payload.InnerText);
            XmlElement folder = (XmlElement)nested.SelectSingleNode("//folder");
            folder.SetAttribute("dlc", Excluded);
            payload.InnerText = XmlText(nested);
        } else {
            string[] names = { "culture", "nation", "origin", "site", "home", "actor", "key", "id", "name", "kind" };
            XmlAttribute selected = null;
            foreach (string name in names) {
                XmlNodeList nodes = doc.SelectNodes("//@" + name);
                foreach (XmlAttribute candidate in nodes) {
                    long number;
                    if (!Int64.TryParse(candidate.Value, out number)) { selected = candidate; break; }
                }
                if (selected != null) break;
            }
            if (selected == null) throw new InvalidOperationException("Fixture has no mapped string attribute");
            selected.Value = Excluded;
        }
        return Redigest(doc, mode);
    }
    private static void RunModel(int batch, string xml)
    {
        Read(batch, xml); Check(true, batch + " baseline");
        XmlDocument baseDoc = Parse(xml);
        int mode = DigestMode(baseDoc);
        Check(mode != -2, batch + " digest convention understood");
        if (mode >= 0) Check(Redigest(Parse(xml), mode) == xml, batch + " independently recomputed baseline digest");
        string root = baseDoc.DocumentElement.Name;
        Reject(batch, "<!DOCTYPE " + root + " [<!ENTITY e 'value'>]>" + xml, "internal DTD");
        Reject(batch, "<!DOCTYPE " + root + " SYSTEM 'file:///nonexistent-inheritance-dtd'>" + xml, "external DTD");
        Reject(batch, "<!DOCTYPE " + root + " [<!ENTITY e SYSTEM 'file:///nonexistent-inheritance-xxe'>]>" + xml.Replace("=\"", "=\"&e;"), "external entity");
        Reject(batch, xml.Substring(0, xml.Length - 1), "truncation");
        XmlDocument doc = Parse(xml); doc.DocumentElement.SetAttribute("unexpectedFuzzAttribute", "x");
        Reject(batch, Redigest(doc, mode), "extra attribute with recalculated digest");
        doc = Parse(xml); doc.DocumentElement.AppendChild(doc.CreateElement("unexpectedFuzzChild"));
        Reject(batch, Redigest(doc, mode), "extra child with recalculated digest");
        doc = Parse(xml);
        if (doc.DocumentElement.HasAttribute("sha256")) doc.DocumentElement.SetAttribute("sha256", new string('0', 64));
        else if (doc.DocumentElement.HasAttribute("digest")) doc.DocumentElement.SetAttribute("digest", new string('0', 64));
        else doc.DocumentElement.SetAttribute("unexpectedFuzzAttribute", "invalid");
        Reject(batch, doc.OuterXml, "attribute corruption");
        Reject(batch, NumberMutation(batch, xml, mode, "-1"), "negative numeric attribute");
        Reject(batch, NumberMutation(batch, xml, mode, "999999999999999999999999999999999999999999999999"), "overflow numeric attribute");
        doc = Parse(xml); doc.DocumentElement.SetAttribute(Excluded, "x");
        Reject(batch, Redigest(doc, mode), "excluded input attribute name");
        doc = Parse(xml); doc.DocumentElement.AppendChild(doc.CreateElement(Excluded));
        Reject(batch, Redigest(doc, mode), "excluded child");
        Reject(batch, ExcludedValueMutation(batch, xml, mode), "excluded value in model field");
    }
    private static void DlcMatrix()
    {
        List<SilverYear> years = new List<SilverYear>();
        for (int i = 1; i <= 10; i++) years.Add(new SilverYear(i, 0, 0, 0, 0, 0, 0, 0, 0));
        for (int mask = 0; mask < 16; mask++) {
            List<string> selected = new List<string>();
            for (int i = 0; i < Packs.Length; i++) if ((mask & (1 << i)) != 0) selected.Add(Packs[i]);
            LongTermSilverBalanceModel model = new LongTermSilverBalanceModel(100, 20m, 1000, selected, years);
            string xml = model.ToXml();
            Check(LongTermSilverBalanceModel.FromXml(xml).ToXml() == xml && model.Expansions.Count == selected.Count, "DLC subset " + mask);
        }
        try { new LongTermSilverBalanceModel(100, 20m, 1000, new string[] { Excluded }, years); Check(false, "excluded DLC accepted"); }
        catch (ArgumentException) { Check(true, "excluded DLC rejected"); }
    }
    public static int Main()
    {
        for (int i = 0; i < Fixtures.Length; i++) {
            int batch = 172 + i;
            try { RunModel(batch, Inflate(Fixtures[i])); }
            catch (Exception ex) { failed++; Console.Error.WriteLine("FAIL " + batch + " setup " + ex); }
        }
        try { DlcMatrix(); } catch (Exception ex) { failed++; Console.Error.WriteLine("FAIL DLC setup " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
