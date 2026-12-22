using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class DiplomaticMediation15PairModelTests
{
    static int passed, failed;
    static readonly string[] N = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    static readonly string[] D = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (ArgumentException) { Check(true, name); } catch (FormatException) { Check(true, name); } catch (System.Xml.XmlException) { Check(true, name); } }
    static int[] Values(int value) { int[] a = new int[15]; for (int i = 0; i < a.Length; i++) a[i] = value; return a; }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf("<mediation", StringComparison.Ordinal);
        int end = xml.IndexOf("</mediation>", StringComparison.Ordinal) + "</mediation>".Length;
        string payload = xml.Substring(start, end - start);
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return "<snapshot digest=\"" + hash + "\">" + payload + "</snapshot>";
    }
    public static int Main()
    {
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlc = new List<string>(); for (int d = 3; d >= 0; d--) if ((mask & (1 << d)) != 0) dlc.Add(D[d]);
            int[] values = new int[15]; for (int i = 0; i < 15; i++) values[i] = i;
            DiplomaticMediation15PairModel model = new DiplomaticMediation15PairModel(dlc, values);
            string xml = model.ToXml(); DiplomaticMediation15PairModel restored = DiplomaticMediation15PairModel.FromXml(xml);
            Check(xml == restored.ToXml() && model.Digest() == restored.Digest(), "roundtrip " + mask);
            int p = 0; for (int a = 0; a < 6; a++) for (int b = a + 1; b < 6; b++) { Check(model.Credit(N[a], N[b]) == p && model.Credit(N[b], N[a]) == p && restored.Credit(N[a], N[b]) == p, "pair " + p); p++; }
            int k = 0; for (int d = 0; d < 4; d++) if ((mask & (1 << d)) != 0) Check(model.Dlcs[k++] == D[d], "dlc order");
        }
        foreach (int strength in new int[] { 1, 2, 3, 99, 100 }) for (int a = 0; a < 6; a++) for (int b = a + 1; b < 6; b++) for (int m = 0; m < 6; m++) if (m != a && m != b) for (int success = 0; success < 2; success++)
        {
            DiplomaticMediation15PairModel before = new DiplomaticMediation15PairModel(D, Values(50));
            DiplomaticMediation15PairModel after = before.Mediate(N[a], N[b], N[m], strength, success == 1);
            int delta = success == 1 ? strength : -strength;
            for (int x = 0; x < 6; x++) for (int y = x + 1; y < 6; y++)
            {
                int expected = 50; if (x == a && y == b) expected += delta; else if ((x == m && (y == a || y == b)) || (y == m && (x == a || x == b))) expected += delta / 2;
                expected = Math.Max(0, Math.Min(100, expected));
                Check(after.Credit(N[x], N[y]) == expected && before.Credit(N[x], N[y]) == 50, "mediation");
            }
        }
        DiplomaticMediation15PairModel baseModel = new DiplomaticMediation15PairModel(D, Values(0));
        Check(baseModel.Mediate(N[0], N[1], N[2], 100, false).Credit(N[0], N[1]) == 0, "lower clamp");
        Check(new DiplomaticMediation15PairModel(D, Values(100)).Mediate(N[0], N[1], N[2], 100, true).Credit(N[0], N[1]) == 100, "upper clamp");
        Reject(delegate { new DiplomaticMediation15PairModel(null, Values(0)); }, "null dlc");
        Reject(delegate { new DiplomaticMediation15PairModel(D, null); }, "null credits");
        foreach (string bad in new string[] { "Anomaly", "royalty", "", null, "Unknown" }) { string item = bad; Reject(delegate { new DiplomaticMediation15PairModel(new string[] { item }, Values(0)); }, "bad dlc"); }
        Reject(delegate { new DiplomaticMediation15PairModel(new string[] { "Royalty", "Royalty" }, Values(0)); }, "duplicate dlc");
        foreach (int count in new int[] { 0, 14, 16 }) { int size = count; Reject(delegate { new DiplomaticMediation15PairModel(D, new int[size]); }, "count"); }
        foreach (int v in new int[] { -1, 101, Int32.MinValue, Int32.MaxValue }) { int value = v; Reject(delegate { new DiplomaticMediation15PairModel(D, Values(value)); }, "range"); }
        Reject(delegate { baseModel.Credit(N[0], N[0]); }, "same pair");
        Reject(delegate { baseModel.Credit("Unknown", N[0]); }, "unknown nation");
        Reject(delegate { baseModel.Mediate(N[0], N[1], N[0], 1, true); }, "mediator");
        Reject(delegate { baseModel.Mediate(N[0], N[1], N[2], 0, true); }, "strength zero");
        Reject(delegate { baseModel.Mediate(N[0], N[1], N[2], 101, true); }, "strength high");
        string valid = baseModel.ToXml();
        string[] mutated = { valid.Replace("version=\"1\"", "version=\"2\""), valid.Replace("<pairs>", "<pairs extra=\"x\">"), valid.Replace("<dlcs>", "<dlcs><extra />"), valid.Replace("name=\"Royalty\"", "name=\"Anomaly\""), valid.Replace("credit=\"0\"", "credit=\"00\""), valid.Replace("first=\"Starmound\"", "first=\"Unknown\""), valid.Replace("<pairs>", "<pairs><pair first=\"Starmound\" second=\"Irontree\" credit=\"0\" />"), valid.Replace("</pairs>", "<extra /></pairs>") };
        foreach (string mutation in mutated) { string xml = Rehash(mutation); Reject(delegate { DiplomaticMediation15PairModel.FromXml(xml); }, "rehashed mutation"); }
        Reject(delegate { DiplomaticMediation15PairModel.FromXml(valid.Replace("digest=\"", "digest=\"0")); }, "digest");
        Reject(delegate { DiplomaticMediation15PairModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + valid); }, "DTD");
        Reject(delegate { DiplomaticMediation15PairModel.FromXml(null); }, "null xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
