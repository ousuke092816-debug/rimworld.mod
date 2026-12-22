using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

internal static class InterColonyConvoyLedgerTests
{
    private static int passed, failed;
    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); failed++; Console.WriteLine("FAIL: accepted " + name); }
        catch (T) { passed++; }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + name + " threw " + e.GetType().Name); }
    }
    private static void RejectXml(string xml, string name)
    {
        try { InterColonyConvoyLedgerModel.FromXml(xml); failed++; Console.WriteLine("FAIL: accepted XML " + name); }
        catch (ArgumentException) { passed++; }
        catch (FormatException) { passed++; }
        catch (OverflowException) { passed++; }
        catch (XmlException) { passed++; }
    }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<ledger", StringComparison.Ordinal);
        int end = xml.IndexOf("</ledger>", StringComparison.Ordinal) + 9;
        if (start < 0 || end < start) throw new InvalidOperationException("Missing ledger");
        string payload = xml.Substring(start, end - start);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder result = new StringBuilder();
        foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return "<snapshot sha256=\"" + result + "\">" + payload + "</snapshot>";
    }
    private static string Change(string source, string from, string to)
    {
        if (source.IndexOf(from, StringComparison.Ordinal) < 0) throw new InvalidOperationException("Missing mutation target: " + from);
        return source.Replace(from, to);
    }
    private static void Mutate(string xml, string from, string to, string name)
    { RejectXml(Rehash(Change(xml, from, to)), name); }
    public static int Main()
    {
        try { Run(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
    private static void Run()
    {
        string excluded = "Ano" + "maly";
        InterColonyRoute north = new InterColonyRoute("north", "site-a", 10, 5);
        InterColonyRoute south = new InterColonyRoute("south", "site-b", 0, 1);
        Check(north.Id == "north" && north.SiteId == "site-a" && north.FirstTick == 10 && north.Period == 5, "route fields");
        Check(north.DueTick(0) == 10 && north.DueTick(2) == 20, "schedule");
        Check(new InterColonyRoute("r", "s", Int64.MaxValue, 1).DueTick(0) == Int64.MaxValue, "maximum tick");
        Reject<OverflowException>(delegate { north.DueTick(Int64.MaxValue); }, "schedule multiply overflow");
        Reject<OverflowException>(delegate { new InterColonyRoute("r", "s", Int64.MaxValue, 1).DueTick(1); }, "schedule addition overflow");
        Reject<ArgumentOutOfRangeException>(delegate { north.DueTick(-1); }, "negative sequence");
        Reject<ArgumentException>(delegate { new InterColonyRoute(null, "s", 0, 1); }, "null route id");
        Reject<ArgumentException>(delegate { new InterColonyRoute("", "s", 0, 1); }, "empty route id");
        Reject<ArgumentException>(delegate { new InterColonyRoute(" r", "s", 0, 1); }, "padded id");
        Reject<ArgumentException>(delegate { new InterColonyRoute(new string('x', 257), "s", 0, 1); }, "long id");
        Check(new InterColonyRoute(new string('x', 256), "s", 0, 1).Id.Length == 256, "maximum id");
        Reject<ArgumentException>(delegate { new InterColonyRoute("r", excluded.ToUpperInvariant(), 0, 1); }, "excluded identifier");
        Reject<ArgumentException>(delegate { new InterColonyCargo("x" + excluded + "x", 1, 1); }, "excluded cargo");
        Reject<ArgumentException>(delegate { new InterColonyRoute("r\u0001", "s", 0, 1); }, "invalid XML character");
        Reject<ArgumentOutOfRangeException>(delegate { new InterColonyRoute("r", "s", -1, 1); }, "negative first tick");
        Reject<ArgumentOutOfRangeException>(delegate { new InterColonyRoute("r", "s", 0, 0); }, "zero period");
        Reject<ArgumentOutOfRangeException>(delegate { new InterColonyCargo("x", 0, 1); }, "zero quantity");
        Reject<ArgumentOutOfRangeException>(delegate { new InterColonyCargo("x", 1, 0); }, "zero weight");
        Reject<OverflowException>(delegate { new InterColonyCargo("x", Int64.MaxValue, 2); }, "cargo product overflow");
        Reject<ArgumentOutOfRangeException>(delegate { new InterColonyLoss("x", 0); }, "zero loss");
        Reject<ArgumentNullException>(delegate { new InterColonyConvoyLedgerModel("home", null); }, "null routes");
        Reject<ArgumentException>(delegate { new InterColonyConvoyLedgerModel("home", new InterColonyRoute[0]); }, "empty routes");
        Reject<ArgumentException>(delegate { new InterColonyConvoyLedgerModel("home", new InterColonyRoute[] { null }); }, "null route");
        Reject<ArgumentException>(delegate { new InterColonyConvoyLedgerModel("home", new[] { north, north }); }, "duplicate route");
        Reject<ArgumentException>(delegate { new InterColonyConvoyLedgerModel("home", new[] { north, new InterColonyRoute("other", "site-a", 0, 1) }); }, "duplicate site");
        Reject<ArgumentException>(delegate { new InterColonyConvoyLedgerModel("home", new[] { new InterColonyRoute("r", "home", 0, 1) }); }, "route to home");
        Reject<ArgumentException>(delegate { new InterColonyConvoyLedgerModel(excluded, new[] { north }); }, "excluded home");

        InterColonyConvoyLedgerModel initial = new InterColonyConvoyLedgerModel("home", new[] { south, north });
        InterColonyCargo[] cargo = { new InterColonyCargo("medicine", 2, 1), new InterColonyCargo("food", 10, 3) };
        Check(initial.HomeId == "home" && initial.EventCount == 0, "initial state");
        Check(initial.Routes.Count == 2 && initial.Routes[0].Id == "north", "route ordering");
        Reject<NotSupportedException>(delegate { ((IList<InterColonyRoute>)initial.Routes).Clear(); }, "read only routes");
        Reject<ArgumentNullException>(delegate { initial.Depart("v", "north", 2, true, 20, 32, 8, null); }, "null cargo");
        Reject<ArgumentException>(delegate { initial.Depart("v", "north", 2, true, 20, 32, 8, new InterColonyCargo[0]); }, "empty cargo");
        Reject<ArgumentException>(delegate { initial.Depart("v", "north", 2, true, 20, 32, 8, new InterColonyCargo[] { null }); }, "null cargo item");
        Reject<ArgumentException>(delegate { initial.Depart("v", "north", 2, true, 20, 32, 8, new[] { cargo[0], cargo[0] }); }, "duplicate cargo");
        Reject<ArgumentException>(delegate { initial.Depart("v", "missing", 2, true, 20, 32, 8, cargo); }, "unknown route");
        Reject<ArgumentException>(delegate { initial.Depart("v", "north", 2, true, 21, 32, 8, cargo); }, "unscheduled departure");
        Reject<ArgumentException>(delegate { initial.Depart("v", "north", 2, true, 20, 31, 8, cargo); }, "over capacity");
        Reject<ArgumentOutOfRangeException>(delegate { initial.Depart("v", "north", 2, true, 20, 0, 8, cargo); }, "zero capacity");
        Reject<ArgumentOutOfRangeException>(delegate { initial.Depart("v", "north", 2, true, 20, 32, -1, cargo); }, "negative escort");
        Reject<OverflowException>(delegate { initial.Depart("v", "north", 2, true, 20, Int64.MaxValue, 0, new[] { new InterColonyCargo("a", Int64.MaxValue, 1), new InterColonyCargo("b", 1, 1) }); }, "total weight overflow");
        InterColonyConvoyLedgerModel departed = initial.Depart("voyage", "north", 2, true, 20, 32, 8, cargo);
        Check(initial.EventCount == 0 && departed.EventCount == 1, "immutable departure");
        Check(Object.ReferenceEquals(departed, departed.Depart("voyage", "north", 2, true, 20, 32, 8, cargo)), "departure replay");
        Reject<ArgumentException>(delegate { departed.Depart("voyage", "north", 2, true, 20, 32, 7, cargo); }, "conflicting event id");
        Reject<ArgumentException>(delegate { departed.Depart("second", "north", 2, true, 20, 32, 8, cargo); }, "duplicate schedule");
        InterColonyConvoyLedgerModel both = departed.Depart("return", "north", 2, false, 20, 1, 0, new[] { new InterColonyCargo("x", 1, 1) });
        Check(!both.GetVoyage("return").Outbound && both.GetVoyage("return").RemainingEscort == 0, "opposite direction");
        Check(both.Depart("next", "north", 3, true, 25, 1, 0, new[] { new InterColonyCargo("x", 1, 1) }).EventCount == 3, "next scheduled voyage");
        Reject<ArgumentException>(delegate { departed.GetVoyage("missing"); }, "unknown voyage");
        Reject<ArgumentNullException>(delegate { departed.Attack("raid", "voyage", 21, 0, null); }, "null losses");
        Reject<ArgumentException>(delegate { departed.Attack("raid", "voyage", 21, 0, new InterColonyLoss[] { null }); }, "null loss");
        Reject<ArgumentException>(delegate { departed.Attack("raid", "voyage", 21, 0, new[] { new InterColonyLoss("food", 1), new InterColonyLoss("food", 1) }); }, "duplicate loss");
        Reject<ArgumentException>(delegate { departed.Attack("raid", "voyage", 19, 0, new InterColonyLoss[0]); }, "attack before departure");
        Reject<ArgumentException>(delegate { departed.Attack("raid", "voyage", 20, 9, new InterColonyLoss[0]); }, "escort overdraw");
        Reject<ArgumentException>(delegate { departed.Attack("raid", "voyage", 20, 0, new[] { new InterColonyLoss("unknown", 1) }); }, "unknown cargo loss");
        Reject<ArgumentException>(delegate { departed.Attack("raid", "voyage", 20, 0, new[] { new InterColonyLoss("food", 11) }); }, "cargo overdraw");
        InterColonyConvoyLedgerModel emptyAttack = departed.Attack("empty", "voyage", 20, 0, new InterColonyLoss[0]);
        Check(emptyAttack.GetVoyage("voyage").RemainingWeight == 32, "empty attack and same tick");
        InterColonyLoss[] losses = { new InterColonyLoss("food", 4), new InterColonyLoss("medicine", 1) };
        InterColonyConvoyLedgerModel attacked = departed.Attack("raid", "voyage", 21, 3, losses);
        Check(Object.ReferenceEquals(attacked, attacked.Attack("raid", "voyage", 21, 3, losses)), "attack replay");
        InterColonyVoyageBalance balance = attacked.GetVoyage("voyage");
        Check(balance.VoyageId == "voyage" && balance.RouteId == "north" && balance.Sequence == 2 && balance.Outbound, "voyage identity");
        Check(balance.DepartureTick == 20 && balance.LastTick == 21 && balance.Capacity == 32 && !balance.Arrived, "voyage metadata");
        Check(balance.LoadedWeight == 32 && balance.LostWeight == 13 && balance.RemainingWeight == 19, "weight accounting");
        Check(balance.InitialEscort == 8 && balance.EscortLost == 3 && balance.RemainingEscort == 5, "escort accounting");
        Check(balance.Cargo.Count == 2 && balance.Cargo[0].ItemId == "food" && balance.Cargo[0].Loaded == 10 && balance.Cargo[0].Lost == 4 && balance.Cargo[0].Remaining == 6 && balance.Cargo[0].UnitWeight == 3, "cargo accounting and ordering");
        Reject<NotSupportedException>(delegate { ((IList<InterColonyCargoBalance>)balance.Cargo).Clear(); }, "read only balances");
        Reject<ArgumentException>(delegate { attacked.Attack("raid2", "voyage", 22, 6, new InterColonyLoss[0]); }, "cumulative escort loss");
        Reject<ArgumentException>(delegate { attacked.Attack("raid2", "voyage", 22, 0, new[] { new InterColonyLoss("food", 7) }); }, "cumulative cargo loss");
        InterColonyConvoyLedgerModel depleted = attacked.Attack("raid2", "voyage", 22, 5, new[] { new InterColonyLoss("food", 6), new InterColonyLoss("medicine", 1) });
        Check(depleted.GetVoyage("voyage").RemainingWeight == 0 && depleted.GetVoyage("voyage").RemainingEscort == 0, "exact depletion");
        Reject<ArgumentException>(delegate { attacked.Arrive("arrival", "voyage", 20); }, "arrival before attack");
        InterColonyConvoyLedgerModel arrived = attacked.Arrive("arrival", "voyage", 23);
        Check(arrived.EventCount == 3 && arrived.GetVoyage("voyage").Arrived && arrived.GetVoyage("voyage").LastTick == 23, "arrival");
        Check(Object.ReferenceEquals(arrived, arrived.Arrive("arrival", "voyage", 23)), "arrival replay");
        Reject<ArgumentException>(delegate { arrived.Arrive("again", "voyage", 24); }, "second arrival");
        Reject<ArgumentException>(delegate { arrived.Attack("late", "voyage", 24, 0, new InterColonyLoss[0]); }, "attack after arrival");

        string xml = arrived.ToXml();
        InterColonyConvoyLedgerModel restored = InterColonyConvoyLedgerModel.FromXml(xml);
        Check(restored.ToXml() == xml && restored.Digest() == arrived.Digest(), "exact XML round trip");
        Check(restored.HomeId == arrived.HomeId && restored.EventCount == arrived.EventCount && restored.Routes.Count == arrived.Routes.Count, "round trip ledger fields");
        InterColonyVoyageBalance rb = restored.GetVoyage("voyage");
        Check(rb.VoyageId == balance.VoyageId && rb.RouteId == balance.RouteId && rb.Sequence == balance.Sequence && rb.Outbound == balance.Outbound && rb.DepartureTick == balance.DepartureTick && rb.Capacity == balance.Capacity && rb.LoadedWeight == balance.LoadedWeight && rb.LostWeight == balance.LostWeight && rb.InitialEscort == balance.InitialEscort && rb.EscortLost == balance.EscortLost && rb.Arrived && rb.LastTick == 23, "round trip voyage fields");
        for (int i = 0; i < balance.Cargo.Count; i++)
            Check(rb.Cargo[i].ItemId == balance.Cargo[i].ItemId && rb.Cargo[i].Loaded == balance.Cargo[i].Loaded && rb.Cargo[i].Lost == balance.Cargo[i].Lost && rb.Cargo[i].UnitWeight == balance.Cargo[i].UnitWeight, "round trip cargo " + i);
        Check(InterColonyConvoyLedgerModel.FromXml(initial.ToXml()).ToXml() == initial.ToXml(), "empty ledger round trip");
        Check(InterColonyConvoyLedgerModel.FromXml(both.ToXml()).ToXml() == both.ToXml(), "both directions round trip");
        Reject<ArgumentNullException>(delegate { InterColonyConvoyLedgerModel.FromXml(null); }, "null XML");
        RejectXml("", "empty document");
        RejectXml(Change(xml, "quantity=\"4\"", "quantity=\"5\""), "digest mismatch");
        Mutate(xml, "version=\"1\"", "version=\"2\"", "version");
        Mutate(xml, "home=\"home\"", "home=\"\"", "empty home");
        Mutate(xml, "home=\"home\"", "home=\"" + excluded + "\"", "excluded home");
        Mutate(xml, "period=\"5\"", "period=\"0\"", "period zero");
        Mutate(xml, "site=\"site-b\"", "site=\"site-a\"", "duplicate site");
        Mutate(xml, "outbound=\"true\"", "outbound=\"TRUE\"", "direction");
        Mutate(xml, "sequence=\"2\"", "sequence=\"3\"", "schedule");
        Mutate(xml, "capacity=\"32\"", "capacity=\"31\"", "capacity");
        Mutate(xml, "escortLoss=\"3\"", "escortLoss=\"9\"", "escort loss");
        Mutate(xml, "quantity=\"4\"", "quantity=\"11\"", "cargo loss");
        Mutate(xml, "tick=\"23\"", "tick=\"19\"", "event order");
        Mutate(xml, "<arrive ", "<arrive extra=\"x\" ", "extra attribute");
        Mutate(xml, "<loss id=\"food\" quantity=\"4\" />", "<loss id=\"food\" quantity=\"4\" /><loss id=\"food\" quantity=\"4\" />", "duplicate loss element");
        Mutate(xml, "<arrive ", "<unknown ", "unknown event element");
        Mutate(xml, "tick=\"23\" />", "tick=\"23\"><extra /></arrive>", "arrival child");
        RejectXml("<!DOCTYPE snapshot [<!ENTITY x SYSTEM 'file:///unreadable'>]>" + xml, "DTD injection");
        string validEdit = Rehash(Change(xml, "quantity=\"4\"", "quantity=\"5\""));
        Check(InterColonyConvoyLedgerModel.FromXml(validEdit).GetVoyage("voyage").LostWeight == 16, "rehash is not authentication");
    }
}
