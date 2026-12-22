using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.World;

internal static class RefugeeAndDiplomacyRateLimitContractModelTests
{
    private static int passed;
    private static int failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " (" + e.GetType().Name + ")"); }
    }
    private static RefugeeAndDiplomacyRateLimitContractModel Make(int day, int dip, int cursor, int unread, int convoy, bool pending, bool home, int start, int scout, int cases, bool active, IEnumerable<string> dlcs)
    {
        return new RefugeeAndDiplomacyRateLimitContractModel(day, dip, cursor, unread, convoy, pending, home, start, scout, cases, active, dlcs);
    }
    private static RefugeeAndDiplomacyRateLimitContractModel Base(int day)
    {
        return Make(day, -1, 0, 0, -1, false, true, 0, -1, 0, true, new string[0]);
    }
    private static void Main()
    {
        string[] none = new string[0];
        Throws<ArgumentNullException>(delegate { Make(0, -1, 0, 0, -1, false, true, 0, -1, 0, true, null); }, "null dlcs");
        Throws<ArgumentOutOfRangeException>(delegate { Base(-1); }, "negative day");
        foreach (int x in new int[] { -2, 0, 1, 6, 15 })
        {
            int v = x;
            Throws<ArgumentOutOfRangeException>(delegate { Make(10, v, 0, 0, -1, false, true, 0, -1, 0, true, none); }, "diplomacy day " + v);
        }
        foreach (int x in new int[] { -1, 10 }) { int v = x; Throws<ArgumentOutOfRangeException>(delegate { Make(10, -1, v, 0, -1, false, true, 0, -1, 0, true, none); }, "cursor " + v); }
        Throws<ArgumentOutOfRangeException>(delegate { Make(10, -1, 0, -1, -1, false, true, 0, -1, 0, true, none); }, "negative unread");
        foreach (int x in new int[] { -2, 11 }) { int v = x; Throws<ArgumentOutOfRangeException>(delegate { Make(10, -1, 0, 0, v, false, true, 0, -1, 0, true, none); }, "convoy " + v); }
        foreach (int x in new int[] { -1, 11 }) { int v = x; Throws<ArgumentOutOfRangeException>(delegate { Make(10, -1, 0, 0, -1, false, true, v, -1, 0, true, none); }, "start " + v); }
        foreach (int x in new int[] { -2, 9, 11 }) { int v = x; Throws<ArgumentOutOfRangeException>(delegate { Make(10, -1, 0, 0, -1, false, true, 0, v, 0, true, none); }, "scout " + v); }
        foreach (int x in new int[] { -1, 4 }) { int v = x; Throws<ArgumentOutOfRangeException>(delegate { Make(10, -1, 0, 0, -1, false, true, 0, -1, v, true, none); }, "cases " + v); }
        Throws<ArgumentNullException>(delegate { Make(0, -1, 0, 0, -1, false, true, 0, -1, 0, true, new string[] { null }); }, "null dlc");
        Throws<ArgumentException>(delegate { Make(0, -1, 0, 0, -1, false, true, 0, -1, 0, true, new string[] { "Anomaly" }); }, "unsupported dlc");
        Throws<ArgumentException>(delegate { Make(0, -1, 0, 0, -1, false, true, 0, -1, 0, true, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        string[] input = { "Royalty", "Odyssey", "Ideology", "Biotech" };
        RefugeeAndDiplomacyRateLimitContractModel m = Make(10, 5, 9, 1, 9, false, true, 0, -1, 2, true, input);
        input[0] = "changed";
        Check(String.Join(",", m.Dlcs) == "Biotech,Ideology,Odyssey,Royalty", "sorted copied dlcs");
        Throws<NotSupportedException>(delegate { m.Dlcs.Add("Royalty"); }, "read only dlcs");
        Check(!Base(0).CanIssueDiplomacy, "day zero");
        Check(!Base(4).CanIssueDiplomacy, "day four");
        Check(Base(5).CanIssueDiplomacy, "day five");
        Check(!Base(5).WithExternalState(2, false, true, 0, true).CanIssueDiplomacy, "unread cap");
        Check(m.CanIssueDiplomacy, "eligible diplomacy");
        Check(Object.ReferenceEquals(m, m.IssueDiplomacy(false)), "rejected diplomacy unchanged");
        RefugeeAndDiplomacyRateLimitContractModel d = m.IssueDiplomacy(true);
        Check(d.LastDiplomacyDay == 10, "diplomacy day recorded");
        Check(d.DiplomacyCursor == 0, "cursor wraps");
        Check(d.UnreadCount == 2, "unread increments");
        Check(!d.CanIssueDiplomacy, "diplomacy once per day");
        Check(m.DiplomacyCursor == 9 && m.UnreadCount == 1, "original immutable");
        Check(Object.ReferenceEquals(d, d.IssueDiplomacy(true)), "ineligible diplomacy unchanged");
        Check(!d.AdvanceTo(15).CanIssueDiplomacy, "unread persists");
        Check(d.AdvanceTo(15).WithExternalState(1, false, true, 2, true).CanIssueDiplomacy, "next interval after reading");
        Throws<ArgumentOutOfRangeException>(delegate { m.AdvanceTo(9); }, "no rewind");
        Check(m.AdvanceTo(10).Day == 10, "same day allowed");
        Check(m.CanReceiveConvoy, "convoy eligible");
        Check(Object.ReferenceEquals(m, m.ReceiveConvoy(false)), "convoy rejected");
        RefugeeAndDiplomacyRateLimitContractModel c = m.ReceiveConvoy(true);
        Check(c.ConvoyPending && c.LastConvoyDay == 10, "convoy recorded");
        Check(!c.CanReceiveConvoy, "pending blocks convoy");
        Check(!c.WithExternalState(1, false, true, 2, true).CanReceiveConvoy, "same day blocks convoy");
        Check(c.AdvanceTo(11).WithExternalState(1, false, true, 2, true).CanReceiveConvoy, "next day convoy");
        Check(!m.WithExternalState(1, false, false, 2, true).CanReceiveConvoy, "home required");
        Check(!Base(9).CanScout && Base(10).CanScout, "scout initial boundary");
        Check(!m.WithExternalState(1, false, true, 3, true).CanScout, "case cap");
        Check(!m.WithExternalState(1, false, true, 2, false).CanScout, "campaign required");
        Check(Object.ReferenceEquals(m, m.RegisterScouting(false)), "scout rejected");
        RefugeeAndDiplomacyRateLimitContractModel s = m.RegisterScouting(true);
        Check(s.LastScoutingDay == 10 && s.ActiveCases == 3, "scout recorded");
        Check(!s.CanScout, "scout blocked");
        s = s.WithExternalState(1, false, true, 2, true);
        Check(!s.AdvanceTo(19).CanScout && s.AdvanceTo(20).CanScout, "scout repeat boundary");
        Check(!Base(Int32.MaxValue).AdvanceTo(Int32.MaxValue).Equals(null), "maximum day");
        string xml = m.ToXml();
        RefugeeAndDiplomacyRateLimitContractModel round = RefugeeAndDiplomacyRateLimitContractModel.FromXml(xml);
        Check(round.ToXml() == xml, "canonical round trip");
        Check(round.Day == 10 && round.LastDiplomacyDay == 5 && round.DiplomacyCursor == 9 && round.UnreadCount == 1, "round trip diplomacy fields");
        Check(round.LastConvoyDay == 9 && !round.ConvoyPending && round.HasHome, "round trip convoy fields");
        Check(round.CampaignStartDay == 0 && round.LastScoutingDay == -1 && round.ActiveCases == 2 && round.CampaignActive, "round trip scouting fields");
        Check(round.Sha256Digest() == m.Sha256Digest() && m.Sha256Digest().Length == 64, "digest stable");
        Check(m.Sha256Digest() != d.Sha256Digest(), "digest changes");
        Throws<ArgumentNullException>(delegate { RefugeeAndDiplomacyRateLimitContractModel.FromXml(null); }, "null xml");
        Throws<XmlException>(delegate { RefugeeAndDiplomacyRateLimitContractModel.FromXml("<!DOCTYPE rateLimits [<!ENTITY x 'x'>]>" + xml); }, "DTD prohibited");
        Throws<FormatException>(delegate { RefugeeAndDiplomacyRateLimitContractModel.FromXml(xml.Replace("rateLimits", "wrong")); }, "wrong root");
        Throws<FormatException>(delegate { RefugeeAndDiplomacyRateLimitContractModel.FromXml(xml.Replace(" day=\"10\"", "")); }, "missing attribute");
        Throws<FormatException>(delegate { RefugeeAndDiplomacyRateLimitContractModel.FromXml(xml.Replace("<rateLimits ", "<rateLimits extra=\"1\" ")); }, "extra attribute");
        Throws<FormatException>(delegate { RefugeeAndDiplomacyRateLimitContractModel.FromXml(xml.Replace("<dlc>", "<dlc extra=\"1\">")); }, "dlc attribute");
        Throws<FormatException>(delegate { RefugeeAndDiplomacyRateLimitContractModel.FromXml(xml.Replace("<dlc>Biotech</dlc>", "<other>Biotech</other>")); }, "unknown child");
        Throws<FormatException>(delegate { RefugeeAndDiplomacyRateLimitContractModel.FromXml(xml.Replace("unread=\"1\"", "unread=\"bad\"")); }, "bad number");
        Throws<FormatException>(delegate { RefugeeAndDiplomacyRateLimitContractModel.FromXml(xml.Replace("pending=\"false\"", "pending=\"bad\"")); }, "bad boolean");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        if (failed != 0 || passed < 40) Environment.Exit(1);
    }
}
