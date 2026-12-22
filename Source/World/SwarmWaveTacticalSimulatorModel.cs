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
    public enum SwarmWaveSite { DirectCity, AlliedCity, DelegatedOutpost }
    public enum SwarmWaveOutcome { DecisiveVictory, CostlyVictory, TacticalRetreat, Overrun }

    // Counts represent individual combatants, not encounter budget points.
    public sealed class SwarmWaveRequest
    {
        public const int MaximumForcePerGroup = 1000000;
        private readonly int[] roles;
        public string CauseKey { get; private set; }
        public SwarmWaveSite Site { get; private set; }
        public int Garrison { get; private set; }
        public int Reinforcements { get; private set; }
        public int WallTier { get; private set; }
        public int TurretTier { get; private set; }
        public int ResistancePercent { get; private set; }
        public int Scout { get { return roles[0]; } }
        public int Sapper { get { return roles[1]; } }
        public int Striker { get { return roles[2]; } }
        public int NodeCommander { get { return roles[3]; } }
        public int SiegeBreaker { get { return roles[4]; } }
        public int Attackers { get { return Scout + Sapper + Striker + NodeCommander + SiegeBreaker; } }
        public int Defenders { get { return Garrison + Reinforcements; } }

        public SwarmWaveRequest(string causeKey, SwarmWaveSite site, int scout, int sapper, int striker, int commander, int breaker, int garrison, int reinforcements, int wallTier, int turretTier, int resistancePercent)
        {
            if (String.IsNullOrEmpty(causeKey) || causeKey.Length > 64) throw new ArgumentException("Invalid cause key.", "causeKey");
            foreach (char c in causeKey) if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '-' && c != '_' && c != '.') throw new ArgumentException("Invalid cause key.", "causeKey");
            if (!Enum.IsDefined(typeof(SwarmWaveSite), site)) throw new ArgumentOutOfRangeException("site");
            int[] counts = { scout, sapper, striker, commander, breaker, garrison, reinforcements };
            foreach (int count in counts) if (count < 0 || count > MaximumForcePerGroup) throw new ArgumentOutOfRangeException("count");
            if ((long)scout + sapper + striker + commander + breaker == 0) throw new ArgumentException("Wave must contain attackers.");
            if (wallTier < 0 || wallTier > 5) throw new ArgumentOutOfRangeException("wallTier");
            if (turretTier < 0 || turretTier > 5) throw new ArgumentOutOfRangeException("turretTier");
            if (resistancePercent < 0 || resistancePercent > ReductionSwarmFrontlineModel.MaximumResistancePercent) throw new ArgumentOutOfRangeException("resistancePercent");
            CauseKey = causeKey; Site = site; roles = new int[] { scout, sapper, striker, commander, breaker }; Garrison = garrison; Reinforcements = reinforcements; WallTier = wallTier; TurretTier = turretTier; ResistancePercent = resistancePercent;
        }

        public int CountFor(SwarmUnitRole role)
        {
            if (!Enum.IsDefined(typeof(SwarmUnitRole), role)) throw new ArgumentOutOfRangeException("role");
            return roles[(int)role];
        }

        public static SwarmWaveRequest FromEncounter(string causeKey, SwarmWaveSite site, SwarmEncounterPlan plan, int garrison, int reinforcements, int wallTier, int turretTier, int resistancePercent)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            int[] counts = new int[5];
            foreach (SwarmUnitAllocation allocation in plan.Allocations) counts[(int)allocation.UnitSpec.Role] = checked(counts[(int)allocation.UnitSpec.Role] + allocation.Count);
            return new SwarmWaveRequest(causeKey, site, counts[0], counts[1], counts[2], counts[3], counts[4], garrison, reinforcements, wallTier, turretTier, resistancePercent);
        }
    }

    public sealed class SwarmWaveBattle
    {
        public SwarmWaveRequest Request { get; private set; }
        public SwarmWaveOutcome Outcome { get; private set; }
        public int DefenderCasualties { get; private set; }
        public int GarrisonCasualties { get; private set; }
        public int ReinforcementCasualties { get; private set; }
        public int AttackerCasualties { get; private set; }
        public int DefenderSurvivors { get { return Request.Defenders - DefenderCasualties; } }
        public int AttackerSurvivors { get { return Request.Attackers - AttackerCasualties; } }
        public int InfrastructureDamagePercent { get; private set; }
        public int SteelSalvage { get; private set; }
        public int ComponentSalvage { get; private set; }

        internal SwarmWaveBattle(SwarmWaveRequest r)
        {
            Request = r;
            // All weights and thresholds are deterministic policy assumptions, not native combat.
            long attack = (long)r.Scout * 50 + (long)r.Sapper * 110 + (long)r.Striker * 160 + (long)r.NodeCommander * 280 + (long)r.SiegeBreaker * 450;
            long baseDefense = (long)r.Defenders * 150;
            long fortification = (long)r.Defenders * (r.WallTier * 15 + r.TurretTier * 20);
            long breach = (long)r.Sapper * 30 + (long)r.SiegeBreaker * 80;
            long defense = (baseDefense + Math.Max(0L, fortification - breach)) * (100 - r.ResistancePercent) / 100;
            if (defense >= attack * 2) Outcome = SwarmWaveOutcome.DecisiveVictory;
            else if (defense >= attack) Outcome = SwarmWaveOutcome.CostlyVictory;
            else if (defense * 2 >= attack && r.Defenders > 0) Outcome = SwarmWaveOutcome.TacticalRetreat;
            else Outcome = SwarmWaveOutcome.Overrun;
            long totalPower = attack + defense;
            DefenderCasualties = (int)((long)r.Defenders * attack / totalPower);
            AttackerCasualties = (int)((long)r.Attackers * defense / totalPower);
            GarrisonCasualties = r.Defenders == 0 ? 0 : (int)((long)DefenderCasualties * r.Garrison / r.Defenders);
            ReinforcementCasualties = DefenderCasualties - GarrisonCasualties;
            int severity = Outcome == SwarmWaveOutcome.DecisiveVictory ? 10 : Outcome == SwarmWaveOutcome.CostlyVictory ? 30 : Outcome == SwarmWaveOutcome.TacticalRetreat ? 60 : 90;
            InfrastructureDamagePercent = Math.Max(0, Math.Min(100, severity + (int)Math.Min(10L, breach / 150) - r.WallTier * 2));
            // Retreating or overrun defenders cannot recover the battlefield.
            if (Outcome == SwarmWaveOutcome.DecisiveVictory || Outcome == SwarmWaveOutcome.CostlyVictory) { SteelSalvage = AttackerCasualties * 2; ComponentSalvage = AttackerCasualties / 5; }
        }
    }

    public sealed class SwarmWaveTacticalSimulatorModel
    {
        public const int MaximumBattles = 4096;
        private readonly Dictionary<string, SwarmWaveBattle> byKey = new Dictionary<string, SwarmWaveBattle>(StringComparer.Ordinal);
        private readonly List<SwarmWaveBattle> battles = new List<SwarmWaveBattle>();
        public ReadOnlyCollection<SwarmWaveBattle> Battles { get { return battles.AsReadOnly(); } }
        public SwarmWaveBattle Resolve(SwarmWaveRequest request)
        {
            if (request == null) throw new ArgumentNullException("request");
            SwarmWaveBattle existing;
            if (byKey.TryGetValue(request.CauseKey, out existing))
            {
                if (SwarmWaveSimulatorXmlCodec.RequestData(existing.Request) != SwarmWaveSimulatorXmlCodec.RequestData(request)) throw new InvalidOperationException("Cause key already used for different inputs.");
                return existing;
            }
            if (battles.Count >= MaximumBattles) throw new InvalidOperationException("Battle limit reached.");
            SwarmWaveBattle battle = new SwarmWaveBattle(request); byKey.Add(request.CauseKey, battle); battles.Add(battle); return battle;
        }
    }

    public static class SwarmWaveSimulatorXmlCodec
    {
        private const int MaxXmlChars = 2000000;
        private static string N(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static int Parse(string s) { int n; if (!Int32.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid integer."); return n; }
        internal static string RequestData(SwarmWaveRequest r)
        {
            return r.CauseKey + "," + N((int)r.Site) + "," + N(r.Scout) + "," + N(r.Sapper) + "," + N(r.Striker) + "," + N(r.NodeCommander) + "," + N(r.SiegeBreaker) + "," + N(r.Garrison) + "," + N(r.Reinforcements) + "," + N(r.WallTier) + "," + N(r.TurretTier) + "," + N(r.ResistancePercent);
        }
        private static string Body(SwarmWaveTacticalSimulatorModel model)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("battles");
                foreach (SwarmWaveBattle battle in model.Battles)
                {
                    w.WriteStartElement("battle"); w.WriteAttributeString("input", RequestData(battle.Request));
                    w.WriteAttributeString("outcome", N((int)battle.Outcome)); w.WriteAttributeString("garrisonLoss", N(battle.GarrisonCasualties)); w.WriteAttributeString("reinforcementLoss", N(battle.ReinforcementCasualties)); w.WriteAttributeString("attackerLoss", N(battle.AttackerCasualties)); w.WriteAttributeString("damage", N(battle.InfrastructureDamagePercent)); w.WriteAttributeString("steel", N(battle.SteelSalvage)); w.WriteAttributeString("components", N(battle.ComponentSalvage)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string s) { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-", "").ToLowerInvariant(); }
        public static string StateDigest(SwarmWaveTacticalSimulatorModel model) { if (model == null) throw new ArgumentNullException("model"); return Hash(Body(model)); }
        public static string Write(SwarmWaveTacticalSimulatorModel model) { if (model == null) throw new ArgumentNullException("model"); string body = Body(model); return "<swarmWave version=\"1\" StateDigest=\"" + Hash(body) + "\">" + body + "</swarmWave>"; }
        public static SwarmWaveTacticalSimulatorModel Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > MaxXmlChars) throw new FormatException("XML limit exceeded.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = MaxXmlChars;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "swarmWave" || root.NamespaceURI != "" || root.Attributes.Count != 2 || root.GetAttribute("version") != "1" || !root.HasAttribute("StateDigest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid root.");
            XmlElement list = root.FirstChild as XmlElement;
            if (list == null || list.Name != "battles" || list.NamespaceURI != "" || list.Attributes.Count != 0) throw new FormatException("Invalid battles.");
            SwarmWaveTacticalSimulatorModel model = new SwarmWaveTacticalSimulatorModel();
            foreach (XmlNode node in list.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "battle" || e.NamespaceURI != "" || e.Attributes.Count != 8 || e.HasChildNodes || !e.HasAttribute("input")) throw new FormatException("Invalid battle.");
                string[] p = e.GetAttribute("input").Split(','); if (p.Length != 12) throw new FormatException("Invalid inputs.");
                SwarmWaveRequest r = new SwarmWaveRequest(p[0], (SwarmWaveSite)Parse(p[1]), Parse(p[2]), Parse(p[3]), Parse(p[4]), Parse(p[5]), Parse(p[6]), Parse(p[7]), Parse(p[8]), Parse(p[9]), Parse(p[10]), Parse(p[11]));
                if (model.Battles.Count >= SwarmWaveTacticalSimulatorModel.MaximumBattles) throw new FormatException("Battle limit exceeded.");
                int count = model.Battles.Count; model.Resolve(r); if (model.Battles.Count == count) throw new FormatException("Duplicate cause key.");
            }
            if (!String.Equals(xml, Write(model), StringComparison.Ordinal)) throw new FormatException("Noncanonical or tampered state.");
            return model;
        }
    }
}
