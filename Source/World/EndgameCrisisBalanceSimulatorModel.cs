using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum BalanceDifficulty { Calm, Standard, Hardcore }

    public sealed class BalanceDay
    {
        public int Day { get; internal set; }
        public int Silver { get; internal set; }
        public int Food { get; internal set; }
        public int Medicine { get; internal set; }
        public int CityIntegrity { get; internal set; }
        public int Swarm { get; internal set; }
        public int Defense { get; internal set; }
        public int Progress { get; internal set; }
    }

    public sealed class BalanceCultureKpi
    {
        public string Culture { get; internal set; }
        public string JapaneseName { get; internal set; }
        public BalanceDifficulty Difficulty { get; internal set; }
        public ReadOnlyCollection<BalanceDay> Days { get; internal set; }
        public int FoodShortageDays { get; internal set; }
        public int MedicineShortageDays { get; internal set; }
        public int SiegeCount { get; internal set; }
        public int RecoveredSieges { get; internal set; }
        public int TotalRecoveryDays { get; internal set; }
        public int MinimumDefenseParityPercent { get; internal set; }
        public int ArbitrageProfit { get; internal set; }
        public int VictoryDay { get; internal set; }
        public ReadOnlyCollection<string> Warnings { get; internal set; }
    }

    public sealed class BalanceAuditReport
    {
        public int ProductionPercent { get; internal set; }
        public int CrisisPercent { get; internal set; }
        public ReadOnlyCollection<BalanceCultureKpi> Cultures { get; internal set; }
    }

    // Provisional, isolated policy simulation; it does not execute the game's systems.
    public static class EndgameCrisisBalanceSimulatorModel
    {
        public const int CampaignDays = 600;
        private static readonly string[] names = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] labels = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        public static BalanceAuditReport Run() { return Run(100, 100); }
        public static BalanceAuditReport Run(int productionPercent, int crisisPercent)
        {
            if (productionPercent < 0 || productionPercent > 200) throw new ArgumentOutOfRangeException("productionPercent");
            if (crisisPercent < 0 || crisisPercent > 200) throw new ArgumentOutOfRangeException("crisisPercent");
            List<BalanceCultureKpi> all = new List<BalanceCultureKpi>();
            for (int d = 0; d < 3; d++) for (int c = 0; c < 6; c++) all.Add(Simulate(c, (BalanceDifficulty)d, productionPercent, crisisPercent));
            return new BalanceAuditReport { ProductionPercent = productionPercent, CrisisPercent = crisisPercent, Cultures = all.AsReadOnly() };
        }
        private static BalanceCultureKpi Simulate(int c, BalanceDifficulty difficulty, int production, int crisis)
        {
            int level = (int)difficulty;
            int silver = 1000 + c * 40, food = 180 + c * 4, medicine = 100 + c * 2, city = 1000;
            int swarm = 100, defense = 120 + c * 3, progress = 0, victory = -1;
            int foodShort = 0, medShort = 0, sieges = 0, recovered = 0, recoveryDays = 0, recoveryStart = -1;
            int minParity = Int32.MaxValue, profit = 0;
            CampaignVictoryArcModel arc = new CampaignVictoryArcModel();
            List<BalanceDay> days = new List<BalanceDay>();
            days.Add(Day(0, silver, food, medicine, city, swarm, defense, progress));
            for (int day = 1; day <= CampaignDays; day++)
            {
                // Income is a fixed daily flow, independent of wealth. The round trip
                // uses a 100-silver purchase and 64-silver resale, below the BUG-015
                // global historical floor ceiling (floor(floor(100*.754515)*.85)).
                silver += (16 + c + day / 120) * production / 100;
                if (day % 15 == 0 && silver >= 100) { int gain = 64 - 100; silver += gain; if (gain > 0) profit += gain; }
                int foodSupply = (12 + c % 3) * production / 100;
                int medSupply = (5 + c % 2) * production / 100;
                int foodNeed = 10 + level, medNeed = 4 + (level == 2 ? 1 : 0);
                food += foodSupply; medicine += medSupply;
                if (food < foodNeed) { foodShort++; food = 0; } else food -= foodNeed;
                if (medicine < medNeed) { medShort++; medicine = 0; } else medicine -= medNeed;
                if (day % 90 == 0)
                {
                    sieges++; if (recoveryStart < 0) recoveryStart = day;
                    city = Math.Max(0, city - (180 + level * 70) * crisis / 100);
                }
                if (city < 1000 && silver >= 4 && food > 0)
                { city = Math.Min(1000, city + 12 + c % 3); silver -= 4; }
                if (recoveryStart >= 0 && city == 1000)
                { recovered++; recoveryDays += day - recoveryStart + 1; recoveryStart = -1; }
                swarm = 100 + day * (2 + level) * crisis / 100;
                defense = 120 + c * 3 + day * (3 + (c % 2)) * production / 100;
                int parity = defense * 100 / Math.Max(1, swarm);
                minParity = Math.Min(minParity, parity);
                // The host supplies synthetic archive observations from safe workdays.
                // The existing arc still enforces foundation, readiness and claim.
                bool safe = food > 0 && medicine > 0 && city >= 600 && parity >= 75;
                if (safe) progress++;
                int cultures = safe ? (1 << Math.Min(6, progress / 60)) - 1 : 0;
                arc.Observe(new CampaignVictoryObservation(day, 0, 0, false, 0, 0, false,
                    cultures, safe && progress >= 240 ? 1 : 0, safe && progress >= 300 ? 1 : 0, 0, 0, false, false));
                if (victory < 0 && arc.CanClaim(CampaignVictoryPath.GrandInheritanceArchive))
                { arc.Claim(CampaignVictoryPath.GrandInheritanceArchive); victory = day; }
                days.Add(Day(day, silver, food, medicine, city, swarm, defense, progress));
            }
            List<string> warnings = new List<string>();
            if (foodShort > 0) warnings.Add("food_shortage");
            if (medShort > 0) warnings.Add("medicine_shortage");
            if (recovered < sieges) warnings.Add("unrecovered_siege");
            if (minParity < 100) warnings.Add("defense_below_swarm");
            if (victory < 0) warnings.Add("victory_unreached");
            if (profit > 0) warnings.Add("arbitrage_profit");
            return new BalanceCultureKpi { Culture = names[c], JapaneseName = labels[c], Difficulty = difficulty,
                Days = days.AsReadOnly(), FoodShortageDays = foodShort, MedicineShortageDays = medShort,
                SiegeCount = sieges, RecoveredSieges = recovered, TotalRecoveryDays = recoveryDays,
                MinimumDefenseParityPercent = minParity, ArbitrageProfit = profit, VictoryDay = victory, Warnings = warnings.AsReadOnly() };
        }
        private static BalanceDay Day(int day, int silver, int food, int medicine, int city, int swarm, int defense, int progress)
        { return new BalanceDay { Day = day, Silver = silver, Food = food, Medicine = medicine, CityIntegrity = city, Swarm = swarm, Defense = defense, Progress = progress }; }
    }

    // Canonical XML is replay-validated, including every daily value and warning.
    // The digest detects corruption; it is not an authentication mechanism.
    public static class BalanceAuditXmlCodec
    {
        private static string N(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(BalanceAuditReport report)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None };
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("balance"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("production", N(report.ProductionPercent)); w.WriteAttributeString("crisis", N(report.CrisisPercent));
                foreach (BalanceCultureKpi k in report.Cultures)
                {
                    w.WriteStartElement("culture"); w.WriteAttributeString("key", k.Culture); w.WriteAttributeString("ja", k.JapaneseName);
                    w.WriteAttributeString("difficulty", k.Difficulty.ToString()); w.WriteAttributeString("foodShort", N(k.FoodShortageDays));
                    w.WriteAttributeString("medicineShort", N(k.MedicineShortageDays)); w.WriteAttributeString("sieges", N(k.SiegeCount));
                    w.WriteAttributeString("recovered", N(k.RecoveredSieges)); w.WriteAttributeString("recoveryDays", N(k.TotalRecoveryDays));
                    w.WriteAttributeString("minParity", N(k.MinimumDefenseParityPercent)); w.WriteAttributeString("arbitrageProfit", N(k.ArbitrageProfit));
                    w.WriteAttributeString("victoryDay", N(k.VictoryDay));
                    foreach (string warning in k.Warnings) { w.WriteStartElement("warning"); w.WriteAttributeString("code", warning); w.WriteEndElement(); }
                    foreach (BalanceDay d in k.Days)
                    {
                        w.WriteStartElement("day"); w.WriteAttributeString("n", N(d.Day)); w.WriteAttributeString("silver", N(d.Silver));
                        w.WriteAttributeString("food", N(d.Food)); w.WriteAttributeString("medicine", N(d.Medicine));
                        w.WriteAttributeString("city", N(d.CityIntegrity)); w.WriteAttributeString("swarm", N(d.Swarm));
                        w.WriteAttributeString("defense", N(d.Defense)); w.WriteAttributeString("progress", N(d.Progress)); w.WriteEndElement();
                    }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Hash(string value)
        { using (SHA256 s = SHA256.Create()) return BitConverter.ToString(s.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        public static string Write(BalanceAuditReport report)
        {
            if (report == null) throw new ArgumentNullException("report");
            string payload = Payload(report);
            return "<audit sha256=\"" + Hash(payload) + "\">" + payload + "</audit>";
        }
        public static BalanceAuditReport Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 4000000) throw new FormatException("Report too large.");
            try
            {
                XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4000000 };
                XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
                using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
                XmlElement root = doc.DocumentElement;
                if (root == null || root.Name != "audit" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid root.");
                XmlElement payload = (XmlElement)root.FirstChild;
                if (payload.Name != "balance") throw new FormatException("Invalid payload.");
                int production, crisis;
                if (!Int32.TryParse(payload.GetAttribute("production"), NumberStyles.None, CultureInfo.InvariantCulture, out production) ||
                    !Int32.TryParse(payload.GetAttribute("crisis"), NumberStyles.None, CultureInfo.InvariantCulture, out crisis)) throw new FormatException("Invalid parameters.");
                BalanceAuditReport report = EndgameCrisisBalanceSimulatorModel.Run(production, crisis);
                if (!String.Equals(xml, Write(report), StringComparison.Ordinal)) throw new FormatException("Noncanonical, inconsistent, or corrupt report.");
                return report;
            }
            catch (XmlException ex) { throw new FormatException("Invalid XML.", ex); }
            catch (ArgumentOutOfRangeException ex) { throw new FormatException("Invalid parameters.", ex); }
        }
    }
}
