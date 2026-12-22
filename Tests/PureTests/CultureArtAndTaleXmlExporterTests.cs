using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class CultureArtAndTaleXmlExporterTests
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

        private static XmlDocument Parse(string xml)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
        }

        private static string IndependentDigest(params string[] parts)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                foreach (string part in parts)
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(part);
                    uint length = (uint)bytes.Length;
                    while (length >= 128) { stream.WriteByte((byte)((length & 127) | 128)); length >>= 7; }
                    stream.WriteByte((byte)length);
                    stream.Write(bytes, 0, bytes.Length);
                }
                using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }

        private static string Mutate(string xml, string path, bool duplicate)
        {
            XmlDocument doc = Parse(xml); XmlNode node = doc.SelectSingleNode(path);
            PureAssert.IsNotNull(node);
            if (duplicate) node.ParentNode.AppendChild(node.CloneNode(true)); else node.ParentNode.RemoveChild(node);
            return doc.OuterXml;
        }

        public static void Register(TestSuiteRunner runner)
        {
            string defs = CultureArtAndTaleXmlExporter.ExportDefsXml();
            string en = CultureArtAndTaleXmlExporter.ExportKeyedXml(false);
            string ja = CultureArtAndTaleXmlExporter.ExportKeyedXml(true);
            XmlDocument doc = Parse(defs), english = Parse(en), japanese = Parse(ja);
            runner.Add("Art tale XML roots and exact counts", delegate {
                PureAssert.AreEqual("Defs", doc.DocumentElement.Name); PureAssert.AreEqual(14, doc.DocumentElement.ChildNodes.Count);
                PureAssert.AreEqual(6, doc.SelectNodes("/Defs/RulePackDef").Count); PureAssert.AreEqual(8, doc.SelectNodes("/Defs/TaleDef").Count);
                PureAssert.AreEqual("LanguageData", english.DocumentElement.Name); PureAssert.AreEqual("LanguageData", japanese.DocumentElement.Name);
            });
            runner.Add("Art tale XML identifiers valid unique", delegate {
                HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlNode node in doc.SelectNodes("/Defs/*")) {
                    PureAssert.AreEqual(1, node.SelectNodes("defName").Count);
                    string id = node.SelectSingleNode("defName").InnerText;
                    PureAssert.IsTrue(Regex.IsMatch(id, "\\A[A-Za-z0-9_]+\\z")); PureAssert.IsTrue(ids.Add(id));
                }
                PureAssert.AreEqual(14, ids.Count);
            });
            runner.Add("Art tale keyed exact parity and unique nonempty values", delegate {
                HashSet<string> a = new HashSet<string>(StringComparer.Ordinal), b = new HashSet<string>(StringComparer.Ordinal);
                foreach (XmlNode node in english.DocumentElement.ChildNodes) { PureAssert.IsTrue(a.Add(node.Name)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(node.InnerText)); }
                foreach (XmlNode node in japanese.DocumentElement.ChildNodes) { PureAssert.IsTrue(b.Add(node.Name)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(node.InnerText)); }
                PureAssert.AreEqual(34, a.Count); PureAssert.AreEqual(34, b.Count); PureAssert.IsTrue(a.SetEquals(b));
            });
            for (int i = 0; i < Cultures.Length; i++)
            {
                int index = i; string culture = Cultures[i]; string id = "INH_Art_" + culture;
                string path = "/Defs/RulePackDef[defName='" + id + "']";
                runner.Add("Art definition identity " + id, delegate { PureAssert.AreEqual(1, doc.SelectNodes(path).Count); PureAssert.AreEqual(2, doc.SelectSingleNode(path).ChildNodes.Count); });
                runner.Add("Art grammar structure " + id, delegate { XmlNode n = doc.SelectSingleNode(path); PureAssert.AreEqual(1, n.SelectNodes("rulePack").Count); PureAssert.AreEqual(1, n.SelectNodes("rulePack/rulesStrings").Count); PureAssert.AreEqual(2, n.SelectNodes("rulePack/rulesStrings/li").Count); });
                runner.Add("Art image grammar " + id, delegate { PureAssert.AreEqual("image->" + Motifs[index], doc.SelectSingleNode(path + "/rulePack/rulesStrings/li[1]").InnerText); });
                runner.Add("Art description grammar " + id, delegate { PureAssert.AreEqual("desc_sentence->The work honors the traditions of " + culture + ".", doc.SelectSingleNode(path + "/rulePack/rulesStrings/li[2]").InnerText); });
                runner.Add("Art English label " + id, delegate { PureAssert.AreEqual(culture + " memorial art", english.DocumentElement[id + "_Label"].InnerText); });
                runner.Add("Art Japanese label " + id, delegate { PureAssert.AreEqual(CultureJa[index] + "の記念美術", japanese.DocumentElement[id + "_Label"].InnerText); });
                runner.Add("Art bilingual image " + id, delegate { PureAssert.AreEqual(Motifs[index], english.DocumentElement[id + "_Image"].InnerText); PureAssert.AreEqual(MotifsJa[index], japanese.DocumentElement[id + "_Image"].InnerText); });
                runner.Add("Art bilingual description " + id, delegate { PureAssert.AreEqual("The work honors the traditions of " + culture + ".", english.DocumentElement[id + "_Description"].InnerText); PureAssert.AreEqual(CultureJa[index] + "の伝統をたたえる作品。", japanese.DocumentElement[id + "_Description"].InnerText); });
            }
            for (int i = 0; i < Tales.Length; i++)
            {
                int index = i; string id = "INH_Tale_" + Tales[i]; string path = "/Defs/TaleDef[defName='" + id + "']";
                runner.Add("Tale definition identity " + id, delegate { PureAssert.AreEqual(1, doc.SelectNodes(path).Count); PureAssert.AreEqual(6, doc.SelectSingleNode(path).ChildNodes.Count); });
                runner.Add("Tale label " + id, delegate { PureAssert.AreEqual(Labels[index], doc.SelectSingleNode(path + "/label").InnerText); });
                runner.Add("Tale class " + id, delegate { PureAssert.AreEqual("Tale_SinglePawn", doc.SelectSingleNode(path + "/taleClass").InnerText); });
                runner.Add("Tale historical type " + id, delegate { PureAssert.AreEqual("PermanentHistorical", doc.SelectSingleNode(path + "/type").InnerText); });
                runner.Add("Tale interest " + id, delegate { PureAssert.AreEqual("5", doc.SelectSingleNode(path + "/baseInterest").InnerText); });
                runner.Add("Tale grammar count " + id, delegate { PureAssert.AreEqual(1, doc.SelectNodes(path + "/rulePack/rulesStrings").Count); PureAssert.AreEqual(3, doc.SelectNodes(path + "/rulePack/rulesStrings/li").Count); });
                runner.Add("Tale noun grammar " + id, delegate { PureAssert.AreEqual("tale_noun->[PAWN_nameDef] " + Actions[index], doc.SelectSingleNode(path + "/rulePack/rulesStrings/li[1]").InnerText); });
                runner.Add("Tale image grammar " + id, delegate { PureAssert.AreEqual("image->[PAWN_nameFull] " + Actions[index], doc.SelectSingleNode(path + "/rulePack/rulesStrings/li[2]").InnerText); });
                runner.Add("Tale description grammar " + id, delegate { PureAssert.AreEqual("desc_sentence->The scene commemorates " + Labels[index] + ".", doc.SelectSingleNode(path + "/rulePack/rulesStrings/li[3]").InnerText); });
                runner.Add("Tale bilingual label " + id, delegate { PureAssert.AreEqual(Labels[index], english.DocumentElement[id + "_Label"].InnerText); PureAssert.AreEqual(LabelsJa[index], japanese.DocumentElement[id + "_Label"].InnerText); });
                runner.Add("Tale bilingual action " + id, delegate { PureAssert.AreEqual(Actions[index], english.DocumentElement[id + "_Action"].InnerText); PureAssert.AreEqual(ActionsJa[index], japanese.DocumentElement[id + "_Action"].InnerText); });
            }
            runner.Add("Art tale excludes Anomaly in all exports", delegate { foreach (string xml in new string[] { defs, en, ja }) PureAssert.AreEqual(-1, xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase)); });
            runner.Add("Art tale validates original XML", delegate { CultureArtAndTaleXmlExporter.ValidateExport(defs, en, ja); });
            runner.Add("Art tale validates equivalent compact XML", delegate { CultureArtAndTaleXmlExporter.ValidateExport(doc.OuterXml, english.OuterXml, japanese.OuterXml); });
            runner.Add("Art tale SHA256 independently framed", delegate { string digest = CultureArtAndTaleXmlExporter.ComputeDigest(); PureAssert.IsTrue(Regex.IsMatch(digest, "\\A[0-9a-f]{64}\\z")); PureAssert.AreEqual(IndependentDigest(defs, en, ja), digest); });
            runner.Add("Art tale deterministic output", delegate { PureAssert.AreEqual(defs, CultureArtAndTaleXmlExporter.ExportDefsXml()); PureAssert.AreEqual(en, CultureArtAndTaleXmlExporter.ExportKeyedXml(false)); PureAssert.AreEqual(ja, CultureArtAndTaleXmlExporter.ExportKeyedXml(true)); PureAssert.AreEqual(IndependentDigest(defs, en, ja), CultureArtAndTaleXmlExporter.ComputeDigest()); });
            string[] paths = { "/Defs/RulePackDef", "/Defs/RulePackDef/defName", "/Defs/RulePackDef/rulePack", "/Defs/RulePackDef/rulePack/rulesStrings", "/Defs/RulePackDef/rulePack/rulesStrings/li", "/Defs/TaleDef", "/Defs/TaleDef/defName", "/Defs/TaleDef/label", "/Defs/TaleDef/taleClass", "/Defs/TaleDef/type", "/Defs/TaleDef/baseInterest", "/Defs/TaleDef/rulePack", "/Defs/TaleDef/rulePack/rulesStrings/li" };
            foreach (string value in paths) foreach (bool flag in new bool[] { false, true })
            {
                string path = value; bool duplicate = flag;
                runner.Add("Art tale rejects " + (duplicate ? "duplicate " : "missing ") + path, delegate { PureAssert.Throws<InvalidDataException>(delegate { CultureArtAndTaleXmlExporter.ValidateExport(Mutate(defs, path, duplicate), en, ja); }); });
            }
            foreach (int slotValue in new int[] { 0, 1, 2 })
            {
                int slot = slotValue; string name = new string[] { "defs", "English", "Japanese" }[slot];
                runner.Add("Art tale rejects null " + name, delegate { string[] p = { defs, en, ja }; p[slot] = null; PureAssert.Throws<ArgumentNullException>(delegate { CultureArtAndTaleXmlExporter.ValidateExport(p[0], p[1], p[2]); }); });
                runner.Add("Art tale rejects malformed " + name, delegate { string[] p = { defs, en, ja }; p[slot] = "<broken>"; PureAssert.Throws<XmlException>(delegate { CultureArtAndTaleXmlExporter.ValidateExport(p[0], p[1], p[2]); }); });
                runner.Add("Art tale rejects DTD " + name, delegate { string[] p = { defs, en, ja }; p[slot] = "<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///missing'>]><x>&e;</x>"; PureAssert.Throws<XmlException>(delegate { CultureArtAndTaleXmlExporter.ValidateExport(p[0], p[1], p[2]); }); });
            }
            foreach (int slotValue in new int[] { 1, 2 }) foreach (bool flag in new bool[] { false, true })
            {
                int slot = slotValue; bool duplicate = flag; string name = slot == 1 ? "English" : "Japanese";
                runner.Add("Art tale rejects " + (duplicate ? "duplicate " : "missing ") + name + " key", delegate { string[] p = { defs, en, ja }; p[slot] = Mutate(p[slot], "/LanguageData/INH_Art_Starmound_Label", duplicate); PureAssert.Throws<InvalidDataException>(delegate { CultureArtAndTaleXmlExporter.ValidateExport(p[0], p[1], p[2]); }); });
            }
            runner.Add("Art tale rejects changed English value", delegate { PureAssert.Throws<InvalidDataException>(delegate { CultureArtAndTaleXmlExporter.ValidateExport(defs, en.Replace("Starmound memorial art", "altered"), ja); }); });
            runner.Add("Art tale rejects changed Japanese value", delegate { PureAssert.Throws<InvalidDataException>(delegate { CultureArtAndTaleXmlExporter.ValidateExport(defs, en, ja.Replace("星墓の記念美術", "altered")); }); });
            runner.Add("Art tale rejects swapped languages", delegate { PureAssert.Throws<InvalidDataException>(delegate { CultureArtAndTaleXmlExporter.ValidateExport(defs, ja, en); }); });
            runner.Add("Art tale rejects changed defName", delegate { PureAssert.Throws<InvalidDataException>(delegate { CultureArtAndTaleXmlExporter.ValidateExport(defs.Replace("INH_Art_Starmound", "INH_Art_Altered"), en, ja); }); });
            runner.Add("Art tale rejects extra attribute", delegate { PureAssert.Throws<InvalidDataException>(delegate { CultureArtAndTaleXmlExporter.ValidateExport(defs.Replace("<TaleDef>", "<TaleDef extra='x'>"), en, ja); }); });
            runner.Add("Art tale rejects excluded DLC injection", delegate { PureAssert.Throws<InvalidDataException>(delegate { CultureArtAndTaleXmlExporter.ValidateExport(defs.Replace("</Defs>", "<Anomaly /></Defs>"), en, ja); }); });
        }
    }
}
