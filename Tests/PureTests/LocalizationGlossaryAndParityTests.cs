using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class LocalizationGlossaryAndParityTests
    {
        private static string Doc(string body) { return "<LanguageData>" + body + "</LanguageData>"; }
        private static string Entry(string key, string value) { return "<" + key + ">" + value + "</" + key + ">"; }
        private static LocalizationAuditReport Pair(string en, string ja) { return LocalizationGlossaryAndParityAuditor.Audit(Doc(en), Doc(ja)); }
        private static void Clean(LocalizationAuditReport report)
        {
            if (report.Issues.Count == 0) return;
            StringBuilder detail = new StringBuilder();
            foreach (LocalizationAuditIssue issue in report.Issues)
                detail.Append(issue.Language).Append('/').Append(issue.Key).Append(':').Append(issue.Code).Append(' ').Append(issue.Detail).Append("; ");
            throw new Exception(detail.ToString());
        }
        private static void Issue(LocalizationAuditReport report, string code, string language, string key)
        {
            PureAssert.IsFalse(report.Passed);
            foreach (LocalizationAuditIssue issue in report.Issues)
                if (issue.Code == code && issue.Language == language && issue.Key == key && !issue.IsWarning) return;
            throw new Exception("Missing error " + code + " " + language + " " + key);
        }
        private static void AddCase(TestSuiteRunner runner, string name, string en, string ja, string code, string language, string key)
        {
            runner.Add("Localization " + name, delegate { Issue(Pair(en, ja), code, language, key); });
        }
        private static void CleanExport(string name, string en, string ja)
        {
            try
            {
                XmlDocument english = new XmlDocument();
                XmlDocument japanese = new XmlDocument();
                english.XmlResolver = null;
                japanese.XmlResolver = null;
                english.LoadXml(en);
                japanese.LoadXml(ja);
                PureAssert.IsTrue(english.DocumentElement.SelectNodes("*").Count > 0);
                PureAssert.IsTrue(japanese.DocumentElement.SelectNodes("*").Count > 0);
                Clean(LocalizationGlossaryAndParityAuditor.Audit(en, ja));
            }
            catch (Exception ex) { throw new Exception(name + ": " + ex.Message, ex); }
        }
        private static void PlannedExports()
        {
            ContentPackExportPlan plan = ContentPackExportPlanner.BuildFullPlan();
            Dictionary<string, string> english = new Dictionary<string, string>(StringComparer.Ordinal);
            Dictionary<string, string> japanese = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (PlannedPackFile file in plan.AllFiles)
            {
                if (file.ContentKind == "KeyedEnXml") english.Add(file.RelativePath.Replace("/English/", "/LANG/"), file.Utf8Content);
                if (file.ContentKind == "KeyedJaXml") japanese.Add(file.RelativePath.Replace("/Japanese/", "/LANG/"), file.Utf8Content);
            }
            PureAssert.IsTrue(english.Count > 0);
            PureAssert.AreEqual(english.Count, japanese.Count);
            foreach (KeyValuePair<string, string> item in english)
            {
                PureAssert.IsTrue(japanese.ContainsKey(item.Key));
                CleanExport(item.Key, item.Value, japanese[item.Key]);
            }
        }
        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("Localization planned exports all pairs clean", PlannedExports);
            runner.Add("Localization research export clean", delegate { CleanExport("research", ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(false), ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(true)); });
            runner.Add("Localization culture thing and recipe export clean", delegate { CleanExport("culture", CultureThingAndRecipeXmlExporter.ExportKeyedTranslationsXml(false), CultureThingAndRecipeXmlExporter.ExportKeyedTranslationsXml(true)); });

            string[] ids = { "Alpha", "Beta", "Gamma", "K0", "Button", "Header", "Under_score", "With.Dot", "LongKey", "lower" };
            foreach (string idValue in ids)
            {
                string id = idValue;
                AddCase(runner, "missing " + id, Entry(id, "x"), "", "MissingKey", "JA", id);
                AddCase(runner, "extra " + id, "", Entry(id, "x"), "ExtraKey", "JA", id);
                AddCase(runner, "duplicate EN " + id, Entry(id, "x") + Entry(id, "y"), Entry(id, "z"), "DuplicateKey", "EN", id);
                AddCase(runner, "duplicate JA " + id, Entry(id, "x"), Entry(id, "y") + Entry(id, "z"), "DuplicateKey", "JA", id);
            }
            string[,] placeholderPairs = {
                { "{0}", "{1}" }, { "{0} {1}", "{0}" }, { "{0}", "{0} {0}" },
                { "{0} {0}", "{0} {1}" }, { "{2}", "{20}" }, { "{1} {2}", "{2} {2}" },
                { "{0,5}", "{1,5}" }, { "{0:N2}", "{1:N2}" }, { "plain", "{0}" }, { "{3}", "plain" }
            };
            for (int i = 0; i < placeholderPairs.GetLength(0); i++)
                AddCase(runner, "placeholder mismatch " + i, Entry("A", placeholderPairs[i, 0]), Entry("A", placeholderPairs[i, 1]), "PlaceholderMismatch", "PAIR", "A");
            string[] invalidFormats = { "{", "}", "{x}", "{-1}", "{+1}", "{ 0}", "{0,}", "{0,+}", "{0:bad{value}", "{0,abc}" };
            foreach (string formatValue in invalidFormats)
            {
                string format = formatValue;
                AddCase(runner, "invalid placeholder " + format, Entry("A", format), Entry("A", "ok"), "InvalidPlaceholder", "EN", "A");
            }
            string[] validFormats = { "{0}", "{1} {0}", "{01,4:N2}", "{{literal}}", "{{{0}}}", "{0,-3}", "{0:X}", "{12}" };
            foreach (string formatValue in validFormats)
            {
                string format = formatValue;
                runner.Add("Localization valid format " + format, delegate { Clean(Pair(Entry("A", format), Entry("A", format))); });
            }
            string[,] equivalentFormats = {
                { "{0} {1}", "{1} {0}" }, { "{00}", "{0}" },
                { "{0,-3:N2}", "{0}" }, { "{{0}} {1}", "{1} {{0}}" }
            };
            for (int i = 0; i < equivalentFormats.GetLength(0); i++)
            {
                string en = equivalentFormats[i, 0], ja = equivalentFormats[i, 1];
                runner.Add("Localization equivalent placeholders " + i, delegate { Clean(Pair(Entry("A", en), Entry("A", ja))); });
            }
            string[] badTags = { "&lt;color=red&gt;x", "&lt;color=#ffffff&gt;x", "&lt;color=red", "&lt;/color&gt;", "&lt;color&gt;x&lt;/color&gt;", "&lt;color=&gt;", "&lt;b&gt;x", "&lt;/b&gt;", "&lt;b/&gt;", "&lt;b&gt;&lt;color=red&gt;x&lt;/b&gt;&lt;/color&gt;" };
            foreach (string tagValue in badTags)
            {
                string tag = tagValue;
                AddCase(runner, "bad tag " + tag, Entry("A", tag), Entry("A", "x"), "UnbalancedTag", "EN", "A");
            }
            string[] goodTags = { "&lt;color=red&gt;x&lt;/color&gt;", "&lt;b&gt;x&lt;/b&gt;", "<b>x</b>", "&lt;color=red&gt;&lt;b&gt;x&lt;/b&gt;&lt;/color&gt;", "&lt;br&gt;" };
            foreach (string tagValue in goodTags)
            {
                string tag = tagValue;
                runner.Add("Localization valid tag " + tag, delegate { Clean(Pair(Entry("A", tag), Entry("A", "x"))); });
            }
            string[] forbidden = { "Anomaly", "anomaly", "ANOMALY", "AnOmAlY", "(Anomaly)", "Anomaly 1", "アノマリー", "アノマリー DLC" };
            foreach (string termValue in forbidden)
            {
                string term = termValue;
                AddCase(runner, "forbidden EN " + term, Entry("A", term), Entry("A", "x"), "ForbiddenTerm", "EN", "A");
                AddCase(runner, "forbidden JA " + term, Entry("A", "x"), Entry("A", term), "ForbiddenTerm", "JA", "A");
            }
            string[,] glossary = { { "Inheritance Sphere", "継承圏" }, { "Reduction Swarm", "還元群" }, { "Delegated", "委任" } };
            for (int i = 0; i < glossary.GetLength(0); i++)
            {
                string en = glossary[i, 0], ja = glossary[i, 1];
                AddCase(runner, "glossary missing JA " + en, Entry("A", en), Entry("A", "other"), "GlossaryMismatch", "PAIR", "A");
                AddCase(runner, "glossary extra JA " + en, Entry("A", "other"), Entry("A", ja), "GlossaryMismatch", "PAIR", "A");
                AddCase(runner, "glossary case drift " + en, Entry("A", en.ToUpperInvariant()), Entry("A", "other"), "GlossaryMismatch", "PAIR", "A");
                runner.Add("Localization glossary valid " + en, delegate { Clean(Pair(Entry("A", en), Entry("A", ja))); });
            }
            int[] controls = { 0, 1, 2, 8, 11, 12, 14, 27, 31 };
            foreach (int controlValue in controls)
            {
                int control = controlValue;
                AddCase(runner, "control EN " + control, Entry("A", "x" + (char)control), Entry("A", "x"), "InvalidXml", "EN", "");
                AddCase(runner, "control JA " + control, Entry("A", "x"), Entry("A", "x" + (char)control), "InvalidXml", "JA", "");
            }
            string[] invalidXml = { "<LanguageData>", "<Wrong/>", "<LanguageData bad='1'/>", "<LanguageData><A bad='1'>x</A></LanguageData>", "<LanguageData><A><i>x</i></A></LanguageData>", "<!DOCTYPE LanguageData [<!ENTITY x 'x'>]><LanguageData><A>&x;</A></LanguageData>", "<LanguageData xmlns='urn:x'><A>x</A></LanguageData>", "<LanguageData><A>&#1;</A></LanguageData>" };
            foreach (string xmlValue in invalidXml)
            {
                string xml = xmlValue;
                runner.Add("Localization invalid XML " + xml, delegate { Issue(LocalizationGlossaryAndParityAuditor.Audit(xml, Doc(Entry("A", "x"))), "InvalidXml", "EN", ""); });
            }
            runner.Add("Localization empty EN", delegate { Issue(Pair(Entry("A", " "), Entry("A", "x")), "EmptyValue", "EN", "A"); });
            runner.Add("Localization empty JA", delegate { Issue(Pair(Entry("A", "x"), Entry("A", "")), "EmptyValue", "JA", "A"); });
            runner.Add("Localization null EN", delegate { PureAssert.Throws<ArgumentNullException>(delegate { LocalizationGlossaryAndParityAuditor.Audit(null, Doc("")); }); });
            runner.Add("Localization null JA", delegate { PureAssert.Throws<ArgumentNullException>(delegate { LocalizationGlossaryAndParityAuditor.Audit(Doc(""), null); }); });
            runner.Add("Localization invalid line limit", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { LocalizationGlossaryAndParityAuditor.Audit(Doc(""), Doc(""), 0); }); });
            runner.Add("Localization line warning", delegate {
                LocalizationAuditReport r = LocalizationGlossaryAndParityAuditor.Audit(Doc(Entry("GoButton", "12345")), Doc(Entry("GoButton", "ok")), 4);
                PureAssert.IsTrue(r.Passed); PureAssert.AreEqual(1, r.Issues.Count); PureAssert.AreEqual("LineTooLong", r.Issues[0].Code); PureAssert.IsTrue(r.Issues[0].IsWarning);
            });
            runner.Add("Localization per-line and scalar length", delegate { Clean(LocalizationGlossaryAndParityAuditor.Audit(Doc(Entry("GoHeader", "&#x1F600;12\n123")), Doc(Entry("GoHeader", "ok")), 3)); });
            runner.Add("Localization markup excluded from width", delegate { Clean(LocalizationGlossaryAndParityAuditor.Audit(Doc(Entry("GoButton", "&lt;color=red&gt;&lt;b&gt;123&lt;/b&gt;&lt;/color&gt;")), Doc(Entry("GoButton", "ok")), 3)); });
            runner.Add("Localization long non-control text is not a warning", delegate { Clean(LocalizationGlossaryAndParityAuditor.Audit(Doc(Entry("Description", "12345")), Doc(Entry("Description", "ok")), 4)); });
            runner.Add("Localization legal XML whitespace", delegate { Clean(Pair(Entry("A", "one&#9;two&#10;three&#13;four"), Entry("A", "ok"))); });
            runner.Add("Localization report roundtrip deterministic", delegate {
                LocalizationAuditReport r = Pair(Entry("Z", "{0}") + Entry("A", "Delegated"), Entry("Z", "{1}") + Entry("A", "x"));
                string xml = LocalizationAuditReportXmlCodec.Write(r);
                PureAssert.AreEqual(xml, LocalizationAuditReportXmlCodec.Write(LocalizationAuditReportXmlCodec.Read(xml)));
                PureAssert.AreEqual(xml, LocalizationAuditReportXmlCodec.Write(Pair(Entry("A", "Delegated") + Entry("Z", "{0}"), Entry("A", "x") + Entry("Z", "{1}"))));
            });
            runner.Add("Localization report rejects DTD", delegate { PureAssert.Throws<XmlException>(delegate { LocalizationAuditReportXmlCodec.Read("<!DOCTYPE x [<!ENTITY x 'x'>]><LocalizationAuditReport version='1'/>"); }); });
            runner.Add("Localization report rejects bad severity", delegate { PureAssert.Throws<XmlException>(delegate { LocalizationAuditReportXmlCodec.Read("<LocalizationAuditReport version='1'><Issue code='X' language='EN' key='A' severity='pass'/></LocalizationAuditReport>"); }); });
        }
    }
}
