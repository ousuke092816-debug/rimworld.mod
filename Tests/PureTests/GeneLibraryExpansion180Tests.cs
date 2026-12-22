using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class GeneLibraryExpansion180Tests
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static GeneLibraryEngine Engine() { return InheritanceGeneExpansion180.CreateEngine180(); }
        private static GeneDefinition Def(string name, string prerequisite)
        { return new GeneDefinition("INH_Gene_" + name, "forge", GeneTier.Base, GeneCategory.BodyFrame, "ja", "en", 0, 1, null, prerequisite == null ? null : "INH_Gene_" + prerequisite, null, null, true, true); }
        private static void CheckXml(string culture, GeneTier? tier, int count)
        {
            var genes = Engine().AllDefinitions.Where(g => (culture == null || g.CultureKey == culture) && (!tier.HasValue || g.Tier == tier.Value)).OrderBy(g => g.DefName, StringComparer.Ordinal).ToArray();
            var parsed = GeneDefXmlExporter.ParseAndVerifyGeneDefsXml(GeneDefXmlExporter.ExportGeneDefsXml(Engine().AllDefinitions, culture, tier));
            PureAssert.AreEqual(count, genes.Length); PureAssert.AreEqual(count, parsed.Count);
            for (int i = 0; i < count; i++)
            {
                var g = genes[i]; var p = parsed[i];
                PureAssert.AreEqual(g.DefName, p.DefName); PureAssert.AreEqual(g.DisplayNameEn, p.Label);
                PureAssert.AreEqual("INH_" + g.Category, p.DisplayCategory); PureAssert.AreEqual(g.MetabolicEfficiency, p.BiostatMet);
                PureAssert.AreEqual(g.Complexity, p.BiostatCpx); PureAssert.AreEqual(g.ExclusionGroup, p.ExclusionTag);
                PureAssert.AreEqual(g.PrerequisiteGeneDefName, p.PrerequisiteDefName); PureAssert.AreEqual(g.Extractable, p.CanGenerateInGeneSet); PureAssert.AreEqual(g.Heritable, p.PassOnDirectly);
            }
        }
        public static void Register(TestSuiteRunner r) { Catalog(r); Xenotypes(r); Balance(r); Species(r); }
        private static void Catalog(TestSuiteRunner r)
        {
            r.Add("180 expansion count", delegate { PureAssert.AreEqual(72, InheritanceGeneExpansion180.CreateExpansion72().Count); });
            r.Add("180 expansion disjoint from 108", delegate { PureAssert.AreEqual(0, InheritanceGeneExpansion180.CreateExpansion72().Select(g => g.DefName).Intersect(InheritanceGeneExpansion108.CreateCombined108().Select(g => g.DefName)).Count()); });
            r.Add("180 combined unique", delegate { var g = InheritanceGeneExpansion180.CreateCombined180(); PureAssert.AreEqual(180, g.Count); PureAssert.AreEqual(180, g.Select(x => x.DefName).Distinct().Count()); });
            r.Add("180 engine construction", delegate { PureAssert.AreEqual(180, Engine().AllDefinitions.Count); });
            foreach (string culture in Cultures)
            {
                string c = culture;
                r.Add("180 expansion culture " + c, delegate { var g = InheritanceGeneExpansion180.CreateExpansion72().Where(x => x.CultureKey == c).ToArray(); PureAssert.AreEqual(12, g.Length); PureAssert.AreEqual(4, g.Count(x => x.Tier == GeneTier.Base)); PureAssert.AreEqual(8, g.Count(x => x.Tier == GeneTier.Improved)); foreach (GeneCategory category in Enum.GetValues(typeof(GeneCategory))) PureAssert.AreEqual(3, g.Count(x => x.Category == category)); });
                r.Add("180 combined culture " + c, delegate { var g = Engine().GetByCulture(c); PureAssert.AreEqual(30, g.Count); PureAssert.AreEqual(12, g.Count(x => x.Tier == GeneTier.Base)); PureAssert.AreEqual(18, g.Count(x => x.Tier == GeneTier.Improved)); });
                r.Add("180 XML culture " + c, delegate { CheckXml(c, null, 30); });
            }
            r.Add("180 XML complete fields", delegate { CheckXml(null, null, 180); });
            r.Add("180 XML base", delegate { CheckXml(null, GeneTier.Base, 72); });
            r.Add("180 XML improved", delegate { CheckXml(null, GeneTier.Improved, 108); });
            r.Add("180 XML deterministic", delegate { var g = Engine().AllDefinitions; PureAssert.AreEqual(GeneDefXmlExporter.ExportGeneDefsXml(g), GeneDefXmlExporter.ExportGeneDefsXml(g.Reverse())); });
            r.Add("180 XML no HAR nodes", delegate { var d = new XmlDocument(); d.LoadXml(GeneDefXmlExporter.ExportGeneDefsXml(Engine().AllDefinitions)); foreach (string n in new[] { "alienRace", "raceRestriction", "geneList" }) PureAssert.AreEqual(0, d.GetElementsByTagName(n).Count); });
            r.Add("180 XML comments safe", delegate { var d = new XmlDocument(); d.LoadXml(GeneDefXmlExporter.ExportGeneDefsXml(Engine().AllDefinitions)); var comments = d.SelectNodes("/Defs/comment()"); PureAssert.AreEqual(180, comments.Count); foreach (XmlNode n in comments) PureAssert.IsFalse(n.Value.Contains("--") || n.Value.EndsWith("-", StringComparison.Ordinal)); });
            r.Add("180 XML unsafe comments rejected", delegate { var g = new GeneDefinition("INH_Gene_BadComment", "forge", GeneTier.Base, GeneCategory.BodyFrame, "ja", "en", 0, 1, null, null, "bad--comment", null, true, true); PureAssert.Throws<InvalidOperationException>(delegate { GeneDefXmlExporter.ExportGeneDefsXml(new[] { g }); }); });
            r.Add("180 translations parity", delegate { var g = Engine().AllDefinitions; string en = GeneDefXmlExporter.ExportKeyedTranslationsXml(g, false), ja = GeneDefXmlExporter.ExportKeyedTranslationsXml(g, true); PureAssert.AreEqual(360, GeneDefXmlExporter.VerifyKeyedTranslationsXml(en).Count); PureAssert.AreEqual(360, GeneDefXmlExporter.VerifyKeyedTranslationsXml(ja).Count); GeneDefXmlExporter.VerifyTranslationParity(en, ja); });
        }
        private static void Xenotypes(TestSuiteRunner r)
        {
            string[] specialists = { "INH_Xeno_FortressArtificer", "INH_Xeno_BioPurifier", "INH_Xeno_HorizonPathfinder", "INH_Xeno_SphereArbiter" };
            r.Add("180 xenotypes count and membership", delegate { var x = InheritanceGeneExpansion180.CreateStandardTwelveXenotypes(); PureAssert.AreEqual(12, x.Count); PureAssert.AreEqual(12, x.Select(t => t.DefName).Distinct().Count()); PureAssert.IsTrue(InheritanceGeneExpansion108.CreateStandardEightXenotypes().Select(t => t.DefName).Concat(specialists).OrderBy(n => n, StringComparer.Ordinal).SequenceEqual(x.Select(t => t.DefName).OrderBy(n => n, StringComparer.Ordinal))); });
            r.Add("180 xenotypes validate", delegate { InheritanceGeneExpansion108.ValidateXenotypes(InheritanceGeneExpansion180.CreateStandardTwelveXenotypes(), Engine()); });
            foreach (var item in InheritanceGeneExpansion180.CreateStandardTwelveXenotypes())
            {
                var t = item;
                r.Add("180 xenotype evaluation " + t.DefName, delegate { var state = Engine().Evaluate(t.GeneDefNames.Select(n => new PawnGeneEntry(n, t.Inheritable ? GeneLayer.Endo : GeneLayer.Xeno))); PureAssert.AreEqual(0, state.SuppressedGenes.Count); PureAssert.IsFalse(state.ExceedsMetabolicFloor); });
            }
            foreach (string name in specialists)
            {
                string n = name;
                r.Add("180 specialist properties " + n, delegate { var t = InheritanceGeneExpansion180.CreateStandardTwelveXenotypes().Single(x => x.DefName == n); var added = new HashSet<string>(InheritanceGeneExpansion180.CreateExpansion72().Select(g => g.DefName)); PureAssert.IsFalse(t.Inheritable); PureAssert.AreEqual("common", t.CultureKey); PureAssert.IsTrue(t.GeneDefNames.Any(g => added.Contains(g))); });
            }
            r.Add("180 xenotype XML deterministic", delegate { var t = InheritanceGeneExpansion180.CreateStandardTwelveXenotypes(); PureAssert.AreEqual(InheritanceGeneExpansion108.ExportXenotypeDefsXml(t, Engine()), InheritanceGeneExpansion108.ExportXenotypeDefsXml(t.Reverse(), Engine())); });
            r.Add("180 xenotype XML sorted roundtrip", delegate { var t = InheritanceGeneExpansion180.CreateStandardTwelveXenotypes(); var actual = InheritanceGeneExpansion108.VerifyXenotypeDefsXml(InheritanceGeneExpansion108.ExportXenotypeDefsXml(t, Engine())); PureAssert.AreEqual(12, actual.Count); PureAssert.IsTrue(t.Select(x => x.DefName).OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(actual)); });
        }
        private static void Balance(TestSuiteRunner r)
        {
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                r.Add("180 balance totals catalog " + index, delegate { var g = CatalogAt(index); var s = InheritanceGeneExpansion180.SummarizeCatalogBalance(g); PureAssert.AreEqual(new[] { 48, 108, 180 }[index], s.TotalGenes); PureAssert.AreEqual(new[] { 24, 48, 72 }[index], s.BaseCount); PureAssert.AreEqual(new[] { 24, 60, 108 }[index], s.ImprovedCount); });
                r.Add("180 balance cultures catalog " + index, delegate { var s = InheritanceGeneExpansion180.SummarizeCatalogBalance(CatalogAt(index)); PureAssert.AreEqual(6, s.CountByCulture.Count); foreach (string c in Cultures) PureAssert.AreEqual(new[] { 8, 18, 30 }[index], s.CountByCulture[c]); });
                r.Add("180 balance categories catalog " + index, delegate { var g = CatalogAt(index); var s = InheritanceGeneExpansion180.SummarizeCatalogBalance(g); PureAssert.AreEqual(4, s.CountByCategory.Count); foreach (GeneCategory c in Enum.GetValues(typeof(GeneCategory))) PureAssert.AreEqual(g.Count(x => x.Category == c), s.CountByCategory[c]); PureAssert.AreEqual(g.Count, s.CountByCategory.Values.Sum()); });
                r.Add("180 balance groups catalog " + index, delegate { var g = CatalogAt(index); var s = InheritanceGeneExpansion180.SummarizeCatalogBalance(g); PureAssert.IsTrue(s.DistinctExclusionGroupCount > 0); PureAssert.AreEqual(g.Where(x => x.ExclusionGroup != null).Select(x => x.ExclusionGroup).Distinct().Count(), s.DistinctExclusionGroupCount); });
                r.Add("180 balance averages catalog " + index, delegate { var g = CatalogAt(index); var s = InheritanceGeneExpansion180.SummarizeCatalogBalance(g); PureAssert.AreEqual((double)g.Sum(x => x.MetabolicEfficiency) / g.Count, s.AverageMetabolicEfficiency); PureAssert.AreEqual((double)g.Sum(x => x.Complexity) / g.Count, s.AverageComplexity); });
            }
            for (int depth = 0; depth <= 3; depth++)
            {
                int d = depth;
                r.Add("180 balance custom depth " + d, delegate { var genes = new List<GeneDefinition>(); for (int j = 0; j <= d; j++) genes.Add(Def("Depth" + j, j == 0 ? null : "Depth" + (j - 1))); PureAssert.AreEqual(d, InheritanceGeneExpansion180.SummarizeCatalogBalance(genes).MaxPrerequisiteDepth); });
            }
            r.Add("180 balance real depth", delegate { PureAssert.AreEqual(2, InheritanceGeneExpansion180.SummarizeCatalogBalance(CatalogAt(2)).MaxPrerequisiteDepth); });
            r.Add("180 balance null rejected", delegate { PureAssert.Throws<ArgumentNullException>(delegate { InheritanceGeneExpansion180.SummarizeCatalogBalance(null); }); });
            r.Add("180 balance empty rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { InheritanceGeneExpansion180.SummarizeCatalogBalance(new GeneDefinition[0]); }); });
            r.Add("180 balance cycle rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { InheritanceGeneExpansion180.SummarizeCatalogBalance(new[] { Def("A", "B"), Def("B", "A") }); }); });
        }
        private static IList<GeneDefinition> CatalogAt(int i)
        { if (i == 0) return InheritanceGeneCatalog.CreateInitial48(); if (i == 1) return InheritanceGeneExpansion108.CreateCombined108(); return InheritanceGeneExpansion180.CreateCombined180(); }
        private static void Species(TestSuiteRunner r)
        {
            r.Add("180 species all pass", delegate { var a = SixSpeciesCompatibilityAuditor.Audit(InheritanceSixSpeciesCatalog.CreateStandardSix(), Engine()); PureAssert.IsTrue(a.AllPassed); PureAssert.AreEqual(6, a.Items.Count); PureAssert.AreEqual(0, a.GlobalViolations.Count); });
            foreach (var item in InheritanceSixSpeciesCatalog.CreateStandardSix())
            {
                var p = item;
                r.Add("180 species audit " + p.DefName, delegate { var a = SixSpeciesCompatibilityAuditor.Audit(new[] { p }, Engine()).Items[0]; PureAssert.AreEqual(0, a.Violations.Count); PureAssert.AreEqual(0, a.DoubleCountedBaselineGenes.Count); PureAssert.AreEqual(0, a.SuppressedBaselineGenes.Count); });
                r.Add("180 species expansion implants " + p.DefName, delegate {
                    var e = Engine(); var constraint = p.ToGeneConstraint();
                    foreach (var g in InheritanceGeneExpansion180.CreateExpansion72())
                    {
                        var entries = p.BaselineEndoGeneDefs.Select(n => new PawnGeneEntry(n, GeneLayer.Endo)).ToList();
                        var chain = new List<GeneDefinition>(); var current = g;
                        while (current != null) { chain.Add(current); current = current.PrerequisiteGeneDefName == null ? null : e.GetDefinition(current.PrerequisiteGeneDefName); }
                        chain.Reverse();
                        foreach (var part in chain) { var result = e.TryImplant(entries, part.DefName, GeneLayer.Xeno, constraint); if (!result.Succeeded) throw new InvalidOperationException(p.DefName + " / " + part.DefName + " / " + result.RejectionCode); PureAssert.AreEqual(0, result.ResolvedState.DoubleCountedGeneDefs.Count); PureAssert.AreEqual(0, result.ResolvedState.SuppressedGenes.Count); entries = result.UpdatedEntries.ToList(); }
                        PureAssert.IsTrue(entries.Any(x => x.DefName == g.DefName && x.Layer == GeneLayer.Xeno));
                    }
                });
                r.Add("180 species double count guard " + p.DefName, delegate { var e = Engine(); var g = e.AllDefinitions.First(x => x.Tier == GeneTier.Base && p.BaselineEffectTags.Contains(x.EffectTag)); var baseline = p.BaselineEndoGeneDefs.Select(n => new PawnGeneEntry(n, GeneLayer.Endo)).ToArray(); var result = e.TryImplant(baseline, g.DefName, GeneLayer.Xeno, p.ToGeneConstraint()); PureAssert.IsFalse(result.Succeeded); PureAssert.IsFalse(result.ConsumedInput); PureAssert.AreEqual("DoubleCountedWithSpeciesBaseline", result.RejectionCode); PureAssert.AreEqual(baseline.Length, result.UpdatedEntries.Count); });
            }
        }
    }
}
