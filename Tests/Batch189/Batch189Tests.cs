using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class Batch189Tests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string Excluded = new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' });

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }

    private static void Reject(Action action, string label)
    {
        try { action(); failed++; Console.WriteLine("FAIL: accepted " + label); }
        catch (ArgumentException) { passed++; }
        catch (FormatException) { passed++; }
        catch (System.Xml.XmlException) { passed++; }
    }

    private static DiplomaticMemory Entry(string id, string observer, string actor, DiplomaticMemoryKind kind, int day, int magnitude)
    {
        return new DiplomaticMemory(id, observer, actor, kind, day, magnitude);
    }

    private static SixNationDiplomaticMemoryModel Model(int day, params DiplomaticMemory[] entries)
    {
        return new SixNationDiplomaticMemoryModel(day, entries);
    }

    private static bool Near(double actual, double expected)
    {
        return Math.Abs(actual - expected) < 0.00000001;
    }

    // Hash the mutated payload itself, independently of the model's digest implementation.
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return "<snapshot digest=\"" + hex.ToString() + "\">" + payload + "</snapshot>";
    }

    private static void RejectMutation(string xml, string before, string after, string label)
    {
        Check(xml.Contains(before), "mutation anchor " + label);
        string changed = Rehash(xml.Replace(before, after));
        Check(changed != xml, "mutation changed " + label);
        Reject(delegate { SixNationDiplomaticMemoryModel.FromXml(changed); }, label + " with recalculated digest");
    }

    private static void NormalAndBoundaries()
    {
        DiplomaticMemoryKind[] kinds = { DiplomaticMemoryKind.Aid, DiplomaticMemoryKind.TreatyHonored, DiplomaticMemoryKind.TreatyBroken, DiplomaticMemoryKind.SiegeRelief, DiplomaticMemoryKind.Trade };
        double[] weights = { 0.20, 0.25, -0.50, 0.40, 0.10 };
        for (int k = 0; k < kinds.Length; k++)
        {
            SixNationDiplomaticMemoryModel model = Model(60, Entry("a", Nations[0], Nations[1], kinds[k], 60, 100));
            Check(Near(model.Trust(Nations[0], Nations[1], 60), 100 * weights[k]), "kind weight " + k);
            Check(Near(model.Trust(Nations[0], Nations[1], 120), 100 * weights[k] * 0.625), "half life " + k);
            Check(Near(model.Trust(Nations[0], Nations[1], 180), 100 * weights[k] * 0.4375), "two half lives " + k);
            Check(Near(model.Trust(Nations[0], Nations[1], Int32.MaxValue), 25 * weights[k]), "long term " + k);
            Check(Near(model.Trust(Nations[1], Nations[0], 60), 0), "direction " + k);
            Check(SixNationDiplomaticMemoryModel.FromXml(model.ToXml()).ToXml() == model.ToXml(), "kind xml round trip " + k);
        }
        for (int a = 0; a < Nations.Length; a++)
            for (int b = 0; b < Nations.Length; b++)
                if (a != b)
                {
                    SixNationDiplomaticMemoryModel pair = Model(0, Entry("pair", Nations[a], Nations[b], DiplomaticMemoryKind.Aid, 0, 1));
                    Check(Near(pair.Trust(Nations[a], Nations[b], 0), 0.2), "nation pair " + a + "/" + b);
                }
        Check(Near(Model(0).Trust(Nations[0], Nations[1], 0), 0), "empty baseline");
        Check(Near(Model(0, Entry("a", Nations[0], Nations[1], DiplomaticMemoryKind.Aid, 0, 100), Entry("b", Nations[0], Nations[1], DiplomaticMemoryKind.Trade, 0, 100)).Trust(Nations[0], Nations[1], 0), 30), "sum");
        Check(Near(Model(0, Entry("a", Nations[0], Nations[1], DiplomaticMemoryKind.SiegeRelief, 0, 100), Entry("b", Nations[0], Nations[1], DiplomaticMemoryKind.SiegeRelief, 0, 100), Entry("c", Nations[0], Nations[1], DiplomaticMemoryKind.SiegeRelief, 0, 100)).Trust(Nations[0], Nations[1], 0), 100), "upper clamp");
        Check(Near(Model(0, Entry("a", Nations[0], Nations[1], DiplomaticMemoryKind.TreatyBroken, 0, 100), Entry("b", Nations[0], Nations[1], DiplomaticMemoryKind.TreatyBroken, 0, 100), Entry("c", Nations[0], Nations[1], DiplomaticMemoryKind.TreatyBroken, 0, 100)).Trust(Nations[0], Nations[1], 0), -100), "lower clamp");
        Check(Entry(new string('x', 80), Nations[0], Nations[1], DiplomaticMemoryKind.Trade, Int32.MaxValue, 100).Id.Length == 80, "id maximum and integer maximum");
        List<DiplomaticMemory> many = new List<DiplomaticMemory>();
        for (int i = 0; i < 10000; i++) many.Add(Entry("m" + i.ToString(CultureInfo.InvariantCulture), Nations[0], Nations[1], DiplomaticMemoryKind.Aid, 0, 1));
        Check(new SixNationDiplomaticMemoryModel(0, many).Memories.Count == 10000, "maximum memories");
        many.Add(Entry("overflow", Nations[0], Nations[1], DiplomaticMemoryKind.Aid, 0, 1));
        Reject(delegate { new SixNationDiplomaticMemoryModel(0, many); }, "too many memories");
    }

    private static void InvalidInputs()
    {
        Reject(delegate { Entry(null, Nations[0], Nations[1], DiplomaticMemoryKind.Aid, 0, 1); }, "null id");
        Reject(delegate { Entry("", Nations[0], Nations[1], DiplomaticMemoryKind.Aid, 0, 1); }, "empty id");
        Reject(delegate { Entry(new string('x', 81), Nations[0], Nations[1], DiplomaticMemoryKind.Aid, 0, 1); }, "long id");
        Reject(delegate { Entry("bad id", Nations[0], Nations[1], DiplomaticMemoryKind.Aid, 0, 1); }, "invalid id character");
        Reject(delegate { Entry("x" + Excluded.ToLowerInvariant() + "x", Nations[0], Nations[1], DiplomaticMemoryKind.Aid, 0, 1); }, "excluded id");
        Reject(delegate { Entry("a", null, Nations[1], DiplomaticMemoryKind.Aid, 0, 1); }, "null observer");
        Reject(delegate { Entry("a", Nations[0], null, DiplomaticMemoryKind.Aid, 0, 1); }, "null actor");
        Reject(delegate { Entry("a", "", Nations[1], DiplomaticMemoryKind.Aid, 0, 1); }, "empty nation");
        Reject(delegate { Entry("a", Excluded, Nations[1], DiplomaticMemoryKind.Aid, 0, 1); }, "excluded nation");
        Reject(delegate { Entry("a", Nations[0], Nations[0], DiplomaticMemoryKind.Aid, 0, 1); }, "same nation");
        Reject(delegate { Entry("a", Nations[0], Nations[1], (DiplomaticMemoryKind)(-1), 0, 1); }, "negative kind");
        Reject(delegate { Entry("a", Nations[0], Nations[1], (DiplomaticMemoryKind)5, 0, 1); }, "kind overflow");
        Reject(delegate { Entry("a", Nations[0], Nations[1], DiplomaticMemoryKind.Aid, -1, 1); }, "negative day");
        Reject(delegate { Entry("a", Nations[0], Nations[1], DiplomaticMemoryKind.Aid, 0, 0); }, "zero magnitude");
        Reject(delegate { Entry("a", Nations[0], Nations[1], DiplomaticMemoryKind.Aid, 0, 101); }, "large magnitude");
        Reject(delegate { new SixNationDiplomaticMemoryModel(-1, new DiplomaticMemory[0]); }, "negative current day");
        Reject(delegate { new SixNationDiplomaticMemoryModel(0, null); }, "null collection");
        Reject(delegate { Model(0, new DiplomaticMemory[] { null }); }, "null item");
        Reject(delegate { Model(0, Entry("x", Nations[0], Nations[1], DiplomaticMemoryKind.Aid, 1, 1)); }, "future entry");
        DiplomaticMemory item = Entry("same", Nations[0], Nations[1], DiplomaticMemoryKind.Aid, 0, 1);
        Reject(delegate { Model(0, item, item); }, "duplicate id");
        SixNationDiplomaticMemoryModel model = Model(1, item);
        Reject(delegate { model.Trust(Nations[0], Nations[1], 0); }, "query before snapshot");
        Reject(delegate { model.Trust(Nations[0], Nations[0], 1); }, "self trust");
        Reject(delegate { model.Trust(null, Nations[1], 1); }, "null query");
        Reject(delegate { model.Trust(Nations[0], Excluded, 1); }, "excluded query");
        Reject(delegate { SixNationDiplomaticMemoryModel.FromXml(null); }, "null xml");
        Reject(delegate { SixNationDiplomaticMemoryModel.FromXml(""); }, "empty xml");
        Reject(delegate { SixNationDiplomaticMemoryModel.FromXml(new string('x', 2000001)); }, "oversize xml");
        Reject(delegate { SixNationDiplomaticMemoryModel.FromXml(Excluded); }, "excluded xml");
    }

    private static void XmlCases()
    {
        DiplomaticMemory a = Entry("a", Nations[0], Nations[1], DiplomaticMemoryKind.Aid, 0, 1);
        DiplomaticMemory b = Entry("b", Nations[1], Nations[2], DiplomaticMemoryKind.TreatyBroken, 9, 100);
        List<DiplomaticMemory> input = new List<DiplomaticMemory>(); input.Add(b); input.Add(a);
        SixNationDiplomaticMemoryModel model = new SixNationDiplomaticMemoryModel(10, input);
        input.Clear();
        Check(model.Memories.Count == 2 && model.Memories[0].Id == "a" && model.Memories[1].Id == "b", "copy and ordinal sort");
        bool readOnly = false;
        try { model.Memories.Add(a); } catch (NotSupportedException) { readOnly = true; }
        Check(readOnly, "read-only memory list");
        string xml = model.ToXml();
        SixNationDiplomaticMemoryModel round = SixNationDiplomaticMemoryModel.FromXml(xml);
        Check(round.ToXml() == xml, "complete xml round trip");
        Check(round.Digest() == model.Digest(), "digest round trip");
        Check(round.CurrentDay == 10 && round.Memories.Count == 2, "state round trip");
        Check(round.Memories[0].Id == "a" && round.Memories[0].Observer == Nations[0] && round.Memories[0].Actor == Nations[1] && round.Memories[0].Kind == DiplomaticMemoryKind.Aid && round.Memories[0].Day == 0 && round.Memories[0].Magnitude == 1, "first record fields");
        Check(round.Memories[1].Id == "b" && round.Memories[1].Observer == Nations[1] && round.Memories[1].Actor == Nations[2] && round.Memories[1].Kind == DiplomaticMemoryKind.TreatyBroken && round.Memories[1].Day == 9 && round.Memories[1].Magnitude == 100, "second record fields");
        Check(Model(0).ToXml() == SixNationDiplomaticMemoryModel.FromXml(Model(0).ToXml()).ToXml(), "empty round trip");
        Check(Model(10, a, b).ToXml() == Model(10, b, a).ToXml(), "deterministic ordering");
        Reject(delegate { SixNationDiplomaticMemoryModel.FromXml(xml.Replace("magnitude=\"1\"", "magnitude=\"2\"")); }, "digest mismatch");
        string validEdited = Rehash(xml.Replace("magnitude=\"1\"", "magnitude=\"2\""));
        Check(SixNationDiplomaticMemoryModel.FromXml(validEdited).Memories[0].Magnitude == 2, "unkeyed digest cannot authenticate valid edits");
        RejectMutation(xml, "version=\"1\"", "version=\"2\"", "version");
        RejectMutation(xml, "version=\"1\"", "version=\"1\" extra=\"x\"", "extra payload attribute");
        RejectMutation(xml, "day=\"10\"", "day=\"010\"", "noncanonical day");
        RejectMutation(xml, "day=\"10\"", "day=\"-1\"", "negative day");
        RejectMutation(xml, "id=\"a\"", "id=\"b\"", "duplicate id");
        RejectMutation(xml, "id=\"a\"", "id=\"\"", "empty id");
        RejectMutation(xml, "id=\"a\"", "id=\"" + Excluded + "\"", "excluded id in xml");
        RejectMutation(xml, "observer=\"Starmound\"", "observer=\"Unknown\"", "unknown observer");
        RejectMutation(xml, "actor=\"Irontree\"", "actor=\"Starmound\"", "same observer and actor");
        RejectMutation(xml, "kind=\"Aid\"", "kind=\"0\"", "numeric kind");
        RejectMutation(xml, "kind=\"Aid\"", "kind=\"aid\"", "kind case");
        RejectMutation(xml, "magnitude=\"1\"", "magnitude=\"0\"", "zero magnitude");
        RejectMutation(xml, "magnitude=\"1\"", "magnitude=\"101\"", "large magnitude");
        RejectMutation(xml, "day=\"9\"", "day=\"11\"", "future entry");
        RejectMutation(xml, "id=\"a\"", "id=\"a\" extra=\"x\"", "extra item attribute");
        RejectMutation(xml, "id=\"a\"", "other=\"a\"", "missing item attribute");
        RejectMutation(xml, "<memory id=\"a\"", "<other id=\"a\"", "unknown element");
        RejectMutation(xml, "magnitude=\"1\" />", "magnitude=\"1\"><child /></memory>", "nested element");
        RejectMutation(xml, "magnitude=\"1\" />", "magnitude=\"1\">text</memory>", "unexpected text");
        RejectMutation(xml, "</diplomaticMemories>", "<other /></diplomaticMemories>", "extra element");
        Reject(delegate { SixNationDiplomaticMemoryModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD injection");
        Reject(delegate { SixNationDiplomaticMemoryModel.FromXml(xml.Replace("<snapshot ", "<snapshot extra=\"x\" ")); }, "envelope attribute");
        Reject(delegate { SixNationDiplomaticMemoryModel.FromXml(xml.Replace("<snapshot ", "<bad ").Replace("</snapshot>", "</bad>")); }, "root name");
    }

    public static int Main()
    {
        try { NormalAndBoundaries(); InvalidInputs(); XmlCases(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch 189b: " + passed.ToString(CultureInfo.InvariantCulture) + " passed, " + failed.ToString(CultureInfo.InvariantCulture) + " failed");
        return failed == 0 ? 0 : 1;
    }
}
