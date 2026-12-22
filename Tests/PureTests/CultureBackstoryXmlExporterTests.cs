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
    public static class CultureBackstoryXmlExporterTests
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] JapaneseCultures = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] Roles = { "ArchiveChild", "WorkshopChild", "GardenChild", "CourierChild", "Archivist", "Builder", "Steward", "Envoy" };
        private static readonly string[] Skills1 = { "Intellectual", "Crafting", "Plants", "Social", "Intellectual", "Construction", "Plants", "Social" };
        private static readonly string[] Skills2 = { "Artistic", "Construction", "Animals", "Melee", "Artistic", "Crafting", "Animals", "Shooting" };
        private static readonly string[] Skills3 = { "Mining", "Social", "Intellectual", "Crafting", "Mining", "Social", "Intellectual", "Crafting" };
        private static readonly string[] Fields = { "title", "titleShort", "description" };

        private static XmlDocument Parse(string xml)
        {
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
        }

        // Frame UTF-8 byte lengths so distinct XML tuples cannot share a concatenation.
        private static string Digest(params string[] parts)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                foreach (string part in parts)
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(part);
                    uint length = (uint)bytes.Length;
                    while (length >= 128) { stream.WriteByte((byte)((length & 127) | 128)); length >>= 7; }
                    stream.WriteByte((byte)length);
                    stream.Write(bytes, 0, bytes.Length);
                }
                using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }

        private static HashSet<string> TranslationKeys(XmlDocument doc)
        {
            HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in doc.DocumentElement.ChildNodes)
            {
                PureAssert.IsTrue(node.NodeType == XmlNodeType.Element);
                PureAssert.IsTrue(result.Add(node.Name));
                PureAssert.IsFalse(String.IsNullOrWhiteSpace(node.InnerText));
            }
            return result;
        }

        private static void AssertGrammar(string text)
        {
            MatchCollection tokens = Regex.Matches(text, @"\[[^\[\]]*\]");
            PureAssert.AreEqual(1, tokens.Count);
            PureAssert.AreEqual("[PAWN_nameDef]", tokens[0].Value);
            string remainder = text.Replace("[PAWN_nameDef]", "");
            PureAssert.IsFalse(remainder.Contains("["));
            PureAssert.IsFalse(remainder.Contains("]"));
            PureAssert.IsFalse(remainder.Contains("{"));
            PureAssert.IsFalse(remainder.Contains("}"));
        }

        public static void Register(TestSuiteRunner runner)
        {
            string defs = CultureBackstoryXmlExporter.ExportDefsXml();
            string en = CultureBackstoryXmlExporter.ExportDefInjectedXml(false);
            string ja = CultureBackstoryXmlExporter.ExportDefInjectedXml(true);
            XmlDocument doc = Parse(defs), english = Parse(en), japanese = Parse(ja);

            runner.Add("Backstory XML exact roots and slot counts", delegate {
                PureAssert.AreEqual("Defs", doc.DocumentElement.Name);
                PureAssert.AreEqual(48, doc.DocumentElement.ChildNodes.Count);
                PureAssert.AreEqual(48, doc.SelectNodes("/Defs/BackstoryDef").Count);
                PureAssert.AreEqual(24, doc.SelectNodes("/Defs/BackstoryDef[slot='Childhood']").Count);
                PureAssert.AreEqual(24, doc.SelectNodes("/Defs/BackstoryDef[slot='Adulthood']").Count);
                PureAssert.AreEqual("LanguageData", english.DocumentElement.Name);
                PureAssert.AreEqual("LanguageData", japanese.DocumentElement.Name);
            });
            runner.Add("Backstory unique legal defNames and no DLC dependencies", delegate {
                HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlNode node in doc.DocumentElement.ChildNodes)
                {
                    PureAssert.AreEqual(1, node.SelectNodes("defName").Count);
                    string id = node.SelectSingleNode("defName").InnerText;
                    PureAssert.IsTrue(Regex.IsMatch(id, @"\A[A-Za-z0-9_]+\z"));
                    PureAssert.IsTrue(ids.Add(id));
                    PureAssert.AreEqual(0, node.Attributes.Count);
                }
                PureAssert.AreEqual(48, ids.Count);
                foreach (string xml in new string[] { defs, en, ja })
                    PureAssert.AreEqual(-1, xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase));
            });
            runner.Add("Backstory exact complete unique EN JA keys", delegate {
                HashSet<string> expected = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlNode node in doc.SelectNodes("/Defs/BackstoryDef"))
                    foreach (string field in Fields) expected.Add(node.SelectSingleNode("defName").InnerText + "." + field);
                HashSet<string> e = TranslationKeys(english), j = TranslationKeys(japanese);
                PureAssert.AreEqual(144, expected.Count);
                PureAssert.AreEqual(144, e.Count);
                PureAssert.AreEqual(144, j.Count);
                PureAssert.IsTrue(expected.SetEquals(e));
                PureAssert.IsTrue(expected.SetEquals(j));
            });

            for (int c = 0; c < Cultures.Length; c++)
            for (int r = 0; r < Roles.Length; r++)
            {
                int culture = c, role = r;
                string id = "INH_Backstory_" + Cultures[c] + "_" + Roles[r];
                string path = "/Defs/BackstoryDef[defName='" + id + "']";
                runner.Add("Backstory identity and category " + id, delegate {
                    PureAssert.AreEqual(1, doc.SelectNodes(path).Count);
                    XmlNode node = doc.SelectSingleNode(path);
                    PureAssert.AreEqual(role < 4 ? "Childhood" : "Adulthood", node.SelectSingleNode("slot").InnerText);
                    PureAssert.AreEqual(1, node.SelectNodes("spawnCategories/li").Count);
                    PureAssert.AreEqual("INH_BackstoryCat_" + Cultures[culture], node.SelectSingleNode("spawnCategories/li").InnerText);
                    PureAssert.AreEqual(role == 0 || role == 4 ? 1 : 0, node.SelectNodes("workDisables/li").Count);
                    if (role == 0 || role == 4) PureAssert.AreEqual("Violent", node.SelectSingleNode("workDisables/li").InnerText);
                });
                runner.Add("Backstory skill budget " + id, delegate {
                    XmlNode gains = doc.SelectSingleNode(path + "/skillGains");
                    PureAssert.IsNotNull(gains);
                    PureAssert.AreEqual(3, gains.ChildNodes.Count);
                    PureAssert.AreEqual(role < 4 ? "3" : "5", gains[Skills1[role]].InnerText);
                    PureAssert.AreEqual(role < 4 ? "2" : "3", gains[Skills2[role]].InnerText);
                    PureAssert.AreEqual("-1", gains[Skills3[role]].InnerText);
                    int sum = 0;
                    foreach (XmlNode skill in gains.ChildNodes) sum += Int32.Parse(skill.InnerText, CultureInfo.InvariantCulture);
                    PureAssert.AreEqual(role < 4 ? 4 : 7, sum);
                });
                runner.Add("Backstory translations and canonical culture " + id, delegate {
                    XmlNode node = doc.SelectSingleNode(path);
                    foreach (string field in Fields)
                    {
                        XmlNode a = english.DocumentElement[id + "." + field];
                        XmlNode b = japanese.DocumentElement[id + "." + field];
                        PureAssert.IsNotNull(a); PureAssert.IsNotNull(b);
                        PureAssert.AreEqual(node.SelectSingleNode(field).InnerText, a.InnerText);
                        PureAssert.IsFalse(String.IsNullOrWhiteSpace(b.InnerText));
                    }
                    PureAssert.IsTrue(japanese.DocumentElement[id + ".title"].InnerText.StartsWith(JapaneseCultures[culture] + "の", StringComparison.Ordinal));
                    PureAssert.IsTrue(japanese.DocumentElement[id + ".description"].InnerText.Contains(JapaneseCultures[culture] + "の"));
                });
                runner.Add("Backstory grammar in all descriptions " + id, delegate {
                    AssertGrammar(doc.SelectSingleNode(path + "/description").InnerText);
                    AssertGrammar(english.DocumentElement[id + ".description"].InnerText);
                    AssertGrammar(japanese.DocumentElement[id + ".description"].InnerText);
                });
            }
            runner.Add("Backstory deterministic framed SHA256", delegate {
                string digest = Digest(defs, en, ja);
                PureAssert.IsTrue(Regex.IsMatch(digest, @"\A[0-9a-f]{64}\z"));
                PureAssert.AreEqual(defs, CultureBackstoryXmlExporter.ExportDefsXml());
                PureAssert.AreEqual(en, CultureBackstoryXmlExporter.ExportDefInjectedXml(false));
                PureAssert.AreEqual(ja, CultureBackstoryXmlExporter.ExportDefInjectedXml(true));
                PureAssert.AreEqual(digest, Digest(CultureBackstoryXmlExporter.ExportDefsXml(), CultureBackstoryXmlExporter.ExportDefInjectedXml(false), CultureBackstoryXmlExporter.ExportDefInjectedXml(true)));
                PureAssert.AreNotEqual(digest, Digest(defs + "x", en, ja));
                PureAssert.AreNotEqual(digest, Digest(defs, en + "x", ja));
                PureAssert.AreNotEqual(digest, Digest(defs, en, ja + "x"));
                PureAssert.AreNotEqual(Digest("a", "bc"), Digest("ab", "c"));
            });
        }
    }
}
