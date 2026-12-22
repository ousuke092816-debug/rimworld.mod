using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class TechAnd60ItemMasterworkTrackerModelTests
{
    static int passed, failed;
    static readonly string[] cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
    static readonly string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (ArgumentException) { Check(true, name); } catch (FormatException) { Check(true, name); } catch (XmlException) { Check(true, name); } }
    static List<TechAnd60ItemMasterworkEntry> Catalogue(bool collected)
    {
        List<TechAnd60ItemMasterworkEntry> list = new List<TechAnd60ItemMasterworkEntry>();
        foreach (string c in cultures) { list.Add(new TechAnd60ItemMasterworkEntry(c + "-tech", c, "tech", collected)); for (int i = 0; i < 10; i++) list.Add(new TechAnd60ItemMasterworkEntry(c + "-item" + i, c, "item", collected)); list.Add(new TechAnd60ItemMasterworkEntry(c + "-master", c, "masterwork", collected)); }
        return list;
    }
    static string Rehash(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement; root.RemoveAttribute("sha256");
        string raw = doc.OuterXml; byte[] bytes;
        using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
        StringBuilder hash = new StringBuilder(); foreach (byte b in bytes) hash.Append(b.ToString("x2"));
        root.SetAttribute("sha256", hash.ToString()); return doc.OuterXml;
    }
    static XmlDocument Parse(string xml)
    {
        XmlDocument d = new XmlDocument(); d.XmlResolver = null;
        XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null;
        using (XmlReader r = XmlReader.Create(new StringReader(xml), s)) d.Load(r); return d;
    }
    public static int Main()
    {
        for (int mask = 0; mask < 16; mask++) {
            List<string> selected = new List<string>(); for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) selected.Add(dlcs[j]);
            TechAnd60ItemMasterworkTrackerModel m = new TechAnd60ItemMasterworkTrackerModel(Catalogue(false), selected);
            Check(m.Entries.Count == 72 && m.Dlcs.Count == selected.Count && m.CollectedCount == 0 && m.CollectionRatio == 0 && m.ItemCollectionRatio == 0, "empty mask " + mask);
            string xml = m.ToXml(); TechAnd60ItemMasterworkTrackerModel r = TechAnd60ItemMasterworkTrackerModel.FromXml(xml);
            Check(r.ToXml() == xml && r.Digest == m.Digest, "roundtrip mask " + mask);
            for (int i = 0; i < m.Entries.Count; i++) { TechAnd60ItemMasterworkEntry a = m.Entries[i], b = r.Entries[i]; Check(a.Id == b.Id && a.Culture == b.Culture && a.Kind == b.Kind && a.Collected == b.Collected, "entry roundtrip"); }
            for (int i = 0; i < m.Dlcs.Count; i++) Check(m.Dlcs[i] == r.Dlcs[i], "dlc roundtrip");
        }
        TechAnd60ItemMasterworkTrackerModel full = new TechAnd60ItemMasterworkTrackerModel(Catalogue(true), dlcs);
        Check(full.CollectedCount == 72 && full.CollectionRatio == 1 && full.ItemCollectionRatio == 1, "full");
        foreach (string c in cultures) { TechAnd60ItemMasterworkProgress p = full.GetProgress(c); Check(p.Culture == c && p.TechCount == 1 && p.ItemCount == 10 && p.MasterworkCount == 1 && p.ItemRatio == 1 && p.OverallRatio == 1, "full progress " + c); }
        TechAnd60ItemMasterworkTrackerModel changed = full.WithCollected("forge-item0", false);
        Check(full.CollectedCount == 72 && changed.CollectedCount == 71 && changed.GetProgress("forge").ItemCount == 9 && changed.ItemCollectionRatio == 59.0 / 60.0, "immutable update");
        Check(changed.WithCollected("forge-item0", false).ToXml() == changed.ToXml(), "idempotence");
        Check(changed.WithCollected("forge-item0", true).ToXml() == full.ToXml(), "restore");
        Reject(delegate { full.WithCollected("missing", true); }, "unknown id");
        Reject(delegate { full.GetProgress("Anomaly"); }, "unknown culture");
        Reject(delegate { new TechAnd60ItemMasterworkEntry(null, "forge", "item", false); }, "null id");
        Reject(delegate { new TechAnd60ItemMasterworkEntry(" x", "forge", "item", false); }, "trim id");
        Reject(delegate { new TechAnd60ItemMasterworkEntry("x", "Forge", "item", false); }, "culture case");
        Reject(delegate { new TechAnd60ItemMasterworkEntry("x", "forge", "invalid", false); }, "kind");
        Reject(delegate { new TechAnd60ItemMasterworkTrackerModel(null, dlcs); }, "null catalogue");
        Reject(delegate { new TechAnd60ItemMasterworkTrackerModel(Catalogue(false), null); }, "null dlcs");
        Reject(delegate { new TechAnd60ItemMasterworkTrackerModel(Catalogue(false), new string[] { "Anomaly" }); }, "anomaly");
        Reject(delegate { new TechAnd60ItemMasterworkTrackerModel(Catalogue(false), new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { List<TechAnd60ItemMasterworkEntry> x = Catalogue(false); x.RemoveAt(0); new TechAnd60ItemMasterworkTrackerModel(x, dlcs); }, "missing entry");
        Reject(delegate { List<TechAnd60ItemMasterworkEntry> x = Catalogue(false); x.Add(x[0]); new TechAnd60ItemMasterworkTrackerModel(x, dlcs); }, "duplicate entry");
        Reject(delegate { List<TechAnd60ItemMasterworkEntry> x = Catalogue(false); x.Add(null); new TechAnd60ItemMasterworkTrackerModel(x, dlcs); }, "null entry");
        string valid = full.ToXml();
        Reject(delegate { TechAnd60ItemMasterworkTrackerModel.FromXml(null); }, "null xml");
        Reject(delegate { TechAnd60ItemMasterworkTrackerModel.FromXml("<!DOCTYPE tracker [<!ENTITY x 'a'>]>" + valid); }, "DTD");
        Reject(delegate { TechAnd60ItemMasterworkTrackerModel.FromXml(valid.Replace("collected=\"true\"", "collected=\"false\"")); }, "digest mismatch");
        for (int mutation = 0; mutation < 12; mutation++) {
            XmlDocument d = Parse(valid); XmlElement root = d.DocumentElement; XmlElement entry = (XmlElement)root.SelectSingleNode("entries/entry"); XmlElement dlc = (XmlElement)root.SelectSingleNode("dlcs/dlc");
            switch (mutation) {
                case 0: root.SetAttribute("version", "2"); break;
                case 1: root.SetAttribute("extra", "x"); break;
                case 2: entry.SetAttribute("kind", "unknown"); break;
                case 3: entry.SetAttribute("culture", "Anomaly"); break;
                case 4: entry.SetAttribute("collected", "1"); break;
                case 5: entry.RemoveAttribute("id"); break;
                case 6: entry.SetAttribute("extra", "x"); break;
                case 7: entry.AppendChild(d.CreateElement("unexpected")); break;
                case 8: dlc.SetAttribute("name", "Anomaly"); break;
                case 9: dlc.AppendChild(d.CreateElement("unexpected")); break;
                case 10: root.AppendChild(d.CreateElement("unexpected")); break;
                default: entry.ParentNode.RemoveChild(entry); break;
            }
            string bad = Rehash(d); int n = mutation;
            Reject(delegate { TechAnd60ItemMasterworkTrackerModel.FromXml(bad); }, "rehash mutation " + n);
        }
        Console.WriteLine(passed + " passed / " + failed + " failed"); return failed == 0 ? 0 : 1;
    }
}
