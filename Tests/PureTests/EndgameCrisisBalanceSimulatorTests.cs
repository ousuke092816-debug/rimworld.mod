using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class EndgameCrisisBalanceSimulatorTests
    {
        private static readonly string[] Names = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Labels = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static BalanceAuditReport baseline;
        private static BalanceAuditReport repeated;
        private static string xml;

        private static BalanceAuditReport Baseline()
        {
            if (baseline == null) baseline = EndgameCrisisBalanceSimulatorModel.Run();
            return baseline;
        }

        private static BalanceAuditReport Repeated()
        {
            if (repeated == null) repeated = EndgameCrisisBalanceSimulatorModel.Run(100, 100);
            return repeated;
        }

        private static string Xml()
        {
            if (xml == null) xml = BalanceAuditXmlCodec.Write(Baseline());
            return xml;
        }

        private static string Rehash(string value)
        {
            int start = value.IndexOf("<balance", StringComparison.Ordinal);
            int end = value.LastIndexOf("</audit>", StringComparison.Ordinal);
            string payload = value.Substring(start, end - start);
            string hash;
            using (SHA256 algorithm = SHA256.Create())
                hash = BitConverter.ToString(algorithm.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
            return "<audit sha256=\"" + hash + "\">" + payload + "</audit>";
        }

        private static void Reject(string value)
        {
            PureAssert.Throws<FormatException>(delegate { BalanceAuditXmlCodec.Read(value); });
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int index = 0; index < 18; index++)
            {
                int i = index;
                string id = (i / 6) + "/" + Names[i % 6];
                runner.Add("balance/identity/" + id, delegate {
                    BalanceCultureKpi k = Baseline().Cultures[i];
                    PureAssert.AreEqual(18, Baseline().Cultures.Count);
                    PureAssert.AreEqual(100, Baseline().ProductionPercent);
                    PureAssert.AreEqual(100, Baseline().CrisisPercent);
                    PureAssert.AreEqual(Names[i % 6], k.Culture);
                    PureAssert.AreEqual(Labels[i % 6], k.JapaneseName);
                    PureAssert.AreEqual((BalanceDifficulty)(i / 6), k.Difficulty);
                });
                runner.Add("balance/ten-years/" + id, delegate {
                    BalanceCultureKpi k = Baseline().Cultures[i];
                    PureAssert.AreEqual(600, EndgameCrisisBalanceSimulatorModel.CampaignDays);
                    PureAssert.AreEqual(601, k.Days.Count);
                    for (int d = 0; d <= 600; d++) PureAssert.AreEqual(d, k.Days[d].Day);
                });
                runner.Add("balance/daily-resources/" + id, delegate {
                    BalanceCultureKpi k = Baseline().Cultures[i];
                    for (int d = 0; d <= 600; d++)
                    {
                        BalanceDay day = k.Days[d];
                        PureAssert.IsTrue(day.Silver >= 0 && day.Food > 0 && day.Medicine > 0);
                        PureAssert.IsTrue(day.CityIntegrity >= 0 && day.CityIntegrity <= 1000);
                        PureAssert.IsTrue(day.Swarm > 0 && day.Defense > 0);
                    }
                    PureAssert.AreEqual(0, k.FoodShortageDays);
                    PureAssert.AreEqual(0, k.MedicineShortageDays);
                });
                runner.Add("balance/trade-round-trip/" + id, delegate {
                    BalanceCultureKpi k = Baseline().Cultures[i];
                    PureAssert.AreEqual(0, k.ArbitrageProfit);
                    PureAssert.IsFalse(k.Warnings.Contains("arbitrage_profit"));
                    for (int d = 1; d <= 600; d++)
                    {
                        int delta = k.Days[d].Silver - k.Days[d - 1].Silver;
                        int income = 16 + i % 6 + d / 120;
                        PureAssert.IsTrue(delta <= income);
                        if (d % 15 == 0) PureAssert.IsTrue(delta <= income - 36);
                    }
                });
                runner.Add("balance/recovery/" + id, delegate {
                    BalanceCultureKpi k = Baseline().Cultures[i];
                    PureAssert.AreEqual(6, k.SiegeCount);
                    PureAssert.AreEqual(k.SiegeCount, k.RecoveredSieges);
                    PureAssert.IsTrue(k.TotalRecoveryDays > 0);
                    PureAssert.IsFalse(k.Warnings.Contains("unrecovered_siege"));
                    PureAssert.AreEqual(1000, k.Days[600].CityIntegrity);
                });
                runner.Add("balance/victory-proxy/" + id, delegate {
                    BalanceCultureKpi k = Baseline().Cultures[i];
                    PureAssert.IsTrue(k.VictoryDay > 0 && k.VictoryDay <= 600);
                    PureAssert.IsFalse(k.Warnings.Contains("victory_unreached"));
                    PureAssert.IsTrue(k.Days[k.VictoryDay].Progress >= 300);
                    for (int d = 1; d <= 600; d++)
                        PureAssert.IsTrue(k.Days[d].Progress >= k.Days[d - 1].Progress && k.Days[d].Progress <= k.Days[d - 1].Progress + 1);
                });
                runner.Add("balance/parity/" + id, delegate {
                    BalanceCultureKpi k = Baseline().Cultures[i];
                    int min = Int32.MaxValue;
                    for (int d = 1; d <= 600; d++) min = Math.Min(min, k.Days[d].Defense * 100 / k.Days[d].Swarm);
                    PureAssert.AreEqual(min, k.MinimumDefenseParityPercent);
                    PureAssert.AreEqual(min < 100, k.Warnings.Contains("defense_below_swarm"));
                });
                runner.Add("balance/deterministic-replay/" + id, delegate {
                    BalanceCultureKpi a = Baseline().Cultures[i], b = Repeated().Cultures[i];
                    PureAssert.AreEqual(a.VictoryDay, b.VictoryDay);
                    PureAssert.AreEqual(a.TotalRecoveryDays, b.TotalRecoveryDays);
                    PureAssert.AreEqual(a.MinimumDefenseParityPercent, b.MinimumDefenseParityPercent);
                    for (int d = 0; d <= 600; d++)
                    {
                        BalanceDay x = a.Days[d], y = b.Days[d];
                        PureAssert.IsTrue(x.Day == y.Day && x.Silver == y.Silver && x.Food == y.Food && x.Medicine == y.Medicine &&
                            x.CityIntegrity == y.CityIntegrity && x.Swarm == y.Swarm && x.Defense == y.Defense && x.Progress == y.Progress);
                    }
                });
            }
            runner.Add("balance/parameters/out-of-range", delegate {
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { EndgameCrisisBalanceSimulatorModel.Run(-1, 100); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { EndgameCrisisBalanceSimulatorModel.Run(201, 100); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { EndgameCrisisBalanceSimulatorModel.Run(100, -1); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { EndgameCrisisBalanceSimulatorModel.Run(100, 201); });
            });
            runner.Add("balance/stress-detects-failure", delegate {
                BalanceAuditReport stress = EndgameCrisisBalanceSimulatorModel.Run(0, 200);
                foreach (BalanceCultureKpi k in stress.Cultures)
                {
                    PureAssert.AreEqual(-1, k.VictoryDay);
                    PureAssert.IsTrue(k.FoodShortageDays > 0 && k.MedicineShortageDays > 0);
                    PureAssert.IsTrue(k.Warnings.Contains("victory_unreached") && k.Warnings.Contains("food_shortage") &&
                        k.Warnings.Contains("medicine_shortage") && k.Warnings.Contains("unrecovered_siege"));
                    PureAssert.AreEqual(0, k.ArbitrageProfit);
                }
            });
            runner.Add("balance/read-only-collections", delegate {
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<BalanceCultureKpi>)Baseline().Cultures).Clear(); });
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<BalanceDay>)Baseline().Cultures[0].Days).Clear(); });
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<string>)Baseline().Cultures[0].Warnings).Clear(); });
            });
            runner.Add("balance/xml/round-trip", delegate {
                string original = Xml();
                PureAssert.AreEqual(original, BalanceAuditXmlCodec.Write(BalanceAuditXmlCodec.Read(original)));
            });
            runner.Add("balance/xml/replay-tamper-even-with-new-digest", delegate {
                string changed = Xml().Replace("silver=\"1000\"", "silver=\"1001\"");
                PureAssert.AreNotEqual(Xml(), changed);
                Reject(Rehash(changed));
            });
            runner.Add("balance/xml/digest-tamper", delegate { Reject(Xml().Replace("sha256=\"", "sha256=\"0")); });
            runner.Add("balance/xml/noncanonical", delegate { Reject(Xml() + " "); });
            string[] invalid = {
                "", "<audit/>", "<wrong><balance/></wrong>", "<audit><wrong/></audit>",
                "<audit><balance production=\"-1\" crisis=\"100\"/></audit>",
                "<audit><balance production=\"201\" crisis=\"100\"/></audit>",
                "<audit><balance production=\"100\" crisis=\"201\"/></audit>",
                "<audit><balance production=\"1.0\" crisis=\"100\"/></audit>",
                "<audit><balance production=\"100\" crisis=\"\"/></audit>",
                "<audit><balance production=\"100\" crisis=\"100\"/><balance/></audit>",
                "<!DOCTYPE audit [<!ENTITY x SYSTEM 'file:///x'>]><audit>&x;</audit>",
                new string(' ', 4000001)
            };
            for (int j = 0; j < invalid.Length; j++)
            {
                string bad = invalid[j];
                runner.Add("balance/xml/invalid-" + j, delegate { Reject(bad); });
            }
            runner.Add("balance/xml/null", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { BalanceAuditXmlCodec.Read(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { BalanceAuditXmlCodec.Write(null); });
            });
        }
    }
}
