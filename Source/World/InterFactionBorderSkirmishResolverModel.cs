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
    // Policy assumptions: simultaneous losses are 10% of opposing strength, capped
    // by own strength. A side at or below 20% of its initial strength seeks a truce.
    public sealed class InterFactionBorderSkirmishResolverModel
    {
        private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] SupportedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlc;
        private readonly ReadOnlyCollection<int> initial;
        private readonly ReadOnlyCollection<int> strength;
        public IList<string> Dlc { get { return dlc; } }
        public IList<int> InitialStrength { get { return initial; } }
        public IList<int> Strength { get { return strength; } }
        public int Round { get; private set; }
        public string First { get; private set; }
        public string Second { get; private set; }
        public bool Ceasefire { get; private set; }

        public InterFactionBorderSkirmishResolverModel(IEnumerable<string> dlc, IEnumerable<int> strengths, string first, string second)
            : this(dlc, CopyStrengths(strengths), first, second) { }

        private InterFactionBorderSkirmishResolverModel(IEnumerable<string> packs, List<int> values, string first, string second)
            : this(packs, values, values, first, second, 0) { }

        private static List<int> CopyStrengths(IEnumerable<int> values)
        {
            if (values == null) throw new ArgumentNullException("strengths");
            return new List<int>(values);
        }

        private InterFactionBorderSkirmishResolverModel(IEnumerable<string> packs, IEnumerable<int> starting, IEnumerable<int> current, string first, string second, int round)
        {
            if (packs == null || starting == null || current == null) throw new ArgumentNullException("input");
            int a = NationIndex(first), b = NationIndex(second);
            if (a == b) throw new ArgumentException("Nations must differ.");
            List<string> p = new List<string>();
            foreach (string pack in packs)
            {
                if (Array.IndexOf(SupportedDlc, pack) < 0) throw new ArgumentException("Unsupported DLC.");
                if (p.Contains(pack)) throw new ArgumentException("Duplicate DLC.");
                p.Add(pack);
            }
            p.Sort(StringComparer.Ordinal);
            List<int> s = new List<int>(starting), c = new List<int>(current);
            if (s.Count != 6 || c.Count != 6) throw new ArgumentException("Exactly six strengths required.");
            for (int i = 0; i < 6; i++)
                if (s[i] < 1 || s[i] > 1000000 || c[i] < 0 || c[i] > s[i]) throw new ArgumentOutOfRangeException("strength");
            if (round < 0) throw new ArgumentOutOfRangeException("round");
            this.dlc = p.AsReadOnly(); initial = s.AsReadOnly(); strength = c.AsReadOnly();
            First = first; Second = second; Round = round;
            Ceasefire = (long)c[a] * 5 <= s[a] || (long)c[b] * 5 <= s[b];
        }

        private static int NationIndex(string nation)
        {
            if (String.IsNullOrEmpty(nation)) throw new ArgumentException("Nation is required.");
            int index = Array.IndexOf(Nations, nation);
            if (index < 0) throw new ArgumentException("Unknown nation.");
            return index;
        }

        public InterFactionBorderSkirmishResolverModel ResolveRound()
        {
            if (Ceasefire) throw new InvalidOperationException("Ceasefire is active.");
            if (Round == Int32.MaxValue) throw new InvalidOperationException("Round limit reached.");
            int a = NationIndex(First), b = NationIndex(Second);
            int[] next = new int[6]; strength.CopyTo(next, 0);
            int lossA = Math.Min(next[a], Math.Max(1, next[b] / 10));
            int lossB = Math.Min(next[b], Math.Max(1, next[a] / 10));
            next[a] -= lossA; next[b] -= lossB;
            return new InterFactionBorderSkirmishResolverModel(dlc, initial, next, First, Second, Round + 1);
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("Skirmish"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("first", First); w.WriteAttributeString("second", Second);
                w.WriteAttributeString("round", Round.ToString(CultureInfo.InvariantCulture));
                w.WriteStartElement("Dlc"); foreach (string pack in dlc) w.WriteElementString("Pack", pack); w.WriteEndElement();
                w.WriteStartElement("Nations");
                for (int i = 0; i < 6; i++) { w.WriteStartElement("Nation"); w.WriteAttributeString("name", Nations[i]); w.WriteAttributeString("initial", initial[i].ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("strength", strength[i].ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value)); StringBuilder b = new StringBuilder();
                foreach (byte x in bytes) b.Append(x.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string Digest { get { return Hash(Payload()); } }
        public string Serialize() { return "<Envelope digest=\"" + Digest + "\">" + Payload() + "</Envelope>"; }
        public static InterFactionBorderSkirmishResolverModel Deserialize(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 100000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "Envelope" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid envelope.");
            XmlElement data = (XmlElement)root.FirstChild;
            if (data.Name != "Skirmish" || data.ChildNodes.Count != 2 || data.ChildNodes[0].Name != "Dlc" || data.ChildNodes[1].Name != "Nations") throw new FormatException("Invalid payload.");
            List<string> packs = new List<string>(); foreach (XmlNode n in data.ChildNodes[0].ChildNodes) { if (n.Name != "Pack") throw new FormatException("Invalid DLC."); packs.Add(n.InnerText); }
            List<int> start = new List<int>(), current = new List<int>(); int index = 0;
            foreach (XmlNode n in data.ChildNodes[1].ChildNodes)
            {
                XmlElement e = n as XmlElement;
                if (e == null || e.Name != "Nation" || index >= 6 || e.GetAttribute("name") != Nations[index]) throw new FormatException("Invalid nation.");
                start.Add(Int32.Parse(e.GetAttribute("initial"), NumberStyles.None, CultureInfo.InvariantCulture)); current.Add(Int32.Parse(e.GetAttribute("strength"), NumberStyles.None, CultureInfo.InvariantCulture)); index++;
            }
            int round = Int32.Parse(data.GetAttribute("round"), NumberStyles.None, CultureInfo.InvariantCulture);
            InterFactionBorderSkirmishResolverModel result = new InterFactionBorderSkirmishResolverModel(packs, start, current, data.GetAttribute("first"), data.GetAttribute("second"), round);
            if (!String.Equals(xml, result.Serialize(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt XML.");
            return result;
        }
    }
}
