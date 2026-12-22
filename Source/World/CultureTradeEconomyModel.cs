using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.World
{
    public sealed class CultureTradeQuote
    {
        public long PlayerBuyPrice { get; private set; }
        public long PlayerSellPrice { get; private set; }
        internal CultureTradeQuote(long buy, long sell) { PlayerBuyPrice = buy; PlayerSellPrice = sell; }
    }

    public sealed class CultureTradeLedgerEntry
    {
        public int Sequence { get; private set; }
        public string Operation { get; private set; }
        public string CauseKey { get; private set; }
        public string ItemId { get; private set; }
        public long Value { get; private set; }
        public long SilverAmount { get; private set; }
        public bool LegacyPricing { get; private set; }
        public string PreviousHash { get; private set; }
        public string Hash { get; private set; }
        internal CultureTradeLedgerEntry(int sequence, string operation, string cause, string item, long value, string previous, long silverAmount, bool legacyPricing)
        {
            Sequence = sequence; Operation = operation; CauseKey = cause; ItemId = item; Value = value; PreviousHash = previous;
            SilverAmount = silverAmount; LegacyPricing = legacyPricing;
            Hash = legacyPricing ? CultureTradeEconomyEngine.HashFields("trade-entry-v1", sequence.ToString(CultureInfo.InvariantCulture), operation, cause, item, value.ToString(CultureInfo.InvariantCulture), previous) : CultureTradeEconomyEngine.HashFields("trade-entry-v2", sequence.ToString(CultureInfo.InvariantCulture), operation, cause, item, value.ToString(CultureInfo.InvariantCulture), previous, silverAmount.ToString(CultureInfo.InvariantCulture));
        }
    }

    // One engine is one city market. Monetary amounts are integral silver; all rounding is explicit.
    public sealed class CultureTradeEconomyEngine
    {
        public const int BlueprintMinimumRelation = 20;
        public const int RestockIntervalDays = 5;
        private readonly Dictionary<string, CultureContentItem> items = new Dictionary<string, CultureContentItem>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, int> stock = new SortedDictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, long> lowestPurchase = new Dictionary<string, long>(StringComparer.Ordinal);
        private readonly HashSet<string> unlocked = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> causes = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly List<CultureTradeLedgerEntry> ledger = new List<CultureTradeLedgerEntry>();
        private readonly Dictionary<string, long> transactionAmounts = new Dictionary<string, long>(StringComparer.Ordinal);
        internal bool LegacyReplay { get; set; }
        internal bool Replaying722 { get; set; }
        private readonly ReadOnlyCollection<CultureTradeLedgerEntry> ledgerView;
        private readonly long initialReserve;
        public string CityId { get; private set; }
        public string CultureKey { get; private set; }
        public int CityTier { get; private set; }
        public int Day { get; private set; }
        public long SilverReserve { get; private set; }
        public DiplomacyStance Stance { get; private set; }
        public int Relation { get; private set; }
        public CityGovernanceStatus Governance { get; private set; }
        public bool AtWar { get; private set; }
        public int ScarcityPercent { get; private set; }
        public ReadOnlyCollection<CultureTradeLedgerEntry> Ledger { get { return ledgerView; } }
        internal long InitialReserve { get { return initialReserve; } }

        public CultureTradeEconomyEngine(string cityId, string cultureKey, int cityTier, long silverReserve)
        {
            RequireText(cityId, "cityId");
            if (cultureKey != "starmound" && cultureKey != "irontree" && cultureKey != "forge" && cultureKey != "whitecrown" && cultureKey != "tidering" && cultureKey != "skymark") throw new ArgumentException("Invalid culture.");
            if (cityTier < 1 || cityTier > 4) throw new ArgumentOutOfRangeException("cityTier");
            if (silverReserve < 0) throw new ArgumentOutOfRangeException("silverReserve");
            CityId = cityId; CultureKey = cultureKey; CityTier = cityTier; initialReserve = silverReserve; SilverReserve = silverReserve;
            Stance = DiplomacyStance.Neutral; Governance = CityGovernanceStatus.Normal; ScarcityPercent = 100;
            foreach (CultureContentItem item in SixCultureContentCatalogue.CreateStandard60()) { items.Add(item.DefName, item); stock.Add(item.DefName, cityTier * 10); }
            ledgerView = ledger.AsReadOnly();
        }
        internal static void RequireText(string text, string name)
        {
            if (String.IsNullOrWhiteSpace(text) || text.Length > 256) throw new ArgumentException("Invalid " + name);
            foreach (char c in text) if (Char.IsControl(c)) throw new ArgumentException("Invalid " + name);
        }
        internal static string HashFields(params string[] fields)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                foreach (string field in fields)
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(field);
                    byte[] length = Encoding.ASCII.GetBytes(bytes.Length.ToString(CultureInfo.InvariantCulture) + ":");
                    stream.Write(length, 0, length.Length); stream.Write(bytes, 0, bytes.Length);
                }
                using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }
        private void Add(string op, string cause, string item, long value, long silverAmount = 0)
        {
            string prev = ledger.Count == 0 ? HashFields("trade-genesis-v1", CityId, CultureKey, CityTier.ToString(CultureInfo.InvariantCulture), initialReserve.ToString(CultureInfo.InvariantCulture)) : ledger[ledger.Count - 1].Hash;
            ledger.Add(new CultureTradeLedgerEntry(ledger.Count + 1, op, cause, item, value, prev, silverAmount, LegacyReplay));
        }
        private CultureContentItem Item(string id)
        {
            CultureContentItem item;
            if (id == null || !items.TryGetValue(id, out item)) throw new ArgumentException("Unknown item.");
            return item;
        }
        public int StockOf(string itemId) { Item(itemId); return stock[itemId]; }
        public bool IsBlueprintUnlocked(string itemId) { Item(itemId); return unlocked.Contains(itemId); }
        public bool CanTrade { get { return Stance != DiplomacyStance.Hostile && !AtWar && Governance == CityGovernanceStatus.Normal; } }
        private void RequireTrade() { if (!CanTrade) throw new InvalidOperationException("Commercial trade is blocked."); }
        public CultureTradeQuote Quote(string itemId)
        {
            CultureContentItem item = Item(itemId);
            int stancePercent = Stance == DiplomacyStance.Allied ? 90 : Stance == DiplomacyStance.NonAggression ? 95 : Stance == DiplomacyStance.Tense ? 115 : Stance == DiplomacyStance.Hostile ? 125 : Stance == DiplomacyStance.Truce ? 110 : 100;
            // A single common reference price ensures all modifiers affect both sides without crossing.
            decimal price = (decimal)item.MarketValueSilver * (110 - 5 * CityTier) * stancePercent * (1000 - Relation) * (item.CultureKey == CultureKey ? 90 : 100) * ScarcityPercent / 100000000000m;
            long buy = checked((long)Decimal.Ceiling(price * 1.15m));
            if (buy < 2) buy = 2;
            long globalFloor = Math.Max(2L, checked((long)Decimal.Ceiling((decimal)item.MarketValueSilver)));
            if (!LegacyReplay && buy < globalFloor) buy = globalFloor;
            long ceiling = buy; long historical;
            if (lowestPurchase.TryGetValue(itemId, out historical) && historical < ceiling) ceiling = historical;
            long sell = (long)Decimal.Floor(ceiling * 0.85m);
            // Old saved markets could have sold at the former global minimum; keep those purchases unprofitable too.
            long historicalFloor = Math.Max(2L, checked((long)Decimal.Ceiling((decimal)item.MarketValueSilver * 0.754515m)));
            if (!LegacyReplay) sell = Math.Min(sell, (long)Decimal.Floor(historicalFloor * 0.85m));
            return new CultureTradeQuote(buy, sell);
        }
        public void SetMarket(DiplomacyStance stance, int relation, CityGovernanceStatus governance, bool atWar, int scarcityPercent)
        {
            if (!Enum.IsDefined(typeof(DiplomacyStance), stance) || !Enum.IsDefined(typeof(CityGovernanceStatus), governance)) throw new ArgumentException("Invalid market state.");
            if (relation < -100 || relation > 100) throw new ArgumentOutOfRangeException("relation");
            if (scarcityPercent < 100 || scarcityPercent > 300) throw new ArgumentOutOfRangeException("scarcityPercent");
            Stance = stance; Relation = relation; Governance = governance; AtWar = atWar; ScarcityPercent = scarcityPercent;
            Add("market", ((int)stance).ToString(CultureInfo.InvariantCulture) + "," + relation.ToString(CultureInfo.InvariantCulture) + "," + ((int)governance).ToString(CultureInfo.InvariantCulture) + "," + (atWar ? "1" : "0"), "", scarcityPercent);
        }
        public void RestockAtDay(int day)
        {
            if (day < Day) throw new ArgumentOutOfRangeException("day", "Days must be monotonic.");
            int periods = day / RestockIntervalDays - Day / RestockIntervalDays;
            if (periods > 0)
            {
                foreach (string key in new List<string>(stock.Keys)) stock[key] = (int)Math.Max(stock[key], Math.Min((long)CityTier * 10, (long)stock[key] + (long)periods * CityTier));
                long missing = initialReserve > SilverReserve ? initialReserve - SilverReserve : 0;
                long increment = initialReserve / 10;
                long added = increment == 0 ? 0 : (periods > missing / increment ? missing : increment * periods);
                SilverReserve += added;
            }
            Day = day; Add("restock", "", "", day);
        }
        private bool CheckCause(string cause, string action, string item)
        {
            RequireText(cause, "causeKey"); string existing; string fingerprint = HashFields(action, item);
            if (causes.TryGetValue(cause, out existing)) { if (existing != fingerprint) throw new InvalidOperationException("Cause key already used for another transaction."); return false; }
            return true;
        }
        public long Buy(string itemId, int quantity, string causeKey)
        {
            CultureContentItem item = Item(itemId); if (quantity <= 0) throw new ArgumentOutOfRangeException("quantity");
            string action = "buy:" + quantity.ToString(CultureInfo.InvariantCulture);
            if (!CheckCause(causeKey, action, itemId)) return transactionAmounts[causeKey];
            RequireTrade(); if (!item.AllowTradePurchase || stock[itemId] < quantity) throw new InvalidOperationException("Item unavailable.");
            long unitPrice = Quote(itemId).PlayerBuyPrice; long total = checked(unitPrice * quantity); long balance = checked(SilverReserve + total);
            if (!Replaying722 && total > 1000000000L) throw new ArgumentOutOfRangeException("quantity");
            long previousPrice; if (!lowestPurchase.TryGetValue(itemId, out previousPrice) || unitPrice < previousPrice) lowestPurchase[itemId] = unitPrice;
            stock[itemId] -= quantity; SilverReserve = balance; causes.Add(causeKey, HashFields(action, itemId)); transactionAmounts.Add(causeKey, total); Add("buy", causeKey, itemId, quantity, total); return total;
        }
        public long Sell(string itemId, int quantity, string causeKey)
        {
            Item(itemId); if (quantity <= 0) throw new ArgumentOutOfRangeException("quantity");
            string action = "sell:" + quantity.ToString(CultureInfo.InvariantCulture);
            if (!CheckCause(causeKey, action, itemId)) return transactionAmounts[causeKey];
            RequireTrade(); long total = checked(Quote(itemId).PlayerSellPrice * quantity);
            if (!Replaying722 && total > 1000000000L) throw new ArgumentOutOfRangeException("quantity");
            if (SilverReserve < total) throw new InvalidOperationException("Insufficient city silver.");
            int newStock = checked(stock[itemId] + quantity); stock[itemId] = newStock; SilverReserve -= total;
            causes.Add(causeKey, HashFields(action, itemId)); transactionAmounts.Add(causeKey, total); Add("sell", causeKey, itemId, quantity, total); return total;
        }
        public long PurchaseBlueprint(string itemId, string causeKey)
        {
            Item(itemId); if (!CheckCause(causeKey, "blueprint", itemId)) return transactionAmounts[causeKey];
            RequireTrade(); if (Relation < BlueprintMinimumRelation) throw new InvalidOperationException("Insufficient relation.");
            if (unlocked.Contains(itemId)) throw new InvalidOperationException("Blueprint already unlocked.");
            long price = Quote(itemId).PlayerBuyPrice; long balance = checked(SilverReserve + price);
            SilverReserve = balance; unlocked.Add(itemId); causes.Add(causeKey, HashFields("blueprint", itemId)); transactionAmounts.Add(causeKey, price); Add("blueprint", causeKey, itemId, 1, price); return price;
        }
        public string StateDigest
        {
            get
            {
                List<string> fields = new List<string>(); fields.Add("trade-state-v1"); fields.Add(CityId); fields.Add(CultureKey); fields.Add(CityTier.ToString(CultureInfo.InvariantCulture)); fields.Add(initialReserve.ToString(CultureInfo.InvariantCulture));
                fields.Add(Day.ToString(CultureInfo.InvariantCulture)); fields.Add(SilverReserve.ToString(CultureInfo.InvariantCulture)); fields.Add(((int)Stance).ToString(CultureInfo.InvariantCulture)); fields.Add(Relation.ToString(CultureInfo.InvariantCulture)); fields.Add(((int)Governance).ToString(CultureInfo.InvariantCulture)); fields.Add(AtWar ? "1" : "0"); fields.Add(ScarcityPercent.ToString(CultureInfo.InvariantCulture));
                foreach (KeyValuePair<string, int> pair in stock) { fields.Add(pair.Key); fields.Add(pair.Value.ToString(CultureInfo.InvariantCulture)); fields.Add(unlocked.Contains(pair.Key) ? "1" : "0"); long minimum; fields.Add(lowestPurchase.TryGetValue(pair.Key, out minimum) ? minimum.ToString(CultureInfo.InvariantCulture) : ""); }
                fields.Add(ledger.Count.ToString(CultureInfo.InvariantCulture)); foreach (CultureTradeLedgerEntry entry in ledger) fields.Add(entry.Hash);
                return HashFields(fields.ToArray());
            }
        }
    }

    public static class CultureTradeEconomyXmlCodec
    {
        private static string Num(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        public static string Write(CultureTradeEconomyEngine engine)
        {
            if (engine == null) throw new ArgumentNullException("engine");
            StringBuilder sb = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(sb, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize }))
            {
                w.WriteStartElement("CultureTradeEconomy"); w.WriteAttributeString("version", "2"); w.WriteAttributeString("city", engine.CityId); w.WriteAttributeString("culture", engine.CultureKey); w.WriteAttributeString("tier", Num(engine.CityTier)); w.WriteAttributeString("reserve", Num(engine.InitialReserve)); w.WriteAttributeString("StateDigest", engine.StateDigest);
                foreach (CultureTradeLedgerEntry entry in engine.Ledger)
                {
                    w.WriteStartElement("Entry"); w.WriteAttributeString("sequence", Num(entry.Sequence)); w.WriteAttributeString("operation", entry.Operation); w.WriteAttributeString("cause", entry.CauseKey); w.WriteAttributeString("item", entry.ItemId); w.WriteAttributeString("value", Num(entry.Value)); w.WriteAttributeString("previous", entry.PreviousHash); w.WriteAttributeString("hash", entry.Hash); w.WriteAttributeString("silver", Num(entry.SilverAmount)); w.WriteAttributeString("legacy", entry.LegacyPricing ? "1" : "0"); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return sb.ToString();
        }
        private static long Number(string s) { long n; if (!Int64.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n) || Num(n) != s) throw new FormatException("Invalid number."); return n; }
        private static int IntNumber(string s) { return checked((int)Number(s)); }
        public static CultureTradeEconomyEngine Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 10000000 })) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "CultureTradeEconomy" || root.Attributes.Count != 6 || (root.GetAttribute("version") != "1" && root.GetAttribute("version") != "2")) throw new FormatException("Invalid root.");
            bool legacyDocument = root.GetAttribute("version") == "1";
            CultureTradeEconomyEngine engine = new CultureTradeEconomyEngine(root.GetAttribute("city"), root.GetAttribute("culture"), IntNumber(root.GetAttribute("tier")), Number(root.GetAttribute("reserve")));
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "Entry" || e.Attributes.Count != (legacyDocument ? 7 : 9) || e.HasChildNodes) throw new FormatException("Invalid entry.");
                if (!legacyDocument && e.GetAttribute("legacy") != "0" && e.GetAttribute("legacy") != "1") throw new FormatException("Invalid legacy marker.");
                engine.Replaying722 = true;
                engine.LegacyReplay = legacyDocument || e.GetAttribute("legacy") == "1";
                string op = e.GetAttribute("operation"), cause = e.GetAttribute("cause"), item = e.GetAttribute("item"); long value = Number(e.GetAttribute("value"));
                if (IntNumber(e.GetAttribute("sequence")) != engine.Ledger.Count + 1) throw new FormatException("Invalid sequence.");
                if (op == "market")
                {
                    string[] p = cause.Split(','); int relation;
                    if (p.Length != 4 || !Int32.TryParse(p[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out relation) || relation.ToString(CultureInfo.InvariantCulture) != p[1] || (p[3] != "0" && p[3] != "1") || item != "") throw new FormatException("Invalid market.");
                    engine.SetMarket((DiplomacyStance)IntNumber(p[0]), relation, (CityGovernanceStatus)IntNumber(p[2]), p[3] == "1", checked((int)value));
                }
                else if (op == "restock") { if (cause != "" || item != "") throw new FormatException("Invalid restock."); engine.RestockAtDay(checked((int)value)); }
                else if (op == "buy") engine.Buy(item, checked((int)value), cause);
                else if (op == "sell") engine.Sell(item, checked((int)value), cause);
                else if (op == "blueprint" && value == 1) engine.PurchaseBlueprint(item, cause);
                else throw new FormatException("Invalid operation.");
                CultureTradeLedgerEntry actual = engine.Ledger[engine.Ledger.Count - 1];
                if (actual.Hash != e.GetAttribute("hash") || actual.PreviousHash != e.GetAttribute("previous") || (!legacyDocument && actual.SilverAmount != Number(e.GetAttribute("silver")))) throw new FormatException("Ledger hash or amount mismatch.");
            }
            engine.LegacyReplay = false;
            engine.Replaying722 = false;
            if (engine.StateDigest != root.GetAttribute("StateDigest") || (!legacyDocument && doc.OuterXml != Write(engine))) throw new FormatException("State digest or XML mismatch.");
            return engine;
        }
    }
}
