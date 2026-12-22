using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    // Quantities are caller-defined consistent units; cover is a fraction from zero to one.
    public sealed class DefenseTurret
    {
        public string Id { get; private set; }
        public string ZoneId { get; private set; }
        public decimal AmmoAvailable { get; private set; }
        public decimal AmmoRequired { get; private set; }
        public decimal PowerAvailable { get; private set; }
        public decimal PowerRequired { get; private set; }
        public decimal Cover { get; private set; }
        public decimal AmmoReadiness { get { return Math.Min(1m, AmmoAvailable / AmmoRequired); } }
        public decimal PowerReadiness { get { return Math.Min(1m, PowerAvailable / PowerRequired); } }
        public decimal Readiness { get { return Math.Min(AmmoReadiness, PowerReadiness); } }
        public DefenseTurret(string id, string zoneId, decimal ammoAvailable, decimal ammoRequired, decimal powerAvailable, decimal powerRequired, decimal cover)
        {
            ColonyDefenseTurretAndKillboxAmmoModel.CheckId(id, "id");
            ColonyDefenseTurretAndKillboxAmmoModel.CheckId(zoneId, "zoneId");
            if (ammoAvailable < 0m || ammoAvailable > 1000000000m) throw new ArgumentOutOfRangeException("ammoAvailable");
            if (ammoRequired <= 0m || ammoRequired > 1000000000m) throw new ArgumentOutOfRangeException("ammoRequired");
            if (powerAvailable < 0m || powerAvailable > 1000000000m) throw new ArgumentOutOfRangeException("powerAvailable");
            if (powerRequired <= 0m || powerRequired > 1000000000m) throw new ArgumentOutOfRangeException("powerRequired");
            if (cover < 0m || cover > 1m) throw new ArgumentOutOfRangeException("cover");
            Id = id; ZoneId = zoneId; AmmoAvailable = ammoAvailable; AmmoRequired = ammoRequired;
            PowerAvailable = powerAvailable; PowerRequired = powerRequired; Cover = cover;
        }
    }

    public sealed class ColonyDefenseTurretAndKillboxAmmoModel
    {
        private readonly ReadOnlyCollection<DefenseTurret> turrets;
        private readonly ReadOnlyCollection<string> zones;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<DefenseTurret> Turrets { get { return turrets; } }
        public ReadOnlyCollection<string> Zones { get { return zones; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public decimal AmmoReadiness { get; private set; }
        public decimal PowerReadiness { get; private set; }
        public decimal BreakthroughCoverage { get; private set; }
        internal static void CheckId(string value, string name)
        {
            if (String.IsNullOrEmpty(value) || value.Trim() != value || value.Length > 128) throw new ArgumentException("Invalid identifier.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        public ColonyDefenseTurretAndKillboxAmmoModel(IEnumerable<string> zones, IEnumerable<DefenseTurret> turrets, IEnumerable<string> dlcs)
        {
            if (zones == null) throw new ArgumentNullException("zones");
            if (turrets == null) throw new ArgumentNullException("turrets");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<string> zs = new List<string>();
            HashSet<string> zoneSet = new HashSet<string>(StringComparer.Ordinal);
            foreach (string z in zones) { CheckId(z, "zones"); if (!zoneSet.Add(z) || zs.Count >= 10000) throw new ArgumentException("Duplicate or excessive zones.", "zones"); zs.Add(z); }
            if (zs.Count == 0) throw new ArgumentException("At least one zone is required.", "zones");
            zs.Sort(StringComparer.Ordinal);
            List<DefenseTurret> ts = new List<DefenseTurret>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (DefenseTurret t in turrets) { if (t == null || !ids.Add(t.Id) || !zoneSet.Contains(t.ZoneId) || ts.Count >= 10000) throw new ArgumentException("Invalid turret.", "turrets"); ts.Add(t); }
            if (ts.Count == 0) throw new ArgumentException("At least one turret is required.", "turrets");
            ts.Sort(delegate(DefenseTurret a, DefenseTurret b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> ds = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs) { if ((d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") || !seen.Add(d)) throw new ArgumentException("Invalid DLC.", "dlcs"); ds.Add(d); }
            ds.Sort(StringComparer.Ordinal);
            decimal ammo = 0m, power = 0m, coverage = 0m;
            Dictionary<string, decimal> zoneCoverage = new Dictionary<string, decimal>(StringComparer.Ordinal);
            foreach (string z in zs) zoneCoverage.Add(z, 0m);
            foreach (DefenseTurret t in ts) { ammo += t.AmmoReadiness; power += t.PowerReadiness; zoneCoverage[t.ZoneId] = Math.Min(1m, zoneCoverage[t.ZoneId] + t.Cover * t.Readiness); }
            foreach (string z in zs) coverage += zoneCoverage[z];
            AmmoReadiness = ammo / ts.Count; PowerReadiness = power / ts.Count; BreakthroughCoverage = coverage / zs.Count;
            this.zones = zs.AsReadOnly(); this.turrets = ts.AsReadOnly(); this.dlcs = ds.AsReadOnly();
        }
        private static string Number(decimal value) { return value.ToString("G29", CultureInfo.InvariantCulture); }
        public string ToXml()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("defense"); w.WriteAttributeString("version", "1");
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("id", d); w.WriteEndElement(); }
                foreach (string z in zones) { w.WriteStartElement("zone"); w.WriteAttributeString("id", z); w.WriteEndElement(); }
                foreach (DefenseTurret t in turrets)
                {
                    w.WriteStartElement("turret"); w.WriteAttributeString("id", t.Id); w.WriteAttributeString("zone", t.ZoneId);
                    w.WriteAttributeString("ammoAvailable", Number(t.AmmoAvailable)); w.WriteAttributeString("ammoRequired", Number(t.AmmoRequired));
                    w.WriteAttributeString("powerAvailable", Number(t.PowerAvailable)); w.WriteAttributeString("powerRequired", Number(t.PowerRequired));
                    w.WriteAttributeString("cover", Number(t.Cover)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Sha256Digest()
        {
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(ToXml())); StringBuilder b = new StringBuilder(64); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public bool VerifyDigest(string digest)
        {
            if (digest == null || digest.Length != 64) return false;
            string expected = Sha256Digest(); int difference = 0;
            for (int i = 0; i < 64; i++) difference |= expected[i] ^ digest[i];
            return difference == 0;
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length || element.HasChildNodes) throw new FormatException("Invalid XML element.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing XML attribute.");
        }
        private static decimal DecimalAttribute(XmlElement element, string name)
        {
            decimal value;
            if (!decimal.TryParse(element.GetAttribute(name), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid decimal.");
            return value;
        }
        public static ColonyDefenseTurretAndKillboxAmmoModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "defense" || root.Attributes.Count != 1 || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            List<string> zs = new List<string>(); List<string> ds = new List<string>(); List<DefenseTurret> ts = new List<DefenseTurret>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Invalid XML node.");
                if (e.Name == "dlc") { Attributes(e, "id"); ds.Add(e.GetAttribute("id")); }
                else if (e.Name == "zone") { Attributes(e, "id"); zs.Add(e.GetAttribute("id")); }
                else if (e.Name == "turret") { Attributes(e, "id", "zone", "ammoAvailable", "ammoRequired", "powerAvailable", "powerRequired", "cover"); ts.Add(new DefenseTurret(e.GetAttribute("id"), e.GetAttribute("zone"), DecimalAttribute(e, "ammoAvailable"), DecimalAttribute(e, "ammoRequired"), DecimalAttribute(e, "powerAvailable"), DecimalAttribute(e, "powerRequired"), DecimalAttribute(e, "cover"))); }
                else throw new FormatException("Unknown XML element.");
            }
            return new ColonyDefenseTurretAndKillboxAmmoModel(zs, ts, ds);
        }
    }
}
