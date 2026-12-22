using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class CampaignPerformanceBenchmarkTests
    {
        static PerformanceScenarioSpec Spec() { return CampaignPerformanceBenchmarkRunner.CreateStandardP13Scenarios()[0]; }
        static PerformanceMeasurementSample Sample() { return new PerformanceMeasurementSample { ScenarioId="sample & test", CampaignDays=15, ElapsedMs=12, CampaignXmlBytes=100, RetirementXmlBytes=50, TotalXmlBytes=150, EventCount=2, RetiredWitnessCount=8, DeterminismHash=new string('a',64), WithinBudget=true, BudgetViolations=new List<string>().AsReadOnly() }; }
        static PerformanceMeasurementSample Scale(int days, long bytes) { return new PerformanceMeasurementSample { CampaignDays=days, TotalXmlBytes=bytes }; }
        static void Reject(Action a) { PureAssert.Throws<Exception>(a); }
        static string Xml() { return PerformanceBenchmarkXmlCodec.Serialize(Sample()); }
        static XmlDocument Doc() { XmlDocument d=new XmlDocument(); d.PreserveWhitespace=true; d.LoadXml(Xml()); return d; }
        public static void Register(TestSuiteRunner runner)
        {
            Action<string,Action> add=delegate(string n, Action a) { runner.Add("campaign-performance/"+n,a); };
            add("standard-count",delegate { PureAssert.AreEqual(3,CampaignPerformanceBenchmarkRunner.CreateStandardP13Scenarios().Count); });
            string[] ids={"p13-short","p13-medium","p13-long"}; int[] days={15,45,90}; int[] batches={1,3,6};
            for(int i=0;i<3;i++) { int j=i;
                add("standard-spec-"+ids[j],delegate { var s=CampaignPerformanceBenchmarkRunner.CreateStandardP13Scenarios()[j]; PureAssert.AreEqual(ids[j],s.ScenarioId); PureAssert.AreEqual(days[j],s.CampaignDays); PureAssert.AreEqual(batches[j],s.WitnessBatchCount); PureAssert.AreEqual(8,s.WitnessesPerBatch); PureAssert.IsFalse(String.IsNullOrWhiteSpace(s.StartRouteId)); PureAssert.AreEqual(60000L,s.MaxElapsedMsBudget); PureAssert.AreEqual(5000000L,s.MaxXmlBytesBudget); PureAssert.AreEqual(2f,s.MaxXmlGrowthRatioBudget); });
                add("standard-execute-"+ids[j],delegate { var s=CampaignPerformanceBenchmarkRunner.CreateStandardP13Scenarios()[j]; var a=CampaignPerformanceBenchmarkRunner.RunScenario(s); var b=CampaignPerformanceBenchmarkRunner.RunScenario(s); PureAssert.IsTrue(a.WithinBudget); PureAssert.IsTrue(b.WithinBudget); PureAssert.AreEqual(0,a.BudgetViolations.Count); PureAssert.AreEqual(s.ScenarioId,a.ScenarioId); PureAssert.AreEqual(s.CampaignDays,a.CampaignDays); PureAssert.AreEqual(s.WitnessBatchCount*s.WitnessesPerBatch,a.RetiredWitnessCount); PureAssert.IsTrue(a.CampaignXmlBytes>0 && a.RetirementXmlBytes>0); PureAssert.AreEqual(a.CampaignXmlBytes+a.RetirementXmlBytes,a.TotalXmlBytes); PureAssert.AreEqual(a.DeterminismHash,b.DeterminismHash); PureAssert.AreEqual(a.EventCount,b.EventCount); PureAssert.AreEqual(a.TotalXmlBytes,b.TotalXmlBytes); PureAssert.AreEqual(64,a.DeterminismHash.Length); });
            }
            add("elapsed-budget-exceeded",delegate { var s=Spec(); s.MaxElapsedMsBudget=0; var a=CampaignPerformanceBenchmarkRunner.RunScenario(s); PureAssert.IsTrue(a.ElapsedMs>0); PureAssert.IsFalse(a.WithinBudget); PureAssert.IsTrue(a.BudgetViolations.Contains("Elapsed time budget exceeded")); });
            add("xml-budget-exceeded",delegate { var s=Spec(); s.MaxXmlBytesBudget=1; var a=CampaignPerformanceBenchmarkRunner.RunScenario(s); PureAssert.IsTrue(a.TotalXmlBytes>1); PureAssert.IsFalse(a.WithinBudget); PureAssert.IsTrue(a.BudgetViolations.Contains("XML byte budget exceeded")); });
            add("growth-budget-exceeded",delegate { var s=CampaignPerformanceBenchmarkRunner.CreateStandardP13Scenarios()[1]; s.MaxXmlGrowthRatioBudget=0.001f; var a=CampaignPerformanceBenchmarkRunner.RunScenario(s); PureAssert.IsFalse(a.WithinBudget); PureAssert.IsTrue(a.BudgetViolations.Contains("XML growth ratio budget exceeded")); });
            Action<PerformanceScenarioSpec>[] invalid={
                s=>s.ScenarioId=null, s=>s.ScenarioId=" ", s=>s.StartRouteId=null, s=>s.StartRouteId=" ",
                s=>s.CampaignDays=0, s=>s.CampaignDays=-1, s=>s.WitnessBatchCount=0, s=>s.WitnessBatchCount=-1,
                s=>s.WitnessesPerBatch=0, s=>s.WitnessesPerBatch=-1, s=>s.WitnessesPerBatch=129,
                s=>s.MaxElapsedMsBudget=-1, s=>s.MaxXmlBytesBudget=0, s=>s.MaxXmlBytesBudget=-1,
                s=>s.MaxXmlGrowthRatioBudget=0, s=>s.MaxXmlGrowthRatioBudget=-1, s=>s.MaxXmlGrowthRatioBudget=Single.NaN,
                s=>s.MaxXmlGrowthRatioBudget=Single.PositiveInfinity, s=>s.MaxXmlGrowthRatioBudget=Single.NegativeInfinity,
                s=>s.WitnessBatchCount=100001, s=>s.WitnessBatchCount=Int32.MaxValue
            };
            add("spec-null",delegate { PureAssert.Throws<ArgumentNullException>(delegate { CampaignPerformanceBenchmarkRunner.RunScenario(null); }); });
            for(int i=0;i<invalid.Length;i++) { int j=i; add("spec-invalid-"+j,delegate { var s=Spec(); invalid[j](s); Reject(delegate { CampaignPerformanceBenchmarkRunner.RunScenario(s); }); }); }
            add("scaling-linear",delegate { PureAssert.IsTrue(CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(15,100),Scale(45,300),1f)); });
            add("scaling-below",delegate { PureAssert.IsTrue(CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(15,100),Scale(45,299),1f)); });
            add("scaling-over",delegate { PureAssert.IsFalse(CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(15,100),Scale(45,301),1f)); });
            add("scaling-runaway",delegate { PureAssert.IsFalse(CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(15,100),Scale(90,1201),2f)); });
            add("scaling-boundary",delegate { PureAssert.IsTrue(CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(15,100),Scale(90,1200),2f)); });
            add("scaling-zero-scaled",delegate { PureAssert.IsTrue(CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(15,100),Scale(15,0),1f)); });
            for(int i=1;i<=12;i++) { int j=i; add("scaling-linear-factor-"+j,delegate { PureAssert.IsTrue(CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(10,100),Scale(10*j,100*j),1f)); PureAssert.IsFalse(CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(10,100),Scale(10*j,100*j+1),1f)); }); }
            add("scaling-null-baseline",delegate { PureAssert.Throws<ArgumentNullException>(delegate { CampaignPerformanceBenchmarkRunner.CompareScaling(null,Scale(1,1),1); }); });
            add("scaling-null-scaled",delegate { PureAssert.Throws<ArgumentNullException>(delegate { CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(1,1),null,1); }); });
            Action[] badScaling={
                delegate { CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(0,1),Scale(1,1),1); },
                delegate { CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(2,1),Scale(1,1),1); },
                delegate { CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(1,0),Scale(1,1),1); },
                delegate { CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(1,-1),Scale(1,1),1); },
                delegate { CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(1,1),Scale(1,-1),1); },
                delegate { CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(1,1),Scale(1,1),0); },
                delegate { CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(1,1),Scale(1,1),-1); },
                delegate { CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(1,1),Scale(1,1),Single.NaN); },
                delegate { CampaignPerformanceBenchmarkRunner.CompareScaling(Scale(1,1),Scale(1,1),Single.PositiveInfinity); }
            };
            for(int i=0;i<badScaling.Length;i++) { int j=i; add("scaling-invalid-"+j,delegate { Reject(badScaling[j]); }); }
            add("xml-roundtrip-all-fields",delegate { var a=Sample(); string xml=PerformanceBenchmarkXmlCodec.Serialize(a); var b=PerformanceBenchmarkXmlCodec.Deserialize(xml); PureAssert.AreEqual(xml,PerformanceBenchmarkXmlCodec.Serialize(b)); PureAssert.AreEqual(a.ScenarioId,b.ScenarioId); PureAssert.AreEqual(a.CampaignDays,b.CampaignDays); PureAssert.AreEqual(a.ElapsedMs,b.ElapsedMs); PureAssert.AreEqual(a.CampaignXmlBytes,b.CampaignXmlBytes); PureAssert.AreEqual(a.RetirementXmlBytes,b.RetirementXmlBytes); PureAssert.AreEqual(a.TotalXmlBytes,b.TotalXmlBytes); PureAssert.AreEqual(a.EventCount,b.EventCount); PureAssert.AreEqual(a.RetiredWitnessCount,b.RetiredWitnessCount); PureAssert.AreEqual(a.DeterminismHash,b.DeterminismHash); PureAssert.AreEqual(a.WithinBudget,b.WithinBudget); PureAssert.AreEqual(0,b.BudgetViolations.Count); });
            add("xml-roundtrip-violations",delegate { var a=Sample(); a.WithinBudget=false; a.BudgetViolations=new List<string>{"time & budget", "size < limit"}.AsReadOnly(); string xml=PerformanceBenchmarkXmlCodec.Serialize(a); var b=PerformanceBenchmarkXmlCodec.Deserialize(xml); PureAssert.AreEqual(xml,PerformanceBenchmarkXmlCodec.Serialize(b)); PureAssert.AreEqual(2,b.BudgetViolations.Count); PureAssert.AreEqual(a.BudgetViolations[0],b.BudgetViolations[0]); PureAssert.AreEqual(a.BudgetViolations[1],b.BudgetViolations[1]); PureAssert.IsFalse(b.WithinBudget); });
            add("serialize-null",delegate { PureAssert.Throws<ArgumentNullException>(delegate { PerformanceBenchmarkXmlCodec.Serialize(null); }); });
            add("deserialize-null",delegate { PureAssert.Throws<ArgumentNullException>(delegate { PerformanceBenchmarkXmlCodec.Deserialize(null); }); });
            add("xml-empty",delegate { Reject(delegate { PerformanceBenchmarkXmlCodec.Deserialize(""); }); });
            add("xml-dtd",delegate { Reject(delegate { PerformanceBenchmarkXmlCodec.Deserialize("<!DOCTYPE PerformanceBenchmark [<!ENTITY x SYSTEM 'file:///secret'>]><PerformanceBenchmark>&x;</PerformanceBenchmark>"); }); });
            string[] attrs={"Version","ScenarioId","CampaignDays","ElapsedMs","CampaignXmlBytes","RetirementXmlBytes","TotalXmlBytes","EventCount","RetiredWitnessCount","DeterminismHash","WithinBudget","ReportDigest"};
            for(int i=0;i<attrs.Length;i++) { int j=i; add("xml-remove-"+attrs[j],delegate { var d=Doc(); d.DocumentElement.RemoveAttribute(attrs[j]); Reject(delegate { PerformanceBenchmarkXmlCodec.Deserialize(d.OuterXml); }); }); add("xml-modify-"+attrs[j],delegate { var d=Doc(); d.DocumentElement.SetAttribute(attrs[j],d.DocumentElement.GetAttribute(attrs[j])+"1"); Reject(delegate { PerformanceBenchmarkXmlCodec.Deserialize(d.OuterXml); }); }); }
            Action<XmlDocument>[] edits={
                d=>d.DocumentElement.SetAttribute("extra","x"), d=>d.DocumentElement.SetAttribute("Version","2"),
                d=>d.DocumentElement.SetAttribute("CampaignDays","015"), d=>d.DocumentElement.SetAttribute("ElapsedMs","-1"),
                d=>d.DocumentElement.SetAttribute("EventCount","2147483648"), d=>d.DocumentElement.SetAttribute("TotalXmlBytes","151"),
                d=>d.DocumentElement.SetAttribute("DeterminismHash",new string('A',64)), d=>d.DocumentElement.SetAttribute("WithinBudget","True"),
                d=>d.DocumentElement.AppendChild(d.CreateElement("Unknown")), d=>d.DocumentElement.AppendChild(d.CreateComment("comment")),
                d=>d.DocumentElement.AppendChild(d.CreateTextNode(" ")), d=>d.DocumentElement.AppendChild(d.CreateElement("Violation")),
                d=>d.DocumentElement.SetAttribute("xmlns","urn:wrong")
            };
            for(int i=0;i<edits.Length;i++) { int j=i; add("xml-structure-"+j,delegate { var d=Doc(); edits[j](d); Reject(delegate { PerformanceBenchmarkXmlCodec.Deserialize(d.OuterXml); }); }); }
            add("xml-declaration-noncanonical",delegate { Reject(delegate { PerformanceBenchmarkXmlCodec.Deserialize("<?xml version=\"1.0\"?>"+Xml()); }); });
            add("xml-whitespace-noncanonical",delegate { Reject(delegate { PerformanceBenchmarkXmlCodec.Deserialize(" "+Xml()); }); });
            Action<PerformanceMeasurementSample>[] invalidSamples={
                s=>s.ScenarioId=null, s=>s.ScenarioId="", s=>s.CampaignDays=0, s=>s.ElapsedMs=-1,
                s=>s.CampaignXmlBytes=-1, s=>s.RetirementXmlBytes=-1, s=>s.TotalXmlBytes=-1,
                s=>s.TotalXmlBytes=149, s=>s.EventCount=-1, s=>s.RetiredWitnessCount=-1,
                s=>s.DeterminismHash=null, s=>s.DeterminismHash="abc", s=>s.DeterminismHash=new string('A',64),
                s=>s.DeterminismHash=new string('g',64), s=>s.BudgetViolations=null, s=>s.WithinBudget=false,
                s=>s.BudgetViolations=new List<string>{"x"}.AsReadOnly(),
                s=> { s.WithinBudget=false; s.BudgetViolations=new List<string>{""}.AsReadOnly(); },
                s=> { s.CampaignXmlBytes=Int64.MaxValue; s.RetirementXmlBytes=1; s.TotalXmlBytes=Int64.MaxValue; }
            };
            for(int i=0;i<invalidSamples.Length;i++) { int j=i; add("serialize-invalid-"+j,delegate { var s=Sample(); invalidSamples[j](s); Reject(delegate { PerformanceBenchmarkXmlCodec.Serialize(s); }); }); }
        }
    }
}
