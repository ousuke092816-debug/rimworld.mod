using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum CultureContentKind { Architecture = 0, Weapon = 1, Apparel = 2, TradeGood = 3 }
    public enum TechTierLevel { Early = 1, Mid = 2, High = 3 }

    public sealed class MaterialCostEntry
    {
        public string MaterialDefName { get; private set; }
        public int Count { get; private set; }
        public MaterialCostEntry(string materialDefName, int count)
        {
            MaterialDefName = materialDefName;
            Count = count;
        }
    }

    public sealed class CultureContentItem
    {
        public string DefName { get; private set; }
        public string CultureKey { get; private set; }
        public string PackId { get; private set; }
        public CultureContentKind Kind { get; private set; }
        public TechTierLevel Tier { get; private set; }
        public string LabelJa { get; private set; }
        public string LabelEn { get; private set; }
        public string DescriptionJa { get; private set; }
        public string DescriptionEn { get; private set; }
        public string TranslationKeyPrefix { get; private set; }
        public int MarketValueSilver { get; private set; }
        public int WorkToMake { get; private set; }
        public int HitPoints { get; private set; }
        public float MassKg { get; private set; }
        public string RequiredResearchId { get; private set; }
        public string WorkbenchTag { get; private set; }
        public ReadOnlyCollection<MaterialCostEntry> Costs { get; private set; }
        public string StrengthTag { get; private set; }
        public string TradeoffTag { get; private set; }
        public string BodyCompatibilityNote { get; private set; }
        public bool AllowTradePurchase { get; private set; }
        public bool RequiresHarOrSpecies { get { return false; } }

        public CultureContentItem(string defName, string cultureKey, string packId, CultureContentKind kind,
            TechTierLevel tier, string labelJa, string labelEn, string descriptionJa, string descriptionEn,
            string translationKeyPrefix, int marketValueSilver, int workToMake, int hitPoints, float massKg,
            string requiredResearchId, string workbenchTag, IEnumerable<MaterialCostEntry> costs,
            string strengthTag, string tradeoffTag, bool allowTradePurchase, string bodyCompatibilityNote = null)
        {
            DefName = defName; CultureKey = cultureKey; PackId = packId; Kind = kind; Tier = tier;
            LabelJa = labelJa; LabelEn = labelEn; DescriptionJa = descriptionJa; DescriptionEn = descriptionEn;
            TranslationKeyPrefix = translationKeyPrefix; MarketValueSilver = marketValueSilver;
            WorkToMake = workToMake; HitPoints = hitPoints; MassKg = massKg;
            RequiredResearchId = requiredResearchId; WorkbenchTag = workbenchTag;
            Costs = costs == null ? null : new ReadOnlyCollection<MaterialCostEntry>(new List<MaterialCostEntry>(costs));
            StrengthTag = strengthTag; TradeoffTag = tradeoffTag; AllowTradePurchase = allowTradePurchase;
            BodyCompatibilityNote = bodyCompatibilityNote;
        }
    }

    public sealed class CultureContentCatalogueEngine
    {
        private readonly ReadOnlyCollection<CultureContentItem> items;
        public ReadOnlyCollection<CultureContentItem> AllItems { get { return items; } }
        public CultureContentCatalogueEngine(IEnumerable<CultureContentItem> items)
        {
            if (items == null) throw new ArgumentNullException("items");
            List<CultureContentItem> copy = new List<CultureContentItem>(items);
            ValidateCatalogue(copy);
            this.items = copy.AsReadOnly();
        }
        private static bool Token(string value)
        {
            if (String.IsNullOrEmpty(value)) return false;
            if (!((value[0] >= 'A' && value[0] <= 'Z') || (value[0] >= 'a' && value[0] <= 'z') || value[0] == '_')) return false;
            foreach (char c in value) if (!(c >= 'A' && c <= 'Z') && !(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '_') return false;
            return true;
        }
        private static bool Text(string value) { return !String.IsNullOrWhiteSpace(value); }
        private static bool TagText(string value)
        {
            if (!Text(value)) return false;
            foreach (char c in value) if (Char.IsControl(c)) return false;
            return true;
        }
        public static void ValidateCatalogue(IEnumerable<CultureContentItem> items)
        {
            if (items == null) throw new ArgumentNullException("items");
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            bool any = false;
            foreach (CultureContentItem item in items)
            {
                any = true;
                if (item == null) throw new ArgumentException("Null catalogue item.");
                string prefix;
                switch (item.Kind)
                {
                    case CultureContentKind.Architecture: prefix = "INH_Arch_"; break;
                    case CultureContentKind.Weapon: prefix = "INH_Wep_"; break;
                    case CultureContentKind.Apparel: prefix = "INH_App_"; break;
                    case CultureContentKind.TradeGood: prefix = "INH_Good_"; break;
                    default: throw new ArgumentException("Invalid kind.");
                }
                if (!Token(item.DefName) || !item.DefName.StartsWith(prefix, StringComparison.Ordinal) || item.DefName.Length == prefix.Length || !names.Add(item.DefName)) throw new ArgumentException("Invalid or duplicate DefName.");
                if (item.CultureKey != "starmound" && item.CultureKey != "irontree" && item.CultureKey != "forge" && item.CultureKey != "whitecrown" && item.CultureKey != "tidering" && item.CultureKey != "skymark") throw new ArgumentException("Invalid culture.");
                if (item.PackId != "inheritance." + (item.Kind == CultureContentKind.Architecture ? "architecture." : "arsenal.") + item.CultureKey) throw new ArgumentException("Invalid pack.");
                if (item.Tier != TechTierLevel.Early && item.Tier != TechTierLevel.Mid && item.Tier != TechTierLevel.High) throw new ArgumentException("Invalid tier.");
                if (!Text(item.LabelJa) || !Text(item.LabelEn) || !Text(item.DescriptionJa) || !Text(item.DescriptionEn) || !TagText(item.StrengthTag) || !TagText(item.TradeoffTag)) throw new ArgumentException("Missing text.");
                if (item.TranslationKeyPrefix != "INH_Item_" + item.DefName || !keys.Add(item.TranslationKeyPrefix)) throw new ArgumentException("Invalid or duplicate translation prefix.");
                if (item.MarketValueSilver <= 0 || item.WorkToMake <= 0 || item.HitPoints <= 0 || item.MassKg <= 0 || Single.IsNaN(item.MassKg) || Single.IsInfinity(item.MassKg)) throw new ArgumentException("Invalid numeric value.");
                if (!Token(item.RequiredResearchId) || !Token(item.WorkbenchTag) || item.RequiresHarOrSpecies) throw new ArgumentException("Invalid requirements.");
                if (item.Costs == null || item.Costs.Count == 0) throw new ArgumentException("Missing costs.");
                HashSet<string> materials = new HashSet<string>(StringComparer.Ordinal);
                foreach (MaterialCostEntry cost in item.Costs)
                    if (cost == null || !Token(cost.MaterialDefName) || cost.Count <= 0 || !materials.Add(cost.MaterialDefName)) throw new ArgumentException("Invalid cost.");
            }
            if (!any) throw new ArgumentException("Empty catalogue.");
        }
        public CultureContentItem GetByDefName(string defName) { return items.FirstOrDefault(x => String.Equals(x.DefName, defName, StringComparison.Ordinal)); }
        public ReadOnlyCollection<CultureContentItem> GetByCulture(string cultureKey) { return items.Where(x => String.Equals(x.CultureKey, cultureKey, StringComparison.Ordinal)).ToList().AsReadOnly(); }
        public ReadOnlyCollection<CultureContentItem> GetByPack(string packId) { return items.Where(x => String.Equals(x.PackId, packId, StringComparison.Ordinal)).ToList().AsReadOnly(); }
        public ReadOnlyCollection<CultureContentItem> GetByKind(CultureContentKind kind) { return items.Where(x => x.Kind == kind).ToList().AsReadOnly(); }
        public ReadOnlyCollection<CultureContentItem> GetTradableItems(IEnumerable<string> activePacks)
        {
            if (activePacks == null) throw new ArgumentNullException("activePacks");
            HashSet<string> active = new HashSet<string>(activePacks, StringComparer.Ordinal);
            return items.Where(x => x.AllowTradePurchase && active.Contains(x.PackId)).ToList().AsReadOnly();
        }
    }

    public static class CultureContentXmlExporter
    {
        private sealed class Utf8StringWriter : StringWriter
        {
            public override Encoding Encoding { get { return new UTF8Encoding(false); } }
        }
        private static List<CultureContentItem> Sorted(IEnumerable<CultureContentItem> items)
        {
            if (items == null) throw new ArgumentNullException("items");
            List<CultureContentItem> result = new List<CultureContentItem>(items);
            CultureContentCatalogueEngine.ValidateCatalogue(result);
            result.Sort((a, b) => StringComparer.Ordinal.Compare(a.DefName, b.DefName));
            return result;
        }
        private static XmlWriter NewWriter(StringWriter output)
        {
            return XmlWriter.Create(output, new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false), NewLineChars = "\n", NewLineHandling = NewLineHandling.Entitize });
        }
        private static string CommentText(string value) { return value.Replace("--", "- -").TrimEnd('-') + " "; }
        private static bool IsRangedWeapon(string defName)
        {
            return defName.IndexOf("Gun", StringComparison.Ordinal) >= 0 ||
                   defName.IndexOf("Blowgun", StringComparison.Ordinal) >= 0 ||
                   defName.IndexOf("Shotgun", StringComparison.Ordinal) >= 0 ||
                   defName.IndexOf("Bow", StringComparison.Ordinal) >= 0 ||
                   defName.IndexOf("WaterJet", StringComparison.Ordinal) >= 0 ||
                   defName.IndexOf("Rifle", StringComparison.Ordinal) >= 0;
        }
        private static bool IsBluntWeapon(string defName)
        {
            return defName.IndexOf("Hammer", StringComparison.Ordinal) >= 0 ||
                   defName.IndexOf("Maul", StringComparison.Ordinal) >= 0;
        }
        private static bool IsImpassableStructure(string defName)
        {
            return defName.IndexOf("Wall", StringComparison.Ordinal) >= 0 ||
                   defName.IndexOf("Seawall", StringComparison.Ordinal) >= 0 ||
                   defName.IndexOf("Fence", StringComparison.Ordinal) >= 0;
        }
        private static bool IsHeadgear(string defName)
        {
            return defName.IndexOf("Helm", StringComparison.Ordinal) >= 0 ||
                   defName.IndexOf("Hood", StringComparison.Ordinal) >= 0 ||
                   defName.IndexOf("Mask", StringComparison.Ordinal) >= 0 ||
                   defName.IndexOf("Goggles", StringComparison.Ordinal) >= 0;
        }
        private static bool IsFootwear(string defName)
        {
            return defName.IndexOf("Boots", StringComparison.Ordinal) >= 0;
        }
        private static string ParentNameFor(CultureContentItem item)
        {
            if (item.Kind == CultureContentKind.Architecture) return "BuildingBase";
            if (item.Kind == CultureContentKind.Weapon)
            {
                if (IsRangedWeapon(item.DefName)) return "BaseHumanMakeableGun";
                return IsBluntWeapon(item.DefName) ? "BaseMeleeWeapon_Blunt_Quality" : "BaseMeleeWeapon_Sharp_Quality";
            }
            if (item.Kind == CultureContentKind.Apparel) return "ApparelMakeableBase";
            return "ResourceBase";
        }
        private static string FallbackTexPathFor(CultureContentItem item)
        {
            if (item.Kind == CultureContentKind.Architecture) return "Things/Building/Misc/DropBeacon";
            if (item.Kind == CultureContentKind.Weapon) return IsRangedWeapon(item.DefName) ? "Things/Item/Equipment/WeaponRanged/BoltActionRifle" : "Things/Item/Equipment/WeaponMelee/Club";
            if (item.Kind == CultureContentKind.Apparel) return "Things/Pawn/Humanlike/Apparel/Duster/Duster";
            return "Things/Item/Resource/ComponentIndustrial";
        }
        private static string FallbackGraphicClassFor(CultureContentItem item)
        {
            return item.Kind == CultureContentKind.TradeGood ? "Graphic_StackCount" : "Graphic_Single";
        }
        public static string ExportThingDefsXml(IEnumerable<CultureContentItem> items, string cultureFilter = null, CultureContentKind? kindFilter = null)
        {
            List<CultureContentItem> selected = Sorted(items).Where(x => (cultureFilter == null || x.CultureKey == cultureFilter) && (!kindFilter.HasValue || x.Kind == kindFilter.Value)).ToList();
            if (selected.Count == 0) throw new InvalidOperationException("No items match the filters.");
            using (Utf8StringWriter output = new Utf8StringWriter())
            {
                using (XmlWriter writer = NewWriter(output))
                {
                    writer.WriteStartDocument(); writer.WriteStartElement("Defs");
                    foreach (CultureContentItem item in selected)
                    {
                        writer.WriteComment(CommentText("Culture: " + item.CultureKey + "; Strength: " + item.StrengthTag + "; Tradeoff: " + item.TradeoffTag + "; Research: " + item.RequiredResearchId + "; Workbench: " + item.WorkbenchTag + "; Body: " + item.BodyCompatibilityNote));
                        writer.WriteStartElement("ThingDef");
                        writer.WriteAttributeString("ParentName", ParentNameFor(item));
                        writer.WriteElementString("defName", item.DefName); writer.WriteElementString("label", item.LabelEn); writer.WriteElementString("description", item.DescriptionEn);
                        writer.WriteStartElement("graphicData");
                        writer.WriteElementString("texPath", FallbackTexPathFor(item));
                        writer.WriteElementString("graphicClass", FallbackGraphicClassFor(item));
                        writer.WriteEndElement();
                        writer.WriteStartElement("statBases");
                        writer.WriteElementString("MaxHitPoints", item.HitPoints.ToString(CultureInfo.InvariantCulture));
                        writer.WriteElementString("WorkToMake", item.WorkToMake.ToString(CultureInfo.InvariantCulture));
                        writer.WriteElementString("Mass", item.MassKg.ToString("R", CultureInfo.InvariantCulture));
                        writer.WriteElementString("MarketValue", item.MarketValueSilver.ToString(CultureInfo.InvariantCulture));
                        if (item.Kind == CultureContentKind.Apparel)
                        {
                            bool heavy = item.DefName.IndexOf("Armor", StringComparison.Ordinal) >= 0 || item.DefName.IndexOf("Helm", StringComparison.Ordinal) >= 0;
                            writer.WriteElementString("ArmorRating_Sharp", heavy ? "0.65" : "0.28");
                            writer.WriteElementString("ArmorRating_Blunt", heavy ? "0.35" : "0.18");
                            writer.WriteElementString("Insulation_Cold", "8");
                            writer.WriteElementString("Insulation_Heat", "6");
                        }
                        writer.WriteEndElement(); writer.WriteStartElement("costList");
                        foreach (MaterialCostEntry cost in item.Costs) writer.WriteElementString(cost.MaterialDefName, cost.Count.ToString(CultureInfo.InvariantCulture));
                        writer.WriteEndElement();
                        if (item.Kind == CultureContentKind.Architecture)
                        {
                            bool wallLike = IsImpassableStructure(item.DefName);
                            bool woodPrimary = item.Costs.Count > 0 && item.Costs[0].MaterialDefName == "WoodLog";
                            writer.WriteElementString("altitudeLayer", "Building");
                            writer.WriteElementString("passability", wallLike ? "Impassable" : "PassThroughOnly");
                            if (wallLike) writer.WriteElementString("fillPercent", "1");
                            writer.WriteElementString("designationCategory", "Structure");
                            writer.WriteElementString("size", "(1,1)");
                            writer.WriteElementString("constructEffect", woodPrimary ? "ConstructWood" : "ConstructMetal");
                        }
                        else if (item.Kind == CultureContentKind.Weapon)
                        {
                            writer.WriteStartElement("weaponTags");
                            writer.WriteElementString("li", "INH_Weapon_" + item.CultureKey);
                            writer.WriteEndElement();
                            if (IsRangedWeapon(item.DefName))
                            {
                                writer.WriteStartElement("verbs"); writer.WriteStartElement("li");
                                writer.WriteElementString("verbClass", "Verb_Shoot");
                                writer.WriteElementString("hasStandardCommand", "true");
                                writer.WriteElementString("defaultProjectile", "Bullet_BoltActionRifle");
                                writer.WriteElementString("warmupTime", "1.4");
                                writer.WriteElementString("range", "28");
                                writer.WriteElementString("soundCast", "Shot_BoltActionRifle");
                                writer.WriteEndElement(); writer.WriteEndElement();
                            }
                            writer.WriteStartElement("tools");
                            writer.WriteStartElement("li");
                            writer.WriteElementString("label", "handle");
                            writer.WriteStartElement("capacities"); writer.WriteElementString("li", "Blunt"); writer.WriteEndElement();
                            writer.WriteElementString("power", "9"); writer.WriteElementString("cooldownTime", "2");
                            writer.WriteEndElement();
                            writer.WriteStartElement("li");
                            writer.WriteElementString("label", IsBluntWeapon(item.DefName) ? "head" : "edge");
                            writer.WriteStartElement("capacities"); writer.WriteElementString("li", IsBluntWeapon(item.DefName) ? "Blunt" : "Cut"); writer.WriteEndElement();
                            writer.WriteElementString("power", IsRangedWeapon(item.DefName) ? "9" : "18"); writer.WriteElementString("cooldownTime", "2.1");
                            writer.WriteEndElement(); writer.WriteEndElement();
                        }
                        else if (item.Kind == CultureContentKind.Apparel)
                        {
                            writer.WriteStartElement("apparel");
                            writer.WriteStartElement("bodyPartGroups");
                            if (IsHeadgear(item.DefName)) { writer.WriteElementString("li", "FullHead"); }
                            else if (IsFootwear(item.DefName)) { writer.WriteElementString("li", "Feet"); }
                            else { writer.WriteElementString("li", "Torso"); writer.WriteElementString("li", "Shoulders"); }
                            writer.WriteEndElement();
                            writer.WriteStartElement("layers");
                            writer.WriteElementString("li", IsHeadgear(item.DefName) ? "Overhead" : IsFootwear(item.DefName) ? "OnSkin" : "Shell");
                            writer.WriteEndElement();
                            writer.WriteStartElement("tags"); writer.WriteElementString("li", "INH_Apparel_" + item.CultureKey); writer.WriteEndElement();
                            writer.WriteEndElement();
                        }
                        else
                        {
                            writer.WriteElementString("stackLimit", "75");
                            writer.WriteStartElement("thingCategories"); writer.WriteElementString("li", "Manufactured"); writer.WriteEndElement();
                        }
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement(); writer.WriteEndDocument();
                }
                return output.ToString();
            }
        }
        public static string ExportKeyedTranslationsXml(IEnumerable<CultureContentItem> items, bool japanese)
        {
            List<CultureContentItem> sorted = Sorted(items);
            using (Utf8StringWriter output = new Utf8StringWriter())
            {
                using (XmlWriter writer = NewWriter(output))
                {
                    writer.WriteStartDocument(); writer.WriteStartElement("LanguageData");
                    foreach (CultureContentItem item in sorted)
                    {
                        writer.WriteElementString(item.TranslationKeyPrefix + "_Label", japanese ? item.LabelJa : item.LabelEn);
                        writer.WriteElementString(item.TranslationKeyPrefix + "_Description", japanese ? item.DescriptionJa : item.DescriptionEn);
                    }
                    writer.WriteEndElement(); writer.WriteEndDocument();
                }
                return output.ToString();
            }
        }
        public static int VerifyExportedXmlWellFormed(string xml, string expectedRootName)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(expectedRootName)) throw new ArgumentException("Missing root name.");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            HashSet<string> children = new HashSet<string>(StringComparer.Ordinal);
            int count = 0;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings))
            {
                document.Load(reader);
            }
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != expectedRootName || root.NamespaceURI.Length != 0) throw new XmlException("Unexpected root.");
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null) continue;
                count++;
                if (expectedRootName == "Defs" && element.Name == "ThingDef" && element.NamespaceURI.Length == 0)
                {
                    string defName = null;
                    foreach (XmlNode field in element.ChildNodes)
                    {
                        if (field.NodeType == XmlNodeType.Element && field.Name == "defName")
                        {
                            if (defName != null) throw new XmlException("Duplicate defName field.");
                            defName = field.InnerText;
                        }
                    }
                    if (String.IsNullOrWhiteSpace(defName) || !children.Add(defName)) throw new XmlException("Missing or duplicate defName.");
                }
                else if (!children.Add(element.Name)) throw new XmlException("Duplicate child element.");
            }
            return count;
        }
    }

    public static class SixCultureContentCatalogue
    {
        public static ReadOnlyCollection<CultureContentItem> CreateStandard60()
        {
            List<CultureContentItem> items = new List<CultureContentItem>();
            AddStandard(items);
            CultureContentCatalogueEngine.ValidateCatalogue(items);
            return items.AsReadOnly();
        }
        private static void AddCulture(List<CultureContentItem> items, string culture, string[] rows)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                string[] p = rows[i].Split('|');
                CultureContentKind kind = i < 4 ? CultureContentKind.Architecture : i < 6 ? CultureContentKind.Weapon : i < 8 ? CultureContentKind.Apparel : CultureContentKind.TradeGood;
                string prefix = kind == CultureContentKind.Architecture ? "INH_Arch_" : kind == CultureContentKind.Weapon ? "INH_Wep_" : kind == CultureContentKind.Apparel ? "INH_App_" : "INH_Good_";
                string def = prefix + p[0];
                string body = kind == CultureContentKind.Apparel ? "Check body parts and fit; large bodies and horns may need adjustment." : kind == CultureContentKind.Weapon ? "Check manipulation and grip for the user's body." : "Usable by humans; verify access for different body sizes.";
                int tier = i % 3 + 1;
                string descJa = p[1] + "。" + p[3] + "。代償：" + p[4] + "。" + (kind == CultureContentKind.Apparel ? "装着部位と体格を確認し、合わない場合は別装備を使用する。" : "人間も利用できる。") ;
                string descEn = p[2] + ". " + p[5] + ". Tradeoff: " + p[6] + ". " + body;
                items.Add(new CultureContentItem(def, culture, "inheritance." + (kind == CultureContentKind.Architecture ? "architecture." : "arsenal.") + culture,
                    kind, (TechTierLevel)tier, p[1], p[2], descJa, descEn, "INH_Item_" + def,
                    100 * tier + i * 15, 500 * tier + i * 40, 80 + 40 * tier, 1.5f * tier + i,
                    "INH_Research_" + culture, kind == CultureContentKind.Architecture ? "Construction" : "Crafting",
                    new MaterialCostEntry[] { new MaterialCostEntry(p[7], 10 * tier + i) }, p[5], p[6], true, body));
            }
        }
        private static void AddStandard(List<CultureContentItem> items)
        {
            AddCulture(items, "starmound", new string[] {
                "StarmoundSteleWall|石碑防壁|stele wall|厚い石碑で防ぐ|施工に時間がかかる|thick stone cover|slow construction|BlocksGranite",
                "StarmoundArchive|記録保管庫|record archive|記録を保管する|広い設置場所が必要|sheltered records|large footprint|Steel",
                "StarmoundRepairBench|積層修繕台|layered repair bench|層ごとの修繕を支える|重く移設しにくい|layered repair support|heavy to relocate|Steel",
                "StarmoundAnchorLamp|重力アンカー灯|gravity anchor lamp|拠点の目印となる|高価な部品を要する|visible settlement marker|costly components|ComponentIndustrial",
                "StarmoundHammer|重碑ハンマー|heavy stele hammer|強い一撃を狙う|振りが遅い|powerful strikes|slow swings|Steel",
                "StarmoundEchoGun|反響投石銃|echo stone launcher|堅い投射物を放つ|装填が遅い|hard projectile|slow reload|Steel",
                "StarmoundArmor|鉱層重鎧|strata heavy armor|厚い装甲を備える|重量が大きい|heavy protection|high weight|Plasteel",
                "StarmoundMantle|記録官マント|archivist mantle|記録官を防寒する|重装甲には及ばない|warmth for record keepers|limited armor|Cloth",
                "StarmoundTablet|積層石板|layered stone tablet|記録を長期保存する|運搬が重い|durable record medium|heavy transport|BlocksGranite",
                "StarmoundSalt|保存用鉱塩|preserving mineral salt|保存に役立つ鉱塩|食材そのものではない|preserving mineral|not a food supply|Steel" });
            AddCulture(items, "irontree", new string[] {
                "IrontreeGreenhouse|共生温室|symbiotic greenhouse|共生栽培を支える|維持に手間がかかる|sheltered cultivation|maintenance effort|WoodLog",
                "IrontreeFence|根網防柵|root lattice fence|根網で通路を守る|火に弱い|root lattice cover|vulnerable to fire|WoodLog",
                "IrontreeBed|菌糸治療床|mycelial treatment bed|治療の場を整える|清潔な管理が必要|treatment support|requires clean upkeep|WoodLog",
                "IrontreeVat|樹液発酵槽|sap fermentation vat|樹液の加工を支える|発酵に時間がかかる|sap processing|slow fermentation|Steel",
                "IrontreeSpear|棘樹槍|thornwood spear|間合いを保つ|狭い場所では扱いにくい|reach|awkward in tight spaces|WoodLog",
                "IrontreeBlowgun|胞子吹矢|spore blowgun|静かな遠距離攻撃を狙う|威力が低い|quiet ranged attacks|low impact|WoodLog",
                "IrontreeCoat|樹皮外套|bark coat|自然素材で身を守る|厚い金属鎧より防御が低い|natural covering|limited armor|WoodLog",
                "IrontreeHood|菌糸防毒頭巾|mycelial filter hood|顔を覆う|視界を妨げやすい|filtered face covering|restricted vision|Cloth",
                "IrontreeSap|精製樹液|refined sap|加工素材となる|高熱に弱い|processed organic material|heat sensitive|WoodLog",
                "IrontreeFungus|乾燥共生菌塊|dried symbiotic fungus|菌を保存しやすい|湿気に弱い|portable fungal culture|moisture sensitive|WoodLog" });
            AddCulture(items, "forge", new string[] {
                "ForgeFurnace|高熱溶鉱炉|high heat smelter|高熱加工を支える|燃料負担が大きい|high heat processing|high fuel burden|Steel",
                "ForgeShieldWall|耐熱遮蔽壁|heat shield wall|熱源から遮る|重く設置に手間がかかる|heat shielding|heavy construction|Steel",
                "ForgeAnvil|重鍛造作業台|heavy forging bench|重い鍛造を支える|移設しにくい|heavy forging support|difficult relocation|Steel",
                "ForgeGenerator|排熱発電炉|waste heat generator|排熱の利用を狙う|整備が必要|waste heat recovery|maintenance burden|ComponentIndustrial",
                "ForgeMaul|焼鉄大槌|fire iron maul|強い打撃を与える|攻撃が遅い|strong impact|slow attack|Steel",
                "ForgeShotgun|熔滓散弾銃|slag shotgun|近距離で弾を広げる|遠距離に不向き|close range spread|poor long range|Steel",
                "ForgeArmor|耐熱鍛冶鎧|heat resistant smith armor|熱作業を守る|重く動きにくい|heat work protection|heavy and restrictive|Steel",
                "ForgeMask|防塵溶接面|dustproof welding mask|顔を作業粉塵から守る|視界が狭い|face protection|restricted vision|Steel",
                "ForgeIron|高純度鍛鉄塊|purified wrought iron ingot|鍛造素材となる|重い|forging stock|heavy|Steel",
                "ForgeCeramic|耐熱セラミック板|heat resistant ceramic plate|熱を遮る素材となる|衝撃で割れやすい|thermal insulation|brittle under impact|BlocksGranite" });
            AddCulture(items, "whitecrown", new string[] {
                "WhitecrownWatchtower|街道見張り台|road watchtower|街道を見張る|建設資材が多い|road observation|material intensive|WoodLog",
                "WhitecrownTable|獣侯議事卓|beast lord council table|協議の場を設ける|場所を取る|meeting space|large footprint|WoodLog",
                "WhitecrownRack|毛皮乾燥架|fur drying rack|毛皮の乾燥を支える|天候に左右される|fur drying|weather exposure|WoodLog",
                "WhitecrownFloor|護衛宿舎床|guard lodge floor|護衛の宿舎を整える|資材を消費する|guard lodging|material cost|WoodLog",
                "WhitecrownSpear|角刃長槍|horn blade pike|長い間合いを取る|近接時に取り回しが悪い|long reach|awkward at close quarters|Steel",
                "WhitecrownBow|長弓連射機構|repeating longbow mechanism|連続射撃を支える|複雑な整備が必要|repeated shots|complex maintenance|Steel",
                "WhitecrownCoat|白毛皮防寒外套|white fur winter coat|寒さを防ぐ|暑さに弱い|cold protection|heat discomfort|Cloth",
                "WhitecrownHelm|角飾兜|horn adorned helm|頭を守る|角や頭部の形に調整が必要|head protection|fit around horns|Steel",
                "WhitecrownTextile|上質獣毛織物|fine beast wool textile|保温に適した織物|水濡れの管理が必要|insulating textile|needs dry storage|Cloth",
                "WhitecrownMeat|保存燻製肉包|preserved smoked meat pack|携帯しやすく保存する|加工に時間がかかる|portable preserved meat|processing time|Meat_Muffalo" });
            AddCulture(items, "tidering", new string[] {
                "TideringPurifier|塩水浄化槽|brine purification tank|塩水処理を支える|設備の清掃が必要|brine processing|cleaning burden|Steel",
                "TideringSeawall|防潮堤防壁|tidal barrier wall|沿岸の遮蔽を担う|資材が重い|coastal barrier|heavy materials|BlocksGranite",
                "TideringBasin|干満蓄水盤|tidal storage basin|水の蓄積を支える|広い場所が必要|water storage|large footprint|Steel",
                "TideringRack|沿岸乾燥棚|coastal drying rack|沿岸産物の乾燥を支える|湿天に弱い|coastal drying|weather dependent|WoodLog",
                "TideringHarpoon|潮刃銛|tide blade harpoon|間合いを活かす|接近戦で扱いにくい|reach|awkward close handling|Steel",
                "TideringWaterJet|高圧水噴射器|high pressure water jet|水流を集中する|補給と整備の負担がある|focused water stream|supply and maintenance burden|ComponentIndustrial",
                "TideringCoat|撥水膜外套|water repellent membrane coat|濡れを抑える|火に弱い|water shedding|vulnerable to fire|Cloth",
                "TideringBoots|耐塩作業靴|salt resistant work boots|塩分から足を守る|足部の形に調整が必要|salt resistant footwear|foot fit required|Cloth",
                "TideringSalt|精製海塩結晶|refined sea salt crystals|保存向けの塩|湿気に弱い|preserving salt|moisture sensitive|Steel",
                "TideringMembrane|防水膜布|waterproof membrane cloth|水を通しにくい布|熱に弱い|water resistant fabric|heat sensitive|Cloth" });
            AddCulture(items, "skymark", new string[] {
                "SkymarkTower|高地観測塔|highland observation tower|遠方を観測する|建設に資材を要する|distant observation|construction cost|Steel",
                "SkymarkSignal|風向通信柱|wind signal mast|風向と通信の目印となる|風雨にさらされる|wind and signal marker|weather exposure|Steel",
                "SkymarkFrame|軽量滑空架|lightweight glider frame|滑空機材を支える|強い衝撃に弱い|lightweight glider support|fragile under impact|Steel",
                "SkymarkBench|精密整備台|precision maintenance bench|精密機材を整備する|高価な部品を使う|precision maintenance|costly components|ComponentIndustrial",
                "SkymarkRifle|長距離精密銃|long range precision rifle|遠距離を狙う|近距離では扱いにくい|long range accuracy|poor close handling|Steel",
                "SkymarkSword|軽量信号剣|light signal sword|携行と合図に適する|重装甲に不向き|lightweight signaling|limited against armor|Steel",
                "SkymarkCoat|防風軽量外套|light windproof coat|風を防ぎ軽い|重装甲には及ばない|light wind protection|limited armor|Cloth",
                "SkymarkGoggles|聴覚保護ゴーグル|hearing protection goggles|目と耳を保護する|視界と音の把握を制限する|eye and hearing protection|reduced awareness|Steel",
                "SkymarkLens|精密光学レンズ|precision optical lens|観測機器に使う|衝撃で割れやすい|precision optics|fragile|Steel",
                "SkymarkFrameGood|軽量合金フレーム|light alloy frame|軽い構造材となる|重い衝撃に弱い|light structural material|limited impact resistance|Steel" });
        }
    }
}
