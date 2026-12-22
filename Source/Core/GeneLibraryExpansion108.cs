using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public sealed class XenotypeTemplateDefinition
    {
        public string DefName { get; private set; }
        public string CultureKey { get; private set; }
        public string DisplayNameJa { get; private set; }
        public string DisplayNameEn { get; private set; }
        public string DescriptionJa { get; private set; }
        public string DescriptionEn { get; private set; }
        public bool Inheritable { get; private set; }
        public ReadOnlyCollection<string> GeneDefNames { get; private set; }

        public XenotypeTemplateDefinition(string defName, string cultureKey, string displayNameJa, string displayNameEn,
            string descriptionJa, string descriptionEn, bool inheritable, IEnumerable<string> geneDefNames)
        {
            if (geneDefNames == null) throw new ArgumentNullException("geneDefNames");
            DefName = defName; CultureKey = cultureKey; DisplayNameJa = displayNameJa; DisplayNameEn = displayNameEn;
            DescriptionJa = descriptionJa; DescriptionEn = descriptionEn; Inheritable = inheritable;
            GeneDefNames = new List<string>(geneDefNames).AsReadOnly();
        }
    }

    public static class InheritanceGeneExpansion108
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Prefixes = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[][] Names = {
            new string[] { "StrataFrame", "MineralReserve", "FaultHearing", "MasonryGrip" },
            new string[] { "BarkFrame", "NutrientCycle", "SporeSense", "CultivatorGrip" },
            new string[] { "FurnaceFrame", "ThermalReserve", "EmberVision", "SmithGrip" },
            new string[] { "SnowFrame", "WinterReserve", "DriftHearing", "SentinelGrip" },
            new string[] { "TideFrame", "WaterReserve", "CurrentSense", "SailorGrip" },
            new string[] { "GliderFrame", "OxygenReserve", "HorizonVision", "ClimberGrip" }
        };
        private static readonly string[][] Japanese = {
            new string[] { "地層骨格", "鉱物蓄積", "断層聴覚", "石工の握力" },
            new string[] { "樹皮骨格", "養分循環", "胞子感覚", "栽培者の握力" },
            new string[] { "炉床骨格", "蓄熱代謝", "火種視覚", "鍛冶の握力" },
            new string[] { "雪原骨格", "越冬蓄積", "吹雪聴覚", "歩哨の握力" },
            new string[] { "潮流骨格", "水分蓄積", "水流感覚", "船乗りの握力" },
            new string[] { "滑空骨格", "酸素蓄積", "地平視覚", "登攀者の握力" }
        };
        private static readonly string[][] English = {
            new string[] { "Strata frame", "Mineral reserve", "Fault hearing", "Masonry grip" },
            new string[] { "Bark frame", "Nutrient cycling", "Spore sense", "Cultivator grip" },
            new string[] { "Furnace frame", "Thermal reserve", "Ember vision", "Smith grip" },
            new string[] { "Snow frame", "Winter reserve", "Drift hearing", "Sentinel grip" },
            new string[] { "Tide frame", "Water reserve", "Current sense", "Sailor grip" },
            new string[] { "Glider frame", "Oxygen reserve", "Horizon vision", "Climber grip" }
        };

        private static string GeneName(int culture, int category, string suffix)
        {
            return "INH_Gene_" + Prefixes[culture] + "_" + Names[culture][category] + "_" + suffix;
        }

        public static ReadOnlyCollection<GeneDefinition> CreateExpansion60()
        {
            List<GeneDefinition> genes = new List<GeneDefinition>();
            for (int c = 0; c < Cultures.Length; c++)
            {
                for (int i = 0; i < 4; i++)
                {
                    string effect = Cultures[c] + "_" + Names[c][i].ToLowerInvariant();
                    genes.Add(new GeneDefinition(GeneName(c, i, "Base"), Cultures[c], GeneTier.Base, (GeneCategory)i,
                        Japanese[c][i], English[c][i], 0, 1, null, null, effect, null, true, true));
                    genes.Add(new GeneDefinition(GeneName(c, i, "Improved"), Cultures[c], GeneTier.Improved, (GeneCategory)i,
                        "強化" + Japanese[c][i], "Enhanced " + English[c][i], -1, 2, null,
                        GeneName(c, i, "Base"), effect + "_enhanced", "increased_food_demand", true, true));
                }
                for (int i = 0; i < 2; i++)
                    genes.Add(new GeneDefinition(GeneName(c, i, "Specialized"), Cultures[c], GeneTier.Improved, (GeneCategory)i,
                        "特化" + Japanese[c][i], "Specialized " + English[c][i], -1, 3,
                        "inh_specialized_" + Cultures[c] + "_" + i, GeneName(c, i, "Base"),
                        Cultures[c] + "_" + Names[c][i].ToLowerInvariant() + "_specialized", "increased_food_demand", true, true));
            }
            GeneLibraryEngine.ValidateCatalog(genes);
            return genes.AsReadOnly();
        }

        public static ReadOnlyCollection<GeneDefinition> CreateCombined108()
        {
            List<GeneDefinition> genes = new List<GeneDefinition>(InheritanceGeneCatalog.CreateInitial48());
            genes.AddRange(CreateExpansion60());
            GeneLibraryEngine.ValidateCatalog(genes);
            return genes.AsReadOnly();
        }

        public static GeneLibraryEngine CreateEngine108() { return new GeneLibraryEngine(CreateCombined108()); }

        public static ReadOnlyCollection<XenotypeTemplateDefinition> CreateStandardEightXenotypes()
        {
            List<XenotypeTemplateDefinition> templates = new List<XenotypeTemplateDefinition>();
            for (int c = 0; c < Cultures.Length; c++)
            {
                List<string> genes = new List<string>();
                for (int i = 0; i < 4; i++) genes.Add(GeneName(c, i, "Base"));
                templates.Add(new XenotypeTemplateDefinition("INH_Xeno_" + Prefixes[c], Cultures[c], CanonicalCultureNames.Get(Cultures[c], true) + "の民", CanonicalCultureNames.Get(Cultures[c], false) + " people",
                    CanonicalCultureNames.Get(Cultures[c], true) + "の民の環境と暮らしに根ざした基礎遺伝子型。", "A basic inheritable type adapted to " + Prefixes[c] + " life and environment.", true, genes));
            }
            templates.Add(new XenotypeTemplateDefinition("INH_Xeno_FrontierExplorer", "common", "辺境踏破型", "Frontier explorer",
                "高地と海辺の感覚を組み合わせた探索用の改良型。", "An exploration type combining highland and coastal senses.", false,
                new string[] { GeneName(5, 1, "Base"), GeneName(5, 1, "Improved"), GeneName(4, 2, "Base"), GeneName(4, 2, "Improved") }));
            templates.Add(new XenotypeTemplateDefinition("INH_Xeno_HeavyArtificer", "common", "重設工作型", "Heavy artificer",
                "石工と鍛冶の資質を組み合わせた重作業用の改良型。", "A heavy work type combining masonry and smithing traits.", false,
                new string[] { GeneName(0, 3, "Base"), GeneName(0, 3, "Improved"), GeneName(2, 3, "Base"), GeneName(2, 3, "Improved") }));
            ValidateXenotypes(templates, CreateEngine108());
            return templates.AsReadOnly();
        }

        private static bool ValidName(string name, string prefix)
        {
            if (name == null || !name.StartsWith(prefix, StringComparison.Ordinal) || name.Length == prefix.Length) return false;
            foreach (char c in name)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_')) return false;
            return true;
        }

        public static void ValidateXenotypes(IEnumerable<XenotypeTemplateDefinition> templates, GeneLibraryEngine engine)
        {
            if (templates == null) throw new ArgumentNullException("templates");
            if (engine == null) throw new ArgumentNullException("engine");
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> cultures = new HashSet<string>(Cultures, StringComparer.Ordinal); cultures.Add("common");
            foreach (XenotypeTemplateDefinition template in templates)
            {
                if (template == null || !ValidName(template.DefName, "INH_Xeno_") || !names.Add(template.DefName))
                    throw new ArgumentException("Invalid or duplicate xenotype definition.", "templates");
                if (!cultures.Contains(template.CultureKey) || string.IsNullOrWhiteSpace(template.DisplayNameJa) ||
                    string.IsNullOrWhiteSpace(template.DisplayNameEn) || string.IsNullOrWhiteSpace(template.DescriptionJa) ||
                    string.IsNullOrWhiteSpace(template.DescriptionEn) || template.GeneDefNames == null || template.GeneDefNames.Count < 2)
                    throw new ArgumentException("Invalid xenotype properties: " + template.DefName, "templates");
                HashSet<string> genes = new HashSet<string>(StringComparer.Ordinal);
                List<PawnGeneEntry> entries = new List<PawnGeneEntry>();
                foreach (string name in template.GeneDefNames)
                {
                    if (string.IsNullOrWhiteSpace(name) || !genes.Add(name) || engine.GetDefinition(name) == null)
                        throw new ArgumentException("Unknown or duplicate xenotype gene: " + name, "templates");
                    entries.Add(new PawnGeneEntry(name, template.Inheritable ? GeneLayer.Endo : GeneLayer.Xeno));
                }
                foreach (string name in genes)
                {
                    string prerequisite = engine.GetDefinition(name).PrerequisiteGeneDefName;
                    if (prerequisite != null && !genes.Contains(prerequisite))
                        throw new ArgumentException("Missing gene prerequisite: " + prerequisite, "templates");
                }
                ResolvedGeneState state = engine.Evaluate(entries);
                if (state.SuppressedGenes.Count != 0 || state.ExceedsMetabolicFloor)
                    throw new ArgumentException("Xenotype has suppressed genes or exceeds the metabolic floor: " + template.DefName, "templates");
            }
            if (names.Count == 0) throw new ArgumentException("At least one xenotype is required.", "templates");
        }

        public static string ExportXenotypeDefsXml(IEnumerable<XenotypeTemplateDefinition> templates, GeneLibraryEngine engine)
        {
            if (templates == null) throw new ArgumentNullException("templates");
            List<XenotypeTemplateDefinition> items = new List<XenotypeTemplateDefinition>(templates);
            ValidateXenotypes(items, engine);
            items.Sort(delegate(XenotypeTemplateDefinition a, XenotypeTemplateDefinition b) { return StringComparer.Ordinal.Compare(a.DefName, b.DefName); });
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.Encoding = new UTF8Encoding(false); settings.Indent = true; settings.NewLineChars = "\n";
            using (MemoryStream stream = new MemoryStream())
            {
                using (XmlWriter writer = XmlWriter.Create(stream, settings))
                {
                    writer.WriteStartDocument(); writer.WriteStartElement("Defs");
                    foreach (XenotypeTemplateDefinition item in items)
                    {
                        writer.WriteStartElement("XenotypeDef");
                        writer.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Biotech");
                        writer.WriteElementString("defName", item.DefName); writer.WriteElementString("label", item.DisplayNameEn);
                        writer.WriteElementString("description", item.DescriptionEn);
                        writer.WriteElementString("iconPath", "UI/Icons/Xenotypes/Baseliner");
                        writer.WriteElementString("inheritable", item.Inheritable ? "true" : "false");
                        writer.WriteStartElement("genes");
                        foreach (string gene in item.GeneDefNames) writer.WriteElementString("li", gene);
                        writer.WriteEndElement(); writer.WriteEndElement();
                    }
                    writer.WriteEndElement(); writer.WriteEndDocument();
                }
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }

        private static XmlElement CheckedElement(XmlNode node)
        {
            XmlElement element = node as XmlElement;
            if (element == null || element.HasAttributes || element.NamespaceURI.Length != 0 || element.Prefix.Length != 0)
                throw new InvalidOperationException("Unexpected XML content, attribute, or namespace.");
            return element;
        }

        private static string Scalar(XmlElement element)
        {
            foreach (XmlNode child in element.ChildNodes)
                if (child.NodeType != XmlNodeType.Text && child.NodeType != XmlNodeType.CDATA && child.NodeType != XmlNodeType.Whitespace && child.NodeType != XmlNodeType.SignificantWhitespace)
                    throw new InvalidOperationException("Unexpected nested XML content.");
            if (string.IsNullOrWhiteSpace(element.InnerText)) throw new InvalidOperationException("Empty XML value: " + element.Name);
            return element.InnerText;
        }

        public static ReadOnlyCollection<string> VerifyXenotypeDefsXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.IgnoreWhitespace = true; settings.IgnoreComments = true;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = CheckedElement(document.DocumentElement);
            if (root.Name != "Defs") throw new InvalidOperationException("Expected Defs root.");
            List<string> names = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.NamespaceURI.Length != 0 || item.Attributes.Count != 1 || item.GetAttribute("MayRequire") != "Ludeon.RimWorld.Biotech") throw new InvalidOperationException("Invalid DLC requirement.");
                if (item.Name != "XenotypeDef") throw new InvalidOperationException("Unexpected element: " + item.Name);
                Dictionary<string, string> fields = new Dictionary<string, string>(StringComparer.Ordinal);
                HashSet<string> genes = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlNode fieldNode in item.ChildNodes)
                {
                    XmlElement field = CheckedElement(fieldNode);
                    if (field.Name != "defName" && field.Name != "label" && field.Name != "description" && field.Name != "iconPath" && field.Name != "inheritable" && field.Name != "genes")
                        throw new InvalidOperationException("Unexpected field: " + field.Name);
                    if (fields.ContainsKey(field.Name)) throw new InvalidOperationException("Duplicate field: " + field.Name);
                    if (field.Name == "genes")
                    {
                        foreach (XmlNode geneNode in field.ChildNodes)
                        {
                            XmlElement gene = CheckedElement(geneNode);
                            if (gene.Name != "li" || !genes.Add(Scalar(gene))) throw new InvalidOperationException("Unexpected or duplicate gene.");
                        }
                        if (genes.Count == 0) throw new InvalidOperationException("Empty genes.");
                        fields.Add(field.Name, "present");
                    }
                    else fields.Add(field.Name, Scalar(field));
                }
                string[] required = { "defName", "label", "description", "iconPath", "inheritable", "genes" };
                foreach (string field in required) if (!fields.ContainsKey(field)) throw new InvalidOperationException("Missing field: " + field);
                if (!ValidName(fields["defName"], "INH_Xeno_") || !seen.Add(fields["defName"])) throw new InvalidOperationException("Invalid or duplicate defName.");
                if (fields["inheritable"] != "true" && fields["inheritable"] != "false") throw new InvalidOperationException("Invalid inheritable boolean.");
                names.Add(fields["defName"]);
            }
            if (names.Count == 0) throw new InvalidOperationException("No xenotype definitions.");
            return names.AsReadOnly();
        }
    }
}
