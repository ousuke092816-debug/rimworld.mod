using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum NativeLogBucket
    {
        ConfigError, XmlInheritanceError, CrossReferenceError, TextureMissingError,
        NullReferenceException, ScribeError, ShutdownAllocationWarning, BenignInfo
    }

    public sealed class NativeLogEntry
    {
        internal NativeLogEntry(int lineNumber, NativeLogBucket bucket, bool isRedError)
        {
            LineNumber = lineNumber;
            Bucket = bucket;
            IsRedError = isRedError;
            // A fixed message is deliberate: even a path's unquoted, space-containing
            // components or a username elsewhere in the line must not escape.
            SafeMessage = bucket.ToString() + ": [original line redacted]";
        }
        public int LineNumber { get; private set; }
        public NativeLogBucket Bucket { get; private set; }
        public bool IsRedError { get; private set; }
        public string SafeMessage { get; private set; }
    }

    public sealed class NativeLogReport
    {
        internal NativeLogReport(List<NativeLogEntry> entries, int errors)
        {
            Entries = new ReadOnlyCollection<NativeLogEntry>(entries);
            RedErrorCount = errors;
        }
        public ReadOnlyCollection<NativeLogEntry> Entries { get; private set; }
        public int RedErrorCount { get; private set; }
        public bool ZeroRedErrors { get { return RedErrorCount == 0; } }
    }

    public static class NativeLogClassifier
    {
        private static bool Has(string line, string part)
        {
            return line.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static NativeLogReport Classify(string log)
        {
            if (log == null) throw new ArgumentNullException("log");
            List<NativeLogEntry> entries = new List<NativeLogEntry>();
            int errors = 0;
            using (StringReader reader = new StringReader(log))
            {
                string line;
                int number = 0;
                while ((line = reader.ReadLine()) != null)
                {
                    number++;
                    NativeLogBucket bucket = ClassifyLine(line);
                    bool red = bucket != NativeLogBucket.BenignInfo && bucket != NativeLogBucket.ShutdownAllocationWarning;
                    if (red) errors++;
                    entries.Add(new NativeLogEntry(number, bucket, red));
                }
            }
            return new NativeLogReport(entries, errors);
        }

        public static NativeLogBucket ClassifyLine(string line)
        {
            if (line == null) throw new ArgumentNullException("line");
            if (Has(line, "NullReferenceException")) return NativeLogBucket.NullReferenceException;
            if (Has(line, "Scribe") && (Has(line, "error") || Has(line, "exception") || Has(line, "failed") || Has(line, "could not"))) return NativeLogBucket.ScribeError;
            if ((Has(line, "texture") || Has(line, "graphic")) && (Has(line, "not found") || Has(line, "missing") || Has(line, "failed") || Has(line, "could not") || Has(line, "unable to"))) return NativeLogBucket.TextureMissingError;
            if (Has(line, "could not resolve cross-reference") || Has(line, "could not resolve cross reference") || Has(line, "could not resolve reference") || Has(line, "cross-reference") && (Has(line, "error") || Has(line, "failed") || Has(line, "could not"))) return NativeLogBucket.CrossReferenceError;
            if ((Has(line, "inheritance") || Has(line, "parentname") || Has(line, "parent node")) && (Has(line, "xml") || Has(line, "parent")) && (Has(line, "error") || Has(line, "could not") || Has(line, "failed") || Has(line, "not found") || Has(line, "could not find"))) return NativeLogBucket.XmlInheritanceError;
            if (Has(line, "config error") || Has(line, "configuration error")) return NativeLogBucket.ConfigError;
            // Unrecognized explicit errors must fail the gate rather than pass as info.
            if (Has(line, "error") || Has(line, "exception") || Has(line, "failed to") || Has(line, "could not resolve")) return NativeLogBucket.ConfigError;
            if ((Has(line, "shutdown") || Has(line, "shutting down") || Has(line, "at exit") || Has(line, "on exit") || Has(line, "quitting")) && (Has(line, "allocation") || Has(line, "allocator"))) return NativeLogBucket.ShutdownAllocationWarning;
            return NativeLogBucket.BenignInfo;
        }
    }

    public enum SaveXmlDifferenceKind { Added, Removed, Changed, ChildOrderChanged }

    public sealed class SaveXmlDifference
    {
        internal SaveXmlDifference(string path, SaveXmlDifferenceKind kind, string before, string after)
        { XPath = path; Kind = kind; Before = before; After = after; }
        public string XPath { get; private set; }
        public SaveXmlDifferenceKind Kind { get; private set; }
        public string Before { get; private set; }
        public string After { get; private set; }
    }

    public sealed class SaveXmlDiffReport
    {
        internal SaveXmlDiffReport(List<SaveXmlDifference> differences)
        { Differences = new ReadOnlyCollection<SaveXmlDifference>(differences); }
        public ReadOnlyCollection<SaveXmlDifference> Differences { get; private set; }
        public bool Equivalent { get { return Differences.Count == 0; } }
    }

    public static class SaveXmlDiffAnalyzer
    {
        private sealed class Snapshot
        {
            public readonly SortedDictionary<string, string> Values = new SortedDictionary<string, string>(StringComparer.Ordinal);
            public readonly SortedDictionary<string, List<string>> Order = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        }

        public static SaveXmlDiffReport Compare(string beforeXml, string afterXml)
        {
            if (beforeXml == null) throw new ArgumentNullException("beforeXml");
            if (afterXml == null) throw new ArgumentNullException("afterXml");
            Snapshot before = Capture(Load(beforeXml));
            Snapshot after = Capture(Load(afterXml));
            List<SaveXmlDifference> changes = new List<SaveXmlDifference>();
            SortedSet<string> paths = new SortedSet<string>(before.Values.Keys, StringComparer.Ordinal);
            paths.UnionWith(after.Values.Keys);
            foreach (string path in paths)
            {
                string oldValue, newValue;
                bool hasOld = before.Values.TryGetValue(path, out oldValue);
                bool hasNew = after.Values.TryGetValue(path, out newValue);
                if (!hasOld) changes.Add(new SaveXmlDifference(path, SaveXmlDifferenceKind.Added, null, newValue));
                else if (!hasNew) changes.Add(new SaveXmlDifference(path, SaveXmlDifferenceKind.Removed, oldValue, null));
                else if (!String.Equals(oldValue, newValue, StringComparison.Ordinal)) changes.Add(new SaveXmlDifference(path, SaveXmlDifferenceKind.Changed, oldValue, newValue));
            }
            foreach (KeyValuePair<string, List<string>> pair in before.Order)
            {
                List<string> next;
                if (!after.Order.TryGetValue(pair.Key, out next)) continue;
                HashSet<string> oldSet = new HashSet<string>(pair.Value, StringComparer.Ordinal);
                HashSet<string> newSet = new HashSet<string>(next, StringComparer.Ordinal);
                List<string> oldCommon = pair.Value.FindAll(delegate(string p) { return newSet.Contains(p); });
                List<string> newCommon = next.FindAll(delegate(string p) { return oldSet.Contains(p); });
                string oldOrder = String.Join("\n", oldCommon.ToArray());
                string newOrder = String.Join("\n", newCommon.ToArray());
                if (!String.Equals(oldOrder, newOrder, StringComparison.Ordinal)) changes.Add(new SaveXmlDifference(pair.Key, SaveXmlDifferenceKind.ChildOrderChanged, oldOrder, newOrder));
            }
            return new SaveXmlDiffReport(changes);
        }

        private static XmlDocument Load(string xml)
        {
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument();
            doc.PreserveWhitespace = true;
            doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
        }

        private static Snapshot Capture(XmlDocument document)
        {
            Snapshot snapshot = new Snapshot();
            Walk(document, "", snapshot);
            return snapshot;
        }

        private static string Literal(string value)
        {
            if (value.IndexOf('\'') < 0) return "'" + value + "'";
            if (value.IndexOf('"') < 0) return "\"" + value + "\"";
            string[] parts = value.Split('\'');
            StringBuilder result = new StringBuilder("concat(");
            for (int i = 0; i < parts.Length; i++)
            {
                if (i != 0) result.Append(",\"'\",");
                result.Append("'").Append(parts[i]).Append("'");
            }
            return result.Append(")").ToString();
        }

        private static string NameTest(XmlNode node)
        {
            return "*[local-name()=" + Literal(node.LocalName) + " and namespace-uri()=" + Literal(node.NamespaceURI) + "]";
        }

        private static void Walk(XmlNode parent, string parentPath, Snapshot snapshot)
        {
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            List<string> order = new List<string>();
            string previousTextPath = null;
            foreach (XmlNode child in parent.ChildNodes)
            {
                string test;
                if (child.NodeType == XmlNodeType.Element) test = NameTest(child);
                else if (child.NodeType == XmlNodeType.Text || child.NodeType == XmlNodeType.CDATA || child.NodeType == XmlNodeType.Whitespace || child.NodeType == XmlNodeType.SignificantWhitespace) test = "text()";
                else if (child.NodeType == XmlNodeType.Comment) test = "comment()";
                else if (child.NodeType == XmlNodeType.ProcessingInstruction) test = "processing-instruction(" + Literal(child.Name) + ")";
                else continue;
                // XPath regards adjacent text, CDATA and whitespace nodes as one text node.
                if (test == "text()" && previousTextPath != null)
                {
                    snapshot.Values[previousTextPath] = snapshot.Values[previousTextPath] + child.Value;
                    continue;
                }
                int index;
                counts.TryGetValue(test, out index);
                counts[test] = ++index;
                string path = parentPath + "/" + test + "[" + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]";
                previousTextPath = test == "text()" ? path : null;
                order.Add(path);
                snapshot.Values.Add(path, child.NodeType == XmlNodeType.Element ? "" : child.Value);
                if (child.NodeType == XmlNodeType.Element)
                {
                    foreach (XmlAttribute attribute in child.Attributes)
                    {
                        if (attribute.NamespaceURI == "http://www.w3.org/2000/xmlns/") continue;
                        snapshot.Values.Add(path + "/@" + NameTest(attribute), attribute.Value);
                    }
                    Walk(child, path, snapshot);
                }
            }
            snapshot.Order.Add(parentPath.Length == 0 ? "/" : parentPath, order);
        }
    }
}
