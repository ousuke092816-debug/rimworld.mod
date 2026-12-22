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
    // Coordinates and alpha margins are expressed in pixels, with origin at the lower left.
    public sealed class ArtSpriteAtlasPivotEntry
    {
        public string Id { get; private set; }
        public string Group { get; private set; }
        public string Category { get; private set; }
        public string Dlc { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public int Left { get; private set; }
        public int Right { get; private set; }
        public int Bottom { get; private set; }
        public int Top { get; private set; }
        public decimal PivotX { get; private set; }
        public decimal PivotY { get; private set; }

        public ArtSpriteAtlasPivotEntry(string id, string group, string category, string dlc,
            int width, int height, int left, int right, int bottom, int top, decimal pivotX, decimal pivotY)
        {
            CheckText(id, "id"); CheckText(group, "group");
            if (category != "Head" && category != "Body" && category != "Hair" && category != "Apparel" && category != "Reduction Swarm")
                throw new ArgumentException("Unsupported category.", "category");
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                throw new ArgumentException("Unsupported DLC.", "dlc");
            if (width <= 0 || height <= 0 || left < 0 || right < 0 || bottom < 0 || top < 0 ||
                (long)left + right >= width || (long)bottom + top >= height)
                throw new ArgumentOutOfRangeException("width", "Invalid dimensions or alpha margins.");
            if (pivotX < 0 || pivotX > width || pivotY < 0 || pivotY > height)
                throw new ArgumentOutOfRangeException("pivotX", "Pivot is outside the sprite.");
            Id = id; Group = group; Category = category; Dlc = dlc;
            Width = width; Height = height; Left = left; Right = right; Bottom = bottom; Top = top;
            PivotX = pivotX; PivotY = pivotY;
        }
        private static void CheckText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Trim() != value) throw new ArgumentException("Empty or untrimmed text.", name);
            XmlConvert.VerifyXmlChars(value);
        }
    }

    public sealed class ArtSpriteAtlasPivotValidationModel
    {
        private readonly ReadOnlyCollection<ArtSpriteAtlasPivotEntry> entries;
        public ReadOnlyCollection<ArtSpriteAtlasPivotEntry> Entries { get { return entries; } }
        public ArtSpriteAtlasPivotValidationModel(IEnumerable<ArtSpriteAtlasPivotEntry> source)
        {
            if (source == null) throw new ArgumentNullException("source");
            List<ArtSpriteAtlasPivotEntry> copy = new List<ArtSpriteAtlasPivotEntry>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ArtSpriteAtlasPivotEntry entry in source)
            {
                if (entry == null) throw new ArgumentException("Null entry.", "source");
                if (!ids.Add(entry.Id)) throw new ArgumentException("Duplicate sprite ID.", "source");
                copy.Add(entry);
            }
            if (copy.Count == 0) throw new ArgumentException("At least one sprite is required.", "source");
            copy.Sort(delegate(ArtSpriteAtlasPivotEntry a, ArtSpriteAtlasPivotEntry b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            entries = copy.AsReadOnly();
        }
        // Within each named group all pixel dimensions, alpha margins and pivots must match.
        public ReadOnlyCollection<string> Validate()
        {
            Dictionary<string, ArtSpriteAtlasPivotEntry> groups = new Dictionary<string, ArtSpriteAtlasPivotEntry>(StringComparer.Ordinal);
            List<string> issues = new List<string>();
            foreach (ArtSpriteAtlasPivotEntry e in entries)
            {
                ArtSpriteAtlasPivotEntry first;
                if (!groups.TryGetValue(e.Group, out first)) { groups.Add(e.Group, e); continue; }
                if (e.Width != first.Width || e.Height != first.Height) issues.Add(e.Id + ": resolution differs from " + first.Id);
                if (e.Left != first.Left || e.Right != first.Right || e.Bottom != first.Bottom || e.Top != first.Top) issues.Add(e.Id + ": alpha margins differ from " + first.Id);
                if (e.PivotX != first.PivotX || e.PivotY != first.PivotY) issues.Add(e.Id + ": pivot differs from " + first.Id);
            }
            return issues.AsReadOnly();
        }
        public string ToXml()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("spriteAtlas"); w.WriteAttributeString("version", "1");
                foreach (ArtSpriteAtlasPivotEntry e in entries)
                {
                    w.WriteStartElement("sprite");
                    w.WriteAttributeString("id", e.Id); w.WriteAttributeString("group", e.Group);
                    w.WriteAttributeString("category", e.Category); w.WriteAttributeString("dlc", e.Dlc);
                    w.WriteAttributeString("width", XmlConvert.ToString(e.Width)); w.WriteAttributeString("height", XmlConvert.ToString(e.Height));
                    w.WriteAttributeString("left", XmlConvert.ToString(e.Left)); w.WriteAttributeString("right", XmlConvert.ToString(e.Right));
                    w.WriteAttributeString("bottom", XmlConvert.ToString(e.Bottom)); w.WriteAttributeString("top", XmlConvert.ToString(e.Top));
                    w.WriteAttributeString("pivotX", e.PivotX.ToString("0.############################", CultureInfo.InvariantCulture));
                    w.WriteAttributeString("pivotY", e.PivotY.ToString("0.############################", CultureInfo.InvariantCulture));
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return text.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(ToXml()));
                StringBuilder result = new StringBuilder();
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static ArtSpriteAtlasPivotValidationModel FromXml(string xml, string expectedDigest)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (expectedDigest == null) throw new ArgumentNullException("expectedDigest");
            if (expectedDigest.Length != 64) throw new ArgumentException("Invalid digest.", "expectedDigest");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "spriteAtlas" || root.NamespaceURI.Length != 0 || root.Attributes.Count != 1 || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            List<ArtSpriteAtlasPivotEntry> list = new List<ArtSpriteAtlasPivotEntry>();
            string[] names = { "id", "group", "category", "dlc", "width", "height", "left", "right", "bottom", "top", "pivotX", "pivotY" };
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "sprite" || e.NamespaceURI.Length != 0 || e.Attributes.Count != names.Length || e.HasChildNodes) throw new FormatException("Invalid sprite element.");
                foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
                list.Add(new ArtSpriteAtlasPivotEntry(e.GetAttribute("id"), e.GetAttribute("group"), e.GetAttribute("category"), e.GetAttribute("dlc"),
                    XmlConvert.ToInt32(e.GetAttribute("width")), XmlConvert.ToInt32(e.GetAttribute("height")), XmlConvert.ToInt32(e.GetAttribute("left")), XmlConvert.ToInt32(e.GetAttribute("right")),
                    XmlConvert.ToInt32(e.GetAttribute("bottom")), XmlConvert.ToInt32(e.GetAttribute("top")), XmlConvert.ToDecimal(e.GetAttribute("pivotX")), XmlConvert.ToDecimal(e.GetAttribute("pivotY"))));
            }
            ArtSpriteAtlasPivotValidationModel model = new ArtSpriteAtlasPivotValidationModel(list);
            if (!String.Equals(model.Digest(), expectedDigest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}

