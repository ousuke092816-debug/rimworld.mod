using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Paths are production targets, not a claim that the artwork exists.
    public sealed class SpeciesAppearanceAsset
    {
        public string Gender { get; private set; }
        public string Part { get; private set; }
        public string Direction { get; private set; }
        public string TexturePath { get; private set; }
        public SpeciesAppearanceAsset(string gender, string part, string direction, string texturePath)
        { Gender = gender; Part = part; Direction = direction; TexturePath = texturePath; }
    }

    public sealed class SpeciesAppearanceEntry
    {
        public SpeciesProfileDefinition Profile { get; private set; }
        public string ConceptId { get; private set; }
        public string ConceptPath { get; private set; }
        public string BodyTypeMale { get; private set; }
        public string BodyTypeFemale { get; private set; }
        public string HeadTypeMale { get; private set; }
        public string HeadTypeFemale { get; private set; }
        public string HairRule { get; private set; }
        public string SkinRule { get; private set; }
        public string ColorChannelRule { get; private set; }
        public ReadOnlyCollection<SpeciesAppearanceAsset> Assets { get; private set; }
        public SpeciesAppearanceEntry(SpeciesProfileDefinition profile, string conceptId, string conceptPath,
            string bodyTypeMale, string bodyTypeFemale, string headTypeMale, string headTypeFemale,
            string hairRule, string skinRule, string colorChannelRule, IEnumerable<SpeciesAppearanceAsset> assets)
        {
            if (profile == null) throw new ArgumentNullException("profile");
            if (assets == null) throw new ArgumentNullException("assets");
            Profile = profile; ConceptId = conceptId; ConceptPath = conceptPath;
            BodyTypeMale = bodyTypeMale; BodyTypeFemale = bodyTypeFemale;
            HeadTypeMale = headTypeMale; HeadTypeFemale = headTypeFemale;
            HairRule = hairRule; SkinRule = skinRule; ColorChannelRule = colorChannelRule;
            Assets = new List<SpeciesAppearanceAsset>(assets).AsReadOnly();
        }
    }

    public static class SpeciesAppearanceManifestExporter
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Concepts = { "M1-Stargrave-male-female.png", "M2-Ironwood-male-female.png", "M3-Hearth-male-female-corrected.png", "M4-Whitecrown-male-female.png", "M5-Tidering-male-female.png", "M6-Skymarker-male-female.png" };
        private static readonly string[] Traits = { "mineral skin and veins", "bark and symbiotic growth", "dark protective skin", "horns ears and fur", "membranes and gill-like forms", "folded ears and temple ridges" };
        private static readonly string[] Genders = { "Male", "Female" };
        private static readonly string[] Parts = { "Body", "Head" };
        private static readonly string[] Directions = { "south", "east", "north" };

        public static ReadOnlyCollection<SpeciesAppearanceEntry> CreateStandardManifest()
        {
            var result = new List<SpeciesAppearanceEntry>();
            var profiles = InheritanceSixSpeciesCatalog.CreateStandardSix();
            for (int i = 0; i < Cultures.Length; i++)
            {
                SpeciesProfileDefinition profile = null;
                foreach (SpeciesProfileDefinition p in profiles) if (p.CultureKey == Cultures[i]) profile = p;
                var assets = new List<SpeciesAppearanceAsset>();
                foreach (string gender in Genders) foreach (string part in Parts) foreach (string direction in Directions)
                    assets.Add(new SpeciesAppearanceAsset(gender, part, direction,
                        "Inheritance/Species/" + Cultures[i] + "/" + part + "/" + gender + (part == "Head" ? "_AverageNormal" : "") + "_" + direction));
                result.Add(new SpeciesAppearanceEntry(profile, "M" + (i + 1), "Art/Concepts/Species-v10-stronger/" + Concepts[i],
                    "Male", "Female", "Male_AverageNormal", "Female_AverageNormal",
                    "Unrestricted; concept hairstyles are examples.", Traits[i] + "; colors remain subject to artwork.",
                    "Use normal skin and hair channels; no fixed palette.", assets));
            }
            return result.AsReadOnly();
        }

        private static void CheckText(string value)
        {
            if (String.IsNullOrWhiteSpace(value) || value.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid or excluded content.");
            XmlConvert.VerifyXmlChars(value);
        }
        private static void CheckPath(string value)
        {
            CheckText(value);
            foreach (string part in value.Split('/'))
            {
                if (part.Length == 0 || part == "." || part == "..") throw new ArgumentException("Invalid path.");
                foreach (char c in part)
                    if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                        throw new ArgumentException("Invalid path character.");
            }
        }
        private static List<SpeciesAppearanceEntry> Validate(IEnumerable<SpeciesAppearanceEntry> entries, IEnumerable<ModuleContractDefinition> modules)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            if (modules == null) throw new ArgumentNullException("modules");
            var packs = new HashSet<string>(StringComparer.Ordinal);
            var moduleIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (ModuleContractDefinition m in modules)
            {
                if (m == null) throw new ArgumentException("Null module.");
                CheckText(m.PackageId);
                if (!moduleIds.Add(m.PackageId)) throw new ArgumentException("Duplicate module.");
                bool har = false;
                foreach (string d in m.RequiredDependencies) { CheckText(d); if (d == InheritanceModuleGraph.HarPackageId) har = true; }
                foreach (string d in m.OptionalDependencies) CheckText(d);
                foreach (string d in m.LoadAfter) CheckText(d);
                if (har != m.IsSpeciesPack) throw new ArgumentException("HAR dependency boundary violated.");
                if (m.IsSpeciesPack && !packs.Add(m.PackageId)) throw new ArgumentException("Duplicate species pack.");
            }
            var list = new List<SpeciesAppearanceEntry>(entries);
            if (list.Count != 6 || packs.Count != 6) throw new ArgumentException("Exactly six species packs are required.");
            var cultures = new HashSet<string>(StringComparer.Ordinal);
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (SpeciesAppearanceEntry e in list)
            {
                if (e == null) throw new ArgumentException("Null appearance.");
                SpeciesProfileDefinition p = e.Profile;
                int index = Array.IndexOf(Cultures, p.CultureKey);
                if (index < 0 || !cultures.Add(p.CultureKey) || !packs.Contains("inheritance.species." + p.CultureKey) || e.ConceptId != "M" + (index + 1) || e.ConceptPath != "Art/Concepts/Species-v10-stronger/" + Concepts[index]) throw new ArgumentException("Invalid species mapping.");
                CheckPath(e.ConceptPath);
                foreach (string s in new string[] { p.DefName, p.DisplayNameEn, p.DisplayNameJa, p.DescriptionEn, p.DescriptionJa, e.BodyTypeMale, e.BodyTypeFemale, e.HeadTypeMale, e.HeadTypeFemale, e.HairRule, e.SkinRule, e.ColorChannelRule }) CheckText(s);
                if (!p.DefName.Equals("INH_Species_" + Char.ToUpperInvariant(p.CultureKey[0]) + p.CultureKey.Substring(1), StringComparison.Ordinal) || Single.IsNaN(p.AdultDrawScale) || Single.IsInfinity(p.AdultDrawScale) || p.AdultDrawScale <= 0 || Single.IsNaN(p.ChildDrawScale) || Single.IsInfinity(p.ChildDrawScale) || p.ChildDrawScale <= 0 || Single.IsNaN(p.HeadOffsetY) || Single.IsInfinity(p.HeadOffsetY)) throw new ArgumentException("Invalid profile.");
                var slots = new HashSet<string>(StringComparer.Ordinal);
                foreach (SpeciesAppearanceAsset a in e.Assets)
                {
                    if (a == null || Array.IndexOf(Genders, a.Gender) < 0 || Array.IndexOf(Parts, a.Part) < 0 || Array.IndexOf(Directions, a.Direction) < 0) throw new ArgumentException("Invalid asset slot.");
                    CheckPath(a.TexturePath);
                    if (!paths.Add(a.TexturePath) || !slots.Add(a.Gender + "/" + a.Part + "/" + a.Direction)) throw new ArgumentException("Duplicate texture path or slot.");
                }
                if (slots.Count != 12) throw new ArgumentException("Missing asset slot.");
            }
            list.Sort(delegate(SpeciesAppearanceEntry a, SpeciesAppearanceEntry b) { return StringComparer.Ordinal.Compare(a.ConceptId, b.ConceptId); });
            return list;
        }
        private static string Xml(Action<XmlWriter> write)
        {
            using (var stream = new MemoryStream())
            {
                var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.None };
                using (XmlWriter w = XmlWriter.Create(stream, settings)) { w.WriteStartDocument(); write(w); w.WriteEndDocument(); }
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }
        public static string ExportManifestXml(IEnumerable<SpeciesAppearanceEntry> entries, IEnumerable<ModuleContractDefinition> modules)
        {
            var list = Validate(entries, modules);
            return Xml(delegate(XmlWriter w) {
                w.WriteStartElement("SpeciesAppearanceManifest"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("status", "draft-assets-not-produced");
                foreach (SpeciesAppearanceEntry e in list)
                {
                    w.WriteStartElement("species"); w.WriteAttributeString("concept", e.ConceptId); w.WriteAttributeString("culture", e.Profile.CultureKey);
                    w.WriteElementString("defName", e.Profile.DefName); w.WriteElementString("conceptPath", e.ConceptPath);
                    w.WriteElementString("labelEn", e.Profile.DisplayNameEn); w.WriteElementString("labelJa", e.Profile.DisplayNameJa); w.WriteElementString("descriptionEn", e.Profile.DescriptionEn); w.WriteElementString("descriptionJa", e.Profile.DescriptionJa);
                    w.WriteElementString("bodyTypeMale", e.BodyTypeMale); w.WriteElementString("bodyTypeFemale", e.BodyTypeFemale);
                    w.WriteElementString("headTypeMale", e.HeadTypeMale); w.WriteElementString("headTypeFemale", e.HeadTypeFemale);
                    w.WriteElementString("adultDrawScale", XmlConvert.ToString(e.Profile.AdultDrawScale)); w.WriteElementString("childDrawScale", XmlConvert.ToString(e.Profile.ChildDrawScale)); w.WriteElementString("headOffsetY", XmlConvert.ToString(e.Profile.HeadOffsetY));
                    w.WriteElementString("hairRule", e.HairRule); w.WriteElementString("skinRule", e.SkinRule); w.WriteElementString("colorChannelRule", e.ColorChannelRule);
                    var assets = new List<SpeciesAppearanceAsset>(e.Assets); assets.Sort(delegate(SpeciesAppearanceAsset a, SpeciesAppearanceAsset b) { return StringComparer.Ordinal.Compare(a.TexturePath, b.TexturePath); });
                    foreach (SpeciesAppearanceAsset a in assets) { w.WriteStartElement("texture"); w.WriteAttributeString("gender", a.Gender); w.WriteAttributeString("part", a.Part); w.WriteAttributeString("direction", a.Direction); w.WriteString(a.TexturePath); w.WriteEndElement(); }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            });
        }
        public static string ComputeDigest(IEnumerable<SpeciesAppearanceEntry> entries, IEnumerable<ModuleContractDefinition> modules)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(ExportManifestXml(entries, modules));
            using (SHA256 sha = SHA256.Create()) { var b = new StringBuilder(); foreach (byte x in sha.ComputeHash(bytes)) b.Append(x.ToString("x2", System.Globalization.CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public static string ExportAlienRaceDefsXml(IEnumerable<SpeciesAppearanceEntry> entries, IEnumerable<ModuleContractDefinition> modules)
        {
            var list = Validate(entries, modules);
            return Xml(delegate(XmlWriter w) {
                w.WriteStartElement("Defs"); w.WriteComment("DRAFT: art, body/head definitions and HAR version require validation before use.");
                foreach (SpeciesAppearanceEntry e in list)
                {
                    w.WriteStartElement("AlienRace.ThingDef_AlienRace"); w.WriteAttributeString("ParentName", "BasePawn"); w.WriteAttributeString("MayRequire", "erdelf.humanoidalienraces");
                    w.WriteElementString("defName", e.Profile.DefName); w.WriteElementString("label", e.Profile.DisplayNameEn); w.WriteElementString("description", e.Profile.DescriptionEn);
                    w.WriteStartElement("statBases"); w.WriteElementString("MarketValue", "1750"); w.WriteElementString("MoveSpeed", "4.6"); w.WriteElementString("ComfyTemperatureMin", "16"); w.WriteElementString("ComfyTemperatureMax", "26"); w.WriteElementString("LeatherAmount", "75"); w.WriteEndElement();
                    w.WriteStartElement("race"); w.WriteElementString("thinkTreeMain", "Humanlike"); w.WriteElementString("thinkTreeConstant", "HumanlikeConstant"); w.WriteElementString("intelligence", "Humanlike"); w.WriteElementString("lifeExpectancy", "80"); w.WriteElementString("bloodDef", "Filth_Blood"); w.WriteElementString("leatherDef", "Leather_Human"); w.WriteElementString("nameCategory", "HumanStandard"); w.WriteElementString("body", "Human"); w.WriteElementString("renderTree", "Humanlike"); w.WriteElementString("baseBodySize", "1"); w.WriteElementString("baseHealthScale", "1"); w.WriteElementString("foodType", "OmnivoreHuman");
                    w.WriteStartElement("lifeStageAges");
                    string[] stages = { "HumanlikeBaby", "HumanlikeChild", "HumanlikePreTeenager", "HumanlikeTeenager", "HumanlikeAdult" }; string[] ages = { "0", "3", "9", "13", "18" };
                    for (int i = 0; i < stages.Length; i++) { w.WriteStartElement("li"); if (i == 2) w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Biotech"); w.WriteElementString("def", stages[i]); w.WriteElementString("minAge", ages[i]); w.WriteEndElement(); }
                    w.WriteEndElement(); w.WriteEndElement();
                    w.WriteStartElement("alienRace"); w.WriteStartElement("generalSettings"); w.WriteElementString("allowHumanBios", "true"); w.WriteElementString("corpseCategory", "CorpsesHumanlike");
                    w.WriteStartElement("alienPartGenerator"); w.WriteStartElement("headTypes"); w.WriteElementString("li", e.HeadTypeMale); w.WriteElementString("li", e.HeadTypeFemale); w.WriteEndElement(); w.WriteStartElement("bodyTypes");
                    foreach (string body in new string[] { "Baby", "Child" }) { w.WriteStartElement("li"); w.WriteAttributeString("MayRequire", "Ludeon.RimWorld.Biotech"); w.WriteString(body); w.WriteEndElement(); }
                    w.WriteElementString("li", e.BodyTypeMale); w.WriteElementString("li", e.BodyTypeFemale); w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
                    w.WriteStartElement("graphicPaths"); w.WriteElementString("skinShader", "CutoutSkin"); w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
                }
                w.WriteEndElement();
            });
        }
        public static string ExportKeyedXml(IEnumerable<SpeciesAppearanceEntry> entries, IEnumerable<ModuleContractDefinition> modules, bool japanese)
        {
            var list = Validate(entries, modules);
            return Xml(delegate(XmlWriter w) {
                w.WriteStartElement("LanguageData");
                foreach (SpeciesAppearanceEntry e in list) {
                    w.WriteElementString("INH_Appearance_" + e.ConceptId + "_Label", japanese ? e.Profile.DisplayNameJa : e.Profile.DisplayNameEn);
                    w.WriteElementString("INH_Appearance_" + e.ConceptId + "_Description", japanese ? e.Profile.DescriptionJa : e.Profile.DescriptionEn);
                }
                w.WriteEndElement();
            });
        }
    }
}
