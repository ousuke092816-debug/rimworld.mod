using System;
using System.Collections.Generic;

namespace Inheritance.World
{
    // Each row has six regional markets and twelve villages, in matching language order.
    internal static class LocalNames
    {
        private static readonly string[][] Ja = {
            "星見台|月影市|天文院|古碑の門|夜明けの庭|銀河原|星降村|三日月の丘|石灯の里|北星峠|月読沢|碑文谷|夕星村|祈りの泉|白石の宿|流星野|夜露の森|遠見塚".Split('|'),
            "深根市|若木の庭|緑陰市|大枝の門|木霊の市|年輪の町|小枝村|木立の里|芽吹野|森守村|青葉沢|古根谷|樹皮の丘|朝露村|木の実平|緑風の宿|根橋村|若葉の泉".Split('|'),
            "赤鉄市|鋼門|火床の町|金床市|大炉谷|銅橋の市|炭焼村|火花の里|鉄砂沢|黒岩村|赤土の丘|煙の峠|打鉄村|石炭谷|火守の宿|鉱石平|灰野村|小炉の里".Split('|'),
            "白銀市|雪の宮|霜柱の門|氷河市|白峰の町|冬の庭|雪解村|氷見沢|白雲の里|冬木立|雪原の宿|霜月村|銀峰峠|北風平|氷鏡湖|白鳥村|朝霜谷|雪灯の丘".Split('|'),
            "潮待港|青波市|真珠の町|大橋港|海鳴市|月潮の港|貝浜村|潮風の里|小舟浦|波音村|白浜の宿|海鳥岬|塩田村|青海の入り江|帆影島|朝市浜|夕波の里|灯台下".Split('|'),
            "天路市|風見台|青空の門|高原市|雲上の町|飛行庭|風待村|雲見峠|空渡りの里|羽根野|高台村|風車の丘|朝雲谷|青羽村|遠空の宿|星風平|夕空台|風音の泉".Split('|')
        };
        private static readonly string[][] En = {
            "Starwatch|Moonshadow|Astral Hall|Stele Gate|Dawn Court|Silverstrand|Starfall|Crescent Hill|Stonelamp|Northstar Pass|Moonbrook|Inscription Vale|Evenstar|Prayer Spring|Whitestone Rest|Meteor Field|Nightdew Wood|Farwatch Cairn".Split('|'),
            "Deeproot|Sapling Court|Greenshade|Boughgate|Echo Grove|Ringwood|Twigstead|The Copse|Budfield|Forestward|Leafbrook|Oldroot Glen|Bark Hill|Morningdew|Nutwood Plain|Greenwind Rest|Rootbridge|Newleaf Spring".Split('|'),
            "Rediron|Steelgate|Hearthstead|Anvil Market|Greatkiln|Copperbridge|Charcoal Hollow|Sparks End|Ironsand Creek|Blackrock|Redclay Hill|Smokepass|Hammerfall|Coal Vale|Firewatch Inn|Ore Plain|Ashfield|Little Hearth".Split('|'),
            "Silversnow|Snow Palace|Frostgate|Glacier Reach|Whitepeak|Winter Court|Snowmelt|Icebrook|Whitecloud|Winterwood|Snowfield Rest|Frostmoon|Silverpeak Pass|Northwind Plain|Mirrorice Lake|Swanstead|Hoarfrost Vale|Snowlamp Hill".Split('|'),
            "Tidehaven|Bluewave|Pearl Market|Bridgeport|Seasong|Moontide Harbor|Shell Beach|Seabreeze|Skiff Cove|Wavesong|Whitesand Rest|Gull Point|Saltpans|Azure Inlet|Sails End|Dawnstrand|Evening Surf|Beaconfoot".Split('|'),
            "Skyway|Windwatch|Azure Gate|Highmoor|Cloudreach|Flight Court|Windhaven|Cloudview Pass|Skycross|Featherfield|Highrest|Windmill Hill|Dawncloud Vale|Bluefeather|Far Sky Inn|Starwind Plain|Sunset Rise|Whisperwind Spring".Split('|')
        };
        // Keep the original eighteen names reversible for existing worlds.
        private const int Count = 138;
        private static readonly string[] Roots = {
            "星明り/Starlight|月白/Moonlight|石柱/Pillar|夜空/Nightsky|東雲/Daybreak|星雨/Starshower|夕月/Eve Moon|星影/Starshade|天文/Astral|月読/Moonwatch",
            "樫/Oak|新緑/Springgreen|白樺/Birch|深緑/Deepgreen|大樹/Great Tree|梢/Treetop|緑陰/Greenshade|古木/Elderwood|若松/Youngpine|松風/Pinewind",
            "鉄鉱/Ironstone|銅/Copper|鍛冶/Smith|鋼/Steel|火床/Hearth|黒鉄/Blackiron|鍛鉄/Wroughtiron|赤銅/Red Copper|火種/Ember|炉火/Forgefire",
            "白雪/Snowfall|氷柱/Icicle|冬星/Winterstar|霜花/Frostflower|銀雪/Silversnow|雪解/Thaw|白銀/Silver|氷河/Glacier|冬木/Wintertree|雪雲/Snowcloud",
            "潮騒/Surf|白帆/Whitesail|白貝/Whiteshell|青潮/Bluetide|入江/Inlet|夕凪/Evening Calm|海風/Sea Wind|貝殻/Shell|朝潮/Morning Tide|波間/Seafoam",
            "天頂/Zenith|風見/Windvane|白羽/Whitefeather|朝雲/Dawncloud|飛鳥/Skybird|夕空/Sunset|雲海/Cloudsea|風笛/Windpipe|青羽/Bluefeather|天風/Skywind"
        };
        private static readonly string[] Ends = ("の宿/Rest|の市/Market|の橋/Bridge|の里/Hamlet|の丘/Hill|の谷/Glen|" +
            "の門/Gate|の泉/Spring|の砦/Fort|の庭/Court|の森/Wood|の野/Field").Split('|');
        private static readonly Dictionary<string, int> Index = BuildIndex();

        private static Dictionary<string, int> BuildIndex()
        {
            var index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int n = 0; n < 6; n++)
            {
                string[] roots = Roots[n].Split('|');
                Array.Resize(ref Ja[n], Count);
                Array.Resize(ref En[n], Count);
                for (int k = 0; k < 120; k++)
                {
                    string[] root = roots[k % 10].Split('/');
                    string[] end = Ends[(k / 10 + k) % 12].Split('/');
                    Ja[n][18 + k] = root[0] + end[0];
                    En[n][18 + k] = root[1] + " " + end[1];
                }
                for (int i = 0; i < Count; i++)
                {
                    index.Add(Ja[n][i], n * Count + i);
                    index.Add(En[n][i], n * Count + i);
                }
            }
            return index;
        }

        internal static string Name(int nation, int slot, string seed, bool ja)
        {
            uint offset = (uint)nation;
            foreach (char c in seed ?? "") offset = unchecked(offset * 31 + c);
            int i = 18 + (slot + (int)(offset % 120)) % 120;
            return (ja ? Ja : En)[nation][i];
        }

        internal static string Localize(string name, bool ja)
        {
            int id;
            return name != null && Index.TryGetValue(name, out id) ? (ja ? Ja : En)[id / Count][id % Count] : name;
        }
    }
}
