using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.World
{
    public sealed class PerformanceScenarioSpec
    {
        public string ScenarioId { get; set; }
        public int CampaignDays { get; set; }
        public string StartRouteId { get; set; }
        public int WitnessBatchCount { get; set; }
        public int WitnessesPerBatch { get; set; }
        public long MaxElapsedMsBudget { get; set; }
        public long MaxXmlBytesBudget { get; set; }
        public float MaxXmlGrowthRatioBudget { get; set; }
    }

    public sealed class PerformanceMeasurementSample
    {
        public string ScenarioId { get; set; }
        public int CampaignDays { get; set; }
        public long ElapsedMs { get; set; }
        public long CampaignXmlBytes { get; set; }
        public long RetirementXmlBytes { get; set; }
        public long TotalXmlBytes { get; set; }
        public int EventCount { get; set; }
        public int RetiredWitnessCount { get; set; }
        public string DeterminismHash { get; set; }
        public bool WithinBudget { get; set; }
        public ReadOnlyCollection<string> BudgetViolations { get; set; }
    }

    public static class CampaignPerformanceBenchmarkRunner
    {
        // Time covers one complete measured execution, including creation, simulation and XML export.
        // The independent replay and 15-day comparison run are outside this interval.
        public static ReadOnlyCollection<PerformanceScenarioSpec> CreateStandardP13Scenarios()
        {
            string route = InheritanceStartRoutes.CreateStandardEight()[0].Id;
            List<PerformanceScenarioSpec> result = new List<PerformanceScenarioSpec>();
            result.Add(Spec("p13-short", 15, route, 1));
            result.Add(Spec("p13-medium", 45, route, 3));
            result.Add(Spec("p13-long", 90, route, 6));
            return result.AsReadOnly();
        }
        private static PerformanceScenarioSpec Spec(string id, int days, string route, int batches)
        {
            return new PerformanceScenarioSpec { ScenarioId = id, CampaignDays = days, StartRouteId = route,
                WitnessBatchCount = batches, WitnessesPerBatch = 8, MaxElapsedMsBudget = 60000,
                MaxXmlBytesBudget = 5000000, MaxXmlGrowthRatioBudget = 2f };
        }
        private static void Validate(PerformanceScenarioSpec s)
        {
            if (s == null) throw new ArgumentNullException("spec");
            if (String.IsNullOrWhiteSpace(s.ScenarioId) || String.IsNullOrWhiteSpace(s.StartRouteId) ||
                s.CampaignDays < 1 || s.WitnessBatchCount < 1 || s.WitnessesPerBatch < 1 || s.WitnessesPerBatch > 128 ||
                s.MaxElapsedMsBudget < 0 || s.MaxXmlBytesBudget < 1 || s.MaxXmlGrowthRatioBudget <= 0 ||
                Single.IsNaN(s.MaxXmlGrowthRatioBudget) || Single.IsInfinity(s.MaxXmlGrowthRatioBudget))
                throw new ArgumentException("Invalid performance scenario.", "spec");
            checked { int total = s.WitnessBatchCount * s.WitnessesPerBatch; if (total > 100000) throw new ArgumentException("Too many witnesses.", "spec"); }
        }
        private sealed class RunResult
        {
            public string CampaignXml;
            public string RetirementXml;
            public int Events;
            public int Retired;
            public long Elapsed;
        }
        private static RunResult Execute(PerformanceScenarioSpec s, int days, int batches)
        {
            Stopwatch watch = Stopwatch.StartNew();
            InheritanceCampaignFacade campaign = new InheritanceCampaignFacade("p13-benchmark", "p13-seed", s.StartRouteId);
            CulturalEventDirectorEngine director = new CulturalEventDirectorEngine(new CulturalEventDirectorConfig(13028, EventDirectorPacingMode.Standard, 2, 10, 4, 3));
            List<string> cultures = new List<string>();
            foreach (NationDoctrineProfile n in NationDoctrineProfile.CreateDefaultSix()) cultures.Add(n.CultureKey);
            int events = 0;
            for (int day = 1; day <= days; day++)
            {
                campaign.AdvanceCampaignDays(1);
                events += director.EvaluateDay(new CulturalEventTriggerContext(day, cultures, 0, 30, 0, 15, 3, days <= 15 ? 5 : 10)).Count;
            }
            GeneLibraryEngine genes = InheritanceGeneExpansion300.CreateEngine300();
            string geneXml = GeneDefXmlExporter.ExportGeneDefsXml(genes.AllDefinitions);
            SpentWitnessRetirementEngine retirement = new SpentWitnessRetirementEngine("p13-benchmark", CoreSchemaMigrationVersion.Core8Retirement, s.WitnessesPerBatch);
            for (int batch = 0; batch < batches; batch++)
            {
                string b = batch.ToString(CultureInfo.InvariantCulture);
                List<string> ids = new List<string>();
                Dictionary<string, DestroyObservationOutcome> outcomes = new Dictionary<string, DestroyObservationOutcome>(StringComparer.Ordinal);
                for (int i = 0; i < s.WitnessesPerBatch; i++)
                {
                    string id = b + "-" + i.ToString(CultureInfo.InvariantCulture);
                    retirement.RegisterWitness(new SpentFoodWitnessEntry("row-" + id, "ration-" + id, "first-" + id, "second-" + id, "identity-" + id, i, "food-" + id, "thing-" + id, 1, "Meal", "", 100, 0.5f, SpentWitnessSourceStage.Committed, true, true, false));
                    ids.Add("row-" + id); outcomes.Add("row-" + id, DestroyObservationOutcome.VerifiedDestroyedAndRemoved);
                }
                int tick = checked(batch * 3);
                retirement.PrepareBatch("batch-" + b, "benchmark", "prepare-" + b, ids, tick);
                retirement.RecordDestroyObservationsAndAdvance("batch-" + b, "benchmark", "apply-" + b, outcomes, null, tick + 1);
                retirement.CommitBatch("batch-" + b, "benchmark", "commit-" + b, tick + 2);
            }
            string campaignXml = CampaignSnapshotXmlCodec.Serialize(campaign) + CulturalEventDirectorXmlCodec.ExportXml(director) + geneXml;
            string retirementXml = SpentWitnessRetirementXmlCodec.ExportXml(retirement);
            int retired = retirement.CompactIndex.Count;
            watch.Stop();
            return new RunResult { CampaignXml = campaignXml, RetirementXml = retirementXml, Events = events, Retired = retired, Elapsed = watch.ElapsedMilliseconds };
        }
        private static PerformanceMeasurementSample Sample(string id, int days, RunResult r)
        {
            long campaignBytes = Encoding.UTF8.GetByteCount(r.CampaignXml);
            long retirementBytes = Encoding.UTF8.GetByteCount(r.RetirementXml);
            string digest = PerformanceBenchmarkXmlCodec.Hash(r.CampaignXml.Length.ToString(CultureInfo.InvariantCulture) + ":" + r.CampaignXml + r.RetirementXml);
            return new PerformanceMeasurementSample { ScenarioId = id, CampaignDays = days, ElapsedMs = r.Elapsed, CampaignXmlBytes = campaignBytes, RetirementXmlBytes = retirementBytes,
                TotalXmlBytes = checked(campaignBytes + retirementBytes), EventCount = r.Events, RetiredWitnessCount = r.Retired, DeterminismHash = digest,
                BudgetViolations = new List<string>().AsReadOnly(), WithinBudget = true };
        }
        public static PerformanceMeasurementSample RunScenario(PerformanceScenarioSpec spec)
        {
            Validate(spec);
            RunResult run = Execute(spec, spec.CampaignDays, spec.WitnessBatchCount);
            RunResult replay = Execute(spec, spec.CampaignDays, spec.WitnessBatchCount);
            PerformanceMeasurementSample sample = Sample(spec.ScenarioId, spec.CampaignDays, run);
            PerformanceMeasurementSample repeat = Sample(spec.ScenarioId, spec.CampaignDays, replay);
            List<string> violations = new List<string>();
            if (sample.DeterminismHash != repeat.DeterminismHash || sample.EventCount != repeat.EventCount || sample.RetiredWitnessCount != repeat.RetiredWitnessCount) violations.Add("Determinism mismatch");
            if (sample.ElapsedMs > spec.MaxElapsedMsBudget) violations.Add("Elapsed time budget exceeded");
            if (sample.TotalXmlBytes > spec.MaxXmlBytesBudget) violations.Add("XML byte budget exceeded");
            if (spec.CampaignDays > 15)
            {
                PerformanceMeasurementSample baseline = Sample("baseline", 15, Execute(spec, 15, 1));
                if (!CompareScaling(baseline, sample, spec.MaxXmlGrowthRatioBudget)) violations.Add("XML growth ratio budget exceeded");
            }
            sample.BudgetViolations = violations.AsReadOnly(); sample.WithinBudget = violations.Count == 0;
            return sample;
        }
        public static bool CompareScaling(PerformanceMeasurementSample baseline, PerformanceMeasurementSample scaled, float maxBytesPerDayGrowthRatio)
        {
            if (baseline == null || scaled == null) throw new ArgumentNullException(baseline == null ? "baseline" : "scaled");
            if (baseline.CampaignDays <= 0 || scaled.CampaignDays < baseline.CampaignDays || baseline.TotalXmlBytes <= 0 || scaled.TotalXmlBytes < 0 ||
                Single.IsNaN(maxBytesPerDayGrowthRatio) || Single.IsInfinity(maxBytesPerDayGrowthRatio) || maxBytesPerDayGrowthRatio <= 0)
                throw new ArgumentException("Invalid scaling inputs.");
            return ((double)scaled.TotalXmlBytes / scaled.CampaignDays) / ((double)baseline.TotalXmlBytes / baseline.CampaignDays) <= maxBytesPerDayGrowthRatio;
        }
    }

    public static class PerformanceBenchmarkXmlCodec
    {
        internal static string Hash(string value)
        { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        private static string N(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static void Attribute(XmlWriter w, string name, string value) { w.WriteAttributeString(name, value); }
        private static string Unsigned(PerformanceMeasurementSample s)
        {
            if (s == null) throw new ArgumentNullException("sample");
            if (String.IsNullOrEmpty(s.ScenarioId) || s.CampaignDays <= 0 || s.ElapsedMs < 0 || s.CampaignXmlBytes < 0 || s.RetirementXmlBytes < 0 || s.TotalXmlBytes < 0 ||
                s.CampaignXmlBytes > Int64.MaxValue - s.RetirementXmlBytes || s.TotalXmlBytes != s.CampaignXmlBytes + s.RetirementXmlBytes || s.EventCount < 0 || s.RetiredWitnessCount < 0 ||
                s.DeterminismHash == null || s.DeterminismHash.Length != 64 || s.BudgetViolations == null || s.WithinBudget != (s.BudgetViolations.Count == 0)) throw new ArgumentException("Invalid sample.");
            foreach (char c in s.DeterminismHash) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) throw new ArgumentException("Invalid hash.");
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, NewLineHandling = NewLineHandling.Entitize };
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("PerformanceBenchmark"); Attribute(w, "Version", "1"); Attribute(w, "ScenarioId", s.ScenarioId); Attribute(w, "CampaignDays", N(s.CampaignDays));
                Attribute(w, "ElapsedMs", N(s.ElapsedMs)); Attribute(w, "CampaignXmlBytes", N(s.CampaignXmlBytes)); Attribute(w, "RetirementXmlBytes", N(s.RetirementXmlBytes));
                Attribute(w, "TotalXmlBytes", N(s.TotalXmlBytes)); Attribute(w, "EventCount", N(s.EventCount)); Attribute(w, "RetiredWitnessCount", N(s.RetiredWitnessCount));
                Attribute(w, "DeterminismHash", s.DeterminismHash); Attribute(w, "WithinBudget", s.WithinBudget ? "true" : "false");
                foreach (string violation in s.BudgetViolations) { if (String.IsNullOrEmpty(violation)) throw new ArgumentException("Invalid violation."); w.WriteElementString("Violation", violation); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Serialize(PerformanceMeasurementSample sample)
        {
            string unsigned = Unsigned(sample); XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(unsigned);
            doc.DocumentElement.SetAttribute("ReportDigest", Hash(unsigned)); return doc.DocumentElement.OuterXml;
        }
        private static long ReadLong(XmlElement e, string name)
        { long n; if (!Int64.TryParse(e.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture, out n) || n < 0) throw new FormatException("Invalid " + name); return n; }
        private static int ReadInt(XmlElement e, string name)
        { long n = ReadLong(e, name); if (n > Int32.MaxValue) throw new FormatException("Invalid " + name); return (int)n; }
        public static PerformanceMeasurementSample Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            XmlElement e = doc.DocumentElement; if (e == null || e.Name != "PerformanceBenchmark" || e.NamespaceURI.Length != 0 || e.GetAttribute("Version") != "1") throw new FormatException("Invalid report root.");
            List<string> violations = new List<string>();
            foreach (XmlNode node in e.ChildNodes) { XmlElement v = node as XmlElement; if (v == null || v.Name != "Violation" || v.NamespaceURI.Length != 0 || v.Attributes.Count != 0 || v.ChildNodes.Count != 1 || v.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid violation."); violations.Add(v.InnerText); }
            string flag = e.GetAttribute("WithinBudget"); if (flag != "true" && flag != "false") throw new FormatException("Invalid budget flag.");
            PerformanceMeasurementSample s = new PerformanceMeasurementSample { ScenarioId = e.GetAttribute("ScenarioId"), CampaignDays = ReadInt(e, "CampaignDays"), ElapsedMs = ReadLong(e, "ElapsedMs"), CampaignXmlBytes = ReadLong(e, "CampaignXmlBytes"), RetirementXmlBytes = ReadLong(e, "RetirementXmlBytes"), TotalXmlBytes = ReadLong(e, "TotalXmlBytes"), EventCount = ReadInt(e, "EventCount"), RetiredWitnessCount = ReadInt(e, "RetiredWitnessCount"), DeterminismHash = e.GetAttribute("DeterminismHash"), WithinBudget = flag == "true", BudgetViolations = violations.AsReadOnly() };
            if (!String.Equals(Serialize(s), xml, StringComparison.Ordinal)) throw new FormatException("Invalid, altered or noncanonical report.");
            return s;
        }
    }
}
