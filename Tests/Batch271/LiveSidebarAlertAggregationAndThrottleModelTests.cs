using System;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Inheritance.Colony;

public static class LiveSidebarAlertAggregationAndThrottleModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action a, string name) { try { a(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static string Rehash(string xml) {
        string unsigned = Regex.Replace(xml, " sha256=\"[0-9a-f]+\"", "");
        string hash;
        using (SHA256 h = SHA256.Create()) { byte[] b = h.ComputeHash(Encoding.UTF8.GetBytes(unsigned)); StringBuilder s = new StringBuilder(); foreach (byte x in b) s.Append(x.ToString("x2")); hash = s.ToString(); }
        return unsigned.Replace("<sidebarAlerts version=\"1\" tick=\"120\"", "<sidebarAlerts version=\"1\" tick=\"120\" sha256=\"" + hash + "\"");
    }
    static IEnumerable<SidebarAlertItem> Items(SidebarAlertKind kind) { return new SidebarAlertItem[] { new SidebarAlertItem("z", "last"), new SidebarAlertItem("a", "first & <\"\nend") }; }
    public static int Main() {
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<string> selected = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) selected.Add(dlcs[i]);
            LiveSidebarAlertAggregationAndThrottleModel m = new LiveSidebarAlertAggregationAndThrottleModel(selected);
            int calls = 0; Func<SidebarAlertKind, IEnumerable<SidebarAlertItem>> p = delegate(SidebarAlertKind k) { calls++; return Items(k); };
            SidebarAlertSnapshot s = m.Refresh(0, p); Check(calls == 5 && s.Groups.Count == 5 && s.Dlcs.Count == selected.Count, "initial " + mask);
            SidebarAlertKind[] order = { SidebarAlertKind.Siege, SidebarAlertKind.Crisis, SidebarAlertKind.Food, SidebarAlertKind.Quest, SidebarAlertKind.Dividend };
            for (int i = 0; i < 5; i++) { SidebarAlertGroup g = s.Groups[i]; Check(g.Kind == order[i] && g.Count == 2 && g.Active && !g.Failed && g.Items[0].Id == "a" && g.CheckedTick == 0, "group " + mask + "/" + i); }
            m.Refresh(59, p); Check(calls == 5, "cache 59"); m.Refresh(60, p); Check(calls == 10, "cache 60"); m.Refresh(59, p); Check(calls == 15, "backwards");
            s = m.Refresh(120, p); string xml = SidebarAlertSnapshotXml.Serialize(s); SidebarAlertSnapshot copy = SidebarAlertSnapshotXml.Deserialize(xml);
            Check(SidebarAlertSnapshotXml.Serialize(copy) == xml && copy.Tick == s.Tick && copy.Dlcs.Count == s.Dlcs.Count, "roundtrip");
            for (int i = 0; i < s.Dlcs.Count; i++) Check(copy.Dlcs[i] == s.Dlcs[i], "dlc roundtrip");
            for (int i = 0; i < 5; i++) { SidebarAlertGroup a = s.Groups[i], b = copy.Groups[i]; Check(a.Kind == b.Kind && a.Priority == b.Priority && a.CheckedTick == b.CheckedTick && a.Failed == b.Failed && a.Active == b.Active && a.Count == b.Count, "group roundtrip"); for (int j = 0; j < a.Count; j++) Check(a.Items[j].Id == b.Items[j].Id && a.Items[j].Text == b.Items[j].Text, "item roundtrip"); }
        }
        Reject(delegate { new LiveSidebarAlertAggregationAndThrottleModel(new string[] { "Anomaly" }); }, "Anomaly");
        Reject(delegate { new LiveSidebarAlertAggregationAndThrottleModel(new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { new SidebarAlertItem(" ", "x"); }, "blank id"); Reject(delegate { new SidebarAlertItem("x", " bad "); }, "trim"); Reject(delegate { new SidebarAlertItem("x", "\u0001"); }, "xml char");
        Reject(delegate { new SidebarAlertGroup((SidebarAlertKind)99, 0, false, new SidebarAlertItem[0]); }, "kind");
        Reject(delegate { new SidebarAlertGroup(SidebarAlertKind.Siege, -1, false, new SidebarAlertItem[0]); }, "tick");
        Reject(delegate { new SidebarAlertGroup(SidebarAlertKind.Siege, 0, false, new SidebarAlertItem[] { new SidebarAlertItem("a", "a"), new SidebarAlertItem("a", "b") }); }, "duplicate id");
        Reject(delegate { new SidebarAlertGroup(SidebarAlertKind.Siege, 0, true, Items(SidebarAlertKind.Siege)); }, "failed with items");
        LiveSidebarAlertAggregationAndThrottleModel model = new LiveSidebarAlertAggregationAndThrottleModel(new string[0]);
        int n = 0; SidebarAlertSnapshot first = model.Refresh(0, delegate(SidebarAlertKind k) { n++; if (k == SidebarAlertKind.Siege) throw new InvalidOperationException(); return new SidebarAlertItem[0]; });
        Check(first.Groups[0].Failed && !first.Groups[0].Active && n == 5, "provider failure"); model.Refresh(59, delegate(SidebarAlertKind k) { n++; return Items(k); }); Check(n == 5, "failure cached");
        model.Refresh(60, delegate(SidebarAlertKind k) { n++; return Items(k); }); Check(n == 10 && !model.Current.Groups[0].Failed, "failure recovery");
        SidebarAlertSnapshot prior = model.Current; Reject(delegate { model.Refresh(120, delegate(SidebarAlertKind k) { return null; }); }, "null provider result"); Check(Object.ReferenceEquals(prior, model.Current), "atomic validation");
        Reject(delegate { model.Refresh(-1, Items); }, "negative refresh"); Reject(delegate { model.Refresh(120, null); }, "null provider");
        string valid = SidebarAlertSnapshotXml.Serialize(model.Refresh(120, Items));
        Reject(delegate { SidebarAlertSnapshotXml.Deserialize(valid.Replace("first", "other")); }, "digest mismatch");
        string[] mutations = { valid.Replace("version=\"1\"", "version=\"2\""), valid.Replace("kind=\"Siege\"", "kind=\"Unknown\""), valid.Replace("checkedTick=\"120\"", "checkedTick=\"121\""), valid.Replace("failed=\"false\"", "failed=\"true\""), valid.Replace("<groups>", "<groups extra=\"x\">"), valid.Replace("<item ", "<unknown "), valid.Replace("<dlcs />", "<dlcs><dlc name=\"Anomaly\" /></dlcs>"), valid.Replace("id=\"z\"", "id=\"a\"") };
        for (int i = 0; i < mutations.Length; i++) { string bad = Rehash(mutations[i]); Reject(delegate { SidebarAlertSnapshotXml.Deserialize(bad); }, "rehashed mutation " + i); }
        Reject(delegate { SidebarAlertSnapshotXml.Deserialize("<!DOCTYPE sidebarAlerts [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + valid); }, "DTD");
        Console.WriteLine("passed={0} failed={1}", passed, failed); return failed == 0 ? 0 : 1;
    }
}

