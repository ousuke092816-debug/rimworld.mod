using System;
using System.Diagnostics;
using System.Globalization;
using Inheritance.World;

internal static class Batch90ATests
{
    private static int checks;
    private static void Check(bool value, string name) { checks++; if (!value) throw new Exception(name); }
    private static void Reject(Action action, string name)
    {
        bool rejected = false;
        try { action(); } catch (Exception e) { if (e is OutOfMemoryException) throw; rejected = true; }
        Check(rejected, name);
    }
    private static void Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        SphereGovernanceCapacityModel empty = new SphereGovernanceCapacityModel();
        Check(empty.Summarize().Efficiency == 1m, "empty efficiency");
        Check(empty.Summarize().GuidanceJapanese.Length > 0, "empty guidance");
        SphereGovernanceCapacityModel m = new SphereGovernanceCapacityModel();
        m.AddCity("B"); m.AddCity("A"); m.AddRelay("hub", "A");
        m.AddSite("one", "A", "hub", 200, 100m, 20m);
        m.AddSite("two", "B", null, 300, 50m, 10m);
        SphereGovernanceSummary s = m.Summarize();
        Check(s.DirectCities == 2 && s.RelayHubs == 1 && s.DelegatedSites == 2, "counts");
        Check(s.Capacity == 12m && s.Load == 6m && s.Efficiency == 1m, "load and relay");
        Check(s.GrossTax == 150m && s.CollectedTax == 150m && s.Upkeep == 30m && s.Net == 120m, "accounting");
        SphereGovernanceCapacityModel ordered = new SphereGovernanceCapacityModel();
        ordered.AddCity("A"); ordered.AddCity("B"); ordered.AddRelay("hub", "A");
        ordered.AddSite("two", "B", null, 300, 50m, 10m); ordered.AddSite("one", "A", "hub", 200, 100m, 20m);
        Check(ordered.StateDigest == m.StateDigest, "insertion order independence");
        SphereGovernanceCapacityModel curve = new SphereGovernanceCapacityModel();
        curve.AddCity("c");
        for (int j = 0; j < 5; j++) curve.AddSite("p" + j, "c", null, 0, 1, 0);
        Check(curve.Summarize().Efficiency == 1m, "capacity boundary");
        curve.AddSite("p5", "c", null, 0, 1, 0);
        decimal firstEfficiency = curve.Summarize().Efficiency;
        curve.AddSite("p6", "c", null, 0, 1, 0);
        Check(firstEfficiency < 1m && curve.Summarize().Efficiency < firstEfficiency && curve.Summarize().Efficiency > 0m, "smooth decreasing efficiency");
        curve.AddRelay("r", "c");
        Check(curve.Summarize().Efficiency == 1m, "relay improves capacity");
        Reject(delegate { m.AddSite("wrong", "B", "hub", 0, 1, 1); }, "foreign relay");
        Reject(delegate { m.AddSite("bad", "A", null, -1, 0, 0); }, "negative distance");
        Reject(delegate { m.AddSite("bad", "A", null, 0, -1, 0); }, "negative tax");
        Reject(delegate { m.AddRelay("orphan", "missing"); }, "unknown city");
        Reject(delegate { m.AddCity(" A "); }, "invalid id");
        Reject(delegate { m.AddCity("A"); }, "duplicate city");
        for (int i = 0; i < 1000; i++) m.AddSite("s" + i.ToString(CultureInfo.InvariantCulture), "A", null, 0, 1, 2);
        s = m.Summarize();
        Check(s.DelegatedSites == 1002 && s.Load == 1006m, "no site cap");
        Check(s.Efficiency == 12m / (12m + (1006m - 12m) / 10m), "soft curve");
        Check(s.CollectedTax == 1150m * s.Efficiency && s.Upkeep == 2030m && s.Net == s.CollectedTax - s.Upkeep, "overloaded accounting");
        Check(s.GuidanceEnglish.Contains("no site cap") && s.GuidanceJapanese.Length > 0, "overload guidance");
        string xml = SphereGovernanceXmlCodec.Serialize(m);
        SphereGovernanceCapacityModel restored = SphereGovernanceXmlCodec.Deserialize(xml);
        Check(restored.StateDigest == m.StateDigest && SphereGovernanceXmlCodec.Serialize(restored) == xml, "round trip");
        Check(restored.Summarize().Load == s.Load, "restored calculation");
        Reject(delegate { SphereGovernanceXmlCodec.Deserialize(xml.Replace("tax=\"100\"", "tax=\"101\"")); }, "tamper");
        Reject(delegate { SphereGovernanceXmlCodec.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { SphereGovernanceXmlCodec.Deserialize(xml.Replace("digest=\"" + m.StateDigest + "\"", "")); }, "missing digest");
        Reject(delegate { SphereGovernanceXmlCodec.Deserialize(xml.Replace("<City ", "<City extra=\"x\" ")); }, "unknown attribute");
        Reject(delegate { SphereGovernanceXmlCodec.Deserialize(xml.Replace("</SphereGovernance>", "<Unknown /></SphereGovernance>")); }, "unknown element");
        Reject(delegate { SphereGovernanceXmlCodec.Deserialize("<!DOCTYPE SphereGovernance [<!ENTITY x SYSTEM 'file:///secret'>]>" + xml); }, "DTD");
        Reject(delegate { SphereGovernanceXmlCodec.Deserialize(xml.Replace("<City ", "<!--comment--><City ")); }, "comment");
        Reject(delegate { SphereGovernanceXmlCodec.Deserialize(xml.Replace("distance=\"200\"", "distance=\"0200\"")); }, "noncanonical number");
        Reject(delegate { SphereGovernanceXmlCodec.Deserialize(xml.Replace("city=\"A\"", "city=\"missing\"")); }, "bad reference");
        CultureInfo before = System.Threading.Thread.CurrentThread.CurrentCulture;
        try { System.Threading.Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR"); Check(m.StateDigest == restored.StateDigest, "culture independence"); }
        finally { System.Threading.Thread.CurrentThread.CurrentCulture = before; }
        watch.Stop(); Console.WriteLine("Batch 90A: " + checks + " checks passed in " + watch.ElapsedMilliseconds + " ms");
        if (watch.ElapsedMilliseconds >= 400) throw new Exception("Test runtime exceeded 400 ms.");
    }
}
