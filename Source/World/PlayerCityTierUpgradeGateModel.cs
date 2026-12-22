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
    // Thresholds are caller-supplied policy, not native game balance values.
    public sealed class PlayerCityTierUpgradeGateRule
    {
        public int TargetTier { get; private set; }
        public int Population { get; private set; }
        public int Defense { get; private set; }
        public int Trade { get; private set; }
        public int CultureReputation { get; private set; }
        public PlayerCityTierUpgradeGateRule(int targetTier, int population, int defense, int trade, int cultureReputation)
        {
            if (targetTier < 2 || targetTier > 5) throw new ArgumentOutOfRangeException("targetTier");
            PlayerCityTierUpgradeGateModel.CheckValues(population, defense, trade, cultureReputation);
            TargetTier = targetTier; Population = population; Defense = defense; Trade = trade; CultureReputation = cultureReputation;
        }
    }

    public sealed class PlayerCityTierUpgradeGateModel
    {
        private readonly ReadOnlyCollection<PlayerCityTierUpgradeGateRule> rules;
        private readonly ReadOnlyCollection<string> dlcs;
        private static readonly string[] AllowedDlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        public int Tier { get; private set; }
        public int Population { get; private set; }
        public int Defense { get; private set; }
        public int Trade { get; private set; }
        public int CultureReputation { get; private set; }
        public ReadOnlyCollection<PlayerCityTierUpgradeGateRule> Rules { get { return rules; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public bool CanUpgrade { get { return Tier < 5 && Population >= rules[Tier - 1].Population && Defense >= rules[Tier - 1].Defense && Trade >= rules[Tier - 1].Trade && CultureReputation >= rules[Tier - 1].CultureReputation; } }

        public PlayerCityTierUpgradeGateModel(int tier, int population, int defense, int trade, int cultureReputation, IEnumerable<PlayerCityTierUpgradeGateRule> rules, IEnumerable<string> dlcs)
        {
            if (tier < 1 || tier > 5) throw new ArgumentOutOfRangeException("tier");
            CheckValues(population, defense, trade, cultureReputation);
            if (rules == null) throw new ArgumentNullException("rules");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            PlayerCityTierUpgradeGateRule[] ordered = new PlayerCityTierUpgradeGateRule[4];
            foreach (PlayerCityTierUpgradeGateRule rule in rules)
            {
                if (rule == null || ordered[rule.TargetTier - 2] != null) throw new ArgumentException("Null or duplicate rule.", "rules");
                ordered[rule.TargetTier - 2] = rule;
            }
            for (int i = 0; i < ordered.Length; i++) if (ordered[i] == null) throw new ArgumentException("Rules for tiers 2 through 5 are required.", "rules");
            bool[] enabled = new bool[AllowedDlcs.Length];
            foreach (string dlc in dlcs)
            {
                if (dlc == null) throw new ArgumentNullException("dlcs");
                int index = Array.IndexOf(AllowedDlcs, dlc);
                if (index < 0 || enabled[index]) throw new ArgumentException("Unknown or duplicate DLC.", "dlcs");
                enabled[index] = true;
            }
            List<string> sorted = new List<string>();
            for (int i = 0; i < enabled.Length; i++) if (enabled[i]) sorted.Add(AllowedDlcs[i]);
            Tier = tier; Population = population; Defense = defense; Trade = trade; CultureReputation = cultureReputation;
            this.rules = Array.AsReadOnly(ordered); this.dlcs = sorted.AsReadOnly();
        }
        internal static void CheckValues(int population, int defense, int trade, int culture)
        {
            if (population < 0 || defense < 0 || trade < 0 || culture < 0) throw new ArgumentOutOfRangeException("values", "Gate values must be nonnegative.");
        }
        public PlayerCityTierUpgradeGateModel Upgrade()
        {
            if (!CanUpgrade) throw new InvalidOperationException("The next tier gates are not satisfied.");
            return new PlayerCityTierUpgradeGateModel(Tier + 1, Population, Defense, Trade, CultureReputation, rules, dlcs);
        }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static void Attribute(XmlWriter writer, string name, int value) { writer.WriteAttributeString(name, Number(value)); }
        private string Payload()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("PlayerCityTierUpgradeGate");
                Attribute(writer, "tier", Tier); Attribute(writer, "population", Population); Attribute(writer, "defense", Defense); Attribute(writer, "trade", Trade); Attribute(writer, "culture", CultureReputation);
                foreach (PlayerCityTierUpgradeGateRule rule in rules)
                {
                    writer.WriteStartElement("Rule"); Attribute(writer, "tier", rule.TargetTier); Attribute(writer, "population", rule.Population); Attribute(writer, "defense", rule.Defense); Attribute(writer, "trade", rule.Trade); Attribute(writer, "culture", rule.CultureReputation); writer.WriteEndElement();
                }
                foreach (string dlc in dlcs) { writer.WriteStartElement("Dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                writer.WriteEndElement();
            }
            return text.ToString();
        }
        public string Digest()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Payload());
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes); StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string ToXml()
        {
            string payload = Payload();
            return payload.Insert(payload.IndexOf('>'), " digest=\"" + Digest() + "\"");
        }
        private static int ReadNumber(XmlElement element, string name)
        {
            int value;
            if (!Int32.TryParse(element.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid " + name + ".");
            return value;
        }
        public static PlayerCityTierUpgradeGateModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0) throw new ArgumentException("XML is empty.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "PlayerCityTierUpgradeGate") throw new FormatException("Invalid root.");
            List<PlayerCityTierUpgradeGateRule> rules = new List<PlayerCityTierUpgradeGateRule>(); List<string> dlcs = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null) throw new FormatException("Unexpected node.");
                if (element.Name == "Rule") rules.Add(new PlayerCityTierUpgradeGateRule(ReadNumber(element, "tier"), ReadNumber(element, "population"), ReadNumber(element, "defense"), ReadNumber(element, "trade"), ReadNumber(element, "culture")));
                else if (element.Name == "Dlc") dlcs.Add(element.GetAttribute("name"));
                else throw new FormatException("Unexpected element.");
            }
            PlayerCityTierUpgradeGateModel model = new PlayerCityTierUpgradeGateModel(ReadNumber(root, "tier"), ReadNumber(root, "population"), ReadNumber(root, "defense"), ReadNumber(root, "trade"), ReadNumber(root, "culture"), rules, dlcs);
            if (!String.Equals(model.ToXml(), xml, StringComparison.Ordinal)) throw new FormatException("XML is not canonical or its digest is invalid.");
            return model;
        }
    }
}
