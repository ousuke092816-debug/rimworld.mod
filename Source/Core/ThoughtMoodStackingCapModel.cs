using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public sealed class ThoughtMoodEntry
    {
        public string Id { get; private set; }
        public string ThoughtDef { get; private set; }
        public string Dlc { get; private set; }
        public string Kind { get; private set; }
        public int Mood { get; private set; }
        public int Age { get; private set; }
        public int Duration { get; private set; }

        public ThoughtMoodEntry(string id, string thoughtDef, string dlc, string kind, int mood, int age, int duration)
        {
            ValidateName(id, "id");
            ValidateName(thoughtDef, "thoughtDef");
            if (dlc == null) throw new ArgumentNullException("dlc");
            if (dlc != "Core" && dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlc");
            if (kind != "Normal" && kind != "Festival" && kind != "Treaty") throw new ArgumentException("Unsupported kind.", "kind");
            if (mood < -1000 || mood > 1000) throw new ArgumentOutOfRangeException("mood");
            if (age < 0) throw new ArgumentOutOfRangeException("age");
            if (duration <= 0) throw new ArgumentOutOfRangeException("duration");
            Id = id; ThoughtDef = thoughtDef; Dlc = dlc; Kind = kind; Mood = mood; Age = age; Duration = duration;
        }

        internal static void ValidateName(string value, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (value.Length == 0 || value.Trim() != value) throw new ArgumentException("Name must be nonempty and trimmed.", parameter);
            XmlConvert.VerifyXmlChars(value);
        }

        public decimal EffectiveMood
        {
            get
            {
                if (Kind == "Normal") return Mood;
                if (Age >= Duration) return 0m;
                return (decimal)Mood * (Duration - Age) / Duration;
            }
        }
    }

    public sealed class ThoughtMoodStackingCapModel
    {
        private readonly ReadOnlyCollection<ThoughtMoodEntry> entries;
        public IList<ThoughtMoodEntry> Entries { get { return entries; } }
        public int PerDefCap { get; private set; }
        public int MinimumMood { get; private set; }
        public int MaximumMood { get; private set; }

        public ThoughtMoodStackingCapModel(int perDefCap, int minimumMood, int maximumMood, IEnumerable<ThoughtMoodEntry> source)
        {
            if (perDefCap < 1 || perDefCap > 1000) throw new ArgumentOutOfRangeException("perDefCap");
            if (minimumMood < -1000000 || minimumMood > 0) throw new ArgumentOutOfRangeException("minimumMood");
            if (maximumMood < 0 || maximumMood > 1000000) throw new ArgumentOutOfRangeException("maximumMood");
            if (source == null) throw new ArgumentNullException("source");
            List<ThoughtMoodEntry> copy = new List<ThoughtMoodEntry>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ThoughtMoodEntry entry in source)
            {
                if (entry == null) throw new ArgumentException("Null entry.", "source");
                if (!ids.Add(entry.Id)) throw new ArgumentException("Duplicate entry ID.", "source");
                copy.Add(entry);
            }
            copy.Sort(delegate(ThoughtMoodEntry a, ThoughtMoodEntry b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            entries = copy.AsReadOnly(); PerDefCap = perDefCap; MinimumMood = minimumMood; MaximumMood = maximumMood;
        }

        // Entries with the greatest absolute effect are retained; ID resolves ties deterministically.
        public decimal TotalMood
        {
            get
            {
                List<ThoughtMoodEntry> ordered = new List<ThoughtMoodEntry>(entries);
                ordered.Sort(delegate(ThoughtMoodEntry a, ThoughtMoodEntry b) {
                    int c = Math.Abs(b.EffectiveMood).CompareTo(Math.Abs(a.EffectiveMood));
                    return c != 0 ? c : StringComparer.Ordinal.Compare(a.Id, b.Id);
                });
                Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
                decimal total = 0m;
                foreach (ThoughtMoodEntry e in ordered)
                {
                    int count;
                    counts.TryGetValue(e.ThoughtDef, out count);
                    if (count >= PerDefCap) continue;
                    counts[e.ThoughtDef] = count + 1;
                    total += e.EffectiveMood;
                }
                return Math.Max(MinimumMood, Math.Min(MaximumMood, total));
            }
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("thoughtMood");
                w.WriteAttributeString("cap", XmlConvert.ToString(PerDefCap));
                w.WriteAttributeString("min", XmlConvert.ToString(MinimumMood));
                w.WriteAttributeString("max", XmlConvert.ToString(MaximumMood));
                foreach (ThoughtMoodEntry e in entries)
                {
                    w.WriteStartElement("entry");
                    w.WriteAttributeString("id", e.Id); w.WriteAttributeString("def", e.ThoughtDef);
                    w.WriteAttributeString("dlc", e.Dlc); w.WriteAttributeString("kind", e.Kind);
                    w.WriteAttributeString("mood", XmlConvert.ToString(e.Mood));
                    w.WriteAttributeString("age", XmlConvert.ToString(e.Age));
                    w.WriteAttributeString("duration", XmlConvert.ToString(e.Duration));
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }

        public string Digest
        {
            get
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                    StringBuilder b = new StringBuilder();
                    foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                    return b.ToString();
                }
            }
        }

        public string ToXml() { return "<snapshot digest=\"" + Digest + "\">" + Payload() + "</snapshot>"; }

        public static ThoughtMoodStackingCapModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement payload = root.FirstChild as XmlElement;
            if (payload == null || payload.Name != "thoughtMood" || payload.Attributes.Count != 3 || !payload.HasAttribute("cap") || !payload.HasAttribute("min") || !payload.HasAttribute("max")) throw new FormatException("Invalid payload.");
            List<ThoughtMoodEntry> list = new List<ThoughtMoodEntry>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "entry" || e.Attributes.Count != 7 || e.HasChildNodes || !e.HasAttribute("id") || !e.HasAttribute("def") || !e.HasAttribute("dlc") || !e.HasAttribute("kind") || !e.HasAttribute("mood") || !e.HasAttribute("age") || !e.HasAttribute("duration")) throw new FormatException("Invalid entry.");
                list.Add(new ThoughtMoodEntry(e.GetAttribute("id"), e.GetAttribute("def"), e.GetAttribute("dlc"), e.GetAttribute("kind"), XmlConvert.ToInt32(e.GetAttribute("mood")), XmlConvert.ToInt32(e.GetAttribute("age")), XmlConvert.ToInt32(e.GetAttribute("duration"))));
            }
            ThoughtMoodStackingCapModel result = new ThoughtMoodStackingCapModel(XmlConvert.ToInt32(payload.GetAttribute("cap")), XmlConvert.ToInt32(payload.GetAttribute("min")), XmlConvert.ToInt32(payload.GetAttribute("max")), list);
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt snapshot.");
            return result;
        }
    }
}
