using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.Core;

internal static class CultureNeedAndJoyXmlExporterTests
{
    private static int checks;
    private static void Check(bool value, string message)
    {
        checks++;
        if (!value) throw new Exception(message);
    }
    private static XmlDocument Parse(string xml)
    {
        XmlDocument doc = new XmlDocument();
        doc.XmlResolver = null;
        doc.LoadXml(xml);
        return doc;
    }
    public static int Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        try
        {
            string defsText = CultureNeedAndJoyXmlExporter.ExportDefsXml();
            string[] languages = {
                CultureNeedAndJoyXmlExporter.ExportJoyKindDefInjectedXml(false),
                CultureNeedAndJoyXmlExporter.ExportJoyKindDefInjectedXml(true),
                CultureNeedAndJoyXmlExporter.ExportRoomRoleDefInjectedXml(false),
                CultureNeedAndJoyXmlExporter.ExportRoomRoleDefInjectedXml(true)
            };
            Check(defsText == CultureNeedAndJoyXmlExporter.ExportDefsXml(), "defs determinism");
            Check(languages[0] == CultureNeedAndJoyXmlExporter.ExportJoyKindDefInjectedXml(false), "joy EN determinism");
            Check(languages[1] == CultureNeedAndJoyXmlExporter.ExportJoyKindDefInjectedXml(true), "joy JA determinism");
            Check(languages[2] == CultureNeedAndJoyXmlExporter.ExportRoomRoleDefInjectedXml(false), "room EN determinism");
            Check(languages[3] == CultureNeedAndJoyXmlExporter.ExportRoomRoleDefInjectedXml(true), "room JA determinism");
            XmlDocument defs = Parse(defsText);
            XmlDocument[] translations = new XmlDocument[4];
            for (int i = 0; i < 4; i++)
            {
                translations[i] = Parse(languages[i]);
                Check(translations[i].DocumentElement.Name == "LanguageData", "translation root");
                Check(translations[i].DocumentElement.ChildNodes.Count == 6, "translation count");
            }
            Check(defs.DocumentElement.Name == "Defs" && defs.DocumentElement.ChildNodes.Count == 12, "defs count");
            string[] ids = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
            string[] ja = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int kind = 0; kind < 2; kind++)
            {
                string type = kind == 0 ? "JoyKindDef" : "RoomRoleDef";
                XmlNodeList nodes = defs.SelectNodes("/Defs/" + type);
                Check(nodes.Count == 6, "six " + type);
                for (int i = 0; i < ids.Length; i++)
                {
                    XmlNode node = nodes[i];
                    string id = node["defName"].InnerText;
                    Check(id == "INH_" + (kind == 0 ? "Joy_" : "Room_") + ids[i], "expected ID");
                    Check(Regex.IsMatch(id, "^[A-Za-z0-9_]+$") && seen.Add(id), "valid unique ID");
                    Check(node.Attributes.Count == 0 && node.ChildNodes.Count == 3, "core-only fields");
                    Check(kind == 0 ? node["needsThing"].InnerText == "false" : node["workerClass"].InnerText == "RoomRoleWorker_None", "vanilla configuration");
                    XmlNode en = translations[kind * 2].DocumentElement[id + ".label"];
                    XmlNode jp = translations[kind * 2 + 1].DocumentElement[id + ".label"];
                    Check(en != null && jp != null, "translation key parity");
                    Check(en.InnerText == node["label"].InnerText, "English label parity");
                    Check(jp.InnerText.Contains(ja[i]), "Japanese canonical culture");
                    Check(en.InnerText != jp.InnerText, "translated label");
                }
            }
            Check(!defsText.Contains("Anomaly"), "excluded DLC");
            foreach (string language in languages) Check(!language.Contains("Anomaly"), "excluded DLC translation");
            watch.Stop();
            Console.WriteLine("PASS: {0} checks in {1} ms", checks, watch.ElapsedMilliseconds);
            return 0;
        }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
}
