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
    // Estimates supplied by the caller; this is not RimWorld's combat formula.
    public sealed class EquipmentTierProfile
    {
        public string Culture { get; private set; }
        public int WeaponTier { get; private set; }
        public int ArmorTier { get; private set; }
        public decimal Damage { get; private set; }
        public decimal Penetration { get; private set; }
        public decimal Armor { get; private set; }
        public decimal SwarmMultiplier { get; private set; }
        public EquipmentTierProfile(string culture, int weaponTier, int armorTier, decimal damage, decimal penetration, decimal armor, decimal swarmMultiplier)
        {
            if (culture == null) throw new ArgumentNullException("culture");
            if (culture != "Starmound" && culture != "Irontree" && culture != "Forge" && culture != "Whitecrown" && culture != "Tidering" && culture != "Skymark") throw new ArgumentException("Unknown culture.", "culture");
            if (weaponTier < 1 || weaponTier > 5) throw new ArgumentOutOfRangeException("weaponTier");
            if (armorTier < 1 || armorTier > 5) throw new ArgumentOutOfRangeException("armorTier");
            if (damage <= 0 || damage > 10000) throw new ArgumentOutOfRangeException("damage");
            if (penetration < 0 || penetration > 1) throw new ArgumentOutOfRangeException("penetration");
            if (armor < 0 || armor > 1) throw new ArgumentOutOfRangeException("armor");
            if (swarmMultiplier < 1 || swarmMultiplier > 10) throw new ArgumentOutOfRangeException("swarmMultiplier");
            Culture = culture; WeaponTier = weaponTier; ArmorTier = armorTier; Damage = damage;
            Penetration = penetration; Armor = armor; SwarmMultiplier = swarmMultiplier;
        }
    }

    public sealed class EquipmentTierAndArmorPenetrationModel
    {
        private readonly ReadOnlyCollection<EquipmentTierProfile> profiles;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<EquipmentTierProfile> Profiles { get { return profiles; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public string Digest { get { return Hash(WriteXml(false)); } }
        public EquipmentTierAndArmorPenetrationModel(IEnumerable<EquipmentTierProfile> profiles, IEnumerable<string> dlcs)
        {
            if (profiles == null) throw new ArgumentNullException("profiles");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<EquipmentTierProfile> p = new List<EquipmentTierProfile>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (EquipmentTierProfile item in profiles)
            {
                if (item == null || !seen.Add(item.Culture)) throw new ArgumentException("Null or duplicate culture.", "profiles");
                p.Add(item);
            }
            if (p.Count != 6) throw new ArgumentException("Six cultures are required.", "profiles");
            p.Sort(delegate(EquipmentTierProfile a, EquipmentTierProfile b) { return StringComparer.Ordinal.Compare(a.Culture, b.Culture); });
            List<string> d = new List<string>(); seen.Clear();
            foreach (string item in dlcs)
            {
                if (item != "Royalty" && item != "Ideology" && item != "Biotech" && item != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(item)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                d.Add(item);
            }
            d.Sort(StringComparer.Ordinal); this.profiles = p.AsReadOnly(); this.dlcs = d.AsReadOnly();
        }
        // Linear estimate: remaining armor is clamped at zero; multiplier applies only to the swarm.
        public decimal EstimateDamage(string attackerCulture, string defenderCulture, bool reductionSwarm)
        {
            EquipmentTierProfile attacker = Find(attackerCulture), defender = Find(defenderCulture);
            decimal remaining = Math.Max(0m, defender.Armor - attacker.Penetration);
            return attacker.Damage * (1m - remaining) * (reductionSwarm ? attacker.SwarmMultiplier : 1m);
        }
        private EquipmentTierProfile Find(string culture)
        {
            if (culture == null) throw new ArgumentNullException("culture");
            foreach (EquipmentTierProfile p in profiles) if (p.Culture == culture) return p;
            throw new ArgumentException("Unknown culture.", "culture");
        }
        private static string Number(decimal value) { return value.ToString("0.############################", CultureInfo.InvariantCulture); }
        private static string Hash(string text)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
                StringBuilder result = new StringBuilder();
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string ToXml() { return WriteXml(true); }
        private string WriteXml(bool includeDigest)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("EquipmentTierBalance");
                if (includeDigest) w.WriteAttributeString("digest", Digest);
                foreach (string d in dlcs) { w.WriteStartElement("Dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (EquipmentTierProfile p in profiles)
                {
                    w.WriteStartElement("Culture"); w.WriteAttributeString("name", p.Culture);
                    w.WriteAttributeString("weaponTier", p.WeaponTier.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("armorTier", p.ArmorTier.ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("damage", Number(p.Damage)); w.WriteAttributeString("penetration", Number(p.Penetration));
                    w.WriteAttributeString("armor", Number(p.Armor)); w.WriteAttributeString("swarmMultiplier", Number(p.SwarmMultiplier)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        // Only the canonical representation is accepted; this also rejects unknown fields and duplicates.
        public static EquipmentTierAndArmorPenetrationModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "EquipmentTierBalance") throw new FormatException("Invalid root.");
            List<EquipmentTierProfile> p = new List<EquipmentTierProfile>(); List<string> d = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null) throw new FormatException("Invalid node.");
                if (e.Name == "Dlc") d.Add(e.GetAttribute("name"));
                else if (e.Name == "Culture") p.Add(new EquipmentTierProfile(e.GetAttribute("name"),
                    int.Parse(e.GetAttribute("weaponTier"), CultureInfo.InvariantCulture), int.Parse(e.GetAttribute("armorTier"), CultureInfo.InvariantCulture),
                    decimal.Parse(e.GetAttribute("damage"), NumberStyles.Number, CultureInfo.InvariantCulture), decimal.Parse(e.GetAttribute("penetration"), NumberStyles.Number, CultureInfo.InvariantCulture),
                    decimal.Parse(e.GetAttribute("armor"), NumberStyles.Number, CultureInfo.InvariantCulture), decimal.Parse(e.GetAttribute("swarmMultiplier"), NumberStyles.Number, CultureInfo.InvariantCulture)));
                else throw new FormatException("Unknown element.");
            }
            EquipmentTierAndArmorPenetrationModel model = new EquipmentTierAndArmorPenetrationModel(p, d);
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return model;
        }
    }
}
