using System;
using System.Collections.Generic;
using Inheritance.World;

internal static class MultiFrontSwarmThreatAllocationModelTests
{
    private static int passed;
    private static int failed;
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
    private static SwarmFront F(string id, int w, int d, int c, int r)
    { return new SwarmFront(id, w, d, c, r); }
    private static MultiFrontSwarmThreatAllocationModel M(SwarmFront[] f, string[] d, int p, int t, int r)
    { return new MultiFrontSwarmThreatAllocationModel(f, d, p, t, r); }
    private static void MainTests()
    {
        SwarmFront a = F("a", 1, 0, 5, 3);
        SwarmFront b = F("b", 2, 1, 9, 4);
        SwarmFront c = F("c", 3, 0, 9, 2);
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        MultiFrontSwarmThreatAllocationModel m = M(new SwarmFront[] { c, a, b }, dlcs, 11, 5, 5);
        IList<SwarmFrontAllocation> x = m.Allocate();
        Check(m.Fronts.Count == 3, "front count");
        Check(m.Fronts[0].Id == "a" && m.Fronts[1].Id == "b" && m.Fronts[2].Id == "c", "front ordering");
        Check(m.Dlcs.Count == 4 && m.Dlcs[0] == "Biotech" && m.Dlcs[3] == "Royalty", "dlc ordering");
        Check(m.TotalPressure == 11 && m.AvailableTeams == 5 && m.AvailableRelief == 5, "budgets");
        Check(x[0].Id == "a" && x[1].Id == "b" && x[2].Id == "c", "allocation ordering");
        Check(x[0].Pressure == 2 && x[1].Pressure == 4 && x[2].Pressure == 5, "largest remainder");
        Check(x[0].DefenseTeams == 1 && x[1].DefenseTeams == 1 && x[2].DefenseTeams == 3, "deficit allocation");
        Check(x[0].Relief == 0 && x[1].Relief == 4 && x[2].Relief == 1, "casualty and tie priority");
        Check(a.Weight == 1 && a.Defense == 0 && a.Casualties == 5 && a.ReliefNeed == 3, "front properties");
        MultiFrontSwarmThreatAllocationModel tie = M(new SwarmFront[] { F("z", 1, 0, 1, 2), F("a", 1, 0, 1, 2), F("b", 1, 0, 1, 2) }, new string[0], 2, 1, 3);
        IList<SwarmFrontAllocation> y = tie.Allocate();
        Check(y[0].Pressure == 1 && y[1].Pressure == 1 && y[2].Pressure == 0, "pressure tie");
        Check(y[0].DefenseTeams == 1 && y[1].DefenseTeams == 0, "team tie");
        Check(y[0].Relief == 2 && y[1].Relief == 1 && y[2].Relief == 0, "relief tie");
        IList<SwarmFrontAllocation> zero = M(new SwarmFront[] { a }, new string[0], 0, 100, 100).Allocate();
        Check(zero[0].Pressure == 0 && zero[0].DefenseTeams == 0 && zero[0].Relief == 3, "unused budgets");
        IList<SwarmFrontAllocation> defended = M(new SwarmFront[] { F("a", 1, 100, 0, 0) }, new string[0], 5, 5, 5).Allocate();
        Check(defended[0].DefenseTeams == 0 && defended[0].Relief == 0, "defense and no relief need");
        Check(M(new SwarmFront[] { F("max", 1000000, 1000000, 1000000, 1000000) }, new string[0], 1000000, 0, 0).Allocate()[0].Pressure == 1000000, "maximum values");
        Throws<ArgumentException>(delegate { F(null, 1, 0, 0, 0); }, "null id");
        Throws<ArgumentException>(delegate { F("", 1, 0, 0, 0); }, "empty id");
        Throws<ArgumentException>(delegate { F(" a", 1, 0, 0, 0); }, "leading whitespace");
        Throws<ArgumentException>(delegate { F("a ", 1, 0, 0, 0); }, "trailing whitespace");
        Throws<ArgumentException>(delegate { F(new string('x', 129), 1, 0, 0, 0); }, "long id");
        Check(F(new string('x', 128), 1, 0, 0, 0).Id.Length == 128, "maximum id");
        Throws<System.Xml.XmlException>(delegate { F("a\u0001", 1, 0, 0, 0); }, "invalid xml id");
        Throws<ArgumentOutOfRangeException>(delegate { F("a", 0, 0, 0, 0); }, "zero weight");
        Throws<ArgumentOutOfRangeException>(delegate { F("a", 1000001, 0, 0, 0); }, "weight limit");
        Throws<ArgumentOutOfRangeException>(delegate { F("a", 1, -1, 0, 0); }, "negative defense");
        Throws<ArgumentOutOfRangeException>(delegate { F("a", 1, 1000001, 0, 0); }, "defense limit");
        Throws<ArgumentOutOfRangeException>(delegate { F("a", 1, 0, -1, 0); }, "negative casualties");
        Throws<ArgumentOutOfRangeException>(delegate { F("a", 1, 0, 1000001, 0); }, "casualties limit");
        Throws<ArgumentOutOfRangeException>(delegate { F("a", 1, 0, 0, -1); }, "negative need");
        Throws<ArgumentOutOfRangeException>(delegate { F("a", 1, 0, 0, 1000001); }, "need limit");
        Throws<ArgumentNullException>(delegate { M(null, dlcs, 0, 0, 0); }, "null fronts");
        Throws<ArgumentNullException>(delegate { M(new SwarmFront[] { a }, null, 0, 0, 0); }, "null dlcs");
        Throws<ArgumentException>(delegate { M(new SwarmFront[0], dlcs, 0, 0, 0); }, "empty fronts");
        Throws<ArgumentException>(delegate { M(new SwarmFront[] { null }, dlcs, 0, 0, 0); }, "null front");
        Throws<ArgumentException>(delegate { M(new SwarmFront[] { a, a }, dlcs, 0, 0, 0); }, "duplicate front");
        Check(M(new SwarmFront[] { a, F("A", 1, 0, 0, 0) }, new string[0], 0, 0, 0).Fronts.Count == 2, "ordinal ids");
        Throws<ArgumentException>(delegate { M(new SwarmFront[] { a }, new string[] { "Anomaly" }, 0, 0, 0); }, "unsupported dlc");
        Throws<ArgumentException>(delegate { M(new SwarmFront[] { a }, new string[] { null }, 0, 0, 0); }, "null dlc");
        Throws<ArgumentException>(delegate { M(new SwarmFront[] { a }, new string[] { "royalty" }, 0, 0, 0); }, "dlc case");
        Throws<ArgumentException>(delegate { M(new SwarmFront[] { a }, new string[] { "Royalty", "Royalty" }, 0, 0, 0); }, "duplicate dlc");
        Throws<ArgumentOutOfRangeException>(delegate { M(new SwarmFront[] { a }, dlcs, -1, 0, 0); }, "negative pressure");
        Throws<ArgumentOutOfRangeException>(delegate { M(new SwarmFront[] { a }, dlcs, 1000001, 0, 0); }, "pressure limit");
        Throws<ArgumentOutOfRangeException>(delegate { M(new SwarmFront[] { a }, dlcs, 0, -1, 0); }, "negative teams");
        Throws<ArgumentOutOfRangeException>(delegate { M(new SwarmFront[] { a }, dlcs, 0, 1000001, 0); }, "teams limit");
        Throws<ArgumentOutOfRangeException>(delegate { M(new SwarmFront[] { a }, dlcs, 0, 0, -1); }, "negative relief");
        Throws<ArgumentOutOfRangeException>(delegate { M(new SwarmFront[] { a }, dlcs, 0, 0, 1000001); }, "relief limit");
        Throws<NotSupportedException>(delegate { ((IList<SwarmFront>)m.Fronts).Add(a); }, "fronts read only");
        Throws<NotSupportedException>(delegate { ((IList<string>)m.Dlcs).Add("Royalty"); }, "dlcs read only");
        Throws<NotSupportedException>(delegate { x.Clear(); }, "allocations read only");
        string xml = m.ToXml();
        MultiFrontSwarmThreatAllocationModel copy = MultiFrontSwarmThreatAllocationModel.FromXml(xml);
        Check(copy.ToXml() == xml && copy.Digest() == m.Digest(), "round trip");
        Check(m.Digest().Length == 64, "digest length");
        Check(M(new SwarmFront[] { b, c, a }, new string[] { "Odyssey", "Biotech", "Royalty", "Ideology" }, 11, 5, 5).ToXml() == xml, "canonical ordering");
        MultiFrontSwarmThreatAllocationModel escaped = M(new SwarmFront[] { F("a&<\"b", 1, 0, 0, 0) }, new string[0], 1, 0, 0);
        Check(MultiFrontSwarmThreatAllocationModel.FromXml(escaped.ToXml()).Fronts[0].Id == "a&<\"b", "xml escaping");
        Throws<ArgumentException>(delegate { MultiFrontSwarmThreatAllocationModel.FromXml(null); }, "null xml");
        Throws<ArgumentException>(delegate { MultiFrontSwarmThreatAllocationModel.FromXml(""); }, "empty xml");
        Throws<System.Xml.XmlException>(delegate { MultiFrontSwarmThreatAllocationModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]><snapshot digest='x'>&x;</snapshot>"); }, "dtd prohibited");
        Throws<FormatException>(delegate { MultiFrontSwarmThreatAllocationModel.FromXml(xml.Replace("pressure=\"11\"", "pressure=\"12\"")); }, "digest tampering");
        Throws<FormatException>(delegate { MultiFrontSwarmThreatAllocationModel.FromXml(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Throws<FormatException>(delegate { MultiFrontSwarmThreatAllocationModel.FromXml(xml.Replace("pressure=\"11\"", "pressure=\"-1\"")); }, "invalid integer");
        Throws<FormatException>(delegate { MultiFrontSwarmThreatAllocationModel.FromXml(xml.Replace("<snapshot ", "<snapshot extra=\"x\" ")); }, "extra attribute");
        Throws<FormatException>(delegate { MultiFrontSwarmThreatAllocationModel.FromXml(xml.Replace("</allocation>", "<unknown /></allocation>")); }, "unknown entry");
        Throws<FormatException>(delegate { MultiFrontSwarmThreatAllocationModel.FromXml(xml.Replace("<snapshot", "<other").Replace("</snapshot>", "</other>")); }, "wrong root");
    }
    private static int Main()
    {
        try { MainTests(); }
        catch (Exception e) { failed++; Console.Error.WriteLine("Unexpected: " + e); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 && passed >= 40 ? 0 : 1;
    }
}
