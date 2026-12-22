using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class WorldTradeEmbargoAndSanctionModelTests
{
    private static int passed, failed;
    private static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    private static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    private static WorldTradeSanction Make(string id, string dlc, int start, int end, bool embargo, int tariff, int risk, int relations, bool compliance)
    { return new WorldTradeSanction(id, "A", "B", dlc, start, end, embargo, tariff, risk, relations, compliance); }
    private static string Rehash(string payload)
    {
        using (SHA256 sha = SHA256.Create())
        {
            StringBuilder hex = new StringBuilder();
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hex.Append(b.ToString("x2"));
            return "<tradeSnapshot digest=\"" + hex + "\">" + payload + "</tradeSnapshot>";
        }
    }
    private static int Main()
    {
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<WorldTradeSanction> list = new List<WorldTradeSanction>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) list.Add(Make("id" + i, dlcs[i], 1, 3, i == 2, 1000, 100 * (i + 1), 50, true));
            WorldTradeEmbargoAndSanctionModel m = new WorldTradeEmbargoAndSanctionModel(list);
            WorldTradeAssessment a = m.Assess("A", "B", 2, 0, false);
            int count = 0, risk = 0;
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) { count++; risk = 100 * (i + 1); }
            Check(a.TariffBasisPoints == count * 1000, "tariff mask " + mask);
            Check(a.SmugglingRiskBasisPoints == risk, "risk mask " + mask);
            Check(a.Embargoed == ((mask & 4) != 0), "embargo mask " + mask);
            Check(a.CalculateTariff(250m) == count * 25m, "amount mask " + mask);
            string xml = m.ToXml();
            WorldTradeEmbargoAndSanctionModel copy = WorldTradeEmbargoAndSanctionModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest() == m.Digest(), "roundtrip mask " + mask);
            Check(copy.Sanctions.Count == count, "count mask " + mask);
        }
        WorldTradeSanction s = Make("x", "Royalty", 10, 20, true, 6000, 2000, 25, true);
        Check(!s.IsActive(9, 0, false), "before"); Check(s.IsActive(10, 0, false), "start");
        Check(s.IsActive(20, 25, false), "end compliance"); Check(!s.IsActive(21, 0, false), "after");
        Check(!s.IsActive(10, 25, true), "release threshold"); Check(s.IsActive(10, 24, true), "below threshold");
        Check(!Make("n", "Biotech", 0, 0, false, 0, 0, -100, false).IsActive(0, -100, false), "unconditional release");
        Check(Make("n", "Biotech", 0, 0, false, 10000, 10000, 100, true).IsActive(0, 100, false), "upper boundaries");
        WorldTradeEmbargoAndSanctionModel model = new WorldTradeEmbargoAndSanctionModel(new WorldTradeSanction[] { Make("z", "Odyssey", 0, 100, false, 7000, 9000, 100, true), s });
        WorldTradeAssessment combined = model.Assess("A", "B", 10, 0, false);
        Check(combined.Embargoed && combined.TariffBasisPoints == 10000 && combined.SmugglingRiskBasisPoints == 9000, "aggregate capped");
        Check(model.Sanctions[0].Id == "x", "sorted");
        Check(model.Assess("B", "A", 10, 0, false).TariffBasisPoints == 0, "direction");
        Check(model.Assess("A", "C", 10, 0, false).SmugglingRiskBasisPoints == 0, "target");
        Reject(delegate { combined.CalculateTariff(-1m); }, "negative value");
        Reject(delegate { s.IsActive(-1, 0, false); }, "negative day");
        Reject(delegate { s.IsActive(0, -101, false); }, "low relations");
        Reject(delegate { s.IsActive(0, 101, false); }, "high relations");
        Reject(delegate { model.Assess("A", "A", 0, 0, false); }, "same pair");
        Reject(delegate { model.Assess("", "B", 0, 0, false); }, "empty issuer");
        Reject(delegate { model.Assess("A", "B", -1, 0, false); }, "assessment day");
        Reject(delegate { model.Assess("A", "B", 0, 101, false); }, "assessment relations");
        Reject(delegate { new WorldTradeEmbargoAndSanctionModel(null); }, "null list");
        Reject(delegate { new WorldTradeEmbargoAndSanctionModel(new WorldTradeSanction[] { null }); }, "null entry");
        Reject(delegate { new WorldTradeEmbargoAndSanctionModel(new WorldTradeSanction[] { s, s }); }, "duplicate id");
        Reject(delegate { Make(null, "Royalty", 0, 0, false, 0, 0, 0, false); }, "null id");
        Reject(delegate { Make(" x", "Royalty", 0, 0, false, 0, 0, 0, false); }, "untrimmed id");
        Reject(delegate { Make("\u0001", "Royalty", 0, 0, false, 0, 0, 0, false); }, "invalid xml character");
        Reject(delegate { new WorldTradeSanction("id", "A", "A", "Royalty", 0, 0, false, 0, 0, 0, false); }, "same issuer");
        foreach (string dlc in new string[] { null, "", "Anomaly", "royalty", "Core" }) { string d = dlc; Reject(delegate { Make("id", d, 0, 0, false, 0, 0, 0, false); }, "unsupported dlc " + d); }
        Reject(delegate { Make("id", "Royalty", -1, 0, false, 0, 0, 0, false); }, "negative start");
        Reject(delegate { Make("id", "Royalty", 2, 1, false, 0, 0, 0, false); }, "reversed days");
        foreach (int v in new int[] { -1, 10001 }) { int n = v; Reject(delegate { Make("id", "Royalty", 0, 0, false, n, 0, 0, false); }, "tariff range"); Reject(delegate { Make("id", "Royalty", 0, 0, false, 0, n, 0, false); }, "risk range"); }
        foreach (int v in new int[] { -101, 101 }) { int n = v; Reject(delegate { Make("id", "Royalty", 0, 0, false, 0, 0, n, false); }, "relations range"); }
        string original = model.ToXml();
        Reject(delegate { WorldTradeEmbargoAndSanctionModel.FromXml(null); }, "null xml");
        Reject(delegate { WorldTradeEmbargoAndSanctionModel.FromXml(original.Replace("tariff=\"6000\"", "tariff=\"6001\"")); }, "tamper");
        Reject(delegate { WorldTradeEmbargoAndSanctionModel.FromXml(original.Replace("digest=\"", "digest=\"0")); }, "digest tamper");
        Reject(delegate { WorldTradeEmbargoAndSanctionModel.FromXml("<!DOCTYPE tradeSnapshot [<!ENTITY x 'x'>]>" + original); }, "DTD");
        string payload = original.Substring(original.IndexOf("<sanctions")); payload = payload.Substring(0, payload.Length - "</tradeSnapshot>".Length);
        string invalid = payload.Replace("tariff=\"6000\"", "tariff=\"10001\"");
        Reject(delegate { WorldTradeEmbargoAndSanctionModel.FromXml(Rehash(invalid)); }, "rehashed invalid range");
        string reordered = payload.Replace("version=\"1\"", "version=\"2\"");
        Reject(delegate { WorldTradeEmbargoAndSanctionModel.FromXml(Rehash(reordered)); }, "rehashed version");
        string noncanonical = payload.Replace("start=\"10\"", "start=\"010\"");
        Reject(delegate { WorldTradeEmbargoAndSanctionModel.FromXml(Rehash(noncanonical)); }, "rehashed noncanonical");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
