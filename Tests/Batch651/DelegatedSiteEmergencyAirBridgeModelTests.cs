using System;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using Inheritance.Colony;
using M = Inheritance.Colony.DelegatedSiteEmergencyAirBridgeModel;

public static class DelegatedSiteEmergencyAirBridgeModelTests
{
    static int passed, failed;
    static void Check(bool condition, string label) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + label); } }
    static void Reject(Action action, string label) { try { action(); Check(false, label); } catch (ArgumentException) { Check(true, label); } catch (FormatException) { Check(true, label); } catch (System.Xml.XmlException) { Check(true, label); } catch (OverflowException) { Check(true, label); } }
    static M.Leg Leg(string id, string from, string to, string transport, int seats, int medical) { return new M.Leg(id, from, to, transport, seats, medical); }
    static M.Demand Demand(string id, int priority, bool medical, int count) { return new M.Demand(id, priority, medical, count); }
    static M Make(string[] dlcs, M.Leg[] legs, M.Demand[] demands) { return new M(dlcs, legs, demands); }
    static M Example() { return Make(new string[] { "Odyssey", "Royalty", "Biotech", "Ideology" }, new M.Leg[] { Leg("l1", "A", "B", "Pod", 8, 5), Leg("l2", "B", "C", "Shuttle", 6, 3) }, new M.Demand[] { Demand("z", 2, false, 4), Demand("b", 1, true, 4), Demand("a", 1, false, 2) }); }
    static string Rehash(string xml) { int start = xml.IndexOf('>') + 1; int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal); string payload = xml.Substring(start, end - start); using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload)); StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2")); return "<snapshot digest=\"" + b.ToString() + "\">" + payload + "</snapshot>"; } }
    public static int Main()
    {
        M m = Example(); IList<M.Allocation> p = m.Plan();
        Check(m.Dlcs.Count == 4 && m.Dlcs[0] == "Biotech" && m.Dlcs[3] == "Royalty", "DLC sorted");
        Check(m.Legs.Count == 2 && m.Legs[1].To == "C", "route order");
        Check(m.Demands[0].Id == "a" && m.Demands[1].Id == "b" && m.Demands[2].Id == "z", "demand order");
        Check(p.Count == 3, "allocation count");
        Check(p[0].DemandId == "a" && p[0].Evacuated == 2 && p[0].Remaining == 0, "nonmedical");
        Check(p[1].DemandId == "b" && p[1].Evacuated == 3 && p[1].Remaining == 1, "medical bottleneck");
        Check(p[2].DemandId == "z" && p[2].Evacuated == 1 && p[2].Remaining == 3, "seat bottleneck");
        Check(m.Plan()[1].Evacuated == 3, "repeat plan");
        for (int mask = 0; mask < 16; mask++) { List<string> d = new List<string>(); string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" }; for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) d.Add(names[i]); M t = Make(d.ToArray(), new M.Leg[] { Leg("x", "A", "B", "Pod", 1, 1) }, new M.Demand[] { Demand("d", 0, true, 1) }); Check(t.Plan()[0].Evacuated == 1, "DLC combination " + mask); Check(M.FromXml(t.ToXml()).ToXml() == t.ToXml(), "DLC roundtrip " + mask); }
        M zero = Make(new string[0], new M.Leg[] { Leg("x", "A", "B", "Pod", 0, 0) }, new M.Demand[] { Demand("d", 0, true, 1) }); Check(zero.Plan()[0].Remaining == 1 && zero.Plan()[0].Evacuated == 0, "zero capacity");
        M max = Make(new string[0], new M.Leg[] { Leg("x", "A", "B", "Pod", Int32.MaxValue, Int32.MaxValue) }, new M.Demand[] { Demand("d", Int32.MaxValue, true, Int32.MaxValue) }); Check(max.Plan()[0].Evacuated == Int32.MaxValue && max.Plan()[0].Remaining == 0, "max integers");
        string xml = m.ToXml(); M copy = M.FromXml(xml); Check(copy.ToXml() == xml, "exact XML roundtrip"); Check(copy.Digest() == m.Digest() && m.Digest().Length == 64, "digest roundtrip"); Check(copy.Legs[0].Id == "l1" && copy.Legs[0].From == "A" && copy.Legs[0].Seats == 8 && copy.Legs[0].MedicalSeats == 5 && copy.Legs[1].Transport == "Shuttle", "leg fields"); Check(copy.Demands[1].Id == "b" && copy.Demands[1].Priority == 1 && copy.Demands[1].Medical && copy.Demands[1].Count == 4, "demand fields");
        M escaped = Make(new string[0], new M.Leg[] { Leg("x&\"", "A<", "B>", "Pod", 1, 0) }, new M.Demand[] { Demand("d&", 0, false, 1) }); Check(M.FromXml(escaped.ToXml()).ToXml() == escaped.ToXml(), "XML escaping");
        Reject(delegate { Leg(null, "A", "B", "Pod", 1, 0); }, "null id"); Reject(delegate { Leg(" ", "A", "B", "Pod", 1, 0); }, "blank id"); Reject(delegate { Leg(" x", "A", "B", "Pod", 1, 0); }, "trim id"); Reject(delegate { Leg("x", "A", "A", "Pod", 1, 0); }, "same site"); Reject(delegate { Leg("x", "A", "B", "pod", 1, 0); }, "transport"); Reject(delegate { Leg("x", "A", "B", "Pod", -1, 0); }, "negative seats"); Reject(delegate { Leg("x", "A", "B", "Pod", 1, -1); }, "negative medical"); Reject(delegate { Leg("x", "A", "B", "Pod", 1, 2); }, "medical exceeds seats"); Reject(delegate { Leg("x\u0001", "A", "B", "Pod", 1, 0); }, "invalid XML text");
        Reject(delegate { Demand("d", -1, false, 1); }, "negative priority"); Reject(delegate { Demand("d", 0, false, 0); }, "zero count"); Reject(delegate { Demand("d", 0, false, -1); }, "negative count");
        M.Leg l = Leg("x", "A", "B", "Pod", 1, 0); M.Demand q = Demand("d", 0, false, 1);
        Reject(delegate { Make(null, new M.Leg[] { l }, new M.Demand[] { q }); }, "null dlcs"); Reject(delegate { Make(new string[0], null, new M.Demand[] { q }); }, "null legs"); Reject(delegate { Make(new string[0], new M.Leg[] { l }, null); }, "null demands"); Reject(delegate { Make(new string[] { "Anomaly" }, new M.Leg[] { l }, new M.Demand[] { q }); }, "excluded DLC"); Reject(delegate { Make(new string[] { "Royalty", "Royalty" }, new M.Leg[] { l }, new M.Demand[] { q }); }, "duplicate DLC"); Reject(delegate { Make(new string[] { "royalty" }, new M.Leg[] { l }, new M.Demand[] { q }); }, "DLC case"); Reject(delegate { Make(new string[0], new M.Leg[] { Leg("s", "A", "B", "Shuttle", 1, 0) }, new M.Demand[] { q }); }, "shuttle requires DLC");
        Reject(delegate { Make(new string[0], new M.Leg[0], new M.Demand[] { q }); }, "empty legs"); Reject(delegate { Make(new string[0], new M.Leg[] { null }, new M.Demand[] { q }); }, "null leg"); Reject(delegate { Make(new string[0], new M.Leg[] { l, Leg("x", "B", "C", "Pod", 1, 0) }, new M.Demand[] { q }); }, "duplicate leg"); Reject(delegate { Make(new string[0], new M.Leg[] { l, Leg("y", "C", "D", "Pod", 1, 0) }, new M.Demand[] { q }); }, "disconnected"); Reject(delegate { Make(new string[0], new M.Leg[] { l, Leg("y", "B", "A", "Pod", 1, 0) }, new M.Demand[] { q }); }, "cycle"); Reject(delegate { Make(new string[0], new M.Leg[] { l }, new M.Demand[0]); }, "empty demands"); Reject(delegate { Make(new string[0], new M.Leg[] { l }, new M.Demand[] { null }); }, "null demand"); Reject(delegate { Make(new string[0], new M.Leg[] { l }, new M.Demand[] { q, q }); }, "duplicate demand");
        Reject(delegate { M.FromXml(null); }, "null XML"); Reject(delegate { M.FromXml(" "); }, "blank XML"); Reject(delegate { M.FromXml(xml.Replace("seats=\"8\"", "seats=\"7\"")); }, "tampered payload"); Reject(delegate { M.FromXml(xml.Replace(m.Digest(), new string('0', 64))); }, "tampered digest"); Reject(delegate { M.FromXml(Rehash(xml.Replace("seats=\"8\"", "seats=\"-1\""))); }, "rehash invalid capacity"); Reject(delegate { M.FromXml(Rehash(xml.Replace("name=\"Royalty\"", "name=\"Anomaly\""))); }, "rehash unsupported DLC"); Reject(delegate { M.FromXml(Rehash(xml.Replace("version=\"1\"", "version=\"2\""))); }, "rehash invalid version"); Reject(delegate { M.FromXml(xml.Replace("<snapshot", "<!DOCTYPE snapshot [<!ENTITY x 'bad'>]><snapshot")); }, "DTD"); Reject(delegate { M.FromXml(xml.Replace("<snapshot", "<!DOCTYPE snapshot SYSTEM 'file:///missing.dtd'><snapshot")); }, "external DTD"); Reject(delegate { M.FromXml(xml.Replace("<snapshot ", "<snapshot extra=\"x\" ")); }, "extra attribute");
        string changed = Rehash(xml.Replace("seats=\"8\"", "seats=\"7\"")); Check(M.FromXml(changed).Legs[0].Seats == 7, "unkeyed digest does not authenticate valid changes");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
