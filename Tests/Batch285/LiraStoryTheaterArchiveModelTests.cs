using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class LiraStoryTheaterArchiveModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception e) { Check(e is ArgumentException || e is FormatException || e is InvalidOperationException || e is XmlException, name + " unexpected " + e.GetType().Name); } }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<archive", StringComparison.Ordinal);
        int end = xml.IndexOf("</archive>", StringComparison.Ordinal) + "</archive>".Length;
        string payload = xml.Substring(start, end - start);
        string digest;
        using (SHA256 sha = SHA256.Create()) { StringBuilder b = new StringBuilder(); foreach (byte x in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) b.Append(x.ToString("x2")); digest = b.ToString(); }
        int d = xml.IndexOf("digest=\"", StringComparison.Ordinal) + 8;
        return xml.Substring(0, d) + digest + xml.Substring(d + 64);
    }
    static void BadXml(string xml, string name) { Reject(delegate { LiraStoryTheaterArchiveModel.FromXml(xml); }, name); }
    public static int Main() {
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        TheaterArchiveKind[] kinds = { TheaterArchiveKind.Chapter, TheaterArchiveKind.Festival, TheaterArchiveKind.Event };
        int[] counts = { 8, 4, 6 };
        for (int mask = 0; mask < 16; mask++) {
            List<string> selected = new List<string>(); for (int i = 3; i >= 0; i--) if ((mask & (1 << i)) != 0) selected.Add(dlcs[i]);
            LiraStoryTheaterArchiveModel m = new LiraStoryTheaterArchiveModel(selected, new TheaterArchiveEntry[0]);
            string xml = m.ToXml(); Check(LiraStoryTheaterArchiveModel.FromXml(xml).ToXml() == xml, "empty roundtrip " + mask);
            int pos = 0; for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) Check(m.Dlcs[pos++] == dlcs[i], "dlc order");
        }
        LiraStoryTheaterArchiveModel model = new LiraStoryTheaterArchiveModel(dlcs, new TheaterArchiveEntry[0]);
        for (int k = 0; k < kinds.Length; k++) {
            IList<string> ids = LiraStoryTheaterArchiveModel.Catalog(kinds[k]); Check(ids.Count == counts[k], "catalog count");
            foreach (string id in ids) {
                LiraStoryTheaterArchiveModel previous = model; model = model.Unlock(kinds[k], id, 0);
                Check(model.Entries.Count == previous.Entries.Count + 1, "unlock");
                Check(!model.Entries[model.Entries.Count - 1].IsRead && !model.Entries[model.Entries.Count - 1].IsFavorite, "defaults");
                for (int flags = 0; flags < 4; flags++) {
                    LiraStoryTheaterArchiveModel marked = model.SetBookmark(kinds[k], id, (flags & 1) != 0, (flags & 2) != 0);
                    TheaterArchiveEntry entry = marked.Entries[marked.Entries.Count - 1];
                    Check(entry.IsRead == ((flags & 1) != 0) && entry.IsFavorite == ((flags & 2) != 0), "bookmark");
                    string snapshot = marked.ToXml(); Check(LiraStoryTheaterArchiveModel.FromXml(snapshot).ToXml() == snapshot, "full xml roundtrip");
                }
                Check(previous.Entries.Count + 1 == model.Entries.Count, "immutable unlock");
            }
        }
        string first = LiraStoryTheaterArchiveModel.Catalog(TheaterArchiveKind.Chapter)[0];
        TheaterArchiveEntry max = new TheaterArchiveEntry(TheaterArchiveKind.Chapter, first, int.MaxValue, true, true);
        LiraStoryTheaterArchiveModel boundary = new LiraStoryTheaterArchiveModel(dlcs, new TheaterArchiveEntry[] { max });
        Check(LiraStoryTheaterArchiveModel.FromXml(boundary.ToXml()).Entries[0].UnlockDay == int.MaxValue, "max day");
        Reject(delegate { new TheaterArchiveEntry(TheaterArchiveKind.Chapter, first, -1, false, false); }, "negative day");
        Reject(delegate { new TheaterArchiveEntry((TheaterArchiveKind)99, first, 0, false, false); }, "invalid kind");
        Reject(delegate { new TheaterArchiveEntry(TheaterArchiveKind.Chapter, null, 0, false, false); }, "null id");
        Reject(delegate { new TheaterArchiveEntry(TheaterArchiveKind.Chapter, "spring", 0, false, false); }, "wrong kind id");
        Reject(delegate { new LiraStoryTheaterArchiveModel(null, new TheaterArchiveEntry[0]); }, "null dlcs");
        Reject(delegate { new LiraStoryTheaterArchiveModel(dlcs, null); }, "null entries");
        Reject(delegate { new LiraStoryTheaterArchiveModel(new string[] { "Anomaly" }, new TheaterArchiveEntry[0]); }, "anomaly");
        Reject(delegate { new LiraStoryTheaterArchiveModel(new string[] { "Royalty", "Royalty" }, new TheaterArchiveEntry[0]); }, "duplicate dlc");
        Reject(delegate { new LiraStoryTheaterArchiveModel(new string[] { null }, new TheaterArchiveEntry[0]); }, "null dlc");
        Reject(delegate { new LiraStoryTheaterArchiveModel(dlcs, new TheaterArchiveEntry[] { null }); }, "null entry");
        Reject(delegate { new LiraStoryTheaterArchiveModel(dlcs, new TheaterArchiveEntry[] { max, max }); }, "duplicate entry");
        Reject(delegate { new LiraStoryTheaterArchiveModel(dlcs, new TheaterArchiveEntry[] { max, new TheaterArchiveEntry(TheaterArchiveKind.Festival, "spring", 0, false, false) }); }, "day order");
        Reject(delegate { boundary.SetBookmark(TheaterArchiveKind.Festival, "spring", true, true); }, "locked bookmark");
        Reject(delegate { model.Unlock(TheaterArchiveKind.Chapter, first, 0); }, "duplicate unlock");
        Reject(delegate { LiraStoryTheaterArchiveModel.FromXml(null); }, "null xml");
        Reject(delegate { LiraStoryTheaterArchiveModel.FromXml(""); }, "empty xml");
        string valid = boundary.ToXml();
        string[] mutations = {
            valid.Replace("version=\"1\"", "version=\"2\""),
            valid.Replace("version=\"1\"", "version=\"1\" extra=\"x\""),
            valid.Replace("name=\"Royalty\"", "name=\"Anomaly\""),
            valid.Replace("name=\"Royalty\"", "name=\"Ideology\""),
            valid.Replace("kind=\"Chapter\"", "kind=\"chapter\""),
            valid.Replace("kind=\"Chapter\"", "kind=\"99\""),
            valid.Replace(first, "unknown"),
            valid.Replace("day=\"2147483647\"", "day=\"-1\""),
            valid.Replace("day=\"2147483647\"", "day=\"2147483648\""),
            valid.Replace("read=\"true\"", "read=\"1\""),
            valid.Replace("favorite=\"true\"", "favorite=\"TRUE\""),
            valid.Replace("<entry ", "<unknown "),
            valid.Replace("<entry ", "<entry extra=\"x\" "),
            valid.Replace("<dlc name=\"Royalty\" />", "<dlc name=\"Royalty\"><x /></dlc>")
        };
        for (int i = 0; i < mutations.Length; i++) { Check(mutations[i] != valid, "mutation applied " + i); BadXml(Rehash(mutations[i]), "rehashed mutation " + i); }
        BadXml(valid.Replace("digest=\"", "digest=\"0"), "digest mismatch");
        BadXml(valid.Replace("<theater ", "<theater extra=\"x\" "), "root attribute");
        BadXml("<!DOCTYPE theater [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + valid, "DTD");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
