using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

// Offline XML codec tests; these do not exercise RimWorld Scribe.
public static class Wave6AdversarialFuzz300Tests
{
    private static int passed, failed;
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<curve", StringComparison.Ordinal);
        int end = xml.IndexOf("</curve>", StringComparison.Ordinal) + 8;
        string payload = xml.Substring(start, end - start);
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash.Append(b.ToString("x2"));
        return "<outputCurveState digest=\"" + hash + "\">" + payload + "</outputCurveState>";
    }
    private static void Reject(string xml, string label)
    {
        try { DelegatedFiveSpecialtyOutputCurveModel.Deserialize(xml); failed++; Console.WriteLine("FAIL accepted: " + label); }
        catch (ArgumentException) { passed++; }
        catch (XmlException) { passed++; }
        catch (InvalidOperationException) { passed++; }
        catch (FormatException) { passed++; }
        catch (OverflowException) { passed++; }
        catch (InvalidDataException) { passed++; }
    }
    public static int Main()
    {
        FiveSpecialtyAllocation[] entries = new FiveSpecialtyAllocation[5];
        for (int i = 0; i < entries.Length; i++) entries[i] = new FiveSpecialtyAllocation((FiveSpecialty)i, 21, 137);
        string valid = new DelegatedFiveSpecialtyOutputCurveModel("site", 83, entries, new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" }).Serialize();
        if (DelegatedFiveSpecialtyOutputCurveModel.Deserialize(valid).Serialize() != valid) throw new Exception("Fixture round trip failed");
        string[] dtd = { "<!ENTITY x 'test'>", "<!ENTITY x SYSTEM 'file:///nonexistent'>", "<!ENTITY x 'a'><!ENTITY y '&x;&x;'>" };
        foreach (string entity in dtd) Reject("<!DOCTYPE outputCurveState [" + entity + "]>" + valid, "DTD " + entity);
        string[] bad = { "-1", "101", "2147483647", "-2147483648", "99999999999999999999", "NaN", "1.5", "", " 1", "+1" };
        foreach (string value in bad) Reject(Rehash(valid.Replace("food=\"83\"", "food=\"" + value + "\"")), "rehashed food=" + value);
        string[] changes = { "<unknown/>", "text", "<allocation/>", "<dlc name=\"Anomaly\"/>", "<dlc name=\"Royalty\"/>" };
        foreach (string extra in changes) Reject(Rehash(valid.Replace("</curve>", extra + "</curve>")), "rehashed " + extra);
        for (int i = 0; i < 5; i++) Reject(valid.Substring(0, valid.Length - i - 1), "truncated " + i);
        for (int i = 0; i < 5; i++) Reject(new string('<', i + 1) + valid, "malformed prefix " + i);
        Reject(valid.Replace("site=\"site\"", "site=\"sitE\""), "stale digest");
        Reject(Rehash(valid.Replace("site=\"site\"", "site=\"Anomaly\"")), "rehashed unsupported DLC identifier");
        Console.WriteLine("Wave 6 partial: passed={0} failed={1} cases={2} models=1", passed, failed, passed + failed);
        return failed == 0 && passed == 30 ? 0 : 1;
    }
}
