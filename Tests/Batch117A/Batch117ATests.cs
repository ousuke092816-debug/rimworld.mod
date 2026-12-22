using System;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class Batch117ATests
{
    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(Action action) { bool rejected = false; try { action(); } catch (Exception) { rejected = true; } Check(rejected, "Expected rejection"); }
    private static string Hash(string text) { using (SHA256 h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant(); }
    public static void Main()
    {
        Stopwatch sw = Stopwatch.StartNew();
        int[] limits = { 35, 49, 50, 800, 801, 2500, 2501, 6000, 6001, 10000 };
        SwarmRaidStage[] expected = { SwarmRaidStage.Early, SwarmRaidStage.Early, SwarmRaidStage.Early, SwarmRaidStage.Early, SwarmRaidStage.Mid, SwarmRaidStage.Mid, SwarmRaidStage.Late, SwarmRaidStage.Late, SwarmRaidStage.Endgame, SwarmRaidStage.Endgame };
        for (int i = 0; i < limits.Length; i++) Check(ReductionSwarmRaidPatternModel.StageFor(limits[i]) == expected[i], "Stage boundary");
        Reject(delegate { ReductionSwarmRaidPatternModel.StageFor(34); }); Reject(delegate { ReductionSwarmRaidPatternModel.StageFor(10001); });
        Reject(delegate { ReductionSwarmRaidPatternModel.ArrivalAllowed(50, (SwarmRaidArrival)4); });
        string[] names = { "INH_Swarm_Scout", "INH_Swarm_Striker", "INH_Swarm_Sapper", "INH_Swarm_SiegeBreaker", "INH_Swarm_NodeCommander" };
        int[] costs = { 50, 160, 110, 450, 280 }; int[] caps = { 100, 50, 35, 35, 30 };
        for (int i = 0; i < names.Length; i++) { SwarmRaidUnit u = ReductionSwarmRaidPatternModel.Units[i]; Check(u.DefName == names[i] && u.PointCost == costs[i] && u.MaxBudgetPercent == caps[i] && (int)u.Role == i, "Catalog"); }
        for (int p = 35; p <= 10000; p++)
        {
            SwarmRaidPlan plan = ReductionSwarmRaidPatternModel.Plan(p, SwarmRaidArrival.EdgeWalkIn); int sum = 0;
            Check(plan.Budget == p && plan.Spent <= p && plan.Remaining == p - plan.Spent && plan.Deployable == (p >= 50), "Budget");
            foreach (SwarmRaidAllocation a in plan.Allocations)
            { Check(a.Count >= 0 && a.Points <= p * a.Unit.MaxBudgetPercent / 100 && (a.Count == 0 || plan.Stage >= a.Unit.MinimumStage), "Role cap or unlock"); sum += a.Points; }
            Check(sum == plan.Spent && (p < 50 || plan.Remaining < 50), "Accounting");
            for (int m = 0; m < 4; m++) Check(ReductionSwarmRaidPatternModel.ArrivalAllowed(p, (SwarmRaidArrival)m) == (m <= (int)plan.Stage), "Arrival gate");
        }
        Reject(delegate { ReductionSwarmRaidPatternModel.Plan(800, SwarmRaidArrival.SplitPincer); });
        ReductionSwarmRaidPatternModel model = new ReductionSwarmRaidPatternModel();
        Reject(delegate { model.AddWave(35, SwarmRaidArrival.EdgeWalkIn, 0, 0); });
        Reject(delegate { model.AddWave(50, SwarmRaidArrival.EdgeWalkIn, -1, 0); });
        Reject(delegate { model.AddWave(50, SwarmRaidArrival.EdgeWalkIn, 10, 9); });
        model.AddWave(801, SwarmRaidArrival.SplitPincer, 0, 100);
        Check(model.NextAllowedTick == 60100, "Cooldown from end");
        Reject(delegate { model.AddWave(50, SwarmRaidArrival.EdgeWalkIn, 60099, 60100); });
        Check(model.Waves.Count == 1, "Rejection must be atomic");
        model.AddWave(2501, SwarmRaidArrival.BreacherAssault, 60100, 60200);
        Check(model.NextAllowedTick == 150200, "Late cooldown");
        model.AddWave(6001, SwarmRaidArrival.DropPodCenter, 150200, 150300);
        Check(model.NextAllowedTick == 270300, "Endgame cooldown");
        Reject(delegate { model.AddWave(50, SwarmRaidArrival.EdgeWalkIn, 270299, 270300); });
        int before = model.Waves.Count;
        Reject(delegate { model.AddWave(801, SwarmRaidArrival.SplitPincer, Int64.MaxValue, Int64.MaxValue); });
        Check(model.Waves.Count == before, "Overflow must be atomic");
        string xml = ReductionSwarmRaidPatternXmlCodec.Write(model);
        Check(ReductionSwarmRaidPatternXmlCodec.Write(ReductionSwarmRaidPatternXmlCodec.Read(xml)) == xml, "Round trip");
        int bodyAt = xml.IndexOf("<waves", StringComparison.Ordinal); int bodyEnd = xml.LastIndexOf("</swarmRaidPattern>", StringComparison.Ordinal);
        Check(ReductionSwarmRaidPatternXmlCodec.StateDigest(model) == Hash(xml.Substring(bodyAt, bodyEnd - bodyAt)), "Independent SHA-256");
        Reject(delegate { ReductionSwarmRaidPatternXmlCodec.Read(xml.Replace("spent=\"", "spent=\"1")); });
        Reject(delegate { ReductionSwarmRaidPatternXmlCodec.Read(xml.Replace("count=\"", "count=\"1")); });
        Reject(delegate { ReductionSwarmRaidPatternXmlCodec.Read(xml.Replace("digest=\"", "digest=\"0")); });
        Reject(delegate { ReductionSwarmRaidPatternXmlCodec.Read(xml.Replace("<waves>", "<waves extra=\"x\">")); });
        Reject(delegate { ReductionSwarmRaidPatternXmlCodec.Read(xml.Replace("<wave ", "<!--x--><wave ")); });
        string forgedBody = xml.Substring(bodyAt, bodyEnd - bodyAt).Replace("spent=\"", "spent=\"1");
        string forged = "<swarmRaidPattern version=\"1\" digest=\"" + Hash(forgedBody) + "\">" + forgedBody + "</swarmRaidPattern>";
        Reject(delegate { ReductionSwarmRaidPatternXmlCodec.Read(forged); });
        string invalidTimelineBody = xml.Substring(bodyAt, bodyEnd - bodyAt).Replace("start=\"60100\"", "start=\"60099\"");
        string invalidTimeline = "<swarmRaidPattern version=\"1\" digest=\"" + Hash(invalidTimelineBody) + "\">" + invalidTimelineBody + "</swarmRaidPattern>";
        Reject(delegate { ReductionSwarmRaidPatternXmlCodec.Read(invalidTimeline); });
        Reject(delegate { ReductionSwarmRaidPatternXmlCodec.Read("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///C:/secret'>]>" + xml); });
        Reject(delegate { ReductionSwarmRaidPatternXmlCodec.Read(xml + " "); });
        Reject(delegate { ReductionSwarmRaidPatternXmlCodec.Read(new string('x', 2000001)); });
        string empty = ReductionSwarmRaidPatternXmlCodec.Write(new ReductionSwarmRaidPatternModel());
        Check(ReductionSwarmRaidPatternXmlCodec.Write(ReductionSwarmRaidPatternXmlCodec.Read(empty)) == empty, "Empty round trip");
        CultureInfo old = System.Threading.Thread.CurrentThread.CurrentCulture;
        try { System.Threading.Thread.CurrentThread.CurrentCulture = new CultureInfo("ar-SA"); Check(ReductionSwarmRaidPatternXmlCodec.Write(model) == xml, "Invariant XML"); }
        finally { System.Threading.Thread.CurrentThread.CurrentCulture = old; }
        sw.Stop(); Console.WriteLine("Batch 117A: " + checks + " checks passed in " + sw.ElapsedMilliseconds + " ms");
        if (sw.ElapsedMilliseconds >= 400) throw new Exception("Time budget exceeded");
    }
}
