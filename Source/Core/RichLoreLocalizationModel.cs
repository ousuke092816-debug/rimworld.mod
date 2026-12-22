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
    public sealed class RichLoreLocalizationBundle
    {
        public string EnglishXml { get; private set; }
        public string JapaneseXml { get; private set; }
        public string Sha256 { get; private set; }
        public int EntryCount { get; private set; }
        internal RichLoreLocalizationBundle(string english, string japanese, string hash, int count)
        { EnglishXml = english; JapaneseXml = japanese; Sha256 = hash; EntryCount = count; }
    }

    // A keyed-text catalogue; publishing or connecting these keys to game defs is a separate step.
    public static class RichLoreLocalizationModel
    {
        private sealed class Pair
        {
            public readonly string En;
            public readonly string Ja;
            public Pair(string en, string ja) { En = en; Ja = ja; }
        }

        private static readonly Dictionary<string, Pair> Cultures = new Dictionary<string, Pair>(StringComparer.Ordinal) {
            { "starmound", new Pair("Stone, layered records and patient repair shape Starmound craft.", "星墓の技には、石と積み重ねた記録、辛抱強い修繕の心が宿る。") },
            { "irontree", new Pair("Irontree craft grows from a tradition of roots, living fibres and careful cultivation.", "鉄樹の技は、根と生きた繊維を育てる暮らしから生まれた。") },
            { "forge", new Pair("Forge artisans prize tempered metal and the hard-won utility of heat.", "炉の職人は、鍛えた金属と熱から生まれる実用を尊ぶ。") },
            { "whitecrown", new Pair("Whitecrown work carries the marks of cold roads, fur and watchful guardians.", "白冠の品には、寒い街道と毛皮、見張りを続ける護衛の暮らしが刻まれている。") },
            { "tidering", new Pair("Tidering craft follows the rhythm of salt water and the changing shore.", "潮環の技は、塩水と移ろう海岸のリズムに寄り添う。") },
            { "skymark", new Pair("Skymark makers favor light structures, clear signals and the long view.", "空標の作り手は、軽い構造と明瞭な合図、遠くを見通す工夫を大切にする。") }
        };

        // Sentences follow the catalogue's ten-item order within each culture.
        private static readonly string[][] ItemEnglish = {
            new string[] {
                "Its thick stone offers cover, though raising it takes time.", "It shelters records, but needs ample floor space.", "It supports repair layer by layer, at the cost of being difficult to move.", "It marks a settlement from afar, though its components are expensive.", "It delivers a powerful blow, but its swing is slow.", "It launches hard projectiles, though reloading takes time.", "It offers substantial protection, but its weight is a burden.", "It keeps a record keeper warm, though it cannot match heavy armor.", "It preserves records for a long journey through time, but is heavy to carry.", "It helps preserve supplies, but is no substitute for food." },
            new string[] {
                "It shelters cultivation, though tending it takes steady work.", "Its woven roots guard a passage, but fire remains a danger.", "It makes a place for treatment, provided it is kept clean.", "It turns sap into useful material, though fermentation takes time.", "Its reach keeps an opponent at distance, but cramped rooms make it awkward.", "It offers a quiet ranged attack, at the expense of striking power.", "Its natural covering protects the wearer, though less than heavy metal armor.", "It covers and filters the face, but can restrict the wearer's view.", "It provides material for further work, though high heat can damage it.", "It carries a preserved fungal culture, but must be kept dry." },
            new string[] {
                "It supports work at high heat, but consumes considerable fuel.", "It shields a work area from heat, though its heavy construction takes effort.", "It supports heavy forging, but is difficult to relocate.", "It makes use of waste heat, provided its machinery is maintained.", "Its impact is formidable, but attacks are slow.", "Its shot spreads at close range, but it is poorly suited to distant targets.", "It protects the wearer at hot work, though its weight restricts movement.", "It shields the face from working dust, but narrows the field of view.", "It supplies metal for forging, though the ingot is heavy.", "It insulates against heat, but a hard impact can crack it." },
            new string[] {
                "It gives watchers a view of the road, though it takes substantial materials to build.", "It gives a council room to meet, but occupies considerable space.", "It supports the drying of fur, though the weather can disrupt the work.", "It helps furnish a guard lodge, but consumes building materials.", "Its long reach keeps danger at a distance, though it is awkward at close quarters.", "It supports repeated shots, but its mechanism needs careful maintenance.", "It shelters the wearer from cold, though heat makes it uncomfortable.", "It protects the head, but must be adjusted around horns and different head shapes.", "Its warm weave travels well when dry, but needs protection from moisture.", "It preserves meat for travel, though preparation takes time." },
            new string[] {
                "It supports the treatment of brine, but the equipment needs cleaning.", "It gives the shore a barrier, though its materials are heavy.", "It stores water for later use, but needs a wide site.", "It dries coastal produce, though wet weather can interrupt the work.", "Its reach helps hold an opponent away, but close handling is awkward.", "It concentrates a stream of water, though supplies and maintenance are demanding.", "It sheds water from the wearer, but is vulnerable to fire.", "It protects feet from salt, though the fit needs adjustment for different feet.", "It helps preserve supplies, but must be kept away from damp.", "It resists water, though heat can damage the fabric." },
            new string[] {
                "It gives observers a distant view, though construction requires materials.", "It marks wind and signals, but stands exposed to the weather.", "It supports light gliding equipment, though hard impacts can break it.", "It supports delicate maintenance, but calls for costly components.", "It favors accuracy at long range, though it handles poorly up close.", "It is light to carry and useful for signaling, but struggles against heavy armor.", "It keeps wind off without much weight, though it offers limited armor.", "It protects eyes and hearing, but can reduce awareness of the surroundings.", "It serves precision optics, though a sharp impact can break it.", "It makes a light structural material, but resists heavy impacts poorly." }
        };
        private static readonly string[] CultureOrder = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[][] ItemNames = {
            new string[] { "StarmoundSteleWall", "StarmoundArchive", "StarmoundRepairBench", "StarmoundAnchorLamp", "StarmoundHammer", "StarmoundEchoGun", "StarmoundArmor", "StarmoundMantle", "StarmoundTablet", "StarmoundSalt" },
            new string[] { "IrontreeGreenhouse", "IrontreeFence", "IrontreeBed", "IrontreeVat", "IrontreeSpear", "IrontreeBlowgun", "IrontreeCoat", "IrontreeHood", "IrontreeSap", "IrontreeFungus" },
            new string[] { "ForgeFurnace", "ForgeShieldWall", "ForgeAnvil", "ForgeGenerator", "ForgeMaul", "ForgeShotgun", "ForgeArmor", "ForgeMask", "ForgeIron", "ForgeCeramic" },
            new string[] { "WhitecrownWatchtower", "WhitecrownTable", "WhitecrownRack", "WhitecrownFloor", "WhitecrownSpear", "WhitecrownBow", "WhitecrownCoat", "WhitecrownHelm", "WhitecrownTextile", "WhitecrownMeat" },
            new string[] { "TideringPurifier", "TideringSeawall", "TideringBasin", "TideringRack", "TideringHarpoon", "TideringWaterJet", "TideringCoat", "TideringBoots", "TideringSalt", "TideringMembrane" },
            new string[] { "SkymarkTower", "SkymarkSignal", "SkymarkFrame", "SkymarkBench", "SkymarkRifle", "SkymarkSword", "SkymarkCoat", "SkymarkGoggles", "SkymarkLens", "SkymarkFrameGood" }
        };

        private static string ItemJapanese(CultureContentItem item)
        {
            // These two source phrases are the catalogue's authored Japanese benefit and cost.
            string[] parts = item.DescriptionJa.Split('。');
            if (parts.Length < 3 || !parts[2].StartsWith("代償：", StringComparison.Ordinal)) throw new InvalidOperationException("Unexpected item text: " + item.DefName);
            return Cultures[item.CultureKey].Ja + item.LabelJa + "は、" + parts[1] + "。ただし、" + parts[2].Substring(3) + "。";
        }

        private static Pair GeneTradeoff(GeneDefinition gene)
        {
            Pair detail;
            switch (gene.TradeoffTag)
            {
                case null: detail = new Pair("Its basic form has no separate drawback recorded; its narrow focus is not a cure for every hardship.", "基礎型に固有の欠点は記録されていないが、一つの適性ですべての困難を越えられるわけではない。"); break;
                case "movement_cost": detail = new Pair("Its strength comes with a cost to movement.", "力強さの一方で、動きには負担がかかる。"); break;
                case "slow_recovery": detail = new Pair("Recovery may be slow.", "回復には時間がかかる。"); break;
                case "sensory_strain": detail = new Pair("Its sensitivity can place strain on the senses.", "敏感な感覚には負担も伴う。"); break;
                case "food_cost": case "increased_food_demand": detail = new Pair("The adaptation calls for more food.", "この適応には、より多くの食料が必要になる。"); break;
                case "infection_sensitivity": detail = new Pair("The adaptation brings sensitivity to infection.", "その適応には感染への弱さが伴う。"); break;
                case "light_dependence": detail = new Pair("Its rhythm depends on access to light.", "その営みは光を得られる環境に左右される。"); break;
                case "recovery_cost": detail = new Pair("Recovery carries a cost of its own.", "回復にもそれ相応の負担が伴う。"); break;
                case "cold_sensitivity": detail = new Pair("Cold remains a particular vulnerability.", "寒さには弱い。"); break;
                case "fatigue": detail = new Pair("Sustained effort brings fatigue.", "力を使い続ければ疲労が重なる。"); break;
                case "heat_sensitivity": detail = new Pair("Heat remains a particular vulnerability.", "暑さには弱い。"); break;
                case "sensory_overload": detail = new Pair("Too much stimulation can overwhelm the senses.", "刺激が強すぎると感覚を持て余すことがある。"); break;
                case "dryness_sensitivity": detail = new Pair("Dry conditions are a particular vulnerability.", "乾燥した環境には弱い。"); break;
                case "hydration_demand": detail = new Pair("It brings a greater need for water.", "その分、水分をより多く必要とする。"); break;
                case "melee_vulnerability": detail = new Pair("Close combat remains a vulnerability.", "接近戦には弱さが残る。"); break;
                default: throw new InvalidOperationException("Unknown gene tradeoff: " + gene.TradeoffTag);
            }
            if (gene.MetabolicEfficiency < 0 && gene.TradeoffTag != "food_cost" && gene.TradeoffTag != "increased_food_demand")
                return new Pair(detail.En + " Its metabolic cost also increases food demand.", detail.Ja + "さらに代謝の負担によって食料需要が増える。");
            return detail;
        }

        private static Pair GeneDescription(GeneDefinition gene)
        {
            Pair tradeoff = GeneTradeoff(gene);
            Pair aptitude = GeneAptitude(gene);
            string en = Cultures[gene.CultureKey].En + " Known as " + gene.DisplayNameEn + ", this inheritance " + aptitude.En + ". " + tradeoff.En;
            string ja = Cultures[gene.CultureKey].Ja + gene.DisplayNameJa + "と呼ばれるこの遺伝子は、" + aptitude.Ja + "。" + tradeoff.Ja;
            return new Pair(en, ja);
        }

        // Descriptions are keyed by the catalogue's stable concept, never by row order.
        // They describe the intended aptitude; the catalogue does not establish native stat values.
        private static Pair GeneAptitude(GeneDefinition gene)
        {
            string[] parts = gene.DefName.Split('_');
            string concept = parts.Length == 5 && parts[3] == "H7" ? parts[4] : parts.Length == 5 ? parts[3] : null;
            Pair result;
            if (concept == null || !GeneAptitudes.TryGetValue(concept, out result))
                throw new InvalidOperationException("Unknown gene lore concept: " + gene.DefName);
            return result;
        }

        private static readonly Dictionary<string, Pair> GeneAptitudes = new Dictionary<string, Pair>(StringComparer.Ordinal) {
            { "MineralSkin", new Pair("favors a mineral hide and a substantial frame", "鉱物質の皮膚と大きな体格を育む") },
            { "LowMetabolism", new Pair("favors endurance through a restrained metabolism", "代謝を抑えた持久力を育む") },
            { "StoneSense", new Pair("attunes its bearer to stone and the ground beneath", "石や足元の地盤を感じ取る") },
            { "HeavyRepair", new Pair("suits the bearer to repair under heavy loads", "重い荷を扱う修繕に向く") },
            { "SymbioticSkin", new Pair("joins the skin to a symbiotic living community", "皮膚に共生する生き物との結びつきを育む") },
            { "PlantMetabolism", new Pair("reflects a plantlike approach to sustaining the body", "植物を思わせる身体の営みを受け継ぐ") },
            { "RootSense", new Pair("attunes the senses to roots beneath the soil", "土の下に伸びる根を感じ取る") },
            { "AgrarianRecovery", new Pair("favors recovery in a life of cultivation", "耕作を続ける暮らしの中での回復に向く") },
            { "HeavyFrame", new Pair("builds a powerful muscular frame", "力強い筋骨を育む") },
            { "HeatMetabolism", new Pair("favors a metabolism adapted to heat", "熱に適応した代謝を育む") },
            { "HeatSense", new Pair("attunes the bearer to sources of heat", "熱源を感じ取る") },
            { "MiningStrength", new Pair("favors strength for demanding mining work", "負担の大きい採掘に向く力を育む") },
            { "HornedFurFrame", new Pair("combines a mobile frame with fur and horns", "毛皮と角を備えた機動的な体格を育む") },
            { "ColdEndurance", new Pair("favors endurance in the cold", "寒さに耐える力を育む") },
            { "KeenSenses", new Pair("sharpens awareness of the surroundings", "周囲を鋭く感じ取る") },
            { "GuardReflex", new Pair("favors a guard's quick response to danger", "危険に素早く応じる護衛の資質を育む") },
            { "SaltMembrane", new Pair("favors a membrane resistant to salt", "塩に強い膜を育む") },
            { "Osmoregulation", new Pair("helps regulate the body's water and salts", "体内の水分と塩分の調整に向く") },
            { "AmphibiousBalance", new Pair("favors balance between land and water", "水辺と陸地での平衡感覚を育む") },
            { "CoastalMobility", new Pair("favors movement along the coast", "海岸での移動に向く") },
            { "LightFrame", new Pair("favors a light, agile frame", "軽く動きやすい体格を育む") },
            { "HighAltitude", new Pair("favors life in the thin air of high places", "空気の薄い高地での暮らしに向く") },
            { "MotionSenses", new Pair("attunes sight and hearing to movement", "動きを捉える視覚と聴覚を育む") },
            { "RangedAim", new Pair("favors careful aim at a distance", "遠くを狙うための集中を育む") },
            { "StrataFrame", new Pair("favors a frame inspired by layered stone", "重なる地層を思わせる骨格を育む") },
            { "MineralReserve", new Pair("favors the storage of mineral reserves", "鉱物を蓄える資質を育む") },
            { "FaultHearing", new Pair("attunes hearing to the shifting ground", "地盤の変化を聞き取る感覚を育む") },
            { "MasonryGrip", new Pair("favors a grip suited to masonry", "石工の仕事に向く握力を育む") },
            { "BarkFrame", new Pair("favors a frame reminiscent of protective bark", "身を守る樹皮を思わせる骨格を育む") },
            { "NutrientCycle", new Pair("favors the cycling of nutrients", "養分を巡らせる営みを育む") },
            { "SporeSense", new Pair("attunes the senses to spores", "胞子を感じ取る感覚を育む") },
            { "CultivatorGrip", new Pair("favors hands suited to cultivation", "栽培に向く手の力を育む") },
            { "FurnaceFrame", new Pair("favors a frame shaped by furnace traditions", "炉の伝統を映す骨格を育む") },
            { "ThermalReserve", new Pair("favors the retention of warmth", "熱を蓄える資質を育む") },
            { "EmberVision", new Pair("attunes vision to embers and their glow", "火種の光を捉える視覚を育む") },
            { "SmithGrip", new Pair("favors a grip suited to smithing", "鍛冶に向く握力を育む") },
            { "SnowFrame", new Pair("favors a frame suited to snowy country", "雪国の暮らしに向く骨格を育む") },
            { "WinterReserve", new Pair("favors reserves for the long winter", "長い冬を越すための蓄えを育む") },
            { "DriftHearing", new Pair("attunes hearing to a world of wind and snow", "風雪の中で聞き取る感覚を育む") },
            { "SentinelGrip", new Pair("favors a sentinel's steady grip", "歩哨の確かな握力を育む") },
            { "TideFrame", new Pair("favors a frame shaped by life beside the tide", "潮の満ち引きに寄り添う骨格を育む") },
            { "WaterReserve", new Pair("favors the retention of water", "水分を蓄える資質を育む") },
            { "CurrentSense", new Pair("attunes the senses to water currents", "水の流れを感じ取る") },
            { "SailorGrip", new Pair("favors a sailor's grip", "船乗りの握力を育む") },
            { "GliderFrame", new Pair("favors a light frame inspired by gliding", "滑空を思わせる軽い骨格を育む") },
            { "OxygenReserve", new Pair("favors reserves for thin air", "薄い空気の中での蓄えを育む") },
            { "HorizonVision", new Pair("favors a watchful eye on the horizon", "地平を見渡す視覚を育む") },
            { "ClimberGrip", new Pair("favors a climber's secure grip", "登攀に向く確かな握力を育む") },
            { "BastionFrame", new Pair("favors a defensive, bastionlike frame", "砦を思わせる守りの骨格を育む") },
            { "CrystalCycle", new Pair("favors a cycle associated with crystal", "結晶にちなむ循環を育む") },
            { "SeismicFocus", new Pair("attunes attention to vibrations in the ground", "地面の振動に意識を向ける") },
            { "FortressCraft", new Pair("favors the craft of building defenses", "防壁を築く工作に向く") },
            { "LivingFiber", new Pair("favors a frame of living fibers", "生きた繊維を思わせる身体を育む") },
            { "CompostCycle", new Pair("reflects the renewal of nutrients through compost", "堆肥を通じた養分の循環を映す") },
            { "CanopySense", new Pair("attunes the senses to the forest canopy", "森の樹冠を感じ取る") },
            { "RestorationCraft", new Pair("favors the patient work of ecological restoration", "生態を地道に修復する仕事に向く") },
            { "TemperedFrame", new Pair("favors a frame likened to tempered metal", "鍛えた金属になぞらえた骨格を育む") },
            { "ForgeCycle", new Pair("reflects a cycle inspired by the heat of the forge", "炉の熱にならう循環を育む") },
            { "HeatFocus", new Pair("attunes attention to sources of heat", "熱源に意識を向ける") },
            { "PrecisionCraft", new Pair("favors careful, precise craftsmanship", "慎重で精密な工作に向く") },
            { "FrostFrame", new Pair("favors a frame associated with frozen country", "霜に覆われた土地にちなむ骨格を育む") },
            { "TundraCycle", new Pair("reflects a cycle adapted to tundra life", "凍土の暮らしに根ざした循環を育む") },
            { "SnowFocus", new Pair("favors attention to conditions on snow", "雪原の状況に意識を向ける") },
            { "TrailCraft", new Pair("favors finding a path across snow", "雪道を踏破する技に向く") },
            { "ReefFrame", new Pair("favors a frame inspired by coastal reefs", "沿岸の礁を思わせる骨格を育む") },
            { "PurifierCycle", new Pair("reflects a cycle devoted to purification", "浄化にちなむ循環を育む") },
            { "EstuarySense", new Pair("attunes the senses to the changing estuary", "移ろう河口の環境を感じ取る") },
            { "ReefCraft", new Pair("favors work among coastal reefs", "沿岸の礁での工作に向く") },
            { "WindFrame", new Pair("favors a frame inspired by the wind", "風を思わせる骨格を育む") },
            { "AirflowCycle", new Pair("reflects the movement of air in its cycle", "気流になぞらえた循環を育む") },
            { "FarSight", new Pair("favors seeing into the distance", "遠くを見渡す感覚を育む") },
            { "WayfinderCraft", new Pair("favors finding routes through unfamiliar country", "見知らぬ土地で道を見つける技に向く") },
            { "AegisFrame", new Pair("favors a protective frame", "身を守る骨格を育む") },
            { "ShockBracing", new Pair("favors bracing against sudden shocks", "急な衝撃を支える力を育む") },
            { "ImpactDamping", new Pair("favors absorbing the force of an impact", "衝撃を和らげる資質を育む") },
            { "SiegeStability", new Pair("favors stability under the strain of a siege", "攻城戦の負担に耐える安定性を育む") },
            { "VanguardArmor", new Pair("favors protection for the front line", "前衛を支える防護の資質を育む") },
            { "ReserveCycle", new Pair("favors maintaining a reserve of energy", "活力を蓄える循環を育む") },
            { "RecoveryReserve", new Pair("favors keeping reserves for recovery", "回復に備えた蓄えを育む") },
            { "EnergyRegulation", new Pair("favors regulating the body's energy", "身体の活力を調整する資質を育む") },
            { "EnduranceCycle", new Pair("favors a cycle built around endurance", "持久力を支える循環を育む") },
            { "ExpeditionReserve", new Pair("favors keeping reserves for a long expedition", "長い遠征に備えた蓄えを育む") },
            { "ArchiveSense", new Pair("favors an affinity for records", "記録に親しむ感覚を育む") },
            { "SignalDiscrimination", new Pair("favors distinguishing one signal from another", "異なる信号を見分ける力を育む") },
            { "PatternRecognition", new Pair("favors recognizing patterns", "模様や規則性を読み取る力を育む") },
            { "ThreatAwareness", new Pair("favors awareness of danger", "危険を察知する感覚を育む") },
            { "DeepRecall", new Pair("favors the recall of deeply held memories", "深く刻まれた記憶を呼び起こす力を育む") },
            { "ExpeditionCraft", new Pair("favors the practical skills of an expedition", "遠征で役立つ実践的な技を育む") },
            { "TerrainHandling", new Pair("favors adapting to difficult terrain", "険しい地形に対応する力を育む") },
            { "PrecisionControl", new Pair("favors careful control of fine movements", "細かな動きを正確に制御する力を育む") },
            { "TeamCoordination", new Pair("favors coordination with companions", "仲間と息を合わせる力を育む") },
            { "FieldAdaptation", new Pair("favors adapting to conditions in the field", "野外の状況に対応する力を育む") }
        };

        private static Pair XenotypeDescription(XenotypeTemplateDefinition xeno, IDictionary<string, GeneDefinition> genes)
        {
            int metabolism = 0;
            HashSet<string> origins = new HashSet<string>(StringComparer.Ordinal);
            foreach (string name in xeno.GeneDefNames) { metabolism += genes[name].MetabolicEfficiency; origins.Add(genes[name].CultureKey); }
            string en = "Within the Inheritance Sphere, " + xeno.DisplayNameEn + " brings together an inheritance suited to a particular way of life. " + xeno.DescriptionEn + " ";
            string ja = "継承圏において、" + xeno.DisplayNameJa + "は、それぞれの暮らしに合わせた資質を組み合わせた遺伝子型だ。" + xeno.DescriptionJa;
            foreach (string culture in CultureOrder)
                if (origins.Contains(culture)) { en += Cultures[culture].En + " "; ja += Cultures[culture].Ja; }
            if (metabolism < 0) { en += "Its combined metabolic burden calls for more food; plan supplies before a long assignment."; ja += "組み合わせた遺伝子の代謝負担によって食料需要が増えるため、長い任務では備蓄が欠かせない。"; }
            else { en += "Its selected genes carry no net metabolic penalty, but a focused inheritance is no substitute for preparation."; ja += "選ばれた遺伝子の代謝負担は合計で増えないが、得意な資質だけに頼らず備えたい。"; }
            return new Pair(en, ja);
        }

        private static void Add(SortedDictionary<string, Pair> values, string key, string en, string ja)
        {
            XmlConvert.VerifyNCName(key);
            if (String.IsNullOrWhiteSpace(en) || String.IsNullOrWhiteSpace(ja)) throw new InvalidOperationException("Empty localization: " + key);
            foreach (char c in en + ja) if (Char.IsControl(c)) throw new InvalidOperationException("Control character in " + key);
            values.Add(key, new Pair(en, ja));
        }

        private sealed class Utf8Writer : StringWriter
        { public override Encoding Encoding { get { return new UTF8Encoding(false); } } }

        private static string Write(SortedDictionary<string, Pair> values, bool japanese)
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                XmlWriterSettings settings = new XmlWriterSettings(); settings.Encoding = new UTF8Encoding(false); settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
                using (XmlWriter writer = XmlWriter.Create(output, settings))
                {
                    writer.WriteStartDocument(); writer.WriteStartElement("LanguageData");
                    foreach (KeyValuePair<string, Pair> value in values) writer.WriteElementString(value.Key, japanese ? value.Value.Ja : value.Value.En);
                    writer.WriteEndElement(); writer.WriteEndDocument();
                }
                return output.ToString();
            }
        }

        // Hash: ASCII decimal UTF-8 byte length, ':', EN bytes, then the same framing for JA.
        private static string Digest(string en, string ja)
        {
            byte[] a = Encoding.UTF8.GetBytes(en), b = Encoding.UTF8.GetBytes(ja);
            using (MemoryStream stream = new MemoryStream())
            using (SHA256 sha = SHA256.Create())
            {
                byte[] length = Encoding.ASCII.GetBytes(a.Length.ToString(CultureInfo.InvariantCulture) + ":"); stream.Write(length, 0, length.Length); stream.Write(a, 0, a.Length);
                length = Encoding.ASCII.GetBytes(b.Length.ToString(CultureInfo.InvariantCulture) + ":"); stream.Write(length, 0, length.Length); stream.Write(b, 0, b.Length);
                byte[] hash = sha.ComputeHash(stream.ToArray());
                StringBuilder result = new StringBuilder(64); foreach (byte value in hash) result.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public static RichLoreLocalizationBundle CreateStandard()
        {
            SortedDictionary<string, Pair> values = new SortedDictionary<string, Pair>(StringComparer.Ordinal);
            ReadOnlyCollection<CultureContentItem> items = SixCultureContentCatalogue.CreateStandard60();
            ReadOnlyCollection<GeneDefinition> genes = InheritanceGeneExpansion300.CreateCombined300();
            ReadOnlyCollection<XenotypeTemplateDefinition> xenotypes = InheritanceGeneExpansion300.CreateStandardSixteenXenotypes();
            if (items.Count != 60 || genes.Count != 300 || xenotypes.Count != 16) throw new InvalidOperationException("Unexpected standard catalogue size.");
            int[] cultureCounts = new int[CultureOrder.Length];
            foreach (CultureContentItem item in items)
            {
                int index = Array.IndexOf(CultureOrder, item.CultureKey);
                if (index < 0) throw new InvalidOperationException("Unexpected culture catalogue.");
                int separator = item.DefName.LastIndexOf('_');
                int slot = Array.IndexOf(ItemNames[index], item.DefName.Substring(separator + 1));
                if (slot < 0) throw new InvalidOperationException("Unknown item lore: " + item.DefName);
                cultureCounts[index]++;
                string en = Cultures[item.CultureKey].En + " " + ItemEnglish[index][slot];
                Add(values, item.TranslationKeyPrefix + "_Label", item.LabelEn, item.LabelJa);
                Add(values, item.TranslationKeyPrefix + "_Description", en, ItemJapanese(item));
            }
            foreach (int count in cultureCounts) if (count != 10) throw new InvalidOperationException("Unexpected culture catalogue size.");
            Dictionary<string, GeneDefinition> geneMap = new Dictionary<string, GeneDefinition>(StringComparer.Ordinal);
            foreach (GeneDefinition gene in genes)
            {
                geneMap.Add(gene.DefName, gene);
                Pair description = GeneDescription(gene);
                Add(values, "INH_GeneLabel_" + gene.DefName, gene.DisplayNameEn, gene.DisplayNameJa);
                Add(values, "INH_GeneDesc_" + gene.DefName, description.En, description.Ja);
            }
            foreach (XenotypeTemplateDefinition xeno in xenotypes)
            {
                Pair description = XenotypeDescription(xeno, geneMap);
                Add(values, "INH_XenoLabel_" + xeno.DefName, xeno.DisplayNameEn, xeno.DisplayNameJa);
                Add(values, "INH_XenoDesc_" + xeno.DefName, description.En, description.Ja);
            }
            string english = Write(values, false), japanese = Write(values, true);
            LocalizationAuditReport audit = LocalizationGlossaryAndParityAuditor.Audit(english, japanese);
            if (!audit.Passed || audit.Issues.Count != 0) throw new InvalidOperationException("Localization audit failed: " + LocalizationAuditReportXmlCodec.Write(audit));
            return new RichLoreLocalizationBundle(english, japanese, Digest(english, japanese), values.Count);
        }
    }
}
