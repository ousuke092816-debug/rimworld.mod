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
    // Values are supplied by the caller in CE units; no conversion between RHA and MPa is assumed.
    public sealed class CombatExtendedAmmoAndArmorPenEntry
    {
        public string Id { get; private set; }
        public string Group { get; private set; }
        public string Caliber { get; private set; }
        public decimal SharpRhaMillimeters { get; private set; }
        public decimal BluntMpa { get; private set; }
        public string RequiredDlc { get; private set; }

        public CombatExtendedAmmoAndArmorPenEntry(string id, string group, string caliber, decimal sharpRhaMillimeters, decimal bluntMpa, string requiredDlc)
        {
            CombatExtendedAmmoAndArmorPenModel.CheckIdentifier(id, "id");
            CombatExtendedAmmoAndArmorPenModel.CheckIdentifier(caliber, "caliber");
            if (group == null) throw new ArgumentNullException("group");
            if (group != "Starmound" && group != "Irontree" && group != "Forge" && group != "Whitecrown" && group != "Tidering" && group != "Skymark" && group != "Reduction Swarm") throw new ArgumentException("Unknown group.", "group");
            if (requiredDlc == null) throw new ArgumentNullException("requiredDlc");
            if (requiredDlc != "Base" && requiredDlc != "Royalty" && requiredDlc != "Ideology" && requiredDlc != "Biotech" && requiredDlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "requiredDlc");
            if (sharpRhaMillimeters < 0 || sharpRhaMillimeters > 100000 || bluntMpa < 0 || bluntMpa > 1000000) throw new ArgumentOutOfRangeException("penetration");
            Id = id; Group = group; Caliber = caliber; SharpRhaMillimeters = sharpRhaMillimeters; BluntMpa = bluntMpa; RequiredDlc = requiredDlc;
        }
    }

    public sealed class CombatExtendedAmmoAndArmorPenModel
    {
        private readonly ReadOnlyCollection<CombatExtendedAmmoAndArmorPenEntry> entries;
        public ReadOnlyCollection<CombatExtendedAmmoAndArmorPenEntry> Entries { get { return entries; } }
        public string Digest { get { return Hash(Payload()); } }

        public CombatExtendedAmmoAndArmorPenModel(IEnumerable<CombatExtendedAmmoAndArmorPenEntry> source)
        {
            if (source == null) throw new ArgumentNullException("source");
            List<CombatExtendedAmmoAndArmorPenEntry> list = new List<CombatExtendedAmmoAndArmorPenEntry>();
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CombatExtendedAmmoAndArmorPenEntry entry in source)
            {
                if (entry == null) throw new ArgumentException("Null entry.", "source");
                if (!ids.Add(entry.Id)) throw new ArgumentException("Duplicate identifier.", "source");
                list.Add(entry);
                if (list.Count > 10000) throw new ArgumentException("Too many entries.", "source");
            }
            if (list.Count == 0) throw new ArgumentException("Empty entries.", "source");
            list.Sort(delegate(CombatExtendedAmmoAndArmorPenEntry a, CombatExtendedAmmoAndArmorPenEntry b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            entries = list.AsReadOnly();
        }

        internal static void CheckIdentifier(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value.Trim() != value) throw new ArgumentException("Invalid identifier.", name);
            for (int i = 0; i < value.Length; i++) if (Char.IsControl(value[i]) || Char.IsSurrogate(value[i])) throw new ArgumentException("Invalid identifier.", name);
        }

        private static string Number(decimal value) { return value.ToString("G29", CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("CombatExtendedMappings"); writer.WriteAttributeString("version", "1");
                foreach (CombatExtendedAmmoAndArmorPenEntry entry in entries)
                {
                    writer.WriteStartElement("Entry");
                    writer.WriteAttributeString("id", entry.Id); writer.WriteAttributeString("group", entry.Group); writer.WriteAttributeString("caliber", entry.Caliber);
                    writer.WriteAttributeString("rhaMm", Number(entry.SharpRhaMillimeters)); writer.WriteAttributeString("mpa", Number(entry.BluntMpa)); writer.WriteAttributeString("dlc", entry.RequiredDlc);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string ToXml()
        {
            string payload = Payload();
            return "<Snapshot digest=\"" + Hash(payload) + "\">" + payload + "</Snapshot>";
        }
        public static CombatExtendedAmmoAndArmorPenModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "Snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest")) throw new FormatException("Invalid snapshot.");
            string expected = root.GetAttribute("digest");
            if (expected.Length != 64) throw new FormatException("Invalid digest.");
            XmlElement payload = null;
            foreach (XmlNode node in root.ChildNodes) { if (node is XmlWhitespace) continue; if (payload != null || !(node is XmlElement)) throw new FormatException("Invalid snapshot content."); payload = (XmlElement)node; }
            if (payload == null || payload.Name != "CombatExtendedMappings" || payload.Attributes.Count != 1 || payload.GetAttribute("version") != "1") throw new FormatException("Invalid mapping version.");
            List<CombatExtendedAmmoAndArmorPenEntry> list = new List<CombatExtendedAmmoAndArmorPenEntry>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                if (node is XmlWhitespace) continue;
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "Entry" || e.Attributes.Count != 6 || e.HasChildNodes || !e.HasAttribute("id") || !e.HasAttribute("group") || !e.HasAttribute("caliber") || !e.HasAttribute("rhaMm") || !e.HasAttribute("mpa") || !e.HasAttribute("dlc")) throw new FormatException("Invalid entry.");
                decimal rha; decimal mpa;
                if (!Decimal.TryParse(e.GetAttribute("rhaMm"), NumberStyles.Float, CultureInfo.InvariantCulture, out rha) || !Decimal.TryParse(e.GetAttribute("mpa"), NumberStyles.Float, CultureInfo.InvariantCulture, out mpa)) throw new FormatException("Invalid measurement.");
                list.Add(new CombatExtendedAmmoAndArmorPenEntry(e.GetAttribute("id"), e.GetAttribute("group"), e.GetAttribute("caliber"), rha, mpa, e.GetAttribute("dlc")));
            }
            CombatExtendedAmmoAndArmorPenModel model = new CombatExtendedAmmoAndArmorPenModel(list);
            if (!String.Equals(expected, model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}

