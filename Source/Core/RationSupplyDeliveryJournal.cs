using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Inheritance.Core
{
    public sealed class RationSupplyDeliveryRecord
    {
        internal string Id, Actor, ScopeId, ApplyCause, PrepareOperationId, PrepareDigest;
        internal string CompleteCause, CompleteOperationId, CompleteReceiptId, CompleteDigest, FailureReason;
        internal int PreparedTick = -1, AppliedTick = -1, CommittedTick = -1;
        internal SupplyDeliverySourceManifest Manifest;
        internal RationSupplyDeliveryPhase Phase;
        internal RationSupplyDeliveryRecord() { }
        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Number(float n) { return n.ToString("R", CultureInfo.InvariantCulture); }
        private static string Hash(params string[] values)
        {
            var b = new StringBuilder();
            foreach (string s in values)
            {
                if (s == null) b.Append("-1:");
                else { b.Append(s.Length.ToString(CultureInfo.InvariantCulture)); b.Append(':'); b.Append(s); }
            }
            using (var sha = SHA256.Create())
            {
                // Preserve every UTF-16 code unit, including unpaired surrogates.
                string input = b.ToString();
                byte[] encoded = new byte[input.Length * 2];
                for (int i = 0; i < input.Length; i++)
                {
                    encoded[i * 2] = (byte)input[i];
                    encoded[i * 2 + 1] = (byte)(input[i] >> 8);
                }
                byte[] bytes = sha.ComputeHash(encoded);
                var result = new StringBuilder(64);
                foreach (byte value in bytes) result.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        internal string ComputePrepareDigest()
        {
            var m = Manifest;
            return Hash("ration-supply-delivery-prepare-v1", ScopeId, Actor, ApplyCause,
                m.ScopeId, m.Actor, m.TransferId, m.TransferDigest, m.IntentId, m.IntentDigest, m.ArmOperationId,
                m.EntityId, m.NativeId, m.CityId, m.StoreTransferId, m.CaravanId, m.SourceNativeId,
                m.SourceEntityId, m.SourceKind, m.FoodNativeId, m.DefName, m.StuffDef, Number(m.Tile),
                Number(m.WholeCount), Number(m.HitPoints), Number(m.UnitNutrition), Number(m.DailyDemand), Number(PreparedTick));
        }
        internal string ComputeCompleteDigest()
        {
            return Hash("ration-supply-delivery-complete-v1", ScopeId, Actor, CompleteCause, Id, PrepareDigest,
                Manifest.TransferId, Manifest.IntentId, Number(AppliedTick));
        }
    }

    public sealed class RationSupplyDeliverySnapshot
    {
        public readonly string Id, Actor, ScopeId, ApplyCause, PrepareOperationId, PrepareDigest;
        public readonly string CompleteCause, CompleteOperationId, CompleteReceiptId, CompleteDigest, FailureReason;
        public readonly int PreparedTick, AppliedTick, CommittedTick;
        public readonly SupplyDeliverySourceManifest Manifest;
        public readonly RationSupplyDeliveryPhase Phase;
        public readonly SupplyDeliveryProofStage PrepareProofStage;
        public readonly SupplyDeliveryProofStage? CompleteProofStage;
        internal RationSupplyDeliverySnapshot(RationSupplyDeliveryRecord r, SupplyDeliveryProofRecord p, SupplyDeliveryProofRecord c)
        {
            Id=r.Id; Actor=r.Actor; ScopeId=r.ScopeId; ApplyCause=r.ApplyCause; PrepareOperationId=r.PrepareOperationId; PrepareDigest=r.PrepareDigest;
            CompleteCause=r.CompleteCause; CompleteOperationId=r.CompleteOperationId; CompleteReceiptId=r.CompleteReceiptId; CompleteDigest=r.CompleteDigest;
            PreparedTick=r.PreparedTick; AppliedTick=r.AppliedTick; CommittedTick=r.CommittedTick; FailureReason=r.FailureReason; Manifest=r.Manifest; Phase=r.Phase;
            PrepareProofStage=p.Stage; CompleteProofStage=c == null ? (SupplyDeliveryProofStage?)null : c.Stage;
        }
    }

    public sealed class RationSupplyDeliveryJournal
    {
        public const string PreparePrefix = "supply-delivery-prepare/";
        public const string CompletePrefix = "supply-delivery-complete/";
        private readonly string scopeId;
        private readonly List<RationSupplyDeliveryRecord> records;
        private bool writing, faulted;
        private string faultReason;
        public RationSupplyDeliveryJournal(string scopeId) : this(scopeId, new RationSupplyDeliveryRecord[0]) { }
        internal RationSupplyDeliveryJournal(string scopeId, IEnumerable<RationSupplyDeliveryRecord> records)
        {
            if (!IsValidToken(scopeId, 256)) throw new ArgumentException("Invalid scope", "scopeId");
            if (records == null) throw new ArgumentNullException("records");
            this.scopeId=scopeId; this.records=new List<RationSupplyDeliveryRecord>(records);
        }
        public string ScopeId { get { return scopeId; } }
        public bool IsFaulted { get { return faulted; } }
        public string FaultReason { get { return faultReason; } }
        public int RecordCount { get { return records.Count; } }
        internal IList<RationSupplyDeliveryRecord> InternalRecords { get { return records.AsReadOnly(); } }
        internal static bool IsValidToken(string value, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > maxLen || value != value.Trim()) return false;
            foreach (char c in value) if (char.IsControl(c)) return false;
            return true;
        }
        internal static bool IsValidHex64(string value)
        {
            if (value == null || value.Length != 64) return false;
            foreach (char c in value) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            return true;
        }
        internal static bool IsPositiveFinite(float value) { return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value); }
        internal static bool ValidateManifest(SupplyDeliverySourceManifest m, string expectedScope)
        {
            return m != null && m.ScopeId == expectedScope && IsValidToken(m.ScopeId,256) && IsValidToken(m.Actor,128) &&
                IsValidToken(m.TransferId,256) && IsValidHex64(m.TransferDigest) && IsValidToken(m.IntentId,256) && IsValidHex64(m.IntentDigest) &&
                IsValidToken(m.ArmOperationId,256) && IsValidToken(m.EntityId,256) && IsValidToken(m.NativeId,256) && IsValidToken(m.CityId,256) &&
                IsValidToken(m.StoreTransferId,256) && IsValidToken(m.CaravanId,256) && IsValidToken(m.SourceNativeId,256) &&
                (m.SourceEntityId == null || IsValidToken(m.SourceEntityId,256)) && (m.SourceKind == "person" || m.SourceKind == "animal") &&
                IsValidToken(m.FoodNativeId,256) && IsValidToken(m.DefName,256) && (m.StuffDef == null || IsValidToken(m.StuffDef,256)) &&
                m.SourceNativeId != m.NativeId && m.FoodNativeId != m.SourceNativeId && m.FoodNativeId != m.NativeId &&
                m.Tile >= 0 && m.WholeCount > 0 && m.HitPoints > 0 && IsPositiveFinite(m.UnitNutrition) && IsPositiveFinite(m.DailyDemand);
        }
        private static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
        private void Fault(Exception ex) { faulted=true; faultReason=ex.Message; }
        private void Gate(ISupplyDeliveryLedgerPort ledger, ISupplyDeliveryClock clock, string actor)
        {
            if (faulted) throw new InvalidOperationException("Delivery journal is faulted: " + faultReason);
            if (writing) throw new InvalidOperationException("Reentrant delivery write");
            if (ledger == null) throw new ArgumentNullException("ledger");
            if (clock == null) throw new ArgumentNullException("clock");
            ledger.AssertWriteAccess(actor);
            Require(ledger.ScopeId == scopeId, "Delivery ledger scope mismatch");
        }
        private RationSupplyDeliveryRecord Find(string actor, string id)
        {
            foreach (var r in records) if (r != null && r.Id == id && r.Actor == actor) return r;
            throw new InvalidOperationException("Delivery not found for actor");
        }
        private bool CauseUsed(string actor, string cause)
        {
            foreach (var r in records) if (r.Actor == actor && (r.ApplyCause == cause || r.CompleteCause == cause)) return true;
            return false;
        }
        private RationSupplyDeliverySnapshot Snapshot(ISupplyDeliveryLedgerPort ledger, RationSupplyDeliveryRecord r)
        {
            var p=ledger.FindProof(r.Actor,PreparePrefix+r.ApplyCause);
            Require(p != null, "Missing prepare proof");
            var c=r.CompleteCause == null ? null : ledger.FindProof(r.Actor,CompletePrefix+r.CompleteCause);
            Require(r.CompleteCause == null || c != null, "Missing complete proof");
            return new RationSupplyDeliverySnapshot(r,p,c);
        }
        public ReadOnlyCollection<RationSupplyDeliverySnapshot> ReadSnapshots(ISupplyDeliveryLedgerPort ledger)
        {
            if (ledger == null) throw new ArgumentNullException("ledger");
            Require(ledger.ScopeId == scopeId, "Delivery ledger scope mismatch");
            var list=new List<RationSupplyDeliverySnapshot>();
            foreach (var r in records) list.Add(Snapshot(ledger,r));
            return list.AsReadOnly();
        }
        public RationSupplyDeliverySnapshot Prepare(ISupplyDeliveryLedgerPort ledger, ISupplyDeliveryClock clock, string actor, string applyCause, string transferId)
        {
            Gate(ledger,clock,actor);
            Require(IsValidToken(actor,128) && IsValidToken(applyCause,128) && IsValidToken(transferId,256), "Invalid prepare input");
            foreach (var old in records) if (old.Actor == actor && old.ApplyCause == applyCause)
            { Require(old.Manifest.TransferId == transferId,"Prepare cause reused"); return Snapshot(ledger,old); }
            Require(!CauseUsed(actor,applyCause) && ledger.FindProof(actor,PreparePrefix+applyCause) == null,"Prepare cause already used");
            long seqBefore=ledger.NextSequence; int tickBefore=clock.CurrentTick;
            Require(tickBefore >= 0,"Invalid clock");
            SupplyDeliverySourceManifest m; string problem;
            Require(ledger.IsArmedTransferCurrent(actor,transferId,out m,out problem),"Transfer not current: " + problem);
            Require(ValidateManifest(m,scopeId) && m.Actor == actor && m.TransferId == transferId,"Invalid transfer manifest");
            Require(!ledger.HasPendingCityReference(m.CityId),"City has pending reference");
            Require(!HasActiveForTransfer(m.TransferId) && !HasActiveForIntent(m.IntentId) && !HasActiveForCity(m.CityId) &&
                !HasActiveForEntity(m.EntityId) && (m.SourceEntityId == null || !HasActiveForEntity(m.SourceEntityId)) &&
                !HasActiveForNative(m.NativeId) && !HasActiveForNative(m.SourceNativeId) && !HasActiveForNative(m.FoodNativeId),"Active delivery conflict");
            Require(ledger.NextSequence == seqBefore && clock.CurrentTick == tickBefore,"Delivery inputs changed before allocation");
            writing=true;
            try
            {
                var r=new RationSupplyDeliveryRecord { Actor=actor, ScopeId=scopeId, ApplyCause=applyCause, Manifest=m, PreparedTick=tickBefore, Phase=RationSupplyDeliveryPhase.Prepared };
                r.PrepareDigest=r.ComputePrepareDigest();
                var p=ledger.AllocateAndPrepareProof(actor,PreparePrefix+applyCause,r.PrepareDigest,m.CityId);
                Require(p != null && IsValidToken(p.OperationId,256) && IsValidToken(p.LeaseId,256),"Invalid allocated prepare proof");
                r.Id=p.LeaseId; r.PrepareOperationId=p.OperationId; records.Add(r);
                ledger.CommitProof(actor,p.OperationId);
                return Snapshot(ledger,r);
            }
            catch (Exception ex) { Fault(ex); throw; }
            finally { writing=false; }
        }
        private static bool Attributes(SupplyDeliveryNativeObservation o, SupplyDeliverySourceManifest m)
        { return o != null && o.ActualFoodNativeId == m.FoodNativeId && o.ActualDefName == m.DefName && o.ActualStuffDef == m.StuffDef && o.ActualWholeCount == m.WholeCount && o.ActualHitPoints == m.HitPoints; }
        private static bool Moved(SupplyDeliveryNativeObservation o, SupplyDeliverySourceManifest m)
        { return Attributes(o,m) && o.FoodAtRecipient && !o.FoodAtSource && o.FoodUniqueOwnerCount == 1 && !o.StackedWithExisting; }
        private static bool NotMoved(SupplyDeliveryNativeObservation o, SupplyDeliverySourceManifest m)
        { return Attributes(o,m) && !o.FoodAtRecipient && o.FoodAtSource && o.FoodUniqueOwnerCount == 1; }
        public RationSupplyDeliverySnapshot ApplyNativeMove(ISupplyDeliveryLedgerPort ledger, ISupplyNativePort nativePort, ISupplyDeliveryClock clock, string actor, string deliveryId)
        {
            Gate(ledger,clock,actor);
            if (nativePort == null) throw new ArgumentNullException("nativePort");
            var r=Find(actor,deliveryId);
            if (r.Phase == RationSupplyDeliveryPhase.Committed || r.Phase == RationSupplyDeliveryPhase.Applied) return Snapshot(ledger,r);
            Require(r.Phase == RationSupplyDeliveryPhase.Prepared,"Delivery cannot move");
            var p=ledger.FindProof(actor,PreparePrefix+r.ApplyCause);
            Require(p != null && p.Stage == SupplyDeliveryProofStage.Committed,"Resume prepare proof first");
            int moveTick=clock.CurrentTick; Require(moveTick >= r.PreparedTick,"Invalid move clock");
            var o=nativePort.InspectBeforeMove(r.Manifest);
            Require(NotMoved(o,r.Manifest) && o.SourceExists && o.RecipientExists && o.CaravanStopped && o.RecipientEligible && !o.StackedWithExisting && o.ActualTile == r.Manifest.Tile,"Native move precondition failed");
            writing=true;
            try
            {
                SupplyDeliveryNativeObservation result;
                try { result=nativePort.MoveWholeStackWithoutMerge(r.Manifest); }
                catch (Exception ex)
                {
                    try
                    {
                        var after=nativePort.ObserveAfterFault(r.Manifest);
                        if (Moved(after,r.Manifest)) { r.Phase=RationSupplyDeliveryPhase.Applied; r.AppliedTick=moveTick; }
                        else if (!NotMoved(after,r.Manifest)) { r.Phase=RationSupplyDeliveryPhase.Unresolved; r.FailureReason="FaultedMoveAmbiguous:"+ex.Message; }
                    }
                    catch (Exception) { r.Phase=RationSupplyDeliveryPhase.Unresolved; r.FailureReason="FaultedMoveAmbiguous:"+ex.Message; }
                    throw;
                }
                if (!Moved(result,r.Manifest))
                { r.Phase=RationSupplyDeliveryPhase.Unresolved; r.FailureReason="Move result ambiguous"; throw new InvalidOperationException(r.FailureReason); }
                r.Phase=RationSupplyDeliveryPhase.Applied; r.AppliedTick=moveTick;
                return Snapshot(ledger,r);
            }
            catch (Exception ex) { Fault(ex); throw; }
            finally { writing=false; }
        }
        public RationSupplyDeliverySnapshot CommitDelivery(ISupplyDeliveryLedgerPort ledger, ISupplyDeliveryClock clock, string actor, string completeCause, string deliveryId)
        {
            Gate(ledger,clock,actor); Require(IsValidToken(completeCause,128),"Invalid complete cause");
            var r=Find(actor,deliveryId);
            if (r.CompleteCause != null) { Require(r.CompleteCause == completeCause,"Complete cause differs"); return Snapshot(ledger,r); }
            Require(r.Phase == RationSupplyDeliveryPhase.Applied,"Delivery is not applied");
            Require(!CauseUsed(actor,completeCause) && ledger.FindProof(actor,CompletePrefix+completeCause) == null,"Complete cause already used");
            int tick=clock.CurrentTick; Require(tick >= r.AppliedTick,"Invalid commit clock");
            writing=true;
            try
            {
                r.CompleteCause=completeCause; r.CompleteDigest=r.ComputeCompleteDigest();
                var p=ledger.AllocateAndPrepareProof(actor,CompletePrefix+completeCause,r.CompleteDigest,null);
                Require(p != null && IsValidToken(p.OperationId,256) && IsValidToken(p.LeaseId,256),"Invalid allocated complete proof");
                r.CompleteOperationId=p.OperationId; r.CompleteReceiptId=p.LeaseId;
                ledger.CommitProof(actor,p.OperationId); r.Phase=RationSupplyDeliveryPhase.Committed; r.CommittedTick=tick;
                return Snapshot(ledger,r);
            }
            catch (Exception ex) { Fault(ex); throw; }
            finally { writing=false; }
        }
        public RationSupplyDeliverySnapshot ResumePending(ISupplyDeliveryLedgerPort ledger, ISupplyDeliveryClock clock, string actor, string deliveryId)
        {
            Gate(ledger,clock,actor); var r=Find(actor,deliveryId);
            var p=ledger.FindProof(actor,PreparePrefix+r.ApplyCause);
            var c=r.CompleteCause == null ? null : ledger.FindProof(actor,CompletePrefix+r.CompleteCause);
            Require(p != null && (r.CompleteCause == null || c != null),"Missing delivery proof");
            CheckProof(p,r,false); if (c != null) CheckProof(c,r,true);
            Require(p.Stage != SupplyDeliveryProofStage.NeedsReconciliation && (c == null || c.Stage != SupplyDeliveryProofStage.NeedsReconciliation),"Proof needs reconciliation");
            int tick=r.CommittedTick;
            if (c != null && tick < 0) { tick=clock.CurrentTick; Require(tick >= r.AppliedTick,"Invalid resume clock"); }
            writing=true;
            try
            {
                if (p.Stage == SupplyDeliveryProofStage.Prepared || p.Stage == SupplyDeliveryProofStage.Applying) ledger.CommitProof(actor,r.PrepareOperationId);
                if (c != null && (c.Stage == SupplyDeliveryProofStage.Prepared || c.Stage == SupplyDeliveryProofStage.Applying)) ledger.CommitProof(actor,r.CompleteOperationId);
                if (c != null)
                {
                    c=ledger.FindProof(actor,CompletePrefix+r.CompleteCause);
                    Require(c != null && c.Stage == SupplyDeliveryProofStage.Committed,"Complete proof did not commit");
                    r.Phase=RationSupplyDeliveryPhase.Committed; if (r.CommittedTick < 0) r.CommittedTick=tick;
                }
                return Snapshot(ledger,r);
            }
            catch (Exception ex) { Fault(ex); throw; }
            finally { writing=false; }
        }
        private bool Active(string key, string except, Func<SupplyDeliverySourceManifest,string,bool> match)
        {
            if (key == null) return false;
            foreach (var r in records)
            {
                Require(r != null && r.Manifest != null && Enum.IsDefined(typeof(RationSupplyDeliveryPhase),r.Phase),"Invalid delivery record");
                if (r.Phase != RationSupplyDeliveryPhase.Committed && r.Id != except && match(r.Manifest,key)) return true;
            }
            return false;
        }
        public bool BlocksDisarm(string transferId) { return HasActiveForTransfer(transferId); }
        public bool HasActiveForTransfer(string key,string exceptDeliveryId=null) { return Active(key,exceptDeliveryId,(m,k) => m.TransferId == k); }
        public bool HasActiveForIntent(string key,string exceptDeliveryId=null) { return Active(key,exceptDeliveryId,(m,k) => m.IntentId == k); }
        public bool HasActiveForCity(string key,string exceptDeliveryId=null) { return Active(key,exceptDeliveryId,(m,k) => m.CityId == k); }
        public bool HasActiveForEntity(string key,string exceptDeliveryId=null) { return Active(key,exceptDeliveryId,(m,k) => m.EntityId == k || m.SourceEntityId == k); }
        public bool HasActiveForNative(string key,string exceptDeliveryId=null) { return Active(key,exceptDeliveryId,(m,k) => m.NativeId == k || m.SourceNativeId == k || m.FoodNativeId == k); }
        public bool HasActiveForFood(string key,string exceptDeliveryId=null) { return Active(key,exceptDeliveryId,(m,k) => m.FoodNativeId == k); }
        private void CheckProof(SupplyDeliveryProofRecord p, RationSupplyDeliveryRecord r, bool complete)
        {
            Require(p != null,"Missing proof");
            bool committed=p.Stage == SupplyDeliveryProofStage.Committed;
            bool pending=p.Stage == SupplyDeliveryProofStage.Prepared || p.Stage == SupplyDeliveryProofStage.Applying || p.Stage == SupplyDeliveryProofStage.NeedsReconciliation;
            Require((committed || pending) && p.OperationId == (complete ? r.CompleteOperationId : r.PrepareOperationId) &&
                p.LeaseId == (complete ? r.CompleteReceiptId : r.Id) && p.Actor == r.Actor && p.Kind == "lease" &&
                p.Cause == (complete ? CompletePrefix+r.CompleteCause : PreparePrefix+r.ApplyCause) &&
                p.CustodyId == (complete ? null : r.Manifest.CityId) && p.IdentityKey == (complete ? r.CompleteDigest : r.PrepareDigest) &&
                p.EntityStatus == (committed ? "Active" : "Allocated") && p.Revision == (committed ? 1 : 0) &&
                p.Quantity == 0 && p.Authority == "Abstract" && !p.HasBinding && p.ScopeId == scopeId,"Delivery proof mismatch");
            if (!complete && r.Phase != RationSupplyDeliveryPhase.Prepared) Require(committed,"Prepare proof is not committed");
            if (complete && r.Phase == RationSupplyDeliveryPhase.Committed) Require(committed,"Complete proof is not committed");
        }
        private static bool ProofEqual(SupplyDeliveryProofRecord a, SupplyDeliveryProofRecord b)
        {
            return a != null && b != null && a.OperationId == b.OperationId && a.LeaseId == b.LeaseId && a.Actor == b.Actor &&
                a.Kind == b.Kind && a.Cause == b.Cause && a.CustodyId == b.CustodyId && a.IdentityKey == b.IdentityKey &&
                a.Stage == b.Stage && a.EntityStatus == b.EntityStatus && a.Revision == b.Revision && a.Quantity == b.Quantity &&
                a.Authority == b.Authority && a.HasBinding == b.HasBinding && a.ScopeId == b.ScopeId;
        }
        private void CheckList(ISupplyDeliveryLedgerPort ledger, string prefix, Dictionary<string,SupplyDeliveryProofRecord> expected)
        {
            var list=ledger.ListProofsByPrefix(prefix);
            Require(list != null && list.Count == expected.Count,"Proof list count mismatch");
            var seen=new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in list)
            {
                Require(p != null && p.OperationId != null && seen.Add(p.OperationId),"Duplicate or null listed proof");
                SupplyDeliveryProofRecord direct;
                Require(expected.TryGetValue(p.OperationId,out direct) && ProofEqual(p,direct),"Listed proof does not match direct proof");
            }
            Require(seen.Count == expected.Count,"Proof list is not a bijection");
        }
        public void Validate(ISupplyDeliveryLedgerPort ledger)
        {
            if (ledger == null) throw new ArgumentNullException("ledger");
            Require(ledger.ScopeId == scopeId,"Delivery ledger scope mismatch");
            var ids=new HashSet<string>(StringComparer.Ordinal);
            var ops=new HashSet<string>(StringComparer.Ordinal);
            var causes=new HashSet<string>(StringComparer.Ordinal);
            var prepare=new Dictionary<string,SupplyDeliveryProofRecord>(StringComparer.Ordinal);
            var complete=new Dictionary<string,SupplyDeliveryProofRecord>(StringComparer.Ordinal);
            var transfers=new HashSet<string>(StringComparer.Ordinal);
            var intents=new HashSet<string>(StringComparer.Ordinal);
            var cities=new HashSet<string>(StringComparer.Ordinal);
            var entities=new HashSet<string>(StringComparer.Ordinal);
            var natives=new HashSet<string>(StringComparer.Ordinal);
            foreach (var r in records)
            {
                Require(r != null && r.ScopeId == scopeId && IsValidToken(r.Actor,128) && IsValidToken(r.ApplyCause,128) &&
                    IsValidToken(r.Id,256) && IsValidToken(r.PrepareOperationId,256) && ValidateManifest(r.Manifest,scopeId) && r.Manifest.Actor == r.Actor &&
                    IsValidHex64(r.PrepareDigest) && r.PrepareDigest == r.ComputePrepareDigest() &&
                    Enum.IsDefined(typeof(RationSupplyDeliveryPhase),r.Phase) && r.PreparedTick >= 0,"Invalid delivery record");
                Require(ids.Add(r.Id) && ops.Add(r.PrepareOperationId) && causes.Add(r.Actor.Length.ToString(CultureInfo.InvariantCulture)+":"+r.Actor+r.ApplyCause),"Duplicate delivery identity or cause");
                if (r.Phase == RationSupplyDeliveryPhase.Applied || r.Phase == RationSupplyDeliveryPhase.Committed)
                    Require(r.AppliedTick >= r.PreparedTick,"Invalid applied tick");
                else Require(r.AppliedTick == -1,"Unexpected applied tick");
                if (r.Phase == RationSupplyDeliveryPhase.Committed) Require(r.CommittedTick >= r.AppliedTick && r.CompleteCause != null,"Invalid committed tick");
                else Require(r.CommittedTick == -1,"Unexpected committed tick");
                if (r.Phase == RationSupplyDeliveryPhase.Unresolved) Require(!string.IsNullOrWhiteSpace(r.FailureReason),"Missing unresolved reason");
                else Require(r.FailureReason == null,"Unexpected failure reason");
                var p=ledger.FindProof(r.Actor,PreparePrefix+r.ApplyCause); CheckProof(p,r,false); prepare.Add(p.OperationId,p);
                if (r.CompleteCause == null)
                    Require(r.CompleteOperationId == null && r.CompleteReceiptId == null && r.CompleteDigest == null,"Incomplete completion fields");
                else
                {
                    Require((r.Phase == RationSupplyDeliveryPhase.Applied || r.Phase == RationSupplyDeliveryPhase.Committed) &&
                        IsValidToken(r.CompleteCause,128) && IsValidToken(r.CompleteOperationId,256) && IsValidToken(r.CompleteReceiptId,256) &&
                        IsValidHex64(r.CompleteDigest) && r.CompleteDigest == r.ComputeCompleteDigest(),"Invalid complete fields");
                    Require(ids.Add(r.CompleteReceiptId) && ops.Add(r.CompleteOperationId) &&
                        causes.Add(r.Actor.Length.ToString(CultureInfo.InvariantCulture)+":"+r.Actor+r.CompleteCause),"Duplicate completion identity or cause");
                    var c=ledger.FindProof(r.Actor,CompletePrefix+r.CompleteCause); CheckProof(c,r,true); complete.Add(c.OperationId,c);
                }
                if (r.Phase != RationSupplyDeliveryPhase.Committed)
                {
                    var m=r.Manifest;
                    Require(transfers.Add(m.TransferId) && intents.Add(m.IntentId) && cities.Add(m.CityId) && entities.Add(m.EntityId),"Active delivery conflict");
                    if (m.SourceEntityId != null && m.SourceEntityId != m.EntityId) Require(entities.Add(m.SourceEntityId),"Active entity conflict");
                    Require(natives.Add(m.NativeId) && natives.Add(m.SourceNativeId) && natives.Add(m.FoodNativeId),"Active native conflict");
                }
            }
            CheckList(ledger,PreparePrefix,prepare); CheckList(ledger,CompletePrefix,complete);
        }
    }
}
