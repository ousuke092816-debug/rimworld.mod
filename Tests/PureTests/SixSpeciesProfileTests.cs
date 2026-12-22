using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class SixSpeciesProfileTests
    {
        private static GeneLibraryEngine Engine() { return InheritanceGeneExpansion108.CreateEngine108(); }
        private static SpeciesProfileDefinition Profile() { return InheritanceSixSpeciesCatalog.CreateStandardSix()[0]; }
        private static void Set(SpeciesProfileDefinition p, string name, object value)
        { typeof(SpeciesProfileDefinition).GetProperty(name).GetSetMethod(true).Invoke(p, new object[] { value }); }
        private static void ListSet(SpeciesProfileDefinition p, string name, params string[] values)
        { Set(p, name, new List<string>(values).AsReadOnly()); }
        private static SixSpeciesAuditReport Audit(SpeciesProfileDefinition p) { return SixSpeciesCompatibilityAuditor.Audit(new[] { p }, Engine()); }
        private static void Violation(SpeciesProfileDefinition p, string code)
        { var report = Audit(p); PureAssert.IsFalse(report.AllPassed); PureAssert.IsTrue(report.Items[0].Violations.Any(x => x.StartsWith(code, StringComparison.Ordinal))); }
        private static GeneDefinition Def(string name, int met, string group)
        { return new GeneDefinition(name, "forge", GeneTier.Base, GeneCategory.BodyFrame, "ja", "en", met, 1, group, null, null, null, true, true); }
        private static string Xml() { return SixSpeciesCompatibilityAuditor.ExportSpeciesProfilesXml(InheritanceSixSpeciesCatalog.CreateStandardSix(), Engine()); }
        private static void RejectXml(Action<XmlDocument> mutate)
        {
            var doc = new XmlDocument(); doc.LoadXml(Xml()); mutate(doc);
            PureAssert.Throws<FormatException>(delegate { SixSpeciesCompatibilityAuditor.VerifySpeciesProfilesXml(doc.OuterXml); });
        }
        public static void Register(TestSuiteRunner r) { Catalog(r); CrossAudit(r); Invalid(r); XmlTests(r); }
        private static void Catalog(TestSuiteRunner r)
        {
            r.Add("species catalog count", delegate { PureAssert.AreEqual(6, InheritanceSixSpeciesCatalog.CreateStandardSix().Count); });
            r.Add("species catalog unique names", delegate { PureAssert.AreEqual(6, InheritanceSixSpeciesCatalog.CreateStandardSix().Select(p => p.DefName).Distinct().Count()); });
            r.Add("species catalog unique cultures", delegate { PureAssert.AreEqual(6, InheritanceSixSpeciesCatalog.CreateStandardSix().Select(p => p.CultureKey).Distinct().Count()); });
            foreach (var item in InheritanceSixSpeciesCatalog.CreateStandardSix())
            {
                var p = item;
                r.Add("species prefix " + p.CultureKey, delegate { PureAssert.IsTrue(p.DefName.StartsWith("INH_Species_", StringComparison.Ordinal)); });
                r.Add("species facilities " + p.CultureKey, delegate { PureAssert.IsTrue(p.CanUseStandardBed && p.CanUseStandardWorkbench && p.CanUseStandardMedicalBed); PureAssert.IsFalse(p.RequiresAquaticMap || p.OnlyHaveRaceRestrictedGenes || p.UseExclusiveWeaponOrApparelList); });
                r.Add("species age and scale " + p.CultureKey, delegate { PureAssert.IsTrue(p.ChildDrawScale < p.AdultDrawScale); PureAssert.IsTrue(p.AdultAgeYears < p.LifespanYears); });
                r.Add("species conversion " + p.CultureKey, delegate { var c = p.ToGeneConstraint(); PureAssert.AreEqual(p.DefName, c.SpeciesDefName); PureAssert.IsTrue(p.BaselineEffectTags.SequenceEqual(c.BaselineEffectTags)); PureAssert.IsTrue(p.BlacklistedGeneDefs.SequenceEqual(c.BlacklistedGeneDefs)); PureAssert.IsTrue(p.WhitelistedGeneDefs.SequenceEqual(c.WhitelistedGeneDefs)); });
            }
            r.Add("species starmound size", delegate { PureAssert.AreEqual(1.35f, Profile().BaseBodySize); PureAssert.AreEqual(1.35f, InheritanceSixSpeciesCatalog.CreateStandardSix().Max(p => p.BaseBodySize)); });
            r.Add("species forge heat", delegate { PureAssert.AreEqual(52f, InheritanceSixSpeciesCatalog.CreateStandardSix().Single(p => p.CultureKey == "forge").MaxComfortTempC); });
            r.Add("species whitecrown cold", delegate { PureAssert.AreEqual(-25f, InheritanceSixSpeciesCatalog.CreateStandardSix().Single(p => p.CultureKey == "whitecrown").MinComfortTempC); });
            r.Add("species tidering land", delegate { PureAssert.IsFalse(InheritanceSixSpeciesCatalog.CreateStandardSix().Single(p => p.CultureKey == "tidering").RequiresAquaticMap); });
            r.Add("species skymark size", delegate { PureAssert.AreEqual(.92f, InheritanceSixSpeciesCatalog.CreateStandardSix().Single(p => p.CultureKey == "skymark").BaseBodySize); });
            r.Add("species body size independent of draw", delegate { PureAssert.IsTrue(InheritanceSixSpeciesCatalog.CreateStandardSix().Any(p => p.BaseBodySize != p.AdultDrawScale)); });
        }
        private static void CrossAudit(TestSuiteRunner r)
        {
            r.Add("species audit engine has 108", delegate { PureAssert.AreEqual(108, Engine().AllDefinitions.Count); });
            r.Add("species audit all pass", delegate { var a = SixSpeciesCompatibilityAuditor.Audit(InheritanceSixSpeciesCatalog.CreateStandardSix(), Engine()); PureAssert.IsTrue(a.AllPassed); PureAssert.AreEqual(0, a.GlobalViolations.Count); PureAssert.AreEqual(6, a.Items.Count); });
            foreach (var item in InheritanceSixSpeciesCatalog.CreateStandardSix())
            {
                var p = item;
                r.Add("species audit clean " + p.CultureKey, delegate { var a = Audit(p).Items[0]; PureAssert.AreEqual(0, a.Violations.Count); PureAssert.AreEqual(0, a.DoubleCountedBaselineGenes.Count); PureAssert.AreEqual(0, a.SuppressedBaselineGenes.Count); });
                r.Add("species food factor " + p.CultureKey, delegate { var a = Audit(p).Items[0]; PureAssert.AreEqual(p.BaseHungerRate * a.FoodConsumptionMultiplier, a.DailyFoodFactorCombined); });
                r.Add("species implant doubled " + p.CultureKey, delegate { var e = Engine(); var g = e.AllDefinitions.First(x => x.Tier == GeneTier.Base && p.BaselineEffectTags.Contains(x.EffectTag)); var result = e.TryImplant(new PawnGeneEntry[0], g.DefName, GeneLayer.Endo, p.ToGeneConstraint(), true); PureAssert.IsFalse(result.Succeeded); PureAssert.IsFalse(result.ConsumedInput); PureAssert.AreEqual("DoubleCountedWithSpeciesBaseline", result.RejectionCode); PureAssert.AreEqual(0, result.UpdatedEntries.Count); });
                r.Add("species implant human control " + p.CultureKey, delegate { var e = Engine(); var g = e.AllDefinitions.First(x => x.Tier == GeneTier.Base && p.BaselineEffectTags.Contains(x.EffectTag)); var result = e.TryImplant(new PawnGeneEntry[0], g.DefName, GeneLayer.Endo, new SpeciesGeneConstraint("Human"), true); PureAssert.IsTrue(result.Succeeded); PureAssert.AreEqual(0, result.ResolvedState.DoubleCountedGeneDefs.Count); });
            }
        }
        private static void Invalid(TestSuiteRunner r)
        {
            r.Add("species null list", delegate { PureAssert.Throws<ArgumentNullException>(delegate { SixSpeciesCompatibilityAuditor.Audit(null, Engine()); }); });
            r.Add("species empty list", delegate { PureAssert.Throws<ArgumentException>(delegate { SixSpeciesCompatibilityAuditor.Audit(new SpeciesProfileDefinition[0], Engine()); }); });
            r.Add("species null item", delegate { PureAssert.Throws<ArgumentException>(delegate { SixSpeciesCompatibilityAuditor.Audit(new SpeciesProfileDefinition[] { null }, Engine()); }); });
            r.Add("species null engine", delegate { PureAssert.Throws<ArgumentNullException>(delegate { SixSpeciesCompatibilityAuditor.Audit(new[] { Profile() }, null); }); });
            r.Add("species duplicate name", delegate { var a = Profile(); var b = InheritanceSixSpeciesCatalog.CreateStandardSix()[1]; Set(b, "DefName", a.DefName); var report = SixSpeciesCompatibilityAuditor.Audit(new[] { a, b }, Engine()); PureAssert.IsTrue(report.GlobalViolations.Any(x => x.StartsWith("DuplicateDefName:"))); });
            r.Add("species duplicate culture", delegate { var a = Profile(); var b = InheritanceSixSpeciesCatalog.CreateStandardSix()[1]; Set(b, "CultureKey", a.CultureKey); var report = SixSpeciesCompatibilityAuditor.Audit(new[] { a, b }, Engine()); PureAssert.IsTrue(report.GlobalViolations.Any(x => x.StartsWith("DuplicateCultureKey:"))); });
            r.Add("species invalid prefix", delegate { var p = Profile(); Set(p, "DefName", "Bad"); Violation(p, "InvalidDefName"); });
            r.Add("species invalid culture", delegate { var p = Profile(); Set(p, "CultureKey", "unknown"); Violation(p, "InvalidCultureKey"); });
            string[] fields = { "BaseBodySize", "BaseHealthScale", "BaseHungerRate", "CarryCapacityKg", "MoveSpeed", "MinComfortTempC", "MaxComfortTempC", "LifespanYears", "AdultAgeYears", "AdultDrawScale", "ChildDrawScale", "HeadOffsetY" };
            object[] values = { .1f, .1f, .1f, 1f, 1f, 50f, -20f, 1, 100, .1f, 1.4f, 1f };
            for (int i = 0; i < fields.Length; i++) { string f = fields[i]; object v = values[i]; r.Add("species invalid physical " + f, delegate { var p = Profile(); Set(p, f, v); Violation(p, "InvalidPhysicalRange"); }); }
            r.Add("species adult age equals lifespan", delegate { var p = Profile(); Set(p, "LifespanYears", 30); Set(p, "AdultAgeYears", 30); Violation(p, "InvalidPhysicalRange"); });
            r.Add("species child equals adult scale", delegate { var p = Profile(); Set(p, "ChildDrawScale", p.AdultDrawScale); Violation(p, "InvalidPhysicalRange"); });
            string[] flags = { "CanUseStandardBed", "CanUseStandardWorkbench", "CanUseStandardMedicalBed", "RequiresAquaticMap", "OnlyHaveRaceRestrictedGenes", "UseExclusiveWeaponOrApparelList" };
            string[] codes = { "StandardBedUnavailable", "StandardWorkbenchUnavailable", "StandardMedicalBedUnavailable", "AquaticMapRequired", "RaceRestrictedGenesOnly", "ExclusiveEquipmentList" };
            for (int i = 0; i < flags.Length; i++) { string f = flags[i]; string c = codes[i]; bool v = i >= 3; r.Add("species invalid flag " + f, delegate { var p = Profile(); Set(p, f, v); Violation(p, c); }); }
            r.Add("species gene list overlap", delegate { var p = Profile(); ListSet(p, "BlacklistedGeneDefs", "g"); ListSet(p, "WhitelistedGeneDefs", "g"); Violation(p, "GeneListOverlap:"); });
            r.Add("species unknown baseline gene", delegate { var p = Profile(); ListSet(p, "BaselineEndoGeneDefs", "unknown"); Violation(p, "UnknownBaselineGene:"); });
            r.Add("species duplicate baseline gene", delegate { var p = Profile(); string g = p.BaselineEndoGeneDefs[0]; ListSet(p, "BaselineEndoGeneDefs", g, g); Violation(p, "DuplicateBaselineGene:"); });
            r.Add("species nonbase baseline gene", delegate { var p = Profile(); var g = Engine().AllDefinitions.First(x => x.Tier == GeneTier.Improved); ListSet(p, "BaselineEndoGeneDefs", g.DefName); Violation(p, "NonBaseBaselineGene:"); });
            r.Add("species baseline double count", delegate { var p = Profile(); var g = Engine().AllDefinitions.First(x => x.Tier == GeneTier.Base && p.BaselineEffectTags.Contains(x.EffectTag)); ListSet(p, "BaselineEndoGeneDefs", g.DefName); Violation(p, "DoubleCountedBaselineGenes"); });
            r.Add("species baseline exclusion", delegate { var p = Profile(); var e = new GeneLibraryEngine(new[] { Def("INH_Gene_A", 0, "same"), Def("INH_Gene_B", 0, "same") }); ListSet(p, "BaselineEndoGeneDefs", "INH_Gene_A", "INH_Gene_B"); var a = SixSpeciesCompatibilityAuditor.Audit(new[] { p }, e); PureAssert.IsTrue(a.Items[0].Violations.Contains("SuppressedBaselineGenes")); });
            r.Add("species baseline metabolic floor", delegate { var p = Profile(); var e = new GeneLibraryEngine(new[] { Def("INH_Gene_A", -5, null), Def("INH_Gene_B", -1, null) }); ListSet(p, "BaselineEndoGeneDefs", "INH_Gene_A", "INH_Gene_B"); var a = SixSpeciesCompatibilityAuditor.Audit(new[] { p }, e); PureAssert.IsTrue(a.Items[0].Violations.Contains("MetabolicFloorExceeded")); });
        }
        private static void XmlTests(TestSuiteRunner r)
        {
            r.Add("species xml deterministic shuffled", delegate { var p = InheritanceSixSpeciesCatalog.CreateStandardSix(); PureAssert.AreEqual(Xml(), SixSpeciesCompatibilityAuditor.ExportSpeciesProfilesXml(p.Reverse(), Engine())); });
            r.Add("species xml sorted names", delegate { var names = SixSpeciesCompatibilityAuditor.VerifySpeciesProfilesXml(Xml()); PureAssert.AreEqual(6, names.Count); PureAssert.IsTrue(names.SequenceEqual(InheritanceSixSpeciesCatalog.CreateStandardSix().Select(p => p.DefName).OrderBy(x => x, StringComparer.Ordinal))); });
            r.Add("species xml export invalid", delegate { var p = Profile(); Set(p, "CanUseStandardBed", false); PureAssert.Throws<InvalidOperationException>(delegate { SixSpeciesCompatibilityAuditor.ExportSpeciesProfilesXml(new[] { p }, Engine()); }); });
            r.Add("species xml null", delegate { PureAssert.Throws<ArgumentNullException>(delegate { SixSpeciesCompatibilityAuditor.VerifySpeciesProfilesXml(null); }); });
            r.Add("species xml dtd", delegate { PureAssert.Throws<XmlException>(delegate { SixSpeciesCompatibilityAuditor.VerifySpeciesProfilesXml("<!DOCTYPE InheritanceSpeciesProfiles [<!ENTITY x 'x'>]><InheritanceSpeciesProfiles>&x;</InheritanceSpeciesProfiles>"); }); });
            r.Add("species xml root name", delegate { PureAssert.Throws<FormatException>(delegate { SixSpeciesCompatibilityAuditor.VerifySpeciesProfilesXml("<wrong/>"); }); });
            r.Add("species xml root attribute", delegate { RejectXml(d => d.DocumentElement.SetAttribute("bad", "x")); });
            r.Add("species xml species attribute", delegate { RejectXml(d => ((XmlElement)d.SelectSingleNode("/InheritanceSpeciesProfiles/species")).SetAttribute("bad", "x")); });
            r.Add("species xml field attribute", delegate { RejectXml(d => ((XmlElement)d.SelectSingleNode("//defName")).SetAttribute("bad", "x")); });
            r.Add("species xml list attribute", delegate { RejectXml(d => ((XmlElement)d.SelectSingleNode("//baselineEffectTags/li")).SetAttribute("bad", "x")); });
            r.Add("species xml unknown root element", delegate { RejectXml(d => d.DocumentElement.AppendChild(d.CreateElement("unknown"))); });
            r.Add("species xml unknown field", delegate { RejectXml(d => d.SelectSingleNode("//species").AppendChild(d.CreateElement("unknown"))); });
            r.Add("species xml duplicate field", delegate { RejectXml(d => { var n = d.SelectSingleNode("//defName"); n.ParentNode.AppendChild(n.CloneNode(true)); }); });
            r.Add("species xml missing field", delegate { RejectXml(d => { var n = d.SelectSingleNode("//defName"); n.ParentNode.RemoveChild(n); }); });
            r.Add("species xml bad format", delegate { RejectXml(d => d.SelectSingleNode("//format").InnerText = "2"); });
            r.Add("species xml wrong count", delegate { RejectXml(d => d.SelectSingleNode("//speciesCount").InnerText = "7"); });
            r.Add("species xml duplicate defName", delegate { RejectXml(d => { var n = d.SelectNodes("//defName"); n[1].InnerText = n[0].InnerText; }); });
            r.Add("species xml duplicate culture", delegate { RejectXml(d => { var n = d.SelectNodes("//cultureKey"); n[1].InnerText = n[0].InnerText; }); });
            foreach (string v in new[] { "NaN", "INF", "-INF", "nonsense" }) { string value = v; r.Add("species xml invalid number " + value, delegate { RejectXml(d => d.SelectSingleNode("//baseBodySize").InnerText = value); }); }
            foreach (string v in new[] { "yes", "maybe" }) { string value = v; r.Add("species xml invalid bool " + value, delegate { RejectXml(d => d.SelectSingleNode("//canUseStandardBed").InnerText = value); }); }
            r.Add("species xml bad integer", delegate { RejectXml(d => d.SelectSingleNode("//lifespanYears").InnerText = "oops"); });
            r.Add("species xml empty list item", delegate { RejectXml(d => d.SelectSingleNode("//baselineEffectTags/li").InnerText = " "); });
        }
    }
}
