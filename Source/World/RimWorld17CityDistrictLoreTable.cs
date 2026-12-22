using System;
using System.Collections.Generic;

namespace Inheritance.World
{
    // Canonical Tier-1 curated lore, specialty trade goods, and local merchant/envoy lines
    // for all 24 Six-Nation cities (6 cultures x Tiers 1..4). Pure data table, 0-DLC safe.
    public static class RimWorld17CityDistrictLoreTable
    {
        public sealed class CityDistrictProfile
        {
            public readonly string CityId;
            public readonly string NameJa;
            public readonly string NameEn;
            public readonly string IntroJa;
            public readonly string IntroEn;
            public readonly string MerchantLineJa;
            public readonly string MerchantLineEn;
            public readonly string EnvoyLineJa;
            public readonly string EnvoyLineEn;
            public readonly string SpecialtyDefName;
            public readonly int SpecialtyCount;

            public CityDistrictProfile(
                string cityId, string nameJa, string nameEn,
                string introJa, string introEn,
                string merchJa, string merchEn,
                string envoyJa, string envoyEn,
                string specDef, int specCnt)
            {
                CityId = cityId;
                NameJa = nameJa;
                NameEn = nameEn;
                IntroJa = introJa;
                IntroEn = introEn;
                MerchantLineJa = merchJa;
                MerchantLineEn = merchEn;
                EnvoyLineJa = envoyJa;
                EnvoyLineEn = envoyEn;
                SpecialtyDefName = specDef;
                SpecialtyCount = specCnt;
            }
        }

        private static readonly Dictionary<string, CityDistrictProfile> Profiles = Build();

        private static Dictionary<string, CityDistrictProfile> Build()
        {
            var m = new Dictionary<string, CityDistrictProfile>(StringComparer.Ordinal);
            // 1. Starmound (星墓 / 碑原評議会)
            Add(m, "starmound-1", "碑守村", "Starguard Village",
                "古い石碑片を集めて築かれた星墓の入口集落。静かな石畳に金継ぎの灯が揺れています。",
                "A threshold village built from reclaimed steles, lit by quiet kintsugi lanterns.",
                "「石材と古い拓本なら任せてくれ。旅の支度に役立てな。」",
                "\"Cut stone and archive rubbings — sturdy stock for the road.\"",
                "「辺境の小さな村だが、記録を守り合う縁は大切にしている。」",
                "\"We may be a small stele village, yet every shared record strengthens our bond.\"",
                "BlocksSandstone", 45);
            Add(m, "starmound-2", "石庫町", "Stonevault Town",
                "堅牢な石造倉庫群が並ぶ星墓の保管町。金継ぎ工房の槌音が穏やかに響きます。",
                "A fortified stone-warehouse town echoing with the gentle taps of kintsugi repair benches.",
                "「壊れた道具も金継ぎで蘇る。上質な建材と工芸品を見ていってくれ。」",
                "\"Anything fractured can be mended in gold. Browse our masonry and craftwork.\"",
                "「石庫の目録にあなたの拠点の名を刻もう。良き隣人であれ。」",
                "\"We will enter your colony into the Stonevault ledger as trusted neighbors.\"",
                "BlocksGranite", 60);
            Add(m, "starmound-3", "修碑市", "Stelemend City",
                "星墓の学者と重装職人が集う修復都市。広場の石柱に歴代の継承記録が刻まれています。",
                "A restoration city of archivists and heavy artisans lined with inscribed stone pillars.",
                "「重装甲と石工品なら修碑市が一番だ。値が張るが一生ものだぞ。」",
                "\"Stelemend heavy craft lasts a lifetime. Step up and inspect the wares.\"",
                "「評議会へあなたの誠実な対話を報告しよう。星墓は信義に報いる。」",
                "\"The Stelefield Council shall hear of your good faith; Starmound honors its word.\"",
                "Gold", 15);
            Add(m, "starmound-4", "第一碑庭", "First Stele Court",
                "碑原評議会の首都・第一碑庭。壮大な記憶庫と金継ぎの大回廊が訪れる使節を迎えます。",
                "Capital of the Stelefield Council — grand memory vaults and gold-mended stone colonnades.",
                "「第一碑庭の大市へようこそ。首都ならではの秘蔵資材と星墓装具を揃えてある。」",
                "\"Welcome to the Grand Bazaar of First Stele Court — finest Starmound wares await.\"",
                "「第一碑庭の評議庭へよく来てくれた。星墓とあなたの拠点の末永い繁栄を誓おう。」",
                "\"Welcome to the Council Seat. May the alliance between Starmound and your home endure.\"",
                "INH_App_StarmoundMantle", 1);

            // 2. Irontree (鉄樹 / 根海共同体)
            Add(m, "irontree-1", "苗根村", "Saplingroot Village",
                "若い共生樹の苗床に囲まれた鉄樹の開拓村。爽やかな薬草の香りが漂います。",
                "A forest hamlet ringed by symbiotic sapling beds and fresh medicinal herbs.",
                "「採れたての薬草と丈夫な木材だよ。森の恵みを分けてあげる。」",
                "\"Fresh herbs and sturdy timber straight from the sapling nurseries.\"",
                "「小さな苗でも水をやれば大樹になる。あなたの拠点の成長を応援しているよ。」",
                "\"Even a young sapling grows tall with care. We root for your colony's future.\"",
                "MedicineHerbal", 10);
            Add(m, "irontree-2", "樹液町", "Sapflow Town",
                "巨木の樹液採取と薬品精製で栄える緑の町。木造回廊が市場と温室を結びます。",
                "A timbered town thriving on symbiotic sap extraction and apothecary workshops.",
                "「樹液精製の医薬と保存食が自慢だ。急病の備えに持っていきな。」",
                "\"Sap-refined remedies and field rations — never travel without them.\"",
                "「医療の知恵は分かち合ってこそ生きる。またいつでも寄っておくれ。」",
                "\"Medical wisdom thrives when shared. Our doors are always open to your envoys.\"",
                "Neutroamine", 15);
            Add(m, "irontree-3", "種環市", "Seedring City",
                "希少な種子庫と大型温室群を擁する鉄樹の学術都市。清らかな緑光が広場を照らします。",
                "An ecological city housing rare seed banks and sunlit botanical greenhouses.",
                "「種環市の温室で育てた上等な医薬品と鉄樹装具だ。じっくり選んでくれ。」",
                "\"Clinical supplies and woven forest gear straight from Seedring's greenhouses.\"",
                "「根海共同体は共生を重んじる。あなたの拠点との交流が森をさらに豊かにする。」",
                "\"The Rootsea Commonwealth values symbiosis; your friendship enriches the whole forest.\"",
                "MedicineIndustrial", 5);
            Add(m, "irontree-4", "万根の庭", "Garden of Ten Thousand Roots",
                "根海共同体の首都・万根の庭。千年の大鉄樹を囲む壮麗な生体木の大市場が広がります。",
                "Capital of the Rootsea Commonwealth — a living-timber grand market beneath ancient iron-trees.",
                "「万根の庭へようこそ！最高級の医薬・共生資材・鉄樹装備をすべて用意してあるよ。」",
                "\"Welcome to the Garden of Ten Thousand Roots! Finest medicines and Irontree craft are ready for trade.\"",
                "「万根の長老会を代表して歓迎する。人と森の営みが次世代へ受け継がれますように。」",
                "\"On behalf of the Root Assembly, welcome. May our shared stewardship endure for generations.\"",
                "INH_App_IrontreeCoat", 1);

            // 3. Forge (炉 / 炉路氏族連盟)
            Add(m, "forge-1", "鉱炉村", "Orehearth Village",
                "鉱脈の麓に築かれた小さな製錬村。赤熱する炉の熱気が肌寒い風を押し返します。",
                "A foothill smelting village where warm furnace glow pushes back the chill.",
                "「掘りたての鋼材だ！頑丈さだけが取り柄だが、拠点づくりには一番効くぜ。」",
                "\"Freshly smelted steel — plain, tough, and built to hold a frontier together.\"",
                "「火を絶やさず働く者同士だ。困った時はいつでも炉路を頼ってくれ。」",
                "\"Hard workers who keep the fires lit always stand together.\"",
                "Steel", 75);
            Add(m, "forge-2", "鍛路町", "Smithroad Town",
                "輸送荷車と鍛冶工房が軒を連ねる宿場町。金属タイル敷きの広場に火花が舞います。",
                "A metal-tiled guild town bustling with transport carts and rhythmic anvil sparks.",
                "「工具も精密部品も鍛路町の腕利きが打った逸品だ。見ていきな！」",
                "\"Tools and precision components forged by Smithroad's finest hands!\"",
                "「氏族連盟は実直な取引を何より尊ぶ。あなたの拠点は信頼に足る。」",
                "\"The Furnace League respects honest work — your colony has earned our trust.\"",
                "ComponentIndustrial", 3);
            Add(m, "forge-3", "工廠市", "Foundry City",
                "大型発電機と重工業ラインが唸る炉の生産都市。重厚な装甲板が市場に並びます。",
                "An industrial powerhouse of heavy generators, smelters, and armored workshops.",
                "「工廠市の重鍛造品とプラスチールだ。還元群相手でもびくともしないぞ！」",
                "\"Heavy-forged Foundry gear and plasteel — built to stand against any Swarm wave!\"",
                "「共同製錬と防衛協力の道が開けたな。氏族連盟はあなたの味方だ。」",
                "\"Joint smelting and shared defense benefit us both. Count the League as your ally.\"",
                "Plasteel", 25);
            Add(m, "forge-4", "千炉環", "Thousand-Hearth Ring",
                "炉路氏族連盟の首都・千炉環。幾重もの大熔鉱炉と金属回廊が圧巻の威容を誇ります。",
                "Capital of the Forgeroad Clan League — concentric smelter rings and grand steel galleries.",
                "「千炉環の大交易市へようこそ！最高峰の鍛冶武器・耐熱装具・工業資材が揃っているぞ。」",
                "\"Welcome to Thousand-Hearth Ring! Peak Forge weapons, armor, and alloy stock await.\"",
                "「千炉の長老衆に代わって敬意を表する。我らの火と槌を、あなたの拠点の未来へ貸そう。」",
                "\"The Furnace Elders salute your resolve. Our hearths and hammers stand with your people.\"",
                "INH_Wep_ForgeMaul", 1);

            // 4. Whitecrown (白冠 / 白冠諸侯盟約)
            Add(m, "whitecrown-1", "角旗村", "Hornbanner Village",
                "白い旗印が翻る街道沿いの哨戒村。厚い毛皮を纏った衛兵たちが旅人を迎えます。",
                "A highway patrol village beneath white banners, guarded by fur-cloaked wardens.",
                "「冬の街道を越えるなら防寒品と保存食を忘れるな。安くしておくぞ。」",
                "\"Don't cross the cold highway without rations and warm kit — fair prices here.\"",
                "「街道の安全を守る者同士、情報と信頼を分かち合おう。」",
                "\"Wardens of the road share both news and trust.\"",
                "Pemmican", 45);
            Add(m, "whitecrown-2", "街道町", "Highway Town",
                "諸侯領を結ぶ宿駅と関所が整った交易町。大理石と敷石の広場にキャラバンが憩います。",
                "A well-ordered waystation town with marble-paved plazas hosting passing caravans.",
                "「街道町の正規通商市だ。品質保証付きの銀貨交易と医薬を扱っている。」",
                "\"Chartered Highway Town market — guaranteed quality trade goods and medicine.\"",
                "「諸侯盟約の通行証を優遇しよう。あなたの拠点の商隊を歓迎する。」",
                "\"We shall favor your caravans with coalition transit honors.\"",
                "Silver", 220);
            Add(m, "whitecrown-3", "城塞市", "Citadel City",
                "白装甲の精鋭護衛隊が守る堅固な防衛都市。厳格な秩序と優雅な式典文化が息づきます。",
                "A bastion city watched by white-armored guards, blending strict order with noble ceremony.",
                "「城塞市の武具と礼装だ。実戦でも外交の場でも恥じない出来栄えだぞ。」",
                "\"Citadel armaments and formal coats — worthy of both battle and high diplomacy.\"",
                "「条約と秩序を重んじるあなたの姿勢は、諸侯たちの間でも高く評価されている。」",
                "\"The Coalition lords speak highly of your disciplined diplomacy.\"",
                "Gold", 20);
            Add(m, "whitecrown-4", "白冠の座", "Seat of Whitecrown",
                "白冠諸侯盟約の首都・白冠の座。雪を冠した白亜の評議広場が荘厳に輝いています。",
                "Capital of the Whitecrown Compact — gleaming alabaster plazas and noble council halls.",
                "「白冠の座・大市場へようこそ。首都特選の白冠装具と貴金属をどうぞご覧ください。」",
                "\"Welcome to the Grand Market of Seat of Whitecrown — noble gear and bullion await.\"",
                "「白冠諸侯盟約の名において歓迎しよう。六国家の調和を共に築こうではないか。」",
                "\"Welcome in the name of the Whitecrown Compact. Let us forge lasting harmony.\"",
                "INH_App_WhitecrownCoat", 1);

            // 5. Tidering (潮環 / 潮衡水務連邦)
            Add(m, "tidering-1", "水取村", "Waterdraw Village",
                "清らかな取水路と白陶の水甕が並ぶ沿岸集落。潮風とともに穏やかな水音が響きます。",
                "A coastal hamlet of clean intake canals and blue-glazed ceramic cisterns.",
                "「浄水設備の部品と保存食、燃料なら水取村へどうぞ。潮の巡りは上々だよ。」",
                "\"Clean rations, chemfuel, and canal parts — the tides are generous today.\"",
                "「一滴の水を分かち合うように、小さな助け合いが大きな信頼になるんだ。」",
                "\"Like sharing clean water, small kindnesses grow into deep trust.\"",
                "Chemfuel", 50);
            Add(m, "tidering-2", "配水町", "Aqueduct Town",
                "銅管と青緑釉薬の水門橋が交差する運河町。水運船の荷揚げで市場は活気に満ちています。",
                "A lively canal town where copper pipes and glazed sluice bridges feed busy docks.",
                "「水運便で届いたばかりの資材だよ！他国よりずっとお得に回せるさ。」",
                "\"Fresh off the canal barges — better deals here than anywhere inland!\"",
                "「配水網と同じで、交易路も詰まらせないのが一番。これからも良い取引を！」",
                "\"Trade routes are like canals — keep them flowing smoothly, and everyone prospers.\"",
                "MealSurvivalPack", 10);
            Add(m, "tidering-3", "浄水市", "Purifier City",
                "高度な水質浄化プラントと陶磁器工房を擁する連邦の要衝。清涼な霧が広場を包みます。",
                "A federation hub of advanced purification basins and fine glazed-ceramic workshops.",
                "「浄水市の特選燃料と沿岸装備だ。長距離遠征の備えにぴったりだぜ。」",
                "\"Purifier City refined fuel and coastal gear — ideal for long expeditions.\"",
                "「水務連邦は実利と誠意を重んじる。あなたの拠点との連携を歓迎するよ。」",
                "\"The Federation values practical honesty. We welcome closer ties with your settlement.\"",
                "ComponentIndustrial", 4);
            Add(m, "tidering-4", "分水の都", "City of Divided Waters",
                "潮衡水務連邦の首都・分水の都。幾筋もの大運河と白陶の穹窿が光り輝く水上大都市です。",
                "Capital of the Tidebalance Hydro-Federation — radiant white-ceramic arches over grand divided canals.",
                "「分水の都・大水運市へようこそ！六国家随一の交易品と潮環装具が勢揃いだよ。」",
                "\"Welcome to the Grand Canal Bazaar of Divided Waters — finest maritime trade awaits!\"",
                "「水務連邦議会より歓迎の辞を贈る。豊かな水運と繁栄があなたの拠点にも流れ込みますように。」",
                "\"The Federation Assembly greets you. May abundance flow freely between our peoples.\"",
                "INH_App_TideringCoat", 1);

            // 6. Skymark (空標 / 遠標観測同盟)
            Add(m, "skymark-1", "遠見村", "Farlook Village",
                "見晴らしの良い高台に建つ小さな観測集落。藍色の方位旗が澄んだ風にはためきます。",
                "A windswept highland hamlet flying indigo survey banners under clear skies.",
                "「精密測量具と軽量部品を置いているよ。空気が澄んで視界も最高だ。」",
                "\"Precision optics and light components — clear skies and fair trade today.\"",
                "「遠くを見通すには協力が欠かせない。あなたの拠点からの信号を歓迎するよ。」",
                "\"Seeing far takes cooperation. We always welcome signals from your settlement.\"",
                "ComponentIndustrial", 2);
            Add(m, "skymark-2", "中継町", "Relay Town",
                "淡金属の通信塔と精密工房が集まる高地の中継拠点。無線ビーコンが静かに点滅します。",
                "A highland relay town of pale-metal signal towers and precision optics benches.",
                "「中継町の電子部品と軽量資材だ。遠隔拠点の整備に必ず役立つはずだよ。」",
                "\"Relay Town electronics and alloy parts — essential for any modern colony.\"",
                "「通信網がつながれば孤立は終わる。あなたの拠点とも常時回線を結ぼう。」",
                "\"Once the relay links up, no colony stands alone.\"",
                "Plasteel", 20);
            Add(m, "skymark-3", "観測市", "Observatory City",
                "長距離光学望遠塔が林立する空標の学術都市。澄み渡る空の下で最新技術が交わされます。",
                "A high-altitude science city crowned with long-range optical towers and signal arrays.",
                "「観測市のプラスチールと精密光学装備だ。一線を画す精度を保証するよ。」",
                "\"Observatory City plasteel and optical arms — precision guaranteed.\"",
                "「観測同盟は知の共有を尊ぶ。あなたの拠点の記録は我々にとっても貴重だ。」",
                "\"The Alliance treasures shared knowledge; your colony's logs are invaluable to us.\"",
                "Gold", 18);
            Add(m, "skymark-4", "灯群台", "Lantern Array",
                "遠標観測同盟の首都・灯群台。星と地平を見渡す白銀と藍色の大観測広場が広がります。",
                "Capital of the Farbeacon Observatory League — silver-and-indigo grand observatory terraces above the clouds.",
                "「灯群台の中央観測市へようこそ！空標の最高級光学装備と希少金属をご用意しています。」",
                "\"Welcome to Lantern Array Central Market! Finest Skymark optics and rare alloys await.\"",
                "「灯群台の観測評議会へようこそ。我らの灯火が、あなたの拠点の未来を照らし続けますように。」",
                "\"Welcome to the Beacon Council of Lantern Array. May our signals guide your future.\"",
                "INH_App_SkymarkGoggles", 1);

            return m;
        }

        private static void Add(
            Dictionary<string, CityDistrictProfile> map,
            string id, string nJa, string nEn, string iJa, string iEn,
            string mJa, string mEn, string eJa, string eEn, string specDef, int specCnt)
        {
            map[id] = new CityDistrictProfile(id, nJa, nEn, iJa, iEn, mJa, mEn, eJa, eEn, specDef, specCnt);
        }

        public static CityDistrictProfile Get(string cityId)
        {
            CityDistrictProfile p;
            if (!String.IsNullOrEmpty(cityId) && Profiles.TryGetValue(cityId.Trim().ToLowerInvariant(), out p))
                return p;
            return Profiles["starmound-1"];
        }
    }
}
