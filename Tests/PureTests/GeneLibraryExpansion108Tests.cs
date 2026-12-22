using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class GeneLibraryExpansion108Tests
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static GeneLibraryEngine Engine() { return InheritanceGeneExpansion108.CreateEngine108(); }
        private static XenotypeTemplateDefinition Template(string name, string culture, string ja, string en, string dja, string den, params string[] genes)
        { return new XenotypeTemplateDefinition(name, culture, ja, en, dja, den, true, genes); }
        private static XenotypeTemplateDefinition Valid(params string[] genes)
        { return Template("INH_Xeno_Test", "forge", "ja", "en", "ja description", "en description", genes); }
        private static string[] BasicGenes() { return InheritanceGeneExpansion108.CreateStandardEightXenotypes()[0].GeneDefNames.ToArray(); }
        private static void Invalid(XenotypeTemplateDefinition item, GeneLibraryEngine engine, string message)
        { PureAssert.Throws<ArgumentException>(delegate { InheritanceGeneExpansion108.ValidateXenotypes(new[] { item }, engine); }, message); }
        private static GeneDefinition Def(string name, int met, string group, string prerequisite)
        { return new GeneDefinition(name, "forge", GeneTier.Base, GeneCategory.BodyFrame, "ja", "en", met, 1, group, prerequisite, null, null, true, true); }
        private static PawnGeneEntry[] Entries(XenotypeTemplateDefinition t)
        { return t.GeneDefNames.Select(g => new PawnGeneEntry(g, t.Inheritable ? GeneLayer.Endo : GeneLayer.Xeno)).ToArray(); }
        private static XmlDocument Xml()
        {
            var d = new XmlDocument(); d.LoadXml(InheritanceGeneExpansion108.ExportXenotypeDefsXml(InheritanceGeneExpansion108.CreateStandardEightXenotypes(), Engine())); return d;
        }
        private static void RejectXml(Action<XmlDocument> mutation)
        { var d = Xml(); mutation(d); PureAssert.Throws<InvalidOperationException>(delegate { InheritanceGeneExpansion108.VerifyXenotypeDefsXml(d.OuterXml); }); }
        public static void Register(TestSuiteRunner r)
        {
            r.Add("FIX02 all 16 xenotypes have Biotech gate and vanilla icon", delegate { var d = new XmlDocument(); d.LoadXml(InheritanceGeneExpansion108.ExportXenotypeDefsXml(InheritanceGeneExpansion300.CreateStandardSixteenXenotypes(), InheritanceGeneExpansion300.CreateEngine300())); PureAssert.AreEqual(16, d.SelectNodes("/Defs/XenotypeDef").Count); foreach (XmlNode n in d.SelectNodes("/Defs/XenotypeDef")) { PureAssert.AreEqual("Ludeon.RimWorld.Biotech", n.Attributes["MayRequire"].Value); PureAssert.AreEqual("UI/Icons/Xenotypes/Baseliner", n.SelectSingleNode("iconPath").InnerText); } });
            r.Add("FIX02 missing xenotype icon rejected", delegate { RejectXml(delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("/Defs/XenotypeDef/iconPath"); n.ParentNode.RemoveChild(n); }); });
            Catalog(r); Xenotypes(r); InvalidXenotypes(r); XmlTests(r);
        }
        private static void Catalog(TestSuiteRunner r)
        {
            r.Add("108 expansion total", delegate { PureAssert.AreEqual(60, InheritanceGeneExpansion108.CreateExpansion60().Count); });
            r.Add("108 expansion no overlap", delegate { PureAssert.AreEqual(0, InheritanceGeneExpansion108.CreateExpansion60().Select(x => x.DefName).Intersect(InheritanceGeneCatalog.CreateInitial48().Select(x => x.DefName)).Count()); });
            r.Add("108 combined total and unique", delegate { var g = InheritanceGeneExpansion108.CreateCombined108(); PureAssert.AreEqual(108, g.Count); PureAssert.AreEqual(108, g.Select(x => x.DefName).Distinct().Count()); });
            foreach (string culture in Cultures)
            {
                string c = culture;
                r.Add("108 expansion distribution " + c, delegate { var g = InheritanceGeneExpansion108.CreateExpansion60().Where(x => x.CultureKey == c).ToArray(); PureAssert.AreEqual(10, g.Length); PureAssert.AreEqual(4, g.Count(x => x.Tier == GeneTier.Base)); PureAssert.AreEqual(6, g.Count(x => x.Tier == GeneTier.Improved)); });
                r.Add("108 combined distribution " + c, delegate { var g = Engine().GetByCulture(c); PureAssert.AreEqual(18, g.Count); PureAssert.AreEqual(8, g.Count(x => x.Tier == GeneTier.Base)); PureAssert.AreEqual(10, g.Count(x => x.Tier == GeneTier.Improved)); });
                r.Add("108 categories " + c, delegate { var g = Engine().GetByCulture(c); foreach (GeneCategory category in Enum.GetValues(typeof(GeneCategory))) PureAssert.IsTrue(g.Any(x => x.Category == category)); });
            }
            r.Add("108 engine validates graph", delegate { var g = Engine().AllDefinitions; PureAssert.AreEqual(108, g.Count); GeneLibraryEngine.ValidateCatalog(g); foreach (var gene in g) { var visited = new HashSet<string>(); var current = gene; while (current != null) { PureAssert.IsTrue(visited.Add(current.DefName)); current = current.PrerequisiteGeneDefName == null ? null : Engine().GetDefinition(current.PrerequisiteGeneDefName); } } });
            r.Add("108 improved cost", delegate { PureAssert.IsTrue(Engine().AllDefinitions.Where(x => x.Tier == GeneTier.Improved).All(x => x.MetabolicEfficiency < 0 || !string.IsNullOrWhiteSpace(x.TradeoffTag))); });
            r.Add("108 Japanese names", delegate { PureAssert.IsTrue(Engine().AllDefinitions.All(x => !string.IsNullOrWhiteSpace(x.DisplayNameJa))); });
            r.Add("108 English names", delegate { PureAssert.IsTrue(Engine().AllDefinitions.All(x => !string.IsNullOrWhiteSpace(x.DisplayNameEn))); });
            r.Add("108 valid defName tokens", delegate { PureAssert.IsTrue(Engine().AllDefinitions.All(x => x.DefName.StartsWith("INH_Gene_", StringComparison.Ordinal) && x.DefName.All(ch => (ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch == '_'))); });
            r.Add("108 XML all fields round trip", delegate {
                var genes = Engine().AllDefinitions; var parsed = GeneDefXmlExporter.ParseAndVerifyGeneDefsXml(GeneDefXmlExporter.ExportGeneDefsXml(genes)); PureAssert.AreEqual(108, parsed.Count);
                foreach (var p in parsed) { var g = genes.Single(x => x.DefName == p.DefName); PureAssert.AreEqual(g.DisplayNameEn, p.Label); PureAssert.AreEqual("INH_" + g.Category, p.DisplayCategory); PureAssert.AreEqual(g.MetabolicEfficiency, p.BiostatMet); PureAssert.AreEqual(g.Complexity, p.BiostatCpx); PureAssert.AreEqual(g.ExclusionGroup, p.ExclusionTag); PureAssert.AreEqual(g.PrerequisiteGeneDefName, p.PrerequisiteDefName); PureAssert.AreEqual(g.Extractable, p.CanGenerateInGeneSet); PureAssert.AreEqual(g.Heritable, p.PassOnDirectly); }
            });
            foreach (GeneTier tier in new[] { GeneTier.Base, GeneTier.Improved }) { GeneTier t = tier; r.Add("108 XML tier " + t, delegate { var all = Engine().AllDefinitions; var parsed = GeneDefXmlExporter.ParseAndVerifyGeneDefsXml(GeneDefXmlExporter.ExportGeneDefsXml(all, null, t)); PureAssert.AreEqual(t == GeneTier.Base ? 48 : 60, parsed.Count); PureAssert.IsTrue(parsed.Select(x => x.DefName).SequenceEqual(all.Where(x => x.Tier == t).Select(x => x.DefName).OrderBy(x => x, StringComparer.Ordinal))); }); }
            r.Add("108 translation parity", delegate { var g = Engine().AllDefinitions; string en = GeneDefXmlExporter.ExportKeyedTranslationsXml(g, false), ja = GeneDefXmlExporter.ExportKeyedTranslationsXml(g, true); PureAssert.AreEqual(216, GeneDefXmlExporter.VerifyKeyedTranslationsXml(en).Count); PureAssert.AreEqual(216, GeneDefXmlExporter.VerifyKeyedTranslationsXml(ja).Count); GeneDefXmlExporter.VerifyTranslationParity(en, ja); });
        }
        private static void Xenotypes(TestSuiteRunner r)
        {
            r.Add("xeno eight count", delegate { PureAssert.AreEqual(8, InheritanceGeneExpansion108.CreateStandardEightXenotypes().Count); });
            r.Add("xeno common count", delegate { var x = InheritanceGeneExpansion108.CreateStandardEightXenotypes().Where(t => t.CultureKey == "common").ToArray(); PureAssert.AreEqual(2, x.Length); PureAssert.IsTrue(x.All(t => !t.Inheritable)); });
            r.Add("xeno all validate", delegate { InheritanceGeneExpansion108.ValidateXenotypes(InheritanceGeneExpansion108.CreateStandardEightXenotypes(), Engine()); });
            foreach (string culture in Cultures)
            {
                string c = culture;
                r.Add("xeno culture structure " + c, delegate { var t = InheritanceGeneExpansion108.CreateStandardEightXenotypes().Single(x => x.CultureKey == c); var e = Engine(); PureAssert.IsTrue(t.Inheritable); PureAssert.IsTrue(t.GeneDefNames.All(n => e.GetDefinition(n).Tier == GeneTier.Base && e.GetDefinition(n).Heritable && e.GetDefinition(n).CultureKey == c)); });
                r.Add("xeno same parent inheritance " + c, delegate { var t = InheritanceGeneExpansion108.CreateStandardEightXenotypes().Single(x => x.CultureKey == c); var e = Engine(); var entries = Entries(t); var expected = t.GeneDefNames.OrderBy(x => x, StringComparer.Ordinal).ToArray(); foreach (string seed in new[] { "seed1", "seed2" }) { var child = e.ComputeOffspringEndoGenes(entries, entries, seed); PureAssert.IsTrue(expected.SequenceEqual(child.Select(x => x.DefName))); PureAssert.IsTrue(child.All(x => x.Layer == GeneLayer.Endo)); } });
            }
            foreach (var item in InheritanceGeneExpansion108.CreateStandardEightXenotypes())
            {
                var t = item;
                r.Add("xeno evaluate " + t.DefName, delegate { var state = Engine().Evaluate(Entries(t)); PureAssert.AreEqual(0, state.SuppressedGenes.Count); PureAssert.IsFalse(state.ExceedsMetabolicFloor); });
                if (!t.Inheritable) r.Add("xeno mixed prerequisites " + t.DefName, delegate { var e = Engine(); var genes = t.GeneDefNames.Select(n => e.GetDefinition(n)).ToArray(); PureAssert.IsTrue(genes.Select(g => g.CultureKey).Distinct().Count() > 1); PureAssert.IsTrue(genes.Any(g => g.Tier == GeneTier.Improved)); PureAssert.IsTrue(genes.All(g => g.PrerequisiteGeneDefName == null || t.GeneDefNames.Contains(g.PrerequisiteGeneDefName))); });
            }
        }
        private static void InvalidXenotypes(TestSuiteRunner r)
        {
            r.Add("xeno reject null list", delegate { PureAssert.Throws<ArgumentNullException>(delegate { InheritanceGeneExpansion108.ValidateXenotypes(null, Engine()); }); });
            r.Add("xeno reject empty list", delegate { PureAssert.Throws<ArgumentException>(delegate { InheritanceGeneExpansion108.ValidateXenotypes(new XenotypeTemplateDefinition[0], Engine()); }); });
            r.Add("xeno reject null item", delegate { Invalid(null, Engine(), "Invalid or duplicate"); });
            r.Add("xeno reject null engine", delegate { PureAssert.Throws<ArgumentNullException>(delegate { InheritanceGeneExpansion108.ValidateXenotypes(new[] { Valid(BasicGenes()) }, null); }); });
            r.Add("xeno reject duplicate name", delegate { var t = Valid(BasicGenes()); PureAssert.Throws<ArgumentException>(delegate { InheritanceGeneExpansion108.ValidateXenotypes(new[] { t, t }, Engine()); }, "Invalid or duplicate"); });
            foreach (string name in new[] { "Bad", "INH_Xeno_", "INH_Xeno_bad-name" }) { string n = name; r.Add("xeno reject name " + n, delegate { Invalid(Template(n, "forge", "ja", "en", "dj", "de", BasicGenes()), Engine(), "Invalid or duplicate"); }); }
            r.Add("xeno reject culture", delegate { Invalid(Template("INH_Xeno_Test", "unknown", "ja", "en", "dj", "de", BasicGenes()), Engine(), "Invalid xenotype properties"); });
            for (int i = 0; i < 4; i++) { int field = i; r.Add("xeno reject empty text " + field, delegate { string[] values = { "ja", "en", "dj", "de" }; values[field] = " "; Invalid(Template("INH_Xeno_Test", "forge", values[0], values[1], values[2], values[3], BasicGenes()), Engine(), "Invalid xenotype properties"); }); }
            r.Add("xeno reject zero genes", delegate { Invalid(Valid(), Engine(), "Invalid xenotype properties"); });
            r.Add("xeno reject one gene", delegate { Invalid(Valid(BasicGenes()[0]), Engine(), "Invalid xenotype properties"); });
            r.Add("xeno reject duplicate gene", delegate { string g = BasicGenes()[0]; Invalid(Valid(g, g), Engine(), "Unknown or duplicate"); });
            r.Add("xeno reject unknown gene", delegate { Invalid(Valid(BasicGenes()[0], "INH_Gene_Unknown"), Engine(), "Unknown or duplicate"); });
            r.Add("xeno reject empty gene", delegate { Invalid(Valid(BasicGenes()[0], ""), Engine(), "Unknown or duplicate"); });
            r.Add("xeno reject exclusion collision", delegate { var e = new GeneLibraryEngine(new[] { Def("INH_Gene_A", 0, "group", null), Def("INH_Gene_B", 0, "group", null) }); var t = Valid("INH_Gene_A", "INH_Gene_B"); PureAssert.IsTrue(e.Evaluate(Entries(t)).SuppressedGenes.Count > 0); Invalid(t, e, "suppressed genes"); });
            r.Add("xeno reject metabolism below floor", delegate { var e = new GeneLibraryEngine(new[] { Def("INH_Gene_A", -5, null, null), Def("INH_Gene_B", -1, null, null) }); var t = Valid("INH_Gene_A", "INH_Gene_B"); PureAssert.IsTrue(e.Evaluate(Entries(t)).TotalMetabolicEfficiency < -5); Invalid(t, e, "metabolic floor"); });
            r.Add("xeno reject missing prerequisite", delegate { var e = new GeneLibraryEngine(new[] { Def("INH_Gene_A", 0, null, null), Def("INH_Gene_B", 0, null, "INH_Gene_A"), Def("INH_Gene_C", 0, null, null) }); Invalid(Valid("INH_Gene_B", "INH_Gene_C"), e, "Missing gene prerequisite"); });
        }
        private static void XmlTests(TestSuiteRunner r)
        {
            r.Add("xeno XML deterministic shuffled", delegate { var t = InheritanceGeneExpansion108.CreateStandardEightXenotypes(); var shuffled = new[] { t[4], t[1], t[7], t[0], t[5], t[2], t[6], t[3] }; PureAssert.AreEqual(InheritanceGeneExpansion108.ExportXenotypeDefsXml(t, Engine()), InheritanceGeneExpansion108.ExportXenotypeDefsXml(shuffled, Engine())); });
            r.Add("xeno XML round trip sorted names", delegate { var t = InheritanceGeneExpansion108.CreateStandardEightXenotypes(); var actual = InheritanceGeneExpansion108.VerifyXenotypeDefsXml(InheritanceGeneExpansion108.ExportXenotypeDefsXml(t, Engine())); PureAssert.AreEqual(8, actual.Count); PureAssert.IsTrue(t.Select(x => x.DefName).OrderBy(x => x, StringComparer.Ordinal).SequenceEqual(actual)); });
            r.Add("xeno XML reject null", delegate { PureAssert.Throws<ArgumentNullException>(delegate { InheritanceGeneExpansion108.VerifyXenotypeDefsXml(null); }); });
            r.Add("xeno XML reject empty", delegate { PureAssert.Throws<XmlException>(delegate { InheritanceGeneExpansion108.VerifyXenotypeDefsXml(""); }); });
            r.Add("xeno XML reject DTD", delegate { PureAssert.Throws<XmlException>(delegate { InheritanceGeneExpansion108.VerifyXenotypeDefsXml("<!DOCTYPE Defs [<!ENTITY x 'x'>]><Defs>&x;</Defs>"); }); });
            r.Add("xeno XML reject wrong root", delegate { PureAssert.Throws<InvalidOperationException>(delegate { InheritanceGeneExpansion108.VerifyXenotypeDefsXml("<Wrong/>"); }); });
            r.Add("xeno XML reject root attribute", delegate { RejectXml(d => d.DocumentElement.SetAttribute("bad", "x")); });
            r.Add("xeno XML reject item attribute", delegate { RejectXml(d => ((XmlElement)d.SelectSingleNode("/Defs/XenotypeDef")).SetAttribute("bad", "x")); });
            r.Add("xeno XML reject child attribute", delegate { RejectXml(d => ((XmlElement)d.SelectSingleNode("/Defs/XenotypeDef/label")).SetAttribute("bad", "x")); });
            r.Add("xeno XML reject gene attribute", delegate { RejectXml(d => ((XmlElement)d.SelectSingleNode("/Defs/XenotypeDef/genes/li")).SetAttribute("bad", "x")); });
            r.Add("xeno XML reject unknown item", delegate { RejectXml(d => d.DocumentElement.AppendChild(d.CreateElement("Unknown"))); });
            r.Add("xeno XML reject unknown field", delegate { RejectXml(d => d.SelectSingleNode("/Defs/XenotypeDef").AppendChild(d.CreateElement("unknown"))); });
            r.Add("xeno XML reject duplicate field", delegate { RejectXml(d => { var n = d.SelectSingleNode("/Defs/XenotypeDef/label"); n.ParentNode.AppendChild(n.CloneNode(true)); }); });
            foreach (string field in new[] { "defName", "label", "description", "inheritable", "genes" }) { string f = field; r.Add("xeno XML reject missing " + f, delegate { RejectXml(d => { var n = d.SelectSingleNode("/Defs/XenotypeDef/" + f); n.ParentNode.RemoveChild(n); }); }); }
            r.Add("xeno XML reject duplicate defName", delegate { RejectXml(d => { var nodes = d.SelectNodes("/Defs/XenotypeDef/defName"); nodes[1].InnerText = nodes[0].InnerText; }); });
            foreach (string value in new[] { "True", "1", "falsehood" }) { string v = value; r.Add("xeno XML reject bool " + v, delegate { RejectXml(d => d.SelectSingleNode("/Defs/XenotypeDef/inheritable").InnerText = v); }); }
            r.Add("xeno XML reject empty genes", delegate { RejectXml(d => d.SelectSingleNode("/Defs/XenotypeDef/genes").RemoveAll()); });
            r.Add("xeno XML reject unknown gene element", delegate { RejectXml(d => d.SelectSingleNode("/Defs/XenotypeDef/genes").AppendChild(d.CreateElement("unknown"))); });
            r.Add("xeno XML reject duplicate li", delegate { RejectXml(d => { var n = d.SelectSingleNode("/Defs/XenotypeDef/genes/li"); n.ParentNode.AppendChild(n.CloneNode(true)); }); });
            r.Add("xeno XML reject empty li", delegate { RejectXml(d => d.SelectSingleNode("/Defs/XenotypeDef/genes/li").InnerText = " "); });
        }
    }
}
