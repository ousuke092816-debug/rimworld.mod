using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

public static class DelegatedRosterShiftAndFatigueModelTests
{
    static int passed, failed;
    static void Check(bool ok, string label) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + label); } }
    static void Reject(Action action, string label) { try { action(); Check(false, label); } catch (Exception) { Check(true, label); } }
    static RosterMember M(string id, int f, bool med, RosterDuty d) { return new RosterMember(id, f, med, d); }
    static DelegatedRosterShiftAndFatigueModel Make(int round, RosterMember[] m, string[] d) { return new DelegatedRosterShiftAndFatigueModel(round, m, d); }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<roster", StringComparison.Ordinal);
        int end = xml.IndexOf("</roster>", StringComparison.Ordinal) + 9;
        string payload = xml.Substring(start, end - start);
        byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder(); foreach (byte v in hash) b.Append(v.ToString("x2"));
        return "<snapshot digest=\"" + b.ToString() + "\">" + payload + "</snapshot>";
    }
    public static int Main() {
        string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        RosterMember[] people = { M("C", 50, false, RosterDuty.Rest), M("A", 10, false, RosterDuty.Shift), M("B", 10, false, RosterDuty.Emergency), M("D", 20, true, RosterDuty.MedicalRest) };
        for (int mask = 0; mask < 16; mask++) {
            List<string> dlcs = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(packs[i]);
            DelegatedRosterShiftAndFatigueModel model = Make(0, people, dlcs.ToArray());
            string xml = model.ToXml(); DelegatedRosterShiftAndFatigueModel copy = DelegatedRosterShiftAndFatigueModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest() == model.Digest(), "roundtrip " + mask);
            Check(copy.Members.Count == 4 && copy.Dlcs.Count == dlcs.Count && copy.Members[0].Id == "A", "contents " + mask);
        }
        for (int round = 0; round < 3; round++) {
            RosterMember[] tied = { M("A", 50, false, RosterDuty.Rest), M("B", 50, false, RosterDuty.Rest), M("C", 50, false, RosterDuty.Rest) };
            DelegatedRosterShiftAndFatigueModel next = Make(round, tied, packs).Advance(1, 1);
            for (int i = 0; i < 3; i++) { RosterDuty expected = i == round ? RosterDuty.Emergency : i == (round + 1) % 3 ? RosterDuty.Shift : RosterDuty.Rest; int delta = expected == RosterDuty.Emergency ? 25 : expected == RosterDuty.Shift ? 15 : -15; Check(next.Members[i].Duty == expected && next.Members[i].Fatigue == 50 + delta, "rotation"); }
            Check(next.Round == round + 1, "round increment");
        }
        DelegatedRosterShiftAndFatigueModel original = Make(0, people, packs); DelegatedRosterShiftAndFatigueModel advanced = original.Advance(1, 1);
        Check(advanced.Members[0].Duty == RosterDuty.Emergency && advanced.Members[0].Fatigue == 35, "emergency priority");
        Check(advanced.Members[1].Duty == RosterDuty.Shift && advanced.Members[1].Fatigue == 25, "shift priority");
        Check(advanced.Members[2].Duty == RosterDuty.Rest && advanced.Members[2].Fatigue == 35, "rest");
        Check(advanced.Members[3].Duty == RosterDuty.MedicalRest && advanced.Members[3].Fatigue == 0, "medical");
        Check(original.Round == 0 && original.Members[0].Fatigue == 10, "immutable original");
        Check(Make(0, new[] { M("a", 99, false, RosterDuty.Rest) }, new string[0]).Advance(0, 1).Members[0].Fatigue == 100, "upper clamp");
        Check(Make(0, new[] { M("a", 0, false, RosterDuty.Rest) }, new string[0]).Advance(0, 0).Members[0].Fatigue == 0, "lower clamp");
        Reject(delegate { M(null, 0, false, RosterDuty.Rest); }, "null id");
        Reject(delegate { M(" ", 0, false, RosterDuty.Rest); }, "blank id");
        Reject(delegate { M("a\u0001", 0, false, RosterDuty.Rest); }, "invalid xml id");
        Reject(delegate { M("a", -1, false, RosterDuty.Rest); }, "low fatigue");
        Reject(delegate { M("a", 101, false, RosterDuty.Rest); }, "high fatigue");
        Reject(delegate { M("a", 0, false, (RosterDuty)99); }, "invalid duty");
        Reject(delegate { M("a", 0, true, RosterDuty.Rest); }, "medical required");
        Reject(delegate { M("a", 0, false, RosterDuty.MedicalRest); }, "medical absent");
        Reject(delegate { Make(-1, people, packs); }, "negative round");
        Reject(delegate { Make(0, null, packs); }, "null members");
        Reject(delegate { Make(0, people, null); }, "null packs");
        Reject(delegate { Make(0, new RosterMember[0], packs); }, "empty roster");
        Reject(delegate { Make(0, new RosterMember[] { null }, packs); }, "null member");
        Reject(delegate { Make(0, new[] { people[0], people[0] }, packs); }, "duplicate member");
        Reject(delegate { Make(0, people, new[] { "Anomaly" }); }, "excluded dlc");
        Reject(delegate { Make(0, people, new[] { "royalty" }); }, "unknown dlc");
        Reject(delegate { Make(0, people, new[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { original.Advance(-1, 0); }, "negative shift");
        Reject(delegate { original.Advance(0, -1); }, "negative emergency");
        Reject(delegate { original.Advance(5, 0); }, "too many shifts");
        Reject(delegate { original.Advance(0, 5); }, "too many emergencies");
        Reject(delegate { original.Advance(2, 2); }, "insufficient eligible");
        Reject(delegate { Make(Int32.MaxValue, people, packs).Advance(0, 0); }, "round overflow");
        Reject(delegate { original.Members.Add(people[0]); }, "readonly members");
        Reject(delegate { original.Dlcs.Add("Royalty"); }, "readonly dlcs");
        for (int emergency = 0; emergency <= 3; emergency++) for (int shift = 0; shift <= 3 - emergency; shift++) {
            DelegatedRosterShiftAndFatigueModel n = original.Advance(shift, emergency);
            for (int i = 0; i < 3; i++) {
                RosterDuty duty = i < emergency ? RosterDuty.Emergency : i < emergency + shift ? RosterDuty.Shift : RosterDuty.Rest;
                int delta = duty == RosterDuty.Emergency ? 25 : duty == RosterDuty.Shift ? 15 : -15;
                Check(n.Members[i].Duty == duty && n.Members[i].Fatigue == Math.Max(0, Math.Min(100, original.Members[i].Fatigue + delta)), "all allocation counts");
            }
            Check(n.Members[3].Duty == RosterDuty.MedicalRest, "medical priority all allocations");
        }
        string valid = original.ToXml();
        string[] mutations = { valid.Replace("round=\"0\"", "round=\"00\""), valid.Replace("fatigue=\"10\"", "fatigue=\"010\""), valid.Replace("medical=\"false\"", "medical=\"0\""), valid.Replace("<roster ", "<roster extra=\"x\" "), valid.Replace("<member ", "<member extra=\"x\" "), valid.Replace("<dlc ", "<dlc extra=\"x\" "), valid.Replace("</roster>", "<unknown /></roster>"), valid.Replace("name=\"Royalty\"", "name=\"Anomaly\""), valid.Replace("duty=\"Shift\"", "duty=\"999\""), valid.Replace("id=\"B\"", "id=\"A\"") };
        for (int i = 0; i < mutations.Length; i++) { string mutated = Rehash(mutations[i]); Check(mutated != valid, "mutation applied"); Reject(delegate { DelegatedRosterShiftAndFatigueModel.FromXml(mutated); }, "rehashed mutation"); }
        Reject(delegate { DelegatedRosterShiftAndFatigueModel.FromXml(valid.Replace("digest=\"", "digest=\"0")); }, "digest");
        Reject(delegate { DelegatedRosterShiftAndFatigueModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + valid); }, "DTD");
        Reject(delegate { DelegatedRosterShiftAndFatigueModel.FromXml(null); }, "null xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}

