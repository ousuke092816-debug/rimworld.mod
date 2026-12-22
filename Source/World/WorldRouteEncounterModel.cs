using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    // Standalone planning policy; the caller supplies tile connectivity and relations.
    public enum RouteTerritory { Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark, SwarmBorderland }
    public enum RouteRelation { Allied, Neutral, Hostile }
    public enum RouteEncounter { FriendlyPatrol, MerchantSwap, TollCheckpoint, WeatherDelay, SwarmSkirmish }

    public sealed class WorldRouteLeg
    {
        public int FromTile { get; private set; }
        public int ToTile { get; private set; }
        public RouteTerritory Territory { get; private set; }
        public RouteRelation Relation { get; private set; }
        public bool Occupied { get; private set; }
        public int NeutralToll { get; private set; }
        public WorldRouteLeg(int fromTile, int toTile, RouteTerritory territory, RouteRelation relation, bool occupied, int neutralToll)
        {
            if (fromTile < 0 || toTile < 0 || fromTile == toTile) throw new ArgumentException("Invalid tiles");
            if (!Enum.IsDefined(typeof(RouteTerritory), territory) || !Enum.IsDefined(typeof(RouteRelation), relation)) throw new ArgumentException("Invalid territory or relation");
            if (neutralToll < 0 || neutralToll > 1000000000 || (relation != RouteRelation.Neutral && neutralToll != 0)) throw new ArgumentException("Invalid toll");
            FromTile = fromTile; ToTile = toTile; Territory = territory; Relation = relation; Occupied = occupied; NeutralToll = neutralToll;
        }
    }

    public sealed class WorldRouteReceipt
    {
        public int LegIndex { get; internal set; }
        public string CauseKey { get; internal set; }
        public bool BypassedOccupation { get; internal set; }
        public RouteEncounter Encounter { get; internal set; }
        public int TollPaid { get; internal set; }
        public bool TradeCompleted { get; internal set; }
        public int AmbushRiskPercent { get; internal set; }
        public bool Ambushed { get; internal set; }
        public int DelayDays { get; internal set; }
    }

    public sealed class WorldRouteEncounterModel
    {
        private readonly List<WorldRouteLeg> legs;
        private readonly List<WorldRouteReceipt> receipts = new List<WorldRouteReceipt>();
        private readonly Dictionary<string, WorldRouteReceipt> causes = new Dictionary<string, WorldRouteReceipt>(StringComparer.Ordinal);
        private readonly int initialSilver, initialCargo, initialMarketSilver, initialMarketCargo;
        public int Seed { get; private set; }
        public long Silver { get; private set; }
        public long Cargo { get; private set; }
        public long MarketSilver { get; private set; }
        public long MarketCargo { get; private set; }
        public long TreasurySilver { get; private set; }
        public int NextLegIndex { get { return receipts.Count; } }
        public bool Complete { get { return NextLegIndex == legs.Count; } }
        public IList<WorldRouteLeg> Legs { get { return legs.AsReadOnly(); } }
        public IList<WorldRouteReceipt> Receipts { get { return receipts.AsReadOnly(); } }
        public string StateDigest { get { return WorldRouteEncounterXmlCodec.Digest(this); } }
        internal int InitialSilver { get { return initialSilver; } }
        internal int InitialCargo { get { return initialCargo; } }
        internal int InitialMarketSilver { get { return initialMarketSilver; } }
        internal int InitialMarketCargo { get { return initialMarketCargo; } }

        public WorldRouteEncounterModel(int seed, IEnumerable<WorldRouteLeg> route, int silver, int cargo, int marketSilver, int marketCargo)
        {
            if (route == null) throw new ArgumentNullException("route");
            if (silver < 0 || cargo < 0 || marketSilver < 0 || marketCargo < 0 || silver > 1000000000 || cargo > 1000000000 || marketSilver > 1000000000 || marketCargo > 1000000000) throw new ArgumentOutOfRangeException("silver");
            legs = new List<WorldRouteLeg>();
            foreach (WorldRouteLeg leg in route)
            {
                if (leg == null || legs.Count >= 10000 || (legs.Count > 0 && legs[legs.Count - 1].ToTile != leg.FromTile)) throw new ArgumentException("Invalid or disconnected route");
                legs.Add(leg);
            }
            if (legs.Count == 0) throw new ArgumentException("Route is empty");
            Seed = seed; initialSilver = silver; initialCargo = cargo; initialMarketSilver = marketSilver; initialMarketCargo = marketCargo;
            Silver = silver; Cargo = cargo; MarketSilver = marketSilver; MarketCargo = marketCargo;
        }
        public bool OccupiedBypassWarning { get { return !Complete && legs[NextLegIndex].Occupied; } }
        private uint Roll(int index, string domain)
        {
            string input = Seed.ToString(CultureInfo.InvariantCulture) + ":" + index.ToString(CultureInfo.InvariantCulture) + ":" + domain;
            using (SHA256 hash = SHA256.Create())
            {
                byte[] b = hash.ComputeHash(Encoding.UTF8.GetBytes(input));
                return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
            }
        }
        public WorldRouteReceipt ResolveLeg(int legIndex, string causeKey, bool bypassOccupation)
        {
            if (String.IsNullOrWhiteSpace(causeKey) || causeKey != causeKey.Trim() || causeKey.Length > 128) throw new ArgumentException("Invalid cause key");
            XmlConvert.VerifyXmlChars(causeKey);
            WorldRouteReceipt existing;
            if (causes.TryGetValue(causeKey, out existing))
            {
                if (existing.LegIndex != legIndex || existing.BypassedOccupation != bypassOccupation) throw new InvalidOperationException("Cause key conflicts with prior resolution");
                return existing;
            }
            if (legIndex != NextLegIndex || Complete) throw new InvalidOperationException("Leg must be next in route");
            WorldRouteLeg leg = legs[legIndex];
            if (leg.Occupied != bypassOccupation) throw new InvalidOperationException("Occupied territory requires an explicit bypass; bypass is only valid there");
            int toll = bypassOccupation ? 0 : leg.NeutralToll;
            if (Silver < toll) throw new InvalidOperationException("Insufficient silver for toll");
            RouteEncounter encounter = (RouteEncounter)(Roll(legIndex, "encounter") % 5);
            if (encounter == RouteEncounter.SwarmSkirmish && leg.Territory != RouteTerritory.SwarmBorderland) encounter = RouteEncounter.WeatherDelay;
            int risk = leg.Relation == RouteRelation.Hostile && !bypassOccupation ? 30 : 0;
            bool trade = encounter == RouteEncounter.MerchantSwap && Cargo > 0 && MarketSilver >= 2 && !bypassOccupation;
            WorldRouteReceipt receipt = new WorldRouteReceipt { LegIndex = legIndex, CauseKey = causeKey, BypassedOccupation = bypassOccupation, Encounter = encounter, TollPaid = toll, TradeCompleted = trade, AmbushRiskPercent = risk, Ambushed = risk > 0 && Roll(legIndex, "ambush") % 100 < risk, DelayDays = encounter == RouteEncounter.WeatherDelay ? 1 : 0 };
            Silver -= toll; TreasurySilver += toll;
            if (trade) { Cargo--; MarketCargo++; MarketSilver -= 2; Silver += 2; }
            receipts.Add(receipt); causes.Add(causeKey, receipt);
            return receipt;
        }
    }

    public static class WorldRouteEncounterXmlCodec
    {
        private static string N(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static void A(XmlWriter w, string name, object value) { w.WriteAttributeString(name, Convert.ToString(value, CultureInfo.InvariantCulture)); }
        private static string Payload(WorldRouteEncounterModel model)
        {
            StringBuilder s = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize };
            using (XmlWriter w = XmlWriter.Create(s, settings))
            {
                w.WriteStartElement("route"); A(w, "version", 1); A(w, "seed", model.Seed); A(w, "silver", model.InitialSilver); A(w, "cargo", model.InitialCargo); A(w, "marketSilver", model.InitialMarketSilver); A(w, "marketCargo", model.InitialMarketCargo);
                w.WriteStartElement("legs");
                foreach (WorldRouteLeg l in model.Legs) { w.WriteStartElement("leg"); A(w, "from", l.FromTile); A(w, "to", l.ToTile); A(w, "territory", (int)l.Territory); A(w, "relation", (int)l.Relation); A(w, "occupied", l.Occupied ? 1 : 0); A(w, "toll", l.NeutralToll); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("resolutions");
                foreach (WorldRouteReceipt r in model.Receipts) { w.WriteStartElement("resolution"); A(w, "index", r.LegIndex); A(w, "cause", r.CauseKey); A(w, "bypass", r.BypassedOccupation ? 1 : 0); A(w, "encounter", (int)r.Encounter); A(w, "toll", r.TollPaid); A(w, "trade", r.TradeCompleted ? 1 : 0); A(w, "risk", r.AmbushRiskPercent); A(w, "ambushed", r.Ambushed ? 1 : 0); A(w, "delay", r.DelayDays); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("balances"); A(w, "silver", model.Silver); A(w, "cargo", model.Cargo); A(w, "marketSilver", model.MarketSilver); A(w, "marketCargo", model.MarketCargo); A(w, "treasurySilver", model.TreasurySilver); w.WriteEndElement(); w.WriteEndElement();
            }
            return s.ToString();
        }
        public static string Digest(WorldRouteEncounterModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            using (SHA256 h = SHA256.Create()) { byte[] hash = h.ComputeHash(Encoding.UTF8.GetBytes(Payload(model))); StringBuilder s = new StringBuilder(64); foreach (byte b in hash) s.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return s.ToString(); }
        }
        public static string Serialize(WorldRouteEncounterModel model)
        {
            string payload = Payload(model);
            return "<worldRouteEncounter digest=\"" + Digest(model) + "\">" + payload + "</worldRouteEncounter>";
        }
        private static int IntAttr(XmlElement element, string name)
        {
            int n; string s = element.GetAttribute(name);
            if (!Int32.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n) || N(n) != s) throw new FormatException("Invalid " + name);
            return n;
        }
        private static bool BoolAttr(XmlElement element, string name) { int n = IntAttr(element, name); if (n != 0 && n != 1) throw new FormatException("Invalid boolean"); return n == 1; }
        public static WorldRouteEncounterModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 8000000) throw new FormatException("Route XML too large");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 8000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "worldRouteEncounter") throw new FormatException("Invalid root");
            XmlElement route = root.SelectSingleNode("route") as XmlElement;
            if (route == null || IntAttr(route, "version") != 1) throw new FormatException("Invalid route");
            List<WorldRouteLeg> legs = new List<WorldRouteLeg>();
            foreach (XmlNode node in route.SelectNodes("legs/leg")) { XmlElement e = (XmlElement)node; legs.Add(new WorldRouteLeg(IntAttr(e, "from"), IntAttr(e, "to"), (RouteTerritory)IntAttr(e, "territory"), (RouteRelation)IntAttr(e, "relation"), BoolAttr(e, "occupied"), IntAttr(e, "toll"))); }
            WorldRouteEncounterModel model = new WorldRouteEncounterModel(IntAttr(route, "seed"), legs, IntAttr(route, "silver"), IntAttr(route, "cargo"), IntAttr(route, "marketSilver"), IntAttr(route, "marketCargo"));
            foreach (XmlNode node in route.SelectNodes("resolutions/resolution")) { XmlElement e = (XmlElement)node; model.ResolveLeg(IntAttr(e, "index"), e.GetAttribute("cause"), BoolAttr(e, "bypass")); }
            if (!String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new FormatException("Route XML or digest does not match replay");
            return model;
        }
    }
}
