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
    // Limits are caller supplied compatibility policy, not native game constants.
    public sealed class HarGraphicsRange
    {
        public double Min { get; private set; }
        public double Max { get; private set; }
        public HarGraphicsRange(double min, double max)
        {
            HarAlienRaceGraphicsCompatModel.Finite(min, "min");
            HarAlienRaceGraphicsCompatModel.Finite(max, "max");
            if (min > max) throw new ArgumentException("Inverted range.");
            Min = min; Max = max;
        }
        public bool Contains(double value) { return value >= Min && value <= Max; }
    }

    public sealed class HarGraphicsProfile
    {
        public string Id { get; private set; }
        public string Dlc { get; private set; }
        public string CrownType { get; private set; }
        public double DrawWidth { get; private set; }
        public double DrawHeight { get; private set; }
        public double HeadX { get; private set; }
        public double HeadY { get; private set; }
        public double BodyX { get; private set; }
        public double BodyY { get; private set; }
        public double ApparelFit { get; private set; }
        public HarGraphicsProfile(string id, string dlc, string crownType, double drawWidth, double drawHeight, double headX, double headY, double bodyX, double bodyY, double apparelFit)
        {
            HarAlienRaceGraphicsCompatModel.Identifier(id, "id");
            HarAlienRaceGraphicsCompatModel.Identifier(crownType, "crownType");
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlc");
            HarAlienRaceGraphicsCompatModel.Finite(drawWidth, "drawWidth"); HarAlienRaceGraphicsCompatModel.Finite(drawHeight, "drawHeight");
            HarAlienRaceGraphicsCompatModel.Finite(headX, "headX"); HarAlienRaceGraphicsCompatModel.Finite(headY, "headY");
            HarAlienRaceGraphicsCompatModel.Finite(bodyX, "bodyX"); HarAlienRaceGraphicsCompatModel.Finite(bodyY, "bodyY"); HarAlienRaceGraphicsCompatModel.Finite(apparelFit, "apparelFit");
            if (drawWidth <= 0 || drawHeight <= 0 || apparelFit < 0) throw new ArgumentOutOfRangeException("drawWidth", "Draw dimensions must be positive and apparel fit nonnegative.");
            Id = id; Dlc = dlc; CrownType = crownType; DrawWidth = drawWidth; DrawHeight = drawHeight;
            HeadX = headX; HeadY = headY; BodyX = bodyX; BodyY = bodyY; ApparelFit = apparelFit;
        }
    }

    public sealed class HarAlienRaceGraphicsCompatModel
    {
        private readonly ReadOnlyCollection<HarGraphicsProfile> profiles;
        private readonly ReadOnlyCollection<string> crowns;
        public IList<HarGraphicsProfile> Profiles { get { return profiles; } }
        public IList<string> CrownTypes { get { return crowns; } }
        public HarGraphicsRange DrawWidth { get; private set; }
        public HarGraphicsRange DrawHeight { get; private set; }
        public HarGraphicsRange HeadX { get; private set; }
        public HarGraphicsRange HeadY { get; private set; }
        public HarGraphicsRange BodyX { get; private set; }
        public HarGraphicsRange BodyY { get; private set; }
        public HarGraphicsRange ApparelFit { get; private set; }
        public HarAlienRaceGraphicsCompatModel(IEnumerable<string> crownTypes, IEnumerable<HarGraphicsProfile> items, HarGraphicsRange drawWidth, HarGraphicsRange drawHeight, HarGraphicsRange headX, HarGraphicsRange headY, HarGraphicsRange bodyX, HarGraphicsRange bodyY, HarGraphicsRange apparelFit)
        {
            if (crownTypes == null || items == null || drawWidth == null || drawHeight == null || headX == null || headY == null || bodyX == null || bodyY == null || apparelFit == null) throw new ArgumentNullException("Input cannot be null.");
            if (drawWidth.Min <= 0 || drawHeight.Min <= 0 || apparelFit.Min < 0) throw new ArgumentOutOfRangeException("drawWidth", "Invalid policy range.");
            List<string> c = new List<string>(); HashSet<string> cs = new HashSet<string>(StringComparer.Ordinal);
            foreach (string crown in crownTypes) { Identifier(crown, "crownTypes"); if (!cs.Add(crown)) throw new ArgumentException("Duplicate crown."); c.Add(crown); }
            if (c.Count == 0) throw new ArgumentException("No crowns.");
            List<HarGraphicsProfile> p = new List<HarGraphicsProfile>(); HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (HarGraphicsProfile item in items)
            {
                if (item == null) throw new ArgumentException("Null profile.");
                if (!ids.Add(item.Id)) throw new ArgumentException("Duplicate profile.");
                if (!cs.Contains(item.CrownType) || !drawWidth.Contains(item.DrawWidth) || !drawHeight.Contains(item.DrawHeight) || !headX.Contains(item.HeadX) || !headY.Contains(item.HeadY) || !bodyX.Contains(item.BodyX) || !bodyY.Contains(item.BodyY) || !apparelFit.Contains(item.ApparelFit)) throw new ArgumentException("Profile outside compatibility policy.");
                p.Add(item);
            }
            if (p.Count == 0) throw new ArgumentException("No profiles.");
            c.Sort(StringComparer.Ordinal); p.Sort(delegate(HarGraphicsProfile a, HarGraphicsProfile b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            crowns = c.AsReadOnly(); profiles = p.AsReadOnly(); DrawWidth = drawWidth; DrawHeight = drawHeight; HeadX = headX; HeadY = headY; BodyX = bodyX; BodyY = bodyY; ApparelFit = apparelFit;
        }
        internal static void Finite(double value, string name) { if (Double.IsNaN(value) || Double.IsInfinity(value)) throw new ArgumentOutOfRangeException(name); }
        internal static void Identifier(string value, string name)
        {
            if (String.IsNullOrEmpty(value) || value.Trim() != value) throw new ArgumentException("Invalid identifier.", name);
            foreach (char ch in value) if (Char.IsControl(ch)) throw new ArgumentException("Invalid identifier.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        private static string Number(double n) { if (n == 0) n = 0; return n.ToString("R", CultureInfo.InvariantCulture); }
        private static void Range(XmlWriter w, string name, HarGraphicsRange range) { w.WriteStartElement("range"); w.WriteAttributeString("name", name); w.WriteAttributeString("min", Number(range.Min)); w.WriteAttributeString("max", Number(range.Max)); w.WriteEndElement(); }
        public string ToXml()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("harGraphics"); w.WriteAttributeString("version", "1");
                Range(w, "drawWidth", DrawWidth); Range(w, "drawHeight", DrawHeight); Range(w, "headX", HeadX); Range(w, "headY", HeadY); Range(w, "bodyX", BodyX); Range(w, "bodyY", BodyY); Range(w, "apparelFit", ApparelFit);
                foreach (string c in crowns) { w.WriteStartElement("crown"); w.WriteAttributeString("id", c); w.WriteEndElement(); }
                foreach (HarGraphicsProfile p in profiles)
                {
                    w.WriteStartElement("profile"); w.WriteAttributeString("id", p.Id); w.WriteAttributeString("dlc", p.Dlc); w.WriteAttributeString("crown", p.CrownType);
                    w.WriteAttributeString("drawWidth", Number(p.DrawWidth)); w.WriteAttributeString("drawHeight", Number(p.DrawHeight)); w.WriteAttributeString("headX", Number(p.HeadX)); w.WriteAttributeString("headY", Number(p.HeadY)); w.WriteAttributeString("bodyX", Number(p.BodyX)); w.WriteAttributeString("bodyY", Number(p.BodyY)); w.WriteAttributeString("apparelFit", Number(p.ApparelFit)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Sha256Digest()
        {
            using (SHA256 hash = SHA256.Create()) { byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(ToXml())); StringBuilder b = new StringBuilder(); foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.NamespaceURI.Length != 0 || e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            foreach (XmlNode child in e.ChildNodes) if (child.NodeType != XmlNodeType.Whitespace && child.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Unexpected content.");
        }
        private static double ParseNumber(string s) { double v; if (!Double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) throw new FormatException("Invalid number."); Finite(v, "number"); return v; }
        public static HarAlienRaceGraphicsCompatModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("Empty XML.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1048576;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "harGraphics" || root.NamespaceURI.Length != 0 || root.Attributes.Count != 1 || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            Dictionary<string, HarGraphicsRange> ranges = new Dictionary<string, HarGraphicsRange>(StringComparer.Ordinal); List<string> c = new List<string>(); List<HarGraphicsProfile> p = new List<HarGraphicsProfile>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                XmlElement e = node as XmlElement; if (e == null || e.NamespaceURI.Length != 0) throw new FormatException("Unexpected node.");
                if (e.Name == "range") { Attributes(e, "name", "min", "max"); string name = e.GetAttribute("name"); if (name != "drawWidth" && name != "drawHeight" && name != "headX" && name != "headY" && name != "bodyX" && name != "bodyY" && name != "apparelFit") throw new FormatException("Unknown range."); if (ranges.ContainsKey(name)) throw new FormatException("Duplicate range."); ranges.Add(name, new HarGraphicsRange(ParseNumber(e.GetAttribute("min")), ParseNumber(e.GetAttribute("max")))); }
                else if (e.Name == "crown") { Attributes(e, "id"); c.Add(e.GetAttribute("id")); }
                else if (e.Name == "profile") { Attributes(e, "id", "dlc", "crown", "drawWidth", "drawHeight", "headX", "headY", "bodyX", "bodyY", "apparelFit"); p.Add(new HarGraphicsProfile(e.GetAttribute("id"), e.GetAttribute("dlc"), e.GetAttribute("crown"), ParseNumber(e.GetAttribute("drawWidth")), ParseNumber(e.GetAttribute("drawHeight")), ParseNumber(e.GetAttribute("headX")), ParseNumber(e.GetAttribute("headY")), ParseNumber(e.GetAttribute("bodyX")), ParseNumber(e.GetAttribute("bodyY")), ParseNumber(e.GetAttribute("apparelFit")))); }
                else throw new FormatException("Unknown element.");
            }
            if (ranges.Count != 7) throw new FormatException("Missing range.");
            return new HarAlienRaceGraphicsCompatModel(c, p, ranges["drawWidth"], ranges["drawHeight"], ranges["headX"], ranges["headY"], ranges["bodyX"], ranges["bodyY"], ranges["apparelFit"]);
        }
    }
}
