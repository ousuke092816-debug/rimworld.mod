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
    // Values are integral silver. Balance is player receipts minus player expenditure.
    public sealed class TradeLedgerTransaction
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public bool PlayerSells { get; private set; }
        public long Amount { get; private set; }

        public TradeLedgerTransaction(string id, string culture, bool playerSells, long amount)
        {
            TradeLedgerTariffAndBalanceModel.ValidateId(id);
            TradeLedgerTariffAndBalanceModel.ValidateCulture(culture);
            if (amount <= 0 || amount > 1000000000L) throw new ArgumentOutOfRangeException("amount");
            Id = id; Culture = culture; PlayerSells = playerSells; Amount = amount;
        }
    }

    public sealed class TradeLedgerTariffAndBalanceModel
    {
        public const int MaximumTransactions = 30;
        public const int MaximumDiscountPercent = 25;
        private static readonly string[] CultureNames = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private readonly ReadOnlyCollection<TradeLedgerTransaction> transactions;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<TradeLedgerTransaction> Transactions { get { return transactions; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public int DiscountPercent { get; private set; }

        public TradeLedgerTariffAndBalanceModel(int discountPercent, IEnumerable<string> enabledDlcs, IEnumerable<TradeLedgerTransaction> entries)
        {
            if (discountPercent < 0 || discountPercent > MaximumDiscountPercent) throw new ArgumentOutOfRangeException("discountPercent");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (entries == null) throw new ArgumentNullException("entries");
            List<string> d = new List<string>();
            HashSet<string> seenDlc = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in enabledDlcs)
            {
                if (item != "Royalty" && item != "Ideology" && item != "Biotech" && item != "Odyssey") throw new ArgumentException("Unsupported DLC.");
                if (!seenDlc.Add(item)) throw new ArgumentException("Duplicate DLC.");
                d.Add(item);
            }
            d.Sort(StringComparer.Ordinal);
            List<TradeLedgerTransaction> t = new List<TradeLedgerTransaction>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (TradeLedgerTransaction entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null transaction.");
                if (!ids.Add(entry.Id)) throw new ArgumentException("Duplicate transaction ID.");
                t.Add(entry);
                if (t.Count > MaximumTransactions) throw new ArgumentException("Ledger exceeds 30 transactions.");
            }
            DiscountPercent = discountPercent; dlcs = d.AsReadOnly(); transactions = t.AsReadOnly();
        }

        internal static void ValidateId(string id)
        {
            if (String.IsNullOrWhiteSpace(id) || id.Length > 128 || id != id.Trim()) throw new ArgumentException("Invalid ID.");
            foreach (char c in id) if (Char.IsControl(c)) throw new ArgumentException("Invalid ID.");
        }
        internal static void ValidateCulture(string culture)
        {
            foreach (string name in CultureNames) if (name == culture) return;
            throw new ArgumentException("Invalid culture.");
        }
        public long Balance(string culture)
        {
            ValidateCulture(culture);
            long result = 0;
            foreach (TradeLedgerTransaction entry in transactions)
                if (entry.Culture == culture) result = checked(result + (entry.PlayerSells ? entry.Amount : -entry.Amount));
            return result;
        }

        // Discount applies to the tariff, not the merchandise price; tariff rounds up.
        public long PlayerBuyPrice(long basePrice, int tariffPercent)
        {
            if (basePrice <= 0 || basePrice > 1000000000L) throw new ArgumentOutOfRangeException("basePrice");
            if (tariffPercent < 0 || tariffPercent > 100) throw new ArgumentOutOfRangeException("tariffPercent");
            long numerator = checked(basePrice * tariffPercent * (100 - DiscountPercent));
            return checked(basePrice + (numerator + 9999) / 10000);
        }
        // A same-base-price buy/sell round trip cannot yield a positive profit.
        public bool IsArbitrageFree(long basePrice, int tariffPercent, long playerSellPrice)
        {
            if (playerSellPrice < 0 || playerSellPrice > 1000000000L) throw new ArgumentOutOfRangeException("playerSellPrice");
            return playerSellPrice <= PlayerBuyPrice(basePrice, tariffPercent);
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("tradeLedger"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("discount", DiscountPercent.ToString(CultureInfo.InvariantCulture));
                w.WriteStartElement("dlcs");
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("transactions");
                foreach (TradeLedgerTransaction t in transactions)
                {
                    w.WriteStartElement("transaction"); w.WriteAttributeString("id", t.Id); w.WriteAttributeString("culture", t.Culture);
                    w.WriteAttributeString("direction", t.PlayerSells ? "sell" : "buy"); w.WriteAttributeString("amount", t.Amount.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(Payload()))).Replace("-", "").ToLowerInvariant();
        }
        public string Serialize()
        {
            return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>";
        }
        public static TradeLedgerTariffAndBalanceModel Deserialize(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement payload = root.FirstChild as XmlElement;
            if (payload == null || payload.Name != "tradeLedger" || payload.GetAttribute("version") != "1" || payload.ChildNodes.Count != 2) throw new FormatException("Invalid payload.");
            XmlElement d = payload.ChildNodes[0] as XmlElement; XmlElement t = payload.ChildNodes[1] as XmlElement;
            if (d == null || d.Name != "dlcs" || t == null || t.Name != "transactions") throw new FormatException("Invalid sections.");
            List<string> ds = new List<string>(); List<TradeLedgerTransaction> ts = new List<TradeLedgerTransaction>();
            foreach (XmlNode node in d.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "dlc") throw new FormatException("Invalid DLC entry."); ds.Add(e.GetAttribute("name"));
            }
            foreach (XmlNode node in t.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "transaction") throw new FormatException("Invalid transaction.");
                string direction = e.GetAttribute("direction"); if (direction != "buy" && direction != "sell") throw new FormatException("Invalid direction.");
                ts.Add(new TradeLedgerTransaction(e.GetAttribute("id"), e.GetAttribute("culture"), direction == "sell", Int64.Parse(e.GetAttribute("amount"), NumberStyles.None, CultureInfo.InvariantCulture)));
            }
            TradeLedgerTariffAndBalanceModel result = new TradeLedgerTariffAndBalanceModel(Int32.Parse(payload.GetAttribute("discount"), NumberStyles.None, CultureInfo.InvariantCulture), ds, ts);
            if (!String.Equals(xml, result.Serialize(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return result;
        }
    }
}
