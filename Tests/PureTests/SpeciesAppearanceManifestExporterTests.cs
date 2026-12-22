using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class SpeciesAppearanceManifestExporterTests
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Concepts = { "M1-Stargrave-male-female.png", "M2-Ironwood-male-female.png", "M3-Hearth-male-female-corrected.png", "M4-Whitecrown-male-female.png", "M5-Tidering-male-female.png", "M6-Skymarker-male-female.png" };
        private static readonly string[] Genders = { "Male", "Female" };
        private static readonly string[] Parts = { "Body", "Head" };
        private static readonly string[] Directions = { "south", "east", "north" };
        private static List<SpeciesAppearanceEntry> Entries() { return new List<SpeciesAppearanceEntry>(SpeciesAppearanceManifestExporter.CreateStandardManifest()); }
        private static List<ModuleContractDefinition> Modules() { return new List<ModuleContractDefinition>(InheritanceModuleGraph.CreateStandardManifest()); }
        private static string Manifest() { return SpeciesAppearanceManifestExporter.ExportManifestXml(Entries(), Modules()); }
        private static XmlDocument Parse(string text)
        {
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(text)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
        }
        private static SpeciesAppearanceEntry Copy(SpeciesAppearanceEntry e, string concept, string path, string hair, IEnumerable<SpeciesAppearanceAsset> assets)
        { return new SpeciesAppearanceEntry(e.Profile, concept, path, e.BodyTypeMale, e.BodyTypeFemale, e.HeadTypeMale, e.HeadTypeFemale, hair, e.SkinRule, e.ColorChannelRule, assets); }
        private static void Reject(List<SpeciesAppearanceEntry> entries, List<ModuleContractDefinition> modules)
        { PureAssert.Throws<ArgumentException>(delegate { SpeciesAppearanceManifestExporter.ExportManifestXml(entries, modules); }); }
        private static void CheckAsset(int index, string gender, string part, string direction)
        {
            XmlDocument doc = Parse(Manifest());
            string xpath = "/SpeciesAppearanceManifest/species[@concept='M" + (index + 1) + "']/texture[@gender='" + gender + "' and @part='" + part + "' and @direction='" + direction + "']";
            XmlNodeList nodes = doc.SelectNodes(xpath);
            PureAssert.AreEqual(1, nodes.Count);
            PureAssert.AreEqual("Inheritance/Species/" + Cultures[index] + "/" + part + "/" + gender + (part == "Head" ? "_AverageNormal" : "") + "_" + direction, nodes[0].InnerText);
        }
        private static Dictionary<string, string> Keys(string xml)
        {
            XmlDocument doc = Parse(xml); PureAssert.AreEqual("LanguageData", doc.DocumentElement.Name);
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (XmlNode n in doc.DocumentElement.ChildNodes) { XmlElement e = n as XmlElement; if (e != null) { PureAssert.IsFalse(result.ContainsKey(e.Name)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(e.InnerText)); result.Add(e.Name, e.InnerText); } }
            return result;
        }
        public static void Register(TestSuiteRunner runner)
        {
            for (int i = 0; i < Cultures.Length; i++)
            {
                int index = i;
                foreach (string g in Genders) foreach (string p in Parts) foreach (string d in Directions)
                { string gender = g, part = p, direction = d; runner.Add("appearance asset " + Cultures[index] + " " + gender + " " + part + " " + direction, delegate { CheckAsset(index, gender, part, direction); }); }
                runner.Add("appearance concept " + Cultures[index], delegate {
                    XmlNode n = Parse(Manifest()).SelectSingleNode("/SpeciesAppearanceManifest/species[@concept='M" + (index + 1) + "']");
                    PureAssert.IsNotNull(n); PureAssert.AreEqual(Cultures[index], n.Attributes["culture"].Value);
                    PureAssert.AreEqual("Art/Concepts/Species-v10-stronger/" + Concepts[index], n.SelectSingleNode("conceptPath").InnerText);
                });
                foreach (string g in Genders) { string gender = g; runner.Add("appearance gender " + Cultures[index] + " " + gender, delegate {
                    XmlNodeList nodes = Parse(Manifest()).SelectNodes("/SpeciesAppearanceManifest/species[@culture='" + Cultures[index] + "']/texture[@gender='" + gender + "']"); PureAssert.AreEqual(6, nodes.Count);
                }); }
                runner.Add("appearance HAR " + Cultures[index], delegate {
                    ModuleContractDefinition found = Modules().Find(delegate(ModuleContractDefinition m) { return m.PackageId == "inheritance.species." + Cultures[index]; });
                    PureAssert.IsNotNull(found); PureAssert.IsTrue(found.IsSpeciesPack); PureAssert.IsTrue(found.RequiredDependencies.Contains(InheritanceModuleGraph.HarPackageId));
                });
            }
            runner.Add("appearance XML outputs", delegate {
                PureAssert.AreEqual("SpeciesAppearanceManifest", Parse(Manifest()).DocumentElement.Name);
                PureAssert.AreEqual(6, Parse(Manifest()).SelectNodes("/SpeciesAppearanceManifest/species").Count);
                PureAssert.AreEqual(6, Parse(SpeciesAppearanceManifestExporter.ExportAlienRaceDefsXml(Entries(), Modules())).SelectNodes("/Defs/AlienRace.ThingDef_AlienRace").Count);
                Keys(SpeciesAppearanceManifestExporter.ExportKeyedXml(Entries(), Modules(), false)); Keys(SpeciesAppearanceManifestExporter.ExportKeyedXml(Entries(), Modules(), true));
            });
            runner.Add("appearance HAR race definitions use valid humanlike structure", delegate {
                XmlDocument doc = Parse(SpeciesAppearanceManifestExporter.ExportAlienRaceDefsXml(Entries(), Modules()));
                foreach (XmlNode n in doc.SelectNodes("/Defs/AlienRace.ThingDef_AlienRace")) {
                    PureAssert.AreEqual("BasePawn", n.Attributes["ParentName"].Value); PureAssert.AreEqual("erdelf.humanoidalienraces", n.Attributes["MayRequire"].Value);
                    PureAssert.AreEqual("Humanlike", n.SelectSingleNode("race/intelligence").InnerText); PureAssert.AreEqual("Human", n.SelectSingleNode("race/body").InnerText); PureAssert.AreEqual(5, n.SelectNodes("race/lifeStageAges/li").Count);
                    PureAssert.IsNotNull(n.SelectSingleNode("statBases/MoveSpeed")); PureAssert.AreEqual("CorpsesHumanlike", n.SelectSingleNode("alienRace/generalSettings/corpseCategory").InnerText);
                    PureAssert.AreEqual(2, n.SelectNodes("alienRace/generalSettings/alienPartGenerator/headTypes/li").Count); PureAssert.AreEqual(4, n.SelectNodes("alienRace/generalSettings/alienPartGenerator/bodyTypes/li").Count); PureAssert.AreEqual(2, n.SelectNodes("alienRace/generalSettings/alienPartGenerator/bodyTypes/li[@MayRequire='Ludeon.RimWorld.Biotech']").Count);
                    PureAssert.AreEqual("CutoutSkin", n.SelectSingleNode("alienRace/graphicPaths/skinShader").InnerText); PureAssert.IsNull(n.SelectSingleNode("alienRace/graphicPaths/body")); PureAssert.IsNull(n.SelectSingleNode("alienRace/graphicPaths/head"));
                }
            });
            runner.Add("appearance parser prohibits DTD", delegate { PureAssert.Throws<XmlException>(delegate { Parse("<!DOCTYPE x [<!ENTITY e 'x'>]><x>&e;</x>"); }); });
            runner.Add("appearance paths unique and safe", delegate {
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (XmlNode n in Parse(Manifest()).SelectNodes("/SpeciesAppearanceManifest/species/texture")) {
                    PureAssert.IsTrue(seen.Add(n.InnerText)); foreach (string segment in n.InnerText.Split('/')) { PureAssert.IsTrue(segment.Length > 0 && segment != "." && segment != ".."); foreach (char c in segment) PureAssert.IsTrue((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'); }
                } PureAssert.AreEqual(72, seen.Count);
            });
            runner.Add("appearance keyed parity and values", delegate {
                Dictionary<string, string> en = Keys(SpeciesAppearanceManifestExporter.ExportKeyedXml(Entries(), Modules(), false));
                Dictionary<string, string> ja = Keys(SpeciesAppearanceManifestExporter.ExportKeyedXml(Entries(), Modules(), true));
                PureAssert.AreEqual(12, en.Count); PureAssert.AreEqual(en.Count, ja.Count);
                foreach (SpeciesAppearanceEntry e in Entries()) { string prefix = "INH_Appearance_" + e.ConceptId; PureAssert.AreEqual(e.Profile.DisplayNameEn, en[prefix + "_Label"]); PureAssert.AreEqual(e.Profile.DisplayNameJa, ja[prefix + "_Label"]); PureAssert.AreEqual(e.Profile.DescriptionEn, en[prefix + "_Description"]); PureAssert.AreEqual(e.Profile.DescriptionJa, ja[prefix + "_Description"]); }
                foreach (string key in en.Keys) PureAssert.IsTrue(ja.ContainsKey(key));
            });
            runner.Add("appearance digest independent SHA256 and ordering", delegate {
                string xml = Manifest(); StringBuilder hex = new StringBuilder(); using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(xml))) hex.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                string digest = SpeciesAppearanceManifestExporter.ComputeDigest(Entries(), Modules()); PureAssert.AreEqual(64, digest.Length); PureAssert.AreEqual(hex.ToString(), digest);
                List<SpeciesAppearanceEntry> entries = Entries(); entries.Reverse(); List<ModuleContractDefinition> modules = Modules(); modules.Reverse(); PureAssert.AreEqual(xml, SpeciesAppearanceManifestExporter.ExportManifestXml(entries, modules)); PureAssert.AreEqual(digest, SpeciesAppearanceManifestExporter.ComputeDigest(entries, modules));
            });
            runner.Add("appearance non species do not require HAR", delegate { foreach (ModuleContractDefinition m in Modules()) if (!m.IsSpeciesPack) PureAssert.IsFalse(m.RequiredDependencies.Contains(InheritanceModuleGraph.HarPackageId)); });
            runner.Add("appearance null entries", delegate { Reject(null, Modules()); });
            runner.Add("appearance null modules", delegate { Reject(Entries(), null); });
            runner.Add("appearance null entry", delegate { List<SpeciesAppearanceEntry> e = Entries(); e[0] = null; Reject(e, Modules()); });
            runner.Add("appearance missing entry", delegate { List<SpeciesAppearanceEntry> e = Entries(); e.RemoveAt(0); Reject(e, Modules()); });
            runner.Add("appearance extra entry", delegate { List<SpeciesAppearanceEntry> e = Entries(); e.Add(e[0]); Reject(e, Modules()); });
            runner.Add("appearance duplicate culture", delegate { List<SpeciesAppearanceEntry> e = Entries(); e[1] = e[0]; Reject(e, Modules()); });
            runner.Add("appearance wrong concept", delegate { List<SpeciesAppearanceEntry> e = Entries(); e[0] = Copy(e[0], "M2", e[0].ConceptPath, e[0].HairRule, e[0].Assets); Reject(e, Modules()); });
            runner.Add("appearance wrong concept path", delegate { List<SpeciesAppearanceEntry> e = Entries(); e[0] = Copy(e[0], e[0].ConceptId, "wrong.png", e[0].HairRule, e[0].Assets); Reject(e, Modules()); });
            foreach (string bad in new string[] { "", " ", "anomaly", "AnOmAlY content" }) { string value = bad; runner.Add("appearance invalid rule " + value, delegate { List<SpeciesAppearanceEntry> e = Entries(); e[0] = Copy(e[0], e[0].ConceptId, e[0].ConceptPath, value, e[0].Assets); Reject(e, Modules()); }); }
            foreach (string bad in new string[] { "../escape", "/absolute", "a//b", "a/./b", "a/../b", "a\\b", "C:/x", "a b", "a?b", "a#b", "a/", "anomaly/path" }) {
                string path = bad; runner.Add("appearance invalid texture path " + path, delegate { List<SpeciesAppearanceEntry> e = Entries(); List<SpeciesAppearanceAsset> a = new List<SpeciesAppearanceAsset>(e[0].Assets); SpeciesAppearanceAsset old = a[0]; a[0] = new SpeciesAppearanceAsset(old.Gender, old.Part, old.Direction, path); e[0] = Copy(e[0], e[0].ConceptId, e[0].ConceptPath, e[0].HairRule, a); Reject(e, Modules()); });
            }
            runner.Add("appearance null asset", delegate { List<SpeciesAppearanceEntry> e = Entries(); List<SpeciesAppearanceAsset> a = new List<SpeciesAppearanceAsset>(e[0].Assets); a[0] = null; e[0] = Copy(e[0], e[0].ConceptId, e[0].ConceptPath, e[0].HairRule, a); Reject(e, Modules()); });
            runner.Add("appearance missing asset", delegate { List<SpeciesAppearanceEntry> e = Entries(); List<SpeciesAppearanceAsset> a = new List<SpeciesAppearanceAsset>(e[0].Assets); a.RemoveAt(0); e[0] = Copy(e[0], e[0].ConceptId, e[0].ConceptPath, e[0].HairRule, a); Reject(e, Modules()); });
            runner.Add("appearance duplicate slot", delegate { List<SpeciesAppearanceEntry> e = Entries(); List<SpeciesAppearanceAsset> a = new List<SpeciesAppearanceAsset>(e[0].Assets); a[0] = new SpeciesAppearanceAsset(a[1].Gender, a[1].Part, a[1].Direction, "different/path"); e[0] = Copy(e[0], e[0].ConceptId, e[0].ConceptPath, e[0].HairRule, a); Reject(e, Modules()); });
            runner.Add("appearance duplicate path case insensitive", delegate { List<SpeciesAppearanceEntry> e = Entries(); List<SpeciesAppearanceAsset> a = new List<SpeciesAppearanceAsset>(e[0].Assets); SpeciesAppearanceAsset old = a[0]; a[0] = new SpeciesAppearanceAsset(old.Gender, old.Part, old.Direction, a[1].TexturePath.ToUpperInvariant()); e[0] = Copy(e[0], e[0].ConceptId, e[0].ConceptPath, e[0].HairRule, a); Reject(e, Modules()); });
            foreach (int field in new int[] { 0, 1, 2 }) { int f = field; runner.Add("appearance invalid slot field " + f, delegate { List<SpeciesAppearanceEntry> e = Entries(); List<SpeciesAppearanceAsset> a = new List<SpeciesAppearanceAsset>(e[0].Assets); SpeciesAppearanceAsset old = a[0]; a[0] = new SpeciesAppearanceAsset(f == 0 ? "invalid" : old.Gender, f == 1 ? "invalid" : old.Part, f == 2 ? "invalid" : old.Direction, old.TexturePath); e[0] = Copy(e[0], e[0].ConceptId, e[0].ConceptPath, e[0].HairRule, a); Reject(e, Modules()); }); }
            runner.Add("appearance null module", delegate { List<ModuleContractDefinition> m = Modules(); m.Add(null); Reject(Entries(), m); });
            runner.Add("appearance duplicate module", delegate { List<ModuleContractDefinition> m = Modules(); m.Add(m[0]); Reject(Entries(), m); });
            runner.Add("appearance missing species module", delegate { List<ModuleContractDefinition> m = Modules(); m.RemoveAll(delegate(ModuleContractDefinition x) { return x.PackageId == "inheritance.species.starmound"; }); Reject(Entries(), m); });
            runner.Add("appearance species missing HAR", delegate { List<ModuleContractDefinition> m = Modules(); int i = m.FindIndex(delegate(ModuleContractDefinition x) { return x.IsSpeciesPack; }); ModuleContractDefinition old = m[i]; m[i] = new ModuleContractDefinition(old.PackageId, new string[] { "inheritance.core" }, null, null, true); Reject(Entries(), m); });
            runner.Add("appearance non species requires HAR", delegate { List<ModuleContractDefinition> m = Modules(); m.Add(new ModuleContractDefinition("other.mod", new string[] { InheritanceModuleGraph.HarPackageId }, null, null, false)); Reject(Entries(), m); });
            foreach (int field in new int[] { 0, 1, 2 }) { int f = field; runner.Add("appearance excluded dependency " + f, delegate { List<ModuleContractDefinition> m = Modules(); string[] bad = { "ludeon.rimworld.anomaly" }; m.Add(new ModuleContractDefinition("other.mod", f == 0 ? bad : null, f == 1 ? bad : null, f == 2 ? bad : null, false)); Reject(Entries(), m); }); }
        }
    }
}
