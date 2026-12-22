using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class InheritanceStarGrandGoalModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool value, string label)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Reject(Action action, string label)
    {
        try { action(); Check(false, label); }
        catch (ArgumentException) { Check(true, label); }
        catch (FormatException) { Check(true, label); }
        catch (System.Xml.XmlException) { Check(true, label); }
        catch (OverflowException) { Check(true, label); }
        catch (NotSupportedException) { Check(true, label); }
    }
    private static InheritanceStarNation[] Nations(int mask)
    {
        InheritanceStarNation[] values = new InheritanceStarNation[6];
        for (int i = 0; i < 6; i++) values[i] = new InheritanceStarNation(Names[i], (mask & (1 << i)) != 0);
        return values;
    }
    private static string[] Dlc(int mask)
    {
        List<string> values = new List<string>();
        for (int i = 3; i >= 0; i--) if ((mask & (1 << i)) != 0) values.Add(Dlcs[i]);
        return values.ToArray();
    }
    private static InheritanceStarGeneration[] History()
    {
        return new InheritanceStarGeneration[] {
            new InheritanceStarGeneration(1, 0, "Ada", "First & <home>"),
            new InheritanceStarGeneration(3, 0, "Bea", "Second\r\nline") };
    }
    private static InheritanceStarGrandGoalModel Make(int score, bool purified, int nations, int dlc)
    {
        return new InheritanceStarGrandGoalModel(score, purified, Nations(nations), History(), Dlc(dlc));
    }
    private static InheritanceStarGrandGoalModel Create(InheritanceStarNation[] nations, InheritanceStarGeneration[] history, string[] dlcs)
    {
        return new InheritanceStarGrandGoalModel(850, true, nations, history, dlcs);
    }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf(" sha256=\"", StringComparison.Ordinal);
        if (start < 0) throw new InvalidOperationException("Missing digest fixture");
        int end = xml.IndexOf('"', start + 9);
        if (end < 0) throw new InvalidOperationException("Malformed digest fixture");
        string unsigned = xml.Remove(start, end - start + 1);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(unsigned));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return unsigned.Insert(start, " sha256=\"" + hex.ToString() + "\"");
    }
    private static void Mutation(string xml, string from, string to, string label)
    {
        Check(xml.Contains(from), "fixture " + label);
        string mutated = Rehash(xml.Replace(from, to));
        Reject(delegate { InheritanceStarGrandGoalModel.FromXml(mutated); }, "rehashed " + label);
    }
    private static void Cases()
    {
        int[] scores = { 0, 849, 850, 1000 };
        for (int mask = 0; mask < 64; mask++)
            for (int p = 0; p < 2; p++)
                foreach (int score in scores)
                {
                    InheritanceStarGrandGoalModel model = Make(score, p == 1, mask, 0);
                    Check(model.AllNationsCooperate == (mask == 63), "cooperation mask");
                    Check(model.Achieved == (mask == 63 && p == 1 && score >= 850), "achievement truth table");
                }
        for (int mask = 0; mask < 16; mask++)
        {
            InheritanceStarGrandGoalModel model = Make(850, true, 63, mask);
            int index = 0;
            for (int i = 0; i < 4; i++)
                if ((mask & (1 << i)) != 0) { Check(model.Dlc[index] == Dlcs[i], "DLC ordering"); index++; }
            Check(model.Dlc.Count == index, "DLC count");
            string xml = model.ToXml();
            InheritanceStarGrandGoalModel copy = InheritanceStarGrandGoalModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest == model.Digest, "exact round trip");
            Check(copy.Prosperity == 850 && copy.ReductionSwarmPurified && copy.Achieved, "round trip state");
            Check(copy.Generations.Count == 2 && copy.Generations[0].Generation == 1 && copy.Generations[0].Day == 0 &&
                copy.Generations[0].Successor == "Ada" && copy.Generations[0].Account == "First & <home>" &&
                copy.Generations[1].Generation == 3 && copy.Generations[1].Day == 0 && copy.Generations[1].Successor == "Bea" &&
                copy.Generations[1].Account == "Second\r\nline", "round trip history fields");
            for (int i = 0; i < 6; i++) Check(copy.Nations[i].Name == Names[i] && copy.Nations[i].Cooperating, "round trip nations");
            Check(copy.GenerateChronicle() == model.GenerateChronicle() && copy.GenerateChronicle().Contains("Ada"), "chronicle");
        }
        InheritanceStarNation[] reversed = Nations(63); Array.Reverse(reversed);
        InheritanceStarGrandGoalModel canonical = Create(reversed, History(), Dlc(15));
        for (int i = 0; i < 6; i++) Check(canonical.Nations[i].Name == Names[i], "canonical nation order");
        Check(Create(Nations(0), new InheritanceStarGeneration[0], new string[0]).Generations.Count == 0, "empty history allowed");
        Check(new InheritanceStarGeneration(Int32.MaxValue, Int32.MaxValue, new string('x', 4096), "x").Generation == Int32.MaxValue, "maximum fields");
        InheritanceStarGeneration[] maximum = new InheritanceStarGeneration[10000];
        for (int i = 0; i < maximum.Length; i++) maximum[i] = new InheritanceStarGeneration(i + 1, 0, "s" + i, "a");
        Check(Create(Nations(63), maximum, new string[0]).Generations.Count == 10000, "history limit accepted");
        InheritanceStarGeneration[] excessive = new InheritanceStarGeneration[10001];
        Array.Copy(maximum, excessive, maximum.Length); excessive[10000] = new InheritanceStarGeneration(10001, 0, "last", "a");
        Reject(delegate { Create(Nations(63), excessive, new string[0]); }, "history limit exceeded");
        Reject(delegate { Make(-1, true, 63, 0); }, "negative prosperity");
        Reject(delegate { Make(1001, true, 63, 0); }, "excess prosperity");
        Reject(delegate { new InheritanceStarNation(null, true); }, "null nation name");
        Reject(delegate { new InheritanceStarNation("", true); }, "empty nation name");
        Reject(delegate { new InheritanceStarNation("starmound", true); }, "nation case");
        Reject(delegate { new InheritanceStarNation("Anomaly", true); }, "excluded nation");
        Reject(delegate { new InheritanceStarGeneration(0, 0, "a", "b"); }, "zero generation");
        Reject(delegate { new InheritanceStarGeneration(1, -1, "a", "b"); }, "negative day");
        string[] invalid = { null, "", " ", " x", "x ", new string('x', 4097), "x\u0001", "aNoMaLy" };
        foreach (string value in invalid)
        {
            string v = value;
            Reject(delegate { new InheritanceStarGeneration(1, 0, v, "b"); }, "invalid successor");
            Reject(delegate { new InheritanceStarGeneration(1, 0, "a", v); }, "invalid account");
            Reject(delegate { Create(Nations(63), History(), new string[] { v }); }, "invalid DLC");
        }
        Reject(delegate { Create(null, History(), new string[0]); }, "null nations");
        Reject(delegate { Create(Nations(63), null, new string[0]); }, "null history");
        Reject(delegate { Create(Nations(63), History(), null); }, "null DLC list");
        Reject(delegate { Create(new InheritanceStarNation[0], History(), new string[0]); }, "missing nations");
        InheritanceStarNation[] duplicate = Nations(63); duplicate[5] = duplicate[0];
        Reject(delegate { Create(duplicate, History(), new string[0]); }, "duplicate nation");
        InheritanceStarNation[] missing = Nations(63); missing[2] = null;
        Reject(delegate { Create(missing, History(), new string[0]); }, "null nation entry");
        Reject(delegate { Create(Nations(63), new InheritanceStarGeneration[] { null }, new string[0]); }, "null history entry");
        Reject(delegate { Create(Nations(63), History(), new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { Create(Nations(63), History(), new string[] { "royalty" }); }, "DLC case");
        Reject(delegate { Create(Nations(63), new InheritanceStarGeneration[] { new InheritanceStarGeneration(2, 1, "a", "x"), new InheritanceStarGeneration(2, 1, "b", "x") }, new string[0]); }, "duplicate generation");
        Reject(delegate { Create(Nations(63), new InheritanceStarGeneration[] { new InheritanceStarGeneration(2, 1, "a", "x"), new InheritanceStarGeneration(1, 1, "b", "x") }, new string[0]); }, "decreasing generation");
        Reject(delegate { Create(Nations(63), new InheritanceStarGeneration[] { new InheritanceStarGeneration(1, 2, "a", "x"), new InheritanceStarGeneration(2, 1, "b", "x") }, new string[0]); }, "decreasing day");
        Reject(delegate { Create(Nations(63), new InheritanceStarGeneration[] { new InheritanceStarGeneration(1, 0, "a", "x"), new InheritanceStarGeneration(2, 0, "A", "x") }, new string[0]); }, "duplicate successor case");
        Reject(delegate { canonical.Nations[0] = new InheritanceStarNation("Forge", true); }, "read only nations");
        Reject(delegate { canonical.Generations.Clear(); }, "read only history");
        Reject(delegate { canonical.Dlc.Clear(); }, "read only DLC");
        string xmlFixture = canonical.ToXml();
        Check(Rehash(xmlFixture) == xmlFixture, "independent digest oracle");
        Mutation(xmlFixture, "version=\"1\"", "version=\"2\"", "version");
        Mutation(xmlFixture, "prosperity=\"850\"", "prosperity=\"1001\"", "score range");
        Mutation(xmlFixture, "purified=\"true\"", "purified=\"maybe\"", "boolean");
        Mutation(xmlFixture, "<dlc>", "<dlc extra=\"x\">", "unknown section attribute");
        Mutation(xmlFixture, "<nations>", "<nations extra=\"x\">", "nation section attribute");
        Mutation(xmlFixture, "<generations>", "<generations extra=\"x\">", "history section attribute");
        Mutation(xmlFixture, "name=\"Royalty\"", "name=\"Anomaly\"", "excluded DLC");
        Mutation(xmlFixture, "<item name=\"Royalty\" />", "<item name=\"Royalty\" /><item name=\"Royalty\" />", "duplicate DLC element");
        Mutation(xmlFixture, "<item name=\"Royalty\" />", "<unknown name=\"Royalty\" />", "unknown DLC element");
        Mutation(xmlFixture, "name=\"Starmound\"", "name=\"Forge\"", "duplicate nation");
        Mutation(xmlFixture, "cooperating=\"true\"", "cooperating=\"1\"", "noncanonical boolean");
        Mutation(xmlFixture, "number=\"3\"", "number=\"1\"", "duplicate generation");
        Mutation(xmlFixture, "day=\"0\"", "day=\"-1\"", "negative day");
        Mutation(xmlFixture, "successor=\"Bea\"", "successor=\"ada\"", "duplicate successor");
        Mutation(xmlFixture, "successor=\"Ada\"", "successor=\"\"", "empty successor");
        Mutation(xmlFixture, "First &amp; &lt;home&gt;", "", "empty account");
        Mutation(xmlFixture, "</generations>", "<unexpected /></generations>", "unknown history element");
        Mutation(xmlFixture, "<inheritanceStar ", "<inheritanceStar extra=\"x\" ", "unknown root attribute");
        Reject(delegate { InheritanceStarGrandGoalModel.FromXml(null); }, "null XML");
        Reject(delegate { InheritanceStarGrandGoalModel.FromXml(""); }, "empty XML");
        Reject(delegate { InheritanceStarGrandGoalModel.FromXml(xmlFixture.Replace("850", "851")); }, "digest mismatch");
        Reject(delegate { InheritanceStarGrandGoalModel.FromXml("<!DOCTYPE inheritanceStar [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + xmlFixture); }, "DTD injection");
        string validEdit = Rehash(xmlFixture.Replace("prosperity=\"850\"", "prosperity=\"851\""));
        Check(InheritanceStarGrandGoalModel.FromXml(validEdit).Prosperity == 851, "valid rehashed change accepted");
    }
    public static int Main()
    {
        try { Cases(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine(passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
