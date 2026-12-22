using System;
using System.Collections.Generic;
using Inheritance.Colony;

internal static class DelegatedSiteSpecializationRespecModelTests
{
    private static int passed, failed;
    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.Error.WriteLine("FAIL: " + name); }
    }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " (" + e.GetType().Name + ")"); }
    }
    private static DelegatedSiteSpecializationRespecModel Make(string site, string current, string target, long tick, long available, long cooldown, int tier, int retention, int baseCost, int perTier, IEnumerable<string> dlcs)
    { return new DelegatedSiteSpecializationRespecModel(site, current, target, tick, available, cooldown, tier, retention, baseCost, perTier, dlcs); }
    private static DelegatedSiteSpecializationRespecModel Sample()
    { return Make("site", "farm", "mine", 100, 120, 30, 7, 50, 10, 3, new string[] { "Royalty", "Biotech", "Odyssey", "Ideology" }); }
    private static void MainTests()
    {
        DelegatedSiteSpecializationRespecModel m = Sample();
        Check(m.SiteId == "site", "site"); Check(m.CurrentSpecialization == "farm", "current"); Check(m.TargetSpecialization == "mine", "target");
        Check(m.CurrentTick == 100, "tick"); Check(m.AvailableTick == 120, "available"); Check(m.CooldownTicks == 30, "cooldown");
        Check(m.CurrentTier == 7, "tier"); Check(m.RetentionPercent == 50, "retention"); Check(m.BaseCost == 10, "base cost"); Check(m.CostPerTier == 3, "per tier");
        Check(m.RemainingCooldown == 20, "remaining"); Check(!m.CanRespec, "blocked"); Check(m.RetainedTier == 3, "floor"); Check(m.RetrainingCost == 31, "cost"); Check(m.NextAvailableTick == 130, "next");
        Check(m.Dlcs.Count == 4, "dlc count"); Check(m.Dlcs[0] == "Biotech" && m.Dlcs[1] == "Ideology" && m.Dlcs[2] == "Odyssey" && m.Dlcs[3] == "Royalty", "sorted");
        Throws<NotSupportedException>(delegate { ((IList<string>)m.Dlcs).Add("Royalty"); }, "read only");
        DelegatedSiteSpecializationRespecModel zero = Make("x", "a", "b", 0, 0, 0, 0, 0, 0, 0, new string[0]);
        Check(zero.CanRespec && zero.RemainingCooldown == 0, "equal tick"); Check(zero.RetainedTier == 0 && zero.RetrainingCost == 0 && zero.NextAvailableTick == 0, "zero values");
        DelegatedSiteSpecializationRespecModel late = Make("x", "a", "b", 100, 99, 0, Int32.MaxValue, 100, 0, 0, new string[0]);
        Check(late.CanRespec && late.RemainingCooldown == 0, "past tick"); Check(late.RetainedTier == Int32.MaxValue, "maximum tier retention");
        Check(Make("x", "a", "b", 0, 1, 0, 99, 1, 0, 0, new string[0]).RetainedTier == 0, "small floor");
        Throws<ArgumentNullException>(delegate { Make(null, "a", "b", 0, 0, 0, 0, 0, 0, 0, new string[0]); }, "null site");
        Throws<ArgumentNullException>(delegate { Make("x", null, "b", 0, 0, 0, 0, 0, 0, 0, new string[0]); }, "null current");
        Throws<ArgumentNullException>(delegate { Make("x", "a", null, 0, 0, 0, 0, 0, 0, 0, new string[0]); }, "null target");
        Throws<ArgumentException>(delegate { Make(" ", "a", "b", 0, 0, 0, 0, 0, 0, 0, new string[0]); }, "blank");
        Throws<ArgumentException>(delegate { Make(" x", "a", "b", 0, 0, 0, 0, 0, 0, 0, new string[0]); }, "trim");
        Throws<ArgumentException>(delegate { Make("x", "a", "a", 0, 0, 0, 0, 0, 0, 0, new string[0]); }, "same specializations");
        Check(Make("x", "a", "A", 0, 0, 0, 0, 0, 0, 0, new string[0]).CanRespec, "case sensitive specializations");
        Throws<ArgumentOutOfRangeException>(delegate { Make("x", "a", "b", -1, 0, 0, 0, 0, 0, 0, new string[0]); }, "negative tick");
        Throws<ArgumentOutOfRangeException>(delegate { Make("x", "a", "b", 0, -1, 0, 0, 0, 0, 0, new string[0]); }, "negative available");
        Throws<ArgumentOutOfRangeException>(delegate { Make("x", "a", "b", 0, 0, -1, 0, 0, 0, 0, new string[0]); }, "negative cooldown");
        Throws<ArgumentOutOfRangeException>(delegate { Make("x", "a", "b", 0, 0, 0, -1, 0, 0, 0, new string[0]); }, "negative tier");
        Throws<ArgumentOutOfRangeException>(delegate { Make("x", "a", "b", 0, 0, 0, 0, -1, 0, 0, new string[0]); }, "negative retention");
        Throws<ArgumentOutOfRangeException>(delegate { Make("x", "a", "b", 0, 0, 0, 0, 101, 0, 0, new string[0]); }, "high retention");
        Throws<ArgumentOutOfRangeException>(delegate { Make("x", "a", "b", 0, 0, 0, 0, 0, -1, 0, new string[0]); }, "negative base");
        Throws<ArgumentOutOfRangeException>(delegate { Make("x", "a", "b", 0, 0, 0, 0, 0, 0, -1, new string[0]); }, "negative per tier");
        Throws<OverflowException>(delegate { Make("x", "a", "b", 0, 0, 0, 2, 0, 0, Int32.MaxValue, new string[0]); }, "multiply overflow");
        Throws<OverflowException>(delegate { Make("x", "a", "b", 0, 0, 0, 1, 0, Int32.MaxValue, 1, new string[0]); }, "addition overflow");
        Throws<OverflowException>(delegate { Make("x", "a", "b", Int64.MaxValue, 0, 1, 0, 0, 0, 0, new string[0]); }, "tick overflow");
        Throws<ArgumentNullException>(delegate { Make("x", "a", "b", 0, 0, 0, 0, 0, 0, 0, null); }, "null dlcs");
        Throws<ArgumentNullException>(delegate { Make("x", "a", "b", 0, 0, 0, 0, 0, 0, 0, new string[] { null }); }, "null dlc");
        Throws<ArgumentException>(delegate { Make("x", "a", "b", 0, 0, 0, 0, 0, 0, 0, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Throws<ArgumentException>(delegate { Make("x", "a", "b", 0, 0, 0, 0, 0, 0, 0, new string[] { "Anomaly" }); }, "unsupported dlc");
        Throws<ArgumentException>(delegate { Make("x", "a", "b", 0, 0, 0, 0, 0, 0, 0, new string[] { "royalty" }); }, "dlc case");
        string xml = m.ToXml(); DelegatedSiteSpecializationRespecModel copy = DelegatedSiteSpecializationRespecModel.FromXml(xml);
        Check(copy.ToXml() == xml, "xml round trip"); Check(copy.StateDigest == m.StateDigest && m.StateDigest.Length == 64, "digest round trip");
        Check(copy.RetrainingCost == 31 && copy.RemainingCooldown == 20 && copy.RetainedTier == 3, "round trip calculations");
        DelegatedSiteSpecializationRespecModel reordered = Make("site", "farm", "mine", 100, 120, 30, 7, 50, 10, 3, new string[] { "Ideology", "Odyssey", "Biotech", "Royalty" });
        Check(reordered.StateDigest == m.StateDigest && reordered.ToXml() == xml, "dlc order canonical");
        DelegatedSiteSpecializationRespecModel escaped = Make("x&\"<", "a", "b", 0, 0, 0, 0, 0, 0, 0, new string[0]);
        Check(DelegatedSiteSpecializationRespecModel.FromXml(escaped.ToXml()).SiteId == escaped.SiteId, "xml escaping");
        Throws<ArgumentNullException>(delegate { DelegatedSiteSpecializationRespecModel.FromXml(null); }, "null xml");
        Throws<FormatException>(delegate { DelegatedSiteSpecializationRespecModel.FromXml(xml.Replace("site=\"site\"", "site=\"other\"")); }, "tamper");
        Throws<FormatException>(delegate { DelegatedSiteSpecializationRespecModel.FromXml(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Throws<FormatException>(delegate { DelegatedSiteSpecializationRespecModel.FromXml(xml.Replace("tick=\"100\"", "tick=\"0100\"")); }, "noncanonical integer");
        Throws<FormatException>(delegate { DelegatedSiteSpecializationRespecModel.FromXml(xml.Replace("tick=\"100\"", "tick=\"-1\"")); }, "negative integer");
        Throws<FormatException>(delegate { DelegatedSiteSpecializationRespecModel.FromXml(xml.Replace("tier=\"7\"", "tier=\"2147483648\"")); }, "integer range");
        Throws<FormatException>(delegate { DelegatedSiteSpecializationRespecModel.FromXml(xml.Replace("<snapshot ", "<snapshot extra=\"x\" ")); }, "extra attribute");
        Throws<FormatException>(delegate { DelegatedSiteSpecializationRespecModel.FromXml(xml.Replace("<respec ", "<wrong ").Replace("</respec>", "</wrong>")); }, "payload element");
        Throws<System.Xml.XmlException>(delegate { DelegatedSiteSpecializationRespecModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'a'>]>" + xml); }, "dtd prohibited");
    }
    private static int Main()
    {
        try { MainTests(); } catch (Exception e) { failed++; Console.Error.WriteLine("Unexpected: " + e); }
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 && passed >= 40 ? 0 : 1;
    }
}

