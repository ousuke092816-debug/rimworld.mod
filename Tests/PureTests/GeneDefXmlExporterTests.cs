using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class GeneDefXmlExporterTests
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly GeneTier[] Tiers = { GeneTier.Base, GeneTier.Improved };
        private static IList<GeneDefinition> Catalog() { return InheritanceGeneCatalog.CreateInitial48(); }
        private static string GeneXml() { return GeneDefXmlExporter.ExportGeneDefsXml(Catalog()); }
        private static string Translation(bool ja) { return GeneDefXmlExporter.ExportKeyedTranslationsXml(Catalog(), ja); }
        private static XmlDocument Doc(string xml) { XmlDocument doc = new XmlDocument(); doc.LoadXml(xml); return doc; }
        private static XmlElement FirstGene(XmlDocument doc) { return (XmlElement)doc.DocumentElement.SelectSingleNode("GeneDef"); }
        private static void RejectGene(string xml) { PureAssert.Throws<InvalidOperationException>(delegate { GeneDefXmlExporter.ParseAndVerifyGeneDefsXml(xml); }); }
        private static void RejectTranslation(string xml) { PureAssert.Throws<InvalidOperationException>(delegate { GeneDefXmlExporter.VerifyKeyedTranslationsXml(xml); }); }
        private static void CheckGenes(string culture, GeneTier? tier, int count)
        {
            var expected = Catalog().Where(g => (culture == null || g.CultureKey == culture) && (!tier.HasValue || g.Tier == tier.Value)).OrderBy(g => g.DefName, StringComparer.Ordinal).ToList();
            var actual = GeneDefXmlExporter.ParseAndVerifyGeneDefsXml(GeneDefXmlExporter.ExportGeneDefsXml(Catalog(), culture, tier));
            PureAssert.AreEqual(count, expected.Count); PureAssert.AreEqual(count, actual.Count);
            for (int i = 0; i < count; i++)
            {
                var e = expected[i]; var a = actual[i];
                PureAssert.AreEqual(e.DefName, a.DefName); PureAssert.AreEqual(e.DisplayNameEn, a.Label);
                PureAssert.AreEqual("INH_" + e.Category, a.DisplayCategory); PureAssert.AreEqual(e.MetabolicEfficiency, a.BiostatMet);
                PureAssert.AreEqual(e.Complexity, a.BiostatCpx); PureAssert.AreEqual(e.ExclusionGroup, a.ExclusionTag);
                PureAssert.AreEqual(e.PrerequisiteGeneDefName, a.PrerequisiteDefName);
                PureAssert.AreEqual(e.Extractable, a.CanGenerateInGeneSet); PureAssert.AreEqual(e.Heritable, a.PassOnDirectly);
                if (tier.HasValue) PureAssert.AreEqual(tier.Value == GeneTier.Base ? null : e.DefName.Replace("_Improved", "_Base"), a.PrerequisiteDefName);
            }
        }
        private static void CheckTranslations(string culture, GeneTier? tier, int count)
        {
            string en = GeneDefXmlExporter.ExportKeyedTranslationsXml(Catalog(), false, culture, tier);
            string ja = GeneDefXmlExporter.ExportKeyedTranslationsXml(Catalog(), true, culture, tier);
            var expected = Catalog().Where(g => (culture == null || g.CultureKey == culture) && (!tier.HasValue || g.Tier == tier.Value)).OrderBy(g => g.DefName, StringComparer.Ordinal).ToList();
            var enKeys = GeneDefXmlExporter.VerifyKeyedTranslationsXml(en); var jaKeys = GeneDefXmlExporter.VerifyKeyedTranslationsXml(ja);
            PureAssert.AreEqual(count, enKeys.Count); PureAssert.AreEqual(count, jaKeys.Count);
            GeneDefXmlExporter.VerifyTranslationParity(en, ja);
            XmlDocument ed = Doc(en), jd = Doc(ja);
            for (int i = 0; i < expected.Count; i++)
            {
                GeneDefinition g = expected[i]; string label = "INH_GeneLabel_" + g.DefName, desc = "INH_GeneDesc_" + g.DefName;
                PureAssert.AreEqual(label, enKeys[2 * i]); PureAssert.AreEqual(desc, enKeys[2 * i + 1]);
                PureAssert.AreEqual(g.DisplayNameEn, ed.DocumentElement[label].InnerText); PureAssert.AreEqual(g.DisplayNameJa, jd.DocumentElement[label].InnerText);
                PureAssert.IsFalse(string.IsNullOrWhiteSpace(ed.DocumentElement[desc].InnerText)); PureAssert.IsFalse(string.IsNullOrWhiteSpace(jd.DocumentElement[desc].InnerText));
            }
        }
        public static void Register(TestSuiteRunner r)
        {
            r.Add("FIX02 all 300 gene category references and Biotech icons", delegate {
                XmlDocument d = Doc(GeneDefXmlExporter.ExportGeneDefsXml(InheritanceGeneExpansion300.CreateCombined300()));
                HashSet<string> categories = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlNode n in d.SelectNodes("/Defs/GeneCategoryDef")) { PureAssert.AreEqual("Ludeon.RimWorld.Biotech", n.Attributes["MayRequire"].Value); PureAssert.IsTrue(categories.Add(n.SelectSingleNode("defName").InnerText)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(n.SelectSingleNode("label").InnerText)); int priority; PureAssert.IsTrue(Int32.TryParse(n.SelectSingleNode("displayPriorityInXenotype").InnerText, out priority)); }
                PureAssert.AreEqual(300, d.SelectNodes("/Defs/GeneDef").Count);
                foreach (XmlNode n in d.SelectNodes("/Defs/GeneDef")) { PureAssert.IsTrue(categories.Contains(n.SelectSingleNode("displayCategory").InnerText)); PureAssert.AreEqual("Ludeon.RimWorld.Biotech", n.Attributes["MayRequire"].Value); PureAssert.AreEqual("UI/Icons/Genes/Gene_Bloodfeeder", n.SelectSingleNode("iconPath").InnerText); }
            });
            r.Add("FIX02 missing gene category rejected", delegate { XmlDocument d = Doc(GeneXml()); XmlNode n = d.SelectSingleNode("/Defs/GeneCategoryDef"); n.ParentNode.RemoveChild(n); RejectGene(d.OuterXml); });
            r.Add("FIX02 missing gene icon rejected", delegate { XmlDocument d = Doc(GeneXml()); XmlElement n = FirstGene(d); n.RemoveChild(n["iconPath"]); RejectGene(d.OuterXml); });
            r.Add("export all 48 fields", delegate { CheckGenes(null, null, 48); });
            foreach (string culture in Cultures)
            {
                string c = culture;
                r.Add("export culture " + c, delegate { CheckGenes(c, null, 8); });
                foreach (GeneTier tier in Tiers) { GeneTier t = tier; r.Add("export culture tier " + c + " " + t, delegate { CheckGenes(c, t, 4); }); }
            }
            foreach (GeneTier tier in Tiers) { GeneTier t = tier; r.Add("export tier ownership " + t, delegate { CheckGenes(null, t, 24); }); }
            r.Add("export reverse deterministic", delegate { PureAssert.AreEqual(GeneXml(), GeneDefXmlExporter.ExportGeneDefsXml(Catalog().Reverse())); });
            r.Add("export shuffle deterministic", delegate { var a = Catalog().ToList(); Random random = new Random(124); for (int i = a.Count - 1; i > 0; i--) { int j = random.Next(i + 1); var x = a[i]; a[i] = a[j]; a[j] = x; } PureAssert.AreEqual(GeneXml(), GeneDefXmlExporter.ExportGeneDefsXml(a)); });
            r.Add("export absent tier rejects", delegate { PureAssert.Throws<InvalidOperationException>(delegate { GeneDefXmlExporter.ExportGeneDefsXml(Catalog(), null, (GeneTier)99); }); });
            r.Add("export unknown culture rejects", delegate { PureAssert.Throws<InvalidOperationException>(delegate { GeneDefXmlExporter.ExportGeneDefsXml(Catalog(), "unknown"); }); });
            r.Add("export invalid catalog rejects", delegate { PureAssert.Throws<ArgumentException>(delegate { GeneDefXmlExporter.ExportGeneDefsXml(new GeneDefinition[0]); }); });
            r.Add("export null catalog rejects", delegate { PureAssert.Throws<ArgumentNullException>(delegate { GeneDefXmlExporter.ExportGeneDefsXml(null); }); });
            r.Add("export contains no HAR nodes", delegate { XmlDocument d = Doc(GeneXml()); foreach (string name in new string[] { "alienRace", "raceRestriction", "geneList" }) PureAssert.AreEqual(0, d.GetElementsByTagName(name).Count); });
            r.Add("export rejects double hyphen comment", delegate { var g = new GeneDefinition("INH_Gene_Test", "forge", GeneTier.Base, GeneCategory.BodyFrame, "ja", "en", 0, 1, null, null, "bad--value", null, true, true); PureAssert.Throws<InvalidOperationException>(delegate { GeneDefXmlExporter.ExportGeneDefsXml(new GeneDefinition[] { g }); }); });
            r.Add("translation all 96", delegate { CheckTranslations(null, null, 96); });
            foreach (string culture in Cultures) { string c = culture; r.Add("translation culture " + c, delegate { CheckTranslations(c, null, 16); }); }
            foreach (GeneTier tier in Tiers) { GeneTier t = tier; r.Add("translation tier " + t, delegate { CheckTranslations(null, t, 48); }); }
            foreach (string culture in Cultures) { string c = culture; foreach (GeneTier tier in Tiers) { GeneTier t = tier; r.Add("translation culture tier " + c + " " + t, delegate { CheckTranslations(c, t, 8); }); } }
            r.Add("translation reverse deterministic", delegate { foreach (bool ja in new bool[] { false, true }) PureAssert.AreEqual(Translation(ja), GeneDefXmlExporter.ExportKeyedTranslationsXml(Catalog().Reverse(), ja)); });
            r.Add("translation parity order rejects", delegate { var d = Doc(Translation(true)); XmlNode a = d.DocumentElement.FirstChild; d.DocumentElement.RemoveChild(a); d.DocumentElement.AppendChild(a); PureAssert.Throws<InvalidOperationException>(delegate { GeneDefXmlExporter.VerifyTranslationParity(Translation(false), d.OuterXml); }); });
            r.Add("translation parity missing rejects", delegate { var d = Doc(Translation(true)); d.DocumentElement.RemoveChild(d.DocumentElement.FirstChild); PureAssert.Throws<InvalidOperationException>(delegate { GeneDefXmlExporter.VerifyTranslationParity(Translation(false), d.OuterXml); }); });
            r.Add("translation parity extra rejects", delegate { var d = Doc(Translation(true)); var x = d.CreateElement("extra"); x.InnerText = "x"; d.DocumentElement.AppendChild(x); PureAssert.Throws<InvalidOperationException>(delegate { GeneDefXmlExporter.VerifyTranslationParity(Translation(false), d.OuterXml); }); });
            foreach (string value in new string[] { "", "   " }) { string v = value; r.Add("translation empty value length " + v.Length, delegate { var d = Doc(Translation(false)); d.DocumentElement.FirstChild.InnerText = v; RejectTranslation(d.OuterXml); }); }
            r.Add("translation duplicate key", delegate { var d = Doc(Translation(false)); d.DocumentElement.AppendChild(d.DocumentElement.FirstChild.CloneNode(true)); RejectTranslation(d.OuterXml); });
            r.Add("translation nested element", delegate { var d = Doc(Translation(false)); d.DocumentElement.FirstChild.AppendChild(d.CreateElement("nested")); RejectTranslation(d.OuterXml); });
            r.Add("translation key attribute", delegate { var d = Doc(Translation(false)); ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("bad", "x"); RejectTranslation(d.OuterXml); });
            r.Add("translation root attribute", delegate { var d = Doc(Translation(false)); d.DocumentElement.SetAttribute("bad", "x"); RejectTranslation(d.OuterXml); });
            r.Add("translation root mismatch", delegate { RejectTranslation("<Wrong/>"); });
            r.Add("translation DTD", delegate { PureAssert.Throws<XmlException>(delegate { GeneDefXmlExporter.VerifyKeyedTranslationsXml("<!DOCTYPE LanguageData [<!ENTITY x 'x'>]><LanguageData><key>&x;</key></LanguageData>"); }); });
            Tampering(r);
        }
        private static void Tampering(TestSuiteRunner r)
        {
            r.Add("gene xml null", delegate { PureAssert.Throws<ArgumentNullException>(delegate { GeneDefXmlExporter.ParseAndVerifyGeneDefsXml(null); }); });
            foreach (string xml in new string[] { "", "   " }) { string x = xml; r.Add("gene xml blank length " + x.Length, delegate { PureAssert.Throws<XmlException>(delegate { GeneDefXmlExporter.ParseAndVerifyGeneDefsXml(x); }); }); }
            r.Add("gene xml DTD", delegate { PureAssert.Throws<XmlException>(delegate { GeneDefXmlExporter.ParseAndVerifyGeneDefsXml("<!DOCTYPE Defs [<!ENTITY x 'x'>]><Defs>&x;</Defs>"); }); });
            r.Add("gene xml wrong root", delegate { RejectGene("<Wrong/>"); });
            r.Add("gene xml root attribute", delegate { var d = Doc(GeneXml()); d.DocumentElement.SetAttribute("bad", "x"); RejectGene(d.OuterXml); });
            r.Add("gene xml gene attribute", delegate { var d = Doc(GeneXml()); FirstGene(d).SetAttribute("bad", "x"); RejectGene(d.OuterXml); });
            r.Add("gene xml child attribute", delegate { var d = Doc(GeneXml()); FirstGene(d)["label"].SetAttribute("bad", "x"); RejectGene(d.OuterXml); });
            r.Add("gene xml unknown root child", delegate { var d = Doc(GeneXml()); d.DocumentElement.AppendChild(d.CreateElement("Unknown")); RejectGene(d.OuterXml); });
            r.Add("gene xml unknown gene child", delegate { var d = Doc(GeneXml()); FirstGene(d).AppendChild(d.CreateElement("unknown")); RejectGene(d.OuterXml); });
            foreach (string field in new string[] { "defName", "label", "description", "displayCategory", "biostatMet", "biostatCpx", "canGenerateInGeneSet", "passOnDirectly", "exclusionTags", "prerequisite" })
            {
                string f = field; r.Add("gene xml duplicate field " + f, delegate { var d = Doc(GeneXml()); var g = (XmlElement)d.DocumentElement.SelectSingleNode("GeneDef[" + f + "]"); PureAssert.IsNotNull(g); g.AppendChild(g[f].CloneNode(true)); RejectGene(d.OuterXml); });
            }
            r.Add("gene xml duplicate defName across genes", delegate { var d = Doc(GeneXml()); var nodes = d.DocumentElement.SelectNodes("GeneDef"); ((XmlElement)nodes[1])["defName"].InnerText = ((XmlElement)nodes[0])["defName"].InnerText; RejectGene(d.OuterXml); });
            foreach (string field in new string[] { "defName", "label", "description", "displayCategory", "biostatMet", "biostatCpx", "canGenerateInGeneSet", "passOnDirectly" })
            {
                string f = field; r.Add("gene xml missing " + f, delegate { var d = Doc(GeneXml()); var g = FirstGene(d); g.RemoveChild(g[f]); RejectGene(d.OuterXml); });
            }
            foreach (string value in new string[] { "-6", "+6", "nan" }) { string v = value; r.Add("gene xml met invalid " + v, delegate { var d = Doc(GeneXml()); FirstGene(d)["biostatMet"].InnerText = v; RejectGene(d.OuterXml); }); }
            foreach (string value in new string[] { "0", "7", "nan" }) { string v = value; r.Add("gene xml cpx invalid " + v, delegate { var d = Doc(GeneXml()); FirstGene(d)["biostatCpx"].InnerText = v; RejectGene(d.OuterXml); }); }
            foreach (string field in new string[] { "canGenerateInGeneSet", "passOnDirectly" }) foreach (string value in new string[] { "yes", "1", "TRUE" }) { string f = field, v = value; r.Add("gene xml bool invalid " + f + " " + v, delegate { var d = Doc(GeneXml()); FirstGene(d)[f].InnerText = v; RejectGene(d.OuterXml); }); }
            r.Add("gene xml empty exclusion tags", delegate { var d = Doc(GeneXml()); FirstGene(d)["exclusionTags"].RemoveAll(); RejectGene(d.OuterXml); });
            r.Add("gene xml invalid exclusion child", delegate { var d = Doc(GeneXml()); var e = FirstGene(d)["exclusionTags"]; e.RemoveAll(); e.AppendChild(d.CreateElement("wrong")).InnerText = "tag"; RejectGene(d.OuterXml); });
            r.Add("gene xml empty root returns zero", delegate { PureAssert.AreEqual(0, GeneDefXmlExporter.ParseAndVerifyGeneDefsXml("<Defs/>").Count); });
        }
    }
}
