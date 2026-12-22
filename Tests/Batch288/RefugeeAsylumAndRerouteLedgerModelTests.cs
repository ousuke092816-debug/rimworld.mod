using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class RefugeeAsylumAndRerouteLedgerModelTests
{
    static int passed, failed;
    static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static RefugeePerson Person(string id, bool child, bool injured) { return new RefugeePerson(id, child, injured, RefugeeDisposition.Waiting, null); }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<ledger", StringComparison.Ordinal);
        int end = xml.IndexOf("</ledger>", StringComparison.Ordinal) + 9;
        string payload = xml.Substring(start, end - start);
        byte[] bytes; using (SHA256 hash = SHA256.Create()) bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder(); foreach (byte value in bytes) b.Append(value.ToString("x2"));
        return "<snapshot sha256=\"" + b.ToString() + "\">" + payload + "</snapshot>";
    }
    public static int Main() {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        RefugeePerson[] people = { Person("z", false, false), Person("b", true, false), Person("a", false, true), Person("c", true, true) };
        for (int mask = 0; mask < 16; mask++) {
            List<string> dlcs = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(names[i]);
            RefugeeAsylumAndRerouteLedgerModel m = new RefugeeAsylumAndRerouteLedgerModel(people, dlcs);
            string xml = m.ToXml(); RefugeeAsylumAndRerouteLedgerModel copy = RefugeeAsylumAndRerouteLedgerModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest() == m.Digest(), "roundtrip " + mask);
            Check(copy.Population == 4 && copy.Dlcs.Count == dlcs.Count, "counts " + mask);
            foreach (RefugeePerson p in copy.People) { RefugeePerson original = null; foreach (RefugeePerson q in people) if (q.Id == p.Id) original = q; Check(original != null && original.IsChild == p.IsChild && original.IsInjured == p.IsInjured && original.Disposition == p.Disposition && original.Destination == p.Destination, "fields"); }
        }
        RefugeeAsylumAndRerouteLedgerModel model = new RefugeeAsylumAndRerouteLedgerModel(people, names);
        Check(model.People[0].Id == "a" && model.People[3].Id == "z", "sort");
        foreach (RefugeeDisposition disposition in new RefugeeDisposition[] { RefugeeDisposition.Accepted, RefugeeDisposition.Rerouted, RefugeeDisposition.Returned }) {
            for (int count = 0; count <= 4; count++) {
                RefugeeAsylumAndRerouteLedgerModel result = model.Assign(disposition, "Home & World", count);
                string[] priority = { "a", "b", "c", "z" };
                for (int i = 0; i < 4; i++) { RefugeePerson p = result.People[i]; Check(p.Id == priority[i] && p.Disposition == (i < count ? disposition : RefugeeDisposition.Waiting) && p.Destination == (i < count ? "Home & World" : null), "assign"); }
                Check(RefugeeAsylumAndRerouteLedgerModel.FromXml(result.ToXml()).ToXml() == result.ToXml(), "assigned roundtrip");
            }
        }
        Check(model.People[0].Disposition == RefugeeDisposition.Waiting, "immutable");
        Check(new RefugeeAsylumAndRerouteLedgerModel(new RefugeePerson[0], new string[0]).Population == 0, "empty");
        Reject(delegate { new RefugeePerson(null, false, false, RefugeeDisposition.Waiting, null); }, "null id");
        foreach (string s in new string[] { "", " x", "x ", "\u0001" }) { string value = s; Reject(delegate { Person(value, false, false); }, "bad id"); }
        Reject(delegate { new RefugeePerson("a", false, false, (RefugeeDisposition)99, null); }, "enum");
        Reject(delegate { new RefugeePerson("a", false, false, RefugeeDisposition.Waiting, "x"); }, "waiting destination");
        Reject(delegate { new RefugeePerson("a", false, false, RefugeeDisposition.Accepted, null); }, "missing destination");
        Reject(delegate { new RefugeeAsylumAndRerouteLedgerModel(null, names); }, "null population");
        Reject(delegate { new RefugeeAsylumAndRerouteLedgerModel(people, null); }, "null dlcs");
        Reject(delegate { new RefugeeAsylumAndRerouteLedgerModel(new RefugeePerson[] { null }, names); }, "null person");
        Reject(delegate { new RefugeeAsylumAndRerouteLedgerModel(new RefugeePerson[] { people[0], people[0] }, names); }, "duplicate person");
        foreach (string d in new string[] { "Anomaly", "royalty", "", null }) { string value = d; Reject(delegate { new RefugeeAsylumAndRerouteLedgerModel(people, new string[] { value }); }, "invalid dlc"); }
        Reject(delegate { new RefugeeAsylumAndRerouteLedgerModel(people, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { model.People.Add(people[0]); }, "readonly people");
        Reject(delegate { model.Dlcs.Add("Royalty"); }, "readonly dlcs");
        Reject(delegate { model.Assign(RefugeeDisposition.Waiting, "x", 1); }, "assign waiting");
        Reject(delegate { model.Assign((RefugeeDisposition)99, "x", 1); }, "assign enum");
        Reject(delegate { model.Assign(RefugeeDisposition.Accepted, null, 1); }, "assign destination");
        Reject(delegate { model.Assign(RefugeeDisposition.Accepted, "x", -1); }, "negative count");
        Reject(delegate { model.Assign(RefugeeDisposition.Accepted, "x", 5); }, "excess count");
        string valid = model.ToXml();
        string[] mutations = {
            valid.Replace("version=\"1\"", "version=\"2\""),
            valid.Replace("version=\"1\"", "version=\"1\" extra=\"x\""),
            valid.Replace("name=\"Biotech\"", "name=\"Anomaly\""),
            valid.Replace("name=\"Biotech\"", "name=\"Royalty\""),
            valid.Replace("child=\"false\"", "child=\"invalid\""),
            valid.Replace("injured=\"true\"", "injured=\"invalid\""),
            valid.Replace("disposition=\"Waiting\"", "disposition=\"99\""),
            valid.Replace("disposition=\"Waiting\"", "disposition=\"waiting\""),
            valid.Replace("disposition=\"Waiting\"", "disposition=\"Accepted\""),
            valid.Replace("disposition=\"Waiting\"", "disposition=\"Waiting\" destination=\"x\""),
            valid.Replace("id=\"a\"", "id=\"b\""),
            valid.Replace("id=\"a\"", "id=\"\""),
            valid.Replace("<dlc ", "<unknown "),
            valid.Replace("<person ", "<unknown "),
            valid.Replace("<person ", "<person extra=\"x\" "),
            valid.Replace("<ledger ", "<ledger extra=\"x\" "),
            valid.Replace("<dlc name=\"Biotech\" />", "<dlc name=\"Biotech\"><x /></dlc>")
        };
        foreach (string mutation in mutations) { string changed = mutation; Check(changed != valid, "mutation applied"); Reject(delegate { RefugeeAsylumAndRerouteLedgerModel.FromXml(Rehash(changed)); }, "rehash mutation"); }
        Reject(delegate { RefugeeAsylumAndRerouteLedgerModel.FromXml(valid.Replace("sha256=\"", "sha256=\"0")); }, "digest");
        Reject(delegate { RefugeeAsylumAndRerouteLedgerModel.FromXml(valid.Replace("<snapshot ", "<snapshot extra=\"x\" ")); }, "root attribute");
        Reject(delegate { RefugeeAsylumAndRerouteLedgerModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'abc'>]>" + valid); }, "DTD");
        Reject(delegate { RefugeeAsylumAndRerouteLedgerModel.FromXml(null); }, "null xml");
        Console.WriteLine("{0} passed / {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
