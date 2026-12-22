using System.IO;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Definitions only: no jobs, buildings, recreation gain or room detection are installed.
    public static class CultureNeedAndJoyXmlExporter
    {
        private sealed class Culture
        {
            public readonly string Id, JoyEn, JoyJa, RoomEn, RoomJa;
            public Culture(string id, string joyEn, string joyJa, string roomEn, string roomJa)
            {
                Id = id; JoyEn = joyEn; JoyJa = joyJa; RoomEn = roomEn; RoomJa = roomJa;
            }
        }

        private static readonly Culture[] Cultures = {
            new Culture("Starmound", "archive meditation", "星墓の記録瞑想", "starmound archive hall", "星墓の記録広間"),
            new Culture("Irontree", "botanical tending", "鉄樹の植物の手入れ", "irontree garden hall", "鉄樹の庭園広間"),
            new Culture("Forge", "forge fellowship", "炉の親睦", "forge fellowship hall", "炉の親睦広間"),
            new Culture("Whitecrown", "beast-tale gathering", "白冠の獣語りの集い", "whitecrown story hall", "白冠の物語広間"),
            new Culture("Tidering", "tide-salt soaking", "潮環の潮塩浴", "tidering bath hall", "潮環の浴場広間"),
            new Culture("Skymark", "horizon signalling", "空標の地平信号", "skymark signal hall", "空標の信号広間")
        };

        private sealed class Utf8Writer : StringWriter
        {
            public override Encoding Encoding { get { return new UTF8Encoding(false); } }
        }

        private static string Id(Culture culture, bool room)
        {
            return "INH_" + (room ? "Room_" : "Joy_") + culture.Id;
        }

        private static string Export(bool translations, bool japanese, bool room)
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                XmlWriterSettings settings = new XmlWriterSettings();
                settings.Indent = true;
                settings.NewLineChars = "\n";
                settings.NewLineHandling = NewLineHandling.Replace;
                using (XmlWriter writer = XmlWriter.Create(output, settings))
                {
                    writer.WriteStartDocument();
                    writer.WriteStartElement(translations ? "LanguageData" : "Defs");
                    for (int kind = 0; kind < (translations ? 1 : 2); kind++)
                    {
                        bool isRoom = translations ? room : kind == 1;
                        foreach (Culture culture in Cultures)
                        {
                            string label = isRoom ? (japanese ? culture.RoomJa : culture.RoomEn) :
                                (japanese ? culture.JoyJa : culture.JoyEn);
                            if (translations)
                                writer.WriteElementString(Id(culture, isRoom) + ".label", label);
                            else
                            {
                                writer.WriteStartElement(isRoom ? "RoomRoleDef" : "JoyKindDef");
                                writer.WriteElementString("defName", Id(culture, isRoom));
                                writer.WriteElementString("label", label);
                                if (isRoom)
                                    writer.WriteElementString("workerClass", "RoomRoleWorker_None");
                                else
                                    writer.WriteElementString("needsThing", "false");
                                writer.WriteEndElement();
                            }
                        }
                    }
                    writer.WriteEndElement();
                    writer.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        public static string ExportDefsXml() { return Export(false, false, false); }
        // Place each result in the corresponding DefInjected/<def type>/ directory.
        public static string ExportJoyKindDefInjectedXml(bool japanese) { return Export(true, japanese, false); }
        public static string ExportRoomRoleDefInjectedXml(bool japanese) { return Export(true, japanese, true); }
    }
}
