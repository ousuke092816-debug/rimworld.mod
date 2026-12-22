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
    // Standalone, caller-supplied measurements. Damage is per hit, cycle seconds
    // includes warmup, burst and cooldown, and hit probability is an assumption.
    public enum ArsenalItemKind { Melee, Ranged, Apparel, Building }

    public sealed class ArsenalItemSpec
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public ArsenalItemKind Kind { get; private set; }
        public string Role { get; private set; }
        public double ExpectedRange { get; private set; }
        internal ArsenalItemSpec(string id, string culture, ArsenalItemKind kind, string role, double range)
        { Id = id; Culture = culture; Kind = kind; Role = role; ExpectedRange = range; }
    }

    public sealed class ArsenalMeasurement
    {
        public string Id { get; private set; }
        public double Cost { get; private set; }
        public double DamagePerHit { get; private set; }
        public double HitsPerCycle { get; private set; }
        public double HitProbability { get; private set; }
        public double CycleSeconds { get; private set; }
        public double Range { get; private set; }
        public double Utility { get; private set; }
        public ArsenalMeasurement(string id, double cost, double damagePerHit, double hitsPerCycle,
            double hitProbability, double cycleSeconds, double range, double utility)
        {
            ArsenalTacticalGuard.Text(id, "id");
            ArsenalItemSpec spec = CulturalArsenalTacticalProfileModel.Find(id);
            if (spec == null) throw new ArgumentException("Unknown item.", "id");
            ArsenalTacticalGuard.Number(cost, 0.000001, 1000000000, "cost");
            ArsenalTacticalGuard.Number(damagePerHit, 0, 1000000, "damagePerHit");
            ArsenalTacticalGuard.Number(hitsPerCycle, 0, 10000, "hitsPerCycle");
            ArsenalTacticalGuard.Number(hitProbability, 0, 1, "hitProbability");
            ArsenalTacticalGuard.Number(cycleSeconds, 0, 1000000, "cycleSeconds");
            ArsenalTacticalGuard.Number(range, 0, 10000, "range");
            ArsenalTacticalGuard.Number(utility, 0, 1000000, "utility");
            bool weapon = spec.Kind == ArsenalItemKind.Melee || spec.Kind == ArsenalItemKind.Ranged;
            if (weapon && (damagePerHit <= 0 || hitsPerCycle <= 0 || cycleSeconds < 0.000001 || utility != 0)) throw new ArgumentException("Invalid weapon measurement.");
            if (spec.Kind == ArsenalItemKind.Melee && range != 0) throw new ArgumentException("Melee range must be zero in this model.");
            if (spec.Kind == ArsenalItemKind.Ranged && range <= 0) throw new ArgumentException("Ranged range must be positive.");
            if (!weapon && (damagePerHit != 0 || hitsPerCycle != 0 || hitProbability != 0 || cycleSeconds != 0 || range != 0)) throw new ArgumentException("Non-weapons cannot have weapon measurements.");
            Id = id; Cost = cost; DamagePerHit = damagePerHit; HitsPerCycle = hitsPerCycle;
            HitProbability = hitProbability; CycleSeconds = cycleSeconds; Range = range; Utility = utility;
        }
        public double Dps { get { return CycleSeconds == 0 ? 0 : DamagePerHit * HitsPerCycle * HitProbability / CycleSeconds; } }
        // Utility is a caller-defined score. Compare only comparable roles and units.
        public double CostEfficiency { get { return (CycleSeconds == 0 ? Utility : Dps) / Cost; } }
    }

    public sealed class ArsenalBounds
    {
        public ArsenalItemKind Kind { get; private set; }
        public string Metric { get; private set; }
        public double Minimum { get; private set; }
        public double Maximum { get; private set; }
        public ArsenalBounds(ArsenalItemKind kind, string metric, double minimum, double maximum)
        {
            if (!Enum.IsDefined(typeof(ArsenalItemKind), kind)) throw new ArgumentOutOfRangeException("kind");
            ArsenalTacticalGuard.Text(metric, "metric");
            bool weapon = kind == ArsenalItemKind.Melee || kind == ArsenalItemKind.Ranged;
            if (metric != "Cost" && metric != "Efficiency" && !(weapon && metric == "Dps") && !(kind == ArsenalItemKind.Ranged && metric == "Range") && !(!weapon && metric == "Utility")) throw new ArgumentException("Metric is not applicable.");
            ArsenalTacticalGuard.Number(minimum, 0, 1e30, "minimum");
            ArsenalTacticalGuard.Number(maximum, 0, 1e30, "maximum");
            if (minimum > maximum) throw new ArgumentException("Invalid interval.");
            Kind = kind; Metric = metric; Minimum = minimum; Maximum = maximum;
        }
    }

    public sealed class ArsenalOutlier
    {
        public string Id { get; private set; }
        public string Metric { get; private set; }
        public double Value { get; private set; }
        public double Minimum { get; private set; }
        public double Maximum { get; private set; }
        internal ArsenalOutlier(string id, string metric, double value, double min, double max)
        { Id = id; Metric = metric; Value = value; Minimum = min; Maximum = max; }
    }

    internal static class ArsenalTacticalGuard
    {
        internal static void Text(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid text.", name);
            foreach (char c in value) if (Char.IsControl(c)) throw new ArgumentException("Invalid text.", name);
        }
        internal static void Number(double value, double min, double max, string name)
        { if (Double.IsNaN(value) || Double.IsInfinity(value) || value < min || value > max) throw new ArgumentOutOfRangeException(name); }
        internal static string Format(double value) { return value.ToString("R", CultureInfo.InvariantCulture); }
    }

    public sealed class CulturalArsenalTacticalProfileModel
    {
        private static readonly ReadOnlyCollection<ArsenalItemSpec> catalogue = BuildCatalogue();
        private readonly ReadOnlyCollection<ArsenalMeasurement> measurements;
        private readonly ReadOnlyCollection<ArsenalBounds> bounds;
        private readonly ReadOnlyCollection<string> dlcs;
        public static ReadOnlyCollection<ArsenalItemSpec> Catalogue { get { return catalogue; } }
        public ReadOnlyCollection<ArsenalMeasurement> Measurements { get { return measurements; } }
        public ReadOnlyCollection<ArsenalBounds> Bounds { get { return bounds; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public string Digest { get { return Hash(WritePayload()); } }
        private static ReadOnlyCollection<ArsenalItemSpec> BuildCatalogue()
        {
            string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
            string[] melee = { "Hammer", "Spear", "Maul", "Spear", "Harpoon", "Sword" };
            string[] ranged = { "EchoGun", "Blowgun", "Shotgun", "Bow", "WaterJet", "Rifle" };
            double[] ranges = { 30, 22, 16, 31, 23, 40 };
            string[] rangedRoles = { "Echo", "Blowgun", "Shotgun", "Longbow", "WaterJet", "Sniper" };
            string[,] apparel = { { "Armor", "Mantle" }, { "Coat", "Hood" }, { "Armor", "Mask" }, { "Coat", "Helm" }, { "Coat", "Boots" }, { "Coat", "Goggles" } };
            string[,] buildings = { { "SteleWall", "Archive", "RepairBench", "AnchorLamp" }, { "Greenhouse", "Fence", "Bed", "Vat" }, { "Furnace", "ShieldWall", "Anvil", "Generator" }, { "Watchtower", "Table", "Rack", "Floor" }, { "Purifier", "Seawall", "Basin", "Rack" }, { "Tower", "Signal", "Frame", "Bench" } };
            List<ArsenalItemSpec> items = new List<ArsenalItemSpec>();
            for (int i = 0; i < cultures.Length; i++)
            {
                items.Add(new ArsenalItemSpec("INH_Wep_" + cultures[i] + melee[i], cultures[i], ArsenalItemKind.Melee, "Melee", 0));
                items.Add(new ArsenalItemSpec("INH_Wep_" + cultures[i] + ranged[i], cultures[i], ArsenalItemKind.Ranged, rangedRoles[i], ranges[i]));
                for (int j = 0; j < 2; j++) items.Add(new ArsenalItemSpec("INH_App_" + cultures[i] + apparel[i, j], cultures[i], ArsenalItemKind.Apparel, apparel[i, j], 0));
                for (int j = 0; j < 4; j++) items.Add(new ArsenalItemSpec("INH_Arch_" + cultures[i] + buildings[i, j], cultures[i], ArsenalItemKind.Building, buildings[i, j], 0));
            }
            items.Sort(delegate(ArsenalItemSpec a, ArsenalItemSpec b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            return items.AsReadOnly();
        }
        public static ArsenalItemSpec Find(string id)
        { ArsenalTacticalGuard.Text(id, "id"); foreach (ArsenalItemSpec s in catalogue) if (s.Id == id) return s; return null; }
        public CulturalArsenalTacticalProfileModel(IEnumerable<ArsenalMeasurement> measurements, IEnumerable<ArsenalBounds> bounds, IEnumerable<string> dlcs)
        {
            if (measurements == null || bounds == null || dlcs == null) throw new ArgumentNullException("Inputs must not be null.");
            List<ArsenalMeasurement> m = new List<ArsenalMeasurement>(); HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ArsenalMeasurement item in measurements) { if (item == null || !ids.Add(item.Id)) throw new ArgumentException("Null or duplicate measurement."); m.Add(item); }
            if (m.Count != catalogue.Count) throw new ArgumentException("All 48 catalogue items must be measured.");
            m.Sort(delegate(ArsenalMeasurement a, ArsenalMeasurement b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<ArsenalBounds> bds = new List<ArsenalBounds>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (ArsenalBounds b in bounds)
            {
                if (b == null || !keys.Add(((int)b.Kind).ToString(CultureInfo.InvariantCulture) + ":" + b.Metric)) throw new ArgumentException("Null or duplicate bounds.");
                bds.Add(b);
            }
            bds.Sort(delegate(ArsenalBounds a, ArsenalBounds b) { int n = a.Kind.CompareTo(b.Kind); return n != 0 ? n : StringComparer.Ordinal.Compare(a.Metric, b.Metric); });
            List<string> d = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string name in dlcs)
            {
                ArsenalTacticalGuard.Text(name, "dlcs");
                if ((name != "Royalty" && name != "Ideology" && name != "Biotech" && name != "Odyssey") || !seen.Add(name)) throw new ArgumentException("Unsupported or duplicate DLC.");
                d.Add(name);
            }
            d.Sort(StringComparer.Ordinal); this.measurements = m.AsReadOnly(); this.bounds = bds.AsReadOnly(); this.dlcs = d.AsReadOnly();
        }
        // True only when every applicable kind/metric has an explicit reviewed interval.
        public bool HasCompleteBounds
        {
            get
            {
                string[][] metrics = { new string[] { "Cost", "Dps", "Efficiency" }, new string[] { "Cost", "Dps", "Efficiency", "Range" }, new string[] { "Cost", "Efficiency", "Utility" }, new string[] { "Cost", "Efficiency", "Utility" } };
                for (int i = 0; i < metrics.Length; i++) foreach (string metric in metrics[i])
                {
                    bool found = false; foreach (ArsenalBounds b in bounds) if ((int)b.Kind == i && b.Metric == metric) found = true;
                    if (!found) return false;
                }
                return true;
            }
        }
        public ReadOnlyCollection<ArsenalOutlier> FindOutliers()
        {
            List<ArsenalOutlier> result = new List<ArsenalOutlier>();
            foreach (ArsenalMeasurement m in measurements)
            {
                ArsenalItemSpec spec = Find(m.Id);
                if (spec.Kind == ArsenalItemKind.Ranged && m.Range != spec.ExpectedRange)
                    result.Add(new ArsenalOutlier(m.Id, "ExpectedRange", m.Range, spec.ExpectedRange, spec.ExpectedRange));
                foreach (ArsenalBounds b in bounds)
                {
                    if (b.Kind != spec.Kind) continue;
                    double value = b.Metric == "Cost" ? m.Cost : b.Metric == "Dps" ? m.Dps : b.Metric == "Efficiency" ? m.CostEfficiency : b.Metric == "Range" ? m.Range : m.Utility;
                    if (value < b.Minimum || value > b.Maximum) result.Add(new ArsenalOutlier(m.Id, b.Metric, value, b.Minimum, b.Maximum));
                }
            }
            return result.AsReadOnly();
        }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(new UTF8Encoding(false, true).GetBytes(value));
                StringBuilder result = new StringBuilder(64); foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return result.ToString();
            }
        }
        private string WritePayload() { return WriteXml(false); }
        public string ToXml() { return WriteXml(true); }
        private string WriteXml(bool withDigest)
        {
            StringBuilder s = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(s, settings))
            {
                w.WriteStartElement("arsenal"); w.WriteAttributeString("version", "1");
                if (withDigest) w.WriteAttributeString("sha256", Digest);
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (ArsenalMeasurement m in measurements)
                {
                    w.WriteStartElement("item"); w.WriteAttributeString("id", m.Id);
                    w.WriteAttributeString("cost", ArsenalTacticalGuard.Format(m.Cost)); w.WriteAttributeString("damage", ArsenalTacticalGuard.Format(m.DamagePerHit));
                    w.WriteAttributeString("hits", ArsenalTacticalGuard.Format(m.HitsPerCycle)); w.WriteAttributeString("probability", ArsenalTacticalGuard.Format(m.HitProbability));
                    w.WriteAttributeString("cycle", ArsenalTacticalGuard.Format(m.CycleSeconds)); w.WriteAttributeString("range", ArsenalTacticalGuard.Format(m.Range));
                    w.WriteAttributeString("utility", ArsenalTacticalGuard.Format(m.Utility)); w.WriteEndElement();
                }
                foreach (ArsenalBounds b in bounds)
                {
                    w.WriteStartElement("bound"); w.WriteAttributeString("kind", b.Kind.ToString()); w.WriteAttributeString("metric", b.Metric);
                    w.WriteAttributeString("min", ArsenalTacticalGuard.Format(b.Minimum)); w.WriteAttributeString("max", ArsenalTacticalGuard.Format(b.Maximum)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return s.ToString();
        }
        private static string Attribute(XmlElement e, string name)
        { if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name); return e.GetAttribute(name); }
        private static double ParseNumber(XmlElement e, string name)
        { double value; if (!Double.TryParse(Attribute(e, name), NumberStyles.Float, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid number."); return value; }
        public static CulturalArsenalTacticalProfileModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 1000000 || xml.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid XML input.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader s = new StringReader(xml)) using (XmlReader r = XmlReader.Create(s, settings)) doc.Load(r);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "arsenal" || Attribute(root, "version") != "1") throw new FormatException("Invalid root.");
            string digest = Attribute(root, "sha256");
            List<ArsenalMeasurement> measurements = new List<ArsenalMeasurement>(); List<ArsenalBounds> bounds = new List<ArsenalBounds>(); List<string> dlcs = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Unexpected node.");
                if (e.Name == "dlc") dlcs.Add(Attribute(e, "name"));
                else if (e.Name == "item") measurements.Add(new ArsenalMeasurement(Attribute(e, "id"), ParseNumber(e, "cost"), ParseNumber(e, "damage"), ParseNumber(e, "hits"), ParseNumber(e, "probability"), ParseNumber(e, "cycle"), ParseNumber(e, "range"), ParseNumber(e, "utility")));
                else if (e.Name == "bound")
                {
                    string k = Attribute(e, "kind"); ArsenalItemKind kind;
                    if (!Enum.TryParse<ArsenalItemKind>(k, false, out kind) || !Enum.IsDefined(typeof(ArsenalItemKind), kind) || kind.ToString() != k) throw new FormatException("Invalid kind.");
                    bounds.Add(new ArsenalBounds(kind, Attribute(e, "metric"), ParseNumber(e, "min"), ParseNumber(e, "max")));
                }
                else throw new FormatException("Unexpected element.");
            }
            CulturalArsenalTacticalProfileModel result = new CulturalArsenalTacticalProfileModel(measurements, bounds, dlcs);
            if (!String.Equals(result.Digest, digest, StringComparison.Ordinal) || !String.Equals(result.ToXml(), xml, StringComparison.Ordinal)) throw new FormatException("Digest mismatch or noncanonical XML.");
            return result;
        }
    }
}
