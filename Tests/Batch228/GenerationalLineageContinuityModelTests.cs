using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class GenerationalLineageContinuityModelTests
{
    private static int passed;
    private static int failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " (accepted)"); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " (" + e.GetType().Name + ")"); }
    }
    private static GenerationalLineageContinuityModel Empty()
    { return new GenerationalLineageContinuityModel(new string[0]); }
    private static GenerationalLineageContinuityModel Founder()
    { return Empty().Register(0, "e1", "p1", "Founder & <one>", "starmound", LineageRole.Founder, null); }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings s = new XmlReaderSettings();
        s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
        using (XmlReader r = XmlReader.Create(new StringReader(xml), s)) doc.Load(r);
        return doc;
    }
    private static string Redigest(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        root.RemoveAttribute("digest");
        byte[] bytes = new UTF8Encoding(false, true).GetBytes(doc.OuterXml);
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(bytes)) hash.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        root.SetAttribute("digest", hash.ToString());
        return doc.OuterXml;
    }
    private static void InvalidXml(string xml, string name)
    { Reject<Exception>(delegate { GenerationalLineageContinuityModel.FromXml(xml); }, name); }
    private static void Compare(GenerationalLineageContinuityModel a, GenerationalLineageContinuityModel b)
    {
        Check(a.ToXml() == b.ToXml(), "roundtrip canonical XML");
        Check(a.Digest == b.Digest, "roundtrip digest");
        Check(a.CurrentGeneration == b.CurrentGeneration, "roundtrip generation");
        Check(a.Dlcs.Count == b.Dlcs.Count, "roundtrip DLC count");
        for (int i = 0; i < a.Dlcs.Count; i++) Check(a.Dlcs[i] == b.Dlcs[i], "roundtrip DLC " + i);
        Check(a.People.Count == b.People.Count, "roundtrip people count");
        for (int i = 0; i < a.People.Count; i++)
        {
            LineagePerson x = a.People[i], y = b.People[i];
            Check(x.Id == y.Id && x.Name == y.Name && x.Culture == y.Culture && x.Role == y.Role &&
                x.Generation == y.Generation && x.ParentId == y.ParentId && x.RegisteredTick == y.RegisteredTick &&
                x.IsAlive == y.IsAlive && x.DeathTick == y.DeathTick, "roundtrip person fields " + i);
        }
        Check(a.History.Count == b.History.Count, "roundtrip history count");
        for (int i = 0; i < a.History.Count; i++)
        {
            LineageHistoryEntry x = a.History[i], y = b.History[i];
            Check(x.Sequence == y.Sequence && x.Tick == y.Tick && x.Kind == y.Kind && x.Id == y.Id &&
                x.SubjectId == y.SubjectId && x.Value1 == y.Value1 && x.Value2 == y.Value2 && x.Value3 == y.Value3,
                "roundtrip history fields " + i);
        }
    }
    private static void Run()
    {
        GenerationalLineageContinuityModel empty = Empty();
        Check(empty.CurrentGeneration == 1 && empty.People.Count == 0 && empty.History.Count == 0, "initial state");
        Compare(empty, GenerationalLineageContinuityModel.FromXml(empty.ToXml()));
        string[] available = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> enabled = new List<string>();
            for (int bit = 0; bit < available.Length; bit++)
                if ((mask & (1 << bit)) != 0) enabled.Add(available[bit]);
            GenerationalLineageContinuityModel combination = new GenerationalLineageContinuityModel(enabled);
            GenerationalLineageContinuityModel restored = GenerationalLineageContinuityModel.FromXml(combination.ToXml());
            Check(restored.Dlcs.Count == enabled.Count && restored.ToXml() == combination.ToXml(), "DLC combination " + mask);
        }
        string[] cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        GenerationalLineageContinuityModel m = new GenerationalLineageContinuityModel(new string[] { "Royalty", "Odyssey", "Ideology", "Biotech" });
        Check(String.Join(",", new List<string>(m.Dlcs).ToArray()) == "Biotech,Ideology,Odyssey,Royalty", "sorted DLC");
        for (int i = 0; i < cultures.Length; i++)
            m = m.Register(0, "found" + i, "person" + i, "Name " + i, cultures[i], LineageRole.Founder, null);
        Check(m.People.Count == 6 && m.People[5].Generation == 1, "six founders and cultures");
        GenerationalLineageContinuityModel before = m;
        m = m.Register(0, "join", "joiner", "Joiner", "forge", LineageRole.Joiner, null);
        Check(before.People.Count == 6 && before.History.Count == 6, "persistent snapshot");
        Check(m.People[6].Role == LineageRole.Joiner && m.People[6].Generation == 1, "joiner generation");
        m = m.Register(1, "child", "child", "Child & <star>", "skymark", LineageRole.StarChild, "person0");
        m = m.Register(1, "orphan", "orphan", "Child", "tidering", LineageRole.StarChild, null);
        Check(m.People[7].Generation == 2 && m.People[7].ParentId == "person0" && m.People[8].ParentId == null, "children with and without parent");
        m = m.Succeed(1, "succession", "child");
        Check(m.CurrentGeneration == 2, "succession");
        m = m.Register(2, "next", "next", "Next", "irontree", LineageRole.StarChild, "child");
        Check(m.People[9].Generation == 3, "next generation child");
        m = m.RecordDeath(2, "death", "person0");
        Check(!m.People[0].IsAlive && m.People[0].DeathTick == 2 && before.People[0].IsAlive, "death and immutable person");
        m = m.DedicateMemorial(2, "memorial", "person0", "Remember & honor");
        m = m.AddTimeline(Int64.MaxValue, "timeline", "culture", "Title", "Detail\nline");
        Check(m.History[m.History.Count - 1].Tick == Int64.MaxValue, "maximum tick");
        Compare(m, GenerationalLineageContinuityModel.FromXml(m.ToXml()));
        Reject<NotSupportedException>(delegate { m.Dlcs.Add("Royalty"); }, "read only DLC");
        Reject<NotSupportedException>(delegate { m.People.Clear(); }, "read only people");
        Reject<NotSupportedException>(delegate { m.History.Clear(); }, "read only history");
        Reject<ArgumentNullException>(delegate { new GenerationalLineageContinuityModel(null); }, "null DLC list");
        Reject<ArgumentException>(delegate { new GenerationalLineageContinuityModel(new string[] { "Anomaly" }); }, "excluded DLC");
        Reject<ArgumentException>(delegate { new GenerationalLineageContinuityModel(new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject<ArgumentException>(delegate { new GenerationalLineageContinuityModel(new string[] { null }); }, "null DLC item");
        Reject<ArgumentException>(delegate { new GenerationalLineageContinuityModel(new string[] { "royalty" }); }, "case sensitive DLC");
        GenerationalLineageContinuityModel f = Founder();
        Reject<ArgumentNullException>(delegate { f.Register(0, "x", null, "n", "forge", LineageRole.Joiner, null); }, "null person");
        Reject<ArgumentException>(delegate { f.Register(0, "x", "  ", "n", "forge", LineageRole.Joiner, null); }, "blank person");
        Reject<ArgumentException>(delegate { f.Register(0, "x", "p", new string('a', 4097), "forge", LineageRole.Joiner, null); }, "long name");
        Check(f.Register(0, "long", "p", new string('a', 4096), "forge", LineageRole.Joiner, null).People[1].Name.Length == 4096, "maximum text length");
        Reject<Exception>(delegate { f.Register(0, "x", "p", "bad\u0001", "forge", LineageRole.Joiner, null); }, "invalid XML character");
        Reject<ArgumentException>(delegate { f.Register(0, "x", "p", "n", "Forge", LineageRole.Joiner, null); }, "unknown culture");
        Reject<ArgumentOutOfRangeException>(delegate { f.Register(0, "x", "p", "n", "forge", (LineageRole)99, null); }, "unknown role");
        Reject<ArgumentException>(delegate { f.Register(0, "x", "p1", "n", "forge", LineageRole.Joiner, null); }, "duplicate person");
        Reject<ArgumentException>(delegate { f.Register(0, "e1", "p", "n", "forge", LineageRole.Joiner, null); }, "duplicate event");
        Reject<ArgumentOutOfRangeException>(delegate { f.AddTimeline(-1, "x", "a", "b", "c"); }, "negative tick");
        Reject<ArgumentOutOfRangeException>(delegate { m.AddTimeline(0, "x", "a", "b", "c"); }, "decreasing tick");
        Reject<ArgumentException>(delegate { f.Register(0, "x", "p", "n", "forge", LineageRole.Joiner, "p1"); }, "joiner parent");
        Reject<ArgumentException>(delegate { f.Register(0, "x", "p", "n", "forge", LineageRole.StarChild, "missing"); }, "missing parent");
        GenerationalLineageContinuityModel futureParent = f.Register(0, "c", "c", "n", "forge", LineageRole.StarChild, null);
        Reject<InvalidOperationException>(delegate { futureParent.Register(0, "x", "p", "n", "forge", LineageRole.StarChild, "c"); }, "future generation parent");
        GenerationalLineageContinuityModel joined = f.Register(0, "j", "j", "n", "forge", LineageRole.Joiner, null);
        Reject<InvalidOperationException>(delegate { joined.Register(0, "x", "p", "n", "forge", LineageRole.Founder, null); }, "founder after joiner");
        Reject<InvalidOperationException>(delegate { m.Register(Int64.MaxValue, "x", "p", "n", "forge", LineageRole.StarChild, "person0"); }, "dead parent");
        Reject<InvalidOperationException>(delegate { m.Register(Int64.MaxValue, "x", "p", "n", "forge", LineageRole.Founder, null); }, "late founder");
        Reject<ArgumentException>(delegate { f.RecordDeath(0, "x", "missing"); }, "death unknown");
        Reject<InvalidOperationException>(delegate { m.RecordDeath(Int64.MaxValue, "x", "person0"); }, "double death");
        Reject<InvalidOperationException>(delegate { f.DedicateMemorial(0, "x", "p1", "d"); }, "memorial living");
        Reject<InvalidOperationException>(delegate { m.DedicateMemorial(Int64.MaxValue, "x", "person0", "d"); }, "duplicate memorial");
        Reject<ArgumentException>(delegate { f.AddTimeline(0, "x", "a", " ", "c"); }, "blank timeline title");
        Reject<InvalidOperationException>(delegate { f.Succeed(0, "x", "p1"); }, "wrong successor generation");
        GenerationalLineageContinuityModel deadChild = f.Register(0, "c", "c", "n", "forge", LineageRole.StarChild, null).RecordDeath(0, "d", "c");
        Reject<InvalidOperationException>(delegate { deadChild.Succeed(0, "x", "c"); }, "dead successor");
        Reject<ArgumentNullException>(delegate { GenerationalLineageContinuityModel.FromXml(null); }, "null XML");
        string xml = m.ToXml();
        Check(Redigest(Parse(xml)) == xml, "independent digest recalculation reproduces valid XML");
        Check(GenerationalLineageContinuityModel.FromXml(Redigest(Parse(xml))).ToXml() == xml, "recalculated valid XML accepted");
        InvalidXml(xml.Replace("digest=\"", "digest=\"0"), "bad digest");
        InvalidXml("<!DOCTYPE lineage [<!ENTITY x 'x'>]>" + xml, "DTD prohibited");
        InvalidXml("<!DOCTYPE lineage SYSTEM 'file:///nonexistent-lineage.dtd'>" + xml, "external DTD prohibited");
        XmlDocument d = Parse(xml); d.DocumentElement.SetAttribute("version", "2"); InvalidXml(Redigest(d), "version mutation");
        d = Parse(xml); d.DocumentElement.SetAttribute("extra", "x"); InvalidXml(Redigest(d), "root attribute mutation");
        d = Parse(xml); ((XmlElement)d.SelectSingleNode("/lineage/dlcs/dlc")).SetAttribute("name", "Anomaly"); InvalidXml(Redigest(d), "Anomaly XML");
        d = Parse(xml); d.SelectSingleNode("/lineage/dlcs").AppendChild(d.CreateElement("extra")); InvalidXml(Redigest(d), "extra DLC element");
        d = Parse(xml); XmlNode dlcsNode = d.SelectSingleNode("/lineage/dlcs"); dlcsNode.AppendChild(dlcsNode.FirstChild.CloneNode(true)); InvalidXml(Redigest(d), "duplicate DLC XML");
        d = Parse(xml); d.DocumentElement.AppendChild(d.CreateElement("extra")); InvalidXml(Redigest(d), "extra section");
        d = Parse(xml); d.DocumentElement.PrependChild(d.SelectSingleNode("/lineage/history")); InvalidXml(Redigest(d), "section order");
        d = Parse(xml); ((XmlElement)d.SelectSingleNode("/lineage/history/event")).SetAttribute("sequence", "02"); InvalidXml(Redigest(d), "sequence mutation");
        d = Parse(xml); ((XmlElement)d.SelectSingleNode("/lineage/history/event")).SetAttribute("tick", "-1"); InvalidXml(Redigest(d), "tick mutation");
        d = Parse(xml); ((XmlElement)d.SelectSingleNode("/lineage/history/event")).SetAttribute("kind", "Unknown"); InvalidXml(Redigest(d), "kind mutation");
        d = Parse(xml); ((XmlElement)d.SelectSingleNode("/lineage/history/event")).SetAttribute("v2", "unknown"); InvalidXml(Redigest(d), "culture mutation");
        d = Parse(xml); ((XmlElement)d.SelectSingleNode("/lineage/history/event")).SetAttribute("extra", "x"); InvalidXml(Redigest(d), "event extra attribute");
        d = Parse(xml); ((XmlElement)d.SelectSingleNode("/lineage/history/event")).RemoveAttribute("id"); InvalidXml(Redigest(d), "event missing attribute");
        d = Parse(xml); d.SelectSingleNode("/lineage/history/event").AppendChild(d.CreateElement("extra")); InvalidXml(Redigest(d), "event nested element");
        d = Parse(xml); ((XmlElement)d.SelectSingleNode("/lineage/history/event[@kind='Death']")).SetAttribute("v1", "unexpected"); InvalidXml(Redigest(d), "unused event field");
        d = Parse(xml); ((XmlElement)d.SelectSingleNode("/lineage/history/event[@kind='Death']")).SetAttribute("subject", "missing"); InvalidXml(Redigest(d), "unknown death subject");
        d = Parse(xml); ((XmlElement)d.SelectSingleNode("/lineage/history/event[@kind='Death']")).SetAttribute("id", "found0"); InvalidXml(Redigest(d), "duplicate event ID XML");
    }
    public static int Main()
    {
        try { Run(); } catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Batch 228b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
