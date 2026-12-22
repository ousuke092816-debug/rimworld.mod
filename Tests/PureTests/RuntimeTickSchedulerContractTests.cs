using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class RuntimeTickSchedulerContractTests
    {
        private static RuntimeTickSchedulerEngine Make(int cap)
        { return new RuntimeTickSchedulerEngine(0, cap, 2, 3, 4, 5, 6); }
        private static string Signed(string payload)
        {
            string digest;
            using (SHA256 sha = SHA256.Create())
                digest = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
            return "<RuntimeTickScheduler Version=\"1\" StateDigest=\"" + digest + "\">" + payload + "</RuntimeTickScheduler>";
        }
        private static string Payload(string xml)
        { XmlDocument doc = new XmlDocument(); doc.LoadXml(xml); return doc.DocumentElement.InnerText; }
        private static void EqualState(RuntimeTickSchedulerEngine a, RuntimeTickSchedulerEngine b)
        {
            PureAssert.AreEqual(a.LastObservedTick, b.LastObservedTick);
            PureAssert.AreEqual(a.MaxCatchUpStepsPerTick, b.MaxCatchUpStepsPerTick);
            for (int i = 0; i < 5; i++) { RuntimeTickSubsystem s = (RuntimeTickSubsystem)i; PureAssert.AreEqual(a.GetInterval(s), b.GetInterval(s)); PureAssert.AreEqual(a.GetCursor(s), b.GetCursor(s)); PureAssert.AreEqual(a.GetFault(s), b.GetFault(s)); }
            PureAssert.AreEqual(a.StateDigest, b.StateDigest);
        }
        public static void Register(TestSuiteRunner runner)
        {
            for (int index = 0; index < 5; index++) for (int tick = 0; tick <= 12; tick++)
            {
                int n = index, t = tick;
                runner.Add("50B interval " + n + "/" + t, delegate {
                    RuntimeTickSchedulerEngine e = Make(100); List<long> calls = new List<long>(); RuntimeTickSubsystem s = (RuntimeTickSubsystem)n;
                    e.SetHandler(s, delegate(long due) { calls.Add(due); });
                    int interval = n + 2; PureAssert.AreEqual(t / interval, e.Tick(t)); PureAssert.AreEqual(t / interval, calls.Count);
                    for (int j = 0; j < calls.Count; j++) PureAssert.AreEqual((long)((j + 1) * interval), calls[j]);
                    PureAssert.AreEqual((long)(t / interval * interval), e.GetCursor(s)); PureAssert.AreEqual((long)t, e.LastObservedTick);
                });
            }
            for (int cap = 1; cap <= 8; cap++)
            {
                int c = cap;
                runner.Add("50B bounded catchup " + c, delegate {
                    RuntimeTickSchedulerEngine e = Make(c); int calls = 0; e.SetHandler(RuntimeTickSubsystem.WorldDaily, delegate(long t) { calls++; });
                    int total = 0; for (int i = 0; i < 25; i++) { int steps = e.Tick(20); PureAssert.IsTrue(steps <= c); total += steps; }
                    PureAssert.AreEqual(10, total); PureAssert.AreEqual(10, calls); PureAssert.AreEqual(20L, e.GetCursor(RuntimeTickSubsystem.WorldDaily));
                });
            }
            runner.Add("50B earliest deadline and ties", delegate {
                RuntimeTickSchedulerEngine e = new RuntimeTickSchedulerEngine(0, 20, 2, 3, 4, 5, 6); List<string> calls = new List<string>();
                for (int i = 0; i < 5; i++) { int n = i; e.SetHandler((RuntimeTickSubsystem)n, delegate(long due) { calls.Add(n + ":" + due); }); }
                PureAssert.AreEqual(8, e.Tick(6)); PureAssert.AreEqual("0:2,1:3,0:4,2:4,3:5,0:6,1:6,4:6", String.Join(",", calls.ToArray()));
            });
            runner.Add("50B monotonic and equal ticks", delegate { RuntimeTickSchedulerEngine e = Make(2); PureAssert.AreEqual(0, e.Tick(10)); PureAssert.AreEqual(0, e.Tick(10)); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { e.Tick(9); }); PureAssert.AreEqual(10L, e.LastObservedTick); });
            runner.Add("50B reentrancy and mutation blocked", delegate {
                RuntimeTickSchedulerEngine e = Make(2); int count = 0; e.SetHandler(RuntimeTickSubsystem.WorldDaily, delegate(long t) {
                    count++; PureAssert.IsTrue(e.IsTickInProgress); PureAssert.AreEqual(0, e.Tick(100));
                    PureAssert.Throws<InvalidOperationException>(delegate { e.BeginSaving(); }); PureAssert.Throws<InvalidOperationException>(delegate { e.SetHandler(RuntimeTickSubsystem.AiUpdate, null); });
                    PureAssert.Throws<InvalidOperationException>(delegate { e.Resume(RuntimeTickSubsystem.AiUpdate); }); PureAssert.Throws<InvalidOperationException>(delegate { RuntimeTickSchedulerXmlCodec.Serialize(e); });
                }); PureAssert.AreEqual(1, e.Tick(2)); PureAssert.AreEqual(1, count); PureAssert.IsNull(e.GetFault(RuntimeTickSubsystem.WorldDaily)); PureAssert.AreEqual(2L, e.LastObservedTick); PureAssert.IsFalse(e.IsTickInProgress);
            });
            runner.Add("50B save guard", delegate {
                RuntimeTickSchedulerEngine e = Make(3); e.BeginSaving(); PureAssert.IsTrue(e.IsSavingInProgress); PureAssert.AreEqual(0, e.Tick(100)); PureAssert.AreEqual(0L, e.LastObservedTick);
                PureAssert.Throws<InvalidOperationException>(delegate { e.BeginSaving(); }); PureAssert.Throws<InvalidOperationException>(delegate { e.SetHandler(RuntimeTickSubsystem.WorldDaily, null); }); PureAssert.Throws<InvalidOperationException>(delegate { e.Resume(RuntimeTickSubsystem.WorldDaily); });
                EqualState(e, RuntimeTickSchedulerXmlCodec.Deserialize(RuntimeTickSchedulerXmlCodec.Serialize(e))); e.EndSaving(); PureAssert.IsFalse(e.IsSavingInProgress); PureAssert.Throws<InvalidOperationException>(delegate { e.EndSaving(); });
            });
            for (int index = 0; index < 5; index++)
            {
                int n = index;
                runner.Add("50B fault isolation and recovery " + n, delegate {
                    RuntimeTickSchedulerEngine e = new RuntimeTickSchedulerEngine(0, 20, 1, 1, 1, 1, 1); int[] calls = new int[5]; bool fail = true;
                    for (int i = 0; i < 5; i++) { int k = i; e.SetHandler((RuntimeTickSubsystem)k, delegate(long t) { calls[k]++; if (k == n && fail) throw new InvalidOperationException("failure"); }); }
                    PureAssert.AreEqual(9, e.Tick(2)); PureAssert.AreEqual(0L, e.GetCursor((RuntimeTickSubsystem)n)); PureAssert.IsTrue(e.GetFault((RuntimeTickSubsystem)n).Contains("failure"));
                    for (int i = 0; i < 5; i++) if (i != n) { PureAssert.AreEqual(2, calls[i]); PureAssert.AreEqual(2L, e.GetCursor((RuntimeTickSubsystem)i)); }
                    fail = false; e.Resume((RuntimeTickSubsystem)n); PureAssert.IsNull(e.GetFault((RuntimeTickSubsystem)n)); PureAssert.AreEqual(2, e.Tick(2)); PureAssert.AreEqual(2L, e.GetCursor((RuntimeTickSubsystem)n));
                });
            }
            for (int cap = 1; cap <= 8; cap++)
            {
                int c = cap;
                runner.Add("50B reload continuation " + c, delegate {
                    RuntimeTickSchedulerEngine a = Make(c); List<string> left = new List<string>(); List<string> right = new List<string>();
                    for (int i = 0; i < 5; i++) { int n = i; a.SetHandler((RuntimeTickSubsystem)n, delegate(long t) { left.Add(n + ":" + t); }); }
                    a.Tick(15); RuntimeTickSchedulerEngine b = RuntimeTickSchedulerXmlCodec.Deserialize(RuntimeTickSchedulerXmlCodec.Serialize(a)); EqualState(a, b); left.Clear();
                    for (int i = 0; i < 5; i++) { int n = i; b.SetHandler((RuntimeTickSubsystem)n, delegate(long t) { right.Add(n + ":" + t); }); }
                    for (int t = 15; t <= 25; t++) { PureAssert.AreEqual(a.Tick(t), b.Tick(t)); EqualState(a, b); }
                    PureAssert.AreEqual(String.Join(",", left.ToArray()), String.Join(",", right.ToArray()));
                });
            }
            for (int tick = 0; tick < 24; tick++)
            {
                int t = tick;
                runner.Add("50B XML roundtrip " + t, delegate {
                    RuntimeTickSchedulerEngine e = Make(1 + t % 7); e.SetHandler(RuntimeTickSubsystem.WorldDaily, delegate(long due) { }); e.Tick(t);
                    string xml = RuntimeTickSchedulerXmlCodec.Serialize(e); RuntimeTickSchedulerEngine copy = RuntimeTickSchedulerXmlCodec.Deserialize(xml); EqualState(e, copy); PureAssert.AreEqual(xml, RuntimeTickSchedulerXmlCodec.Serialize(copy));
                });
            }
            runner.Add("50B XML fault survives reload", delegate {
                RuntimeTickSchedulerEngine e = Make(4); e.SetHandler(RuntimeTickSubsystem.WorldDaily, delegate(long t) { throw new Exception("<& unicode \u65e5"); }); e.Tick(2);
                RuntimeTickSchedulerEngine b = RuntimeTickSchedulerXmlCodec.Deserialize(RuntimeTickSchedulerXmlCodec.Serialize(e)); EqualState(e, b); int calls = 0; b.SetHandler(RuntimeTickSubsystem.WorldDaily, delegate(long t) { calls++; });
                PureAssert.AreEqual(0, b.Tick(2)); b.Resume(RuntimeTickSubsystem.WorldDaily); PureAssert.AreEqual(1, b.Tick(2)); PureAssert.AreEqual(1, calls);
            });
            string original = RuntimeTickSchedulerXmlCodec.Serialize(Make(3)); string[] fields = Payload(original).Split('|');
            string[,] bad = { {"0", "-1"}, {"0", "+1"}, {"0", "01"}, {"0", " 1"}, {"0", "x"}, {"0", "9223372036854775808"}, {"1", "0"}, {"1", "2147483648"}, {"1", "03"}, {"2", "0"}, {"2", "-1"}, {"2", "02"}, {"3", "1"}, {"3", "-1"}, {"3", "00"}, {"4", ""}, {"4", "!!!"}, {"4", "/w=="}, {"4", "YQ"}, {"4", "YQ== "}, {"5", "0"}, {"6", "1"}, {"8", "0"}, {"9", "1"}, {"11", "0"}, {"12", "1"}, {"14", "0"}, {"15", "1"} };
            for (int i = 0; i < bad.GetLength(0); i++)
            {
                int n = i; runner.Add("50B signed XML invalid field " + n, delegate {
                    string[] copy = (string[])fields.Clone(); copy[Int32.Parse(bad[n, 0])] = bad[n, 1]; string xml = Signed(String.Join("|", copy));
                    if (n == 9 || n == 20 || n == 22 || n == 24 || n == 26)
                        PureAssert.Throws<ArgumentOutOfRangeException>(delegate { RuntimeTickSchedulerXmlCodec.Deserialize(xml); });
                    else if (n == 17)
                        PureAssert.Throws<DecoderFallbackException>(delegate { RuntimeTickSchedulerXmlCodec.Deserialize(xml); });
                    else PureAssert.Throws<FormatException>(delegate { RuntimeTickSchedulerXmlCodec.Deserialize(xml); });
                });
            }
            string[] invalid = { original.Replace("Version=\"1\"", "Version=\"2\""), original.Replace("Version=\"1\"", "Version=\"1\" extra=\"x\""), original.Replace("RuntimeTickScheduler", "Wrong"), original.Replace("StateDigest=\"", "StateDigest=\"0"), original.Replace(">0|", ">1|"), Signed(Payload(original) + "|1"), Signed(""), original.Replace("</RuntimeTickScheduler>", "<x/></RuntimeTickScheduler>"), original.Replace("</RuntimeTickScheduler>", "<!--x--></RuntimeTickScheduler>"), "<?xml version=\"1.0\"?>" + original, "<!DOCTYPE RuntimeTickScheduler [<!ENTITY x 'x'>]>" + original, "<RuntimeTickScheduler>", original.Replace("<RuntimeTickScheduler ", "<RuntimeTickScheduler xmlns=\"urn:other\" ") };
            for (int i = 0; i < invalid.Length; i++) { int n = i; runner.Add("50B XML structural rejection " + n, delegate { if (n == 10 || n == 11) PureAssert.Throws<XmlException>(delegate { RuntimeTickSchedulerXmlCodec.Deserialize(invalid[n]); }); else PureAssert.Throws<FormatException>(delegate { RuntimeTickSchedulerXmlCodec.Deserialize(invalid[n]); }); }); }
            runner.Add("50B input validation", delegate {
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new RuntimeTickSchedulerEngine(-1, 1, 1, 1, 1, 1, 1); }); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Make(0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new RuntimeTickSchedulerEngine(0, 1, 1, 1, 0, 1, 1); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Make(1).GetCursor((RuntimeTickSubsystem)5); }); PureAssert.Throws<ArgumentNullException>(delegate { RuntimeTickSchedulerXmlCodec.Deserialize(null); }); PureAssert.Throws<ArgumentNullException>(delegate { RuntimeTickSchedulerXmlCodec.Serialize(null); });
            });
            runner.Add("50B overflow deadline", delegate { RuntimeTickSchedulerEngine e = new RuntimeTickSchedulerEngine(Int64.MaxValue - 1, 2, 2, 1, 1, 1, 1); int calls = 0; e.SetHandler(RuntimeTickSubsystem.WorldDaily, delegate(long t) { calls++; }); PureAssert.AreEqual(0, e.Tick(Int64.MaxValue)); PureAssert.AreEqual(0, calls); });
        }
    }
}
