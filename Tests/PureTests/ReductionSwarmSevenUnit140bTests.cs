using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class ReductionSwarmSevenUnit140bTests
{
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }

    private static void Reject<T>(Action action, string label) where T : Exception
    {
        try { action(); Check(false, label + " accepted"); }
        catch (T) { Check(true, label); }
        catch (Exception ex) { Check(false, label + " wrong exception " + ex.GetType().Name); }
    }

    private static SevenUnitSpec Spec(SevenUnitKind kind, string name, string role, string art, int k, int h, int t)
    { return new SevenUnitSpec(kind, name, role, art, k, h, t); }

    private static List<SevenUnitEntry> Entries()
    { return new List<SevenUnitEntry>(ReductionSwarmSevenUnitModel.CreateDefault(SevenUnitThreat.Low).Entries); }

    private static string Sign(string body)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(body));
            StringBuilder hash = new StringBuilder();
            foreach (byte b in bytes) hash.Append(b.ToString("x2"));
            return "<snapshot sha256=\"" + hash.ToString() + "\">" + body + "</snapshot>";
        }
    }

    private static void TestDefaults()
    {
        int[,] counts = { { 3, 2, 0, 0, 0, 1, 0 }, { 5, 4, 1, 2, 0, 1, 0 },
            { 8, 6, 2, 4, 2, 2, 1 }, { 12, 10, 4, 6, 4, 3, 1 } };
        int[,] resistance = { { 10, 5, 60 }, { 20, 10, 70 }, { 50, 20, 60 },
            { 20, 15, 60 }, { 60, 30, 70 }, { 15, 10, 70 }, { 70, 40, 80 } };
        string[] names = { "滑走体", "摂取体", "膜盾体", "圧射体", "凝殻体", "運搬体", "大還元床" };
        string[] roles = { "偵察・側面機動", "近接攻撃・回収", "前衛の防護", "遠距離制圧", "耐久前衛・障害排除", "資源運搬・後方支援", "固定拠点・群れの支援" };
        string[] art = { "Glider", "Ingester", "MembraneShield", "PressureShooter", "CoagulatedShell", "Carrier", "GreatReductionBed" };
        for (int threat = 0; threat < 4; threat++)
        {
            ReductionSwarmSevenUnitModel model = ReductionSwarmSevenUnitModel.CreateDefault((SevenUnitThreat)threat);
            Check((int)model.Threat == threat, "threat " + threat);
            Check(model.Entries.Count == 7, "entry count " + threat);
            for (int i = 0; i < 7; i++)
            {
                SevenUnitEntry e = model.Entries[i];
                Check((int)e.Spec.Kind == i, "kind " + i);
                Check(e.Count == counts[threat, i], "count " + threat + "/" + i);
                Check(e.Spec.JapaneseName == names[i], "name " + i);
                Check(e.Spec.TacticalRole == roles[i], "role " + i);
                Check(e.Spec.ArtKey == "ReductionSwarm/" + art[i], "art " + i);
                Check(e.Spec.KineticResistance == resistance[i, 0], "kinetic " + i);
                Check(e.Spec.HeatResistance == resistance[i, 1], "heat " + i);
                Check(e.Spec.ToxicResistance == resistance[i, 2], "toxic " + i);
            }
            string xml = ReductionSwarmSevenUnitXmlCodec.Serialize(model);
            ReductionSwarmSevenUnitModel restored = ReductionSwarmSevenUnitXmlCodec.Deserialize(xml);
            Check(xml == ReductionSwarmSevenUnitXmlCodec.Serialize(restored), "exact XML " + threat);
            Check((int)restored.Threat == threat, "restored threat " + threat);
            for (int i = 0; i < 7; i++)
            {
                SevenUnitEntry a = model.Entries[i]; SevenUnitEntry b = restored.Entries[i];
                Check(a.Count == b.Count && a.Spec.Kind == b.Spec.Kind && a.Spec.JapaneseName == b.Spec.JapaneseName &&
                    a.Spec.TacticalRole == b.Spec.TacticalRole && a.Spec.ArtKey == b.Spec.ArtKey &&
                    a.Spec.KineticResistance == b.Spec.KineticResistance && a.Spec.HeatResistance == b.Spec.HeatResistance &&
                    a.Spec.ToxicResistance == b.Spec.ToxicResistance, "restored fields " + threat + "/" + i);
            }
        }
    }

    private static void TestValidation()
    {
        SevenUnitSpec boundary = Spec(SevenUnitKind.Glider, new string('x', 256), "role", "art", 0, 100, 0);
        Check(boundary.JapaneseName.Length == 256 && boundary.KineticResistance == 0 && boundary.HeatResistance == 100, "text and percentage boundaries");
        Check(new SevenUnitEntry(boundary, 0).Count == 0, "minimum count");
        Check(new SevenUnitEntry(boundary, 10000).Count == 10000, "maximum count");
        Reject<ArgumentOutOfRangeException>(delegate { Spec((SevenUnitKind)(-1), "n", "r", "a", 0, 0, 0); }, "negative kind");
        Reject<ArgumentOutOfRangeException>(delegate { Spec((SevenUnitKind)7, "n", "r", "a", 0, 0, 0); }, "large kind");
        Reject<ArgumentOutOfRangeException>(delegate { ReductionSwarmSevenUnitModel.CreateDefault((SevenUnitThreat)4); }, "invalid default threat");
        Reject<ArgumentOutOfRangeException>(delegate { new ReductionSwarmSevenUnitModel((SevenUnitThreat)(-1), Entries()); }, "invalid model threat");
        Reject<ArgumentNullException>(delegate { Spec(SevenUnitKind.Glider, null, "r", "a", 0, 0, 0); }, "null name");
        Reject<ArgumentNullException>(delegate { Spec(SevenUnitKind.Glider, "n", null, "a", 0, 0, 0); }, "null role");
        Reject<ArgumentNullException>(delegate { Spec(SevenUnitKind.Glider, "n", "r", null, 0, 0, 0); }, "null art");
        Reject<ArgumentException>(delegate { Spec(SevenUnitKind.Glider, "", "r", "a", 0, 0, 0); }, "empty name");
        Reject<ArgumentException>(delegate { Spec(SevenUnitKind.Glider, "n", "", "a", 0, 0, 0); }, "empty role");
        Reject<ArgumentException>(delegate { Spec(SevenUnitKind.Glider, "n", "r", "", 0, 0, 0); }, "empty art");
        Reject<ArgumentException>(delegate { Spec(SevenUnitKind.Glider, " n", "r", "a", 0, 0, 0); }, "leading whitespace");
        Reject<ArgumentException>(delegate { Spec(SevenUnitKind.Glider, "n", "r ", "a", 0, 0, 0); }, "trailing whitespace");
        Reject<ArgumentException>(delegate { Spec(SevenUnitKind.Glider, new string('x', 257), "r", "a", 0, 0, 0); }, "long text");
        Reject<ArgumentException>(delegate { Spec(SevenUnitKind.Glider, "n\u0001", "r", "a", 0, 0, 0); }, "invalid XML character");
        string excluded = "Ano" + "maly";
        Reject<ArgumentException>(delegate { Spec(SevenUnitKind.Glider, excluded.ToLowerInvariant(), "r", "a", 0, 0, 0); }, "excluded name");
        Reject<ArgumentException>(delegate { Spec(SevenUnitKind.Glider, "n", "prefix" + excluded, "a", 0, 0, 0); }, "excluded role");
        Reject<ArgumentException>(delegate { Spec(SevenUnitKind.Glider, "n", "r", excluded.ToUpperInvariant(), 0, 0, 0); }, "excluded art");
        Reject<ArgumentOutOfRangeException>(delegate { Spec(SevenUnitKind.Glider, "n", "r", "a", -1, 0, 0); }, "kinetic low");
        Reject<ArgumentOutOfRangeException>(delegate { Spec(SevenUnitKind.Glider, "n", "r", "a", 101, 0, 0); }, "kinetic high");
        Reject<ArgumentOutOfRangeException>(delegate { Spec(SevenUnitKind.Glider, "n", "r", "a", 0, -1, 0); }, "heat low");
        Reject<ArgumentOutOfRangeException>(delegate { Spec(SevenUnitKind.Glider, "n", "r", "a", 0, 101, 0); }, "heat high");
        Reject<ArgumentOutOfRangeException>(delegate { Spec(SevenUnitKind.Glider, "n", "r", "a", 0, 0, -1); }, "toxic low");
        Reject<ArgumentOutOfRangeException>(delegate { Spec(SevenUnitKind.Glider, "n", "r", "a", 0, 0, 101); }, "toxic high");
        Reject<ArgumentNullException>(delegate { new SevenUnitEntry(null, 1); }, "null spec");
        Reject<ArgumentOutOfRangeException>(delegate { new SevenUnitEntry(boundary, -1); }, "count low");
        Reject<ArgumentOutOfRangeException>(delegate { new SevenUnitEntry(boundary, 10001); }, "count high");
        Reject<ArgumentNullException>(delegate { new ReductionSwarmSevenUnitModel(SevenUnitThreat.Low, null); }, "null entries");
        Reject<ArgumentException>(delegate { new ReductionSwarmSevenUnitModel(SevenUnitThreat.Low, new SevenUnitEntry[0]); }, "empty entries");
        List<SevenUnitEntry> entries = Entries(); entries[0] = null;
        Reject<ArgumentException>(delegate { new ReductionSwarmSevenUnitModel(SevenUnitThreat.Low, entries); }, "null entry");
        entries = Entries(); entries.Add(entries[0]);
        Reject<ArgumentException>(delegate { new ReductionSwarmSevenUnitModel(SevenUnitThreat.Low, entries); }, "duplicate kind");
        entries = Entries(); entries.RemoveAt(6);
        Reject<ArgumentException>(delegate { new ReductionSwarmSevenUnitModel(SevenUnitThreat.Low, entries); }, "missing kind");
        entries = Entries(); entries[1] = new SevenUnitEntry(Spec(SevenUnitKind.Ingester, "n", "r", entries[0].Spec.ArtKey.ToUpperInvariant(), 0, 0, 0), 1);
        Reject<ArgumentException>(delegate { new ReductionSwarmSevenUnitModel(SevenUnitThreat.Low, entries); }, "duplicate art case insensitive");
        entries = Entries(); entries.Reverse();
        ReductionSwarmSevenUnitModel ordered = new ReductionSwarmSevenUnitModel(SevenUnitThreat.Low, entries);
        Check((int)ordered.Entries[0].Spec.Kind == 0 && (int)ordered.Entries[6].Spec.Kind == 6, "canonical order");
        entries.Clear(); Check(ordered.Entries.Count == 7, "input collection copied");
        Reject<NotSupportedException>(delegate { ((IList<SevenUnitEntry>)ordered.Entries).Add(new SevenUnitEntry(boundary, 1)); }, "entries read only");
    }

    private static void TestXml()
    {
        Reject<ArgumentNullException>(delegate { ReductionSwarmSevenUnitXmlCodec.Serialize(null); }, "serialize null");
        Reject<ArgumentNullException>(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize(null); }, "deserialize null");
        Reject<System.Xml.XmlException>(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize(""); }, "empty XML");
        Reject<FormatException>(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize(new string('x', 100001)); }, "oversize XML");
        string xml = ReductionSwarmSevenUnitXmlCodec.Serialize(ReductionSwarmSevenUnitModel.CreateDefault(SevenUnitThreat.Low));
        string body = xml.Substring(xml.IndexOf("<swarm", StringComparison.Ordinal));
        body = body.Substring(0, body.Length - "</snapshot>".Length);
        Reject<FormatException>(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize(xml.Replace("count=\"3\"", "count=\"4\"")); }, "changed count");
        Reject<FormatException>(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize(xml.Replace("sha256=\"", "sha256=\"0")); }, "changed hash");
        Reject<FormatException>(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize(xml.Replace("<swarm", "<swarm extra=\"x\"")); }, "extra attribute");
        Reject<FormatException>(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize(xml + " "); }, "noncanonical whitespace");
        Reject<FormatException>(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize(Sign(body.Replace("version=\"1\"", "version=\"2\""))); }, "signed wrong version");
        Reject<ArgumentOutOfRangeException>(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize(Sign(body.Replace("threat=\"0\"", "threat=\"9\""))); }, "signed invalid threat");
        Reject<ArgumentOutOfRangeException>(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize(Sign(body.Replace("count=\"3\"", "count=\"10001\""))); }, "signed invalid count");
        Reject<ArgumentException>(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize(Sign(body.Replace("kind=\"1\"", "kind=\"0\""))); }, "signed duplicate kind");
        Reject<FormatException>(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize(Sign(body.Replace("count=\"3\"", "count=\"03\""))); }, "signed noncanonical integer");
        Reject<System.Xml.XmlException>(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize("<!DOCTYPE snapshot [<!ENTITY x 'bad'>]>" + xml); }, "internal DTD");
        Reject<System.Xml.XmlException>(delegate { ReductionSwarmSevenUnitXmlCodec.Deserialize("<!DOCTYPE snapshot SYSTEM 'file:///missing'>" + xml); }, "external DTD");
        List<SevenUnitEntry> entries = Entries();
        entries[0] = new SevenUnitEntry(Spec(SevenUnitKind.Glider, "a<&\"b", "r\nline", "art", 0, 100, 50), 10000);
        string escaped = ReductionSwarmSevenUnitXmlCodec.Serialize(new ReductionSwarmSevenUnitModel(SevenUnitThreat.Extreme, entries));
        ReductionSwarmSevenUnitModel decoded = ReductionSwarmSevenUnitXmlCodec.Deserialize(escaped);
        Check(escaped == ReductionSwarmSevenUnitXmlCodec.Serialize(decoded), "escaped XML exact roundtrip");
        Check(decoded.Entries[0].Spec.JapaneseName == "a<&\"b" && decoded.Entries[0].Spec.TacticalRole == "r\nline" && decoded.Entries[0].Count == 10000, "escaped XML fields");
    }

    public static int Main()
    {
        try { TestDefaults(); TestValidation(); TestXml(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
