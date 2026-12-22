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
    public enum CaravanRiskTier { Safe, Caution, HighRisk, Blocked }
    public enum CaravanBiome { Temperate, Desert, ExtremeDesert, Tundra, IceSheet, Other }
    public enum CaravanSeason { Spring, Summer, Autumn, Winter }
    public enum CaravanSwarmThreat { None, Low, Moderate, High, Impassable }

    public sealed class CaravanRouteSegment
    {
        public int Tile { get; private set; }
        public decimal TravelDays { get; private set; }
        public CaravanBiome Biome { get; private set; }
        public CaravanSeason Season { get; private set; }
        public CaravanSwarmThreat SwarmThreat { get; private set; }
        public CaravanRouteSegment(int tile, decimal travelDays, CaravanBiome biome, CaravanSeason season, CaravanSwarmThreat swarmThreat)
        {
            if (tile < 0 || travelDays <= 0 || travelDays > 1000) throw new ArgumentOutOfRangeException("tile");
            if (!Enum.IsDefined(typeof(CaravanBiome), biome) || !Enum.IsDefined(typeof(CaravanSeason), season) || !Enum.IsDefined(typeof(CaravanSwarmThreat), swarmThreat)) throw new ArgumentException("Invalid route category.");
            Tile = tile; TravelDays = travelDays; Biome = biome; Season = season; SwarmThreat = swarmThreat;
        }
    }

    // Ration days represent days of food for the entire party, including animals.
    // Carry capacity and cargo include all packed items, including rations and supplies.
    public sealed class CaravanManifest
    {
        public int Escorts { get; private set; }
        public int NonCombatants { get; private set; }
        public int PackAnimals { get; private set; }
        public decimal CarryCapacity { get; private set; }
        public decimal CargoMass { get; private set; }
        public decimal RationDays { get; private set; }
        public int MedicalSupplies { get; private set; }
        public decimal Silver { get; private set; }
        public ReadOnlyCollection<CaravanRouteSegment> Route { get; private set; }
        public CaravanManifest(int escorts, int nonCombatants, int packAnimals, decimal carryCapacity, decimal cargoMass, decimal rationDays, int medicalSupplies, decimal silver, IEnumerable<CaravanRouteSegment> route)
        {
            if (escorts < 0 || nonCombatants < 0 || packAnimals < 0 || escorts > 100000 || nonCombatants > 100000 || packAnimals > 100000 || medicalSupplies < 0 || carryCapacity < 0 || cargoMass < 0 || rationDays < 0 || silver < 0 || carryCapacity > 1000000000m || cargoMass > 1000000000m || rationDays > 1000000m || silver > 1000000000m) throw new ArgumentOutOfRangeException("manifest");
            if (route == null) throw new ArgumentNullException("route");
            List<CaravanRouteSegment> copy = new List<CaravanRouteSegment>();
            foreach (CaravanRouteSegment segment in route) { if (segment == null || copy.Count >= 10000) throw new ArgumentException("Invalid route."); copy.Add(segment); }
            Escorts = escorts; NonCombatants = nonCombatants; PackAnimals = packAnimals; CarryCapacity = carryCapacity; CargoMass = cargoMass; RationDays = rationDays; MedicalSupplies = medicalSupplies; Silver = silver; Route = copy.AsReadOnly();
        }
    }

    public sealed class CaravanChecklistItem
    {
        public string Code { get; private set; }
        public bool Blocking { get; private set; }
        public string English { get; private set; }
        public string Japanese { get; private set; }
        internal CaravanChecklistItem(string code, bool blocking, string english, string japanese) { Code = code; Blocking = blocking; English = english; Japanese = japanese; }
    }

    public sealed class CaravanDispatchReceipt
    {
        public CaravanManifest Manifest { get; private set; }
        public decimal SpareCarryCapacity { get; private set; }
        // Escort share of human travelers; zero when there are no humans.
        public decimal EscortSafetyRatio { get; private set; }
        public decimal EstimatedTravelDays { get; private set; }
        public decimal MinimumFoodReserveDays { get; private set; }
        public decimal FoodReserveMargin { get; private set; }
        public CaravanRiskTier RiskTier { get; private set; }
        public ReadOnlyCollection<CaravanChecklistItem> Checklist { get; private set; }
        public string StateDigest { get; private set; }
        internal CaravanDispatchReceipt(CaravanManifest manifest, decimal spare, decimal ratio, decimal travel, decimal minimum, CaravanRiskTier risk, List<CaravanChecklistItem> checklist)
        { Manifest = manifest; SpareCarryCapacity = spare; EscortSafetyRatio = ratio; EstimatedTravelDays = travel; MinimumFoodReserveDays = minimum; FoodReserveMargin = manifest.RationDays - minimum; RiskTier = risk; Checklist = checklist.AsReadOnly(); StateDigest = CaravanFormationXmlCodec.Digest(manifest); }
    }

    public static class CaravanFormationAndRouteRiskModel
    {
        public static CaravanDispatchReceipt Evaluate(CaravanManifest manifest)
        {
            if (manifest == null) throw new ArgumentNullException("manifest");
            decimal travel = 0m, required = 1m; CaravanSwarmThreat worst = CaravanSwarmThreat.None;
            foreach (CaravanRouteSegment s in manifest.Route)
            {
                travel += s.TravelDays;
                // Winter and desert each add 25% to that segment's food requirement.
                decimal factor = 1m + (s.Season == CaravanSeason.Winter ? 0.25m : 0m) + ((s.Biome == CaravanBiome.Desert || s.Biome == CaravanBiome.ExtremeDesert) ? 0.25m : 0m);
                required += s.TravelDays * factor;
                if (s.SwarmThreat > worst) worst = s.SwarmThreat;
            }
            decimal spare = manifest.CarryCapacity - manifest.CargoMass;
            int people = manifest.Escorts + manifest.NonCombatants;
            decimal ratio = people == 0 ? 0m : (decimal)manifest.Escorts / people;
            List<CaravanChecklistItem> items = new List<CaravanChecklistItem>();
            if (people == 0) Add(items, "no_people", true, "Add at least one traveler.", "出発する人を1人以上追加してください。");
            if (manifest.Route.Count == 0) Add(items, "no_route", true, "Choose a route before departure.", "出発前に経路を選んでください。");
            if (spare < 0) Add(items, "overloaded", true, "Reduce cargo or add carrying capacity.", "荷物を減らすか運搬力を増やしてください。");
            if (manifest.RationDays < required) Add(items, "food_shortage", true, "Pack enough food for the route and one reserve day.", "経路と予備1日分に足りる食料を積んでください。");
            if (worst == CaravanSwarmThreat.Impassable) Add(items, "route_blocked", true, "Choose a route without an impassable swarm.", "通行不能な群れを避ける経路を選んでください。");
            if (manifest.Escorts == 0 && people > 0) Add(items, "no_escort", true, "Add an escort to protect the travelers.", "同行者を守る護衛を追加してください。");
            else if (ratio < 0.5m && people > 0) Add(items, "few_escorts", false, "Consider adding escorts; fewer than half the travelers can fight.", "護衛は旅行者の半数未満です。増員を検討してください。");
            if (manifest.MedicalSupplies == 0) Add(items, "no_medicine", false, "Pack medical supplies for injuries.", "けがに備えて医療品を積んでください。");
            if (manifest.RationDays >= required && manifest.RationDays < required + 1m) Add(items, "low_reserve", false, "Consider packing one more day of food.", "食料をもう1日分追加することを検討してください。");
            if (worst >= CaravanSwarmThreat.Moderate && worst < CaravanSwarmThreat.Impassable) Add(items, "swarm", false, "The route has a swarm threat; consider a safer route.", "経路に群れの脅威があります。安全な経路を検討してください。");
            CaravanRiskTier tier = CaravanRiskTier.Safe;
            foreach (CaravanChecklistItem item in items) if (item.Blocking) tier = CaravanRiskTier.Blocked;
            if (tier != CaravanRiskTier.Blocked)
            {
                if (worst == CaravanSwarmThreat.High || manifest.Escorts == 0) tier = CaravanRiskTier.HighRisk;
                else if (items.Count > 0) tier = CaravanRiskTier.Caution;
            }
            return new CaravanDispatchReceipt(manifest, spare, ratio, travel, required, tier, items);
        }
        private static void Add(List<CaravanChecklistItem> items, string code, bool blocking, string en, string ja) { items.Add(new CaravanChecklistItem(code, blocking, en, ja)); }
    }

    // Versioned, closed XML schema. The digest covers canonical manifest XML;
    // all derived receipt fields are recomputed rather than trusted from input.
    public static class CaravanFormationXmlCodec
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static string N(decimal n) { return n.ToString("0.############################", Inv); }
        private static string N(int n) { return n.ToString(Inv); }
        private static string Canonical(CaravanManifest m)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("Caravan"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("escorts", N(m.Escorts)); w.WriteAttributeString("nonCombatants", N(m.NonCombatants)); w.WriteAttributeString("packAnimals", N(m.PackAnimals)); w.WriteAttributeString("carryCapacity", N(m.CarryCapacity)); w.WriteAttributeString("cargoMass", N(m.CargoMass)); w.WriteAttributeString("rationDays", N(m.RationDays)); w.WriteAttributeString("medicalSupplies", N(m.MedicalSupplies)); w.WriteAttributeString("silver", N(m.Silver));
                foreach (CaravanRouteSegment s in m.Route) { w.WriteStartElement("Segment"); w.WriteAttributeString("tile", N(s.Tile)); w.WriteAttributeString("travelDays", N(s.TravelDays)); w.WriteAttributeString("biome", s.Biome.ToString()); w.WriteAttributeString("season", s.Season.ToString()); w.WriteAttributeString("swarm", s.SwarmThreat.ToString()); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        internal static string Digest(CaravanManifest m)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Canonical(m));
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(bytes); StringBuilder b = new StringBuilder(64); foreach (byte v in hash) b.Append(v.ToString("x2", Inv)); return b.ToString(); }
        }
        public static string Serialize(CaravanDispatchReceipt receipt)
        {
            if (receipt == null) throw new ArgumentNullException("receipt");
            return "<CaravanReceipt digest=\"" + receipt.StateDigest + "\">" + Canonical(receipt.Manifest) + "</CaravanReceipt>";
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
        }
        private static int Int(XmlElement e, string name) { int n; if (!Int32.TryParse(e.GetAttribute(name), NumberStyles.None, Inv, out n) || N(n) != e.GetAttribute(name)) throw new FormatException("Invalid integer: " + name); return n; }
        private static decimal Dec(XmlElement e, string name) { decimal n; if (!Decimal.TryParse(e.GetAttribute(name), NumberStyles.AllowDecimalPoint, Inv, out n) || N(n) != e.GetAttribute(name)) throw new FormatException("Invalid decimal: " + name); return n; }
        private static T Category<T>(XmlElement e, string name) where T : struct
        {
            string value = e.GetAttribute(name); T result;
            if (!Enum.TryParse<T>(value, false, out result) || !Enum.IsDefined(typeof(T), result) || result.ToString() != value) throw new FormatException("Invalid category: " + name);
            return result;
        }
        public static CaravanDispatchReceipt Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            if (doc.ChildNodes.Count != 1 || doc.DocumentElement == null || doc.DocumentElement.Name != "CaravanReceipt") throw new FormatException("Invalid receipt.");
            XmlElement root = doc.DocumentElement; Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement) || root.FirstChild.Name != "Caravan") throw new FormatException("Invalid manifest.");
            XmlElement m = (XmlElement)root.FirstChild; Attributes(m, "version", "escorts", "nonCombatants", "packAnimals", "carryCapacity", "cargoMass", "rationDays", "medicalSupplies", "silver");
            if (m.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<CaravanRouteSegment> route = new List<CaravanRouteSegment>();
            foreach (XmlNode node in m.ChildNodes)
            {
                XmlElement s = node as XmlElement; if (s == null || s.Name != "Segment" || s.HasChildNodes || route.Count >= 10000) throw new FormatException("Invalid segment.");
                Attributes(s, "tile", "travelDays", "biome", "season", "swarm");
                route.Add(new CaravanRouteSegment(Int(s, "tile"), Dec(s, "travelDays"), Category<CaravanBiome>(s, "biome"), Category<CaravanSeason>(s, "season"), Category<CaravanSwarmThreat>(s, "swarm")));
            }
            CaravanManifest manifest = new CaravanManifest(Int(m, "escorts"), Int(m, "nonCombatants"), Int(m, "packAnimals"), Dec(m, "carryCapacity"), Dec(m, "cargoMass"), Dec(m, "rationDays"), Int(m, "medicalSupplies"), Dec(m, "silver"), route);
            CaravanDispatchReceipt receipt = CaravanFormationAndRouteRiskModel.Evaluate(manifest);
            if (!String.Equals(root.GetAttribute("digest"), receipt.StateDigest, StringComparison.Ordinal)) throw new FormatException("State digest mismatch.");
            return receipt;
        }
    }
}
