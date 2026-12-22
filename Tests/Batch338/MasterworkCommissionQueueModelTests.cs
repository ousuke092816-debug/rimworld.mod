using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

public static class MasterworkCommissionQueueModelTests
{
    static int passed, failed;
    static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static MasterworkCommission Order(string id, CommissionKind kind, string dlc, int due, int fame) {
        return new MasterworkCommission(id, kind, dlc, due, fame, new CommissionMaterial[] { new CommissionMaterial("z", 100, 3), new CommissionMaterial("a", 20, 1) });
    }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<Queue", StringComparison.Ordinal);
        int end = xml.IndexOf("</Snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder h = new StringBuilder(); foreach (byte b in hash) h.Append(b.ToString("x2"));
        return "<Snapshot digest=\"" + h.ToString() + "\">" + payload + "</Snapshot>";
    }
    public static int Main() {
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string dlc in dlcs) foreach (CommissionKind kind in Enum.GetValues(typeof(CommissionKind))) {
            MasterworkCommission o = Order("id", kind, dlc, 10, 101);
            Check(o.Kind == kind && o.Dlc == dlc, "kind and dlc");
            Check(o.WeightedQuality == 80 && o.FameAt(10) == 80 && o.FameAt(11) == 40, "fame");
            MasterworkCommissionQueueModel q = new MasterworkCommissionQueueModel(new MasterworkCommission[] { o });
            string xml = q.ToXml(); MasterworkCommissionQueueModel copy = MasterworkCommissionQueueModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest() == q.Digest(), "round trip xml");
            MasterworkCommission c = copy.Orders[0];
            Check(c.Id == o.Id && c.Kind == o.Kind && c.Dlc == o.Dlc && c.DueTick == o.DueTick && c.BaseFame == o.BaseFame && c.WeightedQuality == o.WeightedQuality && c.Materials.Count == 2 && c.Materials[0].Id == "a" && c.Materials[0].Quality == 20 && c.Materials[0].Weight == 1 && c.Materials[1].Id == "z" && c.Materials[1].Quality == 100 && c.Materials[1].Weight == 3, "all fields");
        }
        CommissionMaterial min = new CommissionMaterial(new string('x', 128), 0, 1), max = new CommissionMaterial("max", 100, 10000);
        Check(min.Quality == 0 && min.Weight == 1 && max.Quality == 100 && max.Weight == 10000, "material bounds");
        MasterworkCommission edge = new MasterworkCommission("edge", CommissionKind.Relic, "Odyssey", 0, 1000000, new CommissionMaterial[] { max });
        Check(edge.FameAt(0) == 1000000 && edge.FameAt(1) == 500000, "fame bounds");
        MasterworkCommissionQueueModel empty = new MasterworkCommissionQueueModel(new MasterworkCommission[0]);
        Check(MasterworkCommissionQueueModel.FromXml(empty.ToXml()).ToXml() == empty.ToXml(), "empty roundtrip");
        MasterworkCommissionQueueModel one = empty.Enqueue(edge), two = one.Enqueue(Order("other", CommissionKind.Weapon, "Royalty", int.MaxValue, 0));
        Check(empty.Orders.Count == 0 && one.Orders.Count == 1 && two.Orders.Count == 2 && two.Dequeue().Orders[0].Id == "other", "immutable fifo");
        Reject(delegate { empty.Dequeue(); }, "empty dequeue");
        Reject(delegate { one.Enqueue(edge); }, "duplicate order");
        Reject(delegate { one.Enqueue(null); }, "null enqueue");
        Reject(delegate { new MasterworkCommissionQueueModel(null); }, "null queue");
        Reject(delegate { new MasterworkCommissionQueueModel(new MasterworkCommission[] { null }); }, "null order");
        Reject(delegate { new CommissionMaterial(null, 0, 1); }, "null id");
        Reject(delegate { new CommissionMaterial("", 0, 1); }, "empty id");
        Reject(delegate { new CommissionMaterial(" x", 0, 1); }, "trim id");
        Reject(delegate { new CommissionMaterial(new string('x', 129), 0, 1); }, "long id");
        Reject(delegate { new CommissionMaterial("x\u0001", 0, 1); }, "xml char");
        Reject(delegate { new CommissionMaterial("x", -1, 1); }, "quality low");
        Reject(delegate { new CommissionMaterial("x", 101, 1); }, "quality high");
        Reject(delegate { new CommissionMaterial("x", 0, 0); }, "weight low");
        Reject(delegate { new CommissionMaterial("x", 0, 10001); }, "weight high");
        Reject(delegate { Order("x", (CommissionKind)99, "Royalty", 0, 0); }, "kind invalid");
        foreach (string dlc in new string[] { null, "", "Anomaly", "royalty", "Core", "Odyssey " }) { string d = dlc; Reject(delegate { Order("x", CommissionKind.Weapon, d, 0, 0); }, "unsupported dlc"); }
        Reject(delegate { Order("x", CommissionKind.Weapon, "Royalty", -1, 0); }, "due negative");
        Reject(delegate { Order("x", CommissionKind.Weapon, "Royalty", 0, -1); }, "fame negative");
        Reject(delegate { Order("x", CommissionKind.Weapon, "Royalty", 0, 1000001); }, "fame high");
        Reject(delegate { edge.FameAt(-1); }, "completion negative");
        Reject(delegate { new MasterworkCommission("x", CommissionKind.Weapon, "Royalty", 0, 0, null); }, "null materials");
        Reject(delegate { new MasterworkCommission("x", CommissionKind.Weapon, "Royalty", 0, 0, new CommissionMaterial[0]); }, "empty materials");
        Reject(delegate { new MasterworkCommission("x", CommissionKind.Weapon, "Royalty", 0, 0, new CommissionMaterial[] { null }); }, "null material");
        Reject(delegate { new MasterworkCommission("x", CommissionKind.Weapon, "Royalty", 0, 0, new CommissionMaterial[] { max, max }); }, "duplicate material");
        Reject(delegate { one.Orders.Add(edge); }, "orders readonly");
        Reject(delegate { edge.Materials.Add(max); }, "materials readonly");
        string valid = one.ToXml();
        string[] mutations = { "version=\"2\"", "extra=\"x\" version=\"1\"", "version=\"1\"><Unexpected />", "version=\"1\"><Order id=\"x\" />" };
        foreach (string m in mutations) { string changed = Rehash(valid.Replace("version=\"1\"", m)); Reject(delegate { MasterworkCommissionQueueModel.FromXml(changed); }, "queue mutation " + m); }
        string[] orderMutations = { "kind=\"Unknown\"", "dlc=\"Anomaly\"", "due=\"-1\"", "fame=\"1000001\"", "extra=\"x\" kind=\"Relic\"" };
        string[] originals = { "kind=\"Relic\"", "dlc=\"Odyssey\"", "due=\"0\"", "fame=\"1000000\"", "kind=\"Relic\"" };
        for (int i = 0; i < originals.Length; i++) { string changed = Rehash(valid.Replace(originals[i], orderMutations[i])); Reject(delegate { MasterworkCommissionQueueModel.FromXml(changed); }, "order mutation"); }
        string[] materialMutations = { "quality=\"101\"", "weight=\"0\"", "extra=\"x\" quality=\"100\"" };
        string[] materialOriginals = { "quality=\"100\"", "weight=\"10000\"", "quality=\"100\"" };
        for (int i = 0; i < materialOriginals.Length; i++) { string changed = Rehash(valid.Replace(materialOriginals[i], materialMutations[i])); Reject(delegate { MasterworkCommissionQueueModel.FromXml(changed); }, "material mutation"); }
        Reject(delegate { MasterworkCommissionQueueModel.FromXml(Rehash(valid.Replace("<Material", "<Unknown" ).Replace("</Material>", "</Unknown>"))); }, "element mutation");
        Reject(delegate { MasterworkCommissionQueueModel.FromXml("<!DOCTYPE Snapshot [<!ENTITY x 'test'>]>" + valid); }, "DTD");
        Reject(delegate { MasterworkCommissionQueueModel.FromXml(valid.Replace("digest=\"", "digest=\"0")); }, "digest");
        Reject(delegate { MasterworkCommissionQueueModel.FromXml(null); }, "null xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
