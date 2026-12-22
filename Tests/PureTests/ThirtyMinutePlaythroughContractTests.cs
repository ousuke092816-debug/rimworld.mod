using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class ThirtyMinutePlaythroughContractTests
    {
        private sealed class Scenario
        {
            public readonly FakeSupplyDeliveryLedgerPort Ledger = new FakeSupplyDeliveryLedgerPort("scope");
            public readonly FakeSupplyDeliveryClock Clock = new FakeSupplyDeliveryClock();
            public readonly FakeSupplyNativePort Native = new FakeSupplyNativePort();
            public readonly List<ThirtyMinutePlaythroughContract> States = new List<ThirtyMinutePlaythroughContract>();
            private ThirtyMinutePlaythroughContract current;
            public int Persisted, Consumed, Healed;
            public Scenario()
            {
                SupplyDeliverySourceManifest manifest = SupplyDeliveryTestFactory.Manifest();
                Ledger.RegisterArmedTransfer(manifest);
                Native.BeforeObservation = SupplyDeliveryTestFactory.Observation(manifest);
                Native.AfterMoveObservation = SupplyDeliveryTestFactory.Observation(manifest, true);
                States.Add(new ThirtyMinutePlaythroughContract(Ledger, Native, Clock));
                current = new ThirtyMinutePlaythroughContract(Ledger, Native, Clock);
            }
            public void Advance()
            {
                Invoke(current, current.CompletedSteps, this);
                States.Add(Restore(current, this));
                current = Restore(current, this);
            }
        }

        private static Scenario first, second;
        private static readonly string[] Fields = { "journal", "life", "health", "rescue", "retirement", "tutorial" };
        private static FieldInfo Field(string name)
        { return typeof(ThirtyMinutePlaythroughContract).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic); }
        private static SpentFoodWitnessEntry Witness(string proof)
        { return new SpentFoodWitnessEntry("row", "ration", "first", proof, "identity", 0, "food", "spent", 2, "Meal", "", 100, 0.5f, SpentWitnessSourceStage.Committed, true, true, false); }
        private static void Invoke(ThirtyMinutePlaythroughContract play, int step, Scenario s)
        {
            switch (step)
            {
                case 0: play.RegisterCustody(); break;
                case 1: play.DetectShortage(); break;
                case 2: play.Resupply(); break;
                case 3: play.RunLifeInterval(); break;
                case 4: play.Treat(delegate {
                    s.Persisted++;
                    DelegatedHealthAndTreatmentModel saved = DelegatedHealthAndTreatmentXmlCodec.Deserialize(play.HealthStateXml);
                    PureAssert.AreEqual(DelegatedTreatmentPhase.HeldUnresolved, saved.TreatmentPhase("treat"));
                }, delegate { s.Consumed++; }, delegate { s.Healed++; }); break;
                case 5: play.Rescue(); break;
                case 6:
                    SpentWitnessConservationReport audit = play.Retire(Witness("ration-proof"), DestroyObservationOutcome.VerifiedDestroyedAndRemoved, new string[0]);
                    PureAssert.IsTrue(audit.IsBalanced);
                    PureAssert.AreEqual(2, audit.CertifiedDisposedCount);
                    PureAssert.AreEqual(0, audit.UnresolvedCount);
                    break;
                default: throw new ArgumentOutOfRangeException("step");
            }
        }
        private static string[] Parts(string snapshot)
        {
            string[] result = new string[6]; int offset = 0;
            for (int i = 0; i < result.Length; i++)
            {
                int colon = snapshot.IndexOf(':', offset);
                PureAssert.IsTrue(colon > offset);
                int length = Int32.Parse(snapshot.Substring(offset, colon - offset), CultureInfo.InvariantCulture);
                PureAssert.IsTrue(length > 0 && length <= snapshot.Length - colon - 1);
                result[i] = snapshot.Substring(colon + 1, length);
                offset = colon + 1 + length;
            }
            PureAssert.AreEqual(snapshot.Length, offset);
            return result;
        }
        private static object Decode(int i, string xml)
        {
            switch (i)
            {
                case 0: return RationSupplyDeliveryXmlCodec.Deserialize(xml, "scope");
                case 1: return DelegatedLifeXmlCodec.Deserialize(xml, "scope");
                case 2: return DelegatedHealthAndTreatmentXmlCodec.Deserialize(xml);
                case 3: return DelegatedRescueHandoverXmlCodec.ImportXml(xml);
                case 4: return SpentWitnessRetirementXmlCodec.ImportXml(xml);
                case 5: return BeginnerTutorialXmlCodec.Deserialize(xml);
                default: throw new ArgumentOutOfRangeException("i");
            }
        }
        private static string Encode(int i, object value)
        {
            switch (i)
            {
                case 0: return RationSupplyDeliveryXmlCodec.Serialize((RationSupplyDeliveryJournal)value);
                case 1: return DelegatedLifeXmlCodec.Serialize((DelegatedLifeEngine)value);
                case 2: return DelegatedHealthAndTreatmentXmlCodec.Serialize((DelegatedHealthAndTreatmentModel)value);
                case 3: return DelegatedRescueHandoverXmlCodec.ExportXml((DelegatedRescueHandoverEngine)value);
                case 4: return SpentWitnessRetirementXmlCodec.ExportXml((SpentWitnessRetirementEngine)value);
                case 5: return BeginnerTutorialXmlCodec.Serialize((BeginnerTutorialProgressModel)value);
                default: throw new ArgumentOutOfRangeException("i");
            }
        }
        // The production contract has no aggregate loader. This test-only reconstruction
        // reloads the six saved documents; the fake ledger and native state remain external.
        private static ThirtyMinutePlaythroughContract Restore(ThirtyMinutePlaythroughContract previous, Scenario s)
        {
            ThirtyMinutePlaythroughContract restored = new ThirtyMinutePlaythroughContract(s.Ledger, s.Native, s.Clock);
            string[] parts = Parts(previous.Checkpoints[previous.CompletedSteps - 1]);
            for (int i = 0; i < parts.Length; i++) Field(Fields[i]).SetValue(restored, Decode(i, parts[i]));
            RationSupplyDeliveryJournal journal = (RationSupplyDeliveryJournal)Field("journal").GetValue(restored);
            DelegatedLifeEngine life = (DelegatedLifeEngine)Field("life").GetValue(restored);
            Field("coordinator").SetValue(restored, new DelegatedSupplyAndLifeCoordinator(journal, life));
            Field("step").SetValue(restored, previous.CompletedSteps);
            List<string> checkpoints = (List<string>)Field("checkpoints").GetValue(restored);
            checkpoints.AddRange(previous.Checkpoints);
            return restored;
        }
        private static Scenario Full()
        {
            Scenario scenario = new Scenario();
            for (int i = 0; i < 7; i++) scenario.Advance();
            return scenario;
        }
        private static Scenario First() { if (first == null) first = Full(); return first; }
        private static Scenario Second() { if (second == null) second = Full(); return second; }
        private static string Digest(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder b = new StringBuilder();
                foreach (byte item in hash) b.Append(item.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        private static void NoDeliveryLocks(ThirtyMinutePlaythroughContract play)
        {
            RationSupplyDeliveryJournal j = (RationSupplyDeliveryJournal)Field("journal").GetValue(play);
            PureAssert.IsFalse(j.HasActiveForTransfer("transfer"));
            PureAssert.IsFalse(j.HasActiveForIntent("intent"));
            PureAssert.IsFalse(j.HasActiveForCity("city"));
            PureAssert.IsFalse(j.HasActiveForEntity("entity"));
            PureAssert.IsFalse(j.HasActiveForNative("recipient"));
            PureAssert.IsFalse(j.HasActiveForFood("food"));
        }
        public static void Register(TestSuiteRunner runner)
        {
            for (int checkpoint = 0; checkpoint < 7; checkpoint++)
            {
                int c = checkpoint;
                for (int component = 0; component < 6; component++)
                {
                    int k = component;
                    runner.Add("playthrough/xml-" + c + "-" + k, delegate {
                        string xml = Parts(First().States[7].Checkpoints[c])[k];
                        PureAssert.AreEqual(xml, Encode(k, Decode(k, xml)));
                        PureAssert.AreEqual(xml, Encode(k, Field(Fields[k]).GetValue(First().States[c + 1])));
                    });
                }
                runner.Add("playthrough/deterministic-checkpoint-" + c, delegate {
                    string a = First().States[7].Checkpoints[c], b = Second().States[7].Checkpoints[c];
                    PureAssert.AreEqual(a, b);
                    PureAssert.AreEqual(Digest(a), Digest(b));
                });
                runner.Add("playthrough/checkpoint-state-" + c, delegate {
                    ThirtyMinutePlaythroughContract p = First().States[c + 1];
                    PureAssert.AreEqual(c + 1, p.CompletedSteps);
                    PureAssert.AreEqual(c + 1, p.Checkpoints.Count);
                    PureAssert.AreEqual(c < 1 ? 1 : c < 2 ? 2 : 3, p.TutorialCompletedCount);
                    PureAssert.AreEqual(c < 5 ? 0 : 1, p.CommittedHandovers);
                    PureAssert.AreEqual(c < 6 ? 0 : 1, p.RetiredWitnessCount);
                    NoDeliveryLocks(p);
                });
            }
            // All seven operations reject in the wrong state, including replay of every
            // completed step. The unchanged XML and external call counts are checked.
            for (int state = 0; state <= 7; state++)
            {
                int s = state;
                for (int operation = 0; operation < 7; operation++)
                {
                    int op = operation;
                    if (op == s) continue;
                    runner.Add("playthrough/order-" + s + "-" + op, delegate {
                        Scenario scenario = First();
                        ThirtyMinutePlaythroughContract p = scenario.States[s];
                        int moves = scenario.Native.MoveCallCount, consumed = scenario.Consumed, healed = scenario.Healed;
                        string old = s == 0 ? null : p.Checkpoints[s - 1];
                        PureAssert.Throws<InvalidOperationException>(delegate { Invoke(p, op, scenario); });
                        PureAssert.AreEqual(s, p.CompletedSteps);
                        PureAssert.AreEqual(old, s == 0 ? null : p.Checkpoints[s - 1]);
                        PureAssert.AreEqual(moves, scenario.Native.MoveCallCount);
                        PureAssert.AreEqual(consumed, scenario.Consumed);
                        PureAssert.AreEqual(healed, scenario.Healed);
                        if (s > 0 && op == s - 1)
                        {
                            string[] saved = Parts(old);
                            for (int i = 0; i < saved.Length; i++)
                                PureAssert.AreEqual(saved[i], Encode(i, Field(Fields[i]).GetValue(p)));
                        }
                        NoDeliveryLocks(p);
                    });
                }
            }
            runner.Add("playthrough/final-effects", delegate {
                Scenario s = First(); ThirtyMinutePlaythroughContract p = s.States[7];
                PureAssert.AreEqual(1, s.Native.MoveCallCount);
                PureAssert.AreEqual(2, s.Persisted); PureAssert.AreEqual(1, s.Consumed); PureAssert.AreEqual(1, s.Healed);
                PureAssert.IsTrue(Math.Abs(p.Nutrition - 4.2f) < 0.0001f);
                PureAssert.AreEqual(15000L, p.UnprocessedLifeTicks); PureAssert.AreEqual(0.5m, p.Injury);
                PureAssert.AreEqual(64, Digest(p.Checkpoints[6]).Length);
            });
            runner.Add("playthrough/reject-witness-mismatch", delegate {
                Scenario s = new Scenario(); for (int i = 0; i < 6; i++) s.Advance();
                ThirtyMinutePlaythroughContract p = s.States[6];
                PureAssert.Throws<InvalidOperationException>(delegate { p.Retire(Witness("wrong"), DestroyObservationOutcome.VerifiedDestroyedAndRemoved, new string[0]); });
                PureAssert.AreEqual(6, p.CompletedSteps); NoDeliveryLocks(p);
                p.Retire(Witness("ration-proof"), DestroyObservationOutcome.VerifiedDestroyedAndRemoved, new string[0]);
                PureAssert.AreEqual(7, p.CompletedSteps); NoDeliveryLocks(p);
            });
            runner.Add("playthrough/reject-unverified-destruction", delegate {
                Scenario s = new Scenario(); for (int i = 0; i < 6; i++) s.Advance();
                ThirtyMinutePlaythroughContract p = s.States[6];
                PureAssert.Throws<InvalidOperationException>(delegate { p.Retire(Witness("ration-proof"), DestroyObservationOutcome.MissingAfterCallbackException, new string[0]); });
                PureAssert.AreEqual(6, p.CompletedSteps); NoDeliveryLocks(p);
            });
            runner.Add("playthrough/reject-null-treatment-callback", delegate {
                Scenario s = new Scenario(); for (int i = 0; i < 4; i++) s.Advance();
                ThirtyMinutePlaythroughContract p = s.States[4];
                PureAssert.Throws<ArgumentNullException>(delegate { p.Treat(null, delegate { }, delegate { }); });
                PureAssert.AreEqual(4, p.CompletedSteps); NoDeliveryLocks(p);
            });
            runner.Add("playthrough/preparation-fault-without-allocation", delegate {
                Scenario s = new Scenario(); for (int i = 0; i < 2; i++) s.Advance();
                ThirtyMinutePlaythroughContract p = s.States[2];
                s.Ledger.FailOnAllocatePrepare = delegate(string cause) { return true; };
                PureAssert.Throws<InvalidOperationException>(delegate { p.Resupply(); });
                PureAssert.AreEqual(2, p.CompletedSteps); PureAssert.AreEqual(0, s.Native.MoveCallCount);
                PureAssert.IsTrue(((RationSupplyDeliveryJournal)Field("journal").GetValue(p)).IsFaulted);
                NoDeliveryLocks(p);
            });
            runner.Add("playthrough/unarmed-transfer-mismatch", delegate {
                Scenario s = new Scenario(); for (int i = 0; i < 2; i++) s.Advance();
                ThirtyMinutePlaythroughContract p = s.States[2];
                s.Ledger.RegisterArmedTransfer(SupplyDeliveryTestFactory.Manifest("scope", "different", "transfer"));
                PureAssert.Throws<InvalidOperationException>(delegate { p.Resupply(); });
                PureAssert.AreEqual(2, p.CompletedSteps); PureAssert.AreEqual(0, s.Native.MoveCallCount);
                NoDeliveryLocks(p);
            });
            runner.Add("playthrough/ambiguous-native-fault-retains-lock", delegate {
                Scenario s = new Scenario(); for (int i = 0; i < 2; i++) s.Advance();
                ThirtyMinutePlaythroughContract p = s.States[2];
                s.Native.MoveException = new InvalidOperationException("injected move fault");
                PureAssert.Throws<InvalidOperationException>(delegate { p.Resupply(); });
                RationSupplyDeliveryJournal j = (RationSupplyDeliveryJournal)Field("journal").GetValue(p);
                PureAssert.AreEqual(2, p.CompletedSteps); PureAssert.AreEqual(1, s.Native.MoveCallCount);
                PureAssert.IsTrue(j.IsFaulted); PureAssert.IsTrue(j.HasActiveForTransfer("transfer"));
                PureAssert.IsTrue(j.HasActiveForEntity("entity")); PureAssert.IsTrue(j.HasActiveForFood("food"));
            });
            runner.Add("playthrough/treatment-fault-retains-uncertainty", delegate {
                Scenario s = new Scenario(); for (int i = 0; i < 4; i++) s.Advance();
                ThirtyMinutePlaythroughContract p = s.States[4];
                PureAssert.Throws<InvalidOperationException>(delegate {
                    p.Treat(delegate { }, delegate { throw new InvalidOperationException("injected medicine fault"); }, delegate { });
                });
                DelegatedHealthAndTreatmentModel health = (DelegatedHealthAndTreatmentModel)Field("health").GetValue(p);
                PureAssert.AreEqual(4, p.CompletedSteps);
                PureAssert.AreEqual(DelegatedTreatmentPhase.HeldUnresolved, health.TreatmentPhase("treat"));
                PureAssert.AreEqual(DelegatedTreatmentPhase.HeldUnresolved, DelegatedHealthAndTreatmentXmlCodec.Deserialize(p.HealthStateXml).TreatmentPhase("treat"));
                NoDeliveryLocks(p);
            });
        }
    }
}
