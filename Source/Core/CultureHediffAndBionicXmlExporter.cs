using System.IO;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // These core-only definitions require a separate integration to apply them to pawns.
    public static class CultureHediffAndBionicXmlExporter
    {
        private sealed class Entry
        {
            public readonly string Id, Label, JapaneseLabel, Description, JapaneseDescription, Stat, Amount;
            public readonly bool Capacity;

            public Entry(string id, string label, string japaneseLabel, string description,
                string japaneseDescription, string stat, string amount, bool capacity)
            {
                Id = "INH_Hediff_" + id; Label = label; JapaneseLabel = japaneseLabel;
                Description = description; JapaneseDescription = japaneseDescription;
                Stat = stat; Amount = amount; Capacity = capacity;
            }
        }

        // Values are deliberately modest; temperatures are additive degrees Celsius.
        // All references are core-game defs and therefore need no DLC gate.
        private static readonly Entry[] Entries = {
            new Entry("Starmound_MineralPlating", "starmound mineral plating", "星墓の鉱物装甲", "Mineral conditioning provides modest protection against sharp blows.", "鉱物による鍛錬で鋭い攻撃への防御が少し高まる。", "ArmorRating_Sharp", "0.08", false),
            new Entry("Starmound_StoneFrame", "starmound stone frame", "星墓の石骨格", "A reinforced frame offers modest protection against blunt blows.", "強化された骨格で鈍い攻撃への防御が少し高まる。", "ArmorRating_Blunt", "0.08", false),
            new Entry("Starmound_ExcavatorGrip", "starmound excavator grip", "星墓の採掘者の握力", "Conditioned hands slightly improve manipulation.", "鍛えた手によって作業能力が少し高まる。", "Manipulation", "0.04", true),
            new Entry("Irontree_SapImmunity", "irontree sap resilience", "鉄樹の樹液耐性", "Symbiotic sap modestly improves the body's rate of immunity gain.", "共生する樹液が免疫の獲得速度を少し高める。", "ImmunityGainSpeed", "0.08", false),
            new Entry("Irontree_BarkSkin", "irontree bark skin", "鉄樹の樹皮肌", "A bark-like layer provides modest protection against sharp blows.", "樹皮のような層が鋭い攻撃への防御を少し高める。", "ArmorRating_Sharp", "0.06", false),
            new Entry("Irontree_RootedBalance", "irontree rooted balance", "鉄樹の根張りの平衡感覚", "Practiced balance slightly improves movement.", "鍛えた平衡感覚により移動能力が少し高まる。", "Moving", "0.03", true),
            new Entry("Forge_ThermalCallus", "forge thermal callus", "炉の耐熱たこ", "Heat-hardened skin modestly increases comfortable heat tolerance.", "熱に鍛えられた肌が快適に過ごせる上限温度を少し高める。", "ComfyTemperatureMax", "3", false),
            new Entry("Forge_HammerHands", "forge hammer hands", "炉の槌手", "Craft-conditioned hands slightly improve manipulation.", "鍛造で鍛えられた手が作業能力を少し高める。", "Manipulation", "0.04", true),
            new Entry("Forge_ImpactPadding", "forge impact padding", "炉の衝撃緩衝層", "Toughened tissue modestly protects against blunt blows.", "強靭な組織が鈍い攻撃への防御を少し高める。", "ArmorRating_Blunt", "0.06", false),
            new Entry("Whitecrown_WinterPelt", "whitecrown winter pelt", "白冠の冬毛", "A dense pelt modestly improves cold tolerance.", "密な毛皮が快適に過ごせる下限温度を少し下げる。", "ComfyTemperatureMin", "-4", false),
            new Entry("Whitecrown_SnowStride", "whitecrown snow stride", "白冠の雪歩き", "Conditioning for difficult terrain slightly improves movement.", "悪路での鍛錬が移動能力を少し高める。", "Moving", "0.04", true),
            new Entry("Whitecrown_ColdSight", "whitecrown winter sight", "白冠の冬眼", "Adapted vision slightly improves sight.", "環境に適応した目が視覚を少し高める。", "Sight", "0.04", true),
            new Entry("Tidering_GillMembrane", "tidering gill membrane", "潮環の鰓膜", "A breathing adaptation slightly improves breathing capacity; it does not enable underwater breathing.", "呼吸への適応で呼吸能力が少し高まる。水中呼吸はできない。", "Breathing", "0.05", true),
            new Entry("Tidering_SaltResilience", "tidering salt resilience", "潮環の塩耐性", "Coastal conditioning modestly improves immunity gain.", "海辺での鍛錬が免疫の獲得速度を少し高める。", "ImmunityGainSpeed", "0.05", false),
            new Entry("Tidering_CurrentBalance", "tidering current balance", "潮環の潮流平衡感覚", "Practiced balance slightly improves movement.", "鍛えた平衡感覚により移動能力が少し高まる。", "Moving", "0.03", true),
            new Entry("Skymark_AltitudeOptics", "skymark altitude optics", "空標の高地視覚", "Adapted optics slightly improve sight.", "適応した視覚器官が視覚を少し高める。", "Sight", "0.05", true),
            new Entry("Skymark_ThinAirLungs", "skymark thin-air lungs", "空標の高地肺", "High-altitude conditioning slightly improves breathing.", "高地での鍛錬が呼吸能力を少し高める。", "Breathing", "0.04", true),
            new Entry("Skymark_WindStride", "skymark wind stride", "空標の風歩き", "Conditioning for exposed terrain slightly improves movement.", "風にさらされる地形での鍛錬が移動能力を少し高める。", "Moving", "0.04", true)
        };

        private sealed class Utf8StringWriter : StringWriter
        {
            public override Encoding Encoding { get { return new UTF8Encoding(false); } }
        }

        private static XmlWriter CreateWriter(TextWriter output)
        {
            return XmlWriter.Create(output, new XmlWriterSettings {
                Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.Replace
            });
        }

        public static string ExportDefsXml()
        {
            using (Utf8StringWriter output = new Utf8StringWriter())
            {
                using (XmlWriter w = CreateWriter(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("Defs");
                    foreach (Entry entry in Entries)
                    {
                        w.WriteStartElement("HediffDef");
                        w.WriteElementString("defName", entry.Id);
                        w.WriteElementString("label", entry.Label);
                        w.WriteElementString("description", entry.Description);
                        w.WriteElementString("hediffClass", "HediffWithComps");
                        w.WriteElementString("isBad", "false");
                        w.WriteElementString("initialSeverity", "1");
                        w.WriteElementString("maxSeverity", "1");
                        w.WriteStartElement("stages"); w.WriteStartElement("li");
                        if (entry.Capacity)
                        {
                            w.WriteStartElement("capMods"); w.WriteStartElement("li");
                            w.WriteElementString("capacity", entry.Stat);
                            w.WriteElementString("offset", entry.Amount);
                            w.WriteEndElement(); w.WriteEndElement();
                        }
                        else
                        {
                            w.WriteStartElement("statOffsets");
                            w.WriteElementString(entry.Stat, entry.Amount);
                            w.WriteEndElement();
                        }
                        w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        // Save the returned documents under Languages/<language>/DefInjected/HediffDef/.
        public static string ExportDefInjectedXml(bool japanese)
        {
            using (Utf8StringWriter output = new Utf8StringWriter())
            {
                using (XmlWriter w = CreateWriter(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("LanguageData");
                    foreach (Entry entry in Entries)
                    {
                        w.WriteElementString(entry.Id + ".label", japanese ? entry.JapaneseLabel : entry.Label);
                        w.WriteElementString(entry.Id + ".description", japanese ? entry.JapaneseDescription : entry.Description);
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }
    }
}
