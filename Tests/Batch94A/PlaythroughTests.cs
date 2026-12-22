using System;
using System.Diagnostics;
using Inheritance.Colony;
using Inheritance.Core;
using Inheritance.PureTests;

public static class PlaythroughTests
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static void Reject(Action action) { bool rejected = false; try { action(); } catch (InvalidOperationException) { rejected = true; } Check(rejected, "Expected rejection"); }
    private static SpentFoodWitnessEntry Witness(string proof)
    { return new SpentFoodWitnessEntry("row", "ration", "first", proof, "identity", 0, "food", "spent", 2, "Meal", "", 100, 0.5f, SpentWitnessSourceStage.Committed, true, true, false); }
    private static ThirtyMinutePlaythroughContract Run()
    {
        FakeSupplyDeliveryLedgerPort ledger = new FakeSupplyDeliveryLedgerPort("scope");
        FakeSupplyDeliveryClock clock = new FakeSupplyDeliveryClock();
        SupplyDeliverySourceManifest manifest = SupplyDeliveryTestFactory.Manifest();
        ledger.RegisterArmedTransfer(manifest);
        FakeSupplyNativePort native = new FakeSupplyNativePort();
        native.BeforeObservation = SupplyDeliveryTestFactory.Observation(manifest);
        native.AfterMoveObservation = SupplyDeliveryTestFactory.Observation(manifest, true);
        ThirtyMinutePlaythroughContract play = new ThirtyMinutePlaythroughContract(ledger, native, clock);
        Reject(delegate { play.DetectShortage(); });
        play.RegisterCustody(); Check(play.CompletedSteps == 1, "custody");
        play.DetectShortage(); Check(play.CompletedSteps == 2, "shortage");
        play.Resupply(); Check(native.MoveCallCount == 1, "duplicate move"); Check(Math.Abs(play.Nutrition - 4.6f) < 0.0001f, "credit");
        play.RunLifeInterval(); Check(Math.Abs(play.Nutrition - 4.2f) < 0.0001f, "nutrition");
        Check(play.UnprocessedLifeTicks == 15000, "held tick accounting changed");
        int persisted = 0, consumed = 0, healed = 0;
        play.Treat(delegate { persisted++; Check(play.HealthStateXml.Contains("delegatedHealth"), "health checkpoint"); }, delegate { consumed++; }, delegate { healed++; });
        Check(persisted == 2 && consumed == 1 && healed == 1 && play.Injury == 0.5m, "treatment replay");
        play.Rescue(); Check(play.CommittedHandovers == 1 && play.TutorialCompletedCount == 3, "rescue/tutorial");
        Reject(delegate { play.Retire(Witness("unrelated"), DestroyObservationOutcome.VerifiedDestroyedAndRemoved, new string[0]); });
        Reject(delegate { play.Retire(Witness("ration-proof"), DestroyObservationOutcome.MissingAfterCallbackException, new string[0]); });
        SpentWitnessConservationReport audit = play.Retire(Witness("ration-proof"), DestroyObservationOutcome.VerifiedDestroyedAndRemoved, new string[0]);
        Check(audit.IsBalanced && audit.TotalCommittedCount == 2 && audit.CertifiedDisposedCount == 2 && audit.LiveCount == 0, "audit");
        Check(play.CompletedSteps == 7 && play.Checkpoints.Count == 7 && play.RetiredWitnessCount == 1, "finish");
        Reject(delegate { play.Resupply(); });
        return play;
    }
    public static int Main()
    {
        try
        {
            Stopwatch timer = Stopwatch.StartNew();
            ThirtyMinutePlaythroughContract a = Run();
            ThirtyMinutePlaythroughContract b = Run();
            for (int i = 0; i < 7; i++) Check(a.Checkpoints[i] == b.Checkpoints[i], "nondeterministic checkpoint " + i);
            timer.Stop();
            Console.WriteLine("Batch 94A: " + checks + " checks passed in " + timer.ElapsedMilliseconds + " ms");
            return timer.ElapsedMilliseconds < 400 ? 0 : 1;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
