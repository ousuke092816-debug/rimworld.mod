using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class CultureHairAndBeardStyleXmlExporterTests
    {
        private static readonly string[] Ids = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Japanese = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        // These pairings are present together in vanilla Ideology StyleCategoryDefs.
        private static readonly string[] Icons = { "Morbid", "Totemic", "Rustic", "Buddhism", "Animalist", "Techist" };
        private static readonly string[] Things = { "SculptureSmall", "SculptureSmall", "Column", "SculptureSmall", "SculptureSmall", "Column" };
        private static readonly string[] Styles = { "Morbid_SculptureSmall", "Totemic_SculptureSmall", "Rustic_Column", "Buddhist_SculptureSmall", "Animalist_SculptureSmall", "Techist_Column" };
        private static readonly string[][] Tags = {
            new string[] { "HairLong", "BeardLong", "TattooFaceTribal", "TattooBodyTribal" },
            new string[] { "Tribal", "BeardTribal", "TattooFaceTribal", "TattooBodyTribal" },
            new string[] { "Rural", "BeardRural", "TattooFacePunk", "TattooBodyPunk" },
            new string[] { "Urban", "NoBeard", "TattooFaceTribal", "TattoBodyBuddhist" },
            new string[] { "HairLong", "BeardShort", "TattooFaceTribal", "TattooBodyTribal" },
            new string[] { "HairShort", "BeardUrban", "TattooFacePunk", "TattooBodyPunk" }
        };

        private static XmlDocument Parse(string xml)
        {
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            doc.LoadXml(xml);
            return doc;
        }

        private static XmlNode Node(XmlNode parent, string path)
        {
            XmlNode result = parent.SelectSingleNode(path);
            PureAssert.IsNotNull(result);
            return result;
        }

        private static string Value(XmlNode parent, string path)
        {
            return Node(parent, path).InnerText;
        }

        public static void Register(TestSuiteRunner runner)
        {
            string defsText = CultureHairAndBeardStyleXmlExporter.ExportDefsXml(true);
            string patchText = CultureHairAndBeardStyleXmlExporter.ExportMemePatchesXml(true);
            string enText = CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(true, false);
            string jaText = CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(true, true);
            XmlDocument defs = Parse(defsText), patches = Parse(patchText), en = Parse(enText), ja = Parse(jaText);

            runner.Add("defs root and exact count", delegate { PureAssert.AreEqual("Defs", defs.DocumentElement.Name); PureAssert.AreEqual(6, defs.SelectNodes("/Defs/*").Count); PureAssert.AreEqual(6, defs.SelectNodes("/Defs/StyleCategoryDef").Count); });
            runner.Add("patch root and exact count", delegate { PureAssert.AreEqual("Patch", patches.DocumentElement.Name); PureAssert.AreEqual(6, patches.SelectNodes("/Patch/*").Count); PureAssert.AreEqual(6, patches.SelectNodes("/Patch/Operation").Count); });
            runner.Add("English localization root and count", delegate { PureAssert.AreEqual("LanguageData", en.DocumentElement.Name); PureAssert.AreEqual(6, en.DocumentElement.ChildNodes.Count); });
            runner.Add("Japanese localization root and count", delegate { PureAssert.AreEqual("LanguageData", ja.DocumentElement.Name); PureAssert.AreEqual(6, ja.DocumentElement.ChildNodes.Count); });
            runner.Add("unique category identifiers", delegate {
                HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlNode node in defs.SelectNodes("/Defs/StyleCategoryDef/defName")) PureAssert.IsTrue(names.Add(node.InnerText));
                PureAssert.AreEqual(6, names.Count);
            });
            runner.Add("localization key parity", delegate {
                HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlNode node in en.DocumentElement.ChildNodes) PureAssert.IsTrue(names.Add(node.Name));
                foreach (XmlNode node in ja.DocumentElement.ChildNodes) PureAssert.IsTrue(names.Remove(node.Name));
                PureAssert.AreEqual(0, names.Count);
            });
            runner.Add("disabled defs empty", delegate { PureAssert.AreEqual(String.Empty, CultureHairAndBeardStyleXmlExporter.ExportDefsXml(false)); });
            runner.Add("disabled patches empty", delegate { PureAssert.AreEqual(String.Empty, CultureHairAndBeardStyleXmlExporter.ExportMemePatchesXml(false)); });
            runner.Add("disabled English empty", delegate { PureAssert.AreEqual(String.Empty, CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(false, false)); });
            runner.Add("disabled Japanese empty", delegate { PureAssert.AreEqual(String.Empty, CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(false, true)); });
            runner.Add("disabled calls do not affect enabled output", delegate {
                CultureHairAndBeardStyleXmlExporter.ExportDefsXml(false); CultureHairAndBeardStyleXmlExporter.ExportMemePatchesXml(false);
                CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(false, true);
                PureAssert.AreEqual(defsText, CultureHairAndBeardStyleXmlExporter.ExportDefsXml(true));
                PureAssert.AreEqual(patchText, CultureHairAndBeardStyleXmlExporter.ExportMemePatchesXml(true));
                PureAssert.AreEqual(enText, CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(true, false));
                PureAssert.AreEqual(jaText, CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(true, true));
            });
            runner.Add("Anomaly excluded from all enabled outputs", delegate {
                foreach (string text in new string[] { defsText, patchText, enText, jaText })
                    PureAssert.IsTrue(text.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) < 0);
            });
            runner.Add("all XML declarations specify UTF-8", delegate {
                foreach (string text in new string[] { defsText, patchText, enText, jaText })
                    PureAssert.IsTrue(text.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", StringComparison.Ordinal));
            });

            for (int i = 0; i < Ids.Length; i++)
            {
                int n = i;
                string id = Ids[n], category = "INH_Style_" + id;
                XmlNode def = defs.SelectNodes("/Defs/StyleCategoryDef")[n];
                XmlNode operation = patches.SelectNodes("/Patch/Operation")[n];
                runner.Add(id + " category identifier", delegate { PureAssert.AreEqual(category, Value(def, "defName")); });
                runner.Add(id + " valid defName", delegate { PureAssert.IsTrue(Regex.IsMatch(Value(def, "defName"), "\\A[A-Za-z0-9_]+\\z")); });
                runner.Add(id + " required Ideology gate", delegate { PureAssert.IsNotNull(def.Attributes["MayRequire"]); PureAssert.AreEqual("Ludeon.RimWorld.Ideology", def.Attributes["MayRequire"].Value); });
                runner.Add(id + " no inherited parent", delegate { PureAssert.IsNull(def.Attributes["ParentName"]); });
                runner.Add(id + " exact def fields", delegate { PureAssert.AreEqual(4, def.ChildNodes.Count); PureAssert.AreEqual(1, def.SelectNodes("defName").Count); PureAssert.AreEqual(1, def.SelectNodes("label").Count); PureAssert.AreEqual(1, def.SelectNodes("iconPath").Count); PureAssert.AreEqual(1, def.SelectNodes("thingDefStyles").Count); });
                runner.Add(id + " vanilla icon", delegate { PureAssert.AreEqual("UI/StyleCategories/" + Icons[n], Value(def, "iconPath")); });
                runner.Add(id + " single thing style", delegate { PureAssert.AreEqual(1, def.SelectNodes("thingDefStyles/li").Count); PureAssert.AreEqual(2, Node(def, "thingDefStyles/li").ChildNodes.Count); });
                runner.Add(id + " vanilla thing reference", delegate { PureAssert.AreEqual(Things[n], Value(def, "thingDefStyles/li/thingDef")); });
                runner.Add(id + " vanilla style reference", delegate { PureAssert.AreEqual(Styles[n], Value(def, "thingDefStyles/li/styleDef")); });
                runner.Add(id + " definition English label", delegate { PureAssert.AreEqual(id + " style", Value(def, "label")); });
                runner.Add(id + " English label", delegate { PureAssert.AreEqual(id + " style", Value(en, "/LanguageData/" + category + ".label")); });
                runner.Add(id + " Japanese label", delegate { PureAssert.AreEqual(Japanese[n] + "の様式", Value(ja, "/LanguageData/" + category + ".label")); });
                runner.Add(id + " English definition parity", delegate { PureAssert.AreEqual(Value(def, "label"), Value(en, "/LanguageData/" + category + ".label")); });
                runner.Add(id + " localization keys unique", delegate { PureAssert.AreEqual(1, en.SelectNodes("/LanguageData/" + category + ".label").Count); PureAssert.AreEqual(1, ja.SelectNodes("/LanguageData/" + category + ".label").Count); });
                runner.Add(id + " patch operation class", delegate { PureAssert.IsNotNull(operation.Attributes["Class"]); PureAssert.AreEqual("PatchOperationAdd", operation.Attributes["Class"].Value); PureAssert.IsNotNull(operation.Attributes["MayRequire"]); PureAssert.AreEqual("Ludeon.RimWorld.Ideology", operation.Attributes["MayRequire"].Value); });
                runner.Add(id + " patch meme target", delegate { PureAssert.AreEqual("/Defs/MemeDef[defName=\"INH_Meme_" + id + "\"]", Value(operation, "xpath")); });
                runner.Add(id + " patch category resolves", delegate { PureAssert.AreEqual(Value(def, "defName"), Value(operation, "value/thingStyleCategories/li/category")); });
                runner.Add(id + " patch category priority", delegate { PureAssert.AreEqual("4", Value(operation, "value/thingStyleCategories/li/priority")); });
                runner.Add(id + " patch field structure", delegate { PureAssert.AreEqual(2, operation.ChildNodes.Count); PureAssert.AreEqual(2, Node(operation, "value").ChildNodes.Count); PureAssert.AreEqual(1, operation.SelectNodes("value/thingStyleCategories/li").Count); });
                runner.Add(id + " exactly four style tags", delegate { PureAssert.AreEqual(4, operation.SelectNodes("value/styleItemTags/li").Count); });
                for (int j = 0; j < 4; j++)
                {
                    int tagIndex = j;
                    XmlNode tagNode = operation.SelectNodes("value/styleItemTags/li")[tagIndex];
                    runner.Add(id + " tag " + tagIndex + " vanilla name", delegate { PureAssert.AreEqual(Tags[n][tagIndex], Value(tagNode, "tag")); });
                    runner.Add(id + " tag " + tagIndex + " base weight", delegate { PureAssert.AreEqual("0.8", Value(tagNode, "baseWeight")); });
                    runner.Add(id + " tag " + tagIndex + " factor", delegate { PureAssert.AreEqual("1", Value(tagNode, "weightFactor")); });
                    runner.Add(id + " tag " + tagIndex + " exact fields", delegate { PureAssert.AreEqual(3, tagNode.ChildNodes.Count); PureAssert.AreEqual(1, tagNode.SelectNodes("tag").Count); PureAssert.AreEqual(1, tagNode.SelectNodes("baseWeight").Count); PureAssert.AreEqual(1, tagNode.SelectNodes("weightFactor").Count); });
                }
            }
        }
    }
}
