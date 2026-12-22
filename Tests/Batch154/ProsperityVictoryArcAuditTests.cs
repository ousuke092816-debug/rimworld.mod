using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class ProsperityVictoryArcAuditTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static readonly int[] Budgets = { 200, 160, 180, 160, 150, 150 };
    private static readonly int[] Thresholds = { 0, 150, 350, 600, 850 };

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }

    private static void Reject<T>(Action action, string label) where T : Exception
    {
        try { action(); Check(false, label + " accepted"); }
        catch (T) { Check(true, label); }
        catch (Exception ex) { Check(false, label + " wrong exception " + ex.GetType().Name); }
    }

    private static void RejectXml(string xml, string label)
    {
        try { ProsperityVictoryArcXml.Deserialize(xml); Check(false, label + " accepted"); }
        catch (Exception) { Check(true, label); }
    }

    private static ProsperityObservation Observation(int day, int score, int attainable)
    {
        List<ProsperityPillarSnapshot> pillars = new List<ProsperityPillarSnapshot>();
        int remainingScore = score;
        int remainingExtra = attainable - score;
        for (int i = 0; i < Budgets.Length; i++) {
            int part = Math.Min(Budgets[i], remainingScore);
            remainingScore -= part;
            int extra = Math.Min(Budgets[i] - part, remainingExtra);
            remainingExtra -= extra;
            pillars.Add(new ProsperityPillarSnapshot((ProsperityPillar)i, part, part + extra));
        }
        if (remainingScore != 0 || remainingExtra != 0) throw new ArgumentException("Invalid fixture totals");
        return new ProsperityObservation(day, pillars);
    }

    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<Prosperity version=", StringComparison.Ordinal);
        int end = xml.LastIndexOf("</Prosperity>", StringComparison.Ordinal);
        if (start < 0 || end < start) throw new ArgumentException("Fixture payload missing");
        string payload = xml.Substring(start, end + "</Prosperity>".Length - start);
        StringBuilder digest = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) {
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload)))
                digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        }
        int offset = xml.IndexOf("digest=\"", StringComparison.Ordinal) + 8;
        if (offset < 8) throw new ArgumentException("Fixture digest missing");
        return xml.Substring(0, offset) + digest.ToString() + xml.Substring(offset + 64);
    }

    private static void TestPillarsAndRanks()
    {
        int total = 0;
        for (int i = 0; i < 6; i++) {
            ProsperityPillar pillar = (ProsperityPillar)i;
            Check(ProsperityPillarSnapshot.Budget(pillar) == Budgets[i], "pillar budget " + i);
            total += Budgets[i];
            ProsperityPillarSnapshot zero = new ProsperityPillarSnapshot(pillar, 0, Budgets[i]);
            ProsperityPillarSnapshot full = new ProsperityPillarSnapshot(pillar, Budgets[i], Budgets[i]);
            Check(zero.Score == 0 && zero.Attainable == Budgets[i] && full.Score == Budgets[i], "pillar bounds " + i);
            int index = i;
            Reject<ArgumentOutOfRangeException>(delegate { new ProsperityPillarSnapshot((ProsperityPillar)index, -1, 0); }, "negative score");
            Reject<ArgumentOutOfRangeException>(delegate { new ProsperityPillarSnapshot((ProsperityPillar)index, Budgets[index] + 1, Budgets[index]); }, "score over budget");
            Reject<ArgumentOutOfRangeException>(delegate { new ProsperityPillarSnapshot((ProsperityPillar)index, 1, 0); }, "attainable below score");
            Reject<ArgumentOutOfRangeException>(delegate { new ProsperityPillarSnapshot((ProsperityPillar)index, 0, Budgets[index] + 1); }, "attainable over budget");
        }
        Check(total == 1000, "total budget");
        Reject<ArgumentOutOfRangeException>(delegate { ProsperityPillarSnapshot.Budget((ProsperityPillar)(-1)); }, "negative pillar");
        Reject<ArgumentOutOfRangeException>(delegate { ProsperityPillarSnapshot.Budget((ProsperityPillar)6); }, "large pillar");
        for (int i = 0; i < 5; i++) {
            int rank = i + 1;
            Check(ProsperityVictoryArcAuditModel.RankThreshold(rank) == Thresholds[i], "rank threshold " + rank);
            Check(ProsperityVictoryArcAuditModel.RankForScore(Thresholds[i]) == rank, "rank at threshold " + rank);
            if (i > 0) Check(ProsperityVictoryArcAuditModel.RankForScore(Thresholds[i] - 1) == rank - 1, "rank before threshold " + rank);
            Check(!String.IsNullOrEmpty(ProsperityVictoryArcAuditModel.RankTitle(rank, "en")), "English title " + rank);
            Check(!String.IsNullOrEmpty(ProsperityVictoryArcAuditModel.RankTitle(rank, "ja")), "Japanese title " + rank);
        }
        Check(ProsperityVictoryArcAuditModel.RankForScore(1000) == 5, "maximum rank");
        Reject<ArgumentOutOfRangeException>(delegate { ProsperityVictoryArcAuditModel.RankForScore(-1); }, "negative total");
        Reject<ArgumentOutOfRangeException>(delegate { ProsperityVictoryArcAuditModel.RankForScore(1001); }, "excess total");
        Reject<ArgumentOutOfRangeException>(delegate { ProsperityVictoryArcAuditModel.RankThreshold(0); }, "zero rank");
        Reject<ArgumentOutOfRangeException>(delegate { ProsperityVictoryArcAuditModel.RankThreshold(6); }, "excess rank");
        Reject<ArgumentException>(delegate { ProsperityVictoryArcAuditModel.RankTitle(1, null); }, "null language");
        Reject<ArgumentException>(delegate { ProsperityVictoryArcAuditModel.RankTitle(1, ""); }, "empty language");
        Reject<ArgumentException>(delegate { ProsperityVictoryArcAuditModel.RankTitle(1, "EN"); }, "unknown language");
    }

    private static void TestInputsAndAudit()
    {
        for (int mask = 0; mask < 16; mask++) {
            List<string> selected = new List<string>();
            for (int i = 3; i >= 0; i--) if ((mask & (1 << i)) != 0) selected.Add(Names[i]);
            ProsperityVictoryArcAuditModel subset = new ProsperityVictoryArcAuditModel(selected);
            int pos = 0;
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) Check(subset.Dlc[pos++] == Names[i], "canonical DLC order");
            Check(subset.Dlc.Count == selected.Count, "DLC subset count " + mask);
            string subsetXml = ProsperityVictoryArcXml.Serialize(subset);
            Check(ProsperityVictoryArcXml.Serialize(ProsperityVictoryArcXml.Deserialize(subsetXml)) == subsetXml, "DLC subset round trip " + mask);
        }
        Reject<ArgumentNullException>(delegate { new ProsperityVictoryArcAuditModel(null); }, "null DLC list");
        Reject<ArgumentException>(delegate { new ProsperityVictoryArcAuditModel(new string[] { null }); }, "null DLC item");
        Reject<ArgumentException>(delegate { new ProsperityVictoryArcAuditModel(new string[] { "" }); }, "empty DLC item");
        Reject<ArgumentException>(delegate { new ProsperityVictoryArcAuditModel(new string[] { " " }); }, "blank DLC item");
        Reject<ArgumentException>(delegate { new ProsperityVictoryArcAuditModel(new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject<ArgumentException>(delegate { new ProsperityVictoryArcAuditModel(new string[] { "Ano" + "maly" }); }, "unsupported DLC");
        Reject<ArgumentException>(delegate { new ProsperityVictoryArcAuditModel(new string[] { "royalty" }); }, "DLC case");
        Reject<ArgumentOutOfRangeException>(delegate { new ProsperityObservation(-1, new ProsperityPillarSnapshot[0]); }, "negative day");
        Reject<ArgumentNullException>(delegate { new ProsperityObservation(0, null); }, "null pillars");
        Reject<ArgumentException>(delegate { new ProsperityObservation(0, new ProsperityPillarSnapshot[0]); }, "empty pillars");
        Reject<ArgumentException>(delegate { new ProsperityObservation(0, new ProsperityPillarSnapshot[] { null }); }, "null pillar item");
        ProsperityPillarSnapshot one = new ProsperityPillarSnapshot(ProsperityPillar.Diplomacy, 0, 0);
        Reject<ArgumentException>(delegate { new ProsperityObservation(0, new ProsperityPillarSnapshot[] { one, one }); }, "duplicate pillar");
        ProsperityVictoryArcAuditModel model = new ProsperityVictoryArcAuditModel(Names);
        Reject<InvalidOperationException>(delegate { model.Audit(); }, "audit empty");
        Reject<ArgumentNullException>(delegate { model.Observe(null); }, "null observation");
        Check(model.FirstAttainmentDay(1) == -1, "empty attainment");
        model.Observe(Observation(0, 0, 149));
        ProsperityAudit blocked = model.Audit();
        Check(blocked.CurrentRank == 1 && blocked.HighestPotentialRank == 1 && blocked.NextRankScore == 150 && blocked.MissingForNextRank == 150 && blocked.NextRankBlockedByReportedBounds, "blocked audit");
        Check(blocked.Opportunities.Count == 1 && blocked.Opportunities[0] == ProsperityPillar.Diplomacy, "opportunities");
        model.Observe(Observation(10, 600, 1000));
        Check(model.FirstAttainmentDay(1) == 0 && model.FirstAttainmentDay(2) == 10 && model.FirstAttainmentDay(3) == 10 && model.FirstAttainmentDay(4) == 10 && model.FirstAttainmentDay(5) == -1, "jump attainment");
        model.Observe(Observation(15, 350, 850));
        ProsperityAudit falling = model.Audit();
        Check(falling.CurrentRank == 3 && falling.HighestObservedRank == 4 && falling.HighestPotentialRank == 5 && falling.DaysSinceRecordImprovement == 5 && !falling.NextRankBlockedByReportedBounds && falling.MissingForNextRank == 250, "falling audit");
        model.Observe(Observation(20, 600, 600));
        Check(model.Audit().DaysSinceRecordImprovement == 10, "equal score is not a record");
        model.Observe(Observation(21, 850, 1000));
        ProsperityAudit top = model.Audit();
        Check(top.CurrentRank == 5 && top.NextRankScore == -1 && top.MissingForNextRank == 0 && !top.NextRankBlockedByReportedBounds && top.DaysSinceRecordImprovement == 0, "top rank audit");
        Check(model.FirstAttainmentDay(5) == 21, "final attainment");
        Reject<ArgumentException>(delegate { model.Observe(Observation(21, 0, 0)); }, "duplicate day");
        Reject<ArgumentException>(delegate { model.Observe(Observation(20, 0, 0)); }, "decreasing day");
        Reject<NotSupportedException>(delegate { model.Dlc.Add("Royalty"); }, "read only DLC");
        Reject<NotSupportedException>(delegate { model.Observations.Clear(); }, "read only observations");
        Reject<NotSupportedException>(delegate { model.Audit().Current.Pillars.Clear(); }, "read only pillars");
        Reject<NotSupportedException>(delegate { model.Audit().Opportunities.Clear(); }, "read only opportunities");
        ProsperityVictoryArcAuditModel capped = new ProsperityVictoryArcAuditModel(new string[0]);
        for (int day = 0; day < ProsperityVictoryArcAuditModel.MaximumObservations; day++) capped.Observe(Observation(day, 0, 0));
        Check(capped.Observations.Count == 10000, "observation limit accepted");
        Reject<InvalidOperationException>(delegate { capped.Observe(Observation(10000, 0, 0)); }, "observation limit rejected");
    }

    private static void TestXml()
    {
        ProsperityVictoryArcAuditModel model = new ProsperityVictoryArcAuditModel(Names);
        model.Observe(Observation(0, 0, 1000));
        model.Observe(Observation(42, 600, 900));
        model.Observe(Observation(100, 850, 1000));
        string xml = ProsperityVictoryArcXml.Serialize(model);
        ProsperityVictoryArcAuditModel restored = ProsperityVictoryArcXml.Deserialize(xml);
        Check(xml == ProsperityVictoryArcXml.Serialize(restored), "exact XML round trip");
        Check(ProsperityVictoryArcXml.Digest(model) == ProsperityVictoryArcXml.Digest(restored), "digest round trip");
        Check(restored.Observations.Count == 3 && restored.Audit().Current.Score == 850 && restored.FirstAttainmentDay(4) == 42 && restored.FirstAttainmentDay(5) == 100, "restored behavior");
        for (int i = 0; i < model.Observations.Count; i++) {
            ProsperityObservation a = model.Observations[i];
            ProsperityObservation b = restored.Observations[i];
            Check(a.Day == b.Day && a.Score == b.Score && a.AttainableScore == b.AttainableScore, "restored observation");
            for (int j = 0; j < 6; j++) Check(a.Pillars[j].Pillar == b.Pillars[j].Pillar && a.Pillars[j].Score == b.Pillars[j].Score && a.Pillars[j].Attainable == b.Pillars[j].Attainable, "restored pillar fields");
        }
        Check(Rehash(xml) == xml, "independent digest recomputation");
        Reject<ArgumentNullException>(delegate { ProsperityVictoryArcXml.Serialize(null); }, "serialize null");
        Reject<ArgumentNullException>(delegate { ProsperityVictoryArcXml.Digest(null); }, "digest null");
        Reject<ArgumentNullException>(delegate { ProsperityVictoryArcXml.Deserialize(null); }, "deserialize null");
        RejectXml("", "empty XML");
        RejectXml(new string('x', 4000001), "XML length limit");
        RejectXml(xml.Replace("day=\"42\"", "day=\"43\""), "changed valid field without digest");
        RejectXml(Rehash(xml.Replace("version=\"1\"", "version=\"2\"")), "rehashed version");
        RejectXml(Rehash(xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\"")), "rehashed extra payload attribute");
        RejectXml(Rehash(xml.Replace("day=\"42\"", "day=\"042\"")), "rehashed noncanonical number");
        RejectXml(Rehash(xml.Replace("day=\"42\"", "day=\"0\"")), "rehashed duplicate day");
        RejectXml(Rehash(xml.Replace("day=\"42\"", "day=\"-1\"")), "rehashed negative day");
        RejectXml(Rehash(xml.Replace("name=\"Diplomacy\"", "name=\"Unknown\"")), "rehashed unknown pillar");
        RejectXml(Rehash(xml.Replace("name=\"Diplomacy\"", "name=\"Trade\"")), "rehashed duplicate pillar");
        RejectXml(Rehash(xml.Replace("score=\"0\"", "score=\"1001\"")), "rehashed excessive score");
        RejectXml(Rehash(xml.Replace("attainable=\"200\"", "attainable=\"201\"")), "rehashed excessive attainable");
        RejectXml(Rehash(xml.Replace("name=\"Royalty\"", "name=\"Ano" + "maly\"")), "rehashed unsupported DLC");
        RejectXml(Rehash(xml.Replace("name=\"Royalty\"", "name=\"Ideology\"")), "rehashed duplicate DLC");
        RejectXml(Rehash(xml.Replace("<Observations>", "<Observations><Extra />")), "rehashed extra element");
        RejectXml(Rehash(xml.Replace("<Observation day=\"42\">", "<Observation day=\"42\" extra=\"x\">")), "rehashed extra observation attribute");
        RejectXml(Rehash(xml.Replace("<Pillar name=\"Diplomacy\"", "<Pillar extra=\"x\" name=\"Diplomacy\"")), "rehashed extra pillar attribute");
        RejectXml(Rehash(xml.Replace("<Dlc>", "<Dlc><Item name=\"\" />")), "rehashed empty DLC");
        RejectXml(xml.Replace("<ProsperityArchive ", "<ProsperityArchive extra=\"x\" "), "extra archive attribute");
        RejectXml("<!DOCTYPE ProsperityArchive [<!ENTITY x 'x'>]>" + xml, "DTD injection");
        RejectXml("<!DOCTYPE ProsperityArchive SYSTEM 'file:///not-accessed'>" + xml, "external DTD injection");
        string validChange = Rehash(xml.Replace("day=\"42\"", "day=\"43\""));
        Check(ProsperityVictoryArcXml.Deserialize(validChange).FirstAttainmentDay(4) == 43, "digest does not authenticate valid changes");
    }

    public static int Main()
    {
        try { TestPillarsAndRanks(); TestInputsAndAudit(); TestXml(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNHANDLED: " + ex); }
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
