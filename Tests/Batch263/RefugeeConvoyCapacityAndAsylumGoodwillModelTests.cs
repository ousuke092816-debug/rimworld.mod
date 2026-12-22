using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

internal static class RefugeeConvoyCapacityAndAsylumGoodwillModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Names = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Reject<T>(Action action, string label) where T : Exception
    {
        try { action(); Check(false, label + " accepted"); }
        catch (T) { Check(true, label); }
        catch (Exception ex) { Check(false, label + " threw " + ex.GetType().Name); }
    }
    private static ConvoyAsylumDestination D(string id, int capacity, int temporary, int settled, int returned)
    { return new ConvoyAsylumDestination(id, capacity, temporary, settled, returned); }
    private static RefugeeConvoyCapacityAndAsylumGoodwillModel Make(string id, string origin, string current, int pop, int onboard, IEnumerable<ConvoyAsylumDestination> ds, IEnumerable<string> dlcs)
    { return new RefugeeConvoyCapacityAndAsylumGoodwillModel(id, origin, current, pop, onboard, ds, dlcs); }
    private static RefugeeConvoyCapacityAndAsylumGoodwillModel Model()
    { return Make("convoy&1", "Starmound", "Forge", 10, 7, new[] { D("Tidering", 5, 1, 0, 0), D("Forge", 6, 1, 1, 0) }, Names); }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
        using (StringReader input = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
        return doc;
    }
    private static string Rehash(XmlDocument doc)
    {
        string state = doc.DocumentElement.FirstChild.OuterXml;
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(state));
        StringBuilder text = new StringBuilder();
        foreach (byte b in hash) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        doc.DocumentElement.SetAttribute("digest", text.ToString());
        return doc.OuterXml;
    }
    private static XmlElement State(XmlDocument doc) { return (XmlElement)doc.DocumentElement.FirstChild; }
    private static XmlElement Item(XmlDocument doc, string name) { return (XmlElement)State(doc).SelectSingleNode(name); }
    private static void Mutation(Action<XmlDocument> change, string label)
    {
        XmlDocument doc = Parse(RefugeeConvoyCapacityAndAsylumGoodwillXml.Serialize(Model()));
        change(doc);
        string xml = Rehash(doc);
        Reject<Exception>(delegate { RefugeeConvoyCapacityAndAsylumGoodwillXml.Deserialize(xml); }, "rehashed " + label);
    }
    private static void Operations()
    {
        RefugeeConvoyCapacityAndAsylumGoodwillModel original = Model();
        Check(original.Population == 10 && original.Onboard == 7 && original.TotalAdmitted == 3 && original.TotalGoodwill == 3, "initial totals");
        Check(original.Destinations[0].Id == "Forge" && original.Destinations[1].Id == "Tidering", "sorted destinations");
        Check(original.Dlcs[0] == "Biotech" && original.Dlcs[3] == "Royalty", "sorted DLCs");
        Check(original.Destinations[0].Available == 4 && original.Destinations[0].Admitted == 2 && original.Destinations[0].Goodwill == 2, "destination totals");
        RefugeeConvoyCapacityAndAsylumGoodwillModel admitted = original.Admit(4);
        Check(admitted.Onboard == 3 && admitted.Destinations[0].Temporary == 5 && admitted.TotalGoodwill == 7, "admit at capacity");
        Check(original.Onboard == 7 && original.Destinations[0].Temporary == 1, "admit immutable");
        Reject<InvalidOperationException>(delegate { admitted.Admit(1); }, "full capacity");
        RefugeeConvoyCapacityAndAsylumGoodwillModel settled = admitted.Resolve("Forge", 2, 0, true, false);
        Check(settled.Destinations[0].Temporary == 3 && settled.Destinations[0].Settled == 3 && settled.Destinations[0].Available == 0 && settled.TotalGoodwill == 7, "settle without return permission");
        RefugeeConvoyCapacityAndAsylumGoodwillModel returned = settled.Resolve("Forge", 0, 2, true, true);
        Check(returned.Destinations[0].Temporary == 1 && returned.Destinations[0].Returned == 2 && returned.Destinations[0].Available == 2 && returned.TotalGoodwill == 7, "return frees capacity");
        RefugeeConvoyCapacityAndAsylumGoodwillModel mixed = returned.Resolve("Forge", 1, 0, true, true).Reroute("Tidering").Admit(3);
        Check(mixed.Onboard == 0 && mixed.CurrentDestination == "Tidering" && mixed.TotalGoodwill == 10, "reroute and admit all");
        RefugeeConvoyCapacityAndAsylumGoodwillModel both = mixed.Resolve("Tidering", 2, 2, true, true);
        Check(both.Destinations[1].Temporary == 0 && both.Destinations[1].Settled == 2 && both.Destinations[1].Returned == 2 && both.TotalAdmitted == 10, "mixed resolution");
        Reject<InvalidOperationException>(delegate { mixed.Reroute("Forge"); }, "empty reroute");
        Reject<InvalidOperationException>(delegate { original.Reroute("Forge"); }, "same reroute");
        Reject<ArgumentException>(delegate { original.Reroute("unknown"); }, "unknown reroute");
        Reject<ArgumentOutOfRangeException>(delegate { original.Admit(0); }, "zero admit");
        Reject<ArgumentOutOfRangeException>(delegate { original.Admit(-1); }, "negative admit");
        Reject<InvalidOperationException>(delegate { original.Admit(8); }, "excess admit");
        Reject<InvalidOperationException>(delegate { original.Resolve("Forge", 1, 0, false, true); }, "involuntary settlement");
        Reject<InvalidOperationException>(delegate { original.Resolve("Forge", 0, 1, true, false); }, "unsafe return");
        Reject<InvalidOperationException>(delegate { original.Resolve("Forge", 1, 1, true, true); }, "excess resolution");
        Reject<ArgumentOutOfRangeException>(delegate { original.Resolve("Forge", 0, 0, true, true); }, "empty resolution");
        Reject<ArgumentOutOfRangeException>(delegate { original.Resolve("Forge", -1, 1, true, true); }, "negative settlement");
        Reject<ArgumentOutOfRangeException>(delegate { original.Resolve("Forge", 1, -1, true, true); }, "negative return");
        Reject<ArgumentException>(delegate { original.Resolve("missing", 1, 0, true, true); }, "unknown resolution");
        Reject<NotSupportedException>(delegate { original.Dlcs.Add("Odyssey"); }, "DLC read only");
        Reject<NotSupportedException>(delegate { original.Destinations.Clear(); }, "destinations read only");
    }
    private static void Boundaries()
    {
        ConvoyAsylumDestination zero = D("zero", 0, 0, 0, 0);
        Check(zero.Available == 0 && zero.Admitted == 0, "zero capacity");
        ConvoyAsylumDestination large = D("large", Int32.MaxValue, Int32.MaxValue, 0, Int32.MaxValue);
        Check(large.Admitted == 4294967294L && large.Goodwill == 4294967294L && large.Available == 0, "long destination totals");
        RefugeeConvoyCapacityAndAsylumGoodwillModel max = Make("x", "y", "z", Int32.MaxValue, Int32.MaxValue, new[] { D("z", Int32.MaxValue, 0, 0, 0) }, new string[0]).Admit(Int32.MaxValue);
        Check(max.Onboard == 0 && max.TotalGoodwill == Int32.MaxValue && max.Destinations[0].Temporary == Int32.MaxValue, "maximum admission");
        Check(Make(new string('x', 128), "y", "z", 1, 1, new[] { zero, D("z", 1, 0, 0, 0) }, new string[0]).ConvoyId.Length == 128, "128 character identifier");
        Reject<ArgumentException>(delegate { D(new string('x', 129), 0, 0, 0, 0); }, "long identifier");
        Reject<ArgumentNullException>(delegate { D(null, 0, 0, 0, 0); }, "null identifier");
        Reject<ArgumentException>(delegate { D(" ", 0, 0, 0, 0); }, "blank identifier");
        Reject<ArgumentException>(delegate { D(" x", 0, 0, 0, 0); }, "untrimmed identifier");
        Reject<XmlException>(delegate { D("x\u0001", 0, 0, 0, 0); }, "invalid XML character");
        Reject<ArgumentOutOfRangeException>(delegate { D("x", -1, 0, 0, 0); }, "negative capacity");
        Reject<ArgumentOutOfRangeException>(delegate { D("x", 1, -1, 0, 0); }, "negative temporary");
        Reject<ArgumentOutOfRangeException>(delegate { D("x", 1, 0, -1, 0); }, "negative settled");
        Reject<ArgumentOutOfRangeException>(delegate { D("x", 1, 0, 0, -1); }, "negative returned");
        Reject<ArgumentOutOfRangeException>(delegate { D("x", Int32.MaxValue, Int32.MaxValue, 1, 0); }, "capacity overflow");
        Reject<ArgumentOutOfRangeException>(delegate { Make("x", "y", "z", 0, 0, new[] { zero }, Names); }, "zero population");
        Reject<ArgumentOutOfRangeException>(delegate { Make("x", "y", "z", 1, -1, new[] { zero }, Names); }, "negative onboard");
        Reject<ArgumentOutOfRangeException>(delegate { Make("x", "y", "z", 1, 2, new[] { zero }, Names); }, "onboard exceeds population");
        Reject<ArgumentNullException>(delegate { Make("x", "y", "z", 1, 1, null, Names); }, "null destinations");
        Reject<ArgumentNullException>(delegate { Make("x", "y", "z", 1, 1, new[] { zero }, null); }, "null DLC list");
        Reject<ArgumentException>(delegate { Make("x", "y", "zero", 1, 1, new[] { zero, zero }, Names); }, "duplicate destination");
        Reject<ArgumentException>(delegate { Make("x", "y", "zero", 1, 1, new ConvoyAsylumDestination[] { zero, null }, Names); }, "null destination");
        Reject<ArgumentException>(delegate { Make("x", "y", "unknown", 1, 1, new[] { zero }, Names); }, "unknown current destination");
        Reject<ArgumentException>(delegate { Make("x", "y", "zero", 2, 1, new[] { zero }, Names); }, "population conservation");
        Reject<ArgumentException>(delegate { Make("x", "y", "zero", 1, 1, new[] { zero }, new[] { "Anomaly" }); }, "Anomaly forbidden");
        Reject<ArgumentException>(delegate { Make("x", "y", "zero", 1, 1, new[] { zero }, new[] { "royalty" }); }, "DLC case sensitive");
        Reject<ArgumentException>(delegate { Make("x", "y", "zero", 1, 1, new[] { zero }, new[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject<ArgumentNullException>(delegate { Make("x", "y", "zero", 1, 1, new[] { zero }, new string[] { null }); }, "null DLC");
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(Names[i]);
            RefugeeConvoyCapacityAndAsylumGoodwillModel m = Make("x", "y", "zero", 1, 1, new[] { zero }, dlcs);
            string xml = RefugeeConvoyCapacityAndAsylumGoodwillXml.Serialize(m);
            Check(m.Dlcs.Count == dlcs.Count && RefugeeConvoyCapacityAndAsylumGoodwillXml.Serialize(RefugeeConvoyCapacityAndAsylumGoodwillXml.Deserialize(xml)) == xml, "DLC combination " + mask);
        }
    }
    private static void XmlTests()
    {
        RefugeeConvoyCapacityAndAsylumGoodwillModel m = Model().Admit(2).Resolve("Forge", 1, 1, true, true).Reroute("Tidering");
        string xml = RefugeeConvoyCapacityAndAsylumGoodwillXml.Serialize(m);
        RefugeeConvoyCapacityAndAsylumGoodwillModel copy = RefugeeConvoyCapacityAndAsylumGoodwillXml.Deserialize(xml);
        Check(RefugeeConvoyCapacityAndAsylumGoodwillXml.Serialize(copy) == xml, "exact XML roundtrip");
        Check(copy.ConvoyId == m.ConvoyId && copy.OriginCity == m.OriginCity && copy.CurrentDestination == m.CurrentDestination && copy.Population == m.Population && copy.Onboard == m.Onboard, "roundtrip convoy fields");
        Check(copy.Dlcs.Count == m.Dlcs.Count && copy.Destinations.Count == m.Destinations.Count, "roundtrip collection counts");
        for (int i = 0; i < m.Dlcs.Count; i++) Check(copy.Dlcs[i] == m.Dlcs[i], "roundtrip DLC " + i);
        for (int i = 0; i < m.Destinations.Count; i++)
        {
            ConvoyAsylumDestination a = m.Destinations[i]; ConvoyAsylumDestination b = copy.Destinations[i];
            Check(a.Id == b.Id && a.Capacity == b.Capacity && a.Temporary == b.Temporary && a.Settled == b.Settled && a.Returned == b.Returned && a.Admitted == b.Admitted && a.Goodwill == b.Goodwill && a.Available == b.Available, "roundtrip destination " + i);
        }
        Check(copy.TotalAdmitted == m.TotalAdmitted && copy.TotalGoodwill == m.TotalGoodwill, "roundtrip totals");
        Reject<ArgumentNullException>(delegate { RefugeeConvoyCapacityAndAsylumGoodwillXml.Serialize(null); }, "null serialization");
        Reject<ArgumentNullException>(delegate { RefugeeConvoyCapacityAndAsylumGoodwillXml.Deserialize(null); }, "null XML");
        Reject<ArgumentException>(delegate { RefugeeConvoyCapacityAndAsylumGoodwillXml.Deserialize(""); }, "empty XML");
        Reject<Exception>(delegate { RefugeeConvoyCapacityAndAsylumGoodwillXml.Deserialize(xml.Replace("population=\"10\"", "population=\"11\"")); }, "unrehashed change");
        Reject<XmlException>(delegate { RefugeeConvoyCapacityAndAsylumGoodwillXml.Deserialize("<!DOCTYPE snapshot [<!ENTITY x 'test'>]>" + xml); }, "DTD prohibited");
        Reject<XmlException>(delegate { RefugeeConvoyCapacityAndAsylumGoodwillXml.Deserialize("<!DOCTYPE snapshot SYSTEM 'file:///C:/secret'>" + xml); }, "external DTD prohibited");
        Mutation(delegate(XmlDocument d) { State(d).SetAttribute("version", "2"); }, "version");
        Mutation(delegate(XmlDocument d) { State(d).SetAttribute("extra", "x"); }, "extra state attribute");
        Mutation(delegate(XmlDocument d) { State(d).RemoveAttribute("origin"); }, "missing origin");
        Mutation(delegate(XmlDocument d) { State(d).SetAttribute("id", " "); }, "blank id");
        Mutation(delegate(XmlDocument d) { State(d).SetAttribute("destination", "unknown"); }, "unknown destination");
        Mutation(delegate(XmlDocument d) { State(d).SetAttribute("population", "11"); }, "population conservation");
        Mutation(delegate(XmlDocument d) { State(d).SetAttribute("population", "010"); }, "noncanonical number");
        Mutation(delegate(XmlDocument d) { State(d).SetAttribute("onboard", "-1"); }, "negative number");
        Mutation(delegate(XmlDocument d) { State(d).SetAttribute("onboard", "2147483648"); }, "integer overflow");
        Mutation(delegate(XmlDocument d) { Item(d, "dlc").SetAttribute("name", "Anomaly"); }, "Anomaly");
        Mutation(delegate(XmlDocument d) { State(d).AppendChild(Item(d, "dlc").CloneNode(true)); }, "duplicate DLC");
        Mutation(delegate(XmlDocument d) { Item(d, "dlc").SetAttribute("extra", "x"); }, "extra DLC attribute");
        Mutation(delegate(XmlDocument d) { Item(d, "destination").SetAttribute("capacity", "0"); }, "capacity");
        Mutation(delegate(XmlDocument d) { Item(d, "destination").SetAttribute("temporary", "2"); }, "temporary conservation");
        Mutation(delegate(XmlDocument d) { Item(d, "destination").SetAttribute("settled", "2"); }, "settled conservation");
        Mutation(delegate(XmlDocument d) { Item(d, "destination").SetAttribute("returned", "1"); }, "returned conservation");
        Mutation(delegate(XmlDocument d) { Item(d, "destination").RemoveAttribute("id"); }, "missing destination id");
        Mutation(delegate(XmlDocument d) { State(d).AppendChild(Item(d, "destination").CloneNode(true)); }, "duplicate destination");
        Mutation(delegate(XmlDocument d) { State(d).AppendChild(d.CreateElement("unexpected")); }, "unexpected element");
        Mutation(delegate(XmlDocument d) { Item(d, "destination").AppendChild(d.CreateElement("nested")); }, "nested element");
        Mutation(delegate(XmlDocument d) { State(d).AppendChild(d.CreateComment("unexpected")); }, "comment");
    }
    public static int Main()
    {
        try { Operations(); Boundaries(); XmlTests(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
