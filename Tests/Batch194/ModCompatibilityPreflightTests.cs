using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

public static class ModCompatibilityPreflightTests
{
    private static int passed;
    private static int failed;
    private static void Check(string name, bool condition)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject<T>(string name, Action action) where T : Exception
    {
        try { action(); Check(name, false); }
        catch (T) { Check(name, true); }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + name + " wrong exception " + e.GetType().Name); }
    }
    private static CompatibilitySnapshot Snapshot(CompatibilityMod[] mods, CompatibilityDef[] defs, CompatibilityFolder[] folders, CompatibilityPatch[] patches)
    { return new CompatibilitySnapshot(mods, defs, folders, patches); }
    private static CompatibilitySnapshot Sample()
    {
        return Snapshot(new[] { new CompatibilityMod("second", 10), new CompatibilityMod("first", 0) },
            new[] { new CompatibilityDef("second", "ThingDef", "Unit"), new CompatibilityDef("first", "ThingDef", "Unit") },
            new[] { new CompatibilityFolder("second", "Defs/Common", "Biotech", 0), new CompatibilityFolder("first", "Defs", "", 1) },
            new[] { new CompatibilityPatch("first", "safe", "/Defs/ThingDef", "<Defs><ThingDef /></Defs>", 1),
                new CompatibilityPatch("second", "wide", "//ThingDef", "<Defs><ThingDef /><ThingDef /></Defs>", 1) });
    }
    private static CompatibilitySnapshot OnePatch(string xpath, string xml, int matches)
    { return Snapshot(new[] { new CompatibilityMod("first", 0) }, new CompatibilityDef[0], new CompatibilityFolder[0], new[] { new CompatibilityPatch("first", "p", xpath, xml, matches) }); }
    private static int Count(CompatibilitySnapshot snapshot, string code)
    {
        int count = 0;
        foreach (CompatibilityFinding f in ModCompatibilityPreflightModel.Diagnose(snapshot)) if (f.Code == code) count++;
        return count;
    }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
        XmlDocument document = new XmlDocument(); document.XmlResolver = null; document.PreserveWhitespace = true;
        using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
        return document;
    }
    private static string Hash(string value)
    {
        StringBuilder result = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(value))) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return result.ToString();
    }
    private static string Envelope(string payload)
    {
        StringBuilder text = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
        using (XmlWriter writer = XmlWriter.Create(text, settings)) { writer.WriteStartElement("compatibility"); writer.WriteAttributeString("sha256", Hash(payload)); writer.WriteElementString("payload", payload); writer.WriteEndElement(); }
        return text.ToString();
    }
    private static string Mutate(string original, Action<XmlDocument> mutation)
    {
        XmlDocument outer = Parse(original); XmlDocument payload = Parse(outer.DocumentElement.FirstChild.InnerText);
        mutation(payload); string result = Envelope(payload.OuterXml);
        XmlDocument verification = Parse(result);
        Check("mutation digest independently recomputed", verification.DocumentElement.GetAttribute("sha256") == Hash(verification.DocumentElement.FirstChild.InnerText));
        return result;
    }
    private static void Inputs()
    {
        Check("minimum order", new CompatibilityMod("m", 0).LoadOrder == 0);
        Check("maximum order", new CompatibilityMod("m", 100000).LoadOrder == 100000);
        Check("maximum id length", new CompatibilityMod(new string('x', 128), 0).Id.Length == 128);
        Reject<ArgumentNullException>("null id", delegate { new CompatibilityMod(null, 0); });
        Reject<ArgumentException>("empty id", delegate { new CompatibilityMod("", 0); });
        Reject<ArgumentException>("blank id", delegate { new CompatibilityMod("  ", 0); });
        Reject<ArgumentException>("untrimmed id", delegate { new CompatibilityMod(" x", 0); });
        Reject<ArgumentException>("oversize id", delegate { new CompatibilityMod(new string('x', 129), 0); });
        Reject<ArgumentOutOfRangeException>("negative order", delegate { new CompatibilityMod("m", -1); });
        Reject<ArgumentOutOfRangeException>("order over maximum", delegate { new CompatibilityMod("m", 100001); });
        Reject<ArgumentException>("excluded DLC text", delegate { new CompatibilityMod("Ano" + "maly", 0); });
        Reject<ArgumentException>("excluded DLC case insensitive", delegate { new CompatibilityDef("m", "type", "prefixano" + "malysuffix"); });
        Reject<ArgumentNullException>("null def type", delegate { new CompatibilityDef("m", null, "x"); });
        Reject<ArgumentException>("empty def name", delegate { new CompatibilityDef("m", "type", ""); });
        string[] dlcs = { "", "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string dlc in dlcs) Check("supported DLC " + dlc, new CompatibilityFolder("m", "Defs/One", dlc, 0).RequiredDlc == dlc);
        Check("maximum folder sequence", new CompatibilityFolder("m", "D", "", 100000).Sequence == 100000);
        Check("maximum folder path", new CompatibilityFolder("m", new string('x', 256), "", 0).Path.Length == 256);
        Reject<ArgumentNullException>("null DLC", delegate { new CompatibilityFolder("m", "D", null, 0); });
        Reject<ArgumentException>("unsupported DLC", delegate { new CompatibilityFolder("m", "D", "Ano" + "maly", 0); });
        Reject<ArgumentException>("case sensitive DLC", delegate { new CompatibilityFolder("m", "D", "royalty", 0); });
        foreach (string path in new[] { "../D", "./D", "/D", "D//E", "D/", "D\\E", "C:D" })
            Reject<ArgumentException>("invalid path " + path, delegate { new CompatibilityFolder("m", path, "", 0); });
        Reject<ArgumentException>("long path", delegate { new CompatibilityFolder("m", new string('x', 257), "", 0); });
        Reject<ArgumentOutOfRangeException>("negative sequence", delegate { new CompatibilityFolder("m", "D", "", -1); });
        Reject<ArgumentOutOfRangeException>("sequence over maximum", delegate { new CompatibilityFolder("m", "D", "", 100001); });
        Check("minimum matches", new CompatibilityPatch("m", "p", "/a", "<a/>", 1).ExpectedMatches == 1);
        Check("maximum matches", new CompatibilityPatch("m", "p", "/a", "<a/>", 100000).ExpectedMatches == 100000);
        Reject<ArgumentOutOfRangeException>("zero matches", delegate { new CompatibilityPatch("m", "p", "/a", "<a/>", 0); });
        Reject<ArgumentOutOfRangeException>("matches over maximum", delegate { new CompatibilityPatch("m", "p", "/a", "<a/>", 100001); });
        Reject<ArgumentNullException>("null target", delegate { new CompatibilityPatch("m", "p", "/a", null, 1); });
        Reject<ArgumentException>("empty XPath", delegate { new CompatibilityPatch("m", "p", "", "<a/>", 1); });
        Reject<XmlException>("malformed target", delegate { new CompatibilityPatch("m", "p", "/a", "<a>", 1); });
        Reject<ArgumentException>("excluded encoded target", delegate { new CompatibilityPatch("m", "p", "/a", "<a>&#65;nomaly</a>", 1); });
        Reject<XmlException>("DTD target", delegate { new CompatibilityPatch("m", "p", "/a", "<!DOCTYPE a [<!ENTITY e 'x'>]><a>&e;</a>", 1); });
    }
    private static void Collections()
    {
        CompatibilityMod[] one = { new CompatibilityMod("m", 0) }; CompatibilityDef[] emptyDefs = new CompatibilityDef[0]; CompatibilityFolder[] emptyFolders = new CompatibilityFolder[0]; CompatibilityPatch[] emptyPatches = new CompatibilityPatch[0];
        Reject<ArgumentNullException>("null mods", delegate { Snapshot(null, emptyDefs, emptyFolders, emptyPatches); });
        Reject<ArgumentNullException>("null defs", delegate { Snapshot(one, null, emptyFolders, emptyPatches); });
        Reject<ArgumentNullException>("null folders", delegate { Snapshot(one, emptyDefs, null, emptyPatches); });
        Reject<ArgumentNullException>("null patches", delegate { Snapshot(one, emptyDefs, emptyFolders, null); });
        Reject<ArgumentException>("empty mods", delegate { Snapshot(new CompatibilityMod[0], emptyDefs, emptyFolders, emptyPatches); });
        Reject<ArgumentException>("null mod", delegate { Snapshot(new CompatibilityMod[] { null }, emptyDefs, emptyFolders, emptyPatches); });
        Reject<ArgumentException>("duplicate mod id", delegate { Snapshot(new[] { one[0], new CompatibilityMod("M", 1) }, emptyDefs, emptyFolders, emptyPatches); });
        Reject<ArgumentException>("duplicate order", delegate { Snapshot(new[] { one[0], new CompatibilityMod("n", 0) }, emptyDefs, emptyFolders, emptyPatches); });
        Reject<ArgumentException>("null def", delegate { Snapshot(one, new CompatibilityDef[] { null }, emptyFolders, emptyPatches); });
        Reject<ArgumentException>("unknown def mod", delegate { Snapshot(one, new[] { new CompatibilityDef("n", "t", "d") }, emptyFolders, emptyPatches); });
        Reject<ArgumentException>("duplicate def", delegate { Snapshot(one, new[] { new CompatibilityDef("m", "t", "d"), new CompatibilityDef("M", "T", "D") }, emptyFolders, emptyPatches); });
        Reject<ArgumentException>("null folder", delegate { Snapshot(one, emptyDefs, new CompatibilityFolder[] { null }, emptyPatches); });
        Reject<ArgumentException>("unknown folder mod", delegate { Snapshot(one, emptyDefs, new[] { new CompatibilityFolder("n", "D", "", 0) }, emptyPatches); });
        Reject<ArgumentException>("duplicate folder", delegate { Snapshot(one, emptyDefs, new[] { new CompatibilityFolder("m", "D", "", 0), new CompatibilityFolder("M", "d", "", 1) }, emptyPatches); });
        Reject<ArgumentException>("duplicate sequence", delegate { Snapshot(one, emptyDefs, new[] { new CompatibilityFolder("m", "D", "", 0), new CompatibilityFolder("m", "E", "", 0) }, emptyPatches); });
        Reject<ArgumentException>("null patch", delegate { Snapshot(one, emptyDefs, emptyFolders, new CompatibilityPatch[] { null }); });
        Reject<ArgumentException>("unknown patch mod", delegate { Snapshot(one, emptyDefs, emptyFolders, new[] { new CompatibilityPatch("n", "p", "/a", "<a/>", 1) }); });
        Reject<ArgumentException>("duplicate patch", delegate { Snapshot(one, emptyDefs, emptyFolders, new[] { new CompatibilityPatch("m", "p", "/a", "<a/>", 1), new CompatibilityPatch("M", "P", "/a", "<a/>", 1) }); });
        CompatibilitySnapshot s = Snapshot(one, emptyDefs, emptyFolders, emptyPatches); one[0] = new CompatibilityMod("changed", 1);
        Check("snapshot copies input", s.Mods[0].Id == "m");
        Reject<NotSupportedException>("read only collection", delegate { ((IList<CompatibilityMod>)s.Mods).Add(new CompatibilityMod("n", 1)); });
    }
    private static void Diagnostics()
    {
        CompatibilitySnapshot s = Sample();
        Check("sorted mods", s.Mods[0].Id == "first" && s.Mods[1].Id == "second");
        Check("def collision", Count(s, "DefNameCollision") == 1);
        Check("folder regression", Count(s, "FolderOrderRegression") == 1);
        Check("broad XPath", Count(s, "BroadXPath") == 1);
        Check("XPath match mismatch", Count(s, "XPathMatchCount") == 1);
        Check("safe selection", ModCompatibilityPreflightModel.Diagnose(OnePatch("/Defs/ThingDef", "<Defs><ThingDef /></Defs>", 1)).Count == 0);
        Check("zero matches", Count(OnePatch("/Defs/Missing", "<Defs/>", 1), "XPathMatchCount") == 1);
        Check("root target", Count(OnePatch("/Defs", "<Defs/>", 1), "XPathTarget") == 1);
        Check("attribute target", Count(OnePatch("/Defs/@id", "<Defs id='x'/>", 1), "XPathTarget") == 1);
        Check("wildcard warning", Count(OnePatch("/Defs/*", "<Defs><ThingDef/></Defs>", 1), "BroadXPath") == 1);
        Check("invalid XPath", Count(OnePatch("[", "<Defs/>", 1), "InvalidXPath") == 1);
        Reject<ArgumentNullException>("null diagnose", delegate { ModCompatibilityPreflightModel.Diagnose(null); });
        Reject<ArgumentNullException>("null serialize", delegate { ModCompatibilityPreflightModel.Serialize(null); });
        Reject<ArgumentNullException>("null digest", delegate { ModCompatibilityPreflightModel.Digest(null); });
    }
    private static void XmlTests()
    {
        CompatibilitySnapshot s = Sample(); string xml = ModCompatibilityPreflightModel.Serialize(s); CompatibilitySnapshot copy = ModCompatibilityPreflightModel.Deserialize(xml);
        Check("byte-for-byte canonical round trip", xml == ModCompatibilityPreflightModel.Serialize(copy));
        Check("digest round trip", ModCompatibilityPreflightModel.Digest(s) == ModCompatibilityPreflightModel.Digest(copy));
        Check("digest independently computed", ModCompatibilityPreflightModel.Digest(s) == Hash(Parse(xml).DocumentElement.FirstChild.InnerText));
        Check("all records retained", copy.Mods.Count == 2 && copy.Defs.Count == 2 && copy.Folders.Count == 2 && copy.Patches.Count == 2);
        Check("all patch data retained", copy.Patches[0].XPath == s.Patches[0].XPath && copy.Patches[0].TargetXml == s.Patches[0].TargetXml && copy.Patches[0].ExpectedMatches == s.Patches[0].ExpectedMatches);
        Reject<ArgumentNullException>("null XML", delegate { ModCompatibilityPreflightModel.Deserialize(null); });
        Reject<ArgumentException>("empty XML", delegate { ModCompatibilityPreflightModel.Deserialize(""); });
        Reject<FormatException>("digest tampering", delegate { ModCompatibilityPreflightModel.Deserialize(xml.Replace("Unit", "Other")); });
        Reject<FormatException>("outer attribute", delegate { ModCompatibilityPreflightModel.Deserialize(xml.Replace("<compatibility ", "<compatibility extra=\"x\" ")); });
        Reject<ArgumentException>("leading whitespace", delegate { ModCompatibilityPreflightModel.Deserialize(" " + xml); });
        Reject<FormatException>("noncanonical envelope whitespace", delegate { ModCompatibilityPreflightModel.Deserialize(xml.Replace("<payload>", "<payload >")); });
        Reject<XmlException>("outer DTD", delegate { ModCompatibilityPreflightModel.Deserialize("<!DOCTYPE compatibility [<!ENTITY e 'x'>]>" + xml); });
        Reject<XmlException>("payload DTD with correct digest", delegate { ModCompatibilityPreflightModel.Deserialize(Envelope("<!DOCTYPE snapshot [<!ENTITY e 'x'>]><snapshot>&e;</snapshot>")); });
        string extraAttribute = Mutate(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/mod")).SetAttribute("extra", "x"); });
        Reject<FormatException>("rehashed extra attribute", delegate { ModCompatibilityPreflightModel.Deserialize(extraAttribute); });
        string missingAttribute = Mutate(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/def")).RemoveAttribute("name"); });
        Reject<FormatException>("rehashed missing attribute", delegate { ModCompatibilityPreflightModel.Deserialize(missingAttribute); });
        string unknownElement = Mutate(xml, delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("unknown")); });
        Reject<FormatException>("rehashed unknown element", delegate { ModCompatibilityPreflightModel.Deserialize(unknownElement); });
        string nestedElement = Mutate(xml, delegate(XmlDocument d) { d.SelectSingleNode("/snapshot/mod").AppendChild(d.CreateElement("child")); });
        Reject<FormatException>("rehashed nested record", delegate { ModCompatibilityPreflightModel.Deserialize(nestedElement); });
        string badNumber = Mutate(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/mod")).SetAttribute("order", "-1"); });
        Reject<FormatException>("rehashed invalid numeric format", delegate { ModCompatibilityPreflightModel.Deserialize(badNumber); });
        string outOfRange = Mutate(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/patch")).SetAttribute("expected", "0"); });
        Reject<ArgumentOutOfRangeException>("rehashed invalid range", delegate { ModCompatibilityPreflightModel.Deserialize(outOfRange); });
        string duplicate = Mutate(xml, delegate(XmlDocument d) { XmlNode node = d.SelectSingleNode("/snapshot/mod"); d.DocumentElement.AppendChild(node.CloneNode(true)); });
        Reject<ArgumentException>("rehashed duplicate", delegate { ModCompatibilityPreflightModel.Deserialize(duplicate); });
        string foreign = Mutate(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/def")).SetAttribute("mod", "missing"); });
        Reject<ArgumentException>("rehashed unknown mod", delegate { ModCompatibilityPreflightModel.Deserialize(foreign); });
        string badDlc = Mutate(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/folder")).SetAttribute("dlc", "Ano" + "maly"); });
        Reject<ArgumentException>("rehashed unsupported DLC", delegate { ModCompatibilityPreflightModel.Deserialize(badDlc); });
        string reordered = Mutate(xml, delegate(XmlDocument d) { XmlNode node = d.SelectSingleNode("/snapshot/mod"); d.DocumentElement.AppendChild(node); });
        Reject<FormatException>("rehashed noncanonical record order", delegate { ModCompatibilityPreflightModel.Deserialize(reordered); });
    }
    public static int Main()
    {
        try { Inputs(); Collections(); Diagnostics(); XmlTests(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Tests: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
