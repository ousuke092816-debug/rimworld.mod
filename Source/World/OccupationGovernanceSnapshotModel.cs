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
    public enum OccupationGovernancePolicy { LocalAutonomy, JointAdmin, DirectRule }
    public enum OccupationUnrestReason { RemainingDamage, DirectRuleFriction, HeavyTaxAndGarrison, JointAdministrationTax, LocalAutonomy, RebellionSigns }

    // Pure projection of the current controller's tax and unrest rules, not a save format.
    public sealed class OccupiedCitySnapshot
    {
        public string CityId { get; private set; }
        public string OriginalCulture { get; private set; }
        public string OriginalNation { get; private set; }
        public string ManagingNation { get; private set; }
        public OccupationGovernancePolicy Policy { get; private set; }
        public int DamagePercent { get; private set; }
        public int UnrestPercent { get; private set; }
        public bool Returned { get { return OriginalNation == ManagingNation; } }

        public OccupiedCitySnapshot(string cityId, string originalCulture, string originalNation,
            string managingNation, OccupationGovernancePolicy policy, int damagePercent, int unrestPercent)
        {
            ValidateToken(cityId, "cityId");
            CheckNation(originalCulture, false, "originalCulture");
            CheckNation(originalNation, false, "originalNation");
            CheckNation(managingNation, true, "managingNation");
            if (!Enum.IsDefined(typeof(OccupationGovernancePolicy), policy)) throw new ArgumentOutOfRangeException("policy");
            CheckPercent(damagePercent, "damagePercent");
            CheckPercent(unrestPercent, "unrestPercent");
            CityId = cityId; OriginalCulture = originalCulture; OriginalNation = originalNation;
            ManagingNation = managingNation; Policy = policy; DamagePercent = damagePercent; UnrestPercent = unrestPercent;
        }

        internal static void ValidateToken(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid identifier", name);
            foreach (char c in value)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid identifier", name);
        }

        internal static void CheckNation(string value, bool allowPlayer, string name)
        {
            ValidateToken(value, name);
            if (value != "starmound" && value != "irontree" && value != "forge" && value != "whitecrown" && value != "tidering" && value != "skymark" && !(allowPlayer && value == "player"))
                throw new ArgumentException("Unknown nation or culture", name);
        }
        private static void CheckPercent(int value, string name)
        {
            if (value < 0 || value > 100) throw new ArgumentOutOfRangeException(name);
        }

        public OccupiedCitySnapshot TransferTo(string nation)
        {
            return new OccupiedCitySnapshot(CityId, OriginalCulture, OriginalNation, nation, Policy, DamagePercent, UnrestPercent);
        }
        public OccupiedCitySnapshot WithPolicy(OccupationGovernancePolicy policy)
        {
            return new OccupiedCitySnapshot(CityId, OriginalCulture, OriginalNation, ManagingNation, policy, DamagePercent, UnrestPercent);
        }
        public OccupationTaxBreakdown CalculateTax() { return new OccupationTaxBreakdown(this); }
        public IList<OccupationUnrestReason> UnrestReasons()
        {
            List<OccupationUnrestReason> reasons = new List<OccupationUnrestReason>();
            if (!Returned)
            {
                if (DamagePercent >= 25) reasons.Add(OccupationUnrestReason.RemainingDamage);
                if (Policy == OccupationGovernancePolicy.DirectRule)
                {
                    reasons.Add(OccupationUnrestReason.DirectRuleFriction);
                    reasons.Add(OccupationUnrestReason.HeavyTaxAndGarrison);
                }
                else if (Policy == OccupationGovernancePolicy.JointAdmin) reasons.Add(OccupationUnrestReason.JointAdministrationTax);
                else reasons.Add(OccupationUnrestReason.LocalAutonomy);
                if (UnrestPercent >= 65) reasons.Add(OccupationUnrestReason.RebellionSigns);
            }
            return reasons.AsReadOnly();
        }
    }

    public sealed class OccupationTaxBreakdown
    {
        public int BaseGross { get; private set; }
        public int OperatingPercent { get; private set; }
        public int EffectiveGross { get; private set; }
        public int GarrisonCost { get; private set; }
        public int ReconstructionCost { get; private set; }
        public int NetTax { get; private set; }
        internal OccupationTaxBreakdown(OccupiedCitySnapshot city)
        {
            int garrison; float factor;
            if (city.Policy == OccupationGovernancePolicy.JointAdmin) { BaseGross = 130; garrison = 35; factor = 0.50f; }
            else if (city.Policy == OccupationGovernancePolicy.DirectRule) { BaseGross = 190; garrison = 65; factor = 0.30f; }
            else { BaseGross = 80; garrison = 20; factor = 0.35f; }
            OperatingPercent = Math.Max(15, 100 - city.DamagePercent);
            EffectiveGross = (int)Math.Round(BaseGross * (OperatingPercent / 100f), MidpointRounding.ToEven);
            GarrisonCost = garrison + city.UnrestPercent / 4;
            ReconstructionCost = (int)Math.Round(city.DamagePercent * factor, MidpointRounding.ToEven);
            NetTax = Math.Max(0, EffectiveGross - GarrisonCost - ReconstructionCost);
        }
    }

    public sealed class OccupationGovernanceSnapshot
    {
        private readonly ReadOnlyCollection<OccupiedCitySnapshot> cities;
        public IList<OccupiedCitySnapshot> Cities { get { return cities; } }
        public OccupationGovernanceSnapshot(IEnumerable<OccupiedCitySnapshot> values)
        {
            if (values == null) throw new ArgumentNullException("values");
            List<OccupiedCitySnapshot> copy = new List<OccupiedCitySnapshot>();
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (OccupiedCitySnapshot city in values)
            {
                if (city == null) throw new ArgumentException("Null city", "values");
                if (!ids.Add(city.CityId)) throw new ArgumentException("Duplicate city", "values");
                if (copy.Count >= 10000) throw new ArgumentException("Too many cities", "values");
                copy.Add(city);
            }
            copy.Sort(delegate(OccupiedCitySnapshot a, OccupiedCitySnapshot b) { return StringComparer.Ordinal.Compare(a.CityId, b.CityId); });
            cities = copy.AsReadOnly();
        }
    }

    public static class OccupationGovernanceXml
    {
        private static readonly string[] CityAttributes = { "id", "culture", "originalNation", "manager", "policy", "damage", "unrest" };
        private static string Payload(OccupationGovernanceSnapshot snapshot)
        {
            StringBuilder result = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(result, settings))
            {
                writer.WriteStartElement("cities");
                foreach (OccupiedCitySnapshot city in snapshot.Cities)
                {
                    writer.WriteStartElement("city");
                    writer.WriteAttributeString("id", city.CityId);
                    writer.WriteAttributeString("culture", city.OriginalCulture);
                    writer.WriteAttributeString("originalNation", city.OriginalNation);
                    writer.WriteAttributeString("manager", city.ManagingNation);
                    writer.WriteAttributeString("policy", city.Policy.ToString());
                    writer.WriteAttributeString("damage", city.DamagePercent.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("unrest", city.UnrestPercent.ToString(CultureInfo.InvariantCulture));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return result.ToString();
        }
        public static string Digest(OccupationGovernanceSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            byte[] bytes = Encoding.UTF8.GetBytes(Payload(snapshot));
            using (SHA256 hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        public static string Serialize(OccupationGovernanceSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            return "<occupation version=\"1\" sha256=\"" + Digest(snapshot) + "\">" + Payload(snapshot) + "</occupation>";
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.NamespaceURI.Length != 0 || element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes or namespace");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
        }
        private static int Percent(string value)
        {
            int number;
            if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number) || number.ToString(CultureInfo.InvariantCulture) != value)
                throw new FormatException("Invalid integer");
            return number;
        }
        public static OccupationGovernanceSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 5000000) throw new ArgumentException("Invalid XML length", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "occupation" || doc.ChildNodes.Count != 1) throw new FormatException("Invalid document");
            Attributes(root, "version", "sha256");
            if (root.GetAttribute("version") != "1" || root.ChildNodes.Count != 1) throw new FormatException("Invalid envelope");
            XmlElement container = root.FirstChild as XmlElement;
            if (container == null || container.Name != "cities") throw new FormatException("Invalid cities");
            Attributes(container);
            List<OccupiedCitySnapshot> cities = new List<OccupiedCitySnapshot>();
            foreach (XmlNode node in container.ChildNodes)
            {
                XmlElement city = node as XmlElement;
                if (city == null || city.Name != "city" || city.HasChildNodes) throw new FormatException("Invalid city");
                Attributes(city, CityAttributes);
                string policyText = city.GetAttribute("policy");
                OccupationGovernancePolicy policy;
                if (policyText == "LocalAutonomy") policy = OccupationGovernancePolicy.LocalAutonomy;
                else if (policyText == "JointAdmin") policy = OccupationGovernancePolicy.JointAdmin;
                else if (policyText == "DirectRule") policy = OccupationGovernancePolicy.DirectRule;
                else throw new FormatException("Invalid policy");
                cities.Add(new OccupiedCitySnapshot(city.GetAttribute("id"), city.GetAttribute("culture"), city.GetAttribute("originalNation"), city.GetAttribute("manager"), policy, Percent(city.GetAttribute("damage")), Percent(city.GetAttribute("unrest"))));
                if (cities.Count > 10000) throw new FormatException("Too many cities");
            }
            OccupationGovernanceSnapshot snapshot = new OccupationGovernanceSnapshot(cities);
            if (!String.Equals(root.GetAttribute("sha256"), Digest(snapshot), StringComparison.Ordinal)) throw new FormatException("Digest mismatch");
            return snapshot;
        }
    }
}
