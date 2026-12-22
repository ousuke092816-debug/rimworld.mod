using System;
using System.Diagnostics;
using Inheritance.Core;

namespace Inheritance.PureTests.Imported
{
internal static class DiagnosticSupportTests
{
    public static void Register(Inheritance.PureTests.TestSuiteRunner runner) { runner.Add("imported/Batch62A", delegate { Inheritance.PureTests.PureAssert.AreEqual(0, RunIsolated()); }); }

    private static int checks;
    private static void Check(bool value, string message)
    {
        checks++;
        if (!value) throw new Exception(message);
    }
    private static void Reject(string xml)
    {
        try { DiagnosticSupportXmlCodec.Deserialize(xml); }
        catch (FormatException) { checks++; return; }
        throw new Exception("Expected rejection");
    }
    public static int RunIsolated()
    {
        Stopwatch watch = Stopwatch.StartNew();
        string[] secrets = { @"C:\Users\Alice\AppData\Local\secret.txt", @"\\server\share\private", "token=abcXYZ123", "Bearer eyJhbGciOiJIUzI1NiJ9", "--password hunter2", "Alice@example.com", "" };
        foreach (DiagnosticFailureDomain domain in Enum.GetValues(typeof(DiagnosticFailureDomain)))
        {
            foreach (string secret in secrets)
            {
                DiagnosticSupportBundleModel report = new DiagnosticSupportBundleModel(domain, secret);
                string xml = DiagnosticSupportXmlCodec.Serialize(report);
                Check(report.Guidance(DiagnosticLanguage.English).Length > 25 && report.Guidance(DiagnosticLanguage.Japanese).Length > 10, "Missing guidance");
                Check(report.ReportDigest.Length == 64, "Bad digest length");
                Check(secret.Length == 0 || !xml.Contains(secret), "Leaked input");
                Check(xml == DiagnosticSupportXmlCodec.Serialize(DiagnosticSupportXmlCodec.Deserialize(xml)), "Round trip");
                Check(xml == DiagnosticSupportXmlCodec.Serialize(new DiagnosticSupportBundleModel(domain, secret)), "Non deterministic");
                if (secret.Length > 0) Check(report.SafeDetails == DiagnosticPrivacyScrubber.Redacted, "Input retained");
            }
        }
        string valid = DiagnosticSupportXmlCodec.Serialize(new DiagnosticSupportBundleModel(DiagnosticFailureDomain.SaveMigrationRejected, "secret"));
        Reject(valid.Replace("SaveMigrationRejected", "XmlIntegrityMismatch"));
        Reject(valid.Replace("[REDACTED]", "token=secret"));
        Reject(valid.Replace("[REDACTED]", ""));
        Reject(valid.Replace("ReportDigest", "WrongDigest"));
        Reject(valid.Replace("version=\"1\"", "version=\"2\""));
        Reject(valid.Replace("<Domain>", "<Unknown/><Domain>"));
        Reject(valid.Replace("<Domain>", "<Domain x=\"1\">"));
        Reject(valid.Replace("SaveMigrationRejected", "0"));
        Reject(valid.Replace("SaveMigrationRejected", "Unknown"));
        Reject("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///C:/secret'>]><x>&e;</x>");
        Reject("<?xml version=\"1.0\"?>" + valid);
        Reject(valid + " ");
        Reject(new string('a', 16385));
        Check(DiagnosticPrivacyScrubber.Scrub(null) == "", "Null detail");
        try { new DiagnosticSupportBundleModel((DiagnosticFailureDomain)99, "x"); throw new Exception("Invalid domain accepted"); }
        catch (ArgumentOutOfRangeException) { checks++; }
        try { new DiagnosticSupportBundleModel(DiagnosticFailureDomain.XmlIntegrityMismatch, null).Guidance((DiagnosticLanguage)99); throw new Exception("Invalid language accepted"); }
        catch (ArgumentOutOfRangeException) { checks++; }
        watch.Stop();
        Console.WriteLine("Batch 62A: {0} checks passed in {1} ms", checks, watch.ElapsedMilliseconds);
        return 0;
    }
}

}
