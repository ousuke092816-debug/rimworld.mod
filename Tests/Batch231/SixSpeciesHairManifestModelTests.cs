using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

public static class SixSpeciesHairManifestModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Labels = { "Starmound Female", "Starmound Male", "Irontree Female", "Irontree Male", "Forge Female", "Forge Male", "Whitecrown Female", "Whitecrown Male", "Tidering Female", "Tidering Male", "Skymark Female", "Skymark Male", "Sphere BraidCrown", "Sphere ShortBob", "Sphere LongTied", "Sphere FluffyCurls" };

    private static void Check(bool value, string name)
    {
        if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (XmlException) { Check(true, name); }
        catch (NotSupportedException) { Check(true, name); }
    }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument document = new XmlDocument();
        document.XmlResolver = null;
        using (StringReader input = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
        return document;
    }
    private sealed class Utf8Writer : StringWriter
    {
        public override Encoding Encoding { get { return new UTF8Encoding(false); } }
    }
    private static string Render(XmlDocument document)
    {
        XmlWriterSettings settings = new XmlWriterSettings();
        settings.Indent = true; settings.NewLineChars = "\n"; settings.NewLineHandling = NewLineHandling.None;
        using (Utf8Writer output = new Utf8Writer())
        {
            using (XmlWriter writer = XmlWriter.Create(output, settings)) document.WriteTo(writer);
            return output.ToString();
        }
    }
    private static string Rehash(XmlDocument document)
    {
        XmlNode root = document.DocumentElement;
        XmlNode digest = root.SelectSingleNode("sha256");
        root.RemoveChild(digest);
        string payload = Render(document);
        using (SHA256 sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(new UTF8Encoding(false).GetBytes(payload));
            StringBuilder value = new StringBuilder();
            foreach (byte b in hash) value.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            digest.InnerText = value.ToString();
        }
        root.AppendChild(digest);
        return Render(document);
    }
    private static void TestCombinations()
    {
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> input = new List<string>();
            for (int i = 3; i >= 0; i--) if ((mask & (1 << i)) != 0) input.Add(Packs[i]);
            SixSpeciesHairManifestModel model = new SixSpeciesHairManifestModel(input);
            int index = 0;
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) Check(model.EnabledDlc[index++] == Packs[i], "DLC order " + mask);
            Check(model.EnabledDlc.Count == input.Count, "DLC count " + mask);
            string xml = model.SerializeXml();
            SixSpeciesHairManifestModel copy = SixSpeciesHairManifestModel.DeserializeXml(xml);
            Check(copy.SerializeXml() == xml, "exact XML round trip " + mask);
            Check(copy.Digest == model.Digest && model.Digest.Length == 64, "digest " + mask);
            model.ValidateHairDefsXml(model.ExportHairDefsXml());
            Check(true, "HairDef valid " + mask);
        }
        Reject(delegate { new SixSpeciesHairManifestModel(null); }, "null DLC");
        foreach (string bad in new string[] { "Anomaly", "anomaly", "royalty", " Royalty", "", " ", null, "Unknown" })
        {
            string entry = bad;
            Reject(delegate { new SixSpeciesHairManifestModel(new string[] { entry }); }, "bad DLC " + entry);
        }
        Reject(delegate { new SixSpeciesHairManifestModel(new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
    }
    private static void TestStyles(SixSpeciesHairManifestModel model)
    {
        Check(model.Styles.Count == 16, "style count");
        List<string> paths = new List<string>();
        for (int i = 0; i < 16; i++)
        {
            SixSpeciesHairStyle style = model.Styles[i];
            string id = "H" + (i + 1).ToString("D2", CultureInfo.InvariantCulture);
            string presentation = i < 12 ? (i % 2 == 0 ? "Female" : "Male") : (i == 12 ? "Female" : (i == 14 ? "Male" : "Unisex"));
            Check(style.Id == id && style.Label == Labels[i] && style.Presentation == presentation, "style metadata " + id);
            Check(style.DefName == "INH_Hair_" + id && style.TexturePath == "Things/Pawn/Humanlike/Hairs/INH_Hair_" + id, "style identity " + id);
            Check(style.Cultures.Count == (i < 12 ? 1 : 6), "culture count " + id);
            for (int j = 0; j < style.Cultures.Count; j++) Check(style.Cultures[j] == Cultures[i < 12 ? i / 2 : j], "culture " + id);
            Check(style.PngPaths.Count == 3, "path count " + id);
            string[] directions = { "south", "east", "north" };
            for (int j = 0; j < 3; j++)
            {
                Check(style.PngPaths[j] == "Mods/Inheritance.Core/Textures/" + style.TexturePath + "_" + directions[j] + ".png", "path " + id);
                paths.Add(style.PngPaths[j]);
            }
        }
        model.ValidatePngPaths(paths); Check(true, "complete inventory");
        paths.Reverse(); model.ValidatePngPaths(paths); Check(true, "unordered inventory");
        Reject(delegate { model.ValidatePngPaths(null); }, "null inventory");
        List<string> missing = new List<string>(paths); missing.RemoveAt(0);
        Reject(delegate { model.ValidatePngPaths(missing); }, "missing path");
        List<string> duplicate = new List<string>(paths); duplicate.Add(paths[0]);
        Reject(delegate { model.ValidatePngPaths(duplicate); }, "duplicate path");
        foreach (string bad in new string[] { null, "", "unexpected.png", paths[0].ToUpperInvariant() })
        {
            List<string> invalid = new List<string>(paths); invalid[0] = bad;
            Reject(delegate { model.ValidatePngPaths(invalid); }, "invalid path " + bad);
        }
        Reject(delegate { ((IList<SixSpeciesHairStyle>)model.Styles).Add(model.Styles[0]); }, "styles immutable");
        Reject(delegate { ((IList<string>)model.EnabledDlc).Add("Royalty"); }, "DLC immutable");
        Reject(delegate { ((IList<string>)model.Styles[0].Cultures).Add("Forge"); }, "cultures immutable");
        Reject(delegate { ((IList<string>)model.Styles[0].PngPaths).Clear(); }, "paths immutable");
    }
    private static void TestChannels()
    {
        for (int a = 0; a <= 255; a++) for (int b = 0; b <= 255; b++)
            Check(SixSpeciesHairManifestModel.MultiplyChannel(a, b) == (int)Math.Floor((double)a * b / 255.0 + 0.5), "channel " + a + "," + b);
        foreach (int n in new int[] { Int32.MinValue, -1, 256, Int32.MaxValue })
        {
            int value = n;
            Reject(delegate { SixSpeciesHairManifestModel.MultiplyChannel(value, 0); }, "source range " + value);
            Reject(delegate { SixSpeciesHairManifestModel.MultiplyChannel(0, value); }, "tint range " + value);
        }
    }
    private static void TestXml(SixSpeciesHairManifestModel model)
    {
        string xml = model.SerializeXml();
        XmlDocument baseline = Parse(xml);
        Check(Rehash(baseline) == xml, "independent digest serialization matches baseline");
        string[] nodes = { "/SixSpeciesHairManifest/palette/base", "/SixSpeciesHairManifest/palette/shadow", "/SixSpeciesHairManifest/palette/highlight", "/SixSpeciesHairManifest/palette/outline", "/SixSpeciesHairManifest/palette/accessoryLight", "/SixSpeciesHairManifest/palette/accessoryDark", "/SixSpeciesHairManifest/palette/sourceBackground", "/SixSpeciesHairManifest/styles/style[1]/label", "/SixSpeciesHairManifest/styles/style[1]/presentation", "/SixSpeciesHairManifest/styles/style[1]/defName", "/SixSpeciesHairManifest/styles/style[1]/texPath", "/SixSpeciesHairManifest/styles/style[1]/cultures/culture", "/SixSpeciesHairManifest/styles/style[1]/pngs/png[1]", "/SixSpeciesHairManifest/styles/style[16]/label" };
        foreach (string path in nodes)
        {
            XmlDocument mutated = Parse(xml); mutated.SelectSingleNode(path).InnerText += "X";
            string rehashed = Rehash(mutated);
            Reject(delegate { SixSpeciesHairManifestModel.DeserializeXml(rehashed); }, "rehashed mutation " + path);
        }
        string[] attributes = { "/SixSpeciesHairManifest/@version", "/SixSpeciesHairManifest/styles/style[1]/@id", "/SixSpeciesHairManifest/styles/style[16]/@id" };
        foreach (string path in attributes)
        {
            XmlDocument mutated = Parse(xml); mutated.SelectSingleNode(path).Value += "X";
            string rehashed = Rehash(mutated);
            Reject(delegate { SixSpeciesHairManifestModel.DeserializeXml(rehashed); }, "rehashed attribute " + path);
        }
        foreach (string path in new string[] { "/SixSpeciesHairManifest/palette/base", "/SixSpeciesHairManifest/styles/style[2]", "/SixSpeciesHairManifest/styles/style[1]/pngs/png[2]" })
        {
            XmlDocument mutated = Parse(xml); XmlNode node = mutated.SelectSingleNode(path); node.ParentNode.RemoveChild(node);
            string rehashed = Rehash(mutated);
            Reject(delegate { SixSpeciesHairManifestModel.DeserializeXml(rehashed); }, "rehashed removal " + path);
        }
        XmlDocument extra = Parse(xml); extra.DocumentElement.SetAttribute("extra", "1");
        string extraXml = Rehash(extra); Reject(delegate { SixSpeciesHairManifestModel.DeserializeXml(extraXml); }, "rehashed extra attribute");
        XmlDocument extraElement = Parse(xml); extraElement.DocumentElement.AppendChild(extraElement.CreateElement("extra"));
        string extraElementXml = Rehash(extraElement); Reject(delegate { SixSpeciesHairManifestModel.DeserializeXml(extraElementXml); }, "rehashed extra element");
        XmlDocument anomaly = Parse(xml); anomaly.SelectSingleNode("/SixSpeciesHairManifest/dlc/pack").InnerText = "Anomaly";
        string anomalyXml = Rehash(anomaly); Reject(delegate { SixSpeciesHairManifestModel.DeserializeXml(anomalyXml); }, "rehashed Anomaly");
        Reject(delegate { SixSpeciesHairManifestModel.DeserializeXml(xml.Replace(model.Digest, new string('0', 64))); }, "bad digest");
        foreach (string bad in new string[] { null, "", " ", "<bad/>", "<", new string('x', 1048577) })
        {
            string value = bad; Reject(delegate { SixSpeciesHairManifestModel.DeserializeXml(value); }, "bad XML");
        }
        string dtd = xml.Replace("?>", "?><!DOCTYPE SixSpeciesHairManifest [<!ENTITY injected 'x'>]>");
        Reject(delegate { SixSpeciesHairManifestModel.DeserializeXml(dtd); }, "manifest DTD");
        string defs = model.ExportHairDefsXml();
        Reject(delegate { model.ValidateHairDefsXml(defs.Replace("?>", "?><!DOCTYPE Defs [<!ENTITY x 'y'>]>")); }, "HairDef DTD");
        Reject(delegate { model.ValidateHairDefsXml(defs.Replace("INH_Hair_H01", "INH_Hair_H99")); }, "HairDef mutation");
        XmlDocument defsDoc = Parse(defs);
        Check(defsDoc.SelectNodes("/Defs/HairDef").Count == 16, "HairDef count");
        for (int i = 0; i < 16; i++)
        {
            XmlNode node = defsDoc.SelectNodes("/Defs/HairDef")[i]; SixSpeciesHairStyle s = model.Styles[i];
            Check(node.ChildNodes.Count == 3 && node.SelectSingleNode("defName").InnerText == s.DefName && node.SelectSingleNode("label").InnerText == Labels[i] && node.SelectSingleNode("texPath").InnerText == s.TexturePath, "HairDef content " + i);
        }
    }
    public static int Main()
    {
        try { TestCombinations(); TestStyles(new SixSpeciesHairManifestModel(new string[] { "Royalty" })); TestChannels(); TestXml(new SixSpeciesHairManifestModel(new string[] { "Royalty", "Biotech" })); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
