using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class NativeSmokeTestScenarioMatrixTests
    {
        private static readonly string[] Ids = { "base_en", "base_ja", "royalty", "ideology", "biotech", "odyssey", "all_four_ja", "legacy_schema_9" };
        private static readonly string[] Languages = { "EN", "JA", "EN", "EN", "EN", "EN", "JA", "EN" };
        private static readonly SmokeMatrixDlc[] Dlcs = { SmokeMatrixDlc.None, SmokeMatrixDlc.None, SmokeMatrixDlc.Royalty, SmokeMatrixDlc.Ideology, SmokeMatrixDlc.Biotech, SmokeMatrixDlc.Odyssey, (SmokeMatrixDlc)15, SmokeMatrixDlc.None };
        private static readonly string[] Steps = { "Launch", "Launch", "Launch", "Launch", "Launch", "Launch", "NewGame,Save,Reload,1000TickSoak", "LegacySchema9SaveUpgradeLoad" };
        private static readonly string[] Patterns = { "XML error", "Could not resolve cross-reference", "Config error", "NullReferenceException", "MissingMethodException", "TypeLoadException", "InvalidOperationException", "Exception ticking" };

        private static XmlDocument Document(string xml)
        {
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            document.LoadXml(xml);
            return document;
        }

        public static void Register(TestSuiteRunner runner)
        {
            NativeSmokeTestScenarioMatrixModel model = new NativeSmokeTestScenarioMatrixModel();
            string xml = NativeSmokeTestScenarioMatrixXmlCodec.Write(model);
            runner.Add("127B scenario count and version", delegate {
                PureAssert.AreEqual(8, model.Scenarios.Count);
                PureAssert.AreEqual("1.7.5033 rev1153", NativeSmokeTestScenarioMatrixModel.GameVersion);
                HashSet<string> unique = new HashSet<string>(StringComparer.Ordinal);
                foreach (SmokeMatrixScenario scenario in model.Scenarios) PureAssert.IsTrue(unique.Add(scenario.Id));
            });
            runner.Add("127B scenario list is read only", delegate {
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<SmokeMatrixScenario>)model.Scenarios).RemoveAt(0); });
            });
            for (int i = 0; i < Ids.Length; i++)
            {
                int index = i;
                runner.Add("127B scenario definition " + Ids[i], delegate {
                    SmokeMatrixScenario scenario = model.Scenarios[index];
                    PureAssert.AreEqual(Ids[index], scenario.Id);
                    PureAssert.AreEqual(Languages[index], scenario.Language);
                    PureAssert.AreEqual(Dlcs[index], scenario.Dlcs);
                    PureAssert.AreEqual(Steps[index], scenario.Steps);
                });
                foreach (string fieldValue in new string[] { "id", "language", "dlcs", "steps" })
                {
                    string field = fieldValue;
                    runner.Add("127B reject changed " + Ids[i] + " " + field, delegate {
                        XmlDocument document = Document(xml);
                        ((XmlElement)document.DocumentElement.ChildNodes[index]).SetAttribute(field, "altered");
                        PureAssert.Throws<FormatException>(delegate { NativeSmokeTestScenarioMatrixXmlCodec.Read(document.OuterXml); });
                    });
                    runner.Add("127B reject missing " + Ids[i] + " " + field, delegate {
                        XmlDocument document = Document(xml);
                        ((XmlElement)document.DocumentElement.ChildNodes[index]).RemoveAttribute(field);
                        PureAssert.Throws<FormatException>(delegate { NativeSmokeTestScenarioMatrixXmlCodec.Read(document.OuterXml); });
                    });
                }
            }
            string[] blanks = { null, "", " ", "\t", "\r\n", " \r\n\t " };
            for (int i = 0; i < blanks.Length; i++)
            {
                int index = i;
                runner.Add("127B unexecuted blank " + i, delegate {
                    PlayerLogVerdictResult result = PlayerLogVerdictParser.Parse(blanks[index]);
                    PureAssert.AreEqual(PlayerLogVerdict.NotExecuted, result.Verdict);
                    PureAssert.AreEqual(0, result.Findings.Count);
                });
            }
            foreach (string patternValue in Patterns)
            {
                string pattern = patternValue;
                for (int variation = 0; variation < 4; variation++)
                {
                    int variant = variation;
                    runner.Add("127B log signature " + pattern + " variant " + variation, delegate {
                        string text = variant == 0 ? pattern : variant == 1 ? pattern.ToLowerInvariant() : variant == 2 ? pattern.ToUpperInvariant() : "prefix " + pattern + " suffix";
                        PlayerLogVerdictResult result = PlayerLogVerdictParser.Parse("start\r\n" + text + "\nend");
                        PureAssert.AreEqual(PlayerLogVerdict.Fail, result.Verdict);
                        PureAssert.AreEqual(1, result.Findings.Count);
                        PureAssert.AreEqual(2, result.Findings[0].LineNumber);
                        PureAssert.AreEqual(pattern, result.Findings[0].Pattern);
                        PureAssert.AreEqual(text, result.Findings[0].Line);
                    });
                }
            }
            runner.Add("127B all signature findings retain line order", delegate {
                string input = String.Join("\n", Patterns);
                PlayerLogVerdictResult result = PlayerLogVerdictParser.Parse(input);
                PureAssert.AreEqual(PlayerLogVerdict.Fail, result.Verdict);
                PureAssert.AreEqual(Patterns.Length, result.Findings.Count);
                for (int i = 0; i < Patterns.Length; i++) {
                    PureAssert.AreEqual(i + 1, result.Findings[i].LineNumber);
                    PureAssert.AreEqual(Patterns[i], result.Findings[i].Pattern);
                    PureAssert.AreEqual(Patterns[i], result.Findings[i].Line);
                }
            });
            runner.Add("127B multiple signatures and repeated lines", delegate {
                PlayerLogVerdictResult result = PlayerLogVerdictParser.Parse("XML error Config error\nXML error\n");
                PureAssert.AreEqual(3, result.Findings.Count);
                PureAssert.AreEqual("XML error", result.Findings[0].Pattern);
                PureAssert.AreEqual("Config error", result.Findings[1].Pattern);
                PureAssert.AreEqual(2, result.Findings[2].LineNumber);
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<PlayerLogFinding>)result.Findings).Clear(); });
            });
            runner.Add("127B markerless log cannot pass", delegate {
                PureAssert.AreNotEqual(PlayerLogVerdict.Pass, PlayerLogVerdictParser.Parse("ordinary unrelated text").Verdict);
            });
            runner.Add("127B XML round trip and independent digest", delegate {
                NativeSmokeTestScenarioMatrixModel decoded = NativeSmokeTestScenarioMatrixXmlCodec.Read(xml);
                PureAssert.AreEqual(xml, NativeSmokeTestScenarioMatrixXmlCodec.Write(decoded));
                string digest = NativeSmokeTestScenarioMatrixXmlCodec.Digest(decoded);
                using (SHA256 sha = SHA256.Create()) {
                    string expected = BitConverter.ToString(sha.ComputeHash(new UTF8Encoding(false).GetBytes(xml))).Replace("-", "").ToLowerInvariant();
                    PureAssert.AreEqual(expected, digest);
                }
                PureAssert.AreEqual(64, digest.Length);
            });
            runner.Add("127B XML attributes can be reordered", delegate {
                XmlDocument document = Document(xml);
                XmlElement first = (XmlElement)document.DocumentElement.FirstChild;
                XmlAttribute attribute = first.Attributes[0];
                first.Attributes.Remove(attribute);
                first.Attributes.Append(attribute);
                PureAssert.AreEqual(xml, NativeSmokeTestScenarioMatrixXmlCodec.Write(NativeSmokeTestScenarioMatrixXmlCodec.Read(document.OuterXml)));
            });
            runner.Add("127B XML formatting whitespace accepted", delegate {
                PureAssert.AreEqual(xml, NativeSmokeTestScenarioMatrixXmlCodec.Write(NativeSmokeTestScenarioMatrixXmlCodec.Read(xml.Replace("/><Scenario", "/>\n  <Scenario"))));
            });
            runner.Add("127B XML null input", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { NativeSmokeTestScenarioMatrixXmlCodec.Read(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { NativeSmokeTestScenarioMatrixXmlCodec.Write(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { NativeSmokeTestScenarioMatrixXmlCodec.Digest(null); });
            });
            runner.Add("127B XML rejects DTD", delegate {
                PureAssert.Throws<XmlException>(delegate { NativeSmokeTestScenarioMatrixXmlCodec.Read("<!DOCTYPE NativeSmokeTestMatrix [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + xml); });
            });
            runner.Add("127B XML rejects malformed", delegate {
                PureAssert.Throws<XmlException>(delegate { NativeSmokeTestScenarioMatrixXmlCodec.Read("<NativeSmokeTestMatrix>"); });
            });
            string[] tampered = {
                xml.Replace("1.7.5033 rev1153", "1.7.5036 rev31"),
                xml.Replace("<NativeSmokeTestMatrix ", "<NativeSmokeTestMatrix extra=\"x\" "),
                xml.Replace("<Scenario ", "<Scenario verdict=\"Pass\" "),
                xml.Replace("</NativeSmokeTestMatrix>", "<Scenario /></NativeSmokeTestMatrix>"),
                xml.Replace("</NativeSmokeTestMatrix>", "<!--extra--></NativeSmokeTestMatrix>"),
                xml.Replace("</NativeSmokeTestMatrix>", "text</NativeSmokeTestMatrix>"),
                xml.Replace("<Scenario ", "<Other "),
                xml.Replace("NativeSmokeTestMatrix", "OtherMatrix")
            };
            for (int i = 0; i < tampered.Length; i++)
            {
                int index = i;
                runner.Add("127B XML rejects structural tamper " + i, delegate {
                    PureAssert.Throws<FormatException>(delegate { NativeSmokeTestScenarioMatrixXmlCodec.Read(tampered[index]); });
                });
            }
            for (int i = 0; i < Ids.Length; i++)
            {
                int index = i;
                runner.Add("127B XML rejects removed scenario " + Ids[i], delegate {
                    XmlDocument document = Document(xml);
                    document.DocumentElement.RemoveChild(document.DocumentElement.ChildNodes[index]);
                    PureAssert.Throws<FormatException>(delegate { NativeSmokeTestScenarioMatrixXmlCodec.Read(document.OuterXml); });
                });
            }
            runner.Add("127B XML rejects reordered scenarios", delegate {
                XmlDocument document = Document(xml);
                XmlNode first = document.DocumentElement.FirstChild;
                document.DocumentElement.RemoveChild(first);
                document.DocumentElement.AppendChild(first);
                PureAssert.Throws<FormatException>(delegate { NativeSmokeTestScenarioMatrixXmlCodec.Read(document.OuterXml); });
            });
        }
    }
}
