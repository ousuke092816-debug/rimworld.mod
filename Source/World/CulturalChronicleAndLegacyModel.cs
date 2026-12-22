using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum ChronicleCategory
    {
        Founding, CityTierUp, TreatySigned, SiegeDefended, CityReclaimed,
        RelicRecovered, TechExchanged, CoalitionVictory, GenerationalSuccession
    }

    public sealed class ChronicleEntry
    {
        public int Sequence { get; private set; }
        public long Tick { get; private set; }
        public ChronicleCategory Category { get; private set; }
        public string Nation { get; private set; }
        public string Culture { get; private set; }
        public string Subject { get; private set; }
        public string Detail { get; private set; }
        public string PreviousHash { get; private set; }
        public string EntryHash { get; private set; }

        internal ChronicleEntry(int sequence, long tick, ChronicleCategory category, string nation,
            string culture, string subject, string detail, string previousHash)
        {
            Sequence = sequence; Tick = tick; Category = category; Nation = nation;
            Culture = culture; Subject = subject; Detail = detail; PreviousHash = previousHash;
            EntryHash = ChronicleHash.Compute("entry-v1", sequence.ToString(CultureInfo.InvariantCulture),
                tick.ToString(CultureInfo.InvariantCulture), category.ToString(), nation, culture, subject, detail, previousHash);
        }
    }

    // A monument is a read-only memorial projection of a recorded milestone, not a spawned game object.
    public sealed class CulturalMonument
    {
        public ChronicleEntry Milestone { get; private set; }
        internal CulturalMonument(ChronicleEntry milestone) { Milestone = milestone; }
        public string RenderEnglish() { return CulturalChronicleNarrative.RenderEnglish(Milestone); }
        public string RenderJapanese() { return CulturalChronicleNarrative.RenderJapanese(Milestone); }
    }

    public sealed class CulturalChronicleAndLegacyModel
    {
        public const string GenesisHash = "0000000000000000000000000000000000000000000000000000000000000000";
        private readonly List<ChronicleEntry> entries = new List<ChronicleEntry>();
        public IList<ChronicleEntry> Entries { get { return entries.AsReadOnly(); } }
        public string StateDigest
        {
            get { return ChronicleHash.Compute("chronicle-state-v1", entries.Count.ToString(CultureInfo.InvariantCulture),
                entries.Count == 0 ? GenesisHash : entries[entries.Count - 1].EntryHash); }
        }

        public ChronicleEntry Append(long tick, ChronicleCategory category, string nation, string culture, string subject, string detail)
        {
            if (tick < 0 || (entries.Count != 0 && tick < entries[entries.Count - 1].Tick))
                throw new ArgumentException("Invalid chronicle tick.");
            if (!Enum.IsDefined(typeof(ChronicleCategory), category)) throw new ArgumentException("Invalid chronicle category.");
            ChronicleText.Validate(nation, false); ChronicleText.Validate(culture, false);
            ChronicleText.Validate(subject, false); ChronicleText.Validate(detail, true);
            if (entries.Count == Int32.MaxValue) throw new InvalidOperationException("Chronicle is full.");
            string previous = entries.Count == 0 ? GenesisHash : entries[entries.Count - 1].EntryHash;
            ChronicleEntry entry = new ChronicleEntry(entries.Count + 1, tick, category, nation, culture, subject, detail, previous);
            entries.Add(entry);
            return entry;
        }

        // Null filters match everything; comparisons are ordinal and pagination follows append order.
        public IList<ChronicleEntry> Query(string nation, string culture, ChronicleCategory? category, int offset, int limit)
        {
            if (offset < 0 || limit < 0) throw new ArgumentException("Invalid page.");
            if (category.HasValue && !Enum.IsDefined(typeof(ChronicleCategory), category.Value)) throw new ArgumentException("Invalid chronicle category.");
            List<ChronicleEntry> result = new List<ChronicleEntry>();
            int skipped = 0;
            foreach (ChronicleEntry entry in entries)
            {
                if ((nation != null && !String.Equals(nation, entry.Nation, StringComparison.Ordinal)) ||
                    (culture != null && !String.Equals(culture, entry.Culture, StringComparison.Ordinal)) ||
                    (category.HasValue && category.Value != entry.Category)) continue;
                if (skipped < offset) { skipped++; continue; }
                if (result.Count == limit) break;
                result.Add(entry);
            }
            return result.AsReadOnly();
        }

        public CulturalMonument Memorialize(int sequence)
        {
            if (sequence <= 0 || sequence > entries.Count) throw new ArgumentException("Unknown milestone.");
            return new CulturalMonument(entries[sequence - 1]);
        }
    }

    public static class CulturalChronicleNarrative
    {
        private static readonly string[] English = { "founded", "advanced the city", "signed a treaty", "defended a siege",
            "reclaimed the city", "recovered a relic", "exchanged technology", "won a coalition victory", "marked a generational succession" };
        private static readonly string[] Japanese = { "を建国した", "の都市を発展させた", "で条約を締結した", "で包囲戦を防衛した",
            "の都市を奪還した", "で遺物を回収した", "で技術を交換した", "で連合軍の勝利を収めた", "で世代交代を迎えた" };

        public static string RenderEnglish(ChronicleEntry entry)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            return "<b>" + ChronicleText.Escape(entry.Nation) + "</b> (" + ChronicleText.Escape(entry.Culture) + ") " +
                English[(int)entry.Category] + ": " + ChronicleText.Escape(entry.Subject) + Detail(entry.Detail) + ".";
        }
        public static string RenderJapanese(ChronicleEntry entry)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            return "<b>" + ChronicleText.Escape(entry.Nation) + "</b>（" + ChronicleText.Escape(entry.Culture) + "）は" +
                ChronicleText.Escape(entry.Subject) + Japanese[(int)entry.Category] + Detail(entry.Detail) + "。";
        }
        private static string Detail(string value) { return value.Length == 0 ? "" : " (" + ChronicleText.Escape(value) + ")"; }
    }

    internal static class ChronicleText
    {
        internal static void Validate(string value, bool emptyAllowed)
        {
            if (value == null || value.Length > 1024 || (!emptyAllowed && String.IsNullOrWhiteSpace(value)))
                throw new ArgumentException("Invalid chronicle text.");
            try { XmlConvert.VerifyXmlChars(value); }
            catch (Exception e) { if (!(e is XmlException) && !(e is ArgumentException)) throw; throw new ArgumentException("Invalid chronicle text."); }
        }
        internal static string Escape(string value)
        {
            return value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&apos;");
        }
    }

    internal static class ChronicleHash
    {
        internal static string Compute(params string[] values)
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream, new UTF8Encoding(false, true)))
            {
                foreach (string value in values)
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(value);
                    writer.Write(bytes.Length); writer.Write(bytes);
                }
                writer.Flush();
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(stream.ToArray());
                    StringBuilder text = new StringBuilder(64);
                    foreach (byte b in hash) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                    return text.ToString();
                }
            }
        }
    }

    public static class CulturalChronicleXmlCodec
    {
        public static string Write(CulturalChronicleAndLegacyModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.NewLineHandling = NewLineHandling.Entitize;
            StringBuilder output = new StringBuilder();
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("chronicle"); writer.WriteAttributeString("version", "1"); writer.WriteAttributeString("digest", model.StateDigest);
                foreach (ChronicleEntry e in model.Entries)
                {
                    writer.WriteStartElement("entry");
                    writer.WriteAttributeString("sequence", e.Sequence.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("tick", e.Tick.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("category", e.Category.ToString());
                    writer.WriteAttributeString("nation", e.Nation); writer.WriteAttributeString("culture", e.Culture);
                    writer.WriteAttributeString("subject", e.Subject); writer.WriteAttributeString("detail", e.Detail);
                    writer.WriteAttributeString("previousHash", e.PreviousHash); writer.WriteAttributeString("entryHash", e.EntryHash);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        public static CulturalChronicleAndLegacyModel Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            try { return ReadChecked(xml); }
            catch (Exception e)
            {
                if (e is XmlException || e is ArgumentException || e is FormatException || e is OverflowException || e is InvalidOperationException)
                    throw new FormatException("Invalid cultural chronicle XML.");
                throw;
            }
        }

        private static CulturalChronicleAndLegacyModel ReadChecked(string xml)
        {
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 16777216;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "chronicle" || root.NamespaceURI.Length != 0) throw new FormatException();
            foreach (XmlNode node in doc.ChildNodes)
                if (node != root && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace) throw new FormatException();
            CheckAttributes(root, new string[] { "version", "digest" });
            if (root.GetAttribute("version") != "1") throw new FormatException();
            CulturalChronicleAndLegacyModel model = new CulturalChronicleAndLegacyModel();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "entry" || element.NamespaceURI.Length != 0 || element.HasChildNodes) throw new FormatException();
                CheckAttributes(element, new string[] { "sequence", "tick", "category", "nation", "culture", "subject", "detail", "previousHash", "entryHash" });
                int sequence = Int32.Parse(element.GetAttribute("sequence"), NumberStyles.None, CultureInfo.InvariantCulture);
                long tick = Int64.Parse(element.GetAttribute("tick"), NumberStyles.None, CultureInfo.InvariantCulture);
                if (sequence.ToString(CultureInfo.InvariantCulture) != element.GetAttribute("sequence") || tick.ToString(CultureInfo.InvariantCulture) != element.GetAttribute("tick")) throw new FormatException();
                ChronicleCategory category;
                if (!Enum.TryParse<ChronicleCategory>(element.GetAttribute("category"), false, out category) || !Enum.IsDefined(typeof(ChronicleCategory), category) || category.ToString() != element.GetAttribute("category")) throw new FormatException();
                ChronicleEntry entry = model.Append(tick, category, element.GetAttribute("nation"), element.GetAttribute("culture"), element.GetAttribute("subject"), element.GetAttribute("detail"));
                if (entry.Sequence != sequence || entry.PreviousHash != element.GetAttribute("previousHash") || entry.EntryHash != element.GetAttribute("entryHash")) throw new FormatException();
            }
            if (model.StateDigest != root.GetAttribute("digest")) throw new FormatException();
            return model;
        }
        private static void CheckAttributes(XmlElement element, string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException();
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException();
            foreach (XmlAttribute attribute in element.Attributes) if (attribute.NamespaceURI.Length != 0) throw new FormatException();
        }
    }
}
