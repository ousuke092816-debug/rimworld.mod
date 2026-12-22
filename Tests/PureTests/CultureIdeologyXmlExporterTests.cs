using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class CultureIdeologyXmlExporterTests
    {
        private static readonly string[] Ids = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "Coalition", "Preservation" };
        private static XmlDocument Parse(string xml) { XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(xml); return doc; }
        private static Dictionary<string, string> Keys(string xml)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            XmlDocument doc = Parse(xml);
            PureAssert.AreEqual("LanguageData", doc.DocumentElement.Name);
            foreach (XmlNode node in doc.DocumentElement.ChildNodes) if (node.NodeType == XmlNodeType.Element) result.Add(node.Name, node.InnerText);
            return result;
        }
        private static string IndependentDigest()
        {
            string[] parts = { CultureIdeologyXmlExporter.ExportDefsXml(), CultureIdeologyXmlExporter.ExportKeyedXml(false), CultureIdeologyXmlExporter.ExportKeyedXml(true), CultureIdeologyXmlExporter.ExportDefInjectedXml(false, true), CultureIdeologyXmlExporter.ExportDefInjectedXml(true, true), CultureIdeologyXmlExporter.ExportDefInjectedXml(false, false), CultureIdeologyXmlExporter.ExportDefInjectedXml(true, false) };
            using (MemoryStream stream = new MemoryStream())
            {
                using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8, true)) foreach (string part in parts) writer.Write(part);
                using (SHA256 sha = SHA256.Create())
                {
                    StringBuilder result = new StringBuilder();
                    foreach (byte b in sha.ComputeHash(stream.ToArray())) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }
        private static void RejectDefs(string xml)
        { PureAssert.Throws<InvalidDataException>(delegate { CultureIdeologyXmlExporter.ValidateExport(xml, CultureIdeologyXmlExporter.ExportKeyedXml(false), CultureIdeologyXmlExporter.ExportKeyedXml(true)); }); }
        public static void Register(TestSuiteRunner runner)
        {
            string defs = CultureIdeologyXmlExporter.ExportDefsXml();
            string en = CultureIdeologyXmlExporter.ExportKeyedXml(false);
            string ja = CultureIdeologyXmlExporter.ExportKeyedXml(true);
            runner.Add("Ideology XML definition counts", delegate { XmlDocument d = Parse(defs); PureAssert.AreEqual("Defs", d.DocumentElement.Name); PureAssert.AreEqual(8, d.SelectNodes("/Defs/MemeDef").Count); PureAssert.AreEqual(9, d.SelectNodes("/Defs/PreceptDef").Count); PureAssert.AreEqual(19, d.DocumentElement.ChildNodes.Count); });
            runner.Add("FIX02 ideology local references and DLC gates", delegate {
                XmlDocument d = Parse(defs);
                foreach (XmlNode n in d.SelectNodes("/Defs/*")) PureAssert.AreEqual("Ludeon.RimWorld.Ideology", n.Attributes["MayRequire"].Value);
                PureAssert.AreEqual(1, d.SelectNodes("/Defs/MemeGroupDef[defName='INH_CultureMemes']").Count);
                PureAssert.AreEqual(1, d.SelectNodes("/Defs/IssueDef[defName='INH_FestivalIssue']").Count);
                PureAssert.AreEqual(1, d.SelectNodes("/Defs/PreceptDef[@Name='INH_FestivalPreceptBase' and @Abstract='True']").Count);
                foreach (XmlNode n in d.SelectNodes("/Defs/PreceptDef[@ParentName]")) { PureAssert.AreEqual("INH_FestivalPreceptBase", n.Attributes["ParentName"].Value); PureAssert.AreEqual("INH_FestivalIssue", n.SelectSingleNode("issue").InnerText); }
            });
            foreach (string value in Ids)
            {
                string id = value;
                string meme = "INH_Meme_" + id, ritual = "INH_Ritual_" + id;
                runner.Add("Ideology meme unique " + id, delegate { PureAssert.AreEqual(1, Parse(defs).SelectNodes("/Defs/MemeDef[defName='" + meme + "']").Count); });
                runner.Add("Ideology meme label " + id, delegate { PureAssert.AreEqual(id, Parse(defs).SelectSingleNode("/Defs/MemeDef[defName='" + meme + "']/label").InnerText); });
                runner.Add("Ideology meme description " + id, delegate { PureAssert.IsFalse(String.IsNullOrWhiteSpace(Parse(defs).SelectSingleNode("/Defs/MemeDef[defName='" + meme + "']/description").InnerText)); });
                runner.Add("Ideology meme fields " + id, delegate { XmlNode n = Parse(defs).SelectSingleNode("/Defs/MemeDef[defName='" + meme + "']"); PureAssert.AreEqual("UI/Memes/Collectivist", n.SelectSingleNode("iconPath").InnerText); PureAssert.AreEqual("INH_CultureMemes", n.SelectSingleNode("groupDef").InnerText); PureAssert.AreEqual("1", n.SelectSingleNode("impact").InnerText); });
                runner.Add("Ideology ritual unique " + id, delegate { PureAssert.AreEqual(1, Parse(defs).SelectNodes("/Defs/PreceptDef[defName='" + ritual + "']").Count); });
                runner.Add("Ideology ritual parent " + id, delegate { PureAssert.AreEqual("INH_FestivalPreceptBase", Parse(defs).SelectSingleNode("/Defs/PreceptDef[defName='" + ritual + "']/@ParentName").Value); });
                runner.Add("Ideology ritual label " + id, delegate { PureAssert.AreEqual(id + " festival", Parse(defs).SelectSingleNode("/Defs/PreceptDef[defName='" + ritual + "']/label").InnerText); });
                runner.Add("Ideology ritual description " + id, delegate { PureAssert.IsFalse(String.IsNullOrWhiteSpace(Parse(defs).SelectSingleNode("/Defs/PreceptDef[defName='" + ritual + "']/description").InnerText)); });
                runner.Add("Ideology ritual association " + id, delegate { XmlNode n = Parse(defs).SelectSingleNode("/Defs/PreceptDef[defName='" + ritual + "']"); PureAssert.AreEqual(1, n.SelectNodes("associatedMemes/li").Count); PureAssert.AreEqual(meme, n.SelectSingleNode("associatedMemes/li").InnerText); });
                runner.Add("Ideology ritual optional " + id, delegate { PureAssert.AreEqual("true", Parse(defs).SelectSingleNode("/Defs/PreceptDef[defName='" + ritual + "']/allowOptionalRitualObligations").InnerText); });
                foreach (bool lang in new bool[] { false, true })
                {
                    bool japanese = lang;
                    runner.Add("Ideology keyed meme " + id + " " + japanese, delegate { Dictionary<string, string> k = Keys(CultureIdeologyXmlExporter.ExportKeyedXml(japanese)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(k[meme + "_Label"])); PureAssert.IsFalse(String.IsNullOrWhiteSpace(k[meme + "_Description"])); });
                    runner.Add("Ideology keyed ritual " + id + " " + japanese, delegate { Dictionary<string, string> k = Keys(CultureIdeologyXmlExporter.ExportKeyedXml(japanese)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(k[ritual + "_Label"])); PureAssert.IsFalse(String.IsNullOrWhiteSpace(k[ritual + "_Description"])); });
                    runner.Add("Ideology injected meme " + id + " " + japanese, delegate { Dictionary<string, string> k = Keys(CultureIdeologyXmlExporter.ExportDefInjectedXml(japanese, true)); PureAssert.AreEqual(Keys(CultureIdeologyXmlExporter.ExportKeyedXml(japanese))[meme + "_Label"], k[meme + ".label"]); PureAssert.AreEqual(Keys(CultureIdeologyXmlExporter.ExportKeyedXml(japanese))[meme + "_Description"], k[meme + ".description"]); });
                    runner.Add("Ideology injected ritual " + id + " " + japanese, delegate { Dictionary<string, string> k = Keys(CultureIdeologyXmlExporter.ExportDefInjectedXml(japanese, false)); PureAssert.AreEqual(Keys(CultureIdeologyXmlExporter.ExportKeyedXml(japanese))[ritual + "_Label"], k[ritual + ".label"]); PureAssert.AreEqual(Keys(CultureIdeologyXmlExporter.ExportKeyedXml(japanese))[ritual + "_Description"], k[ritual + ".description"]); });
                }
            }
            runner.Add("Ideology keyed exact language parity", delegate { Dictionary<string, string> a = Keys(en), b = Keys(ja); PureAssert.AreEqual(32, a.Count); PureAssert.AreEqual(a.Count, b.Count); foreach (string key in a.Keys) { PureAssert.IsTrue(b.ContainsKey(key)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(a[key])); PureAssert.IsFalse(String.IsNullOrWhiteSpace(b[key])); } });
            runner.Add("Ideology valid export", delegate { CultureIdeologyXmlExporter.ValidateExport(defs, en, ja); });
            foreach (bool lang in new bool[] { false, true }) foreach (bool kind in new bool[] { false, true })
            {
                bool japanese = lang, memes = kind;
                runner.Add("Ideology injected validation " + japanese + " " + memes, delegate { string x = CultureIdeologyXmlExporter.ExportDefInjectedXml(japanese, memes); PureAssert.AreEqual(16, Keys(x).Count); CultureIdeologyXmlExporter.ValidateDefInjectedXml(x, japanese, memes); });
                runner.Add("Ideology injected rejects altered " + japanese + " " + memes, delegate { string x = CultureIdeologyXmlExporter.ExportDefInjectedXml(japanese, memes); PureAssert.Throws<InvalidDataException>(delegate { CultureIdeologyXmlExporter.ValidateDefInjectedXml(x.Replace(".label>", ".changed>"), japanese, memes); }); });
            }
            runner.Add("Ideology all exports exclude Anomaly", delegate { string[] all = { defs, en, ja, CultureIdeologyXmlExporter.ExportDefInjectedXml(false, true), CultureIdeologyXmlExporter.ExportDefInjectedXml(true, true), CultureIdeologyXmlExporter.ExportDefInjectedXml(false, false), CultureIdeologyXmlExporter.ExportDefInjectedXml(true, false) }; foreach (string s in all) PureAssert.AreEqual(-1, s.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase)); });
            runner.Add("Ideology independent SHA256", delegate { PureAssert.AreEqual(IndependentDigest(), CultureIdeologyXmlExporter.ComputeDigest()); PureAssert.AreEqual(64, CultureIdeologyXmlExporter.ComputeDigest().Length); });
            runner.Add("Ideology digest deterministic", delegate { string hash = CultureIdeologyXmlExporter.ComputeDigest(); for (int i = 0; i < 5; i++) PureAssert.AreEqual(hash, CultureIdeologyXmlExporter.ComputeDigest()); });
            for (int mask = 0; mask < 16; mask++)
            {
                int captured = mask;
                runner.Add("Ideology DLC eligibility mask " + mask, delegate { List<SupportedDlcKind> dlcs = new List<SupportedDlcKind>(); for (int i = 0; i < 4; i++) if ((captured & (1 << i)) != 0) dlcs.Add((SupportedDlcKind)i); CultureIdeologyEligibility r = CultureIdeologyXmlExporter.Evaluate(dlcs, new string[] { "old", "old", "new" }); bool active = (captured & 2) != 0; PureAssert.AreEqual(active, r.IdeologyEnabled); PureAssert.AreEqual(active, r.CanUseIdeologyContent); PureAssert.AreEqual(!active, r.UseFallback); PureAssert.AreEqual("old", r.PreservedHistory[1]); PureAssert.AreEqual("new", r.PreservedHistory[2]); });
            }
            runner.Add("Ideology fallback preserves independent history across toggle", delegate { List<string> history = new List<string> { "a", "b", "a", "" }; CultureIdeologyEligibility off = CultureIdeologyXmlExporter.Evaluate(null, history); history.Clear(); CultureIdeologyEligibility on = CultureIdeologyXmlExporter.Evaluate(new SupportedDlcKind[] { SupportedDlcKind.Ideology }, off.PreservedHistory); CultureIdeologyEligibility again = CultureIdeologyXmlExporter.Evaluate(null, on.PreservedHistory); PureAssert.AreEqual(4, again.PreservedHistory.Count); PureAssert.AreEqual("b", again.PreservedHistory[1]); PureAssert.AreEqual("a", again.PreservedHistory[2]); PureAssert.AreEqual("", again.PreservedHistory[3]); PureAssert.Throws<NotSupportedException>(delegate { ((IList<string>)again.PreservedHistory).Add("x"); }); });
            runner.Add("Ideology null history", delegate { PureAssert.AreEqual(0, CultureIdeologyXmlExporter.Evaluate(null, null).PreservedHistory.Count); });
            runner.Add("Ideology invalid DLC rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { CultureIdeologyXmlExporter.Evaluate(new SupportedDlcKind[] { (SupportedDlcKind)4 }, null); }); });
            runner.Add("Ideology negative DLC rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { CultureIdeologyXmlExporter.Evaluate(new SupportedDlcKind[] { (SupportedDlcKind)(-1) }, null); }); });
            runner.Add("Ideology null history entry rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { CultureIdeologyXmlExporter.Evaluate(null, new string[] { "a", null }); }); });
            string[] mutations = { "/Defs/MemeDef", "/Defs/PreceptDef", "/Defs/MemeDef/defName", "/Defs/MemeDef/label", "/Defs/MemeDef/description", "/Defs/MemeDef/iconPath", "/Defs/MemeDef/groupDef", "/Defs/MemeDef/impact", "/Defs/PreceptDef/defName", "/Defs/PreceptDef/label", "/Defs/PreceptDef/allowOptionalRitualObligations", "/Defs/PreceptDef/associatedMemes/li" };
            foreach (string mutation in mutations)
            {
                string item = mutation;
                runner.Add("Ideology rejects removed field " + item, delegate { XmlDocument d = Parse(defs); XmlNode n = d.SelectSingleNode(item); n.ParentNode.RemoveChild(n); RejectDefs(d.OuterXml); });
                runner.Add("Ideology rejects duplicate field " + item, delegate { XmlDocument d = Parse(defs); XmlNode n = d.SelectSingleNode(item); n.ParentNode.AppendChild(n.CloneNode(true)); RejectDefs(d.OuterXml); });
            }
            runner.Add("Ideology rejects changed parent", delegate { RejectDefs(defs.Replace("INH_FestivalPreceptBase", "OtherBase")); });
            runner.Add("Ideology rejects extra node", delegate { RejectDefs(defs.Replace("</Defs>", "<Unexpected /></Defs>")); });
            runner.Add("Ideology rejects wrong root", delegate { RejectDefs(defs.Replace("<Defs>", "<Other>").Replace("</Defs>", "</Other>")); });
            runner.Add("Ideology rejects changed English", delegate { PureAssert.Throws<InvalidDataException>(delegate { CultureIdeologyXmlExporter.ValidateExport(defs, en.Replace("Starmound", "Altered"), ja); }); });
            runner.Add("Ideology rejects changed Japanese", delegate { PureAssert.Throws<InvalidDataException>(delegate { CultureIdeologyXmlExporter.ValidateExport(defs, en, ja.Replace("INH_Meme_Starmound_Label", "Altered")); }); });
            runner.Add("Ideology rejects null defs", delegate { PureAssert.Throws<ArgumentNullException>(delegate { CultureIdeologyXmlExporter.ValidateExport(null, en, ja); }); });
            runner.Add("Ideology rejects null English", delegate { PureAssert.Throws<ArgumentNullException>(delegate { CultureIdeologyXmlExporter.ValidateExport(defs, null, ja); }); });
            runner.Add("Ideology rejects null Japanese", delegate { PureAssert.Throws<ArgumentNullException>(delegate { CultureIdeologyXmlExporter.ValidateExport(defs, en, null); }); });
            runner.Add("Ideology rejects null injected", delegate { PureAssert.Throws<ArgumentNullException>(delegate { CultureIdeologyXmlExporter.ValidateDefInjectedXml(null, false, false); }); });
            runner.Add("Ideology rejects malformed XML", delegate { PureAssert.Throws<XmlException>(delegate { CultureIdeologyXmlExporter.ValidateExport("<Defs>", en, ja); }); });
            runner.Add("Ideology rejects DTD", delegate { PureAssert.Throws<XmlException>(delegate { CultureIdeologyXmlExporter.ValidateExport("<!DOCTYPE Defs [<!ENTITY x 'x'>]><Defs>&x;</Defs>", en, ja); }); });
        }
    }
}
