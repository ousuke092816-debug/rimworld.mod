using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class BiomeAndGeneAdaptationTests
    {
        private static readonly string[] Biomes = { "TemperateForest", "BorealTundra", "AridDesert", "TropicalSwamp", "MountainHighland", "PollutedWasteland" };
        private static BiomeAdaptationMatrixReport report;
        private static string xml;
        private static Dictionary<string, BiomeAdaptationEntry> cells;
        private static GeneLibraryEngine engine;
        private static long ticks;

        private static string Key(string species, string type, string biome)
        { return species + "/" + type + "/" + biome; }

        private static void Initialize()
        {
            if (report != null) return;
            report = BiomeAndGeneAdaptationModel.CreateStandardReport();
            engine = InheritanceGeneExpansion300.CreateEngine300();
            xml = BiomeAdaptationXmlCodec.Write(report);
            cells = new Dictionary<string, BiomeAdaptationEntry>(StringComparer.Ordinal);
            foreach (BiomeAdaptationEntry e in report.Entries) cells.Add(Key(e.SpeciesDefName, e.XenotypeDefName, e.Biome), e);
        }

        private static void Add(TestSuiteRunner runner, string name, Action action)
        {
            runner.Add("Biome adaptation " + name, delegate {
                long start = Stopwatch.GetTimestamp();
                try { Initialize(); action(); }
                finally { ticks += Stopwatch.GetTimestamp() - start; }
            });
        }

        public static void Register(TestSuiteRunner runner)
        {
            foreach (SpeciesProfileDefinition species in InheritanceSixSpeciesCatalog.CreateStandardSix())
            foreach (string biome in Biomes)
            {
                SpeciesProfileDefinition s = species; string b = biome;
                Add(runner, "species biome " + s.DefName + " " + b, delegate { SpeciesBiome(s, b); });
            }
            foreach (XenotypeTemplateDefinition type in InheritanceGeneExpansion300.CreateStandardSixteenXenotypes())
            foreach (string biome in Biomes)
            {
                XenotypeTemplateDefinition x = type; string b = biome;
                Add(runner, "xenotype biome " + x.DefName + " " + b, delegate { XenotypeBiome(x, b); });
            }
            foreach (SpeciesProfileDefinition species in InheritanceSixSpeciesCatalog.CreateStandardSix())
            foreach (XenotypeTemplateDefinition type in InheritanceGeneExpansion300.CreateStandardSixteenXenotypes())
            {
                SpeciesProfileDefinition s = species; XenotypeTemplateDefinition x = type;
                Add(runner, "balance and metabolism " + s.DefName + " " + x.DefName, delegate { Pair(s, x); });
            }
            Add(runner, "matrix dimensions and uniqueness", Dimensions);
            Add(runner, "known climate and tradeoff examples", Examples);
            Add(runner, "metabolism correlation", Correlation);
            Add(runner, "deterministic digest and independent SHA256", Determinism);
            Add(runner, "canonical XML round trip", RoundTrip);
            foreach (string culture in new string[] { "fr-FR", "tr-TR", "ja-JP" })
            {
                string c = culture;
                Add(runner, "culture independent " + c, delegate { CultureRoundTrip(c); });
            }
            Add(runner, "null read", delegate { PureAssert.Throws<ArgumentNullException>(delegate { BiomeAdaptationXmlCodec.Read(null); }); });
            Add(runner, "null write", delegate { PureAssert.Throws<ArgumentNullException>(delegate { BiomeAdaptationXmlCodec.Write(null); }); });
            for (int i = 0; i < 26; i++)
            {
                int variant = i;
                Add(runner, "reject XML tamper " + i, delegate { Reject(Tamper(variant)); });
            }
            runner.Add("Biome adaptation execution time", delegate {
                Console.WriteLine("Biome adaptation test actions: {0:F1} ms", ticks * 1000.0 / Stopwatch.Frequency);
            });
        }

        private static void Bounds(BiomeAdaptationEntry e)
        {
            PureAssert.IsTrue(e.MinComfortTempC < e.MaxComfortTempC);
            PureAssert.IsTrue(e.FoodEfficiency >= .2m && e.FoodEfficiency <= 2m);
            PureAssert.IsTrue(e.WorkSpeedFactor >= .3m && e.WorkSpeedFactor <= 1.2m);
            PureAssert.IsTrue(e.TravelSpeedFactor >= .3m && e.TravelSpeedFactor <= 1.4m);
            PureAssert.IsTrue(Enum.IsDefined(typeof(BiomeSurvivalTier), e.Tier));
            if (e.Tier == BiomeSurvivalTier.Thriving)
                PureAssert.IsTrue(e.FoodEfficiency >= .75m && e.WorkSpeedFactor >= .85m && e.TravelSpeedFactor >= .75m);
            if (e.Tier == BiomeSurvivalTier.Viable)
                PureAssert.IsTrue(e.FoodEfficiency >= .5m && e.WorkSpeedFactor >= .65m && e.TravelSpeedFactor >= .5m);
            if (e.Tier == BiomeSurvivalTier.Harsh)
                PureAssert.IsTrue(e.FoodEfficiency >= .35m && e.WorkSpeedFactor >= .45m && e.TravelSpeedFactor >= .35m);
        }

        private static void SpeciesBiome(SpeciesProfileDefinition s, string b)
        {
            int count = 0;
            foreach (XenotypeTemplateDefinition x in InheritanceGeneExpansion300.CreateStandardSixteenXenotypes())
            { Bounds(cells[Key(s.DefName, x.DefName, b)]); count++; }
            PureAssert.AreEqual(16, count);
        }

        private static void XenotypeBiome(XenotypeTemplateDefinition x, string b)
        {
            int count = 0;
            foreach (SpeciesProfileDefinition s in InheritanceSixSpeciesCatalog.CreateStandardSix())
            { Bounds(cells[Key(s.DefName, x.DefName, b)]); count++; }
            PureAssert.AreEqual(6, count);
        }

        private static ResolvedGeneState Resolve(GeneLibraryEngine engine, SpeciesProfileDefinition s, XenotypeTemplateDefinition x)
        {
            var genes = new List<PawnGeneEntry>();
            foreach (string name in s.BaselineEndoGeneDefs) genes.Add(new PawnGeneEntry(name, GeneLayer.Endo));
            foreach (string name in x.GeneDefNames) genes.Add(new PawnGeneEntry(name, GeneLayer.Xeno));
            return engine.Evaluate(genes, s.ToGeneConstraint());
        }

        private static void Pair(SpeciesProfileDefinition s, XenotypeTemplateDefinition x)
        {
            ResolvedGeneState state = Resolve(engine, s, x);
            PureAssert.IsFalse(state.ExceedsMetabolicFloor);
            decimal[] availability = { 1m, .85m, .78m, .95m, .82m, .72m };
            int thriving = 0, extreme = 0;
            for (int i = 0; i < Biomes.Length; i++)
            {
                BiomeAdaptationEntry e = cells[Key(s.DefName, x.DefName, Biomes[i])];
                if (e.Tier == BiomeSurvivalTier.Thriving) thriving++;
                if (e.Tier == BiomeSurvivalTier.Extreme) extreme++;
                decimal expected = availability[i] / ((decimal)s.BaseHungerRate * (decimal)state.FoodConsumptionMultiplier);
                expected = Math.Round(Math.Max(.2m, Math.Min(2m, expected)), 4, MidpointRounding.AwayFromZero);
                PureAssert.AreEqual(expected, e.FoodEfficiency);
            }
            PureAssert.IsTrue(extreme < 6); // At least one scenario remains survivable.
            PureAssert.IsTrue(thriving < 6); // No pair thrives everywhere.
        }

        private static void Dimensions()
        {
            PureAssert.AreEqual(576, report.Entries.Count);
            PureAssert.AreEqual(576, cells.Count);
            var species = new HashSet<string>(StringComparer.Ordinal);
            var types = new HashSet<string>(StringComparer.Ordinal);
            var biomes = new HashSet<string>(StringComparer.Ordinal);
            foreach (BiomeAdaptationEntry e in report.Entries) { species.Add(e.SpeciesDefName); types.Add(e.XenotypeDefName); biomes.Add(e.Biome); }
            PureAssert.AreEqual(6, species.Count); PureAssert.AreEqual(16, types.Count);
            PureAssert.IsTrue(biomes.SetEquals(Biomes));
        }

        private static void Examples()
        {
            string s = "INH_Species_Irontree";
            BiomeAdaptationEntry normal = cells[Key(s, "INH_Xeno_Irontree", "TemperateForest")];
            BiomeAdaptationEntry cold = cells[Key(s, "INH_Xeno_Whitecrown", "BorealTundra")];
            BiomeAdaptationEntry boreal = cells[Key(s, "INH_Xeno_Irontree", "BorealTundra")];
            BiomeAdaptationEntry hot = cells[Key(s, "INH_Xeno_Forge", "AridDesert")];
            BiomeAdaptationEntry heavy = cells[Key(s, "INH_Xeno_HeavyArtificer", "TemperateForest")];
            PureAssert.AreEqual(-10m, normal.MinComfortTempC); PureAssert.AreEqual(38m, normal.MaxComfortTempC);
            PureAssert.AreEqual(1m, normal.FoodEfficiency); PureAssert.AreEqual(1.012m, normal.WorkSpeedFactor);
            PureAssert.AreEqual(BiomeSurvivalTier.Thriving, normal.Tier);
            PureAssert.AreEqual(-12m, cold.MinComfortTempC); PureAssert.IsTrue(cold.WorkSpeedFactor > boreal.WorkSpeedFactor);
            PureAssert.AreEqual(40m, hot.MaxComfortTempC); PureAssert.IsTrue(heavy.FoodEfficiency < normal.FoodEfficiency);
        }

        private static void Correlation()
        {
            int comparisons = 0;
            foreach (SpeciesProfileDefinition s in InheritanceSixSpeciesCatalog.CreateStandardSix())
            {
                var types = InheritanceGeneExpansion300.CreateStandardSixteenXenotypes();
                var states = new ResolvedGeneState[types.Count];
                for (int i = 0; i < types.Count; i++) states[i] = Resolve(engine, s, types[i]);
                for (int i = 0; i < types.Count; i++) for (int j = i + 1; j < types.Count; j++)
                {
                    ResolvedGeneState a = states[i], b = states[j];
                    decimal fa = cells[Key(s.DefName, types[i].DefName, "TemperateForest")].FoodEfficiency;
                    decimal fb = cells[Key(s.DefName, types[j].DefName, "TemperateForest")].FoodEfficiency;
                    if (a.FoodConsumptionMultiplier > b.FoodConsumptionMultiplier) { PureAssert.IsTrue(fa <= fb); comparisons++; }
                    if (a.FoodConsumptionMultiplier < b.FoodConsumptionMultiplier) { PureAssert.IsTrue(fa >= fb); comparisons++; }
                }
            }
            PureAssert.IsTrue(comparisons > 0);
        }

        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
        }

        private static void Determinism()
        {
            BiomeAdaptationMatrixReport other = BiomeAndGeneAdaptationModel.CreateStandardReport();
            PureAssert.AreEqual(report.StateDigest, other.StateDigest);
            PureAssert.AreEqual(xml, BiomeAdaptationXmlCodec.Write(other));
            int start = xml.IndexOf("<matrix", StringComparison.Ordinal);
            int end = xml.IndexOf("</matrix>", StringComparison.Ordinal) + "</matrix>".Length;
            PureAssert.AreEqual(Hash(xml.Substring(start, end - start)), report.StateDigest);
            PureAssert.AreEqual(64, report.StateDigest.Length);
        }

        private static void RoundTrip()
        {
            BiomeAdaptationMatrixReport read = BiomeAdaptationXmlCodec.Read(xml);
            PureAssert.AreEqual(report.StateDigest, read.StateDigest);
            PureAssert.AreEqual(xml, BiomeAdaptationXmlCodec.Write(read));
            PureAssert.AreEqual(576, read.Entries.Count);
            for (int i = 0; i < report.Entries.Count; i++)
            {
                BiomeAdaptationEntry a = report.Entries[i], b = read.Entries[i];
                PureAssert.AreEqual(a.SpeciesDefName, b.SpeciesDefName); PureAssert.AreEqual(a.XenotypeDefName, b.XenotypeDefName);
                PureAssert.AreEqual(a.Biome, b.Biome); PureAssert.AreEqual(a.MinComfortTempC, b.MinComfortTempC);
                PureAssert.AreEqual(a.MaxComfortTempC, b.MaxComfortTempC); PureAssert.AreEqual(a.FoodEfficiency, b.FoodEfficiency);
                PureAssert.AreEqual(a.WorkSpeedFactor, b.WorkSpeedFactor); PureAssert.AreEqual(a.TravelSpeedFactor, b.TravelSpeedFactor);
                PureAssert.AreEqual(a.Tier, b.Tier);
            }
        }

        private static void CultureRoundTrip(string name)
        {
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo(name);
                PureAssert.AreEqual(xml, BiomeAdaptationXmlCodec.Write(BiomeAdaptationXmlCodec.Read(xml)));
                PureAssert.AreEqual(report.StateDigest, BiomeAndGeneAdaptationModel.CreateStandardReport().StateDigest);
            }
            finally { Thread.CurrentThread.CurrentCulture = previous; }
        }

        private static string Tamper(int variant)
        {
            if (variant == 0) return "<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///secret'>]><x>&e;</x>";
            if (variant == 1) return xml + " ";
            if (variant == 2) return xml.Substring(0, xml.Length - 1);
            if (variant == 3) return xml.Replace(report.StateDigest, new string('0', 64));
            var doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true; doc.LoadXml(xml);
            XmlElement root = doc.DocumentElement, matrix = (XmlElement)root.FirstChild, entry = (XmlElement)matrix.FirstChild;
            switch (variant)
            {
                case 4: matrix.SetAttribute("version", "2"); break;
                case 5: matrix.RemoveAttribute("version"); break;
                case 6: matrix.SetAttribute("extra", "1"); break;
                case 7: entry.SetAttribute("species", "unknown"); break;
                case 8: entry.SetAttribute("xenotype", "unknown"); break;
                case 9: entry.SetAttribute("biome", "unknown"); break;
                case 10: entry.SetAttribute("min", "-999"); break;
                case 11: entry.SetAttribute("max", "999"); break;
                case 12: entry.SetAttribute("food", "0"); break;
                case 13: entry.SetAttribute("work", "2"); break;
                case 14: entry.SetAttribute("travel", "0"); break;
                case 15: entry.SetAttribute("tier", "Extreme"); break;
                case 16: entry.RemoveAttribute("food"); break;
                case 17: entry.SetAttribute("extra", "1"); break;
                case 18: entry.AppendChild(doc.CreateElement("extra")); break;
                case 19: matrix.RemoveChild(entry); break;
                case 20: matrix.AppendChild(entry.CloneNode(true)); break;
                case 21: matrix.InsertBefore(matrix.ChildNodes[1], entry); break;
                case 22: matrix.AppendChild(doc.CreateComment("extra")); break;
                case 23: root.SetAttribute("extra", "1"); break;
                case 24: root.RemoveAttribute("digest"); return doc.OuterXml;
                case 25: root.AppendChild(doc.CreateElement("extra")); break;
                default: throw new ArgumentOutOfRangeException("variant");
            }
            // Recompute a matching digest, proving that replay rejects altered content.
            root.SetAttribute("digest", Hash(matrix.OuterXml));
            return doc.OuterXml;
        }

        private static void Reject(string input)
        {
            try { BiomeAdaptationXmlCodec.Read(input); }
            catch (FormatException) { return; }
            catch (XmlException) { return; }
            throw new Exception("Tampered XML was accepted");
        }
    }
}
