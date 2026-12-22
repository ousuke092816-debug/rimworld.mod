using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    public enum FeedSeverity { PositiveEvent, NeutralEvent, ThreatSmall, ThreatBig, Death }
    public enum FeedChannel { Letter, Message }
    public enum FeedEntryState { Unread, Read, Dismissed, Evicted }
    public enum FeedEnqueueResult { Accepted, Cooldown, Capacity }

    public sealed class FeedEntry
    {
        public long Id { get; internal set; }
        public long Tick { get; internal set; }
        public FeedChannel Channel { get; internal set; }
        public FeedSeverity Severity { get; internal set; }
        public string Category { get; internal set; }
        public string SubjectId { get; internal set; }
        public string LookTarget { get; internal set; }
        public string EnglishTitle { get; internal set; }
        public string EnglishBody { get; internal set; }
        public string JapaneseTitle { get; internal set; }
        public string JapaneseBody { get; internal set; }
        public FeedEntryState State { get; internal set; }

        public string Title(bool japanese) { return japanese ? JapaneseTitle : EnglishTitle; }
        public string Body(bool japanese) { return japanese ? JapaneseBody : EnglishBody; }
    }

    // A detached, single-threaded model. IDs and look targets are opaque host values.
    public sealed class RimWorld17LetterAndMessageFeedModel
    {
        private readonly int capacity;
        private readonly long[] cooldowns;
        private readonly List<FeedEntry> entries = new List<FeedEntry>();
        private readonly List<string> actions = new List<string>();
        private long lastTick = -1;
        private int actionCharacters;
        public int Capacity { get { return capacity; } }
        public ReadOnlyCollection<FeedEntry> Entries { get { return entries.AsReadOnly(); } }
        public int ActiveCount { get { int n = 0; foreach (FeedEntry e in entries) if (Active(e)) n++; return n; } }

        public RimWorld17LetterAndMessageFeedModel(int capacity, long positiveCooldown, long neutralCooldown, long smallCooldown, long bigCooldown, long deathCooldown)
        {
            if (capacity < 1 || capacity > 100000) throw new ArgumentOutOfRangeException("capacity");
            this.capacity = capacity;
            cooldowns = new long[] { positiveCooldown, neutralCooldown, smallCooldown, bigCooldown, deathCooldown };
            foreach (long value in cooldowns) if (value < 0) throw new ArgumentOutOfRangeException("cooldown");
        }

        private static bool Active(FeedEntry e) { return e.State == FeedEntryState.Unread || e.State == FeedEntryState.Read; }
        private static void Text(string value, string name, bool required)
        {
            if (value == null || (required && value.Length == 0) || value.Length > 8192) throw new ArgumentException("Invalid text", name);
            XmlConvert.VerifyXmlChars(value);
        }
        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Element(string name, string value)
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, WriterSettings())) { w.WriteElementString(name, value); }
            return b.ToString();
        }
        private static XmlWriterSettings WriterSettings() { return new XmlWriterSettings { OmitXmlDeclaration = true, ConformanceLevel = ConformanceLevel.Fragment, NewLineHandling = NewLineHandling.Entitize }; }

        public FeedEnqueueResult Enqueue(long tick, FeedChannel channel, FeedSeverity severity, string category, string subjectId, string lookTarget, string englishTitle, string englishBody, string japaneseTitle, string japaneseBody, out long id)
        {
            id = 0;
            if (tick < 0 || tick < lastTick) throw new ArgumentOutOfRangeException("tick");
            if (!Enum.IsDefined(typeof(FeedChannel), channel)) throw new ArgumentOutOfRangeException("channel");
            if (!Enum.IsDefined(typeof(FeedSeverity), severity)) throw new ArgumentOutOfRangeException("severity");
            Text(category, "category", true); Text(subjectId, "subjectId", true); Text(lookTarget, "lookTarget", false);
            Text(englishTitle, "englishTitle", true); Text(englishBody, "englishBody", false); Text(japaneseTitle, "japaneseTitle", true); Text(japaneseBody, "japaneseBody", false);
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                FeedEntry previous = entries[i];
                if (previous.Category == category && previous.SubjectId == subjectId)
                {
                    if (tick - previous.Tick < cooldowns[(int)severity]) return FeedEnqueueResult.Cooldown;
                    break;
                }
            }
            FeedEntry victim = null;
            if (ActiveCount >= capacity)
            {
                foreach (FeedEntry e in entries)
                {
                    if (!Active(e) || e.Severity == FeedSeverity.ThreatBig || e.Severity == FeedSeverity.Death) continue;
                    if (victim == null || e.Severity < victim.Severity) victim = e;
                }
                if (victim == null || victim.Severity > severity) return FeedEnqueueResult.Capacity;
            }
            FeedEntry entry = new FeedEntry { Id = entries.Count + 1L, Tick = tick, Channel = channel, Severity = severity, Category = category, SubjectId = subjectId, LookTarget = lookTarget, EnglishTitle = englishTitle, EnglishBody = englishBody, JapaneseTitle = japaneseTitle, JapaneseBody = japaneseBody, State = FeedEntryState.Unread };
            StringBuilder action = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(action, WriterSettings()))
            {
                w.WriteStartElement("add"); w.WriteAttributeString("tick", Number(tick)); w.WriteAttributeString("channel", channel.ToString()); w.WriteAttributeString("severity", severity.ToString());
                w.WriteElementString("category", category); w.WriteElementString("subject", subjectId); w.WriteElementString("target", lookTarget);
                w.WriteElementString("enTitle", englishTitle); w.WriteElementString("enBody", englishBody); w.WriteElementString("jaTitle", japaneseTitle); w.WriteElementString("jaBody", japaneseBody); w.WriteEndElement();
            }
            string encodedAction = action.ToString();
            CheckSize(encodedAction);
            if (victim != null) victim.State = FeedEntryState.Evicted;
            entries.Add(entry); actions.Add(encodedAction); actionCharacters += encodedAction.Length; lastTick = tick; id = entry.Id;
            return FeedEnqueueResult.Accepted;
        }

        public bool MarkRead(long id) { return Change(id, false); }
        public bool Dismiss(long id) { return Change(id, true); }
        private bool Change(long id, bool dismiss)
        {
            if (id < 1 || id > entries.Count) return false;
            FeedEntry e = entries[(int)id - 1];
            if (!Active(e) || (!dismiss && e.State == FeedEntryState.Read)) return false;
            string action = Element(dismiss ? "dismiss" : "read", Number(id));
            CheckSize(action);
            e.State = dismiss ? FeedEntryState.Dismissed : FeedEntryState.Read;
            actions.Add(action); actionCharacters += action.Length; return true;
        }
        private void CheckSize(string action)
        {
            // Leave room for the envelope, configuration attributes and closing tags.
            if ((long)actionCharacters + action.Length > 15999500L) throw new InvalidOperationException("Feed snapshot size limit reached");
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, WriterSettings()))
            {
                w.WriteStartElement("feed"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("capacity", Number(capacity));
                for (int i = 0; i < cooldowns.Length; i++) w.WriteAttributeString("c" + i.ToString(CultureInfo.InvariantCulture), Number(cooldowns[i]));
                foreach (string action in actions) w.WriteRaw(action);
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string ToXml()
        {
            string payload = Payload();
            return "<snapshot sha256=\"" + Digest(payload) + "\">" + payload + "</snapshot>";
        }
        private static string Digest(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value)); StringBuilder b = new StringBuilder(64);
                foreach (byte valueByte in bytes) b.Append(valueByte.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        private static long ParseLong(string text) { return long.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture); }
        private static XmlDocument Parse(string xml)
        {
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 16000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
        }
        public static RimWorld17LetterAndMessageFeedModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            try
            {
                XmlDocument doc = Parse(xml); XmlElement root = doc.DocumentElement;
                if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot");
                XmlElement feed = (XmlElement)root.FirstChild;
                if (feed.Name != "feed" || feed.GetAttribute("version") != "1" || root.GetAttribute("sha256") != Digest(feed.OuterXml)) throw new FormatException("Invalid digest or version");
                RimWorld17LetterAndMessageFeedModel model = new RimWorld17LetterAndMessageFeedModel(checked((int)ParseLong(feed.GetAttribute("capacity"))), ParseLong(feed.GetAttribute("c0")), ParseLong(feed.GetAttribute("c1")), ParseLong(feed.GetAttribute("c2")), ParseLong(feed.GetAttribute("c3")), ParseLong(feed.GetAttribute("c4")));
                foreach (XmlNode node in feed.ChildNodes)
                {
                    XmlElement e = node as XmlElement;
                    if (e == null) throw new FormatException("Invalid action");
                    if (e.Name == "add")
                    {
                        if (e.ChildNodes.Count != 7) throw new FormatException("Invalid add");
                        string[] names = { "category", "subject", "target", "enTitle", "enBody", "jaTitle", "jaBody" };
                        string[] values = new string[7];
                        for (int i = 0; i < names.Length; i++) { if (e.ChildNodes[i].Name != names[i]) throw new FormatException("Invalid field"); values[i] = e.ChildNodes[i].InnerText; }
                        FeedChannel channel = (FeedChannel)Enum.Parse(typeof(FeedChannel), e.GetAttribute("channel"), false);
                        FeedSeverity severity = (FeedSeverity)Enum.Parse(typeof(FeedSeverity), e.GetAttribute("severity"), false);
                        long id;
                        if (model.Enqueue(ParseLong(e.GetAttribute("tick")), channel, severity, values[0], values[1], values[2], values[3], values[4], values[5], values[6], out id) != FeedEnqueueResult.Accepted) throw new FormatException("Rejected action");
                    }
                    else if (e.Name == "read") { if (!model.MarkRead(ParseLong(e.InnerText))) throw new FormatException("Invalid read"); }
                    else if (e.Name == "dismiss") { if (!model.Dismiss(ParseLong(e.InnerText))) throw new FormatException("Invalid dismissal"); }
                    else throw new FormatException("Unknown action");
                }
                if (!String.Equals(model.ToXml(), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical snapshot");
                return model;
            }
            catch (Exception ex)
            {
                if (ex is OutOfMemoryException) throw;
                throw new FormatException("Invalid feed snapshot", ex);
            }
        }
    }
}
