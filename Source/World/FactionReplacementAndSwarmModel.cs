using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Inheritance.World
{
    public enum EncounterChannel { WorldGen = 0, Raid = 1, TraderCaravan = 2, Quest = 3, OrbitalTrader = 4, AncientDanger = 5 }
    public enum ReplacementPolicy { ReplaceWithSixNations = 0, ReplaceWithReductionSwarm = 1, ReplaceWithIndependentGuild = 2, Suppress = 3 }
    internal static class P12Validation
    {
        internal static bool Anomaly(string s) { return s != null && (s.IndexOf("HoraxCult", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("Entities", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0); }
        internal static bool Dlc(string s) { return s == null || s == "royalty" || s == "ideology" || s == "biotech" || s == "odyssey"; }
        internal static bool Culture(string s) { return s == "any-nation" || s == "starmound" || s == "irontree" || s == "forge" || s == "whitecrown" || s == "tidering" || s == "skymark"; }
        internal static void Token(string s, string name) { WorldDiplomacyAndGrowthEngine.ValidateToken(s, name); }
        internal static string Pack(params object[] values) { StringBuilder b = new StringBuilder(); foreach (object v in values) { string s = v == null ? null : Convert.ToString(v, CultureInfo.InvariantCulture); if (s == null) b.Append("-1:"); else b.Append(s.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(s); } return b.ToString(); }
        internal static string Hash(string s) { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-", "").ToLowerInvariant(); }
    }
    public sealed class FactionReplacementRule
    {
        public string VanillaFactionDefName { get; private set; }
        public EncounterChannel Channel { get; private set; }
        public ReplacementPolicy Policy { get; private set; }
        public string TargetCultureKey { get; private set; }
        public string RequiresDlc { get; private set; }
        public FactionReplacementRule(string vanillaFactionDefName, EncounterChannel channel, ReplacementPolicy policy, string targetCultureKey, string requiresDlc)
        {
            P12Validation.Token(vanillaFactionDefName, "vanillaFactionDefName");
            if (P12Validation.Anomaly(vanillaFactionDefName) || P12Validation.Anomaly(targetCultureKey) || P12Validation.Anomaly(requiresDlc)) throw new ArgumentException("Anomaly references are excluded");
            if (!Enum.IsDefined(typeof(EncounterChannel), channel) || !Enum.IsDefined(typeof(ReplacementPolicy), policy)) throw new ArgumentOutOfRangeException("channel");
            if (!P12Validation.Dlc(requiresDlc)) throw new ArgumentException("Invalid DLC", "requiresDlc");
            if (policy == ReplacementPolicy.ReplaceWithSixNations ? !P12Validation.Culture(targetCultureKey) : targetCultureKey != null) throw new ArgumentException("Invalid target culture", "targetCultureKey");
            VanillaFactionDefName = vanillaFactionDefName; Channel = channel; Policy = policy; TargetCultureKey = targetCultureKey; RequiresDlc = requiresDlc;
        }
    }
    public sealed class ReplacementAuditReport
    {
        public bool IsComplete { get; private set; }
        public int CoveredVanillaFactionsCount { get; private set; }
        public int CoveredChannelCount { get; private set; }
        public ReadOnlyCollection<string> MissingPairs { get; private set; }
        public ReadOnlyCollection<string> PolicyViolations { get; private set; }
        internal ReplacementAuditReport(int factions, int channels, List<string> missing, List<string> violations) { CoveredVanillaFactionsCount = factions; CoveredChannelCount = channels; MissingPairs = missing.AsReadOnly(); PolicyViolations = violations.AsReadOnly(); IsComplete = missing.Count == 0 && violations.Count == 0; }
    }
    public static class InheritanceFactionReplacementTable
    {
        private static readonly ReadOnlyCollection<string> standard = Array.AsReadOnly(new string[] { "OutlanderCivil", "OutlanderRough", "TribeCivil", "TribeRough", "Pirate", "PirateWaster", "Empire", "Mechanoid", "Insect" });
        public static ReadOnlyCollection<string> StandardVanillaFactions { get { return standard; } }
        public static ReadOnlyCollection<FactionReplacementRule> CreateStandardFullMatrix()
        {
            List<FactionReplacementRule> result = new List<FactionReplacementRule>();
            foreach (string f in standard) foreach (EncounterChannel c in Enum.GetValues(typeof(EncounterChannel))) { bool swarm = f == "Mechanoid" || f == "Insect"; result.Add(new FactionReplacementRule(f, c, swarm ? ReplacementPolicy.ReplaceWithReductionSwarm : ReplacementPolicy.ReplaceWithSixNations, swarm ? null : "any-nation", f == "Empire" ? "royalty" : null)); }
            return result.AsReadOnly();
        }
        public static FactionReplacementRule Resolve(IEnumerable<FactionReplacementRule> rules, string vanillaFactionDefName, EncounterChannel channel, IEnumerable<string> activeDlcs = null)
        {
            if (rules == null) throw new ArgumentNullException("rules"); P12Validation.Token(vanillaFactionDefName, "vanillaFactionDefName");
            if (P12Validation.Anomaly(vanillaFactionDefName)) throw new ArgumentException("Anomaly references are excluded");
            if (!Enum.IsDefined(typeof(EncounterChannel), channel)) throw new ArgumentOutOfRangeException("channel");
            FactionReplacementRule found = null;
            foreach (FactionReplacementRule rule in rules) { if (rule == null) throw new ArgumentException("Null rule"); if (rule.VanillaFactionDefName == vanillaFactionDefName && rule.Channel == channel) { if (found != null) throw new ArgumentException("Duplicate rule"); found = rule; } }
            if (found == null || found.RequiresDlc == null) return found;
            return activeDlcs != null && activeDlcs.Contains(found.RequiresDlc, StringComparer.OrdinalIgnoreCase) ? found : null;
        }
        public static ReplacementAuditReport AuditCoverage(IEnumerable<FactionReplacementRule> rules, IEnumerable<string> expectedVanillaFactions)
        {
            if (rules == null || expectedVanillaFactions == null) throw new ArgumentNullException(rules == null ? "rules" : "expectedVanillaFactions");
            List<string> violations = new List<string>(), missing = new List<string>(); HashSet<string> pairs = new HashSet<string>(StringComparer.Ordinal), factions = new HashSet<string>(StringComparer.Ordinal); HashSet<EncounterChannel> channels = new HashSet<EncounterChannel>();
            List<string> expected = new List<string>();
            foreach (string f in expectedVanillaFactions) { P12Validation.Token(f, "expectedVanillaFactions"); if (P12Validation.Anomaly(f)) { violations.Add("Anomaly faction: " + f); continue; } if (!expected.Contains(f)) expected.Add(f); }
            foreach (FactionReplacementRule r in rules)
            {
                if (r == null) { violations.Add("Null rule"); continue; }
                string key = P12Validation.Pack(r.VanillaFactionDefName, (int)r.Channel);
                if (!pairs.Add(key)) violations.Add("Duplicate: " + r.VanillaFactionDefName + "/" + r.Channel);
                if (P12Validation.Anomaly(r.VanillaFactionDefName) || P12Validation.Anomaly(r.TargetCultureKey) || P12Validation.Anomaly(r.RequiresDlc)) violations.Add("Anomaly reference: " + r.VanillaFactionDefName);
                if (!P12Validation.Dlc(r.RequiresDlc)) violations.Add("Invalid DLC: " + r.RequiresDlc);
                if (!Enum.IsDefined(typeof(EncounterChannel), r.Channel) || !Enum.IsDefined(typeof(ReplacementPolicy), r.Policy) || (r.Policy == ReplacementPolicy.ReplaceWithSixNations ? !P12Validation.Culture(r.TargetCultureKey) : r.TargetCultureKey != null)) violations.Add("Invalid policy: " + r.VanillaFactionDefName);
                if (expected.Contains(r.VanillaFactionDefName) && Enum.IsDefined(typeof(EncounterChannel), r.Channel)) { factions.Add(r.VanillaFactionDefName); channels.Add(r.Channel); }
            }
            foreach (string f in expected) foreach (EncounterChannel c in Enum.GetValues(typeof(EncounterChannel))) if (!pairs.Contains(P12Validation.Pack(f, (int)c))) missing.Add(f + "/" + c);
            return new ReplacementAuditReport(factions.Count, channels.Count, missing, violations);
        }
    }
    public enum SwarmUnitRole { Scout = 0, Sapper = 1, Striker = 2, NodeCommander = 3, SiegeBreaker = 4 }
    public sealed class SwarmUnitSpec
    {
        public string DefName { get; private set; } public string DisplayNameJa { get; private set; } public string DisplayNameEn { get; private set; }
        public SwarmUnitRole Role { get; private set; } public int CombatCost { get; private set; } public ReductionThreatPhase MinPhase { get; private set; } public int MaxSharePercent { get; private set; }
        public SwarmUnitSpec(string defName, string displayNameJa, string displayNameEn, SwarmUnitRole role, int combatCost, ReductionThreatPhase minPhase, int maxSharePercent)
        {
            P12Validation.Token(defName, "defName"); P12Validation.Token(displayNameJa, "displayNameJa"); P12Validation.Token(displayNameEn, "displayNameEn");
            if (!defName.StartsWith("INH_Swarm_", StringComparison.Ordinal) || defName.Length == "INH_Swarm_".Length || P12Validation.Anomaly(defName)) throw new ArgumentException("Invalid unit defName");
            if (!Enum.IsDefined(typeof(SwarmUnitRole), role) || !Enum.IsDefined(typeof(ReductionThreatPhase), minPhase) || combatCost <= 0 || maxSharePercent < 1 || maxSharePercent > 100) throw new ArgumentException("Invalid unit specification");
            DefName = defName; DisplayNameJa = displayNameJa; DisplayNameEn = displayNameEn; Role = role; CombatCost = combatCost; MinPhase = minPhase; MaxSharePercent = maxSharePercent;
        }
    }
    public sealed class SwarmUnitAllocation
    {
        public SwarmUnitSpec UnitSpec { get; private set; } public int Count { get; private set; } public int SubtotalCost { get; private set; }
        internal SwarmUnitAllocation(SwarmUnitSpec spec, int count) { UnitSpec = spec; Count = count; SubtotalCost = checked(spec.CombatCost * count); }
    }
    public sealed class SwarmEncounterPlan
    {
        public ReductionThreatPhase Phase { get; private set; } public int BudgetPoints { get; private set; } public int SpentPoints { get; private set; } public int RemainingPoints { get { return BudgetPoints - SpentPoints; } }
        public string Seed { get; private set; } public int TotalUnits { get; private set; } public ReadOnlyCollection<SwarmUnitAllocation> Allocations { get; private set; } public string Digest { get; private set; }
        internal SwarmEncounterPlan(ReductionThreatPhase phase, int budget, string seed, List<SwarmUnitAllocation> allocations)
        {
            Phase = phase; BudgetPoints = budget; Seed = seed; Allocations = allocations.AsReadOnly(); StringBuilder data = new StringBuilder(P12Validation.Pack((int)phase, budget, seed));
            foreach (SwarmUnitAllocation a in allocations) { SpentPoints = checked(SpentPoints + a.SubtotalCost); TotalUnits = checked(TotalUnits + a.Count); data.Append(P12Validation.Pack(a.UnitSpec.DefName, (int)a.UnitSpec.Role, a.UnitSpec.CombatCost, (int)a.UnitSpec.MinPhase, a.UnitSpec.MaxSharePercent, a.Count)); } Digest = P12Validation.Hash(data.ToString());
        }
    }
    public static class ReductionSwarmPlanner
    {
        public static ReadOnlyCollection<SwarmUnitSpec> CreateStandardUnits()
        {
            return new List<SwarmUnitSpec> { new SwarmUnitSpec("INH_Swarm_Scout", "斥候", "Scout", SwarmUnitRole.Scout, 50, ReductionThreatPhase.Scouting, 100), new SwarmUnitSpec("INH_Swarm_Sapper", "工作兵", "Sapper", SwarmUnitRole.Sapper, 110, ReductionThreatPhase.Raiding, 35), new SwarmUnitSpec("INH_Swarm_Striker", "突撃兵", "Striker", SwarmUnitRole.Striker, 160, ReductionThreatPhase.Raiding, 50), new SwarmUnitSpec("INH_Swarm_NodeCommander", "結節指揮体", "Node Commander", SwarmUnitRole.NodeCommander, 280, ReductionThreatPhase.Siege, 30), new SwarmUnitSpec("INH_Swarm_SiegeBreaker", "攻城破砕体", "Siege Breaker", SwarmUnitRole.SiegeBreaker, 450, ReductionThreatPhase.Cataclysm, 35) }.AsReadOnly();
        }
        // Share is a percentage of the encounter budget, aggregated by role.
        public static SwarmEncounterPlan BuildEncounter(ReductionThreatPhase phase, int budgetPoints, string deterministicSeed, IEnumerable<SwarmUnitSpec> unitCatalog = null)
        {
            if (!Enum.IsDefined(typeof(ReductionThreatPhase), phase)) throw new ArgumentOutOfRangeException("phase");
            if (phase == ReductionThreatPhase.Dormant) throw new InvalidOperationException("Dormant swarms cannot raid");
            if (budgetPoints <= 0) throw new ArgumentOutOfRangeException("budgetPoints"); P12Validation.Token(deterministicSeed, "deterministicSeed");
            List<SwarmUnitSpec> all = (unitCatalog ?? CreateStandardUnits()).ToList(); if (all.Any(x => x == null) || all.Select(x => x.DefName).Distinct(StringComparer.Ordinal).Count() != all.Count) throw new ArgumentException("Null or duplicate units", "unitCatalog");
            List<SwarmUnitSpec> available = all.Where(x => x.MinPhase <= phase).OrderBy(x => x.DefName, StringComparer.Ordinal).ToList();
            Dictionary<SwarmUnitRole, int> caps = new Dictionary<SwarmUnitRole, int>(); Dictionary<SwarmUnitRole, int> spentByRole = new Dictionary<SwarmUnitRole, int>();
            foreach (SwarmUnitSpec s in available) { if (!caps.ContainsKey(s.Role) || caps[s.Role] > s.MaxSharePercent) caps[s.Role] = s.MaxSharePercent; spentByRole[s.Role] = 0; }
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal); int spent = 0, round = 0;
            while (true)
            {
                List<SwarmUnitSpec> eligible = available.Where(s => s.CombatCost <= budgetPoints - spent && (long)spentByRole[s.Role] + s.CombatCost <= (long)budgetPoints * caps[s.Role] / 100).ToList();
                if (eligible.Count == 0) break;
                string hash = P12Validation.Hash(P12Validation.Pack(deterministicSeed, (int)phase, budgetPoints, round)); uint index = UInt32.Parse(hash.Substring(0, 8), NumberStyles.HexNumber, CultureInfo.InvariantCulture) % (uint)eligible.Count;
                SwarmUnitSpec chosen = eligible[(int)index]; int cap = (int)((long)budgetPoints * caps[chosen.Role] / 100); int count = Math.Min((budgetPoints - spent) / chosen.CombatCost, (cap - spentByRole[chosen.Role]) / chosen.CombatCost);
                counts[chosen.DefName] = counts.ContainsKey(chosen.DefName) ? checked(counts[chosen.DefName] + count) : count; int cost = checked(count * chosen.CombatCost); spent += cost; spentByRole[chosen.Role] += cost; round++;
            }
            if (counts.Count == 0 && available.Any(s => s.CombatCost <= budgetPoints)) throw new InvalidOperationException("Catalog share limits prevent the required minimum unit");
            List<SwarmUnitAllocation> allocations = available.Where(s => counts.ContainsKey(s.DefName)).Select(s => new SwarmUnitAllocation(s, counts[s.DefName])).ToList(); return new SwarmEncounterPlan(phase, budgetPoints, deterministicSeed, allocations);
        }
    }
    public sealed class NationPowerMetrics
    {
        public string NationId { get; private set; } public string CultureKey { get; private set; } public int CityCount { get; private set; } public int TotalEffectiveLevels { get; private set; } public long Treasury { get; private set; } public int AlliedCount { get; private set; } public int HostileCount { get; private set; } public bool IsExiled { get; private set; } public long PowerScore { get; private set; }
        public NationPowerMetrics(string nationId, string cultureKey, int cityCount, int totalEffectiveLevels, long treasury, int alliedCount, int hostileCount, bool isExiled)
        {
            P12Validation.Token(nationId, "nationId"); P12Validation.Token(cultureKey, "cultureKey"); if (cityCount < 0 || totalEffectiveLevels < 0 || treasury < 0 || alliedCount < 0 || hostileCount < 0) throw new ArgumentOutOfRangeException("metrics");
            NationId = nationId; CultureKey = cultureKey; CityCount = cityCount; TotalEffectiveLevels = totalEffectiveLevels; Treasury = treasury; AlliedCount = alliedCount; HostileCount = hostileCount; IsExiled = isExiled; PowerScore = Math.Max(0L, checked(totalEffectiveLevels * 1000L + treasury / 1000L + alliedCount * 500L - hostileCount * 200L));
        }
    }
    public sealed class WorldBalanceReport
    {
        public ReadOnlyCollection<NationPowerMetrics> Metrics { get; private set; } public long TotalPowerScore { get; private set; } public string DominantNationId { get; private set; } public double DominantShareRatio { get; private set; } public int ExiledCount { get; private set; } public bool IsBalanced { get; private set; } public ReadOnlyCollection<string> Warnings { get; private set; }
        internal WorldBalanceReport(List<NationPowerMetrics> metrics, double maxRatio, int maxExiled)
        {
            metrics = metrics.OrderByDescending(x => x.PowerScore).ThenBy(x => x.NationId, StringComparer.Ordinal).ToList(); Metrics = metrics.AsReadOnly(); foreach (NationPowerMetrics m in metrics) { TotalPowerScore = checked(TotalPowerScore + m.PowerScore); if (m.IsExiled) ExiledCount++; }
            DominantNationId = metrics.Count == 0 ? null : metrics[0].NationId; DominantShareRatio = TotalPowerScore == 0 ? 0.0 : (double)metrics[0].PowerScore / TotalPowerScore; IsBalanced = DominantShareRatio <= maxRatio && ExiledCount <= maxExiled;
            List<string> warnings = new List<string>(); if (DominantShareRatio > maxRatio) warnings.Add("Dominant nation exceeds the maximum share"); if (ExiledCount > maxExiled) warnings.Add("Exiled nation count exceeds the maximum"); if (metrics.Sum(x => x.CityCount) != 24) warnings.Add("Total city count is not 24"); Warnings = warnings.AsReadOnly();
        }
    }
    public static class SixNationBalanceEvaluator
    {
        public static WorldBalanceReport Evaluate(WorldDiplomacyAndGrowthEngine engine, IDictionary<string, long> treasuries, long atTick, double maxDominanceRatio = 0.45, int maxAllowedExiled = 1)
        {
            if (engine == null || treasuries == null) throw new ArgumentNullException(engine == null ? "engine" : "treasuries"); if (engine.IsFaulted) throw new InvalidOperationException("Engine is faulted"); if (Double.IsNaN(maxDominanceRatio) || maxDominanceRatio <= 0 || maxDominanceRatio > 1) throw new ArgumentOutOfRangeException("maxDominanceRatio"); if (maxAllowedExiled < 0) throw new ArgumentOutOfRangeException("maxAllowedExiled"); if (atTick < engine.StartTick) throw new ArgumentOutOfRangeException("atTick"); engine.Validate();
            List<WorldBaselineNation> nations = engine.BaselineNations.ToList(); List<WorldBaselineCity> cities = engine.BaselineCities.ToList(); List<NationPowerMetrics> metrics = new List<NationPowerMetrics>();
            foreach (WorldBaselineNation n in nations)
            {
                long treasury; if (!treasuries.TryGetValue(n.NationId, out treasury) || treasury < 0) throw new ArgumentException("Missing or negative treasury: " + n.NationId, "treasuries");
                int count = 0, levels = 0, allies = 0, hostile = 0;
                foreach (WorldBaselineCity c in cities) if (engine.GetCityController(c.CityId, atTick) == n.NationId) { count++; levels = checked(levels + engine.GetCityEffectiveLevel(c.CityId, atTick)); }
                foreach (WorldBaselineNation other in nations) if (other.NationId != n.NationId)
                {
                    DiplomacyStance stance = DiplomacyStance.Neutral;
                    foreach (DiplomacyTransitionRecord d in engine.DiplomacyJournal) if (d.Tick <= atTick && ((d.NationA == n.NationId && d.NationB == other.NationId) || (d.NationB == n.NationId && d.NationA == other.NationId))) stance = d.NewStance;
                    if (stance == DiplomacyStance.Allied) allies++; else if (stance == DiplomacyStance.Hostile) hostile++;
                }
                metrics.Add(new NationPowerMetrics(n.NationId, n.CultureKey, count, levels, treasury, allies, hostile, count == 0));
            }
            return new WorldBalanceReport(metrics, maxDominanceRatio, maxAllowedExiled);
        }
    }
}
