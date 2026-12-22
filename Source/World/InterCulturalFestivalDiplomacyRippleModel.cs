using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    // Standalone balance assumptions, not native game or save behavior:
    // events at most 60 days apart form a streak, regardless of host or kind.
    // Each additional consecutive event adds 25% to the divisor, capped at
    // the twentieth event. Integer effects round down. A longer gap resets it.
    public sealed class InterCulturalFestivalEntry
    {
        private readonly ReadOnlyCollection<string> participants;
        private readonly ReadOnlyCollection<string> dlcs;
        public int Day { get; private set; }
        public string Kind { get; private set; }
        public string Host { get; private set; }
        public int Quality { get; private set; }
        public ReadOnlyCollection<string> Participants { get { return participants; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }

        public InterCulturalFestivalEntry(int day, string kind, string host, int quality,
            IEnumerable<string> participants, IEnumerable<string> dlcs)
        {
            if (day < 0 || day > 1000000) throw new ArgumentOutOfRangeException("day");
            if (kind == null) throw new ArgumentNullException("kind");
            if (kind != "Festival" && kind != "JointCeremony") throw new ArgumentException("Unknown event kind.", "kind");
            InterCulturalFestivalDiplomacyRippleModel.NationIndex(host);
            if (quality < 0 || quality > 100) throw new ArgumentOutOfRangeException("quality");
            if (participants == null) throw new ArgumentNullException("participants");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            bool[] nations = new bool[6];
            foreach (string participant in participants)
            {
                int i = InterCulturalFestivalDiplomacyRippleModel.NationIndex(participant);
                if (nations[i]) throw new ArgumentException("Duplicate participant.", "participants");
                nations[i] = true;
            }
            List<string> orderedNations = new List<string>();
            for (int i = 0; i < nations.Length; i++)
                if (nations[i]) orderedNations.Add(InterCulturalFestivalDiplomacyRippleModel.NationName(i));
            if (orderedNations.Count < 2 || !nations[InterCulturalFestivalDiplomacyRippleModel.NationIndex(host)])
                throw new ArgumentException("At least two participants, including the host, are required.", "participants");
            bool[] packs = new bool[4];
            foreach (string dlc in dlcs)
            {
                int i = InterCulturalFestivalDiplomacyRippleModel.DlcIndex(dlc);
                if (packs[i]) throw new ArgumentException("Duplicate DLC.", "dlcs");
                packs[i] = true;
            }
            List<string> orderedDlcs = new List<string>();
            for (int i = 0; i < packs.Length; i++)
                if (packs[i]) orderedDlcs.Add(InterCulturalFestivalDiplomacyRippleModel.DlcName(i));
            Day = day; Kind = kind; Host = host; Quality = quality;
            this.participants = orderedNations.AsReadOnly();
            this.dlcs = orderedDlcs.AsReadOnly();
        }
    }

    public sealed class InterCulturalFestivalEffect
    {
        public InterCulturalFestivalEntry Entry { get; private set; }
        public int ConsecutiveCount { get; private set; }
        public int GoodwillPerPair { get; private set; }
        public int MoralePerNation { get; private set; }
        internal InterCulturalFestivalEffect(InterCulturalFestivalEntry entry, int count)
        {
            Entry = entry; ConsecutiveCount = count;
            int divisor = 100 + 25 * (Math.Min(count, 20) - 1);
            int goodwillBase = entry.Kind == "Festival" ? 4 : 6;
            int moraleBase = entry.Kind == "Festival" ? 8 : 6;
            GoodwillPerPair = goodwillBase * entry.Quality / divisor;
            MoralePerNation = moraleBase * entry.Quality / divisor;
        }

        public int ApplyGoodwill(string first, string second, int current)
        {
            InterCulturalFestivalDiplomacyRippleModel.NationIndex(first);
            InterCulturalFestivalDiplomacyRippleModel.NationIndex(second);
            if (first == second || !Entry.Participants.Contains(first) || !Entry.Participants.Contains(second))
                throw new ArgumentException("Two distinct participating nations are required.");
            if (current < -100 || current > 100) throw new ArgumentOutOfRangeException("current");
            return Math.Min(100, current + GoodwillPerPair);
        }

        public int GetMorale(string nation)
        {
            InterCulturalFestivalDiplomacyRippleModel.NationIndex(nation);
            if (!Entry.Participants.Contains(nation)) throw new ArgumentException("Nation is not participating.", "nation");
            return MoralePerNation;
        }
    }

    public sealed class InterCulturalFestivalDiplomacyRippleModel
    {
        private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<InterCulturalFestivalEffect> effects;
        public ReadOnlyCollection<InterCulturalFestivalEffect> Effects { get { return effects; } }

        internal static string NationName(int index) { return Nations[index]; }
        internal static string DlcName(int index) { return Packs[index]; }
        internal static int NationIndex(string value) { return Index(value, Nations, "nation"); }
        internal static int DlcIndex(string value) { return Index(value, Packs, "dlc"); }
        private static int Index(string value, string[] values, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            for (int i = 0; i < values.Length; i++)
                if (String.Equals(value, values[i], StringComparison.Ordinal)) return i;
            throw new ArgumentException("Unknown or empty value.", parameter);
        }

        public InterCulturalFestivalDiplomacyRippleModel(IEnumerable<InterCulturalFestivalEntry> entries)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            List<InterCulturalFestivalEffect> result = new List<InterCulturalFestivalEffect>();
            int previousDay = -1;
            int streak = 0;
            foreach (InterCulturalFestivalEntry entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null entry.", "entries");
                if (result.Count == 10000) throw new ArgumentException("Too many entries.", "entries");
                if (entry.Day <= previousDay) throw new ArgumentException("Days must be strictly increasing.", "entries");
                streak = previousDay >= 0 && entry.Day - previousDay <= 60 ? streak + 1 : 1;
                result.Add(new InterCulturalFestivalEffect(entry, streak));
                previousDay = entry.Day;
            }
            effects = result.AsReadOnly();
        }

        // Digest covers the UTF-8 bytes of the canonical history element, not the
        // outer envelope. It detects corruption but is not an authentication code.
        public string Digest { get { return Hash(HistoryXml()); } }

        public string ToXml()
        {
            string history = HistoryXml();
            return "<FestivalRipple version=\"1\" sha256=\"" + Hash(history) + "\">" + history + "</FestivalRipple>";
        }

        private string HistoryXml()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("History");
                foreach (InterCulturalFestivalEffect effect in effects)
                {
                    InterCulturalFestivalEntry entry = effect.Entry;
                    writer.WriteStartElement("Event");
                    writer.WriteAttributeString("day", XmlConvert.ToString(entry.Day));
                    writer.WriteAttributeString("kind", entry.Kind);
                    writer.WriteAttributeString("host", entry.Host);
                    writer.WriteAttributeString("quality", XmlConvert.ToString(entry.Quality));
                    writer.WriteStartElement("Participants");
                    foreach (string nation in entry.Participants) writer.WriteElementString("Nation", nation);
                    writer.WriteEndElement();
                    writer.WriteStartElement("Dlcs");
                    foreach (string dlc in entry.Dlcs) writer.WriteElementString("Dlc", dlc);
                    writer.WriteEndElement();
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }

        private static string Hash(string value)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(value);
            using (SHA256 algorithm = SHA256.Create())
            {
                byte[] digest = algorithm.ComputeHash(bytes);
                StringBuilder text = new StringBuilder(64);
                foreach (byte b in digest) text.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return text.ToString();
            }
        }

        public static InterCulturalFestivalDiplomacyRippleModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 4000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.IgnoreWhitespace = true; settings.MaxCharactersInDocument = 4000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            if (document.ChildNodes.Count != 1) throw new FormatException("Unexpected document content.");
            XmlElement root = Element(document.DocumentElement, "FestivalRipple", new string[] { "version", "sha256" });
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            string expected = root.GetAttribute("sha256");
            if (expected.Length != 64) throw new FormatException("Invalid digest.");
            if (root.ChildNodes.Count != 1) throw new FormatException("Invalid envelope.");
            XmlElement history = Element(root.ChildNodes[0], "History", new string[0]);
            List<InterCulturalFestivalEntry> entries = new List<InterCulturalFestivalEntry>();
            foreach (XmlNode node in history.ChildNodes)
            {
                if (entries.Count == 10000) throw new FormatException("Too many entries.");
                XmlElement item = Element(node, "Event", new string[] { "day", "kind", "host", "quality" });
                if (item.ChildNodes.Count != 2) throw new FormatException("Invalid event children.");
                XmlElement nations = Element(item.ChildNodes[0], "Participants", new string[0]);
                XmlElement packs = Element(item.ChildNodes[1], "Dlcs", new string[0]);
                List<string> participants = ReadValues(nations, "Nation", 6);
                List<string> dlcs = ReadValues(packs, "Dlc", 4);
                int day = XmlConvert.ToInt32(item.GetAttribute("day"));
                int quality = XmlConvert.ToInt32(item.GetAttribute("quality"));
                entries.Add(new InterCulturalFestivalEntry(day, item.GetAttribute("kind"), item.GetAttribute("host"), quality, participants, dlcs));
            }
            InterCulturalFestivalDiplomacyRippleModel model = new InterCulturalFestivalDiplomacyRippleModel(entries);
            if (!String.Equals(expected, model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }

        private static XmlElement Element(XmlNode node, string name, string[] attributes)
        {
            XmlElement element = node as XmlElement;
            if (element == null || element.Name != name || element.NamespaceURI.Length != 0 || element.Attributes.Count != attributes.Length)
                throw new FormatException("Invalid element: " + name);
            foreach (string attribute in attributes)
                if (!element.HasAttribute(attribute)) throw new FormatException("Missing attribute: " + attribute);
            return element;
        }

        private static List<string> ReadValues(XmlElement parent, string name, int limit)
        {
            List<string> values = new List<string>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                if (values.Count == limit) throw new FormatException("Too many values.");
                XmlElement element = Element(node, name, new string[0]);
                if (element.ChildNodes.Count != 1 || element.FirstChild.NodeType != XmlNodeType.Text)
                    throw new FormatException("Invalid value.");
                values.Add(element.InnerText);
            }
            return values;
        }
    }
}
