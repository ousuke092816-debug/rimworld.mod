using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;
using M = Inheritance.Core.SaveSchemaV1ToV9MigrationPlannerModel;

public static class SaveSchemaV1ToV9MigrationPlannerModelTests
{
    static int passed, failed;
    static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (ArgumentException) { Check(true, name); } catch (System.Xml.XmlException) { Check(true, name); } catch (FormatException) { Check(true, name); } catch (InvalidOperationException) { Check(true, name); } }
    static M.Snapshot Make(int v, string[] dlcs) { return new M.Snapshot(v, dlcs, new KeyValuePair<string,string>[] { new KeyValuePair<string,string>("z&", "value <&>\r\n"), new KeyValuePair<string,string>("a", "Starmound") }); }
    static string Hash(string s) { using (SHA256 h = SHA256.Create()) { byte[] b = h.ComputeHash(Encoding.UTF8.GetBytes(s)); StringBuilder r = new StringBuilder(); foreach (byte x in b) r.Append(x.ToString("x2")); return r.ToString(); } }
    public static int Main() {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<string> d = new List<string>(); for (int k = 0; k < 4; k++) if ((mask & (1 << k)) != 0) d.Add(names[k]);
            for (int v = 1; v <= 9; v++) {
                M.Snapshot s = Make(v, d.ToArray()); string xml = M.Serialize(s); M.Snapshot restored = M.Deserialize(xml);
                Check(M.Serialize(restored) == xml, "XML roundtrip"); Check(restored.Version == v && restored.Dlcs.Count == d.Count && restored.Fields["z&"] == "value <&>\r\n" && restored.Fields["a"] == "Starmound", "fields roundtrip");
                Check(M.Digest(s) == Hash(xml), "SHA256");
                for (int target = v; target <= 9; target++) { M.Plan p = M.CreatePlan(s, target); Check(p.Versions.Count == target - v + 1 && p.Versions[0] == v && p.Versions[p.Versions.Count - 1] == target, "plan"); Check(p.VerifyRollback(restored) && Object.ReferenceEquals(p.Rollback(restored), restored), "rollback"); }
            }
        }
        M.Snapshot original = Make(1, names); string valid = M.Serialize(original); M.Plan plan = M.CreatePlan(original, 9);
        string[] changes = { valid.Replace("version=\"1\"", "version=\"2\""), valid.Replace("Starmound", "Ir ontree"), valid.Replace("Royalty", "IdeologyX") };
        for (int i = 0; i < 2; i++) { M.Snapshot changed = M.Deserialize(changes[i]); string recalculated = Hash(M.Serialize(changed)); Check(M.VerifyIntegrity(changed, recalculated), "recomputed digest matches changed data"); Check(!plan.VerifyRollback(changed), "changed backup rejected"); Reject(delegate { plan.Rollback(changed); }, "rollback mutation"); Check(!M.VerifyIntegrity(changed, plan.BackupDigest), "original digest rejects mutation"); }
        Reject(delegate { M.Deserialize(changes[2]); }, "unsupported mutated DLC");
        string[] bad = { valid.Replace("<SaveHeader ", "<SaveHeader extra=\"x\" "), valid.Replace("version=\"1\"", "version=\"0\""), valid.Replace("<Dlcs>", "<Dlcs x=\"1\">"), valid.Replace("<Dlc>Royalty</Dlc>", "<Dlc x=\"1\">Royalty</Dlc>"), valid.Replace("<Dlc>Royalty</Dlc>", "<Dlc><x/></Dlc>"), valid.Replace("key=\"a\"", "bad=\"a\""), valid.Replace("Starmound", "<x/>"), valid.Replace("Royalty", "Anomaly"), valid.Replace("<Fields>", "<Fields><bad/>"), "<!DOCTYPE SaveHeader [<!ENTITY e 'bad'>]>" + valid };
        foreach (string x in bad) { string digest = Hash(x); Check(digest.Length == 64, "recomputed mutation digest"); Reject(delegate { M.Deserialize(x); }, "malformed XML mutation"); }
        Reject(delegate { Make(0, names); }, "version below"); Reject(delegate { Make(10, names); }, "version above"); Reject(delegate { Make(1, new string[] { "Anomaly" }); }, "excluded DLC"); Reject(delegate { Make(1, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC"); Reject(delegate { Make(1, new string[] { null }); }, "null DLC");
        Reject(delegate { new M.Snapshot(1, null, new KeyValuePair<string,string>[0]); }, "null DLC list"); Reject(delegate { new M.Snapshot(1, names, null); }, "null fields");
        Reject(delegate { new M.Snapshot(1, names, new KeyValuePair<string,string>[] { new KeyValuePair<string,string>("", "v") }); }, "empty key"); Reject(delegate { new M.Snapshot(1, names, new KeyValuePair<string,string>[] { new KeyValuePair<string,string>("k", " ") }); }, "empty value"); Reject(delegate { new M.Snapshot(1, names, new KeyValuePair<string,string>[] { new KeyValuePair<string,string>("k", "v"), new KeyValuePair<string,string>("k", "v") }); }, "duplicate field");
        Reject(delegate { M.CreatePlan(original, 0); }, "target low"); Reject(delegate { M.CreatePlan(original, 10); }, "target high"); Reject(delegate { M.CreatePlan(Make(9, names), 8); }, "downgrade"); Reject(delegate { M.CreatePlan(null, 1); }, "null plan"); Reject(delegate { M.Deserialize(null); }, "null XML"); Reject(delegate { M.Serialize(null); }, "null snapshot"); Reject(delegate { M.VerifyIntegrity(original, "ABC"); }, "invalid digest"); Reject(delegate { plan.VerifyRollback(null); }, "null backup");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
