using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class ContentPackExportPlannerTests
    {
        private static XmlDocument Parse(string content)
        {
            var doc = new XmlDocument(); doc.XmlResolver = null;
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using (var reader = XmlReader.Create(new StringReader(content), settings)) doc.Load(reader);
            return doc;
        }
        private static PlannedPackFile File(string id, string path, string content)
        { return new PlannedPackFile(id, id + "/" + path, "Xml", content); }
        private static PlannedModPack Pack(string id, string[] deps, string[] defs, params PlannedPackFile[] files)
        { return new PlannedModPack(id, id, deps, new string[0], defs, files); }
        private static PlannedPackFile About(string id, string xml)
        { return File(id, "About/About.xml", xml); }
        private const string GoodAbout = "<ModMetaData><supportedVersions><li>1.7</li></supportedVersions></ModMetaData>";
        private static PlannedModPack Basic(string id, params string[] deps)
        { return Pack(id, deps, new string[0], About(id, GoodAbout)); }
        private static void Reject(string code, params PlannedModPack[] packs)
        {
            var result = ContentPackExportPlanner.ValidatePlan(packs);
            PureAssert.IsFalse(result.Passed);
            PureAssert.IsTrue(result.Violations.Any(v => v.StartsWith(code, StringComparison.Ordinal)));
        }
        private static void Set(object value, string property, object data)
        { value.GetType().GetProperty(property).GetSetMethod(true).Invoke(value, new object[] { data }); }
        private static HashSet<string> Keys(PlannedModPack pack, string language)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var file in pack.Files.Where(f => f.RelativePath.Contains("/Languages/" + language + "/Keyed/")))
                foreach (XmlNode node in Parse(file.Utf8Content).DocumentElement.ChildNodes)
                {
                    var element = node as XmlElement; if (element == null) continue;
                    PureAssert.IsTrue(keys.Add(element.Name));
                    PureAssert.IsFalse(String.IsNullOrWhiteSpace(element.InnerText));
                }
            return keys;
        }
        public static void Register(TestSuiteRunner runner)
        {
            var plan = ContentPackExportPlanner.BuildFullPlan();
            runner.Add("pack plan clean", delegate { PureAssert.IsTrue(plan.ValidationReport.Passed); PureAssert.AreEqual(0, plan.ValidationReport.Violations.Count); });
            runner.Add("pack count 19", delegate { PureAssert.AreEqual(19, plan.Packs.Count); });
            runner.Add("pack kinds", delegate {
                PureAssert.AreEqual(1, plan.Packs.Count(p => p.PackId == "Inheritance.Genes"));
                foreach (string kind in new[] { "Architecture", "Arsenal", "Species" }) PureAssert.AreEqual(6, plan.Packs.Count(p => p.PackId.StartsWith("Inheritance." + kind + ".", StringComparison.Ordinal)));
            });
            runner.Add("pack gene and xenotype exact ownership", delegate {
                var expected = new HashSet<string>(InheritanceGeneExpansion300.CreateCombined300().Select(x => x.DefName), StringComparer.Ordinal);
                PureAssert.AreEqual(300, expected.Count);
                var xenos = InheritanceGeneExpansion300.CreateStandardSixteenXenotypes(); PureAssert.AreEqual(16, xenos.Count);
                expected.UnionWith(xenos.Select(x => x.DefName));
                expected.UnionWith(InheritanceGeneExpansion300.CreateCombined300().Select(x => "INH_" + x.Category.ToString()));
                PureAssert.IsTrue(expected.SetEquals(plan.Packs.Single(p => p.PackId == "Inheritance.Genes").OwnedDefNames));
            });
            runner.Add("pack culture exact ownership", delegate {
                var items = SixCultureContentCatalogue.CreateStandard60(); PureAssert.AreEqual(60, items.Count);
                foreach (var pack in plan.Packs.Where(p => p.PackId.StartsWith("Inheritance.Architecture.") || p.PackId.StartsWith("Inheritance.Arsenal.")))
                    PureAssert.IsTrue(new HashSet<string>(items.Where(i => i.PackId == pack.PackageId).Select(i => i.DefName)).SetEquals(pack.OwnedDefNames));
                PureAssert.AreEqual(60, plan.Packs.Where(p => p.PackId.StartsWith("Inheritance.Architecture.") || p.PackId.StartsWith("Inheritance.Arsenal.")).Sum(p => p.OwnedDefNames.Count));
            });
            runner.Add("pack species exact ownership", delegate {
                var profiles = InheritanceSixSpeciesCatalog.CreateStandardSix(); PureAssert.AreEqual(6, profiles.Count);
                foreach (var profile in profiles) PureAssert.IsTrue(plan.Packs.Single(p => p.PackageId == "inheritance.species." + profile.CultureKey).OwnedDefNames.SequenceEqual(new[] { profile.DefName }));
            });
            runner.Add("pack paths unique", delegate { PureAssert.AreEqual(plan.AllFiles.Count, plan.AllFiles.Select(f => f.RelativePath).Distinct(StringComparer.OrdinalIgnoreCase).Count()); });
            runner.Add("pack owned names unique", delegate { var defs = plan.Packs.SelectMany(p => p.OwnedDefNames).ToList(); PureAssert.AreEqual(defs.Count, defs.Distinct(StringComparer.Ordinal).Count()); });
            runner.Add("pack deterministic digest and bytes", delegate {
                var second = ContentPackExportPlanner.BuildFullPlan(); PureAssert.AreEqual(plan.ValidationReport.PlanBundleDigest, second.ValidationReport.PlanBundleDigest);
                PureAssert.AreEqual(plan.AllFiles.Count, second.AllFiles.Count);
                foreach (var file in plan.AllFiles) { var other = second.AllFiles.Single(f => f.RelativePath == file.RelativePath); PureAssert.IsTrue(Encoding.UTF8.GetBytes(file.Utf8Content).SequenceEqual(Encoding.UTF8.GetBytes(other.Utf8Content))); }
            });
            runner.Add("pack graph is acyclic", delegate { PureAssert.IsFalse(ContentPackExportPlanner.ValidatePlan(plan).Violations.Any(v => v.StartsWith("DependencyCycle:") || v.StartsWith("SelfDependency:"))); });
            foreach (var item in plan.Packs)
            {
                var pack = item;
                runner.Add("pack about " + pack.PackId, delegate {
                    var about = pack.Files.Single(f => f.RelativePath.EndsWith("/About/About.xml")); var doc = Parse(about.Utf8Content);
                    PureAssert.IsTrue(doc.SelectSingleNode("/ModMetaData/supportedVersions/li[text()='1.7']") != null);
                    PureAssert.IsTrue(about.Utf8Content.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) < 0);
                });
                runner.Add("pack HAR " + pack.PackId, delegate {
                    var doc = Parse(pack.Files.Single(f => f.RelativePath.EndsWith("/About/About.xml")).Utf8Content);
                    bool har = doc.SelectNodes("/ModMetaData/modDependencies/li/packageId").Cast<XmlNode>().Any(n => n.InnerText.Equals("erdelf.humanoidalienraces", StringComparison.OrdinalIgnoreCase));
                    PureAssert.AreEqual(pack.PackId.StartsWith("Inheritance.Species."), har);
                });
                runner.Add("pack definition file " + pack.PackId, delegate { PureAssert.IsTrue(pack.Files.Any(f => (f.RelativePath.Contains("/Defs/") && f.ContentKind == "DefsXml") || (f.RelativePath.Contains("/Data/SpeciesProfiles/") && f.ContentKind == "ProfileXml"))); });
                runner.Add("pack loader roots " + pack.PackId, delegate { foreach (var f in pack.Files) { if (f.RelativePath.IndexOf("/Defs/", StringComparison.OrdinalIgnoreCase) >= 0) PureAssert.AreEqual("Defs", Parse(f.Utf8Content).DocumentElement.Name); if (f.ContentKind == "ProfileXml") { PureAssert.IsTrue(f.RelativePath.Contains("/Data/SpeciesProfiles/")); PureAssert.AreEqual("InheritanceSpeciesProfiles", Parse(f.Utf8Content).DocumentElement.Name); } } });
                runner.Add("pack XML definitions match ownership " + pack.PackId, delegate {
                    var names = new List<string>();
                    foreach (var file in pack.Files.Where(f => f.ContentKind == "DefsXml" || f.ContentKind == "ProfileXml")) {
                        var doc = Parse(file.Utf8Content);
                        string xpath = file.ContentKind == "ProfileXml" ? "/InheritanceSpeciesProfiles/species/defName" : "/Defs/*/defName";
                        foreach (XmlNode node in doc.SelectNodes(xpath)) names.Add(node.InnerText);
                    }
                    PureAssert.AreEqual(pack.OwnedDefNames.Count, names.Count);
                    PureAssert.AreEqual(names.Count, names.Distinct(StringComparer.Ordinal).Count());
                    PureAssert.IsTrue(new HashSet<string>(names, StringComparer.Ordinal).SetEquals(pack.OwnedDefNames));
                });
                runner.Add("pack EN files " + pack.PackId, delegate { PureAssert.IsTrue(pack.Files.Any(f => f.RelativePath.Contains("/Languages/English/Keyed/"))); PureAssert.IsTrue(Keys(pack, "English").Count > 0); });
                runner.Add("pack JA files " + pack.PackId, delegate { PureAssert.IsTrue(pack.Files.Any(f => f.RelativePath.Contains("/Languages/Japanese/Keyed/"))); PureAssert.IsTrue(Keys(pack, "Japanese").Count > 0); });
                runner.Add("pack language parity " + pack.PackId, delegate { PureAssert.IsTrue(Keys(pack, "English").SetEquals(Keys(pack, "Japanese"))); });
                runner.Add("pack strict XML " + pack.PackId, delegate { foreach (var f in pack.Files) { PureAssert.IsTrue(f.RelativePath.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)); PureAssert.IsTrue(Parse(f.Utf8Content).DocumentElement != null); } });
            }
            Negative(runner);
        }
        private static void Negative(TestSuiteRunner r)
        {
            r.Add("pack reject empty", delegate { Reject("EmptyPackList"); });
            r.Add("pack reject null pack", delegate { Reject("InvalidPack", (PlannedModPack)null); });
            r.Add("pack reject missing about", delegate { Reject("MissingAboutXml", Pack("test.a", new string[0], new string[0])); });
            r.Add("pack reject duplicate pack", delegate { Reject("DuplicatePackId", Basic("test.a"), Basic("test.a")); });
            r.Add("pack reject duplicate path", delegate { var f = About("test.a", GoodAbout); Reject("DuplicateRelativePath", Pack("test.a", new string[0], new string[0], f, f)); });
            r.Add("pack reject duplicate name", delegate { Reject("DuplicateOwnedDefName", Pack("test.a", new string[0], new[] { "def" }, About("test.a", GoodAbout)), Pack("test.b", new string[0], new[] { "def" }, About("test.b", GoodAbout))); });
            r.Add("pack reject malformed XML", delegate { Reject("InvalidXml", Pack("test.a", new string[0], new string[0], About("test.a", "<bad>"))); });
            r.Add("pack reject DTD", delegate { Reject("InvalidXml", Pack("test.a", new string[0], new string[0], About("test.a", "<!DOCTYPE x><x/>"))); });
            r.Add("pack reject XXE", delegate { Reject("InvalidXml", Pack("test.a", new string[0], new string[0], About("test.a", "<!DOCTYPE x [<!ENTITY x SYSTEM 'file:///secret'>]><x>&x;</x>"))); });
            r.Add("pack reject about anomaly", delegate { Reject("AnomalyReference", Pack("test.a", new string[0], new string[0], About("test.a", GoodAbout.Replace("</ModMetaData>", "<x>ludeon.rimworld.anomaly</x></ModMetaData>")))); });
            r.Add("pack reject defs anomaly", delegate { Reject("AnomalyReference", Pack("test.a", new string[0], new string[0], About("test.a", GoodAbout), File("test.a", "Defs/a.xml", "<Defs>AnOmAlY</Defs>"))); });
            r.Add("pack reject missing version", delegate { Reject("MissingSupportedVersion17", Pack("test.a", new string[0], new string[0], About("test.a", "<ModMetaData/>"))); });
            r.Add("pack reject wrong version", delegate { Reject("MissingSupportedVersion17", Pack("test.a", new string[0], new string[0], About("test.a", GoodAbout.Replace("1.7", "1.6")))); });
            r.Add("pack reject about root", delegate { Reject("MissingSupportedVersion17", Pack("test.a", new string[0], new string[0], About("test.a", "<Wrong/>"))); });
            r.Add("pack reject missing JA key", delegate { TranslationReject("MissingJapaneseKey", "<a>x</a>", ""); });
            r.Add("pack reject extra JA key", delegate { TranslationReject("ExtraJapaneseKey", "", "<a>x</a>"); });
            r.Add("pack reject empty EN", delegate { TranslationReject("EmptyTranslationValue", "<a/>", "<a>x</a>"); });
            r.Add("pack reject empty JA", delegate { TranslationReject("EmptyTranslationValue", "<a>x</a>", "<a> </a>"); });
            r.Add("pack reject duplicate EN", delegate { TranslationReject("DuplicateTranslationKey", "<a>x</a><a>y</a>", "<a>x</a>"); });
            r.Add("pack reject duplicate JA", delegate { TranslationReject("DuplicateTranslationKey", "<a>x</a>", "<a>x</a><a>y</a>"); });
            r.Add("pack reject bad translation root", delegate { Reject("InvalidKeyedRoot", Pack("test.a", new string[0], new string[0], About("test.a", GoodAbout), File("test.a", "Languages/English/Keyed/a.xml", "<Wrong/>"))); });
            r.Add("pack reject two cycle", delegate { Reject("DependencyCycle", Basic("test.a", "test.b"), Basic("test.b", "test.a")); });
            r.Add("pack reject three cycle", delegate { Reject("DependencyCycle", Basic("test.a", "test.b"), Basic("test.b", "test.c"), Basic("test.c", "test.a")); });
            r.Add("pack reject self dependency", delegate { Reject("SelfDependency", Basic("test.a", "test.a")); });
            r.Add("pack reject tampered hash", delegate { var f = About("test.a", GoodAbout); Set(f, "Sha256", new string('0', 64)); Reject("Sha256Mismatch", Pack("test.a", new string[0], new string[0], f)); });
            r.Add("pack reject tampered length", delegate { var f = About("test.a", GoodAbout); Set(f, "Utf8ByteLength", f.Utf8ByteLength + 1); Reject("Utf8ByteLengthMismatch", Pack("test.a", new string[0], new string[0], f)); });
            r.Add("pack reject mismatched file owner", delegate { Reject("FilePackMismatch", Pack("test.a", new string[0], new string[0], About("test.b", GoodAbout))); });
            r.Add("pack reject invalid id", delegate { Reject("InvalidPackId", Basic("invalid")); });
            r.Add("pack reject null file", delegate { Reject("InvalidFile", Pack("test.a", new string[0], new string[0], About("test.a", GoodAbout), null)); });
        }
        private static void TranslationReject(string code, string english, string japanese)
        {
            const string id = "test.a";
            Reject(code, Pack(id, new string[0], new string[0], About(id, GoodAbout), File(id, "Languages/English/Keyed/a.xml", "<LanguageData>" + english + "</LanguageData>"), File(id, "Languages/Japanese/Keyed/a.xml", "<LanguageData>" + japanese + "</LanguageData>")));
        }
    }
}
