using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.World
{
    // Incidents have zero base chance until a dedicated cultural worker exists.
    // Culture keys are exported in comments: they are domain metadata, not FactionDef fields.
    public static class FactionAndIncidentXmlExporter
    {
        private static readonly string[] Keys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] EventEn = { "Seasonal festival", "Technology exchange fair", "Diplomatic envoy", "Trade caravan boom", "Supply disruption", "Swarm omen", "Swarm raid pressure", "Recovery relief" };
        private static readonly string[] EventJa = { "季節祭", "技術交流市", "外交使節", "交易隊の活況", "補給の混乱", "群体の兆し", "群体の襲撃圧力", "復興支援" };
        private sealed class Utf8Writer : StringWriter { public override Encoding Encoding { get { return new UTF8Encoding(false); } } }
        private static XmlWriter Writer(TextWriter output) { return XmlWriter.Create(output, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.Replace }); }
        private static void Element(XmlWriter w, string name, string value) { w.WriteElementString(name, value); }
        private static string NationId(int i) { return "INH_Faction_" + Names[i]; }
        private const string SwarmFaction = "INH_ReductionSwarm";

        public static string ExportDefsXml()
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter w = Writer(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("Defs");
                    for (int i = 0; i < Keys.Length; i++)
                    {
                        w.WriteComment("cultureKey=" + Keys[i]);
                        w.WriteStartElement("FactionDef"); w.WriteAttributeString("ParentName", "OutlanderFactionBase");
                        Element(w, "defName", NationId(i)); Element(w, "label", Names[i]); Element(w, "techLevel", "Industrial");
                        Element(w, "permanentEnemy", "false"); Element(w, "naturalEnemy", "false");
                        Element(w, "requiredCountAtGameStart", "1"); Element(w, "maxConfigurableAtWorldCreation", "1");
                        string[] nationColors = { "(0.78, 0.68, 0.42)", "(0.36, 0.72, 0.40)", "(0.88, 0.48, 0.24)", "(0.82, 0.88, 0.96)", "(0.24, 0.72, 0.78)", "(0.92, 0.86, 0.66)" };
                        string[] coreXenos = { "INH_Xeno_Starmound", "INH_Xeno_Irontree", "INH_Xeno_Forge", "INH_Xeno_Whitecrown", "INH_Xeno_Tidering", "INH_Xeno_Skymark" };
                        string[] specXenos = { "INH_Xeno_FortressArtificer", "INH_Xeno_BioPurifier", "INH_Xeno_ThermalColossus", "INH_Xeno_CataclysmVanguard", "INH_Xeno_TideStrider", "INH_Xeno_DeepArchiveSage" };
                        w.WriteStartElement("colorSpectrum"); Element(w, "li", nationColors[i]); w.WriteEndElement();
                        w.WriteStartElement("xenotypeSet"); w.WriteAttributeString("Inherit", "False"); w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Biotech");
                        w.WriteStartElement("xenotypeChances");
                        w.WriteStartElement(coreXenos[i]); w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Biotech"); w.WriteString("900"); w.WriteEndElement();
                        w.WriteStartElement(specXenos[i]); w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Biotech"); w.WriteString("100"); w.WriteEndElement();
                        w.WriteEndElement(); w.WriteEndElement();
                        w.WriteStartElement("royalFavorLabel"); w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Royalty"); w.WriteString("honor"); w.WriteEndElement();
                        w.WriteStartElement("royalFavorIconPath"); w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Royalty"); w.WriteString("UI/Icons/RoyalFavor"); w.WriteEndElement();
                        w.WriteStartElement("royalTitleTags"); w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Royalty"); Element(w, "li", "INH_Title_" + Keys[i]); w.WriteEndElement();
                        w.WriteStartElement("royalTitleInheritanceWorkerClass"); w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Royalty"); w.WriteString("RoyalTitleInheritanceWorker"); w.WriteEndElement();
                        w.WriteStartElement("royalTitleInheritanceRelations"); w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Royalty");
                        foreach (string rel in new string[] { "Child", "Grandchild", "GreatGrandchild", "NephewOrNiece", "Spouse", "Sibling", "HalfSibling", "Cousin", "Parent", "UncleOrAunt" }) Element(w, "li", rel);
                        w.WriteEndElement();
                        Element(w, "factionIconPath", "World/WorldObjects/Expanding/Town"); Element(w, "settlementNameMaker", "NamerSettlementOutlander"); w.WriteEndElement();
                    }
                    w.WriteStartElement("FactionDef");
                    Element(w, "defName", SwarmFaction); Element(w, "label", "reduction swarm"); Element(w, "fixedName", "Reduction Swarm"); Element(w, "requiredCountAtGameStart", "1"); Element(w, "maxConfigurableAtWorldCreation", "1"); Element(w, "pawnSingular", "swarm organism"); Element(w, "pawnsPlural", "swarm organisms");
                    Element(w, "techLevel", "Animal"); Element(w, "permanentEnemy", "true"); Element(w, "naturalEnemy", "true"); Element(w, "humanlikeFaction", "false"); Element(w, "hidden", "true"); Element(w, "factionIconPath", "World/WorldObjects/Expanding/Town");
                    w.WriteStartElement("maxPawnCostPerTotalPointsCurve"); w.WriteStartElement("points");
                    Element(w, "li", "(0,35)"); Element(w, "li", "(70,50)"); Element(w, "li", "(700,100)"); Element(w, "li", "(1300,150)"); Element(w, "li", "(100000,10000)");
                    w.WriteEndElement(); w.WriteEndElement();
                    w.WriteStartElement("raidLootValueFromPointsCurve"); w.WriteStartElement("points");
                    Element(w, "li", "(35,15)"); Element(w, "li", "(100,120)"); Element(w, "li", "(1000,500)"); Element(w, "li", "(2000,800)"); Element(w, "li", "(4000,1000)");
                    w.WriteEndElement(); w.WriteEndElement();
                    w.WriteStartElement("pawnGroupMakers"); w.WriteStartElement("li"); Element(w, "kindDef", "Combat"); w.WriteStartElement("options");
                    foreach (SwarmUnitSpec unit in ReductionSwarmPlanner.CreateStandardUnits()) Element(w, unit.DefName, "1");
                    w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
                    foreach (SwarmUnitSpec unit in ReductionSwarmPlanner.CreateStandardUnits())
                    {
                        w.WriteComment("role=" + unit.Role + "; minPhase=" + unit.MinPhase + "; maxSharePercent=" + unit.MaxSharePercent.ToString(CultureInfo.InvariantCulture));
                        w.WriteStartElement("PawnKindDef"); w.WriteAttributeString("ParentName", "InsectKindBase"); Element(w, "defName", unit.DefName); Element(w, "label", unit.DisplayNameEn);
                        Element(w, "race", "Megaspider"); Element(w, "defaultFactionDef", SwarmFaction); Element(w, "combatPower", unit.CombatCost.ToString(CultureInfo.InvariantCulture));
                        w.WriteStartElement("lifeStages");
                        foreach (string size in new string[] { "1.2", "1.6", "2.5" })
                        {
                            w.WriteStartElement("li"); w.WriteStartElement("bodyGraphicData"); Element(w, "texPath", "Things/Pawn/Animal/Megaspider/Megaspider"); Element(w, "drawSize", size); Element(w, "color", "(154,125,94)"); w.WriteEndElement();
                            w.WriteStartElement("dessicatedBodyGraphicData"); Element(w, "texPath", "Things/Pawn/Animal/Megaspider/Dessicated_Megaspider"); Element(w, "drawSize", size); w.WriteEndElement(); w.WriteEndElement();
                        }
                        w.WriteEndElement(); w.WriteEndElement();
                    }
                    int index = 0;
                    foreach (CulturalEventCategory category in Enum.GetValues(typeof(CulturalEventCategory)))
                    {
                        w.WriteComment("Driven by RimWorld17CulturalIncidentWorker; baseChance stays 0 for director-controlled firing.");
                        w.WriteStartElement("IncidentDef"); w.WriteAttributeString("Name", "INH_Event_" + category);
                        Element(w, "defName", "INH_Event_" + category); Element(w, "label", EventEn[index]); Element(w, "letterLabel", EventEn[index]);
                        Element(w, "workerClass", "Inheritance.World.RimWorld17CulturalIncidentWorker");
                        Element(w, "category", category == CulturalEventCategory.SwarmRaidPressure ? "ThreatBig" : "Misc"); Element(w, "baseChance", "0");
                        Element(w, "minRefireDays", CulturalEventDirectorEngine.GetCategoryCooldownDays(category).ToString(CultureInfo.InvariantCulture));
                        w.WriteStartElement("targetTags"); Element(w, "li", "Map_PlayerHome"); w.WriteEndElement(); w.WriteEndElement(); index++;
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        public static string ExportKeyedTranslationsXml(bool japanese)
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter w = Writer(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("LanguageData");
                    for (int i = 0; i < Keys.Length; i++) Element(w, NationId(i) + "_Label", CanonicalCultureNames.Get(Keys[i], japanese));
                    Element(w, SwarmFaction + "_Label", japanese ? "還元群" : "Reduction swarm");
                    foreach (SwarmUnitSpec unit in ReductionSwarmPlanner.CreateStandardUnits()) Element(w, unit.DefName + "_Label", japanese ? unit.DisplayNameJa : unit.DisplayNameEn);
                    int index = 0;
                    foreach (CulturalEventCategory category in Enum.GetValues(typeof(CulturalEventCategory)))
                    {
                        string label = japanese ? EventJa[index] : EventEn[index];
                        Element(w, "INH_Event_" + category + "_Title", label);
                        Element(w, "INH_Event_" + category + "_Description", japanese ? label + "が発生します。" : label + " occurs."); index++;
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        private static XmlDocument Parse(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            if (P12Validation.Anomaly(xml)) throw new FormatException("Excluded content reference");
            return doc;
        }
        private static HashSet<string> TranslationKeys(XmlDocument doc)
        {
            if (doc.DocumentElement == null || doc.DocumentElement.Name != "LanguageData") throw new FormatException("Invalid translation root");
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in doc.DocumentElement.ChildNodes) if (node.NodeType == XmlNodeType.Element)
                if (!keys.Add(node.Name) || String.IsNullOrWhiteSpace(node.InnerText)) throw new FormatException("Duplicate or empty translation");
            return keys;
        }
        public static string ComputeDigest(string defs, string english, string japanese)
        {
            using (SHA256 hash = SHA256.Create())
            {
                using (MemoryStream bytes = new MemoryStream())
                using (BinaryWriter writer = new BinaryWriter(bytes, new UTF8Encoding(false)))
                {
                    foreach (string value in new string[] { defs, english, japanese }) { if (value == null) throw new ArgumentNullException("value"); byte[] data = Encoding.UTF8.GetBytes(value); writer.Write(data.Length); writer.Write(data); }
                    writer.Flush(); return BitConverter.ToString(hash.ComputeHash(bytes.ToArray())).Replace("-", "").ToLowerInvariant();
                }
            }
        }
        // Strict canonical validation rejects missing, changed, extra or reordered definitions.
        public static string Validate(string defs, string english, string japanese)
        {
            XmlDocument doc = Parse(defs), en = Parse(english), ja = Parse(japanese);
            if (doc.DocumentElement == null || doc.DocumentElement.Name != "Defs") throw new FormatException("Invalid defs root");
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode node in doc.DocumentElement.ChildNodes) if (node.NodeType == XmlNodeType.Element)
            {
                XmlNode id = node.SelectSingleNode("defName");
                if (id == null || String.IsNullOrWhiteSpace(id.InnerText) || !ids.Add(id.InnerText)) throw new FormatException("Missing or duplicate defName");
            }
            HashSet<string> enKeys = TranslationKeys(en), jaKeys = TranslationKeys(ja);
            if (!enKeys.SetEquals(jaKeys)) throw new FormatException("Translation key mismatch");
            if (defs != ExportDefsXml() || english != ExportKeyedTranslationsXml(false) || japanese != ExportKeyedTranslationsXml(true)) throw new FormatException("Export differs from canonical model catalog");
            return ComputeDigest(defs, english, japanese);
        }
    }
}
