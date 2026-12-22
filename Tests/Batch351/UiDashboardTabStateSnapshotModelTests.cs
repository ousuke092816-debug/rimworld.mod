using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class UiDashboardTabStateSnapshotModelTests
{
    private static int passed, failed;
    private static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    private static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    private static UiDashboardTabState State(string id, int scroll) { return new UiDashboardTabState(id, "tab", "filter", "selection", scroll); }
    private static UiDashboardTabStateSnapshotModel Model(string[] packs, params UiDashboardTabState[] states) { return new UiDashboardTabStateSnapshotModel(packs, states); }
    private static string Resign(string payload)
    {
        byte[] bytes;
        using (SHA256 hash = SHA256.Create()) bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder();
        foreach (byte x in bytes) b.Append(x.ToString("x2"));
        return "<dashboard digest=\"" + b + "\">" + payload + "</dashboard>";
    }
    public static int Main()
    {
        string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selected = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) selected.Add(packs[i]);
            UiDashboardTabStateSnapshotModel m = Model(selected.ToArray(), State("z", 1000000), State("a", 0));
            string xml = m.Serialize();
            UiDashboardTabStateSnapshotModel copy = UiDashboardTabStateSnapshotModel.Deserialize(xml);
            Check(copy.Serialize() == xml, "roundtrip " + mask);
            Check(copy.Digest() == m.Digest() && copy.Dlcs.Count == selected.Count && copy.States.Count == 2, "fields " + mask);
            Check(copy.States[0].Screen == "a" && copy.States[0].Scroll == 0 && copy.States[1].Screen == "z" && copy.States[1].Scroll == 1000000, "order " + mask);
            Check(copy.States[0].Tab == "tab" && copy.States[0].Filter == "filter" && copy.States[0].Selection == "selection", "state fields " + mask);
        }
        UiDashboardTabStateSnapshotModel model = Model(packs, State("screen", 100));
        string[] tabs = { "tab" }; string[] filters = { "filter", "fallback" }; string[] selections = { "selection", "other" };
        UiDashboardTabState restored = model.Restore("screen", tabs, filters, selections, "fallback", "other", 50);
        Check(restored.Tab == "tab" && restored.Filter == "filter" && restored.Selection == "selection" && restored.Scroll == 50, "restore clamp");
        restored = model.Restore("screen", tabs, new string[] { "fallback" }, new string[] { "other" }, "fallback", "other", 1000000);
        Check(restored.Filter == "fallback" && restored.Selection == "other" && restored.Scroll == 100, "fallback");
        Check(model.Restore("absent", tabs, filters, selections, "fallback", "other", 0) == null, "missing screen");
        Check(model.Restore("screen", new string[0], filters, selections, "fallback", "other", 0) == null, "missing tab");
        Check(State(new string('a', 128), 0).Screen.Length == 128, "key limit");
        Reject(delegate { State(new string('a', 129), 0); }, "long key");
        string[] bad = { null, "", " x", "x ", "a/b", "a b", "\u65e5" };
        foreach (string s in bad) { string value = s; Reject(delegate { State(value, 0); }, "bad key"); }
        Reject(delegate { new UiDashboardTabState("s", null, "f", "v", 0); }, "null tab");
        Reject(delegate { new UiDashboardTabState("s", "t", "", "v", 0); }, "empty filter");
        Reject(delegate { new UiDashboardTabState("s", "t", "f", "!", 0); }, "bad selection");
        Reject(delegate { State("s", -1); }, "negative scroll");
        Reject(delegate { State("s", 1000001); }, "large scroll");
        Reject(delegate { Model(null, State("s", 0)); }, "null dlcs");
        Reject(delegate { new UiDashboardTabStateSnapshotModel(packs, null); }, "null states");
        Reject(delegate { Model(new string[0]); }, "empty states");
        Reject(delegate { Model(new string[0], null); }, "null state");
        Reject(delegate { Model(new string[0], State("s", 0), State("s", 1)); }, "duplicate screen");
        Reject(delegate { Model(new string[] { "Royalty", "Royalty" }, State("s", 0)); }, "duplicate dlc");
        foreach (string p in new string[] { "Anomaly", "royalty", "", null, "Other" }) { string value = p; Reject(delegate { Model(new string[] { value }, State("s", 0)); }, "unsupported dlc"); }
        List<UiDashboardTabState> many = new List<UiDashboardTabState>();
        for (int i = 0; i < 1001; i++) many.Add(State("s" + i, 0));
        Check(new UiDashboardTabStateSnapshotModel(new string[0], many.GetRange(0, 1000)).States.Count == 1000, "1000 screens");
        Reject(delegate { new UiDashboardTabStateSnapshotModel(new string[0], many); }, "1001 screens");
        Reject(delegate { model.Restore("screen", null, filters, selections, "fallback", "other", 0); }, "null catalog");
        Reject(delegate { model.Restore("screen", tabs, filters, selections, "fallback", "other", -1); }, "negative max");
        Reject(delegate { model.Restore("screen", tabs, filters, selections, "fallback", "other", 1000001); }, "large max");
        Reject(delegate { model.Restore("screen", new string[] { "tab", "tab" }, filters, selections, "fallback", "other", 0); }, "duplicate catalog");
        Reject(delegate { model.Restore("screen", tabs, filters, selections, "missing", "other", 0); }, "missing fallback");
        string xml0 = model.Serialize();
        string payload = xml0.Substring(xml0.IndexOf("<snapshot", StringComparison.Ordinal));
        payload = payload.Substring(0, payload.Length - "</dashboard>".Length);
        string[] mutations = {
            payload.Replace("version=\"1\"", "version=\"2\""),
            payload.Replace("version=\"1\"", "version=\"1\" extra=\"x\""),
            payload.Replace("id=\"Biotech\"", "id=\"Anomaly\""),
            payload.Replace("id=\"Biotech\"", "id=\"Royalty\""),
            payload.Replace("tab=\"tab\"", "tab=\"bad value\""),
            payload.Replace("scroll=\"100\"", "scroll=\"-1\""),
            payload.Replace("scroll=\"100\"", "scroll=\"1000001\""),
            payload.Replace("scroll=\"100\"", "scroll=\"0100\""),
            payload.Replace("selection=\"selection\"", "other=\"selection\""),
            payload.Replace("<screen ", "<screen extra=\"x\" "),
            payload.Replace("<screen ", "<unknown "),
            payload.Replace("</snapshot>", "<unknown /></snapshot>"),
            payload.Replace("</snapshot>", "<!--x--></snapshot>"),
            payload.Replace("<dlc id=\"Biotech\" />", "<dlc id=\"Biotech\">x</dlc>"),
            payload.Replace("<dlc id=\"Biotech\" />", "") .Replace("<dlc id=\"Ideology\" />", "<dlc id=\"Ideology\" /><dlc id=\"Biotech\" />")
        };
        foreach (string changed in mutations) { string value = changed; Check(value != payload, "mutation applied"); Reject(delegate { UiDashboardTabStateSnapshotModel.Deserialize(Resign(value)); }, "resigned mutation"); }
        Reject(delegate { UiDashboardTabStateSnapshotModel.Deserialize(xml0.Replace("digest=\"", "digest=\"0")); }, "digest");
        Reject(delegate { UiDashboardTabStateSnapshotModel.Deserialize("<!DOCTYPE dashboard [<!ENTITY x 'x'>]>" + xml0); }, "DTD");
        Reject(delegate { UiDashboardTabStateSnapshotModel.Deserialize(null); }, "null XML");
        Reject(delegate { UiDashboardTabStateSnapshotModel.Deserialize(""); }, "empty XML");
        Reject(delegate { UiDashboardTabStateSnapshotModel.Deserialize(new string('x', 1000001)); }, "oversize XML");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
