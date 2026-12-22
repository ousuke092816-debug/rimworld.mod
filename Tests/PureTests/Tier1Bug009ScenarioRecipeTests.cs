using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class Tier1Bug009ScenarioRecipeTests
    {
        private static XmlDocument Parse(string xml)
        {
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml))
            using (XmlReader xr = XmlReader.Create(sr, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
                doc.Load(xr);
            return doc;
        }

        public static void Register(TestSuiteRunner runner)
        {
            var items = SixCultureContentCatalogue.CreateStandard60();
            string thingXml = CultureContentXmlExporter.ExportThingDefsXml(items);
            XmlDocument thingDoc = Parse(thingXml);
            XmlNodeList thingNodes = thingDoc.SelectNodes("/Defs/ThingDef");

            runner.Add("tier1-bug009/all-60-thingdefs-have-parent-and-graphic", delegate
            {
                PureAssert.AreEqual(60, thingNodes.Count);
                foreach (XmlElement el in thingNodes)
                {
                    string parent = el.GetAttribute("ParentName");
                    PureAssert.IsFalse(String.IsNullOrWhiteSpace(parent));
                    PureAssert.IsNotNull(el["graphicData"]);
                    PureAssert.IsNotNull(el["graphicData"]["texPath"]);
                    PureAssert.IsFalse(String.IsNullOrWhiteSpace(el["graphicData"]["texPath"].InnerText));
                    PureAssert.IsNotNull(el["graphicData"]["graphicClass"]);
                }
            });

            runner.Add("tier1-bug009/cross-ref-validator-zero-errors", delegate
            {
                var docs = new Dictionary<string, string>(StringComparer.Ordinal);
                docs.Add("Defs/ThingDefs/CultureItems.xml", thingXml);
                docs.Add("Defs/ResearchProjectDefs/Research.xml", ResearchAndScenarioXmlExporter.ExportResearchDefsXml());
                docs.Add("Defs/FactionDefs/Factions.xml", FactionAndIncidentXmlExporter.ExportDefsXml());
                XmlCrossRefAuditReport report = RimWorld17DefCrossReferenceValidator.Audit(docs);
                PureAssert.IsTrue(report.IsValid);
                PureAssert.AreEqual(0, report.Errors.Count);
            });

            foreach (CultureContentItem item in items)
            {
                CultureContentItem current = item;
                runner.Add("tier1-bug009/schema-" + current.DefName, delegate
                {
                    XmlElement el = (XmlElement)thingDoc.SelectSingleNode("/Defs/ThingDef[defName='" + current.DefName + "']");
                    PureAssert.IsNotNull(el);
                    string parent = el.GetAttribute("ParentName");
                    if (current.Kind == CultureContentKind.Architecture)
                    {
                        PureAssert.AreEqual("BuildingBase", parent);
                        PureAssert.AreEqual("Building", el["altitudeLayer"].InnerText);
                        PureAssert.IsNotNull(el["passability"]);
                        PureAssert.AreEqual("Structure", el["designationCategory"].InnerText);
                        PureAssert.AreEqual("(1,1)", el["size"].InnerText);
                    }
                    else if (current.Kind == CultureContentKind.Weapon)
                    {
                        PureAssert.IsTrue(parent == "BaseHumanMakeableGun" || parent == "BaseMeleeWeapon_Sharp_Quality" || parent == "BaseMeleeWeapon_Blunt_Quality");
                        PureAssert.IsNotNull(el["tools"]);
                        PureAssert.IsNotNull(el["weaponTags"]);
                        if (parent == "BaseHumanMakeableGun") PureAssert.IsNotNull(el["verbs"]);
                    }
                    else if (current.Kind == CultureContentKind.Apparel)
                    {
                        PureAssert.AreEqual("ApparelMakeableBase", parent);
                        PureAssert.IsNotNull(el["apparel"]);
                        PureAssert.IsNotNull(el["apparel"]["bodyPartGroups"]);
                        PureAssert.IsNotNull(el["apparel"]["layers"]);
                        PureAssert.IsNotNull(el["apparel"]["tags"]);
                        PureAssert.IsNotNull(el["statBases"]["ArmorRating_Sharp"]);
                    }
                    else
                    {
                        PureAssert.AreEqual("ResourceBase", parent);
                        PureAssert.AreEqual("75", el["stackLimit"].InnerText);
                        PureAssert.IsNotNull(el["thingCategories"]);
                    }
                });
            }

            string scenarioXml = ResearchAndScenarioXmlExporter.ExportScenarioDefsXml();
            XmlDocument scenarioDoc = Parse(scenarioXml);
            runner.Add("tier1-fix09/scenario-defs-count-and-valid", delegate
            {
                XmlNodeList nodes = scenarioDoc.SelectNodes("/Defs/ScenarioDef");
                PureAssert.AreEqual(8, nodes.Count);
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlElement el in nodes)
                {
                    string defName = el["defName"].InnerText;
                    PureAssert.IsTrue(defName.StartsWith("INH_Scenario_", StringComparison.Ordinal));
                    PureAssert.IsFalse(defName.Contains("-"));
                    PureAssert.IsTrue(seen.Add(defName));
                    PureAssert.IsNotNull(el["scenario"]);
                    PureAssert.IsNotNull(el["scenario"]["playerFaction"]);
                    PureAssert.IsNotNull(el["scenario"]["parts"]);
                    PureAssert.IsTrue(el["scenario"]["parts"].SelectNodes("li").Count >= 3);
                }
                PureAssert.IsFalse(scenarioXml.ToLowerInvariant().Contains("anomaly"));
            });

            runner.Add("tier1-fix09/scenario-translations-en-ja-parity", delegate
            {
                XmlDocument en = Parse(ResearchAndScenarioXmlExporter.ExportScenarioKeyedTranslationsXml(false));
                XmlDocument ja = Parse(ResearchAndScenarioXmlExporter.ExportScenarioKeyedTranslationsXml(true));
                PureAssert.AreEqual(16, en.DocumentElement.ChildNodes.Count);
                PureAssert.AreEqual(16, ja.DocumentElement.ChildNodes.Count);
                for (int i = 0; i < 16; i++)
                {
                    PureAssert.AreEqual(en.DocumentElement.ChildNodes[i].Name, ja.DocumentElement.ChildNodes[i].Name);
                    PureAssert.IsFalse(String.IsNullOrWhiteSpace(en.DocumentElement.ChildNodes[i].InnerText));
                    PureAssert.IsFalse(String.IsNullOrWhiteSpace(ja.DocumentElement.ChildNodes[i].InnerText));
                }
            });

            string recipeXml = CultureThingAndRecipeXmlExporter.ExportRecipeDefsXml();
            XmlDocument recipeDoc = Parse(recipeXml);
            XmlDocument researchDoc = Parse(ResearchAndScenarioXmlExporter.ExportResearchDefsXml());
            runner.Add("tier1-fix09/recipe-defs-36-valid-crossrefs", delegate
            {
                HashSet<string> thingNames = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlElement t in thingNodes) thingNames.Add(t["defName"].InnerText);
                HashSet<string> researchNames = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlElement r in researchDoc.SelectNodes("/Defs/ResearchProjectDef")) researchNames.Add(r["defName"].InnerText);

                XmlNodeList recipes = recipeDoc.SelectNodes("/Defs/RecipeDef");
                PureAssert.AreEqual(36, recipes.Count);
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlElement rec in recipes)
                {
                    string defName = rec["defName"].InnerText;
                    PureAssert.IsTrue(defName.StartsWith("INH_Recipe_", StringComparison.Ordinal));
                    PureAssert.IsFalse(defName.Contains("-"));
                    PureAssert.IsTrue(seen.Add(defName));
                    PureAssert.IsTrue(researchNames.Contains(rec["researchPrerequisite"].InnerText));
                    XmlElement product = (XmlElement)rec["products"].FirstChild;
                    PureAssert.IsNotNull(product);
                    PureAssert.IsTrue(thingNames.Contains(product.Name));
                    PureAssert.IsTrue(rec["recipeUsers"].SelectNodes("li").Count >= 1);
                    PureAssert.IsTrue(rec["ingredients"].SelectNodes("li").Count >= 1);
                }
                PureAssert.IsFalse(recipeXml.ToLowerInvariant().Contains("anomaly"));
            });

            runner.Add("tier1-bugM/campaign-partial-dlc-roundtrip", delegate
            {
                DlcEnvironmentSnapshot baseOnly = DlcDetectionContract.Capture(false, false, false, false, false, false);
                DlcEnvironmentSnapshot royaltyAndBiotech = DlcDetectionContract.Capture(true, false, true, false, false, false);
                InheritanceCampaignFacade campaign = new InheritanceCampaignFacade("scope-tier1-dlc", "seed-dlc", "starmound");
                campaign.VerifyCampaignConsistency(baseOnly, false);
                campaign.VerifyCampaignConsistency(royaltyAndBiotech, false);
                string xml = CampaignSnapshotXmlCodec.Serialize(campaign, baseOnly, false);
                InheritanceCampaignFacade restored = CampaignSnapshotXmlCodec.Deserialize(xml, baseOnly, false);
                PureAssert.AreEqual(campaign.ScopeId, restored.ScopeId);
                FactionReplacementRule rule = campaign.ResolveFaction("OutlanderCivil", EncounterChannel.WorldGen, baseOnly);
                PureAssert.IsNotNull(rule);
            });

            runner.Add("tier1-fix08/cross-mod-bridge-hub", delegate
            {
                RimWorld17CrossModBridgeHub.ResetForTests();
                PureAssert.IsFalse(RimWorld17CrossModBridgeHub.HasDlcSnapshotProvider);
                PureAssert.IsFalse(RimWorld17CrossModBridgeHub.IsHarActive());
                PureAssert.IsFalse(RimWorld17CrossModBridgeHub.OpenDashboard(RoutingDashboard.World));
                PureAssert.IsNull(RimWorld17CrossModBridgeHub.CreateColonyDashboardWindow());
                PureAssert.AreEqual(0, RimWorld17CrossModBridgeHub.GetCurrentDlcSnapshot().ActiveSupportedDlcs.Count);

                RimWorld17CrossModBridgeHub.DlcSnapshotProvider = delegate { return DlcDetectionContract.Capture(true, false, true, false, false, false); };
                RimWorld17CrossModBridgeHub.HarActiveProvider = delegate { return true; };
                RimWorld17CrossModBridgeHub.OpenDashboardHandler = delegate(RoutingDashboard d) { return d == RoutingDashboard.Colony; };
                RimWorld17CrossModBridgeHub.ColonyDashboardWindowFactory = delegate { return "colony-win"; };

                PureAssert.IsTrue(RimWorld17CrossModBridgeHub.HasDlcSnapshotProvider);
                PureAssert.AreEqual(2, RimWorld17CrossModBridgeHub.GetCurrentDlcSnapshot().ActiveSupportedDlcs.Count);
                PureAssert.IsTrue(RimWorld17CrossModBridgeHub.IsHarActive());
                PureAssert.IsTrue(RimWorld17CrossModBridgeHub.OpenDashboard(RoutingDashboard.Colony));
                PureAssert.IsFalse(RimWorld17CrossModBridgeHub.OpenDashboard(RoutingDashboard.World));
                PureAssert.AreEqual("colony-win", RimWorld17CrossModBridgeHub.CreateColonyDashboardWindow());
                RimWorld17CrossModBridgeHub.ResetForTests();
            });
        }
    }
}
