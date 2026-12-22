using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Xml;
using Inheritance.Core;

public static class RichLoreSemanticTests
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static Dictionary<string, string> Read(string text)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument document = new XmlDocument();
        document.XmlResolver = null;
        using (XmlReader reader = XmlReader.Create(new StringReader(text), settings)) document.Load(reader);
        Check(document.DocumentElement.Name == "LanguageData", "root");
        Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (XmlNode node in document.DocumentElement.ChildNodes)
        {
            XmlElement element = node as XmlElement;
            Check(element != null && !element.HasAttributes && element.NamespaceURI.Length == 0, "keyed element");
            result.Add(element.Name, element.InnerText);
        }
        return result;
    }

    public static int Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        RichLoreLocalizationBundle bundle = RichLoreLocalizationModel.CreateStandard();
        Dictionary<string, string> en = Read(bundle.EnglishXml);
        Dictionary<string, string> ja = Read(bundle.JapaneseXml);
        Check(bundle.EntryCount == 752 && en.Count == 752 && ja.Count == 752, "entry count");
        Check(LocalizationGlossaryAndParityAuditor.Audit(bundle.EnglishXml, bundle.JapaneseXml).Issues.Count == 0, "audit");
        foreach (CultureContentItem item in SixCultureContentCatalogue.CreateStandard60())
        {
            string key = item.TranslationKeyPrefix + "_Description";
            Check(en.ContainsKey(key) && ja.ContainsKey(key), item.DefName);
            Check(ja[key].Contains(item.LabelJa), "Japanese item label");
            Check(ja[key].IndexOf("ための品だ", StringComparison.Ordinal) < 0, "unnatural phrase");
        }
        HashSet<string> concepts = new HashSet<string>(StringComparer.Ordinal);
        Dictionary<string, string> conceptDescriptions = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (GeneDefinition gene in InheritanceGeneExpansion300.CreateCombined300())
        {
            string key = "INH_GeneDesc_" + gene.DefName;
            Check(en.ContainsKey(key) && ja.ContainsKey(key), gene.DefName);
            Check(en[key].Contains(gene.DisplayNameEn) && ja[key].Contains(gene.DisplayNameJa), "gene labels");
            if (gene.MetabolicEfficiency < 0) Check(en[key].Contains("food") && ja[key].Contains("食料"), "metabolic cost");
            string[] parts = gene.DefName.Split('_');
            string concept = parts[3] == "H7" ? parts[4] : parts[3];
            if (concepts.Add(concept)) conceptDescriptions.Add(concept, en[key]);
        }
        Check(concepts.Count == 92, "distinct gene concepts");
        Check(conceptDescriptions["PatternRecognition"].Contains("recognizing patterns"), "pattern aptitude");
        Check(conceptDescriptions["ThreatAwareness"].Contains("awareness of danger"), "threat aptitude");
        Check(conceptDescriptions["MasonryGrip"].Contains("masonry"), "masonry aptitude");
        Check(conceptDescriptions["SporeSense"].Contains("spores"), "spore aptitude");
        Check(conceptDescriptions["CurrentSense"].Contains("water currents"), "current aptitude");
        foreach (XenotypeTemplateDefinition xeno in InheritanceGeneExpansion300.CreateStandardSixteenXenotypes())
        {
            string key = "INH_XenoDesc_" + xeno.DefName;
            Check(en[key].Contains(xeno.DescriptionEn) && ja[key].Contains(xeno.DescriptionJa), xeno.DefName);
        }
        Check(en["INH_XenoLabel_INH_Xeno_CataclysmVanguard"].Contains("Reduction Swarm"), "canonical swarm");
        Check(ja["INH_XenoLabel_INH_Xeno_CataclysmVanguard"].Contains("還元群"), "canonical swarm ja");
        RichLoreLocalizationBundle again = RichLoreLocalizationModel.CreateStandard();
        Check(bundle.EnglishXml == again.EnglishXml && bundle.JapaneseXml == again.JapaneseXml && bundle.Sha256 == again.Sha256, "determinism");
        timer.Stop();
        Console.WriteLine("Batch 70A semantic coverage passed: 60 items, 300 genes, 92 concepts, 16 xenotypes, 752 keys; " + timer.ElapsedMilliseconds + " ms.");
        return 0;
    }
}
