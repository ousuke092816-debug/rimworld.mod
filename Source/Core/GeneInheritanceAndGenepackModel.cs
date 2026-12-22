using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // The catalog has no generation flag or archite cost: callers supply these values explicitly.
    public sealed class GenePackRule
    {
        public string DefName { get; private set; }
        public bool CanGenerateInGeneSet { get; private set; }
        public int ArchiteCost { get; private set; }
        public GenePackRule(string defName, bool canGenerateInGeneSet, int architeCost)
        {
            if (String.IsNullOrEmpty(defName) || architeCost < 0) throw new ArgumentException("Invalid gene pack rule.");
            DefName = defName; CanGenerateInGeneSet = canGenerateInGeneSet; ArchiteCost = architeCost;
        }
    }

    public sealed class GeneSetAudit
    {
        public ReadOnlyCollection<string> Errors { get; private set; }
        public int Metabolism { get; private set; }
        public int Complexity { get; private set; }
        public int ArchiteCost { get; private set; }
        public bool IsValid { get { return Errors.Count == 0; } }
        internal GeneSetAudit(List<string> errors, int metabolism, int complexity, int archite)
        { Errors = errors.AsReadOnly(); Metabolism = metabolism; Complexity = complexity; ArchiteCost = archite; }
    }

    public sealed class GeneExtractionResult
    {
        public bool Succeeded { get { return RejectionCode == null; } }
        public string RejectionCode { get; private set; }
        public ReadOnlyCollection<string> Genes { get; private set; }
        public int NextAvailableDay { get; private set; }
        internal GeneExtractionResult(string code, List<string> genes, int nextDay)
        { RejectionCode = code; Genes = genes.AsReadOnly(); NextAvailableDay = nextDay; }
    }

    public sealed class GeneInheritanceModel
    {
        private readonly GeneLibraryEngine catalog;
        private readonly Dictionary<string, GenePackRule> rules;
        public GeneInheritanceModel(GeneLibraryEngine catalog, IEnumerable<GenePackRule> rules)
        {
            if (catalog == null || rules == null) throw new ArgumentNullException();
            this.catalog = catalog; this.rules = new Dictionary<string, GenePackRule>(StringComparer.Ordinal);
            foreach (GenePackRule rule in rules)
            {
                if (rule == null || catalog.GetDefinition(rule.DefName) == null || this.rules.ContainsKey(rule.DefName))
                    throw new ArgumentException("Unknown or duplicate rule.");
                this.rules.Add(rule.DefName, rule);
            }
        }
        private List<string> CopyNames(IEnumerable<string> names)
        {
            if (names == null) throw new ArgumentNullException("names");
            List<string> result = new List<string>();
            foreach (string name in names)
            {
                if (name == null || catalog.GetDefinition(name) == null) throw new ArgumentException("Unknown gene.");
                result.Add(name);
            }
            return result;
        }
        private static string Score(string seed, string purpose, string name)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(seed.Length.ToString(CultureInfo.InvariantCulture) + ":" + seed + ":" + purpose + ":" + name));
                return BitConverter.ToString(bytes);
            }
        }
        private static void CheckSeed(string seed)
        { if (String.IsNullOrWhiteSpace(seed)) throw new ArgumentException("Seed is required.", "seed"); }
        private void Rank(List<string> names, string seed, string purpose)
        {
            names.Sort(delegate(string a, string b) {
                int value = StringComparer.Ordinal.Compare(Score(seed, purpose, a), Score(seed, purpose, b));
                return value != 0 ? value : StringComparer.Ordinal.Compare(a, b);
            });
        }
        public ReadOnlyCollection<string> Inherit(IEnumerable<PawnGeneEntry> parentA, IEnumerable<PawnGeneEntry> parentB, string seed)
        {
            CheckSeed(seed);
            HashSet<string> a = Parent(parentA), b = Parent(parentB);
            SortedSet<string> union = new SortedSet<string>(a, StringComparer.Ordinal); union.UnionWith(b);
            List<string> selected = new List<string>();
            foreach (string name in union)
                if ((a.Contains(name) && b.Contains(name)) || (Convert.ToInt32(Score(seed, "inherit", name).Substring(0, 2), 16) & 1) != 0) selected.Add(name);
            Rank(selected, seed, "conflict");
            HashSet<string> tags = new HashSet<string>(StringComparer.Ordinal);
            List<string> result = new List<string>();
            foreach (string name in selected)
            {
                string tag = catalog.GetDefinition(name).ExclusionGroup;
                if (tag == null || tags.Add(tag)) result.Add(name);
            }
            // Never introduce a gene that was not inherited; repeatedly remove orphaned chains.
            bool changed;
            do
            {
                changed = false;
                HashSet<string> present = new HashSet<string>(result, StringComparer.Ordinal);
                for (int i = result.Count - 1; i >= 0; i--)
                {
                    string prerequisite = catalog.GetDefinition(result[i]).PrerequisiteGeneDefName;
                    if (prerequisite != null && !present.Contains(prerequisite)) { result.RemoveAt(i); changed = true; }
                }
            } while (changed);
            result.Sort(StringComparer.Ordinal);
            return result.AsReadOnly();
        }
        private HashSet<string> Parent(IEnumerable<PawnGeneEntry> entries)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            HashSet<string> all = new HashSet<string>(StringComparer.Ordinal), result = new HashSet<string>(StringComparer.Ordinal);
            foreach (PawnGeneEntry entry in entries)
            {
                if (entry == null || catalog.GetDefinition(entry.DefName) == null || (entry.Layer != GeneLayer.Endo && entry.Layer != GeneLayer.Xeno)) throw new ArgumentException("Invalid parent gene.");
                if (!all.Add(((int)entry.Layer).ToString(CultureInfo.InvariantCulture) + ":" + entry.DefName)) throw new ArgumentException("Duplicate parent gene.");
                if (entry.Layer == GeneLayer.Endo && catalog.GetDefinition(entry.DefName).Heritable) result.Add(entry.DefName);
            }
            return result;
        }
        public GeneSetAudit Audit(IEnumerable<string> names, int maxComplexity, int maxArchite, bool allowImproved)
        {
            if (maxComplexity < 0 || maxArchite < 0) throw new ArgumentOutOfRangeException();
            List<string> list = CopyNames(names), errors = new List<string>();
            HashSet<string> present = new HashSet<string>(StringComparer.Ordinal), tags = new HashSet<string>(StringComparer.Ordinal);
            long metabolism = 0, complexity = 0, archite = 0;
            foreach (string name in list)
            {
                GeneDefinition gene = catalog.GetDefinition(name); GenePackRule rule;
                if (!present.Add(name)) errors.Add("Duplicate:" + name);
                if (gene.ExclusionGroup != null && !tags.Add(gene.ExclusionGroup)) errors.Add("Conflict:" + gene.ExclusionGroup);
                if (!rules.TryGetValue(name, out rule)) errors.Add("MissingRule:" + name);
                else { archite += rule.ArchiteCost; if (!rule.CanGenerateInGeneSet) errors.Add("NotGeneratable:" + name); }
                if (!allowImproved && gene.Tier == GeneTier.Improved) errors.Add("Tier:" + name);
                metabolism += gene.MetabolicEfficiency; complexity += gene.Complexity;
            }
            foreach (string name in present)
            {
                string prerequisite = catalog.GetDefinition(name).PrerequisiteGeneDefName;
                if (prerequisite != null && !present.Contains(prerequisite)) errors.Add("Prerequisite:" + name);
            }
            if (metabolism < -5 || metabolism > 5) errors.Add("Metabolism");
            if (complexity > maxComplexity) errors.Add("Complexity");
            if (archite > maxArchite) errors.Add("Archite");
            if (metabolism < Int32.MinValue || metabolism > Int32.MaxValue || complexity > Int32.MaxValue || archite > Int32.MaxValue) throw new OverflowException();
            errors.Sort(StringComparer.Ordinal);
            return new GeneSetAudit(errors, (int)metabolism, (int)complexity, (int)archite);
        }
        public GeneExtractionResult Extract(IEnumerable<PawnGeneEntry> donor, int currentDay, int nextAvailableDay, int cooldownDays, int count, bool donorSurvives, string seed)
        {
            CheckSeed(seed);
            if (currentDay < 0 || nextAvailableDay < 0 || cooldownDays < 0 || count <= 0) throw new ArgumentOutOfRangeException();
            if (donor == null) throw new ArgumentNullException("donor");
            HashSet<string> candidates = new HashSet<string>(StringComparer.Ordinal), seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (PawnGeneEntry entry in donor)
            {
                if (entry == null || catalog.GetDefinition(entry.DefName) == null || (entry.Layer != GeneLayer.Endo && entry.Layer != GeneLayer.Xeno)) throw new ArgumentException("Invalid donor gene.");
                if (!seen.Add(((int)entry.Layer).ToString(CultureInfo.InvariantCulture) + ":" + entry.DefName)) throw new ArgumentException("Duplicate donor gene.");
                GenePackRule rule;
                if (catalog.GetDefinition(entry.DefName).Extractable && rules.TryGetValue(entry.DefName, out rule) && rule.CanGenerateInGeneSet) candidates.Add(entry.DefName);
            }
            List<string> result = new List<string>();
            if (!donorSurvives) return new GeneExtractionResult("Unsafe", result, nextAvailableDay);
            if (currentDay < nextAvailableDay) return new GeneExtractionResult("Cooldown", result, nextAvailableDay);
            if (candidates.Count == 0) return new GeneExtractionResult("NoEligibleGenes", result, nextAvailableDay);
            result.AddRange(candidates); Rank(result, seed, "extract");
            if (result.Count > count) result.RemoveRange(count, result.Count - count);
            result.Sort(StringComparer.Ordinal);
            return new GeneExtractionResult(null, result, checked(currentDay + cooldownDays));
        }
    }

    // A snapshot is canonical, sorted, unique, and catalog-validated by the codec.
    public sealed class GeneInheritanceState
    {
        public ReadOnlyCollection<string> Genes { get; private set; }
        public int NextAvailableDay { get; private set; }
        public GeneInheritanceState(IEnumerable<string> genes, int nextAvailableDay)
        {
            if (genes == null) throw new ArgumentNullException("genes");
            if (nextAvailableDay < 0) throw new ArgumentOutOfRangeException("nextAvailableDay");
            SortedSet<string> set = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string name in genes) if (String.IsNullOrWhiteSpace(name) || !set.Add(name)) throw new ArgumentException("Invalid or duplicate gene.");
            Genes = new List<string>(set).AsReadOnly(); NextAvailableDay = nextAvailableDay;
        }
    }
    public static class GeneInheritanceXmlCodec
    {
        private static string Payload(GeneInheritanceState state)
        {
            StringBuilder value = new StringBuilder();
            value.Append(state.NextAvailableDay.ToString(CultureInfo.InvariantCulture)).Append('\n');
            foreach (string name in state.Genes) value.Append(name.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(name).Append('\n');
            return value.ToString();
        }
        public static string StateDigest(GeneInheritanceState state)
        {
            if (state == null) throw new ArgumentNullException("state");
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(state)))).Replace("-", "").ToLowerInvariant();
        }
        public static string Write(GeneInheritanceState state, GeneLibraryEngine catalog)
        {
            Validate(state, catalog);
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("GeneInheritance"); writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("nextDay", state.NextAvailableDay.ToString(CultureInfo.InvariantCulture)); writer.WriteAttributeString("digest", StateDigest(state));
                foreach (string name in state.Genes) { writer.WriteStartElement("Gene"); writer.WriteAttributeString("def", name); writer.WriteEndElement(); }
                writer.WriteEndElement();
            }
            return output.ToString();
        }
        private static void Validate(GeneInheritanceState state, GeneLibraryEngine catalog)
        {
            if (state == null || catalog == null) throw new ArgumentNullException();
            foreach (string name in state.Genes) if (catalog.GetDefinition(name) == null) throw new ArgumentException("Unknown gene.");
        }
        public static GeneInheritanceState Read(string xml, GeneLibraryEngine catalog)
        {
            if (xml == null || catalog == null) throw new ArgumentNullException();
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.IgnoreWhitespace = true;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (doc.ChildNodes.Count != 1 || root == null || root.Name != "GeneInheritance" || root.Attributes.Count != 3 || root.GetAttribute("version") != "1" || !root.HasAttribute("nextDay") || !root.HasAttribute("digest")) throw new FormatException("Invalid root.");
            int day; string dayText = root.GetAttribute("nextDay");
            if (!Int32.TryParse(dayText, NumberStyles.None, CultureInfo.InvariantCulture, out day) || day < 0 || day.ToString(CultureInfo.InvariantCulture) != dayText) throw new FormatException("Invalid day.");
            List<string> genes = new List<string>(); string previous = null;
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "Gene" || element.Attributes.Count != 1 || !element.HasAttribute("def") || element.HasChildNodes) throw new FormatException("Invalid gene element.");
                string name = element.GetAttribute("def");
                if (catalog.GetDefinition(name) == null || (previous != null && StringComparer.Ordinal.Compare(previous, name) >= 0)) throw new FormatException("Invalid gene order or name.");
                genes.Add(name); previous = name;
            }
            GeneInheritanceState state = new GeneInheritanceState(genes, day);
            if (!String.Equals(root.GetAttribute("digest"), StateDigest(state), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return state;
        }
    }
}
