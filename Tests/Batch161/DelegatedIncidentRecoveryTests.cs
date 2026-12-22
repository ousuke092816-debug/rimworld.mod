using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

public static class DelegatedIncidentRecoveryTests
{
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (InvalidOperationException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (XmlException) { Check(true, name); }
        catch (KeyNotFoundException) { Check(true, name); }
    }

    private static DelegatedIncidentRecoveryModel Held()
    {
        DelegatedIncidentRecoveryModel m = new DelegatedIncidentRecoveryModel();
        m.RegisterHeld("i", "site", "order", IncidentRecoveryKind.Medical, "medicine", 3, "actor", 10);
        return m;
    }

    private static void RoundTrip(DelegatedIncidentRecoveryModel m, string name)
    {
        string xml = m.ToXml();
        DelegatedIncidentRecoveryModel copy = DelegatedIncidentRecoveryModel.FromXml(xml);
        Check(copy.ToXml() == xml, name + " exact XML");
        Check(copy.GetAuditXml() == m.GetAuditXml(), name + " exact payload");
        Check(copy.Digest() == m.Digest(), name + " digest");
        Check(copy.AuditCount == m.AuditCount, name + " count");
    }

    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument();
        doc.XmlResolver = null;
        using (StringReader sr = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
        return doc;
    }

    private static string Rehash(XmlDocument doc)
    {
        string payload = doc.DocumentElement.FirstChild.OuterXml;
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder();
        foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
        doc.DocumentElement.SetAttribute("sha256", b.ToString());
        return doc.OuterXml;
    }

    private static void Mutate(string xml, Action<XmlDocument> change, string name)
    {
        XmlDocument doc = Parse(xml);
        change(doc);
        string changed = Rehash(doc);
        Reject(delegate { DelegatedIncidentRecoveryModel.FromXml(changed); }, "rehashed " + name);
    }

    private static XmlElement Entry(XmlDocument doc, int index)
    {
        return (XmlElement)doc.DocumentElement.FirstChild.ChildNodes[index];
    }

    private static void NormalCases()
    {
        RoundTrip(new DelegatedIncidentRecoveryModel(), "empty journal");
        foreach (IncidentRecoveryKind kind in new IncidentRecoveryKind[] { IncidentRecoveryKind.Medical, IncidentRecoveryKind.Manufacturing })
        {
            for (int consumed = 0; consumed <= 3; consumed++)
            {
                for (int effect = 0; effect <= 1; effect++)
                {
                    if (consumed == 0 && effect == 1) continue;
                    DelegatedIncidentRecoveryModel m = new DelegatedIncidentRecoveryModel();
                    m.RegisterHeld("i<&", "site", "order", kind, "r", 3, "actor", 0);
                    DelegatedIncidentRecoveryModel.IncidentSnapshot old = m.GetIncident("i<&");
                    Check(old.IncidentId == "i<&" && old.SiteId == "site" && old.OrderId == "order" && old.ResourceId == "r" && old.Kind == kind, "held fields");
                    Check(old.Phase == IncidentRecoveryPhase.HeldUnresolved && old.Reserved == 3 && old.Consumed == 0 && old.Released == 0 && old.Evidence == null, "held state");
                    RoundTrip(m, "held");
                    m.RecordEvidence("i<&", "proof<&", consumed, effect == 1, "a", 0);
                    DelegatedIncidentRecoveryModel.IncidentSnapshot mid = m.GetIncident("i<&");
                    Check(mid.Phase == IncidentRecoveryPhase.EvidenceRecorded && mid.Consumed == consumed && mid.Released == 0 && mid.Evidence == "proof<&", "evidence state");
                    Check(old.Phase == IncidentRecoveryPhase.HeldUnresolved && old.Evidence == null, "old snapshot immutable");
                    RoundTrip(m, "evidence");
                    m.Resolve("i<&", "a", 0);
                    DelegatedIncidentRecoveryModel.IncidentSnapshot end = m.GetIncident("i<&");
                    Check(end.Phase == (effect == 1 ? IncidentRecoveryPhase.Committed : IncidentRecoveryPhase.Cancelled), "resolved phase");
                    Check(end.Consumed == consumed && end.Released == 3 - consumed && end.Reserved == end.Consumed + end.Released, "resource conservation");
                    Check(mid.Phase == IncidentRecoveryPhase.EvidenceRecorded && mid.Released == 0, "evidence snapshot immutable");
                    Check(m.AuditCount == 3, "three entries");
                    RoundTrip(m, "resolved");
                }
            }
        }
        DelegatedIncidentRecoveryModel max = new DelegatedIncidentRecoveryModel();
        max.RegisterHeld(new string('x', 512), "s", "o", IncidentRecoveryKind.Manufacturing, "r", Int32.MaxValue, "a", Int64.MaxValue);
        max.RecordEvidence(new string('x', 512), "p", Int32.MaxValue, true, "a", Int64.MaxValue);
        max.Resolve(new string('x', 512), "a", Int64.MaxValue);
        Check(max.GetIncident(new string('x', 512)).Released == 0, "maximum limits");
        RoundTrip(max, "maximum");
    }

    private static void InvalidCases()
    {
        DelegatedIncidentRecoveryModel m = Held();
        Reject(delegate { m.RegisterHeld(null, "s", "o2", IncidentRecoveryKind.Medical, "r", 1, "a", 10); }, "null incident");
        Reject(delegate { m.RegisterHeld("", "s", "o2", IncidentRecoveryKind.Medical, "r", 1, "a", 10); }, "empty incident");
        Reject(delegate { m.RegisterHeld(" i2", "s", "o2", IncidentRecoveryKind.Medical, "r", 1, "a", 10); }, "whitespace incident");
        Reject(delegate { m.RegisterHeld(new string('x', 513), "s", "o2", IncidentRecoveryKind.Medical, "r", 1, "a", 10); }, "long incident");
        Reject(delegate { m.RegisterHeld("i2", null, "o2", IncidentRecoveryKind.Medical, "r", 1, "a", 10); }, "null site");
        Reject(delegate { m.RegisterHeld("i2", "", "o2", IncidentRecoveryKind.Medical, "r", 1, "a", 10); }, "empty site");
        Reject(delegate { m.RegisterHeld("i2", "s", null, IncidentRecoveryKind.Medical, "r", 1, "a", 10); }, "null order");
        Reject(delegate { m.RegisterHeld("i2", "s", "", IncidentRecoveryKind.Medical, "r", 1, "a", 10); }, "empty order");
        Reject(delegate { m.RegisterHeld("i2", "s", "o2", IncidentRecoveryKind.Medical, null, 1, "a", 10); }, "null resource");
        Reject(delegate { m.RegisterHeld("i2", "s", "o2", IncidentRecoveryKind.Medical, "", 1, "a", 10); }, "empty resource");
        Reject(delegate { m.RegisterHeld("i2", "s", "o2", IncidentRecoveryKind.Medical, "r", 1, null, 10); }, "null actor");
        Reject(delegate { m.RegisterHeld("i2", "s", "o2", IncidentRecoveryKind.Medical, "r", 1, "", 10); }, "empty actor");
        Reject(delegate { m.RegisterHeld("i2", "s", "o2", IncidentRecoveryKind.Medical, "r", 0, "a", 10); }, "zero reserved");
        Reject(delegate { m.RegisterHeld("i2", "s", "o2", IncidentRecoveryKind.Medical, "r", -1, "a", 10); }, "negative reserved");
        Reject(delegate { m.RegisterHeld("i2", "s", "o2", (IncidentRecoveryKind)0, "r", 1, "a", 10); }, "invalid kind zero");
        Reject(delegate { m.RegisterHeld("i2", "s", "o2", (IncidentRecoveryKind)3, "r", 1, "a", 10); }, "invalid kind high");
        Reject(delegate { m.RegisterHeld("i2", "s", "o2", IncidentRecoveryKind.Medical, "r", 1, "a", -1); }, "negative tick");
        Reject(delegate { m.RegisterHeld("i2", "s", "o2", IncidentRecoveryKind.Medical, "r", 1, "a", 9); }, "backwards tick");
        Reject(delegate { m.RegisterHeld("i", "s", "o2", IncidentRecoveryKind.Medical, "r", 1, "a", 10); }, "duplicate incident");
        Reject(delegate { m.RegisterHeld("i2", "s", "order", IncidentRecoveryKind.Medical, "r", 1, "a", 10); }, "duplicate order");
        Reject(delegate { m.RecordEvidence("i", null, 0, false, "a", 10); }, "null evidence");
        Reject(delegate { m.RecordEvidence("i", "", 0, false, "a", 10); }, "empty evidence");
        Reject(delegate { m.RecordEvidence("i", "e", -1, false, "a", 10); }, "negative consumed");
        Reject(delegate { m.RecordEvidence("i", "e", 4, false, "a", 10); }, "excess consumed");
        Reject(delegate { m.RecordEvidence("i", "e", 0, true, "a", 10); }, "effect without consumption");
        Reject(delegate { m.RecordEvidence("missing", "e", 0, false, "a", 10); }, "unknown evidence incident");
        Reject(delegate { m.Resolve("i", "a", 10); }, "resolve before evidence");
        Reject(delegate { m.GetIncident("missing"); }, "unknown incident");
        Reject(delegate { m.GetIncident(null); }, "null lookup");
        string excluded = "An" + "omaly";
        Reject(delegate { m.RegisterHeld(excluded, "s", "o2", IncidentRecoveryKind.Medical, "r", 1, "a", 10); }, "excluded incident");
        Reject(delegate { m.RegisterHeld("i2", excluded.ToLowerInvariant(), "o2", IncidentRecoveryKind.Medical, "r", 1, "a", 10); }, "excluded site");
        Reject(delegate { m.RegisterHeld("i2", "s", excluded, IncidentRecoveryKind.Medical, "r", 1, "a", 10); }, "excluded order");
        Reject(delegate { m.RegisterHeld("i2", "s", "o2", IncidentRecoveryKind.Medical, excluded, 1, "a", 10); }, "excluded resource");
        Reject(delegate { m.RegisterHeld("i2", "s", "o2", IncidentRecoveryKind.Medical, "r", 1, excluded, 10); }, "excluded actor");
        Reject(delegate { m.RecordEvidence("i", excluded, 0, false, "a", 10); }, "excluded evidence");
        Check(m.AuditCount == 1 && m.GetIncident("i").Phase == IncidentRecoveryPhase.HeldUnresolved, "failed actions atomic");
        m.RecordEvidence("i", "proof", 1, true, "a", 11);
        Reject(delegate { m.RecordEvidence("i", "proof", 1, true, "a", 11); }, "duplicate evidence");
        Reject(delegate { m.Resolve("i", "a", 10); }, "resolve backwards");
        m.Resolve("i", "a", 12);
        Reject(delegate { m.Resolve("i", "a", 12); }, "duplicate resolution");
        Reject(delegate { m.RecordEvidence("i", "proof", 1, true, "a", 12); }, "evidence after resolution");
        Reject(delegate { m.RegisterHeld("i2", "s", "order", IncidentRecoveryKind.Medical, "r", 1, "a", 12); }, "order reused after resolution");
        Check(m.AuditCount == 3, "rejected transitions unlogged");
        Reject(delegate { DelegatedIncidentRecoveryModel.FromXml(null); }, "null XML");
        Reject(delegate { DelegatedIncidentRecoveryModel.FromXml(""); }, "empty XML");
        Reject(delegate { DelegatedIncidentRecoveryModel.FromXml(new string('x', 4194305)); }, "oversized XML");
    }

    private static void XmlCases()
    {
        DelegatedIncidentRecoveryModel m = Held();
        m.RecordEvidence("i", "proof", 1, true, "a", 11);
        m.Resolve("i", "a", 12);
        string xml = m.ToXml();
        Check(Rehash(Parse(xml)) == xml, "independent digest baseline");
        Reject(delegate { DelegatedIncidentRecoveryModel.FromXml(xml.Replace("reserved=\"3\"", "reserved=\"4\"")); }, "stale digest");
        Reject(delegate { DelegatedIncidentRecoveryModel.FromXml("<!DOCTYPE envelope [<!ENTITY x 'value'>]>" + xml); }, "DTD injection");
        Mutate(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("version", "2"); }, "version");
        Mutate(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("extra", "x"); }, "payload extra attribute");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 0).SetAttribute("extra", "x"); }, "entry extra attribute");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 0).RemoveAttribute("site"); }, "missing attribute");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 0).SetAttribute("reserved", "0"); }, "zero reserved");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 0).SetAttribute("reserved", "2147483648"); }, "reserved overflow");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 0).SetAttribute("kind", "3"); }, "invalid kind");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 0).SetAttribute("tick", "010"); }, "noncanonical tick");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 0).SetAttribute("tick", "-1"); }, "negative tick");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 0).SetAttribute("site", "An" + "omaly"); }, "excluded field");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 1).SetAttribute("effect", "true"); }, "invalid boolean");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 1).SetAttribute("consumed", "4"); }, "overconsumption");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 1).SetAttribute("consumed", "0"); }, "zero consumption with effect");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 1).SetAttribute("tick", "9"); }, "reversed time");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 1).SetAttribute("incident", "unknown"); }, "unknown incident");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 2).SetAttribute("incident", "unknown"); }, "unknown resolution");
        Mutate(xml, delegate(XmlDocument d) { Entry(d, 0).AppendChild(d.CreateElement("child")); }, "nested element");
        Mutate(xml, delegate(XmlDocument d) { XmlNode p = d.DocumentElement.FirstChild; p.AppendChild(d.CreateElement("unknown")); }, "unknown entry");
        Mutate(xml, delegate(XmlDocument d) { XmlNode p = d.DocumentElement.FirstChild; p.InsertBefore(p.ChildNodes[2], p.ChildNodes[1]); }, "resolution before evidence");
        Mutate(xml, delegate(XmlDocument d) { XmlNode p = d.DocumentElement.FirstChild; p.AppendChild(p.FirstChild.CloneNode(true)); }, "duplicate incident");
        Mutate(xml, delegate(XmlDocument d) { XmlNode p = d.DocumentElement.FirstChild; XmlElement e = (XmlElement)p.FirstChild.CloneNode(true); e.SetAttribute("incident", "other"); e.SetAttribute("tick", "12"); p.AppendChild(e); }, "duplicate order");
        Mutate(xml, delegate(XmlDocument d) { XmlNode p = d.DocumentElement.FirstChild; p.AppendChild(p.LastChild.CloneNode(true)); }, "duplicate resolution");
        XmlDocument valid = Parse(xml);
        Entry(valid, 0).SetAttribute("site", "different");
        string validChanged = Rehash(valid);
        Check(DelegatedIncidentRecoveryModel.FromXml(validChanged).GetIncident("i").SiteId == "different", "digest does not authenticate valid edits");
    }

    public static int Main()
    {
        try { NormalCases(); InvalidCases(); XmlCases(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
