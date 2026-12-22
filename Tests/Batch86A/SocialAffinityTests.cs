using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Inheritance.Core;

internal static class SocialAffinityTests
{
    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(Action action)
    {
        bool failed = false; try { action(); } catch (Exception) { failed = true; }
        Check(failed, "Invalid input was accepted.");
    }
    private static void Main()
    {
        var timer = Stopwatch.StartNew();
        var m = new SpeciesSocialAffinityModel();
        Check(SpeciesSocialAffinityModel.Species.Count == 6 && SpeciesSocialAffinityModel.Xenotypes.Count == 16, "Catalog size");
        foreach (string a in SpeciesSocialAffinityModel.Species) foreach (string b in SpeciesSocialAffinityModel.Species)
        {
            int initial = SpeciesSocialAffinityModel.BaselineAffinity(a, b);
            Check(initial == SpeciesSocialAffinityModel.BaselineAffinity(b, a) && initial >= 20 && initial <= 100, "Baseline symmetry");
            Check(m.Harmony(a, b) == initial, "Initial baseline");
            foreach (string x in SpeciesSocialAffinityModel.Xenotypes) foreach (string y in SpeciesSocialAffinityModel.Xenotypes)
            {
                int expected = Math.Min(100, initial + (x == y ? 2 : 0));
                Check(m.Compatibility(a, x, b, y) == expected && m.Compatibility(b, y, a, x) == expected, "Compatibility");
            }
        }
        var cultures = SpeciesSocialAffinityModel.Species; var xenos = SpeciesSocialAffinityModel.Xenotypes;
        for (int a = 0; a < 6; a++) for (int b = a; b < 6; b++)
        {
            var pair = new SpeciesSocialAffinityModel(); int baseline = pair.Harmony(cultures[a], cultures[b]);
            for (int k = 0; k < 100; k++) pair.Apply(cultures[a], cultures[b], SocialActivity.Friction);
            Check(pair.Harmony(cultures[a], cultures[b]) == 20, "Friction floor");
            pair.Apply(cultures[b], cultures[a], SocialActivity.JointWork);
            Check(pair.Harmony(cultures[a], cultures[b]) == 24, "Joint work recovers");
            pair.Apply(cultures[a], cultures[b], SocialActivity.SharedFestival);
            Check(pair.Harmony(cultures[a], cultures[b]) == 32, "Festival recovers");
            pair.AdvanceDays(100);
            Check(pair.Harmony(cultures[a], cultures[b]) == baseline && pair.Day == 100, "Passive recovery");
            for (int k = 0; k < 100; k++) pair.Apply(cultures[a], cultures[b], SocialActivity.SharedFestival);
            Check(pair.Harmony(cultures[a], cultures[b]) == 100, "Upper bound");
            pair.AdvanceDays(100);
            Check(pair.Harmony(cultures[a], cultures[b]) == baseline, "Upper decay");
        }
        m.Apply(cultures[0], cultures[1], SocialActivity.Friction);
        var pop = new List<SocialPopulation> { new SocialPopulation(cultures[0], xenos[0], 2), new SocialPopulation(cultures[1], xenos[1], 1) };
        int expectedPop = (m.Compatibility(cultures[0], xenos[0], cultures[0], xenos[0]) + 2 * m.Compatibility(cultures[0], xenos[0], cultures[1], xenos[1])) / 3;
        Check(m.PopulationHarmony(pop) == expectedPop, "Weighted pairs");
        var split = new List<SocialPopulation> { pop[1], new SocialPopulation(cultures[0], xenos[0], 1), new SocialPopulation(cultures[0], xenos[0], 1) };
        Check(m.PopulationHarmony(split) == expectedPop, "Grouping invariant");
        var many = new List<SocialPopulation>(); foreach (string s in cultures) foreach (string x in xenos) many.Add(new SocialPopulation(s, x, 1));
        int all = m.PopulationHarmony(many); many.Reverse(); Check(m.PopulationHarmony(many) == all, "All identity ordering");
        Reject(delegate { m.PopulationHarmony(new SocialPopulation[0]); });
        Reject(delegate { m.PopulationHarmony(new SocialPopulation[] { new SocialPopulation(cultures[0], xenos[0], 10000), pop[1] }); });
        Reject(delegate { new SocialPopulation("unknown", xenos[0], 1); });
        Reject(delegate { new SocialPopulation(cultures[0], "unknown", 1); });
        Reject(delegate { new SocialPopulation(cultures[0], xenos[0], 0); });
        Reject(delegate { m.Apply(cultures[0], cultures[1], (SocialActivity)99); });
        Reject(delegate { m.AdvanceDays(-1); });
        string xml = SpeciesSocialAffinityXmlCodec.Serialize(m), digest = SpeciesSocialAffinityXmlCodec.StateDigest(m);
        Check(digest.Length == 64 && xml.Contains(digest), "Digest");
        var restored = SpeciesSocialAffinityXmlCodec.Deserialize(xml);
        Check(SpeciesSocialAffinityXmlCodec.Serialize(restored) == xml, "Round trip");
        m.Apply(cultures[2], cultures[4], SocialActivity.SharedFestival); restored.Apply(cultures[2], cultures[4], SocialActivity.SharedFestival);
        m.AdvanceDays(4); restored.AdvanceDays(4);
        Check(SpeciesSocialAffinityXmlCodec.Serialize(m) == SpeciesSocialAffinityXmlCodec.Serialize(restored), "Continuation");
        Reject(delegate { SpeciesSocialAffinityXmlCodec.Deserialize(xml.Replace("value=\"48\"", "value=\"49\"")); });
        Reject(delegate { SpeciesSocialAffinityXmlCodec.Deserialize(xml.Replace("digest=\"", "digest=\"0")); });
        Reject(delegate { SpeciesSocialAffinityXmlCodec.Deserialize(xml.Replace("<pair", "<pair extra=\"1\"")); });
        Reject(delegate { SpeciesSocialAffinityXmlCodec.Deserialize(xml.Replace("a=\"0\" b=\"0\"", "a=\"0\" b=\"1\"")); });
        Reject(delegate { SpeciesSocialAffinityXmlCodec.Deserialize("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///C:/secret'>]><x>&e;</x>"); });
        Reject(delegate { SpeciesSocialAffinityXmlCodec.Deserialize(new string('x', 16001)); });
        var max = new SpeciesSocialAffinityModel(); max.AdvanceDays(int.MaxValue);
        Reject(delegate { max.AdvanceDays(1); }); Check(max.Day == int.MaxValue, "Overflow atomic");
        CultureInfo original = CultureInfo.CurrentCulture;
        try { System.Threading.Thread.CurrentThread.CurrentCulture = new CultureInfo("ar-SA"); Check(SpeciesSocialAffinityXmlCodec.Serialize(restored) == SpeciesSocialAffinityXmlCodec.Serialize(m), "Culture invariant"); }
        finally { System.Threading.Thread.CurrentThread.CurrentCulture = original; }
        timer.Stop(); Console.WriteLine("Batch 86A: {0} checks passed in {1} ms", checks, timer.ElapsedMilliseconds);
        if (timer.ElapsedMilliseconds >= 400) throw new Exception("Test file exceeded 400 ms.");
    }
}
