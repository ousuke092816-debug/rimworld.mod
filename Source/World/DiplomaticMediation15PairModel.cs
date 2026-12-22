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
    // Standalone model: unordered pairs, credit 0..100, integer effects rounded toward zero.
    public sealed class DiplomaticMediation15PairModel
    {
        private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] AllowedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly int[] credits;
        private readonly ReadOnlyCollection<string> dlcs;

        public DiplomaticMediation15PairModel(IEnumerable<string> dlc, IEnumerable<int> pairCredits)
        {
            if (dlc == null) throw new ArgumentNullException("dlc");
            if (pairCredits == null) throw new ArgumentNullException("pairCredits");
            List<string> selected = new List<string>();
            foreach (string name in dlc)
            {
                if (String.IsNullOrEmpty(name) || Array.IndexOf(AllowedDlc, name) < 0) throw new ArgumentException("Unsupported DLC.", "dlc");
                if (selected.Contains(name)) throw new ArgumentException("Duplicate DLC.", "dlc");
                selected.Add(name);
            }
            selected.Sort(delegate(string a, string b) { return Array.IndexOf(AllowedDlc, a).CompareTo(Array.IndexOf(AllowedDlc, b)); });
            dlcs = selected.AsReadOnly();
            List<int> values = new List<int>();
            foreach (int value in pairCredits)
            {
                if (value < 0 || value > 100) throw new ArgumentOutOfRangeException("pairCredits");
                values.Add(value);
            }
            if (values.Count != 15) throw new ArgumentException("Exactly 15 pair credits are required, in nation order.", "pairCredits");
            credits = values.ToArray();
        }

        public IList<string> Dlcs { get { return dlcs; } }
        public IList<int> Credits { get { return Array.AsReadOnly((int[])credits.Clone()); } }
        private static int Nation(string value)
        {
            if (String.IsNullOrEmpty(value)) throw new ArgumentException("Nation is required.", "value");
            int index = Array.IndexOf(Nations, value);
            if (index < 0) throw new ArgumentException("Unknown nation.", "value");
            return index;
        }
        private static int Pair(int a, int b)
        {
            if (a == b) throw new ArgumentException("A pair requires two distinct nations.");
            if (a > b) { int t = a; a = b; b = t; }
            return a * (11 - a) / 2 + b - a - 1;
        }
        public int Credit(string first, string second) { return credits[Pair(Nation(first), Nation(second))]; }
        private static int Clamp(int value) { return Math.Max(0, Math.Min(100, value)); }

        // The mediator must be a third nation. Success increases the pair by strength,
        // failure decreases it; the mediator's links each change by half the strength.
        public DiplomaticMediation15PairModel Mediate(string first, string second, string mediator, int strength, bool success)
        {
            int a = Nation(first); int b = Nation(second); int m = Nation(mediator);
            int pair = Pair(a, b);
            if (m == a || m == b) throw new ArgumentException("Mediator must be a third nation.", "mediator");
            if (strength < 1 || strength > 100) throw new ArgumentOutOfRangeException("strength");
            int delta = success ? strength : -strength;
            int[] next = (int[])credits.Clone();
            next[pair] = Clamp(next[pair] + delta);
            int am = Pair(a, m); int bm = Pair(b, m);
            next[am] = Clamp(next[am] + delta / 2);
            next[bm] = Clamp(next[bm] + delta / 2);
            return new DiplomaticMediation15PairModel(dlcs, next);
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("mediation"); w.WriteAttributeString("version", "1");
                w.WriteStartElement("dlcs");
                foreach (string name in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", name); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("pairs");
                for (int a = 0; a < 6; a++) for (int c = a + 1; c < 6; c++)
                {
                    w.WriteStartElement("pair"); w.WriteAttributeString("first", Nations[a]); w.WriteAttributeString("second", Nations[c]);
                    w.WriteAttributeString("credit", credits[Pair(a, c)].ToString(CultureInfo.InvariantCulture)); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder result = new StringBuilder();
                foreach (byte value in bytes) result.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string ToXml()
        {
            string payload = Payload();
            return "<snapshot digest=\"" + Digest() + "\">" + payload + "</snapshot>";
        }
        public static DiplomaticMediation15PairModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            XmlNode payload = root.SelectSingleNode("mediation");
            if (payload == null) throw new FormatException("Missing payload.");
            List<string> dlc = new List<string>();
            foreach (XmlNode node in payload.SelectNodes("dlcs/dlc")) dlc.Add(((XmlElement)node).GetAttribute("name"));
            int[] values = new int[15]; bool[] seen = new bool[15]; int count = 0;
            foreach (XmlNode node in payload.SelectNodes("pairs/pair"))
            {
                XmlElement element = (XmlElement)node;
                int index = Pair(Nation(element.GetAttribute("first")), Nation(element.GetAttribute("second")));
                if (seen[index]) throw new FormatException("Duplicate pair.");
                seen[index] = true; count++;
                int value;
                if (!Int32.TryParse(element.GetAttribute("credit"), NumberStyles.None, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid credit.");
                values[index] = value;
            }
            if (count != 15) throw new FormatException("Exactly 15 pairs required.");
            DiplomaticMediation15PairModel model = new DiplomaticMediation15PairModel(dlc, values);
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return model;
        }
    }
}
