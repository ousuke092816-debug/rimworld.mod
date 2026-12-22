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
    // Days are non-negative integer game days. A last day of -1 means never used.
    public sealed class SixNationOfficeRecord
    {
        public string Nation { get; private set; }
        public int Rank { get; private set; }
        public int Honor { get; private set; }
        public int DiplomaticTrust { get; private set; }
        public int LastCharterDay { get; private set; }
        public int CharterCount { get; private set; }

        public SixNationOfficeRecord(string nation, int rank, int honor, int diplomaticTrust, int lastCharterDay, int charterCount)
        {
            SixNationPublicOfficeHonorModel.ValidateNation(nation);
            if (rank < 0 || rank > 3) throw new ArgumentOutOfRangeException("rank");
            if (honor < 0) throw new ArgumentOutOfRangeException("honor");
            if (diplomaticTrust < 0) throw new ArgumentOutOfRangeException("diplomaticTrust");
            if (lastCharterDay < -1) throw new ArgumentOutOfRangeException("lastCharterDay");
            if (charterCount < 0 || (charterCount == 0) != (lastCharterDay == -1)) throw new ArgumentOutOfRangeException("charterCount");
            Nation = nation; Rank = rank; Honor = honor; DiplomaticTrust = diplomaticTrust;
            LastCharterDay = lastCharterDay; CharterCount = charterCount;
        }
    }

    public sealed class SixNationPublicOfficeHonorModel
    {
        public const int CharterCooldownDays = 10;
        private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] SupportedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<SixNationOfficeRecord> records;
        private readonly ReadOnlyCollection<string> dlc;
        public ReadOnlyCollection<SixNationOfficeRecord> Records { get { return records; } }
        public ReadOnlyCollection<string> Dlc { get { return dlc; } }

        public SixNationPublicOfficeHonorModel(IEnumerable<SixNationOfficeRecord> records, IEnumerable<string> dlc)
        {
            if (records == null) throw new ArgumentNullException("records");
            if (dlc == null) throw new ArgumentNullException("dlc");
            Dictionary<string, SixNationOfficeRecord> map = new Dictionary<string, SixNationOfficeRecord>(StringComparer.Ordinal);
            foreach (SixNationOfficeRecord record in records)
            {
                if (record == null) throw new ArgumentException("Null record.", "records");
                if (map.ContainsKey(record.Nation)) throw new ArgumentException("Duplicate nation.", "records");
                map.Add(record.Nation, record);
            }
            if (map.Count != Nations.Length) throw new ArgumentException("Exactly six nations are required.", "records");
            List<SixNationOfficeRecord> ordered = new List<SixNationOfficeRecord>();
            foreach (string nation in Nations) ordered.Add(map[nation]);
            HashSet<string> enabled = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in dlc)
            {
                if (String.IsNullOrEmpty(item) || Array.IndexOf(SupportedDlc, item) < 0) throw new ArgumentException("Unsupported DLC.", "dlc");
                if (!enabled.Add(item)) throw new ArgumentException("Duplicate DLC.", "dlc");
            }
            List<string> orderedDlc = new List<string>();
            foreach (string item in SupportedDlc) if (enabled.Contains(item)) orderedDlc.Add(item);
            this.records = ordered.AsReadOnly(); this.dlc = orderedDlc.AsReadOnly();
        }

        internal static void ValidateNation(string nation)
        {
            if (String.IsNullOrEmpty(nation) || Array.IndexOf(Nations, nation) < 0) throw new ArgumentException("Unknown nation.", "nation");
        }
        private SixNationOfficeRecord Find(string nation)
        {
            ValidateNation(nation);
            foreach (SixNationOfficeRecord record in records) if (record.Nation == nation) return record;
            throw new InvalidOperationException();
        }
        private SixNationPublicOfficeHonorModel Replace(SixNationOfficeRecord replacement)
        {
            List<SixNationOfficeRecord> next = new List<SixNationOfficeRecord>(records);
            for (int i = 0; i < next.Count; i++) if (next[i].Nation == replacement.Nation) next[i] = replacement;
            return new SixNationPublicOfficeHonorModel(next, dlc);
        }
        public SixNationPublicOfficeHonorModel ReportMerit(string nation)
        {
            SixNationOfficeRecord r = Find(nation);
            return Replace(new SixNationOfficeRecord(r.Nation, r.Rank, checked(r.Honor + 5), r.DiplomaticTrust, r.LastCharterDay, r.CharterCount));
        }
        public SixNationPublicOfficeHonorModel Promote(string nation, int honorCost)
        {
            if (honorCost <= 0) throw new ArgumentOutOfRangeException("honorCost");
            SixNationOfficeRecord r = Find(nation);
            if (r.Rank == 3 || r.Honor < honorCost) throw new InvalidOperationException("Promotion unavailable.");
            return Replace(new SixNationOfficeRecord(r.Nation, r.Rank + 1, r.Honor - honorCost, r.DiplomaticTrust, r.LastCharterDay, r.CharterCount));
        }
        public int CharterDaysRemaining(string nation, int day)
        {
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            SixNationOfficeRecord r = Find(nation);
            if (r.LastCharterDay < 0) return 0;
            if (day < r.LastCharterDay) throw new ArgumentOutOfRangeException("day");
            return (int)Math.Max(0L, (long)CharterCooldownDays - ((long)day - r.LastCharterDay));
        }
        public SixNationPublicOfficeHonorModel UseCharter(string nation, int day)
        {
            SixNationOfficeRecord r = Find(nation);
            if (CharterDaysRemaining(nation, day) != 0 || r.Rank == 0) throw new InvalidOperationException("Charter unavailable.");
            return Replace(new SixNationOfficeRecord(r.Nation, r.Rank, r.Honor, r.DiplomaticTrust, day, checked(r.CharterCount + 1)));
        }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        public string ToXml()
        {
            StringBuilder builder = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(builder, settings))
            {
                writer.WriteStartElement("sixNationOffice"); writer.WriteAttributeString("version", "1");
                writer.WriteStartElement("dlc");
                foreach (string item in dlc) { writer.WriteStartElement("item"); writer.WriteAttributeString("name", item); writer.WriteEndElement(); }
                writer.WriteEndElement(); writer.WriteStartElement("records");
                foreach (SixNationOfficeRecord r in records)
                {
                    writer.WriteStartElement("record"); writer.WriteAttributeString("nation", r.Nation);
                    writer.WriteAttributeString("rank", Number(r.Rank)); writer.WriteAttributeString("honor", Number(r.Honor));
                    writer.WriteAttributeString("trust", Number(r.DiplomaticTrust)); writer.WriteAttributeString("lastDay", Number(r.LastCharterDay));
                    writer.WriteAttributeString("count", Number(r.CharterCount)); writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return builder.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(ToXml()));
                StringBuilder result = new StringBuilder();
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        private static int ParseNumber(XmlElement element, string name)
        {
            int value;
            if (!Int32.TryParse(element.GetAttribute(name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid integer: " + name);
            return value;
        }
        public static SixNationPublicOfficeHonorModel FromXml(string xml, string expectedDigest)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML required.", "xml");
            if (String.IsNullOrEmpty(expectedDigest)) throw new ArgumentException("Digest required.", "expectedDigest");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "sixNationOffice" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            List<string> enabled = new List<string>(); List<SixNationOfficeRecord> entries = new List<SixNationOfficeRecord>();
            XmlNode dlcNode = root.SelectSingleNode("dlc"); XmlNode recordsNode = root.SelectSingleNode("records");
            if (dlcNode == null || recordsNode == null) throw new FormatException("Missing sections.");
            foreach (XmlNode node in dlcNode.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "item") throw new FormatException("Invalid DLC item.");
                enabled.Add(e.GetAttribute("name"));
            }
            foreach (XmlNode node in recordsNode.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "record") throw new FormatException("Invalid record.");
                entries.Add(new SixNationOfficeRecord(e.GetAttribute("nation"), ParseNumber(e, "rank"), ParseNumber(e, "honor"), ParseNumber(e, "trust"), ParseNumber(e, "lastDay"), ParseNumber(e, "count")));
            }
            SixNationPublicOfficeHonorModel model = new SixNationPublicOfficeHonorModel(entries, enabled);
            // Only canonical XML is accepted, so ignored nodes and attributes cannot bypass validation.
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("XML is not canonical.");
            if (!String.Equals(expectedDigest, model.Digest(), StringComparison.Ordinal)) throw new InvalidDataException("Digest mismatch.");
            return model;
        }
    }
}
