using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class PerformanceTickBudgetGovernorModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception e) { Check(e is ArgumentException || e is FormatException || e is System.Xml.XmlException, name + " " + e.GetType().Name); } }
    static TickBudgetComponent C(string id, string dlc, int cost, int priority, int max) { return new TickBudgetComponent(id, dlc, cost, priority, max); }
    static PerformanceTickBudgetGovernorModel M(TickBudgetComponent[] a, int b, int t) { return new PerformanceTickBudgetGovernorModel(a, b, t); }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<governor", StringComparison.Ordinal);
        int end = xml.IndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        using (SHA256 sha = SHA256.Create()) {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2"));
            return "<snapshot digest=\"" + b + "\">" + payload + "</snapshot>";
        }
    }
    public static int Main() {
        string[] dlcs = { "Base", "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string dlc in dlcs) {
            TickBudgetComponent c = C("a-_.09AZ", dlc, 1, 1, 1);
            Check(c.Dlc == dlc && c.Id == "a-_.09AZ" && c.CostMicroseconds == 1 && c.Priority == 1 && c.MaxInterval == 1, "component " + dlc);
            PerformanceTickBudgetGovernorModel m = M(new TickBudgetComponent[] { c }, 1, 60000);
            bool fits; ReadOnlyCollection<TickBudgetAllocation> a = m.Allocate(out fits);
            Check(fits && a.Count == 1 && a[0].Interval == 1 && a[0].Phase == 0 && a[0].IsDue(0) && a[0].IsDue(123), "allocate " + dlc);
            string xml = m.ToXml(); PerformanceTickBudgetGovernorModel round = PerformanceTickBudgetGovernorModel.FromXml(xml);
            Check(round.ToXml() == xml && round.Digest() == m.Digest(), "roundtrip " + dlc);
        }
        TickBudgetComponent upper = C(new string('x',128), "Base",1000000,100,10000);
        Check(upper.CostMicroseconds == 1000000 && upper.Priority == 100 && upper.MaxInterval == 10000 && upper.Id.Length == 128, "upper component");
        PerformanceTickBudgetGovernorModel limits = M(new TickBudgetComponent[] { upper },16666,1);
        Check(limits.BudgetMicroseconds == 16666 && limits.ObservedTpsMilli == 1, "upper model");
        string[] badIds = { null, "", " x", "x ", "x/y", "x y", new string('x',129) };
        foreach (string id in badIds) Reject(delegate { C(id,"Base",1,1,1); }, "invalid id");
        string[] badDlcs = { null, "", "Anomaly", "base", " Royalty", "Other" };
        foreach (string dlc in badDlcs) Reject(delegate { C("x",dlc,1,1,1); }, "invalid dlc");
        foreach (int x in new int[] { 0, -1, 1000001, Int32.MaxValue }) Reject(delegate { C("x","Base",x,1,1); }, "cost");
        foreach (int x in new int[] { 0, -1, 101, Int32.MaxValue }) Reject(delegate { C("x","Base",1,x,1); }, "priority");
        foreach (int x in new int[] { 0, -1, 10001, Int32.MaxValue }) Reject(delegate { C("x","Base",1,1,x); }, "interval");
        TickBudgetComponent one = C("x","Base",10,1,5);
        Reject(delegate { M(null,1,1); }, "null source");
        Reject(delegate { M(new TickBudgetComponent[0],1,1); }, "empty source");
        Reject(delegate { M(new TickBudgetComponent[] { null },1,1); }, "null component");
        Reject(delegate { M(new TickBudgetComponent[] { one, one },1,1); }, "duplicate");
        foreach (int x in new int[] { 0, -1, 16667 }) Reject(delegate { M(new TickBudgetComponent[] { one },x,1); }, "budget");
        foreach (int x in new int[] { 0, -1, 60001 }) Reject(delegate { M(new TickBudgetComponent[] { one },1,x); }, "tps");
        List<TickBudgetComponent> many = new List<TickBudgetComponent>();
        for (int i=0; i<10001; i++) many.Add(C("i" + i,"Base",1,1,1));
        Check(new PerformanceTickBudgetGovernorModel(many.GetRange(0,10000),1,60000).Components.Count == 10000, "max count");
        Reject(delegate { new PerformanceTickBudgetGovernorModel(many,1,1); }, "too many");
        bool fit; PerformanceTickBudgetGovernorModel model = M(new TickBudgetComponent[] { C("b","Royalty",10,10,4), C("a","Base",10,1,4) }, 15,60000);
        ReadOnlyCollection<TickBudgetAllocation> allocations = model.Allocate(out fit);
        Check(fit && allocations[0].Component.Id == "a" && allocations[0].Interval == 2 && allocations[1].Interval == 1, "priority and sorting");
        Check(allocations[0].Phase == 0 && allocations[0].IsDue(2) && !allocations[0].IsDue(1), "due phase zero");
        Reject(delegate { allocations[0].IsDue(-1); }, "negative tick");
        model = M(new TickBudgetComponent[] { C("b","Biotech",10,1,2), C("a","Base",10,1,2) }, 10,60000);
        allocations = model.Allocate(out fit);
        Check(fit && allocations[0].Interval == 2 && allocations[1].Interval == 2 && allocations[1].Phase == 1, "tie and phase");
        Check(allocations[1].IsDue(1) && !allocations[1].IsDue(2) && allocations[1].IsDue(Int64.MaxValue), "due phase one");
        model = M(new TickBudgetComponent[] { one },1,60000); allocations = model.Allocate(out fit);
        Check(!fit && allocations[0].Interval == 5, "cannot fit");
        model = M(new TickBudgetComponent[] { one },10,30000); allocations = model.Allocate(out fit);
        Check(fit && allocations[0].Interval == 2, "low tps");
        string valid = model.ToXml();
        Check(PerformanceTickBudgetGovernorModel.FromXml(valid).ToXml() == valid, "full xml equality");
        Reject(delegate { PerformanceTickBudgetGovernorModel.FromXml(null); }, "null xml");
        Reject(delegate { PerformanceTickBudgetGovernorModel.FromXml(""); }, "empty xml");
        Reject(delegate { PerformanceTickBudgetGovernorModel.FromXml(new string('x',4000001)); }, "oversize xml");
        Reject(delegate { PerformanceTickBudgetGovernorModel.FromXml(valid.Replace("cost=\"10\"", "cost=\"11\"")); }, "tampered digest");
        Reject(delegate { PerformanceTickBudgetGovernorModel.FromXml(valid.Replace("digest=\"", "digest=\"0")); }, "tampered hash");
        string[] changes = { "cost=\"0\"", "cost=\"01\"", "cost=\"1000001\"", "cost=\"-1\"", "cost=\"abc\"" };
        foreach (string change in changes) { string altered = Rehash(valid.Replace("cost=\"10\"", change)); Reject(delegate { PerformanceTickBudgetGovernorModel.FromXml(altered); }, "rehashed invalid cost"); }
        Reject(delegate { PerformanceTickBudgetGovernorModel.FromXml(Rehash(valid.Replace("dlc=\"Base\"", "dlc=\"Anomaly\""))); }, "rehashed excluded dlc");
        Reject(delegate { PerformanceTickBudgetGovernorModel.FromXml(Rehash(valid.Replace("priority=\"1\"", "priority=\"101\""))); }, "rehashed priority");
        Reject(delegate { PerformanceTickBudgetGovernorModel.FromXml(Rehash(valid.Replace("maxInterval=\"5\"", "maxInterval=\"0\""))); }, "rehashed interval");
        Reject(delegate { PerformanceTickBudgetGovernorModel.FromXml(Rehash(valid.Replace("budget=\"10\"", "budget=\"0\""))); }, "rehashed budget");
        Reject(delegate { PerformanceTickBudgetGovernorModel.FromXml(Rehash(valid.Replace("tpsMilli=\"30000\"", "tpsMilli=\"60001\""))); }, "rehashed tps");
        Reject(delegate { PerformanceTickBudgetGovernorModel.FromXml(Rehash(valid.Replace("<component ", "<component extra=\"x\" "))); }, "rehashed extra attribute");
        Reject(delegate { PerformanceTickBudgetGovernorModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'a'>]>" + valid); }, "DTD");
        Reject(delegate { PerformanceTickBudgetGovernorModel.FromXml("<!DOCTYPE snapshot SYSTEM 'file:///nonexistent'>" + valid); }, "external DTD");
        string changed = Rehash(valid.Replace("cost=\"10\"", "cost=\"11\""));
        Check(PerformanceTickBudgetGovernorModel.FromXml(changed).Components[0].CostMicroseconds == 11, "valid recomputed digest accepted");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
