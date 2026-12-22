using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class ExporterStructureRegressionTests
    {
        private static XmlDocument Parse(string xml) { XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(xml); return doc; }
        private static void Check(IEnumerable<XmlDocument> documents, bool requireCoverage)
        {
            HashSet<string> categories = new HashSet<string>(StringComparer.Ordinal);
            List<string> used = new List<string>();
            int genes = 0, xenotypes = 0, pawns = 0, things = 0;
            foreach (XmlDocument doc in documents)
            {
                foreach (XmlNode id in doc.SelectNodes("//defName")) if (!Regex.IsMatch(id.InnerText, "^[A-Za-z0-9_]+$", RegexOptions.CultureInvariant)) throw new Exception("Invalid defName: " + id.InnerText);
                foreach (XmlNode node in doc.SelectNodes("//*[@ParentName]"))
                {
                    string parent = node.Attributes["ParentName"].Value;
                    if (parent == "FactionBase" || parent == "FestivalBase" || parent == "Settlement" || parent == "BaseHuman") throw new Exception("Disallowed parent: " + parent);
                }
                if (doc.SelectNodes("//expandingIconDrawSize").Count != 0) throw new Exception("Disallowed tag: expandingIconDrawSize");
                foreach (XmlNode node in doc.SelectNodes("/Defs/GeneCategoryDef/defName")) categories.Add(node.InnerText);
                foreach (XmlNode node in doc.SelectNodes("/Defs/GeneDef")) { genes++; Required(node, "iconPath"); Required(node, "displayCategory"); used.Add(node.SelectSingleNode("displayCategory").InnerText); }
                foreach (XmlNode node in doc.SelectNodes("/Defs/XenotypeDef")) { xenotypes++; Required(node, "iconPath"); }
                foreach (XmlNode node in doc.SelectNodes("/Defs/PawnKindDef")) { pawns++; Required(node, "lifeStages"); }
                foreach (XmlNode node in doc.SelectNodes("/Defs/ThingDef")) { things++; Required(node, "graphicData"); }
            }
            foreach (string category in used) if (!categories.Contains(category)) throw new Exception("Missing GeneCategoryDef: " + category);
            if (requireCoverage && (genes == 0 || xenotypes == 0 || pawns == 0 || things == 0)) throw new Exception("Missing exporter coverage");
        }
        private static void Required(XmlNode node, string child)
        { XmlNode value = node.SelectSingleNode(child); if (value == null || String.IsNullOrWhiteSpace(value.InnerText)) throw new Exception("Missing " + child + " on " + node.Name + ": " + (node.SelectSingleNode("defName") == null ? "?" : node.SelectSingleNode("defName").InnerText)); }
        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("exporter-structure/all-planned-and-additional-defs", delegate {
                List<XmlDocument> docs = new List<XmlDocument>();
                foreach (PlannedPackFile file in ContentPackExportPlanner.BuildFullPlan().AllFiles) if (file.ContentKind == "DefsXml") docs.Add(Parse(file.Utf8Content));
                docs.Add(Parse(ResearchAndScenarioXmlExporter.ExportResearchDefsXml()));
                docs.Add(Parse(FactionAndIncidentXmlExporter.ExportDefsXml()));
                docs.Add(Parse(WorldObjectAndSiteXmlExporter.ExportDefsXml()));
                docs.Add(Parse(CultureIdeologyXmlExporter.ExportDefsXml()));
                docs.Add(Parse(CultureTitleXmlExporter.ExportRoyalTitleDefs()));
                var entries = SpeciesAppearanceManifestExporter.CreateStandardManifest();
                docs.Add(Parse(SpeciesAppearanceManifestExporter.ExportAlienRaceDefsXml(entries, InheritanceModuleGraph.CreateStandardManifest())));
                Check(docs, true);
            });
            string[] invalid = { "<Defs><GeneDef><defName>bad-name</defName><iconPath>x</iconPath><displayCategory>C</displayCategory></GeneDef><GeneCategoryDef><defName>C</defName></GeneCategoryDef></Defs>", "<Defs><GeneDef><defName>G</defName><displayCategory>C</displayCategory></GeneDef><GeneCategoryDef><defName>C</defName></GeneCategoryDef></Defs>", "<Defs><GeneDef><defName>G</defName><iconPath>x</iconPath><displayCategory>C</displayCategory></GeneDef></Defs>", "<Defs><ThingDef><defName>T</defName></ThingDef></Defs>", "<Defs><PawnKindDef><defName>P</defName></PawnKindDef></Defs>", "<Defs><XenotypeDef><defName>X</defName></XenotypeDef></Defs>", "<Defs><FactionDef ParentName='FactionBase'><defName>F</defName></FactionDef></Defs>", "<Defs><ThingDef><defName>T</defName><graphicData>x</graphicData><expandingIconDrawSize>1</expandingIconDrawSize></ThingDef></Defs>" };
            for (int i = 0; i < invalid.Length; i++) { string xml = invalid[i]; int index = i; runner.Add("exporter-structure/reject-" + index, delegate { PureAssert.Throws<Exception>(delegate { Check(new XmlDocument[] { Parse(xml) }, false); }); }); }
            foreach (string name in new string[] { "FestivalBase", "Settlement", "BaseHuman" }) { string parent = name; runner.Add("exporter-structure/reject-parent-" + parent, delegate { PureAssert.Throws<Exception>(delegate { Check(new XmlDocument[] { Parse("<Defs><ThingDef ParentName='" + parent + "'><defName>T</defName><graphicData>x</graphicData></ThingDef></Defs>") }, false); }); }); }
        }
    }
}
