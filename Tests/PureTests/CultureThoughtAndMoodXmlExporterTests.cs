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
    public static class CultureThoughtAndMoodXmlExporterTests
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] CultureJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] Kinds = { "FestivalJoy", "AncestralArchitecturePride", "CulturalHospitality", "EvacuationResolve" };
        private static readonly string[] Shared = { "SwarmDread", "SphereSolidarity", "DelegatedSupplyRelief", "EvacueesWelcomed", "SettlementLost", "RebuildingHope" };
        private static readonly int[] Days = { 5, 3, 3, 2, 3, 5, 3, 4, 8, 5 };
        private static readonly int[] Moods = { 6, 4, 4, 3, -8, 6, 5, 4, -7, 5 };

        private static XmlDocument Parse(string xml)
        {
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            return document;
        }

        private static string Digest(params string[] parts)
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                foreach (string part in parts)
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(part);
                    writer.Write(bytes.Length);
                    writer.Write(bytes);
                }
                writer.Flush();
                using (SHA256 sha = SHA256.Create())
                    return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }

        private static HashSet<string> TranslationKeys(XmlDocument document)
        {
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in document.DocumentElement.ChildNodes)
            {
                PureAssert.AreEqual(XmlNodeType.Element, node.NodeType);
                PureAssert.IsTrue(keys.Add(node.Name));
                PureAssert.IsFalse(String.IsNullOrWhiteSpace(node.InnerText));
            }
            return keys;
        }

        public static void Register(TestSuiteRunner runner)
        {
            string defsXml = CultureThoughtAndMoodXmlExporter.ExportDefsXml();
            string enXml = CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(false);
            string jaXml = CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(true);
            XmlDocument defs = Parse(defsXml), en = Parse(enXml), ja = Parse(jaXml);
            List<string> ids = new List<string>();
            for (int culture = 0; culture < Cultures.Length; culture++)
                for (int kind = 0; kind < Kinds.Length; kind++) ids.Add("INH_Thought_" + Cultures[culture] + "_" + Kinds[kind]);
            foreach (string shared in Shared) ids.Add("INH_Thought_" + shared);

            runner.Add("Thought XML roots and exact counts", delegate {
                PureAssert.AreEqual("Defs", defs.DocumentElement.Name);
                PureAssert.AreEqual(30, defs.DocumentElement.ChildNodes.Count);
                PureAssert.AreEqual(30, defs.SelectNodes("/Defs/ThoughtDef").Count);
                PureAssert.AreEqual("LanguageData", en.DocumentElement.Name);
                PureAssert.AreEqual("LanguageData", ja.DocumentElement.Name);
                PureAssert.AreEqual(60, en.DocumentElement.ChildNodes.Count);
                PureAssert.AreEqual(60, ja.DocumentElement.ChildNodes.Count);
            });
            runner.Add("Thought names valid unique and complete", delegate {
                HashSet<string> actual = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlNode node in defs.SelectNodes("/Defs/ThoughtDef"))
                {
                    PureAssert.AreEqual(1, node.SelectNodes("defName").Count);
                    string id = node["defName"].InnerText;
                    PureAssert.IsTrue(Regex.IsMatch(id, "\\A[A-Za-z0-9_]+\\z"));
                    PureAssert.IsTrue(actual.Add(id));
                }
                PureAssert.IsTrue(actual.SetEquals(ids));
            });
            runner.Add("Thought translation key sets complete and unique", delegate {
                HashSet<string> expected = new HashSet<string>(StringComparer.Ordinal);
                foreach (string id in ids) { expected.Add(id + ".stages.0.label"); expected.Add(id + ".stages.0.description"); }
                HashSet<string> english = TranslationKeys(en), japanese = TranslationKeys(ja);
                PureAssert.AreEqual(60, english.Count);
                PureAssert.AreEqual(60, japanese.Count);
                PureAssert.IsTrue(expected.SetEquals(english));
                PureAssert.IsTrue(expected.SetEquals(japanese));
            });

            for (int i = 0; i < ids.Count; i++)
            {
                int index = i;
                string id = ids[i];
                string path = "/Defs/ThoughtDef[defName='" + id + "']";
                int valueIndex = i < 24 ? i % 4 : i - 24 + 4;
                runner.Add("Thought structure " + id, delegate {
                    PureAssert.AreEqual(1, defs.SelectNodes(path).Count);
                    XmlNode node = defs.SelectSingleNode(path);
                    PureAssert.AreEqual(0, node.Attributes.Count);
                    PureAssert.AreEqual(4, node.ChildNodes.Count);
                    foreach (string field in new string[] { "defName", "durationDays", "stackLimit", "stages" }) PureAssert.AreEqual(1, node.SelectNodes(field).Count);
                    PureAssert.AreEqual(1, node.SelectNodes("stages/li").Count);
                    XmlNode stage = node.SelectSingleNode("stages/li");
                    PureAssert.AreEqual(3, stage.ChildNodes.Count);
                    foreach (string field in new string[] { "label", "description", "baseMoodEffect" }) PureAssert.AreEqual(1, stage.SelectNodes(field).Count);
                });
                runner.Add("Thought duration and stacking " + id, delegate {
                    XmlNode node = defs.SelectSingleNode(path);
                    double days = Double.Parse(node["durationDays"].InnerText, CultureInfo.InvariantCulture);
                    int limit = Int32.Parse(node["stackLimit"].InnerText, CultureInfo.InvariantCulture);
                    PureAssert.IsTrue(days >= 0.5 && days <= 15);
                    PureAssert.AreEqual((double)Days[valueIndex], days);
                    PureAssert.IsTrue(limit >= 1 && limit <= 3);
                    PureAssert.AreEqual(1, limit);
                });
                runner.Add("Thought mood " + id, delegate {
                    double mood = Double.Parse(defs.SelectSingleNode(path + "/stages/li/baseMoodEffect").InnerText, CultureInfo.InvariantCulture);
                    PureAssert.IsTrue(mood >= -12 && mood <= 12);
                    PureAssert.AreEqual((double)Moods[valueIndex], mood);
                });
                foreach (string fieldName in new string[] { "label", "description" })
                {
                    string field = fieldName;
                    string key = id + ".stages.0." + field;
                    runner.Add("Thought bilingual " + key, delegate {
                        XmlNode enNode = en.DocumentElement[key], jaNode = ja.DocumentElement[key];
                        PureAssert.IsNotNull(enNode); PureAssert.IsNotNull(jaNode);
                        PureAssert.IsFalse(String.IsNullOrWhiteSpace(enNode.InnerText));
                        PureAssert.IsFalse(String.IsNullOrWhiteSpace(jaNode.InnerText));
                        PureAssert.AreEqual(defs.SelectSingleNode(path + "/stages/li/" + field).InnerText, enNode.InnerText);
                        PureAssert.AreNotEqual(enNode.InnerText, jaNode.InnerText);
                        if (index < 24) PureAssert.IsTrue(jaNode.InnerText.Contains(CultureJa[index / 4]));
                    });
                }
            }
            foreach (string fieldName in new string[] { "label", "description" })
            {
                string field = fieldName;
                runner.Add("Thought shared Japanese terminology " + field, delegate {
                    PureAssert.IsTrue(ja.DocumentElement["INH_Thought_SwarmDread.stages.0." + field].InnerText.Contains("還元群"));
                    PureAssert.IsTrue(ja.DocumentElement["INH_Thought_SphereSolidarity.stages.0." + field].InnerText.Contains("継承圏"));
                });
            }
            runner.Add("Thought exports exclude unsupported DLC and dependencies", delegate {
                foreach (string xml in new string[] { defsXml, enXml, jaXml }) PureAssert.AreEqual(-1, xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase));
                PureAssert.AreEqual(0, defs.SelectNodes("//*[@MayRequire or @ParentName]").Count);
            });
            runner.Add("Thought output and SHA256 deterministic", delegate {
                string digest = Digest(defsXml, enXml, jaXml);
                PureAssert.IsTrue(Regex.IsMatch(digest, "\\A[0-9a-f]{64}\\z"));
                PureAssert.AreEqual(defsXml, CultureThoughtAndMoodXmlExporter.ExportDefsXml());
                PureAssert.AreEqual(enXml, CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(false));
                PureAssert.AreEqual(jaXml, CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(true));
                PureAssert.AreEqual(digest, Digest(CultureThoughtAndMoodXmlExporter.ExportDefsXml(), CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(false), CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(true)));
                PureAssert.AreNotEqual(digest, Digest(defsXml, enXml, jaXml + " "));
            });
            runner.Add("Thought output independent of current culture", delegate {
                CultureInfo previous = System.Threading.Thread.CurrentThread.CurrentCulture;
                try {
                    System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                    PureAssert.AreEqual(Digest(defsXml, enXml, jaXml), Digest(CultureThoughtAndMoodXmlExporter.ExportDefsXml(), CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(false), CultureThoughtAndMoodXmlExporter.ExportDefInjectedXml(true)));
                } finally { System.Threading.Thread.CurrentThread.CurrentCulture = previous; }
            });
        }
    }
}
