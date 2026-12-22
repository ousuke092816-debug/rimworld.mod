using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class SixCultureCulturalHeritageMuseumModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static SixCultureCulturalHeritageMuseumModel Model(int s, int h, int l, string[] dlcs)
    {
        List<MuseumCollectionItem> items = new List<MuseumCollectionItem>();
        for (int i = 1; i <= s; i++) items.Add(new MuseumCollectionItem(MuseumCollectionKind.Specialty, i));
        for (int i = 1; i <= h; i++) items.Add(new MuseumCollectionItem(MuseumCollectionKind.Heirloom, i));
        for (int i = 1; i <= l; i++) items.Add(new MuseumCollectionItem(MuseumCollectionKind.Landmark, i));
        return new SixCultureCulturalHeritageMuseumModel(items, dlcs);
    }
    static string Hash(string payload)
    {
        using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload)); StringBuilder b = new StringBuilder(); foreach (byte v in bytes) b.Append(v.ToString("x2")); return b.ToString(); }
    }
    static string Signed(string payload) { return payload.Replace("version=\"1\"", "version=\"1\" sha256=\"" + Hash(payload) + "\""); }
    public static int Main()
    {
        string[] none = new string[0];
        string[] all = new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int kind = 0; kind < 3; kind++)
        {
            int max = kind == 0 ? 60 : kind == 1 ? 18 : 24;
            for (int id = 1; id <= max; id++) { MuseumCollectionItem item = new MuseumCollectionItem((MuseumCollectionKind)kind, id); Check(item.Id == id && (int)item.Kind == kind, "valid item"); }
            int k = kind; int m = max;
            Reject(delegate { new MuseumCollectionItem((MuseumCollectionKind)k, 0); }, "id zero");
            Reject(delegate { new MuseumCollectionItem((MuseumCollectionKind)k, m + 1); }, "id above max");
            Reject(delegate { new MuseumCollectionItem((MuseumCollectionKind)k, -1); }, "negative id");
        }
        Reject(delegate { new MuseumCollectionItem((MuseumCollectionKind)3, 1); }, "unknown kind");
        Reject(delegate { Model(0, 0, 0, new string[] { "Anomaly" }); }, "excluded dlc");
        Reject(delegate { Model(0, 0, 0, new string[] { "royalty" }); }, "case sensitive dlc");
        Reject(delegate { Model(0, 0, 0, new string[] { null }); }, "null dlc");
        Reject(delegate { Model(0, 0, 0, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { new SixCultureCulturalHeritageMuseumModel(null, none); }, "null items");
        Reject(delegate { new SixCultureCulturalHeritageMuseumModel(new MuseumCollectionItem[0], null); }, "null dlcs");
        Reject(delegate { new SixCultureCulturalHeritageMuseumModel(new MuseumCollectionItem[] { null }, none); }, "null item");
        Reject(delegate { MuseumCollectionItem x = new MuseumCollectionItem(MuseumCollectionKind.Specialty, 1); new SixCultureCulturalHeritageMuseumModel(new MuseumCollectionItem[] { x, x }, none); }, "duplicate item");
        int[] sizes = { 0, 24, 25, 59, 60 };
        int[] tiers = { 0, 0, 1, 1, 2 };
        for (int i = 0; i < sizes.Length; i++) { SixCultureCulturalHeritageMuseumModel m = Model(sizes[i], 0, 0, none); Check(m.PrestigeScore == sizes[i] && m.PrestigeTier == tiers[i], "tier boundary"); }
        Check(Model(60, 18, 2, none).PrestigeScore == 100 && Model(60, 18, 2, none).PrestigeTier == 3, "tier 3");
        Check(Model(60, 18, 1, none).PrestigeTier == 2, "below tier 3");
        SixCultureCulturalHeritageMuseumModel full = Model(60, 18, 24, all);
        Check(full.PrestigeScore == 150 && full.PrestigeTier == 4 && full.TourismAttraction == 220, "full collection");
        Check(full.SpecialtyCount == 60 && full.HeirloomCount == 18 && full.LandmarkCount == 24, "counts");
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selected = new List<string>(); for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) selected.Add(all[j]);
            SixCultureCulturalHeritageMuseumModel m = Model(60, 18, 24, selected.ToArray()); string xml = m.ToXml(); SixCultureCulturalHeritageMuseumModel copy = SixCultureCulturalHeritageMuseumModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest == m.Digest, "round trip xml");
            Check(copy.Items.Count == 102 && copy.Dlcs.Count == selected.Count && copy.TourismAttraction == 220, "round trip fields");
            for (int j = 0; j < m.Items.Count; j++) Check(copy.Items[j].Kind == m.Items[j].Kind && copy.Items[j].Id == m.Items[j].Id, "round trip item");
            for (int j = 0; j < m.Dlcs.Count; j++) Check(copy.Dlcs[j] == m.Dlcs[j], "round trip dlc");
        }
        string valid = Model(1, 0, 0, none).ToXml();
        Reject(delegate { SixCultureCulturalHeritageMuseumModel.FromXml(valid.Replace("id=\"1\"", "id=\"2\"")); }, "tampered digest");
        Reject(delegate { SixCultureCulturalHeritageMuseumModel.FromXml(Signed("<Museum version=\"1\"><Item kind=\"Specialty\" id=\"61\" /></Museum>")); }, "rehashed invalid id");
        Reject(delegate { SixCultureCulturalHeritageMuseumModel.FromXml(Signed("<Museum version=\"1\"><Dlc name=\"Anomaly\" /></Museum>")); }, "rehashed excluded dlc");
        Reject(delegate { SixCultureCulturalHeritageMuseumModel.FromXml("<!DOCTYPE Museum [<!ENTITY x 'a'>]>" + valid); }, "DTD");
        Reject(delegate { SixCultureCulturalHeritageMuseumModel.FromXml(null); }, "null xml");
        Reject(delegate { SixCultureCulturalHeritageMuseumModel.FromXml(""); }, "empty xml");
        Reject(delegate { SixCultureCulturalHeritageMuseumModel.FromXml(valid.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { SixCultureCulturalHeritageMuseumModel.FromXml(valid.Replace("id=\"1\"", "id=\"01\"")); }, "noncanonical id");
        Reject(delegate { SixCultureCulturalHeritageMuseumModel.FromXml(valid.Replace("Specialty", "Unknown")); }, "unknown xml kind");
        string altered = Signed("<Museum version=\"1\"><Item kind=\"Specialty\" id=\"2\" /></Museum>");
        Check(SixCultureCulturalHeritageMuseumModel.FromXml(altered).Items[0].Id == 2, "valid recomputed digest accepted");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
