using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;

namespace Inheritance.Core
{
    public enum GeneTier { Base = 0, Improved = 1 }
    public enum GeneCategory { BodyFrame = 0, Metabolism = 1, Sensory = 2, LaborAndCombat = 3 }
    public enum GeneLayer { Endo = 0, Xeno = 1 }

    public sealed class GeneDefinition
    {
        public string DefName { get; private set; }
        public string CultureKey { get; private set; }
        public GeneTier Tier { get; private set; }
        public GeneCategory Category { get; private set; }
        public string DisplayNameJa { get; private set; }
        public string DisplayNameEn { get; private set; }
        public int MetabolicEfficiency { get; private set; }
        public int Complexity { get; private set; }
        public string ExclusionGroup { get; private set; }
        public string PrerequisiteGeneDefName { get; private set; }
        public string EffectTag { get; private set; }
        public string TradeoffTag { get; private set; }
        public bool Extractable { get; private set; }
        public bool Heritable { get; private set; }

        public GeneDefinition(string defName, string cultureKey, GeneTier tier, GeneCategory category,
            string displayNameJa, string displayNameEn, int metabolicEfficiency, int complexity,
            string exclusionGroup, string prerequisiteGeneDefName, string effectTag, string tradeoffTag,
            bool extractable, bool heritable)
        {
            DefName = defName; CultureKey = cultureKey; Tier = tier; Category = category;
            DisplayNameJa = displayNameJa; DisplayNameEn = displayNameEn;
            MetabolicEfficiency = metabolicEfficiency; Complexity = complexity;
            ExclusionGroup = exclusionGroup; PrerequisiteGeneDefName = prerequisiteGeneDefName;
            EffectTag = effectTag; TradeoffTag = tradeoffTag; Extractable = extractable; Heritable = heritable;
        }
    }

    public sealed class SpeciesGeneConstraint
    {
        public string SpeciesDefName { get; private set; }
        public ReadOnlyCollection<string> BaselineEffectTags { get; private set; }
        public ReadOnlyCollection<string> BlacklistedGeneDefs { get; private set; }
        public ReadOnlyCollection<string> WhitelistedGeneDefs { get; private set; }

        public SpeciesGeneConstraint(string speciesDefName, IEnumerable<string> baselineEffectTags = null,
            IEnumerable<string> blacklistedGeneDefs = null, IEnumerable<string> whitelistedGeneDefs = null)
        {
            if (string.IsNullOrWhiteSpace(speciesDefName)) throw new ArgumentException("Species name is required.", "speciesDefName");
            SpeciesDefName = speciesDefName;
            BaselineEffectTags = CopySet(baselineEffectTags);
            BlacklistedGeneDefs = CopySet(blacklistedGeneDefs);
            WhitelistedGeneDefs = CopySet(whitelistedGeneDefs);
            foreach (string name in BlacklistedGeneDefs)
                if (WhitelistedGeneDefs.Contains(name)) throw new ArgumentException("A gene cannot be both blacklisted and whitelisted.");
        }

        private static ReadOnlyCollection<string> CopySet(IEnumerable<string> source)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            var list = new List<string>();
            if (source != null) foreach (string item in source)
            {
                if (string.IsNullOrWhiteSpace(item)) throw new ArgumentException("Set elements must be nonempty.");
                if (set.Add(item)) list.Add(item);
            }
            return list.AsReadOnly();
        }
    }

    public sealed class PawnGeneEntry
    {
        public string DefName { get; private set; }
        public GeneLayer Layer { get; private set; }
        public PawnGeneEntry(string defName, GeneLayer layer) { DefName = defName; Layer = layer; }
    }

    public sealed class ResolvedGeneState
    {
        public ReadOnlyCollection<PawnGeneEntry> ActiveGenes { get; private set; }
        public ReadOnlyCollection<PawnGeneEntry> SuppressedGenes { get; private set; }
        public ReadOnlyCollection<string> DoubleCountedGeneDefs { get; private set; }
        public int TotalMetabolicEfficiency { get; private set; }
        public int EffectiveMetabolicEfficiency { get; private set; }
        public int TotalComplexity { get; private set; }
        public float FoodConsumptionMultiplier { get; private set; }
        public bool ExceedsMetabolicFloor { get; private set; }
        internal ResolvedGeneState(List<PawnGeneEntry> active, List<PawnGeneEntry> suppressed,
            List<string> doubleCounted, int metabolism, int complexity)
        {
            ActiveGenes = new List<PawnGeneEntry>(active).AsReadOnly();
            SuppressedGenes = new List<PawnGeneEntry>(suppressed).AsReadOnly();
            DoubleCountedGeneDefs = new List<string>(doubleCounted).AsReadOnly();
            TotalMetabolicEfficiency = metabolism; TotalComplexity = complexity;
            EffectiveMetabolicEfficiency = Math.Max(-5, Math.Min(5, metabolism));
            ExceedsMetabolicFloor = metabolism < -5;
            float[] multipliers = { 2.25f, 2.00f, 1.75f, 1.50f, 1.25f, 1.00f, 0.90f, 0.80f, 0.70f, 0.60f, 0.50f };
            FoodConsumptionMultiplier = multipliers[EffectiveMetabolicEfficiency + 5];
        }
    }

    public sealed class GeneOperationResult
    {
        public bool Succeeded { get; private set; }
        public bool ConsumedInput { get; private set; }
        public string RejectionCode { get; private set; }
        public ReadOnlyCollection<PawnGeneEntry> UpdatedEntries { get; private set; }
        public ResolvedGeneState ResolvedState { get; private set; }
        internal GeneOperationResult(bool succeeded, bool consumedInput, string code, List<PawnGeneEntry> entries, ResolvedGeneState state)
        {
            Succeeded = succeeded; ConsumedInput = consumedInput; RejectionCode = code;
            UpdatedEntries = new List<PawnGeneEntry>(entries).AsReadOnly(); ResolvedState = state;
        }
    }

    public static class InheritanceGeneCatalog
    {
        public static ReadOnlyCollection<GeneDefinition> CreateInitial48()
        {
            var genes = new List<GeneDefinition>();
            AddCulture(genes, "starmound", "Starmound", new string[] { "MineralSkin", "LowMetabolism", "StoneSense", "HeavyRepair" },
                new string[] { "鉱物質皮膚", "低代謝耐久", "岩盤感覚", "重荷重修復" },
                new string[] { "Mineral skin and massive frame", "Low metabolic endurance", "Stone sense", "Heavy load repair" },
                new string[] { "skin_mineral", "metabolic_endurance", "sense_stone", "frame_large_carry" },
                new string[] { "movement_cost", "slow_recovery", "sensory_strain", "food_cost" });
            AddCulture(genes, "irontree", "Irontree", new string[] { "SymbioticSkin", "PlantMetabolism", "RootSense", "AgrarianRecovery" },
                new string[] { "共生菌皮膚", "植物代謝", "根系感覚", "農耕回復" },
                new string[] { "Symbiotic skin", "Plant metabolism", "Root sense", "Agrarian recovery" },
                new string[] { "skin_symbiotic", "metabolic_plant", "sense_roots", "agrarian_recovery" },
                new string[] { "infection_sensitivity", "light_dependence", "sensory_strain", "recovery_cost" });
            AddCulture(genes, "forge", "Forge", new string[] { "HeavyFrame", "HeatMetabolism", "HeatSense", "MiningStrength" },
                new string[] { "重筋骨格", "高熱代謝", "熱感覚", "重作業採掘" },
                new string[] { "Heavy muscular frame", "Heat tolerant metabolism", "Heat sense", "Heavy mining" },
                new string[] { "frame_heavy", "metabolic_heat", "sense_heat", "mining_strength" },
                new string[] { "movement_cost", "food_cost", "cold_sensitivity", "fatigue" });
            AddCulture(genes, "whitecrown", "Whitecrown", new string[] { "HornedFurFrame", "ColdEndurance", "KeenSenses", "GuardReflex" },
                new string[] { "毛皮と角の機動骨格", "耐寒代謝", "鋭敏感覚", "護衛反射" },
                new string[] { "Fur and horned mobile frame", "Cold endurance", "Keen senses", "Guard reflex" },
                new string[] { "frame_horned", "metabolic_cold", "sense_keen", "guard_reflex" },
                new string[] { "heat_sensitivity", "food_cost", "sensory_overload", "fatigue" });
            AddCulture(genes, "tidering", "Tidering", new string[] { "SaltMembrane", "Osmoregulation", "AmphibiousBalance", "CoastalMobility" },
                new string[] { "耐塩膜", "浸透圧調整", "水陸平衡", "沿岸機動" },
                new string[] { "Salt resistant membrane", "Osmoregulation", "Amphibious balance", "Coastal mobility" },
                new string[] { "skin_salt", "metabolic_osmosis", "sense_balance", "coastal_mobility" },
                new string[] { "dryness_sensitivity", "hydration_demand", "sensory_strain", "fatigue" });
            AddCulture(genes, "skymark", "Skymark", new string[] { "LightFrame", "HighAltitude", "MotionSenses", "RangedAim" },
                new string[] { "軽量骨格", "高地低酸素適応", "動体視聴覚", "遠距離照準" },
                new string[] { "Light frame", "High altitude adaptation", "Motion vision and hearing", "Long range aim" },
                new string[] { "frame_light", "metabolic_altitude", "sense_motion", "ranged_aim" },
                new string[] { "melee_vulnerability", "food_cost", "sensory_overload", "melee_vulnerability" });
            GeneLibraryEngine.ValidateCatalog(genes);
            return genes.AsReadOnly();
        }

        private static void AddCulture(List<GeneDefinition> genes, string culture, string prefix, string[] names,
            string[] ja, string[] en, string[] effects, string[] tradeoffs)
        {
            for (int i = 0; i < 4; i++)
            {
                string root = "INH_Gene_" + prefix + "_" + names[i];
                string group = "gene_" + culture + "_" + names[i].ToLowerInvariant();
                genes.Add(new GeneDefinition(root + "_Base", culture, GeneTier.Base, (GeneCategory)i,
                    ja[i], en[i], 0, 1, group, null, effects[i], null, true, true));
                genes.Add(new GeneDefinition(root + "_Improved", culture, GeneTier.Improved, (GeneCategory)i,
                    "改良" + ja[i], "Improved " + en[i], -1, 2, group, root + "_Base", effects[i], tradeoffs[i], true, true));
            }
        }
    }

    public sealed class GeneLibraryEngine
    {
        private readonly Dictionary<string, GeneDefinition> definitions;
        private readonly ReadOnlyCollection<GeneDefinition> allDefinitions;
        public ReadOnlyCollection<GeneDefinition> AllDefinitions { get { return allDefinitions; } }

        public GeneLibraryEngine(IEnumerable<GeneDefinition> definitions)
        {
            if (definitions == null) throw new ArgumentNullException("definitions");
            var list = new List<GeneDefinition>(definitions);
            ValidateCatalog(list);
            this.definitions = new Dictionary<string, GeneDefinition>(StringComparer.Ordinal);
            foreach (GeneDefinition gene in list) this.definitions.Add(gene.DefName, gene);
            allDefinitions = list.AsReadOnly();
        }

        private static bool ValidToken(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            foreach (char c in value)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_')) return false;
            return true;
        }

        public static void ValidateCatalog(IEnumerable<GeneDefinition> definitions)
        {
            if (definitions == null) throw new ArgumentNullException("definitions");
            var map = new Dictionary<string, GeneDefinition>(StringComparer.Ordinal);
            var cultures = new HashSet<string>(new string[] { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" }, StringComparer.Ordinal);
            foreach (GeneDefinition gene in definitions)
            {
                if (gene == null || !ValidToken(gene.DefName) || !gene.DefName.StartsWith("INH_Gene_", StringComparison.Ordinal) || gene.DefName.Length == 9)
                    throw new ArgumentException("Invalid gene definition or DefName.", "definitions");
                if (map.ContainsKey(gene.DefName)) throw new ArgumentException("Duplicate gene DefName.", "definitions");
                if (!cultures.Contains(gene.CultureKey) || !Enum.IsDefined(typeof(GeneTier), gene.Tier) || !Enum.IsDefined(typeof(GeneCategory), gene.Category) ||
                    gene.MetabolicEfficiency < -5 || gene.MetabolicEfficiency > 5 || gene.Complexity < 1 || gene.Complexity > 6 ||
                    string.IsNullOrWhiteSpace(gene.DisplayNameJa) || string.IsNullOrWhiteSpace(gene.DisplayNameEn) ||
                    (gene.Tier == GeneTier.Improved && gene.MetabolicEfficiency >= 0 && string.IsNullOrWhiteSpace(gene.TradeoffTag)))
                    throw new ArgumentException("Invalid gene properties: " + gene.DefName, "definitions");
                map.Add(gene.DefName, gene);
            }
            if (map.Count == 0) throw new ArgumentException("Catalog cannot be empty.", "definitions");
            var marks = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string name in map.Keys) Visit(name, map, marks);
        }

        private static void Visit(string name, Dictionary<string, GeneDefinition> map, Dictionary<string, int> marks)
        {
            int mark;
            if (marks.TryGetValue(name, out mark))
            {
                if (mark == 1) throw new ArgumentException("Cyclic gene prerequisite: " + name);
                return;
            }
            marks[name] = 1;
            string prerequisite = map[name].PrerequisiteGeneDefName;
            if (prerequisite != null)
            {
                if (!map.ContainsKey(prerequisite)) throw new ArgumentException("Unknown gene prerequisite: " + prerequisite);
                Visit(prerequisite, map, marks);
            }
            marks[name] = 2;
        }

        public GeneDefinition GetDefinition(string defName)
        {
            GeneDefinition result;
            return defName != null && definitions.TryGetValue(defName, out result) ? result : null;
        }
        public ReadOnlyCollection<GeneDefinition> GetByCulture(string cultureKey)
        {
            var result = new List<GeneDefinition>();
            foreach (GeneDefinition gene in allDefinitions) if (gene.CultureKey == cultureKey) result.Add(gene);
            return result.AsReadOnly();
        }

        private List<PawnGeneEntry> CopyEntries(IEnumerable<PawnGeneEntry> entries)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            var list = new List<PawnGeneEntry>(entries);
            var endo = new HashSet<string>(StringComparer.Ordinal);
            var xeno = new HashSet<string>(StringComparer.Ordinal);
            foreach (PawnGeneEntry entry in list)
            {
                if (entry == null || GetDefinition(entry.DefName) == null) throw new ArgumentException("Unknown or null gene entry.", "entries");
                if (entry.Layer != GeneLayer.Endo && entry.Layer != GeneLayer.Xeno) throw new ArgumentException("Invalid gene layer.", "entries");
                if (!(entry.Layer == GeneLayer.Endo ? endo : xeno).Add(entry.DefName)) throw new ArgumentException("Duplicate gene in layer.", "entries");
            }
            return list;
        }

        public ResolvedGeneState Evaluate(IEnumerable<PawnGeneEntry> entries, SpeciesGeneConstraint species = null)
        {
            var list = CopyEntries(entries);
            var winners = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < list.Count; i++)
            {
                GeneDefinition gene = definitions[list[i].DefName];
                // Identical definitions must also conflict when they have no exclusion group.
                string key = gene.ExclusionGroup == null ? "D:" + gene.DefName : "G:" + gene.ExclusionGroup;
                int prior;
                if (!winners.TryGetValue(key, out prior) || (list[prior].Layer == GeneLayer.Endo && list[i].Layer == GeneLayer.Xeno)) winners[key] = i;
            }
            var active = new List<PawnGeneEntry>();
            var suppressed = new List<PawnGeneEntry>();
            var doubled = new List<string>();
            int metabolic = 0, complexity = 0;
            for (int i = 0; i < list.Count; i++)
            {
                GeneDefinition gene = definitions[list[i].DefName];
                string key = gene.ExclusionGroup == null ? "D:" + gene.DefName : "G:" + gene.ExclusionGroup;
                if (winners[key] != i) { suppressed.Add(list[i]); continue; }
                active.Add(list[i]); metabolic += gene.MetabolicEfficiency; complexity += gene.Complexity;
                if (species != null && gene.EffectTag != null && species.BaselineEffectTags.Contains(gene.EffectTag)) doubled.Add(gene.DefName);
            }
            return new ResolvedGeneState(active, suppressed, doubled, metabolic, complexity);
        }

        public GeneOperationResult TryExtract(IEnumerable<PawnGeneEntry> entries, string targetDefName, GeneLayer? preferredLayer = null)
        {
            var list = CopyEntries(entries);
            GeneDefinition gene = GetDefinition(targetDefName);
            if (gene == null) return Result(false, false, "UnknownGene", list, null);
            int index = list.FindIndex(delegate(PawnGeneEntry e) { return e.DefName == targetDefName && (!preferredLayer.HasValue || e.Layer == preferredLayer.Value); });
            if (index < 0) return Result(false, false, "GeneNotPresent", list, null);
            if (!gene.Extractable) return Result(false, false, "NotExtractable", list, null);
            list.RemoveAt(index);
            return Result(true, false, null, list, null);
        }

        private GeneOperationResult Result(bool success, bool consumed, string code, List<PawnGeneEntry> entries, SpeciesGeneConstraint species)
        {
            return new GeneOperationResult(success, consumed, code, entries, Evaluate(entries, species));
        }

        public GeneOperationResult TryImplant(IEnumerable<PawnGeneEntry> currentEntries, string geneDefName, GeneLayer targetLayer,
            SpeciesGeneConstraint species = null, bool rejectDoubleCount = true, bool rejectBelowMetabolicFloor = true)
        {
            var list = CopyEntries(currentEntries);
            GeneDefinition gene = GetDefinition(geneDefName);
            if (gene == null) return Result(false, false, "UnknownGene", list, species);
            if (species != null && species.BlacklistedGeneDefs.Contains(geneDefName)) return Result(false, false, "SpeciesBlacklisted", list, species);
            if (targetLayer != GeneLayer.Endo && targetLayer != GeneLayer.Xeno) throw new ArgumentException("Invalid gene layer.", "targetLayer");
            if (list.Exists(delegate(PawnGeneEntry e) { return e.DefName == geneDefName && e.Layer == targetLayer; }))
                return Result(false, false, "AlreadyPresentInLayer", list, species);
            ResolvedGeneState before = Evaluate(list, species);
            if (gene.PrerequisiteGeneDefName != null && !ContainsGene(before.ActiveGenes, gene.PrerequisiteGeneDefName))
                return Result(false, false, "MissingPrerequisite", list, species);
            var updated = new List<PawnGeneEntry>(list);
            updated.Add(new PawnGeneEntry(geneDefName, targetLayer));
            ResolvedGeneState after = Evaluate(updated, species);
            if (rejectDoubleCount && after.DoubleCountedGeneDefs.Contains(geneDefName)) return Result(false, false, "DoubleCountedWithSpeciesBaseline", list, species);
            if (rejectBelowMetabolicFloor && after.ExceedsMetabolicFloor) return Result(false, false, "MetabolicFloorExceeded", list, species);
            return new GeneOperationResult(true, true, null, updated, after);
        }

        private static bool ContainsGene(IEnumerable<PawnGeneEntry> entries, string name)
        {
            foreach (PawnGeneEntry entry in entries) if (entry.DefName == name) return true;
            return false;
        }

        public ReadOnlyCollection<PawnGeneEntry> ComputeOffspringEndoGenes(IEnumerable<PawnGeneEntry> parentA,
            IEnumerable<PawnGeneEntry> parentB, string deterministicSeed)
        {
            if (deterministicSeed == null) throw new ArgumentNullException("deterministicSeed");
            if (string.IsNullOrWhiteSpace(deterministicSeed) || deterministicSeed != deterministicSeed.Trim())
                throw new ArgumentException("Invalid deterministic seed.", "deterministicSeed");
            foreach (char c in deterministicSeed)
                if (char.IsControl(c)) throw new ArgumentException("Invalid deterministic seed.", "deterministicSeed");
            var a = HeritableEndo(CopyEntries(parentA));
            var b = HeritableEndo(CopyEntries(parentB));
            var names = new SortedSet<string>(a, StringComparer.Ordinal);
            names.UnionWith(b);
            var result = new List<PawnGeneEntry>();
            using (SHA256 sha = SHA256.Create())
            {
                foreach (string name in names)
                {
                    byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(deterministicSeed + ":" + name));
                    if ((a.Contains(name) && b.Contains(name)) || (hash[hash.Length - 1] & 1) == 1)
                        result.Add(new PawnGeneEntry(name, GeneLayer.Endo));
                }
            }
            return result.AsReadOnly();
        }

        private HashSet<string> HeritableEndo(List<PawnGeneEntry> entries)
        {
            var result = new HashSet<string>(StringComparer.Ordinal);
            foreach (PawnGeneEntry entry in entries)
                if (entry.Layer == GeneLayer.Endo && definitions[entry.DefName].Heritable) result.Add(entry.DefName);
            return result;
        }
    }
}
