using System;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using Inheritance.Core;

public static class SeasonalWeatherPhenomenaCatalogModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static string Redigest(string xml)
    {
        int start = xml.IndexOf("<catalog", StringComparison.Ordinal);
        int end = xml.IndexOf("</catalog>", StringComparison.Ordinal) + 10;
        string payload = xml.Substring(start, end - start);
        byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder hex = new StringBuilder(); foreach (byte b in hash) hex.Append(b.ToString("x2"));
        return "<snapshot digest=\"" + hex + "\">" + payload + "</snapshot>";
    }
    public static int Main()
    {
        string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        string[] seasons = { "Spring", "Summer", "Autumn", "Winter" };
        string[] phenomena = { "Rain", "Snow", "Fog", "Heatwave", "Storm" };
        string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        int[] moods = { 1, -3, -1, -4, -5 }, moves = { 95, 80, 90, 85, 75 }, crops = { 110, 70, 95, 75, 80 };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selected = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) selected.Add(packs[i]);
            SeasonalWeatherPhenomenaCatalogModel model = SeasonalWeatherPhenomenaCatalogModel.CreateDefault(selected);
            string xml = model.ToXml(); SeasonalWeatherPhenomenaCatalogModel restored = SeasonalWeatherPhenomenaCatalogModel.FromXml(xml);
            Check(restored.ToXml() == xml && restored.Digest == model.Digest, "round trip " + mask);
            Check(restored.Dlc.Count == selected.Count && restored.Entries.Count == 120, "counts " + mask);
            for (int c = 0; c < 6; c++) for (int s = 0; s < 4; s++) for (int p = 0; p < 5; p++)
            {
                SeasonalWeatherPhenomenon e = restored.Get(cultures[c], seasons[s], phenomena[p]);
                int a = (c + p) % 3 - 1, b = (s + p) % 3 - 1;
                Check(e.Culture == cultures[c] && e.Season == seasons[s] && e.Phenomenon == phenomena[p] && e.Mood == moods[p] + a + b && e.MovementPercent == moves[p] + 2 * a && e.CropPercent == crops[p] + 3 * b, "entry " + c + s + p);
            }
        }
        SeasonalWeatherPhenomenaCatalogModel baseline = SeasonalWeatherPhenomenaCatalogModel.CreateDefault(packs);
        string valid = baseline.ToXml();
        foreach (int mood in new int[] { -20, 20 }) foreach (int movement in new int[] { 25, 150 }) foreach (int crop in new int[] { 0, 150 }) { SeasonalWeatherPhenomenon e = new SeasonalWeatherPhenomenon("Forge", "Winter", "Snow", mood, movement, crop); Check(e.Mood == mood && e.MovementPercent == movement && e.CropPercent == crop, "bounds"); }
        foreach (int v in new int[] { -21, 21 }) { int x = v; Reject(delegate { new SeasonalWeatherPhenomenon("Forge", "Winter", "Snow", x, 25, 0); }, "mood"); }
        foreach (int v in new int[] { 24, 151 }) { int x = v; Reject(delegate { new SeasonalWeatherPhenomenon("Forge", "Winter", "Snow", 0, x, 0); }, "movement"); }
        foreach (int v in new int[] { -1, 151 }) { int x = v; Reject(delegate { new SeasonalWeatherPhenomenon("Forge", "Winter", "Snow", 0, 25, x); }, "crops"); }
        Reject(delegate { SeasonalWeatherPhenomenaCatalogModel.CreateDefault(new string[] { "Anomaly" }); }, "Anomaly");
        Reject(delegate { SeasonalWeatherPhenomenaCatalogModel.CreateDefault(new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { SeasonalWeatherPhenomenaCatalogModel.CreateDefault(null); }, "null dlc");
        Reject(delegate { new SeasonalWeatherPhenomenaCatalogModel(null, packs); }, "null entries");
        Reject(delegate { new SeasonalWeatherPhenomenaCatalogModel(new SeasonalWeatherPhenomenon[0], packs); }, "missing entries");
        List<SeasonalWeatherPhenomenon> duplicates = new List<SeasonalWeatherPhenomenon>(baseline.Entries); duplicates.Add(duplicates[0]);
        Reject(delegate { new SeasonalWeatherPhenomenaCatalogModel(duplicates, packs); }, "duplicate entries");
        duplicates[0] = null; Reject(delegate { new SeasonalWeatherPhenomenaCatalogModel(duplicates, packs); }, "null entry");
        Reject(delegate { baseline.Get(null, "Spring", "Rain"); }, "null culture");
        Reject(delegate { baseline.Get("Forge", "spring", "Rain"); }, "invalid season");
        Reject(delegate { baseline.Get("Forge", "Spring", "Anomaly"); }, "invalid phenomenon");
        Reject(delegate { SeasonalWeatherPhenomenaCatalogModel.FromXml(null); }, "null xml");
        Reject(delegate { SeasonalWeatherPhenomenaCatalogModel.FromXml(""); }, "empty xml");
        Reject(delegate { SeasonalWeatherPhenomenaCatalogModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + valid); }, "DTD");
        Reject(delegate { SeasonalWeatherPhenomenaCatalogModel.FromXml(valid.Replace("digest=\"", "digest=\"0")); }, "digest");
        string[] changes = { valid.Replace("version=\"1\"", "version=\"2\""), valid.Replace("version=\"1\"", "version=\"1\" extra=\"x\""), valid.Replace("name=\"Biotech\"", "name=\"Anomaly\""), valid.Replace("<dlc name=\"Biotech\" />", "<unknown />"), valid.Replace("culture=\"Starmound\"", "culture=\"Invalid\""), valid.Replace("season=\"Spring\"", "season=\"Invalid\""), valid.Replace("phenomenon=\"Rain\"", "phenomenon=\"Invalid\""), valid.Replace("mood=\"-1\"", "mood=\"21\""), valid.Replace("movement=\"93\"", "movement=\"24\""), valid.Replace("crops=\"107\"", "crops=\"151\""), valid.Replace("<entry ", "<entry extra=\"x\" "), valid.Replace("<entry ", "<unknown ") };
        for (int i = 0; i < changes.Length; i++) { string mutated = changes[i]; Check(mutated != valid, "mutation applied " + i); Reject(delegate { SeasonalWeatherPhenomenaCatalogModel.FromXml(Redigest(mutated)); }, "rehashed mutation " + i); }
        Console.WriteLine("passed=" + passed + " failed=" + failed); return failed == 0 ? 0 : 1;
    }
}
