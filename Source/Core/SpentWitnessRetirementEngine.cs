using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Inheritance.Core
{
    internal static class RetirementHash
    {
        internal static string Hash(params string[] values)
        {
            StringBuilder b = new StringBuilder();
            foreach (string value in values)
            {
                string v = value ?? String.Empty;
                b.Append(v.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(v);
            }
            using (SHA256 sha = SHA256.Create())
            {
                StringBuilder result = new StringBuilder();
                foreach (byte x in sha.ComputeHash(Encoding.UTF8.GetBytes(b.ToString())))
                    result.Append(x.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        internal static string N(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        internal static string F(float n) { return n.ToString("R", CultureInfo.InvariantCulture); }
    }

    public sealed class RetirementTargetSnapshot
    {
        public string WitnessRowId { get; private set; }
        public string SpentThingId { get; private set; }
        public int Count { get; private set; }
        public float UnitNutrition { get; private set; }
        public string RowIdentityDigest { get; private set; }
        public bool PreDestroyCoreOwnerVerified { get; private set; }
        internal RetirementTargetSnapshot(SpentFoodWitnessEntry e)
        {
            WitnessRowId = e.WitnessRowId; SpentThingId = e.SpentThingId; Count = e.Count;
            UnitNutrition = e.UnitNutrition; RowIdentityDigest = e.RowIdentityDigest;
            PreDestroyCoreOwnerVerified = e.OwnedByCoreHolder;
        }
    }
    public sealed class CompactRetiredWitnessIndexEntry
    {
        public string WitnessRowId { get; private set; }
        public string BatchId { get; private set; }
        public string RationId { get; private set; }
        public string FirstProofDigest { get; private set; }
        public string SecondProofId { get; private set; }
        public string SpentThingId { get; private set; }
        public int Count { get; private set; }
        public float UnitNutrition { get; private set; }
        public string RowIdentityDigest { get; private set; }
        public string DisposalProofId { get; private set; }
        public int RetiredTick { get; private set; }
        public string IndexDigest { get; private set; }
        internal CompactRetiredWitnessIndexEntry(SpentFoodWitnessEntry e, string batch, string proof, int tick)
        {
            WitnessRowId = e.WitnessRowId; BatchId = batch; RationId = e.RationId;
            FirstProofDigest = e.FirstProofDigest; SecondProofId = e.SecondProofId;
            SpentThingId = e.SpentThingId; Count = e.Count; UnitNutrition = e.UnitNutrition;
            RowIdentityDigest = e.RowIdentityDigest; DisposalProofId = proof; RetiredTick = tick;
            IndexDigest = CalculateDigest();
        }
        internal string CalculateDigest()
        {
            return RetirementHash.Hash("Index/1", WitnessRowId, BatchId, RationId, FirstProofDigest,
                SecondProofId, SpentThingId, RetirementHash.N(Count), RetirementHash.F(UnitNutrition),
                RowIdentityDigest, DisposalProofId, RetirementHash.N(RetiredTick));
        }
    }
    public sealed class RetentionHoldRecord
    {
        public string HoldId { get; private set; }
        public string BatchId { get; private set; }
        public string WitnessRowId { get; private set; }
        public string SpentThingId { get; private set; }
        public DestroyObservationOutcome ObservationOutcome { get; private set; }
        public string FailureDetail { get; private set; }
        public int RecordedTick { get; private set; }
        public string IdentityHash { get; private set; }
        public string HoldDigest { get; private set; }
        internal RetentionHoldRecord(string scope, string batch, SpentFoodWitnessEntry e,
            DestroyObservationOutcome outcome, string detail, int tick)
        {
            HoldId = "hold:" + batch + ":" + e.WitnessRowId; BatchId = batch;
            WitnessRowId = e.WitnessRowId; SpentThingId = e.SpentThingId;
            ObservationOutcome = outcome; FailureDetail = detail; RecordedTick = tick;
            IdentityHash = RetirementHash.Hash(scope, batch, WitnessRowId, SpentThingId, e.RowIdentityDigest);
            HoldDigest = CalculateDigest();
        }
        internal string CalculateDigest()
        {
            return RetirementHash.Hash("Hold/1", HoldId, BatchId, WitnessRowId, SpentThingId,
                ObservationOutcome.ToString(), FailureDetail, RetirementHash.N(RecordedTick), IdentityHash);
        }
    }
    public sealed class RetirementBatchRecord
    {
        public string BatchId { get; private set; }
        public string Actor { get; private set; }
        public string CauseKey { get; private set; }
        public RetirementBatchPhase Phase { get; private set; }
        public int BatchSizeCap { get; private set; }
        public ReadOnlyCollection<RetirementTargetSnapshot> TargetRows { get; private set; }
        public string IntentProofId { get; private set; }
        public string ApplyProofId { get; private set; }
        public string CommitProofId { get; private set; }
        public string HoldProofId { get; private set; }
        public ReadOnlyCollection<string> ConfirmedDestroyedRowIds { get; private set; }
        public ReadOnlyCollection<string> UnresolvedRowIds { get; private set; }
        public int CreatedTick { get; private set; }
        public int UpdatedTick { get; private set; }
        public string TargetManifestHash { get; private set; }
        public string BatchDigest { get; private set; }
        internal RetirementBatchRecord(string id, string actor, string cause, int cap,
            IList<RetirementTargetSnapshot> targets, int created, int updated, RetirementBatchPhase phase,
            string apply, string commit, string hold, IList<string> confirmed, IList<string> unresolved)
        {
            BatchId = id; Actor = actor; CauseKey = cause; BatchSizeCap = cap; Phase = phase;
            TargetRows = new List<RetirementTargetSnapshot>(targets).AsReadOnly();
            CreatedTick = created; UpdatedTick = updated; IntentProofId = "intent:" + id;
            ApplyProofId = apply ?? String.Empty; CommitProofId = commit ?? String.Empty; HoldProofId = hold ?? String.Empty;
            ConfirmedDestroyedRowIds = new List<string>(confirmed).AsReadOnly();
            UnresolvedRowIds = new List<string>(unresolved).AsReadOnly();
            TargetManifestHash = CalculateManifest(); BatchDigest = CalculateDigest();
        }
        internal string CalculateManifest()
        {
            List<string> v = new List<string>(); v.Add("Targets/1");
            foreach (RetirementTargetSnapshot t in TargetRows)
            {
                v.Add(t.WitnessRowId); v.Add(t.SpentThingId); v.Add(RetirementHash.N(t.Count));
                v.Add(RetirementHash.F(t.UnitNutrition)); v.Add(t.RowIdentityDigest);
                v.Add(t.PreDestroyCoreOwnerVerified ? "1" : "0");
            }
            return RetirementHash.Hash(v.ToArray());
        }
        internal string CalculateDigest()
        {
            List<string> v = new List<string>(new string[] { "Batch/1", BatchId, Actor, CauseKey,
                Phase.ToString(), RetirementHash.N(BatchSizeCap), IntentProofId, ApplyProofId,
                CommitProofId, HoldProofId, RetirementHash.N(CreatedTick), RetirementHash.N(UpdatedTick),
                TargetManifestHash, RetirementHash.N(ConfirmedDestroyedRowIds.Count) });
            v.AddRange(ConfirmedDestroyedRowIds); v.Add(RetirementHash.N(UnresolvedRowIds.Count));
            v.AddRange(UnresolvedRowIds); return RetirementHash.Hash(v.ToArray());
        }
    }
    public sealed class SpentWitnessConservationReport
    {
        public int TotalCommittedCount { get; internal set; }
        public int LiveCount { get; internal set; }
        public int AppliedPendingCommitCount { get; internal set; }
        public int CertifiedDisposedCount { get; internal set; }
        public int UnresolvedCount { get; internal set; }
        public float TotalCommittedNutrition { get; internal set; }
        public float LiveNutrition { get; internal set; }
        public float AppliedPendingCommitNutrition { get; internal set; }
        public float CertifiedDisposedNutrition { get; internal set; }
        public float UnresolvedNutrition { get; internal set; }
        public bool IsBalanced { get; internal set; }
        public ReadOnlyCollection<string> Violations { get; internal set; }
        public ReadOnlyCollection<string> UnresolvedStillPresentInHolder { get; internal set; }
    }

    public sealed class SpentWitnessRetirementEngine
    {
        private readonly SortedDictionary<string, SpentFoodWitnessEntry> witnesses = new SortedDictionary<string, SpentFoodWitnessEntry>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, SpentWitnessDisposition> dispositions = new SortedDictionary<string, SpentWitnessDisposition>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, RetirementBatchRecord> batches = new SortedDictionary<string, RetirementBatchRecord>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, CompactRetiredWitnessIndexEntry> index = new SortedDictionary<string, CompactRetiredWitnessIndexEntry>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, RetentionHoldRecord> holds = new SortedDictionary<string, RetentionHoldRecord>(StringComparer.Ordinal);
        private readonly SortedDictionary<string, string> causes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        public string ScopeId { get; private set; }
        public CoreSchemaMigrationVersion SchemaVersion { get; private set; }
        public int DefaultBatchSizeCap { get; private set; }
        public bool IsFaulted { get; private set; }
        public string FaultReason { get; private set; }
        public ReadOnlyCollection<SpentFoodWitnessEntry> Witnesses { get { return new List<SpentFoodWitnessEntry>(witnesses.Values).AsReadOnly(); } }
        public ReadOnlyCollection<RetirementBatchRecord> Batches { get { return new List<RetirementBatchRecord>(batches.Values).AsReadOnly(); } }
        public ReadOnlyCollection<CompactRetiredWitnessIndexEntry> CompactIndex { get { return new List<CompactRetiredWitnessIndexEntry>(index.Values).AsReadOnly(); } }
        public ReadOnlyCollection<RetentionHoldRecord> RetentionHolds { get { return new List<RetentionHoldRecord>(holds.Values).AsReadOnly(); } }
        public ReadOnlyCollection<string> UsedCauses { get { return new List<string>(causes.Keys).AsReadOnly(); } }
        public SpentWitnessRetirementEngine(string scopeId, CoreSchemaMigrationVersion schemaVersion = CoreSchemaMigrationVersion.Core8Retirement, int defaultBatchSizeCap = 16)
        {
            SpentFoodWitnessEntry.RequireToken(scopeId, "scopeId");
            if (!Enum.IsDefined(typeof(CoreSchemaMigrationVersion), schemaVersion)) throw new ArgumentOutOfRangeException("schemaVersion");
            Cap(defaultBatchSizeCap); ScopeId = scopeId; SchemaVersion = schemaVersion; DefaultBatchSizeCap = defaultBatchSizeCap;
        }
        private static void Cap(int cap) { if (cap < 1 || cap > 128) throw new ArgumentOutOfRangeException("cap"); }
        private void Ready() { if (IsFaulted) throw new InvalidOperationException("Engine is faulted: " + FaultReason); }
        public SpentWitnessDisposition GetDisposition(string witnessRowId) { return dispositions[witnessRowId]; }
        public static SpentWitnessRetirementEngine MigrateFromCore7(string scopeId, IEnumerable<SpentFoodWitnessEntry> legacyWitnesses, bool hasNonEmptyCore8RetirementData, int defaultBatchSizeCap = 16)
        {
            if (hasNonEmptyCore8RetirementData) throw new InvalidOperationException("Core8 retirement data already exists.");
            if (legacyWitnesses == null) throw new ArgumentNullException("legacyWitnesses");
            SpentWitnessRetirementEngine e = new SpentWitnessRetirementEngine(scopeId, CoreSchemaMigrationVersion.Core8Retirement, defaultBatchSizeCap);
            foreach (SpentFoodWitnessEntry w in legacyWitnesses) e.RegisterWitness(w);
            return e;
        }
        public void RegisterWitness(SpentFoodWitnessEntry entry)
        {
            Ready(); if (entry == null) throw new ArgumentNullException("entry");
            if (witnesses.ContainsKey(entry.WitnessRowId)) throw new InvalidOperationException("Duplicate witness.");
            foreach (SpentFoodWitnessEntry e in witnesses.Values) if (e.SpentThingId == entry.SpentThingId) throw new InvalidOperationException("Duplicate thing.");
            witnesses.Add(entry.WitnessRowId, entry); dispositions.Add(entry.WitnessRowId, SpentWitnessDisposition.Live);
        }
        private bool Assigned(string id)
        {
            foreach (RetirementBatchRecord b in batches.Values) foreach (RetirementTargetSnapshot t in b.TargetRows) if (t.WitnessRowId == id) return true;
            return false;
        }
        private bool Eligible(SpentFoodWitnessEntry e)
        {
            return dispositions[e.WitnessRowId] == SpentWitnessDisposition.Live && e.SourceStage == SpentWitnessSourceStage.Committed && e.SecondProofCommitted && e.OwnedByCoreHolder && !Assigned(e.WitnessRowId);
        }
        public ReadOnlyCollection<string> SelectEligibleLiveWitnessIds(int maxCount)
        {
            if (maxCount < 0) throw new ArgumentOutOfRangeException("maxCount");
            List<string> result = new List<string>(); int limit = Math.Min(maxCount, DefaultBatchSizeCap);
            foreach (SpentFoodWitnessEntry e in witnesses.Values) { if (result.Count == limit) break; if (Eligible(e)) result.Add(e.WitnessRowId); }
            return result.AsReadOnly();
        }
        public RetirementBatchRecord PrepareBatch(string batchId, string actor, string causeKey, IEnumerable<string> witnessRowIds, int tick, int batchSizeCap = 0)
        {
            Ready(); if (tick < 0) throw new ArgumentOutOfRangeException("tick"); if (SchemaVersion != CoreSchemaMigrationVersion.Core8Retirement) throw new InvalidOperationException("Core8 required.");
            SpentFoodWitnessEntry.RequireToken(batchId, "batchId"); SpentFoodWitnessEntry.RequireToken(actor, "actor"); SpentFoodWitnessEntry.RequireToken(causeKey, "causeKey");
            if (witnessRowIds == null) throw new ArgumentNullException("witnessRowIds");
            int cap = batchSizeCap == 0 ? DefaultBatchSizeCap : batchSizeCap; Cap(cap);
            List<string> ids = new List<string>(witnessRowIds); ids.Sort(StringComparer.Ordinal);
            if (ids.Count == 0 || ids.Count > cap) throw new ArgumentException("Invalid target count.");
            for (int i = 0; i < ids.Count; i++) { SpentFoodWitnessEntry.RequireToken(ids[i], "witnessRowIds"); if (i > 0 && ids[i] == ids[i - 1]) throw new ArgumentException("Duplicate target."); }
            string old;
            if (causes.TryGetValue(causeKey, out old))
            {
                RetirementBatchRecord existing;
                if (old == "prepare:" + batchId && batches.TryGetValue(batchId, out existing) && existing.Actor == actor && existing.CreatedTick == tick && existing.BatchSizeCap == cap && existing.TargetRows.Count == ids.Count)
                {
                    bool same = true; for (int i = 0; i < ids.Count; i++) if (existing.TargetRows[i].WitnessRowId != ids[i]) same = false;
                    if (same) return existing;
                }
                throw new InvalidOperationException("Conflicting cause.");
            }
            if (batches.ContainsKey(batchId)) throw new InvalidOperationException("Duplicate batch.");
            List<RetirementTargetSnapshot> targets = new List<RetirementTargetSnapshot>();
            foreach (string id in ids) { SpentFoodWitnessEntry e; if (!witnesses.TryGetValue(id, out e) || !Eligible(e)) throw new InvalidOperationException("Ineligible target: " + id); targets.Add(new RetirementTargetSnapshot(e)); }
            RetirementBatchRecord b = new RetirementBatchRecord(batchId, actor, causeKey, cap, targets, tick, tick, RetirementBatchPhase.Prepared, null, null, null, new List<string>(), new List<string>());
            batches.Add(batchId, b); causes.Add(causeKey, "prepare:" + batchId); return b;
        }
        public RetirementBatchRecord RecordDestroyObservationsAndAdvance(string batchId, string actor, string applyCauseKey, IDictionary<string, DestroyObservationOutcome> observations, IDictionary<string, string> failureDetails, int tick)
        {
            Ready(); SpentFoodWitnessEntry.RequireToken(actor, "actor"); SpentFoodWitnessEntry.RequireToken(applyCauseKey, "applyCauseKey");
            SpentFoodWitnessEntry.RequireToken(batchId, "batchId");
            RetirementBatchRecord b; if (!batches.TryGetValue(batchId, out b)) throw new InvalidOperationException("Missing batch: " + batchId); string old;
            if (b.Actor != actor) throw new InvalidOperationException("Batch actor mismatch.");
            string binding = "apply:" + batchId + ":" + ObservationHash(actor, tick, observations, failureDetails);
            if (caa(applyCauseKey, out old)) { if (old == binding && b.Phase != RetirementBatchPhase.Prepared) return b; throw new InvalidOperationException("Conflicting cause."); }
            if (b.Phase != RetirementBatchPhase.Prepared || tick < b.UpdatedTick) throw new InvalidOperationException("Invalid batch state or tick.");
            if (observations == null || observations.Count != b.TargetRows.Count) throw new ArgumentException("Observations must exactly cover targets.");
            List<string> confirmed = new List<string>(); List<string> unresolved = new List<string>(); List<RetentionHoldRecord> pendingHolds = new List<RetentionHoldRecord>();
            foreach (RetirementTargetSnapshot t in b.TargetRows)
            {
                DestroyObservationOutcome outcome; if (!observations.TryGetValue(t.WitnessRowId, out outcome) || !Enum.IsDefined(typeof(DestroyObservationOutcome), outcome)) throw new ArgumentException("Invalid observation.");
                if (outcome == DestroyObservationOutcome.VerifiedDestroyedAndRemoved) confirmed.Add(t.WitnessRowId);
                else
                {
                    string detail; if (failureDetails == null || !failureDetails.TryGetValue(t.WitnessRowId, out detail) || String.IsNullOrEmpty(detail) || detail.Trim() != detail) throw new ArgumentException("Failure detail required.");
                    unresolved.Add(t.WitnessRowId); pendingHolds.Add(new RetentionHoldRecord(ScopeId, batchId, witnesses[t.WitnessRowId], outcome, detail, tick));
                }
            }
            RetirementBatchPhase phase = unresolved.Count == 0 ? RetirementBatchPhase.Applied : RetirementBatchPhase.HeldUnresolved;
            RetirementBatchRecord next = new RetirementBatchRecord(b.BatchId, b.Actor, b.CauseKey, b.BatchSizeCap, b.TargetRows, b.CreatedTick, tick, phase, phase == RetirementBatchPhase.Applied ? "apply:" + batchId : null, null, phase == RetirementBatchPhase.HeldUnresolved ? "hold:" + batchId : null, confirmed, unresolved);
            foreach (string id in confirmed) dispositions[id] = SpentWitnessDisposition.AppliedPendingCommit;
            foreach (string id in unresolved) dispositions[id] = SpentWitnessDisposition.Unresolved;
            foreach (RetentionHoldRecord h in pendingHolds) holds.Add(h.WitnessRowId, h);
            batches[batchId] = next; causes.Add(applyCauseKey, binding); return next;
        }
        private static string ObservationHash(string actor, int tick, IDictionary<string, DestroyObservationOutcome> observations, IDictionary<string, string> details)
        {
            List<string> fields = new List<string>(); fields.Add(actor); fields.Add(RetirementHash.N(tick));
            fields.Add(observations == null ? "null" : RetirementHash.N(observations.Count));
            if (observations != null) { List<string> keys = new List<string>(observations.Keys); keys.Sort(StringComparer.Ordinal); foreach (string key in keys) { fields.Add(key); fields.Add(RetirementHash.N((int)observations[key])); } }
            fields.Add(details == null ? "null" : RetirementHash.N(details.Count));
            if (details != null) { List<string> keys = new List<string>(details.Keys); keys.Sort(StringComparer.Ordinal); foreach (string key in keys) { fields.Add(key); fields.Add(details[key] == null ? "null" : "present"); fields.Add(details[key]); } }
            return RetirementHash.Hash(fields.ToArray());
        }
        private static bool IsApplyBinding(string value, string batchId)
        {
            string prefix = "apply:" + batchId;
            if (value == prefix) return true; // Legacy records remain readable but cannot prove replay arguments.
            if (!value.StartsWith(prefix + ":", StringComparison.Ordinal) || value.Length != prefix.Length + 65) return false;
            for (int i = prefix.Length + 1; i < value.Length; i++) if (!((value[i] >= '0' && value[i] <= '9') || (value[i] >= 'a' && value[i] <= 'f'))) return false;
            return true;
        }
        private bool caa(string key, out string value) { return causes.TryGetValue(key, out value); }
        public RetirementBatchRecord CommitBatch(string batchId, string actor, string commitCauseKey, int tick)
        {
            Ready(); SpentFoodWitnessEntry.RequireToken(actor, "actor"); SpentFoodWitnessEntry.RequireToken(commitCauseKey, "commitCauseKey");
            SpentFoodWitnessEntry.RequireToken(batchId, "batchId");
            RetirementBatchRecord b; if (!batches.TryGetValue(batchId, out b)) throw new InvalidOperationException("Missing batch: " + batchId); string old;
            if (b.Actor != actor) throw new InvalidOperationException("Batch actor mismatch.");
            if (causes.TryGetValue(commitCauseKey, out old)) { if (old == "commit:" + batchId && b.Phase == RetirementBatchPhase.Committed && b.UpdatedTick == tick) return b; throw new InvalidOperationException("Conflicting cause."); }
            if (b.Phase != RetirementBatchPhase.Applied || tick < b.UpdatedTick) throw new InvalidOperationException("Invalid batch state or tick.");
            string proof = "commit:" + batchId;
            RetirementBatchRecord next = new RetirementBatchRecord(b.BatchId, b.Actor, b.CauseKey, b.BatchSizeCap, b.TargetRows, b.CreatedTick, tick, RetirementBatchPhase.Committed, b.ApplyProofId, proof, null, b.ConfirmedDestroyedRowIds, b.UnresolvedRowIds);
            foreach (RetirementTargetSnapshot t in b.TargetRows) { index.Add(t.WitnessRowId, new CompactRetiredWitnessIndexEntry(witnesses[t.WitnessRowId], batchId, proof, tick)); dispositions[t.WitnessRowId] = SpentWitnessDisposition.CertifiedDisposed; }
            batches[batchId] = next; causes.Add(commitCauseKey, "commit:" + batchId); return next;
        }
        public SpentWitnessConservationReport AuditConservation(IEnumerable<string> currentLiveCoreHolderThingIds)
        {
            if (currentLiveCoreHolderThingIds == null) throw new ArgumentNullException("currentLiveCoreHolderThingIds");
            List<string> errors = new List<string>();
            List<string> stillPresent = new List<string>();
            HashSet<string> present = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in currentLiveCoreHolderThingIds)
                if (String.IsNullOrEmpty(id) || !present.Add(id)) errors.Add("Invalid or duplicate holder thing: " + id);
            HashSet<string> known = new HashSet<string>(StringComparer.Ordinal);
            SpentWitnessConservationReport report = new SpentWitnessConservationReport();
            foreach (SpentFoodWitnessEntry w in witnesses.Values)
            {
                if (w.SourceStage != SpentWitnessSourceStage.Committed || !w.SecondProofCommitted || !w.OwnedByCoreHolder) continue;
                bool isPresent = present.Contains(w.SpentThingId);
                if (isPresent) known.Add(w.SpentThingId);
                report.TotalCommittedCount += w.Count; report.TotalCommittedNutrition += w.Count * w.UnitNutrition;
                SpentWitnessDisposition d = dispositions[w.WitnessRowId];
                if (d == SpentWitnessDisposition.Live)
                {
                    report.LiveCount += w.Count; report.LiveNutrition += w.Count * w.UnitNutrition;
                    if (!isPresent) errors.Add("LiveMissingFromHolder: " + w.WitnessRowId);
                }
                else if (d == SpentWitnessDisposition.AppliedPendingCommit)
                {
                    report.AppliedPendingCommitCount += w.Count; report.AppliedPendingCommitNutrition += w.Count * w.UnitNutrition;
                    if (isPresent) errors.Add("PendingPresentInHolder: " + w.WitnessRowId);
                }
                else if (d == SpentWitnessDisposition.CertifiedDisposed)
                {
                    report.CertifiedDisposedCount += w.Count; report.CertifiedDisposedNutrition += w.Count * w.UnitNutrition;
                    if (isPresent) errors.Add("DisposedPresentInHolder: " + w.WitnessRowId);
                }
                else if (d == SpentWitnessDisposition.Unresolved)
                {
                    report.UnresolvedCount += w.Count; report.UnresolvedNutrition += w.Count * w.UnitNutrition;
                    RetentionHoldRecord hold;
                    if (isPresent) { if (holds.TryGetValue(w.WitnessRowId, out hold) && hold.ObservationOutcome == DestroyObservationOutcome.StillPresentAfterException) stillPresent.Add(w.WitnessRowId); else errors.Add("UnresolvedPresentInHolder: " + w.WitnessRowId); }
                }
                else errors.Add("Unknown disposition: " + w.WitnessRowId);
            }
            foreach (string id in present) if (!known.Contains(id)) errors.Add("Unknown holder thing: " + id);
            errors.AddRange(VerifyIntegrity());
            if (report.TotalCommittedCount != report.LiveCount + report.AppliedPendingCommitCount + report.CertifiedDisposedCount + report.UnresolvedCount || Math.Abs(report.TotalCommittedNutrition - (report.LiveNutrition + report.AppliedPendingCommitNutrition + report.CertifiedDisposedNutrition + report.UnresolvedNutrition)) > 0.0001f) errors.Add("Conservation totals differ.");
            stillPresent.Sort(StringComparer.Ordinal); report.UnresolvedStillPresentInHolder = stillPresent.AsReadOnly();
            report.IsBalanced = errors.Count == 0; report.Violations = errors.AsReadOnly(); return report;
        }
        public ReadOnlyCollection<string> VerifyIntegrity()
        {
            List<string> errors = new List<string>();
            HashSet<string> assigned = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> pending = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> disposed = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> unresolved = new HashSet<string>(StringComparer.Ordinal);
            foreach (SpentFoodWitnessEntry w in witnesses.Values)
                if (w.RowIdentityDigest != w.CalculateDigest()) errors.Add("Witness digest: " + w.WitnessRowId);
            foreach (RetirementBatchRecord b in batches.Values)
            {
                string binding;
                if (!causes.TryGetValue(b.CauseKey, out binding) || binding != "prepare:" + b.BatchId) errors.Add("Missing prepare cause: " + b.BatchId);
                int applyCount = 0, commitCount = 0;
                foreach (string value in causes.Values) { if (IsApplyBinding(value, b.BatchId)) applyCount++; if (value == "commit:" + b.BatchId) commitCount++; }
                if (applyCount != (b.Phase == RetirementBatchPhase.Prepared ? 0 : 1) || commitCount != (b.Phase == RetirementBatchPhase.Committed ? 1 : 0)) errors.Add("Cause phase mismatch: " + b.BatchId);
                if (b.CreatedTick < 0 || b.UpdatedTick < b.CreatedTick || b.BatchSizeCap < 1 || b.BatchSizeCap > 128 || b.TargetRows.Count == 0 || b.TargetRows.Count > b.BatchSizeCap ||
                    b.IntentProofId != "intent:" + b.BatchId || b.ApplyProofId != (b.Phase == RetirementBatchPhase.Applied || b.Phase == RetirementBatchPhase.Committed ? "apply:" + b.BatchId : String.Empty) ||
                    b.CommitProofId != (b.Phase == RetirementBatchPhase.Committed ? "commit:" + b.BatchId : String.Empty) || b.HoldProofId != (b.Phase == RetirementBatchPhase.HeldUnresolved ? "hold:" + b.BatchId : String.Empty) ||
                    (b.Phase == RetirementBatchPhase.HeldUnresolved && b.UnresolvedRowIds.Count == 0)) errors.Add("Invalid batch metadata: " + b.BatchId);
                if (b.TargetManifestHash != b.CalculateManifest() || b.BatchDigest != b.CalculateDigest()) errors.Add("Batch digest: " + b.BatchId);
                HashSet<string> confirmed = new HashSet<string>(b.ConfirmedDestroyedRowIds, StringComparer.Ordinal);
                HashSet<string> failed = new HashSet<string>(b.UnresolvedRowIds, StringComparer.Ordinal);
                if (confirmed.Count != b.ConfirmedDestroyedRowIds.Count || failed.Count != b.UnresolvedRowIds.Count) errors.Add("Duplicate batch result: " + b.BatchId);
                foreach (RetirementTargetSnapshot t in b.TargetRows)
                {
                    SpentFoodWitnessEntry w;
                    if (!assigned.Add(t.WitnessRowId)) errors.Add("Duplicate assignment: " + t.WitnessRowId);
                    if (!witnesses.TryGetValue(t.WitnessRowId, out w)) { errors.Add("Missing witness: " + t.WitnessRowId); continue; }
                    if (w.SourceStage != SpentWitnessSourceStage.Committed || !w.SecondProofCommitted || !w.OwnedByCoreHolder || t.SpentThingId != w.SpentThingId || t.Count != w.Count || t.UnitNutrition != w.UnitNutrition || t.RowIdentityDigest != w.RowIdentityDigest || !t.PreDestroyCoreOwnerVerified) errors.Add("Target mismatch: " + t.WitnessRowId);
                    bool c = confirmed.Remove(t.WitnessRowId); bool u = failed.Remove(t.WitnessRowId);
                    SpentWitnessDisposition expected = SpentWitnessDisposition.Live;
                    if (b.Phase == RetirementBatchPhase.Applied && c && !u) { expected = SpentWitnessDisposition.AppliedPendingCommit; pending.Add(t.WitnessRowId); }
                    else if (b.Phase == RetirementBatchPhase.Committed && c && !u) { expected = SpentWitnessDisposition.CertifiedDisposed; disposed.Add(t.WitnessRowId); }
                    else if (b.Phase == RetirementBatchPhase.HeldUnresolved && c && !u) { expected = SpentWitnessDisposition.AppliedPendingCommit; pending.Add(t.WitnessRowId); }
                    else if (b.Phase == RetirementBatchPhase.HeldUnresolved && u && !c) { expected = SpentWitnessDisposition.Unresolved; unresolved.Add(t.WitnessRowId); }
                    else if (b.Phase != RetirementBatchPhase.Prepared || c || u) errors.Add("Invalid batch results: " + t.WitnessRowId);
                    if (dispositions[t.WitnessRowId] != expected) errors.Add("Disposition mismatch: " + t.WitnessRowId);
                }
                if (confirmed.Count != 0 || failed.Count != 0) errors.Add("Extra batch result: " + b.BatchId);
            }
            foreach (KeyValuePair<string, SpentWitnessDisposition> d in dispositions)
                if ((d.Value == SpentWitnessDisposition.AppliedPendingCommit && !pending.Contains(d.Key)) || (d.Value == SpentWitnessDisposition.CertifiedDisposed && !disposed.Contains(d.Key)) || (d.Value == SpentWitnessDisposition.Unresolved && !unresolved.Contains(d.Key))) errors.Add("Orphan disposition: " + d.Key);
            foreach (KeyValuePair<string, string> c in causes)
            {
                bool found = false;
                foreach (RetirementBatchRecord b in batches.Values)
                    if ((c.Value == "prepare:" + b.BatchId && c.Key == b.CauseKey) || (IsApplyBinding(c.Value, b.BatchId) && b.Phase != RetirementBatchPhase.Prepared) || (c.Value == "commit:" + b.BatchId && b.Phase == RetirementBatchPhase.Committed)) found = true;
                if (!found) errors.Add("Invalid cause: " + c.Key);
            }
            foreach (string id in disposed) if (!index.ContainsKey(id)) errors.Add("Missing index: " + id);
            foreach (KeyValuePair<string, CompactRetiredWitnessIndexEntry> p in index)
                {
                CompactRetiredWitnessIndexEntry i = p.Value; SpentFoodWitnessEntry w; RetirementBatchRecord b;
                if (!disposed.Contains(p.Key) || i.IndexDigest != i.CalculateDigest() || !witnesses.TryGetValue(p.Key, out w) || !batches.TryGetValue(i.BatchId, out b) || b.Phase != RetirementBatchPhase.Committed || !b.ConfirmedDestroyedRowIds.Contains(p.Key) || i.DisposalProofId != b.CommitProofId || i.RetiredTick != b.UpdatedTick || i.RationId != w.RationId || i.FirstProofDigest != w.FirstProofDigest || i.SecondProofId != w.SecondProofId || i.SpentThingId != w.SpentThingId || i.Count != w.Count || i.UnitNutrition != w.UnitNutrition || i.RowIdentityDigest != w.RowIdentityDigest) errors.Add("Invalid index: " + p.Key);
            }
            foreach (string id in unresolved) if (!holds.ContainsKey(id)) errors.Add("Missing hold: " + id);
            foreach (KeyValuePair<string, RetentionHoldRecord> p in holds)
            {
                SpentFoodWitnessEntry w; RetentionHoldRecord h = p.Value;
                RetirementBatchRecord hb;
                if (!unresolved.Contains(p.Key) || !batches.TryGetValue(h.BatchId, out hb) || hb.Phase != RetirementBatchPhase.HeldUnresolved || !hb.UnresolvedRowIds.Contains(p.Key) || h.HoldId != "hold:" + h.BatchId + ":" + p.Key || h.WitnessRowId != p.Key || h.RecordedTick != hb.UpdatedTick || h.ObservationOutcome == DestroyObservationOutcome.VerifiedDestroyedAndRemoved || String.IsNullOrEmpty(h.FailureDetail) || h.FailureDetail.Trim() != h.FailureDetail || h.HoldDigest != h.CalculateDigest() || !witnesses.TryGetValue(p.Key, out w) || h.IdentityHash != RetirementHash.Hash(ScopeId, h.BatchId, h.WitnessRowId, h.SpentThingId, w.RowIdentityDigest) || h.SpentThingId != w.SpentThingId) errors.Add("Invalid hold: " + p.Key);
            }
            if (errors.Count > 0) { IsFaulted = true; FaultReason = String.Join("; ", errors.ToArray()); }
            return errors.AsReadOnly();
        }
        internal IDictionary<string, string> InternalCauses { get { return new ReadOnlyDictionary<string, string>(causes); } }
        internal static SpentWitnessRetirementEngine RestoreFromValidatedData(string scope, CoreSchemaMigrationVersion version, int cap,
            IList<SpentFoodWitnessEntry> entries, IDictionary<string, SpentWitnessDisposition> states,
            IList<RetirementBatchRecord> records, IList<CompactRetiredWitnessIndexEntry> indexes,
            IList<RetentionHoldRecord> holdRecords, IDictionary<string, string> causeRecords)
        {
            SpentWitnessRetirementEngine e = new SpentWitnessRetirementEngine(scope, version, cap);
            foreach (SpentFoodWitnessEntry w in entries) e.RegisterWitness(w);
            if (states.Count != e.witnesses.Count) throw new InvalidOperationException("Disposition count mismatch.");
            foreach (KeyValuePair<string, SpentWitnessDisposition> p in states) { if (!e.witnesses.ContainsKey(p.Key)) throw new InvalidOperationException("Unknown disposition."); e.dispositions[p.Key] = p.Value; }
            foreach (RetirementBatchRecord b in records) e.batches.Add(b.BatchId, b);
            foreach (CompactRetiredWitnessIndexEntry i in indexes) e.index.Add(i.WitnessRowId, i);
            foreach (RetentionHoldRecord h in holdRecords) e.holds.Add(h.WitnessRowId, h);
            foreach (KeyValuePair<string, string> c in causeRecords) e.causes.Add(c.Key, c.Value);
            if (e.VerifyIntegrity().Count != 0) throw new InvalidOperationException("Restored state failed integrity: " + e.FaultReason);
            return e;
        }
        public ReadOnlyCollection<CompactRetiredWitnessIndexEntry> ReplayCommittedRationHistory(string rationId)
        {
            SpentFoodWitnessEntry.RequireToken(rationId, "rationId"); List<CompactRetiredWitnessIndexEntry> result = new List<CompactRetiredWitnessIndexEntry>();
            foreach (CompactRetiredWitnessIndexEntry e in index.Values) if (e.RationId == rationId) result.Add(e);
            return result.AsReadOnly();
        }
    }
}
