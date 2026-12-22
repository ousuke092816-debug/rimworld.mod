using System;
using System.Collections.Generic;
using System.Diagnostics;
using Inheritance.Core;

internal static class Batch92ATests
{
    private static int checks;
    private static void Check(bool value, string name) { checks++; if (!value) throw new Exception(name); }
    private static void Reject(Action action, string name)
    {
        bool rejected = false; try { action(); } catch (Exception ex) { if (ex is OutOfMemoryException) throw; rejected = true; }
        Check(rejected, name);
    }
    private static List<FourDlcObservation> Fixtures()
    {
        List<FourDlcObservation> result = new List<FourDlcObservation>();
        for (int mask = 0; mask < 16; mask++) result.Add(FourDlcSynergyMatrixModel.CreateExpectedObservation(mask));
        return result;
    }
    private static FourDlcObservation Change(FourDlcObservation o, bool baseWorks, bool saveWorks, int genes, int xenotypes, IEnumerable<string> features, IEnumerable<string> pairs, IEnumerable<string> dependencies)
    { return new FourDlcObservation(o.Mask, baseWorks, saveWorks, genes, xenotypes, features, pairs, dependencies); }
    private static void Main()
    {
        Stopwatch watch = Stopwatch.StartNew(); List<FourDlcObservation> input = Fixtures();
        FourDlcMatrixReport report = FourDlcSynergyMatrixModel.Audit(input);
        Check(report.Passed && report.States.Count == 32 && report.Observations.Count == 16, "complete matrix");
        for (int mask = 0; mask < 16; mask++)
        {
            FourDlcObservation o = input[mask]; int count = 0;
            for (int bit = 0; bit < 4; bit++) if ((mask & (1 << bit)) != 0) count++;
            Check(o.Features.Count == count * 2 && o.Synergies.Count == count * (count - 1) / 2, "features and pairs " + mask);
            Check(o.GeneCount == ((mask & 4) == 0 ? 0 : 300) && o.XenotypeCount == ((mask & 4) == 0 ? 0 : 16), "biotech counts " + mask);
            Check(report.States[mask * 2].Passed && report.States[mask * 2].HistoricalProgressPreserved && report.States[mask * 2].Accepted, "normal " + mask);
            Check(report.States[mask * 2 + 1].Passed && report.States[mask * 2 + 1].AnomalyRequested && !report.States[mask * 2 + 1].Accepted, "rejection " + mask);
            Check(FourDlcSynergyMatrixModel.AcceptRequest(mask, false) && !FourDlcSynergyMatrixModel.AcceptRequest(mask, true), "request " + mask);
        }
        string xml = FourDlcMatrixXmlCodec.Serialize(report); FourDlcMatrixReport restored = FourDlcMatrixXmlCodec.Deserialize(xml);
        Check(restored.StateDigest == report.StateDigest && report.StateDigest.Length == 64 && FourDlcMatrixXmlCodec.Serialize(restored) == xml, "deterministic roundtrip");
        Reject(delegate { FourDlcMatrixXmlCodec.Deserialize(xml.Replace("genes=\"300\"", "genes=\"299\"")); }, "tampered observation");
        Reject(delegate { FourDlcMatrixXmlCodec.Deserialize(xml.Replace("accepted=\"false\"", "accepted=\"true\"")); }, "tampered state");
        Reject(delegate { FourDlcMatrixXmlCodec.Deserialize(xml.Replace("format=\"1\"", "format=\"1\" extra=\"1\"")); }, "unknown attribute");
        Reject(delegate { FourDlcMatrixXmlCodec.Deserialize("<!DOCTYPE x [<!ENTITY a 'x'>]>" + xml); }, "DTD");
        Reject(delegate { FourDlcMatrixXmlCodec.Deserialize(xml.Replace("RequiredDlcs", "Anomaly")); }, "unknown element");
        Reject(delegate { FourDlcMatrixXmlCodec.Deserialize(xml.Replace("stateDigest=\"", "stateDigest=\"0")); }, "digest");
        Reject(delegate { FourDlcSynergyMatrixModel.Audit(new FourDlcObservation[0]); }, "missing masks");
        input.Add(input[0]); Reject(delegate { FourDlcSynergyMatrixModel.Audit(input); }, "duplicate mask"); input.RemoveAt(16);
        FourDlcObservation full = input[15];
        Reject(delegate { Change(full, true, true, 300, 16, full.Features, full.Synergies, new string[] { "Anomaly" }); }, "anomaly dependency");
        Reject(delegate { Change(full, true, true, 300, 16, new string[] { "Anomaly" }, full.Synergies, new string[0]); }, "anomaly feature");
        Reject(delegate { Change(full, true, true, 300, 16, full.Features, new string[] { "Royalty+Anomaly" }, new string[0]); }, "anomaly synergy");
        Reject(delegate { Change(full, true, true, 300, 16, new string[] { "Titles", "Titles" }, full.Synergies, new string[0]); }, "duplicate feature");
        input[15] = Change(full, true, true, 299, 16, full.Features, full.Synergies, new string[0]);
        FourDlcMatrixReport failed = FourDlcSynergyMatrixModel.Audit(input);
        Check(!failed.States[30].FeatureSetValid, "wrong gene count");
        Check(!FourDlcMatrixXmlCodec.Deserialize(FourDlcMatrixXmlCodec.Serialize(failed)).Passed, "failed report roundtrip");
        input[15] = Change(full, true, true, 300, 15, full.Features, full.Synergies, new string[0]);
        Check(!FourDlcSynergyMatrixModel.Audit(input).Passed, "wrong xenotype count");
        input[15] = Change(full, true, true, 300, 16, full.Features, new string[0], new string[0]);
        Check(!FourDlcSynergyMatrixModel.Audit(input).Passed, "missing synergies");
        input[15] = Change(full, true, true, 300, 16, new string[0], full.Synergies, new string[0]);
        Check(!FourDlcSynergyMatrixModel.Audit(input).Passed, "missing features");
        input[15] = Change(full, true, false, 300, 16, full.Features, full.Synergies, new string[0]);
        Check(!FourDlcSynergyMatrixModel.Audit(input).Passed, "save failure"); input[15] = full;
        FourDlcObservation empty = input[0];
        input[0] = Change(empty, true, true, 0, 0, empty.Features, empty.Synergies, new string[] { "Royalty" });
        Check(!FourDlcSynergyMatrixModel.Audit(input).States[0].DependenciesValid, "base dependency");
        input[0] = Change(empty, false, true, 0, 0, empty.Features, empty.Synergies, new string[0]);
        Check(!FourDlcSynergyMatrixModel.Audit(input).Passed, "base failure");
        watch.Stop(); Console.WriteLine("Batch92A: {0} checks passed in {1} ms", checks, watch.ElapsedMilliseconds);
        Check(watch.ElapsedMilliseconds < 400, "time budget");
    }
}
