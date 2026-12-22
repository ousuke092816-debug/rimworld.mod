using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class SphereWorldEventCooldownSchedulerModelTests
{
    static int passed, failed;
    static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static SphereWorldEventRecord E(string id, SphereWorldEventKind kind, string culture, long tick) { return new SphereWorldEventRecord(id, kind, culture, tick); }
    static SphereWorldEventCooldownSchedulerModel M(long g, long k, string[] d, params SphereWorldEventRecord[] e) { return new SphereWorldEventCooldownSchedulerModel(g, k, d, e); }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf("<scheduler", StringComparison.Ordinal);
        int end = xml.IndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        using (SHA256 sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder b = new StringBuilder();
            foreach (byte x in hash) b.Append(x.ToString("x2"));
            return "<snapshot digest=\"" + b.ToString() + "\">" + payload + "</snapshot>";
        }
    }
    public static int Main()
    {
        string[] none = new string[0];
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        foreach (string c in cultures) { SphereWorldEventRecord r = E(c, SphereWorldEventKind.CulturalIncident, c, 0); Check(r.Culture == c && r.Tick == 0, "culture " + c); }
        foreach (SphereWorldEventKind k in Enum.GetValues(typeof(SphereWorldEventKind))) { string c = k == SphereWorldEventKind.CulturalIncident ? "Forge" : ""; Check(E("id", k, c, Int64.MaxValue).Kind == k, "kind " + k); }
        Reject(delegate { E(null, SphereWorldEventKind.Bulletin, "", 0); }, "null id");
        Reject(delegate { E("", SphereWorldEventKind.Bulletin, "", 0); }, "empty id");
        Reject(delegate { E(" a", SphereWorldEventKind.Bulletin, "", 0); }, "trim id");
        Check(E(new string('a', 128), SphereWorldEventKind.Bulletin, "", 0).Id.Length == 128, "max id");
        Reject(delegate { E(new string('a', 129), SphereWorldEventKind.Bulletin, "", 0); }, "long id");
        Reject(delegate { E("a\u0001", SphereWorldEventKind.Bulletin, "", 0); }, "invalid xml id");
        Reject(delegate { E("a", (SphereWorldEventKind)99, "", 0); }, "invalid kind");
        Reject(delegate { E("a", SphereWorldEventKind.Bulletin, null, 0); }, "null culture");
        Reject(delegate { E("a", SphereWorldEventKind.CulturalIncident, "", 0); }, "empty culture");
        Reject(delegate { E("a", SphereWorldEventKind.CulturalIncident, "forge", 0); }, "unknown culture");
        Reject(delegate { E("a", SphereWorldEventKind.Bulletin, "Forge", 0); }, "unexpected culture");
        Reject(delegate { E("a", SphereWorldEventKind.Bulletin, "", -1); }, "negative tick");
        Reject(delegate { M(-1, 0, none); }, "negative global");
        Reject(delegate { M(0, -1, none); }, "negative kind cooldown");
        Reject(delegate { new SphereWorldEventCooldownSchedulerModel(0, 0, null, new SphereWorldEventRecord[0]); }, "null dlcs");
        Reject(delegate { new SphereWorldEventCooldownSchedulerModel(0, 0, none, null); }, "null events");
        Reject(delegate { M(0, 0, new string[] { "Anomaly" }); }, "excluded dlc");
        Reject(delegate { M(0, 0, new string[] { null }); }, "null dlc");
        Reject(delegate { M(0, 0, new string[] { "royalty" }); }, "unknown dlc");
        Reject(delegate { M(0, 0, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { M(0, 0, none, new SphereWorldEventRecord[] { null }); }, "null event");
        SphereWorldEventRecord a = E("a", SphereWorldEventKind.Bulletin, "", 10);
        SphereWorldEventRecord b = E("b", SphereWorldEventKind.LiraNarrative, "", 15);
        Reject(delegate { M(0, 0, none, a, E("a", SphereWorldEventKind.SwarmWave, "", 11)); }, "duplicate id");
        Reject(delegate { M(0, 0, none, a, E("b", SphereWorldEventKind.SwarmWave, "", 9)); }, "chronology");
        Reject(delegate { M(6, 0, none, a, b); }, "global constructor");
        Reject(delegate { M(0, 6, none, a, E("b", SphereWorldEventKind.Bulletin, "", 15)); }, "kind constructor");
        SphereWorldEventCooldownSchedulerModel m = M(5, 10, all, a);
        Check(m.Dlcs.Count == 4 && m.Dlcs[0] == "Biotech" && m.Dlcs[3] == "Royalty", "sorted dlcs");
        Check(!m.CanSchedule(E("a", SphereWorldEventKind.SwarmWave, "", 20)), "duplicate candidate");
        Check(!m.CanSchedule(E("b", SphereWorldEventKind.SwarmWave, "", 9)), "past candidate");
        Check(!m.CanSchedule(E("b", SphereWorldEventKind.SwarmWave, "", 14)), "global below");
        Check(m.CanSchedule(b), "global equal");
        Check(!m.CanSchedule(E("b", SphereWorldEventKind.Bulletin, "", 19)), "kind below");
        Check(m.CanSchedule(E("b", SphereWorldEventKind.Bulletin, "", 20)), "kind equal");
        Reject(delegate { m.CanSchedule(null); }, "null candidate");
        Reject(delegate { m.Schedule(a); }, "schedule rejected");
        SphereWorldEventCooldownSchedulerModel next = m.Schedule(b);
        Check(m.Records.Count == 1 && next.Records.Count == 2 && next.Records[1].Id == "b", "immutable schedule");
        Reject(delegate { next.Records.Add(a); }, "records read only");
        Reject(delegate { next.Dlcs.Add("Royalty"); }, "dlcs read only");
        Check(M(0, 0, none, a, E("b", SphereWorldEventKind.Bulletin, "", 10)).Records.Count == 2, "zero cooldown same tick");
        Check(M(Int64.MaxValue, Int64.MaxValue, none, E("z", SphereWorldEventKind.Bulletin, "", 0)).CanSchedule(E("q", SphereWorldEventKind.Bulletin, "", Int64.MaxValue)), "max boundary");
        string xml = next.ToXml();
        SphereWorldEventCooldownSchedulerModel round = SphereWorldEventCooldownSchedulerModel.FromXml(xml);
        Check(round.ToXml() == xml && round.Digest() == next.Digest(), "exact round trip");
        Check(round.GlobalCooldown == 5 && round.KindCooldown == 10 && round.Records.Count == 2 && round.Dlcs.Count == 4, "round trip fields");
        Check(round.Records[0].Id == "a" && round.Records[0].Kind == SphereWorldEventKind.Bulletin && round.Records[0].Culture == "" && round.Records[0].Tick == 10, "round trip record");
        string escaped = M(0, 0, none, E("a&\"<", SphereWorldEventKind.CulturalIncident, "Forge", 0)).ToXml();
        Check(SphereWorldEventCooldownSchedulerModel.FromXml(escaped).ToXml() == escaped, "escaped round trip");
        Reject(delegate { SphereWorldEventCooldownSchedulerModel.FromXml(null); }, "null xml");
        Reject(delegate { SphereWorldEventCooldownSchedulerModel.FromXml(""); }, "empty xml");
        Reject(delegate { SphereWorldEventCooldownSchedulerModel.FromXml(xml.Replace("global=\"5\"", "global=\"6\"")); }, "tampered payload");
        Reject(delegate { SphereWorldEventCooldownSchedulerModel.FromXml(xml.Replace(next.Digest(), new string('0', 64))); }, "tampered digest");
        string noncanonical = xml.Replace("global=\"5\"", "global=\"05\"");
        Reject(delegate { SphereWorldEventCooldownSchedulerModel.FromXml(Rehash(noncanonical)); }, "rehashed noncanonical");
        string badDlc = xml.Replace("Royalty", "Anomaly");
        Reject(delegate { SphereWorldEventCooldownSchedulerModel.FromXml(Rehash(badDlc)); }, "rehashed excluded dlc");
        string badKind = xml.Replace("kind=\"Bulletin\"", "kind=\"1\"");
        Reject(delegate { SphereWorldEventCooldownSchedulerModel.FromXml(Rehash(badKind)); }, "rehashed noncanonical kind");
        Reject(delegate { SphereWorldEventCooldownSchedulerModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD injection");
        Reject(delegate { SphereWorldEventCooldownSchedulerModel.FromXml("<!DOCTYPE snapshot SYSTEM 'file:///C:/nonexistent'>" + xml); }, "external DTD");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
