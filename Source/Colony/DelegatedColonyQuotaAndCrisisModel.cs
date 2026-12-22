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
    // Policy thresholds are supplied by the caller; they are not native game rules.
    public sealed class DelegatedQuota
    {
        public string Id { get; private set; }
        public string Product { get; private set; }
        public int Target { get; private set; }
        public int Delivered { get; private set; }
        public int DueDay { get; private set; }
        public DelegatedQuota(string id, string product, int target, int delivered, int dueDay)
        {
            DelegatedColonyQuotaAndCrisisModel.CheckText(id, "id");
            DelegatedColonyQuotaAndCrisisModel.CheckText(product, "product");
            if (target <= 0 || delivered < 0 || delivered > target || dueDay < 0) throw new ArgumentOutOfRangeException("target");
            Id = id; Product = product; Target = target; Delivered = delivered; DueDay = dueDay;
        }
    }

    public sealed class DelegatedColonyQuotaAndCrisisModel
    {
        public string ColonyId { get; private set; }
        public int Day { get; private set; }
        public int CrisisLevel { get; private set; }
        public int EscalationDelayDays { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get; private set; }
        public ReadOnlyCollection<DelegatedQuota> Quotas { get; private set; }

        internal static void CheckText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Trim() != value) throw new ArgumentException("Value must be nonempty and trimmed.", name);
            XmlConvert.VerifyXmlChars(value);
        }

        public DelegatedColonyQuotaAndCrisisModel(string colonyId, int day, int crisisLevel, int escalationDelayDays, IEnumerable<string> dlcs, IEnumerable<DelegatedQuota> quotas)
        {
            CheckText(colonyId, "colonyId");
            if (day < 0 || crisisLevel < 0 || crisisLevel > 3 || escalationDelayDays < 1) throw new ArgumentOutOfRangeException("day");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (quotas == null) throw new ArgumentNullException("quotas");
            List<string> d = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in dlcs)
            {
                CheckText(item, "dlcs");
                if (item != "Royalty" && item != "Ideology" && item != "Biotech" && item != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(item)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                d.Add(item);
            }
            d.Sort(StringComparer.Ordinal);
            List<DelegatedQuota> q = new List<DelegatedQuota>();
            seen.Clear();
            foreach (DelegatedQuota item in quotas)
            {
                if (item == null) throw new ArgumentException("Null quota.", "quotas");
                if (!seen.Add(item.Id)) throw new ArgumentException("Duplicate quota ID.", "quotas");
                q.Add(item);
            }
            q.Sort(delegate(DelegatedQuota a, DelegatedQuota b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            ColonyId = colonyId; Day = day; CrisisLevel = crisisLevel; EscalationDelayDays = escalationDelayDays;
            Dlcs = d.AsReadOnly(); Quotas = q.AsReadOnly();
        }

        public int DelayDays(DelegatedQuota quota)
        {
            if (quota == null) throw new ArgumentNullException("quota");
            if (!Quotas.Contains(quota)) throw new ArgumentException("Quota is not in this snapshot.", "quota");
            return quota.Delivered == quota.Target || Day <= quota.DueDay ? 0 : Day - quota.DueDay;
        }

        public DelegatedColonyQuotaAndCrisisModel Deliver(string quotaId, int amount)
        {
            CheckText(quotaId, "quotaId");
            if (amount <= 0) throw new ArgumentOutOfRangeException("amount");
            List<DelegatedQuota> result = new List<DelegatedQuota>();
            bool found = false;
            foreach (DelegatedQuota q in Quotas)
            {
                if (q.Id == quotaId)
                {
                    found = true;
                    if (amount > q.Target - q.Delivered) throw new ArgumentOutOfRangeException("amount");
                    result.Add(new DelegatedQuota(q.Id, q.Product, q.Target, q.Delivered + amount, q.DueDay));
                }
                else result.Add(q);
            }
            if (!found) throw new ArgumentException("Unknown quota.", "quotaId");
            return new DelegatedColonyQuotaAndCrisisModel(ColonyId, Day, CrisisLevel, EscalationDelayDays, Dlcs, result);
        }

        // Each elapsed day adds one crisis level when any quota exceeds the delay threshold;
        // otherwise it removes one level. Delivery is recorded before advancing the day.
        public DelegatedColonyQuotaAndCrisisModel AdvanceDay()
        {
            if (Day == Int32.MaxValue) throw new InvalidOperationException("Day overflow.");
            int next = Day + 1;
            bool crisis = false;
            foreach (DelegatedQuota q in Quotas)
                if (q.Delivered < q.Target && next > q.DueDay && next - q.DueDay >= EscalationDelayDays) crisis = true;
            int level = crisis ? Math.Min(3, CrisisLevel + 1) : Math.Max(0, CrisisLevel - 1);
            return new DelegatedColonyQuotaAndCrisisModel(ColonyId, next, level, EscalationDelayDays, Dlcs, Quotas);
        }

        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string WriteXml(string digest)
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(buffer, settings))
            {
                w.WriteStartElement("delegatedColony");
                w.WriteAttributeString("version", "1");
                w.WriteAttributeString("colony", ColonyId); w.WriteAttributeString("day", Number(Day));
                w.WriteAttributeString("crisis", Number(CrisisLevel)); w.WriteAttributeString("delay", Number(EscalationDelayDays));
                if (digest != null) w.WriteAttributeString("sha256", digest);
                foreach (string d in Dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (DelegatedQuota q in Quotas)
                {
                    w.WriteStartElement("quota"); w.WriteAttributeString("id", q.Id); w.WriteAttributeString("product", q.Product);
                    w.WriteAttributeString("target", Number(q.Target)); w.WriteAttributeString("delivered", Number(q.Delivered));
                    w.WriteAttributeString("due", Number(q.DueDay)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return buffer.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(WriteXml(null)));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string ToXml() { return WriteXml(Digest()); }
        private static int ParseNumber(string value)
        {
            int n;
            if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || Number(n) != value) throw new FormatException("Invalid integer.");
            return n;
        }
        public static DelegatedColonyQuotaAndCrisisModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "delegatedColony" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            List<string> d = new List<string>(); List<DelegatedQuota> q = new List<DelegatedQuota>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null) throw new FormatException("Invalid content.");
                if (e.Name == "dlc") d.Add(e.GetAttribute("name"));
                else if (e.Name == "quota") q.Add(new DelegatedQuota(e.GetAttribute("id"), e.GetAttribute("product"), ParseNumber(e.GetAttribute("target")), ParseNumber(e.GetAttribute("delivered")), ParseNumber(e.GetAttribute("due"))));
                else throw new FormatException("Unknown element.");
            }
            DelegatedColonyQuotaAndCrisisModel model = new DelegatedColonyQuotaAndCrisisModel(root.GetAttribute("colony"), ParseNumber(root.GetAttribute("day")), ParseNumber(root.GetAttribute("crisis")), ParseNumber(root.GetAttribute("delay")), d, q);
            if (doc.OuterXml != model.ToXml()) throw new FormatException("Noncanonical XML or digest mismatch.");
            return model;
        }
    }
}
