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
    public enum TheaterArchiveKind { Chapter, Festival, Event }

    public sealed class TheaterArchiveEntry
    {
        public TheaterArchiveKind Kind { get; private set; }
        public string Id { get; private set; }
        public int UnlockDay { get; private set; }
        public bool IsRead { get; private set; }
        public bool IsFavorite { get; private set; }
        public TheaterArchiveEntry(TheaterArchiveKind kind, string id, int unlockDay, bool isRead, bool isFavorite)
        {
            LiraStoryTheaterArchiveModel.ValidateId(kind, id);
            if (unlockDay < 0) throw new ArgumentOutOfRangeException("unlockDay");
            Kind = kind; Id = id; UnlockDay = unlockDay; IsRead = isRead; IsFavorite = isFavorite;
        }
    }

    // Entries appear in the order they were unlocked. Same-day entries retain their supplied order.
    public sealed class LiraStoryTheaterArchiveModel
    {
        private static readonly string[][] Ids = {
            new string[] { "chronicle_01_starmound", "chronicle_02_irontree", "chronicle_03_forge", "chronicle_04_whitecrown", "chronicle_05_tidering", "chronicle_06_skymark", "chronicle_07_reduction_swarm", "chronicle_08_home_on_this_world" },
            new string[] { "spring", "summer", "fall", "winter" },
            new string[] { "INH_Lira_QuietCaravanGreeting", "INH_Lira_SharedBlueprints", "INH_Lira_SeasonalEnvoy", "INH_Lira_ReclamationPulse", "INH_Lira_AlliedCityRelief", "INH_Lira_HomeOnThisWorld" }
        };
        private static readonly string[] AllowedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<TheaterArchiveEntry> entries;
        public IList<string> Dlcs { get { return dlcs; } }
        public IList<TheaterArchiveEntry> Entries { get { return entries; } }

        public static IList<string> Catalog(TheaterArchiveKind kind)
        {
            CheckKind(kind);
            return Array.AsReadOnly((string[])Ids[(int)kind].Clone());
        }
        private static void CheckKind(TheaterArchiveKind kind)
        {
            if (!Enum.IsDefined(typeof(TheaterArchiveKind), kind)) throw new ArgumentOutOfRangeException("kind");
        }
        internal static void ValidateId(TheaterArchiveKind kind, string id)
        {
            CheckKind(kind);
            if (id == null) throw new ArgumentNullException("id");
            if (Array.IndexOf(Ids[(int)kind], id) < 0) throw new ArgumentException("Unknown archive ID.", "id");
        }
        public LiraStoryTheaterArchiveModel(IEnumerable<string> dlcs, IEnumerable<TheaterArchiveEntry> entries)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (entries == null) throw new ArgumentNullException("entries");
            HashSet<string> seenDlc = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                if (dlc == null) throw new ArgumentNullException("dlcs");
                if (Array.IndexOf(AllowedDlc, dlc) < 0 || !seenDlc.Add(dlc)) throw new ArgumentException("Invalid or duplicate DLC.", "dlcs");
            }
            List<string> sorted = new List<string>();
            foreach (string dlc in AllowedDlc) if (seenDlc.Contains(dlc)) sorted.Add(dlc);
            this.dlcs = sorted.AsReadOnly();
            List<TheaterArchiveEntry> copy = new List<TheaterArchiveEntry>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            int lastDay = -1;
            foreach (TheaterArchiveEntry entry in entries)
            {
                if (entry == null) throw new ArgumentNullException("entries");
                if (!seen.Add(entry.Id)) throw new ArgumentException("Duplicate archive entry.", "entries");
                if (entry.UnlockDay < lastDay) throw new ArgumentException("Unlock days must be ordered.", "entries");
                lastDay = entry.UnlockDay; copy.Add(entry);
            }
            this.entries = copy.AsReadOnly();
        }
        public LiraStoryTheaterArchiveModel Unlock(TheaterArchiveKind kind, string id, int day)
        {
            List<TheaterArchiveEntry> copy = new List<TheaterArchiveEntry>(entries);
            copy.Add(new TheaterArchiveEntry(kind, id, day, false, false));
            return new LiraStoryTheaterArchiveModel(dlcs, copy);
        }
        public LiraStoryTheaterArchiveModel SetBookmark(TheaterArchiveKind kind, string id, bool isRead, bool isFavorite)
        {
            ValidateId(kind, id);
            List<TheaterArchiveEntry> copy = new List<TheaterArchiveEntry>(entries);
            for (int i = 0; i < copy.Count; i++)
            {
                TheaterArchiveEntry e = copy[i];
                if (e.Kind == kind && e.Id == id)
                {
                    copy[i] = new TheaterArchiveEntry(kind, id, e.UnlockDay, isRead, isFavorite);
                    return new LiraStoryTheaterArchiveModel(dlcs, copy);
                }
            }
            throw new InvalidOperationException("Entry is locked.");
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("archive"); w.WriteAttributeString("version", "1");
                foreach (string dlc in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", dlc); w.WriteEndElement(); }
                foreach (TheaterArchiveEntry e in entries)
                {
                    w.WriteStartElement("entry"); w.WriteAttributeString("kind", e.Kind.ToString()); w.WriteAttributeString("id", e.Id);
                    w.WriteAttributeString("day", e.UnlockDay.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("read", XmlConvert.ToString(e.IsRead)); w.WriteAttributeString("favorite", XmlConvert.ToString(e.IsFavorite)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
            }
        }
        public string ToXml()
        {
            return "<theater digest=\"" + Digest() + "\">" + Payload() + "</theater>";
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
        }
        public static LiraStoryTheaterArchiveModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0) throw new ArgumentException("Empty XML.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "theater") throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement) || root.FirstChild.Name != "archive") throw new FormatException("Invalid archive.");
            XmlElement archive = (XmlElement)root.FirstChild; Attributes(archive, "version");
            if (archive.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<string> dlcs = new List<string>(); List<TheaterArchiveEntry> entries = new List<TheaterArchiveEntry>();
            foreach (XmlNode node in archive.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid element.");
                if (e.Name == "dlc") { Attributes(e, "name"); dlcs.Add(e.GetAttribute("name")); }
                else if (e.Name == "entry")
                {
                    Attributes(e, "kind", "id", "day", "read", "favorite");
                    TheaterArchiveKind kind;
                    if (!Enum.TryParse<TheaterArchiveKind>(e.GetAttribute("kind"), false, out kind) || kind.ToString() != e.GetAttribute("kind")) throw new FormatException("Invalid kind.");
                    int day; if (!int.TryParse(e.GetAttribute("day"), NumberStyles.None, CultureInfo.InvariantCulture, out day)) throw new FormatException("Invalid day.");
                    string read = e.GetAttribute("read"); string favorite = e.GetAttribute("favorite");
                    if ((read != "true" && read != "false") || (favorite != "true" && favorite != "false")) throw new FormatException("Invalid boolean.");
                    entries.Add(new TheaterArchiveEntry(kind, e.GetAttribute("id"), day, read == "true", favorite == "true"));
                }
                else throw new FormatException("Unknown element.");
            }
            LiraStoryTheaterArchiveModel result = new LiraStoryTheaterArchiveModel(dlcs, entries);
            if (!String.Equals(root.GetAttribute("digest"), result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
