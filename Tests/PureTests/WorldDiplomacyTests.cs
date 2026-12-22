using System;
using System.Collections.Generic;
using System.Linq;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class WorldDiplomacyTests
    {
        private static List<WorldBaselineNation> Nations()
        { var list = new List<WorldBaselineNation>(); for (int i=0;i<6;i++) list.Add(new WorldBaselineNation("n"+i,"ng"+i,"culture"+i,"Nation"+i,"c"+i+"4")); return list; }
        private static List<WorldBaselineCity> Cities()
        { var list = new List<WorldBaselineCity>(); for (int i=0;i<6;i++) for (int l=1;l<=4;l++) list.Add(new WorldBaselineCity("c"+i+l,"g"+i+l,"culture"+i,"n"+i,l)); return list; }
        private static WorldDiplomacyAndGrowthEngine New() { return new WorldDiplomacyAndGrowthEngine("scope",0,Nations(),Cities()); }
        private static void Reject(Action a) { PureAssert.Throws<Exception>(a); }
        private static string Xml() { return WorldDiplomacyXmlCodec.Serialize(New()); }
        private static void InvalidXml(string xml) { Reject(delegate { WorldDiplomacyXmlCodec.Deserialize(xml); }); }
        public static void Register(TestSuiteRunner r)
        {
            r.Add("world baseline six nations and 24 cities", delegate { var e=New(); PureAssert.AreEqual(6,e.ReadAllCapitalStatuses().Count); PureAssert.AreEqual(24,e.BaselineCities.Count()); e.Validate(); });
            r.Add("world baseline fifteen pairs", delegate { PureAssert.AreEqual(15,New().ReadAllRelations().Count); });
            r.Add("world duplicate nation", delegate { var n=Nations(); n[1]=n[0]; Reject(delegate { new WorldDiplomacyAndGrowthEngine("scope",0,n,Cities()); }); });
            r.Add("world duplicate culture", delegate { var n=Nations(); n[1]=new WorldBaselineNation("n1","x","culture0","name","c14"); Reject(delegate { new WorldDiplomacyAndGrowthEngine("scope",0,n,Cities()); }); });
            r.Add("world duplicate city", delegate { var c=Cities(); c[1]=c[0]; Reject(delegate { new WorldDiplomacyAndGrowthEngine("scope",0,Nations(),c); }); });
            r.Add("world too few cities", delegate { var c=Cities(); c.RemoveAt(0); Reject(delegate { new WorldDiplomacyAndGrowthEngine("scope",0,Nations(),c); }); });
            r.Add("world too many cities", delegate { var c=Cities(); c.Add(new WorldBaselineCity("extra","g","culture0","n0",1)); Reject(delegate { new WorldDiplomacyAndGrowthEngine("scope",0,Nations(),c); }); });
            r.Add("world missing level", delegate { var c=Cities(); c[0]=new WorldBaselineCity("c01","g01","culture0","n0",2); Reject(delegate { new WorldDiplomacyAndGrowthEngine("scope",0,Nations(),c); }); });
            r.Add("world capital must be level four", delegate { var n=Nations(); n[0]=new WorldBaselineNation("n0","g","culture0","name","c03"); Reject(delegate { new WorldDiplomacyAndGrowthEngine("scope",0,n,Cities()); }); });
            r.Add("world invalid scope", delegate { Reject(delegate { new WorldDiplomacyAndGrowthEngine(" ",0,Nations(),Cities()); }); });
            r.Add("world negative start", delegate { Reject(delegate { new WorldDiplomacyAndGrowthEngine("scope",-1,Nations(),Cities()); }); });
            r.Add("diplomacy pair normalized", delegate { var e=New(); e.ChangeDiplomacy("a","n1","n0",DiplomacyStance.Tense,2,0,1); PureAssert.AreEqual(e.GetRelation("n0","n1"),e.GetRelation("n1","n0")); });
            r.Add("diplomacy same nation rejected", delegate { Reject(delegate { New().GetRelation("n0","n0"); }); });
            foreach (int delta in new int[] {-1000,-101,-100,-1,0,1,99,100,101,1000}) { int d=delta; r.Add("diplomacy clamp "+d,delegate { var e=New(); e.ChangeDiplomacy("a","n0","n1",DiplomacyStance.Neutral,d,0,1); PureAssert.AreEqual(Math.Max(-100,Math.Min(100,d)),e.GetRelation("n0","n1").Goodwill); }); }
            r.Add("diplomacy allied 39 rejected",delegate { Reject(delegate { New().ChangeDiplomacy("a","n0","n1",DiplomacyStance.Allied,39,0,1); }); });
            r.Add("diplomacy allied 40 accepted",delegate { var e=New(); e.ChangeDiplomacy("a","n0","n1",DiplomacyStance.Allied,40,0,1); PureAssert.AreEqual(DiplomacyStance.Allied,e.GetRelation("n0","n1").Stance); });
            r.Add("diplomacy alliance break penalty",delegate { var e=New(); e.ChangeDiplomacy("a","n0","n1",DiplomacyStance.Allied,40,0,1); e.ChangeDiplomacy("b","n0","n1",DiplomacyStance.Hostile,0,0,2); PureAssert.AreEqual(0,e.GetRelation("n0","n1").Goodwill); });
            r.Add("diplomacy zero truce rejected",delegate { Reject(delegate { New().ChangeDiplomacy("a","n0","n1",DiplomacyStance.Truce,0,0,1); }); });
            r.Add("diplomacy hostile during truce rejected",delegate { var e=New(); e.ChangeDiplomacy("a","n0","n1",DiplomacyStance.Truce,0,3,1); Reject(delegate { e.ChangeDiplomacy("b","n0","n1",DiplomacyStance.Hostile,0,0,3); }); });
            foreach (int tick in new int[] {3,4,5}) { int t=tick; r.Add("diplomacy expiration at "+t,delegate { var e=New(); e.ChangeDiplomacy("a","n0","n1",DiplomacyStance.Truce,0,3,1); int count=e.ExpireTruces("b",t); PureAssert.AreEqual(t>=4?1:0,count); PureAssert.AreEqual(t>=4?DiplomacyStance.Neutral:DiplomacyStance.Truce,e.GetRelation("n0","n1").Stance); }); }
            r.Add("diplomacy expire multiple",delegate { var e=New(); e.ChangeDiplomacy("a","n0","n1",DiplomacyStance.Truce,0,3,1); e.ChangeDiplomacy("b","n0","n2",DiplomacyStance.Truce,0,3,1); PureAssert.AreEqual(2,e.ExpireTruces("c",4)); });
            r.Add("diplomacy expire none",delegate { PureAssert.AreEqual(0,New().ExpireTruces("a",1)); });
            foreach (int level in new int[] {1,2,3,4}) { int l=level; r.Add("city initial level "+l,delegate { PureAssert.AreEqual(l,New().GetCityEffectiveLevel("c0"+l,0)); }); }
            foreach (int target in new int[] {0,1,3,4,5}) { int l=target; r.Add("city invalid from level one to "+l,delegate { Reject(delegate { New().ChangeCityLevel("a","c01",l,1); }); }); }
            r.Add("city ascending steps",delegate { var e=New(); for(int i=2;i<=4;i++) e.ChangeCityLevel("a"+i,"c01",i,i); PureAssert.AreEqual(4,e.GetCityEffectiveLevel("c01",4)); });
            r.Add("city descending steps",delegate { var e=New(); for(int i=3;i>=1;i--) e.ChangeCityLevel("a"+i,"c04",i,4-i); PureAssert.AreEqual(1,e.GetCityEffectiveLevel("c04",3)); });
            r.Add("city 4 to 2 rejected",delegate { Reject(delegate { New().ChangeCityLevel("a","c04",2,1); }); });
            r.Add("city evacuated growth rejected",delegate { var e=New(); e.EvacuateCity("a","c02",1); Reject(delegate { e.ChangeCityLevel("b","c02",3,2); }); });
            r.Add("city evacuated shrink accepted",delegate { var e=New(); e.EvacuateCity("a","c02",1); e.ChangeCityLevel("b","c02",1,2); PureAssert.AreEqual(1,e.GetCityEffectiveLevel("c02",2)); });
            r.Add("city capture occupied",delegate { var e=New(); e.RecordCityCapture("a","c01","n1",1); PureAssert.AreEqual(CityGovernanceStatus.Occupied,e.GetCityGovernanceStatus("c01",1)); });
            r.Add("city capture original owner",delegate { var e=New(); e.RecordCityCapture("a","c01","n1",1); e.RecordCityCapture("b","c01","n0",2); PureAssert.AreEqual(CityGovernanceStatus.Normal,e.GetCityGovernanceStatus("c01",2)); });
            r.Add("city evacuate reclaim",delegate { var e=New(); e.EvacuateCity("a","c01",1); e.ReclaimCity("b","c01",2); PureAssert.AreEqual(CityGovernanceStatus.Normal,e.GetCityGovernanceStatus("c01",2)); });
            r.Add("city double evacuate rejected",delegate { var e=New(); e.EvacuateCity("a","c01",1); Reject(delegate { e.EvacuateCity("b","c01",2); }); });
            r.Add("city reclaim normal rejected",delegate { Reject(delegate { New().ReclaimCity("a","c01",1); }); });
            r.Add("capital initial",delegate { PureAssert.AreEqual("c04",New().GetCapitalStatus("n0").CapitalCityId); });
            r.Add("capital lost chooses highest",delegate { var e=New(); e.RecordCityCapture("a","c04","n1",1); PureAssert.AreEqual("c03",e.GetCapitalStatus("n0").CapitalCityId); });
            r.Add("capital tie generation key",delegate { var e=New(); e.ChangeCityLevel("a","c02",3,1); e.RecordCityCapture("b","c04","n1",2); PureAssert.AreEqual("c02",e.GetCapitalStatus("n0").CapitalCityId); });
            r.Add("capital prefers non evacuated",delegate { var e=New(); e.EvacuateCity("a","c03",1); e.RecordCityCapture("b","c04","n1",2); PureAssert.AreEqual("c02",e.GetCapitalStatus("n0").CapitalCityId); });
            r.Add("capital exile",delegate { var e=New(); for(int i=1;i<=4;i++) e.RecordCityCapture("a"+i,"c0"+i,"n1",i); PureAssert.IsTrue(e.GetCapitalStatus("n0").IsExiled); PureAssert.IsNull(e.GetCapitalStatus("n0").CapitalCityId); });
            r.Add("capital original regained",delegate { var e=New(); e.RecordCityCapture("a","c04","n1",1); e.RecordCityCapture("b","c04","n0",2); PureAssert.AreEqual("c04",e.GetCapitalStatus("n0").CapitalCityId); PureAssert.IsFalse(e.GetCapitalStatus("n0").TemporaryCapital); });
            r.Add("capital evacuation moves",delegate { var e=New(); e.EvacuateCity("a","c04",1); PureAssert.AreEqual("c03",e.GetCapitalStatus("n0").CapitalCityId); });
            r.Add("capital stays after growth",delegate { var e=New(); e.RecordCityCapture("a","c04","n1",1); e.ChangeCityLevel("b","c02",3,2); e.ChangeCityLevel("c","c02",4,3); PureAssert.AreEqual("c03",e.GetCapitalStatus("n0").CapitalCityId); });
            r.Add("capital temporary flag",delegate { var e=New(); e.RecordCityCapture("a","c04","n1",1); PureAssert.IsTrue(e.GetCapitalStatus("n0").TemporaryCapital); });
            r.Add("capital reclaim restores original",delegate { var e=New(); e.EvacuateCity("a","c04",1); e.ReclaimCity("b","c04",2); PureAssert.AreEqual("c04",e.GetCapitalStatus("n0").CapitalCityId); });
            foreach(int level in new int[]{1,2,3,4}) { int l=level; r.Add("income normal level "+l,delegate { PureAssert.AreEqual(10L*l*l,New().ComputeIncomeIntervals("c0"+l,0,10)[0].AmountTicks); }); r.Add("income occupied level "+l,delegate { var e=New(); e.RecordCityCapture("a","c0"+l,"n1",0); PureAssert.AreEqual(10L*l*l/2,e.ComputeIncomeIntervals("c0"+l,0,10)[0].AmountTicks); }); r.Add("income evacuated level "+l,delegate { var e=New(); e.EvacuateCity("a","c0"+l,0); PureAssert.AreEqual(0L,e.ComputeIncomeIntervals("c0"+l,0,10)[0].AmountTicks); }); }
            r.Add("income mixed intervals",delegate { var e=New(); e.ChangeCityLevel("a","c01",2,10); e.RecordCityCapture("b","c01","n1",20); e.EvacuateCity("c","c01",30); e.ReclaimCity("d","c01",40); e.ChangeCityLevel("e","c01",3,50); PureAssert.AreEqual(10L+40+20+0+20+45,e.ComputeIncomeIntervals("c01",0,60).Sum(x=>x.AmountTicks)); });
            r.Add("income all nations 24 cities",delegate { PureAssert.AreEqual(1800L,New().ComputeAllNationIncomes(0,10).Values.Sum()); });
            r.Add("income reverse rejected",delegate { Reject(delegate { New().ComputeAllNationIncomes(2,1); }); });
            r.Add("income empty",delegate { PureAssert.AreEqual(0,New().ComputeIncomeIntervals("c01",1,1).Count); });
            foreach(int points in new int[]{0,199,200,399,400,649,650,849,850,1000}) { int p=points; r.Add("threat phase boundary "+p,delegate { var e=New(); e.AdvanceReductionThreat("a",p,1); ReductionThreatPhase phase=p<200?ReductionThreatPhase.Dormant:p<400?ReductionThreatPhase.Scouting:p<650?ReductionThreatPhase.Raiding:p<850?ReductionThreatPhase.Siege:ReductionThreatPhase.Cataclysm; PureAssert.AreEqual(phase,e.Threat.Phase); }); }
            foreach(int delta in new int[]{-100,1001}) { int d=delta; r.Add("threat clamp "+d,delegate { var e=New(); e.AdvanceReductionThreat("a",d,1); PureAssert.AreEqual(d<0?0:1000,e.Threat.ThreatPoints); }); }
            r.Add("threat coalition flags hostile only",delegate { var e=New(); e.ChangeDiplomacy("a","n0","n1",DiplomacyStance.Hostile,0,0,1); e.AdvanceReductionThreat("b",850,2); PureAssert.IsTrue(e.Threat.CoalitionActive); PureAssert.IsTrue(e.GetRelation("n0","n1").CoalitionCeasefire); PureAssert.IsFalse(e.GetRelation("n0","n2").CoalitionCeasefire); });
            r.Add("threat coalition blocks new hostile",delegate { var e=New(); e.AdvanceReductionThreat("a",850,1); Reject(delegate { e.ChangeDiplomacy("b","n0","n1",DiplomacyStance.Hostile,0,0,2); }); });
            r.Add("threat coalition ends 849",delegate { var e=New(); e.ChangeDiplomacy("a","n0","n1",DiplomacyStance.Hostile,0,0,1); e.AdvanceReductionThreat("b",850,2); e.AdvanceReductionThreat("c",-1,3); PureAssert.IsFalse(e.Threat.CoalitionActive); PureAssert.IsFalse(e.GetRelation("n0","n1").CoalitionCeasefire); });
            ReplayTests(r); XmlTests(r);
        }
        private static void ReplayTests(TestSuiteRunner r)
        {
            r.Add("replay diplomacy",delegate { var e=New(); e.ChangeDiplomacy("a","n0","n1",DiplomacyStance.Tense,1,0,1); e.ChangeDiplomacy("a","n1","n0",DiplomacyStance.Tense,1,0,1); PureAssert.AreEqual(1,e.DiplomacyJournal.Count()); });
            r.Add("replay expire",delegate { var e=New(); PureAssert.AreEqual(0,e.ExpireTruces("a",1)); PureAssert.AreEqual(0,e.ExpireTruces("a",1)); });
            r.Add("replay level",delegate { var e=New(); e.ChangeCityLevel("a","c01",2,1); e.ChangeCityLevel("a","c01",2,1); PureAssert.AreEqual(1,e.LevelJournal.Count()); });
            r.Add("replay capture",delegate { var e=New(); e.RecordCityCapture("a","c01","n1",1); e.RecordCityCapture("a","c01","n1",1); PureAssert.AreEqual(1,e.GovernanceJournal.Count()); });
            r.Add("replay evacuate",delegate { var e=New(); e.EvacuateCity("a","c01",1); e.EvacuateCity("a","c01",1); PureAssert.AreEqual(1,e.GovernanceJournal.Count()); });
            r.Add("replay reclaim",delegate { var e=New(); e.EvacuateCity("a","c01",1); e.ReclaimCity("b","c01",2); e.ReclaimCity("b","c01",2); PureAssert.AreEqual(2,e.GovernanceJournal.Count()); });
            r.Add("replay threat",delegate { var e=New(); e.AdvanceReductionThreat("a",10,1); e.AdvanceReductionThreat("a",10,1); PureAssert.AreEqual(10,e.Threat.ThreatPoints); });
            r.Add("replay parameter collision",delegate { var e=New(); e.AdvanceReductionThreat("a",10,1); Reject(delegate { e.AdvanceReductionThreat("a",11,1); }); });
            r.Add("replay cross operation collision",delegate { var e=New(); e.AdvanceReductionThreat("a",10,1); Reject(delegate { e.EvacuateCity("a","c01",1); }); });
            r.Add("replay tick monotonic",delegate { var e=New(); e.AdvanceReductionThreat("a",10,2); Reject(delegate { e.AdvanceReductionThreat("b",10,1); }); });
            r.Add("replay invalid cause",delegate { Reject(delegate { New().AdvanceReductionThreat(" bad",1,1); }); });
        }
        private static void XmlTests(TestSuiteRunner r)
        {
            r.Add("xml initial roundtrip",delegate { string x=Xml(); PureAssert.AreEqual(x,WorldDiplomacyXmlCodec.Serialize(WorldDiplomacyXmlCodec.Deserialize(x,"scope"))); });
            r.Add("xml complex history roundtrip",delegate { var e=New(); e.ChangeDiplomacy("a","n0","n1",DiplomacyStance.Truce,1,2,1); e.ChangeCityLevel("b","c01",2,2); e.RecordCityCapture("c","c04","n1",3); e.EvacuateCity("d","c01",4); e.ReclaimCity("e","c01",5); e.AdvanceReductionThreat("f",850,6); e.ExpireTruces("g",7); string x=WorldDiplomacyXmlCodec.Serialize(e); var d=WorldDiplomacyXmlCodec.Deserialize(x,"scope"); PureAssert.AreEqual(x,WorldDiplomacyXmlCodec.Serialize(d)); PureAssert.AreEqual(e.GetCapitalStatus("n0").CapitalCityId,d.GetCapitalStatus("n0").CapitalCityId); PureAssert.AreEqual(e.GetRelation("n0","n1").Stance,d.GetRelation("n0","n1").Stance); PureAssert.AreEqual(e.ComputeAllNationIncomes(0,10)["n0"],d.ComputeAllNationIncomes(0,10)["n0"]); });
            r.Add("xml reject null engine",delegate { Reject(delegate { WorldDiplomacyXmlCodec.Serialize(null); }); });
            r.Add("xml reject unknown root attribute",delegate { InvalidXml(Xml().Replace("<WorldDiplomacyAndGrowth>","<WorldDiplomacyAndGrowth bad=\"x\">")); });
            r.Add("xml reject unknown element",delegate { InvalidXml(Xml().Replace("<format>","<unknown /><format>")); });
            r.Add("xml reject duplicate element",delegate { InvalidXml(Xml().Replace("<format>1</format>","<format>1</format><format>1</format>")); });
            r.Add("xml reject missing element",delegate { InvalidXml(Xml().Replace("<format>1</format>","")); });
            r.Add("xml reject format",delegate { InvalidXml(Xml().Replace("<format>1</format>","<format>2</format>")); });
            r.Add("xml reject bad number",delegate { InvalidXml(Xml().Replace("<startTick>0</startTick>","<startTick>x</startTick>")); });
            foreach(string name in new string[]{"nationCount","cityCount","diplomacyEventCount","levelEventCount","governanceEventCount","threatEventCount"}) { string n=name; r.Add("xml reject count "+n,delegate { string x=Xml(); int start=x.IndexOf("<"+n+">")+n.Length+2; int end=x.IndexOf("</"+n+">"); InvalidXml(x.Substring(0,start)+"999"+x.Substring(end)); }); }
            r.Add("xml reject DTD",delegate { InvalidXml("<!DOCTYPE WorldDiplomacyAndGrowth [<!ENTITY x 'hi'>]><WorldDiplomacyAndGrowth>&x;</WorldDiplomacyAndGrowth>"); });
            r.Add("xml reject scope mismatch",delegate { Reject(delegate { WorldDiplomacyXmlCodec.Deserialize(Xml(),"other"); }); });
            r.Add("xml reject digest tampering",delegate { var e=New(); e.AdvanceReductionThreat("a",10,1); string x=WorldDiplomacyXmlCodec.Serialize(e); int i=x.IndexOf("<digest>")+8; InvalidXml(x.Substring(0,i)+"x"+x.Substring(i+1)); });
            r.Add("xml reject invalid enum",delegate { var e=New(); e.ChangeDiplomacy("a","n0","n1",DiplomacyStance.Tense,0,0,1); InvalidXml(WorldDiplomacyXmlCodec.Serialize(e).Replace("<number>3</number>","<number>999</number>")); });
            r.Add("xml reject nested attribute",delegate { InvalidXml(Xml().Replace("<nation>","<nation bad=\"1\">")); });
            r.Add("xml reject missing collection",delegate { InvalidXml(Xml().Replace("<threatEvents />","")); });
            r.Add("xml expire zero retains replay cause",delegate { var e=New(); e.ExpireTruces("expire",1); string x=WorldDiplomacyXmlCodec.Serialize(e); var d=WorldDiplomacyXmlCodec.Deserialize(x); PureAssert.AreEqual(0,d.ExpireTruces("expire",1)); PureAssert.AreEqual(x,WorldDiplomacyXmlCodec.Serialize(d)); });
            r.Add("xml expire multiple counts events",delegate { var e=New(); e.ChangeDiplomacy("a","n0","n1",DiplomacyStance.Truce,0,1,1); e.ChangeDiplomacy("b","n0","n2",DiplomacyStance.Truce,0,1,1); e.ExpireTruces("c",2); string x=WorldDiplomacyXmlCodec.Serialize(e); PureAssert.IsTrue(x.Contains("<diplomacyEventCount>4</diplomacyEventCount>")); PureAssert.AreEqual(x,WorldDiplomacyXmlCodec.Serialize(WorldDiplomacyXmlCodec.Deserialize(x))); });
            r.Add("xml mixed history all observable states",delegate { var e=New(); e.ChangeDiplomacy("a","n0","n1",DiplomacyStance.Hostile,0,0,1); e.RecordCityCapture("b","c04","n1",2); e.ChangeCityLevel("c","c02",3,3); e.EvacuateCity("d","c03",4); e.AdvanceReductionThreat("f",850,5); var d=WorldDiplomacyXmlCodec.Deserialize(WorldDiplomacyXmlCodec.Serialize(e)); for(int i=0;i<6;i++) { string n="n"+i; PureAssert.AreEqual(e.GetCapitalStatus(n).CapitalCityId,d.GetCapitalStatus(n).CapitalCityId); PureAssert.AreEqual(e.ComputeAllNationIncomes(0,10)[n],d.ComputeAllNationIncomes(0,10)[n]); for(int j=1;j<=4;j++) { string city="c"+i+j; PureAssert.AreEqual(e.GetCityEffectiveLevel(city,10),d.GetCityEffectiveLevel(city,10)); PureAssert.AreEqual(e.GetCityController(city,10),d.GetCityController(city,10)); PureAssert.AreEqual(e.GetCityGovernanceStatus(city,10),d.GetCityGovernanceStatus(city,10)); } } foreach(var relation in e.ReadAllRelations()) { var actual=d.GetRelation(relation.NationA,relation.NationB); PureAssert.AreEqual(relation.Stance,actual.Stance); PureAssert.AreEqual(relation.Goodwill,actual.Goodwill); PureAssert.AreEqual(relation.CoalitionCeasefire,actual.CoalitionCeasefire); } });
            r.Add("xml reject noncanonical unused operation field",delegate { var e=New(); e.AdvanceReductionThreat("a",10,1); InvalidXml(WorldDiplomacyXmlCodec.Serialize(e).Replace("<extra>0</extra>","<extra>1</extra>")); });
            r.Add("xml reject faulted engine",delegate { var e=New(); e.AdvanceReductionThreat("a",10,1); e.Journal.First().Digest="corrupt"; Reject(delegate { e.Validate(); }); PureAssert.IsTrue(e.IsFaulted); PureAssert.Throws<InvalidOperationException>(delegate { WorldDiplomacyXmlCodec.Serialize(e); }); });
        }
    }
}
