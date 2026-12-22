using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class CultureHediffAndBionicXmlExporterTests
    {
        private static readonly string[] Ids = {
            "Starmound_MineralPlating", "Starmound_StoneFrame", "Starmound_ExcavatorGrip",
            "Irontree_SapImmunity", "Irontree_BarkSkin", "Irontree_RootedBalance",
            "Forge_ThermalCallus", "Forge_HammerHands", "Forge_ImpactPadding",
            "Whitecrown_WinterPelt", "Whitecrown_SnowStride", "Whitecrown_ColdSight",
            "Tidering_GillMembrane", "Tidering_SaltResilience", "Tidering_CurrentBalance",
            "Skymark_AltitudeOptics", "Skymark_ThinAirLungs", "Skymark_WindStride"
        };
        private static readonly string[] JapaneseCultures = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] Effects = {
            "ArmorRating_Sharp", "ArmorRating_Blunt", "Manipulation", "ImmunityGainSpeed", "ArmorRating_Sharp", "Moving",
            "ComfyTemperatureMax", "Manipulation", "ArmorRating_Blunt", "ComfyTemperatureMin", "Moving", "Sight",
            "Breathing", "ImmunityGainSpeed", "Moving", "Sight", "Breathing", "Moving"
        };
        private static readonly string[] Amounts = {
            "0.08", "0.08", "0.04", "0.08", "0.06", "0.03", "3", "0.04", "0.06",
            "-4", "0.04", "0.04", "0.05", "0.05", "0.03", "0.05", "0.04", "0.04"
        };
        private static readonly bool[] Capacities = {
            false, false, true, false, false, true, false, true, false,
            false, true, true, true, false, true, true, true, true
        };

        private static XmlDocument Parse(string xml)
        {
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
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
                using (SHA256 hash = SHA256.Create())
                    return BitConverter.ToString(hash.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }

        private static HashSet<string> Keys(XmlDocument doc)
        {
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in doc.DocumentElement.ChildNodes)
            {
                PureAssert.AreEqual(XmlNodeType.Element, node.NodeType);
                PureAssert.IsTrue(keys.Add(node.Name));
                PureAssert.IsFalse(String.IsNullOrWhiteSpace(node.InnerText));
                PureAssert.AreEqual(0, node.Attributes.Count);
            }
            return keys;
        }

        public static void Register(TestSuiteRunner runner)
        {
            string defsText = CultureHediffAndBionicXmlExporter.ExportDefsXml();
            string englishText = CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(false);
            string japaneseText = CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(true);
            XmlDocument defs = Parse(defsText), english = Parse(englishText), japanese = Parse(japaneseText);

            runner.Add("Hediff document roots and counts", delegate {
                PureAssert.AreEqual("Defs", defs.DocumentElement.Name);
                PureAssert.AreEqual(18, defs.DocumentElement.ChildNodes.Count);
                PureAssert.AreEqual(18, defs.SelectNodes("/Defs/HediffDef").Count);
                PureAssert.AreEqual("LanguageData", english.DocumentElement.Name);
                PureAssert.AreEqual("LanguageData", japanese.DocumentElement.Name);
                PureAssert.AreEqual(36, english.DocumentElement.ChildNodes.Count);
                PureAssert.AreEqual(36, japanese.DocumentElement.ChildNodes.Count);
            });
            runner.Add("Hediff exact unique valid names", delegate {
                HashSet<string> expected = new HashSet<string>(StringComparer.Ordinal);
                foreach (string id in Ids) expected.Add("INH_Hediff_" + id);
                HashSet<string> actual = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlNode node in defs.SelectNodes("/Defs/HediffDef"))
                {
                    PureAssert.AreEqual(1, node.SelectNodes("defName").Count);
                    string id = node["defName"].InnerText;
                    PureAssert.IsTrue(Regex.IsMatch(id, "\\A[A-Za-z0-9_]+\\z"));
                    PureAssert.IsTrue(actual.Add(id));
                }
                PureAssert.IsTrue(expected.SetEquals(actual));
            });
            runner.Add("Hediff complete bilingual key parity", delegate {
                HashSet<string> expected = new HashSet<string>(StringComparer.Ordinal);
                foreach (string id in Ids)
                {
                    expected.Add("INH_Hediff_" + id + ".label");
                    expected.Add("INH_Hediff_" + id + ".description");
                }
                HashSet<string> enKeys = Keys(english), jaKeys = Keys(japanese);
                PureAssert.AreEqual(36, expected.Count);
                PureAssert.IsTrue(expected.SetEquals(enKeys));
                PureAssert.IsTrue(expected.SetEquals(jaKeys));
            });

            for (int i = 0; i < Ids.Length; i++)
            {
                int index = i;
                string id = "INH_Hediff_" + Ids[i];
                string path = "/Defs/HediffDef[defName='" + id + "']";
                runner.Add("Hediff structure " + id, delegate {
                    PureAssert.AreEqual(1, defs.SelectNodes(path).Count);
                    XmlNode node = defs.SelectSingleNode(path);
                    PureAssert.AreEqual(0, node.Attributes.Count);
                    PureAssert.AreEqual(8, node.ChildNodes.Count);
                    foreach (string field in new string[] { "defName", "label", "description", "hediffClass", "isBad", "initialSeverity", "maxSeverity", "stages" })
                        PureAssert.AreEqual(1, node.SelectNodes(field).Count);
                    PureAssert.AreEqual(1, node.SelectNodes("stages/li").Count);
                    PureAssert.AreEqual(1, node.SelectSingleNode("stages/li").ChildNodes.Count);
                });
                runner.Add("Hediff activation " + id, delegate {
                    XmlNode node = defs.SelectSingleNode(path);
                    PureAssert.AreEqual("HediffWithComps", node["hediffClass"].InnerText);
                    PureAssert.AreEqual("false", node["isBad"].InnerText);
                    PureAssert.AreEqual("1", node["initialSeverity"].InnerText);
                    PureAssert.AreEqual("1", node["maxSeverity"].InnerText);
                });
                runner.Add("Hediff effect structure " + id, delegate {
                    XmlNode stage = defs.SelectSingleNode(path + "/stages/li");
                    if (Capacities[index])
                    {
                        PureAssert.AreEqual(1, stage.SelectNodes("capMods/li").Count);
                        XmlNode effect = stage.SelectSingleNode("capMods/li");
                        PureAssert.AreEqual(2, effect.ChildNodes.Count);
                        PureAssert.AreEqual(1, effect.SelectNodes("capacity").Count);
                        PureAssert.AreEqual(1, effect.SelectNodes("offset").Count);
                        PureAssert.AreEqual(Effects[index], effect["capacity"].InnerText);
                    }
                    else
                    {
                        PureAssert.AreEqual(1, stage.SelectNodes("statOffsets").Count);
                        XmlNode offsets = stage.SelectSingleNode("statOffsets");
                        PureAssert.AreEqual(1, offsets.ChildNodes.Count);
                        PureAssert.AreEqual(Effects[index], offsets.FirstChild.Name);
                    }
                });
                runner.Add("Hediff effect balance " + id, delegate {
                    XmlNode stage = defs.SelectSingleNode(path + "/stages/li");
                    string amount = Capacities[index] ? stage.SelectSingleNode("capMods/li/offset").InnerText : stage.SelectSingleNode("statOffsets").FirstChild.InnerText;
                    PureAssert.AreEqual(Amounts[index], amount);
                    double value = Double.Parse(amount, CultureInfo.InvariantCulture);
                    if (Capacities[index]) PureAssert.IsTrue(value > 0 && value <= 0.05);
                    else if (Effects[index] == "ComfyTemperatureMin") PureAssert.IsTrue(value >= -4 && value < 0);
                    else if (Effects[index] == "ComfyTemperatureMax") PureAssert.IsTrue(value > 0 && value <= 4);
                    else PureAssert.IsTrue(value > 0 && value <= 0.08);
                });
                foreach (string fieldName in new string[] { "label", "description" })
                {
                    string field = fieldName;
                    string key = id + "." + field;
                    runner.Add("Hediff translation " + key, delegate {
                        XmlNode en = english.DocumentElement[key], ja = japanese.DocumentElement[key];
                        PureAssert.IsNotNull(en);
                        PureAssert.IsNotNull(ja);
                        PureAssert.IsFalse(String.IsNullOrWhiteSpace(en.InnerText));
                        PureAssert.IsFalse(String.IsNullOrWhiteSpace(ja.InnerText));
                        PureAssert.AreEqual(defs.SelectSingleNode(path + "/" + field).InnerText, en.InnerText);
                        PureAssert.AreNotEqual(en.InnerText, ja.InnerText);
                        if (field == "label") PureAssert.IsTrue(ja.InnerText.Contains(JapaneseCultures[index / 3]));
                    });
                }
            }
            runner.Add("Hediff core only and no Anomaly references", delegate {
                foreach (string xml in new string[] { defsText, englishText, japaneseText })
                {
                    PureAssert.AreEqual(-1, xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase));
                    PureAssert.AreEqual(-1, xml.IndexOf("Ludeon.RimWorld.", StringComparison.OrdinalIgnoreCase));
                }
                PureAssert.AreEqual(0, defs.SelectNodes("//*[@MayRequire or @ParentName]").Count);
            });
            runner.Add("Hediff canonical Japanese and gill limitations", delegate {
                PureAssert.IsFalse(japaneseText.Contains("星塚"));
                PureAssert.IsTrue(english.DocumentElement["INH_Hediff_Tidering_GillMembrane.description"].InnerText.Contains("does not enable underwater breathing"));
                PureAssert.IsTrue(japanese.DocumentElement["INH_Hediff_Tidering_GillMembrane.description"].InnerText.Contains("水中呼吸はできない"));
            });
            runner.Add("Hediff deterministic SHA256 and sensitivity", delegate {
                string digest = Digest(defsText, englishText, japaneseText);
                PureAssert.IsTrue(Regex.IsMatch(digest, "\\A[0-9a-f]{64}\\z"));
                PureAssert.AreEqual(defsText, CultureHediffAndBionicXmlExporter.ExportDefsXml());
                PureAssert.AreEqual(englishText, CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(false));
                PureAssert.AreEqual(japaneseText, CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(true));
                PureAssert.AreEqual(digest, Digest(CultureHediffAndBionicXmlExporter.ExportDefsXml(), CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(false), CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(true)));
                PureAssert.AreNotEqual(digest, Digest(defsText, englishText, japaneseText + " "));
                PureAssert.AreNotEqual(digest, Digest(defsText, japaneseText, englishText));
            });
            runner.Add("Hediff output independent of current culture", delegate {
                CultureInfo previous = Thread.CurrentThread.CurrentCulture;
                try
                {
                    Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
                    PureAssert.AreEqual(defsText, CultureHediffAndBionicXmlExporter.ExportDefsXml());
                    PureAssert.AreEqual(englishText, CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(false));
                    PureAssert.AreEqual(japaneseText, CultureHediffAndBionicXmlExporter.ExportDefInjectedXml(true));
                }
                finally { Thread.CurrentThread.CurrentCulture = previous; }
            });
        }
    }
}
