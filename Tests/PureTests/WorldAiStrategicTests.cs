using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class WorldAiStrategicTests
    {
        private static WorldDiplomacyAndGrowthEngine NewEngine()
        {
            var nations = new List<WorldBaselineNation>(); var cities = new List<WorldBaselineCity>();
            var doctrines = NationDoctrineProfile.CreateDefaultSix();
            for (int i = 0; i < 6; i++)
            {
                string culture = doctrines[i].CultureKey;
                nations.Add(new WorldBaselineNation("n" + i, "ng" + i, culture, "Nation" + i, "c" + i + "4"));
                for (int l = 1; l <= 4; l++) cities.Add(new WorldBaselineCity("c" + i + l, "g" + i + l, culture, "n" + i, l));
            }
            return new WorldDiplomacyAndGrowthEngine("scope", 0, nations, cities);
        }
        private static WorldAiStrategicSimulator Sim(string seed) { return new WorldAiStrategicSimulator(NewEngine(), seed); }
        private static List<NationDoctrineProfile> Profiles(int aggression, int diplomacy, int coalition, float multiplier)
        { return NationDoctrineProfile.CreateDefaultSix().Select(p => new NationDoctrineProfile(p.CultureKey, aggression, diplomacy, 50, coalition, multiplier)).ToList(); }
        private static void EqualActions(StrategicActionLogEntry a, StrategicActionLogEntry b)
        {
            PureAssert.AreEqual(a.TurnIndex, b.TurnIndex); PureAssert.AreEqual(a.Tick, b.Tick); PureAssert.AreEqual(a.NationId, b.NationId);
            PureAssert.AreEqual(a.ActionKind, b.ActionKind); PureAssert.AreEqual(a.TargetId, b.TargetId); PureAssert.AreEqual(a.Cause, b.Cause);
            PureAssert.AreEqual(a.TreasuryDelta, b.TreasuryDelta); PureAssert.AreEqual(a.Detail, b.Detail);
        }
        private static void EqualSummary(StrategicSimulationSummary a, StrategicSimulationSummary b)
        {
            PureAssert.AreEqual(a.Seed, b.Seed); PureAssert.AreEqual(a.TurnsExecuted, b.TurnsExecuted); PureAssert.AreEqual(a.LastTick, b.LastTick);
            PureAssert.AreEqual(a.FinalThreatPoints, b.FinalThreatPoints); PureAssert.AreEqual(a.FinalThreatPhase, b.FinalThreatPhase);
            foreach (var kv in a.TotalActionsByKind) PureAssert.AreEqual(kv.Value, b.TotalActionsByKind[kv.Key]);
            foreach (var kv in a.FinalTreasuries) PureAssert.AreEqual(kv.Value, b.FinalTreasuries[kv.Key]);
            foreach (var kv in a.FinalCityCountsByNation) PureAssert.AreEqual(kv.Value, b.FinalCityCountsByNation[kv.Key]);
            PureAssert.IsTrue(a.ExiledNationIds.SequenceEqual(b.ExiledNationIds)); PureAssert.AreEqual(a.TurnHistory.Count, b.TurnHistory.Count);
            for (int i = 0; i < a.TurnHistory.Count; i++)
            {
                var x = a.TurnHistory[i]; var y = b.TurnHistory[i];
                PureAssert.AreEqual(x.TurnIndex, y.TurnIndex); PureAssert.AreEqual(x.Tick, y.Tick); PureAssert.AreEqual(x.ExpiredTrucesCount, y.ExpiredTrucesCount);
                PureAssert.AreEqual(x.ThreatPointsAfter, y.ThreatPointsAfter); PureAssert.AreEqual(x.ThreatPhaseAfter, y.ThreatPhaseAfter); PureAssert.AreEqual(x.CoalitionActiveAfter, y.CoalitionActiveAfter);
                foreach (var kv in x.NationTreasuriesAfter) PureAssert.AreEqual(kv.Value, y.NationTreasuriesAfter[kv.Key]);
                PureAssert.AreEqual(x.Actions.Count, y.Actions.Count); for (int j = 0; j < x.Actions.Count; j++) EqualActions(x.Actions[j], y.Actions[j]);
            }
        }
        private static void SameXml(WorldDiplomacyAndGrowthEngine a, WorldDiplomacyAndGrowthEngine b)
        { PureAssert.IsTrue(Encoding.UTF8.GetBytes(WorldDiplomacyXmlCodec.Serialize(a)).SequenceEqual(Encoding.UTF8.GetBytes(WorldDiplomacyXmlCodec.Serialize(b)))); }
        public static void Register(TestSuiteRunner r)
        {
            r.Add("AI defaults six distinct cultures", delegate { var p = NationDoctrineProfile.CreateDefaultSix(); PureAssert.AreEqual(6, p.Count); PureAssert.AreEqual(6, p.Select(x => x.CultureKey).Distinct().Count()); });
            foreach (var item in NationDoctrineProfile.CreateDefaultSix()) { var p = item; r.Add("AI default ranges " + p.CultureKey, delegate { PureAssert.IsTrue(p.Aggression >= 0 && p.Aggression <= 100 && p.DiplomacyAffinity >= 0 && p.DiplomacyAffinity <= 100 && p.GrowthPriority >= 0 && p.GrowthPriority <= 100 && p.CoalitionCommitment >= 0 && p.CoalitionCommitment <= 100 && p.GrowthCostMultiplier > 0 && !Single.IsNaN(p.GrowthCostMultiplier) && !Single.IsInfinity(p.GrowthCostMultiplier)); }); }
            r.Add("AI null engine", delegate { PureAssert.Throws<ArgumentNullException>(delegate { new WorldAiStrategicSimulator(null, "s"); }); });
            r.Add("AI faulted engine", delegate { var e = NewEngine(); typeof(WorldDiplomacyAndGrowthEngine).GetProperty("IsFaulted").GetSetMethod(true).Invoke(e, new object[] { true }); PureAssert.Throws<ArgumentException>(delegate { new WorldAiStrategicSimulator(e, "s"); }); });
            foreach (string seed in new string[] { null, "", " ", "a\nb", " a" }) { string s = seed; r.Add("AI invalid seed " + (s == null ? "null" : s.Replace("\n", "control")) + " length " + (s == null ? -1 : s.Length), delegate { PureAssert.Throws<ArgumentException>(delegate { new WorldAiStrategicSimulator(NewEngine(), s); }); }); }
            foreach (long value in new long[] { 0, -1 }) { long v = value; r.Add("AI invalid turn length " + v, delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new WorldAiStrategicSimulator(NewEngine(), "s", v); }); }); }
            r.Add("AI negative treasury", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new WorldAiStrategicSimulator(NewEngine(), "s", 1, null, -1); }); });
            r.Add("AI missing doctrine", delegate { var p = NationDoctrineProfile.CreateDefaultSix().ToList(); p.RemoveAt(0); PureAssert.Throws<ArgumentException>(delegate { new WorldAiStrategicSimulator(NewEngine(), "s", 1, p); }); });
            r.Add("AI duplicate doctrine", delegate { var p = NationDoctrineProfile.CreateDefaultSix().ToList(); p[0] = p[1]; PureAssert.Throws<ArgumentException>(delegate { new WorldAiStrategicSimulator(NewEngine(), "s", 1, p); }); });
            r.Add("AI unknown doctrine", delegate { var p = NationDoctrineProfile.CreateDefaultSix().ToList(); p[0] = new NationDoctrineProfile("unknown", 0, 0, 0, 0, 1); PureAssert.Throws<ArgumentException>(delegate { new WorldAiStrategicSimulator(NewEngine(), "s", 1, p); }); });
            r.Add("AI null doctrine", delegate { var p = NationDoctrineProfile.CreateDefaultSix().ToList(); p[0] = null; PureAssert.Throws<ArgumentException>(delegate { new WorldAiStrategicSimulator(NewEngine(), "s", 1, p); }); });
            for (int field = 0; field < 4; field++) foreach (int invalid in new int[] { -1, 101 }) { int f = field, v = invalid; r.Add("AI score range " + f + " " + v, delegate { int[] scores = { 50, 50, 50, 50 }; scores[f] = v; PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new NationDoctrineProfile("x", scores[0], scores[1], scores[2], scores[3], 1); }); }); }
            foreach (float value in new float[] { 0, -1, Single.NaN, Single.PositiveInfinity, Single.NegativeInfinity }) { float v = value; r.Add("AI invalid multiplier " + v, delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new NationDoctrineProfile("x", 0, 0, 0, 0, v); }); }); }
            foreach (int value in new int[] { 0, -1 }) { int v = value; r.Add("AI invalid run turns " + v, delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Sim("s").RunTurns(v); }); }); }
            r.Add("AI unknown treasury", delegate { PureAssert.Throws<KeyNotFoundException>(delegate { Sim("s").GetTreasury("unknown"); }); });

            r.Add("AI 25 turns full deterministic history and XML bytes", delegate { var a = Sim("same"); var b = Sim("same"); EqualSummary(a.RunTurns(25), b.RunTurns(25)); SameXml(a.Engine, b.Engine); });
            r.Add("AI step and batch full equivalence", delegate { var a = Sim("same"); var b = Sim("same"); for (int i = 0; i < 10; i++) a.StepTurn(); EqualSummary(a.BuildSummary(), b.RunTurns(10)); SameXml(a.Engine, b.Engine); });
            r.Add("AI different seed branches actions", delegate { var a = Sim("alpha"); var b = Sim("beta"); a.RunTurns(10); b.RunTurns(10); PureAssert.IsTrue(a.ReadActionLog().Zip(b.ReadActionLog(), (x, y) => x.ActionKind != y.ActionKind || x.TargetId != y.TargetId).Any(x => x)); });
            r.Add("AI intermediate engine save restore bytes", delegate { var s = Sim("save"); s.RunTurns(10); var d = WorldDiplomacyXmlCodec.Deserialize(WorldDiplomacyXmlCodec.Serialize(s.Engine), "scope"); d.Validate(); SameXml(s.Engine, d); });
            foreach (string seed in new string[] { "one", "two", "three", "four", "five", "six" }) { string v = seed; r.Add("AI repeatable one turn " + v, delegate { var a = Sim(v); var b = Sim(v); EqualSummary(a.RunTurns(1), b.RunTurns(1)); SameXml(a.Engine, b.Engine); }); }

            foreach (int nation in Enumerable.Range(0, 6)) { int n = nation; r.Add("AI income exact nation " + n, delegate { var e = NewEngine(); var income = e.ComputeAllNationIncomes(0, 1)["n" + n]; var s = new WorldAiStrategicSimulator(e, "income", 1, Profiles(0, 0, 0, 1), 0); var t = s.StepTurn(); var a = t.Actions.Single(x => x.NationId == "n" + n); PureAssert.AreEqual(income + a.TreasuryDelta, s.GetTreasury("n" + n)); PureAssert.AreEqual(30L, income); }); }
            foreach (int level in new int[] { 1, 2, 3 }) { int l = level; r.Add("AI growth level " + l + " cost and minimum", delegate { var e = NewEngine(); for (int k = 1; k < l; k++) e.ChangeCityLevel("prep" + k, "c01", k + 1, 0); if (l == 3) e.ChangeCityLevel("prep-other", "c02", 3, 0); var s = new WorldAiStrategicSimulator(e, "growth", 1, Profiles(0, 0, 0, 1), 2000000); var a = s.StepTurn().Actions.Single(x => x.NationId == "n0"); PureAssert.AreEqual(StrategicActionKind.InvestCityGrowth, a.ActionKind); PureAssert.AreEqual("c01", a.TargetId); PureAssert.AreEqual(-(250000L * l), a.TreasuryDelta); PureAssert.AreEqual(l + 1, e.GetCityEffectiveLevel("c01", 1)); }); }
            r.Add("AI coalition defense reduces threat and clears ceasefire", delegate { var e = NewEngine(); e.ChangeDiplomacy("hostile", "n0", "n1", DiplomacyStance.Hostile, -10, 0, 0); e.AdvanceReductionThreat("threat", 850, 0); var s = new WorldAiStrategicSimulator(e, "coalition", 1, Profiles(100, 0, 100, 1), 1000000); var t = s.StepTurn(); var a = t.Actions.First(); PureAssert.AreEqual(StrategicActionKind.CoalitionDefense, a.ActionKind); PureAssert.AreEqual(-150000L, a.TreasuryDelta); PureAssert.IsTrue(t.ThreatPointsAfter < 850); PureAssert.IsFalse(e.Threat.CoalitionActive); PureAssert.IsFalse(e.GetRelation("n0", "n1").CoalitionCeasefire); });
            r.Add("AI coalition prevents captures while active", delegate { var e = NewEngine(); e.ChangeDiplomacy("hostile", "n0", "n1", DiplomacyStance.Hostile, -10, 0, 0); e.AdvanceReductionThreat("threat", 900, 0); var s = new WorldAiStrategicSimulator(e, "coalition", 1, Profiles(100, 0, 0, 100), 1000000); var t = s.StepTurn(); PureAssert.IsFalse(t.Actions.Any(x => x.ActionKind == StrategicActionKind.LaunchCapture || x.ActionKind == StrategicActionKind.DeclareHostility)); PureAssert.IsTrue(e.GetRelation("n0", "n1").CoalitionCeasefire); });
            r.Add("AI capture hostile with exact cost", delegate {
                var e = NewEngine();
                e.ChangeDiplomacy("hostile", "n0", "n1", DiplomacyStance.Hostile, -10, 0, 0);
                var s = new WorldAiStrategicSimulator(e, "capture", 1, Profiles(100, 0, 0, 100), 1000000);
                // Balance722 requires three hostile turns before a capture is possible.
                for (int turn = 1; turn < 3; ++turn)
                    PureAssert.IsFalse(s.StepTurn().Actions.Any(x => x.ActionKind == StrategicActionKind.LaunchCapture));
                var a = s.StepTurn().Actions.First(x => x.ActionKind == StrategicActionKind.LaunchCapture);
                PureAssert.AreEqual(-400000L, a.TreasuryDelta);
                PureAssert.AreEqual(a.NationId, e.GetCityController(a.TargetId, 3));
            });
            r.Add("AI reclaim evacuated city", delegate { var e = NewEngine(); e.EvacuateCity("evac", "c01", 0); var s = new WorldAiStrategicSimulator(e, "reclaim", 1, Profiles(0, 0, 0, 1), 0); var a = s.StepTurn().Actions.First(); PureAssert.AreEqual(StrategicActionKind.ReclaimCity, a.ActionKind); PureAssert.AreEqual("c01", a.TargetId); PureAssert.AreEqual(CityGovernanceStatus.Normal, e.GetCityGovernanceStatus("c01", 1)); });
            r.Add("AI siege evacuation protects capital", delegate { var e = NewEngine(); e.AdvanceReductionThreat("threat", 650, 0); var s = new WorldAiStrategicSimulator(e, "evacuate", 1, Profiles(0, 0, 0, 100), 0); var t = s.RunTurns(8); var evacuations = t.TurnHistory.SelectMany(x => x.Actions).Where(x => x.ActionKind == StrategicActionKind.EvacuateCity).ToList(); PureAssert.IsTrue(evacuations.Count > 0); foreach (var a in evacuations) PureAssert.AreNotEqual("c" + a.NationId.Substring(1) + "4", a.TargetId); });
            r.Add("AI exile holds each turn", delegate { var e = NewEngine(); for (int i = 1; i <= 4; i++) e.RecordCityCapture("take" + i, "c0" + i, "n1", 0); var s = new WorldAiStrategicSimulator(e, "exile", 1, Profiles(0, 0, 0, 1), 0); s.RunTurns(4); foreach (var a in s.ReadActionLog().Where(x => x.NationId == "n0")) { PureAssert.AreEqual(StrategicActionKind.Hold, a.ActionKind); PureAssert.AreEqual("Exiled", a.Detail); } PureAssert.IsTrue(s.BuildSummary().ExiledNationIds.Contains("n0")); });
            r.Add("AI no eligible actions hold", delegate { var s = new WorldAiStrategicSimulator(NewEngine(), "hold", 1, Profiles(0, 0, 0, 1), 0); PureAssert.IsTrue(s.StepTurn().Actions.All(x => x.ActionKind == StrategicActionKind.Hold)); });
            r.Add("AI truce expiration counted", delegate { var e = NewEngine(); e.ChangeDiplomacy("truce", "n0", "n1", DiplomacyStance.Truce, 0, 1, 0); var s = new WorldAiStrategicSimulator(e, "truce", 1, Profiles(0, 0, 0, 1), 0); PureAssert.AreEqual(1, s.StepTurn().ExpiredTrucesCount); });
            foreach (StrategicActionKind kind in new StrategicActionKind[] { StrategicActionKind.ProposeAlliance, StrategicActionKind.ProposeTruce, StrategicActionKind.DeclareHostility }) { var expected = kind; r.Add("AI diplomacy action " + expected, delegate { var e = NewEngine(); if (expected == StrategicActionKind.ProposeTruce) e.ChangeDiplomacy("hostile", "n0", "n1", DiplomacyStance.Hostile, -10, 0, 0); var s = new WorldAiStrategicSimulator(e, "diplomacy", 1, Profiles(expected == StrategicActionKind.DeclareHostility ? 100 : 0, expected == StrategicActionKind.DeclareHostility ? 0 : 100, 0, 100), 0); var actions = s.RunTurns(8).TurnHistory.SelectMany(x => x.Actions).Where(x => x.ActionKind == expected).ToList(); PureAssert.IsTrue(actions.Count > 0); e.Validate(); }); }
            foreach (int nation in Enumerable.Range(0, 6)) { int n = nation; r.Add("AI summary initial treasury " + n, delegate { var s = Sim("summary"); PureAssert.AreEqual(100000L, s.BuildSummary().FinalTreasuries["n" + n]); }); }
            foreach (int turns in new int[] { 1, 2, 3, 4, 5, 6, 7, 8 }) { int count = turns; r.Add("AI audit turn count " + count, delegate { var s = Sim("audit"); var result = s.RunTurns(count); PureAssert.AreEqual(count, result.TurnsExecuted); PureAssert.AreEqual(60000L * count, result.LastTick); PureAssert.AreEqual(6 * count, s.ReadActionLog().Count); PureAssert.AreEqual(6 * count, result.TotalActionsByKind.Values.Sum()); PureAssert.AreEqual(24, result.FinalCityCountsByNation.Values.Sum()); PureAssert.AreEqual(6 * count, s.ReadActionLog().Select(x => x.Cause).Distinct().Count()); }); }
            r.Add("AI one active city protected from evacuation", delegate { var e = NewEngine(); for (int i = 1; i <= 3; i++) e.RecordCityCapture("lost" + i, "c0" + i, "n1", 0); e.AdvanceReductionThreat("siege", 650, 0); var s = new WorldAiStrategicSimulator(e, "single", 1, Profiles(0, 0, 0, 100), 0); s.RunTurns(10); PureAssert.IsFalse(s.ReadActionLog().Any(x => x.NationId == "n0" && x.ActionKind == StrategicActionKind.EvacuateCity)); PureAssert.AreEqual(CityGovernanceStatus.Normal, e.GetCityGovernanceStatus("c04", s.LastProcessedTick)); });
            r.Add("AI noncapital sole active city protected", delegate { var e = NewEngine(); e.RecordCityCapture("lost1", "c01", "n1", 0); e.RecordCityCapture("lost2", "c02", "n1", 0); e.RecordCityCapture("lost4", "c04", "n1", 0); e.AdvanceReductionThreat("siege", 650, 0); var s = new WorldAiStrategicSimulator(e, "single", 1, Profiles(0, 0, 0, 100), 0); s.RunTurns(10); PureAssert.IsFalse(s.ReadActionLog().Any(x => x.NationId == "n0" && x.ActionKind == StrategicActionKind.EvacuateCity)); });
            r.Add("AI all cities max level holds despite treasury", delegate { var e = NewEngine(); for (int i = 1; i <= 3; i++) for (int l = i + 1; l <= 4; l++) e.ChangeCityLevel("max" + i + "-" + l, "c0" + i, l, 0); var s = new WorldAiStrategicSimulator(e, "max", 1, Profiles(0, 0, 0, 1), 1000000); PureAssert.AreEqual(StrategicActionKind.Hold, s.StepTurn().Actions.First().ActionKind); });
            r.Add("AI capture and original owner reclaim preserve 24 cities", delegate { var e = NewEngine(); e.RecordCityCapture("take", "c01", "n1", 0); e.RecordCityCapture("return", "c01", "n0", 0); var s = new WorldAiStrategicSimulator(e, "count", 1, Profiles(0, 0, 0, 1), 0); PureAssert.AreEqual(24, s.RunTurns(2).FinalCityCountsByNation.Values.Sum()); PureAssert.AreEqual("n0", e.GetCityController("c01", 2)); });
            r.Add("AI initial summary has no actions", delegate { var s = Sim("initial"); var result = s.BuildSummary(); PureAssert.AreEqual(0, result.TurnsExecuted); PureAssert.AreEqual(0L, result.LastTick); PureAssert.AreEqual(0, result.TotalActionsByKind.Values.Sum()); PureAssert.AreEqual(24, result.FinalCityCountsByNation.Values.Sum()); });
            r.Add("AI truce before expiry remains protected", delegate { var e = NewEngine(); e.ChangeDiplomacy("truce", "n0", "n1", DiplomacyStance.Truce, 0, 10, 0); var s = new WorldAiStrategicSimulator(e, "protect", 1, Profiles(100, 0, 0, 100), 1000000); var t = s.StepTurn(); PureAssert.AreEqual(0, t.ExpiredTrucesCount); PureAssert.IsFalse(t.Actions.Any(x => x.ActionKind == StrategicActionKind.LaunchCapture && ((x.NationId == "n0" && x.TargetId.StartsWith("c1")) || (x.NationId == "n1" && x.TargetId.StartsWith("c0"))))); PureAssert.AreEqual(DiplomacyStance.Truce, e.GetRelation("n0", "n1").Stance); });
            r.Add("AI 50 turns validation and XML round trip", delegate { var s = Sim("long"); var result = s.RunTurns(50); s.Engine.Validate(); var d = WorldDiplomacyXmlCodec.Deserialize(WorldDiplomacyXmlCodec.Serialize(s.Engine), "scope"); d.Validate(); SameXml(s.Engine, d); PureAssert.AreEqual(24, result.FinalCityCountsByNation.Values.Sum()); PureAssert.AreEqual(300, s.ReadActionLog().Select(x => x.Cause).Distinct().Count()); });
        }
    }
}
