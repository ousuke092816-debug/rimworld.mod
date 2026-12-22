using System;
using System.Collections.Generic;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class CaravanFormationAndRouteRiskTests
    {
        private static CaravanManifest Manifest(int escorts, int others, decimal cargo, decimal food, int medicine, CaravanBiome biome, CaravanSeason season, CaravanSwarmThreat threat, decimal days)
        {
            return new CaravanManifest(escorts, others, 1, 100m, cargo, food, medicine, 20m,
                new CaravanRouteSegment[] { new CaravanRouteSegment(1, days, biome, season, threat) });
        }
        private static CaravanDispatchReceipt Evaluate(int escorts, int others, decimal cargo, decimal food, int medicine, CaravanBiome biome, CaravanSeason season, CaravanSwarmThreat threat, decimal days)
        { return CaravanFormationAndRouteRiskModel.Evaluate(Manifest(escorts, others, cargo, food, medicine, biome, season, threat, days)); }
        private static CaravanChecklistItem Item(CaravanDispatchReceipt receipt, string code)
        { foreach (CaravanChecklistItem item in receipt.Checklist) if (item.Code == code) return item; return null; }
        private static void RoundTrip(CaravanDispatchReceipt receipt)
        {
            string xml = CaravanFormationXmlCodec.Serialize(receipt);
            CaravanDispatchReceipt copy = CaravanFormationXmlCodec.Deserialize(xml);
            PureAssert.AreEqual(xml, CaravanFormationXmlCodec.Serialize(copy));
            PureAssert.AreEqual(receipt.StateDigest, copy.StateDigest);
            PureAssert.AreEqual(receipt.RiskTier, copy.RiskTier);
            PureAssert.AreEqual(receipt.MinimumFoodReserveDays, copy.MinimumFoodReserveDays);
            PureAssert.AreEqual(receipt.FoodReserveMargin, copy.FoodReserveMargin);
            PureAssert.AreEqual(receipt.Checklist.Count, copy.Checklist.Count);
            for (int i = 0; i < receipt.Checklist.Count; i++)
            {
                PureAssert.AreEqual(receipt.Checklist[i].Code, copy.Checklist[i].Code);
                PureAssert.AreEqual(receipt.Checklist[i].Blocking, copy.Checklist[i].Blocking);
                PureAssert.AreEqual(receipt.Checklist[i].English, copy.Checklist[i].English);
                PureAssert.AreEqual(receipt.Checklist[i].Japanese, copy.Checklist[i].Japanese);
            }
        }
        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("caravan-formation/" + name, test); };
            CaravanBiome[] biomes = { CaravanBiome.Temperate, CaravanBiome.Desert, CaravanBiome.ExtremeDesert, CaravanBiome.Tundra, CaravanBiome.IceSheet, CaravanBiome.Other };
            CaravanSeason[] seasons = { CaravanSeason.Spring, CaravanSeason.Summer, CaravanSeason.Autumn, CaravanSeason.Winter };
            for (int b = 0; b < biomes.Length; b++) for (int s = 0; s < seasons.Length; s++) for (int d = 1; d <= 3; d++)
            {
                CaravanBiome biome = biomes[b]; CaravanSeason season = seasons[s]; int days = d;
                add("food-boundary-" + b + "-" + s + "-" + d, delegate {
                    decimal factor = 1m + (season == CaravanSeason.Winter ? 0.25m : 0m) + ((biome == CaravanBiome.Desert || biome == CaravanBiome.ExtremeDesert) ? 0.25m : 0m);
                    decimal minimum = 1m + days * factor;
                    CaravanDispatchReceipt shortFood = Evaluate(2, 2, 80m, minimum - 0.01m, 1, biome, season, CaravanSwarmThreat.None, days);
                    PureAssert.AreEqual(minimum, shortFood.MinimumFoodReserveDays);
                    PureAssert.AreEqual(-0.01m, shortFood.FoodReserveMargin);
                    PureAssert.AreEqual(CaravanRiskTier.Blocked, shortFood.RiskTier);
                    PureAssert.IsTrue(Item(shortFood, "food_shortage").Blocking);
                    CaravanDispatchReceipt exact = Evaluate(2, 2, 80m, minimum, 1, biome, season, CaravanSwarmThreat.None, days);
                    PureAssert.AreEqual(CaravanRiskTier.Caution, exact.RiskTier);
                    PureAssert.IsNotNull(Item(exact, "low_reserve"));
                    PureAssert.IsNull(Item(exact, "food_shortage"));
                    RoundTrip(exact);
                });
            }
            for (int i = 0; i < 12; i++)
            {
                int extra = i + 1;
                add("overload-" + extra, delegate {
                    CaravanDispatchReceipt r = Evaluate(2, 2, 100m + extra, 20m, 1, CaravanBiome.Temperate, CaravanSeason.Spring, CaravanSwarmThreat.None, 1m);
                    PureAssert.AreEqual(-((decimal)extra), r.SpareCarryCapacity);
                    PureAssert.AreEqual(CaravanRiskTier.Blocked, r.RiskTier); PureAssert.IsTrue(Item(r, "overloaded").Blocking); RoundTrip(r);
                });
                add("zero-escort-" + extra, delegate {
                    CaravanDispatchReceipt r = Evaluate(0, extra, 50m, 20m, 1, CaravanBiome.Temperate, CaravanSeason.Spring, CaravanSwarmThreat.None, 1m);
                    PureAssert.AreEqual(CaravanRiskTier.Blocked, r.RiskTier); PureAssert.IsTrue(Item(r, "no_escort").Blocking); PureAssert.AreEqual(0m, r.EscortSafetyRatio); RoundTrip(r);
                });
            }
            for (int t = 0; t < 5; t++) for (int escorts = 1; escorts <= 4; escorts++)
            {
                CaravanSwarmThreat threat = (CaravanSwarmThreat)t; int count = escorts;
                add("swarm-" + t + "-escorts-" + escorts, delegate {
                    CaravanDispatchReceipt r = Evaluate(count, count, 80m, 20m, 1, CaravanBiome.Temperate, CaravanSeason.Spring, threat, 1m);
                    CaravanRiskTier expected = threat == CaravanSwarmThreat.Impassable ? CaravanRiskTier.Blocked : threat == CaravanSwarmThreat.High ? CaravanRiskTier.HighRisk : threat == CaravanSwarmThreat.Moderate ? CaravanRiskTier.Caution : CaravanRiskTier.Safe;
                    PureAssert.AreEqual(expected, r.RiskTier); PureAssert.AreEqual(threat == CaravanSwarmThreat.Moderate || threat == CaravanSwarmThreat.High, Item(r, "swarm") != null); RoundTrip(r);
                });
            }
            add("long-distance-and-multiple-segments", delegate {
                CaravanRouteSegment[] route = { new CaravanRouteSegment(1, 20m, CaravanBiome.Desert, CaravanSeason.Winter, CaravanSwarmThreat.Low), new CaravanRouteSegment(2, 30m, CaravanBiome.Temperate, CaravanSeason.Spring, CaravanSwarmThreat.High) };
                CaravanDispatchReceipt r = CaravanFormationAndRouteRiskModel.Evaluate(new CaravanManifest(3, 2, 2, 100m, 80m, 60.99m, 1, 0m, route));
                PureAssert.AreEqual(50m, r.EstimatedTravelDays); PureAssert.AreEqual(61m, r.MinimumFoodReserveDays); PureAssert.AreEqual(CaravanRiskTier.Blocked, r.RiskTier); RoundTrip(r);
            });
            add("capacity-exact", delegate { CaravanDispatchReceipt r = Evaluate(1, 0, 100m, 10m, 1, CaravanBiome.Temperate, CaravanSeason.Spring, CaravanSwarmThreat.None, 1m); PureAssert.AreEqual(0m, r.SpareCarryCapacity); PureAssert.AreEqual(CaravanRiskTier.Safe, r.RiskTier); });
            add("no-people-and-route", delegate { CaravanDispatchReceipt r = CaravanFormationAndRouteRiskModel.Evaluate(new CaravanManifest(0, 0, 1, 10m, 0m, 10m, 1, 0m, new CaravanRouteSegment[0])); PureAssert.AreEqual(CaravanRiskTier.Blocked, r.RiskTier); PureAssert.IsTrue(Item(r, "no_people").Blocking); PureAssert.IsTrue(Item(r, "no_route").Blocking); RoundTrip(r); });
            add("checklist-language-parity-and-unique-codes", delegate {
                CaravanDispatchReceipt r = Evaluate(0, 2, 101m, 0m, 0, CaravanBiome.Desert, CaravanSeason.Winter, CaravanSwarmThreat.Impassable, 2m);
                HashSet<string> codes = new HashSet<string>();
                foreach (CaravanChecklistItem item in r.Checklist) { PureAssert.IsTrue(codes.Add(item.Code)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(item.English)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(item.Japanese)); PureAssert.AreNotEqual(item.English, item.Japanese); }
                RoundTrip(r);
                CaravanDispatchReceipt warnings = Evaluate(1, 3, 80m, 2m, 0, CaravanBiome.Temperate, CaravanSeason.Spring, CaravanSwarmThreat.Moderate, 1m);
                foreach (CaravanChecklistItem item in warnings.Checklist) { PureAssert.IsFalse(String.IsNullOrWhiteSpace(item.English)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(item.Japanese)); }
            });
            add("deterministic-repeated-receipts", delegate {
                CaravanManifest m = Manifest(2, 2, 80m, 5m, 1, CaravanBiome.Desert, CaravanSeason.Winter, CaravanSwarmThreat.None, 2m);
                CaravanDispatchReceipt first = CaravanFormationAndRouteRiskModel.Evaluate(m);
                for (int i = 0; i < 10; i++) { CaravanDispatchReceipt next = CaravanFormationAndRouteRiskModel.Evaluate(m); PureAssert.AreEqual(first.StateDigest, next.StateDigest); PureAssert.AreEqual(CaravanFormationXmlCodec.Serialize(first), CaravanFormationXmlCodec.Serialize(next)); RoundTrip(next); }
            });
            add("route-defensive-copy", delegate {
                List<CaravanRouteSegment> route = new List<CaravanRouteSegment>(); route.Add(new CaravanRouteSegment(1, 1m, CaravanBiome.Temperate, CaravanSeason.Spring, CaravanSwarmThreat.None));
                CaravanManifest m = new CaravanManifest(1, 0, 0, 10m, 1m, 3m, 1, 0m, route); string digest = CaravanFormationAndRouteRiskModel.Evaluate(m).StateDigest; route.Clear();
                PureAssert.AreEqual(1, m.Route.Count); PureAssert.Throws<NotSupportedException>(delegate { ((IList<CaravanRouteSegment>)m.Route).Clear(); }); PureAssert.AreEqual(digest, CaravanFormationAndRouteRiskModel.Evaluate(m).StateDigest);
            });
            string valid = CaravanFormationXmlCodec.Serialize(Evaluate(2, 2, 80m, 5m, 1, CaravanBiome.Desert, CaravanSeason.Winter, CaravanSwarmThreat.None, 2m));
            string[,] changes = {
                { "escorts=\"2\"", "escorts=\"3\"" }, { "nonCombatants=\"2\"", "nonCombatants=\"3\"" }, { "packAnimals=\"1\"", "packAnimals=\"2\"" },
                { "carryCapacity=\"100\"", "carryCapacity=\"99\"" }, { "cargoMass=\"80\"", "cargoMass=\"81\"" }, { "rationDays=\"5\"", "rationDays=\"6\"" },
                { "medicalSupplies=\"1\"", "medicalSupplies=\"2\"" }, { "silver=\"20\"", "silver=\"21\"" }, { "tile=\"1\"", "tile=\"2\"" },
                { "travelDays=\"2\"", "travelDays=\"3\"" }, { "biome=\"Desert\"", "biome=\"Tundra\"" }, { "season=\"Winter\"", "season=\"Spring\"" },
                { "swarm=\"None\"", "swarm=\"High\"" }, { "version=\"1\"", "version=\"2\"" }, { "tile=\"1\"", "tile=\"01\"" },
                { "travelDays=\"2\"", "travelDays=\"2.0\"" }, { "escorts=\"2\"", "escorts=\"-1\"" }, { "biome=\"Desert\"", "biome=\"desert\"" },
                { "season=\"Winter\"", "season=\"9\"" }, { "swarm=\"None\"", "swarm=\"Unknown\"" }, { "<Segment ", "<Segment extra=\"x\" " },
                { "<Caravan version", "<Caravan extra=\"x\" version" }, { "<CaravanReceipt digest", "<CaravanReceipt extra=\"x\" digest" },
                { "</Caravan>", "<!--comment--></Caravan>" }, { "</Caravan>", "<Unknown /></Caravan>" }, { "/></Caravan>", ">text</Segment></Caravan>" },
                { "<CaravanReceipt", "<!DOCTYPE CaravanReceipt [<!ENTITY x SYSTEM 'file:///secret'>]><CaravanReceipt" },
                { "<CaravanReceipt", "<?xml version=\"1.0\"?><CaravanReceipt" }, { "digest=\"", "digest=\"0" }, { "version=\"1\" ", "" }
            };
            for (int i = 0; i < changes.GetLength(0); i++)
            {
                int index = i;
                add("xml-tamper-" + index, delegate {
                    PureAssert.IsTrue(valid.Contains(changes[index, 0]));
                    string changed = valid.Replace(changes[index, 0], changes[index, 1]);
                    PureAssert.AreNotEqual(valid, changed);
                    PureAssert.Throws<Exception>(delegate { CaravanFormationXmlCodec.Deserialize(changed); });
                });
            }
        }
    }
}
