using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class MultiYearDiplomacyStabilityTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly int[,] Targets = { { 0, 4 }, { 2, 3 }, { 1, 5 }, { 0, 3 }, { 3, 1 }, { 2, 0 }, { 4, 1 }, { 3, 5 }, { 0, 5 }, { 0, 2 } };
    private static readonly int[,] Gains = { { 8, 4 }, { 8, 5 }, { 9, 5 }, { 4, 2 }, { 10, 5 }, { 10, 5 }, { 9, 4 }, { 8, 4 }, { 8, 4 }, { 6, 3 } };

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }

    private static void Reject(Action action, string label)
    {
        bool rejected = false;
        try { action(); }
        catch (ArgumentException) { rejected = true; }
        catch (FormatException) { rejected = true; }
        catch (InvalidOperationException) { rejected = true; }
        catch (NotSupportedException) { rejected = true; }
        catch (System.Xml.XmlException) { rejected = true; }
        Check(rejected, label);
    }

    private static MultiYearDiplomacyStabilityModel Uniform(int value)
    {
        int[] values = new int[15];
        for (int i = 0; i < values.Length; i++) values[i] = value;
        return new MultiYearDiplomacyStabilityModel(values);
    }

    private static string Rehash(string xml)
    {
        int start = xml.IndexOf(" sha256=\"", StringComparison.Ordinal);
        if (start < 0) throw new InvalidOperationException("Missing digest attribute");
        int end = xml.IndexOf('"', start + 9);
        string unsignedXml = xml.Remove(start, end - start + 1);
        StringBuilder hex = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
        {
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(unsignedXml)))
                hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        }
        return unsignedXml.Insert(start, " sha256=\"" + hex.ToString() + "\"");
    }

    private static void RejectXml(string xml, string label)
    {
        Reject(delegate { MultiYearDiplomacyStabilityModel.Deserialize(xml); }, label);
    }

    private static void TestEvents()
    {
        for (int eventNumber = 0; eventNumber < 10; eventNumber++)
        {
            for (int choice = 0; choice < 3; choice++)
            {
                foreach (int shock in new int[] { -20, 0, 20 })
                {
                    MultiYearDiplomacyStabilityModel before = Uniform(0);
                    for (int i = 0; i < eventNumber; i++) before = before.Advance(before.NextEventId, 2, 0);
                    string id = "D" + (eventNumber + 1).ToString("00", CultureInfo.InvariantCulture);
                    Check(before.NextEventId == id, "event sequence " + id);
                    MultiYearDiplomacyStabilityModel after = before.Advance(id, choice, shock);
                    int expected = shock;
                    if (choice != 2) expected += Gains[eventNumber, choice];
                    for (int a = 0; a < 6; a++) for (int b = a + 1; b < 6; b++)
                    {
                        bool affected = eventNumber == 3 || eventNumber == 9 ||
                            (a == Math.Min(Targets[eventNumber, 0], Targets[eventNumber, 1]) && b == Math.Max(Targets[eventNumber, 0], Targets[eventNumber, 1]));
                        Check(after.Goodwill(Names[a], Names[b]) == (affected ? expected : 0), id + " pair and gain");
                        Check(after.Goodwill(Names[b], Names[a]) == after.Goodwill(Names[a], Names[b]), id + " symmetry");
                        Check(before.Goodwill(Names[a], Names[b]) == 0, id + " immutability");
                    }
                    Check(after.Day == (eventNumber + 1) * 5 && after.EventCount == eventNumber + 1, id + " day");
                    string xml = after.Serialize();
                    MultiYearDiplomacyStabilityModel loaded = MultiYearDiplomacyStabilityModel.Deserialize(xml);
                    Check(xml == loaded.Serialize() && after.Digest == loaded.Digest && after.MaxDifference(loaded) == 0, id + " exact round trip");
                }
            }
        }
    }

    private static void TestBoundaries()
    {
        int[] bounds = { -100, -41, -40, -39, -1, 0, 59, 60, 61, 100 };
        foreach (int n in bounds)
        {
            MultiYearDiplomacyStabilityModel model = Uniform(n);
            MultiYearRelation relation = n <= -40 ? MultiYearRelation.Hostile : (n >= 60 ? MultiYearRelation.Allied : MultiYearRelation.Neutral);
            MultiYearSecurity security = n <= -40 ? MultiYearSecurity.Critical : (n < 0 ? MultiYearSecurity.Insecure : (n < 60 ? MultiYearSecurity.Guarded : MultiYearSecurity.Secure));
            for (int i = 0; i < 6; i++) Check(model.Security(Names[i]) == security, "security boundary " + n);
            Check(model.Relation(Names[0], Names[1]) == relation, "relation boundary " + n);
            Check(model.SaturatedPairCount == (Math.Abs(n) == 100 ? 15 : 0), "saturation " + n);
            Check(model.Serialize() == MultiYearDiplomacyStabilityModel.Deserialize(model.Serialize()).Serialize(), "initial round trip " + n);
        }
        int[] mixed = new int[15]; mixed[0] = -40;
        Check(new MultiYearDiplomacyStabilityModel(mixed).Security(Names[0]) == MultiYearSecurity.Critical, "lowest neighbour");
        Check(Uniform(99).Advance("D01", 0, 20).Goodwill(Names[0], Names[4]) == 100, "upper clamp");
        Check(Uniform(-99).Advance("D01", 2, -20).Goodwill(Names[0], Names[4]) == -100, "lower clamp");
        Check(Uniform(-100).MaxDifference(Uniform(100)) == 200, "max difference");
        Check(Uniform(-100).DivergedFrom(Uniform(100), 199), "difference greater than tolerance");
        Check(!Uniform(-100).DivergedFrom(Uniform(100), 200), "difference equals tolerance");
        Check(!Uniform(0).DivergedFrom(Uniform(0), 0), "zero tolerance");
        MultiYearDiplomacyStabilityModel full = Uniform(0);
        for (int i = 0; i < 120; i++) full = full.Advance(full.NextEventId, i % 3, i % 41 - 20);
        Check(full.Day == 600 && full.EventCount == 120 && full.Complete && full.NextEventId == null, "horizon");
        Check(full.Serialize() == MultiYearDiplomacyStabilityModel.Deserialize(full.Serialize()).Serialize(), "full history round trip");
        Reject(delegate { full.Advance("D01", 0, 0); }, "horizon exceeded");
    }

    private static void TestInvalid()
    {
        MultiYearDiplomacyStabilityModel start = Uniform(0);
        Reject(delegate { new MultiYearDiplomacyStabilityModel(null); }, "null initial");
        Reject(delegate { new MultiYearDiplomacyStabilityModel(new int[0]); }, "empty initial");
        Reject(delegate { new MultiYearDiplomacyStabilityModel(new int[14]); }, "short initial");
        Reject(delegate { new MultiYearDiplomacyStabilityModel(new int[16]); }, "long initial");
        int[] low = new int[15]; low[14] = -101;
        int[] high = new int[15]; high[0] = 101;
        Reject(delegate { new MultiYearDiplomacyStabilityModel(low); }, "low initial");
        Reject(delegate { new MultiYearDiplomacyStabilityModel(high); }, "high initial");
        Reject(delegate { start.Goodwill(null, Names[0]); }, "null nation");
        Reject(delegate { start.Goodwill(Names[0], null); }, "null second nation");
        Reject(delegate { start.Goodwill("", Names[0]); }, "empty nation");
        Reject(delegate { start.Goodwill("An" + "omaly", Names[0]); }, "excluded DLC name");
        Reject(delegate { start.Goodwill(Names[0], Names[0]); }, "duplicate nation");
        Reject(delegate { start.Security("starmound"); }, "case-sensitive nation");
        Reject(delegate { start.Advance(null, 0, 0); }, "null event");
        Reject(delegate { start.Advance("", 0, 0); }, "empty event");
        Reject(delegate { start.Advance("D02", 0, 0); }, "out of order event");
        Reject(delegate { start.Advance("D01", -1, 0); }, "negative choice");
        Reject(delegate { start.Advance("D01", 3, 0); }, "large choice");
        Reject(delegate { start.Advance("D01", 0, -21); }, "low shock");
        Reject(delegate { start.Advance("D01", 0, 21); }, "high shock");
        Reject(delegate { start.MaxDifference(null); }, "null comparison");
        Reject(delegate { start.MaxDifference(start.Advance("D01", 0, 0)); }, "different days");
        Reject(delegate { start.DivergedFrom(start, -1); }, "negative tolerance");
        Reject(delegate { start.DivergedFrom(start, 201); }, "large tolerance");
        Reject(delegate { MultiYearDiplomacyStabilityModel.Deserialize(null); }, "null XML");
        RejectXml("", "empty XML");
        RejectXml(new string('x', 50001), "oversize XML");
        Check(MultiYearDiplomacyStabilityModel.NationNames.Count == 6, "nation count");
        for (int i = 0; i < 6; i++) Check(MultiYearDiplomacyStabilityModel.NationNames[i] == Names[i], "canonical nation order");
        Reject(delegate { MultiYearDiplomacyStabilityModel.NationNames[0] = "other"; }, "readonly nation names");
    }

    private static void TestXml()
    {
        MultiYearDiplomacyStabilityModel m = Uniform(0).Advance("D01", 0, 0).Advance("D02", 1, -20);
        string xml = m.Serialize();
        Check(m.Digest.Length == 64 && Rehash(xml) == xml, "independent SHA-256");
        RejectXml(xml.Replace("choice=\"0\"", "choice=\"1\""), "unrehashed mutation");
        string validChange = Rehash(xml.Replace("choice=\"0\"", "choice=\"1\""));
        Check(MultiYearDiplomacyStabilityModel.Deserialize(validChange).Serialize() == validChange, "valid rehashed history is accepted");
        string[] mutations = {
            xml.Replace("version=\"1\"", "version=\"2\""),
            xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\""),
            xml.Replace("initial=\"0\"", "initial=\"101\""),
            xml.Replace("initial=\"0\"", "initial=\"+0\""),
            xml.Replace("a=\"Starmound\" b=\"Forge\"", "a=\"Starmound\" b=\"Irontree\""),
            xml.Replace("a=\"Starmound\" b=\"Irontree\"", "a=\"Irontree\" b=\"Starmound\""),
            xml.Replace("a=\"Starmound\"", "a=\"" + "An" + "omaly\""),
            xml.Replace("day=\"5\"", "day=\"10\""),
            xml.Replace("id=\"D01\"", "id=\"D02\""),
            xml.Replace("choice=\"0\"", "choice=\"3\""),
            xml.Replace("shock=\"-20\"", "shock=\"-21\""),
            xml.Replace("shock=\"0\"", "shock=\"00\""),
            xml.Replace("<event day=\"5\"", "<event extra=\"x\" day=\"5\""),
            xml.Replace("<event day=\"5\"", "<unknown day=\"5\""),
            xml.Replace("</multiYearDiplomacy>", "<unknown /></multiYearDiplomacy>"),
            xml.Replace("</multiYearDiplomacy>", "<!--extra--></multiYearDiplomacy>"),
            xml.Replace("<pair a=\"Starmound\" b=\"Irontree\" initial=\"0\" />", ""),
            xml.Replace("<event day=\"5\" id=\"D01\" choice=\"0\" shock=\"0\" />", "<event day=\"5\" id=\"D01\" choice=\"0\" shock=\"0\" /><event day=\"5\" id=\"D01\" choice=\"0\" shock=\"0\" />")
        };
        for (int i = 0; i < mutations.Length; i++)
        {
            Check(mutations[i] != xml, "mutation applied " + i);
            RejectXml(Rehash(mutations[i]), "rehashed invalid mutation " + i);
        }
        RejectXml("<!DOCTYPE multiYearDiplomacy [<!ENTITY x 'x'>]>" + xml, "internal DTD");
        RejectXml("<!DOCTYPE multiYearDiplomacy SYSTEM 'file:///C:/missing.dtd'>" + xml, "external DTD");
        RejectXml(xml.Replace("sha256=\"", "sha256=\"0"), "bad digest");
    }

    public static int Main()
    {
        try { TestEvents(); TestBoundaries(); TestInvalid(); TestXml(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch 149b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
