using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class ScribeKeyNamespaceRegistryModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (ArgumentException) { Check(true, name); } catch (FormatException) { Check(true, name); } catch (System.Xml.XmlException) { Check(true, name); } }
    static ScribeKeyNamespaceEntry E(string scope, string controller, string ns, string key, string dlc) { return new ScribeKeyNamespaceEntry(scope, controller, ns, key, dlc); }
    static ScribeKeyNamespaceRegistryModel M(params ScribeKeyNamespaceEntry[] entries) { return new ScribeKeyNamespaceRegistryModel(entries); }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<registry", StringComparison.Ordinal);
        int end = xml.IndexOf("</registry>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end + 11 - start);
        byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder s = new StringBuilder(); foreach (byte b in hash) s.Append(b.ToString("x2"));
        int d = xml.IndexOf("digest=\"", StringComparison.Ordinal) + 8;
        return xml.Substring(0, d) + s.ToString() + xml.Substring(d + 64);
    }
    public static int Main() {
        string[] dlcs = { null, "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<ScribeKeyNamespaceEntry> items = new List<ScribeKeyNamespaceEntry>();
            items.Add(E("base", "owner", "space", "basekey", null));
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) items.Add(E("scope" + i, "owner", "space", "key" + i, dlcs[i + 1]));
            ScribeKeyNamespaceRegistryModel m = new ScribeKeyNamespaceRegistryModel(items);
            string xml = m.ToXml(); ScribeKeyNamespaceRegistryModel copy = ScribeKeyNamespaceRegistryModel.FromXml(xml);
            Check(copy.ToXml() == xml, "roundtrip " + mask);
            Check(copy.Entries.Count == items.Count, "count " + mask);
            for (int i = 0; i < m.Entries.Count; i++) { ScribeKeyNamespaceEntry a = m.Entries[i], b = copy.Entries[i]; Check(a.Scope == b.Scope && a.Controller == b.Controller && a.Namespace == b.Namespace && a.Key == b.Key && a.Dlc == b.Dlc, "fields " + mask); }
        }
        Check(M().Entries.Count == 0, "empty"); Check(ScribeKeyNamespaceRegistryModel.FromXml(M().ToXml()).ToXml() == M().ToXml(), "empty roundtrip");
        string longName = new string('a', 256); Check(E(longName, longName, longName, longName, null).Key.Length == 256, "max name");
        Reject(delegate { E(new string('a', 257), "c", "n", "k", null); }, "long scope");
        for (int i = 0; i < 4; i++) { int j = i; Reject(delegate { string[] x = { "s", "c", "n", "k" }; x[j] = null; E(x[0], x[1], x[2], x[3], null); }, "null name"); Reject(delegate { string[] x = { "s", "c", "n", "k" }; x[j] = ""; E(x[0], x[1], x[2], x[3], null); }, "empty name"); Reject(delegate { string[] x = { "s", "c", "n", "k" }; x[j] = "bad:name"; E(x[0], x[1], x[2], x[3], null); }, "invalid name"); }
        string[] badDlc = { "Anomaly", "", "royalty", "Other", " Royalty" }; foreach (string d in badDlc) { string value = d; Reject(delegate { E("s", "c", "n", "k", value); }, "unsupported dlc " + d); }
        Reject(delegate { new ScribeKeyNamespaceRegistryModel(null); }, "null source"); Reject(delegate { M((ScribeKeyNamespaceEntry)null); }, "null item");
        Reject(delegate { M(E("s", "c", "n", "k", null), E("s", "c", "n", "k", null)); }, "duplicate key");
        Reject(delegate { M(E("s", "c", "n", "k", null), E("t", "other", "n", "k", null)); }, "namespace owner");
        Check(M(E("s", "c", "n", "k", null), E("t", "c", "n", "k", null)).Entries.Count == 2, "key different scope");
        Check(M(E("s", "c", "n", "z", null), E("s", "c", "n", "a", null)).Entries[0].Key == "a", "sort");
        Reject(delegate { ScribeKeyNamespaceRegistryModel.FromXml(null); }, "null xml");
        string good = M(E("s", "c", "n", "k", "Royalty")).ToXml();
        string[] mutations = { good.Replace("version=\"1\"", "version=\"2\""), good.Replace("scope=\"s\"", "scope=\"bad:name\""), good.Replace("dlc=\"Royalty\"", "dlc=\"Anomaly\""), good.Replace(" key=\"k\"", ""), good.Replace("<entry ", "<entry extra=\"x\" "), good.Replace("<entry ", "<other "), good.Replace(" />", "><child /></entry>"), good.Replace("<registry ", "<registry extra=\"x\" "), good.Replace("<entry ", "<entry dlc2=\"x\" ") };
        foreach (string mutation in mutations) { string changed = Rehash(mutation); Check(changed != good, "mutation applied"); Reject(delegate { ScribeKeyNamespaceRegistryModel.FromXml(changed); }, "rehash mutation"); }
        Reject(delegate { ScribeKeyNamespaceRegistryModel.FromXml(good.Replace("digest=\"", "digest=\"0")); }, "digest");
        Reject(delegate { ScribeKeyNamespaceRegistryModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + good); }, "DTD");
        List<ScribeKeyNamespaceEntry> limit = new List<ScribeKeyNamespaceEntry>();
        for (int i = 0; i < 100000; i++) limit.Add(E("s", "c", "n", "k" + i, null));
        Check(new ScribeKeyNamespaceRegistryModel(limit).Entries.Count == 100000, "entry limit");
        limit.Add(E("s", "c", "n", "overflow", null));
        Reject(delegate { new ScribeKeyNamespaceRegistryModel(limit); }, "entry limit exceeded");
        try { ((IList<ScribeKeyNamespaceEntry>)M().Entries).Add(E("s", "c", "n", "k", null)); Check(false, "read only"); } catch (NotSupportedException) { Check(true, "read only"); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
