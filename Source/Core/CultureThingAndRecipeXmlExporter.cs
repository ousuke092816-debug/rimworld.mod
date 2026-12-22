using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Shared catalogue checks and translations for the culture XML export.
    // ThingDef and RecipeDef emission is not implemented yet.
    public static class CultureThingAndRecipeXmlExporter
    {
        private sealed class Utf8Writer : StringWriter
        {
            public override Encoding Encoding { get { return new UTF8Encoding(false); } }
        }

        private static List<CultureContentItem> StandardItems()
        {
            List<CultureContentItem> items = new List<CultureContentItem>(SixCultureContentCatalogue.CreateStandard60());
            items.Sort(delegate(CultureContentItem a, CultureContentItem b)
            {
                return StringComparer.Ordinal.Compare(a.DefName, b.DefName);
            });
            return items;
        }

        private static string WorkbenchDefFor(CultureContentItem item)
        {
            if (item.Kind == CultureContentKind.Apparel) return "ElectricTailoringBench";
            if (item.Kind == CultureContentKind.Weapon) return item.DefName.IndexOf("Blowgun", StringComparison.Ordinal) >= 0 || item.DefName.IndexOf("Bow", StringComparison.Ordinal) >= 0 ? "CraftingSpot" : "TableMachining";
            return "FueledSmithy";
        }

        public static string ExportRecipeDefsXml()
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                XmlWriterSettings settings = new XmlWriterSettings();
                settings.Encoding = new UTF8Encoding(false);
                settings.Indent = true;
                settings.NewLineChars = "\n";
                settings.NewLineHandling = NewLineHandling.Entitize;
                using (XmlWriter writer = XmlWriter.Create(output, settings))
                {
                    writer.WriteStartDocument();
                    writer.WriteStartElement("Defs");
                    foreach (CultureContentItem item in StandardItems())
                    {
                        if (item.Kind == CultureContentKind.Architecture) continue;
                        writer.WriteStartElement("RecipeDef");
                        writer.WriteElementString("defName", "INH_Recipe_" + item.DefName);
                        writer.WriteElementString("label", "craft " + item.LabelEn);
                        writer.WriteElementString("description", "Craft " + item.LabelEn + ".");
                        writer.WriteElementString("jobString", "Crafting " + item.LabelEn + ".");
                        writer.WriteElementString("workAmount", item.WorkToMake.ToString(CultureInfo.InvariantCulture));
                        writer.WriteElementString("workSpeedStat", "GeneralLaborSpeed");
                        writer.WriteElementString("workSkill", "Crafting");
                        writer.WriteElementString("researchPrerequisite", item.RequiredResearchId);
                        writer.WriteStartElement("ingredients");
                        foreach (MaterialCostEntry cost in item.Costs)
                        {
                            writer.WriteStartElement("li");
                            writer.WriteStartElement("filter");
                            writer.WriteStartElement("thingDefs");
                            writer.WriteElementString("li", cost.MaterialDefName);
                            writer.WriteEndElement();
                            writer.WriteEndElement();
                            writer.WriteElementString("count", cost.Count.ToString(CultureInfo.InvariantCulture));
                            writer.WriteEndElement();
                        }
                        writer.WriteEndElement();
                        writer.WriteStartElement("products");
                        writer.WriteElementString(item.DefName, "1");
                        writer.WriteEndElement();
                        writer.WriteStartElement("recipeUsers");
                        writer.WriteElementString("li", WorkbenchDefFor(item));
                        writer.WriteEndElement();
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                    writer.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        public static string ExportKeyedTranslationsXml(bool japanese)
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                XmlWriterSettings settings = new XmlWriterSettings();
                settings.Encoding = new UTF8Encoding(false);
                settings.Indent = true;
                settings.NewLineChars = "\n";
                settings.NewLineHandling = NewLineHandling.Entitize;
                using (XmlWriter writer = XmlWriter.Create(output, settings))
                {
                    writer.WriteStartDocument();
                    writer.WriteStartElement("LanguageData");
                    foreach (CultureContentItem item in StandardItems())
                    {
                        writer.WriteElementString(item.TranslationKeyPrefix + "_Label", japanese ? item.LabelJa : item.LabelEn);
                        writer.WriteElementString(item.TranslationKeyPrefix + "_Description", japanese ? item.DescriptionJa : item.DescriptionEn);
                    }
                    writer.WriteEndElement();
                    writer.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        private static XmlDocument Parse(string xml, string root)
        {
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            if (document.DocumentElement == null || document.DocumentElement.Name != root || document.DocumentElement.NamespaceURI.Length != 0)
                throw new XmlException("Unexpected XML root.");
            return document;
        }

        private static HashSet<string> TranslationKeys(string xml)
        {
            XmlDocument document = Parse(xml, "LanguageData");
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in document.DocumentElement.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null) continue;
                if (element.NamespaceURI.Length != 0 || element.ChildNodes.Count != 1 || element.FirstChild.NodeType != XmlNodeType.Text || String.IsNullOrWhiteSpace(element.InnerText) || !keys.Add(element.Name))
                    throw new XmlException("Invalid translation entry: " + element.Name);
            }
            return keys;
        }

        // The caller supplies the actual available material Def names; this avoids
        // treating syntactically valid but nonexistent Def references as resolved.
        public static string VerifyCatalogueAndTranslations(IEnumerable<string> availableMaterialDefNames)
        {
            if (availableMaterialDefNames == null) throw new ArgumentNullException("availableMaterialDefNames");
            HashSet<string> materials = new HashSet<string>(availableMaterialDefNames, StringComparer.Ordinal);
            XmlDocument research = Parse(ResearchAndScenarioXmlExporter.ExportResearchDefsXml(), "Defs");
            HashSet<string> researchIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in research.DocumentElement.SelectNodes("ResearchProjectDef/defName"))
                if (!researchIds.Add(node.InnerText)) throw new InvalidOperationException("Duplicate research: " + node.InnerText);
            List<CultureContentItem> items = StandardItems();
            if (items.Count != 60) throw new InvalidOperationException("Expected 60 catalogue items.");
            Dictionary<string, int> cultures = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (CultureContentItem item in items)
            {
                int count;
                cultures.TryGetValue(item.CultureKey, out count);
                cultures[item.CultureKey] = count + 1;
                if (!researchIds.Contains(item.RequiredResearchId)) throw new InvalidOperationException("Missing research: " + item.RequiredResearchId);
                if (item.DefName.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0 || item.RequiredResearchId.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                    throw new InvalidOperationException("Excluded DLC reference.");
                foreach (MaterialCostEntry cost in item.Costs)
                    if (cost.MaterialDefName.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0 || !materials.Contains(cost.MaterialDefName))
                        throw new InvalidOperationException("Missing or excluded material: " + cost.MaterialDefName);
            }
            if (cultures.Count != 6) throw new InvalidOperationException("Expected six cultures.");
            foreach (int count in cultures.Values) if (count != 10) throw new InvalidOperationException("Expected ten items per culture.");
            string english = ExportKeyedTranslationsXml(false);
            string japanese = ExportKeyedTranslationsXml(true);
            HashSet<string> en = TranslationKeys(english);
            HashSet<string> ja = TranslationKeys(japanese);
            if (en.Count != 120 || !en.SetEquals(ja)) throw new InvalidOperationException("Translation key mismatch.");
            byte[] bytes = Encoding.UTF8.GetBytes(english + "\0" + japanese);
            using (SHA256 hash = SHA256.Create())
            {
                StringBuilder result = new StringBuilder();
                foreach (byte value in hash.ComputeHash(bytes)) result.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
    }
}
