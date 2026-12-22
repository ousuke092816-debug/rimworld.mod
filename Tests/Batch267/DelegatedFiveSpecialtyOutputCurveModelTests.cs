using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

public static class DelegatedFiveSpecialtyOutputCurveModelTests
{
    static int passed, failed;
    static void Check(bool value, string label) { if (value) passed++; else { failed++; Console.WriteLine("FAIL " + label); } }
    static void Reject(Action action, string label) { try { action(); Check(false, label); } catch (Exception) { Check(true, label); } }
    static FiveSpecialtyAllocation[] Make(int workers, int aptitude) {
        FiveSpecialtyAllocation[] a = new FiveSpecialtyAllocation[5];
        for (int i = 0; i < 5; i++) a[i] = new FiveSpecialtyAllocation((FiveSpecialty)i, workers, aptitude);
        return a;
    }
    static DelegatedFiveSpecialtyOutputCurveModel Model(int workers, int aptitude, int food, string[] dlc) {
        return new DelegatedFiveSpecialtyOutputCurveModel("site & one", food, Make(workers, aptitude), dlc);
    }
    static long Expected(int s, int count, int aptitude, int food) {
        int[] bases = { 1000, 800, 600, 700, 500 }; int quarters = 0;
        for (int i = 1; i <= count; i++) quarters += i <= 5 ? 4 : i <= 10 ? 3 : i <= 20 ? 2 : 1;
        return (long)quarters * bases[s] * aptitude * food / 40000;
    }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<curve", StringComparison.Ordinal);
        int end = xml.IndexOf("</curve>", StringComparison.Ordinal) + 8;
        string payload = xml.Substring(start, end - start); string hash = "";
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash += b.ToString("x2");
        return "<outputCurveState digest=\"" + hash + "\">" + payload + "</outputCurveState>";
    }
    public static int Main() {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        int[] counts = { 0, 1, 4, 5, 6, 9, 10, 11, 19, 20, 21, 99, 100 };
        int[] aptitudes = { 0, 1, 99, 100, 199, 200 }; int[] foods = { 0, 1, 50, 99, 100 };
        foreach (int n in counts) foreach (int a in aptitudes) foreach (int f in foods) {
            DelegatedFiveSpecialtyOutputCurveModel m = Model(n, a, f, new string[0]);
            for (int s = 0; s < 5; s++) Check(m.OutputMilliUnits((FiveSpecialty)s) == Expected(s, n, a, f), "curve");
        }
        for (int mask = 0; mask < 16; mask++) {
            List<string> d = new List<string>(); for (int i = 3; i >= 0; i--) if ((mask & (1 << i)) != 0) d.Add(names[i]);
            DelegatedFiveSpecialtyOutputCurveModel m = Model(21, 137, 83, d.ToArray()); string xml = m.Serialize();
            DelegatedFiveSpecialtyOutputCurveModel copy = DelegatedFiveSpecialtyOutputCurveModel.Deserialize(xml);
            Check(copy.Serialize() == xml && copy.StateDigest == m.StateDigest && copy.SiteId == m.SiteId && copy.FoodSupplyPercent == m.FoodSupplyPercent, "roundtrip");
            Check(copy.Dlc.Count == d.Count, "dlc count");
            for (int s = 0; s < 5; s++) Check(copy.Allocations[s].Specialty == (FiveSpecialty)s && copy.Allocations[s].Workers == 21 && copy.Allocations[s].AptitudePercent == 137 && copy.OutputMilliUnits((FiveSpecialty)s) == m.OutputMilliUnits((FiveSpecialty)s), "roundtrip fields");
        }
        Reject(delegate { new FiveSpecialtyAllocation((FiveSpecialty)(-1), 0, 0); }, "enum low");
        Reject(delegate { new FiveSpecialtyAllocation((FiveSpecialty)5, 0, 0); }, "enum high");
        foreach (int n in new int[] { -1, 101, Int32.MinValue, Int32.MaxValue }) { int x = n; Reject(delegate { new FiveSpecialtyAllocation(FiveSpecialty.Farming, x, 0); }, "workers"); }
        foreach (int n in new int[] { -1, 201, Int32.MinValue, Int32.MaxValue }) { int x = n; Reject(delegate { new FiveSpecialtyAllocation(FiveSpecialty.Farming, 0, x); }, "aptitude"); }
        foreach (int n in new int[] { -1, 101, Int32.MinValue, Int32.MaxValue }) { int x = n; Reject(delegate { Model(1, 1, x, new string[0]); }, "food"); }
        Reject(delegate { Model(1, 1, 1, new string[] { "Anomaly" }); }, "unsupported DLC");
        Reject(delegate { Model(1, 1, 1, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { Model(1, 1, 1, new string[] { null }); }, "null DLC entry");
        Reject(delegate { new DelegatedFiveSpecialtyOutputCurveModel(null, 1, Make(1, 1), names); }, "null id");
        Reject(delegate { new DelegatedFiveSpecialtyOutputCurveModel(" ", 1, Make(1, 1), names); }, "blank id");
        Reject(delegate { new DelegatedFiveSpecialtyOutputCurveModel("Anomaly", 1, Make(1, 1), names); }, "unsupported id");
        Reject(delegate { new DelegatedFiveSpecialtyOutputCurveModel("x", 1, null, names); }, "null allocations");
        Reject(delegate { new DelegatedFiveSpecialtyOutputCurveModel("x", 1, Make(1, 1), null); }, "null DLC");
        Reject(delegate { new DelegatedFiveSpecialtyOutputCurveModel("x", 1, new FiveSpecialtyAllocation[0], names); }, "missing allocations");
        FiveSpecialtyAllocation[] duplicate = Make(1, 1); duplicate[4] = duplicate[0];
        Reject(delegate { new DelegatedFiveSpecialtyOutputCurveModel("x", 1, duplicate, names); }, "duplicate allocations");
        Reject(delegate { Model(1, 1, 1, names).OutputMilliUnits((FiveSpecialty)5); }, "invalid output enum");
        string valid = Model(21, 137, 83, names).Serialize();
        string[] changes = { "version", "site", "food", "name", "specialty", "workers", "aptitude", "digest" };
        foreach (string attr in changes) {
            string marker = attr + "=\""; int pos = valid.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
            string mutated = valid.Insert(pos, "X"); Reject(delegate { DelegatedFiveSpecialtyOutputCurveModel.Deserialize(mutated); }, "attribute " + attr);
            if (attr != "digest" && attr != "site") { string rehashed = Rehash(mutated); Reject(delegate { DelegatedFiveSpecialtyOutputCurveModel.Deserialize(rehashed); }, "rehash " + attr); }
        }
        for (int i = 0; i < 5; i++) {
            string spec = ((FiveSpecialty)i).ToString(); string mutated = valid.Replace("specialty=\"" + spec + "\"", "specialty=\"" + spec + "X\"");
            Reject(delegate { DelegatedFiveSpecialtyOutputCurveModel.Deserialize(mutated); }, "specialty mutation");
            string rehashed = Rehash(mutated); Reject(delegate { DelegatedFiveSpecialtyOutputCurveModel.Deserialize(rehashed); }, "rehash specialty");
        }
        string[] mutations = { valid.Replace("<curve ", "<curve extra=\"1\" "), valid.Replace("<allocation ", "<allocation extra=\"1\" "), valid.Replace("<dlc ", "<dlc extra=\"1\" "), valid.Replace("</curve>", "<unknown /></curve>"), valid.Replace("</curve>", "text</curve>"), valid.Replace("<curve ", "<curve2 ").Replace("</curve>", "</curve2>"), valid.Replace("<outputCurveState ", "<other ").Replace("</outputCurveState>", "</other>"), valid + " ", valid.Replace("digest=\"", "other=\""), valid.Replace("version=\"1\"", "version=\"2\"") };
        foreach (string mutation in mutations) { string x = mutation; Reject(delegate { DelegatedFiveSpecialtyOutputCurveModel.Deserialize(x); }, "XML mutation"); }
        Reject(delegate { DelegatedFiveSpecialtyOutputCurveModel.Deserialize("<!DOCTYPE outputCurveState [<!ENTITY x 'a'>]>" + valid); }, "DTD");
        Reject(delegate { DelegatedFiveSpecialtyOutputCurveModel.Deserialize(null); }, "null XML");
        Console.WriteLine("passed={0} failed={1}", passed, failed); return failed == 0 ? 0 : 1;
    }
}

