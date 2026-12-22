using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public sealed class XmlCrossRefError
    {
        public string Code { get; private set; }
        public string Path { get; private set; }
        public string DefType { get; private set; }
        public string DefName { get; private set; }
        public string Detail { get; private set; }
        internal XmlCrossRefError(string code, string path, string type, string name, string detail)
        { Code = code; Path = path; DefType = type; DefName = name; Detail = detail; }
    }

    public sealed class XmlCrossRefAuditReport
    {
        public ReadOnlyCollection<XmlCrossRefError> Errors { get; private set; }
        public string Sha256Digest { get; private set; }
        public bool IsValid { get { return Errors.Count == 0; } }
        internal XmlCrossRefAuditReport(List<XmlCrossRefError> errors, string digest)
        { Errors = new ReadOnlyCollection<XmlCrossRefError>(errors); Sha256Digest = digest; }
    }

    // Offline subset audit: this is not a replacement for RimWorld's Def loader.
    public static class RimWorld17DefCrossReferenceValidator
    {
        private sealed class Entry
        {
            internal string Path, Type, Name, Parent, AbstractName;
            internal bool Abstract;
            internal XmlElement Element;
        }
        private static readonly HashSet<string> VanillaParents = Set("BuildingBase", "BasePawn", "ResourceBase", "ApparelMakeableBase", "BaseMeleeWeapon_Sharp_Quality", "BaseMeleeWeapon_Blunt_Quality", "BaseHumanMakeableGun");
        private static readonly HashSet<string> VanillaTypedParents = Set(
            Key("FactionDef", "OutlanderFactionBase"),
            Key("PawnKindDef", "InsectKindBase"),
            Key("WorldObjectDef", "StaticWorldObjectBase"),
            Key("WorldObjectDef", "SpaceBase"),
            Key("AlienRace.ThingDef_AlienRace", "BasePawn"),
            Key("ScenarioDef", "ScenarioBase")
        );
        private static readonly HashSet<string> VanillaGeneCategories = Set("Archite", "Ability", "Hemogen", "Healing", "Psychic", "Beauty", "Movement", "Mood", "Temperature", "ResistanceAndWeakness", "Violence", "Sleep", "Pain", "Cosmetic_Body", "Aptitudes", "Drugs", "Reproduction");
        private static readonly HashSet<string> VanillaResearch = Set("PsychoidBrewing", "TreeSowing", "Brewing", "ComplexFurniture", "PassiveCooler", "Stonecutting", "ComplexClothing", "DrugProduction", "Cocoa", "Devilstrand", "CarpetMaking", "Pemmican", "Smithing", "RecurveBow", "PsychiteRefining", "WakeUpProduction", "GoJuiceProduction", "PenoxycylineProduction", "LongBlades", "PlateArmor", "Greatbow", "Electricity", "Batteries", "BiofuelRefining", "WatermillGenerator");
        private static readonly HashSet<string> AnomalyIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "ludeon.rimworld.anomaly", "Anomaly", "CreepJoiner", "EntityHolder", "Monolith", "VoidMonolith", "AnomalyResearch", "KnowledgeCategoryDef", "Shambler", "Fleshbeast", "Gorehulk", "Sightstealer", "Noctol", "Devourer" };

        private static HashSet<string> Set(params string[] values) { return new HashSet<string>(values, StringComparer.Ordinal); }
        private static bool Id(string value)
        {
            if (String.IsNullOrEmpty(value)) return false;
            foreach (char c in value) if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_')) return false;
            return true;
        }
        private static bool DefsPath(string path)
        {
            string[] parts = path.Replace('\\', '/').Split('/');
            for (int i = 0; i + 1 < parts.Length; i++) if (String.Equals(parts[i], "Defs", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
        private static void Add(List<XmlCrossRefError> errors, string code, Entry entry, string detail)
        { errors.Add(new XmlCrossRefError(code, entry.Path, entry.Type ?? "", entry.Name ?? "", detail)); }
        private static string Key(string type, string name) { return type + "\0" + name; }
        private static XmlElement Child(XmlElement e, string name) { return e[name]; }
        private static string Value(XmlElement e) { return e == null ? "" : e.InnerText.Trim(); }
        private static void AnomalyScan(XmlElement element, Entry e, List<XmlCrossRefError> errors)
        {
            if (ContainsAnomaly(element.Name)) Add(errors, "ANOMALY_REFERENCE", e, element.Name);
            foreach (XmlAttribute attribute in element.Attributes)
                if (ContainsAnomaly(attribute.Value)) Add(errors, "ANOMALY_REFERENCE", e, "@" + attribute.Name + "=" + attribute.Value);
            bool hasElement = false;
            foreach (XmlNode node in element.ChildNodes) if (node is XmlElement) { hasElement = true; AnomalyScan((XmlElement)node, e, errors); }
            if (!hasElement && ContainsAnomaly(element.InnerText)) Add(errors, "ANOMALY_REFERENCE", e, element.Name + "=" + element.InnerText.Trim());
        }
        private static bool ContainsAnomaly(string value)
        {
            string[] tokens = value.Split(new char[] { ',', ';', ' ', '\t', '\r', '\n', '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string token in tokens) if (AnomalyIds.Contains(token) || token.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }
        private static XmlElement Inherited(Entry e, string field, Dictionary<string, Entry> parents)
        {
            HashSet<string> seen = Set();
            while (e != null)
            {
                XmlElement found = Child(e.Element, field);
                if (found != null) return found;
                if (String.IsNullOrEmpty(e.Parent) || !seen.Add(Key(e.Type, e.Parent))) break;
                Entry next;
                if (!parents.TryGetValue(Key(e.Type, e.Parent), out next)) break;
                e = next;
            }
            return null;
        }
        private static void Append(StringBuilder b, string value)
        { if (value == null) { b.Append("-1:"); return; } b.Append(value.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(':').Append(value); }
        public static XmlCrossRefAuditReport Audit(IDictionary<string, string> documents)
        {
            if (documents == null) throw new ArgumentNullException("documents");
            List<string> paths = new List<string>(documents.Keys);
            paths.Sort(StringComparer.Ordinal);
            List<Entry> entries = new List<Entry>();
            List<XmlCrossRefError> errors = new List<XmlCrossRefError>();
            Dictionary<string, Entry> parents = new Dictionary<string, Entry>(StringComparer.Ordinal);
            HashSet<string> defs = Set();
            StringBuilder digestInput = new StringBuilder("RimWorld17DefCrossReferenceValidator-v1|");
            foreach (string path in paths)
            {
                string content = documents[path]; Append(digestInput, path); Append(digestInput, content);
                Entry context = new Entry { Path = path };
                XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
                try
                {
                    if (content == null) throw new XmlException();
                    XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
                    using (StringReader input = new StringReader(content)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
                }
                catch (XmlException ex) { Add(errors, "INVALID_XML", context, ex.LineNumber.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + ex.LinePosition.ToString(System.Globalization.CultureInfo.InvariantCulture)); continue; }
                XmlElement root = doc.DocumentElement;
                if (root != null) AnomalyScan(root, context, errors);
                if (root == null || root.Name != "Defs" || root.NamespaceURI.Length != 0)
                { if (DefsPath(path)) Add(errors, "INVALID_ROOT", context, root == null ? "" : root.Name); continue; }
                foreach (XmlNode node in root.ChildNodes)
                {
                    XmlElement element = node as XmlElement; if (element == null) continue;
                    Entry e = new Entry { Path = path, Type = element.Name, Element = element, Parent = element.GetAttribute("ParentName"), AbstractName = element.GetAttribute("Name"), Abstract = String.Equals(element.GetAttribute("Abstract"), "True", StringComparison.OrdinalIgnoreCase) };
                    if (element.NamespaceURI.Length != 0) Add(errors, "UNSUPPORTED_NAMESPACE", e, element.NamespaceURI);
                    XmlNodeList names = element.SelectNodes("defName");
                    e.Name = names.Count == 0 ? "" : Value((XmlElement)names[0]);
                    entries.Add(e);
                    if (e.Abstract)
                    {
                        if (names.Count != 0) Add(errors, "ABSTRACT_DEFNAME", e, e.Name);
                        if (e.AbstractName.Length != 0)
                        {
                            string key = Key(e.Type, e.AbstractName);
                            if (parents.ContainsKey(key)) Add(errors, "DUPLICATE_ABSTRACT_NAME", e, e.AbstractName); else parents.Add(key, e);
                        }
                    }
                    else
                    {
                        if (names.Count != 1 || !Id(e.Name) || names[0].InnerText != e.Name) Add(errors, "INVALID_DEFNAME", e, e.Name);
                        else if (!defs.Add(Key(e.Type, e.Name))) Add(errors, "DUPLICATE_DEFNAME", e, e.Name);
                    }
                }
            }
            foreach (Entry e in entries)
            {
                if (e.Parent.Length != 0 && !parents.ContainsKey(Key(e.Type, e.Parent)) && !(e.Type == "ThingDef" && VanillaParents.Contains(e.Parent)) && !VanillaTypedParents.Contains(Key(e.Type, e.Parent))) Add(errors, "UNKNOWN_PARENT", e, e.Parent);
                HashSet<string> seen = Set(); Entry cursor = e;
                while (cursor.Parent.Length != 0 && parents.ContainsKey(Key(cursor.Type, cursor.Parent)))
                {
                    string key = Key(cursor.Type, cursor.Parent);
                    if (!seen.Add(key)) { Add(errors, "PARENT_CYCLE", e, cursor.Parent); break; }
                    cursor = parents[key];
                }
                if (e.Abstract) continue;
                if (e.Type == "GeneDef")
                {
                    XmlElement category = Inherited(e, "displayCategory", parents);
                    if (category != null && !VanillaGeneCategories.Contains(Value(category)) && !defs.Contains(Key("GeneCategoryDef", Value(category)))) Add(errors, "UNKNOWN_GENE_CATEGORY", e, Value(category));
                    XmlElement icon = Inherited(e, "iconPath", parents);
                    if (String.IsNullOrWhiteSpace(Value(icon))) Add(errors, "MISSING_ICON_PATH", e, "iconPath");
                }
                if (e.Type == "PawnKindDef")
                {
                    XmlElement stages = Inherited(e, "lifeStages", parents);
                    if (stages == null || stages.SelectSingleNode("li") == null) Add(errors, "MISSING_LIFE_STAGES", e, "lifeStages");
                }
                foreach (XmlNode icon in e.Element.SelectNodes(".//iconPath")) if (String.IsNullOrWhiteSpace(icon.InnerText)) Add(errors, "EMPTY_ICON_PATH", e, "iconPath");
                foreach (XmlNode graphic in e.Element.SelectNodes(".//graphicData")) if (String.IsNullOrWhiteSpace(Value(Child((XmlElement)graphic, "texPath")))) Add(errors, "MISSING_TEX_PATH", e, "graphicData/texPath");
                if (e.Type == "ResearchProjectDef")
                {
                    XmlElement prerequisites = Inherited(e, "prerequisites", parents);
                    if (prerequisites != null) foreach (XmlNode item in prerequisites.SelectNodes("li"))
                    { string value = item.InnerText.Trim(); if (!VanillaResearch.Contains(value) && !defs.Contains(Key("ResearchProjectDef", value))) Add(errors, "UNKNOWN_RESEARCH", e, value); }
                }
            }
            foreach (XmlCrossRefError error in errors) { Append(digestInput, error.Code); Append(digestInput, error.Path); Append(digestInput, error.DefType); Append(digestInput, error.DefName); Append(digestInput, error.Detail); }
            byte[] bytes = Encoding.UTF8.GetBytes(digestInput.ToString());
            byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(bytes);
            StringBuilder hex = new StringBuilder(64); foreach (byte b in hash) hex.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
            return new XmlCrossRefAuditReport(errors, hex.ToString());
        }
    }
}
