using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

public static class CaravanMultiSiteRoutePlannerModelTests
{
    static int passed, failed;
    static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static CaravanRoute282 Route(string id, int requested, int capacity, long first, long interval, long last) { return new CaravanRoute282(id, "A", "B", "Food", requested, capacity, first, interval, last); }
    static CaravanMultiSiteRoutePlannerModel Model(int stock, int requested, int capacity) { return new CaravanMultiSiteRoutePlannerModel(new string[] { "Odyssey", "Royalty", "Biotech", "Ideology" }, new CaravanRoute282[] { Route("R", requested, capacity, 10, 5, -1) }, new CaravanStock282[] { new CaravanStock282("A", "Food", stock) }); }
    static string Rehash(string xml) { int start = xml.IndexOf("<planner"); int end = xml.IndexOf("</snapshot>"); string payload = xml.Substring(start, end - start); byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload)); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2")); return "<snapshot digest=\"" + b.ToString() + "\">" + payload + "</snapshot>"; }
    static void BadXml(string xml, string name) { Reject(delegate { CaravanMultiSiteRoutePlannerModel.FromXml(xml); }, name); }
    public static int Main() {
        CaravanMultiSiteRoutePlannerModel m = Model(20, 8, 6); CaravanDispatch282 d; CaravanMultiSiteRoutePlannerModel n = m.Dispatch("R", 9, out d);
        Check(Object.ReferenceEquals(m,n) && d == null, "before first");
        n = m.Dispatch("R", 10, out d); Check(d != null && d.RouteId == "R" && d.Occurrence == 10 && d.Loaded == 6, "capacity limit");
        Check(n.Stocks[0].Quantity == 14 && m.Stocks[0].Quantity == 20, "immutable stock"); Check(n.Routes[0].LastOccurrence == 10 && m.Routes[0].LastOccurrence == -1, "immutable route");
        CaravanMultiSiteRoutePlannerModel same = n.Dispatch("R", 14, out d); Check(Object.ReferenceEquals(n,same) && d == null, "duplicate");
        same = n.Dispatch("R", 21, out d); Check(d.Occurrence == 20 && d.Loaded == 6 && same.Stocks[0].Quantity == 8, "latest due");
        n = Model(2,8,6).Dispatch("R", 10, out d); Check(d.Loaded == 2 && n.Stocks[0].Quantity == 0 && n.Routes[0].LastOccurrence == 10, "stock limit");
        same = n.Dispatch("R", 10, out d); Check(d == null && Object.ReferenceEquals(n,same), "partial closes");
        m = Model(0,8,6); same = m.Dispatch("R",10,out d); Check(Object.ReferenceEquals(m,same) && d == null && same.Routes[0].LastOccurrence == -1, "zero retry");
        n = Model(20,3,6).Dispatch("R",10,out d); Check(d.Loaded == 3, "request limit");
        n = Model(Int32.MaxValue,Int32.MaxValue,Int32.MaxValue).Dispatch("R",Int64.MaxValue,out d); Check(d.Loaded == Int32.MaxValue && d.Occurrence == Int64.MaxValue - (Int64.MaxValue - 10) % 5, "maximum");
        for (int mask=0; mask<16; mask++) { List<string> ds = new List<string>(); string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" }; for (int j=0;j<4;j++) if ((mask & (1 << j)) != 0) ds.Add(all[j]); CaravanMultiSiteRoutePlannerModel p = new CaravanMultiSiteRoutePlannerModel(ds,new CaravanRoute282[0],new CaravanStock282[0]); Check(CaravanMultiSiteRoutePlannerModel.FromXml(p.ToXml()).ToXml() == p.ToXml(), "DLC combination " + mask); }
        m = Model(20,8,6); string xml = m.ToXml(); n = CaravanMultiSiteRoutePlannerModel.FromXml(xml); Check(n.ToXml() == xml && n.Digest == m.Digest, "roundtrip exact"); Check(n.Dlcs.Count == 4 && n.Routes.Count == 1 && n.Stocks.Count == 1, "roundtrip count");
        Check(n.Dlcs[0] == "Biotech" && n.Routes[0].Requested == 8 && n.Routes[0].Capacity == 6 && n.Routes[0].FirstTick == 10 && n.Routes[0].Interval == 5 && n.Routes[0].LastOccurrence == -1 && n.Stocks[0].Quantity == 20, "roundtrip fields");
        Reject(delegate { Model(-1,1,1); }, "negative stock"); Reject(delegate { Route("",1,1,0,1,-1); }, "empty id"); Reject(delegate { Route(null,1,1,0,1,-1); }, "null id"); Reject(delegate { Route(new string('a',129),1,1,0,1,-1); }, "long id"); Check(Route(new string('a',128),1,1,0,1,-1).Id.Length == 128, "max id"); Reject(delegate { Route("bad id",1,1,0,1,-1); }, "invalid id");
        Reject(delegate { Route("R",0,1,0,1,-1); }, "request zero"); Reject(delegate { Route("R",1,0,0,1,-1); }, "capacity zero"); Reject(delegate { Route("R",1,1,-1,1,-1); }, "negative first"); Reject(delegate { Route("R",1,1,0,0,-1); }, "interval zero"); Reject(delegate { Route("R",1,1,10,5,-2); }, "last low"); Reject(delegate { Route("R",1,1,10,5,9); }, "last early"); Reject(delegate { Route("R",1,1,10,5,11); }, "last misaligned"); Reject(delegate { new CaravanRoute282("R","A","A","Food",1,1,0,1,-1); }, "same site");
        Reject(delegate { m.Dispatch("missing",10,out d); }, "unknown route"); Reject(delegate { m.Dispatch("R",-1,out d); }, "negative tick"); Reject(delegate { new CaravanMultiSiteRoutePlannerModel(new string[] { "Anomaly" },new CaravanRoute282[0],new CaravanStock282[0]); }, "Anomaly"); Reject(delegate { new CaravanMultiSiteRoutePlannerModel(new string[] { "Royalty", "Royalty" },new CaravanRoute282[0],new CaravanStock282[0]); }, "duplicate dlc");
        Reject(delegate { new CaravanMultiSiteRoutePlannerModel(null,new CaravanRoute282[0],new CaravanStock282[0]); }, "null collection"); Reject(delegate { new CaravanMultiSiteRoutePlannerModel(new string[0],new CaravanRoute282[] { Route("R",1,1,0,1,-1) },new CaravanStock282[0]); }, "missing stock"); Reject(delegate { new CaravanMultiSiteRoutePlannerModel(new string[0],new CaravanRoute282[] { Route("R",1,1,0,1,-1), Route("R",1,1,0,1,-1) },new CaravanStock282[] { new CaravanStock282("A","Food",1) }); }, "duplicate route"); Reject(delegate { new CaravanMultiSiteRoutePlannerModel(new string[0],new CaravanRoute282[0],new CaravanStock282[] { new CaravanStock282("A","Food",1),new CaravanStock282("A","Food",2) }); }, "duplicate stock");
        string[] changes = { xml.Replace("<planner>","<planner extra=\"x\">"), xml.Replace("<route id=", "<route extra=\"x\" id="), xml.Replace("<stock site=", "<stock extra=\"x\" site="), xml.Replace("<dlc name=", "<dlc extra=\"x\" name="), xml.Replace("<stock site=", "<unknown site="), xml.Replace("<planner>","<planner><unknown />"), xml.Replace("quantity=\"20\"", "quantity=\"020\""), xml.Replace("name=\"Biotech\"", "name=\"Anomaly\""), xml.Replace("requested=\"8\"", "requested=\"0\"") };
        for (int i=0;i<changes.Length;i++) { Check(changes[i] != xml, "mutation applied " + i); BadXml(Rehash(changes[i]), "rehashed mutation " + i); }
        BadXml(xml.Replace("digest=\"", "digest=\"0"), "bad digest"); BadXml(xml.Replace("<snapshot", "<!DOCTYPE snapshot [<!ENTITY x 'x'>]><snapshot"), "DTD"); BadXml(null,"null XML"); BadXml(new string('x',4000001),"oversize XML");
        Reject(delegate { new CaravanMultiSiteRoutePlannerModel(new string[0],null,new CaravanStock282[0]); }, "null routes");
        Reject(delegate { new CaravanMultiSiteRoutePlannerModel(new string[0],new CaravanRoute282[0],null); }, "null stocks");
        Reject(delegate { new CaravanMultiSiteRoutePlannerModel(new string[0],new CaravanRoute282[] { null },new CaravanStock282[0]); }, "null route");
        Reject(delegate { new CaravanMultiSiteRoutePlannerModel(new string[0],new CaravanRoute282[0],new CaravanStock282[] { null }); }, "null stock");
        Reject(delegate { new CaravanMultiSiteRoutePlannerModel(new string[] { "royalty" },new CaravanRoute282[0],new CaravanStock282[0]); }, "case sensitive dlc");
        Reject(delegate { new CaravanMultiSiteRoutePlannerModel(new string[] { "Royalty", "Ideology", "Biotech", "Odyssey", "Royalty" },new CaravanRoute282[0],new CaravanStock282[0]); }, "dlc limit");
        List<CaravanRoute282> many = new List<CaravanRoute282>(); for (int i=0;i<9;i++) many.Add(Route("R" + i,1,1,0,1,-1));
        Reject(delegate { new CaravanMultiSiteRoutePlannerModel(new string[0],many,new CaravanStock282[] { new CaravanStock282("A","Food",1) }); }, "route limit");
        many.RemoveAt(8); CaravanMultiSiteRoutePlannerModel maxRoutes = new CaravanMultiSiteRoutePlannerModel(new string[0],many,new CaravanStock282[] { new CaravanStock282("A","Food",1) }); Check(maxRoutes.Routes.Count == 8, "eight routes");
        Check(Route("R",1,1,10,5,15).LastOccurrence == 15, "aligned last");
        Check(n.Routes[0].Id == "R" && n.Routes[0].Source == "A" && n.Routes[0].Destination == "B" && n.Routes[0].Item == "Food" && n.Stocks[0].Site == "A" && n.Stocks[0].Item == "Food", "roundtrip identifiers");
        Console.WriteLine("passed=" + passed + " failed=" + failed); return failed == 0 ? 0 : 1;
    }
}

