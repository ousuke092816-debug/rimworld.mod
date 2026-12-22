using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class GeneInheritanceAndGenepackTests
    {
        private const string P = "INH_Gene_";
        private static GeneDefinition Gene(string name, int metabolism, string tag, string prerequisite, bool extractable, bool heritable)
        { return new GeneDefinition(P + name, "forge", GeneTier.Base, GeneCategory.Metabolism, name, name, metabolism, 1, tag, prerequisite, "effect", null, extractable, heritable); }
        private static GeneLibraryEngine Catalog()
        {
            return new GeneLibraryEngine(new GeneDefinition[] {
                Gene("A", 5, "pair", null, true, true), Gene("B", -5, "pair", null, true, true),
                Gene("C", 1, null, null, true, true), Gene("D", -1, null, null, true, true),
                Gene("E", 0, null, P + "C", true, true), Gene("F", 0, null, P + "E", true, true),
                Gene("Hidden", 0, null, null, false, true), Gene("Nonheritable", 0, null, null, true, false),
                Gene("Blocked", 0, null, null, true, true), Gene("Missing", 0, null, null, true, true)
            });
        }
        private static GeneInheritanceModel Model(GeneLibraryEngine catalog)
        {
            List<GenePackRule> rules = new List<GenePackRule>();
            foreach (GeneDefinition g in catalog.AllDefinitions)
                if (g.DefName != P + "Missing") rules.Add(new GenePackRule(g.DefName, g.DefName != P + "Blocked", g.DefName == P + "C" ? 2 : 0));
            return new GeneInheritanceModel(catalog, rules);
        }
        private static List<PawnGeneEntry> Entries(IEnumerable<string> names, GeneLayer layer)
        { List<PawnGeneEntry> result = new List<PawnGeneEntry>(); foreach (string name in names) result.Add(new PawnGeneEntry(name, layer)); return result; }
        private static string Join(IEnumerable<string> names) { return String.Join(",", new List<string>(names).ToArray()); }
        private static string Mutate(string xml, string path, string attr, string value)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(xml);
            XmlElement element = (XmlElement)doc.SelectSingleNode(path);
            if (value == null) element.RemoveAttribute(attr); else element.SetAttribute(attr, value);
            return doc.OuterXml;
        }
        public static void Register(TestSuiteRunner runner)
        {
            GeneLibraryEngine catalog = Catalog(); GeneInheritanceModel model = Model(catalog);
            GeneLibraryEngine real = InheritanceGeneExpansion300.CreateEngine300();
            List<GenePackRule> allRules = new List<GenePackRule>();
            foreach (GeneDefinition gene in real.AllDefinitions) allRules.Add(new GenePackRule(gene.DefName, true, 0));
            GeneInheritanceModel realModel = new GeneInheritanceModel(real, allRules);
            var templates = InheritanceGeneExpansion300.CreateStandardSixteenXenotypes();
            runner.Add("44B sixteen xenotypes", delegate { PureAssert.AreEqual(16, templates.Count); });
            for (int i = 0; i < templates.Count; i++) for (int j = 0; j < templates.Count; j++)
            {
                int a = i, b = j;
                runner.Add("44B cross " + a + " " + b, delegate {
                    var pa = Entries(templates[a].GeneDefNames, GeneLayer.Endo); var pb = Entries(templates[b].GeneDefNames, GeneLayer.Endo);
                    var child = realModel.Inherit(pa, pb, "cross-seed");
                    PureAssert.AreEqual(Join(child), Join(realModel.Inherit(pb, pa, "cross-seed")));
                    PureAssert.AreEqual(Join(child), Join(realModel.Inherit(pa, pb, "cross-seed")));
                    HashSet<string> parents = new HashSet<string>(templates[a].GeneDefNames); parents.UnionWith(templates[b].GeneDefNames);
                    foreach (string name in child) PureAssert.IsTrue(parents.Contains(name));
                    foreach (string error in realModel.Audit(child, 10000, 10000, true).Errors)
                        PureAssert.IsFalse(error.StartsWith("Conflict:") || error.StartsWith("Prerequisite:") || error.StartsWith("Duplicate:"));
                });
            }
            runner.Add("44B conflicts resolve deterministically", delegate { var p = Entries(new string[] { P + "A", P + "B" }, GeneLayer.Endo); var c = model.Inherit(p, p, "s"); PureAssert.AreEqual(1, c.Count); PureAssert.AreEqual(Join(c), Join(model.Inherit(p, p, "s"))); });
            runner.Add("44B excludes xeno and nonheritable", delegate { var p = Entries(new string[] { P + "Nonheritable" }, GeneLayer.Endo); p.Add(new PawnGeneEntry(P + "C", GeneLayer.Xeno)); PureAssert.AreEqual(0, model.Inherit(p, p, "s").Count); });
            runner.Add("44B shared endogene inherited", delegate { var p = Entries(new string[] { P + "C" }, GeneLayer.Endo); PureAssert.AreEqual(P + "C", model.Inherit(p, p, "s")[0]); });
            runner.Add("44B orphan chain removed", delegate { var p = Entries(new string[] { P + "E", P + "F" }, GeneLayer.Endo); PureAssert.AreEqual(0, model.Inherit(p, p, "s").Count); });
            runner.Add("44B full prerequisite chain retained", delegate { var p = Entries(new string[] { P + "C", P + "E", P + "F" }, GeneLayer.Endo); PureAssert.AreEqual(3, model.Inherit(p, p, "s").Count); });
            runner.Add("44B audit missing prerequisite", delegate { PureAssert.IsTrue(model.Audit(new string[] { P + "E" }, 10, 10, true).Errors.Contains("Prerequisite:" + P + "E")); });
            runner.Add("44B audit prerequisite satisfied", delegate { PureAssert.IsTrue(model.Audit(new string[] { P + "C", P + "E" }, 10, 10, true).IsValid); });
            runner.Add("44B assembly duplicate rejected", delegate { PureAssert.IsTrue(model.Audit(new string[] { P + "C", P + "C" }, 10, 10, true).Errors.Contains("Duplicate:" + P + "C")); });
            runner.Add("44B assembly conflict rejected", delegate { PureAssert.IsTrue(model.Audit(new string[] { P + "A", P + "B" }, 10, 10, true).Errors.Contains("Conflict:pair")); });
            runner.Add("44B assembly missing rule rejected", delegate { PureAssert.IsTrue(model.Audit(new string[] { P + "Missing" }, 10, 10, true).Errors.Contains("MissingRule:" + P + "Missing")); });
            runner.Add("44B assembly nongeneratable rejected", delegate { PureAssert.IsTrue(model.Audit(new string[] { P + "Blocked" }, 10, 10, true).Errors.Contains("NotGeneratable:" + P + "Blocked")); });
            runner.Add("44B assembly complexity limit", delegate { PureAssert.IsTrue(model.Audit(new string[] { P + "C" }, 0, 2, true).Errors.Contains("Complexity")); PureAssert.IsTrue(model.Audit(new string[] { P + "C" }, 1, 2, true).IsValid); });
            runner.Add("44B assembly archite limit", delegate { PureAssert.IsTrue(model.Audit(new string[] { P + "C" }, 1, 1, true).Errors.Contains("Archite")); PureAssert.IsTrue(model.Audit(new string[] { P + "C" }, 1, 2, true).IsValid); });
            runner.Add("44B improved tier disallowed", delegate { GeneDefinition improved = null; foreach (GeneDefinition g in real.AllDefinitions) if (g.Tier == GeneTier.Improved) { improved = g; break; } PureAssert.IsNotNull(improved); var result = realModel.Audit(new string[] { improved.DefName }, 100, 100, false); PureAssert.IsTrue(result.Errors.Contains("Tier:" + improved.DefName)); PureAssert.IsFalse(realModel.Audit(new string[] { improved.DefName }, 100, 100, true).Errors.Contains("Tier:" + improved.DefName)); });
            runner.Add("44B assembly unknown gene rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { model.Audit(new string[] { "unknown" }, 10, 10, true); }); });
            runner.Add("44B extraction negative cooldown rejected", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { model.Extract(Entries(new string[] { P + "C" }, GeneLayer.Endo), 1, 0, -1, 1, true, "s"); }); });
            string[][] sets = { new string[] { P + "B", P + "D" }, new string[] { P + "B" }, new string[] { P + "B", P + "C" }, new string[] { P + "A", P + "D" }, new string[] { P + "A" }, new string[] { P + "A", P + "C" } };
            int[] totals = { -6, -5, -4, 4, 5, 6 };
            for (int i = 0; i < totals.Length; i++) { int n = i; runner.Add("44B metabolism boundary " + totals[i], delegate { var audit = model.Audit(sets[n], 10, 10, true); PureAssert.AreEqual(totals[n], audit.Metabolism); PureAssert.AreEqual(Math.Abs(totals[n]) > 5, audit.Errors.Contains("Metabolism")); }); }
            runner.Add("44B extraction filter", delegate { var p = Entries(new string[] { P + "C", P + "Blocked", P + "Hidden", P + "Missing" }, GeneLayer.Endo); var r = model.Extract(p, 10, 10, 5, 10, true, "s"); PureAssert.IsTrue(r.Succeeded); PureAssert.AreEqual(P + "C", Join(r.Genes)); PureAssert.AreEqual(15, r.NextAvailableDay); });
            runner.Add("44B extraction cooldown before boundary", delegate { var r = model.Extract(Entries(new string[] { P + "C" }, GeneLayer.Endo), 9, 10, 5, 1, true, "s"); PureAssert.AreEqual("Cooldown", r.RejectionCode); PureAssert.AreEqual(10, r.NextAvailableDay); PureAssert.AreEqual(0, r.Genes.Count); });
            runner.Add("44B extraction unsafe", delegate { var r = model.Extract(Entries(new string[] { P + "C" }, GeneLayer.Endo), 10, 10, 5, 1, false, "s"); PureAssert.AreEqual("Unsafe", r.RejectionCode); PureAssert.AreEqual(10, r.NextAvailableDay); });
            runner.Add("44B extraction no eligible", delegate { PureAssert.AreEqual("NoEligibleGenes", model.Extract(Entries(new string[] { P + "Blocked" }, GeneLayer.Endo), 10, 0, 5, 1, true, "s").RejectionCode); });
            runner.Add("44B extraction deterministic count", delegate { var p = Entries(new string[] { P + "A", P + "C", P + "D" }, GeneLayer.Endo); var r = model.Extract(p, 10, 0, 0, 2, true, "s"); PureAssert.AreEqual(2, r.Genes.Count); PureAssert.AreEqual(10, r.NextAvailableDay); PureAssert.AreEqual(Join(r.Genes), Join(model.Extract(p, 10, 0, 0, 2, true, "s").Genes)); });
            for (int i = 0; i < 24; i++) { int n = i; runner.Add("44B XML round trip " + n, delegate { string[] genes = n % 2 == 0 ? new string[] { P + "C", P + "A" } : new string[0]; var state = new GeneInheritanceState(genes, n); string xml = GeneInheritanceXmlCodec.Write(state, catalog); var copy = GeneInheritanceXmlCodec.Read(xml, catalog); PureAssert.AreEqual(n, copy.NextAvailableDay); PureAssert.AreEqual(Join(state.Genes), Join(copy.Genes)); PureAssert.AreEqual(GeneInheritanceXmlCodec.StateDigest(state), GeneInheritanceXmlCodec.StateDigest(copy)); PureAssert.AreEqual(xml, GeneInheritanceXmlCodec.Write(copy, catalog)); }); }
            string original = GeneInheritanceXmlCodec.Write(new GeneInheritanceState(new string[] { P + "A", P + "C" }, 15), catalog);
            string[,] changes = { { "version", "2" }, { "version", null }, { "nextDay", null }, { "nextDay", "16" }, { "nextDay", "-1" }, { "nextDay", "015" }, { "nextDay", "+15" }, { "nextDay", " 15" }, { "nextDay", "2147483648" }, { "nextDay", "x" }, { "digest", null }, { "digest", "bad" }, { "digest", "" }, { "extra", "x" } };
            for (int i = 0; i < changes.GetLength(0); i++) { int n = i; runner.Add("44B XML root tamper " + n, delegate { PureAssert.Throws<FormatException>(delegate { GeneInheritanceXmlCodec.Read(Mutate(original, "/GeneInheritance", changes[n, 0], changes[n, 1]), catalog); }); }); }
            string[,] edits = { { "def", null }, { "def", "unknown" }, { "def", P + "B" }, { "def", P + "C" }, { "extra", "x" } };
            for (int i = 0; i < edits.GetLength(0); i++) { int n = i; runner.Add("44B XML gene tamper " + n, delegate { PureAssert.Throws<FormatException>(delegate { GeneInheritanceXmlCodec.Read(Mutate(original, "/GeneInheritance/Gene[1]", edits[n, 0], edits[n, 1]), catalog); }); }); }
            runner.Add("44B XML DTD rejected", delegate { PureAssert.Throws<XmlException>(delegate { GeneInheritanceXmlCodec.Read("<!DOCTYPE GeneInheritance [<!ENTITY x 'x'>]>" + original, catalog); }); });
            runner.Add("44B XML unexpected child rejected", delegate { PureAssert.Throws<FormatException>(delegate { GeneInheritanceXmlCodec.Read(original.Replace("</GeneInheritance>", "<Unexpected /></GeneInheritance>"), catalog); }); });
            runner.Add("44B XML extra text rejected", delegate { PureAssert.Throws<FormatException>(delegate { GeneInheritanceXmlCodec.Read(original.Replace("</GeneInheritance>", "text</GeneInheritance>"), catalog); }); });
            runner.Add("44B XML gene nested content rejected", delegate { PureAssert.Throws<FormatException>(delegate { GeneInheritanceXmlCodec.Read(original.Replace(" />", ">x</Gene>"), catalog); }); });
            runner.Add("44B XML malformed rejected", delegate { PureAssert.Throws<XmlException>(delegate { GeneInheritanceXmlCodec.Read("<GeneInheritance>", catalog); }); });
        }
    }
}
