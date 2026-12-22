using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class World24CityAtlasSafetyIndexModelTests
{
    static int passed, failed;
    static readonly string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    static readonly string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static List<Atlas24City> Cities() {
        List<Atlas24City> result = new List<Atlas24City>();
        for (int c = 0; c < 6; c++) for (int t = 1; t <= 4; t++) result.Add(new Atlas24City(cultures[c], t, t == 4, t <= c % 5, t % 2 == 0, "note & <" + c + ":" + t + ">\n"));
        return result;
    }
    static World24CityAtlasSafetyIndexModel Model() { return new World24CityAtlasSafetyIndexModel(Cities(), packs); }
    static string Rehash(XmlDocument doc) {
        XmlElement atlas = (XmlElement)doc.DocumentElement.FirstChild;
        byte[] bytes = Encoding.UTF8.GetBytes(atlas.OuterXml);
        using (SHA256 sha = SHA256.Create()) { StringBuilder b = new StringBuilder(); foreach (byte v in sha.ComputeHash(bytes)) b.Append(v.ToString("x2")); doc.DocumentElement.SetAttribute("digest", b.ToString()); }
        return doc.OuterXml;
    }
    static XmlDocument Document(string xml) { XmlDocument d = new XmlDocument(); d.XmlResolver = null; XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null; using (XmlReader r = XmlReader.Create(new System.IO.StringReader(xml), s)) d.Load(r); return d; }
    public static int Main() {
        World24CityAtlasSafetyIndexModel m = Model();
        Check(m.Cities.Count == 24, "city count");
        for (int c = 0; c < 6; c++) for (int t = 1; t <= 4; t++) {
            Atlas24City city = m.Cities[c * 4 + t - 1];
            Check(city.Id == "INH_City_" + cultures[c] + "_Tier" + t && city.Capital == (t == 4) && city.Besieged == (t <= c % 5) && city.Favorite == (t % 2 == 0), "city fields");
            Check(m.Filter(cultures[c], t, false).Count == 1, "filter city");
            Check(m.Filter(cultures[c], t, true).Count == (t % 2 == 0 ? 1 : 0), "filter favorite");
        }
        Check(m.Filter(null, 0, false).Count == 24 && m.Filter(null, 0, true).Count == 12, "filter all");
        for (int c = 0; c < 6; c++) for (int g = -100; g <= 100; g += 100) for (int tr = 0; tr <= 5; tr++) {
            double expected = Math.Min(1.0, (4 - c % 5) / 4.0 * 0.65 + (g + 100) / 200.0 * 0.25 + Math.Min(tr / 4.0, 1.0) * 0.15);
            Check(Math.Abs(m.SafetyScore(cultures[c], g, tr) - expected) < 1e-12, "score");
        }
        for (int mask = 0; mask < 16; mask++) {
            List<string> selected = new List<string>(); for (int p = 3; p >= 0; p--) if ((mask & (1 << p)) != 0) selected.Add(packs[p]);
            World24CityAtlasSafetyIndexModel x = new World24CityAtlasSafetyIndexModel(Cities(), selected);
            string xml = x.ToXml(); World24CityAtlasSafetyIndexModel y = World24CityAtlasSafetyIndexModel.FromXml(xml);
            Check(y.ToXml() == xml && y.Digest() == x.Digest(), "roundtrip " + mask);
            int index = 0; for (int p = 0; p < 4; p++) if ((mask & (1 << p)) != 0) { Check(y.Dlc[index] == packs[p], "dlc order"); index++; }
            for (int i = 0; i < 24; i++) { Atlas24City a = x.Cities[i], b = y.Cities[i]; Check(a.Id == b.Id && a.Culture == b.Culture && a.Tier == b.Tier && a.Capital == b.Capital && a.Besieged == b.Besieged && a.Favorite == b.Favorite && a.Note == b.Note, "roundtrip fields"); }
        }
        Reject(delegate { new Atlas24City(null, 1, false, false, false, ""); }, "null culture");
        Reject(delegate { new Atlas24City("Anomaly", 1, false, false, false, ""); }, "bad culture");
        Reject(delegate { new Atlas24City("Starmound", 0, false, false, false, ""); }, "tier low");
        Reject(delegate { new Atlas24City("Starmound", 5, false, false, false, ""); }, "tier high");
        Reject(delegate { new Atlas24City("Starmound", 1, false, false, false, null); }, "null note");
        Reject(delegate { new Atlas24City("Starmound", 1, false, false, false, " "); }, "blank note");
        Reject(delegate { new Atlas24City("Starmound", 1, false, false, false, new string('a', 257)); }, "long note");
        Check(new Atlas24City("Starmound", 1, false, false, false, new string('a', 256)).Note.Length == 256, "max note");
        Reject(delegate { new Atlas24City("Starmound", 1, false, false, false, "\u0001"); }, "invalid xml character");
        Reject(delegate { new World24CityAtlasSafetyIndexModel(null, packs); }, "null cities");
        Reject(delegate { new World24CityAtlasSafetyIndexModel(Cities(), null); }, "null packs");
        Reject(delegate { new World24CityAtlasSafetyIndexModel(Cities(), new string[] { "Anomaly" }); }, "anomaly");
        Reject(delegate { new World24CityAtlasSafetyIndexModel(Cities(), new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { List<Atlas24City> a = Cities(); a.RemoveAt(0); new World24CityAtlasSafetyIndexModel(a, packs); }, "missing city");
        Reject(delegate { List<Atlas24City> a = Cities(); a[0] = a[1]; new World24CityAtlasSafetyIndexModel(a, packs); }, "duplicate city");
        Reject(delegate { List<Atlas24City> a = Cities(); a[0] = null; new World24CityAtlasSafetyIndexModel(a, packs); }, "null city");
        Reject(delegate { List<Atlas24City> a = Cities(); a[0] = new Atlas24City("Starmound", 1, true, false, false, ""); new World24CityAtlasSafetyIndexModel(a, packs); }, "duplicate capital");
        Reject(delegate { m.Filter("bad", 0, false); }, "filter culture"); Reject(delegate { m.Filter(null, -1, false); }, "filter low"); Reject(delegate { m.Filter(null, 5, false); }, "filter high");
        Reject(delegate { m.SafetyScore("Starmound", -101, 0); }, "goodwill low"); Reject(delegate { m.SafetyScore("Starmound", 101, 0); }, "goodwill high"); Reject(delegate { m.SafetyScore("Starmound", 0, -1); }, "treaty low");
        string original = m.ToXml();
        Reject(delegate { World24CityAtlasSafetyIndexModel.FromXml(null); }, "null xml");
        Reject(delegate { World24CityAtlasSafetyIndexModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'bad'>]>" + original); }, "dtd");
        Reject(delegate { World24CityAtlasSafetyIndexModel.FromXml(original.Replace("digest=\"", "digest=\"0")); }, "digest");
        for (int mutation = 0; mutation < 10; mutation++) {
            XmlDocument d = Document(original); XmlElement atlas = (XmlElement)d.DocumentElement.FirstChild; XmlElement city = (XmlElement)atlas.SelectSingleNode("city"); XmlElement dlc = (XmlElement)atlas.SelectSingleNode("dlc");
            switch (mutation) {
                case 0: atlas.SetAttribute("version", "2"); break;
                case 1: atlas.SetAttribute("extra", "x"); break;
                case 2: city.SetAttribute("culture", "Anomaly"); break;
                case 3: city.SetAttribute("tier", "5"); break;
                case 4: city.SetAttribute("capital", "invalid"); break;
                case 5: city.SetAttribute("extra", "x"); break;
                case 6: ((XmlElement)city.FirstChild).SetAttribute("extra", "x"); break;
                case 7: city.AppendChild(d.CreateElement("extra")); break;
                case 8: dlc.SetAttribute("name", "Anomaly"); break;
                case 9: atlas.AppendChild(d.CreateElement("extra")); break;
            }
            string changed = Rehash(d); Reject(delegate { World24CityAtlasSafetyIndexModel.FromXml(changed); }, "rehashed mutation " + mutation);
        }
        Console.WriteLine("passed=" + passed + " failed=" + failed); return failed == 0 ? 0 : 1;
    }
}
