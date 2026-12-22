using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Inheritance.Core;

public static class SaveMigrationForwardCompatTests
{
    private const string Scope = "123456789abcdef0123456789abcdef0";
    private static readonly string[] Empty = new string[0];
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string name)
    {
        if (condition) { passed++; return; }
        failed++;
        Console.WriteLine("FAIL: " + name);
    }

    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " did not throw"); }
        catch (T) { Check(true, name); }
        catch (Exception ex) { Check(false, name + " threw " + ex.GetType().Name); }
    }

    private static SaveForwardSnapshot Make(int schema, string scope, long sequence, string mode, IEnumerable<string> keys, IEnumerable<string> dlcs)
    { return new SaveForwardSnapshot(schema, scope, sequence, mode, keys, dlcs); }

    private static SaveForwardSnapshot Sample(int schema)
    { return Make(schema, Scope, 17, "six-nations", new string[] { "INH_z", "INH_a" }, new string[] { "Royalty", "Odyssey" }); }

    private static string Rehash(string xml)
    {
        string pattern = " sha256=\"[0-9a-f]{64}\"";
        Check(Regex.Matches(xml, pattern).Count == 1, "rehash input contains one digest");
        string unsigned = Regex.Replace(xml, pattern, "");
        byte[] bytes = Encoding.UTF8.GetBytes(unsigned);
        StringBuilder hex = new StringBuilder();
        using (SHA256 hash = SHA256.Create())
            foreach (byte b in hash.ComputeHash(bytes)) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return Regex.Replace(xml, pattern, " sha256=\"" + hex.ToString() + "\"");
    }

    private static void Corrupt(string xml, string name)
    {
        SaveForwardLoadResult result = SaveMigrationForwardCompatModel.LoadSafely(xml, 9);
        Check(result.Status == SaveForwardLoadStatus.Corrupt, name + " status");
        Check(result.Decision == null && result.Snapshot == null, name + " no data");
        Throws<Exception>(delegate { SaveMigrationForwardCompatModel.Deserialize(xml); }, name + " deserialize");
    }

    private static void DecisionsAndRoundTrips()
    {
        for (int saved = 8; saved <= 10; saved++)
        for (int reader = 8; reader <= 10; reader++)
        {
            SaveForwardDecision expected;
            if (saved == 10 || reader == 10) expected = SaveForwardDecision.FutureSchemaUnknown;
            else if (saved > reader) expected = SaveForwardDecision.DowngradeBlocked;
            else if (saved < reader) expected = SaveForwardDecision.MigrateEightToNine;
            else expected = SaveForwardDecision.Direct;
            Check(SaveMigrationForwardCompatModel.Assess(saved, reader) == expected, "decision matrix");
            SaveForwardSnapshot original = Sample(saved);
            string xml = SaveMigrationForwardCompatModel.Serialize(original);
            SaveForwardSnapshot decoded = SaveMigrationForwardCompatModel.Deserialize(xml);
            Check(SaveMigrationForwardCompatModel.Serialize(decoded) == xml, "exact XML round trip");
            Check(decoded.Schema == original.Schema && decoded.ScopeId == original.ScopeId && decoded.NextSequence == original.NextSequence && decoded.WorldMode == original.WorldMode, "header round trip");
            Check(decoded.Keys.Count == 2 && decoded.Keys[0] == "INH_a" && decoded.Keys[1] == "INH_z", "keys round trip");
            Check(decoded.Dlcs.Count == 2 && decoded.Dlcs[0] == "Odyssey" && decoded.Dlcs[1] == "Royalty", "DLC round trip");
            SaveForwardLoadResult result = SaveMigrationForwardCompatModel.LoadSafely(xml, reader);
            bool supported = expected == SaveForwardDecision.Direct || expected == SaveForwardDecision.MigrateEightToNine;
            Check(result.Status == (supported ? SaveForwardLoadStatus.Loaded : SaveForwardLoadStatus.Unsupported), "load status matrix");
            Check(result.Decision == expected && (result.Snapshot != null) == supported, "load data matrix");
        }
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(all[i]);
            foreach (string mode in new string[] { "vanilla", "six-nations" })
            {
                SaveForwardSnapshot value = Make(9, Scope, 1, mode, Empty, dlcs);
                string xml = SaveMigrationForwardCompatModel.Serialize(value);
                SaveForwardSnapshot round = SaveMigrationForwardCompatModel.Deserialize(xml);
                Check(round.Dlcs.Count == dlcs.Count && round.WorldMode == mode, "DLC subset and mode");
                Check(SaveMigrationForwardCompatModel.Serialize(round) == xml, "subset exact XML");
            }
        }
        SaveForwardSnapshot start = Sample(8);
        SaveForwardSnapshot migrated = SaveMigrationForwardCompatModel.MigrateEightToNine(start);
        Check(start.Schema == 8 && migrated.Schema == 9, "migration does not change input");
        Check(migrated.ScopeId == start.ScopeId && migrated.NextSequence == start.NextSequence && migrated.WorldMode == start.WorldMode, "migration preserves header");
        Check(String.Join(",", migrated.Keys) == String.Join(",", start.Keys) && String.Join(",", migrated.Dlcs) == String.Join(",", start.Dlcs), "migration preserves collections");
        Throws<ArgumentNullException>(delegate { SaveMigrationForwardCompatModel.MigrateEightToNine(null); }, "null migration");
        Throws<InvalidOperationException>(delegate { SaveMigrationForwardCompatModel.MigrateEightToNine(Sample(9)); }, "migration schema 9");
        Throws<InvalidOperationException>(delegate { SaveMigrationForwardCompatModel.MigrateEightToNine(Sample(10)); }, "migration schema 10");
        string[] keys = { "INH_b", "INH_a" }; string[] inputDlcs = { "Royalty", "Biotech" };
        SaveForwardSnapshot detached = Make(9, Scope, Int64.MaxValue, "vanilla", keys, inputDlcs);
        keys[0] = "bad"; inputDlcs[0] = "bad";
        Check(detached.Keys[1] == "INH_b" && detached.Dlcs[1] == "Royalty", "collections detached and sorted");
        Throws<NotSupportedException>(delegate { ((IList<string>)detached.Keys).Add("INH_c"); }, "keys readonly");
        Throws<NotSupportedException>(delegate { ((IList<string>)detached.Dlcs).Add("Odyssey"); }, "DLC readonly");
        Check(SaveMigrationForwardCompatModel.Deserialize(SaveMigrationForwardCompatModel.Serialize(detached)).NextSequence == Int64.MaxValue, "maximum sequence");
    }

    private static void InvalidInputs()
    {
        foreach (int n in new int[] { Int32.MinValue, 7, 11, Int32.MaxValue })
        {
            int value = n;
            Throws<ArgumentOutOfRangeException>(delegate { Make(value, Scope, 1, "vanilla", Empty, Empty); }, "schema bounds");
            Throws<ArgumentOutOfRangeException>(delegate { SaveMigrationForwardCompatModel.Assess(value, 9); }, "saved bounds");
            Throws<ArgumentOutOfRangeException>(delegate { SaveMigrationForwardCompatModel.Assess(9, value); }, "reader bounds");
            Throws<ArgumentOutOfRangeException>(delegate { SaveMigrationForwardCompatModel.LoadSafely("x", value); }, "load reader bounds");
        }
        foreach (string s in new string[] { null, "", " ", "00000000000000000000000000000000", "12345678-9abc-def0-1234-56789abcdef0", "123456789ABCDEF0123456789ABCDEF0", "invalid" })
        { string x = s; Throws<ArgumentException>(delegate { Make(9, x, 1, "vanilla", Empty, Empty); }, "invalid scope"); }
        foreach (long n in new long[] { Int64.MinValue, -1, 0 })
        { long x = n; Throws<ArgumentOutOfRangeException>(delegate { Make(9, Scope, x, "vanilla", Empty, Empty); }, "invalid sequence"); }
        foreach (string s in new string[] { null, "", " ", "Vanilla", "other" })
        { string x = s; Throws<ArgumentException>(delegate { Make(9, Scope, 1, x, Empty, Empty); }, "invalid world mode"); }
        Throws<ArgumentNullException>(delegate { Make(9, Scope, 1, "vanilla", null, Empty); }, "null keys");
        Throws<ArgumentNullException>(delegate { Make(9, Scope, 1, "vanilla", Empty, null); }, "null DLCs");
        foreach (string s in new string[] { null, "", " ", "INH_", "inh_a", "INH_a-b", "INH_é", "INH_" + new String('x', 125) })
        { string x = s; Throws<ArgumentException>(delegate { Make(9, Scope, 1, "vanilla", new string[] { x }, Empty); }, "invalid key"); }
        Check(Make(9, Scope, 1, "vanilla", new string[] { "INH_" + new String('x', 124) }, Empty).Keys[0].Length == 128, "maximum key length");
        List<string> many = new List<string>();
        for (int i = 0; i < 1025; i++) many.Add("INH_" + i.ToString(CultureInfo.InvariantCulture));
        Check(Make(9, Scope, 1, "vanilla", many.GetRange(0, 1024), Empty).Keys.Count == 1024, "maximum key count");
        Throws<ArgumentException>(delegate { Make(9, Scope, 1, "vanilla", many, Empty); }, "too many keys");
        Throws<ArgumentException>(delegate { Make(9, Scope, 1, "vanilla", new string[] { "INH_a", "INH_a" }, Empty); }, "duplicate keys");
        foreach (string s in new string[] { null, "", " ", "royalty", "other" })
        { string x = s; Throws<ArgumentException>(delegate { Make(9, Scope, 1, "vanilla", Empty, new string[] { x }); }, "invalid DLC"); }
        Throws<ArgumentException>(delegate { Make(9, Scope, 1, "vanilla", Empty, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        string excluded = "Ano" + "maly";
        Throws<SaveForwardExcludedInputException>(delegate { Make(9, Scope, 1, "vanilla", Empty, new string[] { excluded }); }, "excluded DLC");
        Throws<SaveForwardExcludedInputException>(delegate { Make(9, Scope, 1, "vanilla", new string[] { "INH_" + excluded.ToUpperInvariant() }, Empty); }, "excluded key");
        Throws<SaveForwardExcludedInputException>(delegate { Make(9, Scope, 1, excluded, Empty, Empty); }, "excluded mode");
        Throws<ArgumentNullException>(delegate { SaveMigrationForwardCompatModel.Serialize(null); }, "null serialize");
        Throws<ArgumentNullException>(delegate { SaveMigrationForwardCompatModel.Digest(null); }, "null digest");
        Throws<ArgumentNullException>(delegate { SaveMigrationForwardCompatModel.Deserialize(null); }, "null deserialize");
        Throws<ArgumentNullException>(delegate { SaveMigrationForwardCompatModel.LoadSafely(null, 9); }, "null load");
    }

    private static void XmlMutations()
    {
        string xml = SaveMigrationForwardCompatModel.Serialize(Sample(9));
        Check(Rehash(xml) == xml, "independent digest agrees");
        Corrupt(xml.Replace("nextSequence=\"17\"", "nextSequence=\"18\""), "unchanged digest");
        string[] mutations = {
            xml.Replace("schema=\"9\"", "schema=\"09\""),
            xml.Replace("schema=\"9\"", "schema=\"11\""),
            xml.Replace("nextSequence=\"17\"", "nextSequence=\"0\""),
            xml.Replace("nextSequence=\"17\"", "nextSequence=\"+17\""),
            xml.Replace("worldMode=\"six-nations\"", "worldMode=\"bad\""),
            xml.Replace("scope=\"" + Scope + "\"", "scope=\"bad\""),
            xml.Replace("<Keys>", "<Keys extra=\"x\">"),
            xml.Replace("<Key>", "<Key extra=\"x\">"),
            xml.Replace("<Keys>", "<Keys><Other>x</Other>"),
            xml.Replace("<Keys>", "<Keys><!--comment-->"),
            xml.Replace("<Key>INH_a</Key>", "<Key>INH_z</Key>"),
            xml.Replace("<Key>INH_a</Key>", "<Key>bad</Key>"),
            xml.Replace("<Dlc>Odyssey</Dlc>", "<Dlc>Royalty</Dlc>"),
            xml.Replace("<Dlc>Odyssey</Dlc>", "<Dlc>Other</Dlc>"),
            xml.Replace("<Dlcs>", "<Dlcs><Extra />"),
            xml.Replace("<SaveForwardSnapshot ", "<SaveForwardSnapshot extra=\"x\" "),
            xml.Replace("<Keys>", "<Wrong>").Replace("</Keys>", "</Wrong>")
        };
        for (int i = 0; i < mutations.Length; i++)
        {
            Check(mutations[i] != xml, "mutation applied " + i.ToString(CultureInfo.InvariantCulture));
            Corrupt(Rehash(mutations[i]), "rehashed mutation " + i.ToString(CultureInfo.InvariantCulture));
        }
        string validEdit = Rehash(xml.Replace("nextSequence=\"17\"", "nextSequence=\"18\""));
        Check(SaveMigrationForwardCompatModel.Deserialize(validEdit).NextSequence == 18, "digest is not authentication");
        Corrupt("<!DOCTYPE SaveForwardSnapshot [<!ENTITY x SYSTEM 'file:///not-read'>]>" + xml, "DTD external entity");
        Corrupt("<!DOCTYPE SaveForwardSnapshot [<!ENTITY x 'value'>]>" + xml, "DTD internal entity");
        Corrupt("<broken", "malformed XML");
        Corrupt(" ", "empty XML");
        Corrupt(new String('x', 1048577), "oversized XML");
        string excludedXml = xml.Replace("INH_a", "INH_Ano&#109;aly");
        Throws<SaveForwardExcludedInputException>(delegate { SaveMigrationForwardCompatModel.Deserialize(excludedXml); }, "encoded excluded XML");
        Throws<SaveForwardExcludedInputException>(delegate { SaveMigrationForwardCompatModel.LoadSafely(excludedXml, 9); }, "encoded excluded safe load");
    }

    public static int Main()
    {
        try { DecisionsAndRoundTrips(); InvalidInputs(); XmlMutations(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch 150b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
