using System;
using System.Collections.Generic;
using Inheritance.World;

internal static class SeasonalMigrationAndPilgrimageFlowModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static void Check(bool condition, string name)
    {
        if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (T) { Check(true, name); }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + name + " got " + e.GetType().Name); }
    }
    private static PilgrimageSeasonFlow Flow(string culture, int tier, int season, int value)
    {
        return new PilgrimageSeasonFlow(culture, tier, season, value, value + 1, value + 2, value + 3);
    }
    private static List<PilgrimageSeasonFlow> MakeFlows()
    {
        List<PilgrimageSeasonFlow> result = new List<PilgrimageSeasonFlow>();
        for (int c = 0; c < Cultures.Length; c++)
            for (int t = 1; t <= 4; t++)
                for (int s = 0; s < 4; s++) result.Add(Flow(Cultures[c], t, s, c * 100 + t * 10 + s));
        return result;
    }
    private static void Run()
    {
        List<PilgrimageSeasonFlow> input = MakeFlows();
        input.Reverse();
        List<string> packs = new List<string>(Packs); packs.Reverse();
        SeasonalMigrationAndPilgrimageFlowModel model = new SeasonalMigrationAndPilgrimageFlowModel(input, packs);
        Check(model.Entries.Count == 96, "entry count");
        Check(model.Dlc.Count == 4, "pack count");
        for (int i = 0; i < 4; i++) Check(model.Dlc[i] == Packs[i], "pack order " + i);
        for (int c = 0; c < 6; c++) for (int t = 1; t <= 4; t++) for (int s = 0; s < 4; s++)
        {
            PilgrimageSeasonFlow f = model.GetFlow(Cultures[c], t, s);
            int v = c * 100 + t * 10 + s;
            Check(f.Culture == Cultures[c] && f.LandmarkTier == t && f.Season == s && f.Caravans == v && f.Pilgrims == v + 1 && f.Offerings == v + 2 && f.ExchangePoints == v + 3, "flow " + c + ":" + t + ":" + s);
            Check(Object.ReferenceEquals(f, model.Entries[c * 16 + (t - 1) * 4 + s]), "entry order " + c + ":" + t + ":" + s);
        }
        input.Clear(); packs.Clear();
        Check(model.Entries.Count == 96 && model.Dlc.Count == 4, "defensive copies");
        Throws<NotSupportedException>(delegate { ((IList<PilgrimageSeasonFlow>)model.Entries).Clear(); }, "entries read only");
        Throws<NotSupportedException>(delegate { ((IList<string>)model.Dlc).Clear(); }, "packs read only");
        Throws<ArgumentNullException>(delegate { new PilgrimageSeasonFlow(null, 1, 0, 0, 0, 0, 0); }, "null culture");
        Throws<ArgumentException>(delegate { new PilgrimageSeasonFlow("starmound", 1, 0, 0, 0, 0, 0); }, "culture case");
        Throws<ArgumentOutOfRangeException>(delegate { Flow("Forge", 0, 0, 0); }, "tier low");
        Throws<ArgumentOutOfRangeException>(delegate { Flow("Forge", 5, 0, 0); }, "tier high");
        Throws<ArgumentOutOfRangeException>(delegate { Flow("Forge", 1, -1, 0); }, "season low");
        Throws<ArgumentOutOfRangeException>(delegate { Flow("Forge", 1, 4, 0); }, "season high");
        for (int field = 0; field < 4; field++)
        {
            int index = field;
            Throws<ArgumentOutOfRangeException>(delegate { int[] a = { 0, 0, 0, 0 }; a[index] = -1; new PilgrimageSeasonFlow("Forge", 1, 0, a[0], a[1], a[2], a[3]); }, "negative " + field);
            Throws<ArgumentOutOfRangeException>(delegate { int[] a = { 0, 0, 0, 0 }; a[index] = 1000001; new PilgrimageSeasonFlow("Forge", 1, 0, a[0], a[1], a[2], a[3]); }, "too large " + field);
        }
        PilgrimageSeasonFlow edge = new PilgrimageSeasonFlow("Forge", 4, 3, 0, 1000000, 0, 1000000);
        Check(edge.Pilgrims == 1000000 && edge.ExchangePoints == 1000000 && edge.Caravans == 0, "value bounds");
        Throws<ArgumentNullException>(delegate { new SeasonalMigrationAndPilgrimageFlowModel(null, Packs); }, "null entries");
        Throws<ArgumentNullException>(delegate { new SeasonalMigrationAndPilgrimageFlowModel(MakeFlows(), null); }, "null packs");
        Throws<ArgumentException>(delegate { List<PilgrimageSeasonFlow> x = MakeFlows(); x[0] = null; new SeasonalMigrationAndPilgrimageFlowModel(x, Packs); }, "null entry");
        Throws<ArgumentException>(delegate { List<PilgrimageSeasonFlow> x = MakeFlows(); x[0] = x[1]; new SeasonalMigrationAndPilgrimageFlowModel(x, Packs); }, "duplicate entry");
        Throws<ArgumentException>(delegate { List<PilgrimageSeasonFlow> x = MakeFlows(); x.RemoveAt(0); new SeasonalMigrationAndPilgrimageFlowModel(x, Packs); }, "missing entry");
        Throws<ArgumentException>(delegate { new SeasonalMigrationAndPilgrimageFlowModel(MakeFlows(), new string[] { "Royalty", "Royalty" }); }, "duplicate pack");
        Throws<ArgumentException>(delegate { new SeasonalMigrationAndPilgrimageFlowModel(MakeFlows(), new string[] { null }); }, "null pack");
        Throws<ArgumentException>(delegate { new SeasonalMigrationAndPilgrimageFlowModel(MakeFlows(), new string[] { "Anomaly" }); }, "excluded pack");
        Throws<ArgumentException>(delegate { new SeasonalMigrationAndPilgrimageFlowModel(MakeFlows(), new string[] { "royalty" }); }, "pack case");
        Check(new SeasonalMigrationAndPilgrimageFlowModel(MakeFlows(), new string[0]).Dlc.Count == 0, "empty packs");
        Throws<ArgumentNullException>(delegate { model.GetFlow(null, 1, 0); }, "lookup null");
        Throws<ArgumentException>(delegate { model.GetFlow("unknown", 1, 0); }, "lookup culture");
        Throws<ArgumentOutOfRangeException>(delegate { model.GetFlow("Forge", 0, 0); }, "lookup tier");
        Throws<ArgumentOutOfRangeException>(delegate { model.GetFlow("Forge", 1, 4); }, "lookup season");
        string xml = model.ToXml(); string digest = model.Digest();
        Check(digest.Length == 64, "digest length");
        Check(xml.Contains("digest=\"" + digest + "\""), "embedded digest");
        SeasonalMigrationAndPilgrimageFlowModel restored = SeasonalMigrationAndPilgrimageFlowModel.FromXml(xml);
        Check(restored.ToXml() == xml && restored.Digest() == digest, "round trip");
        Check(new SeasonalMigrationAndPilgrimageFlowModel(MakeFlows(), Packs).ToXml() == xml, "canonical ordering");
        Throws<ArgumentNullException>(delegate { SeasonalMigrationAndPilgrimageFlowModel.FromXml(null); }, "xml null");
        Throws<ArgumentException>(delegate { SeasonalMigrationAndPilgrimageFlowModel.FromXml("  "); }, "xml empty");
        Throws<FormatException>(delegate { SeasonalMigrationAndPilgrimageFlowModel.FromXml(xml.Replace("version=\"1\"", "version=\"2\"")); }, "xml version");
        Throws<FormatException>(delegate { SeasonalMigrationAndPilgrimageFlowModel.FromXml(xml.Replace("digest=\"", "digest=\"0")); }, "xml digest");
        Throws<FormatException>(delegate { SeasonalMigrationAndPilgrimageFlowModel.FromXml(xml.Replace("<snapshot ", "<snapshot extra=\"x\" ")); }, "xml extra attribute");
        Throws<FormatException>(delegate { SeasonalMigrationAndPilgrimageFlowModel.FromXml(xml.Replace("<pilgrimage ", "<wrong ").Replace("</pilgrimage>", "</wrong>")); }, "xml payload name");
        Throws<FormatException>(delegate { SeasonalMigrationAndPilgrimageFlowModel.FromXml(xml.Replace("caravans=\"10\"", "caravans=\"11\"")); }, "xml altered value");
        Throws<System.Xml.XmlException>(delegate { SeasonalMigrationAndPilgrimageFlowModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml); }, "xml dtd");
    }
    private static int Main()
    {
        try { Run(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Passed: " + passed + "; Failed: " + failed);
        return failed == 0 && passed >= 40 ? 0 : 1;
    }
}
