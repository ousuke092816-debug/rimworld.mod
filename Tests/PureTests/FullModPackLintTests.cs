using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class FullModPackLintTests
    {
        public static void Register(TestSuiteRunner runner)
        {
            FullModPackLintReport report = FullModPackLinter.AuditStandard();
            string xml = FullModPackLintXmlCodec.Serialize(report);
            runner.Add("full-lint/passes-with-zero-violations", delegate { PureAssert.IsTrue(report.Passed); PureAssert.AreEqual(0, report.Violations.Count); });
            runner.Add("full-lint/profile-and-abstract-are-not-def-declarations", delegate { foreach (string v in report.Violations) { PureAssert.IsFalse(v.StartsWith("Duplicate defName: INH_Species_", StringComparison.Ordinal)); PureAssert.IsFalse(v.StartsWith("Missing defName:", StringComparison.Ordinal)); } });
            string[] requiredArtifacts = { "Research/Scenarios.xml|", "Research/ScenarioLanguages/English.xml|", "Research/ScenarioLanguages/Japanese.xml|", "CultureCatalogue/Recipes.xml|" };
            foreach (string prefix in requiredArtifacts)
            {
                string expected = prefix;
                runner.Add("full-lint/includes-" + expected, delegate { bool found = false; foreach (string a in report.Artifacts) if (a.StartsWith(expected, StringComparison.Ordinal)) found = true; PureAssert.IsTrue(found); });
            }
            runner.Add("full-lint/roundtrip", delegate { FullModPackLintReport copy = FullModPackLintXmlCodec.Deserialize(xml); PureAssert.AreEqual(xml, FullModPackLintXmlCodec.Serialize(copy)); PureAssert.AreEqual(report.FullModPackLintDigest, copy.FullModPackLintDigest); PureAssert.IsTrue(copy.Passed); PureAssert.AreEqual(0, copy.Violations.Count); });
            runner.Add("full-lint/null-read", delegate { PureAssert.Throws<ArgumentNullException>(delegate { FullModPackLintXmlCodec.Deserialize(null); }); });
            runner.Add("full-lint/null-write", delegate { PureAssert.Throws<ArgumentNullException>(delegate { FullModPackLintXmlCodec.Serialize(null); }); });
            runner.Add("full-lint/dtd", delegate { PureAssert.Throws<XmlException>(delegate { FullModPackLintXmlCodec.Deserialize("<!DOCTYPE fullModPackLint [<!ENTITY x 'x'>]>" + xml); }); });
            runner.Add("full-lint/sorted-unique-artifacts", delegate { for (int i = 1; i < report.Artifacts.Count; i++) PureAssert.IsTrue(StringComparer.Ordinal.Compare(report.Artifacts[i - 1], report.Artifacts[i]) < 0); });
            runner.Add("full-lint/sorted-violations", delegate { for (int i = 1; i < report.Violations.Count; i++) PureAssert.IsTrue(StringComparer.Ordinal.Compare(report.Violations[i - 1], report.Violations[i]) <= 0); });
            runner.Add("full-lint/repeatable", delegate { PureAssert.AreEqual(xml, FullModPackLintXmlCodec.Serialize(FullModLinterAgain())); });
            for (int i = 0; i < report.FullModPackLintDigest.Length; i++)
            {
                int index = i;
                runner.Add("full-lint/digest-mutation-" + index, delegate { string digest = report.FullModPackLintDigest; char replacement = digest[index] == '0' ? '1' : '0'; string changed = digest.Substring(0, index) + replacement + digest.Substring(index + 1); PureAssert.Throws<FormatException>(delegate { FullModPackLintXmlCodec.Deserialize(xml.Replace(digest, changed)); }); });
            }
            foreach (string artifact in report.Artifacts)
            {
                string entry = artifact;
                runner.Add("full-lint/artifact-" + entry.Split('|')[0], delegate { int separator = entry.LastIndexOf('|'); PureAssert.IsTrue(separator > 0); PureAssert.AreEqual(64, entry.Length - separator - 1); PureAssert.IsFalse(entry.ToLowerInvariant().Contains("anomaly")); string hash = entry.Substring(separator + 1); foreach (char c in hash) PureAssert.IsTrue((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')); });
            }
            string[] invalid = { "<fullModPackLint format=\"2\"", "<fullModPackLint format=\"1\" extra=\"x\"", "<fullModPackLint format=\"1\" digest=\"\"" };
            foreach (string start in invalid) { string replacement = start; runner.Add("full-lint/invalid-header-" + start, delegate { int end = xml.IndexOf('>'); PureAssert.Throws<Exception>(delegate { FullModPackLintXmlCodec.Deserialize(replacement + xml.Substring(end)); }); }); }
        }
        private static FullModPackLintReport FullModLinterAgain() { return FullModPackLinter.AuditStandard(); }
    }
}
