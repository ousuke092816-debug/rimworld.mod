using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class DefCrossReferenceIntegrityGraphModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (ArgumentException) { Check(true, name); } catch (FormatException) { Check(true, name); } catch (System.Xml.XmlException) { Check(true, name); } }
    static DefCrossReferenceIntegrityGraphModel Graph(DefGraphNode[] n, DefGraphReference[] r) { return new DefCrossReferenceIntegrityGraphModel(n, r); }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<graph", StringComparison.Ordinal); int end = xml.IndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start); byte[] hash;
        using (SHA256 s = SHA256.Create()) hash = s.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2"));
        return "<snapshot sha256=\"" + b + "\">" + payload + "</snapshot>";
    }
    public static int Main() {
        string[] dlcs = { "", "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string d in dlcs) { DefGraphNode n = new DefGraphNode("A", d); Check(n.Dlc == d && n.DefName == "A", "DLC " + d); }
        string[] badDlc = { "Anomaly", "royalty", "Core", " ", "Odyssey " };
        foreach (string d in badDlc) { string v = d; Reject(delegate { new DefGraphNode("A", v); }, "bad DLC " + v); }
        Reject(delegate { new DefGraphNode("A", null); }, "null DLC");
        string[] badNames = { "", " A", "A ", "A B", "A\tB", "A\nB", "A\0B", new string('x', 257), "\ud800" };
        foreach (string n in badNames) { string v = n; Reject(delegate { new DefGraphNode(v, ""); }, "bad name"); Reject(delegate { new DefGraphReference(v, "A"); }, "bad source"); Reject(delegate { new DefGraphReference("A", v); }, "bad target"); }
        Reject(delegate { new DefGraphNode(null, ""); }, "null name");
        Check(new DefGraphNode(new string('x', 256), "").DefName.Length == 256, "max name");
        DefGraphNode[] ns = { new DefGraphNode("D", "Odyssey"), new DefGraphNode("C", "Biotech"), new DefGraphNode("B", "Ideology"), new DefGraphNode("A", "Royalty"), new DefGraphNode("E", "") };
        DefGraphReference[] rs = { new DefGraphReference("C", "C"), new DefGraphReference("B", "A"), new DefGraphReference("A", "B"), new DefGraphReference("D", "missing") };
        DefCrossReferenceIntegrityGraphModel g = Graph(ns, rs);
        Check(g.Nodes.Count == 5 && g.Nodes[0].DefName == "A" && g.Nodes[4].DefName == "E", "sorted nodes");
        Check(g.References.Count == 4 && g.References[0].Source == "A", "sorted refs");
        Check(g.MissingReferences.Count == 1 && g.MissingReferences[0].Target == "missing", "missing");
        Check(g.CyclicNodes.Count == 3 && g.CyclicNodes[0] == "A" && g.CyclicNodes[1] == "B" && g.CyclicNodes[2] == "C", "cycles and self cycle");
        Check(g.IsolatedNodes.Count == 1 && g.IsolatedNodes[0] == "E", "isolated");
        Check(g.Digest.Length == 64 && g.Digest == g.Digest, "digest");
        string xml = g.ToXml(); DefCrossReferenceIntegrityGraphModel restored = DefCrossReferenceIntegrityGraphModel.FromXml(xml);
        Check(restored.ToXml() == xml && restored.Digest == g.Digest, "XML exact roundtrip");
        Check(restored.MissingReferences.Count == 1 && restored.CyclicNodes.Count == 3 && restored.IsolatedNodes.Count == 1, "derived roundtrip");
        DefCrossReferenceIntegrityGraphModel empty = Graph(new DefGraphNode[0], new DefGraphReference[0]);
        Check(empty.Nodes.Count == 0 && empty.References.Count == 0 && empty.CyclicNodes.Count == 0 && empty.IsolatedNodes.Count == 0, "empty graph");
        Check(DefCrossReferenceIntegrityGraphModel.FromXml(empty.ToXml()).ToXml() == empty.ToXml(), "empty roundtrip");
        Reject(delegate { Graph(null, rs); }, "null nodes"); Reject(delegate { Graph(ns, null); }, "null refs");
        Reject(delegate { Graph(new DefGraphNode[] { null }, new DefGraphReference[0]); }, "null node");
        Reject(delegate { Graph(ns, new DefGraphReference[] { null }); }, "null ref");
        Reject(delegate { Graph(new DefGraphNode[] { ns[0], ns[0] }, new DefGraphReference[0]); }, "duplicate node");
        Reject(delegate { Graph(ns, new DefGraphReference[] { rs[0], rs[0] }); }, "duplicate ref");
        Reject(delegate { Graph(ns, new DefGraphReference[] { new DefGraphReference("unknown", "A") }); }, "unknown source");
        Reject(delegate { DefCrossReferenceIntegrityGraphModel.FromXml(null); }, "null XML");
        Reject(delegate { DefCrossReferenceIntegrityGraphModel.FromXml(""); }, "empty XML");
        Reject(delegate { DefCrossReferenceIntegrityGraphModel.FromXml(xml.Replace("name=\"A\"", "name=\"Z\"")); }, "digest mismatch");
        string[] changes = { xml.Replace("version=\"1\"", "version=\"2\""), xml.Replace("dlc=\"Royalty\"", "dlc=\"Anomaly\""), xml.Replace("name=\"A\"", "name=\"\""), xml.Replace("<node ", "<bad "), xml.Replace("<reference ", "<bad "), xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\""), xml.Replace("dlc=\"Royalty\"", "dlc=\"Royalty\" extra=\"x\""), xml.Replace("source=\"A\"", "source=\"unknown\""), xml.Replace("name=\"B\"", "name=\"A\"") };
        foreach (string change in changes) { string mutated = Rehash(change); Reject(delegate { DefCrossReferenceIntegrityGraphModel.FromXml(mutated); }, "rehash invalid mutation"); }
        Reject(delegate { DefCrossReferenceIntegrityGraphModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
