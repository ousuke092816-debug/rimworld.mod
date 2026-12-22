using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class RationSupplyDeliveryTests
    {
        private sealed class Fixture
        {
            public RationSupplyDeliveryJournal Journal = new RationSupplyDeliveryJournal("scope");
            public FakeSupplyDeliveryLedgerPort Ledger = new FakeSupplyDeliveryLedgerPort("scope");
            public FakeSupplyDeliveryClock Clock = new FakeSupplyDeliveryClock();
            public FakeSupplyNativePort Native = new FakeSupplyNativePort();
            public SupplyDeliverySourceManifest Manifest = SupplyDeliveryTestFactory.Manifest();
            public RationSupplyDeliverySnapshot Snapshot;
            public Fixture()
            {
                Ledger.RegisterArmedTransfer(Manifest);
                Native.BeforeObservation = SupplyDeliveryTestFactory.Observation(Manifest);
                Native.AfterMoveObservation = SupplyDeliveryTestFactory.Observation(Manifest, true);
            }
            public void Prepare() { Snapshot = Journal.Prepare(Ledger, Clock, "actor", "apply", "transfer"); }
            public void Apply() { Clock.Tick = 1; Snapshot = Journal.ApplyNativeMove(Ledger, Native, Clock, "actor", Snapshot.Id); }
            public void Commit() { Clock.Tick = 2; Snapshot = Journal.CommitDelivery(Ledger, Clock, "actor", "complete", Snapshot.Id); }
        }
        public static void Register(TestSuiteRunner runner)
        {
            string[] conditions={"source missing","recipient missing","food absent at source","food already at recipient","zero owners","two owners","caravan moving","recipient ineligible","stack merged","food id changed","def changed","stuff changed","count changed","hit points changed","tile changed"};
            for (int i = 0; i < conditions.Length; i++) { int n = i; runner.Add("before move: " + conditions[i], delegate { BeforeMove(n); }); }
            string[] fields={"OperationId","LeaseId","Actor","Kind","Cause","CustodyId","IdentityKey","Stage","EntityStatus","Revision","Quantity","Authority","HasBinding","ScopeId"};
            for (int i = 0; i < fields.Length; i++) { int n = i; runner.Add("proof field: " + fields[i], delegate { ProofField(n); }); }
            string[] corruptions={"unknown root","root attribute","record attribute","unknown child","duplicate child","missing format","missing scope","missing count","missing records","missing manifest","format version","count mismatch","invalid phase","invalid integer","NaN","Infinity","DTD","prepare digest","complete digest","unresolved missing reason","unexpected reason"};
            for (int i = 0; i < corruptions.Length; i++) { int n = i; runner.Add("XML corruption: " + corruptions[i], delegate { XmlCorruption(n); }); }
            for (int i = 0; i < 6; i++) { int n = i; runner.Add("invalid token " + n, delegate { InvalidToken(n); }); }
            for (int i = 0; i < 8; i++) { int n = i; runner.Add("active lookup " + n, delegate { ActiveLookup(n); }); }
            for (int i = 0; i < 4; i++) { int n = i; runner.Add("XML phase round trip " + n, delegate { RoundTrip(n); }); }
            for (int i = 0; i < 4; i++) { int n = i; runner.Add("fault observation " + n, delegate { FaultObservation(n); }); }
            for (int i = 0; i < 3; i++) { int n = i; runner.Add("ambiguous move result " + n, delegate { AmbiguousMove(n); }); }
            for (int i = 0; i < 4; i++) { int n = i; runner.Add("resume pending " + n, delegate { Resume(n); }); }
            string[] axes={"transfer","intent","city","recipient entity","source entity","recipient native","source native","food native"};
            for (int i = 0; i < axes.Length; i++) { int n = i; runner.Add("prepare conflict: " + axes[i], delegate { Conflict(n); }); }
            for (int i = 0; i < 8; i++) { int n = i; runner.Add("manifest lifecycle variant " + n, delegate { VariantLifecycle(n); }); }
            runner.Add("lifecycle snapshots and proofs", Lifecycle);
            runner.Add("prepare replay", PrepareReplay);
            runner.Add("prepare cause different transfer", PrepareDifferentTransfer);
            runner.Add("apply replay after applied", ApplyReplay);
            runner.Add("apply replay after committed", ApplyReplayCommitted);
            runner.Add("commit replay", CommitReplay);
            runner.Add("commit cause differs", CommitDifferent);
            runner.Add("apply and complete cause collide", CauseCollision);
            runner.Add("pending city before allocation", PendingCity);
            runner.Add("sequence changes before allocation", SequenceChanged);
            runner.Add("clock changes before allocation", ClockChanged);
            runner.Add("negative prepare tick", NegativeTick);
            runner.Add("move tick goes backward", MoveTick);
            runner.Add("commit tick goes backward", CommitTick);
            runner.Add("scope mismatch", ScopeMismatch);
            runner.Add("prepare proof list duplicate", delegate { DuplicateProof(false); });
            runner.Add("complete proof list duplicate", delegate { DuplicateProof(true); });
            runner.Add("prepare proof list differs", delegate { ListMismatch(false); });
            runner.Add("complete proof list differs", delegate { ListMismatch(true); });
            runner.Add("orphan prepare proof", delegate { Orphan(false); });
            runner.Add("orphan complete proof", delegate { Orphan(true); });
            runner.Add("fault blocks all writes", FaultBlocksWrites);
            runner.Add("reconciliation cannot resume", Reconciliation);
            runner.Add("unresolved cannot move or commit", UnresolvedWrites);
            runner.Add("committed historical validation", Historical);
            runner.Add("blocks disarm by phase", BlocksDisarm);
            runner.Add("mixed records round trip", MixedRoundTrip);
            runner.Add("control character token", delegate { var f=new Fixture(); PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.Prepare(f.Ledger,f.Clock,"actor","bad\u0001cause","transfer"); }); });
            runner.Add("new delivery after same city committed", SubsequentCity);
            runner.Add("parallel independent deliveries", ParallelDeliveries);
            runner.Add("crossed source entity lock", CrossEntity);
            runner.Add("crossed native locks", CrossNative);
            runner.Add("orphan prepare cause rejects allocation", delegate { OrphanCause(false); });
            runner.Add("orphan complete cause rejects allocation", delegate { OrphanCause(true); });
            runner.Add("complete cause used by another record", CrossCause);
            runner.Add("fault observation with two owners", FaultTwoOwners);
        }
        private static SupplyDeliveryNativeObservation Observation(SupplyDeliveryNativeObservation o, int n)
        {
            return new SupplyDeliveryNativeObservation(n == 0 ? false : o.SourceExists, n == 1 ? false : o.RecipientExists,
                n == 2 ? false : o.FoodAtSource, n == 3 ? true : o.FoodAtRecipient, n == 4 ? 0 : n == 5 ? 2 : o.FoodUniqueOwnerCount,
                n == 9 ? "other" : o.ActualFoodNativeId, n == 10 ? "other" : o.ActualDefName, n == 11 ? "other" : o.ActualStuffDef,
                n == 12 ? o.ActualWholeCount + 1 : o.ActualWholeCount, n == 13 ? o.ActualHitPoints + 1 : o.ActualHitPoints,
                n == 14 ? o.ActualTile + 1 : o.ActualTile, n == 6 ? false : o.CaravanStopped,
                n == 7 ? false : o.RecipientEligible, n == 8 ? true : o.StackedWithExisting);
        }
        private static void BeforeMove(int n)
        {
            var f = new Fixture(); f.Prepare(); f.Native.BeforeObservation = Observation(f.Native.BeforeObservation, n);
            PureAssert.Throws<InvalidOperationException>(delegate { f.Apply(); });
            PureAssert.IsFalse(f.Journal.IsFaulted); PureAssert.AreEqual(0, f.Native.MoveCallCount);
            PureAssert.AreEqual(RationSupplyDeliveryPhase.Prepared, f.Journal.ReadSnapshots(f.Ledger)[0].Phase);
        }
        private static SupplyDeliveryProofRecord ChangeProof(SupplyDeliveryProofRecord p, int n)
        {
            return new SupplyDeliveryProofRecord(n == 0 ? "bad" : p.OperationId, n == 1 ? "bad" : p.LeaseId,
                n == 2 ? "bad" : p.Actor, n == 3 ? "bad" : p.Kind, n == 4 ? "bad" : p.Cause,
                n == 5 ? "bad" : p.CustodyId, n == 6 ? "bad" : p.IdentityKey,
                n == 7 ? (SupplyDeliveryProofStage)99 : p.Stage, n == 8 ? "bad" : p.EntityStatus,
                n == 9 ? 99 : p.Revision, n == 10 ? 99 : p.Quantity, n == 11 ? "bad" : p.Authority,
                n == 12 ? !p.HasBinding : p.HasBinding, n == 13 ? "bad" : p.ScopeId);
        }
        private static void ProofField(int n)
        {
            var f = new Fixture(); f.Prepare(); string id = f.Snapshot.PrepareOperationId;
            f.Ledger.TamperProof(id, delegate(SupplyDeliveryProofRecord p) { return ChangeProof(p, n); });
            PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.Validate(f.Ledger); });
        }
        private static void Lifecycle()
        {
            var f = new Fixture(); f.Prepare(); PureAssert.AreEqual(0, f.Snapshot.PreparedTick); PureAssert.AreEqual(64, f.Snapshot.PrepareDigest.Length);
            PureAssert.AreEqual(SupplyDeliveryProofStage.Committed, f.Snapshot.PrepareProofStage); f.Apply();
            PureAssert.AreEqual(1, f.Snapshot.AppliedTick); f.Commit(); PureAssert.AreEqual(2, f.Snapshot.CommittedTick);
            PureAssert.AreEqual(64, f.Snapshot.CompleteDigest.Length); PureAssert.AreEqual(SupplyDeliveryProofStage.Committed, f.Snapshot.CompleteProofStage.Value);
            PureAssert.AreEqual(RationSupplyDeliveryPhase.Committed, f.Snapshot.Phase); f.Journal.Validate(f.Ledger);
        }
        private static void PrepareReplay() { var f = new Fixture(); f.Prepare(); long n = f.Ledger.NextSequence; var s = f.Journal.Prepare(f.Ledger,f.Clock,"actor","apply","transfer"); PureAssert.AreEqual(f.Snapshot.Id,s.Id); PureAssert.AreEqual(n,f.Ledger.NextSequence); PureAssert.AreEqual(RationSupplyDeliveryPhase.Prepared,s.Phase); }
        private static void PrepareDifferentTransfer() { var f=new Fixture(); f.Prepare(); PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.Prepare(f.Ledger,f.Clock,"actor","apply","other"); }); }
        private static void ApplyReplay() { var f=new Fixture(); f.Prepare(); f.Apply(); f.Apply(); PureAssert.AreEqual(1,f.Native.MoveCallCount); }
        private static void ApplyReplayCommitted() { var f=new Fixture(); f.Prepare(); f.Apply(); f.Commit(); f.Apply(); PureAssert.AreEqual(1,f.Native.MoveCallCount); }
        private static void CommitReplay() { var f=new Fixture(); f.Prepare(); f.Apply(); f.Commit(); long n=f.Ledger.NextSequence; f.Commit(); PureAssert.AreEqual(n,f.Ledger.NextSequence); }
        private static void CommitDifferent() { var f=new Fixture(); f.Prepare(); f.Apply(); f.Commit(); PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.CommitDelivery(f.Ledger,f.Clock,"actor","other",f.Snapshot.Id); }); }
        private static void CauseCollision() { var f=new Fixture(); f.Prepare(); f.Apply(); PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.CommitDelivery(f.Ledger,f.Clock,"actor","apply",f.Snapshot.Id); }); }
        private static void InvalidToken(int n) { string[] a={null,""," "," x","x ",new string('x',129)}; var f=new Fixture(); PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.Prepare(f.Ledger,f.Clock,"actor",a[n],"transfer"); }); PureAssert.AreEqual(1L,f.Ledger.NextSequence); }
        private static void PendingCity() { var f=new Fixture(); f.Ledger.PendingCities.Add("city"); PureAssert.Throws<InvalidOperationException>(f.Prepare); PureAssert.AreEqual(1L,f.Ledger.NextSequence); }
        private static void SequenceChanged() { var f=new Fixture(); f.Ledger.OnHasPendingCityReference=delegate { f.Ledger.NextSequence++; }; PureAssert.Throws<InvalidOperationException>(f.Prepare); PureAssert.AreEqual(0,f.Journal.RecordCount); }
        private static void ClockChanged() { var f=new Fixture(); f.Ledger.OnHasPendingCityReference=delegate { f.Clock.Tick++; }; PureAssert.Throws<InvalidOperationException>(f.Prepare); PureAssert.AreEqual(1L,f.Ledger.NextSequence); }
        private static void NegativeTick() { var f=new Fixture(); f.Clock.Tick=-1; PureAssert.Throws<InvalidOperationException>(f.Prepare); PureAssert.AreEqual(1L,f.Ledger.NextSequence); }
        private static void MoveTick() { var f=new Fixture(); f.Clock.Tick=5; f.Prepare(); PureAssert.Throws<InvalidOperationException>(f.Apply); PureAssert.AreEqual(0,f.Native.MoveCallCount); }
        private static void CommitTick() { var f=new Fixture(); f.Prepare(); f.Apply(); f.Clock.Tick=0; PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.CommitDelivery(f.Ledger,f.Clock,"actor","complete",f.Snapshot.Id); }); }
        private static void ScopeMismatch() { var f=new Fixture(); f.Prepare(); PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.Validate(new FakeSupplyDeliveryLedgerPort("other")); }); }
        private static void Historical() { var f=new Fixture(); f.Prepare(); f.Apply(); f.Commit(); f.Native.BeforeObservation=null; f.Journal.Validate(f.Ledger); }
        private static void ActiveLookup(int n)
        {
            var f=new Fixture(); f.Prepare(); string[] keys={"transfer","intent","city","entity","recipient","source","food","food"};
            Func<string,string,bool>[] funcs={f.Journal.HasActiveForTransfer,f.Journal.HasActiveForIntent,f.Journal.HasActiveForCity,f.Journal.HasActiveForEntity,f.Journal.HasActiveForNative,f.Journal.HasActiveForNative,f.Journal.HasActiveForNative,f.Journal.HasActiveForFood};
            PureAssert.IsTrue(funcs[n](keys[n],null)); PureAssert.IsFalse(funcs[n]("absent",null)); PureAssert.IsFalse(funcs[n](keys[n],f.Snapshot.Id));
        }
        private static void BlocksDisarm() { var f=new Fixture(); f.Prepare(); PureAssert.IsTrue(f.Journal.BlocksDisarm("transfer")); f.Apply(); PureAssert.IsTrue(f.Journal.BlocksDisarm("transfer")); f.Commit(); PureAssert.IsFalse(f.Journal.BlocksDisarm("transfer")); }
        private static void FaultObservation(int n)
        {
            var f=new Fixture(); f.Prepare(); var error=new InvalidOperationException("original"); f.Native.MoveException=error;
            f.Native.AfterFaultObservation=n==0 ? SupplyDeliveryTestFactory.Observation(f.Manifest,true) : n==1 ? SupplyDeliveryTestFactory.Observation(f.Manifest) : null;
            if(n==3) f.Native.FaultObserveException=new Exception("observe");
            var actual=PureAssert.Throws<InvalidOperationException>(f.Apply); PureAssert.IsTrue(object.ReferenceEquals(error,actual)); PureAssert.IsTrue(f.Journal.IsFaulted);
            var s=f.Journal.ReadSnapshots(f.Ledger)[0]; PureAssert.AreEqual(n==0 ? RationSupplyDeliveryPhase.Applied : n==1 ? RationSupplyDeliveryPhase.Prepared : RationSupplyDeliveryPhase.Unresolved,s.Phase);
            if(n>=2) PureAssert.IsTrue(!string.IsNullOrEmpty(s.FailureReason));
        }
        private static void AmbiguousMove(int n) { var f=new Fixture(); f.Prepare(); f.Native.AfterMoveObservation=Observation(f.Native.AfterMoveObservation,n==0 ? 8 : n==1 ? 5 : 12); PureAssert.Throws<InvalidOperationException>(f.Apply); PureAssert.IsTrue(f.Journal.IsFaulted); PureAssert.AreEqual(RationSupplyDeliveryPhase.Unresolved,f.Journal.ReadSnapshots(f.Ledger)[0].Phase); }
        private static void FaultBlocksWrites() { var f=new Fixture(); f.Prepare(); f.Native.MoveException=new Exception("fault"); PureAssert.Throws<Exception>(f.Apply); string id=f.Snapshot.Id; PureAssert.Throws<InvalidOperationException>(f.Prepare); PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.ApplyNativeMove(f.Ledger,f.Native,f.Clock,"actor",id); }); PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.CommitDelivery(f.Ledger,f.Clock,"actor","complete",id); }); PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.ResumePending(f.Ledger,f.Clock,"actor",id); }); PureAssert.Throws<InvalidOperationException>(delegate { RationSupplyDeliveryXmlCodec.Serialize(f.Journal); }); }
        private static void Resume(int n)
        {
            var f=new Fixture(); f.Prepare(); if(n>=2) { f.Apply(); f.Commit(); var r=f.Journal.InternalRecords[0]; r.Phase=RationSupplyDeliveryPhase.Applied; r.CommittedTick=-1; }
            string op=n<2 ? f.Snapshot.PrepareOperationId : f.Snapshot.CompleteOperationId; f.Ledger.ForceProofStage(op,n%2==0 ? SupplyDeliveryProofStage.Prepared : SupplyDeliveryProofStage.Applying);
            long seq=f.Ledger.NextSequence; int moves=f.Native.MoveCallCount; var result=f.Journal.ResumePending(f.Ledger,f.Clock,"actor",f.Snapshot.Id);
            PureAssert.AreEqual(seq,f.Ledger.NextSequence); PureAssert.AreEqual(moves,f.Native.MoveCallCount); PureAssert.AreEqual(n<2 ? RationSupplyDeliveryPhase.Prepared : RationSupplyDeliveryPhase.Committed,result.Phase); f.Journal.Validate(f.Ledger);
        }
        private static void Reconciliation() { var f=new Fixture(); f.Prepare(); f.Ledger.ForceProofStage(f.Snapshot.PrepareOperationId,SupplyDeliveryProofStage.NeedsReconciliation); PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.ResumePending(f.Ledger,f.Clock,"actor",f.Snapshot.Id); }); }
        private static void UnresolvedWrites() { var f=new Fixture(); f.Prepare(); f.Journal.InternalRecords[0].Phase=RationSupplyDeliveryPhase.Unresolved; f.Journal.InternalRecords[0].FailureReason="ambiguous"; PureAssert.Throws<InvalidOperationException>(f.Apply); PureAssert.Throws<InvalidOperationException>(f.Commit); PureAssert.IsTrue(f.Journal.BlocksDisarm("transfer")); }
        private static void Orphan(bool complete) { var f=new Fixture(); f.Prepare(); f.Ledger.AllocateAndPrepareProof("actor",(complete ? RationSupplyDeliveryJournal.CompletePrefix : RationSupplyDeliveryJournal.PreparePrefix)+"orphan","digest",null); PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.Validate(f.Ledger); }); }
        private static void ListMismatch(bool complete) { var f=new Fixture(); f.Prepare(); if(complete) { f.Apply(); f.Commit(); } string prefix=complete ? RationSupplyDeliveryJournal.CompletePrefix : RationSupplyDeliveryJournal.PreparePrefix; var p=f.Ledger.ListProofsByPrefix(prefix)[0]; var other=f.Ledger.ListProofsByPrefix(complete ? RationSupplyDeliveryJournal.PreparePrefix : RationSupplyDeliveryJournal.CompletePrefix); f.Ledger.OverrideListProofs=delegate(string x) { return x==prefix ? new List<SupplyDeliveryProofRecord> { ChangeProof(p,9) } : other; }; PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.Validate(f.Ledger); }); }
        private static void DuplicateProof(bool complete)
        {
            var f=new Fixture(); f.Prepare(); if(complete) { f.Apply(); f.Commit(); }
            var m=OtherManifest(); f.Ledger.RegisterArmedTransfer(m); var s=f.Journal.Prepare(f.Ledger,f.Clock,"other","apply2","transfer2");
            if(complete) { var native=new FakeSupplyNativePort { BeforeObservation=SupplyDeliveryTestFactory.Observation(m), AfterMoveObservation=SupplyDeliveryTestFactory.Observation(m,true) }; f.Journal.ApplyNativeMove(f.Ledger,native,f.Clock,"other",s.Id); f.Journal.CommitDelivery(f.Ledger,f.Clock,"other","complete2",s.Id); }
            string prefix=complete ? RationSupplyDeliveryJournal.CompletePrefix : RationSupplyDeliveryJournal.PreparePrefix; var list=f.Ledger.ListProofsByPrefix(prefix); var other=f.Ledger.ListProofsByPrefix(complete ? RationSupplyDeliveryJournal.PreparePrefix : RationSupplyDeliveryJournal.CompletePrefix);
            f.Ledger.OverrideListProofs=delegate(string x) { return x==prefix ? new List<SupplyDeliveryProofRecord> { list[0],list[0] } : other; };
            PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.Validate(f.Ledger); });
        }
        private static SupplyDeliverySourceManifest OtherManifest() { return new SupplyDeliverySourceManifest("scope","other","transfer2",new string('a',64),"intent2",new string('b',64),"arm2","entity2","recipient2","city2","store2","caravan2","source2",null,"animal","food2","Meal2","wood",2,3,90,0.5f,1f); }
        private static SupplyDeliverySourceManifest MakeManifest(string actor, string transfer, string intent, string entity, string native, string city, string source, string sourceEntity, string food, string kind, string stuff)
        { return new SupplyDeliverySourceManifest("scope",actor,transfer,new string('a',64),intent,new string('b',64),"arm-"+transfer,entity,native,city,"store-"+transfer,"caravan-"+transfer,source,sourceEntity,kind,food,"Meal",stuff,1,5,100,0.9f,1.6f); }
        private static void Conflict(int n)
        {
            var f=new Fixture(); f.Prepare();
            var m=MakeManifest("other",n==0 ? "transfer" : "transfer2",n==1 ? "intent" : "intent2",n==3 ? "entity" : "entity2",n==5 ? "recipient" : "recipient2",n==2 ? "city" : "city2",n==6 ? "source" : "source2",n==4 ? "entity" : null,n==7 ? "food" : "food2","person",null);
            f.Ledger.RegisterArmedTransfer(m); long seq=f.Ledger.NextSequence;
            PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.Prepare(f.Ledger,f.Clock,"other","apply2",m.TransferId); });
            PureAssert.AreEqual(seq,f.Ledger.NextSequence); PureAssert.AreEqual(1,f.Journal.RecordCount);
        }
        private static void VariantLifecycle(int n)
        {
            var f=new Fixture(); var m=MakeManifest("actor","transfer","intent","entity","recipient","city","source",(n&1)!=0 ? "source-entity" : null,"food",(n&2)!=0 ? "animal" : "person",(n&4)!=0 ? "wood" : null);
            f.Manifest=m; f.Ledger.RegisterArmedTransfer(m); f.Native.BeforeObservation=SupplyDeliveryTestFactory.Observation(m); f.Native.AfterMoveObservation=SupplyDeliveryTestFactory.Observation(m,true);
            f.Prepare(); f.Apply(); f.Commit(); PureAssert.AreEqual(m.StuffDef,f.Snapshot.Manifest.StuffDef); PureAssert.AreEqual(m.SourceEntityId,f.Snapshot.Manifest.SourceEntityId); f.Journal.Validate(f.Ledger);
        }
        private static void SubsequentCity()
        {
            var f=new Fixture(); f.Prepare(); f.Apply(); f.Commit(); var m=MakeManifest("other","transfer2","intent2","entity2","recipient2","city","source2",null,"food2","animal",null);
            f.Ledger.RegisterArmedTransfer(m); var s=f.Journal.Prepare(f.Ledger,f.Clock,"other","apply2",m.TransferId); PureAssert.AreEqual(RationSupplyDeliveryPhase.Prepared,s.Phase); f.Journal.Validate(f.Ledger);
        }
        private static void MixedRoundTrip()
        {
            var f=new Fixture(); f.Prepare(); f.Apply(); f.Commit(); var m=OtherManifest(); f.Ledger.RegisterArmedTransfer(m); f.Journal.Prepare(f.Ledger,f.Clock,"other","apply2",m.TransferId);
            string xml=RationSupplyDeliveryXmlCodec.Serialize(f.Journal); var j=RationSupplyDeliveryXmlCodec.Deserialize(xml,"scope"); PureAssert.AreEqual(2,j.RecordCount); PureAssert.AreEqual(xml,RationSupplyDeliveryXmlCodec.Serialize(j)); j.Validate(f.Ledger);
        }
        private static void ParallelDeliveries()
        {
            var f=new Fixture(); f.Prepare(); var m=OtherManifest(); f.Ledger.RegisterArmedTransfer(m); var s=f.Journal.Prepare(f.Ledger,f.Clock,"other","apply2",m.TransferId);
            var p=new FakeSupplyNativePort { BeforeObservation=SupplyDeliveryTestFactory.Observation(m), AfterMoveObservation=SupplyDeliveryTestFactory.Observation(m,true) };
            f.Journal.Validate(f.Ledger); f.Apply(); f.Journal.ApplyNativeMove(f.Ledger,p,f.Clock,"other",s.Id); f.Journal.Validate(f.Ledger);
            f.Commit(); f.Journal.CommitDelivery(f.Ledger,f.Clock,"other","complete2",s.Id); f.Journal.Validate(f.Ledger);
            PureAssert.AreEqual(1,p.MoveCallCount); PureAssert.AreEqual(2,f.Journal.RecordCount);
        }
        private static void CrossEntity()
        {
            var f=new Fixture(); var m=MakeManifest("actor","transfer","intent","entity","recipient","city","source","source-entity","food","person",null); f.Ledger.RegisterArmedTransfer(m); f.Prepare();
            PureAssert.IsTrue(f.Journal.HasActiveForEntity("source-entity")); PureAssert.IsFalse(f.Journal.HasActiveForEntity("source-entity",f.Snapshot.Id));
            var other=MakeManifest("other","transfer2","intent2","source-entity","recipient2","city2","source2",null,"food2","animal",null); f.Ledger.RegisterArmedTransfer(other);
            PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.Prepare(f.Ledger,f.Clock,"other","apply2","transfer2"); });
        }
        private static void CrossNative()
        {
            for(int i=0;i<3;i++) { var f=new Fixture(); f.Prepare(); string key=i==0 ? "recipient" : i==1 ? "source" : "food";
                var m=MakeManifest("other","transfer2","intent2","entity2","recipient2","city2",key,null,"food2","animal",null); f.Ledger.RegisterArmedTransfer(m);
                PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.Prepare(f.Ledger,f.Clock,"other","apply2","transfer2"); }); }
        }
        private static void OrphanCause(bool complete)
        {
            var f=new Fixture(); if(complete) { f.Prepare(); f.Apply(); }
            string cause=complete ? "complete" : "apply"; f.Ledger.AllocateAndPrepareProof("actor",(complete ? RationSupplyDeliveryJournal.CompletePrefix : RationSupplyDeliveryJournal.PreparePrefix)+cause,"orphan",null); long seq=f.Ledger.NextSequence;
            if(complete) PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.CommitDelivery(f.Ledger,f.Clock,"actor",cause,f.Snapshot.Id); });
            else PureAssert.Throws<InvalidOperationException>(f.Prepare); PureAssert.AreEqual(seq,f.Ledger.NextSequence);
        }
        private static void CrossCause()
        {
            var f=new Fixture(); f.Prepare(); f.Apply(); f.Commit(); var m=MakeManifest("actor","transfer2","intent2","entity2","recipient2","city2","source2",null,"food2","animal",null); f.Ledger.RegisterArmedTransfer(m);
            PureAssert.Throws<InvalidOperationException>(delegate { f.Journal.Prepare(f.Ledger,f.Clock,"actor","complete","transfer2"); });
        }
        private static void FaultTwoOwners()
        {
            var f=new Fixture(); f.Prepare(); var error=new InvalidOperationException("move failed"); f.Native.MoveException=error;
            f.Native.AfterFaultObservation=Observation(SupplyDeliveryTestFactory.Observation(f.Manifest,true),5);
            PureAssert.IsTrue(object.ReferenceEquals(error,PureAssert.Throws<InvalidOperationException>(f.Apply)));
            var s=f.Journal.ReadSnapshots(f.Ledger)[0]; PureAssert.AreEqual(RationSupplyDeliveryPhase.Unresolved,s.Phase); PureAssert.IsTrue(!string.IsNullOrEmpty(s.FailureReason)); PureAssert.IsTrue(f.Journal.IsFaulted);
        }
        private static void RoundTrip(int n)
        {
            var f=new Fixture(); f.Prepare(); if(n==1 || n==2) f.Apply(); if(n==2) f.Commit(); if(n==3) { f.Journal.InternalRecords[0].Phase=RationSupplyDeliveryPhase.Unresolved; f.Journal.InternalRecords[0].FailureReason="ambiguous"; }
            string xml=RationSupplyDeliveryXmlCodec.Serialize(f.Journal); var j=RationSupplyDeliveryXmlCodec.Deserialize(xml,"scope"); PureAssert.AreEqual(xml,RationSupplyDeliveryXmlCodec.Serialize(j)); j.Validate(f.Ledger);
        }
        private static void XmlCorruption(int n)
        {
            var f=new Fixture(); f.Prepare(); if(n!=19) { f.Apply(); f.Commit(); } else { f.Journal.InternalRecords[0].Phase=RationSupplyDeliveryPhase.Unresolved; f.Journal.InternalRecords[0].FailureReason="reason"; } string x=RationSupplyDeliveryXmlCodec.Serialize(f.Journal);
            switch(n)
            {
                case 0: x=x.Replace("RationSupplyDeliveries", "UnknownRoot"); break;
                case 1: x=x.Replace("<RationSupplyDeliveries>","<RationSupplyDeliveries bad=\"1\">"); break;
                case 2: x=x.Replace("<record>","<record bad=\"1\">"); break;
                case 3: x=x.Replace("<format>","<unknown/><format>"); break;
                case 4: x=x.Replace("<format>1</format>","<format>1</format><format>1</format>"); break;
                case 5: x=x.Replace("<format>1</format>",""); break;
                case 6: x=x.Replace("<scopeId>scope</scopeId>",""); break;
                case 7: x=x.Replace("<recordCount>1</recordCount>",""); break;
                case 8: x=x.Replace("<records>","<wrong>").Replace("</records>","</wrong>"); break;
                case 9: x=x.Replace("<manifest>","<wrong>").Replace("</manifest>","</wrong>"); break;
                case 10: x=x.Replace("<format>1</format>","<format>2</format>"); break;
                case 11: x=x.Replace("<recordCount>1</recordCount>","<recordCount>2</recordCount>"); break;
                case 12: x=x.Replace("<Phase>Committed</Phase>","<Phase>99</Phase>"); break;
                case 13: x=x.Replace("<Tile>1</Tile>","<Tile>NaN</Tile>"); break;
                case 14: x=x.Replace("<UnitNutrition>0.9</UnitNutrition>","<UnitNutrition>NaN</UnitNutrition>"); break;
                case 15: x=x.Replace("<UnitNutrition>0.9</UnitNutrition>","<UnitNutrition>Infinity</UnitNutrition>"); break;
                case 16: x=x.Replace("<RationSupplyDeliveries>","<!DOCTYPE RationSupplyDeliveries><RationSupplyDeliveries>"); break;
                case 17: x=x.Replace(f.Snapshot.PrepareDigest,new string('f',64)); break;
                case 18: x=x.Replace(f.Snapshot.CompleteDigest,new string('f',64)); break;
                case 19: x=x.Replace("<FailureReason>reason</FailureReason>",""); break;
                case 20: x=x.Replace("<Phase>Committed</Phase>","<FailureReason>bad</FailureReason><Phase>Committed</Phase>"); break;
            }
            bool rejected=false;
            try { var j=RationSupplyDeliveryXmlCodec.Deserialize(x,n==6 ? "scope" : null); j.Validate(f.Ledger); }
            catch(Exception) { rejected=true; }
            PureAssert.IsTrue(rejected);
        }
    }
}
