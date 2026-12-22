using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

internal static class DelegatedTransferCrisisModelTests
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
        try { action(); Check(false, name + " accepted"); }
        catch (T) { Check(true, name); }
        catch (Exception ex) { Check(false, name + " threw " + ex.GetType().Name); }
    }

    private static DelegatedTransferCrisisModel Model(TransferRegistration[] r, TransferMovement[] m, DelegatedCrisis[] c)
    { return new DelegatedTransferCrisisModel(r, m, c); }

    private static DelegatedTransferCrisisModel Fixture()
    {
        return Model(new TransferRegistration[] {
            new TransferRegistration("z", TransferSubjectKind.Animal, "farm"),
            new TransferRegistration("a", TransferSubjectKind.Resident, "home") },
            new TransferMovement[] { new TransferMovement("m1", "a", "home", "outpost"),
                new TransferMovement("m2", "a", "outpost", "farm") },
            new DelegatedCrisis[] { new DelegatedCrisis("z", "farm", DelegatedCrisisKind.WinterSupplyInterruption, null),
                new DelegatedCrisis("a", "home", DelegatedCrisisKind.Defense, DelegatedCrisisStrategy.Defense),
                new DelegatedCrisis("b", "outpost", DelegatedCrisisKind.Epidemic, DelegatedCrisisStrategy.Relief) });
    }

    private static string Hash(string value)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
            StringBuilder result = new StringBuilder();
            foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return result.ToString();
        }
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

    private static string Rehash(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        root.SetAttribute("sha256", Hash(root.InnerXml));
        return root.OuterXml;
    }

    private static void InvalidMutation(string original, Action<XmlDocument> mutation, string name)
    {
        XmlDocument doc = Parse(original);
        mutation(doc);
        string altered = Rehash(doc);
        Check(altered != original, name + " changed XML");
        Reject<Exception>(delegate { DelegatedTransferCrisisModel.FromXml(altered); }, name);
    }

    private static void MainChecks()
    {
        TransferRegistration[] emptyR = new TransferRegistration[0];
        TransferMovement[] emptyM = new TransferMovement[0];
        DelegatedCrisis[] emptyC = new DelegatedCrisis[0];
        DelegatedTransferCrisisModel empty = Model(emptyR, emptyM, emptyC);
        Check(empty.Registrations.Count == 0 && empty.Movements.Count == 0 && empty.Crises.Count == 0, "empty ledger");
        Check(DelegatedTransferCrisisModel.FromXml(empty.ToXml()).ToXml() == empty.ToXml(), "empty XML round trip");

        DelegatedTransferCrisisModel fixture = Fixture();
        Check(fixture.Registrations[0].SubjectId == "a" && fixture.Registrations[1].SubjectId == "z", "registration order");
        Check(fixture.Crises[0].CrisisId == "a" && fixture.Crises[2].CrisisId == "z", "crisis order");
        Check(fixture.Movements[0].MovementId == "m1" && fixture.Movements[1].MovementId == "m2", "movement order");
        Check(fixture.LocationOf("a") == "farm" && fixture.LocationOf("z") == "farm", "resulting locations");
        DelegatedTransferCrisisModel moved = fixture.Move(new TransferMovement("m3", "z", "farm", "home"));
        Check(moved.LocationOf("z") == "home" && fixture.LocationOf("z") == "farm" && fixture.Movements.Count == 2, "immutable movement");
        Check(moved.Movements.Count == 3 && moved.Registrations.Count == 2 && moved.Crises.Count == 3, "movement preserves ledger");
        for (int k = 0; k < 3; k++)
        {
            for (int s = 0; s < 3; s++)
            {
                DelegatedCrisis c = new DelegatedCrisis("c", "site", (DelegatedCrisisKind)k, null);
                DelegatedTransferCrisisModel before = Model(emptyR, emptyM, new DelegatedCrisis[] { c });
                DelegatedTransferCrisisModel after = before.Decide("c", (DelegatedCrisisStrategy)s);
                Check(!before.Crises[0].Strategy.HasValue && after.Crises[0].Strategy == (DelegatedCrisisStrategy)s && after.Crises[0].Kind == (DelegatedCrisisKind)k, "decision matrix " + k + "/" + s);
                Check(DelegatedTransferCrisisModel.FromXml(after.ToXml()).ToXml() == after.ToXml(), "decision round trip " + k + "/" + s);
                Reject<InvalidOperationException>(delegate { after.Decide("c", DelegatedCrisisStrategy.Relief); }, "repeat decision");
            }
        }
        string xml = fixture.ToXml();
        DelegatedTransferCrisisModel restored = DelegatedTransferCrisisModel.FromXml(xml);
        Check(restored.ToXml() == xml && restored.Digest() == fixture.Digest(), "complete canonical XML round trip");
        Check(restored.LocationOf("a") == "farm" && restored.Registrations[1].Kind == TransferSubjectKind.Animal && restored.Crises[2].Strategy == null, "round trip semantics");
        Check(fixture.Digest() == Hash(Parse(xml).DocumentElement.InnerXml), "independent SHA-256");
        string escaped = Model(new TransferRegistration[] { new TransferRegistration("a<&\"", TransferSubjectKind.Resident, "s&1") }, emptyM, emptyC).ToXml();
        Check(DelegatedTransferCrisisModel.FromXml(escaped).ToXml() == escaped, "XML escaping round trip");

        string[] invalidIds = new string[] { "", " ", " a", "a ", "a\tb", "a\rb", "a\nb", new string('x', 129), "Ano" + "maly", "xano" + "malyX" };
        foreach (string id in invalidIds)
        {
            string input = id;
            Reject<ArgumentException>(delegate { new TransferRegistration(input, TransferSubjectKind.Resident, "s"); }, "registration id invalid");
            Reject<ArgumentException>(delegate { new TransferRegistration("id", TransferSubjectKind.Resident, input); }, "registration site invalid");
            Reject<ArgumentException>(delegate { new TransferMovement(input, "id", "a", "b"); }, "movement id invalid");
            Reject<ArgumentException>(delegate { new DelegatedCrisis("c", input, DelegatedCrisisKind.Defense, null); }, "crisis site invalid");
        }
        Check(new TransferRegistration(new string('x', 128), TransferSubjectKind.Resident, "s").SubjectId.Length == 128, "maximum id");
        Check(new TransferRegistration("x", TransferSubjectKind.Animal, "s").SubjectId == "x", "minimum id");
        Reject<ArgumentNullException>(delegate { new TransferRegistration(null, TransferSubjectKind.Resident, "s"); }, "null id");
        Reject<ArgumentNullException>(delegate { new TransferRegistration("x", TransferSubjectKind.Resident, null); }, "null site");
        Reject<ArgumentNullException>(delegate { new TransferMovement(null, "a", "b", "c"); }, "null movement id");
        Reject<ArgumentNullException>(delegate { new TransferMovement("m", null, "b", "c"); }, "null movement subject");
        Reject<ArgumentNullException>(delegate { new TransferMovement("m", "a", null, "c"); }, "null origin");
        Reject<ArgumentNullException>(delegate { new TransferMovement("m", "a", "b", null); }, "null destination");
        Reject<ArgumentNullException>(delegate { new DelegatedCrisis(null, "s", DelegatedCrisisKind.Defense, null); }, "null crisis id");
        Reject<ArgumentOutOfRangeException>(delegate { new TransferRegistration("x", (TransferSubjectKind)2, "s"); }, "bad subject kind");
        Reject<ArgumentOutOfRangeException>(delegate { new DelegatedCrisis("x", "s", (DelegatedCrisisKind)(-1), null); }, "bad crisis kind");
        Reject<ArgumentOutOfRangeException>(delegate { new DelegatedCrisis("x", "s", DelegatedCrisisKind.Defense, (DelegatedCrisisStrategy)3); }, "bad strategy");
        Reject<ArgumentException>(delegate { new TransferMovement("m", "a", "s", "s"); }, "same site");
        Reject<ArgumentNullException>(delegate { Model(null, emptyM, emptyC); }, "null registrations");
        Reject<ArgumentNullException>(delegate { Model(emptyR, null, emptyC); }, "null movements");
        Reject<ArgumentNullException>(delegate { Model(emptyR, emptyM, null); }, "null crises");
        Reject<ArgumentException>(delegate { Model(new TransferRegistration[] { null }, emptyM, emptyC); }, "null registration entry");
        Reject<ArgumentException>(delegate { Model(emptyR, new TransferMovement[] { null }, emptyC); }, "null movement entry");
        Reject<ArgumentException>(delegate { Model(emptyR, emptyM, new DelegatedCrisis[] { null }); }, "null crisis entry");
        Reject<ArgumentException>(delegate { Model(new TransferRegistration[] { fixture.Registrations[0], fixture.Registrations[0] }, emptyM, emptyC); }, "duplicate registration");
        Reject<ArgumentException>(delegate { Model(fixture.Registrations.ToArrayCompat(), new TransferMovement[] { fixture.Movements[0], fixture.Movements[0] }, emptyC); }, "duplicate movement");
        Reject<ArgumentException>(delegate { Model(emptyR, emptyM, new DelegatedCrisis[] { fixture.Crises[0], fixture.Crises[0] }); }, "duplicate crisis");
        Reject<ArgumentException>(delegate { Model(emptyR, new TransferMovement[] { fixture.Movements[0] }, emptyC); }, "unknown subject");
        Reject<ArgumentException>(delegate { fixture.Move(new TransferMovement("new", "a", "home", "s")); }, "stale origin");
        Reject<ArgumentNullException>(delegate { fixture.Move(null); }, "null move");
        Reject<ArgumentException>(delegate { fixture.LocationOf("missing"); }, "unknown location");
        Reject<ArgumentNullException>(delegate { fixture.LocationOf(null); }, "null location");
        Reject<ArgumentException>(delegate { fixture.Decide("missing", DelegatedCrisisStrategy.Defense); }, "unknown crisis");
        Reject<ArgumentOutOfRangeException>(delegate { fixture.Decide("z", (DelegatedCrisisStrategy)(-1)); }, "invalid decision");
        Reject<NotSupportedException>(delegate { ((IList<TransferRegistration>)fixture.Registrations).Add(fixture.Registrations[0]); }, "read only registrations");
        Reject<NotSupportedException>(delegate { ((IList<TransferMovement>)fixture.Movements).Clear(); }, "read only movements");
        Reject<NotSupportedException>(delegate { ((IList<DelegatedCrisis>)fixture.Crises).Clear(); }, "read only crises");

        BoundaryChecks();
        XmlChecks(xml);
    }

    private static TransferRegistration[] ToArrayCompat(this IList<TransferRegistration> list)
    { TransferRegistration[] result = new TransferRegistration[list.Count]; list.CopyTo(result, 0); return result; }

    private static void BoundaryChecks()
    {
        List<TransferRegistration> r = new List<TransferRegistration>();
        List<TransferMovement> m = new List<TransferMovement>();
        List<DelegatedCrisis> c = new List<DelegatedCrisis>();
        for (int i = 0; i < 10000; i++)
        {
            string id = i.ToString(CultureInfo.InvariantCulture);
            r.Add(new TransferRegistration(id, TransferSubjectKind.Resident, "a"));
            m.Add(new TransferMovement(id, id, "a", "b"));
            c.Add(new DelegatedCrisis(id, "a", DelegatedCrisisKind.Defense, null));
        }
        DelegatedTransferCrisisModel max = new DelegatedTransferCrisisModel(r, m, c);
        Check(max.Registrations.Count == 10000 && max.Movements.Count == 10000 && max.Crises.Count == 10000, "collection maxima accepted");
        r.Add(new TransferRegistration("extra", TransferSubjectKind.Animal, "a"));
        Reject<ArgumentException>(delegate { new DelegatedTransferCrisisModel(r, new TransferMovement[0], new DelegatedCrisis[0]); }, "registration limit");
        r.RemoveAt(r.Count - 1);
        m.Add(new TransferMovement("extra", "0", "b", "a"));
        Reject<ArgumentException>(delegate { new DelegatedTransferCrisisModel(r, m, new DelegatedCrisis[0]); }, "movement limit");
        c.Add(new DelegatedCrisis("extra", "a", DelegatedCrisisKind.Epidemic, null));
        Reject<ArgumentException>(delegate { new DelegatedTransferCrisisModel(new TransferRegistration[0], new TransferMovement[0], c); }, "crisis limit");
    }

    private static void XmlChecks(string xml)
    {
        Reject<ArgumentNullException>(delegate { DelegatedTransferCrisisModel.FromXml(null); }, "null XML");
        Reject<ArgumentException>(delegate { DelegatedTransferCrisisModel.FromXml(""); }, "empty XML");
        Reject<ArgumentException>(delegate { DelegatedTransferCrisisModel.FromXml(new string('x', 10000001)); }, "XML size limit");
        Reject<XmlException>(delegate { DelegatedTransferCrisisModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'bad'>]>" + xml); }, "DTD rejected");
        Reject<FormatException>(delegate { DelegatedTransferCrisisModel.FromXml(xml.Replace("sha256=\"", "sha256=\"0")); }, "digest mismatch");
        InvalidMutation(xml, delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); }, "root extra attribute");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/ledger")).SetAttribute("version", "2"); }, "version");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//registration")).RemoveAttribute("site"); }, "missing attribute");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//registration")).SetAttribute("kind", "2"); }, "numeric enum");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//registration")).SetAttribute("kind", "resident"); }, "enum case");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//registration")).SetAttribute("id", "Ano" + "maly"); }, "excluded id");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//registration")).SetAttribute("id", ""); }, "empty id");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//movement")).SetAttribute("from", "wrong"); }, "wrong movement origin");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//movement")).SetAttribute("subject", "missing"); }, "unknown movement subject");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//crisis")).SetAttribute("strategy", "Nope"); }, "invalid strategy XML");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//crisis")).SetAttribute("kind", "99"); }, "invalid crisis kind XML");
        InvalidMutation(xml, delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("//registration"); n.ParentNode.AppendChild(n.CloneNode(true)); }, "duplicate registration XML");
        InvalidMutation(xml, delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("//movement"); n.ParentNode.AppendChild(n.CloneNode(true)); }, "duplicate movement XML");
        InvalidMutation(xml, delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("//crisis"); n.ParentNode.AppendChild(n.CloneNode(true)); }, "duplicate crisis XML");
        InvalidMutation(xml, delegate(XmlDocument d) { d.SelectSingleNode("//registration").AppendChild(d.CreateElement("extra")); }, "extra nested element");
        InvalidMutation(xml, delegate(XmlDocument d) { d.SelectSingleNode("//registration").AppendChild(d.CreateTextNode("text")); }, "unexpected text");
        InvalidMutation(xml, delegate(XmlDocument d) { d.SelectSingleNode("/snapshot/ledger").AppendChild(d.CreateElement("extra")); }, "extra collection");
        InvalidMutation(xml, delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("//movements"); n.ParentNode.RemoveChild(n); }, "missing collection");
        InvalidMutation(xml, delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("//movements"); n.ParentNode.InsertBefore(n, d.SelectSingleNode("//registrations")); }, "collection order");
        InvalidMutation(xml, delegate(XmlDocument d) { d.SelectSingleNode("//crisis").AppendChild(d.CreateComment("unexpected")); }, "comment");
        XmlDocument changed = Parse(xml);
        ((XmlElement)changed.SelectSingleNode("//crisis[@id='z']")).SetAttribute("strategy", "Evacuation");
        string validEdit = Rehash(changed);
        Check(DelegatedTransferCrisisModel.FromXml(validEdit).ToXml() == validEdit, "valid rehashed change accepted; digest is not authentication");
    }

    public static int Main()
    {
        try { MainChecks(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
