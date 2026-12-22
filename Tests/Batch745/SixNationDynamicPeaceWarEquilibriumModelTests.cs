using System;
using System.Collections.Generic;
using Inheritance.World;

public static class SixNationDynamicPeaceWarEquilibriumModelTests
{
    static int passed, failed;
    static readonly string[] names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    static void Check(bool value, string label) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + label); } }
    static void Throws<T>(Action action, string label) where T : Exception
    {
        try { action(); Check(false, label); }
        catch (T) { Check(true, label); }
        catch (Exception ex) { Check(false, label + " (" + ex.GetType().Name + ")"); }
    }
    static List<EquilibriumNation> Nations(int cities)
    {
        List<EquilibriumNation> result = new List<EquilibriumNation>();
        foreach (string n in names) result.Add(new EquilibriumNation(n, cities));
        return result;
    }
    static SixNationDynamicPeaceWarEquilibriumModel Model(int day)
    {
        return new SixNationDynamicPeaceWarEquilibriumModel(day, Nations(4), new EquilibriumPair[0], new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" });
    }
    static void Main()
    {
        Throws<ArgumentNullException>(delegate { new EquilibriumNation(null, 4); }, "null nation");
        Throws<ArgumentException>(delegate { new EquilibriumNation("unknown", 4); }, "unknown nation");
        Throws<ArgumentOutOfRangeException>(delegate { new EquilibriumNation(names[0], 2); }, "minimum cities");
        Throws<ArgumentOutOfRangeException>(delegate { new EquilibriumNation(names[0], 6); }, "maximum cities");
        Check(new EquilibriumNation(names[0], 3).Cities == 3, "three cities");
        Check(new EquilibriumNation(names[0], 5).Cities == 5, "five cities");
        Throws<ArgumentException>(delegate { new EquilibriumPair(names[0], names[0], -1, -1, false); }, "same pair");
        Throws<ArgumentOutOfRangeException>(delegate { new EquilibriumPair(names[0], names[1], 0, 44, false); }, "duration 44");
        Throws<ArgumentOutOfRangeException>(delegate { new EquilibriumPair(names[0], names[1], 0, 76, false); }, "duration 76");
        Throws<ArgumentOutOfRangeException>(delegate { new EquilibriumPair(names[0], names[1], -1, 45, false); }, "invalid sentinel");
        EquilibriumPair p = new EquilibriumPair("Starmound", "Forge", 10, 55, false);
        Check(p.First == "Forge" && p.Second == "Starmound", "pair ordering");
        Check(!p.IsAllied(9), "before alliance");
        Check(p.IsAllied(10), "alliance start");
        Check(p.IsAllied(54), "alliance last day");
        Check(!p.IsAllied(55), "alliance end");
        Check(p.IsProtected(55), "truce start");
        Check(p.IsProtected(84), "truce last day");
        Check(!p.IsProtected(85), "truce end");
        Check(!new EquilibriumPair(names[0], names[1], -1, -1, false).IsProtected(0), "no protection");
        SixNationDynamicPeaceWarEquilibriumModel m = Model(10);
        Check(m.Day == 10 && m.Nations.Count == 6 && m.Pairs.Count == 0 && m.Dlcs.Count == 4, "initial state");
        Check(m.Nations[0].Name == "Forge" && m.Dlcs[0] == "Biotech", "sorted state");
        Throws<NotSupportedException>(delegate { m.Nations.Add(new EquilibriumNation(names[0], 4)); }, "read only nations");
        Throws<NotSupportedException>(delegate { m.Dlcs.Clear(); }, "read only dlcs");
        Throws<NotSupportedException>(delegate { m.Pairs.Clear(); }, "read only pairs");
        Throws<ArgumentOutOfRangeException>(delegate { Model(-1); }, "negative day");
        Throws<ArgumentNullException>(delegate { new SixNationDynamicPeaceWarEquilibriumModel(0, null, new EquilibriumPair[0], new string[0]); }, "null nations");
        Throws<ArgumentNullException>(delegate { new SixNationDynamicPeaceWarEquilibriumModel(0, Nations(4), null, new string[0]); }, "null pairs");
        Throws<ArgumentNullException>(delegate { new SixNationDynamicPeaceWarEquilibriumModel(0, Nations(4), new EquilibriumPair[0], null); }, "null dlcs");
        Throws<ArgumentException>(delegate { new SixNationDynamicPeaceWarEquilibriumModel(0, new EquilibriumNation[0], new EquilibriumPair[0], new string[0]); }, "nation count");
        List<EquilibriumNation> dup = Nations(4); dup[0] = dup[1];
        Throws<ArgumentException>(delegate { new SixNationDynamicPeaceWarEquilibriumModel(0, dup, new EquilibriumPair[0], new string[0]); }, "duplicate nation");
        Throws<ArgumentException>(delegate { new SixNationDynamicPeaceWarEquilibriumModel(0, Nations(4), new EquilibriumPair[0], new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Throws<ArgumentException>(delegate { new SixNationDynamicPeaceWarEquilibriumModel(0, Nations(4), new EquilibriumPair[0], new string[] { "Anomaly" }); }, "unsupported dlc");
        Throws<ArgumentException>(delegate { new SixNationDynamicPeaceWarEquilibriumModel(0, Nations(4), new EquilibriumPair[] { p }, new string[0]); }, "future alliance");
        Throws<ArgumentException>(delegate { new SixNationDynamicPeaceWarEquilibriumModel(10, Nations(4), new EquilibriumPair[] { p, p }, new string[0]); }, "duplicate pair");
        Throws<ArgumentOutOfRangeException>(delegate { m.AdvanceTo(9); }, "reverse time");
        Throws<ArgumentOutOfRangeException>(delegate { m.FormAlliance(names[0], names[1], 44); }, "short alliance");
        Throws<ArgumentOutOfRangeException>(delegate { m.FormAlliance(names[0], names[1], 76); }, "long alliance");
        SixNationDynamicPeaceWarEquilibriumModel a = m.FormAlliance(names[0], names[1], 45);
        Check(m.Pairs.Count == 0 && a.Pairs.Count == 1, "alliance immutable");
        Check(a.Pairs[0].AllianceStart == 10 && a.Pairs[0].AllianceEnd == 55, "alliance dates");
        Check(m.FormAlliance(names[0], names[1], 75).Pairs[0].AllianceEnd == 85, "maximum duration");
        Throws<InvalidOperationException>(delegate { a.FormAlliance(names[1], names[0], 45); }, "duplicate alliance");
        Throws<InvalidOperationException>(delegate { a.SetWar(names[0], names[1], true); }, "war allied");
        Throws<InvalidOperationException>(delegate { a.AdvanceTo(84).SetWar(names[0], names[1], true); }, "war during truce");
        SixNationDynamicPeaceWarEquilibriumModel war = a.AdvanceTo(85).SetWar(names[1], names[0], true);
        Check(war.Pairs[0].AtWar && !a.Pairs[0].AtWar, "war after truce");
        Throws<InvalidOperationException>(delegate { war.FormAlliance(names[0], names[1], 45); }, "alliance at war");
        Check(!war.SetWar(names[0], names[1], false).Pairs[0].AtWar, "end war");
        SixNationDynamicPeaceWarEquilibriumModel two = m.SetWar(names[0], names[1], true).SetWar(names[2], names[3], true);
        Check(two.Pairs.Count == 2, "two wars allowed");
        Throws<ArgumentException>(delegate { two.SetWar(names[4], names[5], true); }, "third war rejected");
        SixNationDynamicPeaceWarEquilibriumModel moved = m.TransferCity(names[0], names[1]);
        int from = 0, to = 0;
        foreach (EquilibriumNation n in moved.Nations) { if (n.Name == names[0]) from = n.Cities; if (n.Name == names[1]) to = n.Cities; }
        Check(from == 3 && to == 5, "city transfer");
        Check(m.Nations[0].Cities == 4, "transfer immutable");
        Throws<ArgumentOutOfRangeException>(delegate { moved.TransferCity(names[0], names[1]); }, "transfer bounds");
        Throws<ArgumentException>(delegate { m.TransferCity(names[0], names[0]); }, "transfer same nation");
        string xml = war.ToXml();
        SixNationDynamicPeaceWarEquilibriumModel copy = SixNationDynamicPeaceWarEquilibriumModel.FromXml(xml);
        Check(copy.ToXml() == xml, "xml roundtrip");
        Check(copy.Digest() == war.Digest() && copy.Digest().Length == 64, "digest roundtrip");
        Check(m.Digest() != war.Digest(), "digest changes");
        Throws<ArgumentNullException>(delegate { SixNationDynamicPeaceWarEquilibriumModel.FromXml(null); }, "null xml");
        Throws<Exception>(delegate { SixNationDynamicPeaceWarEquilibriumModel.FromXml("<!DOCTYPE equilibrium [<!ENTITY x 'x'>]><equilibrium day='0'>&x;</equilibrium>"); }, "DTD rejected");
        Throws<FormatException>(delegate { SixNationDynamicPeaceWarEquilibriumModel.FromXml(xml.Replace("war=\"true\"", "war=\"TRUE\"")); }, "invalid boolean");
        Throws<FormatException>(delegate { SixNationDynamicPeaceWarEquilibriumModel.FromXml(xml.Replace("day=\"85\"", "day=\"no\"")); }, "invalid integer");
        Throws<FormatException>(delegate { SixNationDynamicPeaceWarEquilibriumModel.FromXml(xml.Replace("<equilibrium ", "<equilibrium extra=\"x\" ")); }, "extra attribute");
        Throws<FormatException>(delegate { SixNationDynamicPeaceWarEquilibriumModel.FromXml(xml.Replace("</equilibrium>", "<unknown /></equilibrium>")); }, "unknown element");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        Environment.ExitCode = failed == 0 ? 0 : 1;
    }
}
