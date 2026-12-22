using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class NativeLogAndSaveDiffTests
    {
        private const string Root = "/*[local-name()='r' and namespace-uri()=''][1]";

        private static void OneDiff(string before, string after, string path, SaveXmlDifferenceKind kind, string oldValue, string newValue)
        {
            SaveXmlDiffReport report = SaveXmlDiffAnalyzer.Compare(before, after);
            PureAssert.IsFalse(report.Equivalent);
            PureAssert.AreEqual(1, report.Differences.Count);
            SaveXmlDifference d = report.Differences[0];
            PureAssert.AreEqual(path, d.XPath);
            PureAssert.AreEqual(kind, d.Kind);
            PureAssert.AreEqual(oldValue, d.Before);
            PureAssert.AreEqual(newValue, d.After);
        }

        // Test-owned, length-prefixed encoding: the model has no report digest API.
        private static void Field(BinaryWriter writer, string value)
        {
            writer.Write(value != null);
            if (value != null) writer.Write(value);
        }
        private static string Digest(SaveXmlDiffReport report)
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                writer.Write(report.Differences.Count);
                foreach (SaveXmlDifference d in report.Differences)
                {
                    Field(writer, d.XPath); writer.Write((int)d.Kind);
                    Field(writer, d.Before); Field(writer, d.After);
                }
                writer.Flush();
                using (SHA256 hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }

        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action action) { runner.Add("native-log-save-diff/" + name, action); };
            string[] lines = {
                "Config error in Def", "configuration error in Def", "Unknown ERROR", "failed to load", "could not resolve widget",
                "XML inheritance error", "could not find parent node", "parentName failed", "xml parent node not found",
                "could not resolve cross-reference to thing", "could not resolve cross reference to thing", "could not resolve reference to thing", "cross-reference failed",
                "texture not found", "graphic missing", "texture failed", "graphic could not load", "texture unable to load",
                "NullReferenceException", "System.NULLREFERENCEEXCEPTION: trace",
                "Scribe error", "scribe exception", "Scribe failed", "Scribe could not load",
                "shutdown allocation warning", "shutting down allocator", "at exit allocation", "on exit allocator", "quitting allocation",
                "ready", "", "allocation warning", "shutdown complete"
            };
            NativeLogBucket[] buckets = {
                NativeLogBucket.ConfigError, NativeLogBucket.ConfigError, NativeLogBucket.ConfigError, NativeLogBucket.ConfigError, NativeLogBucket.ConfigError,
                NativeLogBucket.XmlInheritanceError, NativeLogBucket.XmlInheritanceError, NativeLogBucket.XmlInheritanceError, NativeLogBucket.XmlInheritanceError,
                NativeLogBucket.CrossReferenceError, NativeLogBucket.CrossReferenceError, NativeLogBucket.CrossReferenceError, NativeLogBucket.CrossReferenceError,
                NativeLogBucket.TextureMissingError, NativeLogBucket.TextureMissingError, NativeLogBucket.TextureMissingError, NativeLogBucket.TextureMissingError, NativeLogBucket.TextureMissingError,
                NativeLogBucket.NullReferenceException, NativeLogBucket.NullReferenceException,
                NativeLogBucket.ScribeError, NativeLogBucket.ScribeError, NativeLogBucket.ScribeError, NativeLogBucket.ScribeError,
                NativeLogBucket.ShutdownAllocationWarning, NativeLogBucket.ShutdownAllocationWarning, NativeLogBucket.ShutdownAllocationWarning, NativeLogBucket.ShutdownAllocationWarning, NativeLogBucket.ShutdownAllocationWarning,
                NativeLogBucket.BenignInfo, NativeLogBucket.BenignInfo, NativeLogBucket.BenignInfo, NativeLogBucket.BenignInfo
            };
            for (int i = 0; i < lines.Length; i++)
            {
                int index = i;
                add("classification-" + i, delegate {
                    PureAssert.AreEqual(buckets[index], NativeLogClassifier.ClassifyLine(lines[index]));
                    PureAssert.AreEqual(buckets[index], NativeLogClassifier.ClassifyLine(lines[index].ToUpperInvariant()));
                    if (lines[index].Length != 0)
                    {
                        bool red = buckets[index] != NativeLogBucket.BenignInfo && buckets[index] != NativeLogBucket.ShutdownAllocationWarning;
                        NativeLogReport report = NativeLogClassifier.Classify(lines[index]);
                        PureAssert.AreEqual(red, report.Entries[0].IsRedError);
                        PureAssert.AreEqual(red ? 1 : 0, report.RedErrorCount);
                        PureAssert.AreEqual(!red, report.ZeroRedErrors);
                    }
                });
            }
            string[] priority = { "Scribe error NullReferenceException", "graphic missing Scribe failed", "texture missing cross-reference error", "cross-reference error XML inheritance error", "XML inheritance error config error", "shutdown allocation error" };
            NativeLogBucket[] priorityBuckets = { NativeLogBucket.NullReferenceException, NativeLogBucket.ScribeError, NativeLogBucket.TextureMissingError, NativeLogBucket.CrossReferenceError, NativeLogBucket.XmlInheritanceError, NativeLogBucket.ConfigError };
            for (int i = 0; i < priority.Length; i++)
            {
                int index = i;
                add("priority-" + i, delegate { PureAssert.AreEqual(priorityBuckets[index], NativeLogClassifier.ClassifyLine(priority[index])); });
            }
            add("null-log", delegate { PureAssert.Throws<ArgumentNullException>(delegate { NativeLogClassifier.Classify(null); }); });
            add("null-line", delegate { PureAssert.Throws<ArgumentNullException>(delegate { NativeLogClassifier.ClassifyLine(null); }); });
            add("empty-log-observation", delegate { NativeLogReport r = NativeLogClassifier.Classify(""); PureAssert.AreEqual(0, r.Entries.Count); PureAssert.IsTrue(r.ZeroRedErrors); });
            add("line-numbers-and-gate", delegate {
                NativeLogReport r = NativeLogClassifier.Classify("ready\r\nshutdown allocation\nScribe failed\rconfig error\n");
                PureAssert.AreEqual(4, r.Entries.Count); PureAssert.AreEqual(2, r.RedErrorCount); PureAssert.IsFalse(r.ZeroRedErrors);
                for (int i = 0; i < 4; i++) { PureAssert.AreEqual(i + 1, r.Entries[i].LineNumber); PureAssert.AreEqual(i >= 2, r.Entries[i].IsRedError); }
            });
            add("clean-gate", delegate { NativeLogReport r = NativeLogClassifier.Classify("ready\nshutdown allocation"); PureAssert.AreEqual(0, r.RedErrorCount); PureAssert.IsTrue(r.ZeroRedErrors); });
            for (int i = 0; i < lines.Length; i++)
            {
                int index = i;
                add("redaction-" + i, delegate {
                    string secret = "C:\\Users\\Private Person\\secret.rws /home/another/token@example.test";
                    NativeLogEntry e = NativeLogClassifier.Classify(lines[index] + " " + secret).Entries[0];
                    PureAssert.AreEqual(e.Bucket.ToString() + ": [original line redacted]", e.SafeMessage);
                    PureAssert.IsFalse(e.SafeMessage.Contains("Private")); PureAssert.IsFalse(e.SafeMessage.Contains("secret")); PureAssert.IsFalse(e.SafeMessage.Contains("token"));
                });
            }
            for (int i = 0; i < 16; i++)
            {
                int n = i;
                string attr = "a" + i;
                string attributePath = Root + "/@*[local-name()='" + attr + "' and namespace-uri()='']";
                add("attribute-added-" + i, delegate { OneDiff("<r/>", "<r " + attr + "='v" + n + "'/>", attributePath, SaveXmlDifferenceKind.Added, null, "v" + n); });
                add("attribute-removed-" + i, delegate { OneDiff("<r " + attr + "='v" + n + "'/>", "<r/>", attributePath, SaveXmlDifferenceKind.Removed, "v" + n, null); });
                add("attribute-changed-" + i, delegate { OneDiff("<r " + attr + "='old" + n + "'/>", "<r " + attr + "='new" + n + "'/>", attributePath, SaveXmlDifferenceKind.Changed, "old" + n, "new" + n); });
                string node = "n" + i;
                string nodePath = Root + "/*[local-name()='" + node + "' and namespace-uri()=''][1]";
                add("node-added-" + i, delegate { OneDiff("<r/>", "<r><" + node + "/></r>", nodePath, SaveXmlDifferenceKind.Added, null, ""); });
                add("node-removed-" + i, delegate { OneDiff("<r><" + node + "/></r>", "<r/>", nodePath, SaveXmlDifferenceKind.Removed, "", null); });
                add("text-changed-" + i, delegate { OneDiff("<r><" + node + ">old" + n + "</" + node + "></r>", "<r><" + node + ">new" + n + "</" + node + "></r>", nodePath + "/text()[1]", SaveXmlDifferenceKind.Changed, "old" + n, "new" + n); });
                add("identical-replay-" + i, delegate { string xml = "<r id='" + n + "'><" + node + ">value" + n + "</" + node + "></r>"; SaveXmlDiffReport r = SaveXmlDiffAnalyzer.Compare(xml, xml); PureAssert.IsTrue(r.Equivalent); PureAssert.AreEqual(0, r.Differences.Count); });
            }
            add("namespace-prefix-and-attribute-order", delegate { PureAssert.IsTrue(SaveXmlDiffAnalyzer.Compare("<r xmlns:a='urn:x' a:v='1' z='2'><a:x/></r>", "<r z='2' xmlns:b='urn:x' b:v='1'><b:x/></r>").Equivalent); });
            add("adjacent-text-and-cdata", delegate { PureAssert.IsTrue(SaveXmlDiffAnalyzer.Compare("<r>a<![CDATA[b]]>c</r>", "<r>abc</r>").Equivalent); });
            add("comment-change", delegate { OneDiff("<r><!--a--></r>", "<r><!--b--></r>", Root + "/comment()[1]", SaveXmlDifferenceKind.Changed, "a", "b"); });
            add("processing-instruction-change", delegate { OneDiff("<r><?p a?></r>", "<r><?p b?></r>", Root + "/processing-instruction('p')[1]", SaveXmlDifferenceKind.Changed, "a", "b"); });
            add("child-order", delegate {
                string a = Root + "/*[local-name()='a' and namespace-uri()=''][1]";
                string b = Root + "/*[local-name()='b' and namespace-uri()=''][1]";
                OneDiff("<r><a/><b/></r>", "<r><b/><a/></r>", Root, SaveXmlDifferenceKind.ChildOrderChanged, a + "\n" + b, b + "\n" + a);
            });
            add("repeated-sibling-xpath", delegate {
                string before = "<r><x>1</x><x>2</x></r>";
                SaveXmlDiffReport r = SaveXmlDiffAnalyzer.Compare(before, "<r><x>1</x><x>3</x></r>");
                PureAssert.AreEqual(1, r.Differences.Count);
                XmlDocument doc = new XmlDocument(); doc.LoadXml(before);
                PureAssert.AreEqual("2", doc.SelectSingleNode(r.Differences[0].XPath).Value);
                PureAssert.AreEqual("3", r.Differences[0].After);
            });
            string[] unsafeXml = { "<!DOCTYPE r><r/>", "<!DOCTYPE r [<!ENTITY x 'secret'>]><r>&x;</r>", "<!DOCTYPE r [<!ENTITY x SYSTEM 'file:///C:/secret.txt'>]><r>&x;</r>", "<!DOCTYPE r SYSTEM 'http://127.0.0.1:1/evil.dtd'><r/>", "<r>", "<r>&undefined;</r>" };
            for (int i = 0; i < unsafeXml.Length; i++)
            {
                string xml = unsafeXml[i];
                add("reject-before-" + i, delegate { PureAssert.Throws<XmlException>(delegate { SaveXmlDiffAnalyzer.Compare(xml, "<r/>"); }); });
                add("reject-after-" + i, delegate { PureAssert.Throws<XmlException>(delegate { SaveXmlDiffAnalyzer.Compare("<r/>", xml); }); });
            }
            add("null-before", delegate { PureAssert.Throws<ArgumentNullException>(delegate { SaveXmlDiffAnalyzer.Compare(null, "<r/>"); }); });
            add("null-after", delegate { PureAssert.Throws<ArgumentNullException>(delegate { SaveXmlDiffAnalyzer.Compare("<r/>", null); }); });
            add("report-digest-deterministic", delegate {
                string before = "<r a='1'><x>old</x><gone/></r>";
                string after = "<r a='2'><x>new</x><added/></r>";
                string digest = Digest(SaveXmlDiffAnalyzer.Compare(before, after));
                PureAssert.AreEqual(64, digest.Length);
                for (int i = 0; i < 8; i++) PureAssert.AreEqual(digest, Digest(SaveXmlDiffAnalyzer.Compare(before, after)));
                PureAssert.AreNotEqual(digest, Digest(SaveXmlDiffAnalyzer.Compare(after, before)));
                PureAssert.AreNotEqual(digest, Digest(SaveXmlDiffAnalyzer.Compare(before, before)));
            });
        }
    }
}
