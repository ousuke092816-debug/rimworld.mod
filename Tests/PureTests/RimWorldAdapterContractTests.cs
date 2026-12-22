using System;
using System.Collections.Generic;
using Inheritance.Core;
using Inheritance.Colony;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class RimWorldAdapterContractTests
    {
        private static string XmlFor(RimWorld17BlobCodec codec)
        {
            switch (codec) {
                case RimWorld17BlobCodec.RationSupplyDelivery: return RationSupplyDeliveryXmlCodec.Serialize(new RationSupplyDeliveryJournal("scope"));
                case RimWorld17BlobCodec.DelegatedLife: return DelegatedLifeXmlCodec.Serialize(new DelegatedLifeEngine("scope", "site"));
                case RimWorld17BlobCodec.DelegatedRescueHandover: return DelegatedRescueHandoverXmlCodec.ExportXml(new DelegatedRescueHandoverEngine("scope", "site", 5));
                case RimWorld17BlobCodec.SpentWitnessRetirement: return SpentWitnessRetirementXmlCodec.ExportXml(new SpentWitnessRetirementEngine("scope"));
                case RimWorld17BlobCodec.WorldDiplomacy:
                    var nations = new List<WorldBaselineNation>(); var cities = new List<WorldBaselineCity>();
                    for (int i = 0; i < 6; i++) { nations.Add(new WorldBaselineNation("n"+i,"ng"+i,"culture"+i,"Nation"+i,"c"+i+"4")); for (int j = 1; j <= 4; j++) cities.Add(new WorldBaselineCity("c"+i+j,"g"+i+j,"culture"+i,"n"+i,j)); }
                    return WorldDiplomacyXmlCodec.Serialize(new WorldDiplomacyAndGrowthEngine("scope",0,nations,cities));
                default: throw new ArgumentOutOfRangeException("codec");
            }
        }
        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("FIX01 registered codec validators override and clear", delegate {
                RimWorldAdapterContracts.ClearRegisteredCodecValidators();
                try {
                    string observed = null;
                    RimWorldAdapterContracts.RegisterCodecValidator(RimWorld17BlobCodec.DelegatedLife, delegate(string value) { observed = value; });
                    RimWorldAdapterContracts.ValidateCodec("direct delegate", RimWorld17BlobCodec.DelegatedLife);
                    PureAssert.AreEqual("direct delegate", observed);
                    PureAssert.Throws<ArgumentNullException>(delegate { RimWorldAdapterContracts.RegisterCodecValidator(RimWorld17BlobCodec.DelegatedLife, null); });
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { RimWorldAdapterContracts.RegisterCodecValidator((RimWorld17BlobCodec)99, delegate(string x) { }); });
                    RimWorldAdapterContracts.ClearRegisteredCodecValidators();
                    RimWorldAdapterContracts.ValidateCodec(XmlFor(RimWorld17BlobCodec.DelegatedLife), RimWorld17BlobCodec.DelegatedLife);
                } finally { RimWorldAdapterContracts.ClearRegisteredCodecValidators(); }
            });
            runner.Add("FIX01 reflection scans other loaded assemblies and unwraps", delegate {
                System.Reflection.AssemblyName name = new System.Reflection.AssemblyName("Fix01SeparateCodecAssembly");
                System.Reflection.Emit.AssemblyBuilder assembly = AppDomain.CurrentDomain.DefineDynamicAssembly(name, System.Reflection.Emit.AssemblyBuilderAccess.Run);
                System.Reflection.Emit.ModuleBuilder module = assembly.DefineDynamicModule("codec");
                System.Reflection.Emit.TypeBuilder type = module.DefineType("Fix01.SeparateCodec", System.Reflection.TypeAttributes.Public);
                System.Reflection.Emit.MethodBuilder method = type.DefineMethod("Validate", System.Reflection.MethodAttributes.Public | System.Reflection.MethodAttributes.Static, typeof(void), new Type[] { typeof(string) });
                System.Reflection.Emit.ILGenerator il = method.GetILGenerator();
                il.Emit(System.Reflection.Emit.OpCodes.Ldarg_0);
                il.Emit(System.Reflection.Emit.OpCodes.Newobj, typeof(ArgumentException).GetConstructor(new Type[] { typeof(string) }));
                il.Emit(System.Reflection.Emit.OpCodes.Throw);
                System.Reflection.Emit.MethodBuilder invalid = type.DefineMethod("Invalid", System.Reflection.MethodAttributes.Public | System.Reflection.MethodAttributes.Static, typeof(void), new Type[] { typeof(string) });
                System.Reflection.Emit.ILGenerator invalidIl = invalid.GetILGenerator();
                invalidIl.Emit(System.Reflection.Emit.OpCodes.Ldarg_0);
                invalidIl.Emit(System.Reflection.Emit.OpCodes.Newobj, typeof(InvalidOperationException).GetConstructor(new Type[] { typeof(string) }));
                invalidIl.Emit(System.Reflection.Emit.OpCodes.Throw);
                type.CreateType();
                System.Reflection.MethodInfo invoke = typeof(RimWorldAdapterContracts).GetMethod("InvokeCodec", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                try {
                    invoke.Invoke(null, new object[] { "Fix01.SeparateCodec, WrongAssemblyName", "Validate", new object[] { "inner detail" } });
                    throw new Exception("Expected codec exception.");
                } catch (System.Reflection.TargetInvocationException ex) {
                    PureAssert.IsTrue(ex.InnerException is ArgumentException);
                    PureAssert.AreEqual("inner detail", ex.InnerException.Message);
                }
                try {
                    invoke.Invoke(null, new object[] { "Fix01.SeparateCodec, WrongAssemblyName", "Invalid", new object[] { "invalid detail" } });
                    throw new Exception("Expected codec exception.");
                } catch (System.Reflection.TargetInvocationException ex) {
                    PureAssert.IsTrue(ex.InnerException is InvalidOperationException);
                    PureAssert.AreEqual("invalid detail", ex.InnerException.Message);
                }
            });
            for (int i = 0; i < 32; i++) {
                int mask = i;
                runner.Add("22b2 dlc boundary " + mask, delegate {
                    bool anomaly = (mask & 16) != 0;
                    DlcEnvironmentSnapshot s = DlcDetectionContract.Capture((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0, (mask & 8) != 0, anomaly, false);
                    PureAssert.AreEqual(anomaly, s.IsAnomalyBlocked);
                    PureAssert.AreEqual(anomaly ? "AnomalyUnsupported" : null, s.AnomalyWarningCode);
                    for (int bit = 0; bit < 4; bit++) PureAssert.AreEqual((mask & (1 << bit)) != 0, s.ActiveSupportedDlcs.Contains((SupportedDlcKind)bit));
                    if (anomaly) PureAssert.Throws<InvalidOperationException>(delegate { DlcDetectionContract.Capture((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0, (mask & 8) != 0, true, true); });
                    else PureAssert.IsFalse(DlcDetectionContract.Capture((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0, (mask & 8) != 0, false, true).IsAnomalyBlocked);
                });
            }
            for (int i = 0; i < 32; i++) {
                int mask = i;
                runner.Add("22b2 caravan mapping " + mask, delegate {
                    var raw = new RawCaravanObservation { CaravanId = "caravan", FactionId = "faction", IsPlayerOwned = (mask & 1) != 0, Moving = (mask & 2) != 0, TileId = 7, PassengerSlots = 3, LockConflictCount = 2, ObservedTick = 99, Capacity = 10, Usage = (mask & 4) != 0 ? 12 : 4, Pawns = new List<RawCaravanPawnObservation>() };
                    raw.Pawns.Add(new RawCaravanPawnObservation { Humanlike = true });
                    raw.Pawns.Add(new RawCaravanPawnObservation { Humanlike = true, Dead = (mask & 8) != 0, Downed = (mask & 16) != 0 });
                    raw.Pawns.Add(new RawCaravanPawnObservation { Humanlike = false });
                    var m = RimWorldAdapterContracts.MapCaravan(raw);
                    PureAssert.AreEqual(raw.CaravanId, m.CaravanId); PureAssert.AreEqual(raw.FactionId, m.FactionId);
                    PureAssert.AreEqual(raw.IsPlayerOwned, m.IsPlayerOwned); PureAssert.AreEqual(!raw.Moving, m.IsStopped);
                    PureAssert.AreEqual(7, m.TileId); PureAssert.AreEqual((mask & 24) == 0 ? 2 : 1, m.EscortCount);
                    PureAssert.AreEqual(3, m.PassengerSlots); PureAssert.AreEqual(2, m.LockConflictCount); PureAssert.AreEqual(99, m.ObservedTick);
                    PureAssert.AreEqual((mask & 4) != 0 ? 0f : 6f, m.SpareCapacity);
                    var candidate = new RescueCaravanCandidate(m.CaravanId, m.FactionId, m.IsPlayerOwned, m.TileId, m.IsStopped, m.EscortCount, m.PassengerSlots, m.SpareCapacity, m.LockConflictCount, m.ObservedTick);
                    PureAssert.AreEqual(m.EscortCount, candidate.HumanEscortCount);
                });
            }
            for (int i = 0; i < 24; i++) {
                int n = i;
                runner.Add("22b2 conflict source and field " + n, delegate {
                    int source = n / 8, field = n % 8;
                    var key = new SupplyTransferLockKey("id", "intent", field == 0 ? "city" : "other", field == 1 ? "entity" : "other", field == 2 ? "entity" : null, field == 3 ? "food" : null, field == 4 ? "food" : null, field == 5 ? "food" : null, field != 7);
                    var supply = new List<SupplyTransferLockKey>(); var rescue = new List<SupplyTransferLockKey>(); var external = new List<SupplyTransferLockKey>();
                    (source == 0 ? supply : source == 1 ? rescue : external).Add(key);
                    var probe = new TransportConflictProbe("city", null, new string[] { "entity" }, new string[] { "food" });
                    bool actual = RimWorldAdapterContracts.AnyTransportConflict(supply, rescue, external, probe, null, SupplyTransferConflictPredicate.ConflictsWithTransfer);
                    PureAssert.AreEqual(field < 6, actual);
                });
            }
            foreach (RimWorld17BlobCodec c in Enum.GetValues(typeof(RimWorld17BlobCodec))) {
                RimWorld17BlobCodec codec = c;
                for (int i = 0; i < 6; i++) {
                    int mode = i;
                    runner.Add("22b2 envelope " + codec + " " + mode, delegate {
                        string xml = XmlFor(codec); bool checkedSource = false;
                        string hash = RimWorldAdapterContracts.PrepareBlobEnvelope(xml, codec, delegate(string x) { checkedSource = x == xml; });
                        PureAssert.IsTrue(checkedSource); PureAssert.AreEqual(64, hash.Length);
                        if (mode == 0) {
                            string envelope = RimWorldAdapterContracts.EncodeBlobEnvelope(xml);
                            string loaded = RimWorldAdapterContracts.DecodeBlobEnvelope(envelope);
                            PureAssert.AreEqual(xml, loaded); PureAssert.AreEqual(hash, RimWorldAdapterContracts.BlobSha256(loaded));
                            RimWorldAdapterContracts.VerifyBlobEnvelope(loaded, hash, codec);
                        }
                        else if (mode == 1) PureAssert.Throws<InvalidOperationException>(delegate { RimWorldAdapterContracts.VerifyBlobEnvelope(xml + " ", hash, codec); });
                        else if (mode == 2) PureAssert.Throws<InvalidOperationException>(delegate { RimWorldAdapterContracts.VerifyBlobEnvelope(xml, hash.Substring(1), codec); });
                        else if (mode == 3) PureAssert.Throws<InvalidOperationException>(delegate { RimWorldAdapterContracts.VerifyBlobEnvelope(xml, null, codec); });
                        else if (mode == 4) PureAssert.Throws<InvalidOperationException>(delegate { RimWorldAdapterContracts.VerifyBlobEnvelope(null, hash, codec); });
                        else PureAssert.Throws<InvalidOperationException>(delegate { RimWorldAdapterContracts.VerifyBlobEnvelope(xml, hash.ToUpperInvariant(), codec); });
                    });
                }
            }
            runner.Add("22b2 supply exception does not bypass rescue", delegate {
                var k = new SupplyTransferLockKey("id", null, "city", null, null, null, null, null, true);
                var p = new TransportConflictProbe("city", null, null, null);
                PureAssert.IsFalse(RimWorldAdapterContracts.AnyTransportConflict(new[] { k }, new SupplyTransferLockKey[0], new SupplyTransferLockKey[0], p, "id", SupplyTransferConflictPredicate.ConflictsWithTransfer));
                PureAssert.IsTrue(RimWorldAdapterContracts.AnyTransportConflict(new SupplyTransferLockKey[0], new[] { k }, new SupplyTransferLockKey[0], p, "id", SupplyTransferConflictPredicate.ConflictsWithTransfer));
            });
            runner.Add("22b2 envelope exact code units", delegate {
                string value = "\r\n\r\t\u65e5\ud800\udc00\ud800";
                PureAssert.AreEqual(value, RimWorldAdapterContracts.DecodeBlobEnvelope(RimWorldAdapterContracts.EncodeBlobEnvelope(value)));
                PureAssert.Throws<FormatException>(delegate { RimWorldAdapterContracts.DecodeBlobEnvelope("YQ=="); });
                PureAssert.Throws<FormatException>(delegate { RimWorldAdapterContracts.DecodeBlobEnvelope("YQ== "); });
            });
            for (int i = 0; i < 16; i++) {
                int mask = i;
                runner.Add("adapter DLC flags " + mask, delegate {
                    List<SupportedDlcKind> result = RimWorldAdapterContracts.MapDlcs((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0, (mask & 8) != 0);
                    for (int bit = 0; bit < 4; bit++) PureAssert.AreEqual((mask & (1 << bit)) != 0, result.Contains((SupportedDlcKind)bit));
                });
            }
            for (int i = 0; i < 64; i++) {
                int mask = i;
                runner.Add("adapter destroy observation " + mask, delegate {
                    bool failed = (mask & 1) != 0, other = (mask & 2) != 0, present = (mask & 4) != 0;
                    bool owned = (mask & 8) != 0, destroyed = (mask & 16) != 0, parent = (mask & 32) != 0;
                    DestroyObservationOutcome expected = other ? DestroyObservationOutcome.MovedToOtherHolderAnomaly :
                        present || owned ? DestroyObservationOutcome.StillPresentAfterException :
                        destroyed && !parent && !failed ? DestroyObservationOutcome.VerifiedDestroyedAndRemoved :
                        parent ? DestroyObservationOutcome.MovedToOtherHolderAnomaly : DestroyObservationOutcome.MissingAfterCallbackException;
                    PureAssert.AreEqual(expected, RimWorldAdapterContracts.ClassifyDestroy(failed, other, present, owned, destroyed, parent));
                });
            }
            for (int i = 0; i < 8; i++) {
                int mask = i;
                runner.Add("adapter escort " + mask, delegate {
                    PureAssert.AreEqual(mask == 4, RimWorldAdapterContracts.IsEscort((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0));
                });
            }
            float[] bad = { -1f, Single.NaN, Single.PositiveInfinity, Single.NegativeInfinity };
            foreach (float n in bad) {
                float value = n;
                runner.Add("adapter invalid capacity " + value, delegate { float spare; PureAssert.IsFalse(RimWorldAdapterContracts.TrySpareCapacity(value, 0, out spare)); });
                runner.Add("adapter invalid usage " + value, delegate { float spare; PureAssert.IsFalse(RimWorldAdapterContracts.TrySpareCapacity(1, value, out spare)); });
            }
            runner.Add("adapter capacity spare", delegate { float spare; PureAssert.IsTrue(RimWorldAdapterContracts.TrySpareCapacity(10, 3, out spare)); PureAssert.AreEqual(7f, spare); });
            runner.Add("adapter capacity clamp", delegate { float spare; PureAssert.IsTrue(RimWorldAdapterContracts.TrySpareCapacity(1, 3, out spare)); PureAssert.AreEqual(0f, spare); });
            runner.Add("adapter blob missing", delegate { PureAssert.Throws<InvalidOperationException>(delegate { RimWorldAdapterContracts.ValidateBlobForSave(null, delegate(string x) {}, delegate(string x) {}); }); });
            runner.Add("adapter blob validates in order", delegate { string result = ""; RimWorldAdapterContracts.ValidateBlobForSave("<x/>", delegate(string x) { result += "C"; }, delegate(string x) { result += "S"; }); PureAssert.AreEqual("CS", result); });
            runner.Add("adapter blob load null", delegate { RimWorldAdapterContracts.ValidateBlobAfterLoad(null, delegate(string x) { throw new Exception(); }); });
            runner.Add("adapter blob codec failure stops save", delegate { bool source = false; PureAssert.Throws<FormatException>(delegate { RimWorldAdapterContracts.ValidateBlobForSave("x", delegate(string x) { throw new FormatException(); }, delegate(string x) { source = true; }); }); PureAssert.IsFalse(source); });
            foreach (RimWorld17BlobCodec codecValue in Enum.GetValues(typeof(RimWorld17BlobCodec))) {
                RimWorld17BlobCodec codec = codecValue;
                runner.Add("adapter blob valid " + codec, delegate {
                    string xml = XmlFor(codec), saved = null;
                    RimWorldAdapterContracts.ValidateBlobForSave(xml, delegate(string x) { RimWorldAdapterContracts.ValidateCodec(x, codec); }, delegate(string x) { saved = x; });
                    RimWorldAdapterContracts.ValidateBlobAfterLoad(saved, delegate(string x) { RimWorldAdapterContracts.ValidateCodec(x, codec); });
                    PureAssert.AreEqual(xml, saved);
                });
                runner.Add("adapter blob corrupted " + codec, delegate {
                    bool wrote = false;
                    PureAssert.Throws<Exception>(delegate { RimWorldAdapterContracts.ValidateBlobForSave(XmlFor(codec) + "<bad>", delegate(string x) { RimWorldAdapterContracts.ValidateCodec(x, codec); }, delegate(string x) { wrote = true; }); });
                    PureAssert.IsFalse(wrote);
                });
            }
        }
    }
}
