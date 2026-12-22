using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class ModLoadOrderDiagnosticsModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Packages = { "Inheritance.Core", "other.mod", "INHERITANCE.World", "inheritance.colony" };
    private static readonly string Root = ModLoadOrderDiagnosticsModel.ImplicitRootXml;
    private static readonly string[] Gates = { "Royalty", "Ideology", "Biotech", "Odyssey", "HAR" };
    private static readonly string[] Ids = { "ludeon.rimworld.royalty", "ludeon.rimworld.ideology", "ludeon.rimworld.biotech", "ludeon.rimworld.odyssey", "erdelf.humanoidalienraces" };
    private static readonly string Excluded = new string(new char[] { 'a', 'n', 'o', 'm', 'a', 'l', 'y' });

    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); failed++; Console.WriteLine("FAIL: accepted " + name); }
        catch (ArgumentException) { passed++; }
        catch (FormatException) { passed++; }
        catch (System.Xml.XmlException) { passed++; }
        catch (NotSupportedException) { passed++; }
    }
    private static ModLoadOrderDiagnosticsModel Make(int mask, bool har, IEnumerable<string> order, string core, string world, string colony)
    { return ModLoadOrderDiagnosticsModel.Create(mask, har, order, core, world, colony); }
    private static string FolderXml(string entries)
    { return "<loadFolders><v1.7>" + entries + "</v1.7></loadFolders>"; }
    private static string AllFolders()
    {
        StringBuilder text = new StringBuilder("<li>/</li><li>Common</li>");
        for (int i = 0; i < Gates.Length; i++)
            text.Append("<li IfModActive=\"").Append(Ids[i]).Append("\">Compat/").Append(Gates[i]).Append("</li>");
        return FolderXml(text.ToString());
    }
    private static string Hash(string payload)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder result = new StringBuilder();
            foreach (byte b in bytes) result.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
            return result.ToString();
        }
    }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<snapshot", StringComparison.Ordinal);
        int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal) + "</snapshot>".Length;
        if (start < 0 || end < start) throw new Exception("Invalid test fixture");
        return "<diagnostic sha256=\"" + Hash(xml.Substring(start, end - start)) + "\">" + xml.Substring(start, end - start) + "</diagnostic>";
    }
    private static void RejectMutation(string original, string before, string after, string name)
    {
        Check(original.Contains(before), "mutation fixture " + name);
        string mutated = Rehash(original.Replace(before, after));
        Reject(delegate { ModLoadOrderDiagnosticsModel.FromXml(mutated); }, "rehashed " + name);
    }
    private static void NormalCases()
    {
        string folders = AllFolders();
        for (int mask = 0; mask <= 15; mask++)
        for (int flag = 0; flag <= 1; flag++)
        {
            bool har = flag == 1;
            ModLoadOrderDiagnosticsModel m = Make(mask, har, Packages, folders, folders, folders);
            Check(m.DlcMask == mask && m.HarActive == har, "configuration");
            Check(m.PackageOrder.Count == 4 && m.PackageOrder[0] == "inheritance.core" && m.PackageOrder[2] == "inheritance.world", "normalized order");
            Check(m.Diagnose().Count == 0, "clean diagnostics");
            for (int module = 0; module < 3; module++)
            {
                Check(m.Rules(module).Count == 7 && m.ActiveFolders(module).Contains("/") && m.ActiveFolders(module).Contains("Common"), "unconditional rules");
                for (int gate = 0; gate < Gates.Length; gate++)
                {
                    bool expected = gate == 4 ? har : (mask & (1 << gate)) != 0;
                    Check(m.ActiveFolders(module).Contains("Compat/" + Gates[gate]) == expected, "conditional rule");
                    Check(m.Rules(module)[gate + 2].Condition == Ids[gate], "condition retained");
                }
            }
            string xml = m.ToXml();
            ModLoadOrderDiagnosticsModel copy = ModLoadOrderDiagnosticsModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest == m.Digest, "exact XML round trip");
            Check(copy.DlcMask == mask && copy.HarActive == har && copy.Diagnose().Count == 0, "restored state");
            for (int module = 0; module < 3; module++)
            {
                Check(copy.Rules(module).Count == m.Rules(module).Count, "rule count");
                for (int rule = 0; rule < m.Rules(module).Count; rule++)
                    Check(copy.Rules(module)[rule].Folder == m.Rules(module)[rule].Folder && copy.Rules(module)[rule].Condition == m.Rules(module)[rule].Condition, "all fields round trip");
                Check(String.Join("|", copy.ActiveFolders(module)) == String.Join("|", m.ActiveFolders(module)), "active folders round trip");
            }
            Check(String.Join("|", copy.PackageOrder) == String.Join("|", m.PackageOrder), "package order round trip");
        }
        string[] names = { "inheritance.core", "inheritance.world", "inheritance.colony" };
        for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++) for (int c = 0; c < 3; c++)
        {
            if (a == b || b == c || a == c) continue;
            string[] order = { names[a], names[b], names[c] };
            int inversions = (a > b ? 1 : 0) + (a > c ? 1 : 0) + (b > c ? 1 : 0);
            Check(Make(0, false, order, Root, Root, Root).Diagnose().Count == inversions, "all order permutations");
        }
        for (int bits = 0; bits < 8; bits++)
        {
            List<string> order = new List<string>(); order.Add("other.mod");
            for (int i = 0; i < 3; i++) if ((bits & (1 << i)) != 0) order.Add(names[i]);
            int count = 0; for (int i = 0; i < 3; i++) if ((bits & (1 << i)) == 0) count++;
            Check(Make(0, false, order, Root, Root, Root).Diagnose().Count == count, "missing package combinations");
        }
        for (int i = 0; i < 5; i++)
        {
            string noGate = FolderXml("<li>/</li><li>Compat/" + Gates[i] + "/Child</li>");
            ModLoadOrderDiagnosticsModel m = Make(0, false, Packages, noGate, Root, Root);
            Check(m.Diagnose().Count == 1 && m.Diagnose()[0].StartsWith("WrongFolderCondition:", StringComparison.Ordinal), "wrong gate including descendant");
        }
        Check(Make(0, false, Packages, FolderXml("<li>Other</li>"), Root, Root).Diagnose()[0] == "MissingUnconditionalRoot:inheritance.core", "missing root");
        Check(Make(0, false, Packages, FolderXml("<li IfModActive='" + Ids[0] + "'>/</li>"), Root, Root).Diagnose().Count == 1, "conditional root");
        ModLoadOrderDiagnosticsModel stable = Make(0, false, Packages, Root, Root, Root);
        Reject(delegate { ((IList<string>)stable.PackageOrder).Add("other.item"); }, "immutable package list");
        Reject(delegate { ((IList<LoadFolderRule151>)stable.Rules(0)).Clear(); }, "immutable rule list");
    }
    private static void InvalidCases()
    {
        Reject(delegate { Make(-1, false, Packages, Root, Root, Root); }, "mask below minimum");
        Reject(delegate { Make(16, false, Packages, Root, Root, Root); }, "mask above maximum");
        Reject(delegate { Make(0, false, null, Root, Root, Root); }, "null packages");
        Reject(delegate { Make(0, false, new string[0], Root, Root, Root); }, "empty packages");
        string[][] invalid = { new string[] { null }, new string[] { "" }, new string[] { " x.y" }, new string[] { "x" }, new string[] { "x..y" }, new string[] { "x.y!" }, new string[] { "x.y", "X.Y" }, new string[] { "x." + Excluded }, new string[] { new string('a', 257) + ".b" } };
        foreach (string[] order in invalid) Reject(delegate { Make(0, false, order, Root, Root, Root); }, "invalid package");
        List<string> max = new List<string>();
        for (int i = 0; i < 4096; i++) max.Add("p.item" + i.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Check(Make(0, false, max, Root, Root, Root).PackageOrder.Count == 4096, "package maximum");
        max.Add("p.overflow");
        Reject(delegate { Make(0, false, max, Root, Root, Root); }, "package maximum exceeded");
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            Reject(delegate { Make(0, false, Packages, index == 0 ? null : Root, index == 1 ? null : Root, index == 2 ? null : Root); }, "null folder document");
        }
        string[] badXml = { "", " ", "<loadFolders/>", "<loadFolders><v1.6><li>/</li></v1.6></loadFolders>", FolderXml(""), FolderXml("<li></li>"), FolderXml("<li>../bad</li>"), FolderXml("<li>a//b</li>"), FolderXml("<li>a\\b</li>"), FolderXml("<li>/</li><li>/</li>"), FolderXml("<li>One</li><li>one</li>"), FolderXml("<li IfModActive=''>/</li>"), FolderXml("<li IfModActive='other.mod'>/</li>"), FolderXml("<li IfModActive='ludeon.rimworld." + Excluded + "'>/</li>"), FolderXml("<li>Compat/" + Excluded + "</li>"), FolderXml("<li Unknown='x'>/</li>"), FolderXml("<li><bad/></li>"), "<!DOCTYPE loadFolders [<!ENTITY x 'bad'>]>" + FolderXml("<li>&x;</li>"), FolderXml("<li>" + new string('x', 257) + "</li>") };
        foreach (string xml in badXml) Reject(delegate { Make(0, false, Packages, xml, Root, Root); }, "invalid load folder XML");
        ModLoadOrderDiagnosticsModel m = Make(0, false, Packages, Root, Root, Root);
        Reject(delegate { m.Rules(-1); }, "rule index below minimum");
        Reject(delegate { m.Rules(3); }, "rule index above maximum");
        Reject(delegate { m.ActiveFolders(-1); }, "active index below minimum");
        Reject(delegate { m.ActiveFolders(3); }, "active index above maximum");
        Reject(delegate { ModLoadOrderDiagnosticsModel.FromXml(null); }, "null snapshot");
        Reject(delegate { ModLoadOrderDiagnosticsModel.FromXml(""); }, "empty snapshot");
        Reject(delegate { ModLoadOrderDiagnosticsModel.FromXml("<!DOCTYPE diagnostic [<!ENTITY x 'bad'>]>" + m.ToXml()); }, "snapshot DTD");
        Reject(delegate { ModLoadOrderDiagnosticsModel.FromXml(m.ToXml().Replace("other.mod", "other.moe")); }, "stale digest");
    }
    private static void Mutations()
    {
        string xml = Make(3, true, Packages, AllFolders(), Root, Root).ToXml();
        RejectMutation(xml, "mask=\"3\"", "mask=\"16\"", "out of range mask");
        RejectMutation(xml, "mask=\"3\"", "mask=\"03\"", "noncanonical mask");
        RejectMutation(xml, "har=\"true\"", "har=\"TRUE\"", "invalid boolean");
        RejectMutation(xml, "<snapshot mask=", "<snapshot unexpected=\"1\" mask=", "extra snapshot attribute");
        RejectMutation(xml, "<packages>", "<packages extra=\"1\">", "extra packages attribute");
        RejectMutation(xml, "id=\"other.mod\"", "id=\"INHERITANCE.CORE\"", "duplicate package");
        RejectMutation(xml, "id=\"other.mod\"", "id=\"x." + Excluded + "\"", "excluded package");
        RejectMutation(xml, "id=\"other.mod\"", "id=\"Other.Mod\"", "noncanonical package");
        RejectMutation(xml, "<package id=\"other.mod\" />", "<package id=\"other.mod\"><extra /></package>", "nested package");
        RejectMutation(xml, "<module id=\"inheritance.core\">", "<module id=\"inheritance.world\">", "wrong module");
        RejectMutation(xml, "<module id=\"inheritance.core\">", "<wrong id=\"inheritance.core\">", "renamed module");
        RejectMutation(xml, "path=\"Common\"", "path=\"../bad\"", "invalid path");
        RejectMutation(xml, "path=\"Common\"", "path=\"/\"", "duplicate path");
        RejectMutation(xml, "condition=\"ludeon.rimworld.royalty\"", "condition=\"other.mod\"", "invalid condition");
        RejectMutation(xml, "<folder path=\"Common\" condition=\"\" />", "<folder path=\"Common\" condition=\"\"><extra /></folder>", "nested folder");
        RejectMutation(xml, "</packages>", "<extra /></packages>", "unexpected package element");
        RejectMutation(xml, "</snapshot>", "<extra /></snapshot>", "extra section");
        RejectMutation(xml, "<packages>", "<packages><!--comment-->", "noncanonical comment");
        string changed = Rehash(xml.Replace("mask=\"3\"", "mask=\"2\""));
        Check(ModLoadOrderDiagnosticsModel.FromXml(changed).DlcMask == 2, "valid rehashed changes are not authenticated");
    }
    public static int Main()
    {
        try { NormalCases(); InvalidCases(); Mutations(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch 151b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
