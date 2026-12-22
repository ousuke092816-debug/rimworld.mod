using System;
using System.Diagnostics;
using Inheritance.World;

internal static class Batch123ATests
{
    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(string xml)
    {
        bool rejected = false;
        try { BalanceAuditXmlCodec.Read(xml); } catch (FormatException) { rejected = true; }
        Check(rejected, "Invalid XML accepted");
    }
    public static void Main()
    {
        Stopwatch clock = Stopwatch.StartNew();
        BalanceAuditReport report = EndgameCrisisBalanceSimulatorModel.Run();
        Check(report.Cultures.Count == 18, "Six cultures by three difficulties");
        string[] names = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        string[] labels = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        for (int i = 0; i < 18; i++)
        {
            BalanceCultureKpi k = report.Cultures[i];
            Check(k.Culture == names[i % 6] && k.JapaneseName == labels[i % 6] && (int)k.Difficulty == i / 6, "Culture order and terminology");
            Check(k.Days.Count == 601 && k.Days[600].Day == 600, "Ten year trajectory");
            Check(k.ArbitrageProfit == 0 && k.VictoryDay > 0 && k.VictoryDay <= 600, "Baseline victory and round trips");
            Check(k.FoodShortageDays == 0 && k.MedicineShortageDays == 0, "Baseline supply");
            Check(k.SiegeCount == 6 && k.RecoveredSieges == 6 && k.TotalRecoveryDays > 0, "Siege recovery");
            int min = Int32.MaxValue;
            for (int d = 1; d <= 600; d++)
            {
                BalanceDay previous = k.Days[d - 1], current = k.Days[d];
                Check(current.Day == d && current.Silver >= 0 && current.Food >= 0 && current.Medicine >= 0, "Daily state");
                Check(current.Silver - previous.Silver <= 26, "Silver has bounded daily income");
                Check(current.CityIntegrity >= 0 && current.CityIntegrity <= 1000, "City bounds");
                min = Math.Min(min, current.Defense * 100 / Math.Max(1, current.Swarm));
            }
            Check(min == k.MinimumDefenseParityPercent, "Parity KPI");
        }
        BalanceAuditReport stress = EndgameCrisisBalanceSimulatorModel.Run(0, 200);
        BalanceCultureKpi failed = stress.Cultures[17];
        Check(failed.VictoryDay == -1 && failed.FoodShortageDays > 0 && failed.MedicineShortageDays > 0, "Stress failures");
        Check(failed.Warnings.Contains("victory_unreached") && failed.Warnings.Contains("food_shortage") && failed.Warnings.Contains("defense_below_swarm") && failed.Warnings.Contains("unrecovered_siege"), "Stress warnings");
        bool invalid = false;
        try { EndgameCrisisBalanceSimulatorModel.Run(-1, 100); } catch (ArgumentOutOfRangeException) { invalid = true; }
        Check(invalid, "Parameter range");
        string xml = BalanceAuditXmlCodec.Write(report);
        Check(xml == BalanceAuditXmlCodec.Write(EndgameCrisisBalanceSimulatorModel.Run()), "Deterministic bytes");
        Check(BalanceAuditXmlCodec.Write(BalanceAuditXmlCodec.Read(xml)) == xml, "Round trip");
        Reject(xml.Replace("silver=\"1000\"", "silver=\"1001\""));
        Reject(xml.Replace("<audit ", "<audit extra=\"x\" "));
        Reject(xml.Replace("<balance ", "<balance version2=\"1\" "));
        Reject(xml.Replace("version=\"1\"", "version=\"2\""));
        Reject(xml.Replace("sha256=\"", "sha256=\"0"));
        Reject("<!DOCTYPE audit [<!ENTITY x SYSTEM 'file:///x'>]><audit>&x;</audit>");
        Reject(xml + " ");
        clock.Stop();
        Console.WriteLine("Batch 123A: " + checks + " checks passed in " + clock.ElapsedMilliseconds + " ms");
        Check(clock.ElapsedMilliseconds < 400, "Test duration exceeded 400 ms");
    }
}
