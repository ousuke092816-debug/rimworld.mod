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
    public enum OutpostUpgradeSpecialty { Farming, Mining, Forging, Trading, Medical }

    // Immutable planning state. Investment is cumulative and never depreciates.
    // Upgrade costs and base output are supplied by the caller, not game balance constants.
    public sealed class DelegatedOutpostTier1To3UpgradeModel
    {
        private static readonly string[] Supported = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlc;
        public string SiteId { get; private set; }
        public OutpostUpgradeSpecialty Specialty { get; private set; }
        public int Tier { get; private set; }
        public long Investment { get; private set; }
        public ReadOnlyCollection<string> Dlc { get { return dlc; } }
        public int OutputPercent { get { return Tier == 1 ? 100 : Tier == 2 ? 135 : 175; } }

        public DelegatedOutpostTier1To3UpgradeModel(string siteId, OutpostUpgradeSpecialty specialty,
            int tier, long investment, IEnumerable<string> dlc)
        {
            if (siteId == null) throw new ArgumentNullException("siteId");
            if (String.IsNullOrWhiteSpace(siteId) || siteId != siteId.Trim() || siteId.Length > 128 ||
                siteId.IndexOfAny(new char[] { '\r', '\n', '\t' }) >= 0)
                throw new ArgumentException("Invalid site identifier.", "siteId");
            XmlConvert.VerifyXmlChars(siteId);
            if ((int)specialty < 0 || (int)specialty > 4) throw new ArgumentOutOfRangeException("specialty");
            if (tier < 1 || tier > 3) throw new ArgumentOutOfRangeException("tier");
            if (investment < 0) throw new ArgumentOutOfRangeException("investment");
            if (dlc == null) throw new ArgumentNullException("dlc");
            bool[] selected = new bool[4];
            foreach (string name in dlc)
            {
                int index = Array.IndexOf(Supported, name);
                if (index < 0) throw new ArgumentException("Unsupported DLC.", "dlc");
                if (selected[index]) throw new ArgumentException("Duplicate DLC.", "dlc");
                selected[index] = true;
            }
            List<string> names = new List<string>();
            for (int i = 0; i < 4; i++) if (selected[i]) names.Add(Supported[i]);
            SiteId = siteId; Specialty = specialty; Tier = tier; Investment = investment;
            this.dlc = names.AsReadOnly();
        }

        public DelegatedOutpostTier1To3UpgradeModel Upgrade(long investmentAdded)
        {
            if (investmentAdded <= 0) throw new ArgumentOutOfRangeException("investmentAdded");
            if (Tier == 3) throw new InvalidOperationException("Already at maximum tier.");
            return new DelegatedOutpostTier1To3UpgradeModel(SiteId, Specialty, Tier + 1,
                checked(Investment + investmentAdded), dlc);
        }

        // Output uses integral units and rounds down only after multiplication.
        public long CalculateOutput(long baseOutput)
        {
            if (baseOutput < 0) throw new ArgumentOutOfRangeException("baseOutput");
            return checked((baseOutput / 100) * OutputPercent + (baseOutput % 100) * OutputPercent / 100);
        }

        private string Payload()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize };
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("outpost");
                w.WriteAttributeString("version", "1");
                w.WriteAttributeString("site", SiteId);
                w.WriteAttributeString("specialty", Specialty.ToString());
                w.WriteAttributeString("tier", Tier.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("investment", Investment.ToString(CultureInfo.InvariantCulture));
                foreach (string name in dlc) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", name); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return text.ToString();
        }
        private static string Hash(string value)
        {
            using (SHA256 hash = SHA256.Create())
            {
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash.ComputeHash(Encoding.UTF8.GetBytes(value))) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string StateDigest { get { return Hash(Payload()); } }
        public string Serialize() { string payload = Payload(); return "<upgradeState digest=\"" + Hash(payload) + "\">" + payload + "</upgradeState>"; }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        public static DelegatedOutpostTier1To3UpgradeModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 100000 };
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "upgradeState" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            XmlElement state = (XmlElement)root.FirstChild;
            if (state.Name != "outpost") throw new FormatException("Invalid state.");
            Attributes(state, "version", "site", "specialty", "tier", "investment");
            if (state.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            OutpostUpgradeSpecialty specialty;
            string specialtyName = state.GetAttribute("specialty");
            if (!Enum.TryParse<OutpostUpgradeSpecialty>(specialtyName, false, out specialty) || specialty.ToString() != specialtyName) throw new FormatException("Invalid specialty.");
            int tier = Int32.Parse(state.GetAttribute("tier"), NumberStyles.None, CultureInfo.InvariantCulture);
            long investment = Int64.Parse(state.GetAttribute("investment"), NumberStyles.None, CultureInfo.InvariantCulture);
            List<string> names = new List<string>();
            foreach (XmlNode node in state.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.Name != "dlc" || item.HasChildNodes) throw new FormatException("Invalid DLC element.");
                Attributes(item, "name"); names.Add(item.GetAttribute("name"));
            }
            DelegatedOutpostTier1To3UpgradeModel result = new DelegatedOutpostTier1To3UpgradeModel(state.GetAttribute("site"), specialty, tier, investment, names);
            if (!String.Equals(root.GetAttribute("digest"), result.StateDigest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
