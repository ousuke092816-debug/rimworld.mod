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
    // Planning policy: four 15-day seasons and +2 goodwill per invited nation.
    // This model does not implement native gameplay or save compatibility.
    public sealed class FestivalSeasonEntry
    {
        private readonly ReadOnlyCollection<string> guests;
        public int Year { get; private set; }
        public int Season { get; private set; }
        public int Day { get; private set; }
        public string Host { get; private set; }
        public int MaterialCost { get; private set; }
        public ReadOnlyCollection<string> Guests { get { return guests; } }
        public FestivalSeasonEntry(int year, int season, int day, string host, int materialCost, IEnumerable<string> guests)
        {
            if (year < 0 || year > 999999) throw new ArgumentOutOfRangeException("year");
            if (season < 0 || season > 3) throw new ArgumentOutOfRangeException("season");
            if (day < 0 || day > 14) throw new ArgumentOutOfRangeException("day");
            CulturalFestivalSeasonPlannerModel.CheckNation(host);
            if (materialCost < 0 || materialCost > 1000000) throw new ArgumentOutOfRangeException("materialCost");
            if (guests == null) throw new ArgumentNullException("guests");
            SortedSet<string> set = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string guest in guests) { CulturalFestivalSeasonPlannerModel.CheckNation(guest); if (guest == host || !set.Add(guest)) throw new ArgumentException("Invalid or duplicate guest.", "guests"); }
            Year = year; Season = season; Day = day; Host = host; MaterialCost = materialCost;
            this.guests = new List<string>(set).AsReadOnly();
        }
        public int ApplyGoodwill(string guest, int goodwill)
        {
            CulturalFestivalSeasonPlannerModel.CheckNation(guest);
            if (!guests.Contains(guest)) throw new ArgumentException("Nation was not invited.", "guest");
            if (goodwill < -100 || goodwill > 100) throw new ArgumentOutOfRangeException("goodwill");
            return Math.Min(100, goodwill + 2);
        }
    }

    public sealed class CulturalFestivalSeasonPlannerModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<FestivalSeasonEntry> history;
        public int Materials { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<FestivalSeasonEntry> History { get { return history; } }
        internal static void CheckNation(string nation)
        {
            if (nation == null) throw new ArgumentNullException("nation");
            if (nation != "Starmound" && nation != "Irontree" && nation != "Forge" && nation != "Whitecrown" && nation != "Tidering" && nation != "Skymark") throw new ArgumentException("Unknown nation.", "nation");
        }
        public CulturalFestivalSeasonPlannerModel(int materials, IEnumerable<string> dlcs, IEnumerable<FestivalSeasonEntry> history)
        {
            if (materials < 0 || materials > 1000000000) throw new ArgumentOutOfRangeException("materials");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (history == null) throw new ArgumentNullException("history");
            SortedSet<string> packs = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string pack in dlcs) {
                if (pack == null) throw new ArgumentNullException("dlcs");
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!packs.Add(pack)) throw new ArgumentException("Duplicate DLC.", "dlcs");
            }
            List<FestivalSeasonEntry> entries = new List<FestivalSeasonEntry>();
            long previous = -1;
            foreach (FestivalSeasonEntry entry in history) {
                if (entry == null) throw new ArgumentException("Null history entry.", "history");
                long date = ((long)entry.Year * 4 + entry.Season) * 15 + entry.Day;
                if (date <= previous) throw new ArgumentException("History must be strictly chronological; only one festival per day.", "history");
                previous = date; entries.Add(entry);
            }
            Materials = materials; this.dlcs = new List<string>(packs).AsReadOnly(); this.history = entries.AsReadOnly();
        }
        public CulturalFestivalSeasonPlannerModel Hold(FestivalSeasonEntry entry)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            if (entry.MaterialCost > Materials) throw new InvalidOperationException("Insufficient materials.");
            List<FestivalSeasonEntry> next = new List<FestivalSeasonEntry>(history); next.Add(entry);
            return new CulturalFestivalSeasonPlannerModel(Materials - entry.MaterialCost, dlcs, next);
        }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings)) {
                w.WriteStartElement("festivalSeason"); w.WriteAttributeString("materials", Number(Materials));
                w.WriteStartElement("dlcs"); foreach (string d in dlcs) w.WriteElementString("dlc", d); w.WriteEndElement();
                w.WriteStartElement("history"); foreach (FestivalSeasonEntry e in history) {
                    w.WriteStartElement("event"); w.WriteAttributeString("year", Number(e.Year)); w.WriteAttributeString("season", Number(e.Season)); w.WriteAttributeString("day", Number(e.Day)); w.WriteAttributeString("host", e.Host); w.WriteAttributeString("cost", Number(e.MaterialCost));
                    foreach (string g in e.Guests) w.WriteElementString("guest", g); w.WriteEndElement();
                } w.WriteEndElement(); w.WriteEndElement();
            } return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        private static int IntAttr(XmlElement e, string name) { int n; if (!Int32.TryParse(e.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid number: " + name); return n; }
        public static CulturalFestivalSeasonPlannerModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            XmlElement payload = root["festivalSeason"]; if (payload == null) throw new FormatException("Missing payload.");
            XmlElement ds = payload["dlcs"]; XmlElement hs = payload["history"]; if (ds == null || hs == null) throw new FormatException("Missing sections.");
            List<string> packs = new List<string>(); foreach (XmlNode n in ds.ChildNodes) { XmlElement e = n as XmlElement; if (e == null || e.Name != "dlc") throw new FormatException("Invalid DLC."); packs.Add(e.InnerText); }
            List<FestivalSeasonEntry> entries = new List<FestivalSeasonEntry>(); foreach (XmlNode n in hs.ChildNodes) {
                XmlElement e = n as XmlElement; if (e == null || e.Name != "event") throw new FormatException("Invalid event.");
                List<string> guests = new List<string>(); foreach (XmlNode child in e.ChildNodes) { XmlElement g = child as XmlElement; if (g == null || g.Name != "guest") throw new FormatException("Invalid guest."); guests.Add(g.InnerText); }
                entries.Add(new FestivalSeasonEntry(IntAttr(e, "year"), IntAttr(e, "season"), IntAttr(e, "day"), e.GetAttribute("host"), IntAttr(e, "cost"), guests));
            }
            CulturalFestivalSeasonPlannerModel result = new CulturalFestivalSeasonPlannerModel(IntAttr(payload, "materials"), packs, entries);
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or invalid snapshot digest.");
            return result;
        }
    }
}
