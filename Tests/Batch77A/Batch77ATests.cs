using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class Batch77ATests
{
    private static int checks;
    private static void Check(bool ok, string name) { checks++; if (!ok) throw new Exception(name); }
    private static void Reject(Action action, string name) { checks++; try { action(); } catch (Exception) { return; } throw new Exception(name); }
    private static string Redigest(string xml)
    {
        int start = xml.IndexOf("<battles", StringComparison.Ordinal); int end = xml.IndexOf("</swarmWave>", StringComparison.Ordinal);
        string body = xml.Substring(start, end - start); string hash;
        using (SHA256 sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(body))).Replace("-", "").ToLowerInvariant();
        int digest = xml.IndexOf("StateDigest=\"", StringComparison.Ordinal) + "StateDigest=\"".Length;
        return xml.Substring(0, digest) + hash + xml.Substring(digest + 64);
    }
    private static SwarmWaveRequest Request(string key, SwarmWaveSite site, int scouts, int garrison, int reinforcements, int wall, int turret, int resistance)
    { return new SwarmWaveRequest(key, site, scouts, 0, 0, 0, 0, garrison, reinforcements, wall, turret, resistance); }
    public static int Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        SwarmWaveTacticalSimulatorModel model = new SwarmWaveTacticalSimulatorModel();
        SwarmWaveBattle decisive = model.Resolve(Request("decisive", SwarmWaveSite.DirectCity, 10, 10, 0, 0, 0, 0));
        SwarmWaveBattle costly = model.Resolve(Request("costly", SwarmWaveSite.AlliedCity, 10, 4, 0, 0, 0, 0));
        SwarmWaveBattle retreat = model.Resolve(Request("retreat", SwarmWaveSite.DelegatedOutpost, 10, 2, 0, 0, 0, 0));
        SwarmWaveBattle overrun = model.Resolve(Request("overrun", SwarmWaveSite.DirectCity, 10, 0, 0, 5, 5, 0));
        Check(decisive.Outcome == SwarmWaveOutcome.DecisiveVictory && costly.Outcome == SwarmWaveOutcome.CostlyVictory && retreat.Outcome == SwarmWaveOutcome.TacticalRetreat && overrun.Outcome == SwarmWaveOutcome.Overrun, "four outcome classes");
        Check(overrun.DefenderCasualties == 0 && overrun.AttackerCasualties == 0 && overrun.SteelSalvage == 0 && overrun.ComponentSalvage == 0, "undefended attack");
        Check(retreat.SteelSalvage == 0 && retreat.ComponentSalvage == 0, "retreat cannot salvage");
        Check(decisive.SteelSalvage == decisive.AttackerCasualties * 2 && decisive.ComponentSalvage == decisive.AttackerCasualties / 5, "victory salvage");
        Check(Object.ReferenceEquals(decisive, model.Resolve(Request("decisive", SwarmWaveSite.DirectCity, 10, 10, 0, 0, 0, 0))) && model.Battles.Count == 4, "idempotent retry");
        Reject(delegate { model.Resolve(Request("decisive", SwarmWaveSite.DirectCity, 11, 10, 0, 0, 0, 0)); }, "conflicting cause");
        Check(model.Battles.Count == 4, "conflict does not mutate");
        SwarmWaveBattle unfortified = new SwarmWaveTacticalSimulatorModel().Resolve(Request("u", SwarmWaveSite.DirectCity, 30, 10, 0, 0, 0, 0));
        SwarmWaveBattle fortified = new SwarmWaveTacticalSimulatorModel().Resolve(Request("f", SwarmWaveSite.DirectCity, 30, 10, 0, 5, 5, 0));
        SwarmWaveBattle reinforced = new SwarmWaveTacticalSimulatorModel().Resolve(Request("r", SwarmWaveSite.DirectCity, 30, 10, 10, 0, 0, 0));
        SwarmWaveBattle resistant = new SwarmWaveTacticalSimulatorModel().Resolve(Request("a", SwarmWaveSite.DirectCity, 30, 10, 0, 0, 0, 35));
        Check(fortified.AttackerCasualties > unfortified.AttackerCasualties && fortified.DefenderCasualties < unfortified.DefenderCasualties, "fortification effect");
        Check(reinforced.AttackerCasualties > unfortified.AttackerCasualties, "reinforcement effect");
        Check(resistant.AttackerCasualties < unfortified.AttackerCasualties && resistant.DefenderCasualties > unfortified.DefenderCasualties, "resistance effect");
        for (int role = 0; role < 5; role++)
        {
            int[] a = new int[5]; a[role] = 10;
            SwarmWaveRequest wave = new SwarmWaveRequest("role" + role, SwarmWaveSite.AlliedCity, a[0], a[1], a[2], a[3], a[4], 7, 3, 2, 1, 35);
            Check(wave.CountFor((SwarmUnitRole)role) == 10, "role mapping");
            model.Resolve(wave);
        }
        SwarmEncounterPlan plan = ReductionSwarmPlanner.BuildEncounter(ReductionThreatPhase.Cataclysm, 5000, "seed");
        SwarmWaveRequest converted = SwarmWaveRequest.FromEncounter("plan", SwarmWaveSite.DirectCity, plan, 20, 5, 2, 3, 0);
        Check(converted.Attackers == plan.TotalUnits, "encounter conversion");
        model.Resolve(converted);
        SwarmWaveRequest max = new SwarmWaveRequest("max", SwarmWaveSite.DirectCity, 1000000, 1000000, 1000000, 1000000, 1000000, 1000000, 1000000, 5, 5, 35);
        model.Resolve(max);
        for (int a = 1; a <= 15; a++) for (int d = 0; d <= 15; d++)
        {
            SwarmWaveBattle b = model.Resolve(Request("matrix" + a + "_" + d, (SwarmWaveSite)(d % 3), a, d, d / 2, d % 6, a % 6, d % 36));
            Check(b.DefenderCasualties + b.DefenderSurvivors == b.Request.Defenders && b.AttackerCasualties + b.AttackerSurvivors == b.Request.Attackers && b.GarrisonCasualties <= b.Request.Garrison && b.ReinforcementCasualties <= b.Request.Reinforcements && b.GarrisonCasualties + b.ReinforcementCasualties == b.DefenderCasualties && b.DefenderSurvivors >= 0 && b.AttackerSurvivors >= 0 && b.InfrastructureDamagePercent >= 0 && b.InfrastructureDamagePercent <= 100, "conservation and damage");
        }
        string xml = SwarmWaveSimulatorXmlCodec.Write(model); string digest = SwarmWaveSimulatorXmlCodec.StateDigest(model);
        SwarmWaveTacticalSimulatorModel restored = SwarmWaveSimulatorXmlCodec.Read(xml);
        Check(SwarmWaveSimulatorXmlCodec.Write(restored) == xml && SwarmWaveSimulatorXmlCodec.StateDigest(restored) == digest && digest.Length == 64, "canonical round trip");
        Check(restored.Resolve(Request("decisive", SwarmWaveSite.DirectCity, 10, 10, 0, 0, 0, 0)).Outcome == decisive.Outcome && restored.Battles.Count == model.Battles.Count, "idempotent after load");
        Reject(delegate { SwarmWaveSimulatorXmlCodec.Read(xml.Replace("attackerLoss=\"7\"", "attackerLoss=\"8\"")); }, "result tamper");
        Reject(delegate { SwarmWaveSimulatorXmlCodec.Read(Redigest(xml.Replace("attackerLoss=\"7\"", "attackerLoss=\"8\""))); }, "recomputed digest cannot conceal invalid result");
        Reject(delegate { SwarmWaveSimulatorXmlCodec.Read(xml.Replace("decisive,0,10", "decisive,0,11")); }, "input tamper");
        Reject(delegate { SwarmWaveSimulatorXmlCodec.Read(xml.Replace("StateDigest=\"", "StateDigest=\"0")); }, "digest tamper");
        Reject(delegate { SwarmWaveSimulatorXmlCodec.Read("<!DOCTYPE swarmWave [<!ENTITY x SYSTEM 'file:///x'>]>" + xml); }, "DTD forbidden");
        Reject(delegate { SwarmWaveSimulatorXmlCodec.Read(xml + " "); }, "trailing text");
        Reject(delegate { SwarmWaveSimulatorXmlCodec.Read(xml.Replace("<battles>", "<battles><unknown />")); }, "unknown node");
        int first = xml.IndexOf("<battle ", StringComparison.Ordinal); int finish = xml.IndexOf(" />", first, StringComparison.Ordinal) + 3;
        string duplicate = xml.Insert(finish, xml.Substring(first, finish - first));
        Reject(delegate { SwarmWaveSimulatorXmlCodec.Read(Redigest(duplicate)); }, "duplicate cause in validly hashed XML");
        Reject(delegate { Request("x", SwarmWaveSite.DirectCity, 1, 1, 0, 0, 0, 36); }, "resistance cap");
        Reject(delegate { Request("x", SwarmWaveSite.DirectCity, 1, 1, 0, 0, 0, -1); }, "negative resistance");
        Reject(delegate { Request("x", (SwarmWaveSite)3, 1, 1, 0, 0, 0, 0); }, "invalid site");
        Reject(delegate { Request("bad,key", SwarmWaveSite.DirectCity, 1, 1, 0, 0, 0, 0); }, "invalid key");
        Reject(delegate { Request("x", SwarmWaveSite.DirectCity, 0, 1, 0, 0, 0, 0); }, "empty wave");
        Reject(delegate { Request("x", SwarmWaveSite.DirectCity, 1, -1, 0, 0, 0, 0); }, "negative force");
        Reject(delegate { Request("x", SwarmWaveSite.DirectCity, 1, 1, 0, 6, 0, 0); }, "invalid tier");
        Reject(delegate { Request("x", SwarmWaveSite.DirectCity, 1000001, 1, 0, 0, 0, 0); }, "force limit");
        timer.Stop(); Check(timer.ElapsedMilliseconds < 500, "test runtime");
        Console.WriteLine("Batch 77A: " + checks + " checks passed in " + timer.ElapsedMilliseconds + " ms"); return 0;
    }
}
