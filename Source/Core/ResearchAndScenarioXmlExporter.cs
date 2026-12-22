using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Research export only. Scenario generation requires a runtime mechanism for
    // enforcing the species roster and is deliberately not represented as working XML.
    public static class ResearchAndScenarioXmlExporter
    {
        private sealed class Node
        {
            public string Id, En, Ja;
            public readonly List<string> Prerequisites = new List<string>();
        }

        private sealed class Utf8Writer : StringWriter
        {
            public override Encoding Encoding { get { return new UTF8Encoding(false); } }
        }

        private static SortedDictionary<string, Node> Nodes()
        {
            SortedDictionary<string, Node> nodes = new SortedDictionary<string, Node>(StringComparer.Ordinal);
            foreach (CulturalTechItem item in CultureExchangeEngine.CreateStandardTechItems())
                Add(nodes, item.RequiresBasicResearchId, item.CultureKey + " basics", item.DisplayNameJa + "の基礎");
            foreach (CultureContentItem item in SixCultureContentCatalogue.CreateStandard60())
            {
                Add(nodes, item.RequiredResearchId, item.CultureKey + " cultural craft", item.LabelJa + "などの文化技術");
                string basic = item.CultureKey + "_basics";
                if (!nodes[item.RequiredResearchId].Prerequisites.Contains(basic)) nodes[item.RequiredResearchId].Prerequisites.Add(basic);
            }
            foreach (ExchangeRecipeDefinition recipe in CultureExchangeEngine.CreateStandardExchangeRecipes())
            {
                string id = "INH_ExchangeResearch_" + recipe.Id.Replace('-', '_');
                Add(nodes, id, recipe.NameEn, recipe.NameJa);
                nodes[id].Prerequisites.Add(recipe.CultureA + "_basics");
                nodes[id].Prerequisites.Add(recipe.CultureB + "_basics");
            }
            foreach (Node node in nodes.Values) node.Prerequisites.Sort(StringComparer.Ordinal);
            return nodes;
        }

        private static void Add(SortedDictionary<string, Node> nodes, string id, string en, string ja)
        {
            if (!ValidDefName(id)) throw new InvalidOperationException("Invalid research defName: " + id);
            if (!nodes.ContainsKey(id)) nodes.Add(id, new Node { Id = id, En = en, Ja = ja });
        }

        private static bool ValidDefName(string value)
        {
            if (String.IsNullOrEmpty(value)) return false;
            foreach (char c in value) if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')) return false;
            return true;
        }

        private static XmlWriter Writer(StringWriter output)
        {
            return XmlWriter.Create(output, new XmlWriterSettings { Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.Replace, Encoding = new UTF8Encoding(false) });
        }

        public static string ExportResearchDefsXml()
        {
            SortedDictionary<string, Node> nodes = Nodes();
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter w = Writer(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("Defs");
                    w.WriteStartElement("ResearchTabDef"); w.WriteElementString("defName", "InheritanceResearchTab"); w.WriteElementString("label", "Inheritance"); w.WriteEndElement();
                    int i = 0;
                    foreach (Node node in nodes.Values)
                    {
                        w.WriteStartElement("ResearchProjectDef");
                        w.WriteElementString("defName", node.Id); w.WriteElementString("label", node.En);
                        w.WriteElementString("description", "Study " + node.En + ".");
                        w.WriteElementString("baseCost", "500"); w.WriteElementString("techLevel", "Industrial");
                        w.WriteElementString("tab", "InheritanceResearchTab");
                        w.WriteElementString("researchViewX", (i / 6).ToString(CultureInfo.InvariantCulture));
                        w.WriteElementString("researchViewY", (i % 6).ToString(CultureInfo.InvariantCulture));
                        if (node.Prerequisites.Count != 0)
                        {
                            w.WriteStartElement("prerequisites");
                            foreach (string id in node.Prerequisites) w.WriteElementString("li", id);
                            w.WriteEndElement();
                        }
                        w.WriteEndElement(); i++;
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        public static string ExportResearchKeyedTranslationsXml(bool japanese)
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter w = Writer(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("LanguageData");
                    w.WriteElementString("INH_ResearchTab_Label", japanese ? "継承" : "Inheritance");
                    foreach (Node n in Nodes().Values)
                    {
                        string key = "INH_ResearchText_" + n.Id.Replace('-', '_');
                        w.WriteElementString(key + "_Label", japanese ? n.Ja : n.En);
                        w.WriteElementString(key + "_Description", japanese ? n.Ja + "を研究する。" : "Study " + n.En + ".");
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        public static string VerifyResearchIntegrity()
        {
            SortedDictionary<string, Node> nodes = Nodes();
            Dictionary<string, int> state = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string id in nodes.Keys) Visit(id, nodes, state);
            foreach (CultureContentItem item in SixCultureContentCatalogue.CreateStandard60())
                if (!nodes.ContainsKey(item.RequiredResearchId)) throw new InvalidOperationException("Missing research: " + item.RequiredResearchId);
            string xml = ExportResearchDefsXml();
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> coordinates = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode def in document.DocumentElement.ChildNodes)
            {
                if (def.NodeType != XmlNodeType.Element) continue;
                string name = def.SelectSingleNode("defName").InnerText;
                if (!names.Add(name)) throw new InvalidOperationException("Duplicate defName: " + name);
                if (def.Name == "ResearchProjectDef")
                {
                    string point = def.SelectSingleNode("researchViewX").InnerText + "," + def.SelectSingleNode("researchViewY").InnerText;
                    if (!coordinates.Add(point)) throw new InvalidOperationException("Duplicate coordinate: " + point);
                }
            }
            if (xml.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new InvalidOperationException("Unexpected Anomaly reference.");
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(xml));
                StringBuilder result = new StringBuilder();
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public static string ScenarioDefNameFor(StartRouteDefinition route)
        {
            if (route == null) throw new ArgumentNullException("route");
            string defName = "INH_Scenario_" + route.Id.Replace('-', '_');
            if (!ValidDefName(defName)) throw new InvalidOperationException("Invalid scenario defName: " + defName);
            return defName;
        }

        public static string ExportScenarioDefsXml()
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter w = Writer(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("Defs");
                    foreach (StartRouteDefinition route in InheritanceStartRoutes.CreateStandardEight())
                    {
                        string defName = ScenarioDefNameFor(route);
                        w.WriteStartElement("ScenarioDef"); w.WriteAttributeString("ParentName", "ScenarioBase");
                        w.WriteElementString("defName", defName);
                        w.WriteElementString("label", route.NameEn);
                        w.WriteElementString("description", "Start a colony along the " + route.NameEn + " route within the Inheritance Sphere.");
                        w.WriteStartElement("scenario");
                        w.WriteElementString("name", route.NameEn);
                        w.WriteElementString("summary", route.NameEn + " (" + route.TotalColonists.ToString(CultureInfo.InvariantCulture) + " colonists).");
                        w.WriteElementString("description", "Begin an Inheritance Sphere settlement with " + route.TotalColonists.ToString(CultureInfo.InvariantCulture) + " starting colonists.");
                        w.WriteStartElement("playerFaction");
                        w.WriteElementString("def", "PlayerFaction");
                        w.WriteElementString("factionDef", "PlayerColony");
                        w.WriteEndElement();
                        w.WriteStartElement("parts");
                        w.WriteStartElement("li"); w.WriteAttributeString("Class", "ScenPart_ConfigPage_ConfigureStartingPawns");
                        w.WriteElementString("def", "ConfigPage_ConfigureStartingPawns");
                        w.WriteElementString("pawnCount", route.TotalColonists.ToString(CultureInfo.InvariantCulture));
                        w.WriteElementString("pawnChoiceCount", Math.Max(8, route.TotalColonists + 3).ToString(CultureInfo.InvariantCulture));
                        w.WriteEndElement();
                        w.WriteStartElement("li"); w.WriteAttributeString("Class", "ScenPart_PlayerPawnsArriveMethod");
                        w.WriteElementString("def", "PlayerPawnsArriveMethod");
                        w.WriteElementString("method", "Standing");
                        w.WriteEndElement();
                        w.WriteStartElement("li"); w.WriteAttributeString("Class", "ScenPart_StartingThing_Defined");
                        w.WriteElementString("def", "StartingThing_Defined");
                        w.WriteElementString("thingDef", "MealSurvivalPack");
                        w.WriteElementString("count", (route.TotalColonists * 10).ToString(CultureInfo.InvariantCulture));
                        w.WriteEndElement();
                        w.WriteEndElement();
                        w.WriteEndElement();
                        w.WriteEndElement();
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        public static string ExportScenarioKeyedTranslationsXml(bool japanese)
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter w = Writer(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("LanguageData");
                    foreach (StartRouteDefinition route in InheritanceStartRoutes.CreateStandardEight())
                    {
                        string defName = ScenarioDefNameFor(route);
                        w.WriteElementString(defName + "_Label", japanese ? route.NameJa : route.NameEn);
                        w.WriteElementString(defName + "_Description", japanese ? "継承圏の「" + route.NameJa + "」ルートで開拓を始める。" : "Start a colony along the " + route.NameEn + " route within the Inheritance Sphere.");
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        private static void Visit(string id, SortedDictionary<string, Node> nodes, Dictionary<string, int> state)
        {
            int s;
            if (state.TryGetValue(id, out s)) { if (s == 1) throw new InvalidOperationException("Research cycle: " + id); return; }
            if (!ValidDefName(id) || !nodes.ContainsKey(id)) throw new InvalidOperationException("Invalid or missing prerequisite: " + id);
            state[id] = 1;
            foreach (string dep in nodes[id].Prerequisites) Visit(dep, nodes, state);
            state[id] = 2;
        }
    }
}
