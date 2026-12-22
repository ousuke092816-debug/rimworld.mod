using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

public static class CulturalCuisineAndNutritionModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static CulturalCuisineEntry Entry(string culture, double efficiency, double resistance, string dlc) { return new CulturalCuisineEntry(culture, "Dish", "Food", efficiency, resistance, dlc); }
    static string Sign(string xml)
    {
        XmlDocument d = new XmlDocument(); d.XmlResolver = null;
        XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null;
        using (System.IO.StringReader input = new System.IO.StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, s)) d.Load(reader);
        string payload = d.DocumentElement.FirstChild.OuterXml;
        using (SHA256 hash = SHA256.Create()) { byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(payload)); StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2")); d.DocumentElement.SetAttribute("digest", b.ToString()); }
        return d.OuterXml;
    }
    static void Mutation(string xml, string before, string after, string name) { Check(xml.Contains(before), "mutation anchor " + name); string changed = xml.Replace(before, after); Reject(delegate { CulturalCuisineAndNutritionModel.FromXml(Sign(changed)); }, name); }
    public static int Main()
    {
        CulturalCuisineAndNutritionModel model = CulturalCuisineAndNutritionModel.CreateDefault();
        string[] cultures = { "Forge", "Irontree", "Skymark", "Starmound", "Tidering", "Whitecrown" };
        string[] dishes = { "Hearth roast", "Forest grain bowl", "Travel flatbread", "Root stew", "Coastal broth", "Mountain soup" };
        string[] foods = { "Cured meat", "Smoked mushrooms", "Dried grain", "Dried roots", "Salted fish", "Fermented vegetables" };
        string[] dlcs = { "Biotech", "Ideology", "Odyssey", "Royalty", "Odyssey", "Royalty" };
        double[] efficiencies = { 1.0, 1.1, 1.02, 1.05, 0.98, 1.08 };
        double[] resistances = { 0.55, 0.45, 0.60, 0.40, 0.65, 0.50 };
        Check(model.Entries.Count == 6, "count");
        for (int i = 0; i < 6; i++) { CulturalCuisineEntry e = model.Entries[i]; Check(e.Culture == cultures[i] && e.Dish == dishes[i] && e.PreservedFood == foods[i] && e.RequiredDlc == dlcs[i] && e.NutritionEfficiency == efficiencies[i] && e.SpoilageResistance == resistances[i], "default " + i); Check(Math.Abs(e.EffectiveNutrition(10) - 10 * efficiencies[i]) < 1e-10, "nutrition " + i); Check(Math.Abs(e.NutritionAfterDays(10, 0.2, 3) - 10 * efficiencies[i] * Math.Pow(1 - 0.2 * (1 - resistances[i]), 3)) < 1e-10, "decay " + i); }
        string xml = model.ToXml(); CulturalCuisineAndNutritionModel copy = CulturalCuisineAndNutritionModel.FromXml(xml); Check(copy.ToXml() == xml, "complete XML round trip"); Check(copy.Digest() == model.Digest(), "digest round trip");
        Check(Entry("Forge", 0.01, 0, "Royalty").EffectiveNutrition(0) == 0, "minimum"); Check(Entry("Forge", 2, 0.95, "Biotech").EffectiveNutrition(1000000) == 2000000, "maximum"); Check(Entry("Forge", 1, 0, "Ideology").NutritionAfterDays(1, 1, 1) == 0, "total spoilage"); Check(Entry("Forge", 1, 0, "Odyssey").NutritionAfterDays(1, 1, 0) == 1, "zero days"); Check(Entry("Forge", 1, 0, "Odyssey").NutritionAfterDays(1, 0, 1000000) == 1, "maximum days");
        foreach (string c in cultures) foreach (string d in new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" }) Check(Entry(c, 1, 0, d).RequiredDlc == d, "culture and DLC");
        Reject(delegate { Entry("Anomaly", 1, 0, "Royalty"); }, "invalid culture"); Reject(delegate { Entry("Forge", 1, 0, "Anomaly"); }, "Anomaly DLC"); Reject(delegate { Entry("Forge", 1, 0, null); }, "null DLC");
        foreach (double x in new double[] { 0, 2.01, Double.NaN, Double.PositiveInfinity, Double.NegativeInfinity }) { double v = x; Reject(delegate { Entry("Forge", v, 0, "Royalty"); }, "efficiency invalid"); }
        foreach (double x in new double[] { -0.01, 0.951, Double.NaN, Double.PositiveInfinity }) { double v = x; Reject(delegate { Entry("Forge", 1, v, "Royalty"); }, "resistance invalid"); }
        foreach (double x in new double[] { -1, 1000001, Double.NaN, Double.PositiveInfinity }) { double v = x; Reject(delegate { model.Entries[0].EffectiveNutrition(v); }, "ingredients invalid"); Reject(delegate { model.Entries[0].NutritionAfterDays(1, v, 1); }, "rate invalid"); }
        Reject(delegate { model.Entries[0].NutritionAfterDays(1, 0, -1); }, "negative days"); Reject(delegate { model.Entries[0].NutritionAfterDays(1, 0, 1000001); }, "excess days");
        foreach (string x in new string[] { null, "", " ", " a", "a ", "\u0001" }) { string v = x; Reject(delegate { new CulturalCuisineEntry("Forge", v, "Food", 1, 0, "Royalty"); }, "dish invalid"); Reject(delegate { new CulturalCuisineEntry("Forge", "Dish", v, 1, 0, "Royalty"); }, "food invalid"); }
        Reject(delegate { new CulturalCuisineAndNutritionModel(null); }, "null list"); Reject(delegate { new CulturalCuisineAndNutritionModel(new CulturalCuisineEntry[0]); }, "empty list"); Reject(delegate { new CulturalCuisineAndNutritionModel(new CulturalCuisineEntry[] { null }); }, "null entry"); Reject(delegate { new CulturalCuisineAndNutritionModel(new CulturalCuisineEntry[] { model.Entries[0], model.Entries[0] }); }, "duplicate"); Reject(delegate { ((IList<CulturalCuisineEntry>)model.Entries).Add(model.Entries[0]); }, "read only");
        Reject(delegate { CulturalCuisineAndNutritionModel.FromXml(null); }, "null xml"); Reject(delegate { CulturalCuisineAndNutritionModel.FromXml(" "); }, "empty xml"); Reject(delegate { CulturalCuisineAndNutritionModel.FromXml(xml.Replace("Hearth roast", "Changed")); }, "digest mismatch"); Reject(delegate { CulturalCuisineAndNutritionModel.FromXml("<!DOCTYPE CuisineSnapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD");
        Mutation(xml, "version=\"1\"", "version=\"2\"", "version"); Mutation(xml, "version=\"1\"", "version=\"1\" extra=\"x\"", "extra payload attribute"); Mutation(xml, "culture=\"Forge\"", "culture=\"Unknown\"", "culture"); Mutation(xml, "culture=\"Forge\"", "culture=\"Irontree\"", "duplicate culture"); Mutation(xml, "dlc=\"Biotech\"", "dlc=\"Anomaly\"", "Anomaly XML"); Mutation(xml, "dish=\"Hearth roast\"", "dish=\"\"", "empty dish"); Mutation(xml, "preservedFood=\"Cured meat\"", "preservedFood=\"\"", "empty food"); Mutation(xml, "nutritionEfficiency=\"1\"", "nutritionEfficiency=\"3\"", "efficiency XML"); Mutation(xml, "spoilageResistance=\"0.55\"", "spoilageResistance=\"1\"", "resistance XML"); Mutation(xml, "<Entry culture=\"Forge\"", "<Bad culture=\"Forge\"", "element name"); Mutation(xml, "dish=\"Hearth roast\"", "other=\"Hearth roast\"", "missing attribute"); Mutation(xml, "dish=\"Hearth roast\"", "dish=\"Hearth roast\" extra=\"x\"", "extra entry attribute"); Mutation(xml, "<Cuisine version=\"1\">", "<Cuisine version=\"1\"><Bad />", "extra element");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}

