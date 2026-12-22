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
    public sealed class RefugeeAndDiplomacyRateLimitContractModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        public int Day { get; private set; }
        public int LastDiplomacyDay { get; private set; }
        public int DiplomacyCursor { get; private set; }
        public int UnreadCount { get; private set; }
        public int LastConvoyDay { get; private set; }
        public bool ConvoyPending { get; private set; }
        public bool HasHome { get; private set; }
        public int CampaignStartDay { get; private set; }
        public int LastScoutingDay { get; private set; }
        public int ActiveCases { get; private set; }
        public bool CampaignActive { get; private set; }
        public IList<string> Dlcs { get { return dlcs; } }

        public RefugeeAndDiplomacyRateLimitContractModel(int day, int lastDiplomacyDay, int diplomacyCursor, int unreadCount, int lastConvoyDay, bool convoyPending, bool hasHome, int campaignStartDay, int lastScoutingDay, int activeCases, bool campaignActive, IEnumerable<string> dlcs)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (day < 0 || lastDiplomacyDay < -1 || lastDiplomacyDay > day || (lastDiplomacyDay != -1 && (lastDiplomacyDay == 0 || lastDiplomacyDay % 5 != 0))) throw new ArgumentOutOfRangeException("lastDiplomacyDay");
            if (diplomacyCursor < 0 || diplomacyCursor > 9) throw new ArgumentOutOfRangeException("diplomacyCursor");
            if (unreadCount < 0) throw new ArgumentOutOfRangeException("unreadCount");
            if (lastConvoyDay < -1 || lastConvoyDay > day) throw new ArgumentOutOfRangeException("lastConvoyDay");
            if (campaignStartDay < 0 || campaignStartDay > day) throw new ArgumentOutOfRangeException("campaignStartDay");
            if (lastScoutingDay < -1 || lastScoutingDay > day || (lastScoutingDay != -1 && (long)lastScoutingDay - campaignStartDay < 10)) throw new ArgumentOutOfRangeException("lastScoutingDay");
            if (activeCases < 0 || activeCases > 3) throw new ArgumentOutOfRangeException("activeCases");
            List<string> list = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                if (dlc == null) throw new ArgumentNullException("dlcs");
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                list.Add(dlc);
            }
            list.Sort(StringComparer.Ordinal);
            this.dlcs = list.AsReadOnly();
            Day = day; LastDiplomacyDay = lastDiplomacyDay; DiplomacyCursor = diplomacyCursor; UnreadCount = unreadCount;
            LastConvoyDay = lastConvoyDay; ConvoyPending = convoyPending; HasHome = hasHome;
            CampaignStartDay = campaignStartDay; LastScoutingDay = lastScoutingDay; ActiveCases = activeCases; CampaignActive = campaignActive;
        }
        private RefugeeAndDiplomacyRateLimitContractModel Copy(int day, int diplomacy, int cursor, int unread, int convoy, bool pending, bool home, int scout, int cases, bool active)
        {
            return new RefugeeAndDiplomacyRateLimitContractModel(day, diplomacy, cursor, unread, convoy, pending, home, CampaignStartDay, scout, cases, active, dlcs);
        }
        public RefugeeAndDiplomacyRateLimitContractModel AdvanceTo(int day)
        {
            if (day < Day) throw new ArgumentOutOfRangeException("day");
            return Copy(day, LastDiplomacyDay, DiplomacyCursor, UnreadCount, LastConvoyDay, ConvoyPending, HasHome, LastScoutingDay, ActiveCases, CampaignActive);
        }
        public bool CanIssueDiplomacy { get { return Day > 0 && Day % 5 == 0 && LastDiplomacyDay != Day && UnreadCount < 2; } }
        public bool CanReceiveConvoy { get { return HasHome && !ConvoyPending && LastConvoyDay != Day; } }
        public bool CanScout { get { return CampaignActive && ActiveCases < 3 && (long)Day - (LastScoutingDay < 0 ? CampaignStartDay : LastScoutingDay) >= 10; } }
        public RefugeeAndDiplomacyRateLimitContractModel IssueDiplomacy(bool accepted)
        {
            if (!CanIssueDiplomacy || !accepted) return this;
            return Copy(Day, Day, (DiplomacyCursor + 1) % 10, UnreadCount + 1, LastConvoyDay, ConvoyPending, HasHome, LastScoutingDay, ActiveCases, CampaignActive);
        }
        public RefugeeAndDiplomacyRateLimitContractModel ReceiveConvoy(bool accepted)
        {
            if (!CanReceiveConvoy || !accepted) return this;
            return Copy(Day, LastDiplomacyDay, DiplomacyCursor, UnreadCount, Day, true, HasHome, LastScoutingDay, ActiveCases, CampaignActive);
        }
        public RefugeeAndDiplomacyRateLimitContractModel RegisterScouting(bool accepted)
        {
            if (!CanScout || !accepted) return this;
            return Copy(Day, LastDiplomacyDay, DiplomacyCursor, UnreadCount, LastConvoyDay, ConvoyPending, HasHome, Day, ActiveCases + 1, CampaignActive);
        }
        public RefugeeAndDiplomacyRateLimitContractModel WithExternalState(int unreadCount, bool pending, bool home, int cases, bool active)
        {
            return Copy(Day, LastDiplomacyDay, DiplomacyCursor, unreadCount, LastConvoyDay, pending, home, LastScoutingDay, cases, active);
        }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        public string ToXml()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("rateLimits");
                w.WriteAttributeString("day", Number(Day)); w.WriteAttributeString("diplomacyDay", Number(LastDiplomacyDay));
                w.WriteAttributeString("cursor", Number(DiplomacyCursor)); w.WriteAttributeString("unread", Number(UnreadCount));
                w.WriteAttributeString("convoyDay", Number(LastConvoyDay)); w.WriteAttributeString("pending", XmlConvert.ToString(ConvoyPending));
                w.WriteAttributeString("home", XmlConvert.ToString(HasHome)); w.WriteAttributeString("startDay", Number(CampaignStartDay));
                w.WriteAttributeString("scoutingDay", Number(LastScoutingDay)); w.WriteAttributeString("cases", Number(ActiveCases));
                w.WriteAttributeString("active", XmlConvert.ToString(CampaignActive));
                foreach (string dlc in dlcs) w.WriteElementString("dlc", dlc);
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Sha256Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(ToXml()));
                StringBuilder b = new StringBuilder(64);
                foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        private static int IntAttribute(XmlElement e, string name) { return XmlConvert.ToInt32(e.GetAttribute(name)); }
        private static bool BoolAttribute(XmlElement e, string name) { return XmlConvert.ToBoolean(e.GetAttribute(name)); }
        public static RefugeeAndDiplomacyRateLimitContractModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "rateLimits" || root.NamespaceURI.Length != 0 || root.Attributes.Count != 11) throw new FormatException("Invalid root.");
            string[] names = { "day", "diplomacyDay", "cursor", "unread", "convoyDay", "pending", "home", "startDay", "scoutingDay", "cases", "active" };
            foreach (string name in names) if (!root.HasAttribute(name)) throw new FormatException("Missing attribute.");
            List<string> list = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "dlc" || e.NamespaceURI.Length != 0 || e.HasAttributes || e.ChildNodes.Count != 1 || e.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid DLC element.");
                list.Add(e.InnerText);
            }
            return new RefugeeAndDiplomacyRateLimitContractModel(IntAttribute(root, "day"), IntAttribute(root, "diplomacyDay"), IntAttribute(root, "cursor"), IntAttribute(root, "unread"), IntAttribute(root, "convoyDay"), BoolAttribute(root, "pending"), BoolAttribute(root, "home"), IntAttribute(root, "startDay"), IntAttribute(root, "scoutingDay"), IntAttribute(root, "cases"), BoolAttribute(root, "active"), list);
        }
    }
}
