using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Temperatures are degrees C, armor and work penalty are fractions, cost is
    // caller-supplied currency, and utility is a caller-defined comparable score.
    public enum CulturalApparelBodyPart { Head, Neck, Torso, Arms, Hands, Legs, Feet }

    public sealed class CulturalApparelProtection
    {
        public CulturalApparelBodyPart Part { get; private set; }
        public decimal Sharp { get; private set; }
        public decimal Blunt { get; private set; }
        public decimal Heat { get; private set; }

        public CulturalApparelProtection(CulturalApparelBodyPart part, decimal sharp, decimal blunt, decimal heat)
        {
            if (!Enum.IsDefined(typeof(CulturalApparelBodyPart), part)) throw new ArgumentOutOfRangeException("part");
            CulturalApparelClimateAndArmorModel.Range(sharp, 0, 2, "sharp");
            CulturalApparelClimateAndArmorModel.Range(blunt, 0, 2, "blunt");
            CulturalApparelClimateAndArmorModel.Range(heat, 0, 2, "heat");
            Part = part; Sharp = sharp; Blunt = blunt; Heat = heat;
        }
    }

    public sealed class CulturalApparelMeasurement
    {
        private readonly ReadOnlyCollection<CulturalApparelProtection> protections;
        public string Id { get; private set; }
        public decimal MinimumTemperature { get; private set; }
        public decimal MaximumTemperature { get; private set; }
        public decimal WorkPenalty { get; private set; }
        public decimal Cost { get; private set; }
        public decimal Utility { get; private set; }
        public decimal UtilityPerCost { get { return Utility / Cost; } }
        public ReadOnlyCollection<CulturalApparelProtection> Protections { get { return protections; } }

        public CulturalApparelMeasurement(string id, decimal minimumTemperature, decimal maximumTemperature,
            decimal workPenalty, decimal cost, decimal utility, IEnumerable<CulturalApparelProtection> protections)
        {
            CulturalApparelClimateAndArmorModel.ValidateId(id);
            CulturalApparelClimateAndArmorModel.Range(minimumTemperature, -200, 200, "minimumTemperature");
            CulturalApparelClimateAndArmorModel.Range(maximumTemperature, -200, 200, "maximumTemperature");
            if (minimumTemperature > maximumTemperature) throw new ArgumentException("Temperature interval is reversed.");
            CulturalApparelClimateAndArmorModel.Range(workPenalty, 0, 1, "workPenalty");
            CulturalApparelClimateAndArmorModel.Range(cost, 0.000001m, 1000000000m, "cost");
            CulturalApparelClimateAndArmorModel.Range(utility, 0, 1000000000m, "utility");
            if (protections == null) throw new ArgumentNullException("protections");
            List<CulturalApparelProtection> copy = new List<CulturalApparelProtection>();
            HashSet<CulturalApparelBodyPart> seen = new HashSet<CulturalApparelBodyPart>();
            foreach (CulturalApparelProtection p in protections)
            {
                if (p == null || !seen.Add(p.Part)) throw new ArgumentException("Null or duplicate body part.", "protections");
                copy.Add(p);
            }
            if (copy.Count == 0) throw new ArgumentException("At least one body part is required.", "protections");
            copy.Sort(delegate(CulturalApparelProtection a, CulturalApparelProtection b) { return a.Part.CompareTo(b.Part); });
            this.protections = copy.AsReadOnly();
            Id = id; MinimumTemperature = minimumTemperature; MaximumTemperature = maximumTemperature;
            WorkPenalty = workPenalty; Cost = cost; Utility = utility;
        }
    }

    // A finding is relative to explicit caller-provided criteria, not a game balance verdict.
    public sealed class CulturalApparelCriteria
    {
        public decimal RequiredCold { get; private set; }
        public decimal RequiredHeat { get; private set; }
        public decimal MaximumWorkPenalty { get; private set; }
        public decimal MinimumSharp { get; private set; }
        public decimal MinimumBlunt { get; private set; }
        public decimal MinimumHeatArmor { get; private set; }
        public decimal MinimumEfficiency { get; private set; }
        public decimal MaximumEfficiency { get; private set; }
        public CulturalApparelCriteria(decimal requiredCold, decimal requiredHeat, decimal maximumWorkPenalty,
            decimal minimumSharp, decimal minimumBlunt, decimal minimumHeatArmor, decimal minimumEfficiency, decimal maximumEfficiency)
        {
            CulturalApparelClimateAndArmorModel.Range(requiredCold, -200, 200, "requiredCold");
            CulturalApparelClimateAndArmorModel.Range(requiredHeat, -200, 200, "requiredHeat");
            if (requiredCold > requiredHeat) throw new ArgumentException("Required temperature interval is reversed.");
            CulturalApparelClimateAndArmorModel.Range(maximumWorkPenalty, 0, 1, "maximumWorkPenalty");
            CulturalApparelClimateAndArmorModel.Range(minimumSharp, 0, 2, "minimumSharp");
            CulturalApparelClimateAndArmorModel.Range(minimumBlunt, 0, 2, "minimumBlunt");
            CulturalApparelClimateAndArmorModel.Range(minimumHeatArmor, 0, 2, "minimumHeatArmor");
            CulturalApparelClimateAndArmorModel.Range(minimumEfficiency, 0, 1000000000000000m, "minimumEfficiency");
            CulturalApparelClimateAndArmorModel.Range(maximumEfficiency, 0, 1000000000000000m, "maximumEfficiency");
            if (minimumEfficiency > maximumEfficiency) throw new ArgumentException("Efficiency interval is reversed.");
            RequiredCold = requiredCold; RequiredHeat = requiredHeat; MaximumWorkPenalty = maximumWorkPenalty;
            MinimumSharp = minimumSharp; MinimumBlunt = minimumBlunt; MinimumHeatArmor = minimumHeatArmor;
            MinimumEfficiency = minimumEfficiency; MaximumEfficiency = maximumEfficiency;
        }
    }

    public sealed class CulturalApparelFinding
    {
        public string Id { get; private set; }
        public string Metric { get; private set; }
        public CulturalApparelBodyPart? Part { get; private set; }
        public decimal Actual { get; private set; }
        public decimal Limit { get; private set; }
        internal CulturalApparelFinding(string id, string metric, CulturalApparelBodyPart? part, decimal actual, decimal limit)
        { Id = id; Metric = metric; Part = part; Actual = actual; Limit = limit; }
    }

    public sealed class CulturalApparelClimateAndArmorModel
    {
        private static readonly string[] ids = {
            "INH_App_StarmoundArmor", "INH_App_StarmoundMantle", "INH_App_IrontreeCoat", "INH_App_IrontreeHood",
            "INH_App_ForgeArmor", "INH_App_ForgeMask", "INH_App_WhitecrownCoat", "INH_App_WhitecrownHelm",
            "INH_App_TideringCoat", "INH_App_TideringBoots", "INH_App_SkymarkCoat", "INH_App_SkymarkGoggles" };
        private readonly ReadOnlyCollection<CulturalApparelMeasurement> measurements;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<CulturalApparelMeasurement> Measurements { get { return measurements; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public string Digest { get { return Hash(WriteXml(false, null)); } }

        internal static void Range(decimal value, decimal min, decimal max, string name)
        { if (value < min || value > max) throw new ArgumentOutOfRangeException(name); }
        internal static void ValidateId(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            foreach (string candidate in ids) if (id == candidate) return;
            throw new ArgumentException("Unknown apparel ID.", "id");
        }
        public static ReadOnlyCollection<string> Catalogue
        { get { return new List<string>(ids).AsReadOnly(); } }

        public CulturalApparelClimateAndArmorModel(IEnumerable<CulturalApparelMeasurement> measurements, IEnumerable<string> dlcs)
        {
            if (measurements == null) throw new ArgumentNullException("measurements");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<CulturalApparelMeasurement> m = new List<CulturalApparelMeasurement>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (CulturalApparelMeasurement item in measurements)
            {
                if (item == null || !seen.Add(item.Id)) throw new ArgumentException("Null or duplicate measurement.", "measurements");
                m.Add(item);
            }
            if (m.Count != ids.Length) throw new ArgumentException("All twelve apparel items are required.", "measurements");
            m.Sort(delegate(CulturalApparelMeasurement a, CulturalApparelMeasurement b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> d = new List<string>(); seen.Clear();
            foreach (string name in dlcs)
            {
                if (name == null) throw new ArgumentNullException("dlcs");
                if ((name != "Royalty" && name != "Ideology" && name != "Biotech" && name != "Odyssey") || !seen.Add(name))
                    throw new ArgumentException("Unsupported or duplicate DLC.", "dlcs");
                d.Add(name);
            }
            d.Sort(StringComparer.Ordinal);
            this.measurements = m.AsReadOnly(); this.dlcs = d.AsReadOnly();
        }

        public ReadOnlyCollection<CulturalApparelFinding> Evaluate(CulturalApparelCriteria criteria)
        {
            if (criteria == null) throw new ArgumentNullException("criteria");
            List<CulturalApparelFinding> findings = new List<CulturalApparelFinding>();
            foreach (CulturalApparelMeasurement m in measurements)
            {
                if (m.MinimumTemperature > criteria.RequiredCold) findings.Add(new CulturalApparelFinding(m.Id, "Cold", null, m.MinimumTemperature, criteria.RequiredCold));
                if (m.MaximumTemperature < criteria.RequiredHeat) findings.Add(new CulturalApparelFinding(m.Id, "Heat", null, m.MaximumTemperature, criteria.RequiredHeat));
                if (m.WorkPenalty > criteria.MaximumWorkPenalty) findings.Add(new CulturalApparelFinding(m.Id, "WorkPenalty", null, m.WorkPenalty, criteria.MaximumWorkPenalty));
                if (m.UtilityPerCost < criteria.MinimumEfficiency) findings.Add(new CulturalApparelFinding(m.Id, "EfficiencyMinimum", null, m.UtilityPerCost, criteria.MinimumEfficiency));
                if (m.UtilityPerCost > criteria.MaximumEfficiency) findings.Add(new CulturalApparelFinding(m.Id, "EfficiencyMaximum", null, m.UtilityPerCost, criteria.MaximumEfficiency));
                foreach (CulturalApparelProtection p in m.Protections)
                {
                    if (p.Sharp < criteria.MinimumSharp) findings.Add(new CulturalApparelFinding(m.Id, "Sharp", p.Part, p.Sharp, criteria.MinimumSharp));
                    if (p.Blunt < criteria.MinimumBlunt) findings.Add(new CulturalApparelFinding(m.Id, "Blunt", p.Part, p.Blunt, criteria.MinimumBlunt));
                    if (p.Heat < criteria.MinimumHeatArmor) findings.Add(new CulturalApparelFinding(m.Id, "HeatArmor", p.Part, p.Heat, criteria.MinimumHeatArmor));
                }
            }
            return findings.AsReadOnly();
        }

        private static string Number(decimal n) { return n.ToString("0.############################", System.Globalization.CultureInfo.InvariantCulture); }
        private static void Attr(XmlWriter writer, string name, decimal value) { writer.WriteAttributeString(name, Number(value)); }
        private string WriteXml(bool includeDigest, string digest)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("culturalApparel"); w.WriteAttributeString("version", "1");
                if (includeDigest) w.WriteAttributeString("sha256", digest);
                w.WriteStartElement("dlcs"); foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("measurements");
                foreach (CulturalApparelMeasurement m in measurements)
                {
                    w.WriteStartElement("apparel"); w.WriteAttributeString("id", m.Id); Attr(w, "minTemperature", m.MinimumTemperature); Attr(w, "maxTemperature", m.MaximumTemperature);
                    Attr(w, "workPenalty", m.WorkPenalty); Attr(w, "cost", m.Cost); Attr(w, "utility", m.Utility);
                    foreach (CulturalApparelProtection p in m.Protections)
                    { w.WriteStartElement("protection"); w.WriteAttributeString("part", p.Part.ToString()); Attr(w, "sharp", p.Sharp); Attr(w, "blunt", p.Blunt); Attr(w, "heat", p.Heat); w.WriteEndElement(); }
                    w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string payload)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string ToXml() { return WriteXml(true, Digest); }

        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes on " + e.Name);
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute " + name);
        }
        private static List<XmlElement> Children(XmlElement e)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode node in e.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child != null) result.Add(child);
                else if (node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Unexpected XML content.");
            }
            return result;
        }
        private static decimal DecimalAttribute(XmlElement e, string name)
        { return XmlConvert.ToDecimal(e.GetAttribute(name)); }
        public static CulturalApparelClimateAndArmorModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is empty.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            foreach (XmlNode node in document.ChildNodes)
                if (node.NodeType != XmlNodeType.Element && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace) throw new FormatException("Unexpected document content.");
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "culturalApparel" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root.");
            Attributes(root, "version", "sha256"); if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            string digest = root.GetAttribute("sha256");
            List<XmlElement> groups = Children(root);
            if (groups.Count != 2 || groups[0].Name != "dlcs" || groups[1].Name != "measurements") throw new FormatException("Invalid groups.");
            Attributes(groups[0]); Attributes(groups[1]);
            List<string> d = new List<string>();
            foreach (XmlElement e in Children(groups[0]))
            { if (e.Name != "dlc") throw new FormatException("Invalid DLC element."); Attributes(e, "name"); if (Children(e).Count != 0) throw new FormatException("Invalid DLC content."); d.Add(e.GetAttribute("name")); }
            List<CulturalApparelMeasurement> m = new List<CulturalApparelMeasurement>();
            foreach (XmlElement e in Children(groups[1]))
            {
                if (e.Name != "apparel") throw new FormatException("Invalid apparel element.");
                Attributes(e, "id", "minTemperature", "maxTemperature", "workPenalty", "cost", "utility");
                List<CulturalApparelProtection> parts = new List<CulturalApparelProtection>();
                foreach (XmlElement p in Children(e))
                {
                    if (p.Name != "protection") throw new FormatException("Invalid protection element.");
                    Attributes(p, "part", "sharp", "blunt", "heat"); if (Children(p).Count != 0) throw new FormatException("Invalid protection content.");
                    CulturalApparelBodyPart part; string name = p.GetAttribute("part");
                    if (!Enum.TryParse<CulturalApparelBodyPart>(name, false, out part) || !Enum.IsDefined(typeof(CulturalApparelBodyPart), part) || part.ToString() != name) throw new FormatException("Invalid body part.");
                    parts.Add(new CulturalApparelProtection(part, DecimalAttribute(p, "sharp"), DecimalAttribute(p, "blunt"), DecimalAttribute(p, "heat")));
                }
                m.Add(new CulturalApparelMeasurement(e.GetAttribute("id"), DecimalAttribute(e, "minTemperature"), DecimalAttribute(e, "maxTemperature"), DecimalAttribute(e, "workPenalty"), DecimalAttribute(e, "cost"), DecimalAttribute(e, "utility"), parts));
            }
            CulturalApparelClimateAndArmorModel model = new CulturalApparelClimateAndArmorModel(m, d);
            if (!String.Equals(digest, model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
