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
    // Tick values and costs are supplied by the caller; percentages use integer floor rounding.
    public sealed class DelegatedSiteSpecializationRespecModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        public string SiteId { get; private set; }
        public string CurrentSpecialization { get; private set; }
        public string TargetSpecialization { get; private set; }
        public long CurrentTick { get; private set; }
        public long AvailableTick { get; private set; }
        public long CooldownTicks { get; private set; }
        public int CurrentTier { get; private set; }
        public int RetentionPercent { get; private set; }
        public int BaseCost { get; private set; }
        public int CostPerTier { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public long RemainingCooldown { get { return CurrentTick >= AvailableTick ? 0 : AvailableTick - CurrentTick; } }
        public bool CanRespec { get { return RemainingCooldown == 0; } }
        public int RetainedTier { get { return (int)((long)CurrentTier * RetentionPercent / 100); } }
        public int RetrainingCost { get { return checked(BaseCost + checked(CurrentTier * CostPerTier)); } }
        public long NextAvailableTick { get { return checked(CurrentTick + CooldownTicks); } }
        public string StateDigest { get { return Hash(Payload()); } }

        public DelegatedSiteSpecializationRespecModel(string siteId, string currentSpecialization, string targetSpecialization,
            long currentTick, long availableTick, long cooldownTicks, int currentTier, int retentionPercent,
            int baseCost, int costPerTier, IEnumerable<string> dlcs)
        {
            ValidateName(siteId, "siteId"); ValidateName(currentSpecialization, "currentSpecialization"); ValidateName(targetSpecialization, "targetSpecialization");
            if (String.Equals(currentSpecialization, targetSpecialization, StringComparison.Ordinal)) throw new ArgumentException("Specializations must differ.");
            if (currentTick < 0 || availableTick < 0 || cooldownTicks < 0 || currentTier < 0 || retentionPercent < 0 || retentionPercent > 100 || baseCost < 0 || costPerTier < 0) throw new ArgumentOutOfRangeException("configuration");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<string> list = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                ValidateName(dlc, "dlcs");
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.");
                list.Add(dlc);
            }
            list.Sort(StringComparer.Ordinal); this.dlcs = list.AsReadOnly();
            SiteId = siteId; CurrentSpecialization = currentSpecialization; TargetSpecialization = targetSpecialization;
            CurrentTick = currentTick; AvailableTick = availableTick; CooldownTicks = cooldownTicks; CurrentTier = currentTier;
            RetentionPercent = retentionPercent; BaseCost = baseCost; CostPerTier = costPerTier;
            int cost = RetrainingCost; long next = NextAvailableTick;
        }
        private static void ValidateName(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim()) throw new ArgumentException("Invalid identifier.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, NewLineHandling = NewLineHandling.Entitize };
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("respec"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("site", SiteId); w.WriteAttributeString("current", CurrentSpecialization); w.WriteAttributeString("target", TargetSpecialization);
                w.WriteAttributeString("tick", Number(CurrentTick)); w.WriteAttributeString("available", Number(AvailableTick)); w.WriteAttributeString("cooldown", Number(CooldownTicks));
                w.WriteAttributeString("tier", Number(CurrentTier)); w.WriteAttributeString("retention", Number(RetentionPercent)); w.WriteAttributeString("baseCost", Number(BaseCost)); w.WriteAttributeString("costPerTier", Number(CostPerTier));
                foreach (string dlc in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("id", dlc); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string text)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text)); StringBuilder b = new StringBuilder();
                foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml()
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true }))
            { w.WriteStartElement("snapshot"); w.WriteAttributeString("sha256", StateDigest); w.WriteRaw(Payload()); w.WriteEndElement(); }
            return b.ToString();
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Invalid attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static long ParseLong(string value)
        {
            long result; if (!Int64.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result) || Number(result) != value) throw new FormatException("Invalid integer."); return result;
        }
        private static int ParseInt(string value) { long result = ParseLong(value); if (result > Int32.MaxValue) throw new FormatException("Integer out of range."); return (int)result; }
        public static DelegatedSiteSpecializationRespecModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid root.");
            Attributes(root, "sha256");
            XmlElement data = null;
            foreach (XmlNode node in root.ChildNodes) { XmlElement e = node as XmlElement; if (e == null || data != null) throw new FormatException("Invalid snapshot content."); data = e; }
            if (data == null || data.Name != "respec") throw new FormatException("Invalid payload.");
            Attributes(data, "version", "site", "current", "target", "tick", "available", "cooldown", "tier", "retention", "baseCost", "costPerTier");
            if (data.GetAttribute("version") != "1") throw new FormatException("Invalid version.");
            List<string> dlcs = new List<string>();
            foreach (XmlNode node in data.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "dlc" || e.HasChildNodes) throw new FormatException("Invalid DLC element.");
                Attributes(e, "id"); dlcs.Add(e.GetAttribute("id"));
            }
            DelegatedSiteSpecializationRespecModel result = new DelegatedSiteSpecializationRespecModel(data.GetAttribute("site"), data.GetAttribute("current"), data.GetAttribute("target"), ParseLong(data.GetAttribute("tick")), ParseLong(data.GetAttribute("available")), ParseLong(data.GetAttribute("cooldown")), ParseInt(data.GetAttribute("tier")), ParseInt(data.GetAttribute("retention")), ParseInt(data.GetAttribute("baseCost")), ParseInt(data.GetAttribute("costPerTier")), dlcs);
            if (!String.Equals(root.GetAttribute("sha256"), result.StateDigest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
