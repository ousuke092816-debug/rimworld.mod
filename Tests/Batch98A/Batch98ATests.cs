using System;
using System.Diagnostics;
using System.Xml;
using Inheritance.Core;

internal static class Batch98ATests
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception(message);
    }
    private static void Bucket(string line, NativeLogBucket expected)
    { Check(NativeLogClassifier.ClassifyLine(line) == expected, "classification: " + line); }
    private static SaveXmlDifference Find(SaveXmlDiffReport report, string fragment, SaveXmlDifferenceKind kind)
    {
        foreach (SaveXmlDifference item in report.Differences)
            if (item.Kind == kind && item.XPath.Contains(fragment)) return item;
        throw new Exception("Missing " + kind + " " + fragment);
    }
    private static int Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        Bucket("Config error in thing", NativeLogBucket.ConfigError);
        Bucket("Could not find parent node named Example", NativeLogBucket.XmlInheritanceError);
        Bucket("XML inheritance error: parent missing", NativeLogBucket.XmlInheritanceError);
        Bucket("Could not resolve cross-reference to ThingDef", NativeLogBucket.CrossReferenceError);
        Bucket("Could not resolve reference to object with loadID", NativeLogBucket.CrossReferenceError);
        Bucket("Could not load UnityEngine.Texture2D at Things/X", NativeLogBucket.TextureMissingError);
        Bucket("System.NullReferenceException: boom", NativeLogBucket.NullReferenceException);
        Bucket("Scribe error loading", NativeLogBucket.ScribeError);
        Bucket("Shutdown: unfreed allocations", NativeLogBucket.ShutdownAllocationWarning);
        Bucket("Shutdown allocation error", NativeLogBucket.ConfigError);
        Bucket("Error: unknown failure", NativeLogBucket.ConfigError);
        Bucket("Loading completed", NativeLogBucket.BenignInfo);
        NativeLogReport report = NativeLogClassifier.Classify("C:\\Users\\Alice Smith\\secret.rws error\r\nScribe error /home/Bob/foo\nshutdown allocation warning\nready");
        Check(report.Entries.Count == 4 && report.RedErrorCount == 2 && !report.ZeroRedErrors, "gate and line splitting");
        Check(report.Entries[0].LineNumber == 1 && report.Entries[3].LineNumber == 4, "line numbers");
        foreach (NativeLogEntry e in report.Entries)
            Check(!e.SafeMessage.Contains("Alice") && !e.SafeMessage.Contains("Bob") && !e.SafeMessage.Contains("secret"), "redaction");
        Check(NativeLogClassifier.Classify("shutdown allocation warning\nready").ZeroRedErrors, "warning gate");
        Check(NativeLogClassifier.Classify("").ZeroRedErrors, "empty log gate is an observation only");

        Check(SaveXmlDiffAnalyzer.Compare("<r a='1'><x>abc</x></r>", "<r a=\"1\"><x>abc</x></r>").Equivalent, "equivalent XML values");
        SaveXmlDiffReport diff = SaveXmlDiffAnalyzer.Compare("<r a='1'><x>before</x><remove z='v'/></r>", "<r a='2' b='3'><x>after</x><add k='v'/></r>");
        Check(Find(diff, "@*[local-name()='a'", SaveXmlDifferenceKind.Changed).Before == "1", "attribute old value");
        Check(Find(diff, "@*[local-name()='a'", SaveXmlDifferenceKind.Changed).After == "2", "attribute new value");
        Find(diff, "@*[local-name()='b'", SaveXmlDifferenceKind.Added);
        Find(diff, "local-name()='remove'", SaveXmlDifferenceKind.Removed);
        Find(diff, "local-name()='add'", SaveXmlDifferenceKind.Added);
        Check(Find(diff, "text()[1]", SaveXmlDifferenceKind.Changed).After == "after", "text change");
        Find(diff, "@*[local-name()='z'", SaveXmlDifferenceKind.Removed);
        Find(diff, "@*[local-name()='k'", SaveXmlDifferenceKind.Added);
        Check(!diff.Equivalent, "differences gate");
        Check(!SaveXmlDiffAnalyzer.Compare("<r><a/><b/></r>", "<r><b/><a/></r>").Equivalent, "child order");
        Find(SaveXmlDiffAnalyzer.Compare("<r><a/><b/></r>", "<r><b/><a/></r>"), "local-name()='r'", SaveXmlDifferenceKind.ChildOrderChanged);
        SaveXmlDiffReport repeated = SaveXmlDiffAnalyzer.Compare("<r><x>1</x><x>2</x></r>", "<r><x>1</x><x>3</x></r>");
        SaveXmlDifference second = Find(repeated, "local-name()='x' and namespace-uri()=''][2]/text()[1]", SaveXmlDifferenceKind.Changed);
        Check(second.Before == "2" && second.After == "3", "same-name positional comparison");
        XmlDocument doc = new XmlDocument();
        doc.LoadXml("<r><x>1</x><x>2</x></r>");
        Check(doc.SelectSingleNode(second.XPath).Value == "2", "reported XPath selects exact node");
        SaveXmlDiffReport ns = SaveXmlDiffAnalyzer.Compare("<r xmlns:a='urn:q'><a:x a:v='a'/></r>", "<r xmlns:b='urn:q'><b:x b:v='b'/></r>");
        SaveXmlDifference attr = Find(ns, "@*[local-name()='v'", SaveXmlDifferenceKind.Changed);
        doc.LoadXml("<r xmlns:a='urn:q'><a:x a:v='a'/></r>");
        Check(doc.SelectSingleNode(attr.XPath).Value == "a", "namespace independent XPath");
        Check(!SaveXmlDiffAnalyzer.Compare("<r> <x/></r>", "<r><x/></r>").Equivalent, "whitespace change");
        Check(!SaveXmlDiffAnalyzer.Compare("<r><!--a--></r>", "<r><!--b--></r>").Equivalent, "comment change");
        Check(SaveXmlDiffAnalyzer.Compare("<r>a<![CDATA[b]]>c</r>", "<r>abc</r>").Equivalent, "XPath adjacent text normalization");
        SaveXmlDifference mixed = Find(SaveXmlDiffAnalyzer.Compare("<r>a<![CDATA[b]]>c</r>", "<r>abd</r>"), "text()[1]", SaveXmlDifferenceKind.Changed);
        doc.LoadXml("<r>a<![CDATA[b]]>c</r>");
        Check(mixed.Before == "abc" && doc.CreateNavigator().SelectSingleNode(mixed.XPath).Value == "abc", "adjacent text XPath");
        bool rejected = false;
        try { SaveXmlDiffAnalyzer.Compare("<!DOCTYPE r [<!ENTITY x 'x'>]><r>&x;</r>", "<r>x</r>"); }
        catch (XmlException) { rejected = true; }
        Check(rejected, "DTD prohibited");
        rejected = false;
        try { SaveXmlDiffAnalyzer.Compare("<r>", "<r/>"); }
        catch (XmlException) { rejected = true; }
        Check(rejected, "malformed XML rejected");
        string first = diff.Differences[0].XPath;
        Check(first == SaveXmlDiffAnalyzer.Compare("<r a='1'><x>before</x><remove z='v'/></r>", "<r a='2' b='3'><x>after</x><add k='v'/></r>").Differences[0].XPath, "deterministic ordering");
        timer.Stop();
        Console.WriteLine("Batch 98A: {0} checks passed in {1} ms", checks, timer.ElapsedMilliseconds);
        return 0;
    }
}
