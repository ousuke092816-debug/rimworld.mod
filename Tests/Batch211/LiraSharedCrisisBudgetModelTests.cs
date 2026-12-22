using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class LiraSharedCrisisBudgetModelTests
{
    private static int passed;
    private static int failed;
    private static readonly LiraCrisisPolicy Policy = new LiraCrisisPolicy(100, 50, 5, 3, 20);
    private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Reject<T>(Action action, string label) where T : Exception
    {
        try { action(); failed++; Console.WriteLine("FAIL: accepted " + label); }
        catch (T) { passed++; }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + label + " threw " + e.GetType().Name); }
    }
    private static LiraSharedCrisisSnapshot Create(int day, int last, LiraCrisisPolicy policy,
        LiraCrisisSettlement[] settlements, LiraCrisisNation[] nations, LiraActiveCrisis[] crises, string[] expansions)
    { return new LiraSharedCrisisSnapshot(day, last, policy, settlements, nations, crises, expansions); }
    private static LiraSharedCrisisSnapshot Base()
    {
        return Create(10, -1, Policy,
            new LiraCrisisSettlement[] { new LiraCrisisSettlement("home", 0, 0, 5), new LiraCrisisSettlement("other", 0, 0, 2) },
            new LiraCrisisNation[] { new LiraCrisisNation("Forge", 80), new LiraCrisisNation("Irontree", 100) },
            new LiraActiveCrisis[0], Packs);
    }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</Snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return "<Snapshot sha256=\"" + hash + "\">" + payload + "</Snapshot>";
    }
    private static void Mutation(string xml, string from, string to, string label)
    {
        Check(xml.IndexOf(from, StringComparison.Ordinal) >= 0, "mutation fixture " + label);
        string changed = Rehash(xml.Replace(from, to));
        Check(changed != xml, "mutation changed " + label);
        RejectXml(changed, label);
    }
    private static void RejectXml(string xml, string label)
    {
        try { LiraSharedCrisisXml.Deserialize(xml); failed++; Console.WriteLine("FAIL: accepted " + label); }
        catch (FormatException) { passed++; }
        catch (ArgumentException) { passed++; }
        catch (System.Xml.XmlException) { passed++; }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + label + " threw " + e.GetType().Name); }
    }
    private static void InputTests()
    {
        Check(new LiraCrisisPolicy(1, 1, 1, 0, 0).Budget == 1, "minimum policy");
        Check(new LiraCrisisPolicy(1000000000, 1000000000, 1000000, 1000000, 999999999).ProtectedLimit == 999999999, "maximum policy");
        int[][] badPolicies = { new int[] { 0, 1, 1, 0, 0 }, new int[] { 1000000001, 1, 1, 0, 0 }, new int[] { 10, 0, 1, 0, 0 }, new int[] { 10, 11, 1, 0, 0 }, new int[] { 10, 5, 0, 0, 0 }, new int[] { 10, 5, 1000001, 0, 0 }, new int[] { 10, 5, 1, -1, 0 }, new int[] { 10, 5, 1, 1000001, 0 }, new int[] { 10, 5, 1, 0, -1 }, new int[] { 10, 5, 1, 0, 5 } };
        foreach (int[] a in badPolicies) Reject<ArgumentOutOfRangeException>(delegate { new LiraCrisisPolicy(a[0], a[1], a[2], a[3], a[4]); }, "policy bounds");
        foreach (string name in Names) Check(new LiraCrisisNation(name, 0).Id == name, "nation " + name);
        Check(new LiraCrisisNation("Forge", 1000000000).MilitaryStrength == 1000000000, "nation maximum");
        Reject<ArgumentException>(delegate { new LiraCrisisNation("forge", 1); }, "nation spelling");
        Reject<ArgumentException>(delegate { new LiraCrisisNation("Unknown", 1); }, "unknown nation");
        Reject<ArgumentOutOfRangeException>(delegate { new LiraCrisisNation("Forge", -1); }, "negative forces");
        Reject<ArgumentOutOfRangeException>(delegate { new LiraCrisisNation("Forge", 1000000001); }, "excess forces");
        Check(new LiraCrisisSettlement(new string('a', 128), 0, Int32.MaxValue, 1000000).Residents == 1000000, "settlement upper bounds");
        Reject<ArgumentNullException>(delegate { new LiraCrisisSettlement(null, 0, 0, 1); }, "null id");
        foreach (string id in new string[] { "", new string('a', 129), "a b", "a/b", "Ano" + "maly", "xxANO" + "MALYxx" })
            Reject<ArgumentException>(delegate { new LiraCrisisSettlement(id, 0, 0, 1); }, "invalid id");
        Reject<ArgumentOutOfRangeException>(delegate { new LiraCrisisSettlement("x", -1, 0, 1); }, "founded day");
        Reject<ArgumentOutOfRangeException>(delegate { new LiraCrisisSettlement("x", 2, 1, 1); }, "recovery before founding");
        Reject<ArgumentOutOfRangeException>(delegate { new LiraCrisisSettlement("x", 0, 0, -1); }, "negative residents");
        Reject<ArgumentOutOfRangeException>(delegate { new LiraCrisisSettlement("x", 0, 0, 1000001); }, "excess residents");
        Check(new LiraActiveCrisis("x", "y", "Forge", 1000000000, Int32.MaxValue, true).Arrived, "crisis upper bounds");
        Reject<ArgumentOutOfRangeException>(delegate { new LiraActiveCrisis("x", "y", "Forge", 0, 0, false); }, "zero crisis");
        Reject<ArgumentOutOfRangeException>(delegate { new LiraActiveCrisis("x", "y", "Forge", 1000000001, 0, false); }, "crisis strength upper bound");
        Reject<ArgumentOutOfRangeException>(delegate { new LiraActiveCrisis("x", "y", "Forge", 1, -1, false); }, "negative start");
        LiraCrisisSettlement[] ss = { new LiraCrisisSettlement("home", 0, 0, 1) };
        LiraCrisisNation[] ns = { new LiraCrisisNation("Forge", 80) };
        LiraActiveCrisis[] cs = new LiraActiveCrisis[0];
        Reject<ArgumentOutOfRangeException>(delegate { Create(-1, -1, Policy, ss, ns, cs, Packs); }, "negative day");
        Reject<ArgumentOutOfRangeException>(delegate { Create(0, -2, Policy, ss, ns, cs, Packs); }, "last day below sentinel");
        Reject<ArgumentOutOfRangeException>(delegate { Create(0, 1, Policy, ss, ns, cs, Packs); }, "future last day");
        Reject<ArgumentNullException>(delegate { Create(0, -1, null, ss, ns, cs, Packs); }, "null policy");
        Reject<ArgumentNullException>(delegate { Create(0, -1, Policy, null, ns, cs, Packs); }, "null settlements");
        Reject<ArgumentNullException>(delegate { Create(0, -1, Policy, ss, null, cs, Packs); }, "null nations");
        Reject<ArgumentNullException>(delegate { Create(0, -1, Policy, ss, ns, null, Packs); }, "null crises");
        Reject<ArgumentNullException>(delegate { Create(0, -1, Policy, ss, ns, cs, null); }, "null packs");
        Reject<ArgumentException>(delegate { Create(0, -1, Policy, new LiraCrisisSettlement[] { null }, ns, cs, Packs); }, "null settlement entry");
        Reject<ArgumentException>(delegate { Create(0, -1, Policy, ss, new LiraCrisisNation[] { null }, cs, Packs); }, "null nation entry");
        Reject<ArgumentException>(delegate { Create(0, -1, Policy, ss, ns, new LiraActiveCrisis[] { null }, Packs); }, "null crisis entry");
        Reject<ArgumentException>(delegate { Create(0, -1, Policy, ss, ns, cs, new string[] { null }); }, "null pack entry");
        Reject<ArgumentException>(delegate { Create(0, -1, Policy, ss, ns, cs, new string[] { "" }); }, "empty pack");
        Reject<ArgumentException>(delegate { Create(0, -1, Policy, ss, ns, cs, new string[] { "Ano" + "maly" }); }, "unsupported pack");
        Reject<ArgumentException>(delegate { Create(0, -1, Policy, ss, ns, cs, new string[] { "Royalty", "Royalty" }); }, "duplicate pack");
        Reject<ArgumentException>(delegate { Create(0, -1, Policy, new LiraCrisisSettlement[] { ss[0], new LiraCrisisSettlement("HOME", 0, 0, 1) }, ns, cs, Packs); }, "duplicate settlement");
        Reject<ArgumentException>(delegate { Create(0, -1, Policy, ss, new LiraCrisisNation[] { ns[0], ns[0] }, cs, Packs); }, "duplicate nation");
        Reject<ArgumentException>(delegate { Create(0, -1, Policy, new LiraCrisisSettlement[] { new LiraCrisisSettlement("x", 1, 1, 1) }, ns, cs, Packs); }, "future settlement");
        Reject<ArgumentException>(delegate { Create(0, -1, Policy, ss, ns, new LiraActiveCrisis[] { new LiraActiveCrisis("x", "home", "Forge", 50, 0, false) }, Packs); }, "missing large history");
        Reject<ArgumentException>(delegate { Create(0, -1, Policy, ss, ns, new LiraActiveCrisis[] { new LiraActiveCrisis("x", "missing", "Forge", 1, 0, false) }, Packs); }, "unknown target reference");
        Reject<ArgumentException>(delegate { Create(0, -1, Policy, ss, ns, new LiraActiveCrisis[] { new LiraActiveCrisis("x", "home", "Forge", 1, 1, false) }, Packs); }, "future crisis reference");
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> packs = new List<string>();
            for (int i = 0; i < Packs.Length; i++) if ((mask & (1 << i)) != 0) packs.Add(Packs[i]);
            LiraSharedCrisisSnapshot s = Create(0, -1, Policy, ss, ns, cs, packs.ToArray());
            Check(s.Expansions.Count == packs.Count, "pack subset " + mask);
            string xml = LiraSharedCrisisXml.Serialize(s);
            Check(LiraSharedCrisisXml.Serialize(LiraSharedCrisisXml.Deserialize(xml)) == xml, "pack subset roundtrip " + mask);
        }
    }
    private static void TransitionTests()
    {
        LiraSharedCrisisSnapshot original = Base();
        LiraSharedCrisisSnapshot s = original.AddSettlement(new LiraCrisisSettlement("new", 10, 10, 3));
        Check(original.Settlements.Count == 2 && s.Settlements.Count == 3, "immutable add");
        Reject<ArgumentNullException>(delegate { original.AddSettlement(null); }, "null add");
        Reject<ArgumentException>(delegate { original.AddSettlement(new LiraCrisisSettlement("old", 9, 9, 1)); }, "new settlement timing");
        Reject<ArgumentException>(delegate { original.AddSettlement(new LiraCrisisSettlement("HOME", 10, 10, 1)); }, "duplicate add");
        Reject<InvalidOperationException>(delegate { s.StartCrisis("too", "new", "Forge", 21); }, "protected limit plus one");
        s = s.StartCrisis("small", "new", "Forge", 20);
        Check(s.UsedBudget == 20 && s.Crises[0].StartedDay == 10 && !s.Crises[0].Arrived, "protected limit inclusive");
        Reject<ArgumentException>(delegate { s.StartCrisis("otherid", "new", "Forge", 1); }, "duplicate target");
        Reject<ArgumentException>(delegate { s.StartCrisis("SMALL", "home", "Forge", 1); }, "duplicate crisis id");
        s = s.MarkArrived("small").UpdateSettlement("new", 0, false);
        Check(s.Crises.Count == 1 && s.Crises[0].Arrived && s.UsedBudget == 20, "evacuation retains arrived crisis");
        Reject<InvalidOperationException>(delegate { s.StartCrisis("x", "new", "Forge", 1); }, "empty settlement");
        s = s.ResolveCrisis("small").UpdateSettlement("new", 1, true);
        Check(s.UsedBudget == 0 && s.Settlements[1].RecoveryDay == 10, "resolution and recovery");
        Reject<ArgumentException>(delegate { s.MarkArrived("missing"); }, "missing arrival");
        Reject<ArgumentException>(delegate { s.ResolveCrisis("missing"); }, "missing resolution");
        Reject<ArgumentException>(delegate { s.UpdateSettlement("missing", 1, false); }, "missing update");
        Reject<ArgumentOutOfRangeException>(delegate { s.AdvanceTo(9); }, "backwards day");
        s = s.AdvanceTo(12);
        Reject<InvalidOperationException>(delegate { s.StartCrisis("protected", "new", "Forge", 21); }, "protection last day");
        s = s.AdvanceTo(13).StartCrisis("large", "new", "Forge", 50);
        Check(s.LastLargeDay == 13 && s.UsedBudget == 50, "protection expires and threshold inclusive");
        Reject<InvalidOperationException>(delegate { s.StartCrisis("cool", "home", "Irontree", 50); }, "global cooldown");
        Reject<ArgumentException>(delegate { s.StartCrisis("forces", "home", "Forge", 31); }, "nation commitment");
        s = s.StartCrisis("budget", "home", "Irontree", 49);
        Check(s.UsedBudget == 99, "shared budget below limit");
        s = s.ResolveCrisis("budget").ResolveCrisis("large").AdvanceTo(17);
        Reject<InvalidOperationException>(delegate { s.StartCrisis("cool", "home", "Irontree", 50); }, "cooldown last day");
        s = s.AdvanceTo(18).StartCrisis("cool", "home", "Irontree", 50);
        Check(s.LastLargeDay == 18, "cooldown expires");
        s = s.StartCrisis("exact", "other", "Irontree", 50 - 1);
        Check(s.UsedBudget == 99, "two nation commitments");
        Reject<ArgumentException>(delegate { s.StartCrisis("missing", "new", "Forge", 2); }, "shared budget exceeded");
        Reject<ArgumentException>(delegate { original.StartCrisis("missing", "home", "Unknown", 1); }, "unknown crisis nation");
        Reject<ArgumentException>(delegate { original.StartCrisis("missing", "absent", "Forge", 1); }, "unknown crisis target");
        Check(original.AdvanceTo(Int32.MaxValue).Day == Int32.MaxValue, "maximum day");
        LiraSharedCrisisSnapshot cap = Create(10, -1, Policy,
            new LiraCrisisSettlement[] { new LiraCrisisSettlement("a", 0, 0, 1), new LiraCrisisSettlement("b", 0, 0, 1), new LiraCrisisSettlement("c", 0, 0, 1) },
            new LiraCrisisNation[] { new LiraCrisisNation("Forge", 100), new LiraCrisisNation("Irontree", 100) }, new LiraActiveCrisis[0], new string[0]);
        cap = cap.StartCrisis("a", "a", "Forge", 49).StartCrisis("b", "b", "Forge", 49).StartCrisis("c", "c", "Irontree", 2);
        Check(cap.UsedBudget == 100, "budget exact maximum");
        Reject<ArgumentException>(delegate { cap.StartCrisis("d", "c", "Forge", 1); }, "occupied target at budget maximum");
    }
    private static void XmlTests()
    {
        LiraSharedCrisisSnapshot s = Base().StartCrisis("c1", "home", "Forge", 20).MarkArrived("c1");
        string xml = LiraSharedCrisisXml.Serialize(s);
        LiraSharedCrisisSnapshot restored = LiraSharedCrisisXml.Deserialize(xml);
        Check(LiraSharedCrisisXml.Serialize(restored) == xml, "complete canonical XML roundtrip");
        Check(restored.Day == 10 && restored.LastLargeDay == -1 && restored.UsedBudget == 20, "roundtrip state");
        Check(restored.Policy.Budget == 100 && restored.Policy.LargeThreshold == 50 && restored.Policy.LargeCooldownDays == 5 && restored.Policy.ProtectionDays == 3 && restored.Policy.ProtectedLimit == 20, "roundtrip policy");
        Check(restored.Crises[0].Id == "c1" && restored.Crises[0].SettlementId == "home" && restored.Crises[0].NationId == "Forge" && restored.Crises[0].Strength == 20 && restored.Crises[0].StartedDay == 10 && restored.Crises[0].Arrived, "roundtrip crisis fields");
        Reject<ArgumentNullException>(delegate { LiraSharedCrisisXml.Serialize(null); }, "null serialize");
        Reject<ArgumentNullException>(delegate { LiraSharedCrisisXml.Deserialize(null); }, "null XML");
        Reject<ArgumentException>(delegate { LiraSharedCrisisXml.Deserialize(""); }, "empty XML");
        Reject<ArgumentException>(delegate { LiraSharedCrisisXml.Deserialize(new string('x', 5000001)); }, "oversize XML");
        Reject<System.Xml.XmlException>(delegate { LiraSharedCrisisXml.Deserialize("<!DOCTYPE Snapshot [<!ENTITY x 'test'>]>" + xml); }, "DTD injection");
        Reject<FormatException>(delegate { LiraSharedCrisisXml.Deserialize(xml.Replace("strength=\"20\"", "strength=\"21\"")); }, "unrehashed tamper");
        Mutation(xml, "version=\"1\"", "version=\"2\"", "version");
        Mutation(xml, "day=\"10\"", "day=\"-1\"", "negative day");
        Mutation(xml, "lastLargeDay=\"-1\"", "lastLargeDay=\"11\"", "future history");
        Mutation(xml, "budget=\"100\"", "budget=\"0\"", "budget");
        Mutation(xml, "large=\"50\"", "large=\"101\"", "threshold");
        Mutation(xml, "cooldown=\"5\"", "cooldown=\"0\"", "cooldown");
        Mutation(xml, "protection=\"3\"", "protection=\"-1\"", "protection");
        Mutation(xml, "limit=\"20\"", "limit=\"50\"", "protection limit");
        Mutation(xml, "id=\"Royalty\"", "id=\"Ano" + "maly\"", "unsupported expansion");
        Mutation(xml, "id=\"Royalty\"", "id=\"Biotech\"", "duplicate expansion");
        Mutation(xml, "id=\"home\"", "id=\"\"", "empty settlement id");
        Mutation(xml, "residents=\"5\"", "residents=\"-1\"", "residents");
        Mutation(xml, "founded=\"0\"", "founded=\"11\"", "future foundation");
        Mutation(xml, "id=\"Forge\"", "id=\"Unknown\"", "unknown nation");
        Mutation(xml, "settlement=\"home\"", "settlement=\"missing\"", "missing settlement reference");
        Mutation(xml, "nation=\"Forge\"", "nation=\"missing\"", "missing nation reference");
        Mutation(xml, "strength=\"20\"", "strength=\"0\"", "crisis strength");
        Mutation(xml, "started=\"10\"", "started=\"11\"", "future crisis");
        Mutation(xml, "arrived=\"1\"", "arrived=\"2\"", "arrival flag");
        Mutation(xml, "<Crises>", "<Crises extra=\"1\">", "extra attribute");
        Mutation(xml, "<Crises>", "<Crises><Unexpected />", "extra element");
        Mutation(xml, "<Policy ", "<Policy extra=\"1\" ", "policy extra attribute");
        Mutation(xml, "<Expansions>", "<Expansions><Expansion id=\"Royalty\" />", "duplicate element");
        Mutation(xml, "<Nations>", "<Nations><Nation id=\"Forge\" strength=\"80\" />", "duplicate nation element");
        Mutation(xml, "<Crises>", "<Crises><Crisis id=\"c2\" settlement=\"home\" nation=\"Forge\" strength=\"1\" started=\"10\" arrived=\"0\" />", "duplicate crisis target");
        Mutation(xml, "<Policy ", "<PolicyX ", "renamed element");
        Mutation(xml, "arrived=\"1\"", "arrived=\"01\"", "noncanonical integer");
        string validChange = Rehash(xml.Replace("residents=\"5\"", "residents=\"6\""));
        Check(LiraSharedCrisisXml.Deserialize(validChange).Settlements[0].Residents == 6, "valid rehashed change accepted");
    }
    public static int Main()
    {
        try { InputTests(); TransitionTests(); XmlTests(); }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: unexpected " + e); }
        Console.WriteLine("Batch 211b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
