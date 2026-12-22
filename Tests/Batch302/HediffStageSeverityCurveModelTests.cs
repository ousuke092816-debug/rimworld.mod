using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;
using Model = Inheritance.Core.HediffStageSeverityCurveModel;

public static class HediffStageSeverityCurveModelTests
{
    private static int passed, failed;
    private static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    private static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (ArgumentException) { Check(true, name); } catch (FormatException) { Check(true, name); } catch (System.Xml.XmlException) { Check(true, name); } }
    private static Model Make(string dlc) { return new Model("Test", dlc, 0.9, 0.2, new Model.Stage[] { new Model.Stage("low", 0), new Model.Stage("mid", 0.3), new Model.Stage("high", 0.7) }, new Model.RecoveryPoint[] { new Model.RecoveryPoint(0, 0), new Model.RecoveryPoint(10, 0.2), new Model.RecoveryPoint(20, 0.6) }); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</Snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder();
        foreach (byte v in hash) b.Append(v.ToString("x2"));
        return "<Snapshot digest=\"" + b.ToString() + "\">" + payload + "</Snapshot>";
    }
    public static int Main()
    {
        foreach (string dlc in new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" })
        {
            Model m = Make(dlc); string xml = m.ToXml(); Model copy = Model.FromXml(xml);
            Check(copy.ToXml() == xml, dlc + " exact XML");
            Check(copy.Digest() == m.Digest(), dlc + " digest");
            Check(copy.DefName == "Test" && copy.Dlc == dlc && copy.LethalSeverity == 0.9 && copy.SafetyMargin == 0.2, dlc + " fields");
            Check(copy.Stages.Count == 3 && copy.Recovery.Count == 3, dlc + " counts");
            for (int i = 0; i < m.Stages.Count; i++) Check(copy.Stages[i].Id == m.Stages[i].Id && copy.Stages[i].MinimumSeverity == m.Stages[i].MinimumSeverity, dlc + " stage " + i);
            for (int i = 0; i < m.Recovery.Count; i++) Check(copy.Recovery[i].Time == m.Recovery[i].Time && copy.Recovery[i].Recovered == m.Recovery[i].Recovered, dlc + " point " + i);
        }
        Model model = Make("Royalty");
        double[] values = { 0, 0.299, 0.3, 0.699, 0.7, 1 };
        string[] names = { "low", "low", "mid", "mid", "high", "high" };
        for (int i = 0; i < values.Length; i++) Check(model.StageAt(values[i]).Id == names[i], "stage boundary " + i);
        Check(!model.IsWithinSafetyMargin(0.699), "below margin");
        Check(model.IsWithinSafetyMargin(0.9 - 0.2), "at margin");
        Check(model.IsWithinSafetyMargin(1), "above margin");
        double[] times = { 0, 5, 10, 15, 20, 1000000 };
        double[] expected = { 0.8, 0.7, 0.6, 0.4, 0.2, 0.2 };
        for (int i = 0; i < times.Length; i++) Check(Math.Abs(model.SeverityAfterRecovery(0.8, times[i]) - expected[i]) < 1e-12, "recovery " + i);
        Check(model.SeverityAfterRecovery(0.1, 20) == 0, "recovery clamp");
        foreach (double bad in new double[] { -1, 1.01, Double.NaN, Double.PositiveInfinity, Double.NegativeInfinity })
        {
            double v = bad;
            Reject(delegate { model.StageAt(v); }, "bad severity stage");
            Reject(delegate { model.IsWithinSafetyMargin(v); }, "bad severity margin");
            Reject(delegate { model.SeverityAfterRecovery(v, 0); }, "bad initial");
            Reject(delegate { new Model.Stage("s", v); }, "bad stage threshold");
            Reject(delegate { new Model.RecoveryPoint(0, v); }, "bad recovered");
        }
        foreach (double bad in new double[] { -1, 1000001, Double.NaN, Double.PositiveInfinity }) { double v = bad; Reject(delegate { model.SeverityAfterRecovery(0, v); }, "bad time"); Reject(delegate { new Model.RecoveryPoint(v, 0); }, "bad point time"); }
        foreach (string bad in new string[] { null, "", "Anomaly", "royalty", "Royalty " }) { string d = bad; Reject(delegate { Make(d); }, "bad DLC"); }
        foreach (string bad in new string[] { null, "", " x", "x ", "\u0001" }) { string n = bad; Reject(delegate { new Model.Stage(n, 0); }, "bad name"); }
        Model.Stage[] s = { new Model.Stage("s", 0) }; Model.RecoveryPoint[] r = { new Model.RecoveryPoint(0, 0) };
        Reject(delegate { new Model("x", "Royalty", 0, 0, s, r); }, "zero lethal");
        Reject(delegate { new Model("x", "Royalty", 1, 1.01, s, r); }, "margin too large");
        Reject(delegate { new Model("x", "Royalty", 1, 0, null, r); }, "null stages");
        Reject(delegate { new Model("x", "Royalty", 1, 0, s, null); }, "null recovery");
        Reject(delegate { new Model("x", "Royalty", 1, 0, new Model.Stage[0], r); }, "empty stages");
        Reject(delegate { new Model("x", "Royalty", 1, 0, s, new Model.RecoveryPoint[0]); }, "empty recovery");
        Reject(delegate { new Model("x", "Royalty", 1, 0, new Model.Stage[] { null }, r); }, "null stage");
        Reject(delegate { new Model("x", "Royalty", 1, 0, new Model.Stage[] { new Model.Stage("s", 0), new Model.Stage("s", 0.5) }, r); }, "duplicate id");
        Reject(delegate { new Model("x", "Royalty", 1, 0, new Model.Stage[] { new Model.Stage("s", 0.1) }, r); }, "stage starts nonzero");
        Reject(delegate { new Model("x", "Royalty", 1, 0, new Model.Stage[] { new Model.Stage("s", 0), new Model.Stage("t", 1) }, r); }, "stage at lethal");
        Reject(delegate { new Model("x", "Royalty", 1, 0, s, new Model.RecoveryPoint[] { null }); }, "null point");
        Reject(delegate { new Model("x", "Royalty", 1, 0, s, new Model.RecoveryPoint[] { new Model.RecoveryPoint(1, 0) }); }, "point starts late");
        Reject(delegate { new Model("x", "Royalty", 1, 0, s, new Model.RecoveryPoint[] { new Model.RecoveryPoint(0, 0), new Model.RecoveryPoint(1, 0.5), new Model.RecoveryPoint(2, 0.4) }); }, "decreasing recovery");
        string xml0 = model.ToXml();
        string[] mutations = { "dlc=\"Anomaly\"", "lethal=\"0\"", "margin=\"1\"", "def=\"\"", "min=\"1\"", "id=\"\"", "time=\"-1\"", "recovered=\"2\"" };
        string[] originals = { "dlc=\"Royalty\"", "lethal=\"0.9\"", "margin=\"0.2\"", "def=\"Test\"", "min=\"0.3\"", "id=\"mid\"", "time=\"10\"", "recovered=\"0.2\"" };
        for (int i = 0; i < mutations.Length; i++) { string changed = Rehash(xml0.Replace(originals[i], mutations[i])); Check(changed != xml0, "mutation applied " + i); Reject(delegate { Model.FromXml(changed); }, "rehashed invalid attribute " + i); }
        string[] elementMutations = { xml0.Replace("<Stage ", "<Unknown "), xml0.Replace("<Point ", "<Unknown "), xml0.Replace("<Stage ", "<Stage extra=\"x\" "), xml0.Replace("<Point ", "<Point extra=\"x\" ") };
        foreach (string changed in elementMutations) { string v = Rehash(changed); Reject(delegate { Model.FromXml(v); }, "rehashed invalid element"); }
        Reject(delegate { Model.FromXml(xml0.Replace("id=\"mid\"", "id=\"changed\"")); }, "stale digest");
        Reject(delegate { Model.FromXml("<!DOCTYPE Snapshot [<!ENTITY x 'x'>]>" + xml0); }, "DTD prohibited");
        Check(Model.FromXml(Rehash(xml0.Replace("def=\"Test\"", "def=\"Other\""))).DefName == "Other", "valid rehashed change accepted");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
