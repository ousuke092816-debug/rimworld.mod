using System;
using System.Linq;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class DelegatedLifeTests
    {
        public static void Register(TestSuiteRunner r)
        {
            foreach (bool value in new[] { false, true }) { bool consumed = value; r.Add("life resolve unresolved stock " + consumed, delegate {
                var e = CreateActiveEngine(); e.DepositToWarehouse("dep", "med", "Medicine", 5);
                var care = e.PlanMedicalCare("care", "ent-1", "ent-2", "injury", "med", true, 61000);
                var prod = e.ReserveProductionOrder("prod", "ent-1", "recipe", "bench", "med", 2, 1, "out", 1, 61000);
                e.MarkMedicalCareUnresolved(care.Id, "unknown"); e.MarkProductionOrderUnresolved(prod.Id, "unknown");
                e.ResolveUnresolvedMedicalCare("care-resolution", care.Id, consumed, 62000); e.ResolveUnresolvedProductionOrder("prod-resolution", prod.Id, consumed, 62000);
                PureAssert.AreEqual(0, e.ReadWarehouseSlots()[0].ReservedQuantity); PureAssert.AreEqual(consumed ? 2 : 5, e.ReadWarehouseSlots()[0].Quantity); e.Validate();
                e = DelegatedLifeXmlCodec.Deserialize(DelegatedLifeXmlCodec.Serialize(e), "scope-life-1");
                e.ResolveUnresolvedMedicalCare("care-resolution", care.Id, consumed, 62000); e.ResolveUnresolvedProductionOrder("prod-resolution", prod.Id, consumed, 62000);
                PureAssert.Throws<InvalidOperationException>(delegate { e.ResolveUnresolvedMedicalCare("care-resolution", care.Id, !consumed, 62000); });
                PureAssert.Throws<InvalidOperationException>(delegate { e.ResolveUnresolvedProductionOrder("prod-resolution", prod.Id, !consumed, 62000); });
                PureAssert.AreEqual(consumed ? 2 : 5, e.ReadWarehouseSlots()[0].Quantity); e.Validate();
            }); }
            RegisterResidentAndScheduleTests(r);
            RegisterIntervalAndAlertTests(r);
            RegisterWarehouseAndCareTests(r);
            RegisterProductionAndValidationTests(r);
            RegisterXmlCodecTests(r);
        }

        private static DelegatedLifeEngine CreateEngine()
        {
            var e = new DelegatedLifeEngine("scope-life-1", "city-delegated-1");
            e.RegisterResident(new DelegatedResidentSpec("ent-1", "Thing_Human1", "Aki", "city-delegated-1", "store-1", 1.6f, 3.2f, true, null));
            e.RegisterResident(new DelegatedResidentSpec("ent-2", "Thing_Human2", "Ren", "city-delegated-1", "store-2", 1.6f, 4.0f, true, null));
            return e;
        }

        private static DelegatedLifeEngine CreateActiveEngine()
        {
            var e = CreateEngine();
            e.ScheduleLifeStartNextDay("start-1", "ent-1", "standard", 10000L);
            e.ScheduleLifeStartNextDay("start-2", "ent-2", "standard", 10000L);
            e.ActivateScheduledLife("ent-1", 60000L);
            e.ActivateScheduledLife("ent-2", 60000L);
            return e;
        }

        private static void RegisterResidentAndScheduleTests(TestSuiteRunner r)
        {
            r.Add("life reject invalid scope or site", delegate
            {
                PureAssert.Throws<ArgumentException>(delegate { new DelegatedLifeEngine(" bad ", "site"); });
                PureAssert.Throws<ArgumentException>(delegate { new DelegatedLifeEngine("scope", ""); });
            });
            r.Add("life register residents default FrozenCustody", delegate
            {
                var e = CreateEngine();
                PureAssert.AreEqual(LifeResponsibilityMode.FrozenCustody, e.GetResponsibilityMode("ent-1"));
                PureAssert.AreEqual(-1L, e.DeriveProcessedThroughTick("ent-1"));
            });
            r.Add("life reject duplicate resident entity or native", delegate
            {
                var e = CreateEngine();
                PureAssert.Throws<InvalidOperationException>(delegate { e.RegisterResident(new DelegatedResidentSpec("ent-1", "Thing_Human9", "X", "city-delegated-1", "s9", 1.6f, 1f, true, null)); });
                PureAssert.Throws<InvalidOperationException>(delegate { e.RegisterResident(new DelegatedResidentSpec("ent-9", "Thing_Human1", "X", "city-delegated-1", "s9", 1.6f, 1f, true, null)); });
            });
            r.Add("life reject resident with wrong city", delegate
            {
                var e = new DelegatedLifeEngine("scope", "city-a");
                PureAssert.Throws<InvalidOperationException>(delegate { e.RegisterResident(new DelegatedResidentSpec("ent-1", "n1", "A", "city-b", "s1", 1.6f, 1f, true, null)); });
            });
            r.Add("life reject unsupported resident without explanation", delegate
            {
                var e = new DelegatedLifeEngine("scope", "city-a");
                PureAssert.Throws<InvalidOperationException>(delegate { e.RegisterResident(new DelegatedResidentSpec("ent-1", "n1", "A", "city-a", "s1", 1.6f, 1f, false, null)); });
            });
            r.Add("life reject scheduling unsupported resident", delegate
            {
                var e = new DelegatedLifeEngine("scope", "city-a");
                e.RegisterResident(new DelegatedResidentSpec("ent-u", "nu", "Vamp", "city-a", "su", 1.6f, 1f, false, "Hemogen unsupported in L2"));
                PureAssert.Throws<InvalidOperationException>(delegate { e.ScheduleLifeStartNextDay("c1", "ent-u", "std", 1000L); }, "Hemogen");
            });
            r.Add("life schedule next day boundary calculation", delegate
            {
                var e = CreateEngine();
                var res = e.ScheduleLifeStartNextDay("start-a", "ent-1", "balanced", 59999L);
                PureAssert.AreEqual(60000L, res.ScheduledStartTick);
                PureAssert.AreEqual(60000L, e.DeriveProcessedThroughTick("ent-1"));
                var res2 = e.ScheduleLifeStartNextDay("start-b", "ent-2", "balanced", 60000L);
                PureAssert.AreEqual(120000L, res2.ScheduledStartTick);
            });
            r.Add("life schedule idempotent replay and mismatch rejection", delegate
            {
                var e = CreateEngine();
                var a = e.ScheduleLifeStartNextDay("start-a", "ent-1", "balanced", 500L);
                var b = e.ScheduleLifeStartNextDay("start-a", "ent-1", "balanced", 500L);
                PureAssert.AreEqual(a.Digest, b.Digest);
                PureAssert.Throws<InvalidOperationException>(delegate { e.ScheduleLifeStartNextDay("start-a", "ent-1", "other", 500L); });
                PureAssert.Throws<InvalidOperationException>(delegate { e.ScheduleLifeStartNextDay("start-a", "ent-2", "balanced", 500L); });
            });
            r.Add("life reject activate before scheduled tick", delegate
            {
                var e = CreateEngine();
                e.ScheduleLifeStartNextDay("s1", "ent-1", "std", 1000L);
                PureAssert.Throws<InvalidOperationException>(delegate { e.ActivateScheduledLife("ent-1", 59999L); });
                e.ActivateScheduledLife("ent-1", 60000L);
                PureAssert.AreEqual(LifeResponsibilityMode.DelegatedLife, e.GetResponsibilityMode("ent-1"));
            });
            r.Add("life transfer to native blocks re-activation and checks active work", delegate
            {
                var e = CreateActiveEngine();
                e.TransferResponsibilityToNative("ent-1");
                PureAssert.AreEqual(LifeResponsibilityMode.NativeActive, e.GetResponsibilityMode("ent-1"));
                PureAssert.Throws<InvalidOperationException>(delegate { e.ActivateScheduledLife("ent-1", 70000L); });
                PureAssert.Throws<InvalidOperationException>(delegate { e.EvaluateAndPlanInterval("iv-1", "ent-1", 75000L, "rp-1"); });
            });
        }

        private static void RegisterIntervalAndAlertTests(TestSuiteRunner r)
        {
            r.Add("life interval chain advances processed tick deterministically", delegate
            {
                var e = CreateActiveEngine();
                var iv1 = e.EvaluateAndPlanInterval("iv-1", "ent-1", 75000L, "rp-1");
                PureAssert.AreEqual(LifeIntervalPhase.Planned, iv1.Phase);
                PureAssert.IsNull(iv1.PreviousIntervalId);
                PureAssert.AreEqual(60000L, e.DeriveProcessedThroughTick("ent-1"));
                var c1 = e.CommitPlannedInterval(iv1.Id);
                PureAssert.AreEqual(LifeIntervalPhase.Committed, c1.Phase);
                PureAssert.AreEqual(75000L, e.DeriveProcessedThroughTick("ent-1"));

                var iv2 = e.EvaluateAndPlanInterval("iv-2", "ent-1", 90000L, "rp-2");
                PureAssert.AreEqual(iv1.Id, iv2.PreviousIntervalId);
                e.CommitPlannedInterval(iv2.Id);
                PureAssert.AreEqual(90000L, e.DeriveProcessedThroughTick("ent-1"));
                e.Validate();
            });
            r.Add("life interval rejects time skip and wrong length", delegate
            {
                var e = CreateActiveEngine();
                PureAssert.Throws<InvalidOperationException>(delegate { e.EvaluateAndPlanInterval("iv-1", "ent-1", 120000L, "rp-1"); });
                PureAssert.Throws<InvalidOperationException>(delegate { e.EvaluateAndPlanInterval("iv-2", "ent-1", 70000L, "rp-2"); });
            });
            r.Add("life interval blocks concurrent planned interval", delegate
            {
                var e = CreateActiveEngine();
                e.EvaluateAndPlanInterval("iv-1", "ent-1", 75000L, "rp-1");
                PureAssert.Throws<InvalidOperationException>(delegate { e.EvaluateAndPlanInterval("iv-2", "ent-1", 75000L, "rp-2"); });
            });
            r.Add("life interval idempotent replay and commit idempotence", delegate
            {
                var e = CreateActiveEngine();
                var a = e.EvaluateAndPlanInterval("iv-1", "ent-1", 75000L, "rp-1");
                var b = e.EvaluateAndPlanInterval("iv-1", "ent-1", 75000L, "rp-1");
                PureAssert.AreEqual(a.Id, b.Id);
                float before = e.GetResidentNutrition("ent-1");
                e.CommitPlannedInterval(a.Id);
                float after1 = e.GetResidentNutrition("ent-1");
                e.CommitPlannedInterval(a.Id);
                PureAssert.AreEqual(after1, e.GetResidentNutrition("ent-1"));
                PureAssert.IsTrue(after1 < before);
            });
            r.Add("life food shortage holds interval, suspends work, retains unprocessed ticks, aggregates alerts", delegate
            {
                var e = new DelegatedLifeEngine("scope-s", "site-1");
                e.RegisterResident(new DelegatedResidentSpec("e1", "n1", "Mika", "site-1", "st1", 1.6f, 0.1f, true, null));
                e.ScheduleLifeStartNextDay("s1", "e1", "std", 1000L);
                e.ActivateScheduledLife("e1", 60000L);

                var h1 = e.EvaluateAndPlanInterval("h1", "e1", 75000L, null);
                PureAssert.AreEqual(LifeIntervalPhase.Held, h1.Phase);
                PureAssert.AreEqual("InsufficientFoodNutrition", h1.HoldReason);
                PureAssert.IsTrue(e.IsWorkSuspended("e1"));
                PureAssert.AreEqual(15000L, e.GetUnprocessedTicks("e1"));
                PureAssert.AreEqual(1, e.ReadAlerts().Count);
                PureAssert.AreEqual(1, e.ReadAlerts()[0].AggregatedOccurrences);
                PureAssert.AreEqual(LifeAlertSeverity.Critical, e.ReadAlerts()[0].Severity);

                var h2 = e.EvaluateAndPlanInterval("h2", "e1", 75000L, null);
                PureAssert.AreEqual(LifeIntervalPhase.Held, h2.Phase);
                PureAssert.AreEqual(30000L, e.GetUnprocessedTicks("e1"));
                PureAssert.AreEqual(1, e.ReadAlerts().Count);
                PureAssert.AreEqual(2, e.ReadAlerts()[0].AggregatedOccurrences);
            });
            r.Add("life crediting food clears shortage alert and unsuspends work", delegate
            {
                var e = new DelegatedLifeEngine("scope-s", "site-1");
                e.RegisterResident(new DelegatedResidentSpec("e1", "n1", "Mika", "site-1", "st1", 1.6f, 0.1f, true, null));
                e.ScheduleLifeStartNextDay("s1", "e1", "std", 1000L);
                e.ActivateScheduledLife("e1", 60000L);
                e.EvaluateAndPlanInterval("h1", "e1", 75000L, null);
                PureAssert.IsTrue(e.IsWorkSuspended("e1"));
                e.CreditSuppliedNutrition("credit-1", "e1", 2.0f);
                PureAssert.IsFalse(e.IsWorkSuspended("e1"));
                PureAssert.AreEqual(0, e.ReadAlerts().Count);
                var iv = e.EvaluateAndPlanInterval("iv-ok", "e1", 75000L, "rp-ok");
                PureAssert.AreEqual(LifeIntervalPhase.Planned, iv.Phase);
            });
            r.Add("life unresolved interval blocks next interval and native transfer", delegate
            {
                var e = CreateActiveEngine();
                var iv = e.EvaluateAndPlanInterval("iv-1", "ent-1", 75000L, "rp-1");
                var un = e.MarkIntervalUnresolved(iv.Id, "CallbackExceptionDuringNeedApply");
                PureAssert.AreEqual(LifeIntervalPhase.Unresolved, un.Phase);
                PureAssert.IsTrue(e.IsWorkSuspended("ent-1"));
                PureAssert.Throws<InvalidOperationException>(delegate { e.EvaluateAndPlanInterval("iv-2", "ent-1", 75000L, "rp-2"); });
                PureAssert.Throws<InvalidOperationException>(delegate { e.TransferResponsibilityToNative("ent-1"); });
                PureAssert.Throws<InvalidOperationException>(delegate { e.CommitPlannedInterval(iv.Id); });
                e.Validate();
            });
            r.Add("life reject marking committed interval unresolved", delegate
            {
                var e = CreateActiveEngine();
                var iv = e.EvaluateAndPlanInterval("iv-1", "ent-1", 75000L, "rp-1");
                e.CommitPlannedInterval(iv.Id);
                PureAssert.Throws<InvalidOperationException>(delegate { e.MarkIntervalUnresolved(iv.Id, "late"); });
            });
        }

        private static void RegisterWarehouseAndCareTests(TestSuiteRunner r)
        {
            r.Add("life warehouse single ownership deposit and idempotent replay", delegate
            {
                var e = CreateActiveEngine();
                var s1 = e.DepositToWarehouse("dep-1", "Thing_Med1", "MedicineIndustrial", 5);
                var s2 = e.DepositToWarehouse("dep-1", "Thing_Med1", "MedicineIndustrial", 5);
                PureAssert.AreEqual(5, s1.AvailableQuantity);
                PureAssert.AreEqual(s1.NativeThingId, s2.NativeThingId);
                PureAssert.Throws<InvalidOperationException>(delegate { e.DepositToWarehouse("dep-2", "Thing_Med1", "MedicineIndustrial", 5); });
                PureAssert.Throws<InvalidOperationException>(delegate { e.DepositToWarehouse("dep-1", "Thing_Med1", "MedicineIndustrial", 4); });
                e.Validate();
            });
            r.Add("life warehouse withdraw respects reservations and removes empty slot", delegate
            {
                var e = CreateActiveEngine();
                e.DepositToWarehouse("dep-1", "Thing_Steel1", "Steel", 10);
                var w1 = e.WithdrawFromWarehouse("wd-1", "Thing_Steel1", 4);
                PureAssert.AreEqual(6, w1.Quantity);
                var w2 = e.WithdrawFromWarehouse("wd-2", "Thing_Steel1", 6);
                PureAssert.AreEqual(0, w2.Quantity);
                PureAssert.AreEqual(0, e.ReadWarehouseSlots().Count);
            });
            r.Add("life medical care reserves medicine, commits once, replays idempotently", delegate
            {
                var e = CreateActiveEngine();
                e.DepositToWarehouse("dep-med", "Thing_Med1", "MedicineIndustrial", 2);
                var care = e.PlanMedicalCare("care-1", "ent-1", "ent-2", "inj-cut-1", "Thing_Med1", true, 65000L);
                PureAssert.AreEqual(1, e.ReadWarehouseSlots()[0].ReservedQuantity);
                PureAssert.AreEqual(1, e.ReadWarehouseSlots()[0].AvailableQuantity);
                PureAssert.Throws<InvalidOperationException>(delegate { e.WithdrawFromWarehouse("wd-too-much", "Thing_Med1", 2); });

                var replay = e.PlanMedicalCare("care-1", "ent-1", "ent-2", "inj-cut-1", "Thing_Med1", true, 65000L);
                PureAssert.AreEqual(care.Id, replay.Id);

                var applied = e.MarkMedicalCareAppliedPendingProof(care.Id);
                PureAssert.AreEqual(CareOrderPhase.AppliedPendingProof, applied.Phase);

                var committed = e.CommitMedicalCare(care.Id, "proof-care-1", 66000L);
                PureAssert.AreEqual(CareOrderPhase.Committed, committed.Phase);
                PureAssert.AreEqual(1, e.ReadWarehouseSlots()[0].Quantity);
                PureAssert.AreEqual(0, e.ReadWarehouseSlots()[0].ReservedQuantity);

                // Second commit with same proof does not consume another medicine.
                e.CommitMedicalCare(care.Id, "proof-care-1", 66000L);
                PureAssert.AreEqual(1, e.ReadWarehouseSlots()[0].Quantity);
                PureAssert.Throws<InvalidOperationException>(delegate { e.CommitMedicalCare(care.Id, "proof-care-other", 66000L); });
                e.Validate();
            });
            r.Add("life medical care rejects missing facility, missing medicine, suspended medic", delegate
            {
                var e = CreateActiveEngine();
                e.DepositToWarehouse("dep-med", "Thing_Med1", "MedicineIndustrial", 1);
                PureAssert.Throws<InvalidOperationException>(delegate { e.PlanMedicalCare("c1", "ent-1", "ent-2", "i1", "Thing_Med1", false, 61000L); });
                PureAssert.Throws<InvalidOperationException>(delegate { e.PlanMedicalCare("c2", "ent-1", "ent-2", "i1", "Thing_NoMed", true, 61000L); });

                var iv = e.EvaluateAndPlanInterval("iv-fail", "ent-2", 75000L, "rp");
                e.MarkIntervalUnresolved(iv.Id, "fault");
                PureAssert.Throws<InvalidOperationException>(delegate { e.PlanMedicalCare("c3", "ent-1", "ent-2", "i1", "Thing_Med1", true, 61000L); });
            });
            r.Add("life unresolved medical care preserves medicine reservation and blocks commit/transfer", delegate
            {
                var e = CreateActiveEngine();
                e.DepositToWarehouse("dep-med", "Thing_Med1", "MedicineIndustrial", 1);
                var care = e.PlanMedicalCare("care-u", "ent-1", "ent-2", "inj-1", "Thing_Med1", true, 65000L);
                e.MarkMedicalCareUnresolved(care.Id, "HediffCallbackThrew");
                PureAssert.AreEqual(1, e.ReadWarehouseSlots()[0].ReservedQuantity);
                PureAssert.Throws<InvalidOperationException>(delegate { e.CommitMedicalCare(care.Id, "proof-x", 66000L); });
                PureAssert.Throws<InvalidOperationException>(delegate { e.TransferResponsibilityToNative("ent-1"); });
                e.Validate();
            });
        }

        private static void RegisterProductionAndValidationTests(TestSuiteRunner r)
        {
            r.Add("life production full lifecycle reserves material, produces once, replays safely", delegate
            {
                var e = CreateActiveEngine();
                e.DepositToWarehouse("dep-steel", "Thing_Steel1", "Steel", 25);
                var order = e.ReserveProductionOrder("prod-1", "ent-1", "Make_Components", "Bench_1", "Thing_Steel1", 12, 3000L, "ComponentIndustrial", 1, 61000L);
                PureAssert.AreEqual(ProductionOrderPhase.Reserved, order.Phase);
                PureAssert.AreEqual(12, e.ReadWarehouseSlots().Single(x => x.NativeThingId == "Thing_Steel1").ReservedQuantity);
                PureAssert.AreEqual(13, e.ReadWarehouseSlots().Single(x => x.NativeThingId == "Thing_Steel1").AvailableQuantity);

                // Replay returns same order without double reservation.
                var rep = e.ReserveProductionOrder("prod-1", "ent-1", "Make_Components", "Bench_1", "Thing_Steel1", 12, 3000L, "ComponentIndustrial", 1, 61000L);
                PureAssert.AreEqual(order.Id, rep.Id);
                PureAssert.AreEqual(12, e.ReadWarehouseSlots().Single(x => x.NativeThingId == "Thing_Steel1").ReservedQuantity);

                var p1 = e.AdvanceProductionWork(order.Id, 1500L);
                PureAssert.AreEqual(ProductionOrderPhase.InProgress, p1.Phase);
                PureAssert.AreEqual(1500L, p1.CompletedWorkTicks);
                PureAssert.Throws<InvalidOperationException>(delegate { e.CommitProductionOutput(order.Id, "Thing_Comp1", 62000L); });

                var p2 = e.AdvanceProductionWork(order.Id, 2000L);
                PureAssert.AreEqual(ProductionOrderPhase.OutputPendingProof, p2.Phase);
                PureAssert.AreEqual(3000L, p2.CompletedWorkTicks);

                var done = e.CommitProductionOutput(order.Id, "Thing_Comp1", 64000L);
                PureAssert.AreEqual(ProductionOrderPhase.Committed, done.Phase);
                PureAssert.AreEqual("Thing_Comp1", done.ProducedOutputId);
                PureAssert.AreEqual(13, e.ReadWarehouseSlots().Single(x => x.NativeThingId == "Thing_Steel1").Quantity);
                PureAssert.AreEqual(1, e.ReadWarehouseSlots().Single(x => x.NativeThingId == "Thing_Comp1").Quantity);

                // Idempotent replay does not manufacture twice.
                e.CommitProductionOutput(order.Id, "Thing_Comp1", 64000L);
                PureAssert.AreEqual(2, e.ReadWarehouseSlots().Count);
                PureAssert.Throws<InvalidOperationException>(delegate { e.CommitProductionOutput(order.Id, "Thing_Comp2", 64000L); });
                e.Validate();
            });
            r.Add("life production cancel releases reserved material", delegate
            {
                var e = CreateActiveEngine();
                e.DepositToWarehouse("dep-wood", "Thing_Wood1", "WoodLog", 30);
                var order = e.ReserveProductionOrder("prod-c", "ent-1", "Make_Planks", "Bench_1", "Thing_Wood1", 20, 2000L, "WoodPlank", 10, 61000L);
                PureAssert.AreEqual(10, e.ReadWarehouseSlots()[0].AvailableQuantity);
                var cancelled = e.CancelProductionOrder(order.Id);
                PureAssert.AreEqual(ProductionOrderPhase.Cancelled, cancelled.Phase);
                PureAssert.AreEqual(0, e.ReadWarehouseSlots()[0].ReservedQuantity);
                PureAssert.AreEqual(30, e.ReadWarehouseSlots()[0].AvailableQuantity);
                e.Validate();
            });
            r.Add("life production rejects insufficient stock, suspended worker, duplicate output ID, native transfer while active", delegate
            {
                var e = CreateActiveEngine();
                e.DepositToWarehouse("dep-wood", "Thing_Wood1", "WoodLog", 10);
                PureAssert.Throws<InvalidOperationException>(delegate { e.ReserveProductionOrder("p-big", "ent-1", "r", "f", "Thing_Wood1", 11, 1000L, "Out", 1, 61000L); });
                var order = e.ReserveProductionOrder("p-ok", "ent-1", "r", "f", "Thing_Wood1", 5, 1000L, "Out", 1, 61000L);
                PureAssert.Throws<InvalidOperationException>(delegate { e.TransferResponsibilityToNative("ent-1"); });
                e.AdvanceProductionWork(order.Id, 1000L);
                PureAssert.Throws<InvalidOperationException>(delegate { e.CommitProductionOutput(order.Id, "Thing_Wood1", 62000L); });
            });
            r.Add("life cross-operation cause collision rejected", delegate
            {
                var e = CreateActiveEngine();
                e.DepositToWarehouse("shared-cause", "Thing_Steel1", "Steel", 10);
                PureAssert.Throws<InvalidOperationException>(delegate { e.EvaluateAndPlanInterval("shared-cause", "ent-1", 75000L, "rp-1"); });
                PureAssert.Throws<InvalidOperationException>(delegate { e.CreditSuppliedNutrition("shared-cause", "ent-1", 1.0f); });
            });
            r.Add("life production blocks advance when worker becomes suspended", delegate
            {
                var e = CreateActiveEngine();
                e.DepositToWarehouse("dep-s", "Thing_S1", "Steel", 10);
                var order = e.ReserveProductionOrder("p-1", "ent-1", "r", "f", "Thing_S1", 5, 5000L, "Out", 1, 61000L);
                var iv = e.EvaluateAndPlanInterval("iv-u", "ent-1", 75000L, "rp");
                e.MarkIntervalUnresolved(iv.Id, "crisis");
                PureAssert.Throws<InvalidOperationException>(delegate { e.AdvanceProductionWork(order.Id, 1000L); });
            });
            r.Add("life production unresolved retains reservation and blocks commit/cancel", delegate
            {
                var e = CreateActiveEngine();
                e.DepositToWarehouse("dep-s", "Thing_S1", "Steel", 10);
                var order = e.ReserveProductionOrder("p-un", "ent-1", "r", "f", "Thing_S1", 6, 1000L, "Out", 1, 61000L);
                var u = e.MarkProductionOrderUnresolved(order.Id, "OutputSpawnThrew");
                PureAssert.AreEqual(ProductionOrderPhase.Unresolved, u.Phase);
                PureAssert.AreEqual("OutputSpawnThrew", u.FailureReason);
                PureAssert.AreEqual(6, e.ReadWarehouseSlots()[0].ReservedQuantity);
                PureAssert.Throws<InvalidOperationException>(delegate { e.CommitProductionOutput(order.Id, "Out1", 62000L); });
                PureAssert.Throws<InvalidOperationException>(delegate { e.CancelProductionOrder(order.Id); });
                e.Validate();
            });
        }

        private static DelegatedLifeEngine BuildRichEngine()
        {
            var e = CreateActiveEngine();
            var iv = e.EvaluateAndPlanInterval("iv-1", "ent-1", 75000L, "rp-1");
            e.CommitPlannedInterval(iv.Id);
            e.DepositToWarehouse("dep-med", "Thing_Med1", "MedicineIndustrial", 3);
            e.DepositToWarehouse("dep-steel", "Thing_Steel1", "Steel", 20);
            var care = e.PlanMedicalCare("care-1", "ent-1", "ent-2", "cut-1", "Thing_Med1", true, 76000L);
            e.CommitMedicalCare(care.Id, "proof-c1", 77000L);
            var prod = e.ReserveProductionOrder("prod-1", "ent-2", "MakeComp", "Bench1", "Thing_Steel1", 8, 2000L, "Comp", 2, 78000L);
            e.AdvanceProductionWork(prod.Id, 1000L);
            return e;
        }

        private static void RegisterXmlCodecTests(TestSuiteRunner r)
        {
            r.Add("life xml empty roundtrip", delegate
            {
                var e = new DelegatedLifeEngine("scope-empty", "site-empty");
                string xml = DelegatedLifeXmlCodec.Serialize(e);
                var d = DelegatedLifeXmlCodec.Deserialize(xml, "scope-empty");
                PureAssert.AreEqual(xml, DelegatedLifeXmlCodec.Serialize(d));
            });
            r.Add("life xml rich state roundtrip preserves all entities, reservations, and chains", delegate
            {
                var e = BuildRichEngine();
                string xml = DelegatedLifeXmlCodec.Serialize(e);
                var d = DelegatedLifeXmlCodec.Deserialize(xml, "scope-life-1");
                PureAssert.AreEqual(xml, DelegatedLifeXmlCodec.Serialize(d));
                PureAssert.AreEqual(75000L, d.DeriveProcessedThroughTick("ent-1"));
                PureAssert.AreEqual(1, d.ReadMedicalCareOrders().Count);
                PureAssert.AreEqual(1, d.ReadProductionOrders().Count);
                PureAssert.AreEqual(8, d.ReadWarehouseSlots().Single(x => x.NativeThingId == "Thing_Steel1").ReservedQuantity);
            });
            r.Add("life xml reject null engine", delegate { PureAssert.Throws<InvalidOperationException>(delegate { DelegatedLifeXmlCodec.Serialize(null); }); });
            r.Add("life xml reject wrong scope", delegate
            {
                string xml = DelegatedLifeXmlCodec.Serialize(BuildRichEngine());
                PureAssert.Throws<FormatException>(delegate { DelegatedLifeXmlCodec.Deserialize(xml, "other-scope"); });
            });
            r.Add("life xml reject wrong format", delegate
            {
                string xml = DelegatedLifeXmlCodec.Serialize(BuildRichEngine()).Replace("<format>1</format>", "<format>2</format>");
                PureAssert.Throws<FormatException>(delegate { DelegatedLifeXmlCodec.Deserialize(xml); });
            });
            r.Add("life xml reject root attribute", delegate
            {
                string xml = DelegatedLifeXmlCodec.Serialize(BuildRichEngine()).Replace("<DelegatedLifeState>", "<DelegatedLifeState x=\"1\">");
                PureAssert.Throws<FormatException>(delegate { DelegatedLifeXmlCodec.Deserialize(xml); });
            });
            r.Add("life xml reject unknown element", delegate
            {
                string xml = DelegatedLifeXmlCodec.Serialize(BuildRichEngine()).Replace("<format>1</format>", "<format>1</format><extra>1</extra>");
                PureAssert.Throws<FormatException>(delegate { DelegatedLifeXmlCodec.Deserialize(xml); });
            });
            r.Add("life xml reject duplicate element", delegate
            {
                string xml = DelegatedLifeXmlCodec.Serialize(BuildRichEngine()).Replace("<format>1</format>", "<format>1</format><format>1</format>");
                PureAssert.Throws<FormatException>(delegate { DelegatedLifeXmlCodec.Deserialize(xml); });
            });
            r.Add("life xml reject missing required element", delegate
            {
                string xml = DelegatedLifeXmlCodec.Serialize(BuildRichEngine()).Replace("<siteId>city-delegated-1</siteId>", "");
                PureAssert.Throws<FormatException>(delegate { DelegatedLifeXmlCodec.Deserialize(xml); });
            });
            r.Add("life xml reject count mismatches", delegate
            {
                string baseXml = DelegatedLifeXmlCodec.Serialize(BuildRichEngine());
                PureAssert.Throws<FormatException>(delegate { DelegatedLifeXmlCodec.Deserialize(baseXml.Replace("<residentCount>2</residentCount>", "<residentCount>3</residentCount>")); });
                PureAssert.Throws<FormatException>(delegate { DelegatedLifeXmlCodec.Deserialize(baseXml.Replace("<intervalCount>1</intervalCount>", "<intervalCount>0</intervalCount>")); });
                PureAssert.Throws<FormatException>(delegate { DelegatedLifeXmlCodec.Deserialize(baseXml.Replace("<warehouseCount>2</warehouseCount>", "<warehouseCount>1</warehouseCount>")); });
                PureAssert.Throws<FormatException>(delegate { DelegatedLifeXmlCodec.Deserialize(baseXml.Replace("<careCount>1</careCount>", "<careCount>2</careCount>")); });
                PureAssert.Throws<FormatException>(delegate { DelegatedLifeXmlCodec.Deserialize(baseXml.Replace("<productionCount>1</productionCount>", "<productionCount>0</productionCount>")); });
            });
            r.Add("life xml reject DTD", delegate
            {
                string xml = "<!DOCTYPE DelegatedLifeState><DelegatedLifeState />";
                PureAssert.Throws<System.Xml.XmlException>(delegate { DelegatedLifeXmlCodec.Deserialize(xml); });
            });
            r.Add("life xml reject bad enum", delegate
            {
                string xml = DelegatedLifeXmlCodec.Serialize(BuildRichEngine()).Replace("<mode>DelegatedLife</mode>", "<mode>BogusMode</mode>");
                PureAssert.Throws<FormatException>(delegate { DelegatedLifeXmlCodec.Deserialize(xml); });
            });
            r.Add("life xml reject tampered reservation digest", delegate
            {
                var e = BuildRichEngine();
                string dig = e.GetStartReservation("ent-1").Digest;
                string xml = DelegatedLifeXmlCodec.Serialize(e).Replace(dig, new string('0', 64));
                PureAssert.Throws<FormatException>(delegate { DelegatedLifeXmlCodec.Deserialize(xml); });
            });
            r.Add("life xml reject tampered interval digest", delegate
            {
                var e = BuildRichEngine();
                string dig = e.ReadIntervals()[0].Digest;
                string xml = DelegatedLifeXmlCodec.Serialize(e).Replace(dig, new string('f', 64));
                PureAssert.Throws<InvalidOperationException>(delegate { DelegatedLifeXmlCodec.Deserialize(xml); });
            });
            r.Add("life xml reject tampered warehouse reserved count", delegate
            {
                string xml = DelegatedLifeXmlCodec.Serialize(BuildRichEngine()).Replace("<reservedQuantity>8</reservedQuantity>", "<reservedQuantity>5</reservedQuantity>");
                PureAssert.Throws<InvalidOperationException>(delegate { DelegatedLifeXmlCodec.Deserialize(xml); });
            });
        }
    }
}
