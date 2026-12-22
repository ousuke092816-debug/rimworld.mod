using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.World;

internal static class EarlyToEndgameSwarmScalingContractModelTests
{
    private static int passed;
    private static int failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (Exception ex) { Check(ex.GetType() == typeof(T), name + " (" + ex.GetType().Name + ")"); }
    }
    private static EarlyToEndgameSwarmScalingContractModel Make(int c, int b, int p, int r, int y)
    {
        return new EarlyToEndgameSwarmScalingContractModel(c, b, p, r, y, new string[0]);
    }
    private static void Main()
    {
        Throws<ArgumentOutOfRangeException>(delegate { Make(-1, 150, 0, 0, 1); }, "colonists low");
        Throws<ArgumentOutOfRangeException>(delegate { Make(1000001, 150, 0, 0, 1); }, "colonists high");
        Throws<ArgumentOutOfRangeException>(delegate { Make(0, 149, 0, 0, 1); }, "base low");
        Throws<ArgumentOutOfRangeException>(delegate { Make(0, 10001, 0, 0, 1); }, "base high");
        Throws<ArgumentOutOfRangeException>(delegate { Make(0, 150, -1, 0, 1); }, "pressure low");
        Throws<ArgumentOutOfRangeException>(delegate { Make(0, 150, 101, 0, 1); }, "pressure high");
        Throws<ArgumentOutOfRangeException>(delegate { Make(0, 150, 0, -1, 1); }, "resistance low");
        Throws<ArgumentOutOfRangeException>(delegate { Make(0, 150, 0, 101, 1); }, "resistance high");
        Throws<ArgumentOutOfRangeException>(delegate { Make(0, 150, 0, 0, 0); }, "year low");
        Throws<ArgumentNullException>(delegate { new EarlyToEndgameSwarmScalingContractModel(0, 150, 0, 0, 1, null); }, "null dlcs");
        Throws<ArgumentException>(delegate { new EarlyToEndgameSwarmScalingContractModel(0, 150, 0, 0, 1, new string[] { null }); }, "null dlc");
        Throws<ArgumentException>(delegate { new EarlyToEndgameSwarmScalingContractModel(0, 150, 0, 0, 1, new string[] { "Anomaly" }); }, "unsupported dlc");
        Throws<ArgumentException>(delegate { new EarlyToEndgameSwarmScalingContractModel(0, 150, 0, 0, 1, new string[] { "royalty" }); }, "case sensitive dlc");
        Throws<ArgumentException>(delegate { new EarlyToEndgameSwarmScalingContractModel(0, 150, 0, 0, 1, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        EarlyToEndgameSwarmScalingContractModel low = Make(0, 150, 0, 0, 1);
        Check(low.Colonists == 0 && low.BasePoints == 150 && low.Pressure == 0 && low.Resistance == 0 && low.Year == 1, "properties");
        Check(low.Multiplier == 0.425m, "minimum multiplier");
        Check(low.AdjustedPoints == 150, "minimum adjusted clamp");
        Check(low.EarlyCap == 300, "minimum mobilized cap");
        Check(low.FinalPoints == 150, "minimum final");
        Check(Make(6, 1000, 0, 0, 3).Multiplier == 0.425m, "six multiplier");
        Check(Make(12, 1000, 0, 0, 3).Multiplier == 0.6m, "mid multiplier");
        Check(Make(18, 1000, 0, 0, 3).Multiplier == 0.775m, "maximum multiplier");
        Check(Make(19, 1000, 0, 0, 3).Multiplier == 0.775m, "multiplier clamp");
        Check(Make(12, 1000, 10, 20, 3).AdjustedPoints == 780, "pressure and resistance scaling");
        Check(Make(7, 151, 0, 0, 3).AdjustedPoints == 150, "rounding and lower clamp");
        Check(Make(18, 10000, 100, 100, 3).AdjustedPoints == 9300, "maximum inputs scaled");
        Check(Make(6, 1000, 0, 0, 1).EarlyCap == 1200, "mobilized floor");
        Check(Make(6, 1000, 0, 25, 1).EarlyCap == 900, "resistance cap");
        Check(Make(1, 1000, 0, 99, 1).EarlyCap == 2, "cap truncation");
        Check(Make(1000000, 10000, 100, 0, 1).EarlyCap == 240000000L, "large cap");
        Check(Make(1, 1000, 0, 100, 1).FinalPoints == 0, "zero early cap");
        Check(Make(1, 1000, 0, 0, 1).FinalPoints == 300, "year one cap");
        Check(Make(1, 1000, 0, 0, 2).FinalPoints == 300, "year two cap");
        Check(Make(1, 1000, 0, 0, 3).FinalPoints == 425, "year three uncapped");
        Check(Make(1000000, 10000, 100, 100, int.MaxValue).FinalPoints == 9300, "maximum boundary values");
        string[] list = { "Royalty", "Odyssey", "Ideology", "Biotech" };
        EarlyToEndgameSwarmScalingContractModel m = new EarlyToEndgameSwarmScalingContractModel(12, 1000, 10, 20, 3, list);
        list[0] = "changed";
        Check(m.Dlcs.Count == 4, "dlc count");
        Check(m.Dlcs[0] == "Biotech" && m.Dlcs[1] == "Ideology" && m.Dlcs[2] == "Odyssey" && m.Dlcs[3] == "Royalty", "sorted defensive copy");
        Throws<NotSupportedException>(delegate { ((IList<string>)m.Dlcs).Add("Royalty"); }, "read only dlcs");
        string xml = "<SwarmScaling colonists=\"12\" basePoints=\"1000\" pressure=\"10\" resistance=\"20\" year=\"3\"><Dlc>Biotech</Dlc><Dlc>Ideology</Dlc><Dlc>Odyssey</Dlc><Dlc>Royalty</Dlc></SwarmScaling>";
        Check(m.ToXml() == xml, "canonical xml");
        Check(EarlyToEndgameSwarmScalingContractModel.FromXml(xml).ToXml() == xml, "xml round trip");
        Check(EarlyToEndgameSwarmScalingContractModel.FromXml("<?xml version=\"1.0\"?>\n" + xml).ToXml() == xml, "xml declaration");
        Check(m.Sha256Digest().Length == 64, "digest length");
        Check(m.Sha256Digest() == EarlyToEndgameSwarmScalingContractModel.FromXml(xml).Sha256Digest(), "digest stable");
        Check(m.Sha256Digest() != low.Sha256Digest(), "digest differs");
        Throws<ArgumentNullException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml(null); }, "null xml");
        Throws<XmlException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml("<!DOCTYPE SwarmScaling [<!ENTITY x 'Royalty'>]>" + xml); }, "dtd prohibited");
        Throws<XmlException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml("<broken>"); }, "malformed xml");
        Throws<FormatException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml(xml.Replace("SwarmScaling", "Other")); }, "wrong root");
        Throws<FormatException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml(xml.Replace("<SwarmScaling ", "<SwarmScaling xmlns=\"urn:x\" ")); }, "root namespace");
        Throws<FormatException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml(xml.Replace(" year=\"3\"", "")); }, "missing attribute");
        Throws<FormatException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml(xml.Replace(" year=\"3\"", " year=\"3\" extra=\"1\"")); }, "extra attribute");
        Throws<FormatException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml(xml.Replace("year=\"3\"", "year=\"abc\"")); }, "invalid integer");
        Throws<ArgumentOutOfRangeException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml(xml.Replace("year=\"3\"", "year=\"0\"")); }, "invalid range in xml");
        Throws<FormatException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml(xml.Replace("<Dlc>Biotech</Dlc>", "<Other>Biotech</Other>")); }, "unknown child");
        Throws<FormatException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml(xml.Replace("<Dlc>Biotech</Dlc>", "<Dlc a=\"1\">Biotech</Dlc>")); }, "dlc attribute");
        Throws<FormatException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml(xml.Replace("<Dlc>Biotech</Dlc>", "<Dlc />")); }, "empty dlc");
        Throws<FormatException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml(xml.Replace("<Dlc>Biotech</Dlc>", "<Dlc><![CDATA[Biotech]]></Dlc>")); }, "cdata dlc");
        Throws<FormatException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml(xml.Replace("<Dlc>Biotech</Dlc>", "<!--comment-->")); }, "root comment");
        Throws<FormatException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml("<!--comment-->" + xml); }, "document comment");
        Throws<ArgumentException>(delegate { EarlyToEndgameSwarmScalingContractModel.FromXml(xml.Replace("Biotech", "Royalty")); }, "duplicate xml dlc");
        Check(EarlyToEndgameSwarmScalingContractModel.FromXml(low.ToXml()).Dlcs.Count == 0, "empty dlc round trip");
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        if (failed != 0 || passed < 40) Environment.Exit(1);
    }
}
