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
    public enum LiraUnlockKind { Chapter = 0, Festival = 1, SignatureEvent = 2 }

    // A festival is keyed by calendar year and season; other entries are once per snapshot history.
    public sealed class LiraUnlockRecord
    {
        public LiraUnlockKind Kind { get; private set; }
        public string Id { get; private set; }
        public int Day { get; private set; }
        public int Year { get; private set; }

        public LiraUnlockRecord(LiraUnlockKind kind, string id, int day, int year)
        {
            if (!Enum.IsDefined(typeof(LiraUnlockKind), kind)) throw new ArgumentOutOfRangeException("kind");
            if (id == null) throw new ArgumentNullException("id");
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentException("An ID is required.", "id");
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            if (kind == LiraUnlockKind.Festival)
            {
                if (year < 0) throw new ArgumentOutOfRangeException("year");
            }
            else if (year != -1) throw new ArgumentOutOfRangeException("year");
            if (!LiraChronicleEightChapterUnlockModel.IsKnownId(kind, id))
                throw new ArgumentException("Unknown ID.", "id");
            Kind = kind; Id = id; Day = day; Year = year;
        }
    }

    // Pure, caller-driven ledger: advancing it neither fires incidents nor modifies a game save.
    public sealed class LiraChronicleEightChapterUnlockModel
    {
        private static readonly string[] ChapterIds = { "first_season", "year_one", "year_three", "year_five", "first_district_visit", "first_quest_completed", "first_alliance", "first_delegated_base" };
        private static readonly int[] ChapterDays = { 15, 60, 180, 300 };
        private static readonly string[] FestivalIds = { "Spring", "Summer", "Autumn", "Winter" };
        private static readonly string[] EventIds = { "INH_Lira_ArchiveSurvey", "INH_Lira_SeedSupply", "INH_Lira_ForgeContract", "INH_Lira_WhitecrownTreaty", "INH_Lira_TideringFloodRelief", "INH_Lira_SkymarkSignal" };
        private static readonly string[] SupportedDlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<LiraUnlockRecord> records;

        public IList<string> Dlcs { get { return dlcs; } }
        public IList<LiraUnlockRecord> Records { get { return records; } }

        internal static bool IsKnownId(LiraUnlockKind kind, string id)
        {
            string[] ids = kind == LiraUnlockKind.Chapter ? ChapterIds : kind == LiraUnlockKind.Festival ? FestivalIds : EventIds;
            return Array.IndexOf(ids, id) >= 0;
        }

        public LiraChronicleEightChapterUnlockModel(IEnumerable<string> dlcs, IEnumerable<LiraUnlockRecord> records)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (records == null) throw new ArgumentNullException("records");
            HashSet<string> seenDlcs = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                if (dlc == null) throw new ArgumentException("Null DLC.", "dlcs");
                if (Array.IndexOf(SupportedDlcs, dlc) < 0) throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seenDlcs.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
            }
            List<string> sortedDlcs = new List<string>(seenDlcs);
            sortedDlcs.Sort(StringComparer.Ordinal);
            this.dlcs = sortedDlcs.AsReadOnly();
            List<LiraUnlockRecord> copy = new List<LiraUnlockRecord>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            int lastDay = -1;
            int nextTimedChapter = 0;
            foreach (LiraUnlockRecord record in records)
            {
                if (record == null) throw new ArgumentException("Null record.", "records");
                if (record.Day < lastDay) throw new ArgumentException("Records must be in chronological order.", "records");
                string key = ((int)record.Kind).ToString(CultureInfo.InvariantCulture) + ":" + record.Id;
                if (record.Kind == LiraUnlockKind.Festival) key += ":" + record.Year.ToString(CultureInfo.InvariantCulture);
                if (!keys.Add(key)) throw new ArgumentException("Duplicate unlock.", "records");
                if (record.Kind == LiraUnlockKind.Chapter)
                {
                    int chapter = Array.IndexOf(ChapterIds, record.Id);
                    if (chapter < ChapterDays.Length)
                    {
                        if (chapter != nextTimedChapter || record.Day < ChapterDays[chapter])
                            throw new ArgumentException("Invalid timed chapter order or day.", "records");
                        nextTimedChapter++;
                    }
                }
                copy.Add(record);
                lastDay = record.Day;
            }
            this.records = copy.AsReadOnly();
        }

        public static LiraChronicleEightChapterUnlockModel Empty(IEnumerable<string> dlcs)
        {
            return new LiraChronicleEightChapterUnlockModel(dlcs, new LiraUnlockRecord[0]);
        }

        public LiraChronicleEightChapterUnlockModel WithUnlock(LiraUnlockRecord record)
        {
            if (record == null) throw new ArgumentNullException("record");
            List<LiraUnlockRecord> next = new List<LiraUnlockRecord>(records);
            next.Add(record);
            return new LiraChronicleEightChapterUnlockModel(dlcs, next);
        }

        public bool IsUnlocked(LiraUnlockKind kind, string id, int year)
        {
            // Validate the query using the same rules as a stored record.
            LiraUnlockRecord query = new LiraUnlockRecord(kind, id, 0, year);
            foreach (LiraUnlockRecord record in records)
                if (record.Kind == query.Kind && record.Id == query.Id && record.Year == query.Year) return true;
            return false;
        }
    }

    public static class LiraChronicleEightChapterUnlockXml
    {
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }

        private static string Render(LiraChronicleEightChapterUnlockModel model, string digest)
        {
            StringBuilder builder = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(builder, settings))
            {
                writer.WriteStartElement("liraUnlocks");
                writer.WriteAttributeString("version", "1");
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                writer.WriteStartElement("dlcs");
                foreach (string dlc in model.Dlcs)
                {
                    writer.WriteStartElement("dlc"); writer.WriteAttributeString("id", dlc); writer.WriteEndElement();
                }
                writer.WriteEndElement();
                writer.WriteStartElement("records");
                foreach (LiraUnlockRecord record in model.Records)
                {
                    writer.WriteStartElement("record");
                    writer.WriteAttributeString("kind", record.Kind.ToString());
                    writer.WriteAttributeString("id", record.Id);
                    writer.WriteAttributeString("day", Number(record.Day));
                    writer.WriteAttributeString("year", Number(record.Year));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return builder.ToString();
        }

        public static string Digest(LiraChronicleEightChapterUnlockModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            using (SHA256 hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(Render(model, null)))).Replace("-", "").ToLowerInvariant();
        }

        public static string Serialize(LiraChronicleEightChapterUnlockModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            return Render(model, Digest(model));
        }

        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }

        private static List<XmlElement> Children(XmlNode node)
        {
            List<XmlElement> children = new List<XmlElement>();
            foreach (XmlNode child in node.ChildNodes)
            {
                XmlElement element = child as XmlElement;
                if (element == null) throw new FormatException("Unexpected XML node.");
                children.Add(element);
            }
            return children;
        }

        private static int ParseNumber(string text)
        {
            int value;
            if (!Int32.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value) || Number(value) != text)
                throw new FormatException("Invalid integer.");
            return value;
        }

        public static LiraChronicleEightChapterUnlockModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.IgnoreWhitespace = true;
            settings.MaxCharactersInDocument = 4000000;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            List<XmlElement> roots = Children(document);
            if (roots.Count != 1 || roots[0].Name != "liraUnlocks") throw new FormatException("Invalid root.");
            XmlElement root = roots[0];
            Attributes(root, "version", "sha256");
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            string expected = root.GetAttribute("sha256");
            if (expected.Length != 64) throw new FormatException("Invalid digest.");
            List<XmlElement> sections = Children(root);
            if (sections.Count != 2 || sections[0].Name != "dlcs" || sections[1].Name != "records") throw new FormatException("Invalid sections.");
            Attributes(sections[0]); Attributes(sections[1]);
            List<string> dlcs = new List<string>();
            foreach (XmlElement element in Children(sections[0]))
            {
                if (element.Name != "dlc") throw new FormatException("Invalid DLC element.");
                Attributes(element, "id");
                if (Children(element).Count != 0) throw new FormatException("Invalid DLC contents.");
                dlcs.Add(element.GetAttribute("id"));
            }
            List<LiraUnlockRecord> records = new List<LiraUnlockRecord>();
            foreach (XmlElement element in Children(sections[1]))
            {
                if (element.Name != "record") throw new FormatException("Invalid record element.");
                Attributes(element, "kind", "id", "day", "year");
                if (Children(element).Count != 0) throw new FormatException("Invalid record contents.");
                LiraUnlockKind kind;
                string kindText = element.GetAttribute("kind");
                if (!Enum.TryParse<LiraUnlockKind>(kindText, false, out kind) || !Enum.IsDefined(typeof(LiraUnlockKind), kind) || kind.ToString() != kindText)
                    throw new FormatException("Invalid record kind.");
                records.Add(new LiraUnlockRecord(kind, element.GetAttribute("id"), ParseNumber(element.GetAttribute("day")), ParseNumber(element.GetAttribute("year"))));
            }
            LiraChronicleEightChapterUnlockModel model = new LiraChronicleEightChapterUnlockModel(dlcs, records);
            if (!String.Equals(expected, Digest(model), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
