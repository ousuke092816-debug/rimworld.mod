using System;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class SpentWitnessRetirementTests
    {
        static void Reject(Action action) { PureAssert.Throws<Exception>(action); }
        static SpentFoodWitnessEntry W(string id, SpentWitnessSourceStage stage = SpentWitnessSourceStage.Committed, bool proof = true, bool owned = true, bool released = false, string stuff = "", int count = 2, float nutrition = 0.5f, string thing = null)
        { return new SpentFoodWitnessEntry(id,"ration","first","second","identity",0,"food",thing ?? "thing-"+id,count,"Meal",stuff,100,nutrition,stage,proof,owned,released); }
        static SpentWitnessRetirementEngine E(params string[] ids) { var e=new SpentWitnessRetirementEngine("scope"); foreach(string id in ids) e.RegisterWitness(W(id)); return e; }
        static RetirementBatchRecord Prep(SpentWitnessRetirementEngine e, params string[] ids) { return e.PrepareBatch("batch","actor","prepare",ids,10); }
        static RetirementBatchRecord Apply(SpentWitnessRetirementEngine e, DestroyObservationOutcome outcome = DestroyObservationOutcome.VerifiedDestroyedAndRemoved)
        { var o=new Dictionary<string,DestroyObservationOutcome>(); var d=new Dictionary<string,string>(); foreach(var t in e.Batches[0].TargetRows) { o.Add(t.WitnessRowId,outcome); d.Add(t.WitnessRowId,"failure"); } return e.RecordDestroyObservationsAndAdvance("batch","actor","apply",o,d,11); }
        static SpentWitnessRetirementEngine State(int state)
        { var e=E("a","b"); if(state>0) Prep(e,"a","b"); if(state>1) Apply(e,state==4?DestroyObservationOutcome.MissingAfterCallbackException:DestroyObservationOutcome.VerifiedDestroyedAndRemoved); if(state==3) e.CommitBatch("batch","actor","commit",12); return e; }
        static XmlDocument Doc(SpentWitnessRetirementEngine e) { var d=new XmlDocument(); d.LoadXml(SpentWitnessRetirementXmlCodec.ExportXml(e)); return d; }
        static XmlElement Node(XmlDocument d,string name) { return (XmlElement)d.GetElementsByTagName(name)[0]; }
        static void Seal(XmlDocument d) { var r=d.DocumentElement; r.RemoveAttribute("StateDigest"); byte[] hash; using(var sha=SHA256.Create()) hash=sha.ComputeHash(Encoding.UTF8.GetBytes(r.OuterXml)); var b=new StringBuilder(); foreach(byte x in hash) b.Append(x.ToString("x2")); r.SetAttribute("StateDigest",b.ToString()); }
        static void Round(SpentWitnessRetirementEngine e) { string x=SpentWitnessRetirementXmlCodec.ExportXml(e); var copy=SpentWitnessRetirementXmlCodec.ImportXml(x); PureAssert.AreEqual(x,SpentWitnessRetirementXmlCodec.ExportXml(copy)); PureAssert.AreEqual(0,copy.VerifyIntegrity().Count); }
        static void Corrupt(SpentWitnessRetirementEngine e, Action<XmlDocument> change) { var d=Doc(e); change(d); Seal(d); Reject(delegate { SpentWitnessRetirementXmlCodec.ImportXml(d.OuterXml); }); }
        static bool Has(SpentWitnessConservationReport r,string s) { foreach(string v in r.Violations) if(v.Contains(s)) return true; return false; }
        public static void Register(TestSuiteRunner runner)
        {
            Action<string,Action> add=delegate(string n,Action a) { runner.Add("spent-retirement/"+n,a); };
            add("digest-deterministic",delegate { PureAssert.AreEqual(W("a").RowIdentityDigest,W("a").RowIdentityDigest); PureAssert.AreEqual(64,W("a").RowIdentityDigest.Length); PureAssert.AreNotEqual(W("a").RowIdentityDigest,W("b").RowIdentityDigest); });
            add("properties-private-setters",delegate { foreach(PropertyInfo p in typeof(SpentFoodWitnessEntry).GetProperties()) PureAssert.IsFalse(p.GetSetMethod()!=null); });
            add("valid-stuff",delegate { PureAssert.AreEqual("Steel",W("a",stuff:"Steel").StuffDefName); PureAssert.AreEqual("",W("a").StuffDefName); });
            string[] bad={null,""," "," x","x ","a b","a\tb","a\nb","a\0b"};
            for(int i=0;i<bad.Length;i++) { int j=i; add("row-token-"+i,delegate { Reject(delegate { W(bad[j]); }); }); }
            for(int i=0;i<8;i++) { int j=i; add("token-field-"+i,delegate { string[] s={"row","ration","first","second","identity","food","thing","Meal"}; s[j]="bad value"; Reject(delegate { new SpentFoodWitnessEntry(s[0],s[1],s[2],s[3],s[4],0,s[5],s[6],1,s[7],"",0,1,SpentWitnessSourceStage.Committed,true,true,false); }); }); }
            foreach(string value in new string[]{null," Steel","Steel "," "}) { string v=value; add("stuff-invalid-"+(v??"null"),delegate { Reject(delegate { W("a",stuff:v); }); }); }
            foreach(float value in new float[]{0,-1,Single.NaN,Single.PositiveInfinity,Single.NegativeInfinity}) { float v=value; add("nutrition-invalid-"+v,delegate { Reject(delegate { W("a",nutrition:v); }); }); }
            foreach(int value in new int[]{0,-1}) { int v=value; add("count-invalid-"+v,delegate { Reject(delegate { W("a",count:v); }); }); }
            add("row-index-negative",delegate { Reject(delegate { new SpentFoodWitnessEntry("a","r","f","s","i",-1,"o","t",1,"f","",0,1,SpentWitnessSourceStage.Committed,true,true,false); }); });
            add("hitpoints-negative",delegate { Reject(delegate { new SpentFoodWitnessEntry("a","r","f","s","i",0,"o","t",1,"f","",-1,1,SpentWitnessSourceStage.Committed,true,true,false); }); });
            add("stage-invalid",delegate { Reject(delegate { W("a",(SpentWitnessSourceStage)99); }); });
            foreach(int value in new int[]{-1,0,129,1000}) { int v=value; add("cap-invalid-"+v,delegate { Reject(delegate { new SpentWitnessRetirementEngine("scope",CoreSchemaMigrationVersion.Core8Retirement,v); }); }); }
            add("schema-invalid",delegate { Reject(delegate { new SpentWitnessRetirementEngine("scope",(CoreSchemaMigrationVersion)9); }); });
            add("migration-clean",delegate { var e=SpentWitnessRetirementEngine.MigrateFromCore7("scope",new[]{W("a"),W("b")},false); PureAssert.AreEqual(CoreSchemaMigrationVersion.Core8Retirement,e.SchemaVersion); PureAssert.AreEqual(2,e.Witnesses.Count); PureAssert.AreEqual(0,e.Batches.Count+e.CompactIndex.Count+e.RetentionHolds.Count+e.UsedCauses.Count); });
            add("migration-existing-data",delegate { Reject(delegate { SpentWitnessRetirementEngine.MigrateFromCore7("scope",new[]{W("a")},true); }); });
            add("migration-null",delegate { Reject(delegate { SpentWitnessRetirementEngine.MigrateFromCore7("scope",null,false); }); });
            add("migration-null-entry",delegate { Reject(delegate { SpentWitnessRetirementEngine.MigrateFromCore7("scope",new SpentFoodWitnessEntry[]{null},false); }); });
            add("migration-duplicate-row",delegate { Reject(delegate { SpentWitnessRetirementEngine.MigrateFromCore7("scope",new[]{W("a"),W("a",thing:"other")},false); }); });
            add("migration-duplicate-thing",delegate { Reject(delegate { SpentWitnessRetirementEngine.MigrateFromCore7("scope",new[]{W("a"),W("b",thing:"thing-a")},false); }); });
            foreach(SpentWitnessSourceStage stage in new[]{SpentWitnessSourceStage.Prepared,SpentWitnessSourceStage.Applied,SpentWitnessSourceStage.NeedsReconciliation}) { var s=stage; add("eligibility-stage-"+s,delegate { var e=E(); e.RegisterWitness(W("a",s)); PureAssert.AreEqual(0,e.SelectEligibleLiveWitnessIds(10).Count); }); }
            add("eligibility-proof",delegate { var e=E(); e.RegisterWitness(W("a",proof:false)); PureAssert.AreEqual(0,e.SelectEligibleLiveWitnessIds(1).Count); });
            add("eligibility-owner",delegate { var e=E(); e.RegisterWitness(W("a",owned:false)); PureAssert.AreEqual(0,e.SelectEligibleLiveWitnessIds(1).Count); });
            add("eligibility-released",delegate { var e=E(); e.RegisterWitness(W("a",released:true)); PureAssert.AreEqual("a",e.SelectEligibleLiveWitnessIds(1)[0]); });
            add("eligibility-order-cap",delegate { var e=new SpentWitnessRetirementEngine("scope",defaultBatchSizeCap:2); e.RegisterWitness(W("z")); e.RegisterWitness(W("a")); e.RegisterWitness(W("B")); var x=e.SelectEligibleLiveWitnessIds(10); PureAssert.AreEqual(2,x.Count); PureAssert.AreEqual("B",x[0]); PureAssert.AreEqual("a",x[1]); PureAssert.AreEqual(1,e.SelectEligibleLiveWitnessIds(1).Count); PureAssert.AreEqual(0,e.SelectEligibleLiveWitnessIds(0).Count); });
            add("eligibility-assigned",delegate { var e=E("a"); Prep(e,"a"); PureAssert.AreEqual(0,e.SelectEligibleLiveWitnessIds(2).Count); });
            add("eligibility-negative",delegate { Reject(delegate { E().SelectEligibleLiveWitnessIds(-1); }); });
            add("prepare-core7",delegate { var e=new SpentWitnessRetirementEngine("scope",CoreSchemaMigrationVersion.Core7Legacy); e.RegisterWitness(W("a")); Reject(delegate { Prep(e,"a"); }); });
            add("prepare-negative-tick",delegate { Reject(delegate { E("a").PrepareBatch("b","a","c",new[]{"a"},-1); }); });
            foreach(int value in new[]{-1,129}) { int v=value; add("prepare-cap-"+v,delegate { Reject(delegate { E("a").PrepareBatch("b","a","c",new[]{"a"},0,v); }); }); }
            add("prepare-empty",delegate { Reject(delegate { Prep(E()); }); });
            add("prepare-over-cap",delegate { Reject(delegate { E("a","b").PrepareBatch("b","a","c",new[]{"a","b"},0,1); }); });
            add("prepare-duplicate-target",delegate { Reject(delegate { Prep(E("a"),"a","a"); }); });
            add("prepare-unknown",delegate { Reject(delegate { Prep(E(),"a"); }); });
            add("prepare-ineligible",delegate { var e=E(); e.RegisterWitness(W("a",proof:false)); Reject(delegate { Prep(e,"a"); }); });
            add("prepare-assigned",delegate { var e=E("a"); Prep(e,"a"); Reject(delegate { e.PrepareBatch("other","actor","other",new[]{"a"},10); }); });
            add("prepare-replay-sorted",delegate { var e=E("a","b"); var b=Prep(e,"b","a"); PureAssert.AreEqual(b,Prep(e,"a","b")); PureAssert.AreEqual(1,e.Batches.Count); });
            add("prepare-conflicting-cause",delegate { var e=E("a","b"); Prep(e,"a"); Reject(delegate { e.PrepareBatch("other","actor","prepare",new[]{"b"},10); }); });
            add("prepare-duplicate-batch",delegate { var e=E("a","b"); Prep(e,"a"); Reject(delegate { e.PrepareBatch("batch","actor","other",new[]{"b"},10); }); });
            add("apply-success",delegate { var e=State(2); var b=e.Batches[0]; PureAssert.AreEqual(RetirementBatchPhase.Applied,b.Phase); PureAssert.AreEqual("apply:batch",b.ApplyProofId); PureAssert.AreEqual("",b.HoldProofId); PureAssert.AreEqual(SpentWitnessDisposition.AppliedPendingCommit,e.GetDisposition("a")); });
            foreach(DestroyObservationOutcome outcome in new[]{DestroyObservationOutcome.StillPresentAfterException,DestroyObservationOutcome.MissingAfterCallbackException,DestroyObservationOutcome.MovedToOtherHolderAnomaly}) { var v=outcome; add("apply-partial-"+v,delegate { var e=E("a","b"); Prep(e,"a","b"); var o=new Dictionary<string,DestroyObservationOutcome>{{"a",DestroyObservationOutcome.VerifiedDestroyedAndRemoved},{"b",v}}; var d=new Dictionary<string,string>{{"b","failed"}}; var b=e.RecordDestroyObservationsAndAdvance("batch","actor","apply",o,d,11); PureAssert.AreEqual(RetirementBatchPhase.HeldUnresolved,b.Phase); PureAssert.AreEqual(SpentWitnessDisposition.AppliedPendingCommit,e.GetDisposition("a")); PureAssert.AreEqual(SpentWitnessDisposition.Unresolved,e.GetDisposition("b")); PureAssert.AreEqual(64,e.RetentionHolds[0].IdentityHash.Length); PureAssert.AreEqual(64,e.RetentionHolds[0].HoldDigest.Length); PureAssert.AreEqual(0,e.CompactIndex.Count); Round(e); }); }
            add("apply-missing-observation",delegate { var e=State(1); Reject(delegate { e.RecordDestroyObservationsAndAdvance("batch","a","x",new Dictionary<string,DestroyObservationOutcome>(),null,11); }); });
            add("apply-extra-observation",delegate { var e=State(1); var o=new Dictionary<string,DestroyObservationOutcome>{{"a",DestroyObservationOutcome.VerifiedDestroyedAndRemoved},{"c",DestroyObservationOutcome.VerifiedDestroyedAndRemoved}}; Reject(delegate { e.RecordDestroyObservationsAndAdvance("batch","a","x",o,null,11); }); });
            foreach(string value in new string[]{null,""," "," bad","bad "}) { string v=value; add("apply-detail-"+(v??"null"),delegate { var e=E("a"); Prep(e,"a"); var o=new Dictionary<string,DestroyObservationOutcome>{{"a",DestroyObservationOutcome.MissingAfterCallbackException}}; var d=new Dictionary<string,string>{{"a",v}}; Reject(delegate { e.RecordDestroyObservationsAndAdvance("batch","a","x",o,d,11); }); }); }
            add("apply-backwards",delegate { var e=State(1); Reject(delegate { e.RecordDestroyObservationsAndAdvance("batch","a","x",null,null,9); }); });
            add("apply-missing-batch",delegate { Reject(delegate { E().RecordDestroyObservationsAndAdvance("missing","a","x",null,null,1); }); });
            add("apply-replay",delegate { var e=State(2); PureAssert.AreEqual(e.Batches[0],Apply(e)); });
            add("apply-conflicting-replay-and-actor",delegate {
                var e=State(1); var o=new Dictionary<string,DestroyObservationOutcome>{{"a",DestroyObservationOutcome.VerifiedDestroyedAndRemoved},{"b",DestroyObservationOutcome.VerifiedDestroyedAndRemoved}}; var d=new Dictionary<string,string>{{"a","failure"},{"b","failure"}};
                PureAssert.Throws<InvalidOperationException>(delegate { e.RecordDestroyObservationsAndAdvance("batch","other","apply",o,d,11); });
                e.RecordDestroyObservationsAndAdvance("batch","actor","apply",o,d,11); e.CommitBatch("batch","actor","commit",12);
                e=SpentWitnessRetirementXmlCodec.ImportXml(SpentWitnessRetirementXmlCodec.ExportXml(e)); e.RecordDestroyObservationsAndAdvance("batch","actor","apply",o,d,11);
                PureAssert.Throws<InvalidOperationException>(delegate { e.RecordDestroyObservationsAndAdvance("batch","actor","apply",o,d,12); });
                d["a"]="different"; PureAssert.Throws<InvalidOperationException>(delegate { e.RecordDestroyObservationsAndAdvance("batch","actor","apply",o,d,11); }); d["a"]="failure";
                o["a"]=DestroyObservationOutcome.MissingAfterCallbackException; PureAssert.Throws<InvalidOperationException>(delegate { e.RecordDestroyObservationsAndAdvance("batch","actor","apply",o,d,11); });
                PureAssert.Throws<InvalidOperationException>(delegate { e.CommitBatch("batch","other","commit",12); }); PureAssert.Throws<InvalidOperationException>(delegate { e.CommitBatch("batch","actor","commit",13); });
            });
            add("apply-new-cause",delegate { var e=State(2); Reject(delegate { e.RecordDestroyObservationsAndAdvance("batch","actor","other",null,null,12); }); });
            add("commit-success-immutable",delegate { var e=State(2); var w=e.Witnesses[0]; string d=w.RowIdentityDigest; var b=e.CommitBatch("batch","actor","commit",12); PureAssert.AreEqual(RetirementBatchPhase.Committed,b.Phase); PureAssert.AreEqual(2,e.CompactIndex.Count); PureAssert.AreEqual(SpentWitnessDisposition.CertifiedDisposed,e.GetDisposition("a")); PureAssert.AreEqual(d,w.RowIdentityDigest); PureAssert.AreEqual(w,e.Witnesses[0]); });
            foreach(int state in new[]{1,4}) { int s=state; add("commit-reject-phase-"+s,delegate { var e=State(s); Reject(delegate { e.CommitBatch("batch","actor","commit",12); }); }); }
            add("commit-backwards",delegate { var e=State(2); Reject(delegate { e.CommitBatch("batch","actor","commit",10); }); });
            add("commit-rejects-other-actor-before-mutation",delegate { var e=State(2); PureAssert.Throws<InvalidOperationException>(delegate { e.CommitBatch("batch","other","commit",12); }); PureAssert.AreEqual(RetirementBatchPhase.Applied,e.Batches[0].Phase); PureAssert.AreEqual(0,e.CompactIndex.Count); e.CommitBatch("batch","actor","commit",12); });
            add("commit-conflict",delegate { var e=State(2); Reject(delegate { e.CommitBatch("batch","actor","prepare",12); }); });
            add("commit-replay",delegate { var e=State(3); PureAssert.AreEqual(e.Batches[0],e.CommitBatch("batch","actor","commit",12)); });
            add("history-two-batches-released",delegate { var e=E(); e.RegisterWitness(W("a",released:true)); Prep(e,"a"); Apply(e); e.CommitBatch("batch","actor","commit",12); e.RegisterWitness(W("b",released:true)); e.PrepareBatch("batch2","actor","p2",new[]{"b"},13); var o=new Dictionary<string,DestroyObservationOutcome>{{"b",DestroyObservationOutcome.VerifiedDestroyedAndRemoved}}; e.RecordDestroyObservationsAndAdvance("batch2","actor","a2",o,null,14); e.CommitBatch("batch2","actor","c2",15); var h=e.ReplayCommittedRationHistory("ration"); PureAssert.AreEqual(2,h.Count); PureAssert.AreEqual("a",h[0].WitnessRowId); PureAssert.AreEqual("b",h[1].WitnessRowId); var r=e.AuditConservation(new string[0]); PureAssert.IsTrue(r.IsBalanced); PureAssert.AreEqual(4,r.CertifiedDisposedCount); PureAssert.AreEqual(2f,r.CertifiedDisposedNutrition); Round(e); });
            foreach(int state in new[]{0,1,2,3,4}) { int s=state; add("audit-conservation-state-"+s,delegate { var e=State(s); var r=e.AuditConservation(s<2?new[]{"thing-a","thing-b"}:new string[0]); PureAssert.IsTrue(r.IsBalanced); PureAssert.AreEqual(4,r.TotalCommittedCount); PureAssert.AreEqual(2f,r.TotalCommittedNutrition); }); }
            add("audit-live-missing",delegate { PureAssert.IsTrue(Has(E("a").AuditConservation(new string[0]),"LiveMissingFromHolder")); });
            add("audit-pending-present",delegate { PureAssert.IsTrue(Has(State(2).AuditConservation(new[]{"thing-a"}),"PendingPresentInHolder")); });
            add("audit-disposed-present",delegate { PureAssert.IsTrue(Has(State(3).AuditConservation(new[]{"thing-a"}),"DisposedPresentInHolder")); });
            add("audit-unresolved-present",delegate { PureAssert.IsTrue(Has(State(4).AuditConservation(new[]{"thing-a"}),"UnresolvedPresentInHolder")); });
            add("audit-unknown",delegate { PureAssert.IsTrue(Has(E().AuditConservation(new[]{"unknown"}),"Unknown holder thing")); });
            add("audit-duplicate",delegate { PureAssert.IsTrue(Has(E("a").AuditConservation(new[]{"thing-a","thing-a"}),"duplicate")); });
            add("audit-still-present",delegate { var e=E("a"); Prep(e,"a"); Apply(e,DestroyObservationOutcome.StillPresentAfterException); var r=e.AuditConservation(new[]{"thing-a"}); PureAssert.IsTrue(r.IsBalanced); PureAssert.AreEqual("a",r.UnresolvedStillPresentInHolder[0]); PureAssert.AreEqual(SpentWitnessDisposition.Unresolved,e.GetDisposition("a")); });
            foreach(int state in new[]{0,1,2,3,4}) { int s=state; add("xml-round-state-"+s,delegate { Round(State(s)); }); }
            add("xml-core7",delegate { var e=new SpentWitnessRetirementEngine("scope",CoreSchemaMigrationVersion.Core7Legacy); e.RegisterWitness(W("a")); Round(e); });
            add("xml-replay-after-reload",delegate { var e=SpentWitnessRetirementXmlCodec.ImportXml(SpentWitnessRetirementXmlCodec.ExportXml(State(3))); PureAssert.AreEqual(RetirementBatchPhase.Committed,e.CommitBatch("batch","actor","commit",12).Phase); PureAssert.AreEqual(RetirementBatchPhase.Committed,e.PrepareBatch("batch","actor","prepare",new[]{"b","a"},10).Phase); });
            foreach(string x in new string[]{null,""," ","<bad", "<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///secret'>]><x>&e;</x>"}) { string v=x; add("xml-malformed-"+(v==null?"null":v.Length.ToString()),delegate { Reject(delegate { SpentWitnessRetirementXmlCodec.ImportXml(v); }); }); }
            foreach(string section in new[]{"Witnesses","Dispositions","Batches","CompactIndex","RetentionHolds","UsedCauses"}) { string s=section; add("xml-missing-"+s,delegate { Corrupt(State(0),delegate(XmlDocument d) { var n=Node(d,s); n.ParentNode.RemoveChild(n); }); }); }
            foreach(string attr in new[]{"RowIdentityDigest","SourceStage","RowIndex","UnitNutrition","OwnedByCoreHolder"}) { string a=attr; add("xml-invalid-witness-"+a,delegate { Corrupt(State(0),delegate(XmlDocument d) { Node(d,"Witness").SetAttribute(a,"invalid"); }); }); }
            foreach(string attr in new[]{"TargetManifestHash","BatchDigest"}) { string a=attr; add("xml-invalid-batch-"+a,delegate { Corrupt(State(1),delegate(XmlDocument d) { Node(d,"Batch").SetAttribute(a,"invalid"); }); }); }
            foreach(string attr in new[]{"HoldDigest","IdentityHash"}) { string a=attr; add("xml-invalid-hold-"+a,delegate { Corrupt(State(4),delegate(XmlDocument d) { Node(d,"Hold").SetAttribute(a,"invalid"); }); }); }
            add("xml-invalid-index-digest",delegate { Corrupt(State(3),delegate(XmlDocument d) { Node(d,"Index").SetAttribute("IndexDigest","bad"); }); });
            add("xml-swap-index",delegate { Corrupt(State(3),delegate(XmlDocument d) { Node(d,"Index").SetAttribute("WitnessRowId","b"); }); });
            add("xml-digest",delegate { var d=Doc(State(0)); d.DocumentElement.SetAttribute("StateDigest","bad"); Reject(delegate { SpentWitnessRetirementXmlCodec.ImportXml(d.OuterXml); }); });
            add("xml-version",delegate { Corrupt(State(0),delegate(XmlDocument d) { d.DocumentElement.SetAttribute("Version","2"); }); });
            foreach(string version in new[]{"6","9"}) { string v=version; add("xml-schema-"+v,delegate { Corrupt(State(0),delegate(XmlDocument d) { d.DocumentElement.SetAttribute("SchemaVersion",v); }); }); }
            add("xml-root",delegate { var x=SpentWitnessRetirementXmlCodec.ExportXml(State(0)).Replace("InheritanceSpentWitnessRetirementState","Wrong"); Reject(delegate { SpentWitnessRetirementXmlCodec.ImportXml(x); }); });
            add("xml-extra-section",delegate { Corrupt(State(0),delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("Extra")); }); });
            add("xml-comment",delegate { Corrupt(State(0),delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateComment("extra")); }); });
            foreach(string name in new[]{"Witness","Batch","Cause"}) { string n=name; add("xml-duplicate-"+n,delegate { Corrupt(State(3),delegate(XmlDocument d) { var x=Node(d,n); x.ParentNode.AppendChild(x.CloneNode(true)); }); }); }
            add("xml-phase-disposition",delegate { Corrupt(State(3),delegate(XmlDocument d) { Node(d,"Disposition").SetAttribute("Value","Live"); }); });
            foreach(string section in new[]{"Batches","CompactIndex","RetentionHolds","UsedCauses"}) { string s=section; add("xml-core7-nonempty-"+s,delegate { var legacy=new SpentWitnessRetirementEngine("scope",CoreSchemaMigrationVersion.Core7Legacy); legacy.RegisterWitness(W("a")); legacy.RegisterWitness(W("b")); var source=Doc(s=="RetentionHolds"?State(4):State(3)); Corrupt(legacy,delegate(XmlDocument d) { var dst=Node(d,s); var src=Node(source,s); foreach(XmlNode child in src.ChildNodes) dst.AppendChild(d.ImportNode(child,true)); }); }); }
            add("xml-core7-nonlive",delegate { var e=new SpentWitnessRetirementEngine("scope",CoreSchemaMigrationVersion.Core7Legacy); e.RegisterWitness(W("a")); Corrupt(e,delegate(XmlDocument d) { Node(d,"Disposition").SetAttribute("Value","Unresolved"); }); });
            add("prepare-faulted",delegate { var e=E("a"); typeof(SpentFoodWitnessEntry).GetProperty("RowIdentityDigest").GetSetMethod(true).Invoke(e.Witnesses[0],new object[]{"broken"}); PureAssert.IsTrue(e.VerifyIntegrity().Count>0); Reject(delegate { Prep(e,"a"); }); });
            add("apply-invalid-batch-token",delegate { Reject(delegate { E().RecordDestroyObservationsAndAdvance(" ","a","x",null,null,1); }); });
            add("apply-invalid-outcome",delegate { var e=E("a"); Prep(e,"a"); var o=new Dictionary<string,DestroyObservationOutcome>{{"a",(DestroyObservationOutcome)99}}; Reject(delegate { e.RecordDestroyObservationsAndAdvance("batch","actor","apply",o,null,11); }); });
            add("apply-missing-failure-detail",delegate { var e=E("a"); Prep(e,"a"); var o=new Dictionary<string,DestroyObservationOutcome>{{"a",DestroyObservationOutcome.StillPresentAfterException}}; Reject(delegate { e.RecordDestroyObservationsAndAdvance("batch","actor","apply",o,new Dictionary<string,string>(),11); }); });
            add("xml-replay-apply-after-reload",delegate { var e=SpentWitnessRetirementXmlCodec.ImportXml(SpentWitnessRetirementXmlCodec.ExportXml(State(2))); PureAssert.AreEqual(RetirementBatchPhase.Applied,Apply(e).Phase); });
            add("audit-moved-present",delegate { var e=E("a"); Prep(e,"a"); Apply(e,DestroyObservationOutcome.MovedToOtherHolderAnomaly); var r=e.AuditConservation(new[]{"thing-a"}); PureAssert.IsTrue(Has(r,"UnresolvedPresentInHolder")); PureAssert.AreEqual(0,r.UnresolvedStillPresentInHolder.Count); });
            add("audit-partial-conservation",delegate { var e=E("a","b"); Prep(e,"a","b"); var o=new Dictionary<string,DestroyObservationOutcome>{{"a",DestroyObservationOutcome.VerifiedDestroyedAndRemoved},{"b",DestroyObservationOutcome.StillPresentAfterException}}; var d=new Dictionary<string,string>{{"b","failed"}}; e.RecordDestroyObservationsAndAdvance("batch","actor","apply",o,d,11); var r=e.AuditConservation(new[]{"thing-b"}); PureAssert.IsTrue(r.IsBalanced); PureAssert.AreEqual(2,r.AppliedPendingCommitCount); PureAssert.AreEqual(2,r.UnresolvedCount); PureAssert.AreEqual(1f,r.AppliedPendingCommitNutrition); PureAssert.AreEqual(1f,r.UnresolvedNutrition); });
            add("xml-mixed-batches",delegate { var e=E("a","b"); Prep(e,"a"); Apply(e); e.CommitBatch("batch","actor","commit",12); e.PrepareBatch("batch2","actor","p2",new[]{"b"},13); Round(e); });
        }
    }
}
