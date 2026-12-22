using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    public enum InfrastructureKind { Warehouse, Infirmary, Workshop, PerimeterWall, HeatingPlant, RelayTower }
    public enum InfrastructureSeason { Spring, Summer, Autumn, Winter }

    public sealed class InfrastructureDailyBalance
    {
        public int PowerDemand { get; internal set; }
        public int FuelDemand { get; internal set; }
        public int FuelConsumed { get; internal set; }
        public int FuelRemaining { get; internal set; }
        public bool PowerShortage { get; internal set; }
        public bool HeatingOperational { get; internal set; }
        public bool LowFuelAlert { get; internal set; }
        public bool HypothermiaAlert { get; internal set; }
    }

    internal sealed class InfrastructureEvent
    {
        internal string Op, Key, Arg;
        internal int A, B, C;
    }

    // One instance owns exactly one site's physical stock. Research flags are supplied
    // from the player's shared research state; they do not import physical inventory.
    public sealed class DelegatedInfrastructureAndFuelModel
    {
        public const string Steel = "Steel", Wood = "Wood", Fuel = "Fuel";
        private readonly int[] tiers = new int[6];
        private readonly int[] pending = new int[6];
        private readonly int[] remaining = new int[6];
        private readonly bool[] research = new bool[4];
        private readonly Dictionary<string, int> stock = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, InfrastructureEvent> causes = new Dictionary<string, InfrastructureEvent>(StringComparer.Ordinal);
        internal readonly List<InfrastructureEvent> Events = new List<InfrastructureEvent>();
        public string SiteId { get; private set; }
        public int Day { get; private set; }
        public string StateDigest { get { return DelegatedInfrastructureXmlCodec.StateDigest(this); } }

        public DelegatedInfrastructureAndFuelModel(string siteId) { Name(siteId); SiteId = siteId; }
        internal static void Name(string value)
        {
            if (String.IsNullOrWhiteSpace(value) || value.Length > 256) throw new ArgumentException("Invalid identifier.");
            XmlConvert.VerifyXmlChars(value);
        }
        private static int Index(InfrastructureKind kind)
        {
            int i = (int)kind; if (i < 0 || i >= 6) throw new ArgumentOutOfRangeException("kind"); return i;
        }
        public int Tier(InfrastructureKind kind) { return tiers[Index(kind)]; }
        public int PendingTier(InfrastructureKind kind) { return pending[Index(kind)]; }
        public int WorkerDaysRemaining(InfrastructureKind kind) { return remaining[Index(kind)]; }
        public int LocalStock(string item) { Name(item); int value; return stock.TryGetValue(item, out value) ? value : 0; }
        public bool HasResearch(int tier) { CheckTier(tier); return research[tier]; }
        private static void CheckTier(int tier) { if (tier < 1 || tier > 3) throw new ArgumentOutOfRangeException("tier"); }
        public static int SteelCost(int tier) { CheckTier(tier); return 20 * tier; }
        public static int WoodCost(int tier) { CheckTier(tier); return 10 * tier; }
        public static int WorkCost(int tier) { CheckTier(tier); return 3 * tier; }
        private bool Seen(InfrastructureEvent e)
        {
            Name(e.Key); InfrastructureEvent previous;
            if (!causes.TryGetValue(e.Key, out previous)) return false;
            if (previous.Op != e.Op || previous.Arg != e.Arg || previous.A != e.A || previous.B != e.B || previous.C != e.C)
                throw new InvalidOperationException("Cause key already belongs to another operation.");
            return true;
        }
        private void Record(InfrastructureEvent e) { causes.Add(e.Key, e); Events.Add(e); }
        private static InfrastructureEvent Event(string op, string key, string arg, int a, int b, int c)
        { return new InfrastructureEvent { Op = op, Key = key, Arg = arg, A = a, B = b, C = c }; }
        public void DeliverLocal(string causeKey, string item, int quantity)
        {
            if (item != Steel && item != Wood && item != Fuel) throw new ArgumentException("Unknown physical item.");
            if (quantity <= 0) throw new ArgumentOutOfRangeException("quantity");
            InfrastructureEvent e = Event("delivery", causeKey, item, quantity, 0, 0);
            if (Seen(e)) return;
            int value = checked(LocalStock(item) + quantity); stock[item] = value; Record(e);
        }
        public void SetSharedResearch(string causeKey, int tier, bool completed)
        {
            CheckTier(tier); InfrastructureEvent e = Event("research", causeKey, "", tier, completed ? 1 : 0, 0);
            if (Seen(e)) return; research[tier] = completed; Record(e);
        }
        public void StartUpgrade(string causeKey, InfrastructureKind kind, int tier)
        {
            int i = Index(kind); CheckTier(tier);
            InfrastructureEvent e = Event("upgrade", causeKey, "", i, tier, 0);
            if (Seen(e)) return;
            if (pending[i] != 0 || tier != tiers[i] + 1) throw new InvalidOperationException("Upgrade must be the next tier and no work may already be pending.");
            if (!research[tier]) throw new InvalidOperationException("Shared research is required.");
            int steel = SteelCost(tier), wood = WoodCost(tier);
            if (LocalStock(Steel) < steel || LocalStock(Wood) < wood) throw new InvalidOperationException("Insufficient local physical materials.");
            stock[Steel] = LocalStock(Steel) - steel; stock[Wood] = LocalStock(Wood) - wood;
            pending[i] = tier; remaining[i] = WorkCost(tier); Record(e);
        }
        public void WorkUpgrade(string causeKey, InfrastructureKind kind, int workerDays)
        {
            int i = Index(kind); if (workerDays <= 0) throw new ArgumentOutOfRangeException("workerDays");
            InfrastructureEvent e = Event("work", causeKey, "", i, workerDays, 0);
            if (Seen(e)) return;
            if (pending[i] == 0 || workerDays > remaining[i]) throw new InvalidOperationException("Work must fit an active upgrade.");
            remaining[i] -= workerDays;
            if (remaining[i] == 0) { tiers[i] = pending[i]; pending[i] = 0; }
            Record(e);
        }
        // Power is a caller-supplied daily capacity; no power is stored or generated here.
        // A heater uses 2 power and fuel units/tier/day, doubled in winter, plus
        // 1/tier below 0 C and another 1/tier below -20 C for each resource.
        // Fuel is spent only with sufficient power.
        public InfrastructureDailyBalance PreviewDay(InfrastructureSeason season, int ambientCelsius, int availablePower)
        {
            if (!Enum.IsDefined(typeof(InfrastructureSeason), season)) throw new ArgumentOutOfRangeException("season");
            if (ambientCelsius < -100 || ambientCelsius > 100 || availablePower < 0) throw new ArgumentOutOfRangeException("environment");
            int heater = tiers[(int)InfrastructureKind.HeatingPlant];
            int demand = heater * (2 * (season == InfrastructureSeason.Winter ? 2 : 1) + (ambientCelsius < 0 ? 1 : 0) + (ambientCelsius < -20 ? 1 : 0));
            int power = tiers[0] + tiers[1] * 2 + tiers[2] * 2 + demand + tiers[5];
            int fuel = LocalStock(Fuel); bool shortage = availablePower < power;
            int consumed = shortage ? 0 : Math.Min(fuel, demand);
            bool heating = heater > 0 && !shortage && consumed == demand;
            bool low = demand > 0 && fuel - consumed <= 2 * demand;
            return new InfrastructureDailyBalance { PowerDemand = power, FuelDemand = demand, FuelConsumed = consumed, FuelRemaining = fuel - consumed,
                PowerShortage = shortage, HeatingOperational = heating, LowFuelAlert = low,
                HypothermiaAlert = ambientCelsius < 0 && (!heating || low) };
        }
        public InfrastructureDailyBalance AdvanceDay(string causeKey, InfrastructureSeason season, int ambientCelsius, int availablePower)
        {
            InfrastructureDailyBalance result = PreviewDay(season, ambientCelsius, availablePower);
            InfrastructureEvent e = Event("day", causeKey, "", (int)season, ambientCelsius, availablePower);
            if (Seen(e)) throw new InvalidOperationException("Day already applied; use a new cause key for the next day.");
            int next = checked(Day + 1); stock[Fuel] = result.FuelRemaining; Day = next; Record(e); return result;
        }
        internal void Replay(InfrastructureEvent e)
        {
            switch (e.Op)
            {
                case "delivery": if (e.B != 0 || e.C != 0) break; DeliverLocal(e.Key, e.Arg, e.A); return;
                case "research": if (e.Arg != "" || (e.B != 0 && e.B != 1) || e.C != 0) break; SetSharedResearch(e.Key, e.A, e.B == 1); return;
                case "upgrade": if (e.Arg != "" || e.C != 0) break; StartUpgrade(e.Key, (InfrastructureKind)e.A, e.B); return;
                case "work": if (e.Arg != "" || e.C != 0) break; WorkUpgrade(e.Key, (InfrastructureKind)e.A, e.B); return;
                case "day": if (e.Arg != "") break; AdvanceDay(e.Key, (InfrastructureSeason)e.A, e.B, e.C); return;
            }
            throw new InvalidDataException("Invalid infrastructure event.");
        }
    }

    public static class DelegatedInfrastructureXmlCodec
    {
        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(DelegatedInfrastructureAndFuelModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize };
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("infrastructure"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("site", model.SiteId);
                foreach (InfrastructureEvent e in model.Events)
                {
                    w.WriteStartElement("event"); w.WriteAttributeString("op", e.Op); w.WriteAttributeString("key", e.Key);
                    w.WriteAttributeString("arg", e.Arg); w.WriteAttributeString("a", Number(e.A)); w.WriteAttributeString("b", Number(e.B)); w.WriteAttributeString("c", Number(e.C)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string StateDigest(DelegatedInfrastructureAndFuelModel model)
        {
            byte[] data = Encoding.UTF8.GetBytes(Payload(model));
            using (SHA256 hash = SHA256.Create())
            {
                byte[] digest = hash.ComputeHash(data); StringBuilder b = new StringBuilder(64);
                foreach (byte value in digest) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public static string Serialize(DelegatedInfrastructureAndFuelModel model)
        {
            string payload = Payload(model);
            return "<snapshot digest=\"" + StateDigest(model) + "\">" + payload + "</snapshot>";
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new InvalidDataException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new InvalidDataException("Missing attribute.");
        }
        private static int Integer(string text) { return Int32.Parse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); }
        public static DelegatedInfrastructureAndFuelModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 10000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new InvalidDataException("Invalid snapshot.");
            Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new InvalidDataException("Invalid snapshot content.");
            XmlElement body = (XmlElement)root.FirstChild;
            if (body.Name != "infrastructure") throw new InvalidDataException("Invalid infrastructure.");
            Attributes(body, "version", "site"); if (body.GetAttribute("version") != "1") throw new InvalidDataException("Unsupported version.");
            DelegatedInfrastructureAndFuelModel model = new DelegatedInfrastructureAndFuelModel(body.GetAttribute("site"));
            foreach (XmlNode node in body.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "event" || e.HasChildNodes) throw new InvalidDataException("Invalid event.");
                Attributes(e, "op", "key", "arg", "a", "b", "c");
                int oldCount = model.Events.Count;
                model.Replay(new InfrastructureEvent { Op = e.GetAttribute("op"), Key = e.GetAttribute("key"), Arg = e.GetAttribute("arg"), A = Integer(e.GetAttribute("a")), B = Integer(e.GetAttribute("b")), C = Integer(e.GetAttribute("c")) });
                if (model.Events.Count != oldCount + 1) throw new InvalidDataException("Duplicate event.");
            }
            if (!String.Equals(root.GetAttribute("digest"), StateDigest(model), StringComparison.Ordinal)) throw new InvalidDataException("Digest mismatch.");
            return model;
        }
    }
}
