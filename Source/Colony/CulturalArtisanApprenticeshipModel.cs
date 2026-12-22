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
    // Values are integer skill points; transfer is capped by the master's skill.
    public sealed class CulturalArtisanApprenticeshipEntry
    {
        public string Culture { get; private set; }
        public string MasterId { get; private set; }
        public string ApprenticeId { get; private set; }
        public int MasterSkill { get; private set; }
        public int ApprenticeSkill { get; private set; }
        public int Training { get; private set; }
        public int UnlockSkill { get; private set; }
        public int BonusPercent { get; private set; }
        public int TransferredSkill { get { return Math.Min(Training, Math.Max(0, MasterSkill - ApprenticeSkill)); } }
        public int ResultSkill { get { return ApprenticeSkill + TransferredSkill; } }
        public bool BonusUnlocked { get { return ResultSkill >= UnlockSkill; } }
        public int EffectiveBonusPercent { get { return BonusUnlocked ? BonusPercent : 0; } }

        public CulturalArtisanApprenticeshipEntry(string culture, string masterId, string apprenticeId, int masterSkill, int apprenticeSkill, int training, int unlockSkill, int bonusPercent)
        {
            if (culture != "Starmound" && culture != "Irontree" && culture != "Forge" && culture != "Whitecrown" && culture != "Tidering" && culture != "Skymark") throw new ArgumentException("Unknown culture.", "culture");
            CheckId(masterId, "masterId"); CheckId(apprenticeId, "apprenticeId");
            if (masterId == apprenticeId) throw new ArgumentException("Master and apprentice must differ.");
            CheckRange(masterSkill, 0, 100, "masterSkill"); CheckRange(apprenticeSkill, 0, 100, "apprenticeSkill");
            CheckRange(training, 0, 100, "training"); CheckRange(unlockSkill, 1, 100, "unlockSkill"); CheckRange(bonusPercent, 0, 100, "bonusPercent");
            Culture = culture; MasterId = masterId; ApprenticeId = apprenticeId; MasterSkill = masterSkill; ApprenticeSkill = apprenticeSkill; Training = training; UnlockSkill = unlockSkill; BonusPercent = bonusPercent;
        }
        private static void CheckId(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Trim() != value) throw new ArgumentException("Invalid identifier.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        private static void CheckRange(int value, int min, int max, string name)
        {
            if (value < min || value > max) throw new ArgumentOutOfRangeException(name);
        }
    }

    public sealed class CulturalArtisanApprenticeshipModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<CulturalArtisanApprenticeshipEntry> entries;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<CulturalArtisanApprenticeshipEntry> Entries { get { return entries; } }

        public CulturalArtisanApprenticeshipModel(IEnumerable<string> dlcs, IEnumerable<CulturalArtisanApprenticeshipEntry> entries)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (entries == null) throw new ArgumentNullException("entries");
            List<string> d = new List<string>(); HashSet<string> seenD = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in dlcs)
            {
                if (value != "Royalty" && value != "Ideology" && value != "Biotech" && value != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seenD.Add(value)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                d.Add(value);
            }
            d.Sort(StringComparer.Ordinal);
            List<CulturalArtisanApprenticeshipEntry> e = new List<CulturalArtisanApprenticeshipEntry>();
            HashSet<string> apprentices = new HashSet<string>(StringComparer.Ordinal);
            foreach (CulturalArtisanApprenticeshipEntry value in entries)
            {
                if (value == null) throw new ArgumentException("Null entry.", "entries");
                if (!apprentices.Add(value.ApprenticeId)) throw new ArgumentException("Duplicate apprentice.", "entries");
                e.Add(value);
            }
            e.Sort(delegate(CulturalArtisanApprenticeshipEntry a, CulturalArtisanApprenticeshipEntry b) { return StringComparer.Ordinal.Compare(a.ApprenticeId, b.ApprenticeId); });
            this.dlcs = d.AsReadOnly(); this.entries = e.AsReadOnly();
        }
        private static string Num(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("apprenticeship"); w.WriteAttributeString("version", "1");
                w.WriteStartElement("dlcs"); foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("entries"); foreach (CulturalArtisanApprenticeshipEntry e in entries)
                {
                    w.WriteStartElement("entry"); w.WriteAttributeString("culture", e.Culture); w.WriteAttributeString("master", e.MasterId); w.WriteAttributeString("apprentice", e.ApprenticeId);
                    w.WriteAttributeString("masterSkill", Num(e.MasterSkill)); w.WriteAttributeString("apprenticeSkill", Num(e.ApprenticeSkill)); w.WriteAttributeString("training", Num(e.Training)); w.WriteAttributeString("unlockSkill", Num(e.UnlockSkill)); w.WriteAttributeString("bonusPercent", Num(e.BonusPercent)); w.WriteEndElement();
                } w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder();
                foreach (byte v in hash) b.Append(v.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml() { return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }
        private static int IntAttr(XmlElement e, string name) { return Int32.Parse(e.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture); }
        public static CulturalArtisanApprenticeshipModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            XmlElement payload = root.SelectSingleNode("apprenticeship") as XmlElement;
            if (payload == null || payload.GetAttribute("version") != "1") throw new FormatException("Invalid version.");
            XmlElement d = payload.SelectSingleNode("dlcs") as XmlElement; XmlElement items = payload.SelectSingleNode("entries") as XmlElement;
            if (d == null || items == null) throw new FormatException("Missing collection.");
            List<string> ds = new List<string>(); foreach (XmlNode node in d.ChildNodes) { XmlElement item = node as XmlElement; if (item == null || item.Name != "dlc") throw new FormatException("Invalid DLC node."); ds.Add(item.GetAttribute("name")); }
            List<CulturalArtisanApprenticeshipEntry> es = new List<CulturalArtisanApprenticeshipEntry>();
            foreach (XmlNode node in items.ChildNodes)
            {
                XmlElement item = node as XmlElement; if (item == null || item.Name != "entry") throw new FormatException("Invalid entry node.");
                es.Add(new CulturalArtisanApprenticeshipEntry(item.GetAttribute("culture"), item.GetAttribute("master"), item.GetAttribute("apprentice"), IntAttr(item, "masterSkill"), IntAttr(item, "apprenticeSkill"), IntAttr(item, "training"), IntAttr(item, "unlockSkill"), IntAttr(item, "bonusPercent")));
            }
            CulturalArtisanApprenticeshipModel result = new CulturalArtisanApprenticeshipModel(ds, es);
            // Exact canonical comparison rejects unknown fields, duplicates, and digest changes.
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt snapshot.");
            return result;
        }
    }
}
