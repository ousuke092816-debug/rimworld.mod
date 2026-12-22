using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class AlliedReinforcementArrivalTimelineModelTests
{
    private static int passed, failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " (" + e.GetType().Name + ")"); }
    }
    private static ReinforcementArrival Make(string n, ReinforcementRoute r, int d, int t, int c, int x, int l, int g)
    { return new ReinforcementArrival(n, r, d, t, c, x, l, g); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<timeline", StringComparison.Ordinal);
        int end = xml.IndexOf("</timeline>", StringComparison.Ordinal) + "</timeline>".Length;
        string payload = xml.Substring(start, end - start);
        StringBuilder hex = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hex.Append(b.ToString("x2"));
        return "<reinforcement digest=\"" + hex.ToString() + "\">" + payload + "</reinforcement>";
    }
    public static int Main()
    {
        string[] nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        List<ReinforcementArrival> all = new List<ReinforcementArrival>();
        for (int i = 0; i < nations.Length; i++)
        {
            foreach (ReinforcementRoute route in new ReinforcementRoute[] { ReinforcementRoute.TransportPod, ReinforcementRoute.Caravan })
            {
                ReinforcementArrival a = Make(nations[i], route, 10, 20, 100, 5, 6, 7);
                Check(a.Nation == nations[i] && a.Route == route, "nation and route");
                Check(a.DepartureTick == 10 && a.TravelTicks == 20 && a.ArrivalTick == 30, "ticks");
                Check(a.Committed == 100 && a.Casualties == 5 && a.LossShare == 6 && a.GratitudePoints == 7, "fields");
                Check(a.RemainingTicks(0) == 30 && a.RemainingTicks(10) == 20 && a.RemainingTicks(29) == 1 && a.RemainingTicks(30) == 0 && a.RemainingTicks(31) == 0, "remaining");
            }
            all.Add(Make(nations[i], (ReinforcementRoute)(i % 2), i, i + 1, i + 1, i, i * 2, i * 3));
        }
        ReinforcementArrival max = Make("Forge", ReinforcementRoute.Caravan, Int32.MaxValue - 1, 1, 1000000, 1000000, 1000000, 1000000);
        Check(max.ArrivalTick == Int32.MaxValue && max.RemainingTicks(Int32.MaxValue) == 0, "maximum ticks");
        Check(max.Committed == 1000000 && max.Casualties == 1000000 && max.LossShare == 1000000 && max.GratitudePoints == 1000000, "maximum fields");
        ReinforcementArrival min = Make("Forge", ReinforcementRoute.TransportPod, 0, 1, 1, 0, 0, 0);
        Check(min.ArrivalTick == 1 && min.RemainingTicks(0) == 1, "minimum fields");
        Reject<ArgumentNullException>(delegate { Make(null, 0, 0, 1, 1, 0, 0, 0); }, "null nation");
        Reject<ArgumentException>(delegate { Make("forge", 0, 0, 1, 1, 0, 0, 0); }, "unknown nation");
        Reject<ArgumentOutOfRangeException>(delegate { Make("Forge", (ReinforcementRoute)2, 0, 1, 1, 0, 0, 0); }, "route");
        Reject<ArgumentOutOfRangeException>(delegate { Make("Forge", 0, -1, 1, 1, 0, 0, 0); }, "departure");
        Reject<ArgumentOutOfRangeException>(delegate { Make("Forge", 0, 0, 0, 1, 0, 0, 0); }, "zero travel");
        Reject<ArgumentOutOfRangeException>(delegate { Make("Forge", 0, 0, -1, 1, 0, 0, 0); }, "negative travel");
        Reject<ArgumentOutOfRangeException>(delegate { Make("Forge", 0, Int32.MaxValue, 1, 1, 0, 0, 0); }, "overflow");
        foreach (int c in new int[] { -1, 0, 1000001 }) { int v = c; Reject<ArgumentOutOfRangeException>(delegate { Make("Forge", 0, 0, 1, v, 0, 0, 0); }, "committed"); }
        foreach (int c in new int[] { -1, 2 }) { int v = c; Reject<ArgumentOutOfRangeException>(delegate { Make("Forge", 0, 0, 1, 1, v, 0, 0); }, "casualties"); }
        foreach (int v0 in new int[] { -1, 1000001 }) { int v = v0; Reject<ArgumentOutOfRangeException>(delegate { Make("Forge", 0, 0, 1, 1, 0, v, 0); }, "loss"); Reject<ArgumentOutOfRangeException>(delegate { Make("Forge", 0, 0, 1, 1, 0, 0, v); }, "gratitude"); }
        Reject<ArgumentOutOfRangeException>(delegate { min.RemainingTicks(-1); }, "negative now");
        Reject<ArgumentNullException>(delegate { new AlliedReinforcementArrivalTimelineModel(null, all); }, "null dlcs");
        Reject<ArgumentNullException>(delegate { new AlliedReinforcementArrivalTimelineModel(dlcs, null); }, "null arrivals");
        Reject<ArgumentException>(delegate { new AlliedReinforcementArrivalTimelineModel(dlcs, new ReinforcementArrival[0]); }, "empty arrivals");
        Reject<ArgumentException>(delegate { new AlliedReinforcementArrivalTimelineModel(dlcs, new ReinforcementArrival[] { min, null }); }, "null arrival");
        Reject<ArgumentException>(delegate { new AlliedReinforcementArrivalTimelineModel(dlcs, new ReinforcementArrival[] { min, min }); }, "duplicate nation");
        Reject<ArgumentNullException>(delegate { new AlliedReinforcementArrivalTimelineModel(new string[] { null }, all); }, "null dlc");
        Reject<ArgumentException>(delegate { new AlliedReinforcementArrivalTimelineModel(new string[] { "Anomaly" }, all); }, "excluded dlc");
        Reject<ArgumentException>(delegate { new AlliedReinforcementArrivalTimelineModel(new string[] { "royalty" }, all); }, "unknown dlc");
        Reject<ArgumentException>(delegate { new AlliedReinforcementArrivalTimelineModel(new string[] { "Royalty", "Royalty" }, all); }, "duplicate dlc");
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selection = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) selection.Add(dlcs[i]);
            AlliedReinforcementArrivalTimelineModel m = new AlliedReinforcementArrivalTimelineModel(selection, all);
            string xml = m.ToXml();
            AlliedReinforcementArrivalTimelineModel copy = AlliedReinforcementArrivalTimelineModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest == m.Digest, "exact roundtrip " + mask);
            Check(copy.Dlcs.Count == selection.Count && copy.Arrivals.Count == all.Count, "counts");
            for (int i = 0; i < all.Count; i++)
            {
                ReinforcementArrival a = m.Arrivals[i], b = copy.Arrivals[i];
                Check(a.Nation == b.Nation && a.Route == b.Route && a.DepartureTick == b.DepartureTick && a.TravelTicks == b.TravelTicks && a.Committed == b.Committed && a.Casualties == b.Casualties && a.LossShare == b.LossShare && a.GratitudePoints == b.GratitudePoints && a.ArrivalTick == b.ArrivalTick, "roundtrip fields");
            }
        }
        AlliedReinforcementArrivalTimelineModel model = new AlliedReinforcementArrivalTimelineModel(dlcs, all);
        string original = model.ToXml();
        Check(model.Dlcs[0] == "Biotech" && model.Arrivals[0].Nation == "Forge", "canonical ordering");
        Reject<NotSupportedException>(delegate { ((ICollection<string>)model.Dlcs).Add("Royalty"); }, "readonly dlcs");
        Reject<NotSupportedException>(delegate { ((ICollection<ReinforcementArrival>)model.Arrivals).Add(min); }, "readonly arrivals");
        Reject<ArgumentException>(delegate { AlliedReinforcementArrivalTimelineModel.FromXml(null); }, "null xml");
        Reject<ArgumentException>(delegate { AlliedReinforcementArrivalTimelineModel.FromXml(" "); }, "empty xml");
        Reject<FormatException>(delegate { AlliedReinforcementArrivalTimelineModel.FromXml(original.Replace("gratitude=\"0\"", "gratitude=\"1\"")); }, "tampered payload");
        Reject<FormatException>(delegate { AlliedReinforcementArrivalTimelineModel.FromXml(original.Replace(model.Digest, new string('0', 64))); }, "tampered digest");
        string[] bad = { original.Replace("name=\"Royalty\"", "name=\"Anomaly\""), original.Replace("travel=\"1\"", "travel=\"0\""), original.Replace("route=\"Caravan\"", "route=\"Invalid\""), original.Replace("departure=\"0\"", "departure=\"00\""), original.Replace("version=\"1\"", "version=\"2\"") };
        foreach (string invalid in bad)
        {
            string rehashed = Rehash(invalid);
            Reject<Exception>(delegate { AlliedReinforcementArrivalTimelineModel.FromXml(rehashed); }, "invalid rehashed payload");
        }
        string changed = Rehash(original.Replace("gratitude=\"0\"", "gratitude=\"1\""));
        Check(AlliedReinforcementArrivalTimelineModel.FromXml(changed).ToXml() == changed, "valid rehashed payload accepted");
        Reject<System.Xml.XmlException>(delegate { AlliedReinforcementArrivalTimelineModel.FromXml("<!DOCTYPE reinforcement [<!ENTITY x 'test'>]>" + original); }, "DTD rejected");
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
