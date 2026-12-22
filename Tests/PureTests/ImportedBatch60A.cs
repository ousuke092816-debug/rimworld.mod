using System;
using System.Diagnostics;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests.Imported
{
internal static class LocalizationAuditorTests
{
    public static void Register(Inheritance.PureTests.TestSuiteRunner runner) { runner.Add("imported/Batch60A", delegate { Inheritance.PureTests.PureAssert.AreEqual(0, RunIsolated()); }); }

    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static bool Has(LocalizationAuditReport r, string code) { foreach (LocalizationAuditIssue i in r.Issues) if (i.Code == code) return true; return false; }
    private static string Doc(string body) { return "<LanguageData>" + body + "</LanguageData>"; }
    private static LocalizationAuditReport Audit(string en, string ja) { return LocalizationGlossaryAndParityAuditor.Audit(Doc(en), Doc(ja), 10); }
    public static int RunIsolated()
    {
        Stopwatch watch = Stopwatch.StartNew();
        LocalizationAuditReport r = Audit("<A>Inheritance Sphere {0} {1} {0}</A><OKButton>OK</OKButton>", "<OKButton>了解</OKButton><A>継承圏 {1} {0} {0}</A>");
        Check(r.Passed && r.Issues.Count == 0, "valid reordered input");
        Check(Has(Audit("<A>x</A><A>y</A>", "<A>x</A>"), "DuplicateKey"), "duplicate");
        Check(Has(Audit("<A>x</A>", "<B>y</B>"), "MissingKey"), "missing");
        Check(Has(Audit("<A>x</A>", "<B>y</B>"), "ExtraKey"), "extra");
        Check(Has(Audit("<A> </A>", "<A>x</A>"), "EmptyValue"), "empty");
        Check(Has(Audit("<A>{0} {0}</A>", "<A>{0} {1}</A>"), "PlaceholderMismatch"), "placeholder counts");
        Check(Audit("<A>{{x}} {01,4:N2}</A>", "<A>{{x}} {1}</A>").Passed, "format items and escapes");
        Check(Has(Audit("<A>{x}</A>", "<A>{x}</A>"), "InvalidPlaceholder"), "invalid placeholder");
        Check(Audit("<A>&lt;color=red&gt;&lt;b&gt;ok&lt;/b&gt;&lt;/color&gt;</A>", "<A>ok</A>").Passed, "balanced tags");
        Check(Has(Audit("<A>&lt;b&gt;&lt;color=red&gt;x&lt;/b&gt;&lt;/color&gt;</A>", "<A>x</A>"), "UnbalancedTag"), "crossed tags");
        Check(Has(Audit("<A>&lt;color&gt;x&lt;/color&gt;</A>", "<A>x</A>"), "UnbalancedTag"), "bad color");
        Check(Has(Audit("<A>&lt;b/&gt;</A>", "<A>x</A>"), "UnbalancedTag"), "self-closing bold");
        Check(Audit("<A>&lt;br&gt;</A>", "<A>x</A>").Passed, "unrelated tag is not bold");
        Check(Has(Audit("<A>&lt;b</A>", "<A>x</A>"), "UnbalancedTag"), "unfinished tag");
        Check(Has(Audit("<A>Reduction Swarm</A>", "<A>違う</A>"), "GlossaryMismatch"), "glossary en");
        Check(Has(Audit("<A>other</A>", "<A>還元群</A>"), "GlossaryMismatch"), "glossary ja");
        Check(Audit("<A>Delegated</A>", "<A>委任</A>").Passed, "delegated glossary");
        Check(Has(Audit("<A>ANOMALY</A>", "<A>x</A>"), "ForbiddenTerm"), "excluded term");
        Check(!Has(Audit("<A>anomalywise</A>", "<A>x</A>"), "ForbiddenTerm"), "term boundaries");
        r = Audit("<MainButton>12345678901</MainButton>", "<MainButton>短い</MainButton>");
        Check(r.Passed && Has(r, "LineTooLong"), "warning does not fail");
        Check(Audit("<MainButton>12345\n12345</MainButton>", "<MainButton>短い</MainButton>").Passed, "per-line limits");
        Check(Has(LocalizationGlossaryAndParityAuditor.Audit("<!DOCTYPE LanguageData [<!ENTITY x 'a'>]><LanguageData><A>&x;</A></LanguageData>", Doc("<A>x</A>")), "InvalidXml"), "DTD prohibited");
        Check(Has(LocalizationGlossaryAndParityAuditor.Audit(Doc("<A>a\u0001b</A>"), Doc("<A>x</A>")), "InvalidXml"), "control character");
        Check(Audit("<A><b>x</b></A>", "<A>x</A>").Passed, "nested XML bold");
        Check(Has(Audit("<A><other>x</other></A>", "<A>x</A>"), "InvalidXml"), "unexpected XML child");
        r = Audit("<B>{0}</B><A>Inheritance Sphere</A>", "<A>違う</A><B>{1}</B>");
        string serialized = LocalizationAuditReportXmlCodec.Write(r);
        Check(serialized == LocalizationAuditReportXmlCodec.Write(LocalizationAuditReportXmlCodec.Read(serialized)), "codec roundtrip");
        Check(serialized == LocalizationAuditReportXmlCodec.Write(Audit("<A>Inheritance Sphere</A><B>{0}</B>", "<B>{1}</B><A>違う</A>")), "deterministic ordering");
        bool rejected = false;
        try { LocalizationAuditReportXmlCodec.Read("<!DOCTYPE x [<!ENTITY x 'a'>]><LocalizationAuditReport version='1'/>"); } catch (XmlException) { rejected = true; }
        Check(rejected, "codec DTD prohibited");
        rejected = false;
        try { LocalizationAuditReportXmlCodec.Read("<LocalizationAuditReport version='1'><Issue code='X' language='EN' key='a' severity='pass'/></LocalizationAuditReport>"); } catch (XmlException) { rejected = true; }
        Check(rejected, "codec invalid severity");
        watch.Stop();
        Console.WriteLine("Batch 60A: {0} checks passed in {1} ms", checks, watch.ElapsedMilliseconds);
        Check(watch.ElapsedMilliseconds < 500, "test runtime");
        return 0;
    }
}

}
