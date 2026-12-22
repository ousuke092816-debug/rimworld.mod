using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Observations are supplied by a caller; this model does not inspect a running game.
    public sealed class FourDlcObservation
    {
        public int Mask { get; private set; }
        public bool BaseWorks { get; private set; }
        public bool SaveWorks { get; private set; }
        public int GeneCount { get; private set; }
        public int XenotypeCount { get; private set; }
        public ReadOnlyCollection<string> Features { get; private set; }
        public ReadOnlyCollection<string> Synergies { get; private set; }
        public ReadOnlyCollection<string> RequiredDlcs { get; private set; }

        public FourDlcObservation(int mask, bool baseWorks, bool saveWorks, int geneCount, int xenotypeCount,
            IEnumerable<string> features, IEnumerable<string> synergies, IEnumerable<string> requiredDlcs)
        {
            if (mask < 0 || mask > 15) throw new ArgumentOutOfRangeException("mask");
            if (geneCount < 0 || xenotypeCount < 0) throw new ArgumentOutOfRangeException("geneCount");
            Mask = mask; BaseWorks = baseWorks; SaveWorks = saveWorks; GeneCount = geneCount; XenotypeCount = xenotypeCount;
            Features = Copy(features, FourDlcSynergyMatrixModel.FeatureNames, "features");
            Synergies = Copy(synergies, FourDlcSynergyMatrixModel.PairNames, "synergies");
            RequiredDlcs = Copy(requiredDlcs, FourDlcSynergyMatrixModel.DlcNames, "requiredDlcs");
        }
        private static ReadOnlyCollection<string> Copy(IEnumerable<string> values, string[] allowed, string name)
        {
            if (values == null) throw new ArgumentNullException(name);
            SortedSet<string> set = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string value in values)
            {
                if (value == null || Array.IndexOf(allowed, value) < 0 || !set.Add(value))
                    throw new ArgumentException("Unknown or duplicate " + name + ".", name);
            }
            return new List<string>(set).AsReadOnly();
        }
    }

    public sealed class FourDlcMatrixState
    {
        public int Mask { get; private set; }
        public bool AnomalyRequested { get; private set; }
        public bool Accepted { get; private set; }
        public bool FeatureSetValid { get; private set; }
        public bool DependenciesValid { get; private set; }
        public bool HistoricalProgressPreserved { get; private set; }
        public bool Passed { get; private set; }
        internal FourDlcMatrixState(int mask, bool anomaly, bool accepted, bool features, bool dependencies, bool history, bool passed)
        { Mask = mask; AnomalyRequested = anomaly; Accepted = accepted; FeatureSetValid = features; DependenciesValid = dependencies; HistoricalProgressPreserved = history; Passed = passed; }
    }

    public sealed class FourDlcMatrixReport
    {
        public ReadOnlyCollection<FourDlcObservation> Observations { get; private set; }
        public ReadOnlyCollection<FourDlcMatrixState> States { get; private set; }
        public bool Passed { get; private set; }
        public string StateDigest { get; internal set; }
        internal FourDlcMatrixReport(List<FourDlcObservation> observations, List<FourDlcMatrixState> states)
        {
            Observations = observations.AsReadOnly(); States = states.AsReadOnly(); Passed = true;
            foreach (FourDlcMatrixState state in states) if (!state.Passed) Passed = false;
        }
    }

    public static class FourDlcSynergyMatrixModel
    {
        internal static readonly string[] DlcNames = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        internal static readonly string[] FeatureNames = { "Titles", "Permits", "Memes", "Precepts", "Genes", "Xenotypes", "Expeditions", "Relics" };
        internal static readonly string[] PairNames = { "Royalty+Ideology", "Royalty+Biotech", "Royalty+Odyssey", "Ideology+Biotech", "Ideology+Odyssey", "Biotech+Odyssey" };

        // Produces a contract fixture, not evidence of actual runtime features.
        public static FourDlcObservation CreateExpectedObservation(int mask)
        {
            if (mask < 0 || mask > 15) throw new ArgumentOutOfRangeException("mask");
            List<string> features = new List<string>(); List<string> pairs = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) { features.Add(FeatureNames[i * 2]); features.Add(FeatureNames[i * 2 + 1]); }
            int p = 0;
            for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++, p++) if ((mask & (1 << i)) != 0 && (mask & (1 << j)) != 0) pairs.Add(PairNames[p]);
            return new FourDlcObservation(mask, true, true, (mask & 4) != 0 ? 300 : 0, (mask & 4) != 0 ? 16 : 0, features, pairs, new string[0]);
        }
        private static bool Same(ReadOnlyCollection<string> a, ReadOnlyCollection<string> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }
        public static bool AcceptRequest(int mask, bool anomalyRequested)
        {
            if (mask < 0 || mask > 15) throw new ArgumentOutOfRangeException("mask");
            return !anomalyRequested;
        }
        private static bool CheckHistory(int mask)
        {
            DlcProgressionEngine engine = new DlcProgressionEngine("Batch92A");
            List<SupportedDlcKind> active = new List<SupportedDlcKind>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) active.Add((SupportedDlcKind)i);
            for (int i = 0; i < active.Count; i++)
                engine.CompleteMilestone("cause" + i.ToString(CultureInfo.InvariantCulture), "INH_DLC_" + active[i].ToString() + "_1", "actor", active, i);
            string before = DlcProgressionXmlCodec.Serialize(engine);
            for (int removed = 0; removed < 4; removed++) if ((mask & (1 << removed)) != 0)
            {
                List<string> packages = new List<string>();
                for (int i = 0; i < 4; i++) if (i != removed && (mask & (1 << i)) != 0) packages.Add(DlcNames[i]);
                DlcProgressionEngine restored = DlcProgressionXmlCodec.Deserialize(before, "Batch92A");
                DlcCompatibilityReport compatibility = restored.EvaluateCompatibility(packages);
                if (compatibility.HistoricalRecordsPreservedCount != active.Count || compatibility.MissingDlcsWithHistory.Count != 1 ||
                    compatibility.MissingDlcsWithHistory[0] != (SupportedDlcKind)removed || compatibility.BlockedHistoricalMilestoneIds.Count != 1 ||
                    DlcProgressionXmlCodec.Serialize(restored) != before || DlcProgressionXmlCodec.Serialize(engine) != before) return false;
                foreach (string id in compatibility.AvailableMilestoneIds) if (id.StartsWith("INH_DLC_" + DlcNames[removed] + "_", StringComparison.Ordinal)) return false;
                packages.Add(DlcNames[removed]);
                if (restored.EvaluateCompatibility(packages).MissingDlcsWithHistory.Count != 0 || DlcProgressionXmlCodec.Serialize(restored) != before) return false;
            }
            return true;
        }
        public static FourDlcMatrixReport Audit(IEnumerable<FourDlcObservation> observations)
        {
            if (observations == null) throw new ArgumentNullException("observations");
            FourDlcObservation[] ordered = new FourDlcObservation[16];
            foreach (FourDlcObservation o in observations)
            {
                if (o == null || ordered[o.Mask] != null) throw new ArgumentException("Null or duplicate observation.", "observations");
                ordered[o.Mask] = o;
            }
            List<FourDlcObservation> inputs = new List<FourDlcObservation>(); List<FourDlcMatrixState> states = new List<FourDlcMatrixState>();
            for (int mask = 0; mask < 16; mask++)
            {
                FourDlcObservation o = ordered[mask]; if (o == null) throw new ArgumentException("All 16 observations are required.", "observations");
                inputs.Add(o); FourDlcObservation expected = CreateExpectedObservation(mask);
                bool features = Same(o.Features, expected.Features) && Same(o.Synergies, expected.Synergies) && o.GeneCount == expected.GeneCount && o.XenotypeCount == expected.XenotypeCount;
                bool dependencies = true;
                foreach (string dependency in o.RequiredDlcs)
                    if ((mask & (1 << Array.IndexOf(DlcNames, dependency))) == 0) dependencies = false;
                bool history;
                try { history = CheckHistory(mask); } catch (Exception) { history = false; }
                bool pass = o.BaseWorks && o.SaveWorks && features && dependencies && history;
                states.Add(new FourDlcMatrixState(mask, false, AcceptRequest(mask, false), features, dependencies, history, pass));
                // Fail closed: an Anomaly-bearing request is rejected regardless of other flags.
                bool rejected = !AcceptRequest(mask, true);
                states.Add(new FourDlcMatrixState(mask, true, !rejected, features, dependencies, history, rejected));
            }
            FourDlcMatrixReport report = new FourDlcMatrixReport(inputs, states);
            report.StateDigest = FourDlcMatrixXmlCodec.ComputeDigest(report);
            return report;
        }
    }

    public static class FourDlcMatrixXmlCodec
    {
        private static string Bool(bool value) { return value ? "true" : "false"; }
        private static void WriteList(XmlWriter writer, string name, ReadOnlyCollection<string> values)
        {
            writer.WriteStartElement(name); foreach (string value in values) { writer.WriteStartElement("Item"); writer.WriteAttributeString("name", value); writer.WriteEndElement(); } writer.WriteEndElement();
        }
        private static string Encode(FourDlcMatrixReport report, bool includeDigest)
        {
            StringBuilder text = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("FourDlcMatrixReport"); w.WriteAttributeString("format", "1");
                if (includeDigest) w.WriteAttributeString("stateDigest", report.StateDigest);
                w.WriteAttributeString("passed", Bool(report.Passed));
                for (int i = 0; i < report.Observations.Count; i++)
                {
                    FourDlcObservation o = report.Observations[i]; w.WriteStartElement("Observation");
                    w.WriteAttributeString("mask", o.Mask.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("baseWorks", Bool(o.BaseWorks)); w.WriteAttributeString("saveWorks", Bool(o.SaveWorks));
                    w.WriteAttributeString("genes", o.GeneCount.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("xenotypes", o.XenotypeCount.ToString(CultureInfo.InvariantCulture));
                    WriteList(w, "Features", o.Features); WriteList(w, "Synergies", o.Synergies); WriteList(w, "RequiredDlcs", o.RequiredDlcs); w.WriteEndElement();
                    for (int n = 0; n < 2; n++)
                    {
                        FourDlcMatrixState s = report.States[i * 2 + n]; w.WriteStartElement("State");
                        w.WriteAttributeString("mask", s.Mask.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("anomalyRequested", Bool(s.AnomalyRequested));
                        w.WriteAttributeString("accepted", Bool(s.Accepted)); w.WriteAttributeString("features", Bool(s.FeatureSetValid)); w.WriteAttributeString("dependencies", Bool(s.DependenciesValid));
                        w.WriteAttributeString("history", Bool(s.HistoricalProgressPreserved)); w.WriteAttributeString("passed", Bool(s.Passed)); w.WriteEndElement();
                    }
                }
                w.WriteEndElement();
            }
            return text.ToString();
        }
        internal static string ComputeDigest(FourDlcMatrixReport report)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Encode(report, false))); StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return result.ToString();
            }
        }
        public static string Serialize(FourDlcMatrixReport report)
        {
            if (report == null) throw new ArgumentNullException("report");
            if (report.StateDigest != ComputeDigest(report)) throw new InvalidOperationException("State digest mismatch.");
            return Encode(report, true);
        }
        private static bool ParseBool(string value)
        {
            if (value == "true") return true; if (value == "false") return false; throw new FormatException("Invalid boolean.");
        }
        private static int ParseInt(string value)
        {
            int n; if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n.ToString(CultureInfo.InvariantCulture) != value) throw new FormatException("Invalid integer."); return n;
        }
        private static List<string> ReadList(XmlElement parent, string name)
        {
            XmlNodeList nodes = parent.GetElementsByTagName(name);
            if (nodes.Count != 1 || nodes[0].ParentNode != parent) throw new FormatException("Invalid list.");
            List<string> values = new List<string>(); foreach (XmlNode node in nodes[0].ChildNodes)
            {
                XmlElement item = node as XmlElement; if (item == null || item.Name != "Item" || item.Attributes.Count != 1 || !item.HasAttribute("name") || item.HasChildNodes) throw new FormatException("Invalid item.");
                values.Add(item.GetAttribute("name"));
            }
            return values;
        }
        public static FourDlcMatrixReport Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 262144;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "FourDlcMatrixReport" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root.");
            List<FourDlcObservation> observations = new List<FourDlcObservation>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement o = node as XmlElement; if (o == null) throw new FormatException("Invalid content.");
                if (o.Name == "State") continue;
                if (o.Name != "Observation") throw new FormatException("Invalid element.");
                observations.Add(new FourDlcObservation(ParseInt(o.GetAttribute("mask")), ParseBool(o.GetAttribute("baseWorks")), ParseBool(o.GetAttribute("saveWorks")), ParseInt(o.GetAttribute("genes")), ParseInt(o.GetAttribute("xenotypes")), ReadList(o, "Features"), ReadList(o, "Synergies"), ReadList(o, "RequiredDlcs")));
            }
            FourDlcMatrixReport report = FourDlcSynergyMatrixModel.Audit(observations);
            // Replaying and requiring exact canonical XML rejects all unknown fields, altered results and digests.
            if (!String.Equals(xml, Serialize(report), StringComparison.Ordinal)) throw new FormatException("Noncanonical or inconsistent report.");
            return report;
        }
    }
}
