using System;
using System.Collections.Generic;
using Inheritance.Core;

internal static class AtomicSilverPaymentAndReservationModelTests
{
    private static int checks;
    private static int failed;
    private static void Check(bool condition, string name) { checks++; if (!condition) { failed++; Console.WriteLine("FAIL: " + name); } }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        bool caught = false;
        try { action(); } catch (T) { caught = true; } catch (Exception e) { Console.WriteLine("Unexpected " + e.GetType().Name + ": " + name); }
        Check(caught, name);
    }
    private static PaymentStack738 Stack(string id, int count) { return new PaymentStack738(id, "home", "Silver", count, true, true, false, false, false); }
    private static AtomicSilverPaymentAndReservationModel Model(params PaymentStack738[] stacks)
    { return new AtomicSilverPaymentAndReservationModel("home", new string[0], stacks, new RecoveryItem738[0]); }
    private static void Main()
    {
        PaymentStack738 a = Stack("a", 5), b = Stack("b", 8);
        AtomicSilverPaymentAndReservationModel m = Model(b, a);
        Check(m.HomeId == "home", "home");
        Check(m.Stacks.Count == 2 && m.Stacks[0].Id == "a", "sorted stacks");
        Check(m.CanSaveOrDepart, "empty recovery permits departure");
        PaymentQuote738 q = m.Quote("Silver", 9);
        Check(q != null, "quote exists");
        Check(q.HomeId == "home" && q.Item == "Silver" && q.Amount == 9, "quote fields");
        Check(q.Allocations.Count == 2, "two allocations");
        Check(q.Allocations[0].StackId == "a" && q.Allocations[0].Count == 5, "first allocation");
        Check(q.Allocations[1].StackId == "b" && q.Allocations[1].Count == 4, "second allocation");
        PaymentResult738 result = m.Commit(q);
        Check(result.Succeeded && result.Destroyed == 9, "commit success");
        Check(result.Stacks.Count == 1 && result.Stacks[0].Id == "b" && result.Stacks[0].Count == 4, "remaining stack");
        Check(m.Stacks.Count == 2 && m.Stacks[0].Count == 5 && m.Stacks[1].Count == 8, "original unchanged");
        Check(m.Quote("Silver", 13) != null, "exact total");
        Check(m.Quote("Silver", 14) == null, "insufficient");
        Check(m.Quote("Steel", 1) == null, "different item");
        Throws<ArgumentException>(delegate { m.Quote("Gold", 1); }, "unsupported quote item");
        Throws<ArgumentOutOfRangeException>(delegate { m.Quote("Silver", 0); }, "zero quote");
        Throws<ArgumentOutOfRangeException>(delegate { m.Quote("Silver", -1); }, "negative quote");
        Throws<ArgumentNullException>(delegate { m.Commit(null); }, "null quote");
        PaymentStack738[] excluded = {
            new PaymentStack738("map", "away", "Silver", 20, true, true, false, false, false),
            new PaymentStack738("item", "home", "Steel", 20, true, true, false, false, false),
            new PaymentStack738("spawn", "home", "Silver", 20, false, true, false, false, false),
            new PaymentStack738("owner", "home", "Silver", 20, true, false, false, false, false),
            new PaymentStack738("forbid", "home", "Silver", 20, true, true, true, false, false),
            new PaymentStack738("reserve", "home", "Silver", 20, true, true, false, true, false),
            new PaymentStack738("transport", "home", "Silver", 20, true, true, false, false, true)
        };
        foreach (PaymentStack738 s in excluded) Check(Model(s).Quote("Silver", 1) == null, "excluded " + s.Id);
        Check(Model(excluded[1]).Quote("Steel", 20) != null, "steel eligible");
        foreach (PaymentStack738 s in excluded)
        {
            PaymentQuote738 stale = Model(Stack(s.Id, 20)).Quote("Silver", 10);
            PaymentResult738 rejected = Model(s).Commit(stale);
            Check(!rejected.Succeeded && rejected.Destroyed == 0 && rejected.Stacks.Count == 1 && rejected.Stacks[0].Count == 20, "stale " + s.Id);
        }
        PaymentResult738 shortfall = Model(Stack("a", 4), b).Commit(q);
        Check(!shortfall.Succeeded && shortfall.Destroyed == 0 && shortfall.Stacks[0].Count == 4 && shortfall.Stacks[1].Count == 8, "atomic shortfall");
        Check(!Model(b).Commit(q).Succeeded, "missing stack");
        AtomicSilverPaymentAndReservationModel other = new AtomicSilverPaymentAndReservationModel("other", new string[0], new PaymentStack738[0], new RecoveryItem738[0]);
        Check(!other.Commit(q).Succeeded, "different home");
        Check(m.Commit(m.Quote("Silver", 13)).Stacks.Count == 0, "full consumption");
        Throws<ArgumentException>(delegate { Model(a, a); }, "duplicate stack");
        Throws<ArgumentException>(delegate { Model((PaymentStack738)null); }, "null stack");
        Throws<ArgumentException>(delegate { Stack(" bad", 1); }, "invalid id");
        Throws<ArgumentNullException>(delegate { Stack(null, 1); }, "null id");
        Throws<ArgumentOutOfRangeException>(delegate { Stack("x", 0); }, "zero stack");
        Throws<ArgumentException>(delegate { new PaymentStack738("x", "home", "Gold", 1, true, true, false, false, false); }, "invalid item");
        Throws<ArgumentException>(delegate { new RecoveryItem738("x", "bad"); }, "invalid recovery location");
        Throws<ArgumentException>(delegate { new AtomicSilverPaymentAndReservationModel("home", new string[] { "Royalty", "Royalty" }, new PaymentStack738[0], new RecoveryItem738[0]); }, "duplicate DLC");
        Throws<ArgumentException>(delegate { new AtomicSilverPaymentAndReservationModel("home", new string[] { "Anomaly" }, new PaymentStack738[0], new RecoveryItem738[0]); }, "unsupported DLC");
        Throws<ArgumentException>(delegate { new AtomicSilverPaymentAndReservationModel("home", new string[0], new PaymentStack738[0], new RecoveryItem738[] { new RecoveryItem738("r", "Owner"), new RecoveryItem738("r", "WorldHold") }); }, "duplicate recovery");
        AtomicSilverPaymentAndReservationModel full = new AtomicSilverPaymentAndReservationModel("h&x", new string[] { "Royalty", "Odyssey", "Ideology", "Biotech" }, new PaymentStack738[] { b, a }, new RecoveryItem738[] { new RecoveryItem738("z", "WorldHold"), new RecoveryItem738("a", "Owner") });
        Check(!full.CanSaveOrDepart, "world hold blocks departure");
        Check(full.Dlcs[0] == "Biotech" && full.Dlcs[3] == "Royalty", "sorted DLC");
        Check(full.RecoveryItems[0].Id == "a", "sorted recovery");
        string xml = full.ToXml();
        AtomicSilverPaymentAndReservationModel copy = AtomicSilverPaymentAndReservationModel.FromXml(xml);
        Check(copy.ToXml() == xml, "XML round trip");
        Check(copy.HomeId == "h&x" && copy.Stacks.Count == 2 && copy.RecoveryItems.Count == 2, "XML fields");
        Check(copy.Digest() == full.Digest() && full.Digest().Length == 64, "digest round trip");
        Check(Model(a).Digest() != Model(b).Digest(), "digest changes");
        Check(AtomicSilverPaymentAndReservationModel.FromXml("<snapshot home='home'/>").CanSaveOrDepart, "empty snapshot");
        Throws<ArgumentNullException>(delegate { AtomicSilverPaymentAndReservationModel.FromXml(null); }, "null XML");
        Throws<Exception>(delegate { AtomicSilverPaymentAndReservationModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'home'>]><snapshot home='&x;'/>"); }, "DTD rejected");
        Throws<Exception>(delegate { AtomicSilverPaymentAndReservationModel.FromXml("<snapshot home='home'><unknown/></snapshot>"); }, "unknown element");
        Throws<Exception>(delegate { AtomicSilverPaymentAndReservationModel.FromXml("<snapshot home='home' extra='x'/>"); }, "extra attribute");
        Throws<Exception>(delegate { AtomicSilverPaymentAndReservationModel.FromXml("<snapshot home='home'><recovery id='x' location='Owner'></recovery></snapshot>"); }, "nonempty syntax rejected");
        Throws<Exception>(delegate { AtomicSilverPaymentAndReservationModel.FromXml("<snapshot xmlns='urn:x' home='home'/>"); }, "namespace rejected");
        Throws<Exception>(delegate { AtomicSilverPaymentAndReservationModel.FromXml("<snapshot home='home'/><snapshot home='home'/>"); }, "trailing root");
        Throws<NotSupportedException>(delegate { ((IList<PaymentStack738>)m.Stacks).Add(a); }, "stacks read only");
        Throws<NotSupportedException>(delegate { ((IList<PaymentAllocation738>)q.Allocations).Clear(); }, "allocations read only");
        Console.WriteLine("Assertions: " + checks + ", failed: " + failed);
        if (failed != 0) Environment.Exit(1);
    }
}
