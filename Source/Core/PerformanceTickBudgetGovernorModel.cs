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
    // Costs and budgets are microseconds; plans describe estimates, not elapsed time guarantees.
    public sealed class TickBudgetComponent
    {
        public string Id { get; private set; }
        public string Dlc { get; private set; }
        public int CostMicroseconds { get; private set; }
        public int Priority { get; private set; }
        public int MaxInterval { get; private set; }
        public TickBudgetComponent(string id, string dlc, int costMicroseconds, int priority, int maxInterval)
        {
            if (String.IsNullOrEmpty(id) || id.Trim() != id || id.Length > 128) throw new ArgumentException("Invalid id", "id");
            foreach (char c in id) if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.') throw new ArgumentException("Invalid id", "id");
            if (dlc == null) throw new ArgumentNullException("dlc");
            if (dlc != "Base" && dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Invalid DLC", "dlc");
            if (costMicroseconds < 1 || costMicroseconds > 1000000) throw new ArgumentOutOfRangeException("costMicroseconds");
            if (priority < 1 || priority > 100) throw new ArgumentOutOfRangeException("priority");
            if (maxInterval < 1 || maxInterval > 10000) throw new ArgumentOutOfRangeException("maxInterval");
            Id = id; Dlc = dlc; CostMicroseconds = costMicroseconds; Priority = priority; MaxInterval = maxInterval;
        }
    }

    public sealed class TickBudgetAllocation
    {
        public TickBudgetComponent Component { get; private set; }
        public int Interval { get; private set; }
        public int Phase { get; private set; }
        internal TickBudgetAllocation(TickBudgetComponent component, int interval, int phase) { Component = component; Interval = interval; Phase = phase; }
        public bool IsDue(long tick)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            return tick % Interval == Phase;
        }
    }

    public sealed class PerformanceTickBudgetGovernorModel
    {
        private readonly ReadOnlyCollection<TickBudgetComponent> components;
        public ReadOnlyCollection<TickBudgetComponent> Components { get { return components; } }
        public int BudgetMicroseconds { get; private set; }
        public int ObservedTpsMilli { get; private set; }
        public PerformanceTickBudgetGovernorModel(IEnumerable<TickBudgetComponent> source, int budgetMicroseconds, int observedTpsMilli)
        {
            if (source == null) throw new ArgumentNullException("source");
            if (budgetMicroseconds < 1 || budgetMicroseconds > 16666) throw new ArgumentOutOfRangeException("budgetMicroseconds");
            if (observedTpsMilli < 1 || observedTpsMilli > 60000) throw new ArgumentOutOfRangeException("observedTpsMilli");
            List<TickBudgetComponent> list = new List<TickBudgetComponent>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (TickBudgetComponent c in source) { if (c == null) throw new ArgumentException("Null component", "source"); if (!ids.Add(c.Id)) throw new ArgumentException("Duplicate id", "source"); list.Add(c); if (list.Count > 10000) throw new ArgumentException("Too many components", "source"); }
            if (list.Count == 0) throw new ArgumentException("No components", "source");
            list.Sort(delegate(TickBudgetComponent a, TickBudgetComponent b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            components = list.AsReadOnly(); BudgetMicroseconds = budgetMicroseconds; ObservedTpsMilli = observedTpsMilli;
        }
        // Low TPS proportionally reduces the effective budget. Priority controls which intervals grow first.
        public ReadOnlyCollection<TickBudgetAllocation> Allocate(out bool fitsBudget)
        {
            decimal budget = (decimal)BudgetMicroseconds * ObservedTpsMilli / 60000m;
            int n = components.Count; int[] intervals = new int[n]; decimal total = 0m;
            for (int i = 0; i < n; i++) { intervals[i] = 1; total += components[i].CostMicroseconds; }
            while (total > budget)
            {
                int best = -1; decimal bestScore = -1m;
                for (int i = 0; i < n; i++)
                {
                    TickBudgetComponent c = components[i]; int k = intervals[i];
                    if (k >= c.MaxInterval) continue;
                    decimal score = ((decimal)c.CostMicroseconds / k / (k + 1)) / c.Priority;
                    if (score > bestScore) { bestScore = score; best = i; }
                }
                if (best < 0) break;
                int old = intervals[best]; total -= (decimal)components[best].CostMicroseconds / old / (old + 1); intervals[best]++;
            }
            fitsBudget = total <= budget;
            List<TickBudgetAllocation> result = new List<TickBudgetAllocation>();
            for (int i = 0; i < n; i++) result.Add(new TickBudgetAllocation(components[i], intervals[i], i % intervals[i]));
            return result.AsReadOnly();
        }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("governor"); w.WriteAttributeString("budget", Number(BudgetMicroseconds)); w.WriteAttributeString("tpsMilli", Number(ObservedTpsMilli));
                foreach (TickBudgetComponent c in components) { w.WriteStartElement("component"); w.WriteAttributeString("id", c.Id); w.WriteAttributeString("dlc", c.Dlc); w.WriteAttributeString("cost", Number(c.CostMicroseconds)); w.WriteAttributeString("priority", Number(c.Priority)); w.WriteAttributeString("maxInterval", Number(c.MaxInterval)); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 hash = SHA256.Create()) { byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(); foreach (byte v in bytes) b.Append(v.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute");
        }
        private static int ParseNumber(string s) { int v; if (!Int32.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out v) || Number(v) != s) throw new FormatException("Invalid number"); return v; }
        public static PerformanceTickBudgetGovernorModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 4000000) throw new ArgumentException("Invalid XML length", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid root"); Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot");
            XmlElement body = (XmlElement)root.FirstChild; if (body.Name != "governor") throw new FormatException("Invalid governor"); Attributes(body, "budget", "tpsMilli");
            List<TickBudgetComponent> list = new List<TickBudgetComponent>();
            foreach (XmlNode node in body.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "component" || e.HasChildNodes) throw new FormatException("Invalid component");
                Attributes(e, "id", "dlc", "cost", "priority", "maxInterval");
                list.Add(new TickBudgetComponent(e.GetAttribute("id"), e.GetAttribute("dlc"), ParseNumber(e.GetAttribute("cost")), ParseNumber(e.GetAttribute("priority")), ParseNumber(e.GetAttribute("maxInterval"))));
            }
            PerformanceTickBudgetGovernorModel model = new PerformanceTickBudgetGovernorModel(list, ParseNumber(body.GetAttribute("budget")), ParseNumber(body.GetAttribute("tpsMilli")));
            if (!String.Equals(root.GetAttribute("digest"), model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch");
            return model;
        }
    }
}
