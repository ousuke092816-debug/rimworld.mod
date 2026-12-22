using System;
using System.Collections.Generic;
using Inheritance.World;

internal static class HomeVictoryRelaxationCurveContractModelTests
{
    private static int passed;
    private static int failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " (" + e.GetType().Name + ")"); }
    }
    private static HomeVictoryRelaxationSnapshot Make(HomeVictoryDifficulty difficulty, int day, int score, int population, int allies, int homes, int treaties, int technologies, bool qualified, bool ritual, params string[] dlcs)
    {
        return new HomeVictoryRelaxationSnapshot(difficulty, day, score, population, allies, homes, treaties, technologies, qualified, ritual, dlcs);
    }
    private static void Main()
    {
        int[] start = { 650, 700, 750 };
        int[] end = { 550, 575, 600 };
        for (int i = 0; i < 3; i++)
        {
            HomeVictoryDifficulty d = (HomeVictoryDifficulty)i;
            Check(HomeVictoryRelaxationCurveContractModel.RequiredScore(d, 0) == start[i], "initial " + i);
            Check(HomeVictoryRelaxationCurveContractModel.RequiredScore(d, 300) == start[i], "day 300 " + i);
            Check(HomeVictoryRelaxationCurveContractModel.RequiredScore(d, 390) == start[i] - (100 + 25 * i) / 2, "midpoint " + i);
            Check(HomeVictoryRelaxationCurveContractModel.RequiredScore(d, 480) == end[i], "day 480 " + i);
            Check(HomeVictoryRelaxationCurveContractModel.RequiredScore(d, int.MaxValue) == end[i], "clamp " + i);
            Check(!Make(d, 179, 1000, 99, 99, 99, 99, 99, false, false).Evaluate().Qualified, "day gate " + i);
            Check(!Make(d, 180, start[i] - 1, 0, 0, 0, 0, 0, false, false).Evaluate().Qualified, "score below " + i);
            Check(Make(d, 180, start[i], 0, 0, 0, 0, 0, false, false).Evaluate().Qualified, "score threshold " + i);
            Check(Make(d, 180, 0, 11 + i, 3, 0, 0, 0, false, false).Evaluate().Qualified, "population threshold " + i);
            Check(!Make(d, 180, 0, 10 + i, 3, 0, 0, 0, false, false).Evaluate().Qualified, "population below " + i);
            Check(!Make(d, 180, 0, 11 + i, 2, 0, 0, 0, false, false).Evaluate().Qualified, "allies below " + i);
            Check(Make(d, 180, 0, 0, 0, 2, 4 + i, 3 + i, false, false).Evaluate().Qualified, "third route " + i);
            Check(!Make(d, 180, 0, 0, 0, 1, 4 + i, 3 + i, false, false).Evaluate().Qualified, "homes below " + i);
            Check(!Make(d, 180, 0, 0, 0, 2, 3 + i, 3 + i, false, false).Evaluate().Qualified, "treaties below " + i);
            Check(!Make(d, 180, 0, 0, 0, 2, 4 + i, 2 + i, false, false).Evaluate().Qualified, "technologies below " + i);
        }
        HomeVictoryDifficulty p = HomeVictoryDifficulty.Peaceful;
        Throws<ArgumentOutOfRangeException>(delegate { HomeVictoryRelaxationCurveContractModel.RequiredScore((HomeVictoryDifficulty)(-1), 0); }, "difficulty low");
        Throws<ArgumentOutOfRangeException>(delegate { HomeVictoryRelaxationCurveContractModel.RequiredScore((HomeVictoryDifficulty)3, 0); }, "difficulty high");
        Throws<ArgumentOutOfRangeException>(delegate { HomeVictoryRelaxationCurveContractModel.RequiredScore(p, -1); }, "negative day");
        Throws<ArgumentOutOfRangeException>(delegate { Make(p, -1, 0, 0, 0, 0, 0, 0, false, false); }, "snapshot day");
        Throws<ArgumentOutOfRangeException>(delegate { Make(p, 0, -1, 0, 0, 0, 0, 0, false, false); }, "score low");
        Throws<ArgumentOutOfRangeException>(delegate { Make(p, 0, 1001, 0, 0, 0, 0, 0, false, false); }, "score high");
        Throws<ArgumentOutOfRangeException>(delegate { Make(p, 0, 0, -1, 0, 0, 0, 0, false, false); }, "population negative");
        Throws<ArgumentOutOfRangeException>(delegate { Make(p, 0, 0, 0, -1, 0, 0, 0, false, false); }, "allies negative");
        Throws<ArgumentOutOfRangeException>(delegate { Make(p, 0, 0, 0, 0, -1, 0, 0, false, false); }, "homes negative");
        Throws<ArgumentOutOfRangeException>(delegate { Make(p, 0, 0, 0, 0, 0, -1, 0, false, false); }, "treaties negative");
        Throws<ArgumentOutOfRangeException>(delegate { Make(p, 0, 0, 0, 0, 0, 0, -1, false, false); }, "technologies negative");
        Throws<ArgumentException>(delegate { Make(p, 0, 0, 0, 0, 0, 0, 0, false, true); }, "ritual needs qualification");
        Throws<ArgumentNullException>(delegate { Make(p, 0, 0, 0, 0, 0, 0, 0, false, false, null); }, "null list");
        Throws<ArgumentException>(delegate { Make(p, 0, 0, 0, 0, 0, 0, 0, false, false, new string[] { null }); }, "null item");
        Throws<ArgumentException>(delegate { Make(p, 0, 0, 0, 0, 0, 0, 0, false, false, "Anomaly"); }, "unsupported DLC");
        Throws<ArgumentException>(delegate { Make(p, 0, 0, 0, 0, 0, 0, 0, false, false, "Royalty", "Royalty"); }, "duplicate DLC");
        HomeVictoryRelaxationSnapshot s = Make(HomeVictoryDifficulty.Hard, 480, 602, 7, 2, 1, 3, 4, true, true, "Odyssey", "Royalty", "Biotech", "Ideology");
        Check(s.Dlcs[0] == "Royalty" && s.Dlcs[1] == "Ideology" && s.Dlcs[2] == "Biotech" && s.Dlcs[3] == "Odyssey", "canonical DLC order");
        Throws<NotSupportedException>(delegate { ((IList<string>)s.Dlcs).Add("Royalty"); }, "read only DLC");
        Check(Make(p, 0, 0, 0, 0, 0, 0, 0, true, false).Evaluate().Qualified, "qualification persists");
        Check(s.Evaluate().RitualCompleted, "ritual persists");
        string xml = HomeVictoryRelaxationCurveContractModel.ToXml(s);
        HomeVictoryRelaxationSnapshot copy = HomeVictoryRelaxationCurveContractModel.FromXml(xml);
        Check(copy.Difficulty == s.Difficulty && copy.Day == s.Day && copy.Score == s.Score, "round trip core");
        Check(copy.Population == 7 && copy.Allies == 2 && copy.Homes == 1 && copy.Treaties == 3 && copy.Technologies == 4, "round trip counts");
        Check(copy.Qualified && copy.RitualCompleted && copy.Dlcs.Count == 4, "round trip flags and DLC");
        Check(HomeVictoryRelaxationCurveContractModel.ToXml(copy) == xml, "canonical round trip");
        Check(HomeVictoryRelaxationCurveContractModel.Digest(copy) == HomeVictoryRelaxationCurveContractModel.Digest(s), "stable digest");
        Check(HomeVictoryRelaxationCurveContractModel.Digest(s).Length == 64, "digest length");
        Check(HomeVictoryRelaxationCurveContractModel.Digest(s) != HomeVictoryRelaxationCurveContractModel.Digest(Make(p, 0, 0, 0, 0, 0, 0, 0, false, false)), "digest changes");
        Throws<ArgumentNullException>(delegate { HomeVictoryRelaxationCurveContractModel.ToXml(null); }, "null serialization");
        Throws<ArgumentNullException>(delegate { HomeVictoryRelaxationCurveContractModel.FromXml(null); }, "null XML");
        Throws<FormatException>(delegate { HomeVictoryRelaxationCurveContractModel.FromXml(xml.Replace("HomeVictory", "Wrong")); }, "root name");
        Throws<FormatException>(delegate { HomeVictoryRelaxationCurveContractModel.FromXml(xml.Replace("difficulty=\"Hard\"", "difficulty=\"3\"")); }, "difficulty name");
        Throws<FormatException>(delegate { HomeVictoryRelaxationCurveContractModel.FromXml(xml.Replace("day=\"480\"", "extra=\"480\"")); }, "missing attribute");
        Throws<FormatException>(delegate { HomeVictoryRelaxationCurveContractModel.FromXml(xml.Replace("<Dlc>", "<Bad>" ).Replace("</Dlc>", "</Bad>")); }, "unknown child");
        Throws<System.Xml.XmlException>(delegate { HomeVictoryRelaxationCurveContractModel.FromXml("<!DOCTYPE HomeVictory [<!ENTITY x 'x'>]>" + xml); }, "DTD prohibited");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        if (failed != 0) Environment.Exit(1);
    }
}
