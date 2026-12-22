using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class CooperativeTechExchangeGraphModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string Excluded = "Ano" + "maly";

    private static void Check(bool condition, string name)
    {
        if (condition) { passed++; return; }
        failed++;
        Console.WriteLine("FAIL: " + name);
    }

    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " accepted"); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " wrong exception " + e.GetType().Name); }
    }

    private static Dictionary<string, IEnumerable<string>> EmptyGraph()
    {
        return new Dictionary<string, IEnumerable<string>>(StringComparer.Ordinal);
    }

    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<state", StringComparison.Ordinal);
        int end = xml.IndexOf("</state>", StringComparison.Ordinal) + "</state>".Length;
        string payload = xml.Substring(start, end - start);
        StringBuilder hex = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hex.Append(b.ToString("x2"));
        int hashStart = xml.IndexOf("sha256=\"", StringComparison.Ordinal) + 8;
        return xml.Substring(0, hashStart) + hex.ToString() + xml.Substring(hashStart + 64);
    }

    private static void Run()
    {
        var p = CooperativeTechExchangeGraphModel.Pacts;
        string[] ids = { "INH_ExchangeResearch_repair_barricade", "INH_ExchangeResearch_firing_emplacement", "INH_ExchangeResearch_heavy_forged_fortress_door", "INH_ExchangeResearch_purifying_cultivation_tank", "INH_ExchangeResearch_coastal_scout_gear", "INH_ExchangeResearch_observation_patrol_tower" };
        string[] a = { "starmound", "forge", "starmound", "irontree", "whitecrown", "whitecrown" };
        string[] b = { "irontree", "skymark", "forge", "tidering", "tidering", "skymark" };
        string[] unlocks = { "INH_Exch_RepairBarricade", "INH_Exch_FiringEmplacement", "INH_Exch_HeavyForgedFortressDoor", "INH_Exch_PurifyingCultivationTank", "INH_Exch_CoastalScoutGear", "INH_Exch_ObservationPatrolTower" };
        Check(p.Count == 6, "six pacts");
        var free = new CooperativeTechExchangeGraphModel(0, EmptyGraph());
        var paid = new CooperativeTechExchangeGraphModel(900, EmptyGraph());
        for (int i = 0; i < p.Count; i++)
        {
            int n = i;
            Check(p[i].ResearchId == ids[i] && p[i].CultureA == a[i] && p[i].CultureB == b[i] && p[i].UnlockId == unlocks[i], "catalog " + i);
            Check(p[i].RequiredGoodwill == 10 && p[i].SilverFee == 150 && p[i].PrototypeIsItem == (i == 4), "catalog policy " + i);
            Check(!free.IsSigned(ids[i]) && free.Prerequisites(ids[i]).Count == 0, "initial state " + i);
            var previous = free;
            free = free.Sign(ids[i], 10, 10);
            var f = free.Signings[i];
            Check(!previous.IsSigned(ids[i]) && free.IsSigned(ids[i]) && previous.Signings.Count == i, "immutable state " + i);
            Check(f.ResearchId == ids[i] && f.GoodwillA == 10 && f.GoodwillB == 10 && f.SilverPaid == 0 && free.Silver == 0, "free signing " + i);
            Check(f.PrototypeId == (i == 4 ? unlocks[i] : "Steel") && f.PrototypeCount == (i == 4 ? 1 : 45), "prototype " + i);
            Check(f.AdditionalMaterialId == (i == 4 ? "" : "ComponentIndustrial") && f.AdditionalMaterialCount == (i == 4 ? 0 : 2), "material " + i);
            paid = paid.Sign(ids[i], i % 2 == 0 ? 9 : 100, i % 2 == 0 ? 100 : 9);
            Check(paid.Signings[i].SilverPaid == 150 && paid.Silver == 900 - 150 * (i + 1), "paid signing " + i);
            Reject<InvalidOperationException>(delegate { free.Sign(ids[n], 100, 100); }, "duplicate " + i);
        }
        Check(free.InitialSilver == 0 && paid.InitialSilver == 900 && paid.Signings.Count == 6, "initial balance retained");
        var low = new CooperativeTechExchangeGraphModel(150, EmptyGraph()).Sign(ids[0], -100, -100);
        Check(low.Silver == 0 && low.Signings[0].GoodwillA == -100 && low.Signings[0].GoodwillB == -100, "lower goodwill boundary");
        var high = new CooperativeTechExchangeGraphModel(Int32.MaxValue, EmptyGraph()).Sign(ids[0], 100, 100);
        Check(high.Silver == Int32.MaxValue, "upper boundaries");
        Reject<InvalidOperationException>(delegate { new CooperativeTechExchangeGraphModel(149, EmptyGraph()).Sign(ids[0], 9, 10); }, "insufficient silver");
        Reject<ArgumentOutOfRangeException>(delegate { new CooperativeTechExchangeGraphModel(-1, EmptyGraph()); }, "negative silver");
        Reject<ArgumentNullException>(delegate { new CooperativeTechExchangeGraphModel(0, null); }, "null graph");
        Reject<ArgumentNullException>(delegate { free.Sign(null, 0, 0); }, "null id");
        Reject<ArgumentException>(delegate { free.Sign("", 0, 0); }, "empty id");
        Reject<ArgumentException>(delegate { free.IsSigned("unknown"); }, "unknown id");
        Reject<ArgumentException>(delegate { free.Prerequisites(Excluded); }, "excluded id");
        Reject<ArgumentException>(delegate { free.Sign(Excluded.ToLowerInvariant(), 0, 0); }, "excluded case insensitive");
        Reject<ArgumentOutOfRangeException>(delegate { free.Sign(ids[0], -101, 0); }, "goodwill A below");
        Reject<ArgumentOutOfRangeException>(delegate { free.Sign(ids[0], 101, 0); }, "goodwill A above");
        Reject<ArgumentOutOfRangeException>(delegate { free.Sign(ids[0], 0, -101); }, "goodwill B below");
        Reject<ArgumentOutOfRangeException>(delegate { free.Sign(ids[0], 0, 101); }, "goodwill B above");
        Reject<NotSupportedException>(delegate { ((IList<CooperativeTechPact>)p).Clear(); }, "read-only catalog");
        Reject<NotSupportedException>(delegate { ((IList<CooperativeTechSigning>)free.Signings).Clear(); }, "read-only signings");

        var graph = EmptyGraph();
        graph.Add(ids[2], new string[] { ids[1], ids[0] });
        graph.Add(ids[3], new string[] { ids[2] });
        var dag = new CooperativeTechExchangeGraphModel(150, graph);
        Check(dag.Prerequisites(ids[2]).Count == 2 && String.CompareOrdinal(dag.Prerequisites(ids[2])[0], dag.Prerequisites(ids[2])[1]) < 0, "sorted prerequisites");
        Reject<NotSupportedException>(delegate { ((IList<string>)dag.Prerequisites(ids[2])).Clear(); }, "read-only prerequisites");
        Reject<InvalidOperationException>(delegate { dag.Sign(ids[2], 10, 10); }, "missing two parents");
        dag = dag.Sign(ids[0], 0, 10);
        Reject<InvalidOperationException>(delegate { dag.Sign(ids[2], 10, 10); }, "missing one parent");
        Reject<InvalidOperationException>(delegate { dag.Sign(ids[3], 10, 10); }, "transitive dependency");
        dag = dag.Sign(ids[1], 10, 10).Sign(ids[2], 10, 10).Sign(ids[3], 10, 10);
        Check(dag.Signings.Count == 4 && dag.Silver == 0 && dag.IsSigned(ids[3]), "dependency order accepted");
        graph[ids[2]] = new string[0];
        Check(dag.Prerequisites(ids[2]).Count == 2, "graph copied");
        var invalid = EmptyGraph(); invalid.Add(ids[0], null);
        Reject<ArgumentNullException>(delegate { new CooperativeTechExchangeGraphModel(0, invalid); }, "null parent list");
        invalid[ids[0]] = new string[] { null };
        Reject<ArgumentNullException>(delegate { new CooperativeTechExchangeGraphModel(0, invalid); }, "null parent");
        invalid[ids[0]] = new string[] { "" };
        Reject<ArgumentException>(delegate { new CooperativeTechExchangeGraphModel(0, invalid); }, "empty parent");
        invalid[ids[0]] = new string[] { Excluded };
        Reject<ArgumentException>(delegate { new CooperativeTechExchangeGraphModel(0, invalid); }, "excluded parent");
        invalid[ids[0]] = new string[] { ids[1], ids[1] };
        Reject<ArgumentException>(delegate { new CooperativeTechExchangeGraphModel(0, invalid); }, "duplicate parent");
        invalid[ids[0]] = new string[] { ids[0] };
        Reject<ArgumentException>(delegate { new CooperativeTechExchangeGraphModel(0, invalid); }, "self cycle");
        invalid[ids[0]] = new string[] { ids[1] }; invalid.Add(ids[1], new string[] { ids[0] });
        Reject<ArgumentException>(delegate { new CooperativeTechExchangeGraphModel(0, invalid); }, "dependency cycle");
        var badKey = EmptyGraph(); badKey.Add(Excluded, new string[0]);
        Reject<ArgumentException>(delegate { new CooperativeTechExchangeGraphModel(0, badKey); }, "excluded graph key");

        string xml = dag.ToXml();
        var restored = CooperativeTechExchangeGraphModel.FromXml(xml);
        Check(restored.ToXml() == xml, "exact XML round trip");
        Check(restored.InitialSilver == 150 && restored.Silver == 0 && restored.Signings.Count == 4 && restored.Prerequisites(ids[2]).Count == 2, "restored state");
        for (int i = 0; i < dag.Signings.Count; i++)
        {
            var x = dag.Signings[i]; var y = restored.Signings[i];
            Check(x.ResearchId == y.ResearchId && x.GoodwillA == y.GoodwillA && x.GoodwillB == y.GoodwillB && x.SilverPaid == y.SilverPaid && x.PrototypeId == y.PrototypeId && x.PrototypeCount == y.PrototypeCount && x.AdditionalMaterialId == y.AdditionalMaterialId && x.AdditionalMaterialCount == y.AdditionalMaterialCount, "restored fields " + i);
        }
        Check(CooperativeTechExchangeGraphModel.FromXml(free.ToXml()).ToXml() == free.ToXml(), "all pacts XML");
        Check(CooperativeTechExchangeGraphModel.FromXml(new CooperativeTechExchangeGraphModel(0, EmptyGraph()).ToXml()).Signings.Count == 0, "empty XML");
        Reject<ArgumentNullException>(delegate { CooperativeTechExchangeGraphModel.FromXml(null); }, "null XML");
        Reject<System.Xml.XmlException>(delegate { CooperativeTechExchangeGraphModel.FromXml(""); }, "empty XML");
        Reject<FormatException>(delegate { CooperativeTechExchangeGraphModel.FromXml(xml.Replace("paid=\"150\"", "paid=\"0\"")); }, "tampered payload");
        Reject<FormatException>(delegate { CooperativeTechExchangeGraphModel.FromXml(Rehash(xml.Replace("paid=\"150\"", "paid=\"0\""))); }, "rehash invalid payment");
        Reject<FormatException>(delegate { CooperativeTechExchangeGraphModel.FromXml(xml.Replace("version=\"1\"", "version=\"2\"")); }, "wrong version");
        Reject<FormatException>(delegate { CooperativeTechExchangeGraphModel.FromXml(xml.Replace("<exchange ", "<exchange extra=\"x\" ")); }, "noncanonical attribute");
        Reject<System.Xml.XmlException>(delegate { CooperativeTechExchangeGraphModel.FromXml("<!DOCTYPE exchange [<!ENTITY x 'value'>]>" + xml); }, "DTD injection");
        Reject<System.Xml.XmlException>(delegate { CooperativeTechExchangeGraphModel.FromXml("<!DOCTYPE exchange SYSTEM 'file:///nonexistent'>" + xml); }, "external DTD");
    }

    private static int Main()
    {
        try { Run(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 && passed >= 25 ? 0 : 1;
    }
}
