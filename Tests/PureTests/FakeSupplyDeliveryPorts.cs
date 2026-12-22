using System;
using System.Collections.Generic;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public sealed class FakeSupplyDeliveryClock : ISupplyDeliveryClock
    {
        public int Tick;
        public Action OnRead;
        public int CurrentTick { get { if (OnRead != null) OnRead(); return Tick; } set { Tick = value; } }
    }
    public sealed class FakeSupplyDeliveryLedgerPort : ISupplyDeliveryLedgerPort
    {
        private readonly Dictionary<string, SupplyDeliverySourceManifest> armed = new Dictionary<string, SupplyDeliverySourceManifest>();
        private readonly Dictionary<string, SupplyDeliveryProofRecord> proofs = new Dictionary<string, SupplyDeliveryProofRecord>();
        public string ScopeId { get; set; }
        public long NextSequence { get; set; }
        public Exception WriteAccessError;
        public readonly HashSet<string> PendingCities = new HashSet<string>();
        public Action OnIsArmedTransferCurrent, OnHasPendingCityReference;
        public Func<string, bool> FailOnAllocatePrepare, FailOnCommitProof;
        public Func<string, IList<SupplyDeliveryProofRecord>> OverrideListProofs;
        public FakeSupplyDeliveryLedgerPort(string scopeId) { ScopeId = scopeId; NextSequence = 1; }
        public void RegisterArmedTransfer(SupplyDeliverySourceManifest manifest) { armed[manifest.TransferId] = manifest; }
        public void RegisterProof(SupplyDeliveryProofRecord proof) { proofs[proof.OperationId] = proof; }
        public void AssertWriteAccess(string actor) { if (WriteAccessError != null) throw WriteAccessError; }
        public bool HasPendingCityReference(string cityId) { if (OnHasPendingCityReference != null) OnHasPendingCityReference(); return PendingCities.Contains(cityId); }
        public bool IsArmedTransferCurrent(string actor, string transferId, out SupplyDeliverySourceManifest manifest, out string problem)
        {
            if (OnIsArmedTransferCurrent != null) OnIsArmedTransferCurrent();
            bool found = armed.TryGetValue(transferId, out manifest) && manifest.Actor == actor;
            problem = found ? null : "not armed"; return found;
        }
        public SupplyDeliveryProofRecord FindProof(string actor, string cause)
        { foreach (var p in proofs.Values) if (p.Actor == actor && p.Cause == cause) return p; return null; }
        public IList<SupplyDeliveryProofRecord> ListProofsByPrefix(string prefix)
        {
            if (OverrideListProofs != null) return OverrideListProofs(prefix);
            var list = new List<SupplyDeliveryProofRecord>();
            foreach (var p in proofs.Values) if (p.Cause != null && p.Cause.StartsWith(prefix, StringComparison.Ordinal)) list.Add(p);
            return list;
        }
        public SupplyDeliveryProofRecord AllocateAndPrepareProof(string actor, string cause, string identityKey, string custodyId)
        {
            if (FailOnAllocatePrepare != null && FailOnAllocatePrepare(cause)) throw new InvalidOperationException("Injected allocation failure: " + cause);
            long id = NextSequence++;
            var p = new SupplyDeliveryProofRecord("op-" + id, "lease-" + id, actor, "lease", cause, custodyId, identityKey, SupplyDeliveryProofStage.Prepared, "Allocated", 0, 0, "Abstract", false, ScopeId);
            RegisterProof(p); return p;
        }
        public SupplyDeliveryProofRecord CommitProof(string actor, string operationId)
        {
            SupplyDeliveryProofRecord p = proofs[operationId];
            if (p.Actor != actor) throw new InvalidOperationException("Actor mismatch");
            if (FailOnCommitProof != null && FailOnCommitProof(p.Cause)) throw new InvalidOperationException("Injected commit failure: " + p.Cause);
            ForceProofStage(operationId, SupplyDeliveryProofStage.Committed); return proofs[operationId];
        }
        public void TamperProof(string operationId, Func<SupplyDeliveryProofRecord, SupplyDeliveryProofRecord> change) { proofs[operationId] = change(proofs[operationId]); }
        public void ForceProofStage(string operationId, SupplyDeliveryProofStage stage)
        {
            var p = proofs[operationId]; bool committed = stage == SupplyDeliveryProofStage.Committed;
            proofs[operationId] = new SupplyDeliveryProofRecord(p.OperationId, p.LeaseId, p.Actor, p.Kind, p.Cause, p.CustodyId, p.IdentityKey, stage, committed ? "Active" : "Allocated", committed ? 1 : 0, p.Quantity, p.Authority, p.HasBinding, p.ScopeId);
        }
    }
    public sealed class FakeSupplyNativePort : ISupplyNativePort
    {
        public SupplyDeliveryNativeObservation BeforeObservation, AfterMoveObservation, AfterFaultObservation;
        public Exception MoveException, FaultObserveException;
        public int MoveCallCount, InspectCallCount;
        public SupplyDeliveryNativeObservation InspectBeforeMove(SupplyDeliverySourceManifest manifest) { InspectCallCount++; return BeforeObservation; }
        public SupplyDeliveryNativeObservation MoveWholeStackWithoutMerge(SupplyDeliverySourceManifest manifest) { MoveCallCount++; if (MoveException != null) throw MoveException; return AfterMoveObservation; }
        public SupplyDeliveryNativeObservation ObserveAfterFault(SupplyDeliverySourceManifest manifest) { InspectCallCount++; if (FaultObserveException != null) throw FaultObserveException; return AfterFaultObservation; }
    }
    public static class SupplyDeliveryTestFactory
    {
        public static SupplyDeliverySourceManifest Manifest(string scopeId = "scope", string actor = "actor", string transferId = "transfer")
        { return new SupplyDeliverySourceManifest(scopeId, actor, transferId, new string('a', 64), "intent", new string('b', 64), "arm", "entity", "recipient", "city", "store", "caravan", "source", null, "person", "food", "Meal", null, 1, 5, 100, 0.9f, 1.6f); }
        public static SupplyDeliveryNativeObservation Observation(SupplyDeliverySourceManifest manifest, bool moved = false)
        { return new SupplyDeliveryNativeObservation(true, true, !moved, moved, 1, manifest.FoodNativeId, manifest.DefName, manifest.StuffDef, manifest.WholeCount, manifest.HitPoints, manifest.Tile, true, true, false); }
    }
}
