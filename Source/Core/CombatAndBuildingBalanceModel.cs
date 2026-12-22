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
    // Bounds must be supplied from a reviewed, version-specific baseline. The catalogue
    // deliberately does not contain most combat, apparel, or building statistics.
    public sealed class BalanceEnvelope
    {
        public CultureContentKind Kind { get; private set; }
        public TechTierLevel Tier { get; private set; }
        public string Metric { get; private set; }
        public double Minimum { get; private set; }
        public double Maximum { get; private set; }
        public BalanceEnvelope(CultureContentKind kind, TechTierLevel tier, string metric, double minimum, double maximum)
        {
            if (!Enum.IsDefined(typeof(CultureContentKind), kind) || !Enum.IsDefined(typeof(TechTierLevel), tier) || String.IsNullOrEmpty(metric) || !Finite(minimum) || !Finite(maximum) || minimum > maximum) throw new ArgumentException("Invalid envelope.");
            Kind = kind; Tier = tier; Metric = metric; Minimum = minimum; Maximum = maximum;
        }
        internal static bool Finite(double x) { return !Double.IsNaN(x) && !Double.IsInfinity(x); }
    }

    public sealed class BalanceMeasurement
    {
        public string DefName { get; private set; }
        public string Metric { get; private set; }
        public double Value { get; private set; }
        public BalanceMeasurement(string defName, string metric, double value)
        {
            if (String.IsNullOrEmpty(defName) || String.IsNullOrEmpty(metric) || !BalanceEnvelope.Finite(value)) throw new ArgumentException("Invalid measurement.");
            DefName = defName; Metric = metric; Value = value;
        }
    }

    public sealed class BalanceAuditEntry
    {
        public string DefName { get; internal set; }
        public string Culture { get; internal set; }
        public string Metric { get; internal set; }
        public string Status { get; internal set; }
        public string Value { get; internal set; }
        public string Minimum { get; internal set; }
        public string Maximum { get; internal set; }
    }

    public sealed class BalanceAuditReport
    {
        public ReadOnlyCollection<BalanceAuditEntry> Entries { get; private set; }
        public bool Passed { get; private set; }
        public string StateDigest { get { return BalanceAuditXmlCodec.Digest(this); } }
        internal BalanceAuditReport(List<BalanceAuditEntry> entries)
        {
            // Per-metric checks alone do not establish six-culture balance or
            // complete catalogue coverage. Do not report an overall pass yet.
            Entries = entries.AsReadOnly(); Passed = false;
        }
    }

    public static class CombatAndBuildingBalanceModel
    {
        private static readonly string[][] Metrics = new string[][] {
            new string[] { "HitPoints", "BuildCost", "Beauty", "Utility", "MarketValue" },
            new string[] { "Dps", "ArmorPenetration", "Range", "Cooldown", "ValuePerDps" },
            new string[] { "SharpArmor", "BluntArmor", "HeatArmor", "Mass", "ColdInsulation", "HeatInsulation", "WorkPerValue" },
            new string[] { "SilverPerKg", "Mass", "MarketValue" }
        };
        private static string Key(string a, string b) { return a + "\n" + b; }
        private static string EnvelopeKey(CultureContentKind kind, TechTierLevel tier, string metric) { return ((int)kind).ToString(CultureInfo.InvariantCulture) + ":" + ((int)tier).ToString(CultureInfo.InvariantCulture) + ":" + metric; }
        private static string Number(double value) { return value.ToString("R", CultureInfo.InvariantCulture); }
        private static bool HasMetric(CultureContentKind kind, string metric) { return Array.IndexOf(Metrics[(int)kind], metric) >= 0; }
        public static BalanceAuditReport Audit(IEnumerable<CultureContentItem> catalogue, IEnumerable<BalanceMeasurement> measurements, IEnumerable<BalanceEnvelope> envelopes)
        {
            if (catalogue == null || measurements == null || envelopes == null) throw new ArgumentNullException();
            List<CultureContentItem> items = new List<CultureContentItem>(catalogue);
            CultureContentCatalogueEngine.ValidateCatalogue(items);
            items.Sort(delegate(CultureContentItem a, CultureContentItem b) { return StringComparer.Ordinal.Compare(a.DefName, b.DefName); });
            Dictionary<string, CultureContentItem> byName = new Dictionary<string, CultureContentItem>(StringComparer.Ordinal);
            foreach (CultureContentItem item in items) byName.Add(item.DefName, item);
            Dictionary<string, double> data = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (BalanceMeasurement m in measurements)
            {
                CultureContentItem item;
                if (m == null || !byName.TryGetValue(m.DefName, out item) || !HasMetric(item.Kind, m.Metric)) throw new ArgumentException("Unknown measurement.");
                if (IsDerived(item.Kind, m.Metric) || !data.TryAddCompat(Key(m.DefName, m.Metric), m.Value)) throw new ArgumentException("Duplicate or derived measurement.");
            }
            Dictionary<string, BalanceEnvelope> bounds = new Dictionary<string, BalanceEnvelope>(StringComparer.Ordinal);
            foreach (BalanceEnvelope e in envelopes)
            {
                if (e == null || !HasMetric(e.Kind, e.Metric)) throw new ArgumentException("Unknown envelope.");
                string key = EnvelopeKey(e.Kind, e.Tier, e.Metric);
                if (bounds.ContainsKey(key)) throw new ArgumentException("Duplicate envelope.");
                bounds.Add(key, e);
            }
            List<BalanceAuditEntry> result = new List<BalanceAuditEntry>();
            foreach (CultureContentItem item in items)
                foreach (string metric in Metrics[(int)item.Kind])
                {
                    double value; bool has = TryValue(item, metric, data, out value);
                    BalanceEnvelope e; bool hasBounds = bounds.TryGetValue(EnvelopeKey(item.Kind, item.Tier, metric), out e);
                    BalanceAuditEntry entry = new BalanceAuditEntry();
                    entry.DefName = item.DefName; entry.Culture = item.CultureKey; entry.Metric = metric;
                    entry.Value = has ? Number(value) : ""; entry.Minimum = hasBounds ? Number(e.Minimum) : ""; entry.Maximum = hasBounds ? Number(e.Maximum) : "";
                    entry.Status = !has ? "MissingMeasurement" : !hasBounds ? "MissingEnvelope" : value < e.Minimum ? "Below" : value > e.Maximum ? "Above" : "Pass";
                    result.Add(entry);
                }
            return new BalanceAuditReport(result);
        }
        private static bool TryAddCompat(this Dictionary<string, double> d, string key, double value) { if (d.ContainsKey(key)) return false; d.Add(key, value); return true; }
        private static bool IsDerived(CultureContentKind kind, string metric)
        {
            return metric == "MarketValue" || metric == "Mass" || metric == "HitPoints" || metric == "BuildCost" || metric == "WorkPerValue" || metric == "SilverPerKg" || metric == "ValuePerDps";
        }
        private static bool TryValue(CultureContentItem i, string metric, Dictionary<string, double> data, out double value)
        {
            value = 0;
            if (metric == "MarketValue") value = i.MarketValueSilver;
            else if (metric == "Mass") value = i.MassKg;
            else if (metric == "HitPoints") value = i.HitPoints;
            else if (metric == "BuildCost") { foreach (MaterialCostEntry c in i.Costs) value += c.Count; }
            else if (metric == "WorkPerValue") value = (double)i.WorkToMake / i.MarketValueSilver;
            else if (metric == "SilverPerKg") value = i.MarketValueSilver / (double)i.MassKg;
            else if (metric == "ValuePerDps") { double dps; if (!data.TryGetValue(Key(i.DefName, "Dps"), out dps) || dps <= 0) return false; value = i.MarketValueSilver / dps; }
            else return data.TryGetValue(Key(i.DefName, metric), out value);
            return BalanceEnvelope.Finite(value);
        }
    }

    public static class BalanceAuditXmlCodec
    {
        private static string Canonical(BalanceAuditReport report)
        {
            StringBuilder b = new StringBuilder();
            foreach (BalanceAuditEntry e in report.Entries)
                foreach (string s in new string[] { e.DefName, e.Culture, e.Metric, e.Status, e.Value, e.Minimum, e.Maximum }) b.Append(s.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(s);
            return b.ToString();
        }
        internal static string Digest(BalanceAuditReport report)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Canonical(report)));
                StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
            }
        }
        public static string Write(BalanceAuditReport report)
        {
            if (report == null) throw new ArgumentNullException("report");
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("BalanceAuditReport"); w.WriteAttributeString("StateDigest", report.StateDigest);
                foreach (BalanceAuditEntry e in report.Entries)
                {
                    w.WriteStartElement("Entry");
                    foreach (string s in new string[] { e.DefName, e.Culture, e.Metric, e.Status, e.Value, e.Minimum, e.Maximum }) w.WriteElementString("Field", s);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static BalanceAuditReport Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader r = XmlReader.Create(new StringReader(xml), settings)) doc.Load(r);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "BalanceAuditReport" || root.NamespaceURI.Length != 0 || root.Attributes.Count != 1 || !root.HasAttribute("StateDigest")) throw new XmlException("Invalid report root.");
            List<BalanceAuditEntry> entries = new List<BalanceAuditEntry>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "Entry" || element.NamespaceURI.Length != 0 || element.Attributes.Count != 0 || element.ChildNodes.Count != 7) throw new XmlException("Invalid entry.");
                string[] fields = new string[7];
                for (int n = 0; n < fields.Length; n++)
                {
                    XmlElement field = element.ChildNodes[n] as XmlElement;
                    if (field == null || field.Name != "Field" || field.NamespaceURI.Length != 0 || field.Attributes.Count != 0 || (field.HasChildNodes && (field.ChildNodes.Count != 1 || field.FirstChild.NodeType != XmlNodeType.Text))) throw new XmlException("Invalid field.");
                    fields[n] = field.InnerText;
                }
                entries.Add(new BalanceAuditEntry { DefName = fields[0], Culture = fields[1], Metric = fields[2], Status = fields[3], Value = fields[4], Minimum = fields[5], Maximum = fields[6] });
            }
            BalanceAuditReport report = new BalanceAuditReport(entries);
            if (report.StateDigest != root.GetAttribute("StateDigest") || Write(report) != xml) throw new XmlException("Noncanonical or altered report.");
            return report;
        }
    }
}
