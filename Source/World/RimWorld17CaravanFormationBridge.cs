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
    // Values are caller-supplied snapshots, not RimWorld's native calculation rules.
    public sealed class CaravanBridgePawn
    {
        public string Id { get; private set; }
        public bool PackAnimal { get; private set; }
        public decimal Capacity { get; private set; }
        public decimal InjuryPenalty { get; private set; }
        public decimal NutritionPerDay { get; private set; }
        public CaravanBridgePawn(string id, bool packAnimal, decimal capacity, decimal injuryPenalty, decimal nutritionPerDay)
        {
            CaravanBridgeValidation.Text(id);
            CaravanBridgeValidation.Nonnegative(capacity);
            CaravanBridgeValidation.Fraction(injuryPenalty);
            CaravanBridgeValidation.Nonnegative(nutritionPerDay);
            Id = id; PackAnimal = packAnimal; Capacity = capacity; InjuryPenalty = injuryPenalty; NutritionPerDay = nutritionPerDay;
        }
    }

    public sealed class CaravanBridgeItem
    {
        public string Id { get; private set; }
        public int Count { get; private set; }
        public decimal UnitMass { get; private set; }
        public decimal UnitNutrition { get; private set; }
        // Null means nonperishable; otherwise this is days until spoilage at departure.
        public decimal? SpoilsInDays { get; private set; }
        public CaravanBridgeItem(string id, int count, decimal unitMass, decimal unitNutrition, decimal? spoilsInDays)
        {
            CaravanBridgeValidation.Text(id);
            if (count <= 0 || count > 1000000) throw new ArgumentOutOfRangeException("count");
            CaravanBridgeValidation.Nonnegative(unitMass); CaravanBridgeValidation.Nonnegative(unitNutrition);
            if (spoilsInDays.HasValue) CaravanBridgeValidation.Nonnegative(spoilsInDays.Value);
            Id = id; Count = count; UnitMass = unitMass; UnitNutrition = unitNutrition; SpoilsInDays = spoilsInDays;
        }
    }

    public sealed class CaravanBridgeFormation
    {
        public ReadOnlyCollection<CaravanBridgePawn> Pawns { get; private set; }
        public ReadOnlyCollection<CaravanBridgeItem> Items { get; private set; }
        public decimal WeatherPenalty { get; private set; }
        public decimal TravelDays { get; private set; }
        public decimal SpoilageBufferDays { get; private set; }
        public CaravanBridgeFormation(IEnumerable<CaravanBridgePawn> pawns, IEnumerable<CaravanBridgeItem> items, decimal weatherPenalty, decimal travelDays, decimal spoilageBufferDays)
        {
            if (pawns == null || items == null) throw new ArgumentNullException("snapshots");
            CaravanBridgeValidation.Fraction(weatherPenalty); CaravanBridgeValidation.Nonnegative(travelDays); CaravanBridgeValidation.Nonnegative(spoilageBufferDays);
            List<CaravanBridgePawn> ps = new List<CaravanBridgePawn>(); List<CaravanBridgeItem> its = new List<CaravanBridgeItem>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (CaravanBridgePawn p in pawns) { if (p == null || ps.Count >= 10000 || !ids.Add(p.Id)) throw new ArgumentException("Invalid or duplicate pawn."); ps.Add(p); }
            ids.Clear();
            foreach (CaravanBridgeItem i in items) { if (i == null || its.Count >= 10000 || !ids.Add(i.Id)) throw new ArgumentException("Invalid or duplicate item."); its.Add(i); }
            Pawns = ps.AsReadOnly(); Items = its.AsReadOnly(); WeatherPenalty = weatherPenalty; TravelDays = travelDays; SpoilageBufferDays = spoilageBufferDays;
        }
        public CaravanBridgeAssessment Assess()
        {
            decimal capacity = 0m, mass = 0m, nutrition = 0m, demand = 0m;
            decimal horizon = checked(TravelDays + SpoilageBufferDays);
            foreach (CaravanBridgePawn p in Pawns) { capacity = checked(capacity + p.Capacity * (1m - p.InjuryPenalty) * (1m - WeatherPenalty)); demand = checked(demand + p.NutritionPerDay); }
            foreach (CaravanBridgeItem i in Items) { mass = checked(mass + i.UnitMass * i.Count); if (!i.SpoilsInDays.HasValue || i.SpoilsInDays.Value > horizon) nutrition = checked(nutrition + i.UnitNutrition * i.Count); }
            return new CaravanBridgeAssessment(capacity, mass, nutrition, demand, TravelDays, horizon, Pawns.Count);
        }
    }

    public sealed class CaravanBridgeAssessment
    {
        public decimal CarryCapacity { get; private set; }
        public decimal CargoMass { get; private set; }
        public decimal UsableNutrition { get; private set; }
        public decimal NutritionPerDay { get; private set; }
        // Null means no consumption, so the food supply has no finite day limit.
        public decimal? FoodDays { get; private set; }
        public decimal TravelDays { get; private set; }
        public decimal RequiredFoodDays { get; private set; }
        public bool Overloaded { get { return CargoMass > CarryCapacity; } }
        public bool FoodSufficient { get { return !FoodDays.HasValue || FoodDays.Value >= RequiredFoodDays; } }
        public bool CanDepart { get { return PawnCount > 0 && !Overloaded && FoodSufficient; } }
        public int PawnCount { get; private set; }
        internal CaravanBridgeAssessment(decimal capacity, decimal mass, decimal food, decimal demand, decimal travel, decimal required, int count)
        { CarryCapacity = capacity; CargoMass = mass; UsableNutrition = food; NutritionPerDay = demand; FoodDays = demand == 0m ? (decimal?)null : food / demand; TravelDays = travel; RequiredFoodDays = required; PawnCount = count; }
    }

    public sealed class CaravanSettlementReceipt
    {
        public string CauseKey { get; private set; }
        public string TradeKey { get; private set; }
        // Positive credits the caravan; negative debits it.
        public long CaravanDelta { get; private set; }
        public long CaravanBalance { get; private set; }
        public long MarketBalance { get; private set; }
        internal CaravanSettlementReceipt(string cause, string trade, long delta, long caravan, long market)
        { CauseKey = cause; TradeKey = trade; CaravanDelta = delta; CaravanBalance = caravan; MarketBalance = market; }
    }

    public sealed class RimWorld17CaravanFormationBridge
    {
        private readonly List<CaravanSettlementReceipt> receipts = new List<CaravanSettlementReceipt>();
        private readonly Dictionary<string, CaravanSettlementReceipt> causes = new Dictionary<string, CaravanSettlementReceipt>(StringComparer.Ordinal);
        public CaravanBridgeFormation Formation { get; private set; }
        public string CultureKey { get; private set; }
        public long InitialCaravanSilver { get; private set; }
        public long InitialMarketSilver { get; private set; }
        public long CaravanSilver { get; private set; }
        public long MarketSilver { get; private set; }
        public ReadOnlyCollection<CaravanSettlementReceipt> Receipts { get { return receipts.AsReadOnly(); } }
        public RimWorld17CaravanFormationBridge(CaravanBridgeFormation formation, string cultureKey, long caravanSilver, long marketSilver)
        {
            if (formation == null) throw new ArgumentNullException("formation");
            if (cultureKey != "starmound" && cultureKey != "irontree" && cultureKey != "forge" && cultureKey != "whitecrown" && cultureKey != "tidering" && cultureKey != "skymark") throw new ArgumentException("Invalid culture.");
            if (caravanSilver < 0 || marketSilver < 0) throw new ArgumentOutOfRangeException("silver");
            Formation = formation; CultureKey = cultureKey; InitialCaravanSilver = CaravanSilver = caravanSilver; InitialMarketSilver = MarketSilver = marketSilver;
        }
        public CaravanSettlementReceipt Settle(string causeKey, string tradeKey, long caravanDelta)
        {
            CaravanBridgeValidation.Text(causeKey); CaravanBridgeValidation.Text(tradeKey);
            if (caravanDelta == 0 || caravanDelta == Int64.MinValue) throw new ArgumentOutOfRangeException("caravanDelta");
            CaravanSettlementReceipt prior;
            if (causes.TryGetValue(causeKey, out prior)) { if (prior.TradeKey != tradeKey || prior.CaravanDelta != caravanDelta) throw new InvalidOperationException("Cause key already used for another settlement."); return prior; }
            if ((caravanDelta < 0 && CaravanSilver < -caravanDelta) || (caravanDelta > 0 && MarketSilver < caravanDelta)) throw new InvalidOperationException("Insufficient silver.");
            long nextCaravan = checked(CaravanSilver + caravanDelta); long nextMarket = checked(MarketSilver - caravanDelta);
            CaravanSettlementReceipt receipt = new CaravanSettlementReceipt(causeKey, tradeKey, caravanDelta, nextCaravan, nextMarket);
            causes.Add(causeKey, receipt); receipts.Add(receipt); CaravanSilver = nextCaravan; MarketSilver = nextMarket; return receipt;
        }
    }

    internal static class CaravanBridgeValidation
    {
        internal static void Text(string value)
        {
            if (String.IsNullOrWhiteSpace(value) || value.Length > 256) throw new ArgumentException("Invalid identifier.");
            foreach (char c in value) if (Char.IsControl(c) || Char.IsSurrogate(c)) throw new ArgumentException("Invalid identifier.");
            XmlConvert.VerifyXmlChars(value);
        }
        internal static void Nonnegative(decimal value) { if (value < 0m || value > 1000000000m) throw new ArgumentOutOfRangeException("value"); }
        internal static void Fraction(decimal value) { if (value < 0m || value > 1m) throw new ArgumentOutOfRangeException("value"); }
    }

    // Canonical XML is deliberately closed: unexpected attributes, nodes, or alternate encodings are rejected.
    public static class CaravanBridgeXmlCodec
    {
        private static string Number(decimal value) { return value.ToString("G29", CultureInfo.InvariantCulture); }
        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(RimWorld17CaravanFormationBridge state)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.ConformanceLevel = ConformanceLevel.Fragment;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("caravan"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("culture", state.CultureKey);
                w.WriteAttributeString("caravanSilver", Number(state.InitialCaravanSilver)); w.WriteAttributeString("marketSilver", Number(state.InitialMarketSilver));
                w.WriteAttributeString("weather", Number(state.Formation.WeatherPenalty)); w.WriteAttributeString("travel", Number(state.Formation.TravelDays)); w.WriteAttributeString("buffer", Number(state.Formation.SpoilageBufferDays));
                foreach (CaravanBridgePawn p in state.Formation.Pawns) { w.WriteStartElement("pawn"); w.WriteAttributeString("id", p.Id); w.WriteAttributeString("animal", p.PackAnimal ? "true" : "false"); w.WriteAttributeString("capacity", Number(p.Capacity)); w.WriteAttributeString("injury", Number(p.InjuryPenalty)); w.WriteAttributeString("nutrition", Number(p.NutritionPerDay)); w.WriteEndElement(); }
                foreach (CaravanBridgeItem i in state.Formation.Items) { w.WriteStartElement("item"); w.WriteAttributeString("id", i.Id); w.WriteAttributeString("count", Number(i.Count)); w.WriteAttributeString("mass", Number(i.UnitMass)); w.WriteAttributeString("nutrition", Number(i.UnitNutrition)); w.WriteAttributeString("spoil", i.SpoilsInDays.HasValue ? Number(i.SpoilsInDays.Value) : "never"); w.WriteEndElement(); }
                foreach (CaravanSettlementReceipt r in state.Receipts) { w.WriteStartElement("receipt"); w.WriteAttributeString("cause", r.CauseKey); w.WriteAttributeString("trade", r.TradeKey); w.WriteAttributeString("delta", Number(r.CaravanDelta)); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string payload)
        { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant(); }
        public static string Write(RimWorld17CaravanFormationBridge state)
        { if (state == null) throw new ArgumentNullException("state"); string payload = Payload(state); return "<bridge digest=\"" + Hash(payload) + "\">" + payload + "</bridge>"; }
        private static decimal Decimal(string text) { return decimal.Parse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture); }
        private static long Integer(string text) { return Int64.Parse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); }
        public static RimWorld17CaravanFormationBridge Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 8000000) throw new ArgumentException("XML too large.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 8000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "bridge" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid bridge.");
            XmlElement data = (XmlElement)root.FirstChild;
            if (data.Name != "caravan" || data.GetAttribute("version") != "1") throw new FormatException("Invalid version.");
            List<CaravanBridgePawn> pawns = new List<CaravanBridgePawn>(); List<CaravanBridgeItem> items = new List<CaravanBridgeItem>(); List<XmlElement> entries = new List<XmlElement>();
            foreach (XmlNode node in data.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Invalid node.");
                if (e.Name == "pawn") { string animal = e.GetAttribute("animal"); if (animal != "true" && animal != "false") throw new FormatException("Invalid animal."); pawns.Add(new CaravanBridgePawn(e.GetAttribute("id"), animal == "true", Decimal(e.GetAttribute("capacity")), Decimal(e.GetAttribute("injury")), Decimal(e.GetAttribute("nutrition")))); }
                else if (e.Name == "item") { string spoil = e.GetAttribute("spoil"); long count = Integer(e.GetAttribute("count")); if (count > Int32.MaxValue || count < Int32.MinValue) throw new FormatException("Invalid count."); items.Add(new CaravanBridgeItem(e.GetAttribute("id"), (int)count, Decimal(e.GetAttribute("mass")), Decimal(e.GetAttribute("nutrition")), spoil == "never" ? (decimal?)null : Decimal(spoil))); }
                else if (e.Name == "receipt") entries.Add(e); else throw new FormatException("Invalid element.");
            }
            CaravanBridgeFormation formation = new CaravanBridgeFormation(pawns, items, Decimal(data.GetAttribute("weather")), Decimal(data.GetAttribute("travel")), Decimal(data.GetAttribute("buffer")));
            RimWorld17CaravanFormationBridge state = new RimWorld17CaravanFormationBridge(formation, data.GetAttribute("culture"), Integer(data.GetAttribute("caravanSilver")), Integer(data.GetAttribute("marketSilver")));
            HashSet<string> causes = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlElement entry in entries) { if (!causes.Add(entry.GetAttribute("cause"))) throw new FormatException("Duplicate cause."); state.Settle(entry.GetAttribute("cause"), entry.GetAttribute("trade"), Integer(entry.GetAttribute("delta"))); }
            if (!String.Equals(Write(state), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt XML.");
            return state;
        }
    }
}
