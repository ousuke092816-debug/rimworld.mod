using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class PureAssert
    {
        public static void IsTrue(bool value) { if (!value) throw new Exception("Expected true"); }
        public static void IsFalse(bool value) { IsTrue(!value); }
        public static void AreEqual<T>(T expected, T actual) { if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception("Expected " + expected + "; actual " + actual); }
        public static void AreNotEqual<T>(T expected, T actual) { if (EqualityComparer<T>.Default.Equals(expected, actual)) throw new Exception("Unexpected equality: " + actual); }
        public static void IsNull(object value) { if (value != null) throw new Exception("Expected null"); }
        public static void IsNotNull(object value) { if (value == null) throw new Exception("Expected non-null"); }
        public static TException Throws<TException>(Action action, string expectedMessageContains = null) where TException : Exception
        {
            try { action(); }
            catch (TException ex) { if (expectedMessageContains != null && !ex.Message.Contains(expectedMessageContains)) throw new Exception("Unexpected exception message: " + ex.Message, ex); return ex; }
            throw new Exception("Expected exception " + typeof(TException).Name);
        }
    }
    public sealed class TestSuiteRunner
    {
        private readonly List<KeyValuePair<string, Action>> tests = new List<KeyValuePair<string, Action>>();
        public void Add(string name, Action test) { if (name == null || test == null) throw new ArgumentNullException(); tests.Add(new KeyValuePair<string, Action>(name, test)); }
        public int RunAll()
        {
            var timer = Stopwatch.StartNew(); var failures = new List<string>();
            foreach (var test in tests)
            {
                try { test.Value(); Console.WriteLine("PASS " + test.Key); }
                catch (Exception ex) { failures.Add(test.Key + ": " + ex); Console.WriteLine("FAIL " + test.Key + ": " + ex.Message); }
            }
            timer.Stop(); Console.WriteLine("Tests: {0}, passed: {1}, failed: {2}, elapsed: {3} ms", tests.Count, tests.Count - failures.Count, failures.Count, timer.ElapsedMilliseconds);
            foreach (string failure in failures) Console.WriteLine(failure);
            return failures.Count == 0 ? 0 : 1;
        }
    }
    public static partial class Program
    {
        public static int Main(string[] args)
        {
            string filter = (args != null && args.Length > 0 && !string.IsNullOrEmpty(args[0])) ? args[0] : null;
            var runner = new TestSuiteRunner();
            Type[] types = typeof(Program).Assembly.GetTypes();
            Array.Sort(types, delegate(Type a, Type b) { int order = StringComparer.Ordinal.Compare(a.Name, b.Name); return order != 0 ? order : StringComparer.Ordinal.Compare(a.FullName, b.FullName); });
            foreach (Type type in types)
            {
                if (filter != null && type.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                MethodInfo method = type.GetMethod("Register", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly, null, new Type[] { typeof(TestSuiteRunner) }, null);
                if (method != null && method.ReturnType == typeof(void) && !method.ContainsGenericParameters) method.Invoke(null, new object[] { runner });
            }
            return runner.RunAll();
        }
    }
    public static class CodecSmokeChecks
    {
        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("empty round trip", Empty);
            runner.Add("prepared round trip", Prepared);
            runner.Add("reject malformed structure", Structure);
            runner.Add("reject DTD", Dtd);
            runner.Add("reject faulted journal", Faulted);
        }
        private static void Empty()
        {
            string xml = RationSupplyDeliveryXmlCodec.Serialize(new RationSupplyDeliveryJournal("scope"));
            PureAssert.IsTrue(xml.Contains("encoding=\"utf-8\""));
            PureAssert.AreEqual(0, RationSupplyDeliveryXmlCodec.Deserialize(xml, "scope").RecordCount);
        }
        private static void Prepared()
        {
            var journal = new RationSupplyDeliveryJournal("scope"); var ledger = new FakeSupplyDeliveryLedgerPort("scope"); var manifest = SupplyDeliveryTestFactory.Manifest();
            ledger.RegisterArmedTransfer(manifest); journal.Prepare(ledger, new FakeSupplyDeliveryClock(), "actor", "cause", "transfer");
            string xml = RationSupplyDeliveryXmlCodec.Serialize(journal);
            PureAssert.IsFalse(xml.Contains("<StuffDef>"));
            var decoded = RationSupplyDeliveryXmlCodec.Deserialize(xml, "scope"); decoded.Validate(ledger);
            PureAssert.AreEqual(xml, RationSupplyDeliveryXmlCodec.Serialize(decoded));
        }
        private static void Structure()
        {
            string xml = RationSupplyDeliveryXmlCodec.Serialize(new RationSupplyDeliveryJournal("scope"));
            PureAssert.Throws<FormatException>(delegate { RationSupplyDeliveryXmlCodec.Deserialize(xml.Replace("<records", "<records bad=\"x\"")); });
            PureAssert.Throws<FormatException>(delegate { RationSupplyDeliveryXmlCodec.Deserialize(xml.Replace("<recordCount>0", "<recordCount>1")); });
            PureAssert.Throws<FormatException>(delegate { RationSupplyDeliveryXmlCodec.Deserialize(xml, "other"); });
            PureAssert.Throws<FormatException>(delegate { RationSupplyDeliveryXmlCodec.Deserialize(xml.Replace("<format>1</format>", "<format>1</format><format>1</format>")); });
        }
        private static void Dtd()
        { PureAssert.Throws<System.Xml.XmlException>(delegate { RationSupplyDeliveryXmlCodec.Deserialize("<!DOCTYPE RationSupplyDeliveries [<!ENTITY x SYSTEM 'file:///secret'>]><RationSupplyDeliveries>&x;</RationSupplyDeliveries>"); }); }
        private static void Faulted()
        {
            var journal = new RationSupplyDeliveryJournal("scope"); var ledger = new FakeSupplyDeliveryLedgerPort("scope"); ledger.RegisterArmedTransfer(SupplyDeliveryTestFactory.Manifest());
            ledger.FailOnCommitProof = delegate(string cause) { return true; };
            PureAssert.Throws<InvalidOperationException>(delegate { journal.Prepare(ledger, new FakeSupplyDeliveryClock(), "actor", "cause", "transfer"); });
            PureAssert.Throws<InvalidOperationException>(delegate { RationSupplyDeliveryXmlCodec.Serialize(journal); });
            PureAssert.Throws<InvalidOperationException>(delegate { RationSupplyDeliveryXmlCodec.Serialize(null); });
        }
    }
}
