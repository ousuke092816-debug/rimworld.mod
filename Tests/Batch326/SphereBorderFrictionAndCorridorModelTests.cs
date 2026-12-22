using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class SphereBorderFrictionAndCorridorModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static SphereCorridor Route(string id, string a, string b, SphereCorridorMode mode, int f, int c, int d) { return new SphereCorridor(id, a, b, mode, f, c, d); }
    static SphereBorderFrictionAndCorridorModel Model(string[] d, params SphereCorridor[] c) { return new SphereBorderFrictionAndCorridorModel(d, c); }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<Sphere", StringComparison.Ordinal);
        int end = xml.IndexOf("</Sphere>", StringComparison.Ordinal) + 9;
        string payload = xml.Substring(start, end - start);
        StringBuilder hex = new StringBuilder();
        using (SHA256 hash = SHA256.Create()) foreach (byte b in hash.ComputeHash(Encoding.UTF8.GetBytes(payload))) hex.Append(b.ToString("x2"));
        return "<Snapshot digest=\"" + hex.ToString() + "\">" + payload + "</Snapshot>";
    }
    public static int Main() {
        string[] names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        SphereCorridor r = Route("r-1", names[0], names[1], SphereCorridorMode.Land, 10, 100, 20);
        Check(r.DeliveredCapacity == 72 && !r.IsCut, "arithmetic");
        Check(Route("x", names[0], names[1], SphereCorridorMode.Sea, 100, 100, 0).IsCut, "friction cut");
        Check(Route("x", names[0], names[1], SphereCorridorMode.Sea, 0, 100, 100).IsCut, "disruption cut");
        Check(Route("x", names[0], names[1], SphereCorridorMode.Land, 1, 1, 0).IsCut, "round down");
        Check(Route(new string('a', 80), names[0], names[1], SphereCorridorMode.Land, 0, 1000000, 0).DeliveredCapacity == 1000000, "upper bounds");
        for (int mask = 0; mask < 16; mask++) {
            List<string> selected = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) selected.Add(dlcs[i]);
            SphereBorderFrictionAndCorridorModel m = Model(selected.ToArray(), r);
            Check(m.Supply(names[0], names[1]) == 72 && m.Supply(names[1], names[0]) == 0, "DLC mask " + mask);
            string xml = m.ToXml(); Check(SphereBorderFrictionAndCorridorModel.FromXml(xml).ToXml() == xml, "roundtrip " + mask);
            if ((mask & 8) != 0) Check(Model(selected.ToArray(), Route("g", names[0], names[1], SphereCorridorMode.Gravship, 0, 1, 0)).Supply(names[0], names[1]) == 1, "gravship " + mask);
            else Reject(delegate { Model(selected.ToArray(), Route("g", names[0], names[1], SphereCorridorMode.Gravship, 0, 1, 0)); }, "gravship gate " + mask);
        }
        for (int i = 0; i < names.Length; i++) for (int j = 0; j < names.Length; j++) if (i != j) {
            SphereCorridor q = Route("q", names[i], names[j], SphereCorridorMode.Sea, 0, 7, 0);
            Check(Model(new string[0], q).Supply(names[i], names[j]) == 7, "nation pair");
        }
        SphereBorderFrictionAndCorridorModel network = Model(dlcs, Route("a", names[0], names[1], SphereCorridorMode.Land, 0, 8, 0), Route("b", names[0], names[2], SphereCorridorMode.Sea, 0, 7, 0), Route("c", names[1], names[3], SphereCorridorMode.Land, 0, 5, 0), Route("d", names[2], names[3], SphereCorridorMode.Land, 0, 7, 0), Route("e", names[0], names[1], SphereCorridorMode.Land, 0, 3, 0));
        Check(network.Supply(names[0], names[3]) == 12, "bottleneck and parallel");
        Check(network.IsSupplyCut(names[3], names[0]), "reverse cut");
        Reject(delegate { Route(null, names[0], names[1], SphereCorridorMode.Land, 0, 1, 0); }, "null id");
        Reject(delegate { Route("", names[0], names[1], SphereCorridorMode.Land, 0, 1, 0); }, "empty id");
        Reject(delegate { Route(new string('a', 81), names[0], names[1], SphereCorridorMode.Land, 0, 1, 0); }, "long id");
        Reject(delegate { Route("bad id", names[0], names[1], SphereCorridorMode.Land, 0, 1, 0); }, "invalid id");
        Reject(delegate { Route("x", "bad", names[1], SphereCorridorMode.Land, 0, 1, 0); }, "nation");
        Reject(delegate { Route("x", names[0], names[0], SphereCorridorMode.Land, 0, 1, 0); }, "same endpoints");
        Reject(delegate { Route("x", names[0], names[1], (SphereCorridorMode)3, 0, 1, 0); }, "mode");
        foreach (int v in new int[] { -1, 101 }) { int n = v; Reject(delegate { Route("x", names[0], names[1], SphereCorridorMode.Land, n, 1, 0); }, "friction"); Reject(delegate { Route("x", names[0], names[1], SphereCorridorMode.Land, 0, 1, n); }, "disruption"); }
        foreach (int v in new int[] { 0, -1, 1000001 }) { int n = v; Reject(delegate { Route("x", names[0], names[1], SphereCorridorMode.Land, 0, n, 0); }, "capacity"); }
        Reject(delegate { Model(null, r); }, "null dlcs");
        Reject(delegate { new SphereBorderFrictionAndCorridorModel(dlcs, null); }, "null routes");
        Reject(delegate { Model(new string[] { "Anomaly" }, r); }, "excluded DLC");
        Reject(delegate { Model(new string[] { "Royalty", "Royalty" }, r); }, "duplicate dlc");
        Reject(delegate { Model(dlcs, r, r); }, "duplicate route");
        Reject(delegate { Model(dlcs, (SphereCorridor)null); }, "null route");
        Reject(delegate { network.Supply(names[0], names[0]); }, "same supply");
        Reject(delegate { network.Supply("bad", names[0]); }, "invalid supply");
        string good = Model(dlcs, r).ToXml();
        Check(SphereBorderFrictionAndCorridorModel.FromXml(good).ToXml() == good, "full XML equality");
        string[] mutations = { good.Replace("version=\"1\"", "version=\"2\""), good.Replace("<Sphere ", "<Sphere extra=\"x\" "), good.Replace("<Corridor ", "<Corridor extra=\"x\" "), good.Replace("<Dlc ", "<Dlc extra=\"x\" "), good.Replace("</Sphere>", "<Unknown /></Sphere>"), good.Replace("mode=\"Land\"", "mode=\"Invalid\""), good.Replace("name=\"Royalty\"", "name=\"Anomaly\""), good.Replace("friction=\"10\"", "friction=\"101\""), good.Replace("capacity=\"100\"", "capacity=\"0\""), good.Replace("disruption=\"20\"", "disruption=\"101\""), good.Replace("from=\"Starmound\"", "from=\"Unknown\"") };
        for (int i = 0; i < mutations.Length; i++) { string changed = Rehash(mutations[i]); Reject(delegate { SphereBorderFrictionAndCorridorModel.FromXml(changed); }, "rehashed mutation " + i); }
        Reject(delegate { SphereBorderFrictionAndCorridorModel.FromXml(good.Replace("capacity=\"100\"", "capacity=\"101\"")); }, "digest mismatch");
        Reject(delegate { SphereBorderFrictionAndCorridorModel.FromXml("<!DOCTYPE Snapshot [<!ENTITY x 'x'>]>" + good); }, "DTD");
        Reject(delegate { SphereBorderFrictionAndCorridorModel.FromXml(null); }, "null xml");
        Console.WriteLine(passed + " passed, " + failed + " failed"); return failed == 0 ? 0 : 1;
    }
}
