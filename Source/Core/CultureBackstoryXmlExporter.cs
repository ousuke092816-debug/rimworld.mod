using System.IO;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Pure exporter. The host must make these categories available to pawn generation.
    public static class CultureBackstoryXmlExporter
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] CulturesJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] Places = { "stone archives", "root gardens", "workshops", "roadside lodges", "coastal settlements", "highland signal stations" };
        private static readonly string[] PlacesJa = { "石造りの記録庫", "根の庭", "工房", "街道沿いの宿舎", "沿岸の集落", "高地の通信所" };
        private static readonly string[] Ids = { "ArchiveChild", "WorkshopChild", "GardenChild", "CourierChild", "Archivist", "Builder", "Steward", "Envoy" };
        private static readonly string[] Titles = { "archive pupil", "workshop apprentice", "garden helper", "young courier", "archivist", "builder", "settlement steward", "envoy" };
        private static readonly string[] TitlesJa = { "記録庫の学び手", "工房の見習い", "庭の手伝い", "若い伝令", "記録官", "建設者", "拠点の世話役", "使節" };
        private static readonly string[] Actions = {
            "copied records and learned to preserve the stories entrusted to the community",
            "helped repair tools and learned patient work from experienced makers",
            "tended plants and animals alongside the people who fed the settlement",
            "carried messages between families and learned the paths connecting them",
            "kept records and taught others how to preserve the community's history",
            "built and repaired shared facilities, training apprentices along the way",
            "organized food production and cared for the animals that supported the settlement",
            "carried messages and negotiated with neighboring communities"
        };
        private static readonly string[] ActionsJa = {
            "記録を写し、共同体に託された物語の守り方を学んだ。",
            "道具の修理を手伝い、職人から根気強い仕事を学んだ。",
            "集落の食を支える人々と共に、植物や動物の世話をした。",
            "家々の間で伝言を運び、それらを結ぶ道を覚えた。",
            "記録を守り、共同体の歴史の残し方を人々に教えた。",
            "共用施設を建てて修理しながら、見習いを育てた。",
            "食料生産を取りまとめ、集落を支える動物の世話をした。",
            "伝言を運び、近隣の共同体と交渉した。"
        };
        private static readonly string[] Skill1 = { "Intellectual", "Crafting", "Plants", "Social", "Intellectual", "Construction", "Plants", "Social" };
        private static readonly string[] Skill2 = { "Artistic", "Construction", "Animals", "Melee", "Artistic", "Crafting", "Animals", "Shooting" };
        private static readonly string[] Skill3 = { "Mining", "Social", "Intellectual", "Crafting", "Mining", "Social", "Intellectual", "Crafting" };

        private sealed class Utf8Writer : StringWriter
        {
            public override Encoding Encoding { get { return new UTF8Encoding(false); } }
        }

        private static string Id(int culture, int role) { return "INH_Backstory_" + Cultures[culture] + "_" + Ids[role]; }
        private static string Title(int culture, int role, bool japanese)
        {
            return japanese ? CulturesJa[culture] + "の" + TitlesJa[role] : Cultures[culture] + " " + Titles[role];
        }
        private static string Description(int culture, int role, bool japanese)
        {
            // BackstoryDef descriptions use bracketed pawn symbols in vanilla 1.7 XML.
            if (japanese) return "[PAWN_nameDef]は" + CulturesJa[culture] + "の" + PlacesJa[culture] + "で、" + ActionsJa[role];
            return "At the " + Cultures[culture] + " " + Places[culture] + ", [PAWN_nameDef] " + Actions[role] + ".";
        }

        private static void WriteDef(XmlWriter writer, int culture, int role)
        {
            writer.WriteStartElement("BackstoryDef");
            writer.WriteElementString("defName", Id(culture, role));
            writer.WriteElementString("title", Title(culture, role, false));
            writer.WriteElementString("titleShort", Titles[role]);
            writer.WriteElementString("description", Description(culture, role, false));
            writer.WriteElementString("slot", role < 4 ? "Childhood" : "Adulthood");
            writer.WriteStartElement("skillGains");
            writer.WriteElementString(Skill1[role], role < 4 ? "3" : "5");
            writer.WriteElementString(Skill2[role], role < 4 ? "2" : "3");
            writer.WriteElementString(Skill3[role], "-1");
            writer.WriteEndElement();
            writer.WriteStartElement("spawnCategories");
            writer.WriteElementString("li", "INH_BackstoryCat_" + Cultures[culture]);
            writer.WriteEndElement();
            if (role == 0 || role == 4)
            {
                writer.WriteStartElement("workDisables");
                writer.WriteElementString("li", "Violent");
                writer.WriteEndElement();
            }
            writer.WriteEndElement();
        }

        private static void WriteTranslation(XmlWriter writer, int culture, int role, bool japanese)
        {
            string id = Id(culture, role);
            writer.WriteElementString(id + ".title", Title(culture, role, japanese));
            writer.WriteElementString(id + ".titleShort", japanese ? TitlesJa[role] : Titles[role]);
            writer.WriteElementString(id + ".description", Description(culture, role, japanese));
        }

        private static string Export(bool translations, bool japanese)
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                XmlWriterSettings settings = new XmlWriterSettings();
                settings.Indent = true; settings.NewLineChars = "\n"; settings.NewLineHandling = NewLineHandling.Replace;
                settings.Encoding = new UTF8Encoding(false);
                using (XmlWriter writer = XmlWriter.Create(output, settings))
                {
                    writer.WriteStartDocument();
                    writer.WriteStartElement(translations ? "LanguageData" : "Defs");
                    for (int culture = 0; culture < Cultures.Length; culture++)
                        for (int role = 0; role < Ids.Length; role++)
                        {
                            if (translations) WriteTranslation(writer, culture, role, japanese);
                            else WriteDef(writer, culture, role);
                        }
                    writer.WriteEndElement();
                    writer.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        public static string ExportDefsXml() { return Export(false, false); }
        // Save under Languages/<language>/DefInjected/BackstoryDef/ as an XML file.
        public static string ExportDefInjectedXml(bool japanese) { return Export(true, japanese); }
    }
}
