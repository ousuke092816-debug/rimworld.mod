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
    // Detached observations: the caller is responsible for collecting game facts.
    public sealed class HomeWorldFacts
    {
        public int Day { get; private set; }
        public int HomeCount { get; private set; }
        public int Colonists { get; private set; }
        public bool ResourcesStable { get; private set; }
        public int CulturalCommissions { get; private set; }
        public int TechnologyPacts { get; private set; }
        public int Treaties { get; private set; }
        public int Prosperity { get; private set; }
        public int AlliedNations { get; private set; }
        public int Chronicles { get; private set; }

        public HomeWorldFacts(int day, int homeCount, int colonists, bool resourcesStable,
            int culturalCommissions, int technologyPacts, int treaties, int prosperity,
            int alliedNations, int chronicles)
        {
            Count(day, "day", 1000000); Count(homeCount, "homeCount", 1000000);
            Count(colonists, "colonists", 1000000); Count(culturalCommissions, "culturalCommissions", 1000000);
            Count(technologyPacts, "technologyPacts", 1000000); Count(treaties, "treaties", 1000000);
            Count(prosperity, "prosperity", 1000); Count(alliedNations, "alliedNations", 6);
            Count(chronicles, "chronicles", 1000000);
            Day = day; HomeCount = homeCount; Colonists = colonists; ResourcesStable = resourcesStable;
            CulturalCommissions = culturalCommissions; TechnologyPacts = technologyPacts; Treaties = treaties;
            Prosperity = prosperity; AlliedNations = alliedNations; Chronicles = chronicles;
        }

        private static void Count(int value, string name, int max)
        { if (value < 0 || value > max) throw new ArgumentOutOfRangeException(name); }

        // Each condition is reported independently, matching the existing stage evaluator.
        public bool StageReached(int stage)
        {
            switch (stage)
            {
                case 1: return HomeCount >= 1 && Colonists >= 3 && Day >= 1;
                case 2: return Colonists >= 5 && (ResourcesStable || CulturalCommissions >= 1 || Day >= 10);
                case 3: return TechnologyPacts >= 1 || Treaties >= 1 || HomeCount >= 2 || Prosperity >= 150;
                case 4: return Prosperity >= 350 || (AlliedNations >= 2 && Chronicles >= 2);
                case 5: return Prosperity >= 600 || (Colonists >= 10 && AlliedNations >= 3)
                    || (HomeCount >= 2 && Treaties >= 3 && TechnologyPacts >= 2);
                default: throw new ArgumentOutOfRangeException("stage");
            }
        }
    }

    public enum HomeWorldStyle { Metropolis = 0, Federation = 1, SixNationMediation = 2 }

    // An immutable, validated observation and optional completed ceremony.
    public sealed class HomeOnThisWorldCharterModel
    {
        private static readonly string[] CharterIds = { "charter_open_hearth", "charter_living_archive",
            "charter_mutual_shield", "charter_fair_water_trade", "charter_ethical_genes", "charter_eternal_home" };
        private static readonly string[] DlcIds = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> charters;
        private readonly ReadOnlyCollection<string> dlcs;
        public HomeWorldFacts Facts { get; private set; }
        public bool SettlementCampaign { get; private set; }
        public bool CeremonyCompleted { get; private set; }
        public string CommunityName { get; private set; }
        public HomeWorldStyle Style { get; private set; }
        public ReadOnlyCollection<string> Charters { get { return charters; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        // Advisory policy only: no game quest or player choice is changed by this model.
        public bool SuppressEscapeGuidance { get { return SettlementCampaign; } }

        public HomeOnThisWorldCharterModel(HomeWorldFacts facts, bool settlementCampaign, IEnumerable<string> dlcs)
            : this(facts, settlementCampaign, dlcs, false, "", HomeWorldStyle.Metropolis, new string[0]) { }

        private HomeOnThisWorldCharterModel(HomeWorldFacts facts, bool campaign, IEnumerable<string> dlcValues,
            bool completed, string name, HomeWorldStyle style, IEnumerable<string> charterValues)
        {
            if (facts == null) throw new ArgumentNullException("facts");
            if (style < HomeWorldStyle.Metropolis || style > HomeWorldStyle.SixNationMediation)
                throw new ArgumentOutOfRangeException("style");
            List<string> selectedDlcs = ValidateList(dlcValues, DlcIds, "dlcs");
            List<string> selectedCharters = ValidateList(charterValues, CharterIds, "charters");
            if (name == null) throw new ArgumentNullException("name");
            if (completed)
            {
                ValidateText(name, "name");
                if (selectedCharters.Count != 3) throw new ArgumentException("Exactly three charter articles are required.");
                if (!facts.StageReached(5)) throw new InvalidOperationException("The final stage has not been reached.");
            }
            else if (name.Length != 0 || selectedCharters.Count != 0 || style != HomeWorldStyle.Metropolis)
                throw new ArgumentException("An unfinished ceremony has no name, style or charter.");
            Facts = facts; SettlementCampaign = campaign; CeremonyCompleted = completed; CommunityName = name;
            Style = style; charters = selectedCharters.AsReadOnly(); dlcs = selectedDlcs.AsReadOnly();
        }

        public HomeOnThisWorldCharterModel Enact(string name, HomeWorldStyle style, IEnumerable<string> articles)
        {
            if (CeremonyCompleted) throw new InvalidOperationException("The ceremony is already complete.");
            return new HomeOnThisWorldCharterModel(Facts, SettlementCampaign, dlcs, true, name, style, articles);
        }

        private static void ValidateText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 120 || value.Trim() != value)
                throw new ArgumentException("Text must be nonempty, trimmed and at most 120 characters.", name);
            if (value.Normalize(NormalizationForm.FormKC).IndexOf("Anom" + "aly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Unsupported content.", name);
            XmlConvert.VerifyXmlChars(value);
        }

        private static List<string> ValidateList(IEnumerable<string> values, string[] allowed, string name)
        {
            if (values == null) throw new ArgumentNullException(name);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in values)
            {
                ValidateText(value, name);
                if (Array.IndexOf(allowed, value) < 0) throw new ArgumentException("Unknown value.", name);
                if (!seen.Add(value)) throw new ArgumentException("Duplicate value.", name);
            }
            List<string> ordered = new List<string>();
            foreach (string value in allowed) if (seen.Contains(value)) ordered.Add(value);
            return ordered;
        }

        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Boolean(bool value) { return value ? "true" : "false"; }
        private static void Attr(XmlWriter writer, string key, string value) { writer.WriteAttributeString(key, value); }

        private string Payload()
        {
            StringBuilder builder = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(builder, settings))
            {
                w.WriteStartElement("home"); Attr(w, "version", "1");
                Attr(w, "day", Number(Facts.Day)); Attr(w, "homes", Number(Facts.HomeCount));
                Attr(w, "colonists", Number(Facts.Colonists)); Attr(w, "resources", Boolean(Facts.ResourcesStable));
                Attr(w, "commissions", Number(Facts.CulturalCommissions)); Attr(w, "technology", Number(Facts.TechnologyPacts));
                Attr(w, "treaties", Number(Facts.Treaties)); Attr(w, "prosperity", Number(Facts.Prosperity));
                Attr(w, "allies", Number(Facts.AlliedNations)); Attr(w, "chronicles", Number(Facts.Chronicles));
                Attr(w, "campaign", Boolean(SettlementCampaign)); Attr(w, "completed", Boolean(CeremonyCompleted));
                Attr(w, "name", CommunityName); Attr(w, "style", Number((int)Style));
                foreach (string value in dlcs) { w.WriteStartElement("dlc"); Attr(w, "id", value); w.WriteEndElement(); }
                foreach (string value in charters) { w.WriteStartElement("charter"); Attr(w, "id", value); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return builder.ToString();
        }

        public string Digest
        {
            get
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                    StringBuilder result = new StringBuilder(64);
                    foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }

        public string ToXml() { return "<snapshot digest=\"" + Digest + "\">" + Payload() + "</snapshot>"; }

        private static string Required(XmlElement element, string name)
        {
            if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return element.GetAttribute(name);
        }
        private static int IntValue(XmlElement element, string name)
        { return int.Parse(Required(element, name), NumberStyles.None, CultureInfo.InvariantCulture); }
        private static bool BoolValue(XmlElement element, string name)
        {
            string value = Required(element, name);
            if (value == "true") return true;
            if (value == "false") return false;
            throw new FormatException("Invalid boolean: " + name);
        }

        // Only the exact normalized representation is accepted, including attribute and item order.
        public static HomeOnThisWorldCharterModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 16384) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement home = root.FirstChild as XmlElement;
            if (home == null || home.Name != "home" || Required(home, "version") != "1") throw new FormatException("Invalid home.");
            HomeWorldFacts facts = new HomeWorldFacts(IntValue(home, "day"), IntValue(home, "homes"),
                IntValue(home, "colonists"), BoolValue(home, "resources"), IntValue(home, "commissions"),
                IntValue(home, "technology"), IntValue(home, "treaties"), IntValue(home, "prosperity"),
                IntValue(home, "allies"), IntValue(home, "chronicles"));
            List<string> ds = new List<string>(); List<string> cs = new List<string>();
            foreach (XmlNode node in home.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.ChildNodes.Count != 0) throw new FormatException("Invalid item.");
                if (item.Name == "dlc") ds.Add(Required(item, "id"));
                else if (item.Name == "charter") cs.Add(Required(item, "id"));
                else throw new FormatException("Unknown item.");
            }
            HomeOnThisWorldCharterModel model = new HomeOnThisWorldCharterModel(facts, BoolValue(home, "campaign"), ds,
                BoolValue(home, "completed"), Required(home, "name"), (HomeWorldStyle)IntValue(home, "style"), cs);
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt snapshot.");
            return model;
        }
    }
}
