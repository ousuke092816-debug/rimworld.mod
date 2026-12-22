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
    // Production target paths describe planned assets; they do not assert file existence.
    public sealed class SixSpeciesHairStyle
    {
        public string Id { get; private set; }
        public string Label { get; private set; }
        public string Presentation { get; private set; }
        public ReadOnlyCollection<string> Cultures { get; private set; }
        public ReadOnlyCollection<string> PngPaths { get; private set; }
        public string DefName { get { return "INH_Hair_" + Id; } }
        public string TexturePath { get { return "Things/Pawn/Humanlike/Hairs/" + DefName; } }

        internal SixSpeciesHairStyle(string id, string label, string presentation, IEnumerable<string> cultures)
        {
            Id = id; Label = label; Presentation = presentation;
            Cultures = new List<string>(cultures).AsReadOnly();
            List<string> paths = new List<string>();
            foreach (string direction in new string[] { "south", "east", "north" })
                paths.Add("Mods/Inheritance.Core/Textures/" + TexturePath + "_" + direction + ".png");
            PngPaths = paths.AsReadOnly();
        }
    }

    // A closed, immutable specification of the art brief, not a runtime game integration.
    public sealed class SixSpeciesHairManifestModel
    {
        public const string BaseColor = "#D8DCE2";
        public const string ShadowColor = "#8F98A6";
        public const string HighlightColor = "#FFFFFF";
        public const string OutlineColor = "#1F2730";
        public const string AccessoryLightColor = "#B8C0CC";
        public const string AccessoryDarkColor = "#6E7785";
        public const string SourceBackgroundColor = "#FFFFFF";
        private static readonly string[] CultureNames = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] AllowedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private static readonly string[] Labels = {
            "Starmound Female", "Starmound Male", "Irontree Female", "Irontree Male",
            "Forge Female", "Forge Male", "Whitecrown Female", "Whitecrown Male",
            "Tidering Female", "Tidering Male", "Skymark Female", "Skymark Male",
            "Sphere BraidCrown", "Sphere ShortBob", "Sphere LongTied", "Sphere FluffyCurls" };
        public ReadOnlyCollection<string> EnabledDlc { get; private set; }
        public ReadOnlyCollection<SixSpeciesHairStyle> Styles { get; private set; }
        public string Digest { get { return Hash(WriteManifest(false, null)); } }

        public SixSpeciesHairManifestModel(IEnumerable<string> enabledDlc)
        {
            if (enabledDlc == null) throw new ArgumentNullException("enabledDlc");
            HashSet<string> enabled = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in enabledDlc)
            {
                if (String.IsNullOrWhiteSpace(dlc) || Array.IndexOf(AllowedDlc, dlc) < 0)
                    throw new ArgumentException("DLC must be an exact supported name.", "enabledDlc");
                if (!enabled.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "enabledDlc");
            }
            List<string> ordered = new List<string>();
            foreach (string dlc in AllowedDlc) if (enabled.Contains(dlc)) ordered.Add(dlc);
            EnabledDlc = ordered.AsReadOnly();
            List<SixSpeciesHairStyle> styles = new List<SixSpeciesHairStyle>();
            for (int i = 0; i < 16; i++)
            {
                string presentation;
                if (i < 12) presentation = i % 2 == 0 ? "Female" : "Male";
                else if (i == 12) presentation = "Female";
                else if (i == 14) presentation = "Male";
                else presentation = "Unisex";
                IEnumerable<string> cultures = i < 12 ? new string[] { CultureNames[i / 2] } : CultureNames;
                styles.Add(new SixSpeciesHairStyle("H" + (i + 1).ToString("D2", CultureInfo.InvariantCulture), Labels[i], presentation, cultures));
            }
            Styles = styles.AsReadOnly();
        }

        // Multiplies a source channel by a tint channel with nearest-integer rounding.
        public static int MultiplyChannel(int source, int tint)
        {
            if (source < 0 || source > 255) throw new ArgumentOutOfRangeException("source");
            if (tint < 0 || tint > 255) throw new ArgumentOutOfRangeException("tint");
            return (source * tint + 127) / 255;
        }

        // Validates a caller-supplied inventory; this method does not read the filesystem or PNG bytes.
        public void ValidatePngPaths(IEnumerable<string> paths)
        {
            if (paths == null) throw new ArgumentNullException("paths");
            HashSet<string> expected = new HashSet<string>(StringComparer.Ordinal);
            foreach (SixSpeciesHairStyle style in Styles) foreach (string path in style.PngPaths) expected.Add(path);
            HashSet<string> actual = new HashSet<string>(StringComparer.Ordinal);
            foreach (string path in paths)
            {
                if (String.IsNullOrWhiteSpace(path) || !expected.Contains(path)) throw new ArgumentException("Unexpected PNG path.", "paths");
                if (!actual.Add(path)) throw new ArgumentException("Duplicate PNG path.", "paths");
            }
            if (actual.Count != expected.Count) throw new ArgumentException("All 48 PNG paths are required.", "paths");
        }

        private sealed class Utf8StringWriter : StringWriter
        {
            public override Encoding Encoding { get { return new UTF8Encoding(false); } }
        }
        private static string WriteXml(Action<XmlWriter> action)
        {
            using (Utf8StringWriter output = new Utf8StringWriter())
            {
                XmlWriterSettings settings = new XmlWriterSettings();
                settings.Indent = true; settings.NewLineChars = "\n"; settings.NewLineHandling = NewLineHandling.None;
                using (XmlWriter writer = XmlWriter.Create(output, settings))
                {
                    writer.WriteStartDocument(); action(writer); writer.WriteEndDocument();
                }
                return output.ToString();
            }
        }
        private static string Hash(string xml)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(new UTF8Encoding(false).GetBytes(xml));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        private string WriteManifest(bool includeDigest, string digest)
        {
            return WriteXml(delegate(XmlWriter w) {
                w.WriteStartElement("SixSpeciesHairManifest"); w.WriteAttributeString("version", "1");
                w.WriteStartElement("dlc"); foreach (string d in EnabledDlc) w.WriteElementString("pack", d); w.WriteEndElement();
                w.WriteStartElement("palette");
                w.WriteElementString("base", BaseColor); w.WriteElementString("shadow", ShadowColor);
                w.WriteElementString("highlight", HighlightColor); w.WriteElementString("outline", OutlineColor);
                w.WriteElementString("accessoryLight", AccessoryLightColor); w.WriteElementString("accessoryDark", AccessoryDarkColor);
                w.WriteElementString("sourceBackground", SourceBackgroundColor); w.WriteEndElement();
                w.WriteStartElement("styles");
                foreach (SixSpeciesHairStyle s in Styles)
                {
                    w.WriteStartElement("style"); w.WriteAttributeString("id", s.Id);
                    w.WriteElementString("label", s.Label); w.WriteElementString("presentation", s.Presentation);
                    w.WriteElementString("defName", s.DefName); w.WriteElementString("texPath", s.TexturePath);
                    w.WriteStartElement("cultures"); foreach (string c in s.Cultures) w.WriteElementString("culture", c); w.WriteEndElement();
                    w.WriteStartElement("pngs"); foreach (string p in s.PngPaths) w.WriteElementString("png", p); w.WriteEndElement();
                    w.WriteEndElement();
                }
                w.WriteEndElement();
                if (includeDigest) w.WriteElementString("sha256", digest);
                w.WriteEndElement();
            });
        }
        public string SerializeXml() { return WriteManifest(true, Digest); }

        // HairDefs only declare identity, label and texture base path. Culture assignment
        // and presentation are metadata, not enforced by these exported definitions.
        public string ExportHairDefsXml()
        {
            return WriteXml(delegate(XmlWriter w) {
                w.WriteStartElement("Defs");
                foreach (SixSpeciesHairStyle s in Styles)
                {
                    w.WriteStartElement("HairDef"); w.WriteElementString("defName", s.DefName);
                    w.WriteElementString("label", s.Label); w.WriteElementString("texPath", s.TexturePath);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            });
        }
        private static XmlDocument ReadXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            if (xml.Length > 1048576) throw new ArgumentException("XML is too large.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 1048576;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = false;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
        }
        // Compare the complete XML tree, allowing indentation and attribute order only.
        private static bool SameNode(XmlNode a, XmlNode b)
        {
            if (a.NodeType != b.NodeType || a.Name != b.Name || a.Value != b.Value || a.NamespaceURI != b.NamespaceURI) return false;
            if (a.Attributes != null || b.Attributes != null)
            {
                if (a.Attributes == null || b.Attributes == null || a.Attributes.Count != b.Attributes.Count) return false;
                foreach (XmlAttribute attribute in a.Attributes)
                {
                    XmlAttribute other = b.Attributes[attribute.Name];
                    if (other == null || attribute.Value != other.Value || attribute.NamespaceURI != other.NamespaceURI) return false;
                }
            }
            if (a.ChildNodes.Count != b.ChildNodes.Count) return false;
            for (int i = 0; i < a.ChildNodes.Count; i++) if (!SameNode(a.ChildNodes[i], b.ChildNodes[i])) return false;
            return true;
        }
        public static SixSpeciesHairManifestModel DeserializeXml(string xml)
        {
            XmlDocument doc = ReadXml(xml);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "SixSpeciesHairManifest") throw new ArgumentException("Invalid manifest root.", "xml");
            XmlNodeList packs = root.SelectNodes("dlc/pack");
            List<string> enabled = new List<string>();
            foreach (XmlNode pack in packs) enabled.Add(pack.InnerText);
            SixSpeciesHairManifestModel model = new SixSpeciesHairManifestModel(enabled);
            XmlDocument expected = ReadXml(model.SerializeXml());
            if (!SameNode(doc, expected)) throw new ArgumentException("Manifest content or SHA-256 digest is invalid.", "xml");
            return model;
        }
        public void ValidateHairDefsXml(string xml)
        {
            XmlDocument actual = ReadXml(xml);
            XmlDocument expected = ReadXml(ExportHairDefsXml());
            if (!SameNode(actual, expected)) throw new ArgumentException("HairDef XML differs from the manifest.", "xml");
        }
    }
}
