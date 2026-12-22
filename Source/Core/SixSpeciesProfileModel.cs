using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public sealed class SpeciesProfileDefinition
    {
        public string DefName { get; private set; }
        public string CultureKey { get; private set; }
        public string DisplayNameJa { get; private set; }
        public string DisplayNameEn { get; private set; }
        public string DescriptionJa { get; private set; }
        public string DescriptionEn { get; private set; }
        public float BaseBodySize { get; private set; }
        public float BaseHealthScale { get; private set; }
        public float BaseHungerRate { get; private set; }
        public float CarryCapacityKg { get; private set; }
        public float MoveSpeed { get; private set; }
        public float MinComfortTempC { get; private set; }
        public float MaxComfortTempC { get; private set; }
        public int LifespanYears { get; private set; }
        public int AdultAgeYears { get; private set; }
        public float AdultDrawScale { get; private set; }
        public float ChildDrawScale { get; private set; }
        public float HeadOffsetY { get; private set; }
        public bool CanUseStandardBed { get; private set; }
        public bool CanUseStandardWorkbench { get; private set; }
        public bool CanUseStandardMedicalBed { get; private set; }
        public bool RequiresAquaticMap { get; private set; }
        public bool OnlyHaveRaceRestrictedGenes { get; private set; }
        public bool UseExclusiveWeaponOrApparelList { get; private set; }
        public ReadOnlyCollection<string> BaselineEffectTags { get; private set; }
        public ReadOnlyCollection<string> BlacklistedGeneDefs { get; private set; }
        public ReadOnlyCollection<string> WhitelistedGeneDefs { get; private set; }
        public ReadOnlyCollection<string> BaselineEndoGeneDefs { get; private set; }

        public SpeciesProfileDefinition(string defName, string cultureKey, string displayNameJa, string displayNameEn,
            string descriptionJa, string descriptionEn, float baseBodySize, float baseHealthScale, float baseHungerRate,
            float carryCapacityKg, float moveSpeed, float minComfortTempC, float maxComfortTempC, int lifespanYears,
            int adultAgeYears, float adultDrawScale, float childDrawScale, float headOffsetY, bool canUseStandardBed,
            bool canUseStandardWorkbench, bool canUseStandardMedicalBed, bool requiresAquaticMap,
            bool onlyHaveRaceRestrictedGenes, bool useExclusiveWeaponOrApparelList, IEnumerable<string> baselineEffectTags,
            IEnumerable<string> blacklistedGeneDefs, IEnumerable<string> whitelistedGeneDefs, IEnumerable<string> baselineEndoGeneDefs)
        {
            DefName = defName; CultureKey = cultureKey; DisplayNameJa = displayNameJa; DisplayNameEn = displayNameEn;
            DescriptionJa = descriptionJa; DescriptionEn = descriptionEn; BaseBodySize = baseBodySize;
            BaseHealthScale = baseHealthScale; BaseHungerRate = baseHungerRate; CarryCapacityKg = carryCapacityKg;
            MoveSpeed = moveSpeed; MinComfortTempC = minComfortTempC; MaxComfortTempC = maxComfortTempC;
            LifespanYears = lifespanYears; AdultAgeYears = adultAgeYears; AdultDrawScale = adultDrawScale;
            ChildDrawScale = childDrawScale; HeadOffsetY = headOffsetY; CanUseStandardBed = canUseStandardBed;
            CanUseStandardWorkbench = canUseStandardWorkbench; CanUseStandardMedicalBed = canUseStandardMedicalBed;
            RequiresAquaticMap = requiresAquaticMap; OnlyHaveRaceRestrictedGenes = onlyHaveRaceRestrictedGenes;
            UseExclusiveWeaponOrApparelList = useExclusiveWeaponOrApparelList;
            BaselineEffectTags = Copy(baselineEffectTags); BlacklistedGeneDefs = Copy(blacklistedGeneDefs);
            WhitelistedGeneDefs = Copy(whitelistedGeneDefs); BaselineEndoGeneDefs = Copy(baselineEndoGeneDefs);
        }
        private static ReadOnlyCollection<string> Copy(IEnumerable<string> values)
        { return new List<string>(values ?? new string[0]).AsReadOnly(); }
        public SpeciesGeneConstraint ToGeneConstraint()
        { return new SpeciesGeneConstraint(DefName, BaselineEffectTags, BlacklistedGeneDefs, WhitelistedGeneDefs); }
    }

    public static class InheritanceSixSpeciesCatalog
    {
        public static ReadOnlyCollection<SpeciesProfileDefinition> CreateStandardSix()
        {
            var result = new List<SpeciesProfileDefinition>();
            result.Add(Make("Starmound", "星墓の継承者", "Starmound heir", 1.35f, 1.3f, 1.3f, 85f, 4.1f, -10f, 38f, 1.28f, "frame_large_carry", "StoneSense"));
            result.Add(Make("Irontree", "鉄樹の民", "Irontree folk", 1f, 1f, 1f, 50f, 4.6f, -10f, 38f, 1f, "skin_symbiotic", "RootSense"));
            result.Add(Make("Forge", "炉の氏族", "Forge clan", 1.2f, 1.15f, 1.2f, 75f, 4.3f, -5f, 52f, 1.16f, "metabolic_heat", "HeatSense"));
            result.Add(Make("Whitecrown", "白冠の獣侯", "Whitecrown beastlord", 1.08f, 1.05f, 1.1f, 55f, 5.1f, -25f, 30f, 1.08f, "metabolic_cold", "KeenSenses"));
            result.Add(Make("Tidering", "潮環の民", "Tidering folk", 1f, 1f, 1f, 50f, 4.6f, -8f, 38f, 1f, "skin_salt", "AmphibiousBalance"));
            result.Add(Make("Skymark", "空標の民", "Skymark folk", .92f, .85f, 1f, 38f, 5.5f, -8f, 38f, .94f, "frame_light", "MotionSenses"));
            return result.AsReadOnly();
        }
        private static SpeciesProfileDefinition Make(string name, string ja, string en, float size, float health, float hunger,
            float carry, float speed, float min, float max, float draw, string tag, string gene)
        {
            return new SpeciesProfileDefinition("INH_Species_" + name, name.ToLowerInvariant(), ja, en,
                ja + "の生体と生活の基礎。", "Biological and living baseline for " + en + ".", size, health, hunger,
                carry, speed, min, max, 100, 18, draw, .65f, 0f, true, true, true, false, false, false,
                new string[] { tag }, null, null, new string[] { "INH_Gene_" + name + "_" + gene + "_Base" });
        }
    }

    public sealed class SpeciesAuditItem
    {
        public string DefName { get; private set; }
        public string CultureKey { get; private set; }
        public ReadOnlyCollection<PawnGeneEntry> ActiveBaselineGenes { get; private set; }
        public ReadOnlyCollection<PawnGeneEntry> SuppressedBaselineGenes { get; private set; }
        public ReadOnlyCollection<string> DoubleCountedBaselineGenes { get; private set; }
        public int EffectiveMetabolicEfficiency { get; private set; }
        public float FoodConsumptionMultiplier { get; private set; }
        public float DailyFoodFactorCombined { get; private set; }
        public ReadOnlyCollection<string> Violations { get; private set; }
        internal SpeciesAuditItem(SpeciesProfileDefinition p, ResolvedGeneState state, List<string> violations)
        {
            DefName = p.DefName; CultureKey = p.CultureKey; ActiveBaselineGenes = state.ActiveGenes;
            SuppressedBaselineGenes = state.SuppressedGenes; DoubleCountedBaselineGenes = state.DoubleCountedGeneDefs;
            EffectiveMetabolicEfficiency = state.EffectiveMetabolicEfficiency; FoodConsumptionMultiplier = state.FoodConsumptionMultiplier;
            DailyFoodFactorCombined = p.BaseHungerRate * FoodConsumptionMultiplier; Violations = new List<string>(violations).AsReadOnly();
        }
    }
    public sealed class SixSpeciesAuditReport
    {
        public ReadOnlyCollection<SpeciesAuditItem> Items { get; private set; }
        public bool AllPassed { get; private set; }
        public ReadOnlyCollection<string> GlobalViolations { get; private set; }
        internal SixSpeciesAuditReport(List<SpeciesAuditItem> items, List<string> global)
        {
            Items = new List<SpeciesAuditItem>(items).AsReadOnly(); GlobalViolations = new List<string>(global).AsReadOnly();
            AllPassed = global.Count == 0;
            foreach (SpeciesAuditItem item in items) if (item.Violations.Count != 0) AllPassed = false;
        }
    }
    public static class SixSpeciesCompatibilityAuditor
    {
        private static readonly string[] Fields = { "DefName", "CultureKey", "DisplayNameJa", "DisplayNameEn", "DescriptionJa", "DescriptionEn", "BaseBodySize", "BaseHealthScale", "BaseHungerRate", "CarryCapacityKg", "MoveSpeed", "MinComfortTempC", "MaxComfortTempC", "LifespanYears", "AdultAgeYears", "AdultDrawScale", "ChildDrawScale", "HeadOffsetY", "CanUseStandardBed", "CanUseStandardWorkbench", "CanUseStandardMedicalBed", "RequiresAquaticMap", "OnlyHaveRaceRestrictedGenes", "UseExclusiveWeaponOrApparelList", "BaselineEffectTags", "BlacklistedGeneDefs", "WhitelistedGeneDefs", "BaselineEndoGeneDefs" };
        private static readonly HashSet<string> Cultures = new HashSet<string>(new string[] { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" }, StringComparer.Ordinal);
        private static bool Range(float v, float min, float max) { return !float.IsNaN(v) && !float.IsInfinity(v) && v >= min && v <= max; }
        private static List<string> Validate(SpeciesProfileDefinition p)
        {
            var v = new List<string>();
            if (string.IsNullOrWhiteSpace(p.DefName) || !p.DefName.StartsWith("INH_Species_", StringComparison.Ordinal) || p.DefName.Length == 12) v.Add("InvalidDefName");
            if (!Cultures.Contains(p.CultureKey)) v.Add("InvalidCultureKey");
            if (string.IsNullOrWhiteSpace(p.DisplayNameJa) || string.IsNullOrWhiteSpace(p.DisplayNameEn) || string.IsNullOrWhiteSpace(p.DescriptionJa) || string.IsNullOrWhiteSpace(p.DescriptionEn)) v.Add("MissingText");
            if (!Range(p.BaseBodySize, .5f, 2f) || !Range(p.BaseHealthScale, .5f, 2.5f) || !Range(p.BaseHungerRate, .5f, 2.5f) || !Range(p.CarryCapacityKg, 15f, 120f) || !Range(p.MoveSpeed, 2.5f, 7f) || !Range(p.MinComfortTempC, -60f, 30f) || !Range(p.MaxComfortTempC, -60f, 80f) || p.MaxComfortTempC <= p.MinComfortTempC || p.LifespanYears < 30 || p.LifespanYears > 300 || p.AdultAgeYears < 12 || p.AdultAgeYears > 30 || p.AdultAgeYears >= p.LifespanYears || !Range(p.AdultDrawScale, .75f, 1.5f) || !Range(p.ChildDrawScale, .4f, 1.1f) || p.ChildDrawScale >= p.AdultDrawScale || !Range(p.HeadOffsetY, -.2f, .3f)) v.Add("InvalidPhysicalRange");
            if (!p.CanUseStandardBed) v.Add("StandardBedUnavailable");
            if (!p.CanUseStandardWorkbench) v.Add("StandardWorkbenchUnavailable");
            if (!p.CanUseStandardMedicalBed) v.Add("StandardMedicalBedUnavailable");
            if (p.RequiresAquaticMap) v.Add("AquaticMapRequired");
            if (p.OnlyHaveRaceRestrictedGenes) v.Add("RaceRestrictedGenesOnly");
            if (p.UseExclusiveWeaponOrApparelList) v.Add("ExclusiveEquipmentList");
            foreach (string name in p.BlacklistedGeneDefs) if (p.WhitelistedGeneDefs.Contains(name)) v.Add("GeneListOverlap:" + name);
            foreach (ReadOnlyCollection<string> list in new ReadOnlyCollection<string>[] { p.BaselineEffectTags, p.BlacklistedGeneDefs, p.WhitelistedGeneDefs, p.BaselineEndoGeneDefs })
                foreach (string s in list) if (string.IsNullOrWhiteSpace(s)) v.Add("EmptyListEntry");
            return v;
        }
        public static SixSpeciesAuditReport Audit(IEnumerable<SpeciesProfileDefinition> species, GeneLibraryEngine geneEngine)
        {
            if (species == null) throw new ArgumentNullException("species");
            if (geneEngine == null) throw new ArgumentNullException("geneEngine");
            var list = new List<SpeciesProfileDefinition>(species);
            if (list.Count == 0) throw new ArgumentException("Species cannot be empty.", "species");
            var items = new List<SpeciesAuditItem>(); var global = new List<string>();
            var names = new HashSet<string>(StringComparer.Ordinal); var cultures = new HashSet<string>(StringComparer.Ordinal);
            foreach (SpeciesProfileDefinition p in list)
            {
                if (p == null) throw new ArgumentException("Null species.", "species");
                var violations = Validate(p);
                if (!names.Add(p.DefName)) global.Add("DuplicateDefName:" + p.DefName);
                if (!cultures.Add(p.CultureKey)) global.Add("DuplicateCultureKey:" + p.CultureKey);
                var entries = new List<PawnGeneEntry>(); var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (string name in p.BaselineEndoGeneDefs)
                {
                    if (!seen.Add(name)) { violations.Add("DuplicateBaselineGene:" + name); continue; }
                    GeneDefinition gene = geneEngine.GetDefinition(name);
                    if (gene == null) { violations.Add("UnknownBaselineGene:" + name); continue; }
                    if (gene.Tier != GeneTier.Base) violations.Add("NonBaseBaselineGene:" + name);
                    entries.Add(new PawnGeneEntry(name, GeneLayer.Endo));
                }
                SpeciesGeneConstraint constraint = null;
                try { constraint = p.ToGeneConstraint(); }
                catch (ArgumentException)
                {
                    violations.Add("InvalidGeneConstraint");
                    var validTags = new List<string>();
                    foreach (string tag in p.BaselineEffectTags) if (!string.IsNullOrWhiteSpace(tag)) validTags.Add(tag);
                    constraint = new SpeciesGeneConstraint("audit", validTags);
                }
                ResolvedGeneState state = geneEngine.Evaluate(entries, constraint);
                if (state.SuppressedGenes.Count > 0) violations.Add("SuppressedBaselineGenes");
                if (state.DoubleCountedGeneDefs.Count > 0) violations.Add("DoubleCountedBaselineGenes");
                if (state.ExceedsMetabolicFloor) violations.Add("MetabolicFloorExceeded");
                items.Add(new SpeciesAuditItem(p, state, violations));
            }
            return new SixSpeciesAuditReport(items, global);
        }
        private static string ElementName(string field) { return char.ToLowerInvariant(field[0]) + field.Substring(1); }
        private static string Scalar(object value)
        {
            if (value is float) return XmlConvert.ToString((float)value);
            if (value is int) return XmlConvert.ToString((int)value);
            if (value is bool) return XmlConvert.ToString((bool)value);
            return (string)value;
        }
        public static string ExportSpeciesProfilesXml(IEnumerable<SpeciesProfileDefinition> species, GeneLibraryEngine geneEngine)
        {
            if (species == null) throw new ArgumentNullException("species");
            var list = new List<SpeciesProfileDefinition>(species);
            if (!Audit(list, geneEngine).AllPassed) throw new InvalidOperationException("Species audit failed.");
            list.Sort(delegate(SpeciesProfileDefinition a, SpeciesProfileDefinition b) { return StringComparer.Ordinal.Compare(a.DefName, b.DefName); });
            using (var stream = new MemoryStream())
            {
                var settings = new XmlWriterSettings(); settings.Encoding = new UTF8Encoding(false); settings.Indent = true; settings.NewLineChars = "\n"; settings.NewLineHandling = NewLineHandling.None;
                using (XmlWriter writer = XmlWriter.Create(stream, settings))
                {
                    writer.WriteStartDocument(); writer.WriteStartElement("InheritanceSpeciesProfiles");
                    writer.WriteElementString("format", "1"); writer.WriteElementString("speciesCount", XmlConvert.ToString(list.Count));
                    foreach (SpeciesProfileDefinition p in list)
                    {
                        writer.WriteStartElement("species");
                        foreach (string field in Fields)
                        {
                            object value = typeof(SpeciesProfileDefinition).GetProperty(field).GetValue(p, null);
                            var values = value as ReadOnlyCollection<string>;
                            if (values == null) writer.WriteElementString(ElementName(field), Scalar(value));
                            else { writer.WriteStartElement(ElementName(field)); foreach (string s in values) writer.WriteElementString("li", s); writer.WriteEndElement(); }
                        }
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement(); writer.WriteEndDocument();
                }
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }
        private static void Element(XmlElement e, string name)
        { if (e == null || e.Name != name || e.NamespaceURI.Length != 0 || e.HasAttributes) throw new FormatException("Invalid element: " + name); }
        private static List<XmlElement> Children(XmlElement parent)
        {
            var result = new List<XmlElement>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child != null) result.Add(child);
                else if (node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Unexpected XML content.");
            }
            return result;
        }
        private static string TextValue(XmlElement e)
        {
            if (e.HasAttributes) throw new FormatException("Attributes are forbidden.");
            foreach (XmlNode n in e.ChildNodes) if (n.NodeType != XmlNodeType.Text && n.NodeType != XmlNodeType.CDATA && n.NodeType != XmlNodeType.Whitespace && n.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Invalid scalar.");
            return e.InnerText;
        }
        public static ReadOnlyCollection<string> VerifySpeciesProfilesXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            var settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            var doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            Element(doc.DocumentElement, "InheritanceSpeciesProfiles");
            var root = Children(doc.DocumentElement);
            if (root.Count < 3) throw new FormatException("Missing root elements.");
            Element(root[0], "format"); if (TextValue(root[0]) != "1") throw new FormatException("Unsupported format.");
            Element(root[1], "speciesCount"); int count = XmlConvert.ToInt32(TextValue(root[1]));
            if (count <= 0 || count != root.Count - 2) throw new FormatException("Species count mismatch.");
            var result = new List<string>(); var names = new HashSet<string>(StringComparer.Ordinal); var cultures = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 2; i < root.Count; i++)
            {
                Element(root[i], "species"); var fields = Children(root[i]);
                if (fields.Count != Fields.Length) throw new FormatException("Missing or extra species field.");
                var args = new object[Fields.Length];
                for (int j = 0; j < Fields.Length; j++)
                {
                    Element(fields[j], ElementName(Fields[j]));
                    if (j >= 24)
                    {
                        var values = new List<string>();
                        foreach (XmlElement e in Children(fields[j])) { Element(e, "li"); string s = TextValue(e); if (string.IsNullOrWhiteSpace(s)) throw new FormatException("Empty list entry."); values.Add(s); }
                        args[j] = values;
                    }
                    else if (j == 13 || j == 14) args[j] = XmlConvert.ToInt32(TextValue(fields[j]));
                    else if ((j >= 6 && j <= 12) || (j >= 15 && j <= 17)) args[j] = XmlConvert.ToSingle(TextValue(fields[j]));
                    else if (j >= 18) args[j] = XmlConvert.ToBoolean(TextValue(fields[j]));
                    else args[j] = TextValue(fields[j]);
                }
                var p = (SpeciesProfileDefinition)Activator.CreateInstance(typeof(SpeciesProfileDefinition), args);
                if (Validate(p).Count != 0 || !names.Add(p.DefName) || !cultures.Add(p.CultureKey)) throw new FormatException("Invalid or duplicate species.");
                result.Add(p.DefName);
            }
            return result.AsReadOnly();
        }
    }
}
