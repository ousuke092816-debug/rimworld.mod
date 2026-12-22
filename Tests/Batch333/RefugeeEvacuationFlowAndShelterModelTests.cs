using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class RefugeeEvacuationFlowAndShelterModelTests
{
    private static int passed, failed;
    private static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    private static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    private static RefugeeEvacuationFlowAndShelterModel Make(int n, int days, int food, int sanitation, int capacity, bool safe, IEnumerable<RefugeeShelterInput> shelters, IEnumerable<string> dlcs)
    { return new RefugeeEvacuationFlowAndShelterModel("origin", n, days, food, sanitation, capacity, safe, shelters, dlcs); }
    private static string Rehash(string payload)
    {
        byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder(); foreach (byte v in hash) b.Append(v.ToString("x2"));
        return "<snapshot digest=\"" + b.ToString() + "\">" + payload + "</snapshot>";
    }
    public static int Main()
    {
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        RefugeeShelterInput[] shelters = { new RefugeeShelterInput("z", 10, 7), new RefugeeShelterInput("a", 8, 2) };
        for (int mask = 0; mask < 16; mask++) {
            List<string> dlcs = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(all[i]);
            RefugeeEvacuationFlowAndShelterModel m = Make(8, 3, 2, 4, 5, true, shelters, dlcs);
            Check(m.Sheltered == 8 && m.Unsheltered == 0 && m.FoodDemand == 48 && m.SanitationDemand == 96, "demand " + mask);
            Check(m.Allocations[0].Id == "a" && m.Allocations[0].Admitted == 6 && m.Allocations[1].Admitted == 2, "allocation " + mask);
            Check(m.PlannedReturn == 5 && m.RemainingAfterReturn == 3, "return " + mask);
            string xml = m.ToXml(); RefugeeEvacuationFlowAndShelterModel round = RefugeeEvacuationFlowAndShelterModel.FromXml(xml);
            Check(round.ToXml() == xml && round.Digest() == m.Digest(), "roundtrip " + mask);
            Check(round.Dlcs.Count == dlcs.Count && round.Shelters.Count == 2 && round.Shelters[0].Occupied == 2, "roundtrip fields " + mask);
        }
        RefugeeEvacuationFlowAndShelterModel empty = Make(0, 1, 0, 0, 0, false, new RefugeeShelterInput[0], new string[0]);
        Check(empty.Sheltered == 0 && empty.Unsheltered == 0 && empty.PlannedReturn == 0 && empty.FoodDemand == 0, "zero");
        RefugeeEvacuationFlowAndShelterModel shortage = Make(20, 1, 1, 1, 50, true, shelters, all);
        Check(shortage.Sheltered == 9 && shortage.Unsheltered == 11 && shortage.PlannedReturn == 20, "shortage and return cap");
        Check(Make(20, 1, 1, 1, 50, false, shelters, all).PlannedReturn == 0, "unsafe return");
        Check(Make(Int32.MaxValue, 1, 1, 1, 0, false, shelters, all).FoodDemand == Int32.MaxValue, "maximum");
        Reject(delegate { Make(Int32.MaxValue, Int32.MaxValue, Int32.MaxValue, 0, 0, false, shelters, all); }, "overflow");
        Reject(delegate { new RefugeeShelterInput("", 0, 0); }, "empty id");
        Reject(delegate { new RefugeeShelterInput(" bad", 0, 0); }, "space id");
        Reject(delegate { new RefugeeShelterInput("x!", 0, 0); }, "invalid id");
        Reject(delegate { new RefugeeShelterInput("x", -1, 0); }, "negative capacity");
        Reject(delegate { new RefugeeShelterInput("x", 1, -1); }, "negative occupied");
        Reject(delegate { new RefugeeShelterInput("x", 1, 2); }, "over capacity");
        Reject(delegate { Make(-1, 1, 0, 0, 0, false, shelters, all); }, "negative displaced");
        Reject(delegate { Make(1, 0, 0, 0, 0, false, shelters, all); }, "days");
        Reject(delegate { Make(1, 1, -1, 0, 0, false, shelters, all); }, "food");
        Reject(delegate { Make(1, 1, 0, -1, 0, false, shelters, all); }, "sanitation");
        Reject(delegate { Make(1, 1, 0, 0, -1, false, shelters, all); }, "return capacity");
        Reject(delegate { Make(1, 1, 0, 0, 0, false, null, all); }, "null shelters");
        Reject(delegate { Make(1, 1, 0, 0, 0, false, shelters, null); }, "null dlcs");
        Reject(delegate { Make(1, 1, 0, 0, 0, false, new RefugeeShelterInput[] { null }, all); }, "null shelter");
        Reject(delegate { Make(1, 1, 0, 0, 0, false, new RefugeeShelterInput[] { shelters[0], shelters[0] }, all); }, "duplicate shelter");
        Reject(delegate { Make(1, 1, 0, 0, 0, false, new RefugeeShelterInput[] { new RefugeeShelterInput("origin", 1, 0) }, all); }, "origin shelter");
        Reject(delegate { Make(1, 1, 0, 0, 0, false, shelters, new string[] { "Anomaly" }); }, "unsupported dlc");
        Reject(delegate { Make(1, 1, 0, 0, 0, false, shelters, new string[] { "royalty" }); }, "case dlc");
        Reject(delegate { Make(1, 1, 0, 0, 0, false, shelters, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        string valid = shortage.ToXml(); int start = valid.IndexOf("<evacuation", StringComparison.Ordinal); string payload = valid.Substring(start, valid.Length - start - "</snapshot>".Length);
        string[] mutations = { payload.Replace(" origin=", " extra=\"x\" origin="), payload.Replace("<dlc ", "<dlc extra=\"x\" "), payload.Replace("<shelter ", "<shelter extra=\"x\" "), payload.Replace("</evacuation>", "<unknown /></evacuation>"), payload.Replace("returnSafe=\"true\"", "returnSafe=\"TRUE\""), payload.Replace("displaced=\"20\"", "displaced=\"020\""), payload.Replace("id=\"Biotech\"", "id=\"Anomaly\""), payload.Replace("occupied=\"2\"", "occupied=\"999\"") };
        for (int i = 0; i < mutations.Length; i++) { string mutated = Rehash(mutations[i]); Reject(delegate { RefugeeEvacuationFlowAndShelterModel.FromXml(mutated); }, "rehash mutation " + i); }
        Reject(delegate { RefugeeEvacuationFlowAndShelterModel.FromXml(valid.Replace("displaced=\"20\"", "displaced=\"21\"")); }, "digest mismatch");
        Reject(delegate { RefugeeEvacuationFlowAndShelterModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + valid); }, "DTD");
        Reject(delegate { RefugeeEvacuationFlowAndShelterModel.FromXml(null); }, "null xml");
        Console.WriteLine("Passed: " + passed + ", failed: " + failed); return failed == 0 ? 0 : 1;
    }
}
