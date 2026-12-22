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
    // Percentages are supplied by the caller, not claims about native game rules.
    public sealed class CulturalWorkshopCraftQualityBonusEntry
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public int SynergyPercent { get; private set; }
        public CulturalWorkshopCraftQualityBonusEntry(string id, string culture, int synergyPercent)
        {
            CheckId(id, "id");
            if (culture != "Starmound" && culture != "Irontree" && culture != "Forge" && culture != "Whitecrown" && culture != "Tidering" && culture != "Skymark") throw new ArgumentException("Unsupported culture.", "culture");
            CheckPercent(synergyPercent, "synergyPercent");
            Id = id; Culture = culture; SynergyPercent = synergyPercent;
        }
        internal static void CheckId(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Trim() != value) throw new ArgumentException("Invalid identifier.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        internal static void CheckPercent(int value, string name)
        {
            if (value < 0 || value > 100) throw new ArgumentOutOfRangeException(name);
        }
    }

    public sealed class CulturalWorkshopCraftQualityBonusModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<CulturalWorkshopCraftQualityBonusEntry> workshops;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<CulturalWorkshopCraftQualityBonusEntry> Workshops { get { return workshops; } }
        public string CrafterCulture { get; private set; }
        public string MasterId { get; private set; }
        public string ApprenticeId { get; private set; }
        public int MentorPercent { get; private set; }
        public int BaseMasterworkPercent { get; private set; }
        public int BaseLegendaryPercent { get; private set; }
        public int SynergyPercent { get; private set; }
        public int MasterworkPercent { get; private set; }
        public int LegendaryPercent { get; private set; }

        public CulturalWorkshopCraftQualityBonusModel(IEnumerable<string> dlcs, IEnumerable<CulturalWorkshopCraftQualityBonusEntry> workshops, string crafterCulture, string masterId, string apprenticeId, int mentorPercent, int baseMasterworkPercent, int baseLegendaryPercent)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (workshops == null) throw new ArgumentNullException("workshops");
            CulturalWorkshopCraftQualityBonusEntry.CheckId(masterId, "masterId");
            CulturalWorkshopCraftQualityBonusEntry.CheckId(apprenticeId, "apprenticeId");
            if (masterId == apprenticeId) throw new ArgumentException("Master and apprentice must differ.");
            CulturalWorkshopCraftQualityBonusEntry.CheckPercent(mentorPercent, "mentorPercent");
            CulturalWorkshopCraftQualityBonusEntry.CheckPercent(baseMasterworkPercent, "baseMasterworkPercent");
            CulturalWorkshopCraftQualityBonusEntry.CheckPercent(baseLegendaryPercent, "baseLegendaryPercent");
            if (baseMasterworkPercent + baseLegendaryPercent > 100) throw new ArgumentException("Base probabilities exceed 100 percent.");
            // Reuse culture validation without exposing a separate mutable registry.
            new CulturalWorkshopCraftQualityBonusEntry("validation", crafterCulture, 0);
            List<string> ds = new List<string>(); HashSet<string> seenD = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs)
            {
                if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seenD.Add(d)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                ds.Add(d);
            }
            ds.Sort(StringComparer.Ordinal);
            List<CulturalWorkshopCraftQualityBonusEntry> ws = new List<CulturalWorkshopCraftQualityBonusEntry>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal); HashSet<string> cultures = new HashSet<string>(StringComparer.Ordinal);
            int synergy = 0;
            foreach (CulturalWorkshopCraftQualityBonusEntry w in workshops)
            {
                if (w == null) throw new ArgumentException("Null workshop.", "workshops");
                if (!ids.Add(w.Id) || !cultures.Add(w.Culture)) throw new ArgumentException("Duplicate workshop or culture.", "workshops");
                ws.Add(w);
                if (w.Culture == crafterCulture) synergy = w.SynergyPercent;
            }
            ws.Sort(delegate(CulturalWorkshopCraftQualityBonusEntry a, CulturalWorkshopCraftQualityBonusEntry b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            this.dlcs = ds.AsReadOnly(); this.workshops = ws.AsReadOnly();
            CrafterCulture = crafterCulture; MasterId = masterId; ApprenticeId = apprenticeId; MentorPercent = mentorPercent;
            BaseMasterworkPercent = baseMasterworkPercent; BaseLegendaryPercent = baseLegendaryPercent; SynergyPercent = synergy;
            // Legendary has priority; bonuses apply to masterwork and are capped by remaining probability.
            LegendaryPercent = baseLegendaryPercent;
            MasterworkPercent = Math.Min(100 - LegendaryPercent, baseMasterworkPercent + synergy + mentorPercent);
        }
        private static string N(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("workshopQuality"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("culture", CrafterCulture); w.WriteAttributeString("master", MasterId); w.WriteAttributeString("apprentice", ApprenticeId);
                w.WriteAttributeString("mentor", N(MentorPercent)); w.WriteAttributeString("masterwork", N(BaseMasterworkPercent)); w.WriteAttributeString("legendary", N(BaseLegendaryPercent));
                w.WriteStartElement("dlcs"); foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("workshops"); foreach (CulturalWorkshopCraftQualityBonusEntry e in workshops) { w.WriteStartElement("workshop"); w.WriteAttributeString("id", e.Id); w.WriteAttributeString("culture", e.Culture); w.WriteAttributeString("synergy", N(e.SynergyPercent)); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder();
                foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        private static int Number(XmlElement e, string name) { return Int32.Parse(e.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture); }
        public static CulturalWorkshopCraftQualityBonusModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, s)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            XmlElement p = root.SelectSingleNode("workshopQuality") as XmlElement;
            if (p == null || p.GetAttribute("version") != "1") throw new FormatException("Invalid payload.");
            XmlElement d = p.SelectSingleNode("dlcs") as XmlElement; XmlElement ws = p.SelectSingleNode("workshops") as XmlElement;
            if (d == null || ws == null) throw new FormatException("Missing collection.");
            List<string> ds = new List<string>();
            foreach (XmlNode node in d.ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.Name != "dlc") throw new FormatException("Invalid DLC node."); ds.Add(e.GetAttribute("name")); }
            List<CulturalWorkshopCraftQualityBonusEntry> entries = new List<CulturalWorkshopCraftQualityBonusEntry>();
            foreach (XmlNode node in ws.ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.Name != "workshop") throw new FormatException("Invalid workshop node."); entries.Add(new CulturalWorkshopCraftQualityBonusEntry(e.GetAttribute("id"), e.GetAttribute("culture"), Number(e, "synergy"))); }
            CulturalWorkshopCraftQualityBonusModel result = new CulturalWorkshopCraftQualityBonusModel(ds, entries, p.GetAttribute("culture"), p.GetAttribute("master"), p.GetAttribute("apprentice"), Number(p, "mentor"), Number(p, "masterwork"), Number(p, "legendary"));
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt snapshot.");
            return result;
        }
    }
}
