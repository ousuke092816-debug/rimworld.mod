using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.Core;

internal static class Batch113ATests
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static XmlDocument Parse(string xml)
    {
        XmlDocument d = new XmlDocument(); d.XmlResolver = null; d.LoadXml(xml); return d;
    }
    private static XmlDocument Load(string path)
    {
        XmlDocument d = new XmlDocument(); d.XmlResolver = null; d.Load(path); return d;
    }
    public static int Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        string defs = CultureHairAndBeardStyleXmlExporter.ExportDefsXml(true);
        string patches = CultureHairAndBeardStyleXmlExporter.ExportMemePatchesXml(true);
        string en = CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(true, false);
        string ja = CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(true, true);
        Check(CultureHairAndBeardStyleXmlExporter.ExportDefsXml(false) == "", "disabled defs");
        Check(CultureHairAndBeardStyleXmlExporter.ExportMemePatchesXml(false) == "", "disabled patches");
        Check(CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(false, false) == "", "disabled English");
        Check(CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(false, true) == "", "disabled Japanese");
        Check(defs == CultureHairAndBeardStyleXmlExporter.ExportDefsXml(true), "deterministic defs");
        Check(patches == CultureHairAndBeardStyleXmlExporter.ExportMemePatchesXml(true), "deterministic patches");
        Check(en == CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(true, false), "deterministic English");
        Check(ja == CultureHairAndBeardStyleXmlExporter.ExportDefInjectedXml(true, true), "deterministic Japanese");
        Check((defs + patches + en + ja).IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) < 0, "excluded DLC");
        XmlDocument d = Parse(defs), p = Parse(patches), e = Parse(en), j = Parse(ja);
        XmlNodeList categories = d.SelectNodes("/Defs/StyleCategoryDef");
        XmlNodeList operations = p.SelectNodes("/Patch/Operation");
        Check(categories.Count == 6 && operations.Count == 6, "six categories and patches");
        string root = @"C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Data";
        XmlDocument vanillaCategories = Load(Path.Combine(root, @"Ideology\Defs\StyleCategoryDefs\StyleCategoryDefs.xml"));
        XmlDocument hair = Load(Path.Combine(root, @"Core\Defs\Misc\HairDefs\HairsGeneral.xml"));
        XmlDocument beard = Load(Path.Combine(root, @"Core\Defs\BeardDefs\BeardDefs.xml"));
        XmlDocument tattoo = Load(Path.Combine(root, @"Ideology\Defs\TattooDefs\TattooDefs.xml"));
        string[] ids = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        string[] jp = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        HashSet<string> names = new HashSet<string>();
        XmlDocument memes = new XmlDocument(); memes.LoadXml("<Defs/>");
        for (int i = 0; i < ids.Length; i++)
        {
            XmlElement m = memes.CreateElement("MemeDef"); XmlElement n = memes.CreateElement("defName");
            n.InnerText = "INH_Meme_" + ids[i]; m.AppendChild(n); memes.DocumentElement.AppendChild(m);
        }
        for (int i = 0; i < ids.Length; i++)
        {
            XmlNode c = categories[i], op = operations[i]; string id = c.SelectSingleNode("defName").InnerText;
            Check(id == "INH_Style_" + ids[i] && Regex.IsMatch(id, @"^[A-Za-z0-9_]+$") && names.Add(id), "category ID");
            Check(c.Attributes["MayRequire"].Value == "Ludeon.RimWorld.Ideology", "category gate");
            Check(e.SelectSingleNode("/LanguageData/" + id + ".label").InnerText == ids[i] + " style", "English label");
            Check(j.SelectSingleNode("/LanguageData/" + id + ".label").InnerText == jp[i] + "の様式", "Japanese label");
            string icon = c.SelectSingleNode("iconPath").InnerText;
            string thing = c.SelectSingleNode("thingDefStyles/li/thingDef").InnerText;
            string style = c.SelectSingleNode("thingDefStyles/li/styleDef").InnerText;
            Check(vanillaCategories.SelectSingleNode("/Defs/StyleCategoryDef[iconPath='" + icon + "']") != null, "vanilla icon");
            Check(vanillaCategories.SelectSingleNode("/Defs/StyleCategoryDef/thingDefStyles/li[thingDef='" + thing + "' and styleDef='" + style + "']") != null, "vanilla style pair");
            Check(op.Attributes["Class"].Value == "PatchOperationAdd", "patch type");
            XmlNodeList targets = memes.SelectNodes(op.SelectSingleNode("xpath").InnerText);
            Check(targets.Count == 1, "unique meme target");
            foreach (XmlNode field in op.SelectSingleNode("value").ChildNodes) targets[0].AppendChild(memes.ImportNode(field, true));
            Check(targets[0].SelectSingleNode("thingStyleCategories/li/category").InnerText == id, "meme category");
            Check(targets[0].SelectSingleNode("thingStyleCategories/li/priority").InnerText == "4", "priority");
            XmlNodeList tags = targets[0].SelectNodes("styleItemTags/li");
            Check(tags.Count == 4, "tag count");
            for (int t = 0; t < tags.Count; t++)
            {
                string tag = tags[t].SelectSingleNode("tag").InnerText;
                XmlDocument source = t == 0 ? hair : t == 1 ? beard : tattoo;
                Check(source.SelectSingleNode("/Defs/*/styleTags/li[text()='" + tag + "']") != null, "vanilla tag " + tag);
                Check(tags[t].SelectSingleNode("baseWeight").InnerText == "0.8" && tags[t].SelectSingleNode("weightFactor").InnerText == "1", "weights");
            }
        }
        Check(e.DocumentElement.ChildNodes.Count == 6 && j.DocumentElement.ChildNodes.Count == 6, "translation parity");
        watch.Stop(); Console.WriteLine("Batch113A: " + checks + " checks passed in " + watch.ElapsedMilliseconds + " ms");
        return 0;
    }
}
