using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class LocalizationKeyCoverageGateTests
    {
        private sealed class ExportPair
        {
            public string Name, Kind, English, Japanese;
            public int Count;
            public ExportPair(string name, string kind, string en, string ja)
            { Name = name; Kind = kind; English = en; Japanese = ja; }
        }

        private static void Write(string root, string mod, string language, string path, string xml)
        {
            string file = Path.Combine(Path.Combine(Path.Combine(Path.Combine(root, mod), "Languages"), language), path);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, xml, new UTF8Encoding(false));
        }

        private static bool Has(LocalizationGateReport report, string code, string language, string key)
        {
            foreach (LocalizationGateIssue issue in report.Issues)
                if (issue.Code == code && issue.Language == language && issue.Key == key) return true;
            return false;
        }

        private static string Describe(LocalizationGateReport report)
        {
            StringBuilder text = new StringBuilder();
            foreach (LocalizationGateIssue issue in report.Issues)
                text.Append(issue.Code).Append(' ').Append(issue.Language).Append(' ').Append(issue.Key).Append("; ");
            return text.ToString();
        }

        private static int KeyCount(string xml)
        {
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            doc.LoadXml(xml);
            PureAssert.AreEqual("LanguageData", doc.DocumentElement.Name);
            return doc.DocumentElement.SelectNodes("*").Count;
        }

        private static List<ExportPair> Exports()
        {
            List<ExportPair> pairs = new List<ExportPair>();
            pairs.Add(new ExportPair("Content", "Keyed", CultureContentXmlExporter.ExportKeyedTranslationsXml(SixCultureContentCatalogue.CreateStandard60(), false), CultureContentXmlExporter.ExportKeyedTranslationsXml(SixCultureContentCatalogue.CreateStandard60(), true)));
            pairs.Add(new ExportPair("Things", "Keyed", CultureThingAndRecipeXmlExporter.ExportKeyedTranslationsXml(false), CultureThingAndRecipeXmlExporter.ExportKeyedTranslationsXml(true)));
            pairs.Add(new ExportPair("IdeologyKeyed", "Keyed", CultureIdeologyXmlExporter.ExportKeyedXml(false), CultureIdeologyXmlExporter.ExportKeyedXml(true)));
            pairs.Add(new ExportPair("IdeologyMeme", "DefInjected/MemeDef", CultureIdeologyXmlExporter.ExportDefInjectedXml(false, true), CultureIdeologyXmlExporter.ExportDefInjectedXml(true, true)));
            pairs.Add(new ExportPair("IdeologyPrecept", "DefInjected/PreceptDef", CultureIdeologyXmlExporter.ExportDefInjectedXml(false, false), CultureIdeologyXmlExporter.ExportDefInjectedXml(true, false)));
            pairs.Add(new ExportPair("Thought", "DefInjected/ThoughtDef", CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(false), CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(true)));
            pairs.Add(new ExportPair("Hediff", "DefInjected/HediffDef", CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(false), CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(true)));
            pairs.Add(new ExportPair("Backstory", "DefInjected/BackstoryDef", CultureBackstoryXmlExporter.ExportDefInjectedXml(false), CultureBackstoryXmlExporter.ExportDefInjectedXml(true)));
            pairs.Add(new ExportPair("Style", "DefInjected/StyleCategoryDef", CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(true, false), CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(true, true)));
            pairs.Add(new ExportPair("Trader", "DefInjected/TraderKindDef", CultureTraderKindXmlExporter.ExportDefInjectedXml(false), CultureTraderKindXmlExporter.ExportDefInjectedXml(true)));
            pairs.Add(new ExportPair("Joy", "DefInjected/JoyKindDef", CultureNeedAndJoyXmlExporter.ExportJoyKindDefInjectedXml(false), CultureNeedAndJoyXmlExporter.ExportJoyKindDefInjectedXml(true)));
            pairs.Add(new ExportPair("Room", "DefInjected/RoomRoleDef", CultureNeedAndJoyXmlExporter.ExportRoomRoleDefInjectedXml(false), CultureNeedAndJoyXmlExporter.ExportRoomRoleDefInjectedXml(true)));
            pairs.Add(new ExportPair("Art", "Keyed", CultureArtAndTaleXmlExporter.ExportKeyedXml(false), CultureArtAndTaleXmlExporter.ExportKeyedXml(true)));
            pairs.Add(new ExportPair("Research", "Keyed", ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(false), ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(true)));
            pairs.Add(new ExportPair("Genes", "Keyed", GeneDefXmlExporter.ExportKeyedTranslationsXml(InheritanceGeneExpansion300.CreateCombined300(), false), GeneDefXmlExporter.ExportKeyedTranslationsXml(InheritanceGeneExpansion300.CreateCombined300(), true)));
            pairs.Add(new ExportPair("Species", "Keyed", SpeciesAppearanceManifestExporter.ExportKeyedXml(SpeciesAppearanceManifestExporter.CreateStandardManifest(), InheritanceModuleGraph.CreateStandardManifest(), false), SpeciesAppearanceManifestExporter.ExportKeyedXml(SpeciesAppearanceManifestExporter.CreateStandardManifest(), InheritanceModuleGraph.CreateStandardManifest(), true)));
            pairs.Add(new ExportPair("Quest", "Keyed", CulturalQuestCatalogExporter.ExportKeyedXml("en"), CulturalQuestCatalogExporter.ExportKeyedXml("ja")));
            pairs.Add(new ExportPair("Faction", "Keyed", FactionAndIncidentXmlExporter.ExportKeyedTranslationsXml(false), FactionAndIncidentXmlExporter.ExportKeyedTranslationsXml(true)));
            pairs.Add(new ExportPair("WorldObject", "Keyed", WorldObjectAndSiteXmlExporter.ExportKeyedXml(false), WorldObjectAndSiteXmlExporter.ExportKeyedXml(true)));
            return pairs;
        }

        public static void Register(TestSuiteRunner runner)
        {
            List<ExportPair> pairs = Exports();
            LocalizationGateReport clean = null, bad = null, repeat = null;
            runner.Add("Localization gate audit real exports and negative corpus", delegate {
                string root = Path.Combine(Path.GetTempPath(), "inheritance125b-" + Guid.NewGuid().ToString("N"));
                string goodRoot = Path.Combine(root, "good"), badRoot = Path.Combine(root, "bad");
                try
                {
                    foreach (ExportPair pair in pairs)
                    {
                        pair.Count = KeyCount(pair.English);
                        string path = pair.Kind + "/translations.xml";
                        Write(goodRoot, pair.Name, "English", path, pair.English);
                        Write(goodRoot, pair.Name, "Japanese", path, pair.Japanese);
                    }
                    clean = LocalizationKeyCoverageGateModel.Audit(goodRoot);
                    StringBuilder en = new StringBuilder("<LanguageData>"), ja = new StringBuilder("<LanguageData>");
                    string[] enFormats = { "{0}", "{0} {PAWN}", "{name}", "{2}", "{actor_1}", "{{literal}} {0}" };
                    string[] jaFormats = { "{1}", "{PAWN}", "{Name}", "{0}", "{actor_2}", "{{literal}} {1}" };
                    string[] stubs = { "TODO", "todo", "FIXME", "fixme", "TBD", "tbd" };
                    for (int i = 0; i < 24; i++)
                    {
                        string n = i.ToString("D2", System.Globalization.CultureInfo.InvariantCulture);
                        string suffix = " " + n;
                        en.Append("<Missing").Append(n).Append(">text").Append(suffix).Append("</Missing").Append(n).Append('>');
                        ja.Append("<Extra").Append(n).Append(">訳").Append(suffix).Append("</Extra").Append(n).Append('>');
                        en.Append("<Format").Append(n).Append('>').Append(enFormats[i % 6]).Append(suffix).Append("</Format").Append(n).Append('>');
                        ja.Append("<Format").Append(n).Append('>').Append(jaFormats[i % 6]).Append(suffix).Append("</Format").Append(n).Append('>');
                        en.Append("<Stub").Append(n).Append(">text</Stub").Append(n).Append('>');
                        ja.Append("<Stub").Append(n).Append('>').Append(stubs[i % 6]).Append(suffix).Append("</Stub").Append(n).Append('>');
                        en.Append("<Drift").Append(n).Append(">starmound</Drift").Append(n).Append('>');
                        ja.Append("<Drift").Append(n).Append(">星塚").Append(suffix).Append("</Drift").Append(n).Append('>');
                    }
                    en.Append("<Safe>{{0}} {PAWN} {0} methodology</Safe><ForgeCultureTitle>Forge culture</ForgeCultureTitle></LanguageData>");
                    ja.Append("<Safe>{0} {PAWN} {{0}} 星墓 鉄樹 炉 白冠 潮環 空標 還元群 継承圏</Safe><ForgeCultureTitle>鍛冶の文化</ForgeCultureTitle></LanguageData>");
                    Write(badRoot, "Fixture", "English", "Keyed/values.xml", en.ToString());
                    Write(badRoot, "Fixture", "Japanese", "Keyed/values.xml", ja.ToString());
                    bad = LocalizationKeyCoverageGateModel.Audit(badRoot);
                    repeat = LocalizationKeyCoverageGateModel.Audit(badRoot);
                }
                finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
                if (!clean.Passed) throw new Exception("Exporter violations: " + Describe(clean));
            });
            foreach (ExportPair item in pairs)
            {
                ExportPair pair = item;
                runner.Add("Localization exporter nonempty " + pair.Name, delegate { PureAssert.IsTrue(pair.Count > 0); });
                runner.Add("Localization exporter language count " + pair.Name, delegate { PureAssert.AreEqual(pair.Count, KeyCount(pair.Japanese)); });
                runner.Add("Localization exporter has no violations " + pair.Name, delegate {
                    foreach (LocalizationGateIssue issue in clean.Issues)
                        if (issue.Key.StartsWith(pair.Name + "/", StringComparison.Ordinal)) throw new Exception(issue.Code + ": " + issue.Key);
                });
            }
            runner.Add("Localization export total counts", delegate {
                int total = 0; foreach (ExportPair pair in pairs) total += pair.Count;
                PureAssert.AreEqual(total, clean.EnglishKeyCount); PureAssert.AreEqual(total, clean.JapaneseKeyCount);
            });
            runner.Add("Localization digest deterministic", delegate { PureAssert.AreEqual(bad.Sha256, repeat.Sha256); PureAssert.AreEqual(64, clean.Sha256.Length); });
            runner.Add("Localization negative report fails", delegate { PureAssert.IsFalse(bad.Passed); });
            runner.Add("Localization escaped and reordered placeholders accepted", delegate { PureAssert.IsFalse(Has(bad, "PlaceholderMismatch", "PAIR", "Fixture/Keyed/Safe")); });
            runner.Add("Localization embedded stub word accepted", delegate { PureAssert.IsFalse(Has(bad, "StubValue", "EN", "Fixture/Keyed/Safe")); });
            runner.Add("Localization canonical culture names accepted", delegate { PureAssert.IsFalse(Has(bad, "LegacyStarmound", "JA", "Fixture/Keyed/Safe")); });
            runner.Add("Localization legacy forge title rejected", delegate { PureAssert.IsTrue(Has(bad, "LegacyForgeTitle", "JA", "Fixture/Keyed/ForgeCultureTitle")); });
            string[] codes = { "MissingKey", "ExtraKey", "PlaceholderMismatch", "StubValue", "LegacyStarmound" };
            string[] languages = { "JA", "JA", "PAIR", "JA", "JA" };
            string[] prefixes = { "Missing", "Extra", "Format", "Stub", "Drift" };
            for (int group = 0; group < codes.Length; group++)
                for (int i = 0; i < 24; i++)
                {
                    string code = codes[group], language = languages[group];
                    string key = "Fixture/Keyed/" + prefixes[group] + i.ToString("D2", System.Globalization.CultureInfo.InvariantCulture);
                    runner.Add("Localization detects " + code + " " + key, delegate { PureAssert.IsTrue(Has(bad, code, language, key)); });
                }
        }
    }
}
