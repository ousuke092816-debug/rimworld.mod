using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.World;

internal static class SixCultureDiplomaticGiftValuationModelTests
{
    private static int count, failed;
    private static void Check(bool condition, string name)
    {
        count++;
        if (!condition) { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        count++;
        try { action(); failed++; Console.WriteLine("FAIL: " + name + " (no exception)"); }
        catch (T) { }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + name + " (" + e.GetType().Name + ")"); }
    }
    private static SixCultureDiplomaticGiftValuationModel Make(long value, long previous, int awarded, int goodwill, int cap)
    {
        return new SixCultureDiplomaticGiftValuationModel(SixCultureGiftCulture.Starmound, SixCultureGiftCategory.Silver, value, previous, awarded, goodwill, cap, new string[0]);
    }
    private static void Run()
    {
        for (int c = 0; c < 6; c++)
        {
            for (int k = 0; k < 7; k++)
            {
                int expected = k == 0 ? 100 : k - 1 == c ? 150 : k - 1 == (c + 1) % 6 ? 0 : 100;
                Check(SixCultureDiplomaticGiftValuationModel.Preference((SixCultureGiftCulture)c, (SixCultureGiftCategory)k) == expected, "preference " + c + "/" + k);
            }
        }
        Throws<ArgumentOutOfRangeException>(delegate { SixCultureDiplomaticGiftValuationModel.Preference((SixCultureGiftCulture)6, SixCultureGiftCategory.Silver); }, "invalid culture preference");
        Throws<ArgumentOutOfRangeException>(delegate { SixCultureDiplomaticGiftValuationModel.Preference(SixCultureGiftCulture.Forge, (SixCultureGiftCategory)(-1)); }, "invalid category preference");
        long[] values = { 1, 99, 100, 999, 1000, 1001, 1199, 1200, 2999, 3000, 3999, 4000, 12999, 13000, 1000000000 };
        int[] awards = { 0, 0, 1, 9, 10, 10, 10, 11, 19, 20, 20, 20, 20, 20, 20 };
        for (int i = 0; i < values.Length; i++) Check(Make(values[i], 0, 0, 0, 100).TargetAward == awards[i], "award " + values[i]);
        SixCultureDiplomaticGiftValuationModel m = new SixCultureDiplomaticGiftValuationModel(SixCultureGiftCulture.Starmound, SixCultureGiftCategory.Art, 101, 999, 9, 98, 100, new string[] { "Odyssey", "Royalty", "Biotech", "Ideology" });
        Check(m.MultiplierPercent == 150, "multiplier");
        Check(m.WeightedValue == 151, "rounding");
        Check(m.NewWeightedTotal == 1150, "cumulative");
        Check(m.TargetAward == 10, "cumulative award");
        Check(m.GoodwillGain == 1 && m.ResultGoodwill == 99, "incremental goodwill");
        Check(Make(3000, 0, 0, 98, 100).GoodwillGain == 2, "cap");
        Check(Make(3000, 0, 0, 20, 10).GoodwillGain == 0, "above cap");
        Check(Make(1, 1000000000000L, 20, -100, 100).GoodwillGain == 0, "award ceiling");
        Check(m.Dlcs[0] == "Biotech" && m.Dlcs[3] == "Royalty", "sorted dlcs");
        Throws<NotSupportedException>(delegate { m.Dlcs[0] = "Royalty"; }, "read only dlcs");
        SixCultureDiplomaticGiftValuationModel zero = new SixCultureDiplomaticGiftValuationModel(SixCultureGiftCulture.Starmound, SixCultureGiftCategory.Woodcraft, 1000, 0, 0, 0, 100, new string[0]);
        Check(zero.WeightedValue == 0 && zero.GoodwillGain == 0, "zero preference");
        Throws<ArgumentOutOfRangeException>(delegate { Make(0, 0, 0, 0, 100); }, "zero base");
        Throws<ArgumentOutOfRangeException>(delegate { Make(1000000001L, 0, 0, 0, 100); }, "large base");
        Throws<ArgumentOutOfRangeException>(delegate { Make(1, -1, 0, 0, 100); }, "negative previous");
        Throws<ArgumentOutOfRangeException>(delegate { Make(1, 1000000000001L, 20, 0, 100); }, "large previous");
        Throws<ArgumentOutOfRangeException>(delegate { Make(1, 1000, 9, 0, 100); }, "inconsistent awarded");
        Throws<ArgumentOutOfRangeException>(delegate { Make(1, 0, 0, -101, 100); }, "low goodwill");
        Throws<ArgumentOutOfRangeException>(delegate { Make(1, 0, 0, 101, 100); }, "high goodwill");
        Throws<ArgumentOutOfRangeException>(delegate { Make(1, 0, 0, 0, -101); }, "low cap");
        Throws<ArgumentOutOfRangeException>(delegate { Make(1, 0, 0, 0, 101); }, "high cap");
        Throws<ArgumentOutOfRangeException>(delegate { new SixCultureDiplomaticGiftValuationModel((SixCultureGiftCulture)6, SixCultureGiftCategory.Silver, 1, 0, 0, 0, 0, new string[0]); }, "invalid culture constructor");
        Throws<ArgumentOutOfRangeException>(delegate { new SixCultureDiplomaticGiftValuationModel(SixCultureGiftCulture.Forge, (SixCultureGiftCategory)7, 1, 0, 0, 0, 0, new string[0]); }, "invalid category constructor");
        Throws<ArgumentNullException>(delegate { new SixCultureDiplomaticGiftValuationModel(SixCultureGiftCulture.Forge, SixCultureGiftCategory.Silver, 1, 0, 0, 0, 0, null); }, "null dlcs");
        Throws<ArgumentException>(delegate { new SixCultureDiplomaticGiftValuationModel(SixCultureGiftCulture.Forge, SixCultureGiftCategory.Silver, 1, 0, 0, 0, 0, new string[] { "Anomaly" }); }, "excluded dlc");
        Throws<ArgumentException>(delegate { new SixCultureDiplomaticGiftValuationModel(SixCultureGiftCulture.Forge, SixCultureGiftCategory.Silver, 1, 0, 0, 0, 0, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Throws<ArgumentException>(delegate { new SixCultureDiplomaticGiftValuationModel(SixCultureGiftCulture.Forge, SixCultureGiftCategory.Silver, 1, 0, 0, 0, 0, new string[] { null }); }, "null dlc");
        string xml = m.ToXml();
        SixCultureDiplomaticGiftValuationModel restored = SixCultureDiplomaticGiftValuationModel.FromXml(xml);
        Check(restored.ToXml() == xml && restored.Digest == m.Digest, "round trip");
        Check(restored.Culture == m.Culture && restored.Category == m.Category && restored.BaseValue == m.BaseValue && restored.PreviousWeightedValue == m.PreviousWeightedValue && restored.PreviouslyAwarded == m.PreviouslyAwarded && restored.CurrentGoodwill == m.CurrentGoodwill && restored.GoodwillCap == m.GoodwillCap && restored.Dlcs.Count == 4, "round trip fields");
        Check(m.Digest.Length == 64, "digest length");
        Throws<FormatException>(delegate { SixCultureDiplomaticGiftValuationModel.FromXml(xml.Replace("baseValue=\"101\"", "baseValue=\"102\"")); }, "tampered payload");
        Throws<FormatException>(delegate { SixCultureDiplomaticGiftValuationModel.FromXml(xml.Replace("version=\"1\"", "version=\"2\"")); }, "bad version");
        Throws<FormatException>(delegate { SixCultureDiplomaticGiftValuationModel.FromXml(xml.Replace("culture=\"Starmound\"", "culture=\"0\"")); }, "numeric enum");
        Throws<FormatException>(delegate { SixCultureDiplomaticGiftValuationModel.FromXml(xml.Replace("<Snapshot ", "<Snapshot extra=\"x\" ")); }, "extra root attribute");
        Throws<ArgumentException>(delegate { SixCultureDiplomaticGiftValuationModel.FromXml(" "); }, "empty xml");
        Throws<XmlException>(delegate { SixCultureDiplomaticGiftValuationModel.FromXml("<!DOCTYPE Snapshot [<!ENTITY x 'a'>]><Snapshot digest='x'>&x;</Snapshot>"); }, "dtd rejected");
    }
    public static int Main()
    {
        try { Run(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Assertions: " + count + ", failed: " + failed);
        return failed == 0 && count >= 40 ? 0 : 1;
    }
}
