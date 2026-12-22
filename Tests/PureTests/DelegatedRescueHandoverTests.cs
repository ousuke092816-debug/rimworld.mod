using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class DelegatedRescueHandoverTests
    {
        static void Reject(Action a) { PureAssert.Throws<Exception>(a); }
        static DelegatedRescueHandoverEngine Engine() { var e=new DelegatedRescueHandoverEngine("scope","site",5); e.RegisterOriginalCustody("r","orig","entity","native","Name",false,40,1); e.RecordOriginalCaravanLoss("proof","orig",2,"lost"); return e; }
        static RescueCaravanCandidate Candidate(string id="rescue", int tile=5, bool stopped=true, bool owned=true, int escorts=1, int slots=3, float mass=120, int conflicts=0) { return new RescueCaravanCandidate(id,"player",owned,tile,stopped,escorts,slots,mass,conflicts,3); }
        static RescueHandoverRecord Prepare(DelegatedRescueHandoverEngine e) { return e.PrepareHandover("h","prep","r","proof",Candidate(),false,3,"actor"); }
        static DelegatedRescueHandoverEngine Phase(RescueHandoverPhase phase) { var e=Engine(); Prepare(e); if(phase==RescueHandoverPhase.Applied || phase==RescueHandoverPhase.Committed) e.MarkApplied("h",4,"actor","apply"); if(phase==RescueHandoverPhase.Unresolved) e.MarkUnresolved("h",4,"actor","uncertain"); if(phase==RescueHandoverPhase.Committed) e.CommitHandover("h",5,"actor","commit"); if(phase==RescueHandoverPhase.Cancelled) e.CancelPreparedHandover("h",4,"actor","cancel"); return e; }
        static RescueEligibilityReport Eval(ImmutableCustodyReceipt r, OriginalCaravanLossProof p, RescueCaravanCandidate c, bool corpse=false, IEnumerable<SupplyTransferLockKey> locks=null, TransportConflictProbe probe=null, bool life=false, string fault="") { return RescueCaravanEligibilityEvaluator.Evaluate(r,p,c,corpse,locks,probe,life,fault); }
        static ImmutableCustodyReceipt Receipt(RescueCustodyStatus status=RescueCustodyStatus.ActiveAlive, bool animal=false) { return new ImmutableCustodyReceipt("r","scope","site",5,"orig","entity","native","Name",animal,40,1,status); }
        static OriginalCaravanLossProof Proof(bool confirmed=true, string caravan="orig", string site="site", int tile=5) { return new OriginalCaravanLossProof("proof",caravan,site,tile,2,"lost",confirmed); }
        static void Failure(RescueEligibilityReport r, RescueEligibilityFailure f) { PureAssert.IsFalse(r.IsEligible); PureAssert.IsTrue(r.Failures.Contains(f)); }
        static XmlDocument Doc(DelegatedRescueHandoverEngine e) { var d=new XmlDocument(); d.LoadXml(DelegatedRescueHandoverXmlCodec.ExportXml(e)); return d; }
        static XmlElement Node(XmlDocument d,string name) { return (XmlElement)d.GetElementsByTagName(name)[0]; }
        static void Seal(XmlDocument d) { var r=d.DocumentElement; r.RemoveAttribute("StateDigest"); r.SetAttribute("StateDigest",RescueModelUtility.Digest("InheritanceRescueStateV1",r.OuterXml)); }
        static void RehashEntry(XmlElement e) { var h=new RescueHandoverHistoryEntry(Int32.Parse(e.GetAttribute("Sequence")),e.GetAttribute("HandoverId"),e.GetAttribute("FromPhase"),(RescueHandoverPhase)Enum.Parse(typeof(RescueHandoverPhase),e.GetAttribute("ToPhase")),Int32.Parse(e.GetAttribute("Tick")),e.GetAttribute("Actor"),e.GetAttribute("CauseKey"),e.GetAttribute("Note"),e.GetAttribute("PreviousEntryHash")); e.SetAttribute("EntryHash",h.EntryHash); }
        static void RoundTrip(DelegatedRescueHandoverEngine e) { string x=DelegatedRescueHandoverXmlCodec.ExportXml(e); var copy=DelegatedRescueHandoverXmlCodec.ImportXml(x); PureAssert.AreEqual(x,DelegatedRescueHandoverXmlCodec.ExportXml(copy)); PureAssert.AreEqual(0,copy.VerifyIntegrity().Count); }
        public static void Register(TestSuiteRunner runner)
        {
            Action<string,Action> add=delegate(string n,Action a) { runner.Add("rescue-handover/"+n,a); };
            add("register-human",delegate { var r=Engine().GetReceipt("r"); PureAssert.AreEqual(RescueCustodyStatus.ActiveAlive,r.Status); PureAssert.IsFalse(r.IsAnimal); });
            add("register-animal",delegate { var e=Engine(); var r=e.RegisterOriginalCustody("r2","orig","e2","n2","Animal",true,12,1); PureAssert.IsTrue(r.IsAnimal); });
            add("register-deceased",delegate { var e=Engine(); PureAssert.AreEqual(RescueCustodyStatus.DeceasedCorpse,e.RegisterOriginalCustody("r2","orig","e2","n2","Corpse",false,0,1,true).Status); });
            add("register-duplicate-id",delegate { var e=Engine(); Reject(delegate { e.RegisterOriginalCustody("r","orig","e2","n2","N",false,1,1); }); });
            add("register-duplicate-entity",delegate { var e=Engine(); Reject(delegate { e.RegisterOriginalCustody("r2","orig","entity","n2","N",false,1,1); }); });
            add("register-duplicate-native",delegate { var e=Engine(); Reject(delegate { e.RegisterOriginalCustody("r2","orig","e2","native","N",false,1,1); }); });
            string[] invalidTokens={null,""," "," leading","trailing ","a\nb","a\tb","a\0b"};
            for(int i=0;i<invalidTokens.Length;i++) { int j=i; add("invalid-receipt-token-"+j,delegate { Reject(delegate { new ImmutableCustodyReceipt(invalidTokens[j],"s","site",0,"o","e","n","N",false,1,0,RescueCustodyStatus.ActiveAlive); }); }); }
            for(int i=0;i<7;i++) { int j=i; add("invalid-field-token-"+j,delegate { string[] a={"r","scope","site","orig","entity","native","name"}; a[j]=" bad"; Reject(delegate { new ImmutableCustodyReceipt(a[0],a[1],a[2],0,a[3],a[4],a[5],a[6],false,1,0,RescueCustodyStatus.ActiveAlive); }); }); }
            float[] invalidMass={-1,Single.NaN,Single.PositiveInfinity,Single.NegativeInfinity};
            for(int i=0;i<invalidMass.Length;i++) { int j=i; add("invalid-mass-"+j,delegate { Reject(delegate { new ImmutableCustodyReceipt("r","s","site",0,"o","e","n","N",false,invalidMass[j],0,RescueCustodyStatus.ActiveAlive); }); }); }
            add("invalid-tile",delegate { Reject(delegate { new DelegatedRescueHandoverEngine("s","site",-1); }); });
            add("invalid-tick",delegate { Reject(delegate { Engine().RegisterOriginalCustody("r2","orig","e2","n2","N",false,1,-1); }); });
            add("digest-deterministic-and-status-independent",delegate { PureAssert.AreEqual(Receipt().HistoricalLinkDigest,Receipt(RescueCustodyStatus.DeceasedCorpse).HistoricalLinkDigest); PureAssert.AreEqual(64,Receipt().HistoricalLinkDigest.Length); });
            add("digest-immutable-alive-handover",delegate { var e=Engine(); var before=e.GetReceipt("r"); string d=before.HistoricalLinkDigest; Prepare(e); PureAssert.AreEqual(d,e.GetReceipt("r").HistoricalLinkDigest); e.MarkApplied("h",4,"actor","apply"); PureAssert.AreEqual(d,e.GetReceipt("r").HistoricalLinkDigest); e.CommitHandover("h",5,"actor","commit"); var after=e.GetReceipt("r"); PureAssert.AreEqual(d,after.HistoricalLinkDigest); PureAssert.AreEqual("orig",after.OriginalCaravanId); PureAssert.AreEqual("r",after.ReceiptId); PureAssert.AreEqual(RescueCustodyStatus.ActiveAlive,before.Status); });
            add("digest-immutable-corpse-handover",delegate { var e=Engine(); string d=e.GetReceipt("r").HistoricalLinkDigest; e.MarkCustodyDeceased("r",2,"death"); PureAssert.AreEqual(d,e.GetReceipt("r").HistoricalLinkDigest); e.PrepareHandover("h","prep","r","proof",Candidate(),true,3,"actor"); e.MarkApplied("h",4,"actor","apply"); e.CommitHandover("h",5,"actor","commit"); PureAssert.AreEqual(d,e.GetReceipt("r").HistoricalLinkDigest); PureAssert.AreEqual("orig",e.GetReceipt("r").OriginalCaravanId); PureAssert.AreEqual("r",e.GetReceipt("r").ReceiptId); });
            add("death-replay",delegate { var e=Engine(); var a=e.MarkCustodyDeceased("r",2,"death"); PureAssert.AreEqual(a,e.MarkCustodyDeceased("r",2,"death")); });
            add("death-new-cause-rejected",delegate { var e=Engine(); e.MarkCustodyDeceased("r",2,"death"); Reject(delegate { e.MarkCustodyDeceased("r",3,"other"); }); });
            add("death-cause-other-entity",delegate { var e=Engine(); e.RegisterOriginalCustody("r2","orig","e2","n2","N",false,1,1); e.MarkCustodyDeceased("r",2,"death"); Reject(delegate { e.MarkCustodyDeceased("r2",2,"death"); }); });
            add("death-before-registration",delegate { var e=Engine(); Reject(delegate { e.MarkCustodyDeceased("r",0,"death"); }); });
            add("death-while-locked",delegate { var e=Phase(RescueHandoverPhase.Prepared); Reject(delegate { e.MarkCustodyDeceased("r",4,"death"); }); });
            add("death-after-handover",delegate { var e=Phase(RescueHandoverPhase.Committed); Reject(delegate { e.MarkCustodyDeceased("r",6,"death"); }); });
            add("proof-replay",delegate { var e=Engine(); PureAssert.AreEqual(e.GetLossProof("proof"),e.RecordOriginalCaravanLoss("proof","orig",2,"lost")); });
            add("proof-conflict-caravan",delegate { var e=Engine(); Reject(delegate { e.RecordOriginalCaravanLoss("proof","other",2,"lost"); }); });
            add("proof-conflict-tick",delegate { var e=Engine(); Reject(delegate { e.RecordOriginalCaravanLoss("proof","orig",3,"lost"); }); });
            add("proof-conflict-reason",delegate { var e=Engine(); Reject(delegate { e.RecordOriginalCaravanLoss("proof","orig",2,"other"); }); });
            add("eligible",delegate { var r=Eval(Receipt(),Proof(),Candidate()); PureAssert.IsTrue(r.IsEligible); PureAssert.AreEqual(80f,r.RemainingCapacityAfterKg); PureAssert.AreEqual(2,r.RemainingSlotsAfter); });
            var failures=new KeyValuePair<string,Func<RescueEligibilityReport>>[] {
                new KeyValuePair<string,Func<RescueEligibilityReport>>("missing-proof",delegate { return Eval(Receipt(),null,Candidate()); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("unconfirmed-proof",delegate { return Eval(Receipt(),Proof(false),Candidate()); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("proof-caravan",delegate { return Eval(Receipt(),Proof(true,"other"),Candidate()); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("proof-site",delegate { return Eval(Receipt(),Proof(true,"orig","other"),Candidate()); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("proof-tile",delegate { return Eval(Receipt(),Proof(true,"orig","site",6),Candidate()); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("tile",delegate { return Eval(Receipt(),Proof(),Candidate(tile:6)); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("moving",delegate { return Eval(Receipt(),Proof(),Candidate(stopped:false)); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("ownership",delegate { return Eval(Receipt(),Proof(),Candidate(owned:false)); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("escort",delegate { return Eval(Receipt(),Proof(),Candidate(escorts:0)); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("capacity",delegate { return Eval(Receipt(),Proof(),Candidate(mass:39)); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("slots",delegate { return Eval(Receipt(),Proof(),Candidate(slots:0)); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("lock-count",delegate { return Eval(Receipt(),Proof(),Candidate(conflicts:1)); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("life-lock",delegate { return Eval(Receipt(),Proof(),Candidate(),life:true); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("predicate-lock",delegate { var l=new SupplyTransferLockKey("x","y","site","other",null,null,null,null,true); return Eval(Receipt(),Proof(),Candidate(),locks:new[]{l},probe:new TransportConflictProbe("site",null,null,null)); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("handed-over",delegate { return Eval(Receipt(RescueCustodyStatus.HandedOver),Proof(),Candidate()); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("returned",delegate { return Eval(Receipt(RescueCustodyStatus.ReturnedToOriginal),Proof(),Candidate()); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("alive-as-corpse",delegate { return Eval(Receipt(),Proof(),Candidate(),true); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("corpse-as-alive",delegate { return Eval(Receipt(RescueCustodyStatus.DeceasedCorpse),Proof(),Candidate()); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("same-caravan",delegate { return Eval(Receipt(),Proof(),Candidate(id:"orig")); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("null-receipt",delegate { return Eval(null,Proof(),Candidate()); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("null-candidate",delegate { return Eval(Receipt(),Proof(),null); }),
                new KeyValuePair<string,Func<RescueEligibilityReport>>("fault",delegate { return Eval(Receipt(),Proof(),Candidate(),fault:"damaged"); }) };
            RescueEligibilityFailure[] codes={RescueEligibilityFailure.OriginalCaravanStillReachable,RescueEligibilityFailure.OriginalCaravanStillReachable,RescueEligibilityFailure.OriginalCaravanStillReachable,RescueEligibilityFailure.OriginalCaravanStillReachable,RescueEligibilityFailure.OriginalCaravanStillReachable,RescueEligibilityFailure.DifferentTile,RescueEligibilityFailure.RescueCaravanMoving,RescueEligibilityFailure.NotPlayerOwned,RescueEligibilityFailure.MissingHumanEscort,RescueEligibilityFailure.InsufficientCarryCapacity,RescueEligibilityFailure.ExceedsPassengerLimit,RescueEligibilityFailure.ActiveLockConflict,RescueEligibilityFailure.ActiveLockConflict,RescueEligibilityFailure.ActiveLockConflict,RescueEligibilityFailure.ResidentAlreadyHandedOver,RescueEligibilityFailure.ResidentAlreadyHandedOver,RescueEligibilityFailure.CorpseFlagMismatch,RescueEligibilityFailure.CorpseFlagMismatch,RescueEligibilityFailure.RescueCaravanSameAsOriginal,RescueEligibilityFailure.InvalidArgument,RescueEligibilityFailure.InvalidArgument,RescueEligibilityFailure.EngineFaulted};
            for(int i=0;i<failures.Length;i++) { int j=i; add("eligibility-"+failures[j].Key,delegate { Failure(failures[j].Value(),codes[j]); }); }
            add("animal-needs-escort",delegate { Failure(Eval(Receipt(animal:true),Proof(),Candidate(escorts:0)),RescueEligibilityFailure.MissingHumanEscort); });
            add("animal-needs-slot",delegate { Failure(Eval(Receipt(animal:true),Proof(),Candidate(slots:0)),RescueEligibilityFailure.ExceedsPassengerLimit); });
            add("corpse-no-slot-needed",delegate { var r=Eval(Receipt(RescueCustodyStatus.DeceasedCorpse),Proof(),Candidate(slots:0,mass:40),true); PureAssert.IsTrue(r.IsEligible); PureAssert.AreEqual(0,r.RemainingSlotsAfter); PureAssert.AreEqual(0f,r.RemainingCapacityAfterKg); });
            add("corpse-needs-escort",delegate { Failure(Eval(Receipt(RescueCustodyStatus.DeceasedCorpse),Proof(),Candidate(escorts:0),true),RescueEligibilityFailure.MissingHumanEscort); });
            add("corpse-needs-capacity",delegate { Failure(Eval(Receipt(RescueCustodyStatus.DeceasedCorpse),Proof(),Candidate(mass:39),true),RescueEligibilityFailure.InsufficientCarryCapacity); });
            RescueHandoverPhase[] phases={RescueHandoverPhase.Prepared,RescueHandoverPhase.Applied,RescueHandoverPhase.Unresolved,RescueHandoverPhase.Committed,RescueHandoverPhase.Cancelled};
            for(int i=0;i<phases.Length;i++) { int j=i; add("xml-roundtrip-"+phases[j],delegate { RoundTrip(Phase(phases[j])); }); add("integrity-"+phases[j],delegate { PureAssert.AreEqual(0,Phase(phases[j]).VerifyIntegrity().Count); }); }
            add("happy-path-counts-locks",delegate { var e=Phase(RescueHandoverPhase.Prepared); PureAssert.AreEqual(1,e.ActiveHandoverCount); PureAssert.AreEqual(1,e.QueryActiveLockKeys().Count); e.MarkApplied("h",4,"actor","apply"); e.CommitHandover("h",5,"actor","commit"); PureAssert.AreEqual(1,e.TotalHandoversCommitted); PureAssert.AreEqual(0,e.ActiveHandoverCount); PureAssert.AreEqual(0,e.QueryActiveLockKeys().Count); });
            add("prepared-unresolved-commit",delegate { var e=Phase(RescueHandoverPhase.Unresolved); e.CommitHandover("h",5,"actor","commit"); PureAssert.AreEqual(RescueHandoverPhase.Committed,e.GetHandover("h").Phase); RoundTrip(e); });
            add("applied-unresolved-commit",delegate { var e=Phase(RescueHandoverPhase.Applied); e.MarkUnresolved("h",5,"actor","uncertain"); e.CommitHandover("h",6,"actor","commit"); PureAssert.AreEqual(1,e.TotalHandoversCommitted); RoundTrip(e); });
            foreach(var p in new[]{RescueHandoverPhase.Applied,RescueHandoverPhase.Unresolved,RescueHandoverPhase.Committed}) { var phase=p; add("cancel-reject-"+phase,delegate { var e=Phase(phase); Reject(delegate { e.CancelPreparedHandover("h",8,"actor","cancel"); }); }); }
            add("cancel-replay",delegate { var e=Phase(RescueHandoverPhase.Cancelled); PureAssert.AreEqual(RescueHandoverPhase.Cancelled,e.CancelPreparedHandover("h",5,"actor","cancel").Phase); });
            add("backwards-apply",delegate { var e=Phase(RescueHandoverPhase.Prepared); Reject(delegate { e.MarkApplied("h",2,"actor","apply"); }); });
            add("backwards-unresolved",delegate { var e=Phase(RescueHandoverPhase.Prepared); Reject(delegate { e.MarkUnresolved("h",2,"actor","uncertain"); }); });
            add("backwards-cancel",delegate { var e=Phase(RescueHandoverPhase.Prepared); Reject(delegate { e.CancelPreparedHandover("h",2,"actor","cancel"); }); });
            add("backwards-commit",delegate { var e=Phase(RescueHandoverPhase.Applied); Reject(delegate { e.CommitHandover("h",3,"actor","commit"); }); });
            add("prepare-replay",delegate { var e=Phase(RescueHandoverPhase.Prepared); PureAssert.AreEqual(e.GetHandover("h"),Prepare(e)); PureAssert.AreEqual(1,e.History.Count); });
            add("prepare-conflicting-cause",delegate { var e=Phase(RescueHandoverPhase.Prepared); Reject(delegate { e.PrepareHandover("other","prep","r","proof",Candidate(),false,3,"actor"); }); });
            add("prepare-conflicting-parameters",delegate { var e=Phase(RescueHandoverPhase.Prepared); Reject(delegate { e.PrepareHandover("h","prep","r","proof",Candidate(id:"other"),false,3,"actor"); }); });
            add("apply-replay",delegate { var e=Phase(RescueHandoverPhase.Applied); e.MarkApplied("h",4,"actor","apply"); PureAssert.AreEqual(2,e.History.Count); });
            add("apply-conflict",delegate { var e=Phase(RescueHandoverPhase.Applied); Reject(delegate { e.MarkApplied("h",5,"actor","other"); }); });
            add("commit-replay",delegate { var e=Phase(RescueHandoverPhase.Committed); e.CommitHandover("h",5,"actor","commit"); PureAssert.AreEqual(1,e.TotalHandoversCommitted); PureAssert.AreEqual(3,e.History.Count); });
            add("commit-conflict",delegate { var e=Phase(RescueHandoverPhase.Committed); Reject(delegate { e.CommitHandover("h",6,"actor","other"); }); });
            add("cross-operation-cause",delegate { var e=Phase(RescueHandoverPhase.Prepared); Reject(delegate { e.MarkApplied("h",4,"actor","prep"); }); });
            add("reload-replay",delegate { var e=DelegatedRescueHandoverXmlCodec.ImportXml(DelegatedRescueHandoverXmlCodec.ExportXml(Phase(RescueHandoverPhase.Committed))); Prepare(e); e.MarkApplied("h",4,"actor","apply"); e.CommitHandover("h",5,"actor","commit"); PureAssert.AreEqual(1,e.TotalHandoversCommitted); PureAssert.AreEqual(3,e.History.Count); });
            foreach(var p in phases) { var phase=p; add("lock-interoperability-"+phase,delegate { var e=Phase(phase); var probe=new TransportConflictProbe(null,null,new[]{"entity"},null); PureAssert.AreEqual(phase==RescueHandoverPhase.Prepared || phase==RescueHandoverPhase.Applied || phase==RescueHandoverPhase.Unresolved,SupplyTransferConflictPredicate.AnyConflict(e.QueryActiveLockKeys(),probe)); }); }
            add("fault-fail-closed",delegate { var e=Phase(RescueHandoverPhase.Prepared); e.history.Clear(); PureAssert.IsTrue(e.VerifyIntegrity().Count>0); PureAssert.IsTrue(e.IsFaulted); Reject(delegate { e.MarkApplied("h",4,"actor","apply"); }); Reject(delegate { DelegatedRescueHandoverXmlCodec.ExportXml(e); }); });
            foreach(var p in new[]{RescueHandoverPhase.Prepared,RescueHandoverPhase.Applied,RescueHandoverPhase.Unresolved}) { var phase=p; add("reserved-capacity-"+phase,delegate { var e=Engine(); e.RegisterOriginalCustody("r2","orig","e2","n2","N2",false,40,1); e.RegisterOriginalCustody("r3","orig","e3","n3","N3",false,40,1); var c=Candidate(mass:100,slots:3); e.PrepareHandover("h","p1","r","proof",c,false,3,"actor"); e.PrepareHandover("h2","p2","r2","proof",c,false,3,"actor"); if(phase==RescueHandoverPhase.Applied) e.MarkApplied("h",4,"actor","a1"); if(phase==RescueHandoverPhase.Unresolved) e.MarkUnresolved("h",4,"actor","uncertain"); Reject(delegate { e.PrepareHandover("h3","p3","r3","proof",c,false,5,"actor"); }); }); }
            add("reserved-slots",delegate { var e=Engine(); e.RegisterOriginalCustody("r2","orig","e2","n2","N2",false,40,1); e.RegisterOriginalCustody("r3","orig","e3","n3","N3",false,40,1); var c=Candidate(mass:200,slots:2); e.PrepareHandover("h","p1","r","proof",c,false,3,"actor"); e.PrepareHandover("h2","p2","r2","proof",c,false,3,"actor"); Reject(delegate { e.PrepareHandover("h3","p3","r3","proof",c,false,3,"actor"); }); e.CancelPreparedHandover("h",4,"actor","cancel"); e.PrepareHandover("h3","p3","r3","proof",c,false,5,"actor"); PureAssert.AreEqual(2,e.ActiveHandoverCount); });
            add("cancel-frees-reserved-mass",delegate { var e=Engine(); e.RegisterOriginalCustody("r2","orig","e2","n2","N2",false,40,1); e.RegisterOriginalCustody("r3","orig","e3","n3","N3",false,40,1); var c=Candidate(mass:80,slots:5); e.PrepareHandover("h","p1","r","proof",c,false,3,"actor"); e.PrepareHandover("h2","p2","r2","proof",c,false,3,"actor"); Reject(delegate { e.PrepareHandover("h3","p3","r3","proof",c,false,3,"actor"); }); e.CancelPreparedHandover("h",4,"actor","cancel"); e.PrepareHandover("h3","p3","r3","proof",c,false,5,"actor"); PureAssert.AreEqual(2,e.ActiveHandoverCount); });
            add("xml-multiple-caravans-and-corpse",delegate { var e=Engine(); e.RegisterOriginalCustody("r2","orig2","e2","n2","N2",true,30,1,true); e.RecordOriginalCaravanLoss("p2","orig2",2,"lost"); e.PrepareHandover("h","p1","r","proof",Candidate(),false,3,"actor"); e.PrepareHandover("h2","p2cause","r2","p2",Candidate(id:"rescue2",slots:0),true,3,"actor"); RoundTrip(e); });
            add("xml-null",delegate { Reject(delegate { DelegatedRescueHandoverXmlCodec.ImportXml(null); }); });
            add("xml-empty",delegate { Reject(delegate { DelegatedRescueHandoverXmlCodec.ImportXml(""); }); });
            add("xml-malformed",delegate { Reject(delegate { DelegatedRescueHandoverXmlCodec.ImportXml("<broken"); }); });
            add("xml-dtd",delegate { Reject(delegate { DelegatedRescueHandoverXmlCodec.ImportXml("<!DOCTYPE x [<!ENTITY a 'b'>]><x>&a;</x>"); }); });
            Action<XmlDocument>[] edits={
                d=>d.ReplaceChild(d.CreateElement("wrong"),d.DocumentElement),
                d=>d.DocumentElement.SetAttribute("Version","2"),
                d=>d.DocumentElement.SetAttribute("extra","x"),
                d=>d.DocumentElement.RemoveAttribute("ScopeId"),
                d=>d.DocumentElement.AppendChild(d.CreateElement("Extra")),
                d=>d.DocumentElement.RemoveChild(Node(d,"Receipts")),
                d=>Node(d,"Receipt").SetAttribute("extra","x"),
                d=>Node(d,"Receipt").RemoveAttribute("NativeId"),
                d=>Node(d,"Receipt").AppendChild(d.CreateElement("extra")),
                d=>Node(d,"Receipt").SetAttribute("Status","Bogus"),
                d=>Node(d,"Receipt").SetAttribute("RegisteredTick","x"),
                d=>Node(d,"Receipt").SetAttribute("RegisteredTick","-1"),
                d=>Node(d,"Receipt").SetAttribute("MassKg","bad"),
                d=>Node(d,"Receipt").SetAttribute("MassKg","-1"),
                d=>Node(d,"Receipt").SetAttribute("MassKg","NaN"),
                d=>Node(d,"Receipt").SetAttribute("IsAnimal","True"),
                d=>Node(d,"Receipt").SetAttribute("HistoricalLinkDigest","bad"),
                d=>Node(d,"Handover").SetAttribute("ManifestDigest","bad"),
                d=>Node(d,"Handover").SetAttribute("ChainHash","bad"),
                d=>Node(d,"Entry").SetAttribute("EntryHash","bad"),
                d=>Node(d,"Receipt").SetAttribute("OriginalCaravanId","other"),
                d=>Node(d,"Handover").SetAttribute("RescueCaravanId","other"),
                d=>{ var e=Node(d,"Entry"); e.SetAttribute("Sequence","2"); RehashEntry(e); },
                d=>{ var e=Node(d,"Entry"); e.SetAttribute("PreviousEntryHash","bad"); RehashEntry(e); },
                d=>Node(d,"Receipts").AppendChild(Node(d,"Receipt").CloneNode(true)),
                d=>Node(d,"Handovers").AppendChild(Node(d,"Handover").CloneNode(true)),
                d=>Node(d,"Receipt").SetAttribute("Status","HandedOver"),
                d=>Node(d,"Handover").SetAttribute("Phase","Committed"),
                d=>Node(d,"Proof").SetAttribute("IsConfirmedLost","false"),
                d=>Node(d,"Handover").SetAttribute("RequestedTick","-1"),
                d=>Node(d,"Entry").SetAttribute("Tick","-1"),
                d=>Node(d,"Entry").SetAttribute("ToPhase","Unknown") };
            for(int i=0;i<edits.Length;i++) { int j=i; add("xml-corruption-"+j,delegate { var d=Doc(Phase(RescueHandoverPhase.Prepared)); edits[j](d); if(j!=0 && j!=2 && j!=3) Seal(d); Reject(delegate { DelegatedRescueHandoverXmlCodec.ImportXml(d.OuterXml); }); }); }
            add("xml-state-digest",delegate { var d=Doc(Phase(RescueHandoverPhase.Prepared)); d.DocumentElement.SetAttribute("StateDigest","bad"); Reject(delegate { DelegatedRescueHandoverXmlCodec.ImportXml(d.OuterXml); }); });
            add("xml-committed-status-mismatch",delegate { var d=Doc(Phase(RescueHandoverPhase.Committed)); Node(d,"Receipt").SetAttribute("Status","ActiveAlive"); Seal(d); Reject(delegate { DelegatedRescueHandoverXmlCodec.ImportXml(d.OuterXml); }); });
        }
    }
}
