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
    // Values are supplied by the caller: no game balance is assumed by this model.
    public sealed class CulturalSynergyEntry
    {
        public string Culture { get; private set; }
        public string Trait { get; private set; }
        public string Backstory { get; private set; }
        public int Affinity { get; private set; }

        public CulturalSynergyEntry(string culture, string trait, string backstory, int affinity)
        {
            ColonistCulturalTraitSynergyModel.CheckCulture(culture);
            ColonistCulturalTraitSynergyModel.CheckName(trait, "trait");
            ColonistCulturalTraitSynergyModel.CheckName(backstory, "backstory");
            if (affinity < -100 || affinity > 100) throw new ArgumentOutOfRangeException("affinity");
            Culture = culture; Trait = trait; Backstory = backstory; Affinity = affinity;
        }
    }

    public sealed class ColonistCulturalTraitSynergyModel
    {
        private readonly ReadOnlyCollection<CulturalSynergyEntry> entries;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<CulturalSynergyEntry> Entries { get { return entries; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public int MoodCap { get; private set; }
        public int WorkCap { get; private set; }

        public ColonistCulturalTraitSynergyModel(IEnumerable<CulturalSynergyEntry> entries, IEnumerable<string> dlcs, int moodCap, int workCap)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (moodCap < 0 || moodCap > 100) throw new ArgumentOutOfRangeException("moodCap");
            if (workCap < 0 || workCap > 100) throw new ArgumentOutOfRangeException("workCap");
            List<CulturalSynergyEntry> list = new List<CulturalSynergyEntry>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (CulturalSynergyEntry e in entries)
            {
                if (e == null) throw new ArgumentException("Null entry.", "entries");
                string key = e.Culture.Length + ":" + e.Culture + e.Trait.Length + ":" + e.Trait + e.Backstory.Length + ":" + e.Backstory;
                if (!keys.Add(key)) throw new ArgumentException("Duplicate entry.", "entries");
                list.Add(e);
            }
            if (list.Count == 0) throw new ArgumentException("Entries are empty.", "entries");
            list.Sort(delegate(CulturalSynergyEntry a, CulturalSynergyEntry b) {
                int c = StringComparer.Ordinal.Compare(a.Culture, b.Culture);
                if (c == 0) c = StringComparer.Ordinal.Compare(a.Trait, b.Trait);
                if (c == 0) c = StringComparer.Ordinal.Compare(a.Backstory, b.Backstory);
                return c;
            });
            List<string> licenses = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                licenses.Add(dlc);
            }
            licenses.Sort(StringComparer.Ordinal);
            this.entries = list.AsReadOnly(); this.dlcs = licenses.AsReadOnly();
            MoodCap = moodCap; WorkCap = workCap;
        }

        internal static void CheckName(string value, string parameter)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (value.Length == 0 || value.Trim() != value || String.IsNullOrWhiteSpace(value)) throw new ArgumentException("Invalid name.", parameter);
            XmlConvert.VerifyXmlChars(value);
        }
        internal static void CheckCulture(string culture)
        {
            if (culture != "Starmound" && culture != "Irontree" && culture != "Forge" && culture != "Whitecrown" && culture != "Tidering" && culture != "Skymark") throw new ArgumentException("Unknown culture.", "culture");
        }
        public int GetAffinity(string culture, string trait, string backstory)
        {
            CheckCulture(culture); CheckName(trait, "trait"); CheckName(backstory, "backstory");
            foreach (CulturalSynergyEntry e in entries)
                if (e.Culture == culture && e.Trait == trait && e.Backstory == backstory) return e.Affinity;
            throw new KeyNotFoundException("No matching synergy entry.");
        }
        public int GetMoodBonus(string culture, string trait, string backstory)
        {
            return Math.Min(MoodCap, Math.Max(0, GetAffinity(culture, trait, backstory)));
        }
        public int GetWorkBonus(string culture, string trait, string backstory)
        {
            return Math.Min(WorkCap, Math.Max(0, GetAffinity(culture, trait, backstory)));
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("synergy"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("moodCap", MoodCap.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("workCap", WorkCap.ToString(CultureInfo.InvariantCulture));
                foreach (string dlc in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", dlc); w.WriteEndElement(); }
                foreach (CulturalSynergyEntry e in entries)
                {
                    w.WriteStartElement("entry"); w.WriteAttributeString("culture", e.Culture); w.WriteAttributeString("trait", e.Trait); w.WriteAttributeString("backstory", e.Backstory); w.WriteAttributeString("affinity", e.Affinity.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement();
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
                    StringBuilder b = new StringBuilder(64);
                    foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                    return b.ToString();
                }
            }
        }
        public string ToXml()
        {
            return "<snapshot digest=\"" + Digest + "\">" + Payload() + "</snapshot>";
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static int Number(string text)
        {
            int value;
            if (!Int32.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid number.");
            return value;
        }
        public static ColonistCulturalTraitSynergyModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader r = XmlReader.Create(new StringReader(xml), settings)) doc.Load(r);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid payload.");
            XmlElement payload = (XmlElement)root.FirstChild;
            if (payload.Name != "synergy") throw new FormatException("Invalid payload.");
            Attributes(payload, "version", "moodCap", "workCap");
            if (payload.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<CulturalSynergyEntry> entries = new List<CulturalSynergyEntry>(); List<string> dlcs = new List<string>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid item.");
                if (e.Name == "dlc") { Attributes(e, "name"); dlcs.Add(e.GetAttribute("name")); }
                else if (e.Name == "entry") { Attributes(e, "culture", "trait", "backstory", "affinity"); entries.Add(new CulturalSynergyEntry(e.GetAttribute("culture"), e.GetAttribute("trait"), e.GetAttribute("backstory"), Number(e.GetAttribute("affinity")))); }
                else throw new FormatException("Unknown item.");
            }
            ColonistCulturalTraitSynergyModel model = new ColonistCulturalTraitSynergyModel(entries, dlcs, Number(payload.GetAttribute("moodCap")), Number(payload.GetAttribute("workCap")));
            if (!String.Equals(root.GetAttribute("digest"), model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
