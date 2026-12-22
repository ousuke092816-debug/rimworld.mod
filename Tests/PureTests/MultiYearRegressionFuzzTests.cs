using System;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class MultiYearRegressionFuzzTests
    {
        private static readonly int[] Seeds = { Int32.MinValue, -100, -1, 0, 1, 2, 17, 42, 999, Int32.MaxValue };
        private static readonly int[] Routes = { 0, 7 };
        private static readonly RegressionDlc[] Masks = { RegressionDlc.None, RegressionDlc.Royalty | RegressionDlc.Biotech, RegressionDlc.Royalty | RegressionDlc.Ideology | RegressionDlc.Biotech | RegressionDlc.Odyssey };
        private static RegressionFuzzReport matrix;
        private static long ticks;

        private static RegressionFuzzReport Matrix()
        {
            if (matrix == null) matrix = MultiYearRegressionFuzzModel.Run(Seeds, Routes, Masks, 2);
            return matrix;
        }

        private static void Add(TestSuiteRunner runner, string name, Action action)
        {
            runner.Add("64B " + name, delegate {
                long start = Stopwatch.GetTimestamp();
                try { action(); }
                finally { ticks += Stopwatch.GetTimestamp() - start; }
            });
        }

        private static RegressionFuzzReport One(RegressionFuzzCase item)
        {
            RegressionFuzzReport report = new RegressionFuzzReport();
            report.CasesInternal.Add(item);
            return report;
        }

        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
        }

        private static string Rehash(string xml)
        {
            int start = xml.IndexOf('>') + 1;
            int end = xml.LastIndexOf("</RegressionFuzzReport>", StringComparison.Ordinal);
            string body = xml.Substring(start, end - start);
            return "<RegressionFuzzReport digest=\"" + Hash(body) + "\">" + body + "</RegressionFuzzReport>";
        }

        private static string ReplaceRequired(string xml, string before, string after)
        {
            PureAssert.IsTrue(xml.Contains(before));
            return xml.Replace(before, after);
        }

        private static void Reject(string xml)
        {
            try { RegressionFuzzReportXmlCodec.Deserialize(xml); }
            catch (FormatException) { return; }
            catch (XmlException) { return; }
            throw new Exception("Expected a strict XML rejection");
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int index = 0; index < Seeds.Length * Routes.Length * Masks.Length; index++)
            {
                int i = index;
                Add(runner, "matrix " + i, delegate {
                    RegressionFuzzReport report = Matrix();
                    PureAssert.AreEqual(60, report.Cases.Count);
                    RegressionFuzzCase c = report.Cases[i];
                    PureAssert.AreEqual(Seeds[i / 6], c.Seed);
                    PureAssert.AreEqual(Routes[(i / 3) % 2], c.Route);
                    PureAssert.AreEqual(Masks[i % 3], c.Dlcs);
                    PureAssert.AreEqual(2, c.Years);
                    PureAssert.AreEqual(0, c.Violations);
                    PureAssert.IsTrue(c.ContinuationMatches);
                    PureAssert.AreEqual(64, c.FinalDigest.Length);
                    PureAssert.IsTrue(report.Passed);
                });
                Add(runner, "round trip " + i, delegate {
                    RegressionFuzzReport original = One(Matrix().Cases[i]);
                    string xml = RegressionFuzzReportXmlCodec.Serialize(original);
                    RegressionFuzzReport restored = RegressionFuzzReportXmlCodec.Deserialize(xml);
                    PureAssert.AreEqual(xml, RegressionFuzzReportXmlCodec.Serialize(restored));
                    PureAssert.AreEqual(original.StateDigest, restored.StateDigest);
                    PureAssert.AreEqual(original.Cases[0].FinalDigest, restored.Cases[0].FinalDigest);
                    PureAssert.IsTrue(restored.Passed);
                });
            }

            Add(runner, "invariant check counts injected breaches", delegate {
                Type type = typeof(MultiYearRegressionFuzzModel).GetNestedType("State", BindingFlags.NonPublic);
                object state = Activator.CreateInstance(type, true);
                MethodInfo check = typeof(MultiYearRegressionFuzzModel).GetMethod("Check", BindingFlags.Static | BindingFlags.NonPublic);
                FieldInfo errors = type.GetField("Errors", BindingFlags.Instance | BindingFlags.NonPublic);
                check.Invoke(null, new object[] { state, true });
                PureAssert.AreEqual(0, (int)errors.GetValue(state));
                check.Invoke(null, new object[] { state, false });
                check.Invoke(null, new object[] { state, false });
                PureAssert.AreEqual(2, (int)errors.GetValue(state));
            });
            Add(runner, "breach marks report failed after round trip", delegate {
                RegressionFuzzReport report = One(new RegressionFuzzCase { Seed = 1, Route = 0, Dlcs = RegressionDlc.None, Years = 2, Violations = 1, ContinuationMatches = true, FinalDigest = new string('a', 64) });
                PureAssert.IsFalse(report.Passed);
                PureAssert.IsFalse(RegressionFuzzReportXmlCodec.Deserialize(RegressionFuzzReportXmlCodec.Serialize(report)).Passed);
            });
            Add(runner, "reload mismatch marks report failed", delegate {
                RegressionFuzzReport report = One(new RegressionFuzzCase { Seed = 1, Route = 0, Dlcs = RegressionDlc.None, Years = 2, Violations = 0, ContinuationMatches = false, FinalDigest = new string('b', 64) });
                PureAssert.IsFalse(report.Passed);
                PureAssert.IsFalse(RegressionFuzzReportXmlCodec.Deserialize(RegressionFuzzReportXmlCodec.Serialize(report)).Passed);
            });
            Add(runner, "empty report fails", delegate { PureAssert.IsFalse(new RegressionFuzzReport().Passed); });
            Add(runner, "ten year continuation and invariants", delegate {
                RegressionFuzzReport report = MultiYearRegressionFuzzModel.Run(new int[] { -17 }, new int[] { 3 }, new RegressionDlc[] { RegressionDlc.Ideology | RegressionDlc.Odyssey }, 10);
                PureAssert.IsTrue(report.Passed);
                PureAssert.AreEqual(0, report.Cases[0].Violations);
                PureAssert.IsTrue(report.Cases[0].ContinuationMatches);
            });
            Add(runner, "independent rerun produces the same digest", delegate {
                RegressionFuzzReport report = MultiYearRegressionFuzzModel.Run(new int[] { Seeds[0] }, new int[] { Routes[0] }, new RegressionDlc[] { Masks[0] }, 2);
                PureAssert.AreEqual(Matrix().Cases[0].FinalDigest, report.Cases[0].FinalDigest);
                PureAssert.IsTrue(report.Passed);
            });

            string[,] changes = {
                { "version=\"1\"", "version=\"2\"" },
                { "version=\"1\"", "version=\"01\"" },
                { "<cases ", "<cases extra=\"x\" " },
                { "<case ", "<case extra=\"x\" " },
                { "seed=\"-2147483648\"", "seed=\"-02147483648\"" },
                { "seed=\"-2147483648\"", "seed=\"2147483648\"" },
                { "seed=\"-2147483648\"", "seed=\"abc\"" },
                { "route=\"0\"", "route=\"8\"" },
                { "route=\"0\"", "route=\"-1\"" },
                { "route=\"0\"", "route=\"00\"" },
                { "route=\"0\"", "route=\"+0\"" },
                { "dlcs=\"0\"", "dlcs=\"16\"" },
                { "dlcs=\"0\"", "dlcs=\"-1\"" },
                { "dlcs=\"0\"", "dlcs=\"00\"" },
                { "years=\"2\"", "years=\"1\"" },
                { "years=\"2\"", "years=\"11\"" },
                { "years=\"2\"", "years=\"02\"" },
                { "violations=\"0\"", "violations=\"-1\"" },
                { "violations=\"0\"", "violations=\"00\"" },
                { "continuation=\"true\"", "continuation=\"True\"" },
                { "continuation=\"true\"", "continuation=\"1\"" },
                { "continuation=\"true\"", "continuation=\"\"" },
                { "final=\"", "final=\"A" },
                { "final=\"", "final=\"z" },
                { "<case ", "<other " },
                { "<case ", "<case xmlns=\"urn:test\" " },
                { "<cases ", "<cases xmlns=\"urn:test\" " },
                { "</cases>", "<!--comment--></cases>" },
                { "</cases>", " </cases>" }
            };
            for (int index = 0; index < changes.GetLength(0); index++)
            {
                int i = index;
                Add(runner, "rehashed tamper " + i, delegate {
                    string xml = RegressionFuzzReportXmlCodec.Serialize(One(Matrix().Cases[0]));
                    Reject(Rehash(ReplaceRequired(xml, changes[i, 0], changes[i, 1])));
                });
            }
            Add(runner, "digest tamper", delegate {
                string xml = RegressionFuzzReportXmlCodec.Serialize(One(Matrix().Cases[0]));
                Reject(ReplaceRequired(xml, "route=\"0\"", "route=\"1\""));
            });
            Add(runner, "DTD rejected", delegate { Reject("<!DOCTYPE x [<!ENTITY x 'x'>]><RegressionFuzzReport>&x;</RegressionFuzzReport>"); });
            Add(runner, "leading whitespace rejected", delegate { Reject(" " + RegressionFuzzReportXmlCodec.Serialize(One(Matrix().Cases[0]))); });
            Add(runner, "empty cases rejected", delegate {
                string xml = RegressionFuzzReportXmlCodec.Serialize(new RegressionFuzzReport());
                Reject(xml);
            });
            Add(runner, "null inputs rejected", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { MultiYearRegressionFuzzModel.Run(null, Routes, Masks, 2); });
                PureAssert.Throws<ArgumentNullException>(delegate { RegressionFuzzReportXmlCodec.Deserialize(null); });
            });
            Add(runner, "invalid run inputs rejected", delegate {
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { MultiYearRegressionFuzzModel.Run(Seeds, new int[] { 8 }, Masks, 2); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { MultiYearRegressionFuzzModel.Run(Seeds, Routes, new RegressionDlc[] { (RegressionDlc)16 }, 2); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { MultiYearRegressionFuzzModel.Run(Seeds, Routes, Masks, 1); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { MultiYearRegressionFuzzModel.Run(Seeds, Routes, Masks, 11); });
            });
            runner.Add("64B measured test action time", delegate { Console.WriteLine("Batch 64B test actions: {0:F1} ms", ticks * 1000.0 / Stopwatch.Frequency); });
        }
    }
}
