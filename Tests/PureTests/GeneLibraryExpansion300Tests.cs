using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class GeneLibraryExpansion300Tests
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static IEnumerable<T> Shuffle<T>(IEnumerable<T> values)
        {
            var result = values.ToList(); var random = new Random(300);
            for (int i = result.Count - 1; i > 0; i--) { int j = random.Next(i + 1); T item = result[i]; result[i] = result[j]; result[j] = item; }
            return result;
        }
        private static GeneLibraryEngine Engine() { return InheritanceGeneExpansion300.CreateEngine300(); }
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
        public static void Register(TestSuiteRunner r) { Catalog(r); Xenotypes(r); Balance(r); Species(r); Determinism(r); }
        private static void Catalog(TestSuiteRunner r)
        {
            r.Add("300 expansion count", delegate { PureAssert.AreEqual(120, InheritanceGeneExpansion300.CreateExpansion120().Count); });
            r.Add("300 expansion disjoint from 180", delegate { PureAssert.AreEqual(0, InheritanceGeneExpansion300.CreateExpansion120().Select(g => g.DefName).Intersect(InheritanceGeneExpansion180.CreateCombined180().Select(g => g.DefName)).Count()); });
            r.Add("300 combined unique", delegate { var g = InheritanceGeneExpansion300.CreateCombined300(); PureAssert.AreEqual(300, g.Count); PureAssert.AreEqual(300, g.Select(x => x.DefName).Distinct().Count()); });
            r.Add("300 engine construction", delegate { PureAssert.AreEqual(300, Engine().AllDefinitions.Count); });
            foreach (string culture in Cultures)
            {
                string c = culture;
                r.Add("300 expansion culture " + c, delegate { var g = InheritanceGeneExpansion300.CreateExpansion120().Where(x => x.CultureKey == c).ToArray(); PureAssert.AreEqual(20, g.Length); PureAssert.AreEqual(6, g.Count(x => x.Tier == GeneTier.Base)); PureAssert.AreEqual(14, g.Count(x => x.Tier == GeneTier.Improved)); foreach (GeneCategory category in Enum.GetValues(typeof(GeneCategory))) PureAssert.AreEqual(5, g.Count(x => x.Category == category)); });
                r.Add("300 combined culture " + c, delegate { var g = Engine().GetByCulture(c); PureAssert.AreEqual(50, g.Count); PureAssert.AreEqual(18, g.Count(x => x.Tier == GeneTier.Base)); PureAssert.AreEqual(32, g.Count(x => x.Tier == GeneTier.Improved)); });
                r.Add("300 XML culture " + c, delegate { CheckXml(c, null, 50); });
            }
            r.Add("300 XML complete fields", delegate { CheckXml(null, null, 300); });
            r.Add("300 XML base", delegate { CheckXml(null, GeneTier.Base, 108); });
            r.Add("300 XML improved", delegate { CheckXml(null, GeneTier.Improved, 192); });
            r.Add("300 XML deterministic", delegate { var g = Engine().AllDefinitions; PureAssert.AreEqual(GeneDefXmlExporter.ExportGeneDefsXml(g), GeneDefXmlExporter.ExportGeneDefsXml(Shuffle(g))); });
            r.Add("300 XML no HAR nodes", delegate { var d = new XmlDocument(); d.LoadXml(GeneDefXmlExporter.ExportGeneDefsXml(Engine().AllDefinitions)); foreach (string n in new[] { "alienRace", "raceRestriction", "geneList" }) PureAssert.AreEqual(0, d.GetElementsByTagName(n).Count); });
            r.Add("300 XML comments safe", delegate { var d = new XmlDocument(); d.LoadXml(GeneDefXmlExporter.ExportGeneDefsXml(Engine().AllDefinitions)); var comments = d.SelectNodes("/Defs/comment()"); PureAssert.AreEqual(300, comments.Count); foreach (XmlNode n in comments) PureAssert.IsFalse(n.Value.Contains("--") || n.Value.EndsWith("-", StringComparison.Ordinal)); });
            r.Add("300 XML unsafe comments rejected", delegate { var g = new GeneDefinition("INH_Gene_BadComment", "forge", GeneTier.Base, GeneCategory.BodyFrame, "ja", "en", 0, 1, null, null, "bad--comment", null, true, true); PureAssert.Throws<InvalidOperationException>(delegate { GeneDefXmlExporter.ExportGeneDefsXml(new[] { g }); }); });
            r.Add("300 translations parity", delegate { var g = Engine().AllDefinitions; string en = GeneDefXmlExporter.ExportKeyedTranslationsXml(g, false), ja = GeneDefXmlExporter.ExportKeyedTranslationsXml(g, true); PureAssert.AreEqual(600, GeneDefXmlExporter.VerifyKeyedTranslationsXml(en).Count); PureAssert.AreEqual(600, GeneDefXmlExporter.VerifyKeyedTranslationsXml(ja).Count); GeneDefXmlExporter.VerifyTranslationParity(en, ja); });
        }
        private static void Xenotypes(TestSuiteRunner r)
        {
            string[] specialists = { "INH_Xeno_CataclysmVanguard", "INH_Xeno_DeepArchiveSage", "INH_Xeno_ThermalColossus", "INH_Xeno_TideStrider" };
            r.Add("300 xenotypes count and membership", delegate { var x = InheritanceGeneExpansion300.CreateStandardSixteenXenotypes(); PureAssert.AreEqual(16, x.Count); PureAssert.AreEqual(16, x.Select(t => t.DefName).Distinct().Count()); PureAssert.IsTrue(InheritanceGeneExpansion180.CreateStandardTwelveXenotypes().Select(t => t.DefName).Concat(specialists).OrderBy(n => n, StringComparer.Ordinal).SequenceEqual(x.Select(t => t.DefName).OrderBy(n => n, StringComparer.Ordinal))); });
            r.Add("300 xenotypes validate", delegate { InheritanceGeneExpansion108.ValidateXenotypes(InheritanceGeneExpansion300.CreateStandardSixteenXenotypes(), Engine()); });
            foreach (var item in InheritanceGeneExpansion300.CreateStandardSixteenXenotypes())
            {
                var t = item;
                r.Add("300 xenotype evaluation " + t.DefName, delegate { var state = Engine().Evaluate(t.GeneDefNames.Select(n => new PawnGeneEntry(n, t.Inheritable ? GeneLayer.Endo : GeneLayer.Xeno))); PureAssert.AreEqual(0, state.SuppressedGenes.Count); PureAssert.IsFalse(state.ExceedsMetabolicFloor); });
            }
            foreach (string name in specialists)
            {
                string n = name;
                r.Add("300 specialist properties " + n, delegate { var t = InheritanceGeneExpansion300.CreateStandardSixteenXenotypes().Single(x => x.DefName == n); var added = new HashSet<string>(InheritanceGeneExpansion300.CreateExpansion120().Select(g => g.DefName)); PureAssert.IsFalse(t.Inheritable); PureAssert.AreEqual("common", t.CultureKey); PureAssert.IsTrue(t.GeneDefNames.Any(g => added.Contains(g))); });
            }
            r.Add("300 xenotype XML deterministic", delegate { var t = InheritanceGeneExpansion300.CreateStandardSixteenXenotypes(); PureAssert.AreEqual(InheritanceGeneExpansion108.ExportXenotypeDefsXml(t, Engine()), InheritanceGeneExpansion108.ExportXenotypeDefsXml(Shuffle(t), Engine())); });
            r.Add("300 xenotype XML sorted roundtrip", delegate { var t = InheritanceGeneExpansion300.CreateStandardSixteenXenotypes(); var actual = InheritanceGeneExpansion108.VerifyXenotypeDefsXml(InheritanceGeneExpansion108.ExportXenotypeDefsXml(t, Engine())); PureAssert.AreEqual(16, actual.Count); PureAssert.IsTrue(t.Select(x => x.DefName).OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(actual)); });
        }
        private static void Balance(TestSuiteRunner r)
        {
            r.Add("300 balance totals", delegate { var s = InheritanceGeneExpansion180.SummarizeCatalogBalance(InheritanceGeneExpansion300.CreateCombined300()); PureAssert.AreEqual(300, s.TotalGenes); PureAssert.AreEqual(108, s.BaseCount); PureAssert.AreEqual(192, s.ImprovedCount); });
            r.Add("300 balance depth and cycles", delegate { var s = InheritanceGeneExpansion180.SummarizeCatalogBalance(InheritanceGeneExpansion300.CreateCombined300()); PureAssert.IsTrue(s.MaxPrerequisiteDepth <= 3); });
            r.Add("300 improved tradeoffs", delegate { PureAssert.IsTrue(Engine().AllDefinitions.Where(g => g.Tier == GeneTier.Improved).All(g => !string.IsNullOrEmpty(g.TradeoffTag))); });
            foreach (string culture in Cultures) { string c = culture; r.Add("300 balance culture " + c, delegate { var s = InheritanceGeneExpansion180.SummarizeCatalogBalance(InheritanceGeneExpansion300.CreateCombined300()); PureAssert.AreEqual(6, s.CountByCulture.Count); PureAssert.AreEqual(50, s.CountByCulture[c]); }); }
        }
        private static void Species(TestSuiteRunner r)
        {
            r.Add("300 species all pass", delegate { var a = SixSpeciesCompatibilityAuditor.Audit(InheritanceSixSpeciesCatalog.CreateStandardSix(), Engine()); PureAssert.IsTrue(a.AllPassed); PureAssert.AreEqual(6, a.Items.Count); PureAssert.AreEqual(0, a.GlobalViolations.Count); });
            foreach (var item in InheritanceSixSpeciesCatalog.CreateStandardSix())
            {
                var p = item;
                r.Add("300 species audit " + p.DefName, delegate { var a = SixSpeciesCompatibilityAuditor.Audit(new[] { p }, Engine()).Items[0]; PureAssert.AreEqual(0, a.Violations.Count); PureAssert.AreEqual(0, a.DoubleCountedBaselineGenes.Count); PureAssert.AreEqual(0, a.SuppressedBaselineGenes.Count); });
                foreach (string culture in Cultures) { string c = culture;
                r.Add("300 species expansion implants " + p.DefName + " / " + c, delegate {
                    var e = Engine(); var constraint = p.ToGeneConstraint();
                    var added = InheritanceGeneExpansion300.CreateExpansion120().Where(x => x.CultureKey == c).ToArray();
                    PureAssert.AreEqual(20, added.Length);
                    foreach (var g in added)
                    {
                        var entries = p.BaselineEndoGeneDefs.Select(n => new PawnGeneEntry(n, GeneLayer.Endo)).ToList();
                        var chain = new List<GeneDefinition>(); var current = g;
                        while (current != null) { chain.Add(current); current = current.PrerequisiteGeneDefName == null ? null : e.GetDefinition(current.PrerequisiteGeneDefName); }
                        chain.Reverse();
                        foreach (var part in chain) { var result = e.TryImplant(entries, part.DefName, GeneLayer.Xeno, constraint); if (!result.Succeeded) throw new InvalidOperationException(p.DefName + " / " + part.DefName + " / " + result.RejectionCode); PureAssert.AreEqual(0, result.ResolvedState.DoubleCountedGeneDefs.Count); PureAssert.AreEqual(0, result.ResolvedState.SuppressedGenes.Count); entries = result.UpdatedEntries.ToList(); }
                        PureAssert.IsTrue(entries.Any(x => x.DefName == g.DefName && x.Layer == GeneLayer.Xeno));
                    }
                });
                }
                r.Add("300 species double count guard " + p.DefName, delegate { var e = Engine(); var g = e.AllDefinitions.First(x => x.Tier == GeneTier.Base && p.BaselineEffectTags.Contains(x.EffectTag)); var baseline = p.BaselineEndoGeneDefs.Select(n => new PawnGeneEntry(n, GeneLayer.Endo)).ToArray(); var result = e.TryImplant(baseline, g.DefName, GeneLayer.Xeno, p.ToGeneConstraint()); PureAssert.IsFalse(result.Succeeded); PureAssert.IsFalse(result.ConsumedInput); PureAssert.AreEqual("DoubleCountedWithSpeciesBaseline", result.RejectionCode); PureAssert.AreEqual(baseline.Length, result.UpdatedEntries.Count); });
            }
        }
        private static void Determinism(TestSuiteRunner r)
        {
            foreach (string culture in Cultures)
            {
                string c = culture;
                r.Add("300 extract deterministic " + c, delegate {
                    var e = Engine(); var g = InheritanceGeneExpansion300.CreateExpansion120().First(x => x.CultureKey == c && x.Tier == GeneTier.Base);
                    var entries = new[] { new PawnGeneEntry(g.DefName, GeneLayer.Xeno) };
                    var a = e.TryExtract(entries, g.DefName, GeneLayer.Xeno); var b = e.TryExtract(entries, g.DefName, GeneLayer.Xeno);
                    PureAssert.IsTrue(a.Succeeded && b.Succeeded); PureAssert.IsFalse(a.ConsumedInput); PureAssert.AreEqual(0, a.UpdatedEntries.Count); PureAssert.AreEqual(a.UpdatedEntries.Count, b.UpdatedEntries.Count);
                });
                r.Add("300 implant deterministic " + c, delegate {
                    var e = Engine(); var g = InheritanceGeneExpansion300.CreateExpansion120().First(x => x.CultureKey == c && x.Tier == GeneTier.Base);
                    var a = e.TryImplant(new PawnGeneEntry[0], g.DefName, GeneLayer.Xeno); var b = e.TryImplant(new PawnGeneEntry[0], g.DefName, GeneLayer.Xeno);
                    PureAssert.IsTrue(a.Succeeded && b.Succeeded); PureAssert.IsTrue(a.ConsumedInput && b.ConsumedInput); PureAssert.AreEqual(g.DefName, a.UpdatedEntries.Single().DefName); PureAssert.AreEqual(a.UpdatedEntries.Single().DefName, b.UpdatedEntries.Single().DefName); PureAssert.AreEqual(a.UpdatedEntries.Single().Layer, b.UpdatedEntries.Single().Layer);
                });
                r.Add("300 offspring deterministic " + c, delegate {
                    var e = Engine(); var genes = InheritanceGeneExpansion300.CreateExpansion120().Where(x => x.CultureKey == c && x.Tier == GeneTier.Base).Select(x => new PawnGeneEntry(x.DefName, GeneLayer.Endo)).ToArray();
                    var a = e.ComputeOffspringEndoGenes(genes, new PawnGeneEntry[0], "seed300"); var b = e.ComputeOffspringEndoGenes(genes.Reverse(), new PawnGeneEntry[0], "seed300");
                    PureAssert.IsTrue(a.Select(x => x.DefName).SequenceEqual(b.Select(x => x.DefName))); PureAssert.IsTrue(a.All(x => x.Layer == GeneLayer.Endo));
                    var common = e.ComputeOffspringEndoGenes(genes, genes, "seed300"); PureAssert.IsTrue(genes.Select(x => x.DefName).OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(common.Select(x => x.DefName)));
                });
            }
        }
    }
}
