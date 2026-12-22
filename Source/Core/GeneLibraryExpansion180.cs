using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Inheritance.Core
{
    public sealed class GeneLibraryBalanceSummary
    {
        public int TotalGenes { get; private set; }
        public int BaseCount { get; private set; }
        public int ImprovedCount { get; private set; }
        public int DistinctExclusionGroupCount { get; private set; }
        public int MaxPrerequisiteDepth { get; private set; }
        public ReadOnlyDictionary<string, int> CountByCulture { get; private set; }
        public ReadOnlyDictionary<GeneCategory, int> CountByCategory { get; private set; }
        public double AverageMetabolicEfficiency { get; private set; }
        public double AverageComplexity { get; private set; }

        internal GeneLibraryBalanceSummary(int total, int baseCount, int improved, int groups, int depth,
            IDictionary<string, int> cultures, IDictionary<GeneCategory, int> categories, long metabolism, long complexity)
        {
            TotalGenes = total; BaseCount = baseCount; ImprovedCount = improved;
            DistinctExclusionGroupCount = groups; MaxPrerequisiteDepth = depth;
            CountByCulture = new ReadOnlyDictionary<string, int>(new SortedDictionary<string, int>(cultures, StringComparer.Ordinal));
            CountByCategory = new ReadOnlyDictionary<GeneCategory, int>(new SortedDictionary<GeneCategory, int>(categories));
            AverageMetabolicEfficiency = (double)metabolism / total;
            AverageComplexity = (double)complexity / total;
        }
    }

    public static class InheritanceGeneExpansion180
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Prefixes = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[][] Names = {
            new string[] { "BastionFrame", "CrystalCycle", "SeismicFocus", "FortressCraft" },
            new string[] { "LivingFiber", "CompostCycle", "CanopySense", "RestorationCraft" },
            new string[] { "TemperedFrame", "ForgeCycle", "HeatFocus", "PrecisionCraft" },
            new string[] { "FrostFrame", "TundraCycle", "SnowFocus", "TrailCraft" },
            new string[] { "ReefFrame", "PurifierCycle", "EstuarySense", "ReefCraft" },
            new string[] { "WindFrame", "AirflowCycle", "FarSight", "WayfinderCraft" }
        };
        private static readonly string[][] Ja = {
            new string[] { "砦の骨格", "結晶循環", "地震集中感覚", "要塞工作" },
            new string[] { "生体繊維", "堆肥循環", "樹冠感覚", "生態修復" },
            new string[] { "鍛錬骨格", "炉熱循環", "熱源集中感覚", "精密工作" },
            new string[] { "霜原骨格", "凍土循環", "雪原集中感覚", "雪道踏破" },
            new string[] { "礁の骨格", "浄化循環", "河口感覚", "礁工作" },
            new string[] { "風の骨格", "気流循環", "遠望感覚", "航路開拓" }
        };
        private static readonly string[][] En = {
            new string[] { "Bastion frame", "Crystal cycle", "Seismic focus", "Fortress craft" },
            new string[] { "Living fiber", "Compost cycle", "Canopy sense", "Restoration craft" },
            new string[] { "Tempered frame", "Forge cycle", "Heat focus", "Precision craft" },
            new string[] { "Frost frame", "Tundra cycle", "Snow focus", "Trail craft" },
            new string[] { "Reef frame", "Purifier cycle", "Estuary sense", "Reef craft" },
            new string[] { "Wind frame", "Airflow cycle", "Far sight", "Wayfinder craft" }
        };
        private static string Name(int culture, int category, string tier)
        { return "INH_Gene_" + Prefixes[culture] + "_" + Names[culture][category] + "_" + tier; }

        public static ReadOnlyCollection<GeneDefinition> CreateExpansion72()
        {
            List<GeneDefinition> genes = new List<GeneDefinition>();
            for (int c = 0; c < Cultures.Length; c++)
                for (int i = 0; i < 4; i++)
                {
                    string effect = "inh_180_" + Cultures[c] + "_" + Names[c][i].ToLowerInvariant();
                    genes.Add(new GeneDefinition(Name(c, i, "Base"), Cultures[c], GeneTier.Base, (GeneCategory)i,
                        Ja[c][i], En[c][i], 0, 1, null, null, effect, null, true, true));
                    genes.Add(new GeneDefinition(Name(c, i, "Improved"), Cultures[c], GeneTier.Improved, (GeneCategory)i,
                        "改良" + Ja[c][i], "Improved " + En[c][i], -1, 2, null, Name(c, i, "Base"),
                        effect + "_improved", "increased_food_demand", true, true));
                    genes.Add(new GeneDefinition(Name(c, i, "Advanced"), Cultures[c], GeneTier.Improved, (GeneCategory)i,
                        "高度" + Ja[c][i], "Advanced " + En[c][i], -1, 3, null, Name(c, i, "Improved"),
                        effect + "_advanced", "increased_food_demand", true, true));
                }
            GeneLibraryEngine.ValidateCatalog(genes);
            return genes.AsReadOnly();
        }

        public static ReadOnlyCollection<GeneDefinition> CreateCombined180()
        {
            List<GeneDefinition> genes = new List<GeneDefinition>(InheritanceGeneExpansion108.CreateCombined108());
            genes.AddRange(CreateExpansion72());
            GeneLibraryEngine.ValidateCatalog(genes);
            return genes.AsReadOnly();
        }
        public static GeneLibraryEngine CreateEngine180() { return new GeneLibraryEngine(CreateCombined180()); }

        private static string[] Pair(int culture1, int category1, int culture2, int category2)
        {
            return new string[] { Name(culture1, category1, "Base"), Name(culture1, category1, "Improved"),
                Name(culture2, category2, "Base"), Name(culture2, category2, "Improved") };
        }
        public static ReadOnlyCollection<XenotypeTemplateDefinition> CreateStandardTwelveXenotypes()
        {
            List<XenotypeTemplateDefinition> result = new List<XenotypeTemplateDefinition>(InheritanceGeneExpansion108.CreateStandardEightXenotypes());
            result.Add(new XenotypeTemplateDefinition("INH_Xeno_FortressArtificer", "common", "重装要塞工", "Fortress artificer",
                "星墓と炉の工作技術を組み合わせた改良型。", "An artificer combining Starmound and Forge crafts.", false, Pair(0, 3, 2, 3)));
            result.Add(new XenotypeTemplateDefinition("INH_Xeno_BioPurifier", "common", "生態浄化師", "Bio purifier",
                "鉄樹と潮環の循環を組み合わせた改良型。", "A purifier combining Irontree and Tidering cycles.", false, Pair(1, 1, 4, 1)));
            result.Add(new XenotypeTemplateDefinition("INH_Xeno_HorizonPathfinder", "common", "遠境斥候", "Horizon pathfinder",
                "白冠と空標の踏破技術を組み合わせた改良型。", "A scout combining Whitecrown and Skymark trailcraft.", false, Pair(3, 3, 5, 3)));
            List<string> balanced = new List<string>();
            for (int c = 0; c < Cultures.Length; c++) balanced.Add(Name(c, c % 4, "Base"));
            balanced.Add(Name(0, 0, "Improved"));
            result.Add(new XenotypeTemplateDefinition("INH_Xeno_SphereArbiter", "common", "継承圏調停官", "Inheritance Sphere arbiter",
                "六文化の資質を均衡させた改良型。", "An arbiter balancing traits from all six cultures.", false, balanced));
            InheritanceGeneExpansion108.ValidateXenotypes(result, CreateEngine180());
            return result.AsReadOnly();
        }

        public static GeneLibraryBalanceSummary SummarizeCatalogBalance(IEnumerable<GeneDefinition> definitions)
        {
            if (definitions == null) throw new ArgumentNullException("definitions");
            List<GeneDefinition> genes = new List<GeneDefinition>(definitions);
            GeneLibraryEngine.ValidateCatalog(genes);
            Dictionary<string, GeneDefinition> map = new Dictionary<string, GeneDefinition>(StringComparer.Ordinal);
            SortedDictionary<string, int> cultures = new SortedDictionary<string, int>(StringComparer.Ordinal);
            SortedDictionary<GeneCategory, int> categories = new SortedDictionary<GeneCategory, int>();
            HashSet<string> groups = new HashSet<string>(StringComparer.Ordinal);
            int baseCount = 0, improved = 0, maxDepth = 0;
            long metabolism = 0, complexity = 0;
            foreach (GeneDefinition gene in genes)
            {
                map.Add(gene.DefName, gene);
                if (gene.Tier == GeneTier.Base) baseCount++; else improved++;
                int count;
                cultures.TryGetValue(gene.CultureKey, out count); cultures[gene.CultureKey] = count + 1;
                categories.TryGetValue(gene.Category, out count); categories[gene.Category] = count + 1;
                if (gene.ExclusionGroup != null) groups.Add(gene.ExclusionGroup);
                metabolism += gene.MetabolicEfficiency; complexity += gene.Complexity;
            }
            foreach (GeneDefinition gene in genes)
            {
                int depth = 0;
                GeneDefinition current = gene;
                while (current.PrerequisiteGeneDefName != null)
                { depth++; current = map[current.PrerequisiteGeneDefName]; }
                if (depth > maxDepth) maxDepth = depth;
            }
            return new GeneLibraryBalanceSummary(genes.Count, baseCount, improved, groups.Count, maxDepth,
                cultures, categories, metabolism, complexity);
        }
    }
}
