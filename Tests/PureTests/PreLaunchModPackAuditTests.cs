using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class PreLaunchModPackAuditTests
    {
        private static XmlDocument Parse(string text)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(text))
            using (XmlReader reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) doc.Load(reader);
            return doc;
        }
        private static string ReplaceFirst(string s, string oldValue, string newValue)
        {
            int i = s.IndexOf(oldValue, StringComparison.Ordinal);
            if (i < 0) throw new Exception("Missing mutation target: " + oldValue);
            return s.Substring(0, i) + newValue + s.Substring(i + oldValue.Length);
        }
        public static void Register(TestSuiteRunner runner)
        {
            PreLaunchAuditReport report = PreLaunchModPackAuditor.AuditStandard();
            string xml = PreLaunchAuditXmlCodec.Serialize(report);
            runner.Add("Prelaunch reports unresolved launch blockers", delegate {
                PureAssert.IsFalse(report.Passed);
                PureAssert.IsTrue(report.Violations.Contains("Missing required eight ScenarioDefs: scenario exporter is not implemented"));
                PureAssert.IsTrue(report.Violations.Contains("IncidentDefs are abstract and require an IncidentWorker adapter"));
                PureAssert.AreEqual(2, report.Violations.Count);
            });
            runner.Add("Prelaunch deterministic report", delegate {
                PreLaunchAuditReport again = PreLaunchModPackAuditor.AuditStandard();
                PureAssert.AreEqual(report.GlobalPreLaunchDigest, again.GlobalPreLaunchDigest);
                PureAssert.AreEqual(xml, PreLaunchAuditXmlCodec.Serialize(again));
                PureAssert.AreEqual(64, report.GlobalPreLaunchDigest.Length);
            });
            runner.Add("Prelaunch strict XML round trip", delegate {
                PreLaunchAuditReport copy = PreLaunchAuditXmlCodec.Deserialize(xml);
                PureAssert.AreEqual(xml, PreLaunchAuditXmlCodec.Serialize(copy));
                PureAssert.AreEqual(report.GlobalPreLaunchDigest, copy.GlobalPreLaunchDigest);
                PureAssert.AreEqual(report.Artifacts.Count, copy.Artifacts.Count);
                PureAssert.AreEqual(report.Violations.Count, copy.Violations.Count);
            });
            runner.Add("Prelaunch cross artifact def names and language parity", delegate {
                HashSet<string> defs = new HashSet<string>(StringComparer.Ordinal);
                HashSet<string> en = new HashSet<string>(StringComparer.Ordinal), ja = new HashSet<string>(StringComparer.Ordinal);
                List<KeyValuePair<string,string>> files = new List<KeyValuePair<string,string>>();
                foreach (PlannedPackFile f in ContentPackExportPlanner.BuildFullPlan().AllFiles) files.Add(new KeyValuePair<string,string>(f.RelativePath, f.Utf8Content));
                files.Add(new KeyValuePair<string,string>("Research/Defs.xml", ResearchAndScenarioXmlExporter.ExportResearchDefsXml()));
                files.Add(new KeyValuePair<string,string>("Research/Languages/English/Keys.xml", ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(false)));
                files.Add(new KeyValuePair<string,string>("Research/Languages/Japanese/Keys.xml", ResearchAndScenarioXmlExporter.ExportResearchKeyedTranslationsXml(true)));
                files.Add(new KeyValuePair<string,string>("Faction/Defs.xml", FactionAndIncidentXmlExporter.ExportDefsXml()));
                files.Add(new KeyValuePair<string,string>("Faction/Languages/English/Keys.xml", FactionAndIncidentXmlExporter.ExportKeyedTranslationsXml(false)));
                files.Add(new KeyValuePair<string,string>("Faction/Languages/Japanese/Keys.xml", FactionAndIncidentXmlExporter.ExportKeyedTranslationsXml(true)));
                int count = 0;
                foreach (KeyValuePair<string,string> f in files) {
                    PureAssert.IsTrue(f.Key.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) < 0);
                    PureAssert.IsTrue(f.Value.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) < 0);
                    XmlDocument d = Parse(f.Value);
                    if (d.DocumentElement.Name == "Defs") foreach (XmlNode n in d.SelectNodes("/Defs/*/defName")) { count++; PureAssert.IsTrue(defs.Add(n.InnerText)); }
                    if (d.DocumentElement.Name == "InheritanceSpeciesProfiles") foreach (XmlNode n in d.SelectNodes("/InheritanceSpeciesProfiles/species/defName")) { count++; PureAssert.IsTrue(defs.Add(n.InnerText)); }
                    if (d.DocumentElement.Name == "LanguageData") foreach (XmlNode n in d.DocumentElement.ChildNodes) if (n.NodeType == XmlNodeType.Element) {
                        HashSet<string> keys = f.Key.IndexOf("/English/", StringComparison.OrdinalIgnoreCase) >= 0 ? en : ja;
                        PureAssert.IsTrue(keys.Add(n.Name)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(n.InnerText));
                    }
                }
                PureAssert.AreEqual(count, defs.Count); PureAssert.IsTrue(count > 300); PureAssert.IsTrue(en.Count > 0); PureAssert.IsTrue(en.SetEquals(ja));
            });
            foreach (string value in report.Artifacts) {
                string item = value;
                runner.Add("Prelaunch artifact digest " + item.Substring(0, item.LastIndexOf('|')), delegate {
                    int p = item.LastIndexOf('|'); PureAssert.IsTrue(p > 0); PureAssert.AreEqual(64, item.Length - p - 1);
                    foreach (char c in item.Substring(p + 1)) PureAssert.IsTrue("0123456789abcdef".IndexOf(c) >= 0);
                    PureAssert.IsTrue(xml.Contains(item));
                });
            }
            for (int from = 7; from <= 10; from++) for (int to = from; to <= 10; to++) for (int colony = 1; colony <= 2; colony++) for (int world = 1; world <= 2; world++) {
                string prefix = "Migration/" + from + "-" + to + "-" + colony + "-" + world + "|";
                runner.Add("Prelaunch migration " + prefix, delegate {
                    int found = 0; foreach (string a in report.Artifacts) if (a.StartsWith(prefix, StringComparison.Ordinal)) found++;
                    PureAssert.AreEqual(1, found);
                });
            }
            runner.Add("Prelaunch excluded DLC migration rejection recorded", delegate {
                bool found = false; foreach (string a in report.Artifacts) if (a.StartsWith("Migration/ExcludedDlcRejection|", StringComparison.Ordinal)) found = true;
                PureAssert.IsTrue(found);
            });
            for (int i = 0; i < 32; i++) {
                int index = i;
                runner.Add("Prelaunch rejects digest tampering " + index, delegate {
                    char old = report.GlobalPreLaunchDigest[index]; char replacement = old == '0' ? '1' : '0';
                    string bad = report.GlobalPreLaunchDigest.Substring(0, index) + replacement + report.GlobalPreLaunchDigest.Substring(index + 1);
                    PureAssert.Throws<FormatException>(delegate { PreLaunchAuditXmlCodec.Deserialize(ReplaceFirst(xml, "digest=\"" + report.GlobalPreLaunchDigest + "\"", "digest=\"" + bad + "\"")); });
                });
            }
            foreach (string bad in new string[] {
                xml.Replace("format=\"1\"", "format=\"2\""), xml.Replace("<artifacts>", "<artifacts extra=\"1\">"),
                xml.Replace("<violations>", "<violations extra=\"1\">"), xml.Replace("<item>", "<item extra=\"1\">"),
                xml.Replace("<preLaunchAudit ", "<preLaunchAudit extra=\"1\" "), xml.Replace("<artifacts>", "<artifacts><item>injected</item>"),
                xml.Replace("<violations>", "<violations><item>injected</item>"), " " + xml, xml + " ",
                xml.Replace("</artifacts>", "<item></item></artifacts>"), xml.Replace("<artifacts>", "<artifacts><!--comment-->"),
                xml.Replace("<violations>", "<violations><!--comment-->"), xml.Replace("<artifacts>", "<artifacts>\n") }) {
                string mutated = bad;
                runner.Add("Prelaunch rejects noncanonical XML " + mutated.GetHashCode(), delegate { PureAssert.Throws<FormatException>(delegate { PreLaunchAuditXmlCodec.Deserialize(mutated); }); });
            }
            runner.Add("Prelaunch rejects DTD", delegate { PureAssert.Throws<XmlException>(delegate { PreLaunchAuditXmlCodec.Deserialize("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///secret'>]><x>&e;</x>"); }); });
            runner.Add("Prelaunch rejects null input", delegate { PureAssert.Throws<ArgumentNullException>(delegate { PreLaunchAuditXmlCodec.Deserialize(null); }); });
        }
    }
}
