using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class SwarmGreatReductionBedInvasionLifecycleModelTests
{
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " (no exception)"); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " (" + e.GetType().Name + ")"); }
    }

    private static SwarmGreatReductionBedInvasionLifecycleModel Make(string[] dlcs)
    {
        return SwarmGreatReductionBedInvasionLifecycleModel.Emerge("bed-1", new string[] { "z", "a" }, dlcs);
    }

    private static void EqualState(SwarmGreatReductionBedInvasionLifecycleModel a,
        SwarmGreatReductionBedInvasionLifecycleModel b, string label)
    {
        Check(a.BedId == b.BedId, label + " bed");
        Check(a.Stage == b.Stage, label + " stage");
        Check(a.MembranePercent == b.MembranePercent, label + " membrane");
        Check(String.Join(",", a.Valves) == String.Join(",", b.Valves), label + " valves");
        Check(String.Join(",", a.SuppressedValves) == String.Join(",", b.SuppressedValves), label + " suppressed");
        Check(String.Join(",", a.EnabledDlcs) == String.Join(",", b.EnabledDlcs), label + " DLCs");
        Check(a.IntegrityDigest == b.IntegrityDigest, label + " digest");
        Check(a.ToXml() == b.ToXml(), label + " XML");
    }

    private static void RoundTrip(SwarmGreatReductionBedInvasionLifecycleModel model, string label)
    {
        EqualState(model, SwarmGreatReductionBedInvasionLifecycleModel.FromXml(model.ToXml()), label);
    }

    private static XmlDocument ReadXml(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        XmlDocument doc = new XmlDocument();
        doc.XmlResolver = null;
        using (StringReader sr = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
        return doc;
    }

    // Hash the edited XML independently, without calling the model's digest implementation.
    private static string Resign(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        root.RemoveAttribute("sha256");
        StringBuilder text = new StringBuilder();
        XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None };
        using (XmlWriter writer = XmlWriter.Create(text, settings)) root.WriteTo(writer);
        byte[] bytes;
        using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToString()));
        StringBuilder hash = new StringBuilder();
        foreach (byte b in bytes) hash.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        root.SetAttribute("sha256", hash.ToString());
        return doc.OuterXml;
    }

    private static void RejectMutation(string validXml, string label, Action<XmlDocument> mutate)
    {
        XmlDocument doc = ReadXml(validXml);
        mutate(doc);
        string xml = Resign(doc);
        Throws<Exception>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.FromXml(xml); }, label);
    }

    private static void Run()
    {
        string[] catalog = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int i = 3; i >= 0; i--) if ((mask & (1 << i)) != 0) dlcs.Add(catalog[i]);
            SwarmGreatReductionBedInvasionLifecycleModel emerged = Make(dlcs.ToArray());
            SwarmGreatReductionBedInvasionLifecycleModel expansion = emerged.ExpandMembrane(1);
            SwarmGreatReductionBedInvasionLifecycleModel partial = expansion.SuppressValve("z").ExpandMembrane(100);
            SwarmGreatReductionBedInvasionLifecycleModel suppressed = partial.SuppressValve("a");
            SwarmGreatReductionBedInvasionLifecycleModel sealedBed = suppressed.Seal();
            SwarmGreatReductionBedInvasionLifecycleModel purified = sealedBed.CompletePurification();
            Check(emerged.Stage == GreatReductionBedStage.Emerged && emerged.MembranePercent == 0, "emerged " + mask);
            Check(expansion.Stage == GreatReductionBedStage.MembraneExpansion && expansion.MembranePercent == 1, "expand " + mask);
            Check(partial.Stage == GreatReductionBedStage.MembraneExpansion && partial.SuppressedValves.Count == 1 && partial.MembranePercent == 100, "partial " + mask);
            Check(suppressed.Stage == GreatReductionBedStage.ValvesSuppressed && suppressed.SuppressedValves.Count == 2, "suppressed " + mask);
            Check(sealedBed.Stage == GreatReductionBedStage.Sealed && sealedBed.MembranePercent == 100, "sealed " + mask);
            Check(purified.Stage == GreatReductionBedStage.Purified && purified.MembranePercent == 0, "purified " + mask);
            List<string> expected = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) expected.Add(catalog[i]);
            Check(String.Join(",", emerged.EnabledDlcs) == String.Join(",", expected), "DLC order " + mask);
            RoundTrip(emerged, "emerged " + mask);
            RoundTrip(expansion, "expanded " + mask);
            RoundTrip(partial, "partial " + mask);
            RoundTrip(suppressed, "suppressed " + mask);
            RoundTrip(sealedBed, "sealed " + mask);
            RoundTrip(purified, "purified " + mask);
        }

        string[] inputValves = { "b", "a" };
        string[] inputDlcs = { "Odyssey", "Royalty" };
        SwarmGreatReductionBedInvasionLifecycleModel origin = SwarmGreatReductionBedInvasionLifecycleModel.Emerge("bed", inputValves, inputDlcs);
        inputValves[0] = "changed"; inputDlcs[0] = "Biotech";
        Check(String.Join(",", origin.Valves) == "a,b", "valves sorted and copied");
        Check(String.Join(",", origin.EnabledDlcs) == "Royalty,Odyssey", "DLC copied");
        Throws<NotSupportedException>(delegate { ((IList<string>)origin.Valves).Add("x"); }, "valves read-only");
        Throws<NotSupportedException>(delegate { ((IList<string>)origin.EnabledDlcs).Clear(); }, "DLC read-only");
        SwarmGreatReductionBedInvasionLifecycleModel exp = origin.ExpandMembrane(50);
        SwarmGreatReductionBedInvasionLifecycleModel one = exp.SuppressValve("a");
        SwarmGreatReductionBedInvasionLifecycleModel all = one.SuppressValve("b");
        SwarmGreatReductionBedInvasionLifecycleModel seal = all.Seal();
        SwarmGreatReductionBedInvasionLifecycleModel done = seal.CompletePurification();
        Check(origin.Stage == GreatReductionBedStage.Emerged && origin.SuppressedValves.Count == 0, "original unchanged");
        Check(exp.SuppressedValves.Count == 0 && one.SuppressedValves.Count == 1, "transitions immutable");
        Throws<NotSupportedException>(delegate { ((IList<string>)one.SuppressedValves).Clear(); }, "suppressed read-only");
        Check(SwarmGreatReductionBedInvasionLifecycleModel.Emerge(new string('x', 128), new string[] { "A_-.09" }, new string[0]).BedId.Length == 128, "maximum id");
        string[] max = new string[256]; for (int i = 0; i < max.Length; i++) max[i] = "v" + i.ToString(CultureInfo.InvariantCulture);
        Check(SwarmGreatReductionBedInvasionLifecycleModel.Emerge("b", max, new string[0]).Valves.Count == 256, "maximum valves");
        string[] tooMany = new string[257]; for (int i = 0; i < tooMany.Length; i++) tooMany[i] = "v" + i.ToString(CultureInfo.InvariantCulture);
        Throws<ArgumentException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge("b", tooMany, new string[0]); }, "257 valves");
        Throws<ArgumentNullException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge(null, max, new string[0]); }, "null bed");
        Throws<ArgumentException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge("", max, new string[0]); }, "empty bed");
        Throws<ArgumentException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge(new string('x', 129), max, new string[0]); }, "long bed");
        Throws<ArgumentException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge("bad space", max, new string[0]); }, "invalid bed character");
        Throws<ArgumentNullException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge("b", null, new string[0]); }, "null valves");
        Throws<ArgumentException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge("b", new string[0], new string[0]); }, "no valves");
        Throws<ArgumentNullException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge("b", new string[] { null }, new string[0]); }, "null valve");
        Throws<ArgumentException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge("b", new string[] { "x", "x" }, new string[0]); }, "duplicate valve");
        Throws<ArgumentException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge("b", new string[] { "x/" }, new string[0]); }, "invalid valve");
        Throws<ArgumentNullException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge("b", max, null); }, "null DLC list");
        Throws<ArgumentNullException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge("b", max, new string[] { null }); }, "null DLC");
        Throws<ArgumentException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge("b", max, new string[] { "Anomaly" }); }, "Anomaly rejected");
        Throws<ArgumentException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge("b", max, new string[] { "royalty" }); }, "DLC case");
        Throws<ArgumentException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.Emerge("b", max, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Throws<ArgumentOutOfRangeException>(delegate { origin.ExpandMembrane(0); }, "zero expansion");
        Throws<ArgumentOutOfRangeException>(delegate { origin.ExpandMembrane(-1); }, "negative expansion");
        Throws<ArgumentOutOfRangeException>(delegate { origin.ExpandMembrane(101); }, "expansion over 100");
        Throws<ArgumentOutOfRangeException>(delegate { exp.ExpandMembrane(50); }, "equal expansion");
        Throws<ArgumentOutOfRangeException>(delegate { exp.ExpandMembrane(49); }, "decreasing expansion");
        Throws<InvalidOperationException>(delegate { all.ExpandMembrane(100); }, "expand suppressed");
        Throws<InvalidOperationException>(delegate { seal.ExpandMembrane(100); }, "expand sealed");
        Throws<InvalidOperationException>(delegate { done.ExpandMembrane(100); }, "expand purified");
        Throws<ArgumentNullException>(delegate { exp.SuppressValve(null); }, "null suppression id");
        Throws<ArgumentException>(delegate { exp.SuppressValve("?"); }, "invalid suppression id");
        Throws<ArgumentException>(delegate { exp.SuppressValve("unknown"); }, "unknown suppression");
        Throws<ArgumentException>(delegate { one.SuppressValve("a"); }, "duplicate suppression");
        Throws<InvalidOperationException>(delegate { origin.SuppressValve("a"); }, "suppress emerged");
        Throws<InvalidOperationException>(delegate { all.SuppressValve("a"); }, "suppress all done");
        Throws<InvalidOperationException>(delegate { seal.SuppressValve("a"); }, "suppress sealed");
        Throws<InvalidOperationException>(delegate { done.SuppressValve("a"); }, "suppress purified");
        Throws<InvalidOperationException>(delegate { origin.Seal(); }, "seal emerged");
        Throws<InvalidOperationException>(delegate { exp.Seal(); }, "seal expansion");
        Throws<InvalidOperationException>(delegate { one.Seal(); }, "seal partial");
        Throws<InvalidOperationException>(delegate { seal.Seal(); }, "seal twice");
        Throws<InvalidOperationException>(delegate { done.Seal(); }, "seal purified");
        Throws<InvalidOperationException>(delegate { origin.CompletePurification(); }, "purify emerged");
        Throws<InvalidOperationException>(delegate { exp.CompletePurification(); }, "purify expansion");
        Throws<InvalidOperationException>(delegate { all.CompletePurification(); }, "purify before sealing");
        Throws<InvalidOperationException>(delegate { done.CompletePurification(); }, "purify twice");

        string xml = one.ToXml();
        Check(SwarmGreatReductionBedInvasionLifecycleModel.FromXml(Resign(ReadXml(xml))).ToXml() == xml, "independent digest control");
        Throws<ArgumentNullException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.FromXml(null); }, "null XML");
        Throws<InvalidDataException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.FromXml(""); }, "empty XML");
        Throws<InvalidDataException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.FromXml(new string(' ', 65537)); }, "oversized XML");
        Throws<XmlException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.FromXml("<!DOCTYPE GreatReductionBedLifecycle [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + xml); }, "DTD prohibited");
        Throws<InvalidDataException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.FromXml(xml.Replace("sha256=\"", "sha256=\"0")); }, "digest length");
        Throws<InvalidDataException>(delegate { SwarmGreatReductionBedInvasionLifecycleModel.FromXml(xml.Replace("bed=\"bed\"", "bed=\"other\"")); }, "digest mismatch");
        RejectMutation(xml, "version", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("version", "2"); });
        RejectMutation(xml, "missing root attribute", delegate(XmlDocument d) { d.DocumentElement.RemoveAttribute("bed"); });
        RejectMutation(xml, "extra root attribute", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); });
        RejectMutation(xml, "invalid bed", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("bed", "bad id"); });
        RejectMutation(xml, "unknown stage", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("stage", "Other"); });
        RejectMutation(xml, "numeric stage", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("stage", "1"); });
        RejectMutation(xml, "stage case", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("stage", "membraneExpansion"); });
        RejectMutation(xml, "inconsistent emerged", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("stage", "Emerged"); });
        RejectMutation(xml, "inconsistent suppressed", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("stage", "ValvesSuppressed"); });
        RejectMutation(xml, "inconsistent sealed", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("stage", "Sealed"); });
        RejectMutation(xml, "inconsistent purified", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("stage", "Purified"); });
        RejectMutation(xml, "zero expansion membrane", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("membrane", "0"); });
        RejectMutation(xml, "membrane too high", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("membrane", "101"); });
        RejectMutation(xml, "negative membrane", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("membrane", "-1"); });
        RejectMutation(xml, "noncanonical membrane", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("membrane", "050"); });
        RejectMutation(xml, "valve boolean case", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("suppressed", "True"); });
        RejectMutation(xml, "valve extra attribute", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("extra", "x"); });
        RejectMutation(xml, "valve missing attribute", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).RemoveAttribute("id"); });
        RejectMutation(xml, "duplicate valve", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.DocumentElement.FirstChild.CloneNode(true)); });
        RejectMutation(xml, "valve nested content", delegate(XmlDocument d) { d.DocumentElement.FirstChild.AppendChild(d.CreateElement("nested")); });
        RejectMutation(xml, "unknown element", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("Unknown")); });
        RejectMutation(xml, "text content", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateTextNode("unexpected")); });
        RejectMutation(xml, "Anomaly XML", delegate(XmlDocument d) { XmlElement e = d.CreateElement("Dlc"); e.SetAttribute("name", "Anomaly"); d.DocumentElement.AppendChild(e); });
        RejectMutation(xml, "duplicate DLC XML", delegate(XmlDocument d) { XmlElement e = d.CreateElement("Dlc"); e.SetAttribute("name", "Royalty"); d.DocumentElement.AppendChild(e); });
        RejectMutation(xml, "DLC extra attribute", delegate(XmlDocument d) { XmlElement e = (XmlElement)d.DocumentElement.GetElementsByTagName("Dlc")[0]; e.SetAttribute("extra", "x"); });
        RejectMutation(xml, "no valves XML", delegate(XmlDocument d) { while (d.DocumentElement.GetElementsByTagName("Valve").Count > 0) d.DocumentElement.RemoveChild(d.DocumentElement.GetElementsByTagName("Valve")[0]); });
    }

    public static int Main()
    {
        try { Run(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Passed: " + passed + "; Failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
