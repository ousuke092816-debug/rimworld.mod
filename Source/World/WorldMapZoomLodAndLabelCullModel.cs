using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public sealed class WorldMapLabel
    {
        public string Id { get; private set; }
        public string Text { get; private set; }
        public string Dlc { get; private set; }
        public double X { get; private set; }
        public double Y { get; private set; }
        public double Width { get; private set; }
        public double Height { get; private set; }
        public double MinZoom { get; private set; }
        public int Priority { get; private set; }

        public WorldMapLabel(string id, string text, string dlc, double x, double y,
            double width, double height, double minZoom, int priority)
        {
            CheckString(id, "id");
            CheckString(text, "text");
            CheckString(dlc, "dlc");
            if (dlc != "Base" && dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                throw new ArgumentException("Unsupported DLC.", "dlc");
            CheckUnit(x, "x", false); CheckUnit(y, "y", false);
            CheckUnit(width, "width", true); CheckUnit(height, "height", true);
            CheckUnit(minZoom, "minZoom", false);
            if (priority < 0 || priority > 1000) throw new ArgumentOutOfRangeException("priority");
            Id = id; Text = text; Dlc = dlc; X = x; Y = y;
            Width = width; Height = height; MinZoom = minZoom; Priority = priority;
        }

        internal static void CheckString(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Trim().Length != value.Length || String.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Value must be nonempty and trimmed.", name);
            XmlConvert.VerifyXmlChars(value);
        }

        internal static void CheckUnit(double value, string name, bool positive)
        {
            if (Double.IsNaN(value) || Double.IsInfinity(value) || value < 0 || value > 1 || (positive && value == 0))
                throw new ArgumentOutOfRangeException(name);
        }
    }

    public enum WorldMapLabelCullReason { Visible, BelowZoom, OutsideViewport, Overlap }

    public sealed class WorldMapLabelDecision
    {
        public WorldMapLabel Label { get; private set; }
        public WorldMapLabelCullReason Reason { get; private set; }
        public bool Visible { get { return Reason == WorldMapLabelCullReason.Visible; } }
        internal WorldMapLabelDecision(WorldMapLabel label, WorldMapLabelCullReason reason)
        { Label = label; Reason = reason; }
    }

    public sealed class WorldMapZoomLodAndLabelCullModel
    {
        private readonly ReadOnlyCollection<WorldMapLabel> labels;
        public ReadOnlyCollection<WorldMapLabel> Labels { get { return labels; } }

        public WorldMapZoomLodAndLabelCullModel(IEnumerable<WorldMapLabel> labels)
        {
            if (labels == null) throw new ArgumentNullException("labels");
            List<WorldMapLabel> copy = new List<WorldMapLabel>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (WorldMapLabel label in labels)
            {
                if (label == null) throw new ArgumentException("Null label.", "labels");
                if (!ids.Add(label.Id)) throw new ArgumentException("Duplicate label ID.", "labels");
                copy.Add(label);
                if (copy.Count > 24) throw new ArgumentException("Exactly 24 labels are required.", "labels");
            }
            if (copy.Count != 24) throw new ArgumentException("Exactly 24 labels are required.", "labels");
            copy.Sort(delegate(WorldMapLabel a, WorldMapLabel b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            this.labels = copy.AsReadOnly();
        }

        // Coordinates and dimensions are in viewport units; rectangles are centered on X,Y.
        // Larger zoom means closer. Touching edges do not count as overlap.
        public ReadOnlyCollection<WorldMapLabelDecision> Evaluate(double zoom)
        {
            WorldMapLabel.CheckUnit(zoom, "zoom", false);
            List<WorldMapLabel> order = new List<WorldMapLabel>(labels);
            order.Sort(delegate(WorldMapLabel a, WorldMapLabel b) {
                int p = b.Priority.CompareTo(a.Priority);
                return p != 0 ? p : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });
            List<WorldMapLabel> visible = new List<WorldMapLabel>();
            List<WorldMapLabelDecision> result = new List<WorldMapLabelDecision>();
            foreach (WorldMapLabel item in order)
            {
                WorldMapLabelCullReason reason = WorldMapLabelCullReason.Visible;
                if (zoom < item.MinZoom) reason = WorldMapLabelCullReason.BelowZoom;
                else if (item.X - item.Width / 2 < 0 || item.X + item.Width / 2 > 1 ||
                    item.Y - item.Height / 2 < 0 || item.Y + item.Height / 2 > 1)
                    reason = WorldMapLabelCullReason.OutsideViewport;
                else
                {
                    foreach (WorldMapLabel other in visible)
                    {
                        if (Math.Abs(item.X - other.X) < (item.Width + other.Width) / 2 &&
                            Math.Abs(item.Y - other.Y) < (item.Height + other.Height) / 2)
                        { reason = WorldMapLabelCullReason.Overlap; break; }
                    }
                }
                if (reason == WorldMapLabelCullReason.Visible) visible.Add(item);
                result.Add(new WorldMapLabelDecision(item, reason));
            }
            return result.AsReadOnly();
        }

        private static string Number(double value) { return XmlConvert.ToString(value == 0 ? 0.0 : value); }
        private string Payload()
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("worldMapLabels");
                writer.WriteAttributeString("version", "1");
                foreach (WorldMapLabel item in labels)
                {
                    writer.WriteStartElement("label");
                    writer.WriteAttributeString("id", item.Id); writer.WriteAttributeString("text", item.Text);
                    writer.WriteAttributeString("dlc", item.Dlc); writer.WriteAttributeString("x", Number(item.X));
                    writer.WriteAttributeString("y", Number(item.Y)); writer.WriteAttributeString("width", Number(item.Width));
                    writer.WriteAttributeString("height", Number(item.Height)); writer.WriteAttributeString("minZoom", Number(item.MinZoom));
                    writer.WriteAttributeString("priority", XmlConvert.ToString(item.Priority));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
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
            string payload = Payload();
            return "<snapshot digest=\"" + Digest() + "\">" + payload + "</snapshot>";
        }

        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names)
                if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
        }

        public static WorldMapZoomLodAndLabelCullModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0) throw new ArgumentException("Empty XML.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 1048576;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            XmlElement payload = null;
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                if (node.NodeType != XmlNodeType.Element || payload != null) throw new FormatException("Invalid snapshot content.");
                payload = (XmlElement)node;
            }
            if (payload == null || payload.Name != "worldMapLabels" || payload.NamespaceURI.Length != 0) throw new FormatException("Invalid payload.");
            Attributes(payload, "version");
            if (payload.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<WorldMapLabel> items = new List<WorldMapLabel>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "label" || e.NamespaceURI.Length != 0 || e.HasChildNodes) throw new FormatException("Invalid label.");
                Attributes(e, "id", "text", "dlc", "x", "y", "width", "height", "minZoom", "priority");
                items.Add(new WorldMapLabel(e.GetAttribute("id"), e.GetAttribute("text"), e.GetAttribute("dlc"),
                    XmlConvert.ToDouble(e.GetAttribute("x")), XmlConvert.ToDouble(e.GetAttribute("y")),
                    XmlConvert.ToDouble(e.GetAttribute("width")), XmlConvert.ToDouble(e.GetAttribute("height")),
                    XmlConvert.ToDouble(e.GetAttribute("minZoom")), XmlConvert.ToInt32(e.GetAttribute("priority"))));
            }
            WorldMapZoomLodAndLabelCullModel model = new WorldMapZoomLodAndLabelCullModel(items);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest(), StringComparison.Ordinal))
                throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
