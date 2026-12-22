using System;
using System.Collections.Generic;
using System.Linq;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class FactionReplacementAndSwarmTests
    {
        private static WorldDiplomacyAndGrowthEngine Engine()
        {
            var nations = new List<WorldBaselineNation>(); var cities = new List<WorldBaselineCity>();
            var profiles = NationDoctrineProfile.CreateDefaultSix();
            for (int i = 0; i < 6; i++)
            {
                string culture = profiles[i].CultureKey;
                nations.Add(new WorldBaselineNation("n" + i, "ng" + i, culture, "Nation" + i, "c" + i + "4"));
                for (int j = 1; j <= 4; j++) cities.Add(new WorldBaselineCity("c" + i + j, "g" + i + j, culture, "n" + i, j));
            }
            return new WorldDiplomacyAndGrowthEngine("p12", 0, nations, cities);
        }
        private static Dictionary<string, long> Funds() { return Enumerable.Range(0, 6).ToDictionary(i => "n" + i, i => 0L); }
        private static NationPowerMetrics Metric(WorldDiplomacyAndGrowthEngine e, long tick, string id) { return SixNationBalanceEvaluator.Evaluate(e, Funds(), tick).Metrics.Single(x => x.NationId == id); }
        private static SwarmUnitSpec Unit(string name, int cost, int share) { return new SwarmUnitSpec(name, "unit", "unit", SwarmUnitRole.Scout, cost, ReductionThreatPhase.Scouting, share); }
        public static void Register(TestSuiteRunner r)
        {
            Replacement(r); Swarm(r); Balance(r);
        }
        private static void Replacement(TestSuiteRunner r)
        {
            r.Add("P12 replacement matrix audit", delegate { var rules = InheritanceFactionReplacementTable.CreateStandardFullMatrix(); var a = InheritanceFactionReplacementTable.AuditCoverage(rules, InheritanceFactionReplacementTable.StandardVanillaFactions); PureAssert.AreEqual(54, rules.Count); PureAssert.AreEqual(9, a.CoveredVanillaFactionsCount); PureAssert.AreEqual(6, a.CoveredChannelCount); PureAssert.IsTrue(a.IsComplete); PureAssert.AreEqual(0, a.MissingPairs.Count); PureAssert.AreEqual(0, a.PolicyViolations.Count); });
            foreach (string item in InheritanceFactionReplacementTable.StandardVanillaFactions) foreach (EncounterChannel value in Enum.GetValues(typeof(EncounterChannel)))
            {
                string faction = item; EncounterChannel channel = value;
                r.Add("P12 resolve " + faction + " " + channel, delegate { var rules = InheritanceFactionReplacementTable.CreateStandardFullMatrix(); var rule = InheritanceFactionReplacementTable.Resolve(rules, faction, channel, new string[] { "ROYALTY", "biotech" }); PureAssert.IsNotNull(rule); PureAssert.AreEqual(faction, rule.VanillaFactionDefName); PureAssert.AreEqual(channel, rule.Channel); bool swarm = faction == "Mechanoid" || faction == "Insect"; PureAssert.AreEqual(swarm ? ReplacementPolicy.ReplaceWithReductionSwarm : ReplacementPolicy.ReplaceWithSixNations, rule.Policy); PureAssert.AreEqual(swarm ? null : "any-nation", rule.TargetCultureKey); PureAssert.AreEqual(faction == "Empire" ? "royalty" : null, rule.RequiresDlc); if (faction == "Empire") PureAssert.IsNull(InheritanceFactionReplacementTable.Resolve(rules, faction, channel)); else PureAssert.IsNotNull(InheritanceFactionReplacementTable.Resolve(rules, faction, channel)); });
            }
            r.Add("P12 custom biotech gated", delegate { var rule = new FactionReplacementRule("PirateWaster", EncounterChannel.Raid, ReplacementPolicy.Suppress, null, "biotech"); PureAssert.IsNull(InheritanceFactionReplacementTable.Resolve(new[] { rule }, "PirateWaster", EncounterChannel.Raid)); PureAssert.IsNotNull(InheritanceFactionReplacementTable.Resolve(new[] { rule }, "PirateWaster", EncounterChannel.Raid, new[] { "BIOTECH" })); });
            foreach (string name in new[] { "HoraxCult", "Entities", "SomeAnomalyFaction" }) { string n = name; r.Add("P12 reject anomaly " + n, delegate { PureAssert.Throws<ArgumentException>(delegate { new FactionReplacementRule(n, EncounterChannel.Raid, ReplacementPolicy.Suppress, null, null); }); PureAssert.Throws<ArgumentException>(delegate { InheritanceFactionReplacementTable.Resolve(InheritanceFactionReplacementTable.CreateStandardFullMatrix(), n, EncounterChannel.Raid); }); PureAssert.IsFalse(InheritanceFactionReplacementTable.AuditCoverage(new FactionReplacementRule[0], new[] { n }).IsComplete); }); }
            r.Add("P12 reject anomaly dlc", delegate { PureAssert.Throws<ArgumentException>(delegate { new FactionReplacementRule("Pirate", EncounterChannel.Raid, ReplacementPolicy.Suppress, null, "anomaly"); }); });
            r.Add("P12 duplicate audit and resolve", delegate { var a = InheritanceFactionReplacementTable.CreateStandardFullMatrix().ToList(); a.Add(a[0]); PureAssert.IsTrue(InheritanceFactionReplacementTable.AuditCoverage(a, InheritanceFactionReplacementTable.StandardVanillaFactions).PolicyViolations.Count > 0); PureAssert.Throws<ArgumentException>(delegate { InheritanceFactionReplacementTable.Resolve(a, a[0].VanillaFactionDefName, a[0].Channel); }); });
            r.Add("P12 missing pair audit", delegate { var a = InheritanceFactionReplacementTable.CreateStandardFullMatrix().ToList(); a.RemoveAt(0); var report = InheritanceFactionReplacementTable.AuditCoverage(a, InheritanceFactionReplacementTable.StandardVanillaFactions); PureAssert.IsFalse(report.IsComplete); PureAssert.AreEqual(1, report.MissingPairs.Count); });
            foreach (string dlc in new[] { "invalid", "ROYALTY", "" }) { string d = dlc; r.Add("P12 invalid dlc " + d, delegate { PureAssert.Throws<ArgumentException>(delegate { new FactionReplacementRule("Pirate", EncounterChannel.Raid, ReplacementPolicy.Suppress, null, d); }); }); }
            foreach (string culture in new string[] { null, "unknown" }) { string c = culture; r.Add("P12 invalid culture " + c, delegate { PureAssert.Throws<ArgumentException>(delegate { new FactionReplacementRule("Pirate", EncounterChannel.Raid, ReplacementPolicy.ReplaceWithSixNations, c, null); }); }); }
            foreach (ReplacementPolicy value in new[] { ReplacementPolicy.Suppress, ReplacementPolicy.ReplaceWithIndependentGuild, ReplacementPolicy.ReplaceWithReductionSwarm }) { ReplacementPolicy p = value; r.Add("P12 extraneous culture " + p, delegate { PureAssert.Throws<ArgumentException>(delegate { new FactionReplacementRule("Pirate", EncounterChannel.Raid, p, "forge", null); }); }); }
            r.Add("P12 invalid channel", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new FactionReplacementRule("Pirate", (EncounterChannel)99, ReplacementPolicy.Suppress, null, null); }); });
            r.Add("P12 invalid policy", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new FactionReplacementRule("Pirate", EncounterChannel.Raid, (ReplacementPolicy)99, null, null); }); });
        }
        private static void Swarm(TestSuiteRunner r)
        {
            r.Add("P12 swarm five roles", delegate { var units = ReductionSwarmPlanner.CreateStandardUnits(); PureAssert.AreEqual(5, units.Count); PureAssert.AreEqual(5, units.Select(x => x.Role).Distinct().Count()); });
            foreach (SwarmUnitSpec item in ReductionSwarmPlanner.CreateStandardUnits()) { SwarmUnitSpec u = item; r.Add("P12 unit spec " + u.Role, delegate { PureAssert.IsTrue(u.DefName.StartsWith("INH_Swarm_")); PureAssert.IsTrue(u.CombatCost > 0 && u.MaxSharePercent >= 1 && u.MaxSharePercent <= 100); PureAssert.IsTrue(u.MinPhase >= ReductionThreatPhase.Scouting && u.MinPhase <= ReductionThreatPhase.Cataclysm); }); }
            r.Add("P12 dormant rejected", delegate { PureAssert.Throws<InvalidOperationException>(delegate { ReductionSwarmPlanner.BuildEncounter(ReductionThreatPhase.Dormant, 100, "s"); }); });
            foreach (int value in new[] { 0, -1 }) { int n = value; r.Add("P12 invalid budget " + n, delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { ReductionSwarmPlanner.BuildEncounter(ReductionThreatPhase.Scouting, n, "s"); }); }); }
            foreach (string value in new string[] { null, "", " ", "a\nb" }) { string s = value; r.Add("P12 invalid seed " + (s == null ? "null" : s.Length.ToString() + s.Replace('\n', '!')), delegate { PureAssert.Throws<ArgumentException>(delegate { ReductionSwarmPlanner.BuildEncounter(ReductionThreatPhase.Scouting, 100, s); }); }); }
            r.Add("P12 insufficient budget", delegate { var p = ReductionSwarmPlanner.BuildEncounter(ReductionThreatPhase.Scouting, 49, "s"); PureAssert.AreEqual(0, p.TotalUnits); PureAssert.AreEqual(0, p.SpentPoints); PureAssert.AreEqual(49, p.RemainingPoints); });
            foreach (ReductionThreatPhase value in new[] { ReductionThreatPhase.Scouting, ReductionThreatPhase.Raiding, ReductionThreatPhase.Siege, ReductionThreatPhase.Cataclysm })
            {
                ReductionThreatPhase phase = value;
                foreach (int amount in new[] { 500, 2000, 10000 }) { int budget = amount; r.Add("P12 swarm phase budget " + phase + " " + budget, delegate { var p = ReductionSwarmPlanner.BuildEncounter(phase, budget, "phase"); PureAssert.AreEqual(budget, p.SpentPoints + p.RemainingPoints); PureAssert.IsTrue(p.SpentPoints <= budget); PureAssert.AreEqual(p.TotalUnits, p.Allocations.Sum(x => x.Count)); PureAssert.IsTrue(p.Allocations.All(x => x.UnitSpec.MinPhase <= phase && x.SubtotalCost == x.Count * x.UnitSpec.CombatCost)); foreach (var group in p.Allocations.GroupBy(x => x.UnitSpec.Role)) PureAssert.IsTrue((long)group.Sum(x => x.SubtotalCost) * 100 <= (long)budget * group.Min(x => x.UnitSpec.MaxSharePercent)); }); }
                r.Add("P12 swarm phase unlock " + phase, delegate { var units = ReductionSwarmPlanner.CreateStandardUnits(); var eligible = units.Where(x => x.MinPhase <= phase).ToList(); PureAssert.AreEqual((int)phase == 1 ? 1 : (int)phase == 2 ? 3 : (int)phase == 3 ? 4 : 5, eligible.Count); foreach (var u in eligible) { bool seen = Enumerable.Range(0, 100).Any(i => ReductionSwarmPlanner.BuildEncounter(phase, 10000, "unlock" + i).Allocations.Any(x => x.UnitSpec.Role == u.Role)); PureAssert.IsTrue(seen); } });
            }
            r.Add("P12 swarm deterministic allocations", delegate { var a = ReductionSwarmPlanner.BuildEncounter(ReductionThreatPhase.Cataclysm, 10000, "same"); var b = ReductionSwarmPlanner.BuildEncounter(ReductionThreatPhase.Cataclysm, 10000, "same"); PureAssert.AreEqual(a.SpentPoints, b.SpentPoints); PureAssert.AreEqual(a.Digest, b.Digest); PureAssert.IsTrue(a.Allocations.Select(x => x.UnitSpec.DefName + ":" + x.Count).SequenceEqual(b.Allocations.Select(x => x.UnitSpec.DefName + ":" + x.Count))); });
            r.Add("P12 swarm different seeds change composition", delegate { var plans = Enumerable.Range(0, 20).Select(i => ReductionSwarmPlanner.BuildEncounter(ReductionThreatPhase.Cataclysm, 10000, "seed" + i)); PureAssert.IsTrue(plans.Select(p => String.Join(",", p.Allocations.Select(x => x.UnitSpec.DefName + ":" + x.Count))).Distinct().Count() > 1); });
            r.Add("P12 duplicate unit", delegate { var u = Unit("INH_Swarm_X", 1, 100); PureAssert.Throws<ArgumentException>(delegate { ReductionSwarmPlanner.BuildEncounter(ReductionThreatPhase.Scouting, 100, "s", new[] { u, u }); }); });
            r.Add("P12 invalid prefix", delegate { PureAssert.Throws<ArgumentException>(delegate { Unit("Other_X", 1, 100); }); });
            foreach (int value in new[] { 0, -1 }) { int n = value; r.Add("P12 invalid unit cost " + n, delegate { PureAssert.Throws<ArgumentException>(delegate { Unit("INH_Swarm_X", n, 100); }); }); }
            foreach (int value in new[] { 0, 101 }) { int n = value; r.Add("P12 invalid share " + n, delegate { PureAssert.Throws<ArgumentException>(delegate { Unit("INH_Swarm_X", 1, n); }); }); }
        }
        private static void Balance(TestSuiteRunner r)
        {
            r.Add("P12 balance initial aggregate", delegate { var report = SixNationBalanceEvaluator.Evaluate(Engine(), Funds(), 0); PureAssert.IsTrue(report.IsBalanced); PureAssert.AreEqual(60000L, report.TotalPowerScore); PureAssert.IsTrue(Math.Abs(report.DominantShareRatio - 1.0 / 6) < 0.000001); PureAssert.AreEqual(0, report.ExiledCount); PureAssert.AreEqual(0, report.Warnings.Count); });
            foreach (int value in Enumerable.Range(0, 6)) { int n = value; r.Add("P12 balance initial nation " + n, delegate { var m = Metric(Engine(), 0, "n" + n); PureAssert.AreEqual(4, m.CityCount); PureAssert.AreEqual(10, m.TotalEffectiveLevels); PureAssert.AreEqual(10000L, m.PowerScore); PureAssert.AreEqual(0, m.AlliedCount); PureAssert.AreEqual(0, m.HostileCount); PureAssert.IsFalse(m.IsExiled); }); }
            foreach (int value in new[] { 0, 1 }) { int n = value; r.Add("P12 alliance historical n" + n, delegate { var e = Engine(); e.ChangeDiplomacy("ally", "n0", "n1", DiplomacyStance.Allied, 40, 0, 10); var before = Metric(e, 9, "n" + n); var after = Metric(e, 10, "n" + n); PureAssert.AreEqual(0, before.AlliedCount); PureAssert.AreEqual(1, after.AlliedCount); PureAssert.AreEqual(10000L, before.PowerScore); PureAssert.AreEqual(10500L, after.PowerScore); }); }
            foreach (int value in new[] { 0, 1 }) { int n = value; r.Add("P12 hostility historical n" + n, delegate { var e = Engine(); e.ChangeDiplomacy("war", "n0", "n1", DiplomacyStance.Hostile, 0, 0, 10); var before = Metric(e, 9, "n" + n); var after = Metric(e, 10, "n" + n); PureAssert.AreEqual(0, before.HostileCount); PureAssert.AreEqual(1, after.HostileCount); PureAssert.AreEqual(10000L, before.PowerScore); PureAssert.AreEqual(9800L, after.PowerScore); }); }
            foreach (int value in new[] { 0, 1 }) { int n = value; r.Add("P12 capture historical n" + n, delegate { var e = Engine(); e.RecordCityCapture("take", "c01", "n1", 10); var before = Metric(e, 9, "n" + n); var after = Metric(e, 10, "n" + n); int delta = n == 0 ? -1 : 1; PureAssert.AreEqual(4, before.CityCount); PureAssert.AreEqual(4 + delta, after.CityCount); PureAssert.AreEqual(10 + delta, after.TotalEffectiveLevels); PureAssert.AreEqual(10000L + delta * 1000L, after.PowerScore); }); }
            r.Add("P12 growth historical", delegate { var e = Engine(); e.ChangeCityLevel("grow", "c01", 2, 10); var a = Metric(e, 9, "n0"); var b = Metric(e, 10, "n0"); PureAssert.AreEqual(10, a.TotalEffectiveLevels); PureAssert.AreEqual(11, b.TotalEffectiveLevels); PureAssert.AreEqual(10000L, a.PowerScore); PureAssert.AreEqual(11000L, b.PowerScore); PureAssert.AreEqual(4, b.CityCount); });
            r.Add("P12 treasury dominance", delegate { var f = Funds(); f["n0"] = 1000000000L; var report = SixNationBalanceEvaluator.Evaluate(Engine(), f, 0, 0.45); PureAssert.IsTrue(report.DominantShareRatio > 0.45); PureAssert.IsFalse(report.IsBalanced); PureAssert.IsTrue(report.Warnings.Any(x => x.Contains("Dominant"))); });
            r.Add("P12 exile imbalance", delegate { var e = Engine(); for (int i = 1; i <= 4; i++) e.RecordCityCapture("take" + i, "c0" + i, "n1", i); var report = SixNationBalanceEvaluator.Evaluate(e, Funds(), 4, 1.0, 0); PureAssert.AreEqual(1, report.ExiledCount); PureAssert.IsFalse(report.IsBalanced); PureAssert.IsTrue(report.Warnings.Any(x => x.Contains("Exiled"))); });
            r.Add("P12 power nonnegative clamp", delegate { var m = new NationPowerMetrics("n", "forge", 0, 0, 0, 0, 100, true); PureAssert.AreEqual(0L, m.PowerScore); });
            r.Add("P12 simulation 30 turns integration", delegate { var sim = new WorldAiStrategicSimulator(Engine(), "p12"); var summary = sim.RunTurns(30); sim.Engine.Validate(); var report = SixNationBalanceEvaluator.Evaluate(sim.Engine, summary.FinalTreasuries, summary.LastTick); PureAssert.AreEqual(30, summary.TurnsExecuted); PureAssert.AreEqual(24, report.Metrics.Sum(x => x.CityCount)); PureAssert.AreEqual(6, report.Metrics.Count); PureAssert.IsTrue(report.Metrics.Zip(report.Metrics.Skip(1), (a, b) => a.PowerScore >= b.PowerScore).All(x => x)); });
            r.Add("P12 null balance engine", delegate { PureAssert.Throws<ArgumentNullException>(delegate { SixNationBalanceEvaluator.Evaluate(null, Funds(), 0); }); });
            r.Add("P12 null treasuries", delegate { PureAssert.Throws<ArgumentNullException>(delegate { SixNationBalanceEvaluator.Evaluate(Engine(), null, 0); }); });
            r.Add("P12 faulted balance engine", delegate { var e = Engine(); typeof(WorldDiplomacyAndGrowthEngine).GetProperty("IsFaulted").GetSetMethod(true).Invoke(e, new object[] { true }); PureAssert.Throws<InvalidOperationException>(delegate { SixNationBalanceEvaluator.Evaluate(e, Funds(), 0); }); });
            foreach (int value in Enumerable.Range(0, 6)) { int n = value; r.Add("P12 missing treasury " + n, delegate { var f = Funds(); f.Remove("n" + n); PureAssert.Throws<ArgumentException>(delegate { SixNationBalanceEvaluator.Evaluate(Engine(), f, 0); }); }); }
            r.Add("P12 negative treasury", delegate { var f = Funds(); f["n0"] = -1; PureAssert.Throws<ArgumentException>(delegate { SixNationBalanceEvaluator.Evaluate(Engine(), f, 0); }); });
            foreach (double value in new[] { 0.0, 1.1, Double.NaN }) { double ratio = value; r.Add("P12 invalid dominance " + ratio, delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { SixNationBalanceEvaluator.Evaluate(Engine(), Funds(), 0, ratio); }); }); }
            r.Add("P12 negative allowed exile", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { SixNationBalanceEvaluator.Evaluate(Engine(), Funds(), 0, 0.5, -1); }); });
            r.Add("P12 negative evaluation tick", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { SixNationBalanceEvaluator.Evaluate(Engine(), Funds(), -1); }); });
        }
    }
}
