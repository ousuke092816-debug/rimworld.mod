using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    [Flags]
    public enum QuestRewardDlc { None = 0, Royalty = 1, Ideology = 2, Biotech = 4, Odyssey = 8 }
    public enum QuestRewardTier { Early = 0, Mid = 1, High = 2, Endgame = 3 }
    public enum QuestRewardKind { Goodwill, RoyalFavor, CulturalBlueprint, TradeGoods, XenotypeRecruit, Genepack, OrbitalBeacon, RelicFragment }

    // Values are provisional model allocations, not verified native market prices.
    public sealed class QuestRewardItem
    {
        public QuestRewardKind Kind { get; private set; }
        public int Value { get; private set; }
        internal QuestRewardItem(QuestRewardKind kind, int value) { Kind = kind; Value = value; }
    }
    public sealed class QuestRewardBundle
    {
        private readonly QuestRewardItem[] items;
        internal QuestRewardBundle(QuestRewardItem first, QuestRewardItem second) { items = new QuestRewardItem[] { first, second }; }
        public int Count { get { return items.Length; } }
        public QuestRewardItem ItemAt(int index) { return items[index]; }
        public int TotalValue { get { return items[0].Value + items[1].Value; } }
    }
    public sealed class QuestRewardOffer
    {
        private readonly QuestRewardBundle[] bundles;
        public string Culture { get; private set; }
        public QuestRewardTier Tier { get; private set; }
        public QuestRewardDlc Dlc { get; private set; }
        public int Seed { get; private set; }
        public int Budget { get; private set; }
        public int Count { get { return bundles.Length; } }
        public QuestRewardBundle BundleAt(int index) { return bundles[index]; }
        internal QuestRewardOffer(string culture, QuestRewardTier tier, QuestRewardDlc dlc, int seed, int budget, QuestRewardBundle[] choices)
        { Culture = culture; Tier = tier; Dlc = dlc; Seed = seed; Budget = budget; bundles = choices; }
    }
    public static class RimWorld17QuestRewardInjectorModel
    {
        public static string JapaneseCultureName(string culture)
        {
            switch (culture) {
                case "starmound": return "星墓"; case "irontree": return "鉄樹";
                case "forge": return "炉"; case "whitecrown": return "白冠";
                case "tidering": return "潮環"; case "skymark": return "空標";
                default: throw new ArgumentException("Unknown culture", "culture");
            }
        }
        public static int BudgetFor(QuestRewardTier tier)
        {
            switch (tier) { case QuestRewardTier.Early: return 600; case QuestRewardTier.Mid: return 1800;
                case QuestRewardTier.High: return 5000; case QuestRewardTier.Endgame: return 12000;
                default: throw new ArgumentOutOfRangeException("tier"); }
        }
        public static QuestRewardDlc RequiredDlc(QuestRewardKind kind)
        {
            switch (kind) {
                case QuestRewardKind.Goodwill: case QuestRewardKind.CulturalBlueprint: case QuestRewardKind.TradeGoods: return QuestRewardDlc.None;
                case QuestRewardKind.RoyalFavor: return QuestRewardDlc.Royalty;
                case QuestRewardKind.XenotypeRecruit: case QuestRewardKind.Genepack: return QuestRewardDlc.Biotech;
                case QuestRewardKind.OrbitalBeacon: return QuestRewardDlc.Odyssey;
                case QuestRewardKind.RelicFragment: return QuestRewardDlc.Ideology;
                default: throw new ArgumentOutOfRangeException("kind");
            }
        }
        public static QuestRewardOffer Generate(string culture, QuestRewardTier tier, QuestRewardDlc dlc, int seed)
        {
            JapaneseCultureName(culture);
            int budget = BudgetFor(tier);
            if (((int)dlc & ~15) != 0) throw new ArgumentOutOfRangeException("dlc");
            // Fixed integer mixing avoids framework-specific Random implementations.
            uint mix = unchecked((uint)seed * 1664525U + 1013904223U);
            QuestRewardKind[] candidates = new QuestRewardKind[4]; int count = 0;
            if ((dlc & QuestRewardDlc.Biotech) != 0) { candidates[count++] = QuestRewardKind.XenotypeRecruit; candidates[count++] = QuestRewardKind.Genepack; }
            if ((dlc & QuestRewardDlc.Odyssey) != 0) candidates[count++] = QuestRewardKind.OrbitalBeacon;
            if ((dlc & QuestRewardDlc.Ideology) != 0) candidates[count++] = QuestRewardKind.RelicFragment;
            QuestRewardKind special = count == 0 ? QuestRewardKind.Goodwill : candidates[(int)(mix % (uint)count)];
            QuestRewardKind diplomatic = ((dlc & QuestRewardDlc.Royalty) != 0 && ((mix >> 8) & 1U) != 0U) ? QuestRewardKind.RoyalFavor : QuestRewardKind.Goodwill;
            int first = budget * 2 / 5;
            QuestRewardBundle[] choices = new QuestRewardBundle[] {
                new QuestRewardBundle(new QuestRewardItem(diplomatic, first), new QuestRewardItem(QuestRewardKind.TradeGoods, budget - first)),
                new QuestRewardBundle(new QuestRewardItem(QuestRewardKind.CulturalBlueprint, first), new QuestRewardItem(QuestRewardKind.TradeGoods, budget - first)),
                new QuestRewardBundle(new QuestRewardItem(special, budget - first), new QuestRewardItem(QuestRewardKind.CulturalBlueprint, first))
            };
            return new QuestRewardOffer(culture, tier, dlc, seed, budget, choices);
        }
    }

    // Canonical snapshot. Reading regenerates every allocation, then compares all bytes.
    // SHA-256 detects corruption; it is not an authentication signature.
    public static class QuestRewardOfferXml
    {
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Digest(string value)
        {
            using (SHA256 sha = SHA256.Create()) {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder s = new StringBuilder(64);
                foreach (byte b in bytes) s.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return s.ToString();
            }
        }
        private static string Payload(QuestRewardOffer offer)
        {
            StringBuilder s = new StringBuilder();
            s.Append("<offer culture=\"").Append(offer.Culture).Append("\" tier=\"").Append(Number((int)offer.Tier))
                .Append("\" dlc=\"").Append(Number((int)offer.Dlc)).Append("\" seed=\"").Append(Number(offer.Seed)).Append("\" budget=\"").Append(Number(offer.Budget)).Append("\">");
            for (int i = 0; i < offer.Count; i++) {
                s.Append("<bundle>"); QuestRewardBundle bundle = offer.BundleAt(i);
                for (int j = 0; j < bundle.Count; j++) {
                    QuestRewardItem item = bundle.ItemAt(j);
                    s.Append("<item kind=\"").Append(item.Kind.ToString()).Append("\" value=\"").Append(Number(item.Value)).Append("\" />");
                }
                s.Append("</bundle>");
            }
            return s.Append("</offer>").ToString();
        }
        public static string Serialize(QuestRewardOffer offer)
        {
            if (offer == null) throw new ArgumentNullException("offer");
            string payload = Payload(offer);
            return "<questRewardSnapshot version=\"1\" sha256=\"" + Digest(payload) + "\">" + payload + "</questRewardSnapshot>";
        }
        public static QuestRewardOffer Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 16384) throw new FormatException("Snapshot too large");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 16384;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "questRewardSnapshot" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot");
            XmlElement payload = (XmlElement)root.FirstChild;
            if (payload.Name != "offer") throw new FormatException("Invalid offer");
            int tier, dlc, seed;
            if (!Int32.TryParse(payload.GetAttribute("tier"), NumberStyles.Integer, CultureInfo.InvariantCulture, out tier) ||
                !Int32.TryParse(payload.GetAttribute("dlc"), NumberStyles.Integer, CultureInfo.InvariantCulture, out dlc) ||
                !Int32.TryParse(payload.GetAttribute("seed"), NumberStyles.Integer, CultureInfo.InvariantCulture, out seed)) throw new FormatException("Invalid parameters");
            QuestRewardOffer offer = RimWorld17QuestRewardInjectorModel.Generate(payload.GetAttribute("culture"), (QuestRewardTier)tier, (QuestRewardDlc)dlc, seed);
            if (!String.Equals(xml, Serialize(offer), StringComparison.Ordinal)) throw new FormatException("Noncanonical or altered snapshot");
            return offer;
        }
    }
}
