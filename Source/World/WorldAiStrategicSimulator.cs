using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Inheritance.World
{
    public enum StrategicActionKind { Hold = 0, InvestCityGrowth = 1, ProposeAlliance = 2, ProposeTruce = 3, DeclareHostility = 4, LaunchCapture = 5, EvacuateCity = 6, ReclaimCity = 7, CoalitionDefense = 8 }

    public sealed class NationDoctrineProfile
    {
        public string CultureKey { get; private set; }
        public int Aggression { get; private set; }
        public int DiplomacyAffinity { get; private set; }
        public int GrowthPriority { get; private set; }
        public int CoalitionCommitment { get; private set; }
        public float GrowthCostMultiplier { get; private set; }
        public NationDoctrineProfile(string cultureKey, int aggression, int diplomacyAffinity, int growthPriority, int coalitionCommitment, float growthCostMultiplier)
        {
            WorldDiplomacyAndGrowthEngine.ValidateToken(cultureKey, "cultureKey");
            if (aggression < 0 || aggression > 100 || diplomacyAffinity < 0 || diplomacyAffinity > 100 || growthPriority < 0 || growthPriority > 100 || coalitionCommitment < 0 || coalitionCommitment > 100) throw new ArgumentOutOfRangeException("doctrine", "Scores must be between 0 and 100");
            if (Single.IsNaN(growthCostMultiplier) || Single.IsInfinity(growthCostMultiplier) || growthCostMultiplier <= 0) throw new ArgumentOutOfRangeException("growthCostMultiplier");
            CultureKey = cultureKey; Aggression = aggression; DiplomacyAffinity = diplomacyAffinity; GrowthPriority = growthPriority; CoalitionCommitment = coalitionCommitment; GrowthCostMultiplier = growthCostMultiplier;
        }
        public static ReadOnlyCollection<NationDoctrineProfile> CreateDefaultSix()
        {
            return new ReadOnlyCollection<NationDoctrineProfile>(new List<NationDoctrineProfile> {
                new NationDoctrineProfile("starmound", 20, 65, 55, 85, 1.0f),
                new NationDoctrineProfile("irontree", 15, 85, 90, 70, 0.9f),
                new NationDoctrineProfile("forge", 70, 40, 85, 55, 0.85f),
                new NationDoctrineProfile("whitecrown", 50, 80, 60, 75, 1.0f),
                new NationDoctrineProfile("tidering", 35, 90, 70, 70, 1.0f),
                new NationDoctrineProfile("skymark", 10, 75, 50, 100, 1.1f)
            });
        }
    }
    public sealed class StrategicActionLogEntry
    {
        public int TurnIndex { get; private set; }
        public long Tick { get; private set; }
        public string NationId { get; private set; }
        public StrategicActionKind ActionKind { get; private set; }
        public string TargetId { get; private set; }
        public string Cause { get; private set; }
        public long TreasuryDelta { get; private set; }
        public string Detail { get; private set; }
        internal StrategicActionLogEntry(int turn, long tick, string nation, StrategicActionKind kind, string target, string cause, long delta, string detail)
        { TurnIndex = turn; Tick = tick; NationId = nation; ActionKind = kind; TargetId = target; Cause = cause; TreasuryDelta = delta; Detail = detail; }
    }
    public sealed class TurnSimulationSnapshot
    {
        public int TurnIndex { get; private set; }
        public long Tick { get; private set; }
        public int ExpiredTrucesCount { get; private set; }
        public int ThreatPointsAfter { get; private set; }
        public ReductionThreatPhase ThreatPhaseAfter { get; private set; }
        public bool CoalitionActiveAfter { get; private set; }
        public ReadOnlyCollection<StrategicActionLogEntry> Actions { get; private set; }
        public ReadOnlyDictionary<string, long> NationTreasuriesAfter { get; private set; }
        internal TurnSimulationSnapshot(int turn, long tick, int expired, ReductionThreatSnapshot threat, IList<StrategicActionLogEntry> actions, IDictionary<string, long> treasuries)
        { TurnIndex = turn; Tick = tick; ExpiredTrucesCount = expired; ThreatPointsAfter = threat.ThreatPoints; ThreatPhaseAfter = threat.Phase; CoalitionActiveAfter = threat.CoalitionActive; Actions = new ReadOnlyCollection<StrategicActionLogEntry>(new List<StrategicActionLogEntry>(actions)); NationTreasuriesAfter = new ReadOnlyDictionary<string, long>(new Dictionary<string, long>(treasuries, StringComparer.Ordinal)); }
    }
    public sealed class StrategicSimulationSummary
    {
        public string Seed { get; private set; }
        public int TurnsExecuted { get; private set; }
        public long LastTick { get; private set; }
        public int FinalThreatPoints { get; private set; }
        public ReductionThreatPhase FinalThreatPhase { get; private set; }
        public ReadOnlyDictionary<StrategicActionKind, int> TotalActionsByKind { get; private set; }
        public ReadOnlyDictionary<string, long> FinalTreasuries { get; private set; }
        public ReadOnlyDictionary<string, int> FinalCityCountsByNation { get; private set; }
        public ReadOnlyCollection<string> ExiledNationIds { get; private set; }
        public ReadOnlyCollection<TurnSimulationSnapshot> TurnHistory { get; private set; }
        internal StrategicSimulationSummary(string seed, int turns, long tick, ReductionThreatSnapshot threat, IDictionary<StrategicActionKind, int> counts, IDictionary<string, long> treasuries, IDictionary<string, int> cities, IList<string> exiles, IList<TurnSimulationSnapshot> history)
        { Seed = seed; TurnsExecuted = turns; LastTick = tick; FinalThreatPoints = threat.ThreatPoints; FinalThreatPhase = threat.Phase; TotalActionsByKind = new ReadOnlyDictionary<StrategicActionKind, int>(new Dictionary<StrategicActionKind, int>(counts)); FinalTreasuries = new ReadOnlyDictionary<string, long>(new Dictionary<string, long>(treasuries, StringComparer.Ordinal)); FinalCityCountsByNation = new ReadOnlyDictionary<string, int>(new Dictionary<string, int>(cities, StringComparer.Ordinal)); ExiledNationIds = new ReadOnlyCollection<string>(new List<string>(exiles)); TurnHistory = new ReadOnlyCollection<TurnSimulationSnapshot>(new List<TurnSimulationSnapshot>(history)); }
    }
    public sealed class WorldAiStrategicSimulator
    {
        public const long DefaultTurnLengthTicks = 60000L;
        public const long BaseGrowthCostPerLevel = 250000L;
        public const long CaptureCampaignCost = 400000L;
        public const long CoalitionContributionCost = 150000L;
        private readonly Dictionary<string, NationDoctrineProfile> profiles = new Dictionary<string, NationDoctrineProfile>(StringComparer.Ordinal);
        private readonly Dictionary<string, long> treasuries = new Dictionary<string, long>(StringComparer.Ordinal);
        private readonly List<StrategicActionLogEntry> actions = new List<StrategicActionLogEntry>();
        private readonly List<TurnSimulationSnapshot> history = new List<TurnSimulationSnapshot>();
        private readonly WorldBaselineNation[] nations;
        private readonly WorldBaselineCity[] cities;
        public WorldDiplomacyAndGrowthEngine Engine { get; private set; }
        public string SimulationSeed { get; private set; }
        public long TurnLengthTicks { get; private set; }
        public int CompletedTurns { get; private set; }
        public long LastProcessedTick { get; private set; }
        public WorldAiStrategicSimulator(WorldDiplomacyAndGrowthEngine engine, string simulationSeed, long turnLengthTicks = DefaultTurnLengthTicks, IEnumerable<NationDoctrineProfile> doctrines = null, long initialTreasury = 100000L)
        {
            if (engine == null) throw new ArgumentNullException("engine");
            if (engine.IsFaulted) throw new ArgumentException("Engine is faulted", "engine");
            WorldDiplomacyAndGrowthEngine.ValidateToken(simulationSeed, "simulationSeed");
            if (turnLengthTicks <= 0) throw new ArgumentOutOfRangeException("turnLengthTicks");
            if (initialTreasury < 0) throw new ArgumentOutOfRangeException("initialTreasury");
            engine.Validate();
            Engine = engine; SimulationSeed = simulationSeed; TurnLengthTicks = turnLengthTicks;
            nations = engine.BaselineNations.OrderBy(x => x.NationId, StringComparer.Ordinal).ToArray();
            cities = engine.BaselineCities.OrderBy(x => x.CityId, StringComparer.Ordinal).ToArray();
            HashSet<string> allowed = new HashSet<string>(NationDoctrineProfile.CreateDefaultSix().Select(x => x.CultureKey), StringComparer.Ordinal);
            foreach (NationDoctrineProfile p in doctrines ?? NationDoctrineProfile.CreateDefaultSix())
            { if (p == null || !allowed.Contains(p.CultureKey) || profiles.ContainsKey(p.CultureKey)) throw new ArgumentException("Invalid or duplicate doctrine", "doctrines"); profiles.Add(p.CultureKey, p); }
            if (profiles.Count != 6 || nations.Any(n => !profiles.ContainsKey(n.CultureKey))) throw new ArgumentException("Six matching culture doctrines are required", "doctrines");
            foreach (WorldBaselineNation n in nations) treasuries.Add(n.NationId, initialTreasury);
            LastProcessedTick = engine.Journal.Select(x => x.Tick).DefaultIfEmpty(engine.StartTick).Max();
        }
        public long GetTreasury(string nationId) { WorldDiplomacyAndGrowthEngine.ValidateToken(nationId, "nationId"); return treasuries[nationId]; }
        public ReadOnlyDictionary<string, long> ReadAllTreasuries() { return new ReadOnlyDictionary<string, long>(new Dictionary<string, long>(treasuries, StringComparer.Ordinal)); }
        public ReadOnlyCollection<StrategicActionLogEntry> ReadActionLog() { return new ReadOnlyCollection<StrategicActionLogEntry>(new List<StrategicActionLogEntry>(actions)); }
        private int DeterministicRoll(int turnIndex, string nationId, string tag, int modulo)
        {
            string input = SimulationSeed + "|" + turnIndex.ToString(CultureInfo.InvariantCulture) + "|" + nationId + "|" + tag;
            using (SHA256 sha = SHA256.Create())
            { byte[] b = sha.ComputeHash(Encoding.UTF8.GetBytes(input)); uint value = (uint)b[0] | ((uint)b[1] << 8) | ((uint)b[2] << 16) | ((uint)b[3] << 24); return (int)(value % (uint)modulo); }
        }
        // Rebuilt by deterministic campaign replay. Legacy snapshots run the original turn.
        internal bool Renew722 = true;
        private readonly int[] due722 = new int[15], added722 = new int[15], phase722 = new int[15];
        private int neutral722;
        private bool changed722;
        private int Pair722(string a,string b)
        {
            int index = 0;
            foreach (var r in Engine.ReadAllRelations())
            {
                if ((r.NationA == a && r.NationB == b) || (r.NationA == b && r.NationB == a)) return index;
                index++;
            }
            throw new ArgumentException("Invalid nation pair");
        }
        private void Start722(int turn,string a,string b,int gain)
        {
            int i = Pair722(a,b);
            due722[i] = checked(turn + Inheritance.Core.Balance722.Term(DeterministicRoll(turn,"term",i.ToString(CultureInfo.InvariantCulture),100)));
            added722[i] = gain;
            phase722[i] = 0;
        }
        private void Dawn722(string prefix,int turn,long tick,int expired)
        {
            changed722 = expired > 0;
            int i = -1;
            foreach (var r in Engine.ReadAllRelations())
            {
                i++;
                string a = r.NationA, b = r.NationB;
                string cause = prefix + ":renew:" + i.ToString(CultureInfo.InvariantCulture);
                if (r.Stance == DiplomacyStance.Hostile && tick-r.LastChangedTick >= 15*TurnLengthTicks)
                    Engine.ChangeDiplomacy(cause,a,b,DiplomacyStance.Truce,10,3*TurnLengthTicks,tick);
                else if (due722[i] == 0) continue;
                else if (phase722[i] == 3)
                {
                    if (turn < due722[i]) continue;
                    if (r.Stance == DiplomacyStance.NonAggression)
                        Engine.ChangeDiplomacy(cause,a,b,DiplomacyStance.Neutral,0,0,tick);
                    phase722[i] = due722[i] = 0;
                }
                else if (turn >= due722[i])
                {
                    Engine.ChangeDiplomacy(cause,a,b,DiplomacyStance.NonAggression,-added722[i],0,tick);
                    added722[i] = 0;
                    phase722[i] = 3;
                    due722[i] = checked(turn+30);
                }
                else
                {
                    if (r.Stance != DiplomacyStance.Allied || phase722[i] >= 2 || r.Goodwill < (phase722[i] == 0 ? 25 : 40)) continue;
                    int delta = Math.Min(100-r.Goodwill,phase722[i] == 0 ? 5 : 8);
                    Engine.ChangeDiplomacy(cause,a,b,DiplomacyStance.Allied,delta,0,tick);
                    added722[i] += delta;
                    phase722[i]++;
                }
                changed722 = true;
            }
        }
        private bool Allowed722(string a,string b,DiplomacyStance stance)
        {
            int i = Pair722(a,b);
            if (due722[i] != 0) return false;
            if (stance != DiplomacyStance.Hostile) return true;
            int wars = 0;
            foreach (var r in Engine.ReadAllRelations()) if (r.Stance == DiplomacyStance.Hostile) wars++;
            return wars < 2;
        }
        private bool CanTake722(string city,string other,int owned,long tick,long start)
        {
            int count = 0;
            foreach (var n in nations) if (n.OriginalCapitalCityId == city) return false;
            foreach (var c in cities) if (Engine.GetCityController(c.CityId,tick) == other) count++;
            return Inheritance.Core.Balance722.Capture((int)((tick-start)/TurnLengthTicks),owned,count,false);
        }
        private void Council722(string prefix,int turn,long tick)
        {
            var all = Engine.ReadAllRelations();
            if (all.Count != 15) return;
            foreach (var r in all)
                if (r.Stance != DiplomacyStance.Neutral) { neutral722 = 0; return; }
            if (neutral722 >= 59 && !changed722)
            {
                var r = all[turn/60%15];
                if (r.Goodwill >= 0)
                {
                    Engine.ChangeDiplomacy(prefix+":council",r.NationA,r.NationB,DiplomacyStance.Allied,40,0,tick);
                    Start722(turn,r.NationA,r.NationB,Math.Min(40,100-r.Goodwill));
                    neutral722 = 0;
                    return;
                }
            }
            neutral722++;
        }
        private StrategicActionLogEntry Act(WorldBaselineNation n, int turn, long tick)
        {
            string id = n.NationId;
            NationDoctrineProfile p = profiles[n.CultureKey];
            List<WorldBaselineCity> owned = cities.Where(c => Engine.GetCityController(c.CityId, tick) == id).OrderBy(c => Engine.GetCityEffectiveLevel(c.CityId, tick)).ThenBy(c => c.CityId, StringComparer.Ordinal).ToList();
            string cause = "ai:t" + turn.ToString(CultureInfo.InvariantCulture) + ":nation:" + id;
            StrategicActionKind kind = StrategicActionKind.Hold; string target = null; string detail = "Hold"; long delta = 0;
            if (owned.Count == 0) detail = "Exiled";
            else if (Engine.Threat.CoalitionActive && treasuries[id] >= CoalitionContributionCost && p.CoalitionCommitment >= 40)
            { Engine.AdvanceReductionThreat(cause, -35, tick); delta = -CoalitionContributionCost; kind = StrategicActionKind.CoalitionDefense; detail = "Threat reduced by 35"; }
            else
            {
                WorldBaselineCity city = owned.FirstOrDefault(c => Engine.GetCityGovernanceStatus(c.CityId, tick) == CityGovernanceStatus.Evacuated);
                if (city != null && Engine.Threat.Phase < ReductionThreatPhase.Siege)
                { Engine.ReclaimCity(cause, city.CityId, tick); target = city.CityId; kind = StrategicActionKind.ReclaimCity; detail = "Reclaimed evacuated city"; }
                else
                {
                    city = owned.FirstOrDefault(c => c.CityId != n.OriginalCapitalCityId && Engine.GetCityGovernanceStatus(c.CityId, tick) != CityGovernanceStatus.Evacuated);
                    if (city != null && Engine.Threat.Phase >= ReductionThreatPhase.Siege && owned.Count(c => Engine.GetCityGovernanceStatus(c.CityId, tick) != CityGovernanceStatus.Evacuated) >= 2 && DeterministicRoll(turn, id, "evac", 100) < 15)
                    { Engine.EvacuateCity(cause, city.CityId, tick); target = city.CityId; kind = StrategicActionKind.EvacuateCity; detail = "Evacuated city"; }
                    else
                    {
                        city = owned.FirstOrDefault(c => Engine.GetCityGovernanceStatus(c.CityId, tick) == CityGovernanceStatus.Normal && Engine.GetCityEffectiveLevel(c.CityId, tick) < 4);
                        long cost = city == null ? 0 : checked((long)Math.Round(BaseGrowthCostPerLevel * Engine.GetCityEffectiveLevel(city.CityId, tick) * p.GrowthCostMultiplier));
                        if (city != null && treasuries[id] >= cost)
                        { int level = Engine.GetCityEffectiveLevel(city.CityId, tick); Engine.ChangeCityLevel(cause, city.CityId, level + 1, tick); target = city.CityId; delta = -cost; kind = StrategicActionKind.InvestCityGrowth; detail = "Level " + level.ToString(CultureInfo.InvariantCulture) + " to " + (level + 1).ToString(CultureInfo.InvariantCulture); }
                        else
                        {
                            city = null;
                            if (!Engine.Threat.CoalitionActive && treasuries[id] >= CaptureCampaignCost && DeterministicRoll(turn, id, "cap", 100) < p.Aggression)
                                city = cities.Where(delegate(WorldBaselineCity c)
                                {
                                    string other = Engine.GetCityController(c.CityId,tick);
                                    if (other == id) return false;
                                    DiplomacyRelationSnapshot rel = Engine.GetRelation(id,other);
                                    return rel.Stance == DiplomacyStance.Hostile && !rel.CoalitionCeasefire
                                        && (!Renew722 || CanTake722(c.CityId,other,owned.Count,tick,rel.LastChangedTick));
                                }).OrderBy(delegate(WorldBaselineCity c) { return Engine.GetCityEffectiveLevel(c.CityId,tick); })
                                  .ThenBy(delegate(WorldBaselineCity c) { return c.CityId; },StringComparer.Ordinal).FirstOrDefault();
                            if (city != null)
                            { Engine.RecordCityCapture(cause, city.CityId, id, tick); target = city.CityId; delta = -CaptureCampaignCost; kind = StrategicActionKind.LaunchCapture; detail = "Captured city"; }
                            else
                            {
                                foreach (WorldBaselineNation other in nations)
                                {
                                    if (other.NationId == id) continue;
                                    DiplomacyRelationSnapshot rel = Engine.GetRelation(id, other.NationId);
                                    int roll = DeterministicRoll(turn, id, "diplomacy:" + other.NationId, 100);
                                    DiplomacyStance stance; int goodwill; long duration = 0;
                                    if (rel.Stance == DiplomacyStance.Hostile && roll < p.DiplomacyAffinity / 3)
                                    { stance = DiplomacyStance.Truce; goodwill = 10; duration = checked(TurnLengthTicks * 3); kind = StrategicActionKind.ProposeTruce; }
                                    else if (rel.Stance != DiplomacyStance.Allied && rel.Stance != DiplomacyStance.Hostile && rel.Goodwill >= 0 && roll < p.DiplomacyAffinity / 3)
                                    { stance = DiplomacyStance.Allied; goodwill = 40; kind = StrategicActionKind.ProposeAlliance; }
                                    else if (rel.Stance != DiplomacyStance.Hostile && rel.Stance != DiplomacyStance.Truce && !rel.CoalitionCeasefire && !Engine.Threat.CoalitionActive && rel.Goodwill <= 0 && roll >= 100 - p.Aggression / 4)
                                    { stance = DiplomacyStance.Hostile; goodwill = -10; kind = StrategicActionKind.DeclareHostility; }
                                    else continue;
                                    if (Renew722 && !Allowed722(id,other.NationId,stance)) { kind = StrategicActionKind.Hold; continue; }
                                    if (Renew722)
                                    {
                                        changed722 = true;
                                        if (stance == DiplomacyStance.Allied)
                                            Start722(turn,id,other.NationId,Math.Min(40,100-rel.Goodwill));
                                    }
                                    Engine.ChangeDiplomacy(cause, id, other.NationId, stance, goodwill, duration, tick); target = other.NationId; detail = "Diplomacy: " + stance.ToString(); break;
                                }
                            }
                        }
                    }
                }
            }
            treasuries[id] = checked(treasuries[id] + delta);
            return new StrategicActionLogEntry(turn, tick, id, kind, target, cause, delta, detail);
        }
        public TurnSimulationSnapshot StepTurn()
        {
            int turn = checked(CompletedTurns + 1); long previous = LastProcessedTick; long tick = checked(previous + TurnLengthTicks);
            string prefix = "ai:t" + turn.ToString(CultureInfo.InvariantCulture);
            int expired = Engine.ExpireTruces(prefix + ":expire", tick);
            if (Renew722) Dawn722(prefix,turn,tick,expired);
            IDictionary<string, long> incomes = Engine.ComputeAllNationIncomes(previous, tick);
            Dictionary<string, long> next = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (WorldBaselineNation n in nations) next.Add(n.NationId, checked(treasuries[n.NationId] + incomes[n.NationId]));
            foreach (WorldBaselineNation n in nations) treasuries[n.NationId] = next[n.NationId];
            int drift = Engine.Threat.Phase == ReductionThreatPhase.Cataclysm ? 10 : 15 + DeterministicRoll(turn, "swarm", "drift", 21);
            Engine.AdvanceReductionThreat(prefix + ":swarm-drift", drift, tick);
            List<StrategicActionLogEntry> turnActions = new List<StrategicActionLogEntry>();
            foreach (WorldBaselineNation n in nations) turnActions.Add(Act(n, turn, tick));
            if (Renew722) Council722(prefix,turn,tick);
            Engine.Validate();
            TurnSimulationSnapshot snapshot = new TurnSimulationSnapshot(turn, tick, expired, Engine.Threat, turnActions, treasuries);
            actions.AddRange(turnActions); history.Add(snapshot); CompletedTurns = turn; LastProcessedTick = tick; return snapshot;
        }
        public StrategicSimulationSummary BuildSummary()
        {
            Dictionary<StrategicActionKind, int> counts = new Dictionary<StrategicActionKind, int>();
            foreach (StrategicActionKind kind in Enum.GetValues(typeof(StrategicActionKind))) counts.Add(kind, 0);
            foreach (StrategicActionLogEntry action in actions) counts[action.ActionKind] = checked(counts[action.ActionKind] + 1);
            Dictionary<string, int> cityCounts = new Dictionary<string, int>(StringComparer.Ordinal); List<string> exiles = new List<string>();
            foreach (WorldBaselineNation n in nations) { int count = cities.Count(c => Engine.GetCityController(c.CityId, LastProcessedTick) == n.NationId); cityCounts.Add(n.NationId, count); if (count == 0) exiles.Add(n.NationId); }
            return new StrategicSimulationSummary(SimulationSeed, CompletedTurns, LastProcessedTick, Engine.Threat, counts, treasuries, cityCounts, exiles, history);
        }
        public StrategicSimulationSummary RunTurns(int turnCount)
        { if (turnCount <= 0) throw new ArgumentOutOfRangeException("turnCount"); for (int i = 0; i < turnCount; i++) StepTurn(); return BuildSummary(); }
    }
}


