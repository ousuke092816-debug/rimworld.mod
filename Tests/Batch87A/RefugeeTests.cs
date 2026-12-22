using System;
using System.Diagnostics;
using Inheritance.World;

internal static class RefugeeTests
{
    private static int checks;
    private static void Check(bool value, string name) { checks++; if (!value) throw new Exception(name); }
    private static void Reject(Action action, string name) { bool failed = false; try { action(); } catch (Exception) { failed = true; } Check(failed, name); }
    private static void Conserved(RefugeeAndResettlementModel m, string name)
    { Check(m.TotalTracked == m.Hosted + m.Returned + m.Resettled + m.Lost, name); }
    private static void Unchanged(RefugeeAndResettlementModel m, Action action, string name)
    { string before = m.StateDigest; Reject(action, name); Check(before == m.StateDigest, name + " atomic"); Conserved(m, name + " conservation"); }
    private static int Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        RefugeeAndResettlementModel m = new RefugeeAndResettlementModel(12, 10, 5, 4);
        m.RegisterCity("c1", "City & One", RefugeeCityStatus.Besieged);
        m.RegisterCity("c2", "City Two", RefugeeCityStatus.Occupied);
        m.Admit("i1", "City & One", 6); m.Admit("i2", "City Two", 4);
        Check(m.AvailableCapacity == 0 && m.TotalTracked == 10 && m.Hosted == 10, "food capacity");
        Check(m.GetCity("City & One").Goodwill == 6 && m.GetCity("City Two").Goodwill == 4, "city goodwill");
        Conserved(m, "intake");
        Unchanged(m, delegate { m.Admit("fail1", "City Two", 1); }, "capacity");
        Unchanged(m, delegate { m.Admit("i1", "City Two", 1); }, "duplicate event");
        Unchanged(m, delegate { m.SetCapacity("fail2", 9, 100); }, "capacity shrink");
        Unchanged(m, delegate { m.Return("fail3", "City & One", 1, true); }, "return before liberation");
        m.RecordLoss("loss", "City & One", 2); Conserved(m, "loss");
        Check(m.Lost == 2 && m.AvailableCapacity == 2, "loss releases capacity");
        m.SetCityStatus("lib", "City & One", RefugeeCityStatus.Liberated);
        Unchanged(m, delegate { m.Return("fail4", "City & One", 1, false); }, "consent");
        Unchanged(m, delegate { m.Resettle("fail5", "City & One", 5, true); }, "overdraw");
        Unchanged(m, delegate { m.Admit("fail6", "City & One", 1); }, "liberated intake");
        Unchanged(m, delegate { m.SetCityStatus("fail7", "City & One", RefugeeCityStatus.Occupied); }, "terminal liberation");
        m.Return("ret", "City & One", 1, true); m.Resettle("settle", "City & One", 3, true);
        Check(m.Returned == 1 && m.Resettled == 3 && m.Hosted == 4 && m.Lost == 2, "outcomes");
        Check(m.GetCity("City & One").TotalTracked == 6 && m.GetCity("City Two").TotalTracked == 4, "per city");
        Conserved(m, "outcomes conservation");
        m.SetCapacity("capacity", 4, 4); Check(m.AvailableCapacity == 0, "exact capacity");
        m.ProposeExchange("p1", "deal:one", "Faction & Two", 3, 2);
        Unchanged(m, delegate { m.AcceptExchange("fail8", "deal:one", true, false); }, "bilateral consent");
        Unchanged(m, delegate { m.CompleteExchange("fail9", "deal:one"); }, "unaccepted exchange");
        m.AcceptExchange("a1", "deal:one", true, true);
        Unchanged(m, delegate { m.ProposeExchange("wrong-faction", "deal2", "Faction", 1, 1); }, "counterparty pool");
        m.ProposeExchange("p2", "deal2", "Faction & Two", 4, 3);
        m.AcceptExchange("a2", "deal2", true, true);
        m.CompleteExchange("done", "deal:one");
        Check(m.HostHeldPrisoners == 2 && m.OtherHeldPrisoners == 2 && m.HostReleasedPrisoners == 3 && m.OtherReleasedPrisoners == 2, "prisoners conserved");
        Conserved(m, "exchange separate");
        Unchanged(m, delegate { m.CompleteExchange("fail10", "deal2"); }, "competing exchange");
        Unchanged(m, delegate { m.CompleteExchange("fail11", "deal:one"); }, "no duplicate exchange");
        m.CancelExchange("cancel", "deal2");
        Unchanged(m, delegate { m.CompleteExchange("fail12", "deal2"); }, "cancelled exchange");
        string xml = RefugeeResettlementXmlCodec.Serialize(m);
        RefugeeAndResettlementModel copy = RefugeeResettlementXmlCodec.Deserialize(xml);
        Check(copy.StateDigest == m.StateDigest && xml == RefugeeResettlementXmlCodec.Serialize(copy), "roundtrip");
        Check(copy.GetAgreement("deal:one").Completed && copy.GetAgreement("deal2").Cancelled, "exchange roundtrip");
        Check(copy.GetCity("City & One").Goodwill == 6 && copy.TotalTracked == 10, "city roundtrip");
        Conserved(copy, "roundtrip conservation");
        copy.SetCityStatus("lib2", "City Two", RefugeeCityStatus.Liberated);
        copy.Return("ret2", "City Two", 4, true); Conserved(copy, "continuation");
        Check(copy.Hosted == 0 && copy.TotalTracked == 10 && m.Hosted == 4, "independent reload");
        Reject(delegate { RefugeeResettlementXmlCodec.Deserialize(xml.Replace("a=\"6\"", "a=\"5\"")); }, "tampering");
        Reject(delegate { RefugeeResettlementXmlCodec.Deserialize(xml.Replace("digest=\"", "digest=\"0")); }, "digest");
        Reject(delegate { RefugeeResettlementXmlCodec.Deserialize("<!DOCTYPE refugeeState [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + xml); }, "DTD");
        Reject(delegate { RefugeeResettlementXmlCodec.Deserialize(xml.Replace("<event ", "<event extra=\"1\" ")); }, "unknown attribute");
        Reject(delegate { RefugeeResettlementXmlCodec.Deserialize(xml.Replace("type=\"admit\"", "type=\"invalid\"")); }, "unknown event");
        Reject(delegate { RefugeeResettlementXmlCodec.Deserialize(xml + " "); }, "noncanonical");
        Reject(delegate { new RefugeeAndResettlementModel(-1, 0, 0, 0); }, "negative capacity");
        RefugeeAndResettlementModel big = new RefugeeAndResettlementModel(Int32.MaxValue, Int32.MaxValue, 0, 0);
        big.RegisterCity("bigcity", "big", RefugeeCityStatus.Occupied); big.Admit("bigintake", "big", Int32.MaxValue);
        big.RecordLoss("bigloss", "big", Int32.MaxValue);
        big.RegisterCity("bigcity2", "big2", RefugeeCityStatus.Besieged); big.Admit("bigintake2", "big2", Int32.MaxValue);
        Check(big.TotalTracked == 2L * Int32.MaxValue, "long population"); Conserved(big, "large conservation");
        big.RecordLoss("bigloss2", "big2", 1);
        Unchanged(big, delegate { big.Admit("overflow", "big", 1); }, "goodwill overflow");
        watch.Stop(); Console.WriteLine("Batch 87A: " + checks + " checks passed in " + watch.ElapsedMilliseconds + " ms");
        if (watch.ElapsedMilliseconds >= 400) throw new Exception("Test time exceeded 400 ms");
        return 0;
    }
}
