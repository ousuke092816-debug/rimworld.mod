using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class DistrictVisitAndEnvoyTests
    {
        private static WorldDiplomacyAndGrowthEngine World(string scope)
        {
            var nations = new List<WorldBaselineNation>(); var cities = new List<WorldBaselineCity>();
            for (int i = 0; i < 6; i++) { nations.Add(new WorldBaselineNation("n"+i,"ng"+i,"culture"+i,"Nation"+i,"c"+i+"4")); for (int l=1;l<=4;l++) cities.Add(new WorldBaselineCity("c"+i+l,"g"+i+l,"culture"+i,"n"+i,l)); }
            return new WorldDiplomacyAndGrowthEngine(scope,0,nations,cities);
        }
        private static WorldDiplomacyAndGrowthEngine World() { return World("scope"); }
        private static DistrictVisitAndEnvoyEngine Engine() { return new DistrictVisitAndEnvoyEngine("scope"); }
        private static void Stance(WorldDiplomacyAndGrowthEngine w, DiplomacyStance s) { w.ChangeDiplomacy("relation","n0","n1",s,s==DiplomacyStance.Allied?40:0,s==DiplomacyStance.Truce?1000000:0,1); }
        private static DistrictVisitSessionSnapshot Enter(DistrictVisitAndEnvoyEngine e, WorldDiplomacyAndGrowthEngine w) { return e.EnterCity(w,"enter","party","n0","c14",2); }
        private static EnvoyActionRecordSnapshot Act(DistrictVisitAndEnvoyEngine e, WorldDiplomacyAndGrowthEngine w, string cause, string id, EnvoyActionKind kind, CityDistrictKind district, string target, int silver, long tick) { return e.ExecuteEnvoyAction(w,cause,id,kind,district,target,silver,tick); }
        private static void Reject(Action a) { PureAssert.Throws<Exception>(a); }
        private static string EmptyXml() { return DistrictVisitXmlCodec.Serialize(Engine()); }
        private static string EntryXml() { var e=Engine(); Enter(e,World()); return DistrictVisitXmlCodec.Serialize(e); }
        private static void BadXml(string x) { Reject(delegate { DistrictVisitXmlCodec.Deserialize(x,"scope"); }); }
        public static void Register(TestSuiteRunner r)
        {
            for (int i=1;i<=4;i++) { int level=i; int[] counts={0,2,4,5,6}; r.Add("visit access own level "+level,delegate { var a=Engine().EvaluateAccess(World(),"n0","c0"+level,0); PureAssert.IsTrue(a.EntryAllowed); PureAssert.AreEqual(counts[level],a.AccessibleDistricts.Count); }); }
            foreach (DiplomacyStance stance in new DiplomacyStance[]{DiplomacyStance.Allied,DiplomacyStance.NonAggression,DiplomacyStance.Neutral,DiplomacyStance.Truce,DiplomacyStance.Tense,DiplomacyStance.Hostile}) { DiplomacyStance s=stance; r.Add("visit access foreign "+s,delegate { var w=World(); Stance(w,s); var a=Engine().EvaluateAccess(w,"n0","c14",2); if(s==DiplomacyStance.Hostile) { PureAssert.IsFalse(a.EntryAllowed); PureAssert.AreEqual("HostileNation",a.DenialReason); } else { PureAssert.IsTrue(a.EntryAllowed); PureAssert.AreEqual(s==DiplomacyStance.Allied?6:s==DiplomacyStance.Tense?1:4,a.AccessibleDistricts.Count); } }); }
            r.Add("visit coalition access",delegate { var w=World(); Stance(w,DiplomacyStance.Hostile); w.AdvanceReductionThreat("threat",850,2); var a=Engine().EvaluateAccess(w,"n0","c14",2); PureAssert.IsTrue(a.CoalitionCeasefire); PureAssert.AreEqual(6,a.AccessibleDistricts.Count); });
            r.Add("visit evacuated access",delegate { var w=World(); w.EvacuateCity("evac","c14",1); PureAssert.AreEqual("CityEvacuated",Engine().EvaluateAccess(w,"n0","c14",1).DenialReason); });
            r.Add("visit captured host",delegate { var w=World(); w.RecordCityCapture("capture","c14","n2",1); PureAssert.AreEqual("n2",Engine().EvaluateAccess(w,"n0","c14",1).HostNationId); });
            r.Add("visit null world",delegate { PureAssert.Throws<ArgumentNullException>(delegate { Engine().EvaluateAccess(null,"n0","c14",0); }); });
            r.Add("visit scope mismatch",delegate { PureAssert.Throws<ArgumentException>(delegate { Engine().EvaluateAccess(World("other"),"n0","c14",0); }); });
            r.Add("visit faulted world",delegate { var w=World(); w.AdvanceReductionThreat("x",1,1); w.Journal.First().Digest="bad"; Reject(delegate { w.Validate(); }); PureAssert.Throws<InvalidOperationException>(delegate { Engine().EvaluateAccess(w,"n0","c14",1); }); });
            r.Add("visit tick before start",delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Engine().EvaluateAccess(World(),"n0","c14",-1); }); });
            r.Add("visit unknown city",delegate { Reject(delegate { Engine().EvaluateAccess(World(),"n0","missing",0); }); });
            r.Add("visit unknown nation",delegate { Reject(delegate { Engine().EvaluateAccess(World(),"missing","c14",0); }); });
            foreach(CityDistrictKind district in (CityDistrictKind[])Enum.GetValues(typeof(CityDistrictKind))) { CityDistrictKind d=district; r.Add("visit allied district "+d,delegate { var w=World(); Stance(w,DiplomacyStance.Allied); PureAssert.IsTrue(Engine().EvaluateAccess(w,"n0","c14",1).AccessibleDistricts.Contains(d)); }); }
            SessionTests(r); ActionTests(r); XmlTests(r);
        }
        private static void SessionTests(TestSuiteRunner r)
        {
            r.Add("visit depart",delegate { var e=Engine(); var s=Enter(e,World()); PureAssert.AreEqual(VisitSessionPhase.Departed,e.DepartCity("end",s.Id,3).Phase); });
            r.Add("visit expel",delegate { var e=Engine(); var s=Enter(e,World()); var x=e.ExpelVisitor("end",s.Id,"reason",3); PureAssert.AreEqual(VisitSessionPhase.Expelled,x.Phase); PureAssert.AreEqual("reason",x.EndReason); });
            r.Add("visit entry replay",delegate { var w=World(); var e=Engine(); var s=Enter(e,w); PureAssert.AreEqual(s.Digest,Enter(e,w).Digest); });
            r.Add("visit entry replay after end",delegate { var w=World(); var e=Engine(); var s=Enter(e,w); e.DepartCity("end",s.Id,3); PureAssert.AreEqual(s.Digest,Enter(e,w).Digest); });
            r.Add("visit depart replay",delegate { var e=Engine(); var s=Enter(e,World()); var a=e.DepartCity("end",s.Id,3); PureAssert.AreEqual(a.Digest,e.DepartCity("end",s.Id,3).Digest); });
            r.Add("visit expel replay",delegate { var e=Engine(); var s=Enter(e,World()); var a=e.ExpelVisitor("end",s.Id,"reason",3); PureAssert.AreEqual(a.Digest,e.ExpelVisitor("end",s.Id,"reason",3).Digest); });
            r.Add("visit entry cause collision",delegate { var w=World(); var e=Engine(); Enter(e,w); Reject(delegate { e.EnterCity(w,"enter","other","n0","c14",2); }); });
            r.Add("visit end cause collision",delegate { var e=Engine(); var s=Enter(e,World()); e.DepartCity("end",s.Id,3); Reject(delegate { e.DepartCity("end",s.Id,4); }); });
            r.Add("visit cross operation cause",delegate { var e=Engine(); var s=Enter(e,World()); Reject(delegate { e.DepartCity("enter",s.Id,3); }); });
            r.Add("visit duplicate party",delegate { var w=World(); var e=Engine(); Enter(e,w); Reject(delegate { e.EnterCity(w,"other","party","n0","c14",3); }); });
            r.Add("visit return after departure",delegate { var w=World(); var e=Engine(); var s=Enter(e,w); e.DepartCity("end",s.Id,3); PureAssert.AreEqual(VisitSessionPhase.Active,e.EnterCity(w,"again","party","n0","c14",4).Phase); });
            r.Add("visit backwards tick",delegate { var e=Engine(); var s=Enter(e,World()); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { e.DepartCity("end",s.Id,1); }); });
            r.Add("visit double departure",delegate { var e=Engine(); var s=Enter(e,World()); e.DepartCity("end",s.Id,3); Reject(delegate { e.DepartCity("again",s.Id,4); }); });
            r.Add("visit expel ended",delegate { var e=Engine(); var s=Enter(e,World()); e.DepartCity("end",s.Id,3); Reject(delegate { e.ExpelVisitor("again",s.Id,"reason",4); }); });
            r.Add("visit empty expel reason",delegate { var e=Engine(); var s=Enter(e,World()); Reject(delegate { e.ExpelVisitor("end",s.Id,"",3); }); });
        }
        private static void ActionTests(TestSuiteRunner r)
        {
            r.Add("envoy purchase",delegate { var w=World(); var e=Engine(); var s=Enter(e,w); var a=Act(e,w,"buy",s.Id,EnvoyActionKind.PurchaseBlueprint,CityDistrictKind.ArchiveHall,"blueprint",10,3); PureAssert.AreEqual(EnvoyActionKind.PurchaseBlueprint,a.ActionKind); PureAssert.IsTrue(e.UnlockedBlueprints.Contains("blueprint")); });
            r.Add("envoy duplicate purchase",delegate { var w=World(); var e=Engine(); var s=Enter(e,w); Act(e,w,"buy",s.Id,EnvoyActionKind.PurchaseBlueprint,CityDistrictKind.ArchiveHall,"bp",10,3); Reject(delegate { Act(e,w,"buy2",s.Id,EnvoyActionKind.PurchaseBlueprint,CityDistrictKind.ArchiveHall,"bp",10,4); }); });
            r.Add("envoy purchase wrong district",delegate { var w=World(); var e=Engine(); var s=Enter(e,w); Reject(delegate { Act(e,w,"a",s.Id,EnvoyActionKind.PurchaseBlueprint,CityDistrictKind.MarketSquare,"bp",1,3); }); });
            foreach(int price in new int[]{0,-1}) { int p=price; r.Add("envoy purchase price "+p,delegate { var w=World(); var e=Engine(); var s=Enter(e,w); Reject(delegate { Act(e,w,"a",s.Id,EnvoyActionKind.PurchaseBlueprint,CityDistrictKind.ArchiveHall,"bp",p,3); }); }); }
            r.Add("envoy purchase empty blueprint",delegate { var w=World(); var e=Engine(); var s=Enter(e,w); Reject(delegate { Act(e,w,"a",s.Id,EnvoyActionKind.PurchaseBlueprint,CityDistrictKind.ArchiveHall,"",1,3); }); });
            foreach(CityDistrictKind district in new CityDistrictKind[]{CityDistrictKind.SanctuaryWard,CityDistrictKind.GarrisonWard}) { CityDistrictKind d=district; foreach(bool coalition in new bool[]{false,true}) { bool c=coalition; r.Add("envoy aid "+d+" coalition "+c,delegate { var w=World(); Stance(w,c?DiplomacyStance.Hostile:DiplomacyStance.Allied); if(c) w.AdvanceReductionThreat("threat",850,2); var e=Engine(); var s=Enter(e,w); PureAssert.AreEqual(EnvoyActionKind.RequestEmergencyAid,Act(e,w,"aid",s.Id,EnvoyActionKind.RequestEmergencyAid,d,null,0,3).ActionKind); }); } }
            r.Add("envoy aid neutral",delegate { var w=World(); var e=Engine(); var s=Enter(e,w); Reject(delegate { Act(e,w,"a",s.Id,EnvoyActionKind.RequestEmergencyAid,CityDistrictKind.SanctuaryWard,null,0,3); }); });
            r.Add("envoy aid own",delegate { var w=World(); var e=Engine(); var s=e.EnterCity(w,"enter","party","n0","c04",2); Reject(delegate { Act(e,w,"a",s.Id,EnvoyActionKind.RequestEmergencyAid,CityDistrictKind.SanctuaryWard,null,0,3); }); });
            r.Add("envoy aid paid",delegate { var w=World(); Stance(w,DiplomacyStance.Allied); var e=Engine(); var s=Enter(e,w); Reject(delegate { Act(e,w,"a",s.Id,EnvoyActionKind.RequestEmergencyAid,CityDistrictKind.SanctuaryWard,null,1,3); }); });
            r.Add("envoy aid wrong district",delegate { var w=World(); Stance(w,DiplomacyStance.Allied); var e=Engine(); var s=Enter(e,w); Reject(delegate { Act(e,w,"a",s.Id,EnvoyActionKind.RequestEmergencyAid,CityDistrictKind.MarketSquare,null,0,3); }); });
            foreach(EnvoyActionKind kind in new EnvoyActionKind[]{EnvoyActionKind.NegotiateTradeCharter,EnvoyActionKind.HostCulturalFestival,EnvoyActionKind.SubmitTribute}) { EnvoyActionKind k=kind; CityDistrictKind d=k==EnvoyActionKind.HostCulturalFestival?CityDistrictKind.CouncilSeat:CityDistrictKind.MarketSquare; int delta=k==EnvoyActionKind.NegotiateTradeCharter?12:k==EnvoyActionKind.HostCulturalFestival?20:15; r.Add("envoy goodwill "+k,delegate { var w=World(); if(k==EnvoyActionKind.HostCulturalFestival) Stance(w,DiplomacyStance.Allied); if(k==EnvoyActionKind.SubmitTribute) Stance(w,DiplomacyStance.Tense); int before=w.GetRelation("n0","n1").Goodwill; var e=Engine(); var s=Enter(e,w); var a=Act(e,w,"a",s.Id,k,d,null,1,3); PureAssert.AreEqual(delta,a.GoodwillDelta); PureAssert.AreEqual(before+delta,w.GetRelation("n0","n1").Goodwill); }); r.Add("envoy own denied "+k,delegate { var w=World(); var e=Engine(); var s=e.EnterCity(w,"enter","party","n0","c04",2); Reject(delegate { Act(e,w,"a",s.Id,k,d,null,1,3); }); }); }
            foreach(EnvoyActionKind kind in new EnvoyActionKind[]{EnvoyActionKind.NegotiateTradeCharter,EnvoyActionKind.HostCulturalFestival}) { EnvoyActionKind k=kind; CityDistrictKind d=k==EnvoyActionKind.HostCulturalFestival?CityDistrictKind.CouncilSeat:CityDistrictKind.MarketSquare; long cooldown=k==EnvoyActionKind.HostCulturalFestival?DistrictVisitAndEnvoyEngine.CulturalFestivalCooldownTicks:DistrictVisitAndEnvoyEngine.TradeCharterCooldownTicks; r.Add("envoy cooldown reject "+k,delegate { var w=World(); Stance(w,DiplomacyStance.Allied); var e=Engine(); var s=Enter(e,w); Act(e,w,"a",s.Id,k,d,null,1,3); Reject(delegate { Act(e,w,"b",s.Id,k,d,null,1,3+cooldown-1); }); }); r.Add("envoy cooldown boundary "+k,delegate { var w=World(); Stance(w,DiplomacyStance.Allied); var e=Engine(); var s=Enter(e,w); Act(e,w,"a",s.Id,k,d,null,1,3); Act(e,w,"b",s.Id,k,d,null,1,3+cooldown); PureAssert.AreEqual(2,e.Journal.Count(x=>x.Kind=="action")); }); }
            r.Add("envoy truce end retained",delegate { var w=World(); Stance(w,DiplomacyStance.Truce); long until=w.GetRelation("n0","n1").TruceUntilTick; var e=Engine(); var s=Enter(e,w); Act(e,w,"a",s.Id,EnvoyActionKind.NegotiateTradeCharter,CityDistrictKind.MarketSquare,null,1,3); PureAssert.AreEqual(until,w.GetRelation("n0","n1").TruceUntilTick); });
            r.Add("envoy neutral council denied",delegate { var w=World(); var e=Engine(); var s=Enter(e,w); Reject(delegate { Act(e,w,"a",s.Id,EnvoyActionKind.HostCulturalFestival,CityDistrictKind.CouncilSeat,null,1,3); }); });
            foreach(int price in new int[]{0,-1}) { int p=price; r.Add("envoy tribute price "+p,delegate { var w=World(); var e=Engine(); var s=Enter(e,w); Reject(delegate { Act(e,w,"a",s.Id,EnvoyActionKind.SubmitTribute,CityDistrictKind.MarketSquare,null,p,3); }); }); }
            r.Add("envoy hostile after entry",delegate { var w=World(); var e=Engine(); var s=Enter(e,w); w.ChangeDiplomacy("war","n0","n1",DiplomacyStance.Hostile,0,0,3); Reject(delegate { Act(e,w,"a",s.Id,EnvoyActionKind.SubmitTribute,CityDistrictKind.MarketSquare,null,1,3); }); });
            r.Add("envoy evacuation after entry",delegate { var w=World(); var e=Engine(); var s=Enter(e,w); w.EvacuateCity("evac","c14",3); Reject(delegate { Act(e,w,"a",s.Id,EnvoyActionKind.SubmitTribute,CityDistrictKind.MarketSquare,null,1,3); }); });
            r.Add("envoy ended session",delegate { var w=World(); var e=Engine(); var s=Enter(e,w); e.DepartCity("end",s.Id,3); Reject(delegate { Act(e,w,"a",s.Id,EnvoyActionKind.SubmitTribute,CityDistrictKind.MarketSquare,null,1,4); }); });
            r.Add("envoy replay no goodwill duplication",delegate { var w=World(); var e=Engine(); var s=Enter(e,w); var a=Act(e,w,"a",s.Id,EnvoyActionKind.SubmitTribute,CityDistrictKind.MarketSquare,null,1,3); var b=Act(e,w,"a",s.Id,EnvoyActionKind.SubmitTribute,CityDistrictKind.MarketSquare,null,1,3); PureAssert.AreEqual(a.Digest,b.Digest); PureAssert.AreEqual(15,w.GetRelation("n0","n1").Goodwill); PureAssert.AreEqual(1,e.Journal.Count(x=>x.Kind=="action")); });
        }
        private static void XmlTests(TestSuiteRunner r)
        {
            r.Add("visit xml empty roundtrip",delegate { var e=Engine(); e.Validate(); string x=DistrictVisitXmlCodec.Serialize(e); PureAssert.AreEqual(x,DistrictVisitXmlCodec.Serialize(DistrictVisitXmlCodec.Deserialize(x,"scope"))); });
            r.Add("visit xml complex roundtrip",delegate { var w=World(); Stance(w,DiplomacyStance.Allied); var e=Engine(); var s=Enter(e,w); Act(e,w,"buy",s.Id,EnvoyActionKind.PurchaseBlueprint,CityDistrictKind.ArchiveHall,"bp",1,3); Act(e,w,"aid",s.Id,EnvoyActionKind.RequestEmergencyAid,CityDistrictKind.SanctuaryWard,null,0,4); Act(e,w,"trade",s.Id,EnvoyActionKind.NegotiateTradeCharter,CityDistrictKind.MarketSquare,null,1,5); Act(e,w,"fest",s.Id,EnvoyActionKind.HostCulturalFestival,CityDistrictKind.CouncilSeat,null,1,6); Act(e,w,"tribute",s.Id,EnvoyActionKind.SubmitTribute,CityDistrictKind.MarketSquare,null,1,7); e.DepartCity("end",s.Id,8); e.EnterCity(w,"enter2","party","n0","c14",9); e.Validate(); string x=DistrictVisitXmlCodec.Serialize(e); var copy=DistrictVisitXmlCodec.Deserialize(x,"scope"); copy.Validate(); PureAssert.AreEqual(x,DistrictVisitXmlCodec.Serialize(copy)); PureAssert.AreEqual("bp",copy.UnlockedBlueprints.Single()); PureAssert.AreEqual(8,copy.Journal.Count()); PureAssert.AreEqual(5,copy.Journal.Count(o=>o.Kind=="action")); PureAssert.AreEqual(s.Digest,copy.EnterCity(w,"enter","party","n0","c14",2).Digest); });
            r.Add("visit xml dtd",delegate { PureAssert.Throws<XmlException>(delegate { DistrictVisitXmlCodec.Deserialize("<!DOCTYPE DistrictVisit [<!ENTITY x 'a'>]><DistrictVisit scope=\"scope\" count=\"0\">&x;</DistrictVisit>","scope"); }); });
            r.Add("visit xml wrong root",delegate { BadXml(EmptyXml().Replace("DistrictVisit","Other")); });
            r.Add("visit xml extra root attribute",delegate { BadXml(EmptyXml().Replace(" count=", " unexpected=\"x\" count=")); });
            r.Add("visit xml format attribute rejected",delegate { BadXml(EmptyXml().Replace(" count=", " format=\"2\" count=")); });
            r.Add("visit xml extra operation attribute",delegate { BadXml(EntryXml().Replace("<Operation ","<Operation bad=\"1\" ")); });
            r.Add("visit xml missing root scope",delegate { BadXml(EmptyXml().Replace(" scope=\"scope\"", "")); });
            r.Add("visit xml missing root count",delegate { BadXml(EmptyXml().Replace(" count=\"0\"", "")); });
            r.Add("visit xml missing operation attribute",delegate { BadXml(EntryXml().Replace(" kind=\"enter\"", "")); });
            r.Add("visit xml unknown element",delegate { BadXml(EmptyXml().Replace(" />", "><unknown /></DistrictVisit>")); });
            r.Add("visit xml duplicated operation",delegate { string x=EntryXml(); int start=x.IndexOf("<Operation "); int end=x.IndexOf(" />",start)+3; BadXml(x.Insert(end,x.Substring(start,end-start)).Replace("count=\"1\"","count=\"2\"")); });
            r.Add("visit xml count mismatch",delegate { BadXml(EmptyXml().Replace("count=\"0\"","count=\"1\"")); });
            foreach(string value in new string[]{"x","-1","01","2147483648"}) { string v=value; r.Add("visit xml invalid count "+v,delegate { BadXml(EmptyXml().Replace("count=\"0\"","count=\""+v+"\"")); }); }
            r.Add("visit xml invalid number",delegate { BadXml(EntryXml().Replace("number=\"0\"","number=\"x\"")); });
            r.Add("visit xml invalid tick",delegate { BadXml(EntryXml().Replace("tick=\"2\"","tick=\"x\"")); });
            r.Add("visit xml invalid enum with valid digest",delegate { var w=World(); var e=Engine(); var s=Enter(e,w); Act(e,w,"buy",s.Id,EnvoyActionKind.PurchaseBlueprint,CityDistrictKind.ArchiveHall,"bp",1,3); var o=e.Journal.Last(); string old=o.Digest; o.Number=999; string digest=DistrictVisitAndEnvoyEngine.Hash(DistrictVisitAndEnvoyEngine.Pack(e.ScopeId,o.Kind,o.Cause,o.A,o.B,o.C,o.D,o.Number,o.Extra,o.Tick)); o.Number=0; string x=DistrictVisitXmlCodec.Serialize(e).Replace("number=\"0\" extra=\"4\"","number=\"999\" extra=\"4\"").Replace(old,digest); BadXml(x); });
            r.Add("visit xml digest tamper",delegate { string x=EntryXml(); int i=x.IndexOf("digest=\"")+8; BadXml(x.Substring(0,i)+(x[i]=='0'?'1':'0')+x.Substring(i+1)); });
            r.Add("visit xml scope mismatch",delegate { Reject(delegate { DistrictVisitXmlCodec.Deserialize(EmptyXml(),"other"); }); });
            r.Add("visit xml null engine",delegate { PureAssert.Throws<ArgumentNullException>(delegate { DistrictVisitXmlCodec.Serialize(null); }); });
            r.Add("visit xml faulted engine",delegate { var e=Engine(); Enter(e,World()); e.Journal.First().Digest="bad"; Reject(delegate { e.Validate(); }); PureAssert.IsTrue(e.IsFaulted); PureAssert.Throws<InvalidOperationException>(delegate { DistrictVisitXmlCodec.Serialize(e); }); });
            r.Add("visit xml null input",delegate { PureAssert.Throws<ArgumentNullException>(delegate { DistrictVisitXmlCodec.Deserialize(null,"scope"); }); });
            r.Add("visit xml invalid nullable",delegate { BadXml(EntryXml().Replace("a=\"1party\"","a=\"2party\"")); });
            r.Add("visit xml nested operation",delegate { BadXml(EntryXml().Replace(" />", "><child /></Operation>")); });
        }
    }
}
