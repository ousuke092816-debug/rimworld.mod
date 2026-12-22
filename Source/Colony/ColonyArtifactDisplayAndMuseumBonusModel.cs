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
    public sealed class ColonyArtifactDisplayEntry
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public int Beauty { get; private set; }
        public int Prestige { get; private set; }

        public ColonyArtifactDisplayEntry(string id, string culture, int beauty, int prestige)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length == 0 || id.Trim() != id) throw new ArgumentException("Invalid identifier.", "id");
            XmlConvert.VerifyXmlChars(id);
            if (culture != "Starmound" && culture != "Irontree" && culture != "Forge" && culture != "Whitecrown" && culture != "Tidering" && culture != "Skymark") throw new ArgumentException("Unsupported culture.", "culture");
            CheckRange(beauty, "beauty");
            CheckRange(prestige, "prestige");
            Id = id; Culture = culture; Beauty = beauty; Prestige = prestige;
        }

        internal static void CheckRange(int value, string name)
        {
            if (value < 0 || value > 1000000) throw new ArgumentOutOfRangeException(name);
        }
    }

    // All scores and the per-culture bonus are caller-supplied model parameters.
    public sealed class ColonyArtifactDisplayAndMuseumBonusModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<ColonyArtifactDisplayEntry> artifacts;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<ColonyArtifactDisplayEntry> Artifacts { get { return artifacts; } }
        public int BaseBeauty { get; private set; }
        public int PrestigeCap { get; private set; }
        public int BonusPerCulture { get; private set; }
        public int CollectionBonusCap { get; private set; }
        public int TotalBeauty { get; private set; }
        public int TotalPrestige { get; private set; }
        public int CultureCount { get; private set; }
        public int CollectionBonus { get; private set; }

        public ColonyArtifactDisplayAndMuseumBonusModel(IEnumerable<string> dlcs, IEnumerable<ColonyArtifactDisplayEntry> artifacts, int baseBeauty, int prestigeCap, int bonusPerCulture, int collectionBonusCap)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (artifacts == null) throw new ArgumentNullException("artifacts");
            ColonyArtifactDisplayEntry.CheckRange(baseBeauty, "baseBeauty");
            ColonyArtifactDisplayEntry.CheckRange(prestigeCap, "prestigeCap");
            ColonyArtifactDisplayEntry.CheckRange(bonusPerCulture, "bonusPerCulture");
            ColonyArtifactDisplayEntry.CheckRange(collectionBonusCap, "collectionBonusCap");
            List<string> ds = new List<string>();
            HashSet<string> seenD = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs)
            {
                if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seenD.Add(d)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                ds.Add(d);
            }
            ds.Sort(StringComparer.Ordinal);
            List<ColonyArtifactDisplayEntry> entries = new List<ColonyArtifactDisplayEntry>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> cultures = new HashSet<string>(StringComparer.Ordinal);
            int beauty = baseBeauty; int prestige = 0;
            foreach (ColonyArtifactDisplayEntry entry in artifacts)
            {
                if (entry == null) throw new ArgumentException("Null artifact.", "artifacts");
                if (!ids.Add(entry.Id)) throw new ArgumentException("Duplicate artifact.", "artifacts");
                if (entries.Count == 18) throw new ArgumentException("Too many artifacts.", "artifacts");
                entries.Add(entry); cultures.Add(entry.Culture);
                beauty += entry.Beauty; prestige += entry.Prestige;
            }
            entries.Sort(delegate(ColonyArtifactDisplayEntry a, ColonyArtifactDisplayEntry b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            this.dlcs = ds.AsReadOnly(); this.artifacts = entries.AsReadOnly();
            BaseBeauty = baseBeauty; PrestigeCap = prestigeCap; BonusPerCulture = bonusPerCulture; CollectionBonusCap = collectionBonusCap;
            TotalBeauty = beauty; TotalPrestige = Math.Min(prestige, prestigeCap);
            CultureCount = cultures.Count; CollectionBonus = Math.Min(collectionBonusCap, cultures.Count * bonusPerCulture);
        }

        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("museum"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("baseBeauty", Number(BaseBeauty)); w.WriteAttributeString("prestigeCap", Number(PrestigeCap));
                w.WriteAttributeString("bonusPerCulture", Number(BonusPerCulture)); w.WriteAttributeString("collectionBonusCap", Number(CollectionBonusCap));
                w.WriteStartElement("dlcs");
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("artifacts");
                foreach (ColonyArtifactDisplayEntry e in artifacts)
                {
                    w.WriteStartElement("artifact"); w.WriteAttributeString("id", e.Id); w.WriteAttributeString("culture", e.Culture);
                    w.WriteAttributeString("beauty", Number(e.Beauty)); w.WriteAttributeString("prestige", Number(e.Prestige)); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder();
                foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        private static int ReadNumber(XmlElement element, string name) { return Int32.Parse(element.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture); }
        public static ColonyArtifactDisplayAndMuseumBonusModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            XmlElement p = root.SelectSingleNode("museum") as XmlElement;
            if (p == null || p.GetAttribute("version") != "1") throw new FormatException("Invalid payload.");
            XmlElement d = p.SelectSingleNode("dlcs") as XmlElement; XmlElement a = p.SelectSingleNode("artifacts") as XmlElement;
            if (d == null || a == null) throw new FormatException("Missing collection.");
            List<string> ds = new List<string>();
            foreach (XmlNode node in d.ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.Name != "dlc") throw new FormatException("Invalid DLC node."); ds.Add(e.GetAttribute("name")); }
            List<ColonyArtifactDisplayEntry> entries = new List<ColonyArtifactDisplayEntry>();
            foreach (XmlNode node in a.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "artifact") throw new FormatException("Invalid artifact node.");
                entries.Add(new ColonyArtifactDisplayEntry(e.GetAttribute("id"), e.GetAttribute("culture"), ReadNumber(e, "beauty"), ReadNumber(e, "prestige")));
            }
            ColonyArtifactDisplayAndMuseumBonusModel result = new ColonyArtifactDisplayAndMuseumBonusModel(ds, entries, ReadNumber(p, "baseBeauty"), ReadNumber(p, "prestigeCap"), ReadNumber(p, "bonusPerCulture"), ReadNumber(p, "collectionBonusCap"));
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt snapshot.");
            return result;
        }
    }
}
