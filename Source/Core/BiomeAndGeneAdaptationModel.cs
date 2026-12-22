using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum BiomeSurvivalTier { Thriving, Viable, Harsh, Extreme }

    // These are fixed planning scenarios, not RimWorld biome or gene stat definitions.
    public sealed class BiomeAdaptationEntry
    {
        public string SpeciesDefName { get; private set; }
        public string XenotypeDefName { get; private set; }
        public string Biome { get; private set; }
        public decimal MinComfortTempC { get; private set; }
        public decimal MaxComfortTempC { get; private set; }
        public decimal FoodEfficiency { get; private set; }
        public decimal WorkSpeedFactor { get; private set; }
        public decimal TravelSpeedFactor { get; private set; }
        public BiomeSurvivalTier Tier { get; private set; }
        internal BiomeAdaptationEntry(string species, string xeno, string biome, decimal min, decimal max,
            decimal food, decimal work, decimal travel, BiomeSurvivalTier tier)
        {
            SpeciesDefName = species; XenotypeDefName = xeno; Biome = biome;
            MinComfortTempC = min; MaxComfortTempC = max; FoodEfficiency = food;
            WorkSpeedFactor = work; TravelSpeedFactor = travel; Tier = tier;
        }
    }

    public sealed class BiomeAdaptationMatrixReport
    {
        public ReadOnlyCollection<BiomeAdaptationEntry> Entries { get; private set; }
        public string StateDigest { get; private set; }
        internal BiomeAdaptationMatrixReport(List<BiomeAdaptationEntry> entries)
        {
            Entries = new List<BiomeAdaptationEntry>(entries).AsReadOnly();
            StateDigest = BiomeAdaptationXmlCodec.Digest(Entries);
        }
    }

    public static class BiomeAndGeneAdaptationModel
    {
        private sealed class Scenario
        {
            public string Name; public decimal Cold; public decimal Heat; public decimal Hardship;
            public decimal Food; public decimal Work; public decimal Travel; public string Affinity;
            public Scenario(string name, decimal cold, decimal heat, decimal hardship, decimal food, decimal work, decimal travel, string affinity)
            { Name = name; Cold = cold; Heat = heat; Hardship = hardship; Food = food; Work = work; Travel = travel; Affinity = affinity; }
        }
        private static readonly Scenario[] Scenarios = {
            new Scenario("TemperateForest", -5m, 30m, 0m, 1m, 1m, 1m, "irontree"),
            new Scenario("BorealTundra", -38m, 18m, 14m, .85m, .93m, .85m, "whitecrown"),
            new Scenario("AridDesert", 5m, 55m, 14m, .78m, .92m, .88m, "forge"),
            new Scenario("TropicalSwamp", 15m, 43m, 12m, .95m, .90m, .75m, "tidering"),
            new Scenario("MountainHighland", -25m, 28m, 11m, .82m, .92m, .72m, "skymark"),
            new Scenario("PollutedWasteland", -15m, 42m, 24m, .72m, .82m, .82m, "starmound")
        };
        private static decimal Limit(decimal value, decimal low, decimal high)
        { return Math.Max(low, Math.Min(high, value)); }
        private static decimal Round(decimal value) { return Math.Round(value, 4, MidpointRounding.AwayFromZero); }

        // A template's genes are applied as the xenogene layer so that identical baseline
        // definitions are resolved once. This is an evaluation convention, not inheritance.
        public static BiomeAdaptationMatrixReport CreateStandardReport()
        {
            GeneLibraryEngine engine = InheritanceGeneExpansion300.CreateEngine300();
            ReadOnlyCollection<SpeciesProfileDefinition> species = InheritanceSixSpeciesCatalog.CreateStandardSix();
            ReadOnlyCollection<XenotypeTemplateDefinition> types = InheritanceGeneExpansion300.CreateStandardSixteenXenotypes();
            if (engine.AllDefinitions.Count != 300 || species.Count != 6 || types.Count != 16)
                throw new InvalidOperationException("The standard catalog dimensions changed.");
            var rows = new List<BiomeAdaptationEntry>(576);
            foreach (SpeciesProfileDefinition p in species)
            foreach (XenotypeTemplateDefinition x in types)
            {
                var genes = new List<PawnGeneEntry>();
                foreach (string name in p.BaselineEndoGeneDefs) genes.Add(new PawnGeneEntry(name, GeneLayer.Endo));
                foreach (string name in x.GeneDefNames) genes.Add(new PawnGeneEntry(name, GeneLayer.Xeno));
                ResolvedGeneState state = engine.Evaluate(genes, p.ToGeneConstraint());
                if (state.ExceedsMetabolicFloor) throw new InvalidOperationException("Metabolic floor exceeded: " + x.DefName);
                decimal cold = 0m, heat = 0m, labor = 0m, movement = 0m;
                var affinity = new Dictionary<string, decimal>(StringComparer.Ordinal);
                foreach (PawnGeneEntry entry in state.ActiveGenes)
                {
                    GeneDefinition gene = engine.GetDefinition(entry.DefName);
                    // A species baseline effect already exists in its physical profile.
                    if (state.DoubleCountedGeneDefs.Contains(gene.DefName)) continue;
                    decimal weight = gene.Tier == GeneTier.Base ? 1m : 1.5m;
                    decimal old; affinity.TryGetValue(gene.CultureKey, out old);
                    affinity[gene.CultureKey] = old + weight;
                    if (gene.Category == GeneCategory.Metabolism)
                    {
                        if (gene.CultureKey == "whitecrown") cold += 2m * weight;
                        if (gene.CultureKey == "forge") heat += 2m * weight;
                    }
                    if (gene.Category == GeneCategory.LaborAndCombat) labor += .012m * weight;
                    if (gene.Category == GeneCategory.Sensory) movement += .008m * weight;
                }
                decimal min = (decimal)p.MinComfortTempC - Limit(cold, 0m, 8m);
                decimal max = (decimal)p.MaxComfortTempC + Limit(heat, 0m, 8m);
                int extreme = 0, thriving = 0;
                foreach (Scenario b in Scenarios)
                {
                    decimal a; affinity.TryGetValue(b.Affinity, out a);
                    decimal bonus = Limit(a * 1.2m, 0m, 6m);
                    decimal exposure = Math.Max(0m, min - b.Cold) + Math.Max(0m, b.Heat - max);
                    decimal stress = Math.Max(0m, exposure + b.Hardship - bonus);
                    decimal food = Round(Limit(b.Food / ((decimal)p.BaseHungerRate * (decimal)state.FoodConsumptionMultiplier), .2m, 2m));
                    decimal work = Round(Limit(b.Work * (1m + Limit(labor, 0m, .12m)) * (1m - Math.Min(stress, 80m) / 200m), .3m, 1.2m));
                    decimal travel = Round(Limit(b.Travel * ((decimal)p.MoveSpeed / 4.6m) * (1m + Limit(movement, 0m, .08m)) * (1m - Math.Min(stress, 80m) / 250m), .3m, 1.4m));
                    BiomeSurvivalTier tier = stress <= 8m && food >= .75m && work >= .85m && travel >= .75m ? BiomeSurvivalTier.Thriving :
                        stress <= 25m && food >= .5m && work >= .65m && travel >= .5m ? BiomeSurvivalTier.Viable :
                        stress <= 50m && food >= .35m && work >= .45m && travel >= .35m ? BiomeSurvivalTier.Harsh : BiomeSurvivalTier.Extreme;
                    if (tier == BiomeSurvivalTier.Extreme) extreme++;
                    if (tier == BiomeSurvivalTier.Thriving) thriving++;
                    rows.Add(new BiomeAdaptationEntry(p.DefName, x.DefName, b.Name, min, max, food, work, travel, tier));
                }
                if (extreme == Scenarios.Length || thriving == Scenarios.Length)
                    throw new InvalidOperationException("Balance envelope violated for " + p.DefName + "/" + x.DefName);
            }
            return new BiomeAdaptationMatrixReport(rows);
        }
    }

    // Version 1 accepts only its exact canonical representation and replays the
    // standard catalog. SHA-256 detects changes; it does not authenticate authorship.
    public static class BiomeAdaptationXmlCodec
    {
        private static string Payload(IEnumerable<BiomeAdaptationEntry> rows)
        {
            var sb = new StringBuilder();
            var settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(sb, settings))
            {
                w.WriteStartElement("matrix"); w.WriteAttributeString("version", "1");
                foreach (BiomeAdaptationEntry e in rows)
                {
                    w.WriteStartElement("entry");
                    w.WriteAttributeString("species", e.SpeciesDefName); w.WriteAttributeString("xenotype", e.XenotypeDefName);
                    w.WriteAttributeString("biome", e.Biome); w.WriteAttributeString("min", XmlConvert.ToString(e.MinComfortTempC));
                    w.WriteAttributeString("max", XmlConvert.ToString(e.MaxComfortTempC)); w.WriteAttributeString("food", XmlConvert.ToString(e.FoodEfficiency));
                    w.WriteAttributeString("work", XmlConvert.ToString(e.WorkSpeedFactor)); w.WriteAttributeString("travel", XmlConvert.ToString(e.TravelSpeedFactor));
                    w.WriteAttributeString("tier", e.Tier.ToString()); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return sb.ToString();
        }
        internal static string Digest(IEnumerable<BiomeAdaptationEntry> rows)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Payload(rows));
            using (SHA256 sha = SHA256.Create())
            {
                var result = new StringBuilder(64);
                foreach (byte b in sha.ComputeHash(bytes)) result.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static string Write(BiomeAdaptationMatrixReport report)
        {
            if (report == null) throw new ArgumentNullException("report");
            return "<BiomeAdaptationReport digest=\"" + report.StateDigest + "\">" + Payload(report.Entries) + "</BiomeAdaptationReport>";
        }
        public static BiomeAdaptationMatrixReport Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            var settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1000000;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) while (reader.Read()) { }
            BiomeAdaptationMatrixReport expected = BiomeAndGeneAdaptationModel.CreateStandardReport();
            if (!string.Equals(xml, Write(expected), StringComparison.Ordinal)) throw new FormatException("Invalid or noncanonical matrix report.");
            return expected;
        }
    }
}
