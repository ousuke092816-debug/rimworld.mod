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
    public enum CulturalTreatyKind { NonAggression, Trade, Alliance, Ceasefire }
    public enum CulturalTreatyStatus { Active, Breached, Resolved }

    public sealed class CulturalTreatyRecord
    {
        public string First { get; private set; }
        public string Second { get; private set; }
        public CulturalTreatyKind Kind { get; private set; }
        public int StartDay { get; private set; }
        public int EndDay { get; private set; }
        public CulturalTreatyStatus Status { get; private set; }
        public string Violator { get; private set; }
        public int Penalty { get; private set; }
        internal CulturalTreatyRecord(string first, string second, CulturalTreatyKind kind, int start, int end, CulturalTreatyStatus status, string violator, int penalty)
        { First = first; Second = second; Kind = kind; StartDay = start; EndDay = end; Status = status; Violator = violator; Penalty = penalty; }
        public bool IsActiveOn(int day) { if (day < 0) throw new ArgumentOutOfRangeException("day"); return Status == CulturalTreatyStatus.Active && day >= StartDay && day < EndDay; }
    }

    // Immutable, event-sourced policy ledger. End days are exclusive; penalties are recorded, not applied to game state.
    public sealed class CulturalDiplomacyTreatyLedgerModel
    {
        private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private readonly List<string> dlc;
        private readonly List<Entry> events;
        private readonly List<CulturalTreatyRecord> records;
        private readonly int day;
        private sealed class Entry
        {
            internal readonly string Action, First, Second, Actor;
            internal readonly int Kind, Day, Value;
            internal Entry(string action, string first, string second, int kind, int day, int value, string actor)
            { Action = action; First = first; Second = second; Kind = kind; Day = day; Value = value; Actor = actor; }
        }
        public CulturalDiplomacyTreatyLedgerModel(IEnumerable<string> enabledDlc)
        {
            if (enabledDlc == null) throw new ArgumentNullException("enabledDlc");
            dlc = new List<string>(); events = new List<Entry>(); records = new List<CulturalTreatyRecord>();
            foreach (string pack in enabledDlc)
            {
                if (pack == null) throw new ArgumentNullException("enabledDlc");
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey") throw new ArgumentException("Unsupported DLC.", "enabledDlc");
                if (dlc.Contains(pack)) throw new ArgumentException("Duplicate DLC.", "enabledDlc");
                dlc.Add(pack);
            }
            dlc.Sort(StringComparer.Ordinal);
        }
        private CulturalDiplomacyTreatyLedgerModel(CulturalDiplomacyTreatyLedgerModel source, Entry entry, List<CulturalTreatyRecord> next)
        { dlc = new List<string>(source.dlc); events = new List<Entry>(source.events); events.Add(entry); records = next; day = entry.Day; }
        public int Day { get { return day; } }
        public ReadOnlyCollection<string> Dlc { get { return dlc.AsReadOnly(); } }
        public ReadOnlyCollection<CulturalTreatyRecord> Treaties { get { return records.AsReadOnly(); } }
        public static ReadOnlyCollection<string> Nations { get { return Array.AsReadOnly(Names); } }
        private static void CheckNation(string value)
        { if (value == null) throw new ArgumentNullException("nation"); if (Array.IndexOf(Names, value) < 0) throw new ArgumentException("Unknown nation.", "nation"); }
        private static void Pair(ref string first, ref string second, CulturalTreatyKind kind)
        {
            CheckNation(first); CheckNation(second);
            if (first == second) throw new ArgumentException("Treaty requires two distinct nations.");
            if ((int)kind < 0 || (int)kind > 3) throw new ArgumentOutOfRangeException("kind");
            if (StringComparer.Ordinal.Compare(first, second) > 0) { string temp = first; first = second; second = temp; }
        }
        private int Find(string first, string second, CulturalTreatyKind kind)
        { for (int i = 0; i < records.Count; i++) if (records[i].First == first && records[i].Second == second && records[i].Kind == kind) return i; return -1; }
        private void CheckDay(int value) { if (value < day || value < 0) throw new ArgumentOutOfRangeException("day"); }
        public CulturalDiplomacyTreatyLedgerModel Sign(string first, string second, CulturalTreatyKind kind, int onDay, int endDay)
        {
            Pair(ref first, ref second, kind); CheckDay(onDay);
            if (endDay <= onDay) throw new ArgumentOutOfRangeException("endDay");
            int index = Find(first, second, kind);
            if (index >= 0 && (records[index].Status == CulturalTreatyStatus.Breached || records[index].IsActiveOn(onDay))) throw new InvalidOperationException("Existing treaty or unresolved breach.");
            List<CulturalTreatyRecord> next = new List<CulturalTreatyRecord>(records);
            CulturalTreatyRecord record = new CulturalTreatyRecord(first, second, kind, onDay, endDay, CulturalTreatyStatus.Active, null, 0);
            if (index < 0) next.Add(record); else next[index] = record;
            return new CulturalDiplomacyTreatyLedgerModel(this, new Entry("sign", first, second, (int)kind, onDay, endDay, ""), next);
        }
        public CulturalDiplomacyTreatyLedgerModel Renew(string first, string second, CulturalTreatyKind kind, int onDay, int endDay)
        {
            Pair(ref first, ref second, kind); CheckDay(onDay); int index = Find(first, second, kind);
            if (index < 0 || !records[index].IsActiveOn(onDay)) throw new InvalidOperationException("Treaty is not active.");
            CulturalTreatyRecord old = records[index]; if (endDay <= old.EndDay) throw new ArgumentOutOfRangeException("endDay");
            List<CulturalTreatyRecord> next = new List<CulturalTreatyRecord>(records); next[index] = new CulturalTreatyRecord(first, second, kind, old.StartDay, endDay, old.Status, null, 0);
            return new CulturalDiplomacyTreatyLedgerModel(this, new Entry("renew", first, second, (int)kind, onDay, endDay, ""), next);
        }
        public CulturalDiplomacyTreatyLedgerModel Breach(string first, string second, CulturalTreatyKind kind, int onDay, string violator, int penalty)
        {
            Pair(ref first, ref second, kind); CheckDay(onDay); CheckNation(violator);
            if (violator != first && violator != second) throw new ArgumentException("Violator must be a party.", "violator");
            if (penalty < 0) throw new ArgumentOutOfRangeException("penalty");
            int index = Find(first, second, kind); if (index < 0 || !records[index].IsActiveOn(onDay)) throw new InvalidOperationException("Treaty is not active.");
            CulturalTreatyRecord old = records[index]; List<CulturalTreatyRecord> next = new List<CulturalTreatyRecord>(records);
            next[index] = new CulturalTreatyRecord(first, second, kind, old.StartDay, old.EndDay, CulturalTreatyStatus.Breached, violator, penalty);
            return new CulturalDiplomacyTreatyLedgerModel(this, new Entry("breach", first, second, (int)kind, onDay, penalty, violator), next);
        }
        public CulturalDiplomacyTreatyLedgerModel Resolve(string first, string second, CulturalTreatyKind kind, int onDay)
        {
            Pair(ref first, ref second, kind); CheckDay(onDay); int index = Find(first, second, kind);
            if (index < 0 || records[index].Status != CulturalTreatyStatus.Breached) throw new InvalidOperationException("No unresolved breach.");
            CulturalTreatyRecord old = records[index]; List<CulturalTreatyRecord> next = new List<CulturalTreatyRecord>(records);
            next[index] = new CulturalTreatyRecord(first, second, kind, old.StartDay, old.EndDay, CulturalTreatyStatus.Resolved, old.Violator, old.Penalty);
            return new CulturalDiplomacyTreatyLedgerModel(this, new Entry("resolve", first, second, (int)kind, onDay, 0, ""), next);
        }
        private string Payload()
        {
            StringBuilder builder = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(builder, settings))
            {
                writer.WriteStartElement("ledger"); writer.WriteAttributeString("version", "1");
                foreach (string pack in dlc) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", pack); writer.WriteEndElement(); }
                foreach (Entry e in events)
                {
                    writer.WriteStartElement("event"); writer.WriteAttributeString("action", e.Action); writer.WriteAttributeString("first", e.First); writer.WriteAttributeString("second", e.Second);
                    writer.WriteAttributeString("kind", e.Kind.ToString(CultureInfo.InvariantCulture)); writer.WriteAttributeString("day", e.Day.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("value", e.Value.ToString(CultureInfo.InvariantCulture)); writer.WriteAttributeString("actor", e.Actor); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return builder.ToString();
        }
        public string Digest()
        {
            using (SHA256 hash = SHA256.Create()) { byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder result = new StringBuilder(); foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return result.ToString(); }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        private static int Number(string value) { return Int32.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture); }
        public static CulturalDiplomacyTreatyLedgerModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement ledger = root.FirstChild as XmlElement;
            if (ledger == null || ledger.Name != "ledger" || ledger.Attributes.Count != 1 || ledger.GetAttribute("version") != "1") throw new FormatException("Invalid ledger.");
            List<string> packs = new List<string>(); List<XmlElement> entries = new List<XmlElement>(); bool sawEvent = false;
            foreach (XmlNode node in ledger.ChildNodes)
            {
                XmlElement element = node as XmlElement; if (element == null || element.HasChildNodes) throw new FormatException("Invalid ledger child.");
                if (element.Name == "dlc" && !sawEvent && element.Attributes.Count == 1 && element.HasAttribute("name")) packs.Add(element.GetAttribute("name"));
                else if (element.Name == "event") { sawEvent = true; entries.Add(element); }
                else throw new FormatException("Invalid ledger child.");
            }
            CulturalDiplomacyTreatyLedgerModel result = new CulturalDiplomacyTreatyLedgerModel(packs);
            foreach (XmlElement e in entries)
            {
                if (e.Attributes.Count != 7 || !e.HasAttribute("action") || !e.HasAttribute("first") || !e.HasAttribute("second") || !e.HasAttribute("kind") || !e.HasAttribute("day") || !e.HasAttribute("value") || !e.HasAttribute("actor")) throw new FormatException("Invalid event.");
                string action = e.GetAttribute("action"), first = e.GetAttribute("first"), second = e.GetAttribute("second"), actor = e.GetAttribute("actor");
                CulturalTreatyKind kind = (CulturalTreatyKind)Number(e.GetAttribute("kind")); int onDay = Number(e.GetAttribute("day")), value = Number(e.GetAttribute("value"));
                if (action == "sign" && actor == "") result = result.Sign(first, second, kind, onDay, value);
                else if (action == "renew" && actor == "") result = result.Renew(first, second, kind, onDay, value);
                else if (action == "breach") result = result.Breach(first, second, kind, onDay, actor, value);
                else if (action == "resolve" && actor == "" && value == 0) result = result.Resolve(first, second, kind, onDay);
                else throw new FormatException("Invalid event action.");
            }
            if (!String.Equals(result.ToXml(), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical or invalid digest.");
            return result;
        }
    }
}
