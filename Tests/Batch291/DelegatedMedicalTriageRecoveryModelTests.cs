using System;
using System.Text;
using System.Security.Cryptography;
using Inheritance.Colony;

public static class DelegatedMedicalTriageRecoveryModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static MedicalTriageRecoveryReservation R(string id, int n) { return new MedicalTriageRecoveryReservation(id, "stock", n); }
    static MedicalTriageRecoveryCase C(string id, bool held, string resolution, params MedicalTriageRecoveryReservation[] rs) { return new MedicalTriageRecoveryCase(id, "patient", held, resolution, rs); }
    static DelegatedMedicalTriageRecoveryModel M(string[] ds, params MedicalTriageRecoveryCase[] cs) { return new DelegatedMedicalTriageRecoveryModel(ds, cs); }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf(">", StringComparison.Ordinal) + 1;
        string payload = xml.Substring(start, xml.Length - start - "</snapshot>".Length);
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash.Append(b.ToString("x2"));
        return "<snapshot digest=\"" + hash + "\">" + payload + "</snapshot>";
    }
    public static int Main()
    {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            System.Collections.Generic.List<string> ds = new System.Collections.Generic.List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) ds.Add(names[i]);
            DelegatedMedicalTriageRecoveryModel v = M(ds.ToArray(), C("held", true, null, R("r", 1)), C("done", false, "treated"));
            string xml = v.ToXml(); DelegatedMedicalTriageRecoveryModel copy = DelegatedMedicalTriageRecoveryModel.FromXml(xml);
            Check(copy.ToXml() == xml, "round trip " + mask);
            Check(copy.Dlcs.Count == ds.Count && copy.Cases.Count == 2, "counts " + mask);
            Check(copy.Digest() == v.Digest(), "digest " + mask);
        }
        DelegatedMedicalTriageRecoveryModel model = M(names, C("b", true, null, R("z", int.MaxValue), R("a", 1)), C("a", false, "ok"));
        Check(model.Cases[0].Id == "a" && model.Dlcs[0] == "Biotech", "sort");
        Check(model.Cases[1].Reservations[0].Id == "a", "reservation sort");
        MedicalTriageRecoveryResult result = model.Resolve("b", "recovered");
        Check(result.Released.Count == 2 && result.Released[1].Quantity == int.MaxValue, "release");
        Check(!result.Snapshot.Cases[1].HeldUnresolved && result.Snapshot.Cases[1].Resolution == "recovered" && result.Snapshot.Cases[1].Reservations.Count == 0, "resolved");
        Check(model.Cases[1].HeldUnresolved && model.Cases[1].Reservations.Count == 2, "immutable original");
        Check(DelegatedMedicalTriageRecoveryModel.FromXml(result.Snapshot.ToXml()).ToXml() == result.Snapshot.ToXml(), "resolved roundtrip");
        Check(M(new string[0]).ToXml() == DelegatedMedicalTriageRecoveryModel.FromXml(M(new string[0]).ToXml()).ToXml(), "empty roundtrip");
        Check(R(new string('x', 128), 1).Id.Length == 128, "text upper boundary");
        Reject(delegate { R(new string('x', 129), 1); }, "text too long");
        Reject(delegate { R(null, 1); }, "null id"); Reject(delegate { R("", 1); }, "empty id");
        Reject(delegate { R(" x", 1); }, "whitespace"); Reject(delegate { R("x\n", 1); }, "control");
        Reject(delegate { R("x", 0); }, "zero quantity"); Reject(delegate { R("x", -1); }, "negative quantity");
        Reject(delegate { new MedicalTriageRecoveryReservation("x", null, 1); }, "null stock");
        Reject(delegate { C("x", true, "ok"); }, "held resolution"); Reject(delegate { C("x", false, null); }, "missing resolution");
        Reject(delegate { C("x", false, "ok", R("r", 1)); }, "resolved reservation");
        Reject(delegate { C("x", true, null, R("r", 1), R("r", 2)); }, "duplicate reservation");
        Reject(delegate { C("x", true, null, (MedicalTriageRecoveryReservation)null); }, "null reservation");
        Reject(delegate { new MedicalTriageRecoveryCase("x", "p", true, null, null); }, "null items");
        Reject(delegate { M(new string[] { "Anomaly" }); }, "anomaly"); Reject(delegate { M(new string[] { "royalty" }); }, "unknown dlc");
        Reject(delegate { M(new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { M(new string[] { null }); }, "null dlc"); Reject(delegate { M(null); }, "null dlcs");
        Reject(delegate { new DelegatedMedicalTriageRecoveryModel(names, null); }, "null cases");
        Reject(delegate { M(names, C("x", true, null), C("x", true, null)); }, "duplicate case");
        Reject(delegate { M(names, C("x", true, null, R("r", 1)), C("y", true, null, R("r", 1))); }, "global duplicate reservation");
        Reject(delegate { model.Resolve("missing", "ok"); }, "unknown case"); Reject(delegate { model.Resolve("a", "ok"); }, "already resolved");
        Reject(delegate { result.Snapshot.Resolve("b", "ok"); }, "double release"); Reject(delegate { model.Resolve("b", ""); }, "empty resolution");
        Reject(delegate { DelegatedMedicalTriageRecoveryModel.FromXml(null); }, "null xml");
        string valid = model.ToXml();
        string[] mutations = { "version=\"2\"", "extra=\"x\" version=\"1\"", "version=\"1\"><unknown />", "version=\"1\"><dlc name=\"Anomaly\" />", "version=\"1\"><!--comment-->" };
        foreach (string mutation in mutations) { string changed = Rehash(valid.Replace("version=\"1\"", mutation)); Reject(delegate { DelegatedMedicalTriageRecoveryModel.FromXml(changed); }, "mutated " + mutation); }
        string[] caseMutations = { "held=\"maybe\"", "held=\"true\" extra=\"x\"", "held=\"true\" resolution=\"ok\"" };
        foreach (string mutation in caseMutations) { string changed = Rehash(valid.Replace("held=\"true\"", mutation)); Reject(delegate { DelegatedMedicalTriageRecoveryModel.FromXml(changed); }, "case " + mutation); }
        string[] quantityMutations = { "0", "-1", "01", "2147483648", "x" };
        foreach (string q in quantityMutations) { string changed = Rehash(valid.Replace("quantity=\"1\"", "quantity=\"" + q + "\"")); Reject(delegate { DelegatedMedicalTriageRecoveryModel.FromXml(changed); }, "quantity " + q); }
        Reject(delegate { DelegatedMedicalTriageRecoveryModel.FromXml(valid.Replace("<snapshot", "<snapshot extra=\"x\"")); }, "root extra");
        Reject(delegate { DelegatedMedicalTriageRecoveryModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'bad'>]>" + valid); }, "DTD");
        Reject(delegate { DelegatedMedicalTriageRecoveryModel.FromXml(valid.Replace("stock=\"stock\"", "stock=\"other\"")); }, "digest mismatch");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
