using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class Research18TrackDependencyDagModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (ArgumentException) { Check(true, name); } catch (FormatException) { Check(true, name); } catch (System.Xml.XmlException) { Check(true, name); } }
    static Research18Node[] Nodes() {
        Research18Node[] n = new Research18Node[18];
        string[] dlc = { "None", "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int i = 0; i < 18; i++) n[i] = new Research18Node(i, "N" + i, dlc[i % 5], i == 0 ? new int[0] : new int[] { i - 1 });
        return n;
    }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<research18", StringComparison.Ordinal);
        int end = xml.IndexOf("</research18>", StringComparison.Ordinal) + "</research18>".Length;
        string payload = xml.Substring(start, end - start);
        StringBuilder b = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte v in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) b.Append(v.ToString("x2"));
        int pos = xml.IndexOf("sha256=\"", StringComparison.Ordinal) + 8;
        return xml.Substring(0, pos) + b.ToString() + xml.Substring(pos + 64);
    }
    public static int Main() {
        Research18Node[] n = Nodes();
        Research18TrackDependencyDagModel m = new Research18TrackDependencyDagModel(n);
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        List<int> done = new List<int>();
        for (int i = 0; i < 18; i++) {
            Check(m.Nodes[i].Slot == i, "slot " + i);
            Check(m.CanResearch(i, done, all), "available " + i);
            done.Add(i);
            Check(!m.CanResearch(i, done, all), "completed " + i);
        }
        Check(!m.CanResearch(1, new int[0], all), "missing prerequisite");
        Check(!m.CanResearch(1, new int[] { 0 }, new string[0]), "missing DLC");
        Check(m.CanResearch(0, new int[0], new string[0]), "base research");
        Research18Node sorted = new Research18Node(17, "A_09", "None", new int[] { 4, 1, 3 });
        Check(sorted.Prerequisites[0] == 1 && sorted.Prerequisites[2] == 4, "sorted dependencies");
        Reject(delegate { new Research18Node(-1, "a", "None", new int[0]); }, "negative slot");
        Reject(delegate { new Research18Node(18, "a", "None", new int[0]); }, "high slot");
        Reject(delegate { new Research18Node(0, null, "None", new int[0]); }, "null id");
        Reject(delegate { new Research18Node(0, "a-b", "None", new int[0]); }, "invalid id");
        Reject(delegate { new Research18Node(0, "a", null, new int[0]); }, "null dlc");
        Reject(delegate { new Research18Node(0, "a", "Anomaly", new int[0]); }, "Anomaly");
        Reject(delegate { new Research18Node(0, "a", "None", null); }, "null prerequisites");
        Reject(delegate { new Research18Node(0, "a", "None", new int[] { -1 }); }, "negative prerequisite");
        Reject(delegate { new Research18Node(0, "a", "None", new int[] { 18 }); }, "high prerequisite");
        Reject(delegate { new Research18Node(0, "a", "None", new int[] { 1, 1 }); }, "duplicate prerequisite");
        Reject(delegate { new Research18TrackDependencyDagModel(null); }, "null graph");
        Reject(delegate { new Research18TrackDependencyDagModel(new Research18Node[0]); }, "missing nodes");
        Research18Node[] dup = Nodes(); dup[1] = dup[0];
        Reject(delegate { new Research18TrackDependencyDagModel(dup); }, "duplicate slot");
        Research18Node[] id = Nodes(); id[1] = new Research18Node(1, "N0", "None", new int[0]);
        Reject(delegate { new Research18TrackDependencyDagModel(id); }, "duplicate id");
        Research18Node[] cycle = Nodes(); cycle[0] = new Research18Node(0, "N0", "None", new int[] { 17 });
        Reject(delegate { new Research18TrackDependencyDagModel(cycle); }, "cycle");
        Reject(delegate { m.CanResearch(-1, done, all); }, "query low");
        Reject(delegate { m.CanResearch(18, done, all); }, "query high");
        Reject(delegate { m.CanResearch(0, null, all); }, "null completed");
        Reject(delegate { m.CanResearch(0, done, null); }, "null enabled");
        Reject(delegate { m.CanResearch(0, new int[0], new string[] { "Anomaly" }); }, "enabled Anomaly");
        Reject(delegate { m.CanResearch(0, new int[0], new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { m.CanResearch(0, new int[] { 0, 0 }, all); }, "duplicate completed");
        Reject(delegate { m.CanResearch(0, new int[] { 18 }, all); }, "completed high");
        Reject(delegate { m.CanResearch(0, new int[] { 1 }, all); }, "unclosed completed");
        Reject(delegate { m.CanResearch(0, new int[] { 0, 1 }, new string[0]); }, "unavailable completed");
        string xml = m.ToXml();
        Research18TrackDependencyDagModel round = Research18TrackDependencyDagModel.FromXml(xml);
        Check(round.ToXml() == xml, "XML exact roundtrip");
        Check(round.Digest() == m.Digest(), "digest roundtrip");
        for (int i = 0; i < 18; i++) Check(round.Nodes[i].Id == n[i].Id && round.Nodes[i].RequiredDlc == n[i].RequiredDlc && round.Nodes[i].Prerequisites.Count == n[i].Prerequisites.Count && (i == 0 || round.Nodes[i].Prerequisites[0] == i - 1), "roundtrip fields " + i);
        Reject(delegate { Research18TrackDependencyDagModel.FromXml(xml.Replace("id=\"N0\"", "id=\"changed\"")); }, "digest mismatch");
        string[] mutations = {
            xml.Replace("<research18>", "<research18 extra=\"x\">"),
            xml.Replace("id=\"N0\"", "id=\"N0\" extra=\"x\""),
            xml.Replace("id=\"N0\"", "id=\"bad-id\""),
            xml.Replace("dlc=\"Royalty\"", "dlc=\"Anomaly\""),
            xml.Replace("slot=\"0\" id=", "slot=\"00\" id="),
            xml.Replace("slot=\"1\" id=", "slot=\"0\" id="),
            xml.Replace("<requires slot=\"0\" />", "<requires slot=\"0\" extra=\"x\" />"),
            xml.Replace("<requires slot=\"0\" />", "<requires slot=\"0\">x</requires>"),
            xml.Replace("<requires slot=\"0\" />", "<requires slot=\"1\" />"),
            xml.Replace("<requires slot=\"0\" />", "<unknown slot=\"0\" />")
        };
        for (int i = 0; i < mutations.Length; i++) { string changed = Rehash(mutations[i]); Check(changed != xml, "mutation applied " + i); Reject(delegate { Research18TrackDependencyDagModel.FromXml(changed); }, "rehashed mutation " + i); }
        Reject(delegate { Research18TrackDependencyDagModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'test'>]>" + xml); }, "DTD");
        Reject(delegate { Research18TrackDependencyDagModel.FromXml(null); }, "null XML");
        Console.WriteLine("passed={0} failed={1}", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}

