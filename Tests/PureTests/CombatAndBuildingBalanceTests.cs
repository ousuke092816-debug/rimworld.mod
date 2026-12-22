using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    // These are test-only envelopes and synthetic measurements, not approved game balance.
    public static class CombatAndBuildingBalanceTests
    {
        private static readonly string[][] Metrics = {
            new string[] { "HitPoints", "BuildCost", "Beauty", "Utility", "MarketValue" },
            new string[] { "Dps", "ArmorPenetration", "Range", "Cooldown", "ValuePerDps" },
            new string[] { "SharpArmor", "BluntArmor", "HeatArmor", "Mass", "ColdInsulation", "HeatInsulation", "WorkPerValue" },
            new string[] { "SilverPerKg", "Mass", "MarketValue" }
        };
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };

        private static bool Derived(string m)
        {
            return m == "HitPoints" || m == "BuildCost" || m == "MarketValue" || m == "Mass" || m == "WorkPerValue" || m == "SilverPerKg" || m == "ValuePerDps";
        }
        private static double Synthetic(string metric, TechTierLevel tier)
        {
            if (metric == "Dps") return 5 * (int)tier;
            if (metric == "Cooldown") return 4 - (int)tier;
            return (int)tier;
        }
        private static List<BalanceMeasurement> Measurements(IEnumerable<CultureContentItem> items)
        {
            List<BalanceMeasurement> result = new List<BalanceMeasurement>();
            foreach (CultureContentItem item in items)
                foreach (string m in Metrics[(int)item.Kind])
                    if (!Derived(m)) result.Add(new BalanceMeasurement(item.DefName, m, Synthetic(m, item.Tier)));
            return result;
        }
        private static List<BalanceEnvelope> Envelopes()
        {
            List<BalanceEnvelope> result = new List<BalanceEnvelope>();
            for (int k = 0; k < Metrics.Length; k++)
                for (int t = 1; t <= 3; t++)
                    foreach (string m in Metrics[k])
                    {
                        double max = m == "Dps" ? 20 : m == "SilverPerKg" ? 100 : m == "BuildCost" ? 100 :
                            m == "HitPoints" ? 250 : m == "MarketValue" ? 1000 : m == "ValuePerDps" ? 100 :
                            m == "WorkPerValue" ? 20 : m == "Mass" ? 30 : 10;
                        result.Add(new BalanceEnvelope((CultureContentKind)k, (TechTierLevel)t, m, 0.01, max));
                    }
            return result;
        }
        private static BalanceAuditEntry Entry(BalanceAuditReport report, string def, string metric)
        {
            return report.Entries.Single(x => x.DefName == def && x.Metric == metric);
        }
        private static CultureContentItem Copy(CultureContentItem x, float mass, IEnumerable<MaterialCostEntry> costs)
        {
            return new CultureContentItem(x.DefName, x.CultureKey, x.PackId, x.Kind, x.Tier, x.LabelJa, x.LabelEn,
                x.DescriptionJa, x.DescriptionEn, x.TranslationKeyPrefix, x.MarketValueSilver, x.WorkToMake,
                x.HitPoints, mass, x.RequiredResearchId, x.WorkbenchTag, costs, x.StrengthTag, x.TradeoffTag,
                x.AllowTradePurchase, x.BodyCompatibilityNote);
        }
        private static void RejectedXml(string xml)
        {
            PureAssert.Throws<XmlException>(delegate { BalanceAuditXmlCodec.Read(xml); });
        }
        public static void Register(TestSuiteRunner runner)
        {
            List<CultureContentItem> items = SixCultureContentCatalogue.CreateStandard60().ToList();
            List<BalanceMeasurement> measurements = Measurements(items);
            List<BalanceEnvelope> envelopes = Envelopes();
            BalanceAuditReport report = CombatAndBuildingBalanceModel.Audit(items, measurements, envelopes);
            foreach (CultureContentItem current in items)
            {
                CultureContentItem item = current;
                runner.Add("Balance synthetic envelope " + item.DefName, delegate {
                    BalanceAuditEntry[] entries = report.Entries.Where(x => x.DefName == item.DefName).ToArray();
                    PureAssert.AreEqual(Metrics[(int)item.Kind].Length, entries.Length);
                    foreach (string metric in Metrics[(int)item.Kind])
                    {
                        BalanceAuditEntry e = entries.Single(x => x.Metric == metric);
                        PureAssert.AreEqual(item.CultureKey, e.Culture);
                        PureAssert.AreEqual("Pass", e.Status);
                        PureAssert.IsTrue(Double.Parse(e.Value, CultureInfo.InvariantCulture) >= Double.Parse(e.Minimum, CultureInfo.InvariantCulture));
                        PureAssert.IsTrue(Double.Parse(e.Value, CultureInfo.InvariantCulture) <= Double.Parse(e.Maximum, CultureInfo.InvariantCulture));
                    }
                });
            }
            runner.Add("Balance overall remains unapproved", delegate { PureAssert.IsFalse(report.Passed); PureAssert.AreEqual(300, report.Entries.Count); });
            runner.Add("Balance missing measurements and bounds fail closed", delegate {
                BalanceAuditReport r = CombatAndBuildingBalanceModel.Audit(items, new BalanceMeasurement[0], new BalanceEnvelope[0]);
                PureAssert.IsTrue(r.Entries.Any(x => x.Status == "MissingMeasurement"));
                PureAssert.IsTrue(r.Entries.Any(x => x.Status == "MissingEnvelope"));
                PureAssert.IsFalse(r.Passed);
            });
            foreach (string cultureValue in Cultures)
            {
                string culture = cultureValue;
                runner.Add("Balance culture identity " + culture, delegate {
                    CultureContentItem[] group = items.Where(x => x.CultureKey == culture).ToArray();
                    PureAssert.AreEqual(10, group.Length);
                    PureAssert.AreEqual(10, group.Select(x => x.StrengthTag).Distinct(StringComparer.Ordinal).Count());
                    PureAssert.IsTrue(group.All(x => !String.IsNullOrWhiteSpace(x.TradeoffTag)));
                });
                runner.Add("Balance architecture tier progression " + culture, delegate {
                    CultureContentItem[] group = items.Where(x => x.CultureKey == culture && x.Kind == CultureContentKind.Architecture).ToArray();
                    for (int t = 1; t < 3; t++)
                    {
                        CultureContentItem low = group.Where(x => (int)x.Tier == t).OrderByDescending(x => x.MarketValueSilver).First();
                        CultureContentItem high = group.Where(x => (int)x.Tier == t + 1).OrderBy(x => x.MarketValueSilver).First();
                        PureAssert.IsTrue(low.MarketValueSilver < high.MarketValueSilver);
                        PureAssert.IsTrue(low.HitPoints < high.HitPoints);
                        PureAssert.IsTrue(low.WorkToMake < high.WorkToMake);
                        PureAssert.IsTrue(low.Costs.Sum(x => x.Count) < high.Costs.Sum(x => x.Count));
                    }
                });
            }
            runner.Add("Balance numeric culture profiles currently identical", delegate {
                string[] profiles = Cultures.Select(c => String.Join("|", items.Where(x => x.CultureKey == c).Select(x => x.Kind + ":" + x.Tier + ":" + x.MarketValueSilver + ":" + x.WorkToMake + ":" + x.HitPoints + ":" + x.MassKg.ToString("R", CultureInfo.InvariantCulture)).ToArray())).ToArray();
                PureAssert.AreEqual(1, profiles.Distinct(StringComparer.Ordinal).Count());
            });
            foreach (CultureContentKind kindValue in new CultureContentKind[] { CultureContentKind.Weapon, CultureContentKind.Apparel, CultureContentKind.TradeGood })
            {
                CultureContentKind kind = kindValue;
                runner.Add("Balance available tiers progress " + kind, delegate {
                    foreach (string culture in Cultures)
                    {
                        CultureContentItem[] group = items.Where(x => x.CultureKey == culture && x.Kind == kind).OrderBy(x => x.Tier).ToArray();
                        PureAssert.AreEqual(2, group.Length);
                        PureAssert.IsTrue(group[0].Tier < group[1].Tier);
                        PureAssert.IsTrue(group[0].MarketValueSilver < group[1].MarketValueSilver);
                        PureAssert.IsTrue(group[0].HitPoints < group[1].HitPoints);
                        PureAssert.IsTrue(group[0].Costs.Sum(x => x.Count) < group[1].Costs.Sum(x => x.Count));
                    }
                });
            }
            CultureContentItem weapon = items.First(x => x.Kind == CultureContentKind.Weapon);
            CultureContentItem building = items.First(x => x.Kind == CultureContentKind.Architecture);
            CultureContentItem good = items.First(x => x.Kind == CultureContentKind.TradeGood);
            runner.Add("Balance injected overpowered weapon", delegate {
                List<BalanceMeasurement> changed = measurements.Where(x => !(x.DefName == weapon.DefName && x.Metric == "Dps")).ToList();
                changed.Add(new BalanceMeasurement(weapon.DefName, "Dps", 100000));
                BalanceAuditReport r = CombatAndBuildingBalanceModel.Audit(items, changed, envelopes);
                PureAssert.AreEqual("Above", Entry(r, weapon.DefName, "Dps").Status);
                PureAssert.AreEqual("Below", Entry(r, weapon.DefName, "ValuePerDps").Status);
            });
            runner.Add("Balance reject zero cost building", delegate {
                CultureContentItem invalid = Copy(building, building.MassKg, new MaterialCostEntry[] { new MaterialCostEntry("Steel", 0) });
                PureAssert.Throws<ArgumentException>(delegate { CombatAndBuildingBalanceModel.Audit(new CultureContentItem[] { invalid }, new BalanceMeasurement[0], envelopes); });
            });
            runner.Add("Balance injected trade density exploit", delegate {
                CultureContentItem exploit = Copy(good, 0.001f, good.Costs);
                BalanceAuditReport r = CombatAndBuildingBalanceModel.Audit(new CultureContentItem[] { exploit }, Measurements(new CultureContentItem[] { exploit }), envelopes);
                PureAssert.AreEqual("Above", Entry(r, exploit.DefName, "SilverPerKg").Status);
            });
            runner.Add("Balance deterministic under input reversal", delegate {
                BalanceAuditReport r = CombatAndBuildingBalanceModel.Audit(items.AsEnumerable().Reverse(), measurements.AsEnumerable().Reverse(), envelopes.AsEnumerable().Reverse());
                PureAssert.AreEqual(report.StateDigest, r.StateDigest);
                PureAssert.AreEqual(BalanceAuditXmlCodec.Write(report), BalanceAuditXmlCodec.Write(r));
            });
            runner.Add("Balance missing DPS prevents ratio", delegate {
                BalanceAuditReport r = CombatAndBuildingBalanceModel.Audit(items, measurements.Where(x => !(x.DefName == weapon.DefName && x.Metric == "Dps")), envelopes);
                PureAssert.AreEqual("MissingMeasurement", Entry(r, weapon.DefName, "ValuePerDps").Status);
            });
            runner.Add("Balance reject duplicate measurement", delegate { PureAssert.Throws<ArgumentException>(delegate { CombatAndBuildingBalanceModel.Audit(items, measurements.Concat(new BalanceMeasurement[] { measurements[0] }), envelopes); }); });
            runner.Add("Balance reject derived measurement", delegate { PureAssert.Throws<ArgumentException>(delegate { CombatAndBuildingBalanceModel.Audit(items, new BalanceMeasurement[] { new BalanceMeasurement(weapon.DefName, "ValuePerDps", 1) }, envelopes); }); });
            runner.Add("Balance reject duplicate envelope", delegate { PureAssert.Throws<ArgumentException>(delegate { CombatAndBuildingBalanceModel.Audit(items, measurements, envelopes.Concat(new BalanceEnvelope[] { envelopes[0] })); }); });
            runner.Add("Balance reject unknown measurement", delegate { PureAssert.Throws<ArgumentException>(delegate { CombatAndBuildingBalanceModel.Audit(items, new BalanceMeasurement[] { new BalanceMeasurement(weapon.DefName, "Utility", 1) }, envelopes); }); });
            foreach (double invalidValue in new double[] { Double.NaN, Double.PositiveInfinity, Double.NegativeInfinity })
            {
                double invalid = invalidValue;
                runner.Add("Balance reject nonfinite measurement " + invalid, delegate { PureAssert.Throws<ArgumentException>(delegate { new BalanceMeasurement(weapon.DefName, "Dps", invalid); }); });
                runner.Add("Balance reject nonfinite envelope " + invalid, delegate { PureAssert.Throws<ArgumentException>(delegate { new BalanceEnvelope(CultureContentKind.Weapon, TechTierLevel.Early, "Dps", invalid, 10); }); });
            }
            BalanceAuditReport small = CombatAndBuildingBalanceModel.Audit(new CultureContentItem[] { weapon }, Measurements(new CultureContentItem[] { weapon }), envelopes);
            string xml = BalanceAuditXmlCodec.Write(small);
            runner.Add("Balance XML complete report round trip", delegate {
                string original = BalanceAuditXmlCodec.Write(report);
                BalanceAuditReport decoded = BalanceAuditXmlCodec.Read(original);
                PureAssert.AreEqual(report.StateDigest, decoded.StateDigest);
                PureAssert.AreEqual(original, BalanceAuditXmlCodec.Write(decoded));
                PureAssert.IsFalse(decoded.Passed);
            });
            for (int entryIndex = 0; entryIndex < 4; entryIndex++)
                for (int fieldIndex = 0; fieldIndex < 7; fieldIndex++)
                {
                    int entry = entryIndex; int field = fieldIndex;
                    runner.Add("Balance XML rejects changed field " + entry + "/" + field, delegate {
                        XmlDocument doc = new XmlDocument(); doc.LoadXml(xml);
                        XmlNode node = doc.DocumentElement.ChildNodes[entry].ChildNodes[field];
                        node.InnerText = node.InnerText + "X";
                        RejectedXml(doc.OuterXml);
                    });
                }
            string[] corrupt = {
                xml.Replace("StateDigest=\"", "StateDigest=\"0"),
                xml.Replace("<BalanceAuditReport", "<Wrong" ).Replace("</BalanceAuditReport>", "</Wrong>"),
                xml.Replace("<Entry>", "<Entry bad=\"1\">"),
                xml.Replace("<Field>", "<Field bad=\"1\">"),
                xml.Replace("<Field>", "<Wrong>"),
                xml.Replace("</Entry>", "<Field>extra</Field></Entry>"),
                xml.Replace("<Entry>", "<!--comment--><Entry>"),
                "<!DOCTYPE BalanceAuditReport [<!ENTITY x 'x'>]>" + xml,
                " " + xml,
                xml + " ",
                xml.Replace("<BalanceAuditReport ", "<BalanceAuditReport xmlns=\"urn:bad\" ")
            };
            for (int i = 0; i < corrupt.Length; i++)
            {
                int index = i;
                runner.Add("Balance XML rejects malformed or noncanonical " + index, delegate { RejectedXml(corrupt[index]); });
            }
        }
    }
}
