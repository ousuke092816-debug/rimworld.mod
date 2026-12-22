using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class RichLoreLocalizationTests
    {
        private static RichLoreLocalizationBundle bundle;
        private static Dictionary<string, string> english;
        private static Dictionary<string, string> japanese;

        private static void Prepare()
        {
            if (bundle != null) return;
            RichLoreLocalizationBundle created = RichLoreLocalizationModel.CreateStandard();
            Dictionary<string, string> en = Read(created.EnglishXml);
            Dictionary<string, string> ja = Read(created.JapaneseXml);
            english = en; japanese = ja; bundle = created;
        }

        private static Dictionary<string, string> Read(string xml)
        {
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            PureAssert.AreEqual("LanguageData", doc.DocumentElement.Name);
            PureAssert.AreEqual(0, doc.DocumentElement.Attributes.Count);
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            string previous = null;
            foreach (XmlNode node in doc.DocumentElement.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                PureAssert.IsNotNull(element);
                PureAssert.AreEqual(0, element.Attributes.Count);
                PureAssert.AreEqual(0, element.GetElementsByTagName("*").Count);
                if (previous != null) PureAssert.IsTrue(StringComparer.Ordinal.Compare(previous, element.Name) < 0);
                result.Add(element.Name, element.InnerText); previous = element.Name;
            }
            return result;
        }

        private static void CheckEntry(string labelKey, string descriptionKey, string enLabel, string jaLabel)
        {
            Prepare();
            PureAssert.AreEqual(enLabel, english[labelKey]); PureAssert.AreEqual(jaLabel, japanese[labelKey]);
            string en = english[descriptionKey], ja = japanese[descriptionKey];
            PureAssert.IsTrue(en.Length >= 75); PureAssert.IsTrue(ja.Length >= 30);
            PureAssert.IsTrue(Regex.IsMatch(en, "[A-Za-z]"));
            PureAssert.IsTrue(Regex.IsMatch(ja, "[\\u3040-\\u30ff\\u3400-\\u9fff]"));
            PureAssert.AreNotEqual(en, ja);
            PureAssert.IsFalse(en.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0);
            PureAssert.IsFalse(ja.IndexOf("アノマリー", StringComparison.OrdinalIgnoreCase) >= 0);
            PureAssert.IsFalse(Regex.IsMatch(en, @"\b[a-z]+(?:_[a-z0-9]+)+\b"));
            PureAssert.IsFalse(Regex.IsMatch(ja, @"\b[a-z]+(?:_[a-z0-9]+)+\b"));
        }

        private static string Digest(string en, string ja)
        {
            byte[] a = Encoding.UTF8.GetBytes(en), b = Encoding.UTF8.GetBytes(ja);
            using (MemoryStream bytes = new MemoryStream())
            using (SHA256 sha = SHA256.Create())
            {
                byte[] p = Encoding.ASCII.GetBytes(a.Length.ToString(CultureInfo.InvariantCulture) + ":");
                bytes.Write(p, 0, p.Length); bytes.Write(a, 0, a.Length);
                p = Encoding.ASCII.GetBytes(b.Length.ToString(CultureInfo.InvariantCulture) + ":");
                bytes.Write(p, 0, p.Length); bytes.Write(b, 0, b.Length);
                return BitConverter.ToString(sha.ComputeHash(bytes.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }

        private static string Doc(string content) { return "<LanguageData>" + content + "</LanguageData>"; }
        private static string Entry(string text) { return "<A>" + text + "</A>"; }
        private static void ExpectIssue(string en, string ja, string code, string language)
        {
            LocalizationAuditReport report = LocalizationGlossaryAndParityAuditor.Audit(en, ja);
            PureAssert.IsFalse(report.Passed);
            foreach (LocalizationAuditIssue issue in report.Issues)
                if (issue.Code == code && issue.Language == language && !issue.IsWarning) return;
            throw new Exception("Expected " + code + " in " + language);
        }

        public static void Register(TestSuiteRunner runner)
        {
            foreach (CultureContentItem value in SixCultureContentCatalogue.CreateStandard60())
            {
                CultureContentItem item = value;
                runner.Add("Rich lore item " + item.DefName, delegate {
                    CheckEntry(item.TranslationKeyPrefix + "_Label", item.TranslationKeyPrefix + "_Description", item.LabelEn, item.LabelJa);
                    PureAssert.IsTrue(japanese[item.TranslationKeyPrefix + "_Description"].Contains(item.LabelJa));
                });
            }
            Dictionary<string, GeneDefinition> geneMap = new Dictionary<string, GeneDefinition>(StringComparer.Ordinal);
            foreach (GeneDefinition value in InheritanceGeneExpansion300.CreateCombined300())
            {
                GeneDefinition gene = value;
                geneMap.Add(gene.DefName, gene);
                runner.Add("Rich lore gene " + gene.DefName, delegate {
                    string key = "INH_GeneDesc_" + gene.DefName;
                    CheckEntry("INH_GeneLabel_" + gene.DefName, key, gene.DisplayNameEn, gene.DisplayNameJa);
                    PureAssert.IsTrue(english[key].Contains(gene.DisplayNameEn));
                    PureAssert.IsTrue(japanese[key].Contains(gene.DisplayNameJa));
                    if (gene.TradeoffTag != null && gene.TradeoffTag.Contains("_")) PureAssert.IsFalse(english[key].Contains(gene.TradeoffTag));
                    if (gene.EffectTag != null && gene.EffectTag.Contains("_")) PureAssert.IsFalse(english[key].Contains(gene.EffectTag));
                    if (gene.MetabolicEfficiency < 0) { PureAssert.IsTrue(english[key].Contains("food")); PureAssert.IsTrue(japanese[key].Contains("食料")); }
                });
            }
            foreach (XenotypeTemplateDefinition value in InheritanceGeneExpansion300.CreateStandardSixteenXenotypes())
            {
                XenotypeTemplateDefinition xeno = value;
                runner.Add("Rich lore xenotype " + xeno.DefName, delegate {
                    string key = "INH_XenoDesc_" + xeno.DefName;
                    CheckEntry("INH_XenoLabel_" + xeno.DefName, key, xeno.DisplayNameEn, xeno.DisplayNameJa);
                    PureAssert.IsTrue(english[key].Contains(xeno.DescriptionEn));
                    PureAssert.IsTrue(japanese[key].Contains(xeno.DescriptionJa));
                    int metabolism = 0;
                    foreach (string name in xeno.GeneDefNames) metabolism += geneMap[name].MetabolicEfficiency;
                    if (metabolism < 0) { PureAssert.IsTrue(english[key].Contains("more food")); PureAssert.IsTrue(japanese[key].Contains("食料需要が増える")); }
                    else { PureAssert.IsTrue(english[key].Contains("no net metabolic penalty")); PureAssert.IsTrue(japanese[key].Contains("代謝負担は合計で増えない")); }
                });
            }
            runner.Add("Rich lore exact key set and clean audit", delegate {
                Prepare(); PureAssert.AreEqual(752, bundle.EntryCount);
                PureAssert.AreEqual(752, english.Count); PureAssert.AreEqual(752, japanese.Count);
                foreach (string key in english.Keys) PureAssert.IsTrue(japanese.ContainsKey(key));
                LocalizationAuditReport report = LocalizationGlossaryAndParityAuditor.Audit(bundle.EnglishXml, bundle.JapaneseXml);
                PureAssert.IsTrue(report.Passed); PureAssert.AreEqual(0, report.Issues.Count);
            });
            runner.Add("Rich lore all values exclude raw tags and forbidden terms", delegate {
                Prepare();
                foreach (Dictionary<string, string> language in new Dictionary<string, string>[] { english, japanese })
                    foreach (string value in language.Values)
                    {
                        PureAssert.IsFalse(Regex.IsMatch(value, @"\b[a-z]+(?:_[a-z0-9]+)+\b"));
                        PureAssert.IsFalse(value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0);
                        PureAssert.IsFalse(value.Contains("アノマリー"));
                        foreach (char c in value) PureAssert.IsFalse(Char.IsControl(c));
                    }
            });
            runner.Add("Rich lore deterministic XML and framed SHA256", delegate {
                Prepare(); RichLoreLocalizationBundle again = RichLoreLocalizationModel.CreateStandard();
                PureAssert.AreEqual(bundle.EnglishXml, again.EnglishXml); PureAssert.AreEqual(bundle.JapaneseXml, again.JapaneseXml);
                PureAssert.AreEqual(bundle.Sha256, again.Sha256); PureAssert.AreEqual(64, bundle.Sha256.Length);
                PureAssert.AreEqual(Digest(bundle.EnglishXml, bundle.JapaneseXml), bundle.Sha256);
                PureAssert.AreNotEqual(bundle.Sha256, Digest(bundle.JapaneseXml, bundle.EnglishXml));
                PureAssert.AreNotEqual(bundle.Sha256, Digest(bundle.EnglishXml + "x", bundle.JapaneseXml));
                PureAssert.AreNotEqual(bundle.Sha256, Digest(bundle.EnglishXml, bundle.JapaneseXml + "x"));
            });

            // Invalid documents are small derivatives of the keyed-text contract; the
            // production generator has no public API accepting external catalogues.
            string[,] negatives = {
                { "<LanguageData>", Doc(Entry("ok")), "InvalidXml", "EN" },
                { Doc(Entry("ok")), "<LanguageData>", "InvalidXml", "JA" },
                { "<Wrong/>", Doc(Entry("ok")), "InvalidXml", "EN" },
                { "<LanguageData x='1'/>", Doc(Entry("ok")), "InvalidXml", "EN" },
                { "<LanguageData xmlns='urn:x'/>", Doc(Entry("ok")), "InvalidXml", "EN" },
                { Doc("<A x='1'>ok</A>"), Doc(Entry("ok")), "InvalidXml", "EN" },
                { Doc("<A><i>ok</i></A>"), Doc(Entry("ok")), "InvalidXml", "EN" },
                { "<!DOCTYPE LanguageData [<!ENTITY x 'x'>]><LanguageData><A>&x;</A></LanguageData>", Doc(Entry("ok")), "InvalidXml", "EN" },
                { Doc(Entry("x") + Entry("y")), Doc(Entry("ok")), "DuplicateKey", "EN" },
                { Doc(Entry("ok")), Doc(Entry("x") + Entry("y")), "DuplicateKey", "JA" },
                { Doc(Entry("x")), Doc(""), "MissingKey", "JA" },
                { Doc(""), Doc(Entry("x")), "ExtraKey", "JA" },
                { Doc(Entry(" ")), Doc(Entry("x")), "EmptyValue", "EN" },
                { Doc(Entry("x")), Doc(Entry(" ")), "EmptyValue", "JA" },
                { Doc(Entry("{0}")), Doc(Entry("{1}")), "PlaceholderMismatch", "PAIR" },
                { Doc(Entry("{0} {0}")), Doc(Entry("{0}")), "PlaceholderMismatch", "PAIR" },
                { Doc(Entry("{x}")), Doc(Entry("x")), "InvalidPlaceholder", "EN" },
                { Doc(Entry("x")), Doc(Entry("{")), "InvalidPlaceholder", "JA" },
                { Doc(Entry("Inheritance Sphere")), Doc(Entry("x")), "GlossaryMismatch", "PAIR" },
                { Doc(Entry("x")), Doc(Entry("還元群")), "GlossaryMismatch", "PAIR" },
                { Doc(Entry("Anomaly")), Doc(Entry("x")), "ForbiddenTerm", "EN" },
                { Doc(Entry("x")), Doc(Entry("アノマリー")), "ForbiddenTerm", "JA" },
                { Doc(Entry("&lt;b&gt;x")), Doc(Entry("x")), "UnbalancedTag", "EN" },
                { Doc(Entry("x")), Doc(Entry("&lt;/color&gt;")), "UnbalancedTag", "JA" },
                { Doc(Entry("&#1;")), Doc(Entry("x")), "InvalidXml", "EN" },
                { Doc(Entry("x")), Doc(Entry("&unknown;")), "InvalidXml", "JA" }
            };
            for (int i = 0; i < negatives.GetLength(0); i++)
            {
                int index = i;
                runner.Add("Rich lore negative validation " + i.ToString(CultureInfo.InvariantCulture), delegate {
                    ExpectIssue(negatives[index, 0], negatives[index, 1], negatives[index, 2], negatives[index, 3]);
                });
            }
            runner.Add("Rich lore audit rejects null English", delegate { PureAssert.Throws<ArgumentNullException>(delegate { LocalizationGlossaryAndParityAuditor.Audit(null, Doc("")); }); });
            runner.Add("Rich lore audit rejects null Japanese", delegate { PureAssert.Throws<ArgumentNullException>(delegate { LocalizationGlossaryAndParityAuditor.Audit(Doc(""), null); }); });
            runner.Add("Rich lore audit rejects zero limit", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { LocalizationGlossaryAndParityAuditor.Audit(Doc(""), Doc(""), 0); }); });
        }
    }
}
