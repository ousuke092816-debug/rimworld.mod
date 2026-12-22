using System;
using System.IO;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // The categories style things. Pawn appearance weights belong to MemeDef,
    // so ExportMemePatchesXml is a separate, required integration artifact.
    public static class CultureHairAndBeardStyleXmlExporter
    {
        private const string Ideology = "Ludeon.RimWorld.Ideology";
        private static readonly string[] Ids = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] English = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Japanese = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] Icons = { "Morbid", "Totemic", "Rustic", "Buddhism", "Animalist", "Techist" };
        private static readonly string[] Things = { "SculptureSmall", "SculptureSmall", "Column", "SculptureSmall", "SculptureSmall", "Column" };
        private static readonly string[] Styles = { "Morbid_SculptureSmall", "Totemic_SculptureSmall", "Rustic_Column", "Buddhist_SculptureSmall", "Animalist_SculptureSmall", "Techist_Column" };
        private static readonly string[][] Tags = {
            new string[] { "HairLong", "BeardLong", "TattooFaceTribal", "TattooBodyTribal" },
            new string[] { "Tribal", "BeardTribal", "TattooFaceTribal", "TattooBodyTribal" },
            new string[] { "Rural", "BeardRural", "TattooFacePunk", "TattooBodyPunk" },
            new string[] { "Urban", "NoBeard", "TattooFaceTribal", "TattoBodyBuddhist" },
            new string[] { "HairLong", "BeardShort", "TattooFaceTribal", "TattooBodyTribal" },
            new string[] { "HairShort", "BeardUrban", "TattooFacePunk", "TattooBodyPunk" }
        };

        private sealed class Utf8Writer : StringWriter
        {
            public override Encoding Encoding { get { return new UTF8Encoding(false); } }
        }

        private static XmlWriter NewWriter(TextWriter output)
        {
            return XmlWriter.Create(output, new XmlWriterSettings { Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.Replace });
        }

        private static string Category(int i) { return "INH_Style_" + Ids[i]; }

        // Disabled output is deliberately empty for every artifact, not an
        // ungated empty-looking document or a reference to an absent DLC.
        public static string ExportDefsXml(bool ideologyEnabled)
        {
            if (!ideologyEnabled) return String.Empty;
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter w = NewWriter(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("Defs");
                    for (int i = 0; i < Ids.Length; i++)
                    {
                        w.WriteStartElement("StyleCategoryDef"); w.WriteAttributeString("MayRequire", Ideology);
                        w.WriteElementString("defName", Category(i));
                        w.WriteElementString("label", English[i] + " style");
                        w.WriteElementString("iconPath", "UI/StyleCategories/" + Icons[i]);
                        w.WriteStartElement("thingDefStyles"); w.WriteStartElement("li");
                        w.WriteElementString("thingDef", Things[i]); w.WriteElementString("styleDef", Styles[i]);
                        w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        // Apply only with the six unmodified INH_Meme_* definitions from
        // CultureIdeologyXmlExporter present, before any competing patch adds
        // these same fields. Install under Patches, not Defs.
        public static string ExportMemePatchesXml(bool ideologyEnabled)
        {
            if (!ideologyEnabled) return String.Empty;
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter w = NewWriter(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("Patch");
                    for (int i = 0; i < Ids.Length; i++)
                    {
                        w.WriteStartElement("Operation"); w.WriteAttributeString("Class", "PatchOperationAdd"); w.WriteAttributeString("MayRequire", Ideology);
                        w.WriteElementString("xpath", "/Defs/MemeDef[defName=\"INH_Meme_" + Ids[i] + "\"]");
                        w.WriteStartElement("value"); w.WriteStartElement("thingStyleCategories"); w.WriteStartElement("li");
                        w.WriteElementString("category", Category(i)); w.WriteElementString("priority", "4");
                        w.WriteEndElement(); w.WriteEndElement(); w.WriteStartElement("styleItemTags");
                        foreach (string tag in Tags[i])
                        {
                            w.WriteStartElement("li"); w.WriteElementString("tag", tag);
                            w.WriteElementString("baseWeight", "0.8"); w.WriteElementString("weightFactor", "1"); w.WriteEndElement();
                        }
                        w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        // Save to Languages/{language}/DefInjected/StyleCategoryDef/*.xml.
        public static string ExportDefInjectedXml(bool ideologyEnabled, bool japanese)
        {
            if (!ideologyEnabled) return String.Empty;
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter w = NewWriter(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("LanguageData");
                    for (int i = 0; i < Ids.Length; i++)
                        w.WriteElementString(Category(i) + ".label", japanese ? Japanese[i] + "の様式" : English[i] + " style");
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }
    }
}
