using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

namespace Inheritance.PureTests.Imported
{
internal static class MultiYearRegressionFuzzTests
{
    public static void Register(Inheritance.PureTests.TestSuiteRunner runner) { runner.Add("imported/Batch64A", delegate { Inheritance.PureTests.PureAssert.AreEqual(0, RunIsolated()); }); }

    private static int checks;
    private static void Check(bool ok, string name) { checks++; if (!ok) throw new Exception(name); }
    private static void Reject(Action a) { checks++; try { a(); } catch (Exception) { return; } throw new Exception("Expected rejection"); }
    private static RegressionFuzzReport Run(int seed, int route, RegressionDlc dlc) { return MultiYearRegressionFuzzModel.Run(new int[] { seed }, new int[] { route }, new RegressionDlc[] { dlc }, 2); }
    private static string Rehash(string xml) { int start = xml.IndexOf('>') + 1, end = xml.LastIndexOf("</RegressionFuzzReport>", StringComparison.Ordinal); string hash; using (SHA256 sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(xml.Substring(start, end - start)))).Replace("-", "").ToLowerInvariant(); return "<RegressionFuzzReport digest=\"" + hash + "\">" + xml.Substring(start); }
    public static int RunIsolated()
    {
        Stopwatch clock = Stopwatch.StartNew();
        RegressionFuzzReport first = Run(123, 0, RegressionDlc.None);
        Check(first.Passed && first.Cases.Count == 1, "invariants and continuation");
        string xml = RegressionFuzzReportXmlCodec.Serialize(first);
        Check(RegressionFuzzReportXmlCodec.Serialize(RegressionFuzzReportXmlCodec.Deserialize(xml)) == xml, "report round trip");
        Check(Run(123, 0, RegressionDlc.None).StateDigest == first.StateDigest, "deterministic");
        Check(Run(-1, 7, (RegressionDlc)15).Cases[0].FinalDigest != first.Cases[0].FinalDigest, "different inputs");
        Stopwatch campaign = Stopwatch.StartNew();
        RegressionFuzzReport matrix = MultiYearRegressionFuzzModel.Run(new int[] { 1, 2 }, new int[] { 1 }, new RegressionDlc[] { RegressionDlc.Biotech }, 2);
        campaign.Stop(); Check(matrix.Cases.Count == 2 && matrix.Passed, "multi-seed matrix");
        Console.WriteLine("Two-seed campaign: " + campaign.ElapsedMilliseconds + " ms");
        RegressionDlc[] masks = new RegressionDlc[16]; for (int i = 0; i < masks.Length; i++) masks[i] = (RegressionDlc)i;
        campaign.Restart(); RegressionFuzzReport subsets = MultiYearRegressionFuzzModel.Run(new int[] { 42 }, new int[] { 7 }, masks, 2); campaign.Stop();
        Check(subsets.Passed && subsets.Cases.Count == 16, "all supported DLC subsets"); Console.WriteLine("Sixteen subsets: " + campaign.ElapsedMilliseconds + " ms");
        RegressionFuzzReport routes = MultiYearRegressionFuzzModel.Run(new int[] { 7 }, new int[] { 0, 1, 2, 3, 4, 5, 6, 7 }, new RegressionDlc[] { RegressionDlc.None }, 2);
        Check(routes.Passed && routes.Cases.Count == 8, "all routes");
        Check(MultiYearRegressionFuzzModel.Run(new int[] { 3 }, new int[] { 0 }, new RegressionDlc[] { RegressionDlc.None }, 5).Passed, "adaptation cap across years");
        Check(MultiYearRegressionFuzzModel.Run(new int[] { Int32.MinValue, Int32.MaxValue }, new int[] { 6 }, new RegressionDlc[] { (RegressionDlc)15 }, 10).Passed, "extreme seeds and maximum years");
        Reject(delegate { MultiYearRegressionFuzzModel.Run(new int[] { 1 }, new int[] { 8 }, new RegressionDlc[] { RegressionDlc.None }, 2); });
        Reject(delegate { MultiYearRegressionFuzzModel.Run(new int[] { 1 }, new int[] { 0 }, new RegressionDlc[] { (RegressionDlc)16 }, 2); });
        Reject(delegate { MultiYearRegressionFuzzModel.Run(new int[] { 1 }, new int[] { 0 }, new RegressionDlc[] { RegressionDlc.None }, 1); });
        Reject(delegate { RegressionFuzzReportXmlCodec.Deserialize("<!DOCTYPE x [<!ENTITY a 'a'>]>" + xml); });
        Reject(delegate { RegressionFuzzReportXmlCodec.Deserialize(xml.Replace("route=\"0\"", "route=\"1\"")); });
        Reject(delegate { RegressionFuzzReportXmlCodec.Deserialize(" " + xml); });
        Reject(delegate { RegressionFuzzReportXmlCodec.Deserialize(xml.Replace("<case ", "<case extra=\"x\" ")); });
        Reject(delegate { RegressionFuzzReportXmlCodec.Deserialize(Rehash(xml.Replace("route=\"0\"", "route=\"8\""))); });
        Reject(delegate { RegressionFuzzReportXmlCodec.Deserialize(Rehash(xml.Replace("dlcs=\"0\"", "dlcs=\"16\""))); });
        Reject(delegate { RegressionFuzzReportXmlCodec.Deserialize(Rehash(xml.Replace("continuation=\"true\"", "continuation=\"1\""))); });
        Reject(delegate { RegressionFuzzReportXmlCodec.Deserialize(Rehash(xml.Replace("years=\"2\"", "years=\"02\""))); });
        clock.Stop(); Console.WriteLine("Batch 64A: " + checks + " checks in " + clock.ElapsedMilliseconds + " ms");
        return 0;
    }
}

}
