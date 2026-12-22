using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class DelegatedSiteSpecializationTests
    {
        private static readonly DelegatedSiteSpecialization[] Kinds = { DelegatedSiteSpecialization.AgriculturalVillage, DelegatedSiteSpecialization.MiningOutpost, DelegatedSiteSpecialization.TradingPost, DelegatedSiteSpecialization.Waystation };
        private static HashSet<string> Research() { return new HashSet<string> { "research" }; }
        private static DelegatedSiteSpecializationModel Make(DelegatedSiteSpecialization kind, int soil, int deposit, int capacity, int start, int end, int fertility)
        { return new DelegatedSiteSpecializationModel("site", kind, "facility", 100, 50, 20, "research", fertility, start, end, soil, deposit, capacity); }
        private static DelegatedSiteSpecializationModel Ready(DelegatedSiteSpecialization kind)
        {
            var m = Make(kind, 20, 20, 10, 10, 30, 100);
            m.AddPhysicalStock("seeds", "Seeds", 20); m.AddPhysicalStock("goods", "Goods", 20);
            m.AddPhysicalStock("tariff", "Tariff", 20); m.AddPhysicalStock("rations", "Rations", 20);
            m.AddPhysicalStock("repair-stock", "RepairMaterials", 20); return m;
        }
        private static string Item(DelegatedSiteSpecialization k) { return k == DelegatedSiteSpecialization.AgriculturalVillage ? "Seeds" : k == DelegatedSiteSpecialization.MiningOutpost ? "Ore" : k == DelegatedSiteSpecialization.TradingPost ? "Goods" : "Rations"; }
        private static string Output(DelegatedSiteSpecialization k) { return k == DelegatedSiteSpecialization.AgriculturalVillage ? "Crops" : Item(k); }
        private static DelegatedSiteProductionReceipt Job(DelegatedSiteSpecializationModel m, string key, int n, int day, long period, ISet<string> research) { return m.CompleteJob(key, Item(m.Specialization), n, day, period, research); }
        private static void Add(TestSuiteRunner r, string name, Action action) { r.Add("specialization " + name, action); }
        private static void Invalid(Action action) { PureAssert.Throws<InvalidOperationException>(action); }
        private static string Save(DelegatedSiteSpecializationModel m) { return DelegatedSiteSpecializationXmlCodec.Serialize(m); }
        private static DelegatedSiteSpecializationModel Load(DelegatedSiteSpecializationModel m) { return DelegatedSiteSpecializationXmlCodec.Deserialize(Save(m)); }
        private static void RejectXml(string xml)
        {
            try { DelegatedSiteSpecializationXmlCodec.Deserialize(xml); }
            catch (FormatException) { return; } catch (ArgumentException) { return; } catch (InvalidOperationException) { return; } catch (XmlException) { return; } catch (OverflowException) { return; }
            throw new Exception("Corrupt XML was accepted");
        }
        private static string Mutate(string xml, Action<XmlDocument> edit, bool rehash)
        {
            var d = new XmlDocument(); d.LoadXml(xml); edit(d);
            if (rehash) d.DocumentElement.SetAttribute("digest", DelegatedSiteSpecializationXmlCodec.Hash(d.DocumentElement.FirstChild.OuterXml));
            return d.OuterXml;
        }
        private static XmlElement Site(XmlDocument d) { return (XmlElement)d.DocumentElement.FirstChild; }
        private static void XmlCase(TestSuiteRunner r, string name, Action<XmlDocument> edit)
        {
            Add(r, "xml rejects " + name, delegate { var m = Ready(DelegatedSiteSpecialization.MiningOutpost); Job(m, "job1", 2, 10, 1, Research()); RejectXml(Mutate(Save(m), edit, true)); });
        }
        public static void Register(TestSuiteRunner r)
        {
            foreach (DelegatedSiteSpecialization value in Kinds)
            {
                DelegatedSiteSpecialization k = value;
                Add(r, k + " creation", delegate { var m=Ready(k); PureAssert.AreEqual(k,m.Specialization); PureAssert.AreEqual("site",m.SiteId); PureAssert.AreEqual("facility",m.FacilityId); PureAssert.AreEqual(100,m.FacilityHealth); });
                Add(r, k + " output and conservation", delegate { var m=Ready(k); var x=Job(m,"job",3,10,1,Research()); PureAssert.AreEqual(Output(k),x.ItemId); PureAssert.AreEqual(3,x.Quantity); PureAssert.AreEqual("site",x.HolderId); PureAssert.AreEqual(3,m.ProducedQuantity(Output(k))); PureAssert.IsTrue(m.VerifyConservation()); });
                Add(r, k + " research blocked", delegate { var m=Ready(k); string before=Save(m); Invalid(delegate { Job(m,"job",1,10,1,new HashSet<string>()); }); PureAssert.AreEqual(before,Save(m)); });
                Add(r, k + " null research blocked", delegate { var m=Ready(k); Invalid(delegate { Job(m,"job",1,10,1,null); }); });
                Add(r, k + " damage halts and repair restores", delegate { var m=Ready(k); m.ApplyFacilityDamage("hit",60); Invalid(delegate { Job(m,"job",1,10,1,Research()); }); m.RepairFacility("fix",10); PureAssert.AreEqual(50,m.FacilityHealth); PureAssert.AreEqual(10,m.StockQuantity("RepairMaterials")); PureAssert.IsFalse(m.FacilityNeedsRepair); Job(m,"job",1,10,1,Research()); PureAssert.IsTrue(m.VerifyConservation()); });
                Add(r, k + " insufficient repair", delegate { var m=Ready(k); m.ApplyFacilityDamage("hit",60); string s=Save(m); Invalid(delegate { m.RepairFacility("fix",21); }); PureAssert.AreEqual(s,Save(m)); });
                Add(r, k + " replay after reload", delegate { var m=Ready(k); var first=Job(m,"job",2,10,1,Research()); var copy=Load(m); string s=Save(copy); var second=Job(copy,"job",2,10,1,null); PureAssert.AreEqual(first.OutputId,second.OutputId); PureAssert.AreEqual(s,Save(copy)); PureAssert.AreEqual(2,copy.ProducedQuantity(Output(k))); PureAssert.IsTrue(copy.VerifyConservation()); });
                Add(r, k + " conflicting quantity", delegate { var m=Ready(k); Job(m,"job",2,10,1,Research()); var copy=Load(m); string s=Save(copy); Invalid(delegate { Job(copy,"job",3,10,1,Research()); }); PureAssert.AreEqual(s,Save(copy)); });
                Add(r, k + " conflicting day", delegate { var m=Ready(k); Job(m,"job",2,10,1,Research()); Invalid(delegate { Job(m,"job",2,11,1,Research()); }); });
                Add(r, k + " conflicting period", delegate { var m=Ready(k); Job(m,"job",2,10,1,Research()); Invalid(delegate { Job(m,"job",2,10,2,Research()); }); });
                Add(r, k + " conflicting operation", delegate { var m=Ready(k); Job(m,"job",2,10,1,Research()); Invalid(delegate { m.AddPhysicalStock("job","Goods",2); }); });
                Add(r, k + " round trip canonical", delegate { var m=Ready(k); Job(m,"job",2,10,1,Research()); m.ApplyFacilityDamage("hit",5); m.RepairFacility("fix",5); var copy=Load(m); PureAssert.AreEqual(Save(m),Save(copy)); PureAssert.AreEqual(m.StateDigest,copy.StateDigest); PureAssert.IsTrue(copy.VerifyConservation()); });
                Add(r, k + " zero workers", delegate { var m=Ready(k); m.AssignWorkers("workers",0); Invalid(delegate { Job(m,"job",1,10,1,Research()); }); });
                Add(r, k + " worker quota", delegate { var m=Ready(k); m.AssignWorkers("workers",2); Invalid(delegate { Job(m,"job",3,10,1,Research()); }); Job(m,"ok",2,10,1,Research()); });
                Add(r, k + " zero quantity", delegate { var m=Ready(k); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Job(m,"job",0,10,1,Research()); }); });
                Add(r, k + " invalid day low", delegate { var m=Ready(k); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Job(m,"job",1,-1,1,Research()); }); });
                Add(r, k + " invalid day high", delegate { var m=Ready(k); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Job(m,"job",1,60,1,Research()); }); });
                Add(r, k + " negative period", delegate { var m=Ready(k); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Job(m,"job",1,10,-1,Research()); }); });
                Add(r, k + " stock replay", delegate { var m=Ready(k); var copy=Load(m); copy.AddPhysicalStock("goods","Goods",20); PureAssert.AreEqual(20,copy.StockQuantity("Goods")); PureAssert.IsTrue(copy.VerifyConservation()); });
                Add(r, k + " stock conflict", delegate { var m=Ready(k); Invalid(delegate { m.AddPhysicalStock("goods","Goods",21); }); });
            }
            Add(r,"shared research unlocks two sites",delegate { var shared=new HashSet<string>(); var a=Ready(Kinds[0]); var b=Ready(Kinds[1]); Invalid(delegate { Job(a,"a",1,10,1,shared); }); Invalid(delegate { Job(b,"b",1,10,1,shared); }); shared.Add("research"); Job(a,"a",1,10,1,shared); Job(b,"b",1,10,1,shared); PureAssert.AreEqual(1,a.ProducedQuantity("Crops")); PureAssert.AreEqual(1,b.ProducedQuantity("Ore")); });
            for (int day=0;day<60;day++) { int d=day; Add(r,"season ordinary day " + d,delegate { var m=Ready(Kinds[0]); if(d>=10 && d<=30) { Job(m,"j",1,d,0,Research()); PureAssert.AreEqual(1,m.ProducedQuantity("Crops")); } else Invalid(delegate { Job(m,"j",1,d,0,Research()); }); }); }
            foreach(int day in new int[]{0,1,9,10,29,30,31,49,50,59}) { int d=day; Add(r,"season wraps day " + d,delegate { var m=Make(Kinds[0],10,0,0,50,10,100); m.AddPhysicalStock("s","Seeds",10); if(d>=50 || d<=10) Job(m,"j",1,d,0,Research()); else Invalid(delegate { Job(m,"j",1,d,0,Research()); }); }); }
            for(int deposit=0;deposit<=12;deposit++) { int n=deposit; Add(r,"finite deposit " + n,delegate { var m=Make(Kinds[1],0,n,0,0,59,100); if(n>0) Job(m,"mine",n,0,0,Research()); PureAssert.AreEqual(0,m.DepositRemaining); PureAssert.AreEqual(n,m.ProducedQuantity("Ore")); var copy=Load(m); string s=Save(copy); Invalid(delegate { Job(copy,"extra",1,0,0,Research()); }); PureAssert.AreEqual(s,Save(copy)); PureAssert.IsTrue(copy.VerifyConservation()); }); }
            foreach(DelegatedSiteSpecialization value in new DelegatedSiteSpecialization[]{Kinds[2],Kinds[3]}) { DelegatedSiteSpecialization k=value; for(int n=0;n<=10;n++) { int q=n; Add(r,k+" capacity " + q,delegate { var m=Make(k,0,0,q,0,59,100); m.AddPhysicalStock("stock",Item(k),20); if(k==Kinds[2]) m.AddPhysicalStock("fee","Tariff",20); if(q>0) Job(m,"first",q,0,1,Research()); Invalid(delegate { Job(m,"overflow",1,0,1,Research()); }); if(q>0) Job(m,"next",1,0,2,Research()); PureAssert.IsTrue(m.VerifyConservation()); }); } }
            Add(r,"agriculture exact material and soil audit",delegate { var m=Make(Kinds[0],7,0,0,0,59,75); m.AddPhysicalStock("s","Seeds",9); var x=Job(m,"crop",4,0,0,Research()); PureAssert.AreEqual(5,m.StockQuantity("Seeds")); PureAssert.AreEqual(3,m.SoilRemaining); PureAssert.AreEqual(3,x.Quantity); PureAssert.AreEqual(3,m.ProducedQuantity("Crops")); PureAssert.IsTrue(m.VerifyConservation()); });
            Add(r,"trade exact material and tariff audit",delegate { var m=Ready(Kinds[2]); Job(m,"trade",4,10,0,Research()); PureAssert.AreEqual(16,m.StockQuantity("Goods")); PureAssert.AreEqual(16,m.StockQuantity("Tariff")); PureAssert.AreEqual(4,m.ProducedQuantity("Goods")); PureAssert.IsTrue(m.VerifyConservation()); });
            Add(r,"waystation exact ration audit",delegate { var m=Ready(Kinds[3]); Job(m,"rest",4,10,0,Research()); PureAssert.AreEqual(16,m.StockQuantity("Rations")); PureAssert.AreEqual(4,m.ProducedQuantity("Rations")); PureAssert.IsTrue(m.VerifyConservation()); });
            Add(r,"soil exhausted",delegate { var m=Make(Kinds[0],2,0,0,0,59,100); m.AddPhysicalStock("s","Seeds",3); Job(m,"first",2,0,0,Research()); Invalid(delegate { Job(m,"next",1,0,0,Research()); }); PureAssert.AreEqual(1,m.StockQuantity("Seeds")); });
            Add(r,"zero fertility",delegate { var m=Make(Kinds[0],2,0,0,0,59,0); m.AddPhysicalStock("s","Seeds",2); Invalid(delegate { Job(m,"j",1,0,0,Research()); }); });
            Add(r,"digest changed",delegate { var s=Save(Ready(Kinds[1])); RejectXml(s.Replace("digest=\"", "digest=\"0")); });
            Add(r,"DTD prohibited",delegate { RejectXml("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///secret'>]><specializationState>&e;</specializationState>"); });
            Add(r,"malformed XML",delegate { RejectXml("<specializationState><site></specializationState>"); });
            Add(r,"duplicate job ID",delegate { var m=Ready(Kinds[1]); Job(m,"job1",2,10,1,Research()); RejectXml(Mutate(Save(m),delegate(XmlDocument d) { var site=Site(d); site.AppendChild(site.LastChild.CloneNode(true)); },true)); });
            XmlCase(r,"negative deposit",delegate(XmlDocument d){ Site(d).SetAttribute("deposit","-1"); });
            XmlCase(r,"negative initial HP",delegate(XmlDocument d){ Site(d).SetAttribute("health","-1"); });
            XmlCase(r,"negative stock",delegate(XmlDocument d){ ((XmlElement)Site(d).FirstChild).SetAttribute("amount","-1"); });
            XmlCase(r,"negative soil",delegate(XmlDocument d){ Site(d).SetAttribute("soil","-1"); });
            XmlCase(r,"negative workers",delegate(XmlDocument d){ Site(d).SetAttribute("workers","-1"); });
            XmlCase(r,"negative capacity",delegate(XmlDocument d){ Site(d).SetAttribute("capacity","-1"); });
            XmlCase(r,"health over maximum",delegate(XmlDocument d){ Site(d).SetAttribute("health","101"); });
            XmlCase(r,"invalid threshold",delegate(XmlDocument d){ Site(d).SetAttribute("threshold","0"); });
            XmlCase(r,"invalid fertility",delegate(XmlDocument d){ Site(d).SetAttribute("fertility","101"); });
            XmlCase(r,"invalid season start",delegate(XmlDocument d){ Site(d).SetAttribute("seasonStart","60"); });
            XmlCase(r,"invalid season end",delegate(XmlDocument d){ Site(d).SetAttribute("seasonEnd","60"); });
            XmlCase(r,"unknown specialization",delegate(XmlDocument d){ Site(d).SetAttribute("specialization","99"); });
            XmlCase(r,"unknown version",delegate(XmlDocument d){ Site(d).SetAttribute("version","2"); });
            XmlCase(r,"missing identifier",delegate(XmlDocument d){ Site(d).RemoveAttribute("id"); });
            XmlCase(r,"empty research",delegate(XmlDocument d){ Site(d).SetAttribute("research",""); });
            XmlCase(r,"unknown event",delegate(XmlDocument d){ ((XmlElement)Site(d).LastChild).SetAttribute("kind","bogus"); });
            XmlCase(r,"negative job amount",delegate(XmlDocument d){ ((XmlElement)Site(d).LastChild).SetAttribute("amount","-1"); });
            XmlCase(r,"negative period",delegate(XmlDocument d){ ((XmlElement)Site(d).LastChild).SetAttribute("period","-1"); });
            XmlCase(r,"job beyond deposit",delegate(XmlDocument d){ ((XmlElement)Site(d).LastChild).SetAttribute("amount","21"); });
            XmlCase(r,"job wrong item",delegate(XmlDocument d){ ((XmlElement)Site(d).LastChild).SetAttribute("item","Seeds"); });
            XmlCase(r,"unexpected site attribute",delegate(XmlDocument d){ Site(d).SetAttribute("extra","x"); });
            XmlCase(r,"unexpected event attribute",delegate(XmlDocument d){ ((XmlElement)Site(d).LastChild).SetAttribute("extraField","x"); });
            XmlCase(r,"event nested content",delegate(XmlDocument d){ ((XmlElement)Site(d).LastChild).InnerText="x"; });
            XmlCase(r,"extra root child",delegate(XmlDocument d){ d.DocumentElement.AppendChild(d.CreateElement("other")); });
        }
    }
}
