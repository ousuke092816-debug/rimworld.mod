using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // An offline catalogue. Native tale recording and grammar-pack selection are
    // responsibilities of the game integration layer.
    public static class CultureArtAndTaleXmlExporter
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] CultureJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] Motifs = { "a circle of stars above a cairn", "an iron tree with deep roots", "a glowing forge and an anvil", "a white crown above a shelter", "rings of water around a harbor", "a high marker beneath the open sky" };
        private static readonly string[] MotifsJa = { "石塚の上に巡る星", "深く根を張る鉄の樹", "輝く炉と金床", "住まいを守る白い冠", "港を囲む水の輪", "広い空の下に立つ道標" };
        private static readonly string[] Tales = { "SettlementFounded", "CityExpanded", "TreatySigned", "TradeEstablished", "ReliefDelivered", "SiegeSurvived", "RelicRecovered", "LegacyPassedOn" };
        private static readonly string[] Labels = { "settlement founded", "city expanded", "treaty signed", "trade established", "relief delivered", "siege survived", "relic recovered", "legacy passed on" };
        private static readonly string[] LabelsJa = { "入植地の建設", "都市の拡張", "条約の締結", "交易の確立", "救援物資の到着", "包囲戦の生還", "遺物の回収", "遺産の継承" };
        private static readonly string[] Actions = { "founding a settlement", "expanding a city", "signing a treaty", "establishing a trade route", "delivering relief", "surviving a siege", "recovering a relic", "passing a legacy to the next generation" };
        private static readonly string[] ActionsJa = { "入植地を築く", "都市を広げる", "条約を結ぶ", "交易路を開く", "救援物資を届ける", "包囲戦を生き延びる", "遺物を回収する", "次の世代へ遺産を伝える" };

        private sealed class Utf8StringWriter : StringWriter
        { public override Encoding Encoding { get { return new UTF8Encoding(false); } } }

        private static XmlWriter CreateWriter(TextWriter output)
        {
            return XmlWriter.Create(output, new XmlWriterSettings { Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.Replace, Encoding = new UTF8Encoding(false) });
        }

        private static string PackId(int i) { return "INH_Art_" + Cultures[i]; }
        private static string TaleId(int i) { return "INH_Tale_" + Tales[i]; }

        public static string ExportDefsXml()
        {
            using (Utf8StringWriter output = new Utf8StringWriter())
            {
                using (XmlWriter w = CreateWriter(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("Defs");
                    for (int i = 0; i < Cultures.Length; i++)
                    {
                        w.WriteStartElement("RulePackDef"); w.WriteElementString("defName", PackId(i));
                        w.WriteStartElement("rulePack"); w.WriteStartElement("rulesStrings");
                        w.WriteElementString("li", "image->" + Motifs[i]);
                        w.WriteElementString("li", "desc_sentence->The work honors the traditions of " + Cultures[i] + ".");
                        w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
                    }
                    for (int i = 0; i < Tales.Length; i++)
                    {
                        w.WriteStartElement("TaleDef"); w.WriteElementString("defName", TaleId(i));
                        w.WriteElementString("label", Labels[i]); w.WriteElementString("taleClass", "Tale_SinglePawn");
                        w.WriteElementString("type", "PermanentHistorical"); w.WriteElementString("baseInterest", "5");
                        w.WriteStartElement("rulePack"); w.WriteStartElement("rulesStrings");
                        w.WriteElementString("li", "tale_noun->[PAWN_nameDef] " + Actions[i]);
                        w.WriteElementString("li", "image->[PAWN_nameFull] " + Actions[i]);
                        w.WriteElementString("li", "desc_sentence->The scene commemorates " + Labels[i] + ".");
                        w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        // Keyed text is available to callers; it does not itself translate Def fields.
        public static string ExportKeyedXml(bool japanese)
        {
            using (Utf8StringWriter output = new Utf8StringWriter())
            {
                using (XmlWriter w = CreateWriter(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("LanguageData");
                    for (int i = 0; i < Cultures.Length; i++)
                    {
                        w.WriteElementString(PackId(i) + "_Label", japanese ? CultureJa[i] + "の記念美術" : Cultures[i] + " memorial art");
                        w.WriteElementString(PackId(i) + "_Image", japanese ? MotifsJa[i] : Motifs[i]);
                        w.WriteElementString(PackId(i) + "_Description", japanese ? CultureJa[i] + "の伝統をたたえる作品。" : "The work honors the traditions of " + Cultures[i] + ".");
                    }
                    for (int i = 0; i < Tales.Length; i++)
                    {
                        w.WriteElementString(TaleId(i) + "_Label", japanese ? LabelsJa[i] : Labels[i]);
                        w.WriteElementString(TaleId(i) + "_Action", japanese ? ActionsJa[i] : Actions[i]);
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        private static XmlDocument Parse(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
        }

        // Exact catalogue comparison fails closed on missing, added, or altered fields.
        public static void ValidateExport(string defs, string english, string japanese)
        {
            if (Parse(defs).OuterXml != Parse(ExportDefsXml()).OuterXml ||
                Parse(english).OuterXml != Parse(ExportKeyedXml(false)).OuterXml ||
                Parse(japanese).OuterXml != Parse(ExportKeyedXml(true)).OuterXml)
                throw new InvalidDataException("Cultural art and tale export does not match the catalogue.");
        }

        // BinaryWriter's UTF-8 length prefixes make the three-part digest unambiguous.
        public static string ComputeDigest()
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8, true))
                { writer.Write(ExportDefsXml()); writer.Write(ExportKeyedXml(false)); writer.Write(ExportKeyedXml(true)); }
                using (SHA256 hash = SHA256.Create())
                {
                    StringBuilder result = new StringBuilder(64);
                    foreach (byte value in hash.ComputeHash(stream.ToArray())) result.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }
    }
}
