using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public sealed class ExportedGeneDefSummary
    {
        public string DefName { get; private set; }
        public string Label { get; private set; }
        public string DisplayCategory { get; private set; }
        public int BiostatMet { get; private set; }
        public int BiostatCpx { get; private set; }
        public string ExclusionTag { get; private set; }
        public string PrerequisiteDefName { get; private set; }
        public bool CanGenerateInGeneSet { get; private set; }
        public bool PassOnDirectly { get; private set; }

        internal ExportedGeneDefSummary(string name, string label, string category, int met, int cpx,
            string exclusion, string prerequisite, bool generate, bool pass)
        {
            DefName = name; Label = label; DisplayCategory = category; BiostatMet = met; BiostatCpx = cpx;
            ExclusionTag = exclusion; PrerequisiteDefName = prerequisite;
            CanGenerateInGeneSet = generate; PassOnDirectly = pass;
        }
    }

    public static class GeneDefXmlExporter
    {
        private static List<GeneDefinition> Select(IEnumerable<GeneDefinition> definitions, string culture, GeneTier? tier)
        {
            if (definitions == null) throw new ArgumentNullException("definitions");
            List<GeneDefinition> all = new List<GeneDefinition>(definitions);
            GeneLibraryEngine.ValidateCatalog(all);
            List<GeneDefinition> result = new List<GeneDefinition>();
            foreach (GeneDefinition gene in all)
                if ((culture == null || string.Equals(gene.CultureKey, culture, StringComparison.Ordinal)) &&
                    (!tier.HasValue || gene.Tier == tier.Value)) result.Add(gene);
            if (result.Count == 0) throw new InvalidOperationException("The gene filter matched no definitions.");
            result.Sort(delegate(GeneDefinition a, GeneDefinition b) { return StringComparer.Ordinal.Compare(a.DefName, b.DefName); });
            return result;
        }

        private static string Description(GeneDefinition gene, bool japanese)
        {
            string effect = string.IsNullOrWhiteSpace(gene.EffectTag) ? (japanese ? "なし" : "none") : gene.EffectTag;
            string tradeoff = string.IsNullOrWhiteSpace(gene.TradeoffTag) ? (japanese ? "なし" : "none") : gene.TradeoffTag;
            if (japanese) return "文化: " + gene.CultureKey + "。区分: " + gene.Tier + "。効果: " + effect + "。代償: " + tradeoff + "。";
            return "Culture: " + gene.CultureKey + "; tier: " + gene.Tier + "; effect: " + effect + "; tradeoff: " + tradeoff + ".";
        }

        private static XmlWriterSettings WriterSettings()
        {
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.Encoding = new UTF8Encoding(false);
            settings.Indent = true;
            settings.NewLineChars = "\n";
            return settings;
        }

        public static string ExportGeneDefsXml(IEnumerable<GeneDefinition> definitions, string cultureFilter = null, GeneTier? tierFilter = null)
        {
            List<GeneDefinition> genes = Select(definitions, cultureFilter, tierFilter);
            using (MemoryStream stream = new MemoryStream())
            {
                using (XmlWriter writer = XmlWriter.Create(stream, WriterSettings()))
                {
                    writer.WriteStartDocument(); writer.WriteStartElement("Defs");
                    SortedSet<string> categories = new SortedSet<string>(StringComparer.Ordinal);
                    foreach (GeneDefinition gene in genes) categories.Add(gene.Category.ToString());
                    int categoryPriority = 551;
                    foreach (string category in categories)
                    {
                        writer.WriteStartElement("GeneCategoryDef"); writer.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Biotech");
                        writer.WriteElementString("defName", "INH_" + category);
                        writer.WriteElementString("label", category);
                        writer.WriteElementString("displayPriorityInXenotype", categoryPriority.ToString(CultureInfo.InvariantCulture)); writer.WriteEndElement();
                        categoryPriority++;
                    }
                    foreach (GeneDefinition gene in genes)
                    {
                        string metadata = " Culture: " + gene.CultureKey + "; Tier: " + gene.Tier + "; EffectTag: " + gene.EffectTag + "; TradeoffTag: " + gene.TradeoffTag + " ";
                        if (metadata.IndexOf("--", StringComparison.Ordinal) >= 0) throw new InvalidOperationException("Gene metadata cannot contain -- in an XML comment.");
                        writer.WriteComment(metadata);
                        writer.WriteStartElement("GeneDef");
                        writer.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Biotech");
                        writer.WriteElementString("defName", gene.DefName);
                        writer.WriteElementString("label", gene.DisplayNameEn);
                        writer.WriteElementString("description", Description(gene, false));
                        writer.WriteElementString("iconPath", "UI/Icons/Genes/Gene_Bloodfeeder");
                        writer.WriteElementString("displayCategory", "INH_" + gene.Category.ToString());
                        writer.WriteElementString("biostatMet", gene.MetabolicEfficiency.ToString(CultureInfo.InvariantCulture));
                        writer.WriteElementString("biostatCpx", gene.Complexity.ToString(CultureInfo.InvariantCulture));
                        if (gene.ExclusionGroup != null)
                        {
                            writer.WriteStartElement("exclusionTags"); writer.WriteElementString("li", gene.ExclusionGroup); writer.WriteEndElement();
                        }
                        if (gene.PrerequisiteGeneDefName != null) writer.WriteElementString("prerequisite", gene.PrerequisiteGeneDefName);
                        writer.WriteElementString("canGenerateInGeneSet", gene.Extractable ? "true" : "false");
                        writer.WriteElementString("passOnDirectly", gene.Heritable ? "true" : "false");
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement(); writer.WriteEndDocument();
                }
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        public static string ExportKeyedTranslationsXml(IEnumerable<GeneDefinition> definitions, bool japanese, string cultureFilter = null, GeneTier? tierFilter = null)
        {
            List<GeneDefinition> genes = Select(definitions, cultureFilter, tierFilter);
            using (MemoryStream stream = new MemoryStream())
            {
                using (XmlWriter writer = XmlWriter.Create(stream, WriterSettings()))
                {
                    writer.WriteStartDocument(); writer.WriteStartElement("LanguageData");
                    foreach (GeneDefinition gene in genes)
                    {
                        writer.WriteElementString("INH_GeneLabel_" + gene.DefName, japanese ? gene.DisplayNameJa : gene.DisplayNameEn);
                        writer.WriteElementString("INH_GeneDesc_" + gene.DefName, Description(gene, japanese));
                    }
                    writer.WriteEndElement(); writer.WriteEndDocument();
                }
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        private static XmlElement LoadRoot(string xml, string name)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.IgnoreComments = true; settings.IgnoreWhitespace = true;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != name || root.NamespaceURI.Length != 0) throw new InvalidOperationException("Unexpected XML root.");
            CheckAttributes(root);
            return root;
        }

        private static void CheckAttributes(XmlElement element)
        {
            if (element.HasAttributes || element.NamespaceURI.Length != 0 || element.Prefix.Length != 0)
                throw new InvalidOperationException("Attributes and namespaces are not allowed: " + element.Name);
        }

        private static string Scalar(XmlElement element)
        {
            CheckAttributes(element);
            foreach (XmlNode child in element.ChildNodes)
                if (child.NodeType != XmlNodeType.Text && child.NodeType != XmlNodeType.CDATA && child.NodeType != XmlNodeType.Whitespace && child.NodeType != XmlNodeType.SignificantWhitespace)
                    throw new InvalidOperationException("Nested or unexpected content: " + element.Name);
            string value = element.InnerText;
            if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException("Empty value: " + element.Name);
            return value;
        }

        private static XmlElement Element(XmlNode node)
        {
            XmlElement element = node as XmlElement;
            if (element == null) throw new InvalidOperationException("Unexpected XML content.");
            CheckAttributes(element);
            return element;
        }

        private static int Number(string value, int min, int max)
        {
            int result;
            if (!int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out result) || result < min || result > max)
                throw new InvalidOperationException("Invalid biostat: " + value);
            return result;
        }

        private static bool Boolean(string value)
        {
            if (value == "true") return true;
            if (value == "false") return false;
            throw new InvalidOperationException("Invalid boolean: " + value);
        }

        public static ReadOnlyCollection<ExportedGeneDefSummary> ParseAndVerifyGeneDefsXml(string xml)
        {
            XmlElement root = LoadRoot(xml, "Defs");
            List<ExportedGeneDefSummary> result = new List<ExportedGeneDefSummary>();
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> allowed = new HashSet<string>(new string[] { "defName", "label", "description", "iconPath", "displayCategory", "biostatMet", "biostatCpx", "exclusionTags", "prerequisite", "canGenerateInGeneSet", "passOnDirectly" }, StringComparer.Ordinal);
            HashSet<string> categories = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement gene = node as XmlElement;
                if (gene == null || gene.NamespaceURI.Length != 0 || gene.Attributes.Count != 1 || gene.GetAttribute("MayRequire") != "Ludeon.RimWorld.Biotech") throw new InvalidOperationException("Invalid DLC requirement.");
                if (gene.Name == "GeneCategoryDef")
                {
                    Dictionary<string, string> categoryFields = new Dictionary<string, string>(StringComparer.Ordinal);
                    foreach (XmlNode child in gene.ChildNodes) { XmlElement field = Element(child); if (categoryFields.ContainsKey(field.Name)) throw new InvalidOperationException("Duplicate category field."); categoryFields.Add(field.Name, Scalar(field)); }
                    int priority;
                    if (categoryFields.Count != 3 || !categoryFields.ContainsKey("defName") || !categoryFields.ContainsKey("label") || !categoryFields.ContainsKey("displayPriorityInXenotype") || !int.TryParse(categoryFields["displayPriorityInXenotype"], out priority) || !categories.Add(categoryFields["defName"])) throw new InvalidOperationException("Invalid category.");
                    continue;
                }
                if (gene.Name != "GeneDef") throw new InvalidOperationException("Unexpected element: " + gene.Name);
                Dictionary<string, string> fields = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (XmlNode fieldNode in gene.ChildNodes)
                {
                    XmlElement field = Element(fieldNode);
                    if (!allowed.Contains(field.Name) || fields.ContainsKey(field.Name)) throw new InvalidOperationException("Unexpected or duplicate field: " + field.Name);
                    string value;
                    if (field.Name == "exclusionTags")
                    {
                        if (field.ChildNodes.Count != 1) throw new InvalidOperationException("Expected one exclusion tag.");
                        XmlElement li = Element(field.ChildNodes[0]);
                        if (li.Name != "li") throw new InvalidOperationException("Unexpected exclusion tag element.");
                        value = Scalar(li);
                    }
                    else value = Scalar(field);
                    fields.Add(field.Name, value);
                }
                string[] required = { "defName", "label", "description", "iconPath", "displayCategory", "biostatMet", "biostatCpx", "canGenerateInGeneSet", "passOnDirectly" };
                foreach (string field in required) if (!fields.ContainsKey(field)) throw new InvalidOperationException("Missing field: " + field);
                if (!names.Add(fields["defName"])) throw new InvalidOperationException("Duplicate defName: " + fields["defName"]);
                string exclusion, prerequisite;
                fields.TryGetValue("exclusionTags", out exclusion); fields.TryGetValue("prerequisite", out prerequisite);
                result.Add(new ExportedGeneDefSummary(fields["defName"], fields["label"], fields["displayCategory"],
                    Number(fields["biostatMet"], -5, 5), Number(fields["biostatCpx"], 1, 6), exclusion, prerequisite,
                    Boolean(fields["canGenerateInGeneSet"]), Boolean(fields["passOnDirectly"])));
            }
            foreach (ExportedGeneDefSummary gene in result) if (!categories.Contains(gene.DisplayCategory)) throw new InvalidOperationException("Missing gene category: " + gene.DisplayCategory);
            return result.AsReadOnly();
        }

        public static ReadOnlyCollection<string> VerifyKeyedTranslationsXml(string xml)
        {
            XmlElement root = LoadRoot(xml, "LanguageData");
            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement item = Element(node);
                Scalar(item);
                if (!seen.Add(item.Name)) throw new InvalidOperationException("Duplicate translation key: " + item.Name);
                result.Add(item.Name);
            }
            return result.AsReadOnly();
        }

        public static void VerifyTranslationParity(string englishXml, string japaneseXml)
        {
            ReadOnlyCollection<string> english = VerifyKeyedTranslationsXml(englishXml);
            ReadOnlyCollection<string> japanese = VerifyKeyedTranslationsXml(japaneseXml);
            if (english.Count != japanese.Count) throw new InvalidOperationException("Translation key counts differ.");
            for (int i = 0; i < english.Count; i++)
                if (!string.Equals(english[i], japanese[i], StringComparison.Ordinal)) throw new InvalidOperationException("Translation keys or order differ.");
        }
    }
}
