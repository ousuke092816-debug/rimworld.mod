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
    // Scores are integer points from 0 to 100. Each operation returns a new snapshot.
    public sealed class ColonistCulturalAssimilationModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        public string ColonistId { get; private set; }
        public string OriginCulture { get; private set; }
        public bool IsPrisoner { get; private set; }
        public int Assimilation { get; private set; }
        public int Homesickness { get; private set; }
        public int Loyalty { get; private set; }
        public IList<string> Dlcs { get { return dlcs; } }
        public int HomesicknessMood { get { return -(Homesickness / 10); } }

        public ColonistCulturalAssimilationModel(string colonistId, string originCulture,
            bool isPrisoner, int assimilation, int homesickness, int loyalty, IEnumerable<string> dlcs)
        {
            ValidateText(colonistId, "colonistId");
            ValidateText(originCulture, "originCulture");
            ValidateScore(assimilation, "assimilation");
            ValidateScore(homesickness, "homesickness");
            ValidateScore(loyalty, "loyalty");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<string> copy = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                copy.Add(dlc);
            }
            copy.Sort(StringComparer.Ordinal);
            this.dlcs = copy.AsReadOnly();
            ColonistId = colonistId;
            OriginCulture = originCulture;
            IsPrisoner = isPrisoner;
            Assimilation = assimilation;
            Homesickness = homesickness;
            Loyalty = loyalty;
        }

        // One day of voluntary cultural contact; support and contact range from 0 to 100.
        public ColonistCulturalAssimilationModel AdvanceDay(int contact, int support)
        {
            ValidateScore(contact, "contact");
            ValidateScore(support, "support");
            int gain = (contact + support) / 40;
            if (IsPrisoner) gain /= 2;
            return Copy(Clamp(Assimilation + gain), Clamp(Homesickness - support / 20 + (100 - contact) / 50), Loyalty);
        }

        // Quality is 0..100; a poor ritual can reduce loyalty.
        public ColonistCulturalAssimilationModel ParticipateInRitual(int quality)
        {
            ValidateScore(quality, "quality");
            int change = (quality - 50) / 10;
            return Copy(Clamp(Assimilation + quality / 25), Clamp(Homesickness - quality / 20), Clamp(Loyalty + change));
        }

        private ColonistCulturalAssimilationModel Copy(int assimilation, int homesickness, int loyalty)
        {
            return new ColonistCulturalAssimilationModel(ColonistId, OriginCulture, IsPrisoner, assimilation, homesickness, loyalty, dlcs);
        }
        private static int Clamp(int value) { return Math.Max(0, Math.Min(100, value)); }
        private static void ValidateScore(int value, string name)
        {
            if (value < 0 || value > 100) throw new ArgumentOutOfRangeException(name);
        }
        private static void ValidateText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim()) throw new ArgumentException("Text must be nonempty and trimmed.", name);
            XmlConvert.VerifyXmlChars(value);
        }

        private string Payload()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("assimilation");
                w.WriteAttributeString("version", "1");
                w.WriteAttributeString("colonist", ColonistId);
                w.WriteAttributeString("culture", OriginCulture);
                w.WriteAttributeString("prisoner", XmlConvert.ToString(IsPrisoner));
                w.WriteAttributeString("assimilation", XmlConvert.ToString(Assimilation));
                w.WriteAttributeString("homesickness", XmlConvert.ToString(Homesickness));
                w.WriteAttributeString("loyalty", XmlConvert.ToString(Loyalty));
                foreach (string dlc in dlcs) w.WriteElementString("dlc", dlc);
                w.WriteEndElement();
            }
            return text.ToString();
        }
        public string IntegrityDigest()
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string ToXml()
        {
            return "<snapshot digest=\"" + IntegrityDigest() + "\">" + Payload() + "</snapshot>";
        }
        public static ColonistCulturalAssimilationModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is empty.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || document.ChildNodes.Count != 1)
                throw new FormatException("Invalid snapshot.");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid payload.");
            XmlElement e = (XmlElement)root.FirstChild;
            string[] attributes = { "version", "colonist", "culture", "prisoner", "assimilation", "homesickness", "loyalty" };
            if (e.Name != "assimilation" || e.Attributes.Count != attributes.Length) throw new FormatException("Invalid payload attributes.");
            foreach (string attribute in attributes) if (!e.HasAttribute(attribute)) throw new FormatException("Missing attribute.");
            if (e.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<string> dlcs = new List<string>();
            foreach (XmlNode node in e.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.Name != "dlc" || item.Attributes.Count != 0 || item.ChildNodes.Count != 1 || item.FirstChild.NodeType != XmlNodeType.Text)
                    throw new FormatException("Invalid DLC element.");
                dlcs.Add(item.InnerText);
            }
            ColonistCulturalAssimilationModel model = new ColonistCulturalAssimilationModel(e.GetAttribute("colonist"), e.GetAttribute("culture"),
                XmlConvert.ToBoolean(e.GetAttribute("prisoner")), XmlConvert.ToInt32(e.GetAttribute("assimilation")),
                XmlConvert.ToInt32(e.GetAttribute("homesickness")), XmlConvert.ToInt32(e.GetAttribute("loyalty")), dlcs);
            if (!String.Equals(root.GetAttribute("digest"), model.IntegrityDigest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
