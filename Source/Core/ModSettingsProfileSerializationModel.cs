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
    public sealed class ModSettingsProfileEntry
    {
        public string Key { get; private set; }
        public int Minimum { get; private set; }
        public int Maximum { get; private set; }
        public int DefaultValue { get; private set; }
        public int Value { get; private set; }
        public ModSettingsProfileEntry(string key, int minimum, int maximum, int defaultValue, int value)
        {
            ModSettingsProfileSerializationModel.ValidateName(key, "key");
            if (minimum > maximum || defaultValue < minimum || defaultValue > maximum || value < minimum || value > maximum)
                throw new ArgumentOutOfRangeException("value", "Invalid range or value.");
            Key = key; Minimum = minimum; Maximum = maximum; DefaultValue = defaultValue; Value = value;
        }
        public ModSettingsProfileEntry WithClampedValue(int value)
        {
            return new ModSettingsProfileEntry(Key, Minimum, Maximum, DefaultValue, Math.Max(Minimum, Math.Min(Maximum, value)));
        }
        public ModSettingsProfileEntry Reset() { return WithClampedValue(DefaultValue); }
    }

    public sealed class ModSettingsProfileSnapshot
    {
        private readonly ReadOnlyCollection<ModSettingsProfileEntry> entries;
        private readonly ReadOnlyCollection<string> dlcs;
        public string Name { get; private set; }
        public ReadOnlyCollection<ModSettingsProfileEntry> Entries { get { return entries; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ModSettingsProfileSnapshot(string name, IEnumerable<ModSettingsProfileEntry> entries, IEnumerable<string> dlcs)
        {
            ModSettingsProfileSerializationModel.ValidateName(name, "name");
            if (entries == null) throw new ArgumentNullException("entries");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<ModSettingsProfileEntry> e = new List<ModSettingsProfileEntry>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (ModSettingsProfileEntry item in entries)
            {
                if (item == null || !keys.Add(item.Key)) throw new ArgumentException("Null or duplicate setting.", "entries");
                e.Add(item);
            }
            if (e.Count == 0) throw new ArgumentException("At least one setting is required.", "entries");
            e.Sort(delegate(ModSettingsProfileEntry a, ModSettingsProfileEntry b) { return StringComparer.Ordinal.Compare(a.Key, b.Key); });
            List<string> d = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in dlcs)
            {
                if (item != "Royalty" && item != "Ideology" && item != "Biotech" && item != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(item)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                d.Add(item);
            }
            d.Sort(StringComparer.Ordinal);
            Name = name; this.entries = e.AsReadOnly(); this.dlcs = d.AsReadOnly();
        }
        public ModSettingsProfileSnapshot Reset()
        {
            List<ModSettingsProfileEntry> result = new List<ModSettingsProfileEntry>();
            foreach (ModSettingsProfileEntry entry in entries) result.Add(entry.Reset());
            return new ModSettingsProfileSnapshot(Name, result, dlcs);
        }
        public ModSettingsProfileSnapshot Migrate(IDictionary<string, int> legacy)
        {
            if (legacy == null) throw new ArgumentNullException("legacy");
            Dictionary<string, int> pending = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, int> pair in legacy)
            {
                ModSettingsProfileSerializationModel.ValidateName(pair.Key, "legacy");
                if (pending.ContainsKey(pair.Key)) throw new ArgumentException("Duplicate key.", "legacy");
                pending.Add(pair.Key, pair.Value);
            }
            List<ModSettingsProfileEntry> result = new List<ModSettingsProfileEntry>();
            foreach (ModSettingsProfileEntry entry in entries)
            {
                int value;
                result.Add(pending.TryGetValue(entry.Key, out value) ? entry.WithClampedValue(value) : entry.Reset());
                pending.Remove(entry.Key);
            }
            if (pending.Count != 0) throw new ArgumentException("Unknown legacy setting.", "legacy");
            return new ModSettingsProfileSnapshot(Name, result, dlcs);
        }
    }

    public static class ModSettingsProfileSerializationModel
    {
        internal static void ValidateName(string value, string parameter)
        {
            if (String.IsNullOrEmpty(value) || value.Trim() != value || value.Length > 128) throw new ArgumentException("Invalid name.", parameter);
            foreach (char c in value) if (Char.IsControl(c) || Char.IsSurrogate(c)) throw new ArgumentException("Invalid character.", parameter);
        }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(ModSettingsProfileSnapshot profile)
        {
            if (profile == null) throw new ArgumentNullException("profile");
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("profile"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("name", profile.Name);
                w.WriteStartElement("dlcs");
                foreach (string dlc in profile.Dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", dlc); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("settings");
                foreach (ModSettingsProfileEntry e in profile.Entries)
                {
                    w.WriteStartElement("setting"); w.WriteAttributeString("key", e.Key); w.WriteAttributeString("min", Number(e.Minimum)); w.WriteAttributeString("max", Number(e.Maximum)); w.WriteAttributeString("default", Number(e.DefaultValue)); w.WriteAttributeString("value", Number(e.Value)); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(ModSettingsProfileSnapshot profile)
        {
            byte[] data = Encoding.UTF8.GetBytes(Payload(profile));
            using (SHA256 hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }
        public static string Serialize(ModSettingsProfileSnapshot profile)
        {
            return "<settingsProfile digest=\"" + Digest(profile) + "\">" + Payload(profile) + "</settingsProfile>";
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static List<XmlElement> Children(XmlElement e)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode n in e.ChildNodes)
            {
                XmlElement child = n as XmlElement;
                if (child == null) throw new FormatException("Unexpected XML content.");
                result.Add(child);
            }
            return result;
        }
        private static int ParseNumber(string value)
        {
            int number;
            if (!Int32.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number) || Number(number) != value) throw new FormatException("Invalid integer.");
            return number;
        }
        public static ModSettingsProfileSnapshot Deserialize(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1048576;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "settingsProfile" || doc.ChildNodes.Count != 1) throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            List<XmlElement> top = Children(root);
            if (top.Count != 1 || top[0].Name != "profile") throw new FormatException("Invalid profile.");
            XmlElement p = top[0]; Attributes(p, "version", "name");
            if (p.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<XmlElement> sections = Children(p);
            if (sections.Count != 2 || sections[0].Name != "dlcs" || sections[1].Name != "settings") throw new FormatException("Invalid sections.");
            Attributes(sections[0]); Attributes(sections[1]);
            List<string> dlcs = new List<string>();
            foreach (XmlElement e in Children(sections[0])) { if (e.Name != "dlc" || Children(e).Count != 0) throw new FormatException("Invalid DLC."); Attributes(e, "name"); dlcs.Add(e.GetAttribute("name")); }
            List<ModSettingsProfileEntry> entries = new List<ModSettingsProfileEntry>();
            foreach (XmlElement e in Children(sections[1]))
            {
                if (e.Name != "setting" || Children(e).Count != 0) throw new FormatException("Invalid setting.");
                Attributes(e, "key", "min", "max", "default", "value");
                entries.Add(new ModSettingsProfileEntry(e.GetAttribute("key"), ParseNumber(e.GetAttribute("min")), ParseNumber(e.GetAttribute("max")), ParseNumber(e.GetAttribute("default")), ParseNumber(e.GetAttribute("value"))));
            }
            ModSettingsProfileSnapshot profile = new ModSettingsProfileSnapshot(p.GetAttribute("name"), entries, dlcs);
            if (!String.Equals(root.GetAttribute("digest"), Digest(profile), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return profile;
        }
    }
}
