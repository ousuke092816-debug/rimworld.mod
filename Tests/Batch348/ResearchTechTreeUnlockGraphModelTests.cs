using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

public static class ResearchTechTreeUnlockGraphModelTests
{
    static int passed, failed;
    static string[] Empty = new string[0];
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static ResearchTechTreeNode Node(string id, string culture, string dlc, double bonus, params string[] prerequisites) { return new ResearchTechTreeNode(id, culture, dlc, bonus, prerequisites); }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<graph", StringComparison.Ordinal); int end = xml.IndexOf("</graph>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end + 8 - start); byte[] bytes;
        using (SHA256 hash = SHA256.Create()) bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder digest = new StringBuilder(); foreach (byte b in bytes) digest.Append(b.ToString("x2"));
        return "<snapshot sha256=\"" + digest + "\">" + payload + "</snapshot>";
    }
    public static int Main() {
        string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string c in cultures) { ResearchTechTreeNode n = Node("x", c, null, 0); Check(n.Culture == c, "culture " + c); }
        foreach (string d in dlcs) { ResearchTechTreeUnlockGraphModel one = new ResearchTechTreeUnlockGraphModel(new[] { Node("x", "Forge", d, 10) }); Check(!one.CanUnlock("x", Empty, Empty), "disabled " + d); Check(one.CanUnlock("x", Empty, new[] { d }), "enabled " + d); }
        ResearchTechTreeUnlockGraphModel g = new ResearchTechTreeUnlockGraphModel(new[] { Node("b", "Forge", "Royalty", 0.5, "a"), Node("a", "Starmound", null, 0) });
        Check(g.Nodes[0].Id == "a" && g.Nodes[1].Id == "b", "sorted nodes");
        Check(g.CanUnlock("a", Empty, Empty), "root"); Check(!g.CanUnlock("b", Empty, new[] { "Royalty" }), "prerequisite");
        Check(g.CanUnlock("b", new[] { "a" }, new[] { "Royalty" }), "unlock"); Check(!g.CanUnlock("a", new[] { "a" }, Empty), "completed");
        Check(g.ResearchSpeed("b", "Forge", 2) == 3, "bonus"); Check(g.ResearchSpeed("b", "Irontree", 2) == 2, "other culture"); Check(g.ResearchSpeed("b", "Forge", 0) == 0, "zero speed");
        Check(Node("n", "Forge", null, 10).Bonus == 10, "max bonus");
        Reject(delegate { Node(null, "Forge", null, 0); }, "null id"); Reject(delegate { Node(" ", "Forge", null, 0); }, "blank id"); Reject(delegate { Node(" x", "Forge", null, 0); }, "trim id");
        Reject(delegate { Node("x", "Unknown", null, 0); }, "culture"); Reject(delegate { Node("x", "Forge", "Anomaly", 0); }, "excluded dlc");
        foreach (double v in new[] { -1.0, 10.01, Double.NaN, Double.PositiveInfinity }) { double value = v; Reject(delegate { Node("x", "Forge", null, value); }, "invalid bonus"); }
        Reject(delegate { new ResearchTechTreeNode("x", "Forge", null, 0, null); }, "null prerequisites"); Reject(delegate { Node("x", "Forge", null, 0, "a", "a"); }, "duplicate prerequisite");
        Reject(delegate { new ResearchTechTreeUnlockGraphModel(null); }, "null graph"); Reject(delegate { new ResearchTechTreeUnlockGraphModel(new ResearchTechTreeNode[] { null }); }, "null node");
        Reject(delegate { new ResearchTechTreeUnlockGraphModel(new[] { Node("x", "Forge", null, 0), Node("x", "Forge", null, 0) }); }, "duplicate node");
        Reject(delegate { new ResearchTechTreeUnlockGraphModel(new[] { Node("x", "Forge", null, 0, "missing") }); }, "missing prerequisite");
        Reject(delegate { new ResearchTechTreeUnlockGraphModel(new[] { Node("x", "Forge", null, 0, "y"), Node("y", "Forge", null, 0, "x") }); }, "cycle");
        Reject(delegate { g.CanUnlock("unknown", Empty, Empty); }, "unknown target"); Reject(delegate { g.CanUnlock("a", null, Empty); }, "null completed"); Reject(delegate { g.CanUnlock("a", Empty, null); }, "null dlcs");
        Reject(delegate { g.CanUnlock("a", new[] { "a", "a" }, Empty); }, "duplicate completed"); Reject(delegate { g.CanUnlock("a", new[] { "unknown" }, Empty); }, "unknown completed");
        Reject(delegate { g.CanUnlock("a", Empty, new[] { "Anomaly" }); }, "excluded enabled dlc"); Reject(delegate { g.CanUnlock("a", Empty, new[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { g.CanUnlock("a", new[] { "b" }, new[] { "Royalty" }); }, "incomplete closure"); Reject(delegate { g.CanUnlock("a", new[] { "a", "b" }, Empty); }, "unavailable completed dlc");
        Reject(delegate { g.ResearchSpeed("a", "Forge", -1); }, "negative speed"); Reject(delegate { g.ResearchSpeed("a", "Forge", Double.NaN); }, "nan speed"); Reject(delegate { g.ResearchSpeed("b", "Forge", Double.MaxValue); }, "overflow speed");
        string xml = g.ToXml(); ResearchTechTreeUnlockGraphModel restored = ResearchTechTreeUnlockGraphModel.FromXml(xml);
        Check(restored.ToXml() == xml, "exact roundtrip"); Check(restored.Digest() == g.Digest(), "digest roundtrip"); Check(restored.Nodes[1].Prerequisites[0] == "a", "prerequisite roundtrip");
        Reject(delegate { ResearchTechTreeUnlockGraphModel.FromXml(null); }, "null xml"); Reject(delegate { ResearchTechTreeUnlockGraphModel.FromXml(xml.Replace("Forge", "Irontree")); }, "digest mismatch");
        string[] mutations = { xml.Replace("culture=\"Forge\"", "culture=\"Unknown\""), xml.Replace("dlc=\"Royalty\"", "dlc=\"Anomaly\""), xml.Replace("bonus=\"0.5\"", "bonus=\"11\""), xml.Replace("<requires id=\"a\"", "<requires extra=\"x\" id=\"a\""), xml.Replace("<graph>", "<graph extra=\"x\">"), xml.Replace("<requires id=\"a\" />", "<requires id=\"missing\" />") };
        foreach (string mutation in mutations) { string changed = mutation; Check(changed != xml, "mutation applied"); Reject(delegate { ResearchTechTreeUnlockGraphModel.FromXml(Rehash(changed)); }, "rehashed invalid xml"); }
        Reject(delegate { ResearchTechTreeUnlockGraphModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'bad'>]>" + xml); }, "DTD");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
