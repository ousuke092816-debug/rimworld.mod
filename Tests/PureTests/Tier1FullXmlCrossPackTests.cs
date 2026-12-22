using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;

namespace Inheritance.PureTests
{
    // Tier-1 unified cross-pack XML integration gate across all 19 Def exporters and all paired EN/JA localization outputs.
    public static class Tier1FullXmlCrossPackTests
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

        private static Dictionary<string, string> BuildAllDefDocuments()
        {
            var docs = new Dictionary<string, string>(StringComparer.Ordinal);
            var genes300 = InheritanceGeneExpansion300.CreateCombined300();
            var geneEngine = InheritanceGeneExpansion300.CreateEngine300();
            var xenos16 = InheritanceGeneExpansion300.CreateStandardSixteenXenotypes();
            var items60 = SixCultureContentCatalogue.CreateStandard60();

            docs.Add("Defs/ThingDefs/CultureItems.xml", CultureContentXmlExporter.ExportThingDefsXml(items60));
            docs.Add("Defs/RecipeDefs/CultureRecipes.xml", CultureThingAndRecipeXmlExporter.ExportRecipeDefsXml());
            docs.Add("Defs/ResearchProjectDefs/CultureResearch.xml", ResearchAndScenarioXmlExporter.ExportResearchDefsXml());
            docs.Add("Defs/ScenarioDefs/CultureScenarios.xml", ResearchAndScenarioXmlExporter.ExportScenarioDefsXml());
            docs.Add("Defs/FactionDefs/FactionsAndIncidents.xml", FactionAndIncidentXmlExporter.ExportDefsXml());
            docs.Add("Defs/WorldObjectDefs/WorldObjectsAndSites.xml", WorldObjectAndSiteXmlExporter.ExportDefsXml());
            docs.Add("Defs/Ideology/CultureIdeology.xml", CultureIdeologyXmlExporter.ExportDefsXml());
            docs.Add("Defs/Royalty/CultureTitles.xml", CultureTitleXmlExporter.ExportRoyalTitleDefs());
            docs.Add("Defs/GeneDefs/Genes300.xml", GeneDefXmlExporter.ExportGeneDefsXml(genes300));
            docs.Add("Defs/XenotypeDefs/Xenotypes16.xml", InheritanceGeneExpansion108.ExportXenotypeDefsXml(xenos16, geneEngine));
            docs.Add("Defs/StyleCategoryDefs/CultureStyles.xml", CultureHairAndBeardStyleXmlExporter.ExportDefsXml(true));
            docs.Add("Defs/TraderKindDefs/CultureTraders.xml", CultureTraderKindXmlExporter.ExportDefsXml());
            docs.Add("Defs/ThoughtDefs/CultureThoughts.xml", CultureThoughtAndMoodXmlExporter.ExportDefsXml());
            docs.Add("Defs/HediffDefs/CultureHediffs.xml", CultureHediffAndBionicXmlExporter.ExportDefsXml());
            docs.Add("Defs/BackstoryDefs/CultureBackstories.xml", CultureBackstoryXmlExporter.ExportDefsXml());
            docs.Add("Defs/NeedJoyDefs/CultureNeedAndJoy.xml", CultureNeedAndJoyXmlExporter.ExportDefsXml());
            docs.Add("Defs/TaleDefs/CultureArtAndTales.xml", CultureArtAndTaleXmlExporter.ExportDefsXml());
            docs.Add("Defs/QuestScriptDefs/CulturalQuests.xml", CulturalQuestCatalogExporter.ExportQuestScriptDefs());
            docs.Add("Defs/ResearchProjectDefs/SwarmCountermeasures.xml", SwarmCountermeasureResearchModel.ExportResearchDefsXml());
            docs.Add("Defs/WorldObjectDefs/OdysseyRelays.xml", OdysseyOrbitalSiteHookModel.ExportWorldObjectDefsXml());
            return docs;
        }

        private static List<KeyValuePair<string, KeyValuePair<string, string>>> BuildAllTranslationPairs()
        {
            var pairs = new List<KeyValuePair<string, KeyValuePair<string, string>>>();
            var genes300 = InheritanceGeneExpansion300.CreateCombined300();
            var items60 = SixCultureContentCatalogue.CreateStandard60();

            pairs.Add(Pair("CultureItems", CultureContentXmlExporter.ExportKeyedTranslationsXml(items60, false), CultureContentXmlExporter.ExportKeyedTranslationsXml(items60, true)));
            pairs.Add(Pair("CultureThingRecipe", CultureThingAndRecipeXmlExporter.ExportKeyedTranslationsXml(false), CultureThingAndRecipeXmlExporter.ExportKeyedTranslationsXml(true)));
            pairs.Add(Pair("Research", ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(false), ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(true)));
            pairs.Add(Pair("Scenario", ResearchAndScenarioXmlExporter.ExportScenarioKeyedTranslationsXml(false), ResearchAndScenarioXmlExporter.ExportScenarioKeyedTranslationsXml(true)));
            pairs.Add(Pair("FactionIncident", FactionAndIncidentXmlExporter.ExportKeyedTranslationsXml(false), FactionAndIncidentXmlExporter.ExportKeyedTranslationsXml(true)));
            pairs.Add(Pair("WorldObjects", WorldObjectAndSiteXmlExporter.ExportKeyedXml(false), WorldObjectAndSiteXmlExporter.ExportKeyedXml(true)));
            pairs.Add(Pair("IdeologyKeyed", CultureIdeologyXmlExporter.ExportKeyedXml(false), CultureIdeologyXmlExporter.ExportKeyedXml(true)));
            pairs.Add(Pair("IdeologyMeme", CultureIdeologyXmlExporter.ExportDefInjectedXml(false, true), CultureIdeologyXmlExporter.ExportDefInjectedXml(true, true)));
            pairs.Add(Pair("IdeologyPrecept", CultureIdeologyXmlExporter.ExportDefInjectedXml(false, false), CultureIdeologyXmlExporter.ExportDefInjectedXml(true, false)));
            pairs.Add(Pair("RoyaltyTitles", CultureTitleXmlExporter.ExportKeyed(false), CultureTitleXmlExporter.ExportKeyed(true)));
            pairs.Add(Pair("Genes300", GeneDefXmlExporter.ExportKeyedTranslationsXml(genes300, false), GeneDefXmlExporter.ExportKeyedTranslationsXml(genes300, true)));
            pairs.Add(Pair("Styles", CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(true, false), CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(true, true)));
            pairs.Add(Pair("Traders", CultureTraderKindXmlExporter.ExportDefInjectedXml(false), CultureTraderKindXmlExporter.ExportDefInjectedXml(true)));
            pairs.Add(Pair("Thoughts", CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(false), CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(true)));
            pairs.Add(Pair("Hediffs", CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(false), CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(true)));
            pairs.Add(Pair("Backstories", CultureBackstoryXmlExporter.ExportDefInjectedXml(false), CultureBackstoryXmlExporter.ExportDefInjectedXml(true)));
            pairs.Add(Pair("JoyKinds", CultureNeedAndJoyXmlExporter.ExportJoyKindDefInjectedXml(false), CultureNeedAndJoyXmlExporter.ExportJoyKindDefInjectedXml(true)));
            pairs.Add(Pair("RoomRoles", CultureNeedAndJoyXmlExporter.ExportRoomRoleDefInjectedXml(false), CultureNeedAndJoyXmlExporter.ExportRoomRoleDefInjectedXml(true)));
            pairs.Add(Pair("ArtTales", CultureArtAndTaleXmlExporter.ExportKeyedXml(false), CultureArtAndTaleXmlExporter.ExportKeyedXml(true)));
            pairs.Add(Pair("Quests", CulturalQuestCatalogExporter.ExportKeyedXml("en"), CulturalQuestCatalogExporter.ExportKeyedXml("ja")));
            pairs.Add(Pair("SwarmResearch", SwarmCountermeasureResearchModel.ExportKeyedXml(false), SwarmCountermeasureResearchModel.ExportKeyedXml(true)));
            var lore = RichLoreLocalizationModel.CreateStandard();
            pairs.Add(Pair("RichLore", lore.EnglishXml, lore.JapaneseXml));
            pairs.Add(Pair("DiplomacyBank", DiplomacyAndEventTextBankModel.ExportKeyedXml(false), DiplomacyAndEventTextBankModel.ExportKeyedXml(true)));
            return pairs;
        }

        private static KeyValuePair<string, KeyValuePair<string, string>> Pair(string name, string en, string ja)
        {
            return new KeyValuePair<string, KeyValuePair<string, string>>(name, new KeyValuePair<string, string>(en, ja));
        }

        public static void Register(TestSuiteRunner runner)
        {
            Dictionary<string, string> allDefs = BuildAllDefDocuments();
            List<KeyValuePair<string, KeyValuePair<string, string>>> allTranslations = BuildAllTranslationPairs();

            runner.Add("tier1-crosspack/all-20-def-files-pass-crossref-validator", delegate
            {
                XmlCrossRefAuditReport report = RimWorld17DefCrossReferenceValidator.Audit(allDefs);
                if (!report.IsValid)
                {
                    List<string> msgs = new List<string>();
                    foreach (XmlCrossRefError err in report.Errors)
                        msgs.Add(err.Code + " @ " + err.Path + " [" + err.DefType + "/" + err.DefName + "]: " + err.Detail);
                    throw new Exception("CrossRef errors (" + report.Errors.Count + "): " + String.Join(" | ", msgs.ToArray()));
                }
                PureAssert.IsTrue(report.IsValid);
                PureAssert.AreEqual(0, report.Errors.Count);
            });

            runner.Add("tier1-crosspack/global-unique-valid-defnames-across-all-20-files", delegate
            {
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                int totalDefs = 0;
                foreach (KeyValuePair<string, string> kv in allDefs)
                {
                    XmlDocument doc = Parse(kv.Value);
                    PureAssert.AreEqual("Defs", doc.DocumentElement.Name);
                    foreach (XmlNode node in doc.DocumentElement.ChildNodes)
                    {
                        XmlElement el = node as XmlElement;
                        if (el == null) continue;
                        bool isAbstract = String.Equals(el.GetAttribute("Abstract"), "true", StringComparison.OrdinalIgnoreCase);
                        XmlElement dn = el["defName"];
                        if (isAbstract)
                        {
                            PureAssert.IsNull(dn);
                            continue;
                        }
                        PureAssert.IsNotNull(dn);
                        string defName = dn.InnerText.Trim();
                        PureAssert.IsTrue(Regex.IsMatch(defName, @"\A[A-Za-z0-9_]+\z"));
                        if (!seen.Add(defName)) throw new Exception("Duplicate global defName: " + defName + " in " + kv.Key);
                        totalDefs++;
                    }
                }
                PureAssert.IsTrue(totalDefs >= 600);
            });

            runner.Add("tier1-crosspack/all-patches-validate-cleanly", delegate
            {
                string[] patches = {
                    RimWorld17PatchOperationsExporter.ExportMainTabPatch(),
                    CultureHairAndBeardStyleXmlExporter.ExportMemePatchesXml(true),
                    CultureTraderKindXmlExporter.ExportFactionPatchesXml()
                };
                foreach (string p in patches)
                {
                    RimWorld17PatchOperationsExporter.ValidateXml(p);
                    PureAssert.AreEqual(-1, p.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase));
                    PureAssert.AreEqual(-1, p.IndexOf("orbitalTraderKinds", StringComparison.Ordinal));
                }
            });

            foreach (KeyValuePair<string, KeyValuePair<string, string>> item in allTranslations)
            {
                KeyValuePair<string, KeyValuePair<string, string>> current = item;
                runner.Add("tier1-crosspack/translation-parity-and-glossary-" + current.Key, delegate
                {
                    string enXml = current.Value.Key;
                    string jaXml = current.Value.Value;
                    PureAssert.AreEqual(-1, enXml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase));
                    PureAssert.AreEqual(-1, jaXml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase));
                    PureAssert.AreEqual(-1, jaXml.IndexOf("星塚", StringComparison.Ordinal));
                    PureAssert.AreEqual(-1, jaXml.IndexOf("天標", StringComparison.Ordinal));
                    PureAssert.AreEqual(-1, jaXml.IndexOf("リダクション群体", StringComparison.Ordinal));
                    PureAssert.AreEqual(-1, jaXml.IndexOf("還元群体", StringComparison.Ordinal));

                    XmlDocument enDoc = Parse(enXml);
                    XmlDocument jaDoc = Parse(jaXml);
                    PureAssert.AreEqual("LanguageData", enDoc.DocumentElement.Name);
                    PureAssert.AreEqual("LanguageData", jaDoc.DocumentElement.Name);
                    HashSet<string> enKeys = new HashSet<string>(StringComparer.Ordinal);
                    HashSet<string> jaKeys = new HashSet<string>(StringComparer.Ordinal);
                    foreach (XmlNode n in enDoc.DocumentElement.ChildNodes)
                    {
                        XmlElement el = n as XmlElement;
                        if (el == null) continue;
                        PureAssert.IsTrue(enKeys.Add(el.Name));
                        PureAssert.IsFalse(String.IsNullOrWhiteSpace(el.InnerText));
                    }
                    foreach (XmlNode n in jaDoc.DocumentElement.ChildNodes)
                    {
                        XmlElement el = n as XmlElement;
                        if (el == null) continue;
                        PureAssert.IsTrue(jaKeys.Add(el.Name));
                        PureAssert.IsFalse(String.IsNullOrWhiteSpace(el.InnerText));
                    }
                    PureAssert.IsTrue(enKeys.SetEquals(jaKeys));
                });
            }
        }
    }
}
