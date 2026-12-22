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
    public enum WorldProsperityDomain
    {
        Diplomacy, Economy, Culture, Settlement, Defense, Generation
    }

    public sealed class WorldProsperityLimit
    {
        public WorldProsperityDomain Domain { get; private set; }
        public int Maximum { get; private set; }

        public WorldProsperityLimit(WorldProsperityDomain domain, int maximum)
        {
            WorldProsperity1000ScoreAttributionModel.CheckDomain(domain);
            if (maximum < 0 || maximum > 1000) throw new ArgumentOutOfRangeException("maximum");
            Domain = domain;
            Maximum = maximum;
        }
    }

    public sealed class WorldProsperityContribution
    {
        public string Id { get; private set; }
        public WorldProsperityDomain Domain { get; private set; }
        // Core is the explicit non-DLC source; other values must name an installed DLC.
        public string Source { get; private set; }
        public int Points { get; private set; }

        public WorldProsperityContribution(string id, WorldProsperityDomain domain, string source, int points)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length == 0 || id.Length > 128) throw new ArgumentException("Invalid contribution ID.", "id");
            foreach (char c in id)
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid contribution ID.", "id");
            WorldProsperity1000ScoreAttributionModel.CheckDomain(domain);
            if (source == null) throw new ArgumentNullException("source");
            if (source != "Core" && !WorldProsperity1000ScoreAttributionModel.IsDlc(source))
                throw new ArgumentException("Unsupported source.", "source");
            if (points < 0 || points > 1000) throw new ArgumentOutOfRangeException("points");
            Id = id; Domain = domain; Source = source; Points = points;
        }
    }

    public sealed class WorldProsperityAttribution
    {
        public WorldProsperityContribution Contribution { get; private set; }
        public int CreditedPoints { get; private set; }
        public int CappedPoints { get { return Contribution.Points - CreditedPoints; } }
        internal WorldProsperityAttribution(WorldProsperityContribution contribution, int credited)
        {
            Contribution = contribution; CreditedPoints = credited;
        }
    }

    public sealed class WorldProsperityDomainTotal
    {
        public WorldProsperityDomain Domain { get; private set; }
        public int Maximum { get; private set; }
        public long RawPoints { get; private set; }
        public int Score { get; private set; }
        public long CappedPoints { get { return RawPoints - Score; } }
        public int Remaining { get { return Maximum - Score; } }
        internal WorldProsperityDomainTotal(WorldProsperityDomain domain, int maximum, long raw, int score)
        {
            Domain = domain; Maximum = maximum; RawPoints = raw; Score = score;
        }
    }

    // This detached policy takes its six limits from the caller. It does not assert native game scoring.
    // Within each domain, cap allocation follows ordinal ID order; this is deterministic, not causal priority.
    public sealed class WorldProsperity1000ScoreAttributionModel
    {
        public const int MaximumScore = 1000;
        public const int MaximumContributions = 10000;
        private static readonly string[] SupportedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlc;
        private readonly ReadOnlyCollection<WorldProsperityDomainTotal> domains;
        private readonly ReadOnlyCollection<WorldProsperityAttribution> attributions;
        public IList<string> InstalledDlc { get { return dlc; } }
        public IList<WorldProsperityDomainTotal> Domains { get { return domains; } }
        public IList<WorldProsperityAttribution> Attributions { get { return attributions; } }
        public int Score { get; private set; }
        public long RawPoints { get; private set; }
        public long CappedPoints { get { return RawPoints - Score; } }

        internal static void CheckDomain(WorldProsperityDomain domain)
        {
            if ((int)domain < 0 || (int)domain >= 6) throw new ArgumentOutOfRangeException("domain");
        }
        internal static bool IsDlc(string name) { return Array.IndexOf(SupportedDlc, name) >= 0; }

        public WorldProsperity1000ScoreAttributionModel(IEnumerable<string> installedDlc,
            IEnumerable<WorldProsperityLimit> limits, IEnumerable<WorldProsperityContribution> contributions)
        {
            if (installedDlc == null) throw new ArgumentNullException("installedDlc");
            if (limits == null) throw new ArgumentNullException("limits");
            if (contributions == null) throw new ArgumentNullException("contributions");
            bool[] selected = new bool[SupportedDlc.Length];
            foreach (string name in installedDlc)
            {
                if (name == null) throw new ArgumentException("Null DLC.", "installedDlc");
                int index = Array.IndexOf(SupportedDlc, name);
                if (index < 0 || selected[index]) throw new ArgumentException("Unsupported or duplicate DLC.", "installedDlc");
                selected[index] = true;
            }
            List<string> dlcList = new List<string>();
            for (int i = 0; i < selected.Length; i++) if (selected[i]) dlcList.Add(SupportedDlc[i]);
            dlc = dlcList.AsReadOnly();

            WorldProsperityLimit[] limitArray = new WorldProsperityLimit[6];
            int limitSum = 0;
            foreach (WorldProsperityLimit limit in limits)
            {
                if (limit == null) throw new ArgumentException("Null limit.", "limits");
                int index = (int)limit.Domain;
                if (limitArray[index] != null) throw new ArgumentException("Duplicate limit.", "limits");
                limitArray[index] = limit; limitSum += limit.Maximum;
            }
            for (int i = 0; i < limitArray.Length; i++)
                if (limitArray[i] == null) throw new ArgumentException("All six limits are required.", "limits");
            if (limitSum != MaximumScore) throw new ArgumentException("Limits must total 1000.", "limits");

            List<WorldProsperityContribution> items = new List<WorldProsperityContribution>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (WorldProsperityContribution item in contributions)
            {
                if (item == null) throw new ArgumentException("Null contribution.", "contributions");
                if (!ids.Add(item.Id)) throw new ArgumentException("Duplicate contribution ID.", "contributions");
                if (item.Source != "Core" && !selected[Array.IndexOf(SupportedDlc, item.Source)])
                    throw new ArgumentException("Contribution requires an installed DLC.", "contributions");
                if (items.Count >= MaximumContributions) throw new ArgumentException("Too many contributions.", "contributions");
                items.Add(item);
            }
            items.Sort(delegate(WorldProsperityContribution a, WorldProsperityContribution b) {
                int domainOrder = ((int)a.Domain).CompareTo((int)b.Domain);
                return domainOrder != 0 ? domainOrder : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });
            long[] raw = new long[6];
            int[] credited = new int[6];
            List<WorldProsperityAttribution> attributed = new List<WorldProsperityAttribution>();
            foreach (WorldProsperityContribution item in items)
            {
                int index = (int)item.Domain;
                int points = Math.Min(item.Points, limitArray[index].Maximum - credited[index]);
                credited[index] += points; raw[index] += item.Points;
                attributed.Add(new WorldProsperityAttribution(item, points));
            }
            List<WorldProsperityDomainTotal> totals = new List<WorldProsperityDomainTotal>();
            for (int i = 0; i < 6; i++)
            {
                totals.Add(new WorldProsperityDomainTotal((WorldProsperityDomain)i, limitArray[i].Maximum, raw[i], credited[i]));
                Score += credited[i]; RawPoints += raw[i];
            }
            domains = totals.AsReadOnly(); attributions = attributed.AsReadOnly();
        }
    }

    public static class WorldProsperity1000ScoreAttributionXml
    {
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(WorldProsperity1000ScoreAttributionModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("ProsperityAttribution"); writer.WriteAttributeString("version", "1");
                writer.WriteStartElement("Dlc");
                foreach (string name in model.InstalledDlc) { writer.WriteStartElement("Pack"); writer.WriteAttributeString("name", name); writer.WriteEndElement(); }
                writer.WriteEndElement(); writer.WriteStartElement("Limits");
                foreach (WorldProsperityDomainTotal domain in model.Domains)
                {
                    writer.WriteStartElement("Limit"); writer.WriteAttributeString("domain", domain.Domain.ToString());
                    writer.WriteAttributeString("maximum", Number(domain.Maximum)); writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteStartElement("Contributions");
                foreach (WorldProsperityAttribution attribution in model.Attributions)
                {
                    WorldProsperityContribution item = attribution.Contribution;
                    writer.WriteStartElement("Contribution"); writer.WriteAttributeString("id", item.Id);
                    writer.WriteAttributeString("domain", item.Domain.ToString()); writer.WriteAttributeString("source", item.Source);
                    writer.WriteAttributeString("points", Number(item.Points)); writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return text.ToString();
        }
        public static string Digest(WorldProsperity1000ScoreAttributionModel model)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Payload(model));
            using (SHA256 hash = SHA256.Create())
            {
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash.ComputeHash(bytes)) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static string Serialize(WorldProsperity1000ScoreAttributionModel model)
        {
            return "<Archive digest=\"" + Digest(model) + "\">" + Payload(model) + "</Archive>";
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static XmlElement Element(XmlNode node, string name)
        {
            XmlElement element = node as XmlElement;
            if (element == null || element.Name != name || element.NamespaceURI.Length != 0) throw new FormatException("Unexpected XML element.");
            return element;
        }
        private static int IntValue(string text)
        {
            int result;
            if (!Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out result) || Number(result) != text)
                throw new FormatException("Invalid integer.");
            return result;
        }
        private static WorldProsperityDomain DomainValue(string text)
        {
            WorldProsperityDomain result;
            if (!Enum.TryParse<WorldProsperityDomain>(text, false, out result) || (int)result < 0 || (int)result >= 6 || result.ToString() != text)
                throw new FormatException("Invalid domain.");
            return result;
        }
        private static void Empty(XmlElement element)
        {
            if (element.HasChildNodes) throw new FormatException("Element must be empty.");
        }
        public static WorldProsperity1000ScoreAttributionModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0) throw new ArgumentException("Empty XML.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.IgnoreWhitespace = true; settings.MaxCharactersInDocument = 4000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            if (document.ChildNodes.Count != 1) throw new FormatException("Unexpected document contents.");
            XmlElement archive = Element(document.DocumentElement, "Archive"); Attributes(archive, "digest");
            if (archive.ChildNodes.Count != 1) throw new FormatException("Invalid archive.");
            XmlElement payload = Element(archive.FirstChild, "ProsperityAttribution"); Attributes(payload, "version");
            if (payload.GetAttribute("version") != "1" || payload.ChildNodes.Count != 3) throw new FormatException("Invalid payload.");
            XmlElement packs = Element(payload.ChildNodes[0], "Dlc"); Attributes(packs);
            XmlElement limits = Element(payload.ChildNodes[1], "Limits"); Attributes(limits);
            XmlElement contributions = Element(payload.ChildNodes[2], "Contributions"); Attributes(contributions);
            List<string> dlc = new List<string>();
            foreach (XmlNode node in packs.ChildNodes)
            {
                XmlElement pack = Element(node, "Pack"); Attributes(pack, "name"); Empty(pack); dlc.Add(pack.GetAttribute("name"));
            }
            List<WorldProsperityLimit> limitList = new List<WorldProsperityLimit>();
            foreach (XmlNode node in limits.ChildNodes)
            {
                XmlElement limit = Element(node, "Limit"); Attributes(limit, "domain", "maximum"); Empty(limit);
                limitList.Add(new WorldProsperityLimit(DomainValue(limit.GetAttribute("domain")), IntValue(limit.GetAttribute("maximum"))));
            }
            List<WorldProsperityContribution> items = new List<WorldProsperityContribution>();
            foreach (XmlNode node in contributions.ChildNodes)
            {
                if (items.Count >= WorldProsperity1000ScoreAttributionModel.MaximumContributions) throw new FormatException("Too many contributions.");
                XmlElement item = Element(node, "Contribution"); Attributes(item, "id", "domain", "source", "points"); Empty(item);
                items.Add(new WorldProsperityContribution(item.GetAttribute("id"), DomainValue(item.GetAttribute("domain")), item.GetAttribute("source"), IntValue(item.GetAttribute("points"))));
            }
            WorldProsperity1000ScoreAttributionModel model = new WorldProsperity1000ScoreAttributionModel(dlc, limitList, items);
            if (!String.Equals(archive.GetAttribute("digest"), Digest(model), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
