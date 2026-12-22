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
    // Coefficients are caller-supplied policy, not native game balance values.
    public sealed class SwarmBiomeCounterplayMatrixModel
    {
        private readonly ReadOnlyCollection<string> swarms, biomes, equipment, dlcs;
        private readonly decimal[] coefficients;
        public ReadOnlyCollection<string> Swarms { get { return swarms; } }
        public ReadOnlyCollection<string> Biomes { get { return biomes; } }
        public ReadOnlyCollection<string> Equipment { get { return equipment; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }

        public SwarmBiomeCounterplayMatrixModel(IEnumerable<string> swarms, IEnumerable<string> biomes, IEnumerable<string> equipment, IEnumerable<string> dlcs, IEnumerable<decimal> coefficients)
        {
            this.swarms = CopyNames(swarms, 8, "swarms");
            this.biomes = CopyNames(biomes, 6, "biomes");
            this.equipment = CopyNames(equipment, 6, "equipment");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<string> d = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in dlcs)
            {
                if (item != "Royalty" && item != "Ideology" && item != "Biotech" && item != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(item)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                d.Add(item);
            }
            d.Sort(StringComparer.Ordinal); this.dlcs = d.AsReadOnly();
            if (coefficients == null) throw new ArgumentNullException("coefficients");
            List<decimal> values = new List<decimal>();
            foreach (decimal value in coefficients)
            {
                if (value < 0m || value > 10m) throw new ArgumentOutOfRangeException("coefficients");
                if (values.Count == 288) throw new ArgumentException("Expected 288 coefficients.", "coefficients");
                values.Add(value);
            }
            if (values.Count != 288) throw new ArgumentException("Expected 288 coefficients.", "coefficients");
            this.coefficients = values.ToArray();
        }

        private static ReadOnlyCollection<string> CopyNames(IEnumerable<string> input, int count, string parameter)
        {
            if (input == null) throw new ArgumentNullException(parameter);
            List<string> result = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string name in input)
            {
                if (String.IsNullOrWhiteSpace(name) || name != name.Trim() || name.Length > 100 || name.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid identifier.", parameter);
                XmlConvert.VerifyXmlChars(name);
                if (!seen.Add(name) || result.Count == count) throw new ArgumentException("Duplicate or excess identifier.", parameter);
                result.Add(name);
            }
            if (result.Count != count) throw new ArgumentException("Incorrect identifier count.", parameter);
            return result.AsReadOnly();
        }
        public decimal Coefficient(int swarm, int biome, int gear)
        {
            if (swarm < 0 || swarm >= 8) throw new ArgumentOutOfRangeException("swarm");
            if (biome < 0 || biome >= 6) throw new ArgumentOutOfRangeException("biome");
            if (gear < 0 || gear >= 6) throw new ArgumentOutOfRangeException("gear");
            return coefficients[(swarm * 6 + biome) * 6 + gear];
        }
        // Coefficient multiplies base damage; rounded to two decimal places, away from zero.
        public decimal PredictDamage(int swarm, int biome, int gear, decimal baseDamage)
        {
            if (baseDamage < 0m || baseDamage > 1000000000m) throw new ArgumentOutOfRangeException("baseDamage");
            return Decimal.Round(baseDamage * Coefficient(swarm, biome, gear), 2, MidpointRounding.AwayFromZero);
        }
        private static string Number(decimal value) { return value.ToString("0.############################", CultureInfo.InvariantCulture); }
        private static void Names(XmlWriter w, string element, IEnumerable<string> values)
        {
            w.WriteStartElement(element); foreach (string value in values) w.WriteElementString("item", value); w.WriteEndElement();
        }
        private string Body()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("matrix"); w.WriteAttributeString("version", "1");
                Names(w, "swarms", swarms); Names(w, "biomes", biomes); Names(w, "equipment", equipment); Names(w, "dlcs", dlcs);
                w.WriteStartElement("coefficients"); foreach (decimal value in coefficients) w.WriteElementString("item", Number(value)); w.WriteEndElement();
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Body())); StringBuilder b = new StringBuilder(64);
                foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml() { return "<snapshot sha256=\"" + Digest() + "\">" + Body() + "</snapshot>"; }
        private static List<string> ReadItems(XmlNode root, string name)
        {
            XmlNode section = root.SelectSingleNode(name); if (section == null) throw new FormatException("Missing section: " + name);
            List<string> result = new List<string>();
            foreach (XmlNode node in section.ChildNodes) { if (node.Name != "item" || node.NodeType != XmlNodeType.Element) throw new FormatException("Invalid item."); result.Add(node.InnerText); }
            return result;
        }
        public static SwarmBiomeCounterplayMatrixModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 1000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.GetAttribute("sha256").Length != 64) throw new FormatException("Invalid snapshot.");
            XmlNode matrix = root.SelectSingleNode("matrix"); if (matrix == null) throw new FormatException("Missing matrix.");
            List<decimal> numbers = new List<decimal>();
            foreach (string text in ReadItems(matrix, "coefficients")) { decimal value; if (!Decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid coefficient."); numbers.Add(value); }
            SwarmBiomeCounterplayMatrixModel model = new SwarmBiomeCounterplayMatrixModel(ReadItems(matrix, "swarms"), ReadItems(matrix, "biomes"), ReadItems(matrix, "equipment"), ReadItems(matrix, "dlcs"), numbers);
            // Exact canonical comparison rejects unknown nodes, duplicate sections and digest mismatches.
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return model;
        }
    }
}
