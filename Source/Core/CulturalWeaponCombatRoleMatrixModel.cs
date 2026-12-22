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
    public enum CulturalWeaponKind { Melee, Ranged }

    // Values are caller-supplied estimates, not extracted game statistics. Penetration
    // and suppression are fractions in [0,1]; melee reach is represented by zero.
    public sealed class CulturalWeaponCombatProfile
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public CulturalWeaponKind Kind { get; private set; }
        public string Role { get; private set; }
        public decimal Dps { get; private set; }
        public decimal Range { get; private set; }
        public decimal Penetration { get; private set; }
        public decimal Suppression { get; private set; }

        public CulturalWeaponCombatProfile(string id, decimal dps, decimal range, decimal penetration, decimal suppression)
        {
            if (id == null) throw new ArgumentNullException("id");
            int index = CulturalWeaponCombatRoleMatrixModel.CatalogueIndex(id);
            if (index < 0) throw new ArgumentException("Unknown weapon ID.", "id");
            if (dps <= 0 || dps > 10000) throw new ArgumentOutOfRangeException("dps");
            if (range < 0 || range > 10000 || (index % 2 == 0 && range != 0) || (index % 2 == 1 && range == 0)) throw new ArgumentOutOfRangeException("range");
            if (penetration < 0 || penetration > 1) throw new ArgumentOutOfRangeException("penetration");
            if (suppression < 0 || suppression > 1) throw new ArgumentOutOfRangeException("suppression");
            Id = id; Culture = CulturalWeaponCombatRoleMatrixModel.CatalogueValue(index, 1);
            Kind = index % 2 == 0 ? CulturalWeaponKind.Melee : CulturalWeaponKind.Ranged;
            Role = CulturalWeaponCombatRoleMatrixModel.CatalogueValue(index, 2);
            Dps = dps; Range = range; Penetration = penetration; Suppression = suppression;
        }
    }

    // A comparison uses only weapons of the same kind; dominance is a mathematical
    // observation, not a claim that one weapon is always better in actual combat.
    public sealed class CulturalWeaponCombatComparison
    {
        public CulturalWeaponCombatProfile Weapon { get; private set; }
        public decimal PeerMeanDps { get; private set; }
        public decimal PeerMeanRange { get; private set; }
        public decimal PeerMeanPenetration { get; private set; }
        public decimal PeerMeanSuppression { get; private set; }
        public ReadOnlyCollection<string> DominatedBy { get; private set; }
        internal CulturalWeaponCombatComparison(CulturalWeaponCombatProfile weapon, decimal dps, decimal range, decimal penetration, decimal suppression, List<string> dominatedBy)
        {
            Weapon = weapon; PeerMeanDps = dps; PeerMeanRange = range;
            PeerMeanPenetration = penetration; PeerMeanSuppression = suppression;
            DominatedBy = dominatedBy.AsReadOnly();
        }
    }

    public sealed class CulturalWeaponCombatRoleMatrixModel
    {
        // IDs and culture associations mirror the existing cultural arsenal catalogue.
        private static readonly string[,] Catalogue = {
            { "INH_Wep_StarmoundHammer", "Starmound", "Hammer" },
            { "INH_Wep_StarmoundEchoGun", "Starmound", "EchoGun" },
            { "INH_Wep_IrontreeSpear", "Irontree", "Spear" },
            { "INH_Wep_IrontreeBlowgun", "Irontree", "Blowgun" },
            { "INH_Wep_ForgeMaul", "Forge", "Maul" },
            { "INH_Wep_ForgeShotgun", "Forge", "Shotgun" },
            { "INH_Wep_WhitecrownSpear", "Whitecrown", "Spear" },
            { "INH_Wep_WhitecrownBow", "Whitecrown", "Longbow" },
            { "INH_Wep_TideringHarpoon", "Tidering", "Harpoon" },
            { "INH_Wep_TideringWaterJet", "Tidering", "WaterJet" },
            { "INH_Wep_SkymarkSword", "Skymark", "Sword" },
            { "INH_Wep_SkymarkRifle", "Skymark", "Sniper" }
        };
        private readonly ReadOnlyCollection<CulturalWeaponCombatProfile> weapons;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<CulturalWeaponCombatProfile> Weapons { get { return weapons; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public string Digest { get { return Hash(WriteXml(false)); } }
        internal static int CatalogueIndex(string id)
        { for (int i = 0; i < 12; i++) if (id == Catalogue[i, 0]) return i; return -1; }
        internal static string CatalogueValue(int index, int column) { return Catalogue[index, column]; }

        public CulturalWeaponCombatRoleMatrixModel(IEnumerable<CulturalWeaponCombatProfile> weapons, IEnumerable<string> dlcs)
        {
            if (weapons == null) throw new ArgumentNullException("weapons");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<CulturalWeaponCombatProfile> list = new List<CulturalWeaponCombatProfile>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (CulturalWeaponCombatProfile weapon in weapons)
            {
                if (weapon == null || !ids.Add(weapon.Id)) throw new ArgumentException("Null or duplicate weapon.", "weapons");
                list.Add(weapon);
                if (list.Count > 12) throw new ArgumentException("Too many weapons.", "weapons");
            }
            if (list.Count != 12) throw new ArgumentException("All twelve catalogue weapons are required.", "weapons");
            list.Sort(delegate(CulturalWeaponCombatProfile a, CulturalWeaponCombatProfile b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> names = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string name in dlcs)
            {
                if (name == null) throw new ArgumentNullException("dlcs");
                if ((name != "Royalty" && name != "Ideology" && name != "Biotech" && name != "Odyssey") || !seen.Add(name)) throw new ArgumentException("Unsupported or duplicate DLC.", "dlcs");
                names.Add(name);
            }
            names.Sort(StringComparer.Ordinal); this.weapons = list.AsReadOnly(); this.dlcs = names.AsReadOnly();
        }

        public ReadOnlyCollection<CulturalWeaponCombatComparison> Compare()
        {
            List<CulturalWeaponCombatComparison> result = new List<CulturalWeaponCombatComparison>();
            foreach (CulturalWeaponCombatProfile item in weapons)
            {
                decimal dps = 0, range = 0, penetration = 0, suppression = 0;
                int count = 0; List<string> dominated = new List<string>();
                foreach (CulturalWeaponCombatProfile peer in weapons)
                {
                    if (peer.Kind != item.Kind || peer.Id == item.Id) continue;
                    count++; dps += peer.Dps; range += peer.Range; penetration += peer.Penetration; suppression += peer.Suppression;
                    if (peer.Dps >= item.Dps && peer.Range >= item.Range && peer.Penetration >= item.Penetration && peer.Suppression >= item.Suppression &&
                        (peer.Dps > item.Dps || peer.Range > item.Range || peer.Penetration > item.Penetration || peer.Suppression > item.Suppression)) dominated.Add(peer.Id);
                }
                result.Add(new CulturalWeaponCombatComparison(item, dps / count, range / count, penetration / count, suppression / count, dominated));
            }
            return result.AsReadOnly();
        }

        private static string Number(decimal value) { return value.ToString("0.############################", CultureInfo.InvariantCulture); }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(value)); StringBuilder s = new StringBuilder(64);
                foreach (byte b in hash) s.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return s.ToString();
            }
        }
        public string ToXml() { return WriteXml(true); }
        private string WriteXml(bool includeDigest)
        {
            StringBuilder text = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("culturalWeaponCombatRoles"); writer.WriteAttributeString("version", "1");
                if (includeDigest) writer.WriteAttributeString("sha256", Digest);
                foreach (string dlc in dlcs) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                foreach (CulturalWeaponCombatProfile item in weapons)
                {
                    writer.WriteStartElement("weapon"); writer.WriteAttributeString("id", item.Id);
                    writer.WriteAttributeString("dps", Number(item.Dps)); writer.WriteAttributeString("range", Number(item.Range));
                    writer.WriteAttributeString("penetration", Number(item.Penetration)); writer.WriteAttributeString("suppression", Number(item.Suppression)); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
        }
        private static decimal ReadNumber(XmlElement element, string name)
        {
            decimal value; string text = element.GetAttribute(name);
            if (!Decimal.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value) || Number(value) != text) throw new FormatException("Invalid number: " + name);
            return value;
        }
        public static CulturalWeaponCombatRoleMatrixModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 100000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 100000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader text = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(text, settings)) doc.Load(reader);
            if (doc.ChildNodes.Count != 1 || doc.DocumentElement == null || doc.DocumentElement.Name != "culturalWeaponCombatRoles") throw new FormatException("Invalid root.");
            XmlElement root = doc.DocumentElement; Attributes(root, "version", "sha256");
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            string digest = root.GetAttribute("sha256");
            List<CulturalWeaponCombatProfile> items = new List<CulturalWeaponCombatProfile>(); List<string> dlcs = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.HasChildNodes) throw new FormatException("Invalid child.");
                if (element.Name == "dlc") { Attributes(element, "name"); dlcs.Add(element.GetAttribute("name")); if (dlcs.Count > 4) throw new FormatException("Too many DLCs."); }
                else if (element.Name == "weapon")
                {
                    Attributes(element, "id", "dps", "range", "penetration", "suppression");
                    items.Add(new CulturalWeaponCombatProfile(element.GetAttribute("id"), ReadNumber(element, "dps"), ReadNumber(element, "range"), ReadNumber(element, "penetration"), ReadNumber(element, "suppression")));
                    if (items.Count > 12) throw new FormatException("Too many weapons.");
                }
                else throw new FormatException("Unexpected element.");
            }
            CulturalWeaponCombatRoleMatrixModel result = new CulturalWeaponCombatRoleMatrixModel(items, dlcs);
            if (!String.Equals(digest, result.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
