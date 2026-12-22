using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class CultureNeedAndJoyXmlExporterTests
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] JapaneseCultures = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[,] English = {
            { "archive meditation", "botanical tending", "forge fellowship", "beast-tale gathering", "tide-salt soaking", "horizon signalling" },
            { "starmound archive hall", "irontree garden hall", "forge fellowship hall", "whitecrown story hall", "tidering bath hall", "skymark signal hall" }
        };
        private static readonly string[,] Japanese = {
            { "星墓の記録瞑想", "鉄樹の植物の手入れ", "炉の親睦", "白冠の獣語りの集い", "潮環の潮塩浴", "空標の地平信号" },
            { "星墓の記録広間", "鉄樹の庭園広間", "炉の親睦広間", "白冠の物語広間", "潮環の浴場広間", "空標の信号広間" }
        };
        private static readonly string[] Hashes = {
            "19b259898358f89f7b04400eb50175d6f626ffc283e7819fdfc34f40868bfa84",
            "be2d877b1da8d29017559fc5b20087901e72fc91357510f087a1dabf48afd560",
            "2536f909dbaddde14af6a9bc924165e1ec3da5bce28dd3853717076253ea7632",
            "f8be9fa0ae0ee780c39c2a6d2b9b21a2f1f0acb9169e1e0e493f48b353f6b769",
            "8a229af21efb26a3ca502cf8c7ac0f4a232f942337f0b0a5d3ad95e227e20418"
        };

        private static string Export(int index)
        {
            switch (index)
            {
                case 0: return CultureNeedAndJoyXmlExporter.ExportDefsXml();
                case 1: return CultureNeedAndJoyXmlExporter.ExportJoyKindDefInjectedXml(false);
                case 2: return CultureNeedAndJoyXmlExporter.ExportJoyKindDefInjectedXml(true);
                case 3: return CultureNeedAndJoyXmlExporter.ExportRoomRoleDefInjectedXml(false);
                default: return CultureNeedAndJoyXmlExporter.ExportRoomRoleDefInjectedXml(true);
            }
        }

        private static XmlDocument Parse(string xml)
        {
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            doc.LoadXml(xml);
            return doc;
        }

        private static string Digest(string value)
        {
            using (SHA256 hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
        }

        private static string Id(int kind, int culture)
        {
            return "INH_" + (kind == 0 ? "Joy_" : "Room_") + Cultures[culture];
        }

        public static void Register(TestSuiteRunner runner)
        {
            string[] xml = new string[5];
            XmlDocument[] docs = new XmlDocument[5];
            for (int i = 0; i < xml.Length; i++) { xml[i] = Export(i); docs[i] = Parse(xml[i]); }

            for (int kindValue = 0; kindValue < 2; kindValue++)
            {
                for (int cultureValue = 0; cultureValue < Cultures.Length; cultureValue++)
                {
                    int kind = kindValue, culture = cultureValue;
                    string id = Id(kind, culture);
                    string type = kind == 0 ? "JoyKindDef" : "RoomRoleDef";
                    XmlNode def = docs[0].SelectSingleNode("/Defs/" + type + "[defName='" + id + "']");
                    XmlNode en = docs[1 + kind * 2].DocumentElement[id + ".label"];
                    XmlNode ja = docs[2 + kind * 2].DocumentElement[id + ".label"];
                    string prefix = "115B " + type + " " + Cultures[culture] + " ";
                    runner.Add(prefix + "exists once", delegate { PureAssert.AreEqual(1, docs[0].SelectNodes("/Defs/" + type + "[defName='" + id + "']").Count); });
                    runner.Add(prefix + "valid defName", delegate { PureAssert.IsTrue(Regex.IsMatch(def["defName"].InnerText, @"\A[A-Za-z0-9_]+\z")); });
                    runner.Add(prefix + "English definition label", delegate { PureAssert.AreEqual(English[kind, culture], def["label"].InnerText); });
                    runner.Add(prefix + "English translation key", delegate { PureAssert.IsNotNull(en); });
                    runner.Add(prefix + "Japanese translation key", delegate { PureAssert.IsNotNull(ja); });
                    runner.Add(prefix + "English translation matches definition", delegate { PureAssert.AreEqual(def["label"].InnerText, en.InnerText); });
                    runner.Add(prefix + "Japanese translation text", delegate { PureAssert.AreEqual(Japanese[kind, culture], ja.InnerText); });
                    runner.Add(prefix + "canonical Japanese culture", delegate { PureAssert.IsTrue(ja.InnerText.Contains(JapaneseCultures[culture])); });
                    runner.Add(prefix + "translations distinct", delegate { PureAssert.AreNotEqual(en.InnerText, ja.InnerText); });
                    runner.Add(prefix + "core only", delegate { PureAssert.AreEqual(0, def.Attributes.Count); });
                    runner.Add(prefix + "expected fields", delegate {
                        PureAssert.AreEqual(3, def.ChildNodes.Count);
                        PureAssert.IsNotNull(def["defName"]); PureAssert.IsNotNull(def["label"]);
                        PureAssert.IsNotNull(def[kind == 0 ? "needsThing" : "workerClass"]);
                    });
                    runner.Add(prefix + "vanilla configuration", delegate {
                        if (kind == 0) PureAssert.AreEqual("false", def["needsThing"].InnerText);
                        else PureAssert.AreEqual("RoomRoleWorker_None", def["workerClass"].InnerText);
                    });
                }
            }

            runner.Add("115B exact Def inventory and unique identifiers", delegate {
                PureAssert.AreEqual("Defs", docs[0].DocumentElement.Name);
                PureAssert.AreEqual(12, docs[0].DocumentElement.ChildNodes.Count);
                PureAssert.AreEqual(6, docs[0].SelectNodes("/Defs/JoyKindDef").Count);
                PureAssert.AreEqual(6, docs[0].SelectNodes("/Defs/RoomRoleDef").Count);
                HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlNode node in docs[0].DocumentElement.ChildNodes) PureAssert.IsTrue(ids.Add(node["defName"].InnerText));
            });
            for (int indexValue = 0; indexValue < 5; indexValue++)
            {
                int index = indexValue;
                runner.Add("115B document " + index + " deterministic SHA256 fixture", delegate { PureAssert.AreEqual(Hashes[index], Digest(xml[index])); });
                runner.Add("115B document " + index + " repeated export", delegate { PureAssert.AreEqual(xml[index], Export(index)); });
                runner.Add("115B document " + index + " UTF8 and excluded DLC", delegate {
                    PureAssert.IsTrue(xml[index].StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", StringComparison.Ordinal));
                    PureAssert.IsFalse(xml[index].Contains("Anomaly"));
                    PureAssert.IsFalse(xml[index].Contains("\r"));
                });
                if (index > 0)
                {
                    runner.Add("115B translation document " + index + " exact key set", delegate {
                        PureAssert.AreEqual("LanguageData", docs[index].DocumentElement.Name);
                        PureAssert.AreEqual(6, docs[index].DocumentElement.ChildNodes.Count);
                        HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
                        foreach (XmlNode node in docs[index].DocumentElement.ChildNodes) {
                            PureAssert.IsTrue(keys.Add(node.Name));
                            PureAssert.IsFalse(String.IsNullOrWhiteSpace(node.InnerText));
                        }
                        int kind = index <= 2 ? 0 : 1;
                        for (int i = 0; i < Cultures.Length; i++) PureAssert.IsTrue(keys.Contains(Id(kind, i) + ".label"));
                    });
                }
            }
            runner.Add("115B exported documents independent of current culture", delegate {
                CultureInfo before = Thread.CurrentThread.CurrentCulture;
                try {
                    foreach (string name in new string[] { "en-US", "ja-JP", "tr-TR", "fr-FR" }) {
                        Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo(name);
                        for (int i = 0; i < xml.Length; i++) PureAssert.AreEqual(xml[i], Export(i));
                    }
                } finally { Thread.CurrentThread.CurrentCulture = before; }
            });
            runner.Add("115B definitions do not claim recreation rates or joy curves", delegate {
                foreach (XmlNode node in docs[0].SelectNodes("/Defs/JoyKindDef")) {
                    PureAssert.IsNull(node["joyGainRate"]);
                    PureAssert.IsNull(node["joyCurve"]);
                }
                PureAssert.AreEqual(0, docs[0].SelectNodes("/Defs/JoyGiverDef").Count);
            });
        }
    }
}
