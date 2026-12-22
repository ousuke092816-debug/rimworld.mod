using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class ReleaseReadinessAuditTests
    {
        static ContentReleaseManifest Manifest() { return InheritanceReleaseAuditor.AuditStandardCoreSuite().Manifest; }
        static PerformanceSampleSnapshot Sample(int d, int sites, double tick, double save, double load, int xml, int things) { return new PerformanceSampleSnapshot("sample", d, sites, tick, save, load, xml, things); }
        static PerformanceSampleSnapshot Normal() { return Sample(2, 5, 8, 1000, 2000, 10000, 10000); }
        static PerformanceBudgetThresholds Thresholds() { return PerformanceBudgetThresholds.CreateDefaultP13(); }
        static XmlDocument Document() { var d = new XmlDocument(); d.LoadXml(ReleaseManifestXmlCodec.Serialize(Manifest())); return d; }
        static void Reject(Action action) { PureAssert.Throws<Exception>(action); }
        static bool Growth(double t0, int x0, double t1, int x1, double ratio) { return PerformanceBudgetEvaluator.DetectMonotonicDegradation(new [] { Sample(1,5,t0,1,1,x0,1), Sample(1,5,t1,1,1,x1,1) }, ratio); }
        public static void Register(TestSuiteRunner runner)
        {
            Action<string,Action> add = delegate(string n, Action a) { runner.Add("release-audit/" + n, a); };
            add("standard-pass", delegate { var r = InheritanceReleaseAuditor.AuditStandardCoreSuite(); PureAssert.IsTrue(r.Passed); PureAssert.AreEqual(0, r.Violations.Count); });
            int[] expected = {25,300,16,60,6,8,6,24,420,8};
            string[] countNames = {"modules","genes","xenotypes","culture","species","routes","recipes","dlc","identifiers","artifacts"};
            for (int i=0;i<expected.Length;i++) { int j=i; add("count-"+countNames[j], delegate { var m=Manifest(); int[] actual={m.ModuleCount,m.GeneCount,m.XenotypeCount,m.CultureContentCount,m.SpeciesCount,m.StartRouteCount,m.ExchangeRecipeCount,m.DlcMilestoneCount,m.TotalUniqueIdentifiers,m.Artifacts.Count}; PureAssert.AreEqual(expected[j],actual[j]); }); }
            string[] artifactNames={"culture-60-defs","culture-60-en","culture-60-ja","genes-300-defs","genes-300-en","genes-300-ja","species-6-profiles","xenotypes-16-defs"};
            for(int i=0;i<artifactNames.Length;i++) { int j=i; add("artifact-"+artifactNames[j], delegate { var a=Manifest().Artifacts[j]; PureAssert.AreEqual(artifactNames[j],a.ArtifactKey); PureAssert.IsTrue(a.Utf8ByteLength>0); PureAssert.IsTrue(a.Sha256.Length==64 && a.Sha256.All(c => (c>='0' && c<='9') || (c>='a' && c<='f'))); }); }
            add("determinism",delegate { var a=Manifest(); var b=Manifest(); PureAssert.AreEqual(a.BundleDigest,b.BundleDigest); for(int i=0;i<8;i++) PureAssert.AreEqual(a.Artifacts[i].Sha256,b.Artifacts[i].Sha256); });
            add("digest-recompute",delegate { var m=Manifest(); PureAssert.AreEqual(m.BundleDigest,InheritanceReleaseAuditor.ComputeManifestBundleDigest(m)); });
            add("label-changes-digest",delegate { PureAssert.AreNotEqual(Manifest().BundleDigest,InheritanceReleaseAuditor.AuditStandardCoreSuite("other").Manifest.BundleDigest); });
            add("invalid-label",delegate { Reject(delegate { InheritanceReleaseAuditor.AuditStandardCoreSuite("bad label"); }); });
            add("invalid-version",delegate { Reject(delegate { InheritanceReleaseAuditor.AuditStandardCoreSuite("ok"," "); }); });
            add("section-exception-continues",delegate { var v=new List<string>(); bool next=false; InheritanceReleaseAuditor.RunAuditSection("broken",delegate { throw new InvalidOperationException("reason"); },v); InheritanceReleaseAuditor.RunAuditSection("next",delegate { next=true; },v); PureAssert.IsTrue(next); PureAssert.AreEqual(1,v.Count); PureAssert.IsTrue(v[0].Contains("broken") && v[0].Contains("InvalidOperationException") && v[0].Contains("reason")); });
            add("xml-roundtrip",delegate { var a=Manifest(); string xml=ReleaseManifestXmlCodec.Serialize(a); var b=ReleaseManifestXmlCodec.Deserialize(xml); PureAssert.AreEqual(xml,ReleaseManifestXmlCodec.Serialize(b)); PureAssert.AreEqual(a.BundleDigest,b.BundleDigest); PureAssert.AreEqual(a.ReleaseLabel,b.ReleaseLabel); PureAssert.AreEqual(a.TargetRimWorldVersion,b.TargetRimWorldVersion); PureAssert.AreEqual(a.FormatVersion,b.FormatVersion); PureAssert.AreEqual(a.ModuleCount,b.ModuleCount); PureAssert.AreEqual(a.GeneCount,b.GeneCount); PureAssert.AreEqual(a.XenotypeCount,b.XenotypeCount); PureAssert.AreEqual(a.CultureContentCount,b.CultureContentCount); PureAssert.AreEqual(a.SpeciesCount,b.SpeciesCount); PureAssert.AreEqual(a.StartRouteCount,b.StartRouteCount); PureAssert.AreEqual(a.ExchangeRecipeCount,b.ExchangeRecipeCount); PureAssert.AreEqual(a.DlcMilestoneCount,b.DlcMilestoneCount); PureAssert.AreEqual(a.TotalUniqueIdentifiers,b.TotalUniqueIdentifiers); PureAssert.AreEqual(a.Artifacts.Count,b.Artifacts.Count); for(int i=0;i<8;i++) { PureAssert.AreEqual(a.Artifacts[i].ArtifactKey,b.Artifacts[i].ArtifactKey); PureAssert.AreEqual(a.Artifacts[i].ItemCount,b.Artifacts[i].ItemCount); PureAssert.AreEqual(a.Artifacts[i].Utf8ByteLength,b.Artifacts[i].Utf8ByteLength); PureAssert.AreEqual(a.Artifacts[i].Sha256,b.Artifacts[i].Sha256); } });
            add("xml-null",delegate { Reject(delegate { ReleaseManifestXmlCodec.Deserialize(null); }); });
            add("xml-empty",delegate { Reject(delegate { ReleaseManifestXmlCodec.Deserialize(""); }); });
            add("xml-dtd",delegate { Reject(delegate { ReleaseManifestXmlCodec.Deserialize("<!DOCTYPE releaseManifest [<!ENTITY x 'a'>]><releaseManifest>&x;</releaseManifest>"); }); });
            add("serialize-null",delegate { Reject(delegate { ReleaseManifestXmlCodec.Serialize(null); }); });
            Action<XmlDocument>[] edits = {
                d => d.RenameForTest(),
                d => d.DocumentElement.SetAttribute("extra","x"),
                d => ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("extra","x"),
                d => d.DocumentElement.AppendChild(d.CreateElement("unknown")),
                d => d.DocumentElement.AppendChild(d.DocumentElement.FirstChild.CloneNode(true)),
                d => d.DocumentElement.RemoveAttribute("geneCount"),
                d => ((XmlElement)d.DocumentElement.FirstChild).RemoveAttribute("sha256"),
                d => d.DocumentElement.SetAttribute("format","2"),
                d => d.DocumentElement.SetAttribute("artifactCount","7"),
                d => ((XmlElement)d.DocumentElement.ChildNodes[1]).SetAttribute("artifactKey",((XmlElement)d.DocumentElement.ChildNodes[0]).GetAttribute("artifactKey")),
                d => ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("sha256","abc"),
                d => ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("sha256",new string('A',64)),
                d => ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("sha256",new string('z',64)),
                d => ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("utf8ByteLength","-1"),
                d => ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("itemCount","-1"),
                d => d.DocumentElement.SetAttribute("geneCount","-1"),
                d => d.DocumentElement.SetAttribute("bundleDigest",Flip(d.DocumentElement.GetAttribute("bundleDigest"))),
                d => ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("sha256",Flip(((XmlElement)d.DocumentElement.FirstChild).GetAttribute("sha256"))),
                d => d.DocumentElement.SetAttribute("geneCount","301"),
                d => d.DocumentElement.AppendChild(d.CreateElement("format")),
                d => ((XmlElement)d.DocumentElement.FirstChild).AppendChild(d.CreateElement("nested")),
                d => d.DocumentElement.SetAttribute("artifactCount","08"),
                d => d.DocumentElement.SetAttribute("bundleDigest",new string('Z',64)),
                d => d.DocumentElement.SetAttribute("moduleCount","999999999999999999999"),
                d => d.DocumentElement.SetAttribute("format","0")
            };
            for(int i=0;i<edits.Length;i++) { int j=i; add("xml-tamper-"+j,delegate { var d=Document(); edits[j](d); Reject(delegate { ReleaseManifestXmlCodec.Deserialize(d.OuterXml); }); }); }
            var t=Thresholds(); double[] thresholds={t.MaxDirectColonies,t.MinDelegatedSites,t.MaxTickMilliseconds,t.MaxSaveMilliseconds,t.MaxLoadMilliseconds,t.MaxXmlKilobytes,t.MaxTrackedThings}; double[] defaults={3,5,16,2500,4000,20480,25000};
            for(int i=0;i<7;i++) { int j=i; add("threshold-"+j,delegate { PureAssert.AreEqual(defaults[j],thresholds[j]); }); }
            add("budget-normal",delegate { PureAssert.IsTrue(PerformanceBudgetEvaluator.Evaluate(Normal(),Thresholds()).Passed); });
            add("budget-boundary",delegate { PureAssert.IsTrue(PerformanceBudgetEvaluator.Evaluate(Sample(3,5,16,2500,4000,20480,25000),Thresholds()).Passed); });
            add("budget-ratio",delegate { PureAssert.AreEqual(0.75,PerformanceBudgetEvaluator.Evaluate(Sample(1,5,12,1000,1000,1000,1000),Thresholds()).MaxUtilizationRatio); });
            var badSamples=new [] { Sample(4,5,8,1000,2000,10000,10000),Sample(2,4,8,1000,2000,10000,10000),Sample(2,5,17,1000,2000,10000,10000),Sample(2,5,8,2501,2000,10000,10000),Sample(2,5,8,1000,4001,10000,10000),Sample(2,5,8,1000,2000,20481,10000),Sample(2,5,8,1000,2000,10000,25001) };
            string[] codes={"direct-colonies-exceeded","delegated-sites-below-minimum","tick-milliseconds-exceeded","save-milliseconds-exceeded","load-milliseconds-exceeded","xml-kilobytes-exceeded","tracked-things-exceeded"};
            for(int i=0;i<7;i++) { int j=i; add("breach-"+codes[j],delegate { var r=PerformanceBudgetEvaluator.Evaluate(badSamples[j],Thresholds()); PureAssert.AreEqual(1,r.Breaches.Count); PureAssert.AreEqual(codes[j],r.Breaches[0]); }); }
            add("breach-all",delegate { var r=PerformanceBudgetEvaluator.Evaluate(Sample(4,4,17,2501,4001,20481,25001),Thresholds()); PureAssert.AreEqual(7,r.Breaches.Count); foreach(string c in codes) PureAssert.IsTrue(r.Breaches.Contains(c)); });
            add("sample-null",delegate { Reject(delegate { PerformanceBudgetEvaluator.Evaluate(null,Thresholds()); }); });
            add("threshold-null",delegate { Reject(delegate { PerformanceBudgetEvaluator.Evaluate(Normal(),null); }); });
            var invalid=new [] { new PerformanceSampleSnapshot("",1,5,1,1,1,1,1),Sample(-1,5,1,1,1,1,1),Sample(1,-1,1,1,1,1,1),Sample(1,5,-1,1,1,1,1),Sample(1,5,1,-1,1,1,1),Sample(1,5,1,1,-1,1,1),Sample(1,5,1,1,1,-1,1),Sample(1,5,1,1,1,1,-1),Sample(1,5,Double.NaN,1,1,1,1),Sample(1,5,1,Double.PositiveInfinity,1,1,1),Sample(1,5,1,1,Double.NegativeInfinity,1,1) };
            for(int i=0;i<invalid.Length;i++) { int j=i; add("sample-invalid-"+j,delegate { Reject(delegate { PerformanceBudgetEvaluator.Evaluate(invalid[j],Thresholds()); }); }); }
            var invalidThresholds=new [] { new PerformanceBudgetThresholds(0,5,16,2500,4000,20480,25000),new PerformanceBudgetThresholds(3,-1,16,2500,4000,20480,25000),new PerformanceBudgetThresholds(3,5,0,2500,4000,20480,25000),new PerformanceBudgetThresholds(3,5,16,0,4000,20480,25000),new PerformanceBudgetThresholds(3,5,16,2500,0,20480,25000),new PerformanceBudgetThresholds(3,5,16,2500,4000,0,25000),new PerformanceBudgetThresholds(3,5,16,2500,4000,20480,0),new PerformanceBudgetThresholds(3,5,Double.NaN,2500,4000,20480,25000),new PerformanceBudgetThresholds(3,5,16,Double.PositiveInfinity,4000,20480,25000) };
            for(int i=0;i<invalidThresholds.Length;i++) { int j=i; add("threshold-invalid-"+j,delegate { Reject(delegate { PerformanceBudgetEvaluator.Evaluate(Normal(),invalidThresholds[j]); }); }); }
            add("growth-empty",delegate { PureAssert.IsFalse(PerformanceBudgetEvaluator.DetectMonotonicDegradation(new PerformanceSampleSnapshot[0])); });
            add("growth-one",delegate { PureAssert.IsFalse(PerformanceBudgetEvaluator.DetectMonotonicDegradation(new [] { Normal() })); });
            add("growth-stable",delegate { PureAssert.IsFalse(Growth(10,100,10,100,1.5)); });
            add("growth-boundary",delegate { PureAssert.IsFalse(Growth(10,100,15,150,1.5)); });
            add("growth-tick",delegate { PureAssert.IsTrue(Growth(10,100,16,100,1.5)); });
            add("growth-xml",delegate { PureAssert.IsTrue(Growth(10,100,10,151,1.5)); });
            add("growth-zero",delegate { PureAssert.IsTrue(Growth(0,0,1,0,1.5)); });
            add("growth-ratio-one",delegate { Reject(delegate { Growth(1,1,2,2,1); }); });
            add("growth-ratio-below-one",delegate { Reject(delegate { Growth(1,1,2,2,0.5); }); });
            add("growth-ratio-nan",delegate { Reject(delegate { Growth(1,1,2,2,Double.NaN); }); });
            add("growth-ratio-infinity",delegate { Reject(delegate { Growth(1,1,2,2,Double.PositiveInfinity); }); });
        }
        static string Flip(string s) { return (s[0]=='0' ? "1" : "0") + s.Substring(1); }
        static void RenameForTest(this XmlDocument d) { var n=d.CreateElement("wrongRoot"); d.ReplaceChild(n,d.DocumentElement); }
    }
}
