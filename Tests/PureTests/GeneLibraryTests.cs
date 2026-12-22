using System;
using System.Collections.Generic;
using System.Linq;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class GeneLibraryTests
    {
        private const string A = "INH_Gene_A", B = "INH_Gene_B", C = "INH_Gene_C";
        private static GeneDefinition Def(string name, int metabolism = 0, int complexity = 1, string group = null, string prerequisite = null, string effect = null, bool extractable = true, bool heritable = true, GeneTier tier = GeneTier.Base, string tradeoff = null, string culture = "forge", string ja = "ja", string en = "en")
        { return new GeneDefinition(name, culture, tier, GeneCategory.BodyFrame, ja, en, metabolism, complexity, group, prerequisite, effect, tradeoff, extractable, heritable); }
        private static GeneLibraryEngine Engine(params GeneDefinition[] genes) { return new GeneLibraryEngine(genes); }
        private static PawnGeneEntry E(string name, GeneLayer layer = GeneLayer.Endo) { return new PawnGeneEntry(name, layer); }
        private static PawnGeneEntry[] Entries(params PawnGeneEntry[] entries) { return entries; }
        private static void Rejected(GeneOperationResult result, string code, PawnGeneEntry[] original)
        {
            PureAssert.IsFalse(result.Succeeded); PureAssert.IsFalse(result.ConsumedInput); PureAssert.AreEqual(code, result.RejectionCode);
            PureAssert.AreEqual(original.Length, result.UpdatedEntries.Count);
            for (int i = 0; i < original.Length; i++) { PureAssert.AreEqual(original[i].DefName, result.UpdatedEntries[i].DefName); PureAssert.AreEqual(original[i].Layer, result.UpdatedEntries[i].Layer); }
        }
        private static void Invalid(params GeneDefinition[] defs) { PureAssert.Throws<ArgumentException>(delegate { GeneLibraryEngine.ValidateCatalog(defs); }); }
        public static void Register(TestSuiteRunner r)
        {
            Catalog(r); InvalidCatalog(r); Evaluation(r); Extraction(r); Implantation(r); Inheritance(r);
        }
        private static void Catalog(TestSuiteRunner r)
        {
            r.Add("gene catalog count", delegate { PureAssert.AreEqual(48, InheritanceGeneCatalog.CreateInitial48().Count); });
            foreach (string culture in new string[] { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" })
            {
                string c = culture;
                r.Add("gene catalog culture " + c, delegate { var genes = new GeneLibraryEngine(InheritanceGeneCatalog.CreateInitial48()).GetByCulture(c); PureAssert.AreEqual(8, genes.Count); PureAssert.AreEqual(4, genes.Count(g => g.Tier == GeneTier.Base)); PureAssert.AreEqual(4, genes.Count(g => g.Tier == GeneTier.Improved)); PureAssert.AreEqual(4, genes.Select(g => g.Category).Distinct().Count()); });
            }
            r.Add("gene catalog names unique and prefixed", delegate { var g = InheritanceGeneCatalog.CreateInitial48(); PureAssert.IsTrue(g.All(x => x.DefName.StartsWith("INH_Gene_", StringComparison.Ordinal))); PureAssert.AreEqual(48, g.Select(x => x.DefName).Distinct().Count()); });
            r.Add("gene catalog improved tradeoff", delegate { PureAssert.IsTrue(InheritanceGeneCatalog.CreateInitial48().Where(x => x.Tier == GeneTier.Improved).All(x => x.MetabolicEfficiency < 0 || !string.IsNullOrWhiteSpace(x.TradeoffTag))); });
            r.Add("gene catalog prerequisite graph", delegate { var g = InheritanceGeneCatalog.CreateInitial48(); GeneLibraryEngine.ValidateCatalog(g); var names = new HashSet<string>(g.Select(x => x.DefName)); PureAssert.IsTrue(g.All(x => x.PrerequisiteGeneDefName == null || names.Contains(x.PrerequisiteGeneDefName))); });
            r.Add("gene catalog Japanese names", delegate { PureAssert.IsTrue(InheritanceGeneCatalog.CreateInitial48().All(x => !string.IsNullOrWhiteSpace(x.DisplayNameJa))); });
            r.Add("gene catalog English names", delegate { PureAssert.IsTrue(InheritanceGeneCatalog.CreateInitial48().All(x => !string.IsNullOrWhiteSpace(x.DisplayNameEn))); });
            r.Add("gene catalog get known", delegate { var e = new GeneLibraryEngine(InheritanceGeneCatalog.CreateInitial48()); PureAssert.AreEqual(e.AllDefinitions[0], e.GetDefinition(e.AllDefinitions[0].DefName)); });
            r.Add("gene catalog get unknown", delegate { PureAssert.IsNull(Engine(Def(A)).GetDefinition(B)); });
            r.Add("gene catalog unknown culture", delegate { PureAssert.AreEqual(0, Engine(Def(A)).GetByCulture("unknown").Count); });
        }
        private static void InvalidCatalog(TestSuiteRunner r)
        {
            r.Add("gene invalid null catalog", delegate { PureAssert.Throws<ArgumentNullException>(delegate { GeneLibraryEngine.ValidateCatalog(null); }); });
            r.Add("gene invalid empty catalog", delegate { Invalid(); });
            r.Add("gene invalid null item", delegate { Invalid((GeneDefinition)null); });
            r.Add("gene invalid duplicate", delegate { Invalid(Def(A), Def(A)); });
            foreach (string name in new string[] { "Bad", " " + A, A + " ", A + "\n", A + "\t" }) { string n = name; r.Add("gene invalid token " + name.Replace("\n", "newline").Replace("\t", "tab"), delegate { Invalid(Def(n)); }); }
            r.Add("gene invalid culture", delegate { Invalid(Def(A, culture: "unknown")); });
            foreach (int value in new int[] { -6, 6 }) { int v = value; r.Add("gene invalid metabolism " + v, delegate { Invalid(Def(A, metabolism: v)); }); }
            foreach (int value in new int[] { 0, 7 }) { int v = value; r.Add("gene invalid complexity " + v, delegate { Invalid(Def(A, complexity: v)); }); }
            r.Add("gene invalid Japanese name", delegate { Invalid(Def(A, ja: " ")); });
            r.Add("gene invalid English name", delegate { Invalid(Def(A, en: "")); });
            r.Add("gene invalid improved without cost", delegate { Invalid(Def(A, tier: GeneTier.Improved)); });
            r.Add("gene invalid missing prerequisite", delegate { Invalid(Def(A, prerequisite: B)); });
            r.Add("gene invalid self cycle", delegate { Invalid(Def(A, prerequisite: A)); });
            r.Add("gene invalid two cycle", delegate { Invalid(Def(A, prerequisite: B), Def(B, prerequisite: A)); });
            r.Add("gene invalid three cycle", delegate { Invalid(Def(A, prerequisite: B), Def(B, prerequisite: C), Def(C, prerequisite: A)); });
        }
        private static void Evaluation(TestSuiteRunner r)
        {
            r.Add("gene evaluate empty", delegate { var s = Engine(Def(A)).Evaluate(Entries()); PureAssert.AreEqual(0, s.ActiveGenes.Count); PureAssert.AreEqual(0, s.TotalMetabolicEfficiency); PureAssert.AreEqual(1f, s.FoodConsumptionMultiplier); });
            foreach (GeneLayer layer in new GeneLayer[] { GeneLayer.Endo, GeneLayer.Xeno }) { GeneLayer l = layer; r.Add("gene evaluate single " + l, delegate { var s = Engine(Def(A, -2, 3)).Evaluate(Entries(E(A, l))); PureAssert.AreEqual(l, s.ActiveGenes[0].Layer); PureAssert.AreEqual(-2, s.TotalMetabolicEfficiency); PureAssert.AreEqual(3, s.TotalComplexity); }); }
            r.Add("gene xeno suppresses endo", delegate { var s = Engine(Def(A, group: "g"), Def(B, group: "g")).Evaluate(Entries(E(A), E(B, GeneLayer.Xeno))); PureAssert.AreEqual(B, s.ActiveGenes[0].DefName); PureAssert.AreEqual(A, s.SuppressedGenes[0].DefName); });
            foreach (GeneLayer layer in new GeneLayer[] { GeneLayer.Endo, GeneLayer.Xeno }) { GeneLayer l = layer; r.Add("gene first wins group " + l, delegate { var s = Engine(Def(A, group: "g"), Def(B, group: "g")).Evaluate(Entries(E(A, l), E(B, l))); PureAssert.AreEqual(A, s.ActiveGenes[0].DefName); PureAssert.AreEqual(B, s.SuppressedGenes[0].DefName); }); }
            r.Add("gene identical xeno wins without group", delegate { var s = Engine(Def(A)).Evaluate(Entries(E(A), E(A, GeneLayer.Xeno))); PureAssert.AreEqual(GeneLayer.Xeno, s.ActiveGenes[0].Layer); PureAssert.AreEqual(GeneLayer.Endo, s.SuppressedGenes[0].Layer); });
            foreach (GeneLayer layer in new GeneLayer[] { GeneLayer.Endo, GeneLayer.Xeno }) { GeneLayer l = layer; r.Add("gene duplicate layer rejected " + l, delegate { PureAssert.Throws<ArgumentException>(delegate { Engine(Def(A)).Evaluate(Entries(E(A, l), E(A, l))); }); }); }
            r.Add("gene unknown entry rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { Engine(Def(A)).Evaluate(Entries(E(B))); }); });
            r.Add("gene suppressed excluded from totals and double count", delegate { var species = new SpeciesGeneConstraint("species", new string[] { "old" }); var s = Engine(Def(A, -5, 6, "g", effect: "old"), Def(B, 2, 2, "g")).Evaluate(Entries(E(A), E(B, GeneLayer.Xeno)), species); PureAssert.AreEqual(2, s.TotalMetabolicEfficiency); PureAssert.AreEqual(2, s.TotalComplexity); PureAssert.AreEqual(0, s.DoubleCountedGeneDefs.Count); });
            float[] multipliers = { 2.25f, 2f, 1.75f, 1.5f, 1.25f, 1f, .9f, .8f, .7f, .6f, .5f };
            for (int i = -5; i <= 5; i++) { int n = i; float expected = multipliers[i + 5]; r.Add("gene metabolic table " + n, delegate { var s = Engine(Def(A, n)).Evaluate(Entries(E(A))); PureAssert.AreEqual(expected, s.FoodConsumptionMultiplier); PureAssert.AreEqual(n, s.EffectiveMetabolicEfficiency); PureAssert.IsFalse(s.ExceedsMetabolicFloor); }); }
            foreach (int value in new int[] { -6, -10, 6, 10 }) { int n = value; r.Add("gene metabolic clamp " + n, delegate { int part = n < 0 ? -5 : 5; var s = Engine(Def(A, part), Def(B, n - part)).Evaluate(Entries(E(A), E(B))); PureAssert.AreEqual(n, s.TotalMetabolicEfficiency); PureAssert.AreEqual(part, s.EffectiveMetabolicEfficiency); PureAssert.AreEqual(n < 0, s.ExceedsMetabolicFloor); PureAssert.AreEqual(n < 0 ? 2.25f : .5f, s.FoodConsumptionMultiplier); }); }
            r.Add("gene species double count", delegate { var s = Engine(Def(A, effect: "effect")).Evaluate(Entries(E(A)), new SpeciesGeneConstraint("s", new string[] { "effect" })); PureAssert.AreEqual(A, s.DoubleCountedGeneDefs.Single()); });
            r.Add("gene blacklist whitelist conflict", delegate { PureAssert.Throws<ArgumentException>(delegate { new SpeciesGeneConstraint("s", null, new string[] { A }, new string[] { A }); }); });
        }
        private static void Extraction(TestSuiteRunner r)
        {
            foreach (GeneLayer layer in new GeneLayer[] { GeneLayer.Endo, GeneLayer.Xeno }) { GeneLayer l = layer; r.Add("gene extract " + l, delegate { var a = Entries(E(A, l)); var result = Engine(Def(A)).TryExtract(a, A); PureAssert.IsTrue(result.Succeeded); PureAssert.IsFalse(result.ConsumedInput); PureAssert.AreEqual(0, result.UpdatedEntries.Count); PureAssert.AreEqual(1, a.Length); }); r.Add("gene extract preferred " + l, delegate { var a = Entries(E(A, l)); PureAssert.IsTrue(Engine(Def(A)).TryExtract(a, A, l).Succeeded); }); r.Add("gene extract wrong preferred " + l, delegate { var a = Entries(E(A, l)); Rejected(Engine(Def(A)).TryExtract(a, A, l == GeneLayer.Endo ? GeneLayer.Xeno : GeneLayer.Endo), "GeneNotPresent", a); }); }
            r.Add("gene extract nonextractable", delegate { var a = Entries(E(A)); Rejected(Engine(Def(A, extractable: false)).TryExtract(a, A), "NotExtractable", a); });
            r.Add("gene extract absent", delegate { var a = Entries(E(A)); Rejected(Engine(Def(A), Def(B)).TryExtract(a, B), "GeneNotPresent", a); });
            r.Add("gene extract unknown", delegate { var a = Entries(E(A)); Rejected(Engine(Def(A)).TryExtract(a, B), "UnknownGene", a); });
            r.Add("gene extract preferred selects layer", delegate { var a = Entries(E(A), E(A, GeneLayer.Xeno)); var result = Engine(Def(A)).TryExtract(a, A, GeneLayer.Xeno); PureAssert.IsTrue(result.Succeeded); PureAssert.AreEqual(GeneLayer.Endo, result.UpdatedEntries.Single().Layer); PureAssert.AreEqual(2, a.Length); });
        }
        private static void Implantation(TestSuiteRunner r)
        {
            foreach (GeneLayer layer in new GeneLayer[] { GeneLayer.Endo, GeneLayer.Xeno }) { GeneLayer l = layer; r.Add("gene implant " + l, delegate { var a = Entries(); var result = Engine(Def(A)).TryImplant(a, A, l); PureAssert.IsTrue(result.Succeeded); PureAssert.IsTrue(result.ConsumedInput); PureAssert.AreEqual(l, result.UpdatedEntries.Single().Layer); PureAssert.AreEqual(0, a.Length); }); }
            r.Add("gene implant improved with prerequisite", delegate { var e = Engine(Def(A), Def(B, -1, prerequisite: A, tier: GeneTier.Improved)); var result = e.TryImplant(Entries(E(A)), B, GeneLayer.Endo); PureAssert.IsTrue(result.Succeeded); PureAssert.IsTrue(result.ConsumedInput); });
            r.Add("gene implant xeno suppresses endo", delegate { var result = Engine(Def(A, group: "g"), Def(B, group: "g")).TryImplant(Entries(E(A)), B, GeneLayer.Xeno); PureAssert.IsTrue(result.Succeeded); PureAssert.AreEqual(A, result.ResolvedState.SuppressedGenes.Single().DefName); });
            r.Add("gene implant unknown", delegate { var a = Entries(E(A)); Rejected(Engine(Def(A)).TryImplant(a, B, GeneLayer.Endo), "UnknownGene", a); });
            r.Add("gene implant blacklisted", delegate { var a = Entries(E(A)); Rejected(Engine(Def(A), Def(B)).TryImplant(a, B, GeneLayer.Endo, new SpeciesGeneConstraint("s", null, new string[] { B })), "SpeciesBlacklisted", a); });
            foreach (GeneLayer layer in new GeneLayer[] { GeneLayer.Endo, GeneLayer.Xeno }) { GeneLayer l = layer; r.Add("gene implant already present " + l, delegate { var a = Entries(E(A, l)); Rejected(Engine(Def(A)).TryImplant(a, A, l), "AlreadyPresentInLayer", a); }); }
            r.Add("gene implant missing prerequisite", delegate { var a = Entries(); Rejected(Engine(Def(A), Def(B, prerequisite: A)).TryImplant(a, B, GeneLayer.Endo), "MissingPrerequisite", a); });
            r.Add("gene implant suppressed prerequisite", delegate { var a = Entries(E(A), E(C, GeneLayer.Xeno)); Rejected(Engine(Def(A, group: "g"), Def(B, prerequisite: A), Def(C, group: "g")).TryImplant(a, B, GeneLayer.Endo), "MissingPrerequisite", a); });
            r.Add("gene implant species double count rejected", delegate { var a = Entries(); Rejected(Engine(Def(A, effect: "effect")).TryImplant(a, A, GeneLayer.Endo, new SpeciesGeneConstraint("s", new string[] { "effect" })), "DoubleCountedWithSpeciesBaseline", a); });
            r.Add("gene implant floor rejected", delegate { var a = Entries(E(A)); Rejected(Engine(Def(A, -5), Def(B, -1)).TryImplant(a, B, GeneLayer.Endo), "MetabolicFloorExceeded", a); });
            r.Add("gene implant double count allowed", delegate { var result = Engine(Def(A, effect: "effect")).TryImplant(Entries(), A, GeneLayer.Endo, new SpeciesGeneConstraint("s", new string[] { "effect" }), false); PureAssert.IsTrue(result.Succeeded); PureAssert.IsTrue(result.ConsumedInput); PureAssert.AreEqual(A, result.ResolvedState.DoubleCountedGeneDefs.Single()); });
            r.Add("gene implant floor allowed", delegate { var result = Engine(Def(A, -5), Def(B, -1)).TryImplant(Entries(E(A)), B, GeneLayer.Endo, null, true, false); PureAssert.IsTrue(result.Succeeded); PureAssert.IsTrue(result.ConsumedInput); PureAssert.IsTrue(result.ResolvedState.ExceedsMetabolicFloor); });
            r.Add("gene implant floor exact boundary", delegate { var result = Engine(Def(A, -5)).TryImplant(Entries(), A, GeneLayer.Endo); PureAssert.IsTrue(result.Succeeded); PureAssert.IsFalse(result.ResolvedState.ExceedsMetabolicFloor); });
            r.Add("gene implant other layer permitted", delegate { var result = Engine(Def(A)).TryImplant(Entries(E(A)), A, GeneLayer.Xeno); PureAssert.IsTrue(result.Succeeded); PureAssert.AreEqual(GeneLayer.Xeno, result.ResolvedState.ActiveGenes.Single().Layer); });
            r.Add("gene implant whitelist does not blacklist others", delegate { var result = Engine(Def(A), Def(B)).TryImplant(Entries(), B, GeneLayer.Endo, new SpeciesGeneConstraint("s", null, null, new string[] { A })); PureAssert.IsTrue(result.Succeeded); });
        }
        private static void Inheritance(TestSuiteRunner r)
        {
            r.Add("gene inheritance common always", delegate { var e = Engine(Def(A)); for (int i = 0; i < 50; i++) PureAssert.AreEqual(A, e.ComputeOffspringEndoGenes(Entries(E(A)), Entries(E(A)), "seed" + i).Single().DefName); });
            r.Add("gene inheritance excludes xeno", delegate { PureAssert.AreEqual(0, Engine(Def(A)).ComputeOffspringEndoGenes(Entries(E(A, GeneLayer.Xeno)), Entries(E(A, GeneLayer.Xeno)), "seed").Count); });
            r.Add("gene inheritance excludes nonheritable", delegate { PureAssert.AreEqual(0, Engine(Def(A, heritable: false)).ComputeOffspringEndoGenes(Entries(E(A)), Entries(E(A)), "seed").Count); });
            r.Add("gene inheritance deterministic", delegate { var e = Engine(Def(A), Def(B), Def(C)); var a = Entries(E(A), E(B), E(C)); string first = string.Join(",", e.ComputeOffspringEndoGenes(a, Entries(), "seed").Select(x => x.DefName).ToArray()); for (int i = 0; i < 10; i++) PureAssert.AreEqual(first, string.Join(",", e.ComputeOffspringEndoGenes(a, Entries(), "seed").Select(x => x.DefName).ToArray())); });
            r.Add("gene inheritance varies across seeds", delegate { var e = Engine(Def(A)); int count = 0; for (int i = 0; i < 100; i++) count += e.ComputeOffspringEndoGenes(Entries(E(A)), Entries(), "seed" + i).Count; PureAssert.IsTrue(count > 0 && count < 100); });
            r.Add("gene inheritance parent A empty", delegate { var e = Engine(Def(A)); for (int i = 0; i < 10; i++) PureAssert.AreEqual(e.ComputeOffspringEndoGenes(Entries(E(A)), Entries(), "seed" + i).Count, e.ComputeOffspringEndoGenes(Entries(), Entries(E(A)), "seed" + i).Count); });
            r.Add("gene inheritance both empty", delegate { PureAssert.AreEqual(0, Engine(Def(A)).ComputeOffspringEndoGenes(Entries(), Entries(), "seed").Count); });
            r.Add("gene inheritance null seed", delegate { PureAssert.Throws<ArgumentNullException>(delegate { Engine(Def(A)).ComputeOffspringEndoGenes(Entries(), Entries(), null); }); });
            foreach (string seed in new string[] { "", " ", " seed", "seed ", "seed\nvalue" }) { string s = seed; r.Add("gene inheritance invalid seed " + seed.Replace("\n", "newline"), delegate { PureAssert.Throws<ArgumentException>(delegate { Engine(Def(A)).ComputeOffspringEndoGenes(Entries(), Entries(), s); }); }); }
            r.Add("gene inheritance sorted unique endo", delegate { var e = Engine(Def(A), Def(B), Def(C)); var a = Entries(E(C), E(A), E(B)); var result = e.ComputeOffspringEndoGenes(a, a, "seed"); PureAssert.AreEqual("INH_Gene_A,INH_Gene_B,INH_Gene_C", string.Join(",", result.Select(x => x.DefName).ToArray())); PureAssert.IsTrue(result.All(x => x.Layer == GeneLayer.Endo)); });
        }
    }
}
