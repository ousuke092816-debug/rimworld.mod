using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class OrbitalGravshipExpeditionFuelModelTests
{
    static int passed, failed;
    static void Check(bool b, string name) { if (b) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action a, string name) { try { a(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static OrbitalCargo C(string id, decimal mass, decimal value) { return new OrbitalCargo(id, mass, value); }
    static OrbitalGravshipExpeditionFuelModel M(string[] d, OrbitalCargo[] c, decimal cap, decimal fuel, decimal dist, decimal bf, decimal mf, decimal br, decimal mr, decimal limit) { return new OrbitalGravshipExpeditionFuelModel(d,c,cap,fuel,dist,bf,mf,br,mr,limit); }
    static OrbitalGravshipExpeditionFuelModel Basic(OrbitalCargo[] c) { return M(new string[]{"Odyssey"},c,10,100,2,1,1,0.1m,0.05m,1); }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<expedition", StringComparison.Ordinal);
        int end = xml.LastIndexOf("</orbital>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end-start);
        byte[] bytes; using (SHA256 sha = SHA256.Create()) { bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload)); }
        StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2"));
        return "<orbital digest=\"" + b.ToString() + "\">" + payload + "</orbital>";
    }
    public static int Main() {
        string[] od = {"Odyssey"}; OrbitalCargo[] empty = new OrbitalCargo[0];
        OrbitalGravshipExpeditionFuelModel m = Basic(new OrbitalCargo[]{C("b",4,6), C("a",3,5), C("c",7,10)});
        Check(m.FuelFor(3)==8, "fuel formula"); Check(m.RiskFor(3)==0.25m, "risk formula"); Check(m.RiskFor(100)==1, "risk cap");
        IList<OrbitalCargo> best = m.OptimizeCargo(); Check(best.Count==2 && best[0].Id=="a" && best[1].Id=="c", "optimal subset");
        Check(Basic(empty).OptimizeCargo().Count==0, "empty feasible");
        Check(M(od,empty,1,1,2,1,0,0,0,1).OptimizeCargo()==null, "empty fuel infeasible");
        Check(M(od,empty,1,10,1,0,0,0.5m,0,0.4m).OptimizeCargo()==null, "empty risk infeasible");
        Check(Basic(new OrbitalCargo[]{C("a",10,1)}).OptimizeCargo().Count==1, "capacity equality");
        Check(M(od,new OrbitalCargo[]{C("a",2,1)},2,3,1,1,1,0,0,1).OptimizeCargo().Count==1, "fuel equality");
        Check(M(od,new OrbitalCargo[]{C("a",2,1)},2,3,1,1,1,0,0.25m,0.5m).OptimizeCargo().Count==1, "risk equality");
        Check(M(od,new OrbitalCargo[]{C("a",2,5),C("b",1,5)},2,100,2,1,1,0,0,1).OptimizeCargo()[0].Id=="b", "tie lower mass");
        Check(M(od,new OrbitalCargo[]{C("a",1,5),C("b",1,5)},1,10,1,0,0,0,0,1).OptimizeCargo()[0].Id=="a", "tie ordinal");
        Check(Basic(new OrbitalCargo[]{C("a",1,0)}).OptimizeCargo().Count==0, "zero value tie");
        for(int mask=0; mask<8; mask++) { List<string> d = new List<string>(); d.Add("Odyssey"); if((mask&1)!=0)d.Add("Royalty"); if((mask&2)!=0)d.Add("Ideology"); if((mask&4)!=0)d.Add("Biotech"); OrbitalGravshipExpeditionFuelModel x=M(d.ToArray(),empty,1,0,1,0,0,0,0,0); Check(x.Dlcs.Count==d.Count,"dlc combination " + mask); Check(OrbitalGravshipExpeditionFuelModel.FromXml(x.ToXml()).ToXml()==x.ToXml(),"dlc roundtrip " + mask); }
        Check(M(od,empty,1000000,1000000,1000000,1000000,1000000,1,1,1).Capacity==1000000, "max values");
        Check(C(new string('x',128),1000000,0).Mass==1000000,"cargo boundaries");
        Reject(delegate { C(null,1,1); },"null id"); Reject(delegate { C("",1,1); },"empty id"); Reject(delegate { C(" a",1,1); },"id whitespace"); Reject(delegate { C(new string('x',129),1,1); },"id length"); Reject(delegate { C("x\u0001",1,1); },"id XML char");
        Reject(delegate { C("x",0,1); },"zero mass"); Reject(delegate { C("x",-1,1); },"negative mass"); Reject(delegate { C("x",1000001,1); },"mass max"); Reject(delegate { C("x",1,-1); },"negative value"); Reject(delegate { C("x",1,1000001); },"value max");
        Reject(delegate { M(null,empty,1,1,1,1,1,0,0,1); },"null dlc"); Reject(delegate { M(od,null,1,1,1,1,1,0,0,1); },"null cargo");
        Reject(delegate { M(new string[]{"Anomaly","Odyssey"},empty,1,1,1,1,1,0,0,1); },"unsupported dlc"); Reject(delegate { M(new string[]{"odyssey"},empty,1,1,1,1,1,0,0,1); },"case dlc"); Reject(delegate { M(new string[]{"Royalty"},empty,1,1,1,1,1,0,0,1); },"missing Odyssey"); Reject(delegate { M(new string[]{"Odyssey","Odyssey"},empty,1,1,1,1,1,0,0,1); },"duplicate dlc");
        Reject(delegate { Basic(new OrbitalCargo[]{null}); },"null item"); Reject(delegate { Basic(new OrbitalCargo[]{C("x",1,1),C("x",2,2)}); },"duplicate id");
        OrbitalCargo[] many=new OrbitalCargo[21]; for(int i=0;i<many.Length;i++) many[i]=C("x"+i,1,1); Reject(delegate { Basic(many); },"item limit");
        Reject(delegate { M(od,empty,0,1,1,1,1,0,0,1); },"capacity zero"); Reject(delegate { M(od,empty,1,-1,1,1,1,0,0,1); },"fuel negative"); Reject(delegate { M(od,empty,1,1,0,1,1,0,0,1); },"distance zero"); Reject(delegate { M(od,empty,1,1,1,-1,1,0,0,1); },"base fuel negative"); Reject(delegate { M(od,empty,1,1,1,1,-1,0,0,1); },"mass fuel negative");
        Reject(delegate { M(od,empty,1,1,1,1,1,-0.1m,0,1); },"base risk negative"); Reject(delegate { M(od,empty,1,1,1,1,1,1.1m,0,1); },"base risk max"); Reject(delegate { M(od,empty,1,1,1,1,1,0,1.1m,1); },"mass risk max"); Reject(delegate { M(od,empty,1,1,1,1,1,0,0,-1); },"limit negative"); Reject(delegate { M(od,empty,1,1,1,1,1,0,0,1.1m); },"limit max"); Reject(delegate { m.FuelFor(-1); },"fuel mass negative"); Reject(delegate { m.RiskFor(1000001); },"risk mass max");
        string xml=m.ToXml(); OrbitalGravshipExpeditionFuelModel loaded=OrbitalGravshipExpeditionFuelModel.FromXml(xml); Check(loaded.ToXml()==xml,"exact XML"); Check(loaded.Digest()==m.Digest(),"digest"); Check(loaded.Cargo.Count==3 && loaded.Cargo[0].Id=="a" && loaded.Capacity==10 && loaded.FuelFor(3)==8,"roundtrip fields");
        Reject(delegate { OrbitalGravshipExpeditionFuelModel.FromXml(null); },"null xml"); Reject(delegate { OrbitalGravshipExpeditionFuelModel.FromXml(xml.Replace("capacity=\"10\"","capacity=\"9\"")); },"digest mismatch");
        string[] mutations={xml.Replace("<expedition ","<expedition extra=\"1\" "),xml.Replace("<cargo ","<cargo extra=\"1\" "),xml.Replace("<dlc ","<dlc extra=\"1\" "),xml.Replace("</expedition>","<unknown /></expedition>"),xml.Replace("<cargo id=\"a\"", "<cargo id=\"a\" extra=\"1\""),xml.Replace("<dlc name=\"Odyssey\" />","<dlc name=\"Anomaly\" />"),xml.Replace("<cargo id=\"a\" mass=\"3\" value=\"5\" />","<cargo id=\"a\" mass=\"3\" value=\"5\"><nested /></cargo>"),xml.Replace("capacity=\"10\"","capacity=\"010\"")};
        foreach(string v in mutations) { string changed=Rehash(v); Reject(delegate { OrbitalGravshipExpeditionFuelModel.FromXml(changed); },"rehash mutation"); }
        Reject(delegate { OrbitalGravshipExpeditionFuelModel.FromXml(xml.Replace("<orbital ","<orbital extra=\"1\" ")); },"envelope attribute");
        Reject(delegate { OrbitalGravshipExpeditionFuelModel.FromXml("<!DOCTYPE orbital [<!ENTITY x 'x'>]>"+xml); },"DTD");
        Console.WriteLine("Passed: " + passed + ", failed: " + failed); return failed==0 ? 0 : 1;
    }
}
