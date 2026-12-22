using System;
using Inheritance.Colony;
class MultiSiteCaravanSchedulingAndLockModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); failed++; Console.WriteLine("FAIL accepted " + name); } catch (Exception) { passed++; } }
    static MultiSiteCaravanSchedulingAndLockModel Make() {
        return new MultiSiteCaravanSchedulingAndLockModel(new string[] { "Odyssey", "Royalty", "Biotech", "Ideology" },
            new MultiSiteStock[] { new MultiSiteStock("A", "food", 10), new MultiSiteStock("B", "food", 2) },
            new MultiSiteSchedule[] { new MultiSiteSchedule("route", "A", "B", "food", 4, 10, 5) });
    }
    public static int Main() {
        MultiSiteCaravanSchedulingAndLockModel m = Make();
        MultiSiteSchedule s = m.Schedules[0];
        Check(!s.IsDue(9), "before"); Check(s.IsDue(10), "first"); Check(!s.IsDue(11), "between"); Check(s.IsDue(15), "next"); Check(s.IsDue(long.MaxValue) == ((long.MaxValue - 10) % 5 == 0), "max tick");
        Check(m.Dlcs.Count == 4 && m.Dlcs[0] == "Biotech", "dlcs sorted"); Check(m.ActiveLockCount == 0, "initial lock");
        MultiSiteCaravanSchedulingAndLockModel r = m.Reserve("t1", "route", 10);
        Check(m.Trips.Count == 0 && m.Stocks[0].Quantity == 10, "immutable original"); Check(r.ActiveLockCount == 1 && r.IsLocked("A", "food"), "reserved lock"); Check(!r.IsLocked("B", "food"), "destination unlocked");
        Reject(delegate { r.Reserve("t2", "route", 15); }, "exclusive lock"); Reject(delegate { r.Reserve("t1", "route", 15); }, "duplicate trip"); Reject(delegate { m.Reserve("x", "route", 11); }, "not due"); Reject(delegate { m.Reserve("x", "missing", 10); }, "missing route");
        MultiSiteCaravanSchedulingAndLockModel c = r.Complete("t1");
        Check(c.ActiveLockCount == 0 && !c.IsLocked("A", "food"), "complete unlock"); Check(c.Stocks[0].Quantity == 6 && c.Stocks[1].Quantity == 6, "transfer"); Check(r.Stocks[0].Quantity == 10 && r.Trips[0].Status == MultiSiteTripStatus.Reserved, "reserved snapshot"); Check(c.Trips[0].Status == MultiSiteTripStatus.Completed, "completed");
        Reject(delegate { c.Complete("t1"); }, "double complete"); Reject(delegate { c.Cancel("t1"); }, "cancel complete"); Reject(delegate { c.Reserve("other", "route", 10); }, "duplicate occurrence");
        MultiSiteCaravanSchedulingAndLockModel cancelled = r.Cancel("t1"); Check(cancelled.ActiveLockCount == 0 && cancelled.Stocks[0].Quantity == 10 && cancelled.Stocks[1].Quantity == 2, "cancel"); Check(cancelled.Trips[0].Status == MultiSiteTripStatus.Cancelled, "cancel status"); Check(cancelled.Reserve("t2", "route", 15).ActiveLockCount == 1, "reserve after cancel"); Reject(delegate { cancelled.Cancel("t1"); }, "double cancel");
        Reject(delegate { new MultiSiteStock("", "food", 1); }, "empty id"); Reject(delegate { new MultiSiteStock("A", "food", -1); }, "negative stock"); Reject(delegate { new MultiSiteStock(new string('a', 129), "food", 1); }, "long id"); Check(new MultiSiteStock(new string('a', 128), "food", 0).Quantity == 0, "boundary id"); Reject(delegate { new MultiSiteStock("a b", "food", 1); }, "bad id");
        Reject(delegate { new MultiSiteSchedule("r", "A", "A", "food", 1, 0, 1); }, "same site"); Reject(delegate { new MultiSiteSchedule("r", "A", "B", "food", 0, 0, 1); }, "zero quantity"); Reject(delegate { new MultiSiteSchedule("r", "A", "B", "food", 1, -1, 1); }, "negative tick"); Reject(delegate { new MultiSiteSchedule("r", "A", "B", "food", 1, 0, 0); }, "zero interval");
        Reject(delegate { new MultiSiteCaravanSchedulingAndLockModel(new string[] { "Anomaly" }, m.Stocks, m.Schedules); }, "anomaly"); Reject(delegate { new MultiSiteCaravanSchedulingAndLockModel(new string[] { "Royalty", "Royalty" }, m.Stocks, m.Schedules); }, "duplicate dlc"); Reject(delegate { new MultiSiteCaravanSchedulingAndLockModel(null, m.Stocks, m.Schedules); }, "null input");
        Reject(delegate { new MultiSiteCaravanSchedulingAndLockModel(m.Dlcs, new MultiSiteStock[] { m.Stocks[0], m.Stocks[0] }, m.Schedules); }, "duplicate stock"); Reject(delegate { new MultiSiteCaravanSchedulingAndLockModel(m.Dlcs, m.Stocks, new MultiSiteSchedule[] { s, s }); }, "duplicate route"); Reject(delegate { new MultiSiteCaravanSchedulingAndLockModel(m.Dlcs, new MultiSiteStock[] { m.Stocks[0] }, m.Schedules); }, "missing destination");
        string xml = MultiSiteCaravanXml.Serialize(c); MultiSiteCaravanSchedulingAndLockModel copy = MultiSiteCaravanXml.Deserialize(xml);
        Check(MultiSiteCaravanXml.Serialize(copy) == xml && copy.Digest == c.Digest, "exact round trip"); Check(copy.Trips[0].Status == MultiSiteTripStatus.Completed && copy.Stocks[0].Quantity == 6, "round trip state"); Check(MultiSiteCaravanXml.Serialize(MultiSiteCaravanXml.Deserialize(MultiSiteCaravanXml.Serialize(r))) == MultiSiteCaravanXml.Serialize(r), "reserved round trip");
        string[] mutations = { "version=\"2\"", "sha256=\"x", "site=\"Z\"", "item=\"wood\"", "quantity=\"7\"", "id=\"bad\"", "source=\"Z\"", "destination=\"Z\"", "first=\"11\"", "interval=\"6\"", "departure=\"15\"", "status=\"Cancelled\"", "name=\"Anomaly\"" };
        string[] originals = { "version=\"1\"", "sha256=\"", "site=\"A\"", "item=\"food\"", "quantity=\"6\"", "id=\"route\"", "source=\"A\"", "destination=\"B\"", "first=\"10\"", "interval=\"5\"", "departure=\"10\"", "status=\"Completed\"", "name=\"Biotech\"" };
        for (int i = 0; i < mutations.Length; i++) { string changed = xml.Replace(originals[i], mutations[i]); Check(changed != xml, "mutation applies " + i); Reject(delegate { MultiSiteCaravanXml.Deserialize(changed); }, "mutation " + i); }
        Reject(delegate { MultiSiteCaravanXml.Deserialize(xml.Replace("<stocks>", "<stocks extra=\"1\">")); }, "extra attribute"); Reject(delegate { MultiSiteCaravanXml.Deserialize(xml.Replace("</stocks>", "<unknown /></stocks>")); }, "extra element"); Reject(delegate { MultiSiteCaravanXml.Deserialize("<!DOCTYPE multiSiteCaravans [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + xml); }, "DTD"); Reject(delegate { MultiSiteCaravanXml.Deserialize("<broken>"); }, "malformed");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
