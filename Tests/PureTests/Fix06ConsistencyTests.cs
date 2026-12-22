using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class Fix06ConsistencyTests
    {
        private static XmlDocument Parse(string text) { XmlDocument d = new XmlDocument(); d.LoadXml(text); return d; }
        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("FIX06 DLC and HAR matrix", delegate {
                InheritanceCampaignFacade campaign = new InheritanceCampaignFacade("scope", "seed", InheritanceStartRoutes.CreateStandardEight()[0].Id);
                for (int mask = 0; mask < 16; mask++) for (int h = 0; h < 2; h++)
                {
                    bool bio = (mask & 4) != 0, har = h == 1;
                    DlcEnvironmentSnapshot env = DlcDetectionContract.Capture((mask & 1) != 0, (mask & 2) != 0, bio, (mask & 8) != 0, false, false);
                    ModuleResolutionReport report = InheritanceCampaignFacade.ResolveActiveModules(env, har);
                    PureAssert.AreEqual(bio ? (har ? 25 : 19) : 17, report.LoadOrder.Count);
                    PureAssert.AreEqual(0, report.MissingRequiredByModule.Count);
                    PureAssert.AreEqual(bio, report.LoadOrder.Contains("inheritance.genes"));
                    PureAssert.AreEqual(bio, report.LoadOrder.Contains("inheritance.starts"));
                    PureAssert.AreEqual(bio && har, report.LoadOrder.Contains("inheritance.species.forge"));
                    campaign.VerifyCampaignConsistency(env, har);
                }
            });
            runner.Add("FIX06 module and physical pack inventory agrees", delegate {
                var modules = InheritanceModuleGraph.CreateStandardManifest();
                var content = ContentPackExportPlanner.BuildFullPlan().Packs;
                var physical = ReleasePackagingPlannerModel.StandardPacks();
                PureAssert.AreEqual(25, modules.Count); PureAssert.AreEqual(19, content.Count); PureAssert.AreEqual(22, physical.Count);
                PureAssert.AreEqual(modules.Count, InheritanceModuleGraph.RuntimePackCount + InheritanceModuleGraph.LogicalModuleCount + InheritanceModuleGraph.ContentPackCount);
                HashSet<string> ids = new HashSet<string>(physical.Select(x => x.Id.ToLowerInvariant()), StringComparer.Ordinal);
                foreach (PlannedModPack p in content) PureAssert.IsTrue(ids.Contains(p.PackageId));
                foreach (ModuleContractDefinition m in modules) PureAssert.AreEqual(m.PackageId != "inheritance.settlement" && m.PackageId != "inheritance.exchange" && m.PackageId != "inheritance.starts", ids.Contains(m.PackageId));
            });
            runner.Add("FIX06 both item exporters have matching 60 description keys", delegate {
                var items = SixCultureContentCatalogue.CreateStandard60();
                foreach (bool ja in new bool[] { false, true })
                {
                    XmlDocument a = Parse(CultureContentXmlExporter.ExportKeyedTranslationsXml(items, ja));
                    XmlDocument b = Parse(CultureThingAndRecipeXmlExporter.ExportKeyedTranslationsXml(ja));
                    foreach (CultureContentItem item in items)
                    {
                        string key = item.TranslationKeyPrefix + "_Description";
                        PureAssert.IsNotNull(a.DocumentElement[key]); PureAssert.IsNotNull(b.DocumentElement[key]);
                        PureAssert.AreEqual(a.DocumentElement[key].InnerText, b.DocumentElement[key].InnerText);
                        PureAssert.IsNull(a.DocumentElement[item.TranslationKeyPrefix + "_Desc"]);
                        PureAssert.IsNull(b.DocumentElement[item.TranslationKeyPrefix + "_Desc"]);
                    }
                }
            });
            runner.Add("FIX06 six canonical culture names across exports", delegate {
                string[] ids = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
                string[] ja = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
                foreach (bool japanese in new bool[] { false, true })
                {
                    XmlDocument factions = Parse(FactionAndIncidentXmlExporter.ExportKeyedTranslationsXml(japanese));
                    XmlDocument cities = Parse(WorldObjectAndSiteXmlExporter.ExportKeyedXml(japanese));
                    for (int i = 0; i < ids.Length; i++)
                    {
                        string name = japanese ? ja[i] : ids[i];
                        PureAssert.AreEqual(name, CanonicalCultureNames.Get(ids[i].ToLowerInvariant(), japanese));
                        PureAssert.AreEqual(name, factions.DocumentElement["INH_Faction_" + ids[i] + "_Label"].InnerText);
                        PureAssert.IsTrue(cities.DocumentElement["INH_City_" + ids[i] + "_Tier1_Label"].InnerText.StartsWith(name, StringComparison.Ordinal));
                    }
                }
                PureAssert.Throws<ArgumentException>(delegate { CanonicalCultureNames.Get("unknown", true); });
            });
            runner.Add("FIX06 xenotype glossary terms", delegate {
                var xenotypes = InheritanceGeneExpansion300.CreateStandardSixteenXenotypes();
                var swarm = xenotypes.First(x => x.DefName == "INH_Xeno_CataclysmVanguard");
                var sphere = xenotypes.First(x => x.DefName == "INH_Xeno_SphereArbiter");
                PureAssert.IsTrue(swarm.DisplayNameJa.Contains("還元群") && swarm.DisplayNameEn.Contains("Reduction Swarm"));
                PureAssert.IsTrue(sphere.DisplayNameJa.Contains("継承圏") && sphere.DisplayNameEn.Contains("Inheritance Sphere"));
                foreach (PlannedModPack pack in ContentPackExportPlanner.BuildFullPlan().Packs)
                {
                    PlannedPackFile en = pack.Files.FirstOrDefault(x => x.RelativePath.Contains("Inheritance_Xenotypes_Keys.xml") && x.ContentKind == "KeyedEnXml");
                    PlannedPackFile ja = pack.Files.FirstOrDefault(x => x.RelativePath.Contains("Inheritance_Xenotypes_Keys.xml") && x.ContentKind == "KeyedJaXml");
                    if (en != null) { PureAssert.IsNotNull(ja); PureAssert.AreEqual(0, LocalizationGlossaryAndParityAuditor.Audit(en.Utf8Content, ja.Utf8Content).Issues.Count); return; }
                }
                throw new Exception("Missing xenotype translations");
            });
        }
    }
}
