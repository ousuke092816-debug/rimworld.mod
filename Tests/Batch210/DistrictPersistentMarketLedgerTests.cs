using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

internal static class DistrictPersistentMarketLedgerTests
{
    private static int passed;
    private static int failed;
    private static readonly string excluded = "Ano" + "maly";

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject(Action action, string name)
    {
        try { action(); failed++; Console.WriteLine("FAIL: accepted " + name); }
        catch (ArgumentException) { passed++; }
        catch (InvalidOperationException) { passed++; }
        catch (FormatException) { passed++; }
        catch (XmlException) { passed++; }
        catch (OverflowException) { passed++; }
        catch (NotSupportedException) { passed++; }
        catch (Exception ex) { failed++; Console.WriteLine("FAIL: " + name + " threw " + ex.GetType().Name); }
    }

    private static KeyValuePair<string, int> Pair(string key, int value)
    { return new KeyValuePair<string, int>(key, value); }

    private static DistrictPersistentMarketLedgerModel NewModel()
    {
        return new DistrictPersistentMarketLedgerModel("district", "Starmound", 10,
            new[] { Pair("wood", 8), Pair("food", 20) },
            new[] { Pair("wall", 100), Pair("door", 0) },
            new[] { "Royalty", "Ideology", "Biotech", "Odyssey" });
    }

    private static string ReplaceOnce(string source, string oldValue, string newValue)
    {
        int position = source.IndexOf(oldValue, StringComparison.Ordinal);
        if (position < 0) throw new InvalidOperationException("Missing mutation target: " + oldValue);
        return source.Substring(0, position) + newValue + source.Substring(position + oldValue.Length);
    }

    // Hash the mutated raw district element independently of the model's implementation.
    private static string Resign(string xml)
    {
        int start = xml.IndexOf("<district", StringComparison.Ordinal);
        int end = xml.IndexOf("</district>", StringComparison.Ordinal);
        if (start < 0 || end < start) throw new InvalidOperationException("Missing district payload");
        string payload = xml.Substring(start, end + "</district>".Length - start);
        byte[] bytes;
        using (SHA256 hash = SHA256.Create()) bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder digest = new StringBuilder();
        foreach (byte b in bytes) digest.Append(b.ToString("x2"));
        return "<ledger digest=\"" + digest.ToString() + "\">" + payload + "</ledger>";
    }

    private static void RejectMutation(string xml, string before, string after, string name)
    {
        string mutated = Resign(ReplaceOnce(xml, before, after));
        Reject(delegate { DistrictPersistentMarketLedgerModel.FromXml(mutated); }, name);
    }

    private static void Run()
    {
        DistrictPersistentMarketLedgerModel original = NewModel();
        Check(original.DistrictId == "district" && original.ControllerId == "Starmound", "initial identity");
        Check(original.Day == 10 && original.LastRefillDay == 10, "initial days");
        Check(!original.Visiting && !original.AtWar && !original.WarStartedDuringVisit && !original.ControllerChangedDuringVisit, "initial flags");
        Check(original.Stock["food"] == 20 && original.BuildingDamage["wall"] == 100, "initial values");
        Check(original.Dlc.Count == 4 && original.Dlc[0] == "Biotech" && original.Dlc[3] == "Royalty", "sorted dlc");
        Reject(delegate { original.Stock["food"] = 99; }, "stock read only");
        Reject(delegate { original.BuildingDamage["wall"] = 0; }, "damage read only");
        Reject(delegate { ((IList<string>)original.Dlc).Add("Odyssey"); }, "dlc read only");

        string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> chosen = new List<string>();
            for (int i = 0; i < packs.Length; i++) if ((mask & (1 << i)) != 0) chosen.Add(packs[i]);
            DistrictPersistentMarketLedgerModel m = new DistrictPersistentMarketLedgerModel("d", "c", 0,
                new KeyValuePair<string, int>[0], new KeyValuePair<string, int>[0], chosen);
            Check(m.Dlc.Count == chosen.Count, "subset count " + mask);
            Check(DistrictPersistentMarketLedgerModel.FromXml(m.ToXml()).ToXml() == m.ToXml(), "subset xml " + mask);
        }

        DistrictPersistentMarketLedgerModel visited = original.BeginVisit(10).SetStock(10, "food", 0).SetBuildingDamage(11, "door", 100);
        Check(original.Stock["food"] == 20 && original.BuildingDamage["door"] == 0 && !original.Visiting, "immutable snapshots");
        Check(visited.Stock["food"] == 0 && visited.BuildingDamage["door"] == 100, "consumption and damage");
        DistrictPersistentMarketLedgerModel alert = visited.Observe(12, "Irontree", true);
        Check(alert.Visiting && alert.AtWar && alert.WarStartedDuringVisit && alert.ControllerChangedDuringVisit, "both visit alerts");
        alert = alert.Observe(13, "Starmound", false);
        Check(!alert.AtWar && alert.WarStartedDuringVisit && alert.ControllerChangedDuringVisit, "alerts retained");
        DistrictPersistentMarketLedgerModel departed = alert.EndVisit(13);
        Check(!departed.Visiting && !departed.WarStartedDuringVisit && !departed.ControllerChangedDuringVisit, "end clears alerts");
        DistrictPersistentMarketLedgerModel revisit = departed.BeginVisit(14);
        Check(revisit.Stock["food"] == 0 && revisit.BuildingDamage["door"] == 100 && revisit.LastRefillDay == 10, "revisit preserves state");
        Reject(delegate { revisit.Refill(14, new[] { Pair("food", 1) }); }, "cooldown day four");
        DistrictPersistentMarketLedgerModel filled = revisit.Refill(15, new[] { Pair("food", 5), Pair("wood", 2) });
        Check(filled.Stock["food"] == 5 && filled.Stock["wood"] == 10 && filled.LastRefillDay == 15, "refill day five");
        Check(revisit.Stock["food"] == 0 && filled.BuildingDamage["door"] == 100, "refill isolated");
        Reject(delegate { filled.Refill(19, new[] { Pair("food", 1) }); }, "second cooldown");
        Check(filled.Refill(20, new[] { Pair("food", 1) }).Stock["food"] == 6, "second refill boundary");
        Check(original.Observe(10, "Forge", true).BeginVisit(10).Observe(10, "Forge", true).WarStartedDuringVisit == false, "war before visit");
        Check(!original.Observe(10, "Forge", true).ControllerChangedDuringVisit, "controller change outside visit");
        Check(original.BeginVisit(10).Observe(10, "Starmound", true).WarStartedDuringVisit, "war alert alone");
        Check(original.BeginVisit(10).Observe(10, "Forge", false).ControllerChangedDuringVisit, "controller alert alone");
        Check(original.SetBuildingDamage(10, "wall", 0).BuildingDamage["wall"] == 0, "repair boundary");
        Check(original.SetStock(10, "wood", 8).Stock["wood"] == 8, "unchanged stock");

        Reject(delegate { new DistrictPersistentMarketLedgerModel(null, "c", 0, new KeyValuePair<string, int>[0], new KeyValuePair<string, int>[0], new string[0]); }, "null id");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("", "c", 0, new KeyValuePair<string, int>[0], new KeyValuePair<string, int>[0], new string[0]); }, "empty id");
        Reject(delegate { new DistrictPersistentMarketLedgerModel(new string('a', 129), "c", 0, new KeyValuePair<string, int>[0], new KeyValuePair<string, int>[0], new string[0]); }, "long id");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("a b", "c", 0, new KeyValuePair<string, int>[0], new KeyValuePair<string, int>[0], new string[0]); }, "invalid id character");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", null, 0, new KeyValuePair<string, int>[0], new KeyValuePair<string, int>[0], new string[0]); }, "null controller");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", "c", -1, new KeyValuePair<string, int>[0], new KeyValuePair<string, int>[0], new string[0]); }, "negative day");
        Check(new DistrictPersistentMarketLedgerModel(new string('a', 128), "c", 0, new KeyValuePair<string, int>[0], new KeyValuePair<string, int>[0], new string[0]).DistrictId.Length == 128, "id max boundary");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", "c", 0, null, new KeyValuePair<string, int>[0], new string[0]); }, "null stock");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", "c", 0, new KeyValuePair<string, int>[0], null, new string[0]); }, "null buildings");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", "c", 0, new KeyValuePair<string, int>[0], new KeyValuePair<string, int>[0], null); }, "null dlc");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", "c", 0, new[] { Pair("x", -1) }, new KeyValuePair<string, int>[0], new string[0]); }, "negative initial stock");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", "c", 0, new[] { Pair("x", 0), Pair("x", 1) }, new KeyValuePair<string, int>[0], new string[0]); }, "duplicate stock");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", "c", 0, new KeyValuePair<string, int>[0], new[] { Pair("x", 0), Pair("x", 1) }, new string[0]); }, "duplicate buildings");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", "c", 0, new KeyValuePair<string, int>[0], new[] { Pair("x", 101) }, new string[0]); }, "damage above 100");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", "c", 0, new KeyValuePair<string, int>[0], new[] { Pair("x", -1) }, new string[0]); }, "negative damage");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", "c", 0, new KeyValuePair<string, int>[0], new KeyValuePair<string, int>[0], new[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", "c", 0, new KeyValuePair<string, int>[0], new KeyValuePair<string, int>[0], new[] { "royalty" }); }, "unknown dlc");
        Reject(delegate { new DistrictPersistentMarketLedgerModel(excluded, "c", 0, new KeyValuePair<string, int>[0], new KeyValuePair<string, int>[0], new string[0]); }, "excluded district");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", "c", 0, new[] { Pair("pre" + excluded.ToLowerInvariant(), 1) }, new KeyValuePair<string, int>[0], new string[0]); }, "excluded item");
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", "c", 0, new KeyValuePair<string, int>[0], new KeyValuePair<string, int>[0], new[] { excluded }); }, "excluded dlc");
        Reject(delegate { original.Observe(9, "Forge", false); }, "backwards observation");
        Reject(delegate { original.Observe(10, excluded, false); }, "excluded controller");
        Reject(delegate { original.BeginVisit(9); }, "backwards visit");
        Reject(delegate { original.EndVisit(10); }, "end absent visit");
        Reject(delegate { visited.BeginVisit(11); }, "begin active visit");
        Reject(delegate { original.SetStock(10, "food", -1); }, "negative remaining");
        Reject(delegate { original.SetStock(10, "food", 21); }, "increase without refill");
        Reject(delegate { original.SetStock(10, "unknown", 0); }, "unknown item");
        Reject(delegate { original.SetStock(9, "food", 0); }, "backwards stock");
        Reject(delegate { original.SetBuildingDamage(10, "door", 101); }, "damage update high");
        Reject(delegate { original.SetBuildingDamage(10, "door", -1); }, "damage update low");
        Reject(delegate { original.SetBuildingDamage(10, "unknown", 0); }, "unknown building");
        Reject(delegate { original.SetBuildingDamage(9, "door", 0); }, "backwards damage");
        Reject(delegate { original.Refill(15, null); }, "null refill");
        Reject(delegate { original.Refill(15, new KeyValuePair<string, int>[0]); }, "empty refill");
        Reject(delegate { original.Refill(15, new[] { Pair("food", 0) }); }, "zero refill");
        Reject(delegate { original.Refill(15, new[] { Pair("food", -1) }); }, "negative refill");
        Reject(delegate { original.Refill(15, new[] { Pair("other", 1) }); }, "unknown refill item");
        Reject(delegate { original.Refill(15, new[] { Pair("food", 1), Pair("food", 1) }); }, "duplicate refill");
        DistrictPersistentMarketLedgerModel max = new DistrictPersistentMarketLedgerModel("d", "c", 0, new[] { Pair("x", int.MaxValue) }, new KeyValuePair<string, int>[0], new string[0]);
        Reject(delegate { max.Refill(5, new[] { Pair("x", 1) }); }, "refill overflow");
        Check(max.SetStock(int.MaxValue, "x", 0).Day == int.MaxValue, "maximum day");
        DistrictPersistentMarketLedgerModel zero = max.SetStock(0, "x", 0);
        Check(zero.Refill(int.MaxValue, new[] { Pair("x", 1) }).Stock["x"] == 1, "maximum day cooldown arithmetic");
        List<KeyValuePair<string, int>> many = new List<KeyValuePair<string, int>>();
        for (int i = 0; i < 10000; i++) many.Add(Pair("i" + i, 0));
        Check(new DistrictPersistentMarketLedgerModel("d", "c", 0, many, new KeyValuePair<string, int>[0], new string[0]).Stock.Count == 10000, "maximum entries");
        many.Add(Pair("extra", 0));
        Reject(delegate { new DistrictPersistentMarketLedgerModel("d", "c", 0, many, new KeyValuePair<string, int>[0], new string[0]); }, "too many entries");

        string xml = original.ToXml();
        DistrictPersistentMarketLedgerModel restored = DistrictPersistentMarketLedgerModel.FromXml(xml);
        Check(restored.ToXml() == xml && restored.Digest == original.Digest, "byte exact xml round trip");
        Check(restored.Stock["food"] == 20 && restored.Stock["wood"] == 8 && restored.BuildingDamage["door"] == 0 && restored.BuildingDamage["wall"] == 100, "all round trip entries");
        string activeXml = alert.ToXml();
        DistrictPersistentMarketLedgerModel activeRestored = DistrictPersistentMarketLedgerModel.FromXml(activeXml);
        Check(activeRestored.ToXml() == activeXml && activeRestored.Visiting && activeRestored.WarStartedDuringVisit && activeRestored.ControllerChangedDuringVisit, "active alerts round trip");
        Check(DistrictPersistentMarketLedgerModel.FromXml(filled.ToXml()).ToXml() == filled.ToXml(), "refilled state round trip");
        Reject(delegate { DistrictPersistentMarketLedgerModel.FromXml(null); }, "null xml");
        Reject(delegate { DistrictPersistentMarketLedgerModel.FromXml(""); }, "empty xml");
        Reject(delegate { DistrictPersistentMarketLedgerModel.FromXml(new string('x', 4000001)); }, "xml length limit");
        Reject(delegate { DistrictPersistentMarketLedgerModel.FromXml(ReplaceOnce(xml, "count=\"20\"", "count=\"19\"")); }, "stale digest");
        Reject(delegate { DistrictPersistentMarketLedgerModel.FromXml(ReplaceOnce(xml, "<ledger", "<other")); }, "invalid root");
        Reject(delegate { DistrictPersistentMarketLedgerModel.FromXml("<!DOCTYPE ledger [<!ENTITY x 'bad'>]>" + xml); }, "DTD injection");
        Reject(delegate { DistrictPersistentMarketLedgerModel.FromXml("<!DOCTYPE ledger SYSTEM 'file:///nonexistent'>" + xml); }, "external DTD injection");
        RejectMutation(xml, "day=\"10\"", "day=\"-1\"", "negative xml day");
        RejectMutation(xml, "day=\"10\"", "day=\"010\"", "noncanonical day");
        RejectMutation(xml, "refill=\"10\"", "refill=\"11\"", "future refill");
        RejectMutation(xml, "visiting=\"0\"", "visiting=\"2\"", "invalid flag");
        RejectMutation(xml, "warStarted=\"0\"", "warStarted=\"1\"", "alert without visit");
        RejectMutation(xml, "controllerChanged=\"0\"", "controllerChanged=\"1\"", "controller alert without visit");
        RejectMutation(xml, "id=\"district\"", "id=\"\"", "empty xml id");
        RejectMutation(xml, "controller=\"Starmound\"", "controller=\"" + excluded + "\"", "excluded xml controller");
        RejectMutation(xml, "count=\"20\"", "count=\"-1\"", "negative xml stock");
        RejectMutation(xml, "damage=\"100\"", "damage=\"101\"", "xml damage range");
        RejectMutation(xml, "<pack id=\"Royalty\" />", "<pack id=\"" + excluded + "\" />", "excluded xml pack");
        RejectMutation(xml, "<pack id=\"Royalty\" />", "<pack id=\"Biotech\" />", "duplicate xml pack");
        RejectMutation(xml, "<item id=\"wood\" count=\"8\" />", "<item id=\"food\" count=\"8\" />", "duplicate xml item");
        RejectMutation(xml, "<building id=\"wall\" damage=\"100\" />", "<building id=\"door\" damage=\"100\" />", "duplicate xml building");
        RejectMutation(xml, "<stock>", "<stock extra=\"x\">", "unknown container attribute");
        RejectMutation(xml, "<stock>", "<stock><unexpected />", "unknown stock element");
        RejectMutation(xml, "<dlc>", "<dlc><pack id=\"Biotech\" />", "extra pack element");
        RejectMutation(xml, "<buildings>", "<buildings><unexpected />", "unknown building element");
        RejectMutation(xml, "<district ", "<district extra=\"x\" ", "unknown district attribute");
        RejectMutation(xml, "</district>", "<extra /></district>", "unknown district element");
        RejectMutation(xml, "<item id=\"food\" count=\"20\" />", "<item count=\"20\" id=\"food\" />", "noncanonical attribute order");
        RejectMutation(xml, "<item id=\"food\" count=\"20\" />", "<item id=\"food\" count=\"20\"></item>", "noncanonical element spelling");
        RejectMutation(xml, " id=\"district\"", "", "missing id attribute");
        RejectMutation(xml, "<stock>", "<stock>text", "unexpected text");
        string validChanged = Resign(ReplaceOnce(xml, "count=\"20\"", "count=\"19\""));
        Check(DistrictPersistentMarketLedgerModel.FromXml(validChanged).Stock["food"] == 19, "valid changed state accepted with recomputed digest");
    }

    public static int Main()
    {
        try { Run(); }
        catch (Exception ex) { failed++; Console.WriteLine("FAIL: unexpected " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
