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
    public enum SwarmRaidStage { Early, Mid, Late, Endgame }
    public enum SwarmRaidRole { Scout, Striker, Breacher, HiveGuard, Catalyst }
    public enum SwarmRaidArrival { EdgeWalkIn, SplitPincer, BreacherAssault, DropPodCenter }

    public sealed class SwarmRaidUnit
    {
        public SwarmRaidRole Role { get; private set; }
        public string DefName { get; private set; }
        public int PointCost { get; private set; }
        public int MaxBudgetPercent { get; private set; }
        public SwarmRaidStage MinimumStage { get; private set; }
        internal SwarmRaidUnit(SwarmRaidRole role, string defName, int cost, int cap, SwarmRaidStage stage)
        { Role = role; DefName = defName; PointCost = cost; MaxBudgetPercent = cap; MinimumStage = stage; }
    }

    public sealed class SwarmRaidAllocation
    {
        public SwarmRaidUnit Unit { get; private set; }
        public int Count { get; private set; }
        public int Points { get { return Unit.PointCost * Count; } }
        internal SwarmRaidAllocation(SwarmRaidUnit unit, int count) { Unit = unit; Count = count; }
    }

    public sealed class SwarmRaidPlan
    {
        public int Budget { get; private set; }
        public SwarmRaidStage Stage { get; private set; }
        public SwarmRaidArrival Arrival { get; private set; }
        public ReadOnlyCollection<SwarmRaidAllocation> Allocations { get; private set; }
        public int Spent { get; private set; }
        public int Remaining { get { return Budget - Spent; } }
        public bool Deployable { get { return Spent > 0; } }
        public int CooldownTicks { get; private set; }
        internal SwarmRaidPlan(int budget, SwarmRaidStage stage, SwarmRaidArrival arrival, List<SwarmRaidAllocation> allocations, int spent, int cooldown)
        { Budget = budget; Stage = stage; Arrival = arrival; Allocations = allocations.AsReadOnly(); Spent = spent; CooldownTicks = cooldown; }
    }

    public sealed class SwarmRaidWave
    {
        public long StartTick { get; private set; }
        public long EndTick { get; private set; }
        public long NextAllowedTick { get; private set; }
        public SwarmRaidPlan Plan { get; private set; }
        internal SwarmRaidWave(long start, long end, SwarmRaidPlan plan)
        { StartTick = start; EndTick = end; Plan = plan; NextAllowedTick = checked(end + plan.CooldownTicks); }
    }

    // Standalone planning policy. The game adapter must enforce this history for real raids.
    public sealed class ReductionSwarmRaidPatternModel
    {
        public const int MinPoints = 35, MaxPoints = 10000, MaximumWaves = 4096;
        private static readonly ReadOnlyCollection<SwarmRaidUnit> units = new List<SwarmRaidUnit> {
            new SwarmRaidUnit(SwarmRaidRole.Scout, "INH_Swarm_Scout", 50, 100, SwarmRaidStage.Early),
            new SwarmRaidUnit(SwarmRaidRole.Striker, "INH_Swarm_Striker", 160, 50, SwarmRaidStage.Mid),
            new SwarmRaidUnit(SwarmRaidRole.Breacher, "INH_Swarm_Sapper", 110, 35, SwarmRaidStage.Mid),
            new SwarmRaidUnit(SwarmRaidRole.HiveGuard, "INH_Swarm_SiegeBreaker", 450, 35, SwarmRaidStage.Endgame),
            new SwarmRaidUnit(SwarmRaidRole.Catalyst, "INH_Swarm_NodeCommander", 280, 30, SwarmRaidStage.Late)
        }.AsReadOnly();
        private readonly List<SwarmRaidWave> waves = new List<SwarmRaidWave>();
        public static ReadOnlyCollection<SwarmRaidUnit> Units { get { return units; } }
        public ReadOnlyCollection<SwarmRaidWave> Waves { get { return waves.AsReadOnly(); } }
        public long NextAllowedTick { get { return waves.Count == 0 ? 0 : waves[waves.Count - 1].NextAllowedTick; } }

        public static SwarmRaidStage StageFor(int points)
        {
            if (points < MinPoints || points > MaxPoints) throw new ArgumentOutOfRangeException("points");
            return points <= 800 ? SwarmRaidStage.Early : points <= 2500 ? SwarmRaidStage.Mid : points <= 6000 ? SwarmRaidStage.Late : SwarmRaidStage.Endgame;
        }
        public static bool ArrivalAllowed(int points, SwarmRaidArrival arrival)
        {
            SwarmRaidStage stage = StageFor(points);
            if (!Enum.IsDefined(typeof(SwarmRaidArrival), arrival)) throw new ArgumentOutOfRangeException("arrival");
            return (int)arrival <= (int)stage;
        }
        public static SwarmRaidPlan Plan(int points, SwarmRaidArrival arrival)
        {
            SwarmRaidStage stage = StageFor(points);
            if (!ArrivalAllowed(points, arrival)) throw new ArgumentException("Arrival is not unlocked at this budget.", "arrival");
            // Round-robin specialist allocation before scouts fill unused budget.
            int[] counts = new int[units.Count]; int spent = 0; bool added;
            do
            {
                added = false;
                for (int i = 1; i < units.Count; i++)
                {
                    SwarmRaidUnit u = units[i];
                    if (stage >= u.MinimumStage && spent + u.PointCost <= points && (counts[i] + 1) * u.PointCost <= points * u.MaxBudgetPercent / 100)
                    { counts[i]++; spent += u.PointCost; added = true; }
                }
            } while (added);
            counts[0] = (points - spent) / units[0].PointCost; spent += counts[0] * units[0].PointCost;
            List<SwarmRaidAllocation> allocations = new List<SwarmRaidAllocation>();
            for (int i = 0; i < units.Count; i++) allocations.Add(new SwarmRaidAllocation(units[i], counts[i]));
            int cooldown = stage == SwarmRaidStage.Early ? 0 : stage == SwarmRaidStage.Mid ? 60000 : stage == SwarmRaidStage.Late ? 90000 : 120000;
            return new SwarmRaidPlan(points, stage, arrival, allocations, spent, cooldown);
        }
        public SwarmRaidWave AddWave(int points, SwarmRaidArrival arrival, long startTick, long endTick)
        {
            SwarmRaidPlan plan = Plan(points, arrival);
            if (!plan.Deployable) throw new InvalidOperationException("Budget cannot purchase a swarm unit.");
            if (startTick < NextAllowedTick || endTick < startTick) throw new ArgumentOutOfRangeException("startTick", "Waves must not overlap or violate cooldown.");
            if (waves.Count == MaximumWaves) throw new InvalidOperationException("Wave limit reached.");
            SwarmRaidWave wave = new SwarmRaidWave(startTick, endTick, plan);
            waves.Add(wave); return wave;
        }
    }

    public static class ReductionSwarmRaidPatternXmlCodec
    {
        private const int MaxXmlChars = 2000000;
        private static string N(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Body(ReductionSwarmRaidPatternModel model)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("waves");
                foreach (SwarmRaidWave wave in model.Waves)
                {
                    w.WriteStartElement("wave");
                    w.WriteAttributeString("points", N(wave.Plan.Budget)); w.WriteAttributeString("arrival", N((int)wave.Plan.Arrival));
                    w.WriteAttributeString("start", N(wave.StartTick)); w.WriteAttributeString("end", N(wave.EndTick));
                    w.WriteAttributeString("stage", N((int)wave.Plan.Stage)); w.WriteAttributeString("spent", N(wave.Plan.Spent));
                    w.WriteAttributeString("next", N(wave.NextAllowedTick));
                    foreach (SwarmRaidAllocation a in wave.Plan.Allocations)
                    { w.WriteStartElement("unit"); w.WriteAttributeString("def", a.Unit.DefName); w.WriteAttributeString("count", N(a.Count)); w.WriteEndElement(); }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string text)
        { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant(); }
        public static string StateDigest(ReductionSwarmRaidPatternModel model)
        { if (model == null) throw new ArgumentNullException("model"); return Hash(Body(model)); }
        public static string Write(ReductionSwarmRaidPatternModel model)
        { if (model == null) throw new ArgumentNullException("model"); string body = Body(model); return "<swarmRaidPattern version=\"1\" digest=\"" + Hash(body) + "\">" + body + "</swarmRaidPattern>"; }
        private static long Parse(string text)
        { long n; if (!Int64.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid integer."); return n; }
        public static ReductionSwarmRaidPatternModel Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > MaxXmlChars) throw new FormatException("XML too large.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = MaxXmlChars;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader r = XmlReader.Create(new StringReader(xml), settings)) doc.Load(r);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "swarmRaidPattern") throw new FormatException("Invalid root.");
            XmlNode body = root.FirstChild;
            if (body == null || body.Name != "waves" || body.NodeType != XmlNodeType.Element || body.NextSibling != null) throw new FormatException("Invalid waves.");
            ReductionSwarmRaidPatternModel model = new ReductionSwarmRaidPatternModel();
            foreach (XmlNode node in body.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "wave") throw new FormatException("Invalid wave.");
                long points = Parse(element.GetAttribute("points")); long arrival = Parse(element.GetAttribute("arrival"));
                if (points > Int32.MaxValue || arrival > Int32.MaxValue) throw new FormatException("Value too large.");
                model.AddWave((int)points, (SwarmRaidArrival)(int)arrival, Parse(element.GetAttribute("start")), Parse(element.GetAttribute("end")));
            }
            if (!String.Equals(Write(model), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical or invalid raid pattern digest or contents.");
            return model;
        }
    }
}
