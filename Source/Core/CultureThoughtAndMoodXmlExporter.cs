using System.IO;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // The host must grant these memories when the corresponding events occur.
    // No native thought worker or event hookup is supplied by this exporter.
    public static class CultureThoughtAndMoodXmlExporter
    {
        private sealed class Thought
        {
            public readonly string Id, Label, Description, LabelJa, DescriptionJa, Days, Mood, Limit;
            public Thought(string id, string label, string description, string labelJa, string descriptionJa,
                string days, string mood, string limit)
            {
                Id = "INH_Thought_" + id; Label = label; Description = description;
                LabelJa = labelJa; DescriptionJa = descriptionJa; Days = days; Mood = mood; Limit = limit;
            }
        }

        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] CultureJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] Kinds = { "FestivalJoy", "AncestralArchitecturePride", "CulturalHospitality", "EvacuationResolve" };
        private static readonly string[] Labels = { "festival joy", "ancestral architecture", "cultural hospitality", "evacuation resolve" };
        private static readonly string[] LabelsJa = { "祭りの喜び", "祖先の建築への誇り", "文化のもてなし", "避難への決意" };
        private static readonly string[] Descriptions = {
            "The festival brought our community together in celebration.",
            "The architecture of our ancestors reminds me of the skills passed down to us.",
            "The kindness shown in our traditions made me feel welcome.",
            "Even in danger, our shared traditions give me resolve to help everyone evacuate."
        };
        private static readonly string[] DescriptionsJa = {
            "祭りで皆が集まり、共に喜びを分かち合った。",
            "祖先の建築は、受け継がれてきた技を思い出させてくれる。",
            "伝統に根ざした親切なもてなしに、心が温まった。",
            "危機の中でも、共に受け継いだ伝統が皆の避難を助ける決意を支えてくれる。"
        };
        private static readonly string[] Days = { "5", "3", "3", "2" };
        private static readonly string[] Moods = { "6", "4", "4", "3" };
        private static readonly string[] Limits = { "1", "1", "1", "1" };
        private static readonly Thought[] Shared = {
            new Thought("SwarmDread", "dread of the Reduction Swarm", "The Reduction Swarm threatens everything we have built.", "還元群への恐怖", "還元群が私たちの築いたすべてを脅かしている。", "3", "-8", "1"),
            new Thought("SphereSolidarity", "solidarity across the Inheritance Sphere", "People across the Inheritance Sphere stood together when it mattered.", "継承圏の連帯", "大切な時に継承圏の人々が力を合わせた。", "5", "6", "1"),
            new Thought("DelegatedSupplyRelief", "delegated supply relief", "Supplies reached the delegated settlement when they were needed.", "委任拠点への補給の安堵", "必要な時に委任拠点へ物資が届いた。", "3", "5", "1"),
            new Thought("EvacueesWelcomed", "evacuees welcomed", "We found safety by welcoming people displaced by danger.", "避難民の受け入れ", "危険から逃れた人々を迎え、共に安全を得た。", "4", "4", "1"),
            new Thought("SettlementLost", "settlement lost", "A settlement and the familiar places within it were lost.", "拠点の喪失", "拠点とそこで親しんだ場所が失われた。", "8", "-7", "1"),
            new Thought("RebuildingHope", "hope for rebuilding", "Working together has given us hope that we can rebuild.", "再建への希望", "共に働くことで、再建できるという希望が湧いてきた。", "5", "5", "1")
        };

        private sealed class Utf8Writer : StringWriter
        {
            public override Encoding Encoding { get { return new UTF8Encoding(false); } }
        }

        private static Thought CultureThought(int culture, int kind)
        {
            return new Thought(Cultures[culture] + "_" + Kinds[kind], Cultures[culture] + " " + Labels[kind],
                Descriptions[kind], CultureJa[culture] + "の" + LabelsJa[kind],
                CultureJa[culture] + "の" + DescriptionsJa[kind], Days[kind], Moods[kind], Limits[kind]);
        }

        private static XmlWriter Writer(TextWriter output)
        {
            return XmlWriter.Create(output, new XmlWriterSettings { Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.Replace, Encoding = new UTF8Encoding(false) });
        }

        private static void WriteDef(XmlWriter writer, Thought thought)
        {
            writer.WriteStartElement("ThoughtDef");
            writer.WriteElementString("defName", thought.Id);
            writer.WriteElementString("durationDays", thought.Days);
            writer.WriteElementString("stackLimit", thought.Limit);
            writer.WriteStartElement("stages"); writer.WriteStartElement("li");
            writer.WriteElementString("label", thought.Label);
            writer.WriteElementString("description", thought.Description);
            writer.WriteElementString("baseMoodEffect", thought.Mood);
            writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndElement();
        }

        private static void WriteTranslation(XmlWriter writer, Thought thought, bool japanese)
        {
            writer.WriteElementString(thought.Id + ".stages.0.label", japanese ? thought.LabelJa : thought.Label);
            writer.WriteElementString(thought.Id + ".stages.0.description", japanese ? thought.DescriptionJa : thought.Description);
        }

        private static string Export(bool translations, bool japanese)
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter writer = Writer(output))
                {
                    writer.WriteStartDocument(); writer.WriteStartElement(translations ? "LanguageData" : "Defs");
                    for (int culture = 0; culture < Cultures.Length; culture++)
                        for (int kind = 0; kind < Kinds.Length; kind++)
                        {
                            Thought thought = CultureThought(culture, kind);
                            if (translations) WriteTranslation(writer, thought, japanese); else WriteDef(writer, thought);
                        }
                    foreach (Thought thought in Shared)
                        if (translations) WriteTranslation(writer, thought, japanese); else WriteDef(writer, thought);
                    writer.WriteEndElement(); writer.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        public static string ExportDefsXml() { return Export(false, false); }
        // Save under Languages/<language>/DefInjected/ThoughtDef/ with an .xml filename.
        public static string ExportDefInjectedXml(bool japanese) { return Export(true, japanese); }
    }
}
