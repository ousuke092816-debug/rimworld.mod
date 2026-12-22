using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class SupplyTransferConflictTests
    {
        public static void Register(TestSuiteRunner r)
        {
            r.Add("conflict inactive transfer never blocks", delegate
            {
                var key = new SupplyTransferLockKey("tr-1", "in-1", "city-1", "ent-r", "ent-s", "nat-r", "nat-s", "food-1", false);
                var probe = new TransportConflictProbe("city-1", "city-1", new[] { "ent-r", "ent-s" }, new[] { "food-1" });
                PureAssert.IsFalse(SupplyTransferConflictPredicate.ConflictsWithTransfer(key, probe));
            });
            r.Add("conflict exceptTransferId exempts own transfer", delegate
            {
                var key = new SupplyTransferLockKey("tr-1", "in-1", "city-1", "ent-r", "ent-s", "nat-r", "nat-s", "food-1", true);
                var probe = new TransportConflictProbe("city-1", "city-2", new[] { "ent-r" }, new[] { "food-1" });
                PureAssert.IsFalse(SupplyTransferConflictPredicate.ConflictsWithTransfer(key, probe, "tr-1"));
                PureAssert.IsTrue(SupplyTransferConflictPredicate.ConflictsWithTransfer(key, probe, "tr-other"));
            });
            r.Add("conflict detects source city match", delegate
            {
                var key = new SupplyTransferLockKey("tr-1", "in-1", "city-1", "ent-r", "ent-s", "nat-r", "nat-s", "food-1", true);
                var probe = new TransportConflictProbe("city-1", "city-9", null, null);
                PureAssert.IsTrue(SupplyTransferConflictPredicate.ConflictsWithTransfer(key, probe));
            });
            r.Add("conflict detects destination city match", delegate
            {
                var key = new SupplyTransferLockKey("tr-1", "in-1", "city-1", "ent-r", "ent-s", "nat-r", "nat-s", "food-1", true);
                var probe = new TransportConflictProbe("city-9", "city-1", null, null);
                PureAssert.IsTrue(SupplyTransferConflictPredicate.ConflictsWithTransfer(key, probe));
            });
            r.Add("conflict detects recipient and source entity match", delegate
            {
                var key = new SupplyTransferLockKey("tr-1", "in-1", "city-1", "ent-r", "ent-s", "nat-r", "nat-s", "food-1", true);
                PureAssert.IsTrue(SupplyTransferConflictPredicate.ConflictsWithTransfer(key, new TransportConflictProbe("c2", "c3", new[] { "ent-r" }, null)));
                PureAssert.IsTrue(SupplyTransferConflictPredicate.ConflictsWithTransfer(key, new TransportConflictProbe("c2", "c3", new[] { "ent-s" }, null)));
                PureAssert.IsFalse(SupplyTransferConflictPredicate.ConflictsWithTransfer(key, new TransportConflictProbe("c2", "c3", new[] { "ent-other" }, null)));
            });
            r.Add("conflict detects food, recipient native, and source native cross-match", delegate
            {
                var key = new SupplyTransferLockKey("tr-1", "in-1", "city-1", "ent-r", null, "nat-r", "nat-s", "food-1", true);
                PureAssert.IsTrue(SupplyTransferConflictPredicate.ConflictsWithTransfer(key, new TransportConflictProbe("c2", "c3", null, new[] { "food-1" })));
                PureAssert.IsTrue(SupplyTransferConflictPredicate.ConflictsWithTransfer(key, new TransportConflictProbe("c2", "c3", null, new[] { "nat-r" })));
                PureAssert.IsTrue(SupplyTransferConflictPredicate.ConflictsWithTransfer(key, new TransportConflictProbe("c2", "c3", null, new[] { "nat-s" })));
                PureAssert.IsFalse(SupplyTransferConflictPredicate.ConflictsWithTransfer(key, new TransportConflictProbe("c2", "c3", null, new[] { "food-other" })));
            });
            r.Add("conflict AnyConflict scans multiple locks consistently", delegate
            {
                var locks = new[]
                {
                    new SupplyTransferLockKey("tr-1", "in-1", "city-1", "ent-1", "ent-2", "nat-1", "nat-2", "food-1", false),
                    new SupplyTransferLockKey("tr-2", "in-2", "city-2", "ent-3", "ent-4", "nat-3", "nat-4", "food-2", true)
                };
                PureAssert.IsFalse(SupplyTransferConflictPredicate.AnyConflict(locks, new TransportConflictProbe("city-1", "city-3", new[] { "ent-1" }, new[] { "food-1" })));
                PureAssert.IsTrue(SupplyTransferConflictPredicate.AnyConflict(locks, new TransportConflictProbe("city-9", "city-2", null, null)));
                PureAssert.IsTrue(SupplyTransferConflictPredicate.AnyConflict(locks, new TransportConflictProbe("city-9", "city-8", new[] { "ent-4" }, null)));
                PureAssert.IsFalse(SupplyTransferConflictPredicate.AnyConflict(locks, new TransportConflictProbe("city-9", "city-8", new[] { "ent-4" }, null), "tr-2"));
            });
        }
    }
}
