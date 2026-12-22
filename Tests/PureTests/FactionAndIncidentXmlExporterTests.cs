using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class FactionAndIncidentXmlExporterTests
    {
        private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static string Defs() { return FactionAndIncidentXmlExporter.ExportDefsXml(); }
        private static string En() { return FactionAndIncidentXmlExporter.ExportKeyedTranslationsXml(false); }
        private static string Ja() { return FactionAndIncidentXmlExporter.ExportKeyedTranslationsXml(true); }
        private static XmlDocument Parse(string xml)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
        }
        private static XmlNode Find(string kind, string id)
        { return Parse(Defs()).SelectSingleNode("/Defs/" + kind + "[defName='" + id + "']"); }
        private static string Field(XmlNode node, string field) { return node.SelectSingleNode(field).InnerText; }
        private static Dictionary<string, string> Translations(string xml)
        {
            XmlDocument doc = Parse(xml); PureAssert.AreEqual("LanguageData", doc.DocumentElement.Name);
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (XmlNode n in doc.DocumentElement.ChildNodes) if (n.NodeType == XmlNodeType.Element) { PureAssert.IsFalse(String.IsNullOrWhiteSpace(n.InnerText)); result.Add(n.Name, n.InnerText); }
            return result;
        }
        private static string IndependentDigest(string defs, string en, string ja)
        {
            using (MemoryStream stream = new MemoryStream()) using (BinaryWriter writer = new BinaryWriter(stream, new UTF8Encoding(false))) using (SHA256 sha = SHA256.Create())
            {
                foreach (string s in new string[] { defs, en, ja }) { byte[] b = Encoding.UTF8.GetBytes(s); writer.Write(b.Length); writer.Write(b); }
                writer.Flush(); return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }
        private static string ReplaceFirst(string input, string oldValue, string newValue)
        { int i = input.IndexOf(oldValue, StringComparison.Ordinal); if (i < 0) throw new Exception("Mutation target missing: " + oldValue); return input.Substring(0, i) + newValue + input.Substring(i + oldValue.Length); }
        private static void Reject(string defs, string en, string ja)
        { PureAssert.Throws<FormatException>(delegate { FactionAndIncidentXmlExporter.Validate(defs, en, ja); }); }
        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("Faction XML counts and unique ids", delegate {
                XmlDocument d = Parse(Defs()); PureAssert.AreEqual("Defs", d.DocumentElement.Name);
                PureAssert.AreEqual(7, d.SelectNodes("/Defs/FactionDef").Count); PureAssert.AreEqual(5, d.SelectNodes("/Defs/PawnKindDef").Count); PureAssert.AreEqual(8, d.SelectNodes("/Defs/IncidentDef").Count);
                HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal); foreach (XmlNode n in d.SelectNodes("/Defs/*")) PureAssert.IsTrue(ids.Add(Field(n, "defName"))); PureAssert.AreEqual(20, ids.Count);
            });
            for (int i = 0; i < Names.Length; i++)
            {
                string name = Names[i], culture = Cultures[i], id = "INH_Faction_" + name;
                WorldBaselineNation nation = new WorldBaselineNation(id, "generation_" + culture, culture, name, "capital_" + culture);
                runner.Add("Faction nation identity " + name, delegate { XmlNode n = Find("FactionDef", nation.NationId); PureAssert.IsNotNull(n); PureAssert.AreEqual(nation.Name, Field(n, "label")); });
                runner.Add("Faction nation culture metadata " + name, delegate { PureAssert.IsTrue(Defs().Contains("<!--cultureKey=" + nation.CultureKey + "-->")); });
                runner.Add("Faction nation parent " + name, delegate { PureAssert.AreEqual("OutlanderFactionBase", Find("FactionDef", id).Attributes["ParentName"].Value); });
                runner.Add("Faction nation technology " + name, delegate { PureAssert.AreEqual("Industrial", Field(Find("FactionDef", id), "techLevel")); });
                runner.Add("Faction nation enemy flags " + name, delegate { XmlNode n = Find("FactionDef", id); PureAssert.AreEqual("false", Field(n, "permanentEnemy")); PureAssert.AreEqual("false", Field(n, "naturalEnemy")); });
                runner.Add("Faction nation settlement " + name, delegate { XmlNode n = Find("FactionDef", id); PureAssert.AreEqual("NamerSettlementOutlander", Field(n, "settlementNameMaker")); PureAssert.AreEqual("World/WorldObjects/Expanding/Town", Field(n, "factionIconPath")); });
                runner.Add("Faction nation royal title " + name, delegate { XmlNode n = Find("FactionDef", id); PureAssert.AreEqual("INH_Title_" + culture, Field(n, "royalTitleTags/li")); });
            }
            runner.Add("Swarm faction flags", delegate { XmlNode n = Find("FactionDef", "INH_ReductionSwarm"); PureAssert.IsNotNull(n); PureAssert.IsNull(n.Attributes["ParentName"]); PureAssert.IsFalse(String.IsNullOrEmpty(Field(n, "factionIconPath"))); foreach (string field in new string[] { "permanentEnemy", "naturalEnemy", "hidden" }) PureAssert.AreEqual("true", Field(n, field)); PureAssert.AreEqual("false", Field(n, "humanlikeFaction")); PureAssert.AreEqual("Animal", Field(n, "techLevel")); });
            runner.Add("Swarm role coverage", delegate { HashSet<SwarmUnitRole> roles = new HashSet<SwarmUnitRole>(); foreach (SwarmUnitSpec u in ReductionSwarmPlanner.CreateStandardUnits()) PureAssert.IsTrue(roles.Add(u.Role)); PureAssert.AreEqual(Enum.GetValues(typeof(SwarmUnitRole)).Length, roles.Count); });
            foreach (SwarmUnitSpec item in ReductionSwarmPlanner.CreateStandardUnits())
            {
                SwarmUnitSpec u = item;
                runner.Add("Swarm pawn identity " + u.Role, delegate { PureAssert.AreEqual(u.DefName, Field(Find("PawnKindDef", u.DefName), "defName")); });
                runner.Add("Swarm pawn label " + u.Role, delegate { PureAssert.AreEqual(u.DisplayNameEn, Field(Find("PawnKindDef", u.DefName), "label")); });
                runner.Add("Swarm pawn combat " + u.Role, delegate { PureAssert.AreEqual(u.CombatCost.ToString(CultureInfo.InvariantCulture), Field(Find("PawnKindDef", u.DefName), "combatPower")); });
                runner.Add("Swarm pawn faction and race " + u.Role, delegate { XmlNode n = Find("PawnKindDef", u.DefName); PureAssert.AreEqual("INH_ReductionSwarm", Field(n, "defaultFactionDef")); PureAssert.AreEqual("Megaspider", Field(n, "race")); });
                runner.Add("Swarm pawn Megaspider life stages " + u.Role, delegate { XmlNode n = Find("PawnKindDef", u.DefName); PureAssert.AreEqual("InsectKindBase", n.Attributes["ParentName"].Value); XmlNodeList stages = n.SelectNodes("lifeStages/li"); PureAssert.AreEqual(3, stages.Count); string[] sizes = { "1.2", "1.6", "2.5" }; for (int i = 0; i < sizes.Length; i++) { PureAssert.AreEqual("Things/Pawn/Animal/Megaspider/Megaspider", Field(stages[i], "bodyGraphicData/texPath")); PureAssert.AreEqual("Things/Pawn/Animal/Megaspider/Dessicated_Megaspider", Field(stages[i], "dessicatedBodyGraphicData/texPath")); PureAssert.AreEqual(sizes[i], Field(stages[i], "bodyGraphicData/drawSize")); } });
                runner.Add("Swarm pawn option " + u.Role, delegate { PureAssert.AreEqual("1", Field(Find("FactionDef", "INH_ReductionSwarm"), "pawnGroupMakers/li/options/" + u.DefName)); });
                runner.Add("Swarm role phase metadata " + u.Role, delegate { PureAssert.IsTrue(Defs().Contains("<!--role=" + u.Role + "; minPhase=" + u.MinPhase + "; maxSharePercent=" + u.MaxSharePercent.ToString(CultureInfo.InvariantCulture) + "-->")); });
                runner.Add("Swarm translated labels " + u.Role, delegate { PureAssert.AreEqual(u.DisplayNameEn, Translations(En())[u.DefName + "_Label"]); PureAssert.AreEqual(u.DisplayNameJa, Translations(Ja())[u.DefName + "_Label"]); });
            }
            foreach (CulturalEventCategory value in Enum.GetValues(typeof(CulturalEventCategory)))
            {
                CulturalEventCategory c = value; string id = "INH_Event_" + c;
                runner.Add("Incident identity " + c, delegate { XmlNode n = Find("IncidentDef", id); PureAssert.AreEqual(id, n.Attributes["Name"].Value); PureAssert.IsNull(n.Attributes["Abstract"]); PureAssert.AreEqual("Inheritance.World.RimWorld17CulturalIncidentWorker", Field(n, "workerClass")); PureAssert.IsNull(n.SelectSingleNode("questScriptDef")); PureAssert.IsNull(n.SelectSingleNode("pawnKind")); });
                runner.Add("Incident cooldown " + c, delegate { PureAssert.AreEqual(CulturalEventDirectorEngine.GetCategoryCooldownDays(c).ToString(CultureInfo.InvariantCulture), Field(Find("IncidentDef", id), "minRefireDays")); });
                runner.Add("Incident inactive chance " + c, delegate { PureAssert.AreEqual("0", Field(Find("IncidentDef", id), "baseChance")); });
                runner.Add("Incident category " + c, delegate { PureAssert.AreEqual(c == CulturalEventCategory.SwarmRaidPressure ? "ThreatBig" : "Misc", Field(Find("IncidentDef", id), "category")); });
                runner.Add("Incident target " + c, delegate { PureAssert.AreEqual("Map_PlayerHome", Field(Find("IncidentDef", id), "targetTags/li")); });
                runner.Add("Incident label " + c, delegate { XmlNode n = Find("IncidentDef", id); PureAssert.AreEqual(Translations(En())[id + "_Title"], Field(n, "label")); PureAssert.AreEqual(Field(n, "label"), Field(n, "letterLabel")); });
            }
            HashSet<string> expected = new HashSet<string>(StringComparer.Ordinal);
            foreach (string name in Names) expected.Add("INH_Faction_" + name + "_Label"); expected.Add("INH_ReductionSwarm_Label");
            foreach (SwarmUnitSpec u in ReductionSwarmPlanner.CreateStandardUnits()) expected.Add(u.DefName + "_Label");
            foreach (CulturalEventCategory c in Enum.GetValues(typeof(CulturalEventCategory))) { expected.Add("INH_Event_" + c + "_Title"); expected.Add("INH_Event_" + c + "_Description"); }
            runner.Add("Faction exact translation parity", delegate { Dictionary<string, string> a = Translations(En()), b = Translations(Ja()); PureAssert.AreEqual(28, expected.Count); PureAssert.IsTrue(expected.SetEquals(a.Keys)); PureAssert.IsTrue(expected.SetEquals(b.Keys)); });
            foreach (string keyValue in expected) { string key = keyValue; runner.Add("Faction translation present both languages " + key, delegate { PureAssert.IsFalse(String.IsNullOrWhiteSpace(Translations(En())[key])); PureAssert.IsFalse(String.IsNullOrWhiteSpace(Translations(Ja())[key])); }); }
            runner.Add("Faction canonical Japanese swarm glossary", delegate { PureAssert.AreEqual("還元群", Translations(Ja())["INH_ReductionSwarm_Label"]); PureAssert.AreEqual(-1, Ja().IndexOf("還元群体", StringComparison.Ordinal)); });
            runner.Add("Faction exports exclude Anomaly", delegate { foreach (string xml in new string[] { Defs(), En(), Ja() }) foreach (string bad in new string[] { "Anomaly", "HoraxCult", "Entities" }) PureAssert.IsTrue(xml.IndexOf(bad, StringComparison.OrdinalIgnoreCase) < 0); });
            runner.Add("Faction digest independent and deterministic", delegate { string d = Defs(), e = En(), j = Ja(); string digest = IndependentDigest(d, e, j); PureAssert.AreEqual(64, digest.Length); PureAssert.AreEqual(digest, FactionAndIncidentXmlExporter.ComputeDigest(d, e, j)); PureAssert.AreEqual(digest, FactionAndIncidentXmlExporter.Validate(d, e, j)); PureAssert.AreEqual(digest, FactionAndIncidentXmlExporter.ComputeDigest(Defs(), En(), Ja())); });
            runner.Add("Faction digest sensitive to input boundaries", delegate { PureAssert.AreNotEqual(FactionAndIncidentXmlExporter.ComputeDigest("ab", "c", ""), FactionAndIncidentXmlExporter.ComputeDigest("a", "bc", "")); });
            runner.Add("Faction rejects duplicate defName", delegate { Reject(ReplaceFirst(Defs(), "<defName>INH_Faction_Irontree</defName>", "<defName>INH_Faction_Starmound</defName>"), En(), Ja()); });
            foreach (SwarmUnitSpec item in ReductionSwarmPlanner.CreateStandardUnits()) { SwarmUnitSpec u = item; runner.Add("Faction rejects missing swarm role " + u.Role, delegate { string xml = Defs(); int id = xml.IndexOf("<defName>" + u.DefName + "</defName>", StringComparison.Ordinal); int start = xml.LastIndexOf("<PawnKindDef ", id, StringComparison.Ordinal); int end = xml.IndexOf("</PawnKindDef>", id, StringComparison.Ordinal) + "</PawnKindDef>".Length; PureAssert.IsTrue(id >= 0 && start >= 0 && end > id); Reject(xml.Remove(start, end - start), En(), Ja()); }); }
            foreach (string invalid in new string[] { "-1", "1", "NaN" }) { string v = invalid; runner.Add("Faction rejects invalid chance " + v, delegate { Reject(ReplaceFirst(Defs(), "<baseChance>0</baseChance>", "<baseChance>" + v + "</baseChance>"), En(), Ja()); }); }
            foreach (string invalid in new string[] { "-1", "0", "NaN" }) { string v = invalid; runner.Add("Faction rejects invalid cooldown " + v, delegate { string old = Field(Find("IncidentDef", "INH_Event_SeasonalFestival"), "minRefireDays"); Reject(ReplaceFirst(Defs(), "<minRefireDays>" + old + "</minRefireDays>", "<minRefireDays>" + v + "</minRefireDays>"), En(), Ja()); }); }
            foreach (string bad in new string[] { "Anomaly", "HoraxCult", "Entities" }) { string b = bad; runner.Add("Faction rejects excluded reference " + b, delegate { Reject(Defs().Replace("</Defs>", "<!--" + b + "--></Defs>"), En(), Ja()); }); }
            runner.Add("Faction rejects translation mismatch", delegate { Reject(Defs(), En().Replace("INH_Faction_Starmound_Label", "INH_Faction_Extra_Label"), Ja()); });
            runner.Add("Faction rejects duplicate translation", delegate { Reject(Defs(), En().Replace("</LanguageData>", "<INH_Faction_Starmound_Label>x</INH_Faction_Starmound_Label></LanguageData>"), Ja()); });
            runner.Add("Faction rejects empty translation", delegate { XmlDocument d = Parse(Ja()); d.DocumentElement.FirstChild.InnerText = " "; Reject(Defs(), En(), d.OuterXml); });
            foreach (int index in new int[] { 0, 1, 2 }) { int i = index; runner.Add("Faction rejects DTD document " + i, delegate { string[] docs = { Defs(), En(), Ja() }; docs[i] = "<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///secret'>]><x>&e;</x>"; PureAssert.Throws<XmlException>(delegate { FactionAndIncidentXmlExporter.Validate(docs[0], docs[1], docs[2]); }); }); }
        }
    }
}
