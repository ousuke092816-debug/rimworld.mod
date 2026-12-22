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
    // Role numbers 0..5 are stable slots; goodwill is a caller-supplied effect
    // in the range -100..100, not a claim about native game balance.
    public sealed class CityNpc144Entry
    {
        public string CityId { get; private set; }
        public int Role { get; private set; }
        public string NpcId { get; private set; }
        public int Generation { get; private set; }
        public int Goodwill { get; private set; }

        public CityNpc144Entry(string cityId, int role, string npcId, int generation, int goodwill)
        {
            CityNpc144RoleDistributionModel.CheckId(cityId, "cityId");
            CityNpc144RoleDistributionModel.CheckId(npcId, "npcId");
            if (role < 0 || role > 5) throw new ArgumentOutOfRangeException("role");
            if (generation < 0 || generation > 1000000) throw new ArgumentOutOfRangeException("generation");
            if (goodwill < -100 || goodwill > 100) throw new ArgumentOutOfRangeException("goodwill");
            CityId = cityId; Role = role; NpcId = npcId; Generation = generation; Goodwill = goodwill;
        }
    }

    public sealed class CityNpc144RoleDistributionModel
    {
        private readonly ReadOnlyCollection<CityNpc144Entry> entries;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<CityNpc144Entry> Entries { get { return entries; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }

        internal static void CheckId(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value.Trim() != value)
                throw new ArgumentException("Invalid identifier.", name);
            for (int i = 0; i < value.Length; i++)
                if (char.IsControl(value[i])) throw new ArgumentException("Invalid identifier.", name);
            XmlConvert.VerifyXmlChars(value);
        }

        public CityNpc144RoleDistributionModel(IEnumerable<CityNpc144Entry> entries, IEnumerable<string> dlcs)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<CityNpc144Entry> list = new List<CityNpc144Entry>();
            HashSet<string> npcs = new HashSet<string>(StringComparer.Ordinal);
            Dictionary<string, int> cities = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (CityNpc144Entry entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null entry.", "entries");
                if (!npcs.Add(entry.NpcId)) throw new ArgumentException("Duplicate NPC.", "entries");
                int mask;
                cities.TryGetValue(entry.CityId, out mask);
                int bit = 1 << entry.Role;
                if ((mask & bit) != 0) throw new ArgumentException("Duplicate city role.", "entries");
                cities[entry.CityId] = mask | bit;
                list.Add(entry);
            }
            if (list.Count != 144 || cities.Count != 24) throw new ArgumentException("Exactly 24 cities with six roles each are required.", "entries");
            foreach (int mask in cities.Values) if (mask != 63) throw new ArgumentException("Incomplete city.", "entries");
            list.Sort(delegate(CityNpc144Entry a, CityNpc144Entry b) {
                int c = StringComparer.Ordinal.Compare(a.CityId, b.CityId);
                return c != 0 ? c : a.Role.CompareTo(b.Role);
            });
            HashSet<string> packs = new HashSet<string>(StringComparer.Ordinal);
            foreach (string pack in dlcs)
            {
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!packs.Add(pack)) throw new ArgumentException("Duplicate DLC.", "dlcs");
            }
            List<string> ordered = new List<string>(packs);
            ordered.Sort(StringComparer.Ordinal);
            this.entries = list.AsReadOnly(); this.dlcs = ordered.AsReadOnly();
        }

        public CityNpc144RoleDistributionModel Succeed(string cityId, int role, string successorNpcId, int goodwill)
        {
            CheckId(cityId, "cityId"); CheckId(successorNpcId, "successorNpcId");
            if (role < 0 || role > 5) throw new ArgumentOutOfRangeException("role");
            List<CityNpc144Entry> next = new List<CityNpc144Entry>(entries);
            for (int i = 0; i < next.Count; i++)
                if (next[i].CityId == cityId && next[i].Role == role)
                {
                    if (next[i].NpcId == successorNpcId) throw new ArgumentException("Successor must be a different NPC.", "successorNpcId");
                    next[i] = new CityNpc144Entry(cityId, role, successorNpcId, checked(next[i].Generation + 1), goodwill);
                    return new CityNpc144RoleDistributionModel(next, dlcs);
                }
            throw new ArgumentException("Unknown city.", "cityId");
        }

        public int CityGoodwill(string cityId)
        {
            CheckId(cityId, "cityId");
            int sum = 0; int count = 0;
            foreach (CityNpc144Entry entry in entries) if (entry.CityId == cityId) { sum += entry.Goodwill; count++; }
            if (count == 0) throw new ArgumentException("Unknown city.", "cityId");
            return sum;
        }

        private string Payload()
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("distribution"); writer.WriteAttributeString("version", "1");
                foreach (string pack in dlcs) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", pack); writer.WriteEndElement(); }
                foreach (CityNpc144Entry entry in entries)
                {
                    writer.WriteStartElement("npc"); writer.WriteAttributeString("city", entry.CityId);
                    writer.WriteAttributeString("role", entry.Role.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("id", entry.NpcId);
                    writer.WriteAttributeString("generation", entry.Generation.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("goodwill", entry.Goodwill.ToString(CultureInfo.InvariantCulture));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }

        public string Digest()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Payload());
            using (SHA256 hash = SHA256.Create())
            {
                StringBuilder result = new StringBuilder();
                foreach (byte b in hash.ComputeHash(bytes)) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public string ToXml()
        {
            return "<snapshot sha256=\"" + Digest() + "\">" + Payload() + "</snapshot>";
        }

        public static CityNpc144RoleDistributionModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 1000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("sha256")) throw new FormatException("Invalid snapshot.");
            XmlElement body = root.FirstChild as XmlElement;
            if (body == null || root.ChildNodes.Count != 1 || body.Name != "distribution" || body.Attributes.Count != 1 || body.GetAttribute("version") != "1") throw new FormatException("Invalid distribution.");
            List<string> packs = new List<string>(); List<CityNpc144Entry> list = new List<CityNpc144Entry>();
            foreach (XmlNode node in body.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.HasChildNodes) throw new FormatException("Invalid entry.");
                if (element.Name == "dlc" && element.Attributes.Count == 1 && element.HasAttribute("name")) packs.Add(element.GetAttribute("name"));
                else if (element.Name == "npc" && element.Attributes.Count == 5 && element.HasAttribute("city") && element.HasAttribute("role") && element.HasAttribute("id") && element.HasAttribute("generation") && element.HasAttribute("goodwill"))
                    list.Add(new CityNpc144Entry(element.GetAttribute("city"), Int32.Parse(element.GetAttribute("role"), CultureInfo.InvariantCulture), element.GetAttribute("id"), Int32.Parse(element.GetAttribute("generation"), CultureInfo.InvariantCulture), Int32.Parse(element.GetAttribute("goodwill"), CultureInfo.InvariantCulture)));
                else throw new FormatException("Unknown entry.");
            }
            CityNpc144RoleDistributionModel model = new CityNpc144RoleDistributionModel(list, packs);
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or invalid digest.");
            return model;
        }
    }
}
