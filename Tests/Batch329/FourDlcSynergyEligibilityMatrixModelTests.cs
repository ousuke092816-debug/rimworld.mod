using System;
using System.Collections.Generic;
using Inheritance.Core;

public static class FourDlcSynergyEligibilityMatrixModelTests
{
    private static int passed, failed;
    private static readonly string[] Names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static void Check(bool condition, string label) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + label); } }
    private static void Reject(Action action, string label) { try { action(); Check(false, label); } catch (ArgumentException) { Check(true, label); } catch (FormatException) { Check(true, label); } catch (System.Xml.XmlException) { Check(true, label); } }
    private static string[] ForMask(int mask) { List<string> names = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) names.Add(Names[i]); return names.ToArray(); }
    public static int Main()
    {
        for (int m = 0; m < 16; m++)
        {
            FourDlcSynergyEligibilityMatrixModel model = new FourDlcSynergyEligibilityMatrixModel(ForMask(m));
            Check(model.Mask == m, "mask " + m);
            Check(String.Join(",", model.EnabledDlcs) == String.Join(",", ForMask(m)), "names " + m);
            Check(FourDlcSynergyEligibilityMatrixModel.FromMask(m).Digest == model.Digest && model.Digest.Length == 64, "digest " + m);
            string xml = model.ToXml();
            FourDlcSynergyEligibilityMatrixModel restored = FourDlcSynergyEligibilityMatrixModel.FromXml(xml);
            Check(restored.Mask == m && restored.Digest == model.Digest && restored.ToXml() == xml && String.Join(",", restored.EnabledDlcs) == String.Join(",", model.EnabledDlcs), "roundtrip " + m);
            for (int req = 0; req < 16; req++) Check(model.IsEligible(ForMask(req)) == ((m & req) == req), "eligibility " + m + "/" + req);
        }
        Reject(delegate { FourDlcSynergyEligibilityMatrixModel.FromMask(-1); }, "negative mask");
        Reject(delegate { FourDlcSynergyEligibilityMatrixModel.FromMask(16); }, "large mask");
        Reject(delegate { FourDlcSynergyEligibilityMatrixModel.FromMask(Int32.MinValue); }, "minimum mask");
        Reject(delegate { FourDlcSynergyEligibilityMatrixModel.FromMask(Int32.MaxValue); }, "maximum mask");
        Reject(delegate { new FourDlcSynergyEligibilityMatrixModel(null); }, "null names");
        FourDlcSynergyEligibilityMatrixModel full = FourDlcSynergyEligibilityMatrixModel.FromMask(15);
        Reject(delegate { full.IsEligible(null); }, "null requirements");
        string[] invalid = { null, "", " ", "royalty", " Royalty", "Royalty ", "Anomaly", "Unknown" };
        foreach (string item in invalid)
        {
            string value = item;
            Reject(delegate { new FourDlcSynergyEligibilityMatrixModel(new string[] { value }); }, "invalid constructor " + value);
            Reject(delegate { full.IsEligible(new string[] { value }); }, "invalid requirement " + value);
        }
        Reject(delegate { new FourDlcSynergyEligibilityMatrixModel(new string[] { "Royalty", "Royalty" }); }, "duplicate constructor");
        Reject(delegate { full.IsEligible(new string[] { "Biotech", "Biotech" }); }, "duplicate requirement");
        Reject(delegate { FourDlcSynergyEligibilityMatrixModel.FromXml(null); }, "null xml");
        Reject(delegate { FourDlcSynergyEligibilityMatrixModel.FromXml(""); }, "empty xml");
        string good = full.ToXml();
        string[] mutations = {
            good.Replace("version=\"1\"", "version=\"2\""),
            good.Replace("version=\"1\"", "version=\"1\" extra=\"x\""),
            good.Replace("version=\"1\"", "other=\"1\""),
            good.Replace("sha256=\"", "sha256=\"0"),
            good.Replace("<Dlc>Royalty</Dlc>", "<Dlc bad=\"1\">Royalty</Dlc>"),
            good.Replace("<Dlc>Royalty</Dlc>", "<Other>Royalty</Other>"),
            good.Replace("<Dlc>Royalty</Dlc>", "<Dlc><x>Royalty</x></Dlc>"),
            good.Replace("<Dlc>Royalty</Dlc>", "<Dlc>Royalty</Dlc><Dlc>Royalty</Dlc>"),
            good.Replace("<Dlc>Royalty</Dlc>", "<Dlc>Anomaly</Dlc>"),
            good.Replace("<Dlc>Royalty</Dlc>", "<Dlc>royalty</Dlc>"),
            good.Replace("<Dlc>Royalty</Dlc>", "<Dlc />"),
            good.Replace("<Dlc>Royalty</Dlc>", "<!--bad--><Dlc>Royalty</Dlc>"),
            good.Replace("<FourDlcSynergyEligibility ", "<FourDlcSynergyEligibility xmlns=\"urn:test\" "),
            "<!DOCTYPE FourDlcSynergyEligibility [<!ENTITY x 'Royalty'>]>" + good
        };
        foreach (string mutation in mutations) { string candidate = mutation; Reject(delegate { FourDlcSynergyEligibilityMatrixModel.FromXml(candidate); }, "mutated XML " + candidate); }
        string recalculated = FourDlcSynergyEligibilityMatrixModel.FromMask(14).Digest;
        string altered = good.Replace(full.Digest, recalculated).Replace("<Dlc>Royalty</Dlc>", "");
        Check(FourDlcSynergyEligibilityMatrixModel.FromXml(altered).Mask == 14, "recomputed valid control");
        Reject(delegate { FourDlcSynergyEligibilityMatrixModel.FromXml(altered.Replace("version=\"1\"", "version=\"1\" extra=\"x\"")); }, "recomputed digest extra attribute");
        Reject(delegate { FourDlcSynergyEligibilityMatrixModel.FromXml(altered.Replace("<Dlc>Biotech</Dlc>", "<Dlc bad=\"1\">Biotech</Dlc>")); }, "recomputed digest invalid element");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
