using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

internal static class ModSettingsProfileSerializationModelTests
{
    private static int passed, failed;
    private static void Check(bool condition, string name)
    {
        if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); failed++; Console.WriteLine("FAIL: " + name); }
        catch (Exception e) { if (e is ArgumentException || e is FormatException || e is System.Xml.XmlException) passed++; else { failed++; Console.WriteLine("FAIL: " + name + " (" + e.GetType().Name + ")"); } }
    }
    private static ModSettingsProfileEntry E(string key, int min, int max, int def, int value) { return new ModSettingsProfileEntry(key, min, max, def, value); }
    private static ModSettingsProfileSnapshot S(string name, ModSettingsProfileEntry[] entries, string[] dlcs) { return new ModSettingsProfileSnapshot(name, entries, dlcs); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</settingsProfile>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        using (SHA256 sha = SHA256.Create())
        {
            string hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
            return "<settingsProfile digest=\"" + hash + "\">" + payload + "</settingsProfile>";
        }
    }
    private static void Main()
    {
        ModSettingsProfileEntry a = E("a", -10, 10, 2, 7);
        ModSettingsProfileEntry z = E("z", Int32.MinValue, Int32.MaxValue, 0, Int32.MaxValue);
        Check(a.Key == "a" && a.Minimum == -10 && a.Maximum == 10 && a.DefaultValue == 2 && a.Value == 7, "entry fields");
        Check(a.WithClampedValue(-11).Value == -10, "clamp low");
        Check(a.WithClampedValue(11).Value == 10, "clamp high");
        Check(a.WithClampedValue(-10).Value == -10, "minimum");
        Check(a.WithClampedValue(10).Value == 10, "maximum");
        Check(a.WithClampedValue(3).Value == 3, "clamp interior");
        Check(a.Reset().Value == 2 && a.Value == 7, "reset immutable");
        Check(E("x", 4, 4, 4, 4).Value == 4, "singleton range");
        Check(z.WithClampedValue(Int32.MinValue).Value == Int32.MinValue, "integer extremes");
        string[] invalidNames = { null, "", " x", "x ", "a\nb", "\ud800", new string('x', 129) };
        foreach (string name in invalidNames) { string n = name; Reject(delegate { E(n, 0, 1, 0, 0); }, "invalid key"); Reject(delegate { S(n, new ModSettingsProfileEntry[] { a }, new string[0]); }, "invalid profile name"); }
        Check(E(new string('x', 128), 0, 0, 0, 0).Key.Length == 128, "name length boundary");
        Reject(delegate { E("x", 1, 0, 0, 0); }, "inverted range");
        Reject(delegate { E("x", 0, 1, -1, 0); }, "default below");
        Reject(delegate { E("x", 0, 1, 2, 0); }, "default above");
        Reject(delegate { E("x", 0, 1, 0, -1); }, "value below");
        Reject(delegate { E("x", 0, 1, 0, 2); }, "value above");
        Reject(delegate { S("p", null, new string[0]); }, "null entries");
        Reject(delegate { S("p", new ModSettingsProfileEntry[] { a }, null); }, "null dlcs");
        Reject(delegate { S("p", new ModSettingsProfileEntry[0], new string[0]); }, "empty entries");
        Reject(delegate { S("p", new ModSettingsProfileEntry[] { null }, new string[0]); }, "null entry");
        Reject(delegate { S("p", new ModSettingsProfileEntry[] { a, a }, new string[0]); }, "duplicate key");
        foreach (string d in new string[] { "Anomaly", "Unknown", "royalty", "", null }) { string bad = d; Reject(delegate { S("p", new ModSettingsProfileEntry[] { a }, new string[] { bad }); }, "unsupported dlc"); }
        Reject(delegate { S("p", new ModSettingsProfileEntry[] { a }, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        ModSettingsProfileSnapshot p = S("P & <\"", new ModSettingsProfileEntry[] { z, a }, new string[] { "Royalty", "Odyssey", "Ideology", "Biotech" });
        Check(p.Entries[0].Key == "a" && p.Entries[1].Key == "z", "entry sorting");
        Check(String.Join(",", new List<string>(p.Dlcs).ToArray()) == "Biotech,Ideology,Odyssey,Royalty", "dlc sorting");
        Check(p.Reset().Entries[0].Value == 2 && p.Reset().Entries[1].Value == 0 && p.Entries[0].Value == 7, "snapshot reset");
        Dictionary<string, int> legacy = new Dictionary<string, int>(); legacy.Add("a", 99);
        ModSettingsProfileSnapshot migrated = p.Migrate(legacy);
        Check(migrated.Entries[0].Value == 10 && migrated.Entries[1].Value == 0, "migrate clamp and missing default");
        legacy["a"] = -99; Check(p.Migrate(legacy).Entries[0].Value == -10, "migrate lower clamp");
        legacy["a"] = 3; Check(p.Migrate(legacy).Entries[0].Value == 3, "migrate interior");
        legacy.Add("unknown", 1); Reject(delegate { p.Migrate(legacy); }, "unknown legacy");
        Reject(delegate { p.Migrate(null); }, "null legacy");
        Reject(delegate { ModSettingsProfileSerializationModel.Serialize(null); }, "serialize null");
        Reject(delegate { ModSettingsProfileSerializationModel.Digest(null); }, "digest null");
        string xml = ModSettingsProfileSerializationModel.Serialize(p);
        ModSettingsProfileSnapshot round = ModSettingsProfileSerializationModel.Deserialize(xml);
        Check(round.Name == p.Name && round.Entries.Count == p.Entries.Count && round.Dlcs.Count == p.Dlcs.Count, "round trip counts and name");
        for (int i = 0; i < p.Entries.Count; i++) { ModSettingsProfileEntry x = p.Entries[i], y = round.Entries[i]; Check(x.Key == y.Key && x.Minimum == y.Minimum && x.Maximum == y.Maximum && x.DefaultValue == y.DefaultValue && x.Value == y.Value, "round trip entry"); }
        for (int i = 0; i < p.Dlcs.Count; i++) Check(p.Dlcs[i] == round.Dlcs[i], "round trip dlc");
        Check(ModSettingsProfileSerializationModel.Serialize(round) == xml, "exact xml round trip");
        Check(ModSettingsProfileSerializationModel.Digest(round) == ModSettingsProfileSerializationModel.Digest(p) && ModSettingsProfileSerializationModel.Digest(p).Length == 64, "digest stable");
        ModSettingsProfileSnapshot emptyDlcs = S("empty", new ModSettingsProfileEntry[] { a }, new string[0]);
        Check(ModSettingsProfileSerializationModel.Serialize(ModSettingsProfileSerializationModel.Deserialize(ModSettingsProfileSerializationModel.Serialize(emptyDlcs))) == ModSettingsProfileSerializationModel.Serialize(emptyDlcs), "empty dlcs round trip");
        Reject(delegate { ModSettingsProfileSerializationModel.Deserialize(null); }, "null xml");
        Reject(delegate { ModSettingsProfileSerializationModel.Deserialize(""); }, "empty xml");
        Reject(delegate { ModSettingsProfileSerializationModel.Deserialize(xml.Replace("value=\"7\"", "value=\"8\"")); }, "tampered value");
        Reject(delegate { ModSettingsProfileSerializationModel.Deserialize(xml.Replace("digest=\"", "digest=\"0")); }, "tampered digest");
        string[] mutations = { "version=\"2\"", "name=\"Anomaly\"", "value=\"+7\"", "value=\"11\"", "value=\"2147483648\"" };
        string[] originals = { "version=\"1\"", "name=\"Royalty\"", "value=\"7\"", "value=\"7\"", "value=\"7\"" };
        for (int i = 0; i < mutations.Length; i++) { string bad = Rehash(xml.Replace(originals[i], mutations[i])); Reject(delegate { ModSettingsProfileSerializationModel.Deserialize(bad); }, "rehashed invalid " + i); }
        string[] malformed = { xml.Replace("<dlcs>", "<dlcs extra=\"x\">"), xml.Replace("<settings>", "<settings> "), xml.Replace("<profile ", "<profile extra=\"x\" "), xml.Replace("<settingsProfile ", "<wrong ").Replace("</settingsProfile>", "</wrong>"), xml.Replace("<dlc name=\"Royalty\" />", "<dlc name=\"Royalty\" /><dlc name=\"Royalty\" />"), xml + "x" };
        foreach (string badXml in malformed) { string bad = badXml; Reject(delegate { ModSettingsProfileSerializationModel.Deserialize(bad); }, "malformed xml"); }
        Reject(delegate { ModSettingsProfileSerializationModel.Deserialize("<!DOCTYPE settingsProfile [<!ENTITY x 'test'>]>" + xml); }, "DTD injection");
        Reject(delegate { ModSettingsProfileSerializationModel.Deserialize("<!DOCTYPE settingsProfile SYSTEM 'file:///nonexistent'>" + xml); }, "external DTD injection");
        string validChanged = Rehash(xml.Replace("value=\"7\"", "value=\"8\""));
        Check(ModSettingsProfileSerializationModel.Deserialize(validChanged).Entries[0].Value == 8, "valid recomputed digest accepted");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        Environment.ExitCode = failed == 0 ? 0 : 1;
    }
}
