using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Inheritance.Core
{
    public static class InheritanceGeneExpansion300
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Prefixes = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Names = {
            "AegisFrame", "ShockBracing", "ImpactDamping", "SiegeStability", "VanguardArmor",
            "ReserveCycle", "RecoveryReserve", "EnergyRegulation", "EnduranceCycle", "ExpeditionReserve",
            "ArchiveSense", "SignalDiscrimination", "PatternRecognition", "ThreatAwareness", "DeepRecall",
            "ExpeditionCraft", "TerrainHandling", "PrecisionControl", "TeamCoordination", "FieldAdaptation"
        };
        private static readonly string[] Japanese = {
            "守護骨格", "衝撃支持", "衝撃緩和", "攻城安定", "前衛防護",
            "予備循環", "回復備蓄", "エネルギー調節", "持久循環", "遠征備蓄",
            "記録感覚", "信号識別", "模様認識", "脅威察知", "深層記憶",
            "遠征技能", "地形対応", "精密制御", "連携調整", "野外適応"
        };
        private static readonly string[] English = {
            "Aegis frame", "Shock bracing", "Impact damping", "Siege stability", "Vanguard armor",
            "Reserve cycle", "Recovery reserve", "Energy regulation", "Endurance cycle", "Expedition reserve",
            "Archive sense", "Signal discrimination", "Pattern recognition", "Threat awareness", "Deep recall",
            "Expedition craft", "Terrain handling", "Precision control", "Team coordination", "Field adaptation"
        };

        private static string Name(int culture, int index)
        {
            return "INH_Gene_" + Prefixes[culture] + "_H7_" + Names[index];
        }

        public static ReadOnlyCollection<GeneDefinition> CreateExpansion120()
        {
            List<GeneDefinition> genes = new List<GeneDefinition>();
            for (int culture = 0; culture < Cultures.Length; culture++)
            {
                for (int index = 0; index < Names.Length; index++)
                {
                    int category = index / 5;
                    int slot = index % 5;
                    bool isBase = slot == 0 || (category < 2 && slot == 1);
                    string prerequisite = isBase ? null : Name(culture, category * 5);
                    string effect = "inh_h7_" + Cultures[culture] + "_" + Names[index].ToLowerInvariant();
                    genes.Add(new GeneDefinition(Name(culture, index), Cultures[culture],
                        isBase ? GeneTier.Base : GeneTier.Improved, (GeneCategory)category,
                        CanonicalCultureNames.Get(Prefixes[culture].ToLowerInvariant(), true) + "の" + Japanese[index], Prefixes[culture] + " " + English[index],
                        isBase ? 0 : -1, isBase ? 1 : 2, null, prerequisite, effect,
                        isBase ? null : "increased_food_demand", true, true));
                }
            }
            GeneLibraryEngine.ValidateCatalog(genes);
            return genes.AsReadOnly();
        }

        public static ReadOnlyCollection<GeneDefinition> CreateCombined300()
        {
            List<GeneDefinition> genes = new List<GeneDefinition>(InheritanceGeneExpansion180.CreateCombined180());
            genes.AddRange(CreateExpansion120());
            GeneLibraryEngine.ValidateCatalog(genes);
            return genes.AsReadOnly();
        }

        public static GeneLibraryEngine CreateEngine300()
        {
            return new GeneLibraryEngine(CreateCombined300());
        }

        private static string[] Pair(int firstCulture, int firstIndex, int secondCulture, int secondIndex)
        {
            return new string[] { Name(firstCulture, firstIndex / 5 * 5), Name(firstCulture, firstIndex),
                Name(secondCulture, secondIndex / 5 * 5), Name(secondCulture, secondIndex) };
        }

        public static ReadOnlyCollection<XenotypeTemplateDefinition> CreateStandardSixteenXenotypes()
        {
            List<XenotypeTemplateDefinition> result = new List<XenotypeTemplateDefinition>(InheritanceGeneExpansion180.CreateStandardTwelveXenotypes());
            result.Add(new XenotypeTemplateDefinition("INH_Xeno_CataclysmVanguard", "common", "対還元群前衛", "Cataclysm vanguard against the Reduction Swarm",
                "衝撃に耐え前線を支える専門型。", "A specialist built to withstand impacts and support the front line.", false, Pair(0, 4, 3, 13)));
            result.Add(new XenotypeTemplateDefinition("INH_Xeno_DeepArchiveSage", "common", "深層記録賢者", "Deep archive sage",
                "深層の記録と模様を読み解く専門型。", "A specialist in deep records and pattern recognition.", false, Pair(1, 12, 5, 14)));
            result.Add(new XenotypeTemplateDefinition("INH_Xeno_ThermalColossus", "common", "炉心重工体", "Thermal colossus",
                "炉の持久力と精密な重作業に適した専門型。", "A specialist for endurance and precise heavy work at the forge.", false, Pair(2, 8, 2, 17)));
            result.Add(new XenotypeTemplateDefinition("INH_Xeno_TideStrider", "common", "潮環遠征歩兵", "Tide strider",
                "潮環の野外適応と遠征備蓄を備えた専門型。", "An expedition specialist with field adaptation and reserves.", false, Pair(4, 9, 4, 19)));
            InheritanceGeneExpansion108.ValidateXenotypes(result, CreateEngine300());
            return result.AsReadOnly();
        }
    }
}
