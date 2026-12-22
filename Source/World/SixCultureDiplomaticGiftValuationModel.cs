using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum SixCultureGiftCulture { Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark }
    public enum SixCultureGiftCategory { Silver, Art, Woodcraft, Metalcraft, Ceremonial, Maritime, Astronomy }

    // Standalone provisional valuation. Cumulative value and awarded points belong to one 15-day period.
    public sealed class SixCultureDiplomaticGiftValuationModel
    {
        private readonly string[] dlcs;
        public SixCultureGiftCulture Culture { get; private set; }
        public SixCultureGiftCategory Category { get; private set; }
        public long BaseValue { get; private set; }
        public long PreviousWeightedValue { get; private set; }
        public int PreviouslyAwarded { get; private set; }
        public int CurrentGoodwill { get; private set; }
        public int GoodwillCap { get; private set; }
        public IList<string> Dlcs { get { return Array.AsReadOnly(dlcs); } }
        public int MultiplierPercent { get { return Preference(Culture, Category); } }
        public long WeightedValue { get { return BaseValue * MultiplierPercent / 100; } }
        public long NewWeightedTotal { get { return PreviousWeightedValue + WeightedValue; } }
        public int TargetAward { get { return Award(NewWeightedTotal); } }
        public int GoodwillGain { get { return Math.Min(Math.Max(0, TargetAward - PreviouslyAwarded), Math.Max(0, GoodwillCap - CurrentGoodwill)); } }
        public int ResultGoodwill { get { return CurrentGoodwill + GoodwillGain; } }
        public string Digest { get { return Hash(Payload()); } }

        public SixCultureDiplomaticGiftValuationModel(SixCultureGiftCulture culture, SixCultureGiftCategory category, long baseValue, long previousWeightedValue, int previouslyAwarded, int currentGoodwill, int goodwillCap, IEnumerable<string> dlcs)
        {
            if (!Enum.IsDefined(typeof(SixCultureGiftCulture), culture)) throw new ArgumentOutOfRangeException("culture");
            if (!Enum.IsDefined(typeof(SixCultureGiftCategory), category)) throw new ArgumentOutOfRangeException("category");
            if (baseValue <= 0 || baseValue > 1000000000L) throw new ArgumentOutOfRangeException("baseValue");
            if (previousWeightedValue < 0 || previousWeightedValue > 1000000000000L) throw new ArgumentOutOfRangeException("previousWeightedValue");
            if (previouslyAwarded != Award(previousWeightedValue)) throw new ArgumentOutOfRangeException("previouslyAwarded");
            if (currentGoodwill < -100 || currentGoodwill > 100) throw new ArgumentOutOfRangeException("currentGoodwill");
            if (goodwillCap < -100 || goodwillCap > 100) throw new ArgumentOutOfRangeException("goodwillCap");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<string> list = new List<string>();
            foreach (string dlc in dlcs)
            {
                if (String.IsNullOrEmpty(dlc) || (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")) throw new ArgumentException("Invalid DLC.", "dlcs");
                if (list.Contains(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                list.Add(dlc);
            }
            list.Sort(StringComparer.Ordinal);
            this.dlcs = list.ToArray(); Culture = culture; Category = category; BaseValue = baseValue; PreviousWeightedValue = previousWeightedValue; PreviouslyAwarded = previouslyAwarded; CurrentGoodwill = currentGoodwill; GoodwillCap = goodwillCap;
        }
        public static int Preference(SixCultureGiftCulture culture, SixCultureGiftCategory category)
        {
            if (!Enum.IsDefined(typeof(SixCultureGiftCulture), culture)) throw new ArgumentOutOfRangeException("culture");
            if (!Enum.IsDefined(typeof(SixCultureGiftCategory), category)) throw new ArgumentOutOfRangeException("category");
            if (category == SixCultureGiftCategory.Silver) return 100;
            int index = (int)category - 1;
            return index == (int)culture ? 150 : index == ((int)culture + 1) % 6 ? 0 : 100;
        }
        private static int Award(long value)
        {
            long first = Math.Min(value, 1000L);
            long second = Math.Min(Math.Max(0L, value - 1000L), 2000L);
            long rest = Math.Max(0L, value - 3000L);
            return (int)Math.Min(20L, (first * 10L + second * 5L + rest) / 1000L);
        }
        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("GiftValuation"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("culture", Culture.ToString()); w.WriteAttributeString("category", Category.ToString());
                w.WriteAttributeString("baseValue", Number(BaseValue)); w.WriteAttributeString("previousWeightedValue", Number(PreviousWeightedValue));
                w.WriteAttributeString("previouslyAwarded", Number(PreviouslyAwarded)); w.WriteAttributeString("currentGoodwill", Number(CurrentGoodwill)); w.WriteAttributeString("goodwillCap", Number(GoodwillCap));
                foreach (string dlc in dlcs) { w.WriteStartElement("Dlc"); w.WriteAttributeString("name", dlc); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value)); StringBuilder b = new StringBuilder(64);
                foreach (byte item in bytes) b.Append(item.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml()
        {
            string payload = Payload();
            return "<Snapshot digest=\"" + Digest + "\">" + payload + "</Snapshot>";
        }
        private static string Attribute(XmlElement element, string name)
        {
            if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return element.GetAttribute(name);
        }
        private static long ParseLong(string value) { return Int64.Parse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); }
        private static int ParseInt(string value) { return Int32.Parse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); }
        public static SixCultureDiplomaticGiftValuationModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 32768;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "Snapshot" || root.Attributes.Count != 1 || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            string digest = Attribute(root, "digest");
            XmlElement data = root.FirstChild as XmlElement;
            if (data == null || data.Name != "GiftValuation" || data.Attributes.Count != 8 || Attribute(data, "version") != "1") throw new FormatException("Invalid valuation.");
            string cultureText = Attribute(data, "culture"), categoryText = Attribute(data, "category");
            SixCultureGiftCulture culture; SixCultureGiftCategory category;
            if (!Enum.TryParse<SixCultureGiftCulture>(cultureText, false, out culture) || culture.ToString() != cultureText || !Enum.TryParse<SixCultureGiftCategory>(categoryText, false, out category) || category.ToString() != categoryText) throw new FormatException("Invalid enumeration.");
            List<string> list = new List<string>();
            foreach (XmlNode node in data.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child == null || child.Name != "Dlc" || child.Attributes.Count != 1 || child.HasChildNodes) throw new FormatException("Invalid DLC entry.");
                list.Add(Attribute(child, "name"));
            }
            SixCultureDiplomaticGiftValuationModel model = new SixCultureDiplomaticGiftValuationModel(culture, category, ParseLong(Attribute(data, "baseValue")), ParseLong(Attribute(data, "previousWeightedValue")), ParseInt(Attribute(data, "previouslyAwarded")), ParseInt(Attribute(data, "currentGoodwill")), ParseInt(Attribute(data, "goodwillCap")), list);
            if (!String.Equals(model.Digest, digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
