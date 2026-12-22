using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Reflection;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class MultiSiteLogisticsTests
    {
        private static MultiSiteLogisticsPlannerEngine Engine() { return new MultiSiteLogisticsPlannerEngine("scope"); }
        private static SiteInventorySnapshot Inv(string site, int available, int reserved, int inbound) { return new SiteInventorySnapshot(site, "steel", available, reserved, inbound); }
        private static MultiSiteLogisticsPlannerEngine Setup(int min, int target, int max, int capacity) {
            var e = Engine(); e.UpsertPolicy(new SiteStockpilePolicy("src", "steel", min, min, max)); e.UpsertPolicy(new SiteStockpilePolicy("dst", "steel", 0, target, 1000)); e.RegisterRoute("route-a", "src", "dst", "steel", 10, capacity, 0); return e;
        }
        private static ReadOnlyCollection<PlannedShipmentProposal> Plan(MultiSiteLogisticsPlannerEngine e, long tick, int source, int dest, int inbound, int reserved) { return e.GenerateDueShipments(tick, new SiteInventorySnapshot[] { Inv("src", source, reserved, 0), Inv("dst", dest, 0, inbound) }); }
        private static SiteStrategicEventSnapshot Event(MultiSiteLogisticsPlannerEngine e, string cause, SiteStrategicEventKind kind, string route, long start, long duration, float mult) { return e.TriggerEvent(cause, kind, "src", route, start, duration, mult); }
        private static void Reject(Action a) { PureAssert.Throws<ArgumentException>(a); }
        private static void Add(TestSuiteRunner r, string name, Action a) { r.Add("logistics " + name, a); }
        private static void Quantity(TestSuiteRunner r, string name, int min, int target, int max, int cap, int source, int dest, int inbound, int reserved, int expected) {
            Add(r, "plan " + name, delegate { var x=Plan(Setup(min,target,max,cap),10,source,dest,inbound,reserved); if (expected==0) PureAssert.AreEqual(0,x.Count); else { PureAssert.AreEqual(1,x.Count); PureAssert.AreEqual(expected,x[0].Quantity); } });
        }
        private static string Rehash(XmlDocument d) { var m=typeof(MultiSiteLogisticsXmlCodec).GetMethod("TreeDigest",BindingFlags.NonPublic|BindingFlags.Static); d.DocumentElement.SetAttribute("digest",(string)m.Invoke(null,new object[] { d.DocumentElement })); return d.OuterXml; }
        private static void BadXml(TestSuiteRunner r, string name, Action<XmlDocument> mutate) { Add(r,"xml " + name,delegate { var d=new XmlDocument(); d.LoadXml(MultiSiteLogisticsXmlCodec.Serialize(Complex())); mutate(d); string xml=Rehash(d); try { MultiSiteLogisticsXmlCodec.Deserialize(xml,"scope"); } catch (FormatException) { return; } catch (ArgumentException) { return; } catch (InvalidOperationException) { return; } throw new Exception("Tampered XML was accepted"); }); }
        private static MultiSiteLogisticsPlannerEngine Complex() {
            var e=Setup(10,100,80,70); e.UpsertPolicy(new SiteStockpilePolicy("other","steel",0,40,30)); e.RegisterRoute("route-b","src","other","steel",20,30,0); e.RecordRouteDispatched("dispatch","route-b",5);
            Event(e,"disrupt",SiteStrategicEventKind.SupplyDisruption,"route-a",10,20,1f); Event(e,"damage",SiteStrategicEventKind.FacilityDamage,null,10,30,0.5f); var h=Event(e,"harvest",SiteStrategicEventKind.BumperHarvest,null,10,30,1.5f); e.ResolveEvent("resolve",h.EventId,11); return e;
        }
        public static void Register(TestSuiteRunner r) {
            Add(r,"policy values",delegate { var p=new SiteStockpilePolicy("s","steel",2,5,3); PureAssert.AreEqual(2,p.MinReserveQuantity); PureAssert.AreEqual(5,p.TargetQuantity); PureAssert.AreEqual(3,p.MaxExportPerShipment); });
            Add(r,"policy upsert",delegate { var e=Engine(); e.UpsertPolicy(new SiteStockpilePolicy("s","i",0,1,1)); e.UpsertPolicy(new SiteStockpilePolicy("s","i",1,4,2)); PureAssert.AreEqual(1,e.ReadPolicies().Count); PureAssert.AreEqual(4,e.ReadPolicies()[0].TargetQuantity); });
            Add(r,"policy null",delegate { Reject(delegate { Engine().UpsertPolicy(null); }); });
            Add(r,"policy bad site",delegate { Reject(delegate { new SiteStockpilePolicy(" ","i",0,0,0); }); });
            Add(r,"policy bad item",delegate { Reject(delegate { new SiteStockpilePolicy("s",null,0,0,0); }); });
            Add(r,"policy negative reserve",delegate { Reject(delegate { new SiteStockpilePolicy("s","i",-1,0,0); }); });
            Add(r,"policy target below reserve",delegate { Reject(delegate { new SiteStockpilePolicy("s","i",2,1,0); }); });
            Add(r,"policy negative export",delegate { Reject(delegate { new SiteStockpilePolicy("s","i",0,0,-1); }); });
            Add(r,"inventory effective",delegate { PureAssert.AreEqual(12,Inv("s",5,99,7).EffectiveQuantity); });
            Add(r,"inventory site",delegate { Reject(delegate { Inv("",0,0,0); }); });
            Add(r,"inventory item",delegate { Reject(delegate { new SiteInventorySnapshot("s"," ",0,0,0); }); });
            Add(r,"inventory negative available",delegate { Reject(delegate { Inv("s",-1,0,0); }); });
            Add(r,"inventory negative reserved",delegate { Reject(delegate { Inv("s",0,-1,0); }); });
            Add(r,"inventory negative inbound",delegate { Reject(delegate { Inv("s",0,0,-1); }); });
            Add(r,"inventory overflow",delegate { PureAssert.Throws<OverflowException>(delegate { Inv("s",int.MaxValue,0,1); }); });
            Add(r,"route registered",delegate { var e=Setup(0,10,10,10); PureAssert.AreEqual("route-a",e.ReadRoutes()[0].RouteId); });
            Add(r,"route same site",delegate { Reject(delegate { Engine().RegisterRoute("r","s","s","i",1,1,0); }); });
            Add(r,"route duplicate",delegate { var e=Setup(0,1,1,1); Reject(delegate { e.RegisterRoute("route-a","x","y","i",1,1,0); }); });
            Add(r,"route interval zero",delegate { Reject(delegate { Engine().RegisterRoute("r","s","d","i",0,1,0); }); });
            Add(r,"route interval negative",delegate { Reject(delegate { Engine().RegisterRoute("r","s","d","i",-1,1,0); }); });
            Add(r,"route capacity zero",delegate { Reject(delegate { Engine().RegisterRoute("r","s","d","i",1,0,0); }); });
            Add(r,"route capacity negative",delegate { Reject(delegate { Engine().RegisterRoute("r","s","d","i",1,-1,0); }); });
            Add(r,"route initial negative",delegate { Reject(delegate { Engine().RegisterRoute("r","s","d","i",1,1,-1); }); });
            Add(r,"route toggle",delegate { var e=Setup(0,1,1,1); e.SetRouteEnabled("route-a",false); PureAssert.IsFalse(e.ReadRoutes()[0].Enabled); e.SetRouteEnabled("route-a",true); PureAssert.IsTrue(e.ReadRoutes()[0].Enabled); });
            Add(r,"route toggle unknown",delegate { Reject(delegate { Engine().SetRouteEnabled("x",false); }); });
            Add(r,"dispatch replay",delegate { var e=Setup(0,1,1,1); e.RecordRouteDispatched("c","route-a",5); e.RecordRouteDispatched("c","route-a",5); PureAssert.AreEqual(5L,e.ReadRoutes()[0].LastDispatchedTick); e.Validate(); });
            Add(r,"dispatch cause conflict tick",delegate { var e=Setup(0,1,1,1); e.RecordRouteDispatched("c","route-a",5); Reject(delegate { e.RecordRouteDispatched("c","route-a",6); }); });
            Add(r,"dispatch cause conflict route",delegate { var e=Setup(0,1,1,1); e.RecordRouteDispatched("c","route-a",5); Reject(delegate { e.RecordRouteDispatched("c","other",5); }); });
            Add(r,"dispatch backwards",delegate { var e=Setup(0,1,1,1); e.RecordRouteDispatched("a","route-a",5); Reject(delegate { e.RecordRouteDispatched("b","route-a",4); }); });
            Add(r,"dispatch unknown",delegate { Reject(delegate { Engine().RecordRouteDispatched("c","r",0); }); });
            Quantity(r,"deficit limit",10,25,100,100,100,5,0,0,20);
            Quantity(r,"surplus limit",10,100,100,100,25,0,0,0,15);
            Quantity(r,"capacity limit",10,100,100,13,100,0,0,0,13);
            Quantity(r,"export limit",10,100,12,100,100,0,0,0,12);
            Quantity(r,"inbound complete",0,50,100,100,100,20,30,0,0);
            Quantity(r,"inbound excess",0,50,100,100,100,20,40,0,0);
            Quantity(r,"inbound partial",0,50,100,100,100,20,10,0,20);
            Quantity(r,"reserve equal",20,100,100,100,20,0,0,0,0);
            Quantity(r,"reserve below",20,100,100,100,19,0,0,0,0);
            Quantity(r,"large reserved",0,100,100,100,17,0,0,1000,17);
            Quantity(r,"zero export",0,100,0,100,100,0,0,0,0);
            Quantity(r,"target zero",0,0,100,100,100,0,0,0,0);
            Quantity(r,"exact deficit",0,20,100,100,100,0,0,0,20);
            Quantity(r,"one surplus",20,100,100,100,21,0,0,0,1);
            Quantity(r,"one capacity",0,100,100,1,100,0,0,0,1);
            Quantity(r,"one export",0,100,1,100,100,0,0,0,1);
            Add(r,"plan disabled",delegate { var e=Setup(0,10,10,10); e.SetRouteEnabled("route-a",false); PureAssert.AreEqual(0,Plan(e,10,10,0,0,0).Count); });
            Add(r,"plan before due",delegate { PureAssert.AreEqual(0,Plan(Setup(0,10,10,10),9,10,0,0,0).Count); });
            Add(r,"plan exactly due",delegate { PureAssert.AreEqual(1,Plan(Setup(0,10,10,10),10,10,0,0,0).Count); });
            Add(r,"plan after dispatch",delegate { var e=Setup(0,10,10,10); e.RecordRouteDispatched("c","route-a",10); PureAssert.AreEqual(0,Plan(e,19,10,0,0,0).Count); PureAssert.AreEqual(1,Plan(e,20,10,0,0,0).Count); });
            Add(r,"plan shared source",delegate { var e=Setup(10,100,100,100); e.UpsertPolicy(new SiteStockpilePolicy("third","steel",0,100,100)); e.RegisterRoute("route-b","src","third","steel",10,100,0); var x=e.GenerateDueShipments(10,new SiteInventorySnapshot[]{Inv("src",70,0,0),Inv("dst",60,0,0),Inv("third",0,0,0)}); PureAssert.AreEqual(2,x.Count); PureAssert.AreEqual("route-a",x[0].RouteId); PureAssert.AreEqual(40,x[0].Quantity); PureAssert.AreEqual(20,x[1].Quantity); PureAssert.AreEqual(20,x[1].SourceSurplusBefore); });
            Add(r,"plan shared destination",delegate { var e=Setup(0,60,100,100); e.UpsertPolicy(new SiteStockpilePolicy("third","steel",0,0,100)); e.RegisterRoute("route-b","third","dst","steel",10,100,0); var x=e.GenerateDueShipments(10,new SiteInventorySnapshot[]{Inv("src",40,0,0),Inv("dst",0,0,0),Inv("third",100,0,0)}); PureAssert.AreEqual(2,x.Count); PureAssert.AreEqual(40,x[0].Quantity); PureAssert.AreEqual(20,x[1].Quantity); PureAssert.AreEqual(20,x[1].DestinationDeficitBefore); });
            Add(r,"plan missing source policy",delegate { var e=Engine(); e.RegisterRoute("r","src","dst","steel",1,1,0); e.UpsertPolicy(new SiteStockpilePolicy("dst","steel",0,10,10)); PureAssert.AreEqual(0,Plan(e,10,10,0,0,0).Count); });
            Add(r,"plan missing destination policy",delegate { var e=Engine(); e.RegisterRoute("r","src","dst","steel",1,1,0); e.UpsertPolicy(new SiteStockpilePolicy("src","steel",0,0,10)); PureAssert.AreEqual(0,Plan(e,10,10,0,0,0).Count); });
            Add(r,"plan missing source inventory",delegate { PureAssert.AreEqual(0,Setup(0,10,10,10).GenerateDueShipments(10,new SiteInventorySnapshot[]{Inv("dst",0,0,0)}).Count); });
            Add(r,"plan missing destination inventory",delegate { PureAssert.AreEqual(0,Setup(0,10,10,10).GenerateDueShipments(10,new SiteInventorySnapshot[]{Inv("src",10,0,0)}).Count); });
            Add(r,"plan duplicate inventory",delegate { Reject(delegate { Engine().GenerateDueShipments(0,new SiteInventorySnapshot[]{Inv("s",0,0,0),Inv("s",1,0,0)}); }); });
            Add(r,"plan negative tick",delegate { Reject(delegate { Engine().GenerateDueShipments(-1,new SiteInventorySnapshot[0]); }); });
            Add(r,"plan null inventories",delegate { Reject(delegate { Engine().GenerateDueShipments(0,null); }); });
            Add(r,"disruption future start",delegate { var e=Setup(0,10,10,10); Event(e,"c",SiteStrategicEventKind.SupplyDisruption,"route-a",20,10,1f); PureAssert.AreEqual(1,Plan(e,10,10,0,0,0).Count); PureAssert.AreEqual(0,Plan(e,20,10,0,0,0).Count); });
            Add(r,"disruption active",delegate { var e=Setup(0,10,10,10); Event(e,"c",SiteStrategicEventKind.SupplyDisruption,"route-a",10,10,1f); PureAssert.AreEqual(0,Plan(e,10,10,0,0,0).Count); });
            Add(r,"disruption expires",delegate { var e=Setup(0,10,10,10); Event(e,"c",SiteStrategicEventKind.SupplyDisruption,"route-a",10,10,1f); PureAssert.AreEqual(1,Plan(e,20,10,0,0,0).Count); });
            Add(r,"disruption early resolution",delegate { var e=Setup(0,10,10,10); var x=Event(e,"c",SiteStrategicEventKind.SupplyDisruption,"route-a",10,10,1f); e.ResolveEvent("done",x.EventId,11); PureAssert.AreEqual(1,Plan(e,11,10,0,0,0).Count); });
            Add(r,"disruption remaining overlap",delegate { var e=Setup(0,10,10,10); var x=Event(e,"a",SiteStrategicEventKind.SupplyDisruption,"route-a",10,10,1f); Event(e,"b",SiteStrategicEventKind.SupplyDisruption,"route-a",10,20,1f); e.ResolveEvent("done",x.EventId,11); PureAssert.AreEqual(30L,e.ReadRoutes()[0].DisruptedUntilTick); PureAssert.AreEqual(0,Plan(e,11,10,0,0,0).Count); e.Validate(); });
            Add(r,"disruption unknown route",delegate { Reject(delegate { Event(Engine(),"a",SiteStrategicEventKind.SupplyDisruption,"missing",0,10,1f); }); });
            Add(r,"disruption multiplier",delegate { var e=Setup(0,10,10,10); Reject(delegate { Event(e,"a",SiteStrategicEventKind.SupplyDisruption,"route-a",0,10,0.5f); }); });
            Add(r,"damage zero",delegate { var e=Engine(); Event(e,"a",SiteStrategicEventKind.FacilityDamage,null,0,10,0f); PureAssert.AreEqual(0f,e.GetSiteProductionEfficiency("src",0)); });
            Add(r,"damage upper",delegate { var e=Engine(); Event(e,"a",SiteStrategicEventKind.FacilityDamage,null,0,10,0.99f); PureAssert.AreEqual(0.99f,e.GetSiteProductionEfficiency("src",0)); });
            Add(r,"damage multiplies",delegate { var e=Engine(); Event(e,"a",SiteStrategicEventKind.FacilityDamage,null,0,10,0.5f); Event(e,"b",SiteStrategicEventKind.FacilityDamage,null,0,10,0.5f); PureAssert.AreEqual(0.25f,e.GetSiteProductionEfficiency("src",0)); });
            Add(r,"damage resolved",delegate { var e=Engine(); var x=Event(e,"a",SiteStrategicEventKind.FacilityDamage,null,0,10,0.5f); e.ResolveEvent("b",x.EventId,1); PureAssert.AreEqual(1f,e.GetSiteProductionEfficiency("src",1)); });
            Add(r,"damage negative",delegate { Reject(delegate { Event(Engine(),"a",SiteStrategicEventKind.FacilityDamage,null,0,10,-0.1f); }); });
            Add(r,"damage one",delegate { Reject(delegate { Event(Engine(),"a",SiteStrategicEventKind.FacilityDamage,null,0,10,1f); }); });
            Add(r,"damage route rejected",delegate { Reject(delegate { Event(Engine(),"a",SiteStrategicEventKind.FacilityDamage,"route-a",0,10,0.5f); }); });
            Add(r,"harvest lower",delegate { var e=Engine(); Event(e,"a",SiteStrategicEventKind.BumperHarvest,null,0,10,1.01f); PureAssert.AreEqual(1.01f,e.GetSiteProductionEfficiency("src",0)); });
            Add(r,"harvest upper",delegate { var e=Engine(); Event(e,"a",SiteStrategicEventKind.BumperHarvest,null,0,10,2f); PureAssert.AreEqual(2f,e.GetSiteProductionEfficiency("src",0)); });
            Add(r,"harvest clamp",delegate { var e=Engine(); Event(e,"a",SiteStrategicEventKind.BumperHarvest,null,0,10,2f); Event(e,"b",SiteStrategicEventKind.BumperHarvest,null,0,10,2f); PureAssert.AreEqual(2f,e.GetSiteProductionEfficiency("src",0)); });
            Add(r,"harvest one rejected",delegate { Reject(delegate { Event(Engine(),"a",SiteStrategicEventKind.BumperHarvest,null,0,10,1f); }); });
            Add(r,"harvest above upper",delegate { Reject(delegate { Event(Engine(),"a",SiteStrategicEventKind.BumperHarvest,null,0,10,2.01f); }); });
            Add(r,"event replay",delegate { var e=Engine(); var a=Event(e,"c",SiteStrategicEventKind.FacilityDamage,null,0,10,0.5f); var b=Event(e,"c",SiteStrategicEventKind.FacilityDamage,null,0,10,0.5f); PureAssert.AreEqual(a.EventId,b.EventId); PureAssert.AreEqual(1,e.ReadEvents().Count); });
            Add(r,"event cause conflict",delegate { var e=Engine(); Event(e,"c",SiteStrategicEventKind.FacilityDamage,null,0,10,0.5f); Reject(delegate { Event(e,"c",SiteStrategicEventKind.FacilityDamage,null,0,11,0.5f); }); });
            Add(r,"resolve replay",delegate { var e=Engine(); var x=Event(e,"a",SiteStrategicEventKind.FacilityDamage,null,0,10,0.5f); e.ResolveEvent("b",x.EventId,1); PureAssert.IsTrue(e.ResolveEvent("b",x.EventId,1).Resolved); });
            Add(r,"resolve changed replay",delegate { var e=Engine(); var x=Event(e,"a",SiteStrategicEventKind.FacilityDamage,null,0,10,0.5f); e.ResolveEvent("b",x.EventId,1); Reject(delegate { e.ResolveEvent("b",x.EventId,2); }); });
            Add(r,"resolve twice",delegate { var e=Engine(); var x=Event(e,"a",SiteStrategicEventKind.FacilityDamage,null,0,10,0.5f); e.ResolveEvent("b",x.EventId,1); Reject(delegate { e.ResolveEvent("c",x.EventId,1); }); });
            Add(r,"resolve before start",delegate { var e=Engine(); var x=Event(e,"a",SiteStrategicEventKind.FacilityDamage,null,10,10,0.5f); Reject(delegate { e.ResolveEvent("b",x.EventId,9); }); });
            Add(r,"cross operation cause",delegate { var e=Setup(0,10,10,10); e.RecordRouteDispatched("c","route-a",0); Reject(delegate { Event(e,"c",SiteStrategicEventKind.FacilityDamage,null,0,10,0.5f); }); });
            Add(r,"resolve event cause collision",delegate { var e=Engine(); var x=Event(e,"a",SiteStrategicEventKind.FacilityDamage,null,0,10,0.5f); Reject(delegate { e.ResolveEvent("a",x.EventId,1); }); });
            Add(r,"xml empty roundtrip",delegate { var e=Engine(); e.Validate(); string xml=MultiSiteLogisticsXmlCodec.Serialize(e); PureAssert.AreEqual(xml,MultiSiteLogisticsXmlCodec.Serialize(MultiSiteLogisticsXmlCodec.Deserialize(xml,"scope"))); });
            Add(r,"xml complex roundtrip",delegate { var e=Complex(); e.Validate(); string xml=MultiSiteLogisticsXmlCodec.Serialize(e); var d=MultiSiteLogisticsXmlCodec.Deserialize(xml,"scope"); PureAssert.AreEqual(xml,MultiSiteLogisticsXmlCodec.Serialize(d)); PureAssert.AreEqual(e.GetSiteProductionEfficiency("src",15),d.GetSiteProductionEfficiency("src",15)); PureAssert.AreEqual(e.ReadRoutes()[0].DisruptedUntilTick,d.ReadRoutes()[0].DisruptedUntilTick); var inv=new SiteInventorySnapshot[]{Inv("src",100,0,0),Inv("dst",0,0,0),Inv("other",0,0,0)}; var a=e.GenerateDueShipments(30,inv); var b=d.GenerateDueShipments(30,inv); PureAssert.IsTrue(a.Count>0); PureAssert.AreEqual(a.Count,b.Count); for(int i=0;i<a.Count;i++) { PureAssert.AreEqual(a[i].RouteId,b[i].RouteId); PureAssert.AreEqual(a[i].Quantity,b[i].Quantity); } });
            Add(r,"xml dtd",delegate { PureAssert.Throws<XmlException>(delegate { MultiSiteLogisticsXmlCodec.Deserialize("<!DOCTYPE MultiSiteLogistics [<!ENTITY x 'a'>]><MultiSiteLogistics>&x;</MultiSiteLogistics>"); }); });
            Add(r,"xml root name",delegate { string xml=MultiSiteLogisticsXmlCodec.Serialize(Engine()).Replace("MultiSiteLogistics","WrongRoot"); PureAssert.Throws<FormatException>(delegate { MultiSiteLogisticsXmlCodec.Deserialize(xml); }); });
            Add(r,"xml scope mismatch",delegate { string xml=MultiSiteLogisticsXmlCodec.Serialize(Engine()); PureAssert.Throws<FormatException>(delegate { MultiSiteLogisticsXmlCodec.Deserialize(xml,"other"); }); });
            Add(r,"xml digest mismatch",delegate { string xml=MultiSiteLogisticsXmlCodec.Serialize(Engine()).Replace("scope=\"scope\"","scope=\"other\""); PureAssert.Throws<FormatException>(delegate { MultiSiteLogisticsXmlCodec.Deserialize(xml); }); });
            Add(r,"xml null engine",delegate { PureAssert.Throws<InvalidOperationException>(delegate { MultiSiteLogisticsXmlCodec.Serialize(null); }); });
            Add(r,"xml faulted engine",delegate { var e=Engine(); e.Routes.Add("bad",new ScheduledRouteSnapshot("bad","s","s","i",1,1,0,-1,true)); PureAssert.Throws<InvalidOperationException>(delegate { e.Validate(); }); PureAssert.IsTrue(e.IsFaulted); PureAssert.Throws<InvalidOperationException>(delegate { MultiSiteLogisticsXmlCodec.Serialize(e); }); });
            BadXml(r,"format",delegate(XmlDocument d) { d.DocumentElement.SetAttribute("format","2"); });
            BadXml(r,"root unknown attribute",delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra","x"); });
            BadXml(r,"section unknown attribute",delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/MultiSiteLogistics/routes")).SetAttribute("extra","x"); });
            BadXml(r,"unknown section",delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("extra")); });
            BadXml(r,"duplicate section",delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.SelectSingleNode("/MultiSiteLogistics/routes").CloneNode(true)); });
            BadXml(r,"missing section",delegate(XmlDocument d) { var n=d.SelectSingleNode("/MultiSiteLogistics/routes"); n.ParentNode.RemoveChild(n); });
            BadXml(r,"missing root attribute",delegate(XmlDocument d) { d.DocumentElement.RemoveAttribute("scope"); });
            BadXml(r,"count mismatch",delegate(XmlDocument d) { d.DocumentElement.SetAttribute("routeCount","9"); });
            BadXml(r,"invalid count",delegate(XmlDocument d) { d.DocumentElement.SetAttribute("routeCount","abc"); });
            BadXml(r,"unknown route attribute",delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//route")).SetAttribute("extra","x"); });
            BadXml(r,"missing route attribute",delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//route")).RemoveAttribute("capacity"); });
            BadXml(r,"unknown route child",delegate(XmlDocument d) { d.SelectSingleNode("//route").AppendChild(d.CreateElement("extra")); });
            BadXml(r,"unknown collection child",delegate(XmlDocument d) { d.SelectSingleNode("//routes").AppendChild(d.CreateElement("unknown")); });
            BadXml(r,"invalid enum",delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//event")).SetAttribute("kind","3"); });
            BadXml(r,"invalid integer",delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//route")).SetAttribute("capacity","abc"); });
            BadXml(r,"invalid boolean",delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//route")).SetAttribute("enabled","yes"); });
            BadXml(r,"float NaN",delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//event")).SetAttribute("multiplier","NaN"); });
            BadXml(r,"float Infinity",delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//event")).SetAttribute("multiplier","Infinity"); });
            BadXml(r,"float invalid",delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//event")).SetAttribute("multiplier","abc"); });
            BadXml(r,"event digest",delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//event")).SetAttribute("digest","bad"); });
            BadXml(r,"disruption mismatch",delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//route[@id='route-a']")).SetAttribute("disruptedUntil","999"); });
            BadXml(r,"duplicate policy",delegate(XmlDocument d) { var n=d.SelectSingleNode("//policy"); n.ParentNode.AppendChild(n.CloneNode(true)); d.DocumentElement.SetAttribute("policyCount","4"); });
            BadXml(r,"missing policy item",delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//policy")).RemoveAttribute("item"); });
            BadXml(r,"dispatch missing cause",delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//dispatch")).RemoveAttribute("cause"); });
        }
    }
}
