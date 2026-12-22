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
    /// <summary>A standalone, deterministic offer assessment. Scores are percentages.</summary>
    public sealed class PrisonerParoleAndRansomOfferModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        public string PrisonerId { get; private set; }
        public string FactionId { get; private set; }
        public int Ransom { get; private set; }
        public int RequestedRansom { get; private set; }
        public int Goodwill { get; private set; }
        public int Trust { get; private set; }
        public int PriorOffenses { get; private set; }
        public int Security { get; private set; }
        public bool Parole { get; private set; }
        public IList<string> Dlcs { get { return dlcs; } }

        public PrisonerParoleAndRansomOfferModel(string prisonerId, string factionId,
            int ransom, int requestedRansom, int goodwill, int trust, int priorOffenses,
            int security, bool parole, IEnumerable<string> dlcs)
        {
            ValidateId(prisonerId, "prisonerId");
            ValidateId(factionId, "factionId");
            Range(ransom, 0, 1000000, "ransom");
            Range(requestedRansom, 1, 1000000, "requestedRansom");
            Range(goodwill, -100, 100, "goodwill");
            Range(trust, 0, 100, "trust");
            Range(priorOffenses, 0, 100, "priorOffenses");
            Range(security, 0, 100, "security");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<string> values = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                values.Add(dlc);
            }
            values.Sort(StringComparer.Ordinal);
            this.dlcs = values.AsReadOnly();
            PrisonerId = prisonerId; FactionId = factionId; Ransom = ransom;
            RequestedRansom = requestedRansom; Goodwill = goodwill; Trust = trust;
            PriorOffenses = priorOffenses; Security = security; Parole = parole;
        }

        private static void ValidateId(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Trim() != value) throw new ArgumentException("Invalid identifier.", name);
            XmlConvert.VerifyXmlChars(value);
        }

        private static void Range(int value, int min, int max, string name)
        {
            if (value < min || value > max) throw new ArgumentOutOfRangeException(name);
        }

        private static int Clamp(int value) { return Math.Max(0, Math.Min(100, value)); }
        public int ReoffenseRisk { get { return Clamp(30 + PriorOffenses * 5 - Trust / 2 + (Parole ? 10 : 0)); } }
        public int EscapeRisk { get { return Clamp(50 + PriorOffenses * 3 - Security / 2 - Trust / 4); } }
        public int AcceptanceChance
        {
            get { return Clamp(30 + (int)Math.Min  (40L, (long)Ransom * 40 / RequestedRansom) + Goodwill / 4 + Trust / 4 - ReoffenseRisk / 4); }
        }
        public int GoodwillRecovery { get { return Math.Min(100 - Goodwill, (Parole ? 10 : 5) + Math.Min(10, Ransom / RequestedRansom * 5)); } }

        private string Payload()
        {
            StringBuilder sb = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(sb, settings))
            {
                writer.WriteStartElement("Offer");
                writer.WriteAttributeString("prisoner", PrisonerId);
                writer.WriteAttributeString("faction", FactionId);
                writer.WriteAttributeString("ransom", XmlConvert.ToString(Ransom));
                writer.WriteAttributeString("requested", XmlConvert.ToString(RequestedRansom));
                writer.WriteAttributeString("goodwill", XmlConvert.ToString(Goodwill));
                writer.WriteAttributeString("trust", XmlConvert.ToString(Trust));
                writer.WriteAttributeString("offenses", XmlConvert.ToString(PriorOffenses));
                writer.WriteAttributeString("security", XmlConvert.ToString(Security));
                writer.WriteAttributeString("parole", XmlConvert.ToString(Parole));
                foreach (string dlc in dlcs) writer.WriteElementString("Dlc", dlc);
                writer.WriteEndElement();
            }
            return sb.ToString();
        }

        public string Digest()
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public string ToXml() { return "<Snapshot digest=\"" + Digest() + "\">" + Payload() + "</Snapshot>"; }

        public static PrisonerParoleAndRansomOfferModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "Snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1)
                throw new FormatException("Invalid snapshot.");
            XmlElement offer = root.FirstChild as XmlElement;
            if (offer == null || offer.Name != "Offer" || offer.Attributes.Count != 9) throw new FormatException("Invalid offer.");
            string[] names = { "prisoner", "faction", "ransom", "requested", "goodwill", "trust", "offenses", "security", "parole" };
            foreach (string name in names) if (!offer.HasAttribute(name)) throw new FormatException("Missing attribute.");
            List<string> dlcs = new List<string>();
            foreach (XmlNode node in offer.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "Dlc" || element.Attributes.Count != 0 || element.ChildNodes.Count != 1 || element.FirstChild.NodeType != XmlNodeType.Text)
                    throw new FormatException("Invalid DLC element.");
                dlcs.Add(element.InnerText);
            }
            PrisonerParoleAndRansomOfferModel model = new PrisonerParoleAndRansomOfferModel(
                offer.GetAttribute("prisoner"), offer.GetAttribute("faction"),
                XmlConvert.ToInt32(offer.GetAttribute("ransom")), XmlConvert.ToInt32(offer.GetAttribute("requested")),
                XmlConvert.ToInt32(offer.GetAttribute("goodwill")), XmlConvert.ToInt32(offer.GetAttribute("trust")),
                XmlConvert.ToInt32(offer.GetAttribute("offenses")), XmlConvert.ToInt32(offer.GetAttribute("security")),
                XmlConvert.ToBoolean(offer.GetAttribute("parole")), dlcs);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest(), StringComparison.Ordinal))
                throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
