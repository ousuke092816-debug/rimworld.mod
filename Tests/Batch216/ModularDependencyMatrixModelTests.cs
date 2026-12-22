using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Inheritance.Core;

public static class ModularDependencyMatrixModelTests
{
    private static int passed;
    private static int failed;
    private const string Core = "inheritance.core";
    private const string Bio = "ludeon.rimworld.biotech";
    private const string Har = "erdelf.humanoidalienraces";
    private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
    private static readonly string[] Simple = { "exchange", "genes", "world", "starts", "settlement", "storyteller", "enemy", "replacement", "colony" };

    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        bool rejected = false;
        try { action(); }
        catch (ArgumentException) { rejected = true; }
        catch (FormatException) { rejected = true; }
        catch (InvalidOperationException) { rejected = true; }
        catch (NotSupportedException) { rejected = true; }
        catch (System.Xml.XmlException) { rejected = true; }
        Check(rejected, name);
    }
    private static ModuleCombinationSnapshot Make(string[] modules, string[] packages)
    {
        return new ModuleCombinationSnapshot(modules, packages);
    }
    private static string Rehash(string xml)
    {
        Match match = Regex.Match(xml, " sha256=\"[0-9a-f]{64}\"");
        if (!match.Success) throw new InvalidOperationException("Fixture digest missing");
        string body = xml.Remove(match.Index, match.Length);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(body));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
        return body.Insert(match.Index, " sha256=\"" + hex.ToString() + "\"");
    }
    private static void Mutation(string xml, string before, string after, string name)
    {
        Check(xml.Contains(before), "fixture " + name);
        string changed = xml.Replace(before, after);
        Reject(delegate { ModuleCombinationSnapshot.FromXml(Rehash(changed)); }, "rehash " + name);
    }
    private static void TestModules()
    {
        ModuleCombinationSnapshot core = Make(new string[] { Core }, new string[0]);
        Check(core.IsValid && core.MissingDependencies().Count == 0, "core alone");
        foreach (string item in Simple)
        {
            string id = "inheritance." + item;
            for (int bits = 0; bits < 16; bits++)
            {
                List<string> modules = new List<string>();
                List<string> packages = new List<string>();
                modules.Add(id);
                if ((bits & 1) != 0) modules.Add(Core);
                if ((bits & 2) != 0) packages.Add(Bio);
                if ((bits & 4) != 0 && item != "settlement") modules.Add("inheritance.settlement");
                if ((bits & 8) != 0 && item != "enemy") modules.Add("inheritance.enemy");
                ModuleCombinationSnapshot m = Make(modules.ToArray(), packages.ToArray());
                List<string> expected = new List<string>();
                if ((bits & 1) == 0) expected.Add(id + " requires " + Core);
                if ((item == "genes" || item == "starts") && (bits & 2) == 0) expected.Add(id + " requires " + Bio);
                if (item == "starts" && (bits & 4) == 0) expected.Add(id + " requires inheritance.settlement");
                if (item == "replacement" && (bits & 8) == 0) expected.Add(id + " requires inheritance.enemy");
                if ((bits & 1) == 0 && (bits & 4) != 0 && item != "settlement") expected.Add("inheritance.settlement requires " + Core);
                if ((bits & 1) == 0 && (bits & 8) != 0 && item != "enemy") expected.Add("inheritance.enemy requires " + Core);
                expected.Sort(StringComparer.Ordinal);
                Check(String.Join("|", expected.ToArray()) == String.Join("|", new List<string>(m.MissingDependencies()).ToArray()), "dependencies " + item + " " + bits);
                Check(m.IsValid == (expected.Count == 0), "validity " + item + " " + bits);
            }
        }
        foreach (string culture in Cultures)
        {
            foreach (string kind in new string[] { "species", "architecture", "arsenal" })
            {
                for (int bits = 0; bits < 8; bits++)
                {
                    List<string> mods = new List<string>();
                    List<string> ext = new List<string>();
                    string id = "inheritance." + kind + "." + culture;
                    mods.Add(id);
                    if ((bits & 1) != 0) mods.Add(Core);
                    if ((bits & 2) != 0) ext.Add(Bio);
                    if ((bits & 4) != 0) ext.Add(Har);
                    ModuleCombinationSnapshot m = Make(mods.ToArray(), ext.ToArray());
                    List<string> expected = new List<string>();
                    if ((bits & 1) == 0) expected.Add(id + " requires " + Core);
                    if (kind == "species" && (bits & 2) == 0) expected.Add(id + " requires " + Bio);
                    if (kind == "species" && (bits & 4) == 0) expected.Add(id + " requires " + Har);
                    expected.Sort(StringComparer.Ordinal);
                    Check(String.Join("|", expected.ToArray()) == String.Join("|", new List<string>(m.MissingDependencies()).ToArray()), "culture dependency " + id + " " + bits);
                    Check(m.IsValid == (expected.Count == 0), "culture valid " + id + " " + bits);
                }
            }
        }
        for (int bits = 0; bits < 8; bits++)
        {
            List<string> mods = new List<string>();
            if ((bits & 1) != 0) mods.Add(Core);
            if ((bits & 2) != 0) mods.Add("inheritance.world");
            if ((bits & 4) != 0) mods.Add("inheritance.enemy");
            if (mods.Count == 0) continue;
            ModuleCombinationSnapshot m = Make(mods.ToArray(), new string[0]);
            Check(m.CanProvideEnemyUnits == (bits == 7), "enemy capability " + bits);
        }
    }
    private static void TestRoutes()
    {
        for (int available = 0; available < 64; available++)
        {
            for (int starts = 0; starts < 2; starts++)
            {
                List<string> mods = new List<string>();
                mods.Add(Core);
                if (starts == 1) { mods.Add("inheritance.starts"); mods.Add("inheritance.settlement"); }
                for (int i = 0; i < 6; i++) if ((available & (1 << i)) != 0) mods.Add("inheritance.species." + Cultures[i]);
                ModuleCombinationSnapshot m = Make(mods.ToArray(), new string[] { Bio, Har });
                for (int requested = 1; requested < 64; requested++)
                {
                    List<string> names = new List<string>();
                    for (int i = 0; i < 6; i++) if ((requested & (1 << i)) != 0) names.Add(Cultures[i]);
                    bool canUse = (available & requested) == requested;
                    Check(m.CanUseSpecies(names) == canUse, "species " + available + "/" + requested);
                    bool route = names.Count == 1 || requested == 15 || requested == 63;
                    if (route) Check(m.CanUseStart(names) == (canUse && starts == 1), "route " + available + "/" + requested + "/" + starts);
                    else Reject(delegate { m.CanUseStart(names); }, "undefined route " + requested);
                }
            }
        }
        ModuleCombinationSnapshot invalid = Make(new string[] { "inheritance.species.starmound", "inheritance.starts" }, new string[0]);
        Check(!invalid.IsValid && !invalid.CanUseSpecies(new string[] { "starmound" }) && !invalid.CanUseStart(new string[] { "starmound" }), "invalid disables routes");
    }
    private static void TestInputs()
    {
        string[] valid = new string[] { Core };
        string[] none = new string[0];
        string forbidden = "ludeon.rimworld." + "ano" + "maly";
        Reject(delegate { Make(null, none); }, "null modules");
        Reject(delegate { Make(valid, null); }, "null packages");
        Reject(delegate { Make(none, none); }, "no modules");
        foreach (string bad in new string[] { null, "", "  ", "inheritance.unknown", "inheritance.species.unknown", forbidden })
        {
            string value = bad;
            Reject(delegate { Make(new string[] { value }, none); }, "bad module");
            Reject(delegate { Make(valid, new string[] { value }); }, "bad package");
        }
        Reject(delegate { Make(new string[] { Core, " INHERITANCE.CORE " }, none); }, "duplicate modules normalized");
        Reject(delegate { Make(valid, new string[] { Bio, " LUDEON.RIMWORLD.BIOTECH " }); }, "duplicate packages normalized");
        ModuleCombinationSnapshot m = Make(new string[] { " INHERITANCE.WORLD ", " INHERITANCE.CORE " }, new string[] { " LUDEON.RIMWORLD.ROYALTY ", "ludeon.rimworld.ideology", Bio, "ludeon.rimworld.odyssey", Har });
        Check(m.Modules[0] == Core && m.Modules[1] == "inheritance.world" && m.ExternalPackages.Count == 5, "normalization and allowed packages");
        Reject(delegate { ((IList<string>)m.Modules).Add("inheritance.enemy"); }, "modules read only");
        Reject(delegate { ((IList<string>)m.ExternalPackages).Clear(); }, "packages read only");
        Reject(delegate { ((IList<string>)m.MissingDependencies()).Clear(); }, "dependencies read only");
        Reject(delegate { m.CanUseSpecies(null); }, "null species");
        Reject(delegate { m.CanUseStart(null); }, "null start");
        Reject(delegate { m.CanUseSpecies(none); }, "empty species");
        Reject(delegate { m.CanUseStart(none); }, "empty start");
        foreach (string bad in new string[] { null, "", "  ", "unknown", forbidden })
        {
            string value = bad;
            Reject(delegate { m.CanUseSpecies(new string[] { value }); }, "bad culture");
            Reject(delegate { m.CanUseStart(new string[] { value }); }, "bad start culture");
        }
        Reject(delegate { m.CanUseSpecies(new string[] { "starmound", " STARMOUND " }); }, "duplicate culture");
        Reject(delegate { m.CanUseStart(new string[] { "starmound", " STARMOUND " }); }, "duplicate start culture");
        ModuleCombinationSnapshot one = Make(new string[] { Core, "inheritance.species.starmound" }, new string[] { Bio, Har });
        Check(one.CanUseSpecies(new string[] { " STARMOUND " }), "normalized culture");
    }
    private static void TestXml()
    {
        ModuleCombinationSnapshot m = Make(new string[] { "inheritance.world", Core, "inheritance.species.starmound" }, new string[] { Har, Bio });
        string xml = m.ToXml();
        ModuleCombinationSnapshot copy = ModuleCombinationSnapshot.FromXml(xml);
        Check(copy.ToXml() == xml && copy.Digest() == m.Digest(), "exact xml and digest round trip");
        Check(String.Join("|", new List<string>(copy.Modules).ToArray()) == String.Join("|", new List<string>(m.Modules).ToArray()), "module round trip");
        Check(String.Join("|", new List<string>(copy.ExternalPackages).ToArray()) == String.Join("|", new List<string>(m.ExternalPackages).ToArray()), "package round trip");
        Check(copy.IsValid && copy.CanUseSpecies(new string[] { "starmound" }), "round trip behavior");
        Check(Rehash(xml) == xml && m.Digest().Length == 64, "independent SHA256");
        string validChange = Rehash(xml.Replace("inheritance.world", "inheritance.storyteller"));
        Check(ModuleCombinationSnapshot.FromXml(validChange).Modules.Contains("inheritance.storyteller"), "valid rehashed change accepted");
        Reject(delegate { ModuleCombinationSnapshot.FromXml(null); }, "null XML");
        Reject(delegate { ModuleCombinationSnapshot.FromXml(""); }, "empty XML");
        Reject(delegate { ModuleCombinationSnapshot.FromXml("  "); }, "blank XML");
        Reject(delegate { ModuleCombinationSnapshot.FromXml(new string('x', 16385)); }, "XML size limit");
        Reject(delegate { ModuleCombinationSnapshot.FromXml(xml.Replace("inheritance.world", "inheritance.enemy")); }, "stale digest");
        Reject(delegate { ModuleCombinationSnapshot.FromXml(xml.Replace(m.Digest(), new string('0', 64))); }, "wrong digest");
        Reject(delegate { ModuleCombinationSnapshot.FromXml("<!DOCTYPE moduleCombination [<!ENTITY x 'x'>]>" + xml); }, "DTD injection");
        Reject(delegate { ModuleCombinationSnapshot.FromXml("<!DOCTYPE moduleCombination SYSTEM 'file:///nonexistent'>" + xml); }, "external DTD injection");
        Mutation(xml, "version=\"1\"", "version=\"2\"", "version");
        Mutation(xml, "version=\"1\"", "version=\"1\" extra=\"x\"", "root attribute");
        Mutation(xml, "<moduleCombination ", "<moduleCombination xmlns=\"urn:x\" ", "root namespace");
        Mutation(xml, "id=\"inheritance.world\"", "id=\"inheritance.unknown\"", "unknown module");
        Mutation(xml, "id=\"inheritance.world\"", "id=\"\"", "empty module");
        Mutation(xml, "id=\"inheritance.world\"", "id=\"inheritance.core\"", "duplicate module");
        Mutation(xml, "id=\"inheritance.world\"", "id=\"inheritance.world\" extra=\"x\"", "item attribute");
        Mutation(xml, "<module id=\"inheritance.world\" />", "<unknown id=\"inheritance.world\" />", "element name");
        Mutation(xml, "<module id=\"inheritance.world\" />", "<module id=\"inheritance.world\"></module>", "nonempty item");
        Mutation(xml, "id=\"" + Bio + "\"", "id=\"ludeon.rimworld." + "ano" + "maly\"", "unsupported package");
        Mutation(xml, "id=\"" + Bio + "\"", "id=\"" + Har + "\"", "duplicate package");
        Mutation(xml, "<external id=\"" + Bio + "\" />", "<module id=\"" + Bio + "\" />", "package as module");
        Mutation(xml, "</moduleCombination>", "<extra /></moduleCombination>", "extra element");
        Mutation(xml, "</moduleCombination>", "text</moduleCombination>", "text node");
        Mutation(xml, "<module id=\"inheritance.world\" />", "<module id=\"INHERITANCE.WORLD\" />", "noncanonical case");
        Mutation(xml, "<module id=\"inheritance.world\" />", "<module id=\" inheritance.world \" />", "noncanonical spaces");
    }
    public static int Main()
    {
        try
        {
            TestModules();
            TestRoutes();
            TestInputs();
            TestXml();
        }
        catch (Exception ex)
        {
            failed++;
            Console.WriteLine("UNEXPECTED: " + ex);
        }
        Console.WriteLine("Batch216: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
