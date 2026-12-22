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
    // Offline accounting proposal. Tier 4 is a capital; all amounts are model units.
    public enum DistrictMerchant { Caravan = 0, Base = 1 }
    public enum DistrictAction { Visit = 0, Buy = 1, Sell = 2, Restock = 3, Negotiate = 4 }

    public sealed class DistrictEconomyEvent
    {
        public string Id { get; private set; }
        public DistrictAction Action { get; private set; }
        public int Day { get; private set; }
        public int City { get; private set; }
        public DistrictMerchant Merchant { get; private set; }
        public int Amount { get; private set; }

        public DistrictEconomyEvent(string id, DistrictAction action, int day, int city, DistrictMerchant merchant, int amount)
        {
            DistrictEconomyFlowModel.CheckId(id);
            if (!Enum.IsDefined(typeof(DistrictAction), action)) throw new ArgumentOutOfRangeException("action");
            if (day < 0 || day > 1000000) throw new ArgumentOutOfRangeException("day");
            if (city < 0 || city >= 24) throw new ArgumentOutOfRangeException("city");
            if (!Enum.IsDefined(typeof(DistrictMerchant), merchant)) throw new ArgumentOutOfRangeException("merchant");
            if (amount < 0 || amount > 1000000) throw new ArgumentOutOfRangeException("amount");
            Id = id; Action = action; Day = day; City = city; Merchant = merchant; Amount = amount;
        }
    }

    public sealed class DistrictCityEconomy
    {
        public string CityId { get; private set; }
        public int Tier { get; private set; }
        public int CaravanStock { get; private set; }
        public int BaseStock { get; private set; }
        public long CaravanSilver { get; private set; }
        public long BaseSilver { get; private set; }
        public int Friendship { get; private set; }
        public int LastRestockDay { get; private set; }
        public int MerchantCount { get { return Tier == 4 ? 2 : 1; } }
        internal DistrictCityEconomy(int index, int[,] stock, long[,] silver, int[] friendship, int[] restocked)
        {
            Tier = index % 4 + 1;
            CityId = "INH_City_" + DistrictEconomyFlowModel.CultureName(index / 4) + "_Tier" + Tier.ToString(CultureInfo.InvariantCulture);
            CaravanStock = stock[index, 0]; BaseStock = stock[index, 1];
            CaravanSilver = silver[index, 0]; BaseSilver = silver[index, 1];
            Friendship = friendship[index / 4]; LastRestockDay = restocked[index];
        }
    }

    public sealed class DistrictEconomyFlowModel
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] AllowedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<DistrictEconomyEvent> events;
        private readonly ReadOnlyCollection<DistrictCityEconomy> cities;
        private readonly ReadOnlyCollection<int> playerStock;
        public long InitialSilver { get; private set; }
        public long PlayerSilver { get; private set; }
        public int CurrentDay { get; private set; }
        public int ActiveCity { get; private set; }
        public int RemainingSlots { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<DistrictEconomyEvent> Events { get { return events; } }
        public ReadOnlyCollection<DistrictCityEconomy> Cities { get { return cities; } }
        public ReadOnlyCollection<int> PlayerStock { get { return playerStock; } }
        public string Digest { get { return DistrictEconomyFlowXml.Digest(this); } }

        internal static string CultureName(int index) { return Cultures[index]; }
        internal static void CheckId(string value)
        {
            if (String.IsNullOrEmpty(value) || value.Length > 80) throw new ArgumentException("Invalid identifier.");
            if (value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported identifier.");
            foreach (char c in value)
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '-'))
                    throw new ArgumentException("Invalid identifier.");
        }

        // 24 distinct specialty goods, indexed by city. An event stream is the authoritative state.
        public DistrictEconomyFlowModel(long initialSilver, IEnumerable<string> selectedDlcs, IEnumerable<DistrictEconomyEvent> history)
        {
            if (initialSilver < 0 || initialSilver > 1000000000L) throw new ArgumentOutOfRangeException("initialSilver");
            if (selectedDlcs == null) throw new ArgumentNullException("selectedDlcs");
            if (history == null) throw new ArgumentNullException("history");
            bool[] selected = new bool[4];
            foreach (string dlc in selectedDlcs)
            {
                if (String.IsNullOrEmpty(dlc)) throw new ArgumentException("Empty DLC.", "selectedDlcs");
                int n = Array.IndexOf(AllowedDlc, dlc);
                if (n < 0 || selected[n]) throw new ArgumentException("Unsupported or duplicate DLC.", "selectedDlcs");
                selected[n] = true;
            }
            List<string> chosen = new List<string>();
            for (int i = 0; i < 4; i++) if (selected[i]) chosen.Add(AllowedDlc[i]);
            dlcs = chosen.AsReadOnly();
            List<DistrictEconomyEvent> entries = new List<DistrictEconomyEvent>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (DistrictEconomyEvent entry in history)
            {
                if (entry == null) throw new ArgumentException("Null event.", "history");
                if (!ids.Add(entry.Id)) throw new ArgumentException("Duplicate event ID.", "history");
                entries.Add(entry);
                if (entries.Count > 100000) throw new ArgumentException("Too many events.", "history");
            }
            events = entries.AsReadOnly(); InitialSilver = initialSilver; PlayerSilver = initialSilver;
            int[,] stocks = new int[24, 2]; long[,] money = new long[24, 2];
            int[] held = new int[24]; int[] relations = new int[6]; int[] restocked = new int[24];
            for (int i = 0; i < 24; i++)
            {
                int tier = i % 4 + 1; stocks[i, 0] = tier * 5; money[i, 0] = tier * 1000L;
                if (tier == 4) { stocks[i, 1] = 20; money[i, 1] = 4000; }
                restocked[i] = 0;
            }
            int day = 0; int active = -1; int slots = 0; bool negotiated = false;
            foreach (DistrictEconomyEvent e in entries)
            {
                if (e.Day < day) throw new ArgumentException("Events must be chronological.", "history");
                if (e.Day > day) { day = e.Day; active = -1; slots = 0; negotiated = false; }
                int tier = e.City % 4 + 1; int merchant = (int)e.Merchant;
                if (merchant == 1 && tier != 4) throw new ArgumentException("No base merchant in this city.", "history");
                if (e.Action == DistrictAction.Visit)
                {
                    if (e.Amount != 0 || merchant != 0 || active != -1) throw new ArgumentException("Invalid visit.", "history");
                    active = e.City; slots = tier; negotiated = false;
                }
                else if (e.Action == DistrictAction.Restock)
                {
                    if (e.Amount != 0 || merchant != 0 || active != e.City || day <= restocked[e.City]) throw new ArgumentException("Invalid restock.", "history");
                    // One capped refill per elapsed day, never a refill of merchant silver.
                    long elapsed = (long)day - restocked[e.City];
                    for (int m = 0; m < (tier == 4 ? 2 : 1); m++)
                        stocks[e.City, m] = (int)Math.Max(stocks[e.City, m], Math.Min(tier * 5L, stocks[e.City, m] + elapsed * tier));
                    restocked[e.City] = day;
                }
                else
                {
                    if (active != e.City || slots <= 0) throw new ArgumentException("No active trade slot.", "history");
                    long price = 100L + tier * 25L;
                    if (e.Action == DistrictAction.Negotiate)
                    {
                        if (merchant != 0 || negotiated || e.Amount < 5 || e.Amount > 8 || relations[e.City / 4] + e.Amount > 100) throw new ArgumentException("Invalid negotiation.", "history");
                        long cost = e.Amount * 100L;
                        if (PlayerSilver < cost) throw new ArgumentException("Insufficient silver.", "history");
                        PlayerSilver -= cost; money[e.City, 0] = checked(money[e.City, 0] + cost);
                        relations[e.City / 4] += e.Amount; negotiated = true;
                    }
                    else if (e.Action == DistrictAction.Buy)
                    {
                        if (e.Amount == 0 || e.Amount > stocks[e.City, merchant]) throw new ArgumentException("Insufficient stock.", "history");
                        long cost = checked(price * e.Amount);
                        if (PlayerSilver < cost) throw new ArgumentException("Insufficient silver.", "history");
                        PlayerSilver -= cost; money[e.City, merchant] = checked(money[e.City, merchant] + cost);
                        stocks[e.City, merchant] -= e.Amount; held[e.City] = checked(held[e.City] + e.Amount);
                    }
                    else if (e.Action == DistrictAction.Sell)
                    {
                        if (e.Amount == 0 || e.Amount > held[e.City]) throw new ArgumentException("Insufficient owned goods.", "history");
                        long proceeds = checked((price / 2) * e.Amount);
                        if (money[e.City, merchant] < proceeds) throw new ArgumentException("Insufficient merchant silver.", "history");
                        money[e.City, merchant] -= proceeds; PlayerSilver = checked(PlayerSilver + proceeds);
                        held[e.City] -= e.Amount; stocks[e.City, merchant] = checked(stocks[e.City, merchant] + e.Amount);
                    }
                    else throw new ArgumentException("Unknown action.", "history");
                    slots--;
                }
            }
            CurrentDay = day; ActiveCity = active; RemainingSlots = slots;
            List<DistrictCityEconomy> snapshots = new List<DistrictCityEconomy>();
            for (int i = 0; i < 24; i++) snapshots.Add(new DistrictCityEconomy(i, stocks, money, relations, restocked));
            cities = snapshots.AsReadOnly(); playerStock = new List<int>(held).AsReadOnly();
        }

        public DistrictEconomyFlowModel Apply(DistrictEconomyEvent entry)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            List<DistrictEconomyEvent> next = new List<DistrictEconomyEvent>(events); next.Add(entry);
            return new DistrictEconomyFlowModel(InitialSilver, dlcs, next);
        }
    }

    public static class DistrictEconomyFlowXml
    {
        private static string N(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Write(DistrictEconomyFlowModel model, string digest)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder text = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("districtEconomy"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("initialSilver", N(model.InitialSilver));
                if (digest != null) w.WriteAttributeString("sha256", digest);
                foreach (string dlc in model.Dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", dlc); w.WriteEndElement(); }
                foreach (DistrictEconomyEvent e in model.Events)
                {
                    w.WriteStartElement("event"); w.WriteAttributeString("id", e.Id); w.WriteAttributeString("action", e.Action.ToString());
                    w.WriteAttributeString("day", N(e.Day)); w.WriteAttributeString("city", N(e.City));
                    w.WriteAttributeString("merchant", e.Merchant.ToString()); w.WriteAttributeString("amount", N(e.Amount)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return text.ToString();
        }
        public static string Digest(DistrictEconomyFlowModel model)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Write(model, null)))).Replace("-", "").ToLowerInvariant();
        }
        public static string Serialize(DistrictEconomyFlowModel model) { return Write(model, Digest(model)); }
        private static int Int(string s) { return Int32.Parse(s, NumberStyles.None, CultureInfo.InvariantCulture); }
        public static DistrictEconomyFlowModel Deserialize(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("Empty XML.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "districtEconomy" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            long initial = Int64.Parse(root.GetAttribute("initialSilver"), NumberStyles.None, CultureInfo.InvariantCulture);
            List<string> dlcs = new List<string>(); List<DistrictEconomyEvent> events = new List<DistrictEconomyEvent>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null) throw new FormatException("Invalid node.");
                if (e.Name == "dlc") dlcs.Add(e.GetAttribute("name"));
                else if (e.Name == "event")
                {
                    DistrictAction action; DistrictMerchant merchant;
                    if (!Enum.TryParse<DistrictAction>(e.GetAttribute("action"), false, out action) || !Enum.TryParse<DistrictMerchant>(e.GetAttribute("merchant"), false, out merchant)) throw new FormatException("Invalid enum.");
                    events.Add(new DistrictEconomyEvent(e.GetAttribute("id"), action, Int(e.GetAttribute("day")), Int(e.GetAttribute("city")), merchant, Int(e.GetAttribute("amount"))));
                }
                else throw new FormatException("Invalid element.");
            }
            DistrictEconomyFlowModel model = new DistrictEconomyFlowModel(initial, dlcs, events);
            if (!String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return model;
        }
    }
}
