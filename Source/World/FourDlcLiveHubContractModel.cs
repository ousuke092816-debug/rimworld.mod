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
    // This is a standalone contract. Identifiers and records are supplied by the caller;
    // no game definitions, side effects, or native save compatibility are implied.
    public enum HubAction { Title = 1, Permit = 2, Genepack = 3, Ceremony = 4, OrbitalScan = 5 }

    public sealed class HubRecord
    {
        private readonly ReadOnlyCollection<int> genes;
        public string Id { get; private set; }
        public HubAction Action { get; private set; }
        public string Culture { get; private set; }
        public int TitleTier { get; private set; }
        public ReadOnlyCollection<int> Genes { get { return genes; } }

        public HubRecord(string id, HubAction action, string culture, int titleTier, IEnumerable<int> geneIndices)
        {
            FourDlcLiveHubContractModel.ValidateToken(id, "id");
            if (geneIndices == null) throw new ArgumentNullException("geneIndices");
            if (action < HubAction.Title || action > HubAction.OrbitalScan) throw new ArgumentOutOfRangeException("action");
            if (culture == null) throw new ArgumentNullException("culture");
            if (action == HubAction.OrbitalScan)
            {
                if (culture.Length != 0) throw new ArgumentException("Orbital scans do not take a culture.", "culture");
            }
            else FourDlcLiveHubContractModel.ValidateCulture(culture);
            if (action == HubAction.Title)
            {
                if (titleTier < 1 || titleTier > 3) throw new ArgumentOutOfRangeException("titleTier");
            }
            else if (titleTier != 0) throw new ArgumentOutOfRangeException("titleTier");
            List<int> copy = new List<int>();
            foreach (int gene in geneIndices)
            {
                if (gene < 1 || gene > 300) throw new ArgumentOutOfRangeException("geneIndices");
                if (copy.Contains(gene)) throw new ArgumentException("Duplicate gene index.", "geneIndices");
                copy.Add(gene);
                if (copy.Count > 2) throw new ArgumentException("At most two genes per pack.", "geneIndices");
            }
            if (action == HubAction.Genepack ? copy.Count == 0 : copy.Count != 0)
                throw new ArgumentException("Gene indices do not match action.", "geneIndices");
            copy.Sort();
            Id = id; Action = action; Culture = culture; TitleTier = titleTier; genes = copy.AsReadOnly();
        }
    }

    public sealed class HubSnapshot
    {
        private readonly ReadOnlyCollection<HubRecord> history;
        public int Mask { get; private set; }
        public ReadOnlyCollection<HubRecord> History { get { return history; } }

        public HubSnapshot(int mask, IEnumerable<HubRecord> records)
        {
            FourDlcLiveHubContractModel.ValidateMask(mask);
            if (records == null) throw new ArgumentNullException("records");
            List<HubRecord> copy = new List<HubRecord>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (HubRecord record in records)
            {
                if (record == null) throw new ArgumentException("Null record.", "records");
                if (!ids.Add(record.Id)) throw new ArgumentException("Duplicate record id.", "records");
                copy.Add(record);
                if (copy.Count > 10000) throw new ArgumentException("Too many records.", "records");
            }
            Mask = mask; history = copy.AsReadOnly();
        }

        public HubSnapshot WithMask(int mask) { return new HubSnapshot(mask, history); }
        public HubSnapshot Append(HubRecord record)
        {
            if (record == null) throw new ArgumentNullException("record");
            if (!IsAvailable(record.Action)) throw new InvalidOperationException("Required DLC is unavailable.");
            List<HubRecord> next = new List<HubRecord>(history); next.Add(record);
            return new HubSnapshot(Mask, next);
        }
        public bool IsAvailable(HubAction action)
        { return (Mask & FourDlcLiveHubContractModel.RequiredMask(action)) != 0; }
        public ReadOnlyCollection<HubRecord> AvailableHistory()
        {
            List<HubRecord> result = new List<HubRecord>();
            foreach (HubRecord record in history) if (IsAvailable(record.Action)) result.Add(record);
            return result.AsReadOnly();
        }
    }

    public static class FourDlcLiveHubContractModel
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

        public static int MaskFromDlcs(IEnumerable<string> names)
        {
            if (names == null) throw new ArgumentNullException("names");
            int mask = 0;
            foreach (string name in names)
            {
                if (name == null) throw new ArgumentException("Null DLC name.", "names");
                int index = Array.IndexOf(Dlcs, name);
                if (index < 0) throw new ArgumentException("Unsupported DLC name.", "names");
                int bit = 1 << index;
                if ((mask & bit) != 0) throw new ArgumentException("Duplicate DLC name.", "names");
                mask |= bit;
            }
            return mask;
        }
        public static ReadOnlyCollection<string> TitleIds()
        {
            List<string> result = new List<string>();
            foreach (string culture in Cultures)
                for (int tier = 1; tier <= 3; tier++)
                    result.Add("INH_Title_" + culture + "_" + tier.ToString(CultureInfo.InvariantCulture));
            return result.AsReadOnly();
        }
        internal static void ValidateMask(int mask)
        { if (mask < 0 || mask > 15) throw new ArgumentOutOfRangeException("mask"); }
        internal static void ValidateCulture(string culture)
        { if (Array.IndexOf(Cultures, culture) < 0) throw new ArgumentException("Unknown culture.", "culture"); }
        internal static void ValidateToken(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 96 || value.IndexOf("\u0041\u006e\u006f\u006d\u0061\u006c\u0079", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid identifier.", name);
            foreach (char c in value)
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid identifier.", name);
        }
        internal static int RequiredMask(HubAction action)
        {
            switch (action)
            {
                case HubAction.Title: case HubAction.Permit: return 1;
                case HubAction.Ceremony: return 2;
                case HubAction.Genepack: return 4;
                case HubAction.OrbitalScan: return 8;
                default: throw new ArgumentOutOfRangeException("action");
            }
        }
    }

    public static class FourDlcLiveHubXml
    {
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static XmlWriterSettings Settings()
        { return new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None }; }
        private static void WritePayload(XmlWriter writer, HubSnapshot state)
        {
            writer.WriteStartElement("hub"); writer.WriteAttributeString("version", "1"); writer.WriteAttributeString("mask", Number(state.Mask));
            foreach (HubRecord record in state.History)
            {
                writer.WriteStartElement("record");
                writer.WriteAttributeString("id", record.Id); writer.WriteAttributeString("action", Number((int)record.Action));
                writer.WriteAttributeString("culture", record.Culture); writer.WriteAttributeString("tier", Number(record.TitleTier));
                foreach (int gene in record.Genes) { writer.WriteStartElement("gene"); writer.WriteAttributeString("index", Number(gene)); writer.WriteEndElement(); }
                writer.WriteEndElement();
            }
            writer.WriteEndElement();
        }
        private static string Payload(HubSnapshot state)
        {
            StringBuilder text = new StringBuilder();
            using (XmlWriter writer = XmlWriter.Create(text, Settings())) WritePayload(writer, state);
            return text.ToString();
        }
        private static string Digest(string payload)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(payload);
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes); StringBuilder text = new StringBuilder(64);
                foreach (byte b in hash) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return text.ToString();
            }
        }
        public static string Serialize(HubSnapshot state)
        {
            if (state == null) throw new ArgumentNullException("state");
            string payload = Payload(state); StringBuilder text = new StringBuilder();
            using (XmlWriter writer = XmlWriter.Create(text, Settings()))
            {
                writer.WriteStartElement("snapshot"); writer.WriteAttributeString("sha256", Digest(payload));
                WritePayload(writer, state); writer.WriteEndElement();
            }
            return text.ToString();
        }
        private static int ParseInt(string value)
        {
            int result;
            if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result)) throw new FormatException("Invalid integer.");
            return result;
        }
        public static HubSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement hub = root.FirstChild as XmlElement;
            if (hub == null || hub.Name != "hub" || hub.GetAttribute("version") != "1") throw new FormatException("Invalid hub.");
            List<HubRecord> records = new List<HubRecord>();
            foreach (XmlNode child in hub.ChildNodes)
            {
                XmlElement element = child as XmlElement;
                if (element == null || element.Name != "record") throw new FormatException("Invalid record.");
                List<int> genes = new List<int>();
                foreach (XmlNode item in element.ChildNodes)
                {
                    XmlElement gene = item as XmlElement;
                    if (gene == null || gene.Name != "gene" || gene.HasChildNodes) throw new FormatException("Invalid gene.");
                    genes.Add(ParseInt(gene.GetAttribute("index")));
                }
                records.Add(new HubRecord(element.GetAttribute("id"), (HubAction)ParseInt(element.GetAttribute("action")), element.GetAttribute("culture"), ParseInt(element.GetAttribute("tier")), genes));
                if (records.Count > 10000) throw new FormatException("Too many records.");
            }
            HubSnapshot state = new HubSnapshot(ParseInt(hub.GetAttribute("mask")), records);
            // Re-encoding enforces the exact schema, canonical ordering and checksum together.
            if (!String.Equals(Serialize(state), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt snapshot.");
            return state;
        }
    }
}
