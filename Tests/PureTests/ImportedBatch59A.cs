using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests.Imported
{
internal static class BiomeAdaptationTests
{
    public static void Register(Inheritance.PureTests.TestSuiteRunner runner) { runner.Add("imported/Batch59A", delegate { Inheritance.PureTests.PureAssert.AreEqual(0, RunIsolated()); }); }

    private static int checks;
    private static void Check(bool condition, string message)
    { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(string xml)
    {
        bool failed = false;
        try { BiomeAdaptationXmlCodec.Read(xml); }
        catch (FormatException) { failed = true; }
        catch (XmlException) { failed = true; }
        Check(failed, "Invalid XML accepted");
    }
    public static int RunIsolated()
    {
        Stopwatch timer = Stopwatch.StartNew();
        CultureInfo prior = System.Threading.Thread.CurrentThread.CurrentCulture;
        try
        {
            BiomeAdaptationMatrixReport report = BiomeAndGeneAdaptationModel.CreateStandardReport();
            Check(report.Entries.Count == 576, "Matrix size");
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var pairs = new Dictionary<string, int[]>(StringComparer.Ordinal);
            var species = new HashSet<string>(StringComparer.Ordinal);
            var types = new HashSet<string>(StringComparer.Ordinal);
            var biomes = new HashSet<string>(StringComparer.Ordinal);
            foreach (BiomeAdaptationEntry e in report.Entries)
            {
                string pair = e.SpeciesDefName + "/" + e.XenotypeDefName;
                Check(keys.Add(pair + "/" + e.Biome), "Duplicate cell");
                species.Add(e.SpeciesDefName); types.Add(e.XenotypeDefName); biomes.Add(e.Biome);
                int[] counts; if (!pairs.TryGetValue(pair, out counts)) { counts = new int[5]; pairs.Add(pair, counts); }
                counts[0]++; counts[1 + (int)e.Tier]++;
                Check(e.MinComfortTempC < e.MaxComfortTempC && e.FoodEfficiency >= .2m && e.FoodEfficiency <= 2m &&
                    e.WorkSpeedFactor >= .3m && e.WorkSpeedFactor <= 1.2m && e.TravelSpeedFactor >= .3m && e.TravelSpeedFactor <= 1.4m, "Metric bounds");
            }
            Check(species.Count == 6 && types.Count == 16 && biomes.SetEquals(new string[] { "TemperateForest", "BorealTundra", "AridDesert", "TropicalSwamp", "MountainHighland", "PollutedWasteland" }), "Catalog coverage");
            foreach (int[] counts in pairs.Values) Check(counts[0] == 6 && counts[1] < 6 && counts[4] < 6, "Envelope");
            Check(pairs.Count == 96, "Species/type pairs");
            BiomeAdaptationEntry temperate = null, boreal = null, coldType = null, hotType = null, specialist = null;
            foreach (BiomeAdaptationEntry e in report.Entries)
            {
                if (e.SpeciesDefName != "INH_Species_Irontree") continue;
                if (e.XenotypeDefName == "INH_Xeno_Irontree" && e.Biome == "TemperateForest") temperate = e;
                if (e.XenotypeDefName == "INH_Xeno_Irontree" && e.Biome == "BorealTundra") boreal = e;
                if (e.XenotypeDefName == "INH_Xeno_Whitecrown" && e.Biome == "BorealTundra") coldType = e;
                if (e.XenotypeDefName == "INH_Xeno_Forge" && e.Biome == "AridDesert") hotType = e;
                if (e.XenotypeDefName == "INH_Xeno_HeavyArtificer" && e.Biome == "TemperateForest") specialist = e;
            }
            Check(temperate != null && temperate.MinComfortTempC == -10m && temperate.MaxComfortTempC == 38m &&
                temperate.FoodEfficiency == 1m && temperate.WorkSpeedFactor == 1.012m && temperate.Tier == BiomeSurvivalTier.Thriving, "Known baseline");
            Check(coldType != null && boreal != null && coldType.MinComfortTempC == -12m && coldType.WorkSpeedFactor > boreal.WorkSpeedFactor, "Cold adaptation");
            Check(hotType != null && hotType.MaxComfortTempC == 40m, "Heat adaptation");
            Check(specialist != null && specialist.FoodEfficiency < temperate.FoodEfficiency, "Metabolic tradeoff");
            Check(report.StateDigest.Length == 64, "Digest length");
            string xml = BiomeAdaptationXmlCodec.Write(report);
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            BiomeAdaptationMatrixReport reloaded = BiomeAdaptationXmlCodec.Read(xml);
            Check(reloaded.StateDigest == report.StateDigest && BiomeAdaptationXmlCodec.Write(reloaded) == xml, "Round trip and culture independence");
            Reject(xml.Replace("TemperateForest", "TemperateForesu"));
            Reject(xml.Replace("version=\"1\"", "version=\"2\""));
            Reject("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///secret'>]><x>&e;</x>");
            Reject(xml + " ");
            Reject(xml.Replace("digest=\"", "digest=\"0"));
            string changed = xml.Replace("TemperateForest", "TemperateForesu");
            int start = changed.IndexOf("<matrix", StringComparison.Ordinal);
            int end = changed.IndexOf("</matrix>", StringComparison.Ordinal) + "</matrix>".Length;
            string forged;
            using (SHA256 sha = SHA256.Create())
            {
                var hex = new StringBuilder();
                foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(changed.Substring(start, end - start)))) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                forged = changed.Replace(report.StateDigest, hex.ToString());
            }
            Reject(forged);
            timer.Stop();
            Console.WriteLine("Batch 59A: " + checks + " checks passed in " + timer.ElapsedMilliseconds + " ms");
            Check(timer.ElapsedMilliseconds < 500, "Tests exceed 500 ms");
            return 0;
        }
        finally { System.Threading.Thread.CurrentThread.CurrentCulture = prior; }
    }
}

}
