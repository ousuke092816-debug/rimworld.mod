using System;
using System.Diagnostics;
using System.Text;
using Inheritance.World;

internal static class Batch127ATests
{
    private static int checks;
    private static void Check(bool value, string message)
    { checks++; if (!value) throw new Exception(message); }
    private static void Reject(string xml)
    {
        bool rejected = false;
        try { NativeSmokeTestScenarioMatrixXmlCodec.Read(xml); }
        catch (System.Xml.XmlException) { rejected = true; }
        catch (FormatException) { rejected = true; }
        Check(rejected, "Invalid XML accepted: " + xml);
    }
    private static void Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        NativeSmokeTestScenarioMatrixModel model = new NativeSmokeTestScenarioMatrixModel();
        Check(model.Scenarios.Count == 8, "scenario count");
        string[] ids = { "base_en", "base_ja", "royalty", "ideology", "biotech", "odyssey", "all_four_ja", "legacy_schema_9" };
        SmokeMatrixDlc[] dlcs = { SmokeMatrixDlc.None, SmokeMatrixDlc.None, SmokeMatrixDlc.Royalty, SmokeMatrixDlc.Ideology, SmokeMatrixDlc.Biotech, SmokeMatrixDlc.Odyssey, (SmokeMatrixDlc)15, SmokeMatrixDlc.None };
        for (int i = 0; i < ids.Length; i++)
        {
            Check(model.Scenarios[i].Id == ids[i], "scenario id");
            Check(model.Scenarios[i].Dlcs == dlcs[i], "scenario dlcs");
        }
        Check(model.Scenarios[0].Language == "EN" && model.Scenarios[1].Language == "JA", "base languages");
        Check(model.Scenarios[6].Language == "JA" && model.Scenarios[6].Steps == "NewGame,Save,Reload,1000TickSoak", "soak plan");
        Check(model.Scenarios[7].Steps == "LegacySchema9SaveUpgradeLoad", "legacy plan");
        Check(PlayerLogVerdictParser.Parse(null).Verdict == PlayerLogVerdict.NotExecuted, "null log");
        Check(PlayerLogVerdictParser.Parse(" \r\n\t").Verdict == PlayerLogVerdict.NotExecuted, "blank log");
        Check(PlayerLogVerdictParser.Parse("RimWorld startup\nReady").Verdict == PlayerLogVerdict.Pass, "clean log scan");
        string[] patterns = { "XML error", "Could not resolve cross-reference", "Config error", "NullReferenceException", "MissingMethodException", "TypeLoadException", "InvalidOperationException", "Exception ticking" };
        foreach (string pattern in patterns)
        {
            PlayerLogVerdictResult result = PlayerLogVerdictParser.Parse("start\r\n" + pattern.ToLowerInvariant() + " detail\nend");
            Check(result.Verdict == PlayerLogVerdict.Fail && result.Findings.Count == 1, "pattern " + pattern);
            Check(result.Findings[0].LineNumber == 2 && result.Findings[0].Pattern == pattern, "finding location");
        }
        PlayerLogVerdictResult mixed = PlayerLogVerdictParser.Parse("XML error and Config error\nNullReferenceException\nXML error");
        Check(mixed.Findings.Count == 4 && mixed.Findings[3].LineNumber == 3, "all findings");
        string xml = NativeSmokeTestScenarioMatrixXmlCodec.Write(model);
        NativeSmokeTestScenarioMatrixModel roundtrip = NativeSmokeTestScenarioMatrixXmlCodec.Read(xml);
        Check(NativeSmokeTestScenarioMatrixXmlCodec.Write(roundtrip) == xml, "canonical round trip");
        string digest = NativeSmokeTestScenarioMatrixXmlCodec.Digest(model);
        Check(digest.Length == 64 && digest == NativeSmokeTestScenarioMatrixXmlCodec.Digest(roundtrip), "digest");
        using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
            Check(digest == BitConverter.ToString(sha.ComputeHash(new UTF8Encoding(false).GetBytes(xml))).Replace("-", "").ToLowerInvariant(), "digest bytes");
        Reject(xml.Replace("base_en", "base_evil"));
        Reject(xml.Replace("dlcs=\"0\"", "dlcs=\"16\""));
        Reject(xml.Replace("<Scenario ", "<Scenario verdict=\"Pass\" "));
        Reject(xml.Replace("1.7.5033 rev1153", "1.7.5036 rev31"));
        Reject(xml.Replace("</NativeSmokeTestMatrix>", "<Extra /></NativeSmokeTestMatrix>"));
        Reject("<!DOCTYPE NativeSmokeTestMatrix [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + xml);
        Reject("<NativeSmokeTestMatrix>");
        timer.Stop();
        Console.WriteLine("Batch127A: {0} checks passed in {1} ms", checks, timer.ElapsedMilliseconds);
        if (timer.ElapsedMilliseconds >= 400) throw new Exception("Test exceeded 400 ms.");
    }
}
