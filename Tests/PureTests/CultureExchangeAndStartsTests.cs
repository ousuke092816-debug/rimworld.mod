using System;
using System.Collections.Generic;
using System.Linq;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class CultureExchangeAndStartsTests
    {
        public static void Register(TestSuiteRunner r)
        {
            RegisterModuleGraphTests(r);
            RegisterStartRouteTests(r);
            RegisterCultureExchangeTests(r);
            RegisterSettlementTests(r);
        }

        private static void RegisterModuleGraphTests(TestSuiteRunner r)
        {
            r.Add("p10 standard manifest has 25 modules and zero violations", delegate
            {
                var m = InheritanceModuleGraph.CreateStandardManifest();
                PureAssert.AreEqual(25, m.Count);
                var rep = InheritanceModuleGraph.Evaluate(m, new[] { InheritanceModuleGraph.BiotechPackageId, InheritanceModuleGraph.HarPackageId });
                PureAssert.IsFalse(rep.HasCycle);
                PureAssert.AreEqual(25, rep.LoadOrder.Count);
                PureAssert.AreEqual(0, rep.BoundaryViolations.Count);
                PureAssert.AreEqual(0, rep.MissingRequiredByModule.Count);
                PureAssert.AreEqual("inheritance.core", rep.LoadOrder[0]);
            });
            r.Add("p10 manifest missing HAR affects only species packs", delegate
            {
                var m = InheritanceModuleGraph.CreateStandardManifest();
                var rep = InheritanceModuleGraph.Evaluate(m, new[] { InheritanceModuleGraph.BiotechPackageId });
                PureAssert.AreEqual(6, rep.MissingRequiredByModule.Count);
                foreach (var kv in rep.MissingRequiredByModule)
                    PureAssert.IsTrue(kv.Key.StartsWith("inheritance.species.", StringComparison.Ordinal));
            });
            r.Add("p10 manifest missing Biotech affects genes, starts, and 6 species", delegate
            {
                var m = InheritanceModuleGraph.CreateStandardManifest();
                var rep = InheritanceModuleGraph.Evaluate(m, new[] { InheritanceModuleGraph.HarPackageId });
                PureAssert.AreEqual(8, rep.MissingRequiredByModule.Count);
                PureAssert.IsTrue(rep.MissingRequiredByModule.ContainsKey("inheritance.genes"));
                PureAssert.IsTrue(rep.MissingRequiredByModule.ContainsKey("inheritance.starts"));
            });
            r.Add("p10 architecture and arsenal work with core only", delegate
            {
                var subset = InheritanceModuleGraph.CreateStandardManifest()
                    .Where(x => x.PackageId == "inheritance.core" || x.PackageId.StartsWith("inheritance.architecture.", StringComparison.Ordinal) || x.PackageId.StartsWith("inheritance.arsenal.", StringComparison.Ordinal))
                    .ToArray();
                var rep = InheritanceModuleGraph.Evaluate(subset, new string[0]);
                PureAssert.AreEqual(0, rep.MissingRequiredByModule.Count);
                PureAssert.AreEqual(0, rep.BoundaryViolations.Count);
                PureAssert.AreEqual(13, rep.LoadOrder.Count);
            });
            r.Add("p10 graph detects Anomaly dependency in required, optional, and loadAfter", delegate
            {
                var defs = new[]
                {
                    new ModuleContractDefinition("inheritance.core", new[] { InheritanceModuleGraph.AnomalyPackageId }, null, null, false),
                    new ModuleContractDefinition("inheritance.world", new[] { "inheritance.core" }, new[] { InheritanceModuleGraph.AnomalyPackageId }, null, false),
                    new ModuleContractDefinition("inheritance.colony", new[] { "inheritance.core" }, null, new[] { InheritanceModuleGraph.AnomalyPackageId }, false)
                };
                var rep = InheritanceModuleGraph.Evaluate(defs, new[] { InheritanceModuleGraph.AnomalyPackageId });
                PureAssert.AreEqual(3, rep.BoundaryViolations.Count);
                PureAssert.IsTrue(rep.BoundaryViolations.All(v => v.EndsWith(":AnomalyDependency", StringComparison.Ordinal)));
            });
            r.Add("p10 graph detects HAR required by non-species module", delegate
            {
                var defs = new[]
                {
                    new ModuleContractDefinition("inheritance.core", null, null, null, false),
                    new ModuleContractDefinition("inheritance.genes", new[] { "inheritance.core", InheritanceModuleGraph.HarPackageId }, null, null, false)
                };
                var rep = InheritanceModuleGraph.Evaluate(defs, new[] { InheritanceModuleGraph.HarPackageId });
                PureAssert.IsTrue(rep.BoundaryViolations.Contains("inheritance.genes:HARRequired"));
            });
            r.Add("p10 graph detects genes/architecture/arsenal depending on species or world", delegate
            {
                var defs = new[]
                {
                    new ModuleContractDefinition("inheritance.core", null, null, null, false),
                    new ModuleContractDefinition("inheritance.world", new[] { "inheritance.core" }, null, null, false),
                    new ModuleContractDefinition("inheritance.species.forge", new[] { "inheritance.core", InheritanceModuleGraph.HarPackageId }, null, null, true),
                    new ModuleContractDefinition("inheritance.genes", new[] { "inheritance.core", "inheritance.species.forge" }, null, null, false),
                    new ModuleContractDefinition("inheritance.arsenal.forge", new[] { "inheritance.core", "inheritance.world", "inheritance.species.forge" }, null, null, false)
                };
                var rep = InheritanceModuleGraph.Evaluate(defs, new[] { InheritanceModuleGraph.HarPackageId });
                PureAssert.IsTrue(rep.BoundaryViolations.Contains("inheritance.genes:SpeciesRequired:inheritance.species.forge"));
                PureAssert.IsTrue(rep.BoundaryViolations.Contains("inheritance.arsenal.forge:WorldRequired"));
                PureAssert.IsTrue(rep.BoundaryViolations.Contains("inheritance.arsenal.forge:SpeciesRequired:inheritance.species.forge"));
            });
            r.Add("p10 graph detects dependency cycle", delegate
            {
                var defs = new[]
                {
                    new ModuleContractDefinition("mod.a", new[] { "mod.b" }, null, null, false),
                    new ModuleContractDefinition("mod.b", new[] { "mod.c" }, null, null, false),
                    new ModuleContractDefinition("mod.c", new[] { "mod.a" }, null, null, false)
                };
                var rep = InheritanceModuleGraph.Evaluate(defs, null);
                PureAssert.IsTrue(rep.HasCycle);
                PureAssert.IsTrue(rep.CyclePath.Count >= 4);
                PureAssert.AreEqual(0, rep.LoadOrder.Count);
            });
            r.Add("p10 graph rejects duplicate package IDs case-insensitively", delegate
            {
                var defs = new[]
                {
                    new ModuleContractDefinition("Inheritance.Core", null, null, null, false),
                    new ModuleContractDefinition("inheritance.core", null, null, null, false)
                };
                PureAssert.Throws<ArgumentException>(delegate { InheritanceModuleGraph.Evaluate(defs, null); });
            });
            r.Add("p10 graph deterministic load order honors LoadAfter", delegate
            {
                var defs = new[]
                {
                    new ModuleContractDefinition("mod.a", null, null, new[] { "mod.z" }, false),
                    new ModuleContractDefinition("mod.z", null, null, null, false)
                };
                var rep = InheritanceModuleGraph.Evaluate(defs, null);
                PureAssert.AreEqual("mod.z", rep.LoadOrder[0]);
                PureAssert.AreEqual("mod.a", rep.LoadOrder[1]);
            });
        }

        private static void RegisterStartRouteTests(TestSuiteRunner r)
        {
            r.Add("p10 standard eight starts structure and no human fallback", delegate
            {
                var routes = InheritanceStartRoutes.CreateStandardEight();
                PureAssert.AreEqual(8, routes.Count);
                for (int i = 0; i < 6; i++)
                {
                    PureAssert.AreEqual(3, routes[i].TotalColonists);
                    PureAssert.IsFalse(routes[i].AllowHumanFallback);
                }
                PureAssert.AreEqual("four-fires-one-home", routes[6].Id);
                PureAssert.AreEqual(8, routes[6].TotalColonists);
                PureAssert.AreEqual(4, routes[6].Roster.Count);
                PureAssert.IsFalse(routes[6].AllowHumanFallback);

                PureAssert.AreEqual("six-hands-home", routes[7].Id);
                PureAssert.AreEqual(6, routes[7].TotalColonists);
                PureAssert.AreEqual(6, routes[7].Roster.Count);
                PureAssert.IsFalse(routes[7].AllowHumanFallback);
            });
            r.Add("p10 start routes require exact species packs with no fallback", delegate
            {
                var routes = InheritanceStartRoutes.CreateStandardEight();
                var baseActive = new[]
                {
                    "inheritance.core", InheritanceModuleGraph.BiotechPackageId, InheritanceModuleGraph.HarPackageId,
                    "inheritance.settlement", "inheritance.starts", "inheritance.species.starmound"
                };
                var avail = InheritanceStartRoutes.Resolve(routes, baseActive);
                PureAssert.AreEqual(1, avail.Count(x => x.IsAvailable));
                PureAssert.AreEqual("starmound", avail.Single(x => x.IsAvailable).Route.Id);
                PureAssert.IsFalse(avail.Single(x => x.Route.Id == "four-fires-one-home").IsAvailable);
                PureAssert.AreEqual(3, avail.Single(x => x.Route.Id == "four-fires-one-home").MissingModules.Count);
            });
            r.Add("p10 four species unlocks four solo plus four-fires-one-home", delegate
            {
                var routes = InheritanceStartRoutes.CreateStandardEight();
                var active = new[]
                {
                    "inheritance.core", InheritanceModuleGraph.BiotechPackageId, InheritanceModuleGraph.HarPackageId,
                    "inheritance.settlement", "inheritance.starts",
                    "inheritance.species.starmound", "inheritance.species.irontree",
                    "inheritance.species.forge", "inheritance.species.whitecrown"
                };
                var avail = InheritanceStartRoutes.Resolve(routes, active);
                PureAssert.AreEqual(5, avail.Count(x => x.IsAvailable));
                PureAssert.IsTrue(avail.Single(x => x.Route.Id == "four-fires-one-home").IsAvailable);
                PureAssert.IsFalse(avail.Single(x => x.Route.Id == "six-hands-home").IsAvailable);
                PureAssert.AreEqual(2, avail.Single(x => x.Route.Id == "six-hands-home").MissingModules.Count);
            });
            r.Add("p10 all six species unlocks all eight starts", delegate
            {
                var routes = InheritanceStartRoutes.CreateStandardEight();
                var active = new List<string>
                {
                    "inheritance.core", InheritanceModuleGraph.BiotechPackageId, InheritanceModuleGraph.HarPackageId,
                    "inheritance.settlement", "inheritance.starts"
                };
                foreach (string c in new[] { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" })
                    active.Add("inheritance.species." + c);
                var avail = InheritanceStartRoutes.Resolve(routes, active);
                PureAssert.AreEqual(8, avail.Count(x => x.IsAvailable));
            });
            r.Add("p10 start roster rejects unknown culture or non-positive count", delegate
            {
                PureAssert.Throws<ArgumentException>(delegate { new StartRosterSlot("unknown", 1); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new StartRosterSlot("forge", 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new StartRosterSlot("forge", -2); });
            });
        }

        private static void RegisterCultureExchangeTests(TestSuiteRunner r)
        {
            r.Add("p10 standard tech items and exchange recipes counts and burdens", delegate
            {
                var items = CultureExchangeEngine.CreateStandardTechItems();
                var recipes = CultureExchangeEngine.CreateStandardExchangeRecipes();
                PureAssert.AreEqual(12, items.Count);
                PureAssert.AreEqual(6, recipes.Count);
                foreach (var rec in recipes)
                {
                    PureAssert.IsFalse(string.IsNullOrWhiteSpace(rec.BurdenTag));
                    PureAssert.IsFalse(string.IsNullOrWhiteSpace(rec.PurposeTag));
                    PureAssert.AreNotEqual(rec.CultureA, rec.CultureB);
                }
            });
            r.Add("p10 trade path allows any species and culture without research", delegate
            {
                var engine = new CultureExchangeEngine();
                var pawn = new PawnTechContext("human", "vanilla-outsider", "standard", null, null, null, null);
                var res = engine.CanUsePurchasedItem("forge-equipment", pawn, new[] { "inheritance.arsenal.forge" });
                PureAssert.IsTrue(res.Allowed);
                PureAssert.AreEqual(TechAcquisitionPath.TradeCompletedItem, res.Path);
                PureAssert.IsNull(res.ReasonCode);
            });
            r.Add("p10 trade path rejects missing culture pack", delegate
            {
                var engine = new CultureExchangeEngine();
                var pawn = new PawnTechContext("human", "forge", "standard", null, null, null, null);
                var res = engine.CanUsePurchasedItem("forge-equipment", pawn, new[] { "inheritance.core" });
                PureAssert.IsFalse(res.Allowed);
                PureAssert.AreEqual("MissingCulturePack", res.ReasonCode);
            });
            r.Add("p10 trade path rejects incompatible body and provides alternative guidance", delegate
            {
                var engine = new CultureExchangeEngine();
                var pawn = new PawnTechContext("starmound", "starmound", "oversized", null, null, null, null);
                var res = engine.CanUsePurchasedItem("forge-equipment", pawn, new[] { "inheritance.arsenal.forge" });
                PureAssert.IsFalse(res.Allowed);
                PureAssert.AreEqual("BodyIncompatible", res.ReasonCode);
                PureAssert.IsNotNull(res.AlternativeGuidance);
            });
            r.Add("p10 research and craft path checks all four gates in order without species restriction", delegate
            {
                var engine = new CultureExchangeEngine();
                var active = new[] { "inheritance.arsenal.skymark" };
                var pawn = new PawnTechContext("human", "outsider", "standard", null, null, null, null);
                PureAssert.AreEqual("MissingBasicResearch", engine.CanResearchAndCraft("skymark-equipment", pawn, active).ReasonCode);

                pawn.UnlockedResearchIds = new[] { "skymark_basics" };
                PureAssert.AreEqual("MissingBlueprint", engine.CanResearchAndCraft("skymark-equipment", pawn, active).ReasonCode);

                pawn.OwnedBlueprintIds = new[] { "skymark-equipment-plan" };
                PureAssert.AreEqual("MissingWorkbench", engine.CanResearchAndCraft("skymark-equipment", pawn, active).ReasonCode);

                pawn.AvailableWorkbenches = new[] { "smithy" };
                PureAssert.AreEqual("MissingMaterial", engine.CanResearchAndCraft("skymark-equipment", pawn, active).ReasonCode);

                pawn.AvailableMaterials = new[] { "metal" };
                var ok = engine.CanResearchAndCraft("skymark-equipment", pawn, active);
                PureAssert.IsTrue(ok.Allowed);
                PureAssert.AreEqual(TechAcquisitionPath.ResearchAndCraft, ok.Path);
            });
            r.Add("p10 exchange recipes appear only when both culture packs and exchange are active", delegate
            {
                var engine = new CultureExchangeEngine();
                PureAssert.AreEqual(0, engine.ResolveAvailableExchangeRecipes(new[] { "inheritance.exchange", "inheritance.architecture.starmound" }).Count);
                var one = engine.ResolveAvailableExchangeRecipes(new[] { "inheritance.exchange", "inheritance.architecture.starmound", "inheritance.architecture.irontree" });
                PureAssert.AreEqual(1, one.Count);
                PureAssert.AreEqual("repair-barricade", one[0].Id);
            });
            r.Add("p10 exchange recipe rejects same culture or empty burden", delegate
            {
                PureAssert.Throws<ArgumentException>(delegate
                {
                    new ExchangeRecipeDefinition("bad", "x", "x", "forge", "forge", new[] { "inheritance.exchange", "inheritance.arsenal.forge" }, "p", "b");
                });
                PureAssert.Throws<ArgumentException>(delegate
                {
                    new ExchangeRecipeDefinition("bad2", "x", "x", "forge", "skymark", new[] { "inheritance.exchange", "inheritance.arsenal.forge", "inheritance.arsenal.skymark" }, "p", " ");
                });
            });
        }

        private static void RegisterSettlementTests(TestSuiteRunner r)
        {
            r.Add("p10 settlement achieved when all thresholds met", delegate
            {
                var s = new SettlementConditionSnapshot(3, 5.0f, true, true, 10, 0, false);
                var res = SettlementProgressEvaluator.Evaluate(s);
                PureAssert.IsTrue(res.Achieved);
                PureAssert.AreEqual(0, res.UnmetRequirements.Count);
            });
            r.Add("p10 settlement reports each unmet condition accurately", delegate
            {
                var s = new SettlementConditionSnapshot(2, 4.9f, false, false, 9, 1, true);
                var res = SettlementProgressEvaluator.Evaluate(s);
                PureAssert.IsFalse(res.Achieved);
                PureAssert.AreEqual(7, res.UnmetRequirements.Count);
                PureAssert.IsTrue(res.UnmetRequirements.Contains("ColonistCount"));
                PureAssert.IsTrue(res.UnmetRequirements.Contains("FoodDaysReserve"));
                PureAssert.IsTrue(res.UnmetRequirements.Contains("ShelterForAll"));
                PureAssert.IsTrue(res.UnmetRequirements.Contains("MedicalBed"));
                PureAssert.IsTrue(res.UnmetRequirements.Contains("StableDaysHeld"));
                PureAssert.IsTrue(res.UnmetRequirements.Contains("ActiveCriticalInjuries"));
                PureAssert.IsTrue(res.UnmetRequirements.Contains("ActiveHostileRaid"));
            });
            r.Add("p10 settlement rejects negative or non-finite values", delegate
            {
                PureAssert.Throws<ArgumentNullException>(delegate { SettlementProgressEvaluator.Evaluate(null); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { SettlementProgressEvaluator.Evaluate(new SettlementConditionSnapshot(-1, 5f, true, true, 10, 0, false)); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { SettlementProgressEvaluator.Evaluate(new SettlementConditionSnapshot(3, float.NaN, true, true, 10, 0, false)); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { SettlementProgressEvaluator.Evaluate(new SettlementConditionSnapshot(3, float.PositiveInfinity, true, true, 10, 0, false)); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { SettlementProgressEvaluator.Evaluate(new SettlementConditionSnapshot(3, 5f, true, true, 10, 0, false), -1); });
            });
        }
    }
}
