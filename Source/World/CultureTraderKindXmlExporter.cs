using System;
using System.IO;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    // Detached XML export. The host must install the referenced cultural ThingDefs and FactionDefs.
    public static class CultureTraderKindXmlExporter
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Japanese = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] Types = { "Caravan", "Base", "Orbital" };
        private static readonly string[] EnTypes = { "trade caravan", "settlement trader", "orbital trader" };
        private static readonly string[] JaTypes = { "交易隊", "拠点商人", "軌道商人" };
        private static readonly string[,] Goods = {
            { "INH_Good_StarmoundTablet", "INH_Wep_StarmoundHammer", "INH_App_StarmoundMantle" },
            { "INH_Good_IrontreeSap", "INH_Wep_IrontreeSpear", "INH_App_IrontreeCoat" },
            { "INH_Good_ForgeIron", "INH_Wep_ForgeMaul", "INH_App_ForgeMask" },
            { "INH_Good_WhitecrownTextile", "INH_Wep_WhitecrownSpear", "INH_App_WhitecrownCoat" },
            { "INH_Good_TideringSalt", "INH_Wep_TideringHarpoon", "INH_App_TideringCoat" },
            { "INH_Good_SkymarkLens", "INH_Wep_SkymarkRifle", "INH_App_SkymarkCoat" }
        };

        private sealed class Utf8Writer : StringWriter
        {
            public override Encoding Encoding { get { return new UTF8Encoding(false); } }
        }

        private static XmlWriter CreateWriter(TextWriter output)
        {
            return XmlWriter.Create(output, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.Entitize });
        }

        private static string Id(int culture, int type) { return "INH_Trader_" + Cultures[culture] + "_" + Types[type]; }
        private static string Label(int culture, int type, bool japanese)
        {
            return japanese ? Japanese[culture] + "の" + JaTypes[type] : Cultures[culture] + " " + EnTypes[type];
        }

        private static void Stock(XmlWriter writer, string thing, string range)
        {
            writer.WriteStartElement("li"); writer.WriteAttributeString("Class", "StockGenerator_SingleDef");
            writer.WriteElementString("thingDef", thing); writer.WriteElementString("countRange", range);
            writer.WriteEndElement();
        }

        public static string ExportDefsXml()
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter writer = CreateWriter(output))
                {
                    writer.WriteStartDocument(); writer.WriteStartElement("Defs");
                    for (int culture = 0; culture < Cultures.Length; culture++)
                    {
                        for (int type = 0; type < Types.Length; type++)
                        {
                            writer.WriteStartElement("TraderKindDef");
                            writer.WriteElementString("defName", Id(culture, type));
                            writer.WriteElementString("label", Label(culture, type, false));
                            writer.WriteElementString("commonality", "1");
                            writer.WriteElementString("orbital", type == 2 ? "true" : "false");
                            writer.WriteElementString("requestable", type == 0 ? "true" : "false");
                            writer.WriteElementString("faction", "INH_Faction_" + Cultures[culture]);
                            writer.WriteStartElement("stockGenerators");
                            Stock(writer, "Silver", type == 0 ? "750~1200" : type == 1 ? "800~3000" : "2000~4000");
                            Stock(writer, "MedicineIndustrial", "10~20");
                            Stock(writer, "ComponentIndustrial", "10~20");
                            Stock(writer, "Pemmican", "60~120");
                            Stock(writer, "Cloth", "100~200");
                            Stock(writer, Goods[culture, 0], "2~5");
                            Stock(writer, Goods[culture, 1], "1~2");
                            Stock(writer, Goods[culture, 2], "1~2");
                            writer.WriteEndElement(); writer.WriteEndElement();
                        }
                    }
                    writer.WriteEndElement(); writer.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        public static string ExportDefInjectedXml(bool japanese)
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter writer = CreateWriter(output))
                {
                    writer.WriteStartDocument(); writer.WriteStartElement("LanguageData");
                    for (int culture = 0; culture < Cultures.Length; culture++)
                        for (int type = 0; type < Types.Length; type++)
                            writer.WriteElementString(Id(culture, type) + ".label", Label(culture, type, japanese));
                    writer.WriteEndElement(); writer.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        // Apply after the matching FactionDefs have loaded, preserving inherited lists.
        // Orbital traders are discovered globally via TraderKindDef.orbital=true (FactionDef has no orbitalTraderKinds field).
        public static string ExportFactionPatchesXml()
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter writer = CreateWriter(output))
                {
                    writer.WriteStartDocument(); writer.WriteStartElement("Patch");
                    for (int culture = 0; culture < Cultures.Length; culture++)
                    {
                        for (int type = 0; type < 2; type++)
                        {
                            string field = type == 0 ? "caravanTraderKinds" : "baseTraderKinds";
                            string path = "Defs/FactionDef[defName=\"INH_Faction_" + Cultures[culture] + "\"]";
                            writer.WriteStartElement("Operation"); writer.WriteAttributeString("Class", "PatchOperationConditional");
                            writer.WriteElementString("xpath", path + "/" + field);
                            writer.WriteStartElement("match"); writer.WriteAttributeString("Class", "PatchOperationAdd");
                            writer.WriteElementString("xpath", path + "/" + field);
                            writer.WriteStartElement("value"); writer.WriteElementString("li", Id(culture, type)); writer.WriteEndElement(); writer.WriteEndElement();
                            writer.WriteStartElement("nomatch"); writer.WriteAttributeString("Class", "PatchOperationAdd");
                            writer.WriteElementString("xpath", path);
                            writer.WriteStartElement("value"); writer.WriteStartElement(field); writer.WriteElementString("li", Id(culture, type)); writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndElement();
                            writer.WriteEndElement();
                        }
                    }
                    writer.WriteEndElement(); writer.WriteEndDocument();
                }
                return output.ToString();
            }
        }
    }
}
