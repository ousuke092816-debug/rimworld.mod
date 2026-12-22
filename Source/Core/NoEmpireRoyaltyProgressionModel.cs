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
    // Independent snapshot policy: offices and honor are personal; trust belongs
    // to a nation. Ranks, honor and trust are caller-provided, not game rules.
    public sealed class NoEmpireOffice
    {
        public string PersonId { get; private set; }
        public string Nation { get; private set; }
        public int Rank { get; private set; }
        public int Honor { get; private set; }

        public NoEmpireOffice(string personId, string nation, int rank, int honor)
        {
            NoEmpireRoyaltyProgressionModel.CheckId(personId, "personId");
            NoEmpireRoyaltyProgressionModel.CheckNation(nation);
            if (rank < 0 || rank > 3) throw new ArgumentOutOfRangeException("rank");
            if (honor < 0 || honor > 1000000) throw new ArgumentOutOfRangeException("honor");
            PersonId = personId; Nation = nation; Rank = rank; Honor = honor;
        }
    }

    public sealed class NoEmpireStanding
    {
        public string Nation { get; private set; }
        public int Trust { get; private set; }
        public NoEmpireStanding(string nation, int trust)
        {
            NoEmpireRoyaltyProgressionModel.CheckNation(nation);
            if (trust < -100 || trust > 100) throw new ArgumentOutOfRangeException("trust");
            Nation = nation; Trust = trust;
        }
    }

    public enum NoEmpireResearchRoute { PublicResearch, NationalTraining, RoyaltyPsytech }

    // Royalty-dependent psychic training is unavailable without Royalty; the
    // public advanced-equipment research route and public offices remain usable.
    public sealed class NoEmpireRoyaltyProgressionModel
    {
        private static readonly string[] NationNames = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] DlcNames = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<NoEmpireOffice> offices;
        private readonly ReadOnlyCollection<NoEmpireStanding> standings;
        public ReadOnlyCollection<string> EnabledDlcs { get { return dlcs; } }
        public ReadOnlyCollection<NoEmpireOffice> Offices { get { return offices; } }
        public ReadOnlyCollection<NoEmpireStanding> Standings { get { return standings; } }
        public bool RoyaltyEnabled { get { return dlcs.Contains("Royalty"); } }

        public NoEmpireRoyaltyProgressionModel(IEnumerable<string> enabledDlcs, IEnumerable<NoEmpireOffice> officeEntries, IEnumerable<NoEmpireStanding> nationStandings)
        {
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (officeEntries == null) throw new ArgumentNullException("officeEntries");
            if (nationStandings == null) throw new ArgumentNullException("nationStandings");
            HashSet<string> selected = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in enabledDlcs)
            {
                CheckText(dlc, "enabledDlcs");
                if (Array.IndexOf(DlcNames, dlc) < 0) throw new ArgumentException("Unknown DLC.", "enabledDlcs");
                if (!selected.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs");
            }
            List<string> orderedDlcs = new List<string>();
            foreach (string dlc in DlcNames) if (selected.Contains(dlc)) orderedDlcs.Add(dlc);
            dlcs = orderedDlcs.AsReadOnly();
            List<NoEmpireOffice> orderedOffices = new List<NoEmpireOffice>();
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (NoEmpireOffice office in officeEntries)
            {
                if (office == null) throw new ArgumentException("Null office.", "officeEntries");
                if (!keys.Add(office.Nation + "\n" + office.PersonId)) throw new ArgumentException("Duplicate office.", "officeEntries");
                if (orderedOffices.Count >= 10000) throw new ArgumentException("Too many offices.", "officeEntries");
                orderedOffices.Add(office);
            }
            orderedOffices.Sort(delegate(NoEmpireOffice a, NoEmpireOffice b) {
                int n = StringComparer.Ordinal.Compare(a.Nation, b.Nation);
                return n != 0 ? n : StringComparer.Ordinal.Compare(a.PersonId, b.PersonId);
            });
            offices = orderedOffices.AsReadOnly();
            Dictionary<string, NoEmpireStanding> byNation = new Dictionary<string, NoEmpireStanding>(StringComparer.Ordinal);
            foreach (NoEmpireStanding standing in nationStandings)
            {
                if (standing == null) throw new ArgumentException("Null standing.", "nationStandings");
                if (byNation.ContainsKey(standing.Nation)) throw new ArgumentException("Duplicate standing.", "nationStandings");
                byNation.Add(standing.Nation, standing);
            }
            if (byNation.Count != NationNames.Length) throw new ArgumentException("Six nation standings required.", "nationStandings");
            List<NoEmpireStanding> orderedStandings = new List<NoEmpireStanding>();
            foreach (string nation in NationNames) orderedStandings.Add(byNation[nation]);
            standings = orderedStandings.AsReadOnly();
        }

        public bool IsRouteAvailable(NoEmpireResearchRoute route)
        {
            switch (route)
            {
                case NoEmpireResearchRoute.PublicResearch: return true;
                case NoEmpireResearchRoute.NationalTraining: return RoyaltyEnabled;
                case NoEmpireResearchRoute.RoyaltyPsytech: return RoyaltyEnabled;
                default: throw new ArgumentOutOfRangeException("route");
            }
        }

        public NoEmpireRoyaltyProgressionModel WithOffice(NoEmpireOffice replacement)
        {
            if (replacement == null) throw new ArgumentNullException("replacement");
            List<NoEmpireOffice> updated = new List<NoEmpireOffice>();
            foreach (NoEmpireOffice office in offices)
                if (office.Nation != replacement.Nation || office.PersonId != replacement.PersonId) updated.Add(office);
            updated.Add(replacement);
            return new NoEmpireRoyaltyProgressionModel(dlcs, updated, standings);
        }

        public NoEmpireRoyaltyProgressionModel WithTrust(string nation, int trust)
        {
            NoEmpireStanding replacement = new NoEmpireStanding(nation, trust);
            List<NoEmpireStanding> updated = new List<NoEmpireStanding>();
            foreach (NoEmpireStanding standing in standings) updated.Add(standing.Nation == nation ? replacement : standing);
            return new NoEmpireRoyaltyProgressionModel(dlcs, offices, updated);
        }

        internal static void CheckText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("Empty text.", name);
            if (value.IndexOf("ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported text.", name);
        }
        internal static void CheckId(string value, string name)
        {
            CheckText(value, name);
            if (value.Length > 128) throw new ArgumentException("Identifier too long.", name);
            foreach (char c in value)
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid identifier.", name);
        }
        internal static void CheckNation(string nation)
        {
            CheckText(nation, "nation");
            if (Array.IndexOf(NationNames, nation) < 0) throw new ArgumentException("Unknown nation.", "nation");
        }
    }

    public static class NoEmpireRoyaltyProgressionXml
    {
        private static string Payload(NoEmpireRoyaltyProgressionModel state)
        {
            if (state == null) throw new ArgumentNullException("state");
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("progression"); writer.WriteAttributeString("version", "1");
                writer.WriteStartElement("dlcs");
                foreach (string dlc in state.EnabledDlcs) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                writer.WriteEndElement(); writer.WriteStartElement("standings");
                foreach (NoEmpireStanding s in state.Standings) { writer.WriteStartElement("standing"); writer.WriteAttributeString("nation", s.Nation); writer.WriteAttributeString("trust", s.Trust.ToString(CultureInfo.InvariantCulture)); writer.WriteEndElement(); }
                writer.WriteEndElement(); writer.WriteStartElement("offices");
                foreach (NoEmpireOffice o in state.Offices) { writer.WriteStartElement("office"); writer.WriteAttributeString("nation", o.Nation); writer.WriteAttributeString("person", o.PersonId); writer.WriteAttributeString("rank", o.Rank.ToString(CultureInfo.InvariantCulture)); writer.WriteAttributeString("honor", o.Honor.ToString(CultureInfo.InvariantCulture)); writer.WriteEndElement(); }
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return output.ToString();
        }
        public static string Digest(NoEmpireRoyaltyProgressionModel state)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(state)));
                StringBuilder hex = new StringBuilder(64);
                foreach (byte b in bytes) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return hex.ToString();
            }
        }
        public static string Serialize(NoEmpireRoyaltyProgressionModel state)
        {
            string payload = Payload(state);
            return "<snapshot digest=\"" + Digest(state) + "\">" + payload + "</snapshot>";
        }
        private static void Element(XmlElement e, string name, params string[] attributes)
        {
            if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attributes.Length) throw new FormatException("Unexpected XML element or attributes.");
            foreach (string attribute in attributes) if (!e.HasAttribute(attribute)) throw new FormatException("Missing XML attribute.");
        }
        private static List<XmlElement> Children(XmlElement parent)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child == null) throw new FormatException("Unexpected XML content.");
                result.Add(child);
            }
            return result;
        }
        private static int Number(string text)
        {
            int value;
            if (!Int32.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value) || value.ToString(CultureInfo.InvariantCulture) != text) throw new FormatException("Invalid integer.");
            return value;
        }
        public static NoEmpireRoyaltyProgressionModel Deserialize(string xml)
        {
            NoEmpireRoyaltyProgressionModel.CheckText(xml, "xml");
            if (xml.Length > 4000000) throw new ArgumentException("XML too large.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            if (doc.ChildNodes.Count != 1) throw new FormatException("Unexpected document content.");
            XmlElement root = doc.DocumentElement; Element(root, "snapshot", "digest");
            List<XmlElement> outer = Children(root); if (outer.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement payload = outer[0]; Element(payload, "progression", "version");
            if (payload.GetAttribute("version") != "1") throw new FormatException("Unknown version.");
            List<XmlElement> groups = Children(payload);
            if (groups.Count != 3) throw new FormatException("Invalid groups.");
            Element(groups[0], "dlcs"); Element(groups[1], "standings"); Element(groups[2], "offices");
            List<string> dlcs = new List<string>(); List<NoEmpireStanding> standings = new List<NoEmpireStanding>(); List<NoEmpireOffice> offices = new List<NoEmpireOffice>();
            foreach (XmlElement e in Children(groups[0])) { Element(e, "dlc", "name"); if (Children(e).Count != 0) throw new FormatException("Unexpected children."); dlcs.Add(e.GetAttribute("name")); }
            foreach (XmlElement e in Children(groups[1])) { Element(e, "standing", "nation", "trust"); if (Children(e).Count != 0) throw new FormatException("Unexpected children."); standings.Add(new NoEmpireStanding(e.GetAttribute("nation"), Number(e.GetAttribute("trust")))); }
            foreach (XmlElement e in Children(groups[2])) { Element(e, "office", "nation", "person", "rank", "honor"); if (Children(e).Count != 0) throw new FormatException("Unexpected children."); offices.Add(new NoEmpireOffice(e.GetAttribute("person"), e.GetAttribute("nation"), Number(e.GetAttribute("rank")), Number(e.GetAttribute("honor")))); }
            NoEmpireRoyaltyProgressionModel result = new NoEmpireRoyaltyProgressionModel(dlcs, offices, standings);
            if (!String.Equals(root.GetAttribute("digest"), Digest(result), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
