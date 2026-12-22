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
    // Widths and line height are caller-supplied logical units at scale 1.
    public sealed class DynamicTooltipFormattingAndOverflowModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        public string Text { get; private set; }
        public double Scale { get; private set; }
        public double Width { get; private set; }
        public double Height { get; private set; }
        public double Padding { get; private set; }
        public double HalfWidth { get; private set; }
        public double FullWidth { get; private set; }
        public double LineHeight { get; private set; }
        public IList<string> Dlcs { get { return dlcs; } }

        public DynamicTooltipFormattingAndOverflowModel(string text, double scale, double width, double height,
            double padding, double halfWidth, double fullWidth, double lineHeight, IEnumerable<string> dlcs)
        {
            if (String.IsNullOrWhiteSpace(text)) throw new ArgumentException("Text must not be empty.", "text");
            if (text.Length > 100000) throw new ArgumentOutOfRangeException("text");
            XmlConvert.VerifyXmlChars(text);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\r' || (Char.IsControl(c) && c != '\n')) throw new ArgumentException("Only line feed is supported as a control character.", "text");
                if (Char.IsSurrogate(c)) throw new ArgumentException("Supplementary characters require font measurement.", "text");
            }
            Check(scale, 1, 1.75, "scale");
            Check(width, 0.001, 1000000, "width");
            Check(height, 0.001, 1000000, "height");
            Check(padding, 0, 100000, "padding");
            Check(halfWidth, 0.001, 100000, "halfWidth");
            Check(fullWidth, 0.001, 100000, "fullWidth");
            Check(lineHeight, 0.001, 100000, "lineHeight");
            if (2 * padding >= width || 2 * padding >= height) throw new ArgumentException("Padding leaves no content area.");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<string> names = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string name in dlcs)
            {
                if (name != "Royalty" && name != "Ideology" && name != "Biotech" && name != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(name)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                names.Add(name);
            }
            names.Sort(StringComparer.Ordinal);
            this.dlcs = names.AsReadOnly();
            Text = text; Scale = scale; Width = width; Height = height; Padding = padding;
            HalfWidth = halfWidth; FullWidth = fullWidth; LineHeight = lineHeight;
        }

        private static void Check(double value, double min, double max, string name)
        {
            if (Double.IsNaN(value) || Double.IsInfinity(value) || value < min || value > max) throw new ArgumentOutOfRangeException(name);
        }

        // Character wrapping preserves every character and explicit newline. No font shaping is implied.
        public TooltipLayout Calculate()
        {
            double available = Width - 2 * Padding;
            double lineWidth = 0;
            bool horizontalOverflow = false;
            List<string> lines = new List<string>();
            StringBuilder line = new StringBuilder();
            foreach (char c in Text)
            {
                if (c == '\n') { lines.Add(line.ToString()); line.Length = 0; lineWidth = 0; continue; }
                double advance = (c <= '\u007e' || (c >= '\uff61' && c <= '\uff9f') ? HalfWidth : FullWidth) * Scale;
                if (line.Length > 0 && lineWidth + advance > available)
                { lines.Add(line.ToString()); line.Length = 0; lineWidth = 0; }
                if (advance > available) horizontalOverflow = true;
                line.Append(c); lineWidth += advance;
            }
            lines.Add(line.ToString());
            double requiredHeight = lines.Count * LineHeight * Scale;
            return new TooltipLayout(lines, available, Height - 2 * Padding, requiredHeight, horizontalOverflow);
        }

        private static string Number(double value) { return value.ToString("R", CultureInfo.InvariantCulture); }

        private string Payload()
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(buffer, settings))
            {
                w.WriteStartElement("tooltip"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("scale", Number(Scale)); w.WriteAttributeString("width", Number(Width));
                w.WriteAttributeString("height", Number(Height)); w.WriteAttributeString("padding", Number(Padding));
                w.WriteAttributeString("halfWidth", Number(HalfWidth)); w.WriteAttributeString("fullWidth", Number(FullWidth));
                w.WriteAttributeString("lineHeight", Number(LineHeight));
                w.WriteElementString("text", Text);
                w.WriteStartElement("dlcs"); foreach (string name in dlcs) w.WriteElementString("dlc", name); w.WriteEndElement();
                w.WriteEndElement();
            }
            return buffer.ToString();
        }

        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public string ToXml()
        {
            return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>";
        }

        public static DynamicTooltipFormattingAndOverflowModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML must not be empty.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest")) throw new FormatException("Invalid snapshot.");
            XmlElement data = OnlyElement(root, "tooltip");
            string[] attributes = { "version", "scale", "width", "height", "padding", "halfWidth", "fullWidth", "lineHeight" };
            if (data.Attributes.Count != attributes.Length) throw new FormatException("Invalid attributes.");
            foreach (string attribute in attributes) if (!data.HasAttribute(attribute)) throw new FormatException("Missing attribute.");
            if (data.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            if (data.ChildNodes.Count != 2 || data.ChildNodes[0].Name != "text" || data.ChildNodes[1].Name != "dlcs") throw new FormatException("Invalid content.");
            XmlElement text = data.ChildNodes[0] as XmlElement;
            XmlElement list = data.ChildNodes[1] as XmlElement;
            if (text == null || list == null || text.Attributes.Count != 0 || list.Attributes.Count != 0) throw new FormatException("Invalid content.");
            foreach (XmlNode child in text.ChildNodes) if (child.NodeType != XmlNodeType.Text) throw new FormatException("Invalid text.");
            List<string> names = new List<string>();
            foreach (XmlNode node in list.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.Name != "dlc" || item.Attributes.Count != 0 || item.ChildNodes.Count != 1 || item.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid DLC.");
                names.Add(item.InnerText);
            }
            DynamicTooltipFormattingAndOverflowModel model = new DynamicTooltipFormattingAndOverflowModel(text.InnerText,
                Parse(data, "scale"), Parse(data, "width"), Parse(data, "height"), Parse(data, "padding"),
                Parse(data, "halfWidth"), Parse(data, "fullWidth"), Parse(data, "lineHeight"), names);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }

        private static double Parse(XmlElement element, string name) { return Double.Parse(element.GetAttribute(name), NumberStyles.Float, CultureInfo.InvariantCulture); }
        private static XmlElement OnlyElement(XmlElement parent, string name)
        {
            if (parent.ChildNodes.Count != 1) throw new FormatException("Invalid element count.");
            XmlElement result = parent.FirstChild as XmlElement;
            if (result == null || result.Name != name) throw new FormatException("Invalid element.");
            return result;
        }
    }

    public sealed class TooltipLayout
    {
        private readonly ReadOnlyCollection<string> lines;
        internal TooltipLayout(List<string> lines, double availableWidth, double availableHeight, double requiredHeight, bool horizontalOverflow)
        { this.lines = lines.AsReadOnly(); AvailableWidth = availableWidth; AvailableHeight = availableHeight; RequiredHeight = requiredHeight; HorizontalOverflow = horizontalOverflow; }
        public IList<string> Lines { get { return lines; } }
        public double AvailableWidth { get; private set; }
        public double AvailableHeight { get; private set; }
        public double RequiredHeight { get; private set; }
        public bool HorizontalOverflow { get; private set; }
        public bool VerticalOverflow { get { return RequiredHeight > AvailableHeight; } }
        public bool IsClipSafe { get { return !HorizontalOverflow && !VerticalOverflow; } }
    }
}
