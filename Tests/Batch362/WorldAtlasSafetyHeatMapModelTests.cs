using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class WorldAtlasSafetyHeatMapModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static List<AtlasSafetySite> Cities() { List<AtlasSafetySite> c = new List<AtlasSafetySite>(); for (int i = 23; i >= 0; i--) c.Add(new AtlasSafetySite("c" + i.ToString("D2"), i, i + 1, i + 2)); return c; }
    static List<AtlasSafetyRoad> Roads() { return new List<AtlasSafetyRoad> { new AtlasSafetyRoad("c01", "c00", 75, 20, 30), new AtlasSafetyRoad("c02", "c01", 50, 0, 100) }; }
    static WorldAtlasSafetyHeatMapModel Model(string[] dlcs) { return new WorldAtlasSafetyHeatMapModel(Cities(), Roads(), dlcs, 50, 70); }
    static string Rehash(string xml) {
        int start = xml.IndexOf(" sha256=\""); int end = xml.IndexOf('"', start + 9);
        string bare = xml.Remove(start, end - start + 1); string hash;
        using (SHA256 sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(bare))).Replace("-", "").ToLowerInvariant();
        return bare.Insert(start, " sha256=\"" + hash + "\"");
    }
    static void BadXml(string xml, string name) { Reject(delegate { WorldAtlasSafetyHeatMapModel.FromXml(xml); }, name); }
    public static int Main() {
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<string> ds = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) ds.Add(all[i]);
            WorldAtlasSafetyHeatMapModel m = Model(ds.ToArray()); string x = m.ToXml(); WorldAtlasSafetyHeatMapModel r = WorldAtlasSafetyHeatMapModel.FromXml(x);
            Check(r.ToXml() == x, "roundtrip " + mask); Check(r.Digest == m.Digest, "digest " + mask); Check(r.Dlcs.Count == ds.Count, "dlcs " + mask);
            Check(r.Cities.Count == 24 && r.Roads.Count == 2, "counts " + mask);
        }
        WorldAtlasSafetyHeatMapModel model = Model(all); string xml = model.ToXml();
        Check(model.Cities[0].Id == "c00" && model.Cities[23].Id == "c23", "city order");
        Check(model.Roads[0].From == "c00" && model.Roads[0].To == "c01", "road order");
        Check(new AtlasSafetySite("a",100,100,100).Safety(100,100) == 0, "clamp");
        Check(new AtlasSafetySite("a",100,1,0).Safety(50,0) == 99, "round half");
        Check(new AtlasSafetySite("a",100,1,0).Safety(49,0) == 100, "round below half");
        Check(new AtlasSafetySite("a",0,0,0).Safety(0,0) == 0, "minimum");
        Check(new AtlasSafetySite("a",100,0,0).Safety(100,100) == 100, "maximum");
        Reject(delegate { new AtlasSafetySite(null,0,0,0); }, "null id"); Reject(delegate { new AtlasSafetySite("",0,0,0); }, "empty id");
        Reject(delegate { new AtlasSafetySite(" a",0,0,0); }, "trim id"); Reject(delegate { new AtlasSafetySite("\u0001",0,0,0); }, "xml id");
        for (int k = 0; k < 3; k++) { int j = k; Reject(delegate { int[] v = {0,0,0}; v[j] = -1; new AtlasSafetySite("a",v[0],v[1],v[2]); }, "negative site " + k); Reject(delegate { int[] v = {0,0,0}; v[j] = 101; new AtlasSafetySite("a",v[0],v[1],v[2]); }, "high site " + k); }
        Reject(delegate { new AtlasSafetySite("a",1,1,1).Safety(-1,0); }, "weight low"); Reject(delegate { new AtlasSafetySite("a",1,1,1).Safety(0,101); }, "weight high");
        Reject(delegate { new AtlasSafetyRoad("a","a",0,0,0); }, "self road");
        Reject(delegate { new WorldAtlasSafetyHeatMapModel(null,Roads(),all,0,0); }, "null cities");
        Reject(delegate { new WorldAtlasSafetyHeatMapModel(Cities(),null,all,0,0); }, "null roads");
        Reject(delegate { new WorldAtlasSafetyHeatMapModel(Cities(),Roads(),null,0,0); }, "null dlcs");
        Reject(delegate { new WorldAtlasSafetyHeatMapModel(Cities(),Roads(),all,-1,0); }, "model weight low");
        Reject(delegate { new WorldAtlasSafetyHeatMapModel(Cities(),Roads(),all,0,101); }, "model weight high");
        Reject(delegate { List<AtlasSafetySite> c = Cities(); c.RemoveAt(0); new WorldAtlasSafetyHeatMapModel(c,Roads(),all,0,0); }, "23 cities");
        Reject(delegate { List<AtlasSafetySite> c = Cities(); c.Add(c[0]); new WorldAtlasSafetyHeatMapModel(c,Roads(),all,0,0); }, "duplicate city");
        Reject(delegate { List<AtlasSafetySite> c = Cities(); c[0] = null; new WorldAtlasSafetyHeatMapModel(c,Roads(),all,0,0); }, "null city");
        Reject(delegate { List<AtlasSafetyRoad> r = Roads(); r.Add(null); new WorldAtlasSafetyHeatMapModel(Cities(),r,all,0,0); }, "null road");
        Reject(delegate { List<AtlasSafetyRoad> r = Roads(); r.Add(new AtlasSafetyRoad("c00","missing",0,0,0)); new WorldAtlasSafetyHeatMapModel(Cities(),r,all,0,0); }, "unknown endpoint");
        Reject(delegate { List<AtlasSafetyRoad> r = Roads(); r.Add(new AtlasSafetyRoad("c01","c00",0,0,0)); new WorldAtlasSafetyHeatMapModel(Cities(),r,all,0,0); }, "duplicate road");
        Reject(delegate { Model(new string[] { "Anomaly" }); }, "excluded dlc"); Reject(delegate { Model(new string[] { "royalty" }); }, "dlc case"); Reject(delegate { Model(new string[] { null }); }, "null dlc"); Reject(delegate { Model(new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { model.Cities.Add(new AtlasSafetySite("x",0,0,0)); }, "read only cities"); Reject(delegate { model.Roads.Clear(); }, "read only roads"); Reject(delegate { model.Dlcs.Clear(); }, "read only dlcs");
        BadXml(null, "null xml"); BadXml("<!DOCTYPE atlasSafety [<!ENTITY e 'x'>]>" + xml, "DTD");
        BadXml(xml.Replace("version=\"1\"", "version=\"2\""), "version"); BadXml(xml.Replace("base=\"0\"", "base=\"1\""), "digest mismatch");
        string[] mutations = {
            xml.Replace("version=\"1\"", "version=\"2\""),
            xml.Replace("pressureWeight=\"50\"", "pressureWeight=\"101\""),
            xml.Replace("hazardWeight=\"70\"", "hazardWeight=\"070\""),
            xml.Replace("<dlcs>", "<dlcs extra=\"1\">"),
            xml.Replace("id=\"Biotech\"", "id=\"Anomaly\""),
            xml.Replace("id=\"Biotech\"", "id=\"Royalty\""),
            xml.Replace("<cities>", "<cities><extra />"),
            xml.Replace("id=\"c00\"", "id=\" c00\""),
            xml.Replace("base=\"0\"", "base=\"101\""),
            xml.Replace("pressure=\"1\"", "pressure=\"-1\""),
            xml.Replace("<roads>", "<roads><road />"),
            xml.Replace("to=\"c01\"", "to=\"missing\""),
            xml.Replace("<city ", "<city extra=\"1\" "),
            xml.Replace("</cities>", "<unexpected /></cities>")
        };
        for (int i = 0; i < mutations.Length; i++) { Check(mutations[i] != xml, "mutation applied " + i); BadXml(Rehash(mutations[i]), "rehashed mutation " + i); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
