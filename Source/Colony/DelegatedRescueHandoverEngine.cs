using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Xml;

namespace Inheritance.Colony
{
    public sealed class RescueHandoverManifest
    {
        public readonly string HandoverId, CauseKey, ScopeId, SiteId, OriginalStoreReceiptId, OriginalCaravanId, LossProofId, RescueCaravanId, EntityId, NativeId, ManifestDigest;
        public readonly int TileId, RequestedTick;
        public readonly bool IsAnimal, IsCorpseTransfer;
        public readonly float MassKg;
        internal RescueHandoverManifest(string id, string cause, ImmutableCustodyReceipt r, string proof, string caravan, bool corpse, int tick)
        {
            RescueModelUtility.Token(id, "handoverId"); RescueModelUtility.Token(cause, "causeKey");
            RescueModelUtility.Token(proof, "lossProofId"); RescueModelUtility.Token(caravan, "rescueCaravanId");
            if (r == null || tick < 0) throw new ArgumentException("Invalid manifest values.");
            HandoverId=id; CauseKey=cause; ScopeId=r.ScopeId; SiteId=r.SiteId; TileId=r.TileId;
            OriginalStoreReceiptId=r.ReceiptId; OriginalCaravanId=r.OriginalCaravanId; LossProofId=proof;
            RescueCaravanId=caravan; EntityId=r.EntityId; NativeId=r.NativeId; IsAnimal=r.IsAnimal;
            IsCorpseTransfer=corpse; MassKg=r.MassKg; RequestedTick=tick; ManifestDigest=CalculateManifestDigest();
        }
        internal string CalculateManifestDigest()
        {
            return RescueModelUtility.Digest("InheritanceRescueManifestV1", HandoverId, CauseKey, ScopeId, SiteId,
                RescueModelUtility.Number(TileId), OriginalStoreReceiptId, OriginalCaravanId, LossProofId, RescueCaravanId,
                EntityId, NativeId, IsAnimal ? "1" : "0", IsCorpseTransfer ? "1" : "0", RescueModelUtility.Number(MassKg), RescueModelUtility.Number(RequestedTick));
        }
        internal bool ContentMatches(RescueHandoverManifest other) { return other != null && ManifestDigest == other.CalculateManifestDigest(); }
    }

    public sealed class RescueHandoverRecord
    {
        public readonly RescueHandoverManifest Manifest;
        public readonly RescueHandoverPhase Phase;
        public readonly int CreatedTick, AppliedTick, CommittedTick, UpdatedTick;
        public readonly string Actor, UnresolvedReason, CancellationReason, ChainHash;
        internal readonly string HistoricalDigest;
        internal RescueHandoverRecord(RescueHandoverManifest manifest, RescueHandoverPhase phase, int created, int applied,
            int committed, int updated, string actor, string unresolved, string cancellation, string historicalDigest)
        {
            Manifest=manifest; Phase=phase; CreatedTick=created; AppliedTick=applied; CommittedTick=committed; UpdatedTick=updated;
            Actor=actor; UnresolvedReason=unresolved ?? String.Empty; CancellationReason=cancellation ?? String.Empty;
            HistoricalDigest=historicalDigest; ChainHash=CalculateChainHash();
        }
        internal string CalculateChainHash()
        {
            return RescueModelUtility.Digest("InheritanceRescueRecordV1", HistoricalDigest, Manifest.ManifestDigest, Phase.ToString(),
                RescueModelUtility.Number(CreatedTick), RescueModelUtility.Number(AppliedTick), RescueModelUtility.Number(CommittedTick),
                RescueModelUtility.Number(UpdatedTick), Actor, UnresolvedReason, CancellationReason);
        }
    }

    public sealed class RescueHandoverHistoryEntry
    {
        public readonly int Sequence, Tick;
        public readonly string HandoverId, FromPhase, Actor, CauseKey, Note, PreviousEntryHash, EntryHash;
        public readonly RescueHandoverPhase ToPhase;
        internal RescueHandoverHistoryEntry(int sequence, string id, string from, RescueHandoverPhase to, int tick, string actor, string cause, string note, string previous)
        {
            Sequence=sequence; HandoverId=id; FromPhase=from; ToPhase=to; Tick=tick; Actor=actor;
            CauseKey=cause; Note=note; PreviousEntryHash=previous; EntryHash=CalculateEntryHash();
        }
        internal string CalculateEntryHash()
        {
            return RescueModelUtility.Digest("InheritanceRescueHistoryV1", RescueModelUtility.Number(Sequence), HandoverId, FromPhase,
                ToPhase.ToString(), RescueModelUtility.Number(Tick), Actor, CauseKey, Note, PreviousEntryHash);
        }
    }

    public sealed class DelegatedRescueHandoverEngine
    {
        public string ScopeId { get; private set; }
        public string SiteId { get; private set; }
        public int TileId { get; private set; }
        public bool IsFaulted { get; private set; }
        public string FaultReason { get; private set; }
        internal readonly Dictionary<string, ImmutableCustodyReceipt> receipts = new Dictionary<string, ImmutableCustodyReceipt>(StringComparer.Ordinal);
        internal readonly Dictionary<string, OriginalCaravanLossProof> proofs = new Dictionary<string, OriginalCaravanLossProof>(StringComparer.Ordinal);
        internal readonly Dictionary<string, RescueHandoverRecord> handovers = new Dictionary<string, RescueHandoverRecord>(StringComparer.Ordinal);
        internal readonly Dictionary<string, string> causes = new Dictionary<string, string>(StringComparer.Ordinal);
        internal readonly Dictionary<string, string> applyCauses = new Dictionary<string, string>(StringComparer.Ordinal);
        internal readonly Dictionary<string, string> commitCauses = new Dictionary<string, string>(StringComparer.Ordinal);
        internal readonly List<RescueHandoverHistoryEntry> history = new List<RescueHandoverHistoryEntry>();
        public DelegatedRescueHandoverEngine(string scopeId, string siteId, int tileId)
        {
            RescueModelUtility.Token(scopeId,"scopeId"); RescueModelUtility.Token(siteId,"siteId");
            if (tileId<0) throw new ArgumentOutOfRangeException("tileId");
            ScopeId=scopeId; SiteId=siteId; TileId=tileId; FaultReason=String.Empty;
        }
        public int TotalHandoversCommitted { get { return handovers.Values.Count(delegate(RescueHandoverRecord r) { return r.Phase == RescueHandoverPhase.Committed; }); } }
        public int ActiveHandoverCount { get { return handovers.Values.Count(delegate(RescueHandoverRecord r) { return Active(r.Phase); }); } }
        public ReadOnlyCollection<ImmutableCustodyReceipt> Receipts { get { return new List<ImmutableCustodyReceipt>(receipts.Values.OrderBy(delegate(ImmutableCustodyReceipt r) { return r.ReceiptId; }, StringComparer.Ordinal)).AsReadOnly(); } }
        public ReadOnlyCollection<OriginalCaravanLossProof> LossProofs { get { return new List<OriginalCaravanLossProof>(proofs.Values.OrderBy(delegate(OriginalCaravanLossProof p) { return p.ProofId; }, StringComparer.Ordinal)).AsReadOnly(); } }
        public ReadOnlyCollection<RescueHandoverRecord> Handovers { get { return new List<RescueHandoverRecord>(handovers.Values.OrderBy(delegate(RescueHandoverRecord r) { return r.Manifest.HandoverId; }, StringComparer.Ordinal)).AsReadOnly(); } }
        public ReadOnlyCollection<RescueHandoverHistoryEntry> History { get { return new List<RescueHandoverHistoryEntry>(history).AsReadOnly(); } }
        public ReadOnlyDictionary<string,string> UsedCauses { get { return new ReadOnlyDictionary<string,string>(new Dictionary<string,string>(causes, StringComparer.Ordinal)); } }
        internal static bool Active(RescueHandoverPhase p) { return p==RescueHandoverPhase.Prepared || p==RescueHandoverPhase.Applied || p==RescueHandoverPhase.Unresolved; }
        private void Healthy() { if (IsFaulted) throw new InvalidOperationException("Engine faulted: " + FaultReason); }
        private static void TickActor(int tick, string actor) { if (tick<0) throw new ArgumentOutOfRangeException("tick"); RescueModelUtility.Token(actor,"actor"); }
        private void NewCause(string cause) { RescueModelUtility.Token(cause,"causeKey"); if (causes.ContainsKey(cause)) throw new InvalidOperationException("Cause key already used."); }
        public ImmutableCustodyReceipt GetReceipt(string id) { return receipts[id]; }
        public OriginalCaravanLossProof GetLossProof(string id) { return proofs[id]; }
        public RescueHandoverRecord GetHandover(string id) { return handovers[id]; }
        private static ImmutableCustodyReceipt Status(ImmutableCustodyReceipt r, RescueCustodyStatus status)
        {
            return new ImmutableCustodyReceipt(r.ReceiptId,r.ScopeId,r.SiteId,r.TileId,r.OriginalCaravanId,r.EntityId,r.NativeId,r.DisplayName,r.IsAnimal,r.MassKg,r.RegisteredTick,status);
        }
        public ImmutableCustodyReceipt RegisterOriginalCustody(string receiptId,string originalCaravanId,string entityId,string nativeId,string displayName,bool isAnimal,float massKg,int registeredTick,bool initiallyDeceased=false)
        {
            Healthy();
            ImmutableCustodyReceipt r=new ImmutableCustodyReceipt(receiptId,ScopeId,SiteId,TileId,originalCaravanId,entityId,nativeId,displayName,isAnimal,massKg,registeredTick,initiallyDeceased ? RescueCustodyStatus.DeceasedCorpse : RescueCustodyStatus.ActiveAlive);
            if (receipts.ContainsKey(receiptId) || receipts.Values.Any(delegate(ImmutableCustodyReceipt x) { return (x.Status==RescueCustodyStatus.ActiveAlive || x.Status==RescueCustodyStatus.DeceasedCorpse) && (x.EntityId==entityId || x.NativeId==nativeId); })) throw new InvalidOperationException("Duplicate active custody.");
            receipts.Add(receiptId,r); return r;
        }
        public ImmutableCustodyReceipt MarkCustodyDeceased(string receiptId,int tick,string causeKey)
        {
            Healthy(); if (tick<0) throw new ArgumentOutOfRangeException("tick"); RescueModelUtility.Token(causeKey,"causeKey");
            ImmutableCustodyReceipt r=GetReceipt(receiptId); string marker="deceased:"+receiptId;
            string existing;
            if (causes.TryGetValue(causeKey,out existing)) { if (existing==marker && r.Status==RescueCustodyStatus.DeceasedCorpse) return r; throw new InvalidOperationException("Cause key already used."); }
            if (r.Status!=RescueCustodyStatus.ActiveAlive || tick<r.RegisteredTick || handovers.Values.Any(delegate(RescueHandoverRecord x) { return Active(x.Phase) && x.Manifest.OriginalStoreReceiptId==receiptId; })) throw new InvalidOperationException("Custody cannot be marked deceased.");
            r=Status(r,RescueCustodyStatus.DeceasedCorpse); receipts[receiptId]=r; causes.Add(causeKey,marker); return r;
        }
        public OriginalCaravanLossProof RecordOriginalCaravanLoss(string proofId,string originalCaravanId,int recordedTick,string reason)
        {
            Healthy(); OriginalCaravanLossProof p=new OriginalCaravanLossProof(proofId,originalCaravanId,SiteId,TileId,recordedTick,reason,true); OriginalCaravanLossProof old;
            if (proofs.TryGetValue(proofId,out old)) { if (old.OriginalCaravanId==originalCaravanId && old.RecordedTick==recordedTick && old.Reason==reason) return old; throw new InvalidOperationException("Conflicting proof ID."); }
            proofs.Add(proofId,p); return p;
        }
        private void AddHistory(RescueHandoverRecord r,string from,int tick,string actor,string cause,string note)
        {
            history.Add(new RescueHandoverHistoryEntry(history.Count+1,r.Manifest.HandoverId,from,r.Phase,tick,actor,cause,note,history.Count==0 ? String.Empty : history[history.Count-1].EntryHash));
        }
        public RescueHandoverRecord PrepareHandover(string handoverId,string causeKey,string receiptId,string lossProofId,RescueCaravanCandidate rescueCaravan,bool isCorpseTransfer,int tick,string actor,IEnumerable<SupplyTransferLockKey> activeLocks=null,bool hasActiveLifeOrProductionLock=false)
        {
            Healthy(); TickActor(tick,actor); if (rescueCaravan==null) throw new ArgumentNullException("rescueCaravan");
            ImmutableCustodyReceipt r=GetReceipt(receiptId); OriginalCaravanLossProof p=GetLossProof(lossProofId);
            RescueHandoverManifest m=new RescueHandoverManifest(handoverId,causeKey,r,lossProofId,rescueCaravan.CaravanId,isCorpseTransfer,tick);
            string used; RescueHandoverRecord prior;
            if (causes.TryGetValue(causeKey,out used)) { if (used=="prepare:"+handoverId && handovers.TryGetValue(handoverId,out prior) && prior.Manifest.ContentMatches(m)) return prior; throw new InvalidOperationException("Conflicting cause key."); }
            if (handovers.ContainsKey(handoverId)) throw new InvalidOperationException("Conflicting handover ID.");
            if (handovers.Values.Any(delegate(RescueHandoverRecord x) { return Active(x.Phase) && (x.Manifest.OriginalStoreReceiptId==receiptId || x.Manifest.EntityId==r.EntityId || x.Manifest.NativeId==r.NativeId); })) throw new InvalidOperationException("Custody already locked.");
            if (tick<r.RegisteredTick || tick<p.RecordedTick) throw new InvalidOperationException("Handover predates custody or proof.");
            double mass=0; int slots=0;
            foreach (RescueHandoverRecord x in handovers.Values) if (Active(x.Phase) && x.Manifest.RescueCaravanId==rescueCaravan.CaravanId) { mass+=x.Manifest.MassKg; if (!x.Manifest.IsCorpseTransfer) slots++; }
            float available=(float)Math.Max(0.0, (double)rescueCaravan.AvailableCarryCapacityKg-mass);
            int free=Math.Max(0,rescueCaravan.AvailablePassengerSlots-slots);
            RescueCaravanCandidate adjusted=new RescueCaravanCandidate(rescueCaravan.CaravanId,rescueCaravan.OwnerFactionId,rescueCaravan.IsPlayerOwned,rescueCaravan.CurrentTileId,rescueCaravan.IsStopped,rescueCaravan.HumanEscortCount,free,available,rescueCaravan.ActiveLockConflictCount,rescueCaravan.ObservedTick);
            TransportConflictProbe probe=new TransportConflictProbe(SiteId,null,new string[]{r.EntityId},new string[]{r.NativeId});
            RescueEligibilityReport report=RescueCaravanEligibilityEvaluator.Evaluate(r,p,adjusted,isCorpseTransfer,activeLocks,probe,hasActiveLifeOrProductionLock,FaultReason);
            if (!report.IsEligible || mass+(double)r.MassKg>rescueCaravan.AvailableCarryCapacityKg || slots+(isCorpseTransfer ? 0 : 1)>rescueCaravan.AvailablePassengerSlots) throw new InvalidOperationException("Rescue ineligible: "+String.Join(", ",report.Failures.Select(delegate(RescueEligibilityFailure x) { return x.ToString(); }).ToArray())+" (including reserved capacity and slots)");
            RescueHandoverRecord record=new RescueHandoverRecord(m,RescueHandoverPhase.Prepared,tick,-1,-1,tick,actor,"","",r.HistoricalLinkDigest);
            handovers.Add(handoverId,record); causes.Add(causeKey,"prepare:"+handoverId); AddHistory(record,"None",tick,actor,causeKey,""); return record;
        }
        private RescueHandoverRecord Transition(RescueHandoverRecord old,RescueHandoverPhase phase,int tick,string actor,string cause,string note)
        {
            TickActor(tick,actor); if (tick<old.UpdatedTick) throw new InvalidOperationException("Tick moved backwards.");
            int applied=phase==RescueHandoverPhase.Applied ? tick : old.AppliedTick;
            int committed=phase==RescueHandoverPhase.Committed ? tick : old.CommittedTick;
            string unresolved=phase==RescueHandoverPhase.Unresolved ? note : old.UnresolvedReason;
            string cancellation=phase==RescueHandoverPhase.Cancelled ? note : old.CancellationReason;
            RescueHandoverRecord next=new RescueHandoverRecord(old.Manifest,phase,old.CreatedTick,applied,committed,tick,actor,unresolved,cancellation,old.HistoricalDigest);
            handovers[old.Manifest.HandoverId]=next; AddHistory(next,old.Phase.ToString(),tick,actor,cause,note); return next;
        }
        public RescueHandoverRecord MarkApplied(string handoverId,int tick,string actor,string applyCauseKey)
        {
            Healthy(); RescueHandoverRecord r=GetHandover(handoverId); string prior;
            if ((r.Phase==RescueHandoverPhase.Applied || r.Phase==RescueHandoverPhase.Committed) && applyCauses.TryGetValue(handoverId,out prior) && prior==applyCauseKey) return r;
            NewCause(applyCauseKey); if (r.Phase!=RescueHandoverPhase.Prepared) throw new InvalidOperationException("Handover is not prepared.");
            r=Transition(r,RescueHandoverPhase.Applied,tick,actor,applyCauseKey,""); applyCauses.Add(handoverId,applyCauseKey); causes.Add(applyCauseKey,"apply:"+handoverId); return r;
        }
        public RescueHandoverRecord MarkUnresolved(string handoverId,int tick,string actor,string unresolvedReason)
        {
            Healthy(); RescueModelUtility.Token(unresolvedReason,"unresolvedReason"); RescueHandoverRecord r=GetHandover(handoverId);
            if (r.Phase!=RescueHandoverPhase.Prepared && r.Phase!=RescueHandoverPhase.Applied) throw new InvalidOperationException("Handover cannot become unresolved.");
            return Transition(r,RescueHandoverPhase.Unresolved,tick,actor,"",unresolvedReason);
        }
        public RescueHandoverRecord CommitHandover(string handoverId,int tick,string actor,string commitCauseKey)
        {
            Healthy(); RescueHandoverRecord r=GetHandover(handoverId); string prior;
            if (r.Phase==RescueHandoverPhase.Committed && commitCauses.TryGetValue(handoverId,out prior) && prior==commitCauseKey) return r;
            NewCause(commitCauseKey); if (r.Phase!=RescueHandoverPhase.Applied && r.Phase!=RescueHandoverPhase.Unresolved) throw new InvalidOperationException("Handover cannot commit.");
            ImmutableCustodyReceipt receipt=GetReceipt(r.Manifest.OriginalStoreReceiptId); if (handovers.Values.Any(delegate(RescueHandoverRecord h) { return h.Phase==RescueHandoverPhase.Committed && (h.Manifest.EntityId==receipt.EntityId || h.Manifest.OriginalStoreReceiptId==receipt.ReceiptId); })) throw new InvalidOperationException("Custody or entity already committed."); ImmutableCustodyReceipt next=Status(receipt,RescueCustodyStatus.HandedOver);
            r=Transition(r,RescueHandoverPhase.Committed,tick,actor,commitCauseKey,""); receipts[receipt.ReceiptId]=next; commitCauses.Add(handoverId,commitCauseKey); causes.Add(commitCauseKey,"commit:"+handoverId); return r;
        }
        public RescueHandoverRecord CancelPreparedHandover(string handoverId,int tick,string actor,string reason)
        {
            Healthy(); RescueModelUtility.Token(reason,"reason"); RescueHandoverRecord r=GetHandover(handoverId);
            if (r.Phase==RescueHandoverPhase.Cancelled && r.CancellationReason==reason) return r;
            if (r.Phase!=RescueHandoverPhase.Prepared) throw new InvalidOperationException("Only prepared handovers may be cancelled.");
            return Transition(r,RescueHandoverPhase.Cancelled,tick,actor,"",reason);
        }
        public ReadOnlyCollection<SupplyTransferLockKey> QueryActiveLockKeys()
        {
            List<SupplyTransferLockKey> locks=new List<SupplyTransferLockKey>();
            foreach (RescueHandoverRecord r in Handovers) if (Active(r.Phase)) locks.Add(new SupplyTransferLockKey(r.Manifest.HandoverId,r.Manifest.CauseKey,SiteId,r.Manifest.EntityId,null,r.Manifest.NativeId,null,null,true));
            return locks.AsReadOnly();
        }
        public ReadOnlyCollection<string> VerifyIntegrity()
        {
            List<string> errors=new List<string>();
            foreach (ImmutableCustodyReceipt r in receipts.Values) {
                if (r.HistoricalLinkDigest!=r.CalculateHistoricalLinkDigest()) errors.Add("Receipt digest: "+r.ReceiptId);
                int count=handovers.Values.Count(delegate(RescueHandoverRecord h) { return h.Phase==RescueHandoverPhase.Committed && h.Manifest.OriginalStoreReceiptId==r.ReceiptId; });
                if ((r.Status==RescueCustodyStatus.HandedOver)!=(count==1) || count>1) errors.Add("Receipt status: "+r.ReceiptId);
            }
            HashSet<string> entities=new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> custodyEntities=new HashSet<string>(StringComparer.Ordinal), custodyNatives=new HashSet<string>(StringComparer.Ordinal);
            foreach (ImmutableCustodyReceipt r in receipts.Values) if ((r.Status==RescueCustodyStatus.ActiveAlive || r.Status==RescueCustodyStatus.DeceasedCorpse) && (!custodyEntities.Add(r.EntityId) || !custodyNatives.Add(r.NativeId))) errors.Add("Duplicate active receipt: "+r.ReceiptId);
            foreach (RescueHandoverRecord h in handovers.Values) {
                if (h.Manifest.ManifestDigest!=h.Manifest.CalculateManifestDigest()) errors.Add("Manifest digest: "+h.Manifest.HandoverId);
                ImmutableCustodyReceipt r;
                if (!receipts.TryGetValue(h.Manifest.OriginalStoreReceiptId,out r) || h.HistoricalDigest!=r.HistoricalLinkDigest) errors.Add("Missing receipt link: "+h.Manifest.HandoverId);
                if (h.ChainHash!=h.CalculateChainHash()) errors.Add("Record digest: "+h.Manifest.HandoverId);
                if (h.Phase==RescueHandoverPhase.Committed && !entities.Add(h.Manifest.EntityId)) errors.Add("Duplicate committed entity: "+h.Manifest.EntityId);
            }
            string previous=String.Empty;
            for (int i=0;i<history.Count;i++) { RescueHandoverHistoryEntry e=history[i]; if (e.Sequence!=i+1 || e.PreviousEntryHash!=previous || e.EntryHash!=e.CalculateEntryHash()) errors.Add("History chain: "+(i+1).ToString(CultureInfo.InvariantCulture)); previous=e.EntryHash; }
            Dictionary<string, RescueHandoverPhase> phases=new Dictionary<string, RescueHandoverPhase>(StringComparer.Ordinal);
            Dictionary<string, int> lastTicks=new Dictionary<string, int>(StringComparer.Ordinal);
            Dictionary<string, RescueHandoverHistoryEntry> lastEntries=new Dictionary<string, RescueHandoverHistoryEntry>(StringComparer.Ordinal);
            HashSet<string> appliedHistory=new HashSet<string>(StringComparer.Ordinal), committedHistory=new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> activeReceipts=new HashSet<string>(StringComparer.Ordinal), activeEntities=new HashSet<string>(StringComparer.Ordinal), activeNatives=new HashSet<string>(StringComparer.Ordinal);
            foreach (RescueHandoverHistoryEntry e in history) {
                RescueHandoverRecord record; RescueHandoverPhase prior; int last;
                if (!handovers.TryGetValue(e.HandoverId,out record)) { errors.Add("Unknown history handover: "+e.HandoverId); continue; }
                bool exists=phases.TryGetValue(e.HandoverId,out prior);
                bool legal=(!exists && e.FromPhase=="None" && e.ToPhase==RescueHandoverPhase.Prepared && e.Tick==record.CreatedTick && e.CauseKey==record.Manifest.CauseKey)
                    || (exists && e.FromPhase==prior.ToString() && ((prior==RescueHandoverPhase.Prepared && (e.ToPhase==RescueHandoverPhase.Applied || e.ToPhase==RescueHandoverPhase.Unresolved || e.ToPhase==RescueHandoverPhase.Cancelled)) || (prior==RescueHandoverPhase.Applied && (e.ToPhase==RescueHandoverPhase.Unresolved || e.ToPhase==RescueHandoverPhase.Committed)) || (prior==RescueHandoverPhase.Unresolved && e.ToPhase==RescueHandoverPhase.Committed)));
                if (!legal || !RescueModelUtility.IsToken(e.Actor) || (lastTicks.TryGetValue(e.HandoverId,out last) && e.Tick<last)) errors.Add("Invalid history transition: "+e.HandoverId);
                string expected;
                if (e.ToPhase==RescueHandoverPhase.Applied && (!applyCauses.TryGetValue(e.HandoverId,out expected) || e.CauseKey!=expected || e.Tick!=record.AppliedTick)) errors.Add("Invalid applied history: "+e.HandoverId);
                if (e.ToPhase==RescueHandoverPhase.Committed && (!commitCauses.TryGetValue(e.HandoverId,out expected) || e.CauseKey!=expected || e.Tick!=record.CommittedTick)) errors.Add("Invalid committed history: "+e.HandoverId);
                if (e.ToPhase==RescueHandoverPhase.Unresolved && (e.Note!=record.UnresolvedReason || !RescueModelUtility.IsToken(e.Note))) errors.Add("Invalid unresolved history: "+e.HandoverId);
                if (e.ToPhase==RescueHandoverPhase.Cancelled && (e.Note!=record.CancellationReason || !RescueModelUtility.IsToken(e.Note))) errors.Add("Invalid cancelled history: "+e.HandoverId);
                if (e.ToPhase==RescueHandoverPhase.Applied) appliedHistory.Add(e.HandoverId); if (e.ToPhase==RescueHandoverPhase.Committed) committedHistory.Add(e.HandoverId);
                phases[e.HandoverId]=e.ToPhase; lastTicks[e.HandoverId]=e.Tick; lastEntries[e.HandoverId]=e;
            }
            foreach (RescueHandoverRecord h in handovers.Values) {
                RescueHandoverPhase phase; int last; string cause, operation; ImmutableCustodyReceipt receipt; OriginalCaravanLossProof proof;
                if (!phases.TryGetValue(h.Manifest.HandoverId,out phase) || phase!=h.Phase || !lastTicks.TryGetValue(h.Manifest.HandoverId,out last) || last!=h.UpdatedTick || h.CreatedTick!=h.Manifest.RequestedTick || h.CreatedTick<0 || h.UpdatedTick<h.CreatedTick) errors.Add("Record history mismatch: "+h.Manifest.HandoverId);
                RescueHandoverHistoryEntry finalEntry; if (!lastEntries.TryGetValue(h.Manifest.HandoverId,out finalEntry) || finalEntry.Actor!=h.Actor || appliedHistory.Contains(h.Manifest.HandoverId)!=(h.AppliedTick>=0) || committedHistory.Contains(h.Manifest.HandoverId)!=(h.CommittedTick>=0)) errors.Add("Record transition metadata mismatch: "+h.Manifest.HandoverId);
                if (!causes.TryGetValue(h.Manifest.CauseKey,out operation) || operation!="prepare:"+h.Manifest.HandoverId) errors.Add("Missing prepare cause: "+h.Manifest.HandoverId);
                if (h.AppliedTick>=0) { if (!applyCauses.TryGetValue(h.Manifest.HandoverId,out cause) || !causes.TryGetValue(cause,out operation) || operation!="apply:"+h.Manifest.HandoverId) errors.Add("Missing apply cause: "+h.Manifest.HandoverId); }
                else if (applyCauses.ContainsKey(h.Manifest.HandoverId) || h.Phase==RescueHandoverPhase.Applied) errors.Add("Unexpected apply cause: "+h.Manifest.HandoverId);
                if (h.Phase==RescueHandoverPhase.Committed) { if (h.CommittedTick<0 || !commitCauses.TryGetValue(h.Manifest.HandoverId,out cause) || !causes.TryGetValue(cause,out operation) || operation!="commit:"+h.Manifest.HandoverId) errors.Add("Missing commit cause: "+h.Manifest.HandoverId); }
                else if (h.CommittedTick!=-1 || commitCauses.ContainsKey(h.Manifest.HandoverId)) errors.Add("Unexpected commit cause: "+h.Manifest.HandoverId);
                if (receipts.TryGetValue(h.Manifest.OriginalStoreReceiptId,out receipt)) {
                    RescueHandoverManifest expected=new RescueHandoverManifest(h.Manifest.HandoverId,h.Manifest.CauseKey,receipt,h.Manifest.LossProofId,h.Manifest.RescueCaravanId,h.Manifest.IsCorpseTransfer,h.Manifest.RequestedTick);
                    if (!h.Manifest.ContentMatches(expected)) errors.Add("Manifest custody mismatch: "+h.Manifest.HandoverId);
                    if (!proofs.TryGetValue(h.Manifest.LossProofId,out proof) || !proof.IsConfirmedLost || proof.OriginalCaravanId!=receipt.OriginalCaravanId || proof.SiteId!=SiteId || proof.TileId!=TileId || proof.RecordedTick>h.CreatedTick || receipt.RegisteredTick>h.CreatedTick) errors.Add("Invalid loss proof: "+h.Manifest.HandoverId);
                    if (Active(h.Phase) && (receipt.Status!=(h.Manifest.IsCorpseTransfer ? RescueCustodyStatus.DeceasedCorpse : RescueCustodyStatus.ActiveAlive) || !activeReceipts.Add(receipt.ReceiptId) || !activeEntities.Add(receipt.EntityId) || !activeNatives.Add(receipt.NativeId))) errors.Add("Conflicting active custody: "+h.Manifest.HandoverId);
                }
            }
            foreach (KeyValuePair<string,string> c in causes) {
                bool found=false;
                foreach (RescueHandoverRecord h in handovers.Values) { string v; if ((c.Value=="prepare:"+h.Manifest.HandoverId && c.Key==h.Manifest.CauseKey) || (c.Value=="apply:"+h.Manifest.HandoverId && applyCauses.TryGetValue(h.Manifest.HandoverId,out v) && v==c.Key) || (c.Value=="commit:"+h.Manifest.HandoverId && commitCauses.TryGetValue(h.Manifest.HandoverId,out v) && v==c.Key)) { found=true; break; } }
                if (!found && c.Value.StartsWith("deceased:",StringComparison.Ordinal)) { ImmutableCustodyReceipt receipt; found=receipts.TryGetValue(c.Value.Substring(9),out receipt) && (receipt.Status==RescueCustodyStatus.DeceasedCorpse || receipt.Status==RescueCustodyStatus.HandedOver); }
                if (!found || !RescueModelUtility.IsToken(c.Key)) errors.Add("Invalid used cause: "+c.Key);
            }
            if (errors.Count>0) { IsFaulted=true; FaultReason=String.Join("; ",errors.ToArray()); }
            return errors.AsReadOnly();
        }
    }
    public static class DelegatedRescueHandoverXmlCodec
    {
        private static string N(int n) { return RescueModelUtility.Number(n); }
        private static string F(float n) { return RescueModelUtility.Number(n); }
        private static string B(bool b) { return b ? "true" : "false"; }
        private static XmlElement Add(XmlDocument d, XmlElement parent, string name, params string[] values)
        {
            XmlElement e=d.CreateElement(name); for (int i=0;i<values.Length;i+=2) e.SetAttribute(values[i],values[i+1]); parent.AppendChild(e); return e;
        }
        private static string A(XmlElement e,string name) { if (!e.HasAttribute(name)) throw new InvalidOperationException("Missing attribute: "+name); return e.GetAttribute(name); }
        private static void Shape(XmlElement e,string name,params string[] attrs)
        {
            if (e.Name!=name || e.Attributes.Count!=attrs.Length) throw new InvalidOperationException("Unexpected XML shape: "+e.Name);
            foreach (string a in attrs) if (!e.HasAttribute(a)) throw new InvalidOperationException("Missing attribute: "+a);
        }
        private static int I(XmlElement e,string name) { int n; if (!Int32.TryParse(A(e,name),NumberStyles.None,CultureInfo.InvariantCulture,out n) || n<0) throw new InvalidOperationException("Invalid integer: "+name); return n; }
        private static int Tick(XmlElement e,string name) { string s=A(e,name); if (s=="-1") return -1; return I(e,name); }
        private static float Float(XmlElement e,string name) { float n; if (!Single.TryParse(A(e,name),NumberStyles.Float,CultureInfo.InvariantCulture,out n) || !RescueModelUtility.ValidMass(n)) throw new InvalidOperationException("Invalid mass."); return n; }
        private static bool Bool(XmlElement e,string name) { string s=A(e,name); if (s=="true") return true; if (s=="false") return false; throw new InvalidOperationException("Invalid boolean."); }
        private static T EnumValue<T>(XmlElement e,string name) { string s=A(e,name); if (!Enum.IsDefined(typeof(T),s)) throw new InvalidOperationException("Invalid enum."); return (T)Enum.Parse(typeof(T),s); }
        private static List<XmlElement> Children(XmlElement e)
        {
            List<XmlElement> list=new List<XmlElement>(); foreach (XmlNode n in e.ChildNodes) { XmlElement child=n as XmlElement; if (child==null) throw new InvalidOperationException("Unexpected XML node."); list.Add(child); } return list;
        }
        private static void Empty(XmlElement e) { if (e.HasChildNodes) throw new InvalidOperationException("Unexpected content."); }
        public static string ExportXml(DelegatedRescueHandoverEngine engine)
        {
            if (engine==null) throw new ArgumentNullException("engine"); if (engine.VerifyIntegrity().Count!=0 || engine.IsFaulted) throw new InvalidOperationException("Engine integrity failure.");
            XmlDocument d=new XmlDocument(); XmlElement root=d.CreateElement("InheritanceRescueHandoverState"); d.AppendChild(root);
            root.SetAttribute("Version","1"); root.SetAttribute("ScopeId",engine.ScopeId); root.SetAttribute("SiteId",engine.SiteId); root.SetAttribute("TileId",N(engine.TileId));
            XmlElement rs=Add(d,root,"Receipts");
            foreach (ImmutableCustodyReceipt r in engine.Receipts) Add(d,rs,"Receipt","Id",r.ReceiptId,"OriginalCaravanId",r.OriginalCaravanId,"EntityId",r.EntityId,"NativeId",r.NativeId,"DisplayName",r.DisplayName,"IsAnimal",B(r.IsAnimal),"MassKg",F(r.MassKg),"RegisteredTick",N(r.RegisteredTick),"Status",r.Status.ToString(),"HistoricalLinkDigest",r.HistoricalLinkDigest);
            XmlElement ps=Add(d,root,"LossProofs");
            foreach (OriginalCaravanLossProof p in engine.LossProofs) Add(d,ps,"Proof","Id",p.ProofId,"OriginalCaravanId",p.OriginalCaravanId,"RecordedTick",N(p.RecordedTick),"Reason",p.Reason,"IsConfirmedLost",B(p.IsConfirmedLost));
            XmlElement hs=Add(d,root,"Handovers");
            foreach (RescueHandoverRecord h in engine.Handovers) {
                RescueHandoverManifest m=h.Manifest; string ac,cc; if (!engine.applyCauses.TryGetValue(m.HandoverId,out ac)) ac=""; if (!engine.commitCauses.TryGetValue(m.HandoverId,out cc)) cc="";
                Add(d,hs,"Handover","Id",m.HandoverId,"CauseKey",m.CauseKey,"ReceiptId",m.OriginalStoreReceiptId,"LossProofId",m.LossProofId,"RescueCaravanId",m.RescueCaravanId,"IsCorpseTransfer",B(m.IsCorpseTransfer),"RequestedTick",N(m.RequestedTick),"ManifestDigest",m.ManifestDigest,"Phase",h.Phase.ToString(),"CreatedTick",N(h.CreatedTick),"AppliedTick",N(h.AppliedTick),"CommittedTick",N(h.CommittedTick),"UpdatedTick",N(h.UpdatedTick),"Actor",h.Actor,"UnresolvedReason",h.UnresolvedReason,"CancellationReason",h.CancellationReason,"ChainHash",h.ChainHash,"ApplyCauseKey",ac,"CommitCauseKey",cc);
            }
            XmlElement hist=Add(d,root,"History");
            foreach (RescueHandoverHistoryEntry h in engine.History) Add(d,hist,"Entry","Sequence",N(h.Sequence),"HandoverId",h.HandoverId,"FromPhase",h.FromPhase,"ToPhase",h.ToPhase.ToString(),"Tick",N(h.Tick),"Actor",h.Actor,"CauseKey",h.CauseKey,"Note",h.Note,"PreviousEntryHash",h.PreviousEntryHash,"EntryHash",h.EntryHash);
            XmlElement cs=Add(d,root,"UsedCauses"); foreach (KeyValuePair<string,string> c in engine.causes.OrderBy(delegate(KeyValuePair<string,string> x) { return x.Key; },StringComparer.Ordinal)) Add(d,cs,"Cause","Key",c.Key,"Operation",c.Value);
            root.SetAttribute("StateDigest",RescueModelUtility.Digest("InheritanceRescueStateV1",root.OuterXml));
            return "<?xml version=\"1.0\" encoding=\"utf-8\"?>"+root.OuterXml;
        }
        public static DelegatedRescueHandoverEngine ImportXml(string xml)
        {
            try { return ImportCore(xml); } catch (Exception ex) { throw new InvalidOperationException("Invalid rescue handover XML: "+ex.Message,ex); }
        }
        private static DelegatedRescueHandoverEngine ImportCore(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new InvalidOperationException("Empty XML.");
            XmlDocument d=new XmlDocument(); d.XmlResolver=null; XmlReaderSettings settings=new XmlReaderSettings(); settings.DtdProcessing=DtdProcessing.Prohibit; settings.XmlResolver=null;
            using (System.IO.StringReader sr=new System.IO.StringReader(xml)) using (XmlReader reader=XmlReader.Create(sr,settings)) d.Load(reader);
            foreach (XmlNode node in d.ChildNodes) if (node.NodeType!=XmlNodeType.XmlDeclaration && node.NodeType!=XmlNodeType.Element) throw new InvalidOperationException("Unexpected document node.");
            XmlElement root=d.DocumentElement; if (root==null) throw new InvalidOperationException("Missing root.");
            Shape(root,"InheritanceRescueHandoverState","Version","ScopeId","SiteId","TileId","StateDigest"); if (A(root,"Version")!="1") throw new InvalidOperationException("Wrong version.");
            string digest=A(root,"StateDigest"); root.RemoveAttribute("StateDigest"); if (digest!=RescueModelUtility.Digest("InheritanceRescueStateV1",root.OuterXml)) throw new InvalidOperationException("State digest mismatch.");
            DelegatedRescueHandoverEngine engine=new DelegatedRescueHandoverEngine(A(root,"ScopeId"),A(root,"SiteId"),I(root,"TileId"));
            List<XmlElement> sections=Children(root); if (sections.Count!=5) throw new InvalidOperationException("Invalid sections.");
            Shape(sections[0],"Receipts"); Shape(sections[1],"LossProofs"); Shape(sections[2],"Handovers"); Shape(sections[3],"History"); Shape(sections[4],"UsedCauses");
            foreach (XmlElement e in Children(sections[0])) {
                Shape(e,"Receipt","Id","OriginalCaravanId","EntityId","NativeId","DisplayName","IsAnimal","MassKg","RegisteredTick","Status","HistoricalLinkDigest"); Empty(e);
                ImmutableCustodyReceipt r=new ImmutableCustodyReceipt(A(e,"Id"),engine.ScopeId,engine.SiteId,engine.TileId,A(e,"OriginalCaravanId"),A(e,"EntityId"),A(e,"NativeId"),A(e,"DisplayName"),Bool(e,"IsAnimal"),Float(e,"MassKg"),I(e,"RegisteredTick"),EnumValue<RescueCustodyStatus>(e,"Status"));
                if (r.HistoricalLinkDigest!=A(e,"HistoricalLinkDigest")) throw new InvalidOperationException("Receipt digest mismatch."); engine.receipts.Add(r.ReceiptId,r);
            }
            foreach (XmlElement e in Children(sections[1])) {
                Shape(e,"Proof","Id","OriginalCaravanId","RecordedTick","Reason","IsConfirmedLost"); Empty(e);
                OriginalCaravanLossProof p=new OriginalCaravanLossProof(A(e,"Id"),A(e,"OriginalCaravanId"),engine.SiteId,engine.TileId,I(e,"RecordedTick"),A(e,"Reason"),Bool(e,"IsConfirmedLost")); if (!p.IsConfirmedLost) throw new InvalidOperationException("Unconfirmed proof."); engine.proofs.Add(p.ProofId,p);
            }
            foreach (XmlElement e in Children(sections[2])) {
                Shape(e,"Handover","Id","CauseKey","ReceiptId","LossProofId","RescueCaravanId","IsCorpseTransfer","RequestedTick","ManifestDigest","Phase","CreatedTick","AppliedTick","CommittedTick","UpdatedTick","Actor","UnresolvedReason","CancellationReason","ChainHash","ApplyCauseKey","CommitCauseKey"); Empty(e);
                ImmutableCustodyReceipt r=engine.GetReceipt(A(e,"ReceiptId")); OriginalCaravanLossProof p=engine.GetLossProof(A(e,"LossProofId"));
                if (p.OriginalCaravanId!=r.OriginalCaravanId) throw new InvalidOperationException("Proof mismatch.");
                RescueHandoverManifest m=new RescueHandoverManifest(A(e,"Id"),A(e,"CauseKey"),r,p.ProofId,A(e,"RescueCaravanId"),Bool(e,"IsCorpseTransfer"),I(e,"RequestedTick"));
                if (m.ManifestDigest!=A(e,"ManifestDigest")) throw new InvalidOperationException("Manifest digest mismatch.");
                RescueHandoverRecord h=new RescueHandoverRecord(m,EnumValue<RescueHandoverPhase>(e,"Phase"),I(e,"CreatedTick"),Tick(e,"AppliedTick"),Tick(e,"CommittedTick"),I(e,"UpdatedTick"),A(e,"Actor"),A(e,"UnresolvedReason"),A(e,"CancellationReason"),r.HistoricalLinkDigest);
                if (h.ChainHash!=A(e,"ChainHash")) throw new InvalidOperationException("Record digest mismatch."); engine.handovers.Add(m.HandoverId,h);
                string ac=A(e,"ApplyCauseKey"),cc=A(e,"CommitCauseKey"); if (ac!="") engine.applyCauses.Add(m.HandoverId,ac); if (cc!="") engine.commitCauses.Add(m.HandoverId,cc);
            }
            foreach (XmlElement e in Children(sections[3])) {
                Shape(e,"Entry","Sequence","HandoverId","FromPhase","ToPhase","Tick","Actor","CauseKey","Note","PreviousEntryHash","EntryHash"); Empty(e);
                RescueHandoverHistoryEntry h=new RescueHandoverHistoryEntry(I(e,"Sequence"),A(e,"HandoverId"),A(e,"FromPhase"),EnumValue<RescueHandoverPhase>(e,"ToPhase"),I(e,"Tick"),A(e,"Actor"),A(e,"CauseKey"),A(e,"Note"),A(e,"PreviousEntryHash"));
                if (h.EntryHash!=A(e,"EntryHash")) throw new InvalidOperationException("Entry digest mismatch."); engine.history.Add(h);
            }
            foreach (XmlElement e in Children(sections[4])) { Shape(e,"Cause","Key","Operation"); Empty(e); RescueModelUtility.Token(A(e,"Key"),"Key"); engine.causes.Add(A(e,"Key"),A(e,"Operation")); }
            if (engine.VerifyIntegrity().Count!=0) throw new InvalidOperationException("Integrity verification failed."); return engine;
        }
    }
}


