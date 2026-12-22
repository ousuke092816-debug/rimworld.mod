using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

internal static class SiegeRefugeeIntegrationModelTests
{
    private static int passed, failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); failed++; Console.WriteLine("FAIL: accepted " + name); }
        catch (T) { passed++; }
        catch (Exception ex) { failed++; Console.WriteLine("FAIL: " + name + ": " + ex.GetType().Name); }
    }
    private static void RejectXml(string xml, string name)
    {
        try { SiegeRefugeeXmlCodec.Deserialize(xml); failed++; Console.WriteLine("FAIL: accepted XML " + name); }
        catch (ArgumentException) { passed++; }
        catch (FormatException) { passed++; }
        catch (XmlException) { passed++; }
    }
    private static string Change(string source, string from, string to)
    {
        if (source.IndexOf(from, StringComparison.Ordinal) < 0) throw new InvalidOperationException("Missing mutation target: " + from);
        return source.Replace(from, to);
    }
    private static string Rehash(string xml)
    {
        int begin = xml.IndexOf("<state", StringComparison.Ordinal);
        int end = xml.LastIndexOf("</state>", StringComparison.Ordinal);
        if (begin < 0 || end < begin) throw new InvalidOperationException("Missing state");
        string state = xml.Substring(begin, end + "</state>".Length - begin);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(state));
        StringBuilder digest = new StringBuilder();
        foreach (byte b in hash) digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return "<refugees digest=\"" + digest + "\">" + state + "</refugees>";
    }
    private static void Mutation(string xml, string from, string to, string name)
    {
        RejectXml(Rehash(Change(xml, from, to)), name);
    }
    private static SiegeRefugeeCohort Cohort(string id, int count)
    {
        return new SiegeRefugeeCohort(id, "City", "Forge", count, count, 0, 0, 50);
    }
    public static int Main()
    {
        try { Run(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
    private static void Run()
    {
        string excluded = "Ano" + "maly";
        SiegeRefugeeSnapshot empty = new SiegeRefugeeSnapshot(10, 3, 2, new SiegeRefugeeCohort[0]);
        Check(empty.Arrived == 0 && empty.Temporary == 0 && empty.Settled == 0 && empty.Returned == 0, "empty totals");
        Check(empty.FoodDemand == 0 && empty.HousingDemand == 0 && empty.FoodShortage == 0 && empty.HousingShortage == 0, "empty needs");
        SiegeRefugeeSnapshot admitted = empty.Admit("b", "City B", "Forge", 4, 0).Admit("a", "City A", "Starmound", 3, 100);
        Check(empty.Cohorts.Count == 0 && admitted.Cohorts.Count == 2, "admission immutable");
        Check(admitted.Cohorts[0].Id == "a" && admitted.Cohorts[1].Id == "b", "ordinal ordering");
        Check(admitted.Arrived == 7 && admitted.Temporary == 7 && admitted.Residents == 7, "arrival accounting");
        Check(admitted.FoodDemand == 14 && admitted.HousingDemand == 7 && admitted.FoodShortage == 4 && admitted.HousingShortage == 4, "shortage accounting");
        SiegeRefugeeSnapshot settled = admitted.Choose("b", 2, 0, false);
        Check(settled.Temporary == 5 && settled.Settled == 2 && settled.Returned == 0 && settled.Residents == 7, "settlement only");
        SiegeRefugeeSnapshot returned = admitted.Choose("b", 0, 2, true);
        Check(returned.Temporary == 5 && returned.Settled == 0 && returned.Returned == 2 && returned.Residents == 5, "return only");
        SiegeRefugeeSnapshot mixed = admitted.Choose("b", 1, 2, true).AssessAdaptation("a", 30);
        Check(mixed.Arrived == 7 && mixed.Temporary == 4 && mixed.Settled == 1 && mixed.Returned == 2, "mixed choice conservation");
        Check(mixed.FoodDemand == 10 && mixed.FoodShortage == 0 && mixed.HousingShortage == 2, "post-return needs");
        Check(mixed.Cohorts[0].Adaptation == 30 && admitted.Cohorts[0].Adaptation == 100 && admitted.Cohorts[1].Temporary == 4, "independent snapshots");
        Check(mixed.Choose("b", 1, 0, false).Cohorts[1].Temporary == 0, "exact temporary depletion");
        Check(admitted.AssessAdaptation("a", 0).Cohorts[0].Adaptation == 0 && admitted.AssessAdaptation("b", 100).Cohorts[1].Adaptation == 100, "adaptation endpoints");
        Reject<NotSupportedException>(delegate { mixed.Cohorts.Add(Cohort("x", 1)); }, "read-only cohorts");
        List<SiegeRefugeeCohort> input = new List<SiegeRefugeeCohort>(); input.Add(Cohort("z", 1));
        SiegeRefugeeSnapshot copy = new SiegeRefugeeSnapshot(0, 0, 1, input); input.Clear();
        Check(copy.Cohorts.Count == 1, "input list copied");
        string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "Reduction Swarm", "Inheritance Sphere", "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string culture in cultures) Check(empty.Admit("id", "City", culture, 1, 50).Cohorts[0].Culture == culture, "culture " + culture);
        Check(new SiegeRefugeeCohort(new string('x', 128), "C", "F", 1, 0, 0, 1, 100).Id.Length == 128, "maximum text");
        SiegeRefugeeSnapshot max = new SiegeRefugeeSnapshot(0, 0, 1000000, new SiegeRefugeeCohort[] { Cohort("max", Int32.MaxValue) });
        Check(max.FoodDemand == 2147483647000000L && max.FoodShortage == max.FoodDemand && max.HousingShortage == Int32.MaxValue, "large arithmetic");
        Check(max.Choose("max", Int32.MaxValue, 0, false).Settled == Int32.MaxValue, "maximum settlement");
        Check(new SiegeRefugeeSnapshot(Int32.MaxValue, Int32.MaxValue, 1, new SiegeRefugeeCohort[] { Cohort("x", Int32.MaxValue) }).FoodShortage == 0, "exact capacity");
        List<SiegeRefugeeCohort> limit = new List<SiegeRefugeeCohort>();
        for (int i = 0; i < 10000; i++) limit.Add(Cohort("c" + i.ToString(CultureInfo.InvariantCulture), 1));
        Check(new SiegeRefugeeSnapshot(0, 0, 1, limit).Arrived == 10000, "maximum cohort count");
        limit.Add(Cohort("extra", 1));
        Reject<ArgumentException>(delegate { new SiegeRefugeeSnapshot(0, 0, 1, limit); }, "cohort count above maximum");
        List<SiegeRefugeeCohort> huge = new List<SiegeRefugeeCohort>();
        for (int i = 0; i < 4295; i++) huge.Add(Cohort("h" + i.ToString(CultureInfo.InvariantCulture), Int32.MaxValue));
        try
        {
            SiegeRefugeeSnapshot hugeState = new SiegeRefugeeSnapshot(0, 0, 1000000, huge);
            Check(hugeState.FoodDemand >= 0 && hugeState.FoodShortage > 0, "overflowing food demand must not become negative or hide a shortage");
        }
        catch (OverflowException) { passed++; }
        Reject<ArgumentNullException>(delegate { new SiegeRefugeeCohort(null, "C", "F", 1, 1, 0, 0, 0); }, "null id");
        Reject<ArgumentNullException>(delegate { new SiegeRefugeeCohort("x", null, "F", 1, 1, 0, 0, 0); }, "null city");
        Reject<ArgumentNullException>(delegate { new SiegeRefugeeCohort("x", "C", null, 1, 1, 0, 0, 0); }, "null culture");
        Reject<ArgumentException>(delegate { Cohort("", 1); }, "empty id");
        Reject<ArgumentException>(delegate { new SiegeRefugeeCohort("x", " ", "F", 1, 1, 0, 0, 0); }, "blank city");
        Reject<ArgumentException>(delegate { new SiegeRefugeeCohort("x", "C", " F", 1, 1, 0, 0, 0); }, "padded culture");
        Reject<ArgumentException>(delegate { Cohort(new string('x', 129), 1); }, "overlong id");
        Reject<XmlException>(delegate { Cohort("x\u0001", 1); }, "invalid XML character");
        Reject<ArgumentException>(delegate { Cohort(excluded.ToUpperInvariant(), 1); }, "excluded id");
        Reject<ArgumentException>(delegate { new SiegeRefugeeCohort("x", "a" + excluded, "F", 1, 1, 0, 0, 0); }, "excluded city");
        Reject<ArgumentException>(delegate { new SiegeRefugeeCohort("x", "C", excluded.ToLowerInvariant(), 1, 1, 0, 0, 0); }, "excluded culture");
        Reject<ArgumentException>(delegate { Cohort("x", 0); }, "zero population");
        Reject<ArgumentException>(delegate { new SiegeRefugeeCohort("x", "C", "F", 1, -1, 1, 1, 0); }, "negative temporary");
        Reject<ArgumentException>(delegate { new SiegeRefugeeCohort("x", "C", "F", 1, 1, -1, 1, 0); }, "negative settled");
        Reject<ArgumentException>(delegate { new SiegeRefugeeCohort("x", "C", "F", 1, 1, 1, -1, 0); }, "negative returned");
        Reject<ArgumentException>(delegate { new SiegeRefugeeCohort("x", "C", "F", 2, 0, 0, 1, 0); }, "population mismatch");
        Reject<ArgumentOutOfRangeException>(delegate { new SiegeRefugeeCohort("x", "C", "F", 1, 1, 0, 0, -1); }, "adaptation below zero");
        Reject<ArgumentOutOfRangeException>(delegate { new SiegeRefugeeCohort("x", "C", "F", 1, 1, 0, 0, 101); }, "adaptation above 100");
        Reject<ArgumentOutOfRangeException>(delegate { new SiegeRefugeeSnapshot(-1, 0, 1, new SiegeRefugeeCohort[0]); }, "negative food");
        Reject<ArgumentOutOfRangeException>(delegate { new SiegeRefugeeSnapshot(0, -1, 1, new SiegeRefugeeCohort[0]); }, "negative housing");
        Reject<ArgumentOutOfRangeException>(delegate { new SiegeRefugeeSnapshot(0, 0, 0, new SiegeRefugeeCohort[0]); }, "zero food per person");
        Reject<ArgumentOutOfRangeException>(delegate { new SiegeRefugeeSnapshot(0, 0, 1000001, new SiegeRefugeeCohort[0]); }, "food per person limit");
        Reject<ArgumentNullException>(delegate { new SiegeRefugeeSnapshot(0, 0, 1, null); }, "null collection");
        Reject<ArgumentException>(delegate { new SiegeRefugeeSnapshot(0, 0, 1, new SiegeRefugeeCohort[] { null }); }, "null cohort");
        Reject<ArgumentException>(delegate { new SiegeRefugeeSnapshot(0, 0, 1, new SiegeRefugeeCohort[] { Cohort("x", 1), Cohort("x", 1) }); }, "duplicate ids");
        Reject<ArgumentException>(delegate { admitted.Admit("a", "C", "F", 1, 0); }, "duplicate admission");
        Reject<ArgumentException>(delegate { admitted.Choose("missing", 1, 0, false); }, "unknown choice");
        Reject<ArgumentException>(delegate { admitted.AssessAdaptation("missing", 50); }, "unknown adaptation");
        Reject<ArgumentOutOfRangeException>(delegate { admitted.Choose("a", 0, 0, true); }, "empty choice");
        Reject<ArgumentOutOfRangeException>(delegate { admitted.Choose("a", -1, 1, true); }, "negative settlement");
        Reject<ArgumentOutOfRangeException>(delegate { admitted.Choose("a", 1, -1, true); }, "negative return");
        Reject<InvalidOperationException>(delegate { admitted.Choose("a", 0, 1, false); }, "forbidden return");
        Reject<InvalidOperationException>(delegate { admitted.Choose("a", 2, 2, true); }, "population overdraw");
        Reject<ArgumentOutOfRangeException>(delegate { admitted.AssessAdaptation("a", 101); }, "assessment bounds");
        string xml = SiegeRefugeeXmlCodec.Serialize(mixed);
        SiegeRefugeeSnapshot restored = SiegeRefugeeXmlCodec.Deserialize(xml);
        Check(SiegeRefugeeXmlCodec.Serialize(restored) == xml, "exact XML round trip");
        Check(SiegeRefugeeXmlCodec.Serialize(SiegeRefugeeXmlCodec.Deserialize(SiegeRefugeeXmlCodec.Serialize(empty))) == SiegeRefugeeXmlCodec.Serialize(empty), "empty round trip");
        Check(restored.FoodCapacity == mixed.FoodCapacity && restored.HousingCapacity == mixed.HousingCapacity && restored.FoodPerPerson == mixed.FoodPerPerson && restored.Cohorts.Count == mixed.Cohorts.Count, "round trip snapshot fields");
        for (int i = 0; i < mixed.Cohorts.Count; i++)
        {
            SiegeRefugeeCohort a = mixed.Cohorts[i], b = restored.Cohorts[i];
            Check(a.Id == b.Id && a.City == b.City && a.Culture == b.Culture && a.Arrived == b.Arrived && a.Temporary == b.Temporary && a.Settled == b.Settled && a.Returned == b.Returned && a.Adaptation == b.Adaptation, "round trip cohort " + i);
        }
        Check(SiegeRefugeeXmlCodec.Digest(mixed).Length == 64 && SiegeRefugeeXmlCodec.Digest(restored) == SiegeRefugeeXmlCodec.Digest(mixed), "digest round trip");
        Reject<ArgumentNullException>(delegate { SiegeRefugeeXmlCodec.Deserialize(null); }, "null XML");
        Reject<ArgumentException>(delegate { SiegeRefugeeXmlCodec.Deserialize(""); }, "empty XML");
        Reject<ArgumentNullException>(delegate { SiegeRefugeeXmlCodec.Serialize(null); }, "null state");
        RejectXml(Change(xml, "adaptation=\"30\"", "adaptation=\"31\""), "digest mismatch");
        Mutation(xml, "food=\"10\"", "food=\"-1\"", "negative food");
        Mutation(xml, "housing=\"3\"", "housing=\"03\"", "noncanonical housing");
        Mutation(xml, "foodPerPerson=\"2\"", "foodPerPerson=\"0\"", "zero food rate");
        Mutation(xml, "id=\"a\"", "id=\"b\"", "duplicate id");
        Mutation(xml, "id=\"a\"", "id=\"\"", "empty id");
        Mutation(xml, "culture=\"Starmound\"", "culture=\"" + excluded + "\"", "excluded culture");
        Mutation(xml, "arrived=\"3\"", "arrived=\"4\"", "population mismatch");
        Mutation(xml, "adaptation=\"30\"", "adaptation=\"101\"", "adaptation limit");
        Mutation(xml, "<state ", "<state extra=\"x\" ", "extra state attribute");
        Mutation(xml, "<cohort ", "<cohort extra=\"x\" ", "extra cohort attribute");
        Mutation(xml, "culture=\"Starmound\" ", "", "missing cohort attribute");
        Mutation(xml, "<cohort ", "<unknown ", "unknown element");
        Mutation(xml, "</state>", "<unexpected /></state>", "extra element");
        Mutation(xml, "</state>", "<!--unexpected--></state>", "comment inside state");
        RejectXml("<!DOCTYPE refugees [<!ENTITY x SYSTEM 'file:///unreadable'>]>" + xml, "external DTD");
        RejectXml("<!DOCTYPE refugees [<!ENTITY x 'value'>]>" + xml, "internal DTD");
        string validEdit = Rehash(Change(xml, "adaptation=\"30\"", "adaptation=\"31\""));
        Check(SiegeRefugeeXmlCodec.Deserialize(validEdit).Cohorts[0].Adaptation == 31, "unkeyed digest does not authenticate valid edits");
    }
}
