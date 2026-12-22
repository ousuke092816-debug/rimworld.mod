using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class TradeCaravanScheduleModelTests
{
    private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " did not throw"); }
        catch (T) { Check(true, name); }
        catch (Exception ex) { Check(false, name + " threw " + ex.GetType().Name); }
    }

    private static TradeCaravanNation[] Nations(int goodwill)
    {
        TradeCaravanNation[] result = new TradeCaravanNation[6];
        for (int i = 0; i < result.Length; i++) result[i] = new TradeCaravanNation(Names[i], goodwill);
        return result;
    }

    private static TradeCaravanScheduleModel State(int goodwill, long caravan, long aid)
    {
        return new TradeCaravanScheduleModel(Nations(goodwill), caravan, aid);
    }

    private static string Rehash(string xml)
    {
        const string marker = " digest=\"";
        int start = xml.IndexOf(marker, StringComparison.Ordinal);
        int end = xml.IndexOf('"', start + marker.Length);
        string payload = xml.Remove(start, end - start + 1);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder digest = new StringBuilder();
        foreach (byte b in hash) digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return payload.Insert(start, marker + digest.ToString() + "\"");
    }

    private static void RejectXml(string xml, string label)
    {
        Reject<Exception>(delegate { TradeCaravanScheduleModel.FromXml(xml); }, label);
    }

    private static void TestVisits()
    {
        int[] values = { 0, 49, 50, 99, 100 };
        for (int n = 0; n < Names.Length; n++)
        {
            for (int s = 0; s < 4; s++)
            {
                foreach (int goodwill in values)
                {
                    TradeCaravanScheduleModel source = State(goodwill, -1, -1);
                    TradeCaravanVisit visit = source.Visit(Names[n], 0, (TradeCaravanSeason)s, 17);
                    int expectedSize = 6 + goodwill / 50;
                    if (s == 2) expectedSize++;
                    if (s == 3) expectedSize -= 2;
                    Check(visit.Size == expectedSize, "size " + n + "/" + s + "/" + goodwill);
                    Check(visit.State.LastCaravanTick == 0 && source.LastCaravanTick == -1, "visit snapshot");
                    Check(visit.Stock.Count == 3, "stock count");
                    HashSet<string> items = new HashSet<string>();
                    foreach (TradeCaravanStock item in visit.Stock)
                    {
                        Check(item.Item.StartsWith(Names[n] + "_", StringComparison.Ordinal), "stock nation");
                        Check(items.Add(item.Item), "stock uniqueness");
                        Check(item.Quantity >= expectedSize && item.Quantity <= 2 * expectedSize, "stock range");
                    }
                    TradeCaravanVisit repeat = source.Visit(Names[n], 0, (TradeCaravanSeason)s, 17);
                    for (int i = 0; i < 3; i++)
                        Check(visit.Stock[i].Item == repeat.Stock[i].Item && visit.Stock[i].Quantity == repeat.Stock[i].Quantity, "stock deterministic");
                }
            }
        }
        TradeCaravanScheduleModel state = State(50, -1, -1);
        TradeCaravanVisit first = state.Visit("Forge", 12, TradeCaravanSeason.Spring, Int32.MaxValue);
        Check(first.State.CaravanTicksRemaining(12) == 240000, "caravan initial cooldown");
        Check(first.State.CaravanTicksRemaining(240011) == 1, "caravan last tick");
        Check(first.State.CaravanTicksRemaining(240012) == 0, "caravan boundary");
        Reject<InvalidOperationException>(delegate { first.State.Visit("Skymark", 240011, TradeCaravanSeason.Spring, 0); }, "shared caravan cooldown");
        Check(first.State.Visit("Skymark", 240012, TradeCaravanSeason.Spring, 0).State.LastCaravanTick == 240012, "caravan available boundary");
        Check(state.CaravanTicksRemaining(0) == 0 && state.AidTicksRemaining(0) == 0, "initial cooldown");
        for (int i = 0; i < Names.Length; i++)
        {
            TradeCaravanScheduleModel aid = state.DispatchAid(Names[i], 10, true);
            Check(aid.LastAidTick == 10 && state.LastAidTick == -1, "aid snapshot");
            Check(aid.AidTicksRemaining(10) == 300000 && aid.AidTicksRemaining(300009) == 1 && aid.AidTicksRemaining(300010) == 0, "aid boundaries");
            Reject<InvalidOperationException>(delegate { aid.DispatchAid("Forge", 300009, true); }, "shared aid cooldown");
            Check(aid.DispatchAid("Forge", 300010, true).LastAidTick == 300010, "aid available boundary");
        }
    }

    private static void TestInputs()
    {
        Reject<ArgumentNullException>(delegate { new TradeCaravanNation(null, 0); }, "null nation");
        Reject<ArgumentException>(delegate { new TradeCaravanNation("", 0); }, "empty nation");
        Reject<ArgumentException>(delegate { new TradeCaravanNation("starmound", 0); }, "case sensitive nation");
        string forbidden = "Ano" + "maly";
        Reject<ArgumentException>(delegate { new TradeCaravanNation(forbidden, 0); }, "excluded DLC as nation");
        Reject<ArgumentOutOfRangeException>(delegate { new TradeCaravanNation("Forge", -101); }, "low goodwill");
        Reject<ArgumentOutOfRangeException>(delegate { new TradeCaravanNation("Forge", 101); }, "high goodwill");
        Check(new TradeCaravanNation("Forge", -100).Goodwill == -100 && new TradeCaravanNation("Forge", 100).Goodwill == 100, "goodwill edges");
        Reject<ArgumentNullException>(delegate { new TradeCaravanScheduleModel(null, -1, -1); }, "null collection");
        Reject<ArgumentException>(delegate { new TradeCaravanScheduleModel(new TradeCaravanNation[0], -1, -1); }, "empty collection");
        TradeCaravanNation[] invalid = Nations(0);
        invalid[0] = null;
        Reject<ArgumentException>(delegate { new TradeCaravanScheduleModel(invalid, -1, -1); }, "null collection item");
        invalid = Nations(0); invalid[0] = invalid[1];
        Reject<ArgumentException>(delegate { new TradeCaravanScheduleModel(invalid, -1, -1); }, "duplicate nation");
        Reject<ArgumentOutOfRangeException>(delegate { State(0, -2, -1); }, "caravan tick low");
        Reject<ArgumentOutOfRangeException>(delegate { State(0, -1, -2); }, "aid tick low");
        Reject<ArgumentOutOfRangeException>(delegate { State(0, Int64.MaxValue, -1); }, "caravan tick high");
        Reject<ArgumentOutOfRangeException>(delegate { State(0, -1, Int64.MaxValue); }, "aid tick high");
        long max = Int64.MaxValue - TradeCaravanScheduleModel.AidCooldownTicks;
        Check(State(0, max, max).AidTicksRemaining(max) == 300000, "max tick boundary");
        TradeCaravanScheduleModel state = State(50, 2, 3);
        Reject<ArgumentOutOfRangeException>(delegate { state.CaravanTicksRemaining(-1); }, "negative now");
        Reject<ArgumentOutOfRangeException>(delegate { state.AidTicksRemaining(max + 1); }, "high now");
        Reject<ArgumentException>(delegate { state.CaravanTicksRemaining(2); }, "time before other snapshot tick");
        Reject<ArgumentException>(delegate { state.WithGoodwill(forbidden, 50); }, "excluded DLC goodwill");
        Reject<ArgumentOutOfRangeException>(delegate { state.WithGoodwill("Forge", 101); }, "updated goodwill invalid");
        TradeCaravanScheduleModel changed = state.WithGoodwill("Forge", -100);
        Check(state.Nations[2].Goodwill == 50 && changed.Nations[2].Goodwill == -100, "goodwill immutable");
        Reject<InvalidOperationException>(delegate { changed.Visit("Forge", 3, TradeCaravanSeason.Spring, 0); }, "hostile visit");
        Reject<ArgumentOutOfRangeException>(delegate { state.Visit("Forge", 3, (TradeCaravanSeason)4, 0); }, "invalid season");
        Reject<ArgumentOutOfRangeException>(delegate { state.Visit("Forge", 3, (TradeCaravanSeason)(-1), 0); }, "negative season");
        Reject<ArgumentOutOfRangeException>(delegate { state.Visit("Forge", 3, TradeCaravanSeason.Spring, -1); }, "negative seed");
        Reject<ArgumentException>(delegate { state.Visit(forbidden, 3, TradeCaravanSeason.Spring, 0); }, "excluded DLC visit");
        Reject<InvalidOperationException>(delegate { state.DispatchAid("Forge", 3, false); }, "aid without defense");
        Reject<InvalidOperationException>(delegate { State(49, -1, -1).DispatchAid("Forge", 0, true); }, "aid below allied threshold");
        Reject<ArgumentException>(delegate { state.DispatchAid(forbidden, 3, true); }, "excluded DLC aid");
        TradeCaravanNation[] reversed = Nations(1); Array.Reverse(reversed);
        TradeCaravanScheduleModel ordered = new TradeCaravanScheduleModel(reversed, -1, -1);
        for (int i = 0; i < 6; i++) Check(ordered.Nations[i].Name == Names[i], "canonical nation order");
        reversed[0] = new TradeCaravanNation("Skymark", 99);
        Check(ordered.Nations[5].Goodwill == 1, "input collection copied");
        Reject<NotSupportedException>(delegate { ((IList<TradeCaravanNation>)ordered.Nations)[0] = new TradeCaravanNation("Forge", 0); }, "read-only nations");
    }

    private static void TestXml()
    {
        TradeCaravanScheduleModel state = State(-100, 123, 456).WithGoodwill("Forge", 100).WithGoodwill("Skymark", 50);
        string xml = state.ToXml();
        TradeCaravanScheduleModel round = TradeCaravanScheduleModel.FromXml(xml);
        Check(round.ToXml() == xml, "XML complete canonical roundtrip");
        Check(round.Digest() == state.Digest() && round.LastCaravanTick == 123 && round.LastAidTick == 456, "snapshot roundtrip");
        for (int i = 0; i < 6; i++) Check(round.Nations[i].Name == state.Nations[i].Name && round.Nations[i].Goodwill == state.Nations[i].Goodwill, "nation roundtrip");
        Check(State(0, -1, -1).ToXml() == TradeCaravanScheduleModel.FromXml(State(0, -1, -1).ToXml()).ToXml(), "sentinel roundtrip");
        Reject<ArgumentNullException>(delegate { TradeCaravanScheduleModel.FromXml(null); }, "null XML");
        Reject<ArgumentException>(delegate { TradeCaravanScheduleModel.FromXml(""); }, "empty XML");
        Reject<ArgumentException>(delegate { TradeCaravanScheduleModel.FromXml(new string('x', 16385)); }, "oversized XML");
        RejectXml(xml.Replace("lastCaravanTick=\"123\"", "lastCaravanTick=\"124\""), "digest mismatch");
        RejectXml(xml.Replace("version=\"1\"", "version=\"2\""), "version mismatch");
        RejectXml(Rehash(xml.Replace("version=\"1\"", "version=\"2\"")), "rehashed version");
        RejectXml(Rehash(xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\"")), "rehashed extra root attribute");
        RejectXml(Rehash(xml.Replace("name=\"Forge\"", "name=\"Forge\" extra=\"x\"")), "rehashed extra nation attribute");
        RejectXml(Rehash(xml.Replace("goodwill=\"100\"", "goodwill=\"101\"")), "rehashed goodwill range");
        RejectXml(Rehash(xml.Replace("goodwill=\"100\"", "goodwill=\"+100\"")), "rehashed noncanonical integer");
        RejectXml(Rehash(xml.Replace("lastAidTick=\"456\"", "lastAidTick=\"-2\"")), "rehashed invalid tick");
        RejectXml(Rehash(xml.Replace("name=\"Forge\"", "name=\"Starmound\"")), "rehashed duplicate nation");
        RejectXml(Rehash(xml.Replace("name=\"Forge\"", "name=\"Ano" + "maly\"")), "rehashed excluded DLC");
        RejectXml(Rehash(xml.Replace("<Nation name=\"Forge\" goodwill=\"100\" />", "<Unknown name=\"Forge\" goodwill=\"100\" />")), "rehashed unknown element");
        RejectXml(Rehash(xml.Replace("<Nation name=\"Forge\" goodwill=\"100\" />", "<Nation name=\"Forge\" goodwill=\"100\"><X /></Nation>")), "rehashed nested element");
        RejectXml(Rehash(xml.Replace("<Nation name=\"Forge\" goodwill=\"100\" />", "")), "rehashed missing nation");
        RejectXml("<!DOCTYPE TradeCaravanSchedule [<!ENTITY x 'boom'>]>" + xml, "DTD injection");
        RejectXml("<!DOCTYPE TradeCaravanSchedule [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + xml.Replace("Starmound", "&x;"), "external entity injection");
        string validChange = Rehash(xml.Replace("lastCaravanTick=\"123\"", "lastCaravanTick=\"124\""));
        Check(TradeCaravanScheduleModel.FromXml(validChange).LastCaravanTick == 124, "digest is not authentication");
    }

    public static int Main()
    {
        try { TestVisits(); TestInputs(); TestXml(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Passed: " + passed + ", failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
