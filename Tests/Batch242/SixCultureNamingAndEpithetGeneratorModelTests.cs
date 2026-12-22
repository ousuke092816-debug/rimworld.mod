using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

internal static class SixCultureNamingAndEpithetGeneratorModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] CultureJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static readonly string[] KindJa = { "名", "姓", "街区", "作品" };
    private static readonly string[] KindEn = { "Given", "Family", "District", "Work" };
    private static readonly string[,] WordsJa = { { "石", "記録", "灯", "礎" }, { "根", "若葉", "森", "枝" }, { "火", "槌", "鉄", "炉火" }, { "雪", "冠", "見張り", "冬" }, { "潮", "波", "浜", "貝" }, { "空", "風", "標", "光" } };
    private static readonly string[,] WordsEn = { { "Stone", "Record", "Lamp", "Foundation" }, { "Root", "Sprout", "Grove", "Branch" }, { "Flame", "Hammer", "Iron", "Hearth" }, { "Snow", "Crown", "Watch", "Winter" }, { "Tide", "Wave", "Shore", "Shell" }, { "Sky", "Wind", "Beacon", "Light" } };

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }

    private static void Reject(Action action, string label)
    {
        try { action(); Check(false, label); }
        catch (ArgumentException) { Check(true, label); }
        catch (FormatException) { Check(true, label); }
        catch (XmlException) { Check(true, label); }
    }

    private static SixCultureNamingRequest Request(string id, string culture, int kind)
    {
        return new SixCultureNamingRequest(id, culture, (SixCultureNameKind)kind);
    }

    private static SixCultureNamingAndEpithetGeneratorModel Make(int seed, IEnumerable<string> dlcs, params SixCultureNamingRequest[] requests)
    {
        return new SixCultureNamingAndEpithetGeneratorModel(seed, dlcs, requests);
    }

    private static string Hash(string value)
    {
        byte[] bytes;
        using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
        StringBuilder result = new StringBuilder();
        foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return result.ToString();
    }

    private static int Candidate(int seed, string id, string culture, int kind)
    {
        string input = seed.ToString(CultureInfo.InvariantCulture) + "\n" + id + "\n" + culture + "\n" + kind.ToString(CultureInfo.InvariantCulture);
        string hash = Hash(input);
        return (int)(UInt32.Parse(hash.Substring(0, 8), NumberStyles.HexNumber, CultureInfo.InvariantCulture) % 1000000U);
    }

    private static XmlDocument ReadDocument(string xml)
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

    private static string Resign(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        root.SetAttribute("digest", Hash(root.FirstChild.OuterXml));
        return root.OuterXml;
    }

    private static void Mutate(string xml, string label, Action<XmlDocument> mutation)
    {
        XmlDocument doc = ReadDocument(xml);
        mutation(doc);
        string altered = Resign(doc);
        Reject(delegate { SixCultureNamingAndEpithetGeneratorModel.FromXml(altered); }, label);
    }

    private static void Run()
    {
        List<SixCultureNamingRequest> all = new List<SixCultureNamingRequest>();
        for (int c = 0; c < 6; c++)
            for (int k = 0; k < 4; k++) all.Add(Request("id" + c + k, Cultures[c], k));
        SixCultureNamingAndEpithetGeneratorModel model = new SixCultureNamingAndEpithetGeneratorModel(42, Dlcs, all);
        Check(model.Names.Count == 24, "all culture-kind pairs");
        HashSet<string> serials = new HashSet<string>();
        foreach (SixCultureGeneratedName name in model.Names)
        {
            int c = Array.IndexOf(Cultures, name.Culture);
            int k = (int)name.Kind;
            string serial = name.English.Substring(name.English.Length - 6);
            int number;
            bool numeric = Int32.TryParse(serial, NumberStyles.None, CultureInfo.InvariantCulture, out number);
            Check(numeric && serials.Add(serial), "unique six-digit serial " + name.Id);
            if (!numeric) continue;
            Check(number == Candidate(42, name.Id, name.Culture, k), "independent SHA candidate " + name.Id);
            int word = number % 4;
            Check(name.Japanese == CultureJa[c] + "・" + KindJa[k] + "・" + WordsJa[c, word] + " " + serial, "Japanese " + name.Id);
            Check(name.English == Cultures[c] + " " + KindEn[k] + " " + WordsEn[c, word] + " " + serial, "English " + name.Id);
        }
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selected = new List<string>();
            for (int d = 3; d >= 0; d--) if ((mask & (1 << d)) != 0) selected.Add(Dlcs[d]);
            SixCultureNamingAndEpithetGeneratorModel combination = new SixCultureNamingAndEpithetGeneratorModel(mask, selected, all);
            int position = 0;
            bool ordered = true;
            for (int d = 0; d < 4; d++) if ((mask & (1 << d)) != 0) { ordered = ordered && combination.EnabledDlcs[position] == Dlcs[d]; position++; }
            Check(ordered && combination.EnabledDlcs.Count == position, "DLC combination " + mask);
            string xml = combination.ToXml();
            SixCultureNamingAndEpithetGeneratorModel restored = SixCultureNamingAndEpithetGeneratorModel.FromXml(xml);
            Check(restored.ToXml() == xml && restored.IntegrityDigest == combination.IntegrityDigest, "complete XML round trip " + mask);
        }
        List<SixCultureNamingRequest> reversed = new List<SixCultureNamingRequest>(all);
        reversed.Reverse();
        Check(new SixCultureNamingAndEpithetGeneratorModel(42, Dlcs, reversed).ToXml() == model.ToXml(), "request order independence");
        Check(Make(0, new string[0], Request("a", "Forge", 0)).Seed == 0, "minimum seed");
        Check(Make(Int32.MaxValue, new string[0], Request(new string('a', 128), "Forge", 3)).Seed == Int32.MaxValue, "maximum seed and ID");
        Check(Request("a_Z-0.9", "Forge", 0).Id == "a_Z-0.9", "ID alphabet");
        Dictionary<int, string> candidates = new Dictionary<int, string>();
        string first = null;
        string second = null;
        int collision = -1;
        for (int i = 0; i < 10000; i++)
        {
            string id = "collision" + i.ToString("D5", CultureInfo.InvariantCulture);
            int candidate = Candidate(0, id, "Forge", 0);
            if (candidates.TryGetValue(candidate, out first)) { second = id; collision = candidate; break; }
            candidates.Add(candidate, id);
        }
        Check(second != null, "collision fixture found");
        if (second != null)
        {
            SixCultureNamingAndEpithetGeneratorModel collided = Make(0, new string[0], Request(second, "Forge", 0), Request(first, "Forge", 0));
            Check(collided.Names[0].Id == first && collided.Names[1].Id == second, "collision sorted by ID");
            Check(collided.Names[0].English.EndsWith(collision.ToString("D6", CultureInfo.InvariantCulture), StringComparison.Ordinal), "collision first candidate");
            Check(collided.Names[1].English.EndsWith(((collision + 1) % 1000000).ToString("D6", CultureInfo.InvariantCulture), StringComparison.Ordinal), "collision resolves to next serial");
            Check(SixCultureNamingAndEpithetGeneratorModel.FromXml(collided.ToXml()).ToXml() == collided.ToXml(), "collision XML round trip");
        }
        Reject(delegate { Request(null, "Forge", 0); }, "null ID");
        Reject(delegate { Request("", "Forge", 0); }, "empty ID");
        Reject(delegate { Request(new string('x', 129), "Forge", 0); }, "long ID");
        foreach (string id in new string[] { "a b", "a/b", "é", "a\n", "a&b" })
            Reject(delegate { Request(id, "Forge", 0); }, "invalid ID " + id);
        Reject(delegate { Request("x", null, 0); }, "null culture");
        Reject(delegate { Request("x", "forge", 0); }, "culture case");
        Reject(delegate { Request("x", "Anomaly", 0); }, "Anomaly culture");
        Reject(delegate { Request("x", "Forge", -1); }, "kind below range");
        Reject(delegate { Request("x", "Forge", 4); }, "kind above range");
        SixCultureNamingRequest one = Request("x", "Forge", 0);
        Reject(delegate { Make(-1, Dlcs, one); }, "negative seed");
        Reject(delegate { Make(0, null, one); }, "null DLC list");
        Reject(delegate { new SixCultureNamingAndEpithetGeneratorModel(0, Dlcs, null); }, "null requests");
        Reject(delegate { Make(0, new string[] { null }, one); }, "null DLC");
        Reject(delegate { Make(0, new string[] { "Anomaly" }, one); }, "Anomaly DLC");
        Reject(delegate { Make(0, new string[] { "royalty" }, one); }, "DLC case");
        Reject(delegate { Make(0, new string[] { "Royalty", "Royalty" }, one); }, "duplicate DLC");
        Reject(delegate { Make(0, Dlcs); }, "empty requests");
        Reject(delegate { Make(0, Dlcs, one, null); }, "null request");
        Reject(delegate { Make(0, Dlcs, one, one); }, "duplicate request ID");
        List<SixCultureNamingRequest> many = new List<SixCultureNamingRequest>();
        for (int i = 0; i < 10000; i++) many.Add(Request("n" + i.ToString("D5", CultureInfo.InvariantCulture), "Forge", 0));
        Check(new SixCultureNamingAndEpithetGeneratorModel(0, new string[0], many).Names.Count == 10000, "10000 requests accepted");
        many.Add(Request("overflow", "Forge", 0));
        Reject(delegate { new SixCultureNamingAndEpithetGeneratorModel(0, new string[0], many); }, "10001 requests rejected");
        Reject(delegate { SixCultureNamingAndEpithetGeneratorModel.FromXml(null); }, "null XML");
        Reject(delegate { SixCultureNamingAndEpithetGeneratorModel.FromXml(""); }, "empty XML");
        Reject(delegate { SixCultureNamingAndEpithetGeneratorModel.FromXml(new string('x', 4000001)); }, "XML size limit");
        string valid = model.ToXml();
        Check(Resign(ReadDocument(valid)) == valid, "independent digest reproduction");
        Reject(delegate { SixCultureNamingAndEpithetGeneratorModel.FromXml(valid.Replace("digest=\"", "digest=\"0")); }, "bad digest");
        Reject(delegate { SixCultureNamingAndEpithetGeneratorModel.FromXml("<!DOCTYPE sixCultureNaming [<!ENTITY x 'x'>]>" + valid); }, "DTD injection");
        Reject(delegate { SixCultureNamingAndEpithetGeneratorModel.FromXml("<!DOCTYPE sixCultureNaming SYSTEM 'file:///nonexistent'>" + valid); }, "external DTD injection");
        Mutate(valid, "extra root attribute", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "1"); });
        Mutate(valid, "extra data attribute", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("extra", "1"); });
        Mutate(valid, "wrong version", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("version", "2"); });
        Mutate(valid, "changed seed", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("seed", "43"); });
        Mutate(valid, "noncanonical seed", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("seed", "042"); });
        Mutate(valid, "unknown child", delegate(XmlDocument d) { d.DocumentElement.FirstChild.AppendChild(d.CreateElement("unexpected")); });
        Mutate(valid, "extra DLC attribute", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/sixCultureNaming/data/dlc")).SetAttribute("extra", "1"); });
        Mutate(valid, "Anomaly in XML", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/sixCultureNaming/data/dlc")).SetAttribute("name", "Anomaly"); });
        Mutate(valid, "duplicate DLC in XML", delegate(XmlDocument d) { XmlNode data = d.DocumentElement.FirstChild; data.AppendChild(data.FirstChild.CloneNode(true)); });
        Mutate(valid, "extra name attribute", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/sixCultureNaming/data/name")).SetAttribute("extra", "1"); });
        Mutate(valid, "missing ID", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/sixCultureNaming/data/name")).RemoveAttribute("id"); });
        Mutate(valid, "changed ID", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/sixCultureNaming/data/name")).SetAttribute("id", "other"); });
        Mutate(valid, "changed culture", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/sixCultureNaming/data/name")).SetAttribute("culture", "Forge"); });
        Mutate(valid, "changed kind", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/sixCultureNaming/data/name")).SetAttribute("kind", "FamilyName"); });
        Mutate(valid, "numeric kind", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/sixCultureNaming/data/name")).SetAttribute("kind", "0"); });
        Mutate(valid, "changed Japanese", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/sixCultureNaming/data/name")).SetAttribute("ja", "偽"); });
        Mutate(valid, "changed English", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/sixCultureNaming/data/name")).SetAttribute("en", "Fake"); });
        Mutate(valid, "nested element", delegate(XmlDocument d) { d.SelectSingleNode("/sixCultureNaming/data/name").AppendChild(d.CreateElement("extra")); });
        Mutate(valid, "duplicate name", delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("/sixCultureNaming/data/name"); n.ParentNode.AppendChild(n.CloneNode(true)); });
        Mutate(valid, "reordered names", delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("/sixCultureNaming/data/name"); n.ParentNode.AppendChild(n); });
    }

    public static int Main()
    {
        try { Run(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("SixCultureNaming: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
