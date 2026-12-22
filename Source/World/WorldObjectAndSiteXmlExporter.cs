using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.World
{
    // Exports definitions only. Creating world objects, maps, quests and relics
    // requires a separate game adapter; these XML entries do not implement them.
    public static class WorldObjectAndSiteXmlExporter
    {
        private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Sites = { "AgriculturalVillage", "MiningOutpost", "TradingPost", "Waystation", "CityDistrictVisit", "RefugeeCamp", "CulturalRelayBeacon", "AncientRelicSite" };
        private static readonly string[] SiteLabels = { "agricultural village", "mining outpost", "trading post", "waystation", "city district visit", "refugee camp", "cultural relay beacon", "ancient relic site" };
        private static readonly string[] SiteLabelsJa = { "農村", "採掘前哨地", "交易所", "中継宿", "都市地区訪問", "難民キャンプ", "文化中継ビーコン", "古代遺物の遺跡" };

        private sealed class Utf8Writer : StringWriter
        { public override Encoding Encoding { get { return new UTF8Encoding(false); } } }

        private static XmlWriter CreateWriter(TextWriter output)
        { return XmlWriter.Create(output, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.Replace }); }

        private static string CityId(int nation, int tier)
        { return "INH_City_" + Nations[nation] + "_Tier" + tier.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        private static string SiteId(int index) { return "INH_" + Sites[index]; }
        private static string CityLabel(int nation, int tier, bool japanese)
        { return japanese ? CanonicalCultureNames.Get(Nations[nation].ToLowerInvariant(), true) + "の都市（段階" + tier.ToString(System.Globalization.CultureInfo.InvariantCulture) + "）" : CanonicalCultureNames.Get(Nations[nation].ToLowerInvariant(), false) + " city (tier " + tier.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")"; }
        private static string Description(string label, bool japanese)
        { return japanese ? label + "。" : "A " + label + "."; }

        public static string ExportDefsXml()
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter w = CreateWriter(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("Defs");
                    w.WriteStartElement("WorldObjectDef"); w.WriteAttributeString("Name", "INH_WorldObjectBase"); w.WriteAttributeString("ParentName", "StaticWorldObjectBase"); w.WriteAttributeString("Abstract", "True");
                    w.WriteElementString("worldObjectClass", "Settlement"); w.WriteElementString("texture", "World/WorldObjects/TribalSettlement");
                    w.WriteElementString("fullyExpandedInSpace", "true");
                    w.WriteElementString("expandingIcon", "true"); w.WriteElementString("expandingIconTexture", "World/WorldObjects/Expanding/Town"); w.WriteElementString("expandingIconPriority", "10");
                    w.WriteElementString("canHaveFaction", "true");
                    w.WriteElementString("canBePlayerHome", "true");
                    w.WriteStartElement("comps");
                    foreach (string compClass in new string[] { "WorldObjectCompProperties_Abandon", "WorldObjectCompProperties_TradeRequest", "WorldObjectCompProperties_FormCaravan", "WorldObjectCompProperties_TimedDetectionRaids", "WorldObjectCompProperties_EnterCooldown" })
                    {
                        w.WriteStartElement("li"); w.WriteAttributeString("Class", compClass); w.WriteEndElement();
                    }
                    w.WriteEndElement();
                    w.WriteEndElement();
                    for (int n = 0; n < Nations.Length; n++) for (int tier = 1; tier <= 4; tier++)
                    {
                        string label = CityLabel(n, tier, false);
                        w.WriteStartElement("WorldObjectDef"); w.WriteAttributeString("ParentName", "INH_WorldObjectBase");
                        w.WriteElementString("defName", CityId(n, tier)); w.WriteElementString("label", label);
                        w.WriteElementString("description", Description(label, false));
                        w.WriteElementString("expandingIconTexture", "World/WorldObjects/Expanding/Town");
                        w.WriteEndElement();
                    }
                    for (int i = 0; i < Sites.Length; i++)
                    {
                        bool world = i < 4;
                        w.WriteStartElement(world ? "WorldObjectDef" : "SitePartDef");
                        if (world) w.WriteAttributeString("ParentName", "INH_WorldObjectBase");
                        if (i == 7) w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Odyssey");
                        w.WriteElementString("defName", SiteId(i)); w.WriteElementString("label", SiteLabels[i]);
                        w.WriteElementString("description", Description(SiteLabels[i], false));
                        if (world) w.WriteElementString("expandingIconTexture", "World/WorldObjects/Expanding/Town");
                        else
                        {
                            w.WriteElementString("siteTexture", "World/WorldObjects/Sites/Outpost");
                            w.WriteElementString("expandingIconTexture", "World/WorldObjects/Expanding/Sites/Outpost");
                            w.WriteElementString("considerEnteringAsAttack", "false");
                        }
                        w.WriteEndElement();
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        public static string ExportKeyedXml(bool japanese)
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter w = CreateWriter(output))
                {
                    w.WriteStartDocument(); w.WriteStartElement("LanguageData");
                    for (int n = 0; n < Nations.Length; n++) for (int tier = 1; tier <= 4; tier++)
                    {
                        string label = CityLabel(n, tier, japanese); string id = CityId(n, tier);
                        w.WriteElementString(id + "_Label", label); w.WriteElementString(id + "_Description", Description(label, japanese));
                    }
                    for (int i = 0; i < Sites.Length; i++)
                    {
                        string label = japanese ? SiteLabelsJa[i] : SiteLabels[i]; string id = SiteId(i);
                        w.WriteElementString(id + "_Label", label); w.WriteElementString(id + "_Description", Description(label, japanese));
                    }
                    w.WriteEndElement(); w.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        private static XmlDocument Parse(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new InvalidDataException("Excluded DLC reference.");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 2000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            return doc;
        }

        // The contract is the complete generated catalog, not a general RimWorld schema.
        // Exact normalized documents reject missing/duplicate definitions, extra fields,
        // changed keys and any tampering, including comments and processing instructions.
        public static void Validate(string defsXml, string englishXml, string japaneseXml)
        {
            XmlDocument defs = Parse(defsXml), english = Parse(englishXml), japanese = Parse(japaneseXml);
            if (defs.OuterXml != Parse(ExportDefsXml()).OuterXml || english.OuterXml != Parse(ExportKeyedXml(false)).OuterXml || japanese.OuterXml != Parse(ExportKeyedXml(true)).OuterXml)
                throw new InvalidDataException("XML does not match the complete export catalog.");
        }

        // SHA-256 over UTF-8, with each of the three byte strings prefixed by a
        // four-byte big-endian length, in defs/English/Japanese order.
        public static string ComputeDigest(string defsXml, string englishXml, string japaneseXml)
        {
            Validate(defsXml, englishXml, japaneseXml);
            using (MemoryStream data = new MemoryStream())
            {
                string[] values = { defsXml, englishXml, japaneseXml };
                foreach (string value in values)
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(value); int length = bytes.Length;
                    data.WriteByte((byte)(length >> 24)); data.WriteByte((byte)(length >> 16)); data.WriteByte((byte)(length >> 8)); data.WriteByte((byte)length);
                    data.Write(bytes, 0, bytes.Length);
                }
                using (SHA256 hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(data.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
