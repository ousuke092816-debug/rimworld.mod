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
    public enum SiegeAttackerKind { HostileNation = 1, ReductionSwarm = 2 }
    public enum EvacuationConvoyStatus { InTransit = 1, Arrived = 2, Aborted = 3 }

    // FoundingTier is an independent baseline: damage and rebuilding never rewrite it.
    public sealed class SiegeCity
    {
        public string Id { get; internal set; }
        public string OwnerId { get; internal set; }
        public int FoundingTier { get; internal set; }
        public int InfrastructureTier { get; internal set; }
        public long Population { get; internal set; }
        public int DefenseRating { get; internal set; }
        public int GarrisonStrength { get; internal set; }
        public int WallIntegrity { get; internal set; }
        public int SupplyIntegrity { get; internal set; }
        public int Pressure { get; internal set; }
        public SiegeAttackerKind AttackerKind { get; internal set; }
        public string AttackerId { get; internal set; }
        public bool UnderSiege { get; internal set; }
        public bool Captured { get; internal set; }
        public bool HasBeenReclaimed { get; internal set; }
    }
    public sealed class EvacuationConvoy
    {
        public string Id { get; internal set; }
        public string OriginId { get; internal set; }
        public string RefugeId { get; internal set; }
        public long Population { get; internal set; }
        public EvacuationConvoyStatus Status { get; internal set; }
    }
    public sealed class SiegeDamageRecord
    {
        public string CityId { get; internal set; }
        public int PreviousTier { get; internal set; }
        public int RemainingTier { get; internal set; }
    }
    public sealed class ReconstructionOrder
    {
        public string Id { get; internal set; }
        public string CityId { get; internal set; }
        public int TargetTier { get; internal set; }
        public long Materials { get; internal set; }
        public long Silver { get; internal set; }
        public int Days { get; internal set; }
        public bool Completed { get; internal set; }
        public bool Cancelled { get; internal set; }
    }
    internal sealed class SiegeCommand
    {
        internal string Kind, A, B, C;
        internal long X, Y, Z, W;
        internal SiegeCommand(string kind, string a, string b, string c, long x, long y, long z, long w)
        { Kind = kind; A = a; B = b; C = c; X = x; Y = y; Z = z; W = w; }
    }

    // An explicit, replayable ledger. Costs and siege ratings are caller-supplied planning inputs.
    public sealed class CitySiegeEvacuationAndRebuildModel
    {
        private readonly Dictionary<string, SiegeCity> cities = new Dictionary<string, SiegeCity>(StringComparer.Ordinal);
        private readonly Dictionary<string, EvacuationConvoy> convoys = new Dictionary<string, EvacuationConvoy>(StringComparer.Ordinal);
        private readonly Dictionary<string, ReconstructionOrder> orders = new Dictionary<string, ReconstructionOrder>(StringComparer.Ordinal);
        private readonly List<SiegeDamageRecord> damage = new List<SiegeDamageRecord>();
        private readonly List<SiegeCommand> journal = new List<SiegeCommand>();
        private readonly Dictionary<string, SiegeCommand> resolutions = new Dictionary<string, SiegeCommand>(StringComparer.Ordinal);
        internal IList<SiegeCommand> Journal { get { return journal.AsReadOnly(); } }
        public IList<SiegeDamageRecord> DamageRecords { get { return damage.AsReadOnly(); } }
        public SiegeCity GetCity(string id) { return cities[id]; }
        public EvacuationConvoy GetConvoy(string id) { return convoys[id]; }
        public ReconstructionOrder GetOrder(string id) { return orders[id]; }
        private static void Id(string value) { if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("A nonempty identifier is required"); }
        private static int Number(long value, int min, int max) { if (value < min || value > max) throw new ArgumentOutOfRangeException("value"); return (int)value; }
        private void Add(SiegeCommand command)
        {
            if (command.Kind == "reroute" || command.Kind == "return")
            {
                Id(command.C); SiegeCommand old;
                if (resolutions.TryGetValue(command.C, out old))
                {
                    if (old.Kind == command.Kind && old.A == command.A && old.B == command.B && old.X == command.X && old.Y == command.Y && old.Z == command.Z && old.W == command.W) return;
                    throw new InvalidOperationException("Conflicting convoy resolution cause");
                }
                Apply(command); resolutions.Add(command.C, command); journal.Add(command); return;
            }
            Apply(command); journal.Add(command);
        }
        public void AddCity(string id, string ownerId, int foundingTier, long population)
        { Add(new SiegeCommand("city", id, ownerId, "", foundingTier, population, 0, 0)); }
        public void BeginSiege(string cityId, SiegeAttackerKind kind, string attackerId, int defenseRating, int garrisonStrength, int wallIntegrity, int supplyIntegrity, int pressure)
        {
            // Pack the fifth rating into a second, independently validated operation.
            if (pressure < 0) throw new ArgumentOutOfRangeException("pressure");
            SiegeCity city = cities[cityId];
            if (city.UnderSiege || city.Captured) throw new InvalidOperationException("City is unavailable");
            Id(attackerId); if (!Enum.IsDefined(typeof(SiegeAttackerKind), kind)) throw new ArgumentOutOfRangeException("kind");
            if (kind == SiegeAttackerKind.HostileNation && city.OwnerId == attackerId) throw new InvalidOperationException("Attacker is owner");
            Number(defenseRating, 0, Int32.MaxValue); Number(garrisonStrength, 0, Int32.MaxValue); Number(wallIntegrity, 0, 100); Number(supplyIntegrity, 0, 100);
            Add(new SiegeCommand("siege", cityId, attackerId, ((int)kind).ToString(CultureInfo.InvariantCulture), defenseRating, garrisonStrength, wallIntegrity, supplyIntegrity));
            Add(new SiegeCommand("pressure", cityId, "", "", pressure, 0, 0, 0));
        }
        public void UpdateSiege(string cityId, int defenseRating, int garrisonStrength, int wallIntegrity, int supplyIntegrity, int pressure)
        {
            if (pressure < 0) throw new ArgumentOutOfRangeException("pressure");
            if (!cities[cityId].UnderSiege) throw new InvalidOperationException("City is not besieged");
            Number(defenseRating, 0, Int32.MaxValue); Number(garrisonStrength, 0, Int32.MaxValue); Number(wallIntegrity, 0, 100); Number(supplyIntegrity, 0, 100);
            Add(new SiegeCommand("ratings", cityId, "", "", defenseRating, garrisonStrength, wallIntegrity, supplyIntegrity));
            Add(new SiegeCommand("pressure", cityId, "", "", pressure, 0, 0, 0));
        }
        public void DispatchConvoy(string convoyId, string originId, string refugeId, long population)
        { Add(new SiegeCommand("dispatch", convoyId, originId, refugeId, population, 0, 0, 0)); }
        public void ArriveConvoy(string convoyId) { Add(new SiegeCommand("arrive", convoyId, "", "", 0, 0, 0, 0)); }
        public void RerouteConvoy(string convoyId, string newRefugeCityId, string causeKey, int tick)
        { Add(new SiegeCommand("reroute", convoyId, newRefugeCityId, causeKey, tick, 0, 0, 0)); }
        public void ReturnConvoyToOriginOrAbort(string convoyId, string causeKey, bool returnToOrigin, int tick)
        { Add(new SiegeCommand("return", convoyId, "", causeKey, tick, returnToOrigin ? 1 : 0, 0, 0)); }
        public void CaptureCity(string cityId, int remainingTier) { Add(new SiegeCommand("capture", cityId, "", "", remainingTier, 0, 0, 0)); }
        public void ReclaimCity(string cityId) { Add(new SiegeCommand("reclaim", cityId, "", "", 0, 0, 0, 0)); }
        public void CreateReconstructionOrder(string id, string cityId, int targetTier, long materials, long silver, int days)
        { Add(new SiegeCommand("order", id, cityId, "", targetTier, materials, silver, days)); }
        public void CompleteReconstructionOrder(string id, long materials, long silver, int days)
        { Add(new SiegeCommand("complete", id, "", "", materials, silver, days, 0)); }
        public void CancelReconstructionOrder(string id) { Add(new SiegeCommand("cancel", id, "", "", 0, 0, 0, 0)); }
        public long TotalPopulation
        {
            get { long total = 0; foreach (SiegeCity city in cities.Values) total = checked(total + city.Population); foreach (EvacuationConvoy convoy in convoys.Values) if (convoy.Status != EvacuationConvoyStatus.Arrived) total = checked(total + convoy.Population); return total; }
        }
        internal void Replay(SiegeCommand command) { Add(command); }
        private void Apply(SiegeCommand c)
        {
            SiegeCity city; EvacuationConvoy convoy; ReconstructionOrder order;
            switch (c.Kind)
            {
                case "city":
                    Id(c.A); Id(c.B); if (c.C != "" || c.Z != 0 || c.W != 0 || c.Y < 0 || cities.ContainsKey(c.A)) throw new InvalidOperationException("Invalid city");
                    int tier = Number(c.X, 1, 4); checked { long total = TotalPopulation + c.Y; if (total < 0) throw new OverflowException(); }
                    cities.Add(c.A, new SiegeCity { Id = c.A, OwnerId = c.B, FoundingTier = tier, InfrastructureTier = tier, Population = c.Y }); break;
                case "siege":
                    city = cities[c.A]; Id(c.B); int kind = Int32.Parse(c.C, CultureInfo.InvariantCulture);
                    if (city.UnderSiege || city.Captured || (c.C != "1" && c.C != "2") || (kind == 1 && city.OwnerId == c.B)) throw new InvalidOperationException("Invalid siege");
                    int defense = Number(c.X, 0, Int32.MaxValue), garrison = Number(c.Y, 0, Int32.MaxValue), walls = Number(c.Z, 0, 100), supplies = Number(c.W, 0, 100);
                    city.UnderSiege = true; city.AttackerKind = (SiegeAttackerKind)kind; city.AttackerId = c.B; city.DefenseRating = defense; city.GarrisonStrength = garrison; city.WallIntegrity = walls; city.SupplyIntegrity = supplies; city.Pressure = 0; break;
                case "ratings":
                    city = cities[c.A]; if (c.B != "" || c.C != "" || !city.UnderSiege) throw new InvalidOperationException("Invalid siege update");
                    defense = Number(c.X, 0, Int32.MaxValue); garrison = Number(c.Y, 0, Int32.MaxValue); walls = Number(c.Z, 0, 100); supplies = Number(c.W, 0, 100);
                    city.DefenseRating = defense; city.GarrisonStrength = garrison; city.WallIntegrity = walls; city.SupplyIntegrity = supplies; break;
                case "pressure":
                    city = cities[c.A]; if (c.B != "" || c.C != "" || c.Y != 0 || c.Z != 0 || c.W != 0 || !city.UnderSiege) throw new InvalidOperationException("Invalid pressure"); city.Pressure = Number(c.X, 0, Int32.MaxValue); break;
                case "dispatch":
                    Id(c.A); city = cities[c.B]; SiegeCity refuge = cities[c.C];
                    if (c.Y != 0 || c.Z != 0 || c.W != 0 || convoys.ContainsKey(c.A) || c.B == c.C || !city.UnderSiege || refuge.Captured || refuge.UnderSiege || c.X <= 0 || c.X > city.Population) throw new InvalidOperationException("Invalid convoy");
                    city.Population -= c.X; convoys.Add(c.A, new EvacuationConvoy { Id = c.A, OriginId = c.B, RefugeId = c.C, Population = c.X, Status = EvacuationConvoyStatus.InTransit }); break;
                case "arrive":
                    Empty(c); convoy = convoys[c.A]; refuge = cities[convoy.RefugeId];
                    if (convoy.Status != EvacuationConvoyStatus.InTransit || refuge.Captured || refuge.UnderSiege) throw new InvalidOperationException("Convoy cannot arrive");
                    long newPopulation = checked(refuge.Population + convoy.Population); refuge.Population = newPopulation; convoy.Status = EvacuationConvoyStatus.Arrived; break;
                case "reroute":
                    Id(c.A); Id(c.B); Id(c.C); Number(c.X, 0, Int32.MaxValue);
                    if (c.Y != 0 || c.Z != 0 || c.W != 0) throw new InvalidOperationException("Invalid reroute");
                    convoy = convoys[c.A]; refuge = cities[c.B];
                    if ((convoy.Status != EvacuationConvoyStatus.InTransit && convoy.Status != EvacuationConvoyStatus.Aborted) || refuge.Captured || refuge.UnderSiege) throw new InvalidOperationException("Invalid refuge");
                    convoy.RefugeId = c.B; convoy.Status = EvacuationConvoyStatus.InTransit; break;
                case "return":
                    Id(c.A); Id(c.C); Number(c.X, 0, Int32.MaxValue);
                    if (c.B != "" || (c.Y != 0 && c.Y != 1) || c.Z != 0 || c.W != 0) throw new InvalidOperationException("Invalid convoy resolution");
                    convoy = convoys[c.A]; if (convoy.Status != EvacuationConvoyStatus.InTransit) throw new InvalidOperationException("Convoy is not in transit");
                    if (c.Y == 0) { convoy.Status = EvacuationConvoyStatus.Aborted; break; }
                    city = cities[convoy.OriginId]; if (city.Captured || city.UnderSiege) throw new InvalidOperationException("Origin is unavailable");
                    newPopulation = checked(city.Population + convoy.Population); city.Population = newPopulation; convoy.RefugeId = convoy.OriginId; convoy.Status = EvacuationConvoyStatus.Arrived; break;
                case "capture":
                    city = cities[c.A]; if (c.B != "" || c.C != "" || c.Y != 0 || c.Z != 0 || c.W != 0 || !city.UnderSiege) throw new InvalidOperationException("Invalid capture");
                    tier = Number(c.X, 0, city.InfrastructureTier); damage.Add(new SiegeDamageRecord { CityId = c.A, PreviousTier = city.InfrastructureTier, RemainingTier = tier });
                    city.InfrastructureTier = tier; city.UnderSiege = false; city.Captured = true; break;
                case "reclaim":
                    Empty(c); city = cities[c.A]; if (!city.Captured) throw new InvalidOperationException("City is not captured"); city.Captured = false; city.HasBeenReclaimed = true; city.AttackerId = null; city.Pressure = 0; break;
                case "order":
                    Id(c.A); city = cities[c.B]; if (c.C != "" || orders.ContainsKey(c.A) || !city.HasBeenReclaimed || city.Captured || city.UnderSiege || c.Y < 0 || c.Z < 0 || c.W <= 0) throw new InvalidOperationException("Invalid order");
                    tier = Number(c.X, 1, 4); if (tier != city.InfrastructureTier + 1 || tier > city.FoundingTier) throw new InvalidOperationException("Reconstruction must be staged");
                    foreach (ReconstructionOrder existing in orders.Values) if (existing.CityId == c.B && !existing.Completed && !existing.Cancelled) throw new InvalidOperationException("An order is already pending");
                    orders.Add(c.A, new ReconstructionOrder { Id = c.A, CityId = c.B, TargetTier = tier, Materials = c.Y, Silver = c.Z, Days = Number(c.W, 1, Int32.MaxValue) }); break;
                case "complete":
                    if (c.B != "" || c.C != "" || c.W != 0) throw new InvalidOperationException("Invalid completion"); order = orders[c.A]; city = cities[order.CityId];
                    if (order.Completed || order.Cancelled || city.Captured || city.UnderSiege || order.TargetTier != city.InfrastructureTier + 1 || c.X != order.Materials || c.Y != order.Silver || c.Z < order.Days) throw new InvalidOperationException("Order requirements not met");
                    order.Completed = true; city.InfrastructureTier = order.TargetTier; break;
                case "cancel":
                    Empty(c); order = orders[c.A]; if (order.Completed || order.Cancelled) throw new InvalidOperationException("Order is closed"); order.Cancelled = true; break;
                default: throw new InvalidOperationException("Unknown operation");
            }
        }
        private static void Empty(SiegeCommand c) { if (c.B != "" || c.C != "" || c.X != 0 || c.Y != 0 || c.Z != 0 || c.W != 0) throw new InvalidOperationException("Unexpected operation data"); }
    }

    public static class CitySiegeRebuildXmlCodec
    {
        private static readonly string[] Attributes = { "kind", "a", "b", "c", "x", "y", "z", "w" };
        private static string N(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(CitySiegeEvacuationAndRebuildModel model)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize };
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("operations");
                foreach (SiegeCommand c in model.Journal)
                {
                    w.WriteStartElement("operation"); string[] values = { c.Kind, c.A, c.B, c.C, N(c.X), N(c.Y), N(c.Z), N(c.W) };
                    for (int i = 0; i < Attributes.Length; i++) w.WriteAttributeString(Attributes[i], values[i]);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string StateDigest(CitySiegeEvacuationAndRebuildModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(model))); StringBuilder b = new StringBuilder(); foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public static string Serialize(CitySiegeEvacuationAndRebuildModel model)
        { return "<citySiegeRebuild version=\"1\" digest=\"" + StateDigest(model) + "\">" + Payload(model) + "</citySiegeRebuild>"; }
        public static CitySiegeEvacuationAndRebuildModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 10000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (doc.ChildNodes.Count != 1 || root == null || root.Name != "citySiegeRebuild" || root.Attributes.Count != 2 || root.GetAttribute("version") != "1" || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid root");
            XmlElement operations = root.FirstChild as XmlElement;
            if (operations == null || operations.Name != "operations" || operations.Attributes.Count != 0) throw new FormatException("Invalid operations");
            CitySiegeEvacuationAndRebuildModel model = new CitySiegeEvacuationAndRebuildModel();
            foreach (XmlNode node in operations.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "operation" || e.Attributes.Count != Attributes.Length || e.HasChildNodes) throw new FormatException("Invalid operation");
                foreach (string attr in Attributes) if (!e.HasAttribute(attr)) throw new FormatException("Missing attribute");
                long[] numbers = new long[4]; for (int i = 0; i < 4; i++) { string value = e.GetAttribute(Attributes[i + 4]); if (!Int64.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out numbers[i]) || N(numbers[i]) != value) throw new FormatException("Invalid number"); }
                model.Replay(new SiegeCommand(e.GetAttribute("kind"), e.GetAttribute("a"), e.GetAttribute("b"), e.GetAttribute("c"), numbers[0], numbers[1], numbers[2], numbers[3]));
            }
            if (root.GetAttribute("digest") != StateDigest(model)) throw new FormatException("State digest mismatch");
            return model;
        }
    }
}
