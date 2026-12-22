using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class StoryBookmarkRecord : IExposable
    {
        public string ChapterId;
        public bool IsFavorite;
        public bool IsRead;
        public int LastReadDay;

        public StoryBookmarkRecord()
        {
            ChapterId = "";
            IsFavorite = false;
            IsRead = false;
            LastReadDay = -1;
        }

        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref ChapterId, "INH_LiraTheater_ChapterId", "");
            Scribe_Values.Look<bool>(ref IsFavorite, "INH_LiraTheater_IsFavorite", false);
            Scribe_Values.Look<bool>(ref IsRead, "INH_LiraTheater_IsRead", false);
            Scribe_Values.Look<int>(ref LastReadDay, "INH_LiraTheater_LastReadDay", -1);
        }
    }

    public sealed class ChronicleChapterDefinition
    {
        public int Index;
        public string ChapterId;
        public string[] FlagAliases;
        public string TitleJa;
        public string TitleEn;
        public string SubtitleJa;
        public string SubtitleEn;
        public string BodyJa;
        public string BodyEn;
        public string UnlockHintJa;
        public string UnlockHintEn;
    }

    public sealed class SeasonalFestivalDefinition
    {
        public string SeasonKey;
        public string TitleJa;
        public string TitleEn;
        public string SeasonLabelJa;
        public string SeasonLabelEn;
        public string DescriptionJa;
        public string DescriptionEn;
    }

    public sealed class LiraEventArchiveDefinition
    {
        public string IncidentDefName;
        public string TitleJa;
        public string TitleEn;
        public string MotifJa;
        public string MotifEn;
        public string SummaryJa;
        public string SummaryEn;
    }

    public sealed class RimWorld17LiraStoryTheaterController : WorldComponent
    {
        private static readonly ChronicleChapterDefinition[] Chapters = new ChronicleChapterDefinition[]
        {
            new ChronicleChapterDefinition
            {
                Index = 1,
                ChapterId = "chronicle_01_starmound",
                FlagAliases = new string[] { "chronicle_01", "ch_01", "starmound_awakening", "INH_Chronicle_01" },
                TitleJa = "第一章：星墓の碑文と最初の灯",
                TitleEn = "Chapter I: Stele of Starmound and the First Lantern",
                SubtitleJa = "星墓 ／ 碑原評議会（首都：第一碑庭）",
                SubtitleEn = "Starmound | Stelefield Council (Capital: First Stele Court)",
                BodyJa = "古い星図が刻まれた石碑のあいだで、旅人たちは最初の炉に火を灯した。第一碑庭の記録官たちは、滅びの記憶を嘆きではなく次代への道標として刻み続けている。リラ・継ぎ手は静かにその頁を開き、あなたの入植地がこの星の新たな一行を記し始めたことを告げる。",
                BodyEn = "Among weathered steles engraved with old star charts, travelers kindled their first hearth. In First Stele Court, archivists preserve memory not as sorrow, but as a lantern for those who follow. Lira, the Inheritor opens a fresh page as your settlement writes its opening line upon this world.",
                UnlockHintJa = "解放ヒント：入植地を築き、最初の季節を穏やかに越えるか、星墓との交流を始めると解放されます。",
                UnlockHintEn = "Unlock Hint: Establish your colony, weather your first days, or begin diplomatic contact with Starmound."
            },
            new ChronicleChapterDefinition
            {
                Index = 2,
                ChapterId = "chronicle_02_irontree",
                FlagAliases = new string[] { "chronicle_02", "ch_02", "irontree_roots", "INH_Chronicle_02" },
                TitleJa = "第二章：万根の庭が紡ぐ緑の環",
                TitleEn = "Chapter II: The Verdant Ring of Ten Thousand Roots",
                SubtitleJa = "鉄樹 ／ 根海共同体（首都：万根の庭）",
                SubtitleEn = "Irontree | Rootsea Commonwealth (Capital: Garden of Ten Thousand Roots)",
                BodyJa = "金属を吸い上げて育つ鉄樹の根は、痩せた大地をゆっくりと豊かな土壌へ変えていく。根海共同体の民は、急がず、奪わず、巡りの中で暮らす術を重んじる。万根の庭から届く種と知恵は、あなたの拠点に長い季節を生き抜く静かな力を与えてくれる。",
                BodyEn = "Roots of iron-bearing trees draw trace minerals from quiet earth, slowly turning barren ground into living soil. The Rootsea Commonwealth prizes patience and renewal. Seeds and wisdom shared from the Garden of Ten Thousand Roots steady your colony across turning seasons.",
                UnlockHintJa = "解放ヒント：鉄樹（根海共同体）との友好を深めるか、農耕・培養技術の交流を進めると解放されます。",
                UnlockHintEn = "Unlock Hint: Deepen goodwill with Irontree (Rootsea Commonwealth) or advance agricultural exchange."
            },
            new ChronicleChapterDefinition
            {
                Index = 3,
                ChapterId = "chronicle_03_forge",
                FlagAliases = new string[] { "chronicle_03", "ch_03", "forge_hearth", "INH_Chronicle_03" },
                TitleJa = "第三章：千炉環の鉄と共鳴する槌音",
                TitleEn = "Chapter III: Hammers of the Thousand-Hearth Ring",
                SubtitleJa = "炉 ／ 炉路氏族連盟（首都：千炉環）",
                SubtitleEn = "Forge | Forgeroad Clan League (Capital: Thousand-Hearth Ring)",
                BodyJa = "千炉環の工房では、世代を越えて受け継がれた火床が夜通し柔らかな橙色を放つ。炉路氏族連盟にとって鍛造とは争いのためではなく、厳しい風雪と歳月に耐える器と門を造る営みである。手仕事が宿す誠実さは、やがて交易路を通じて六文化を結ぶ骨格となる。",
                BodyEn = "In the workshops of the Thousand-Hearth Ring, ancestral hearths glow with steady amber light through the night. For the Forgeroad Clan League, smithing is the craft of enduring tools and steadfast gates. Honest workmanship becomes the quiet backbone linking all six cultures.",
                UnlockHintJa = "解放ヒント：炉（炉路氏族連盟）との交易や協働鍛造研究を進めると解放されます。",
                UnlockHintEn = "Unlock Hint: Trade with Forge (Forgeroad Clan League) or progress collaborative smithing research."
            },
            new ChronicleChapterDefinition
            {
                Index = 4,
                ChapterId = "chronicle_04_whitecrown",
                FlagAliases = new string[] { "chronicle_04", "ch_04", "whitecrown_compact", "INH_Chronicle_04" },
                TitleJa = "第四章：白冠の座に交わされた盟約",
                TitleEn = "Chapter IV: Covenants of the Seat of Whitecrown",
                SubtitleJa = "白冠 ／ 白冠諸侯盟約（首都：白冠の座）",
                SubtitleEn = "Whitecrown | Whitecrown Compact (Capital: Seat of Whitecrown)",
                BodyJa = "白亜の回廊に集う諸侯たちは、力による支配ではなく言葉と条約による秩序を選んだ。白冠の座で交わされる印章は、旅人の安全と互助の約束を意味する。あなたが結んだ一つひとつの協定が、この星に信頼の網目を広げている。",
                BodyEn = "Beneath pale colonnades, the stewards of the Whitecrown Compact chose covenant over dominion. Each seal struck in the Seat of Whitecrown guarantees safe passage and mutual aid. Every treaty your colony signs strengthens this web of shared trust.",
                UnlockHintJa = "解放ヒント：白冠（白冠諸侯盟約）と条約を締結するか、外交関係を向上させると解放されます。",
                UnlockHintEn = "Unlock Hint: Sign treaties or strengthen diplomatic standing with Whitecrown (Whitecrown Compact)."
            },
            new ChronicleChapterDefinition
            {
                Index = 5,
                ChapterId = "chronicle_05_tidering",
                FlagAliases = new string[] { "chronicle_05", "ch_05", "tidering_waters", "INH_Chronicle_05" },
                TitleJa = "第五章：分水の都と潮の均衡",
                TitleEn = "Chapter V: Divided Waters and the Balance of Tides",
                SubtitleJa = "潮環 ／ 潮衡水務連邦（首都：分水の都）",
                SubtitleEn = "Tidering | Tidebalance Hydro-Federation (Capital: City of Divided Waters)",
                BodyJa = "運河と水門が幾重にも巡る分水の都では、一滴の水も無駄にされることなく分かち合われる。潮衡水務連邦の技師たちは、満ち引きのリズムを読むことで遠隔地を結ぶ補給路を守り抜いてきた。流れを整える知恵は、多拠点の暮らしを支える要となる。",
                BodyEn = "Across the canals and sluices of the City of Divided Waters, every drop is measured and shared. Engineers of the Tidebalance Hydro-Federation read the cadence of the tides to sustain distant supply routes. Their mastery of flow keeps scattered settlements thriving together.",
                UnlockHintJa = "解放ヒント：潮環（潮衡水務連邦）との補給・交易交流や沿岸斥候研究を進めると解放されます。",
                UnlockHintEn = "Unlock Hint: Engage in logistics or coastal tech exchange with Tidering (Tidebalance Hydro-Federation)."
            },
            new ChronicleChapterDefinition
            {
                Index = 6,
                ChapterId = "chronicle_06_skymark",
                FlagAliases = new string[] { "chronicle_06", "ch_06", "skymark_lanterns", "INH_Chronicle_06" },
                TitleJa = "第六章：灯群台の遠標と星図",
                TitleEn = "Chapter VI: Far Beacons of the Lantern Array",
                SubtitleJa = "空標 ／ 遠標観測同盟（首都：灯群台）",
                SubtitleEn = "Skymark | Farbeacon Observatory League (Capital: Lantern Array)",
                BodyJa = "高台の観測塔群が夜空へ穏やかな光を返すとき、遠方の隊商も孤立した観測所も方角を見失わない。遠標観測同盟は、空の移ろいと惑星の鼓動を静かに記録し続けている。灯群台の視座を得たとき、あなたの世界は一つの点から広がりある星全体へと変わる。",
                BodyEn = "When the high towers of the Lantern Array answer the night sky with steady light, neither caravan nor outpost loses its bearing. The Farbeacon Observatory League records every shift of weather and orbit, expanding your horizon from a single valley to the whole world.",
                UnlockHintJa = "解放ヒント：空標（遠標観測同盟）との観測協定や都市訪問を重ねると解放されます。",
                UnlockHintEn = "Unlock Hint: Visit Skymark cities or establish observation accords with the Farbeacon Observatory League."
            },
            new ChronicleChapterDefinition
            {
                Index = 7,
                ChapterId = "chronicle_07_reduction_swarm",
                FlagAliases = new string[] { "chronicle_07", "ch_07", "reduction_swarm", "INH_Chronicle_07" },
                TitleJa = "第七章：静謐なる還元群の循環",
                TitleEn = "Chapter VII: The Quiet Cycle of the Reduction Swarm",
                SubtitleJa = "惑星生態系 ／ 還元群（鉱物・生体回収生態系）",
                SubtitleEn = "Planetary Ecology | Reduction Swarm (Mineral & Bio-Reclamation System)",
                BodyJa = "還元群は悪意を持つ侵略者ではない。放置された金属と役目を終えた有機物を静かに分解し、惑星の循環へ還す自律生態系である。だからこそ、人がこの星に留まり続けるためには、恐れではなく理解と備えをもって共存の境界を築く必要がある。",
                BodyEn = "The Reduction Swarm bears no malice. It is a quiet, autonomous reclamation ecology returning abandoned alloys and spent organic matter to the planet's cycle. To remain here, humanity must meet it not with panic, but with understanding, stewardship, and steady defense.",
                UnlockHintJa = "解放ヒント：還元群の活動や都市防衛・解放の記録を経験すると解放されます。",
                UnlockHintEn = "Unlock Hint: Witness Reduction Swarm activity or aid in city defense and liberation."
            },
            new ChronicleChapterDefinition
            {
                Index = 8,
                ChapterId = "chronicle_08_home_on_this_world",
                FlagAliases = new string[] { "chronicle_08", "ch_08", "home_on_this_world", "INH_Chronicle_08" },
                TitleJa = "第八章：この星の家へ",
                TitleEn = "Chapter VIII: Home on This World",
                SubtitleJa = "到達目標 ／ この星の家（Home on This World）",
                SubtitleEn = "Milestone | Home on This World",
                BodyJa = "六つの文化が培った知恵が交わり、季節の祭りが巡り、遠方の都市と灯りを分け合う日々が根づいたとき、旅の終わりは脱出ではなく定住へと姿を変える。リラ・継ぎ手は微笑み、静かに筆を置く——ここはもう仮の宿ではない、あなたたちの「この星の家」である。",
                BodyEn = "When the wisdom of all six cultures intertwines, seasonal festivals turn in peace, and distant cities share their light, the journey's end is no longer escape but belonging. Lira, the Inheritor sets down her pen with a quiet smile—this is no longer a shelter, but your Home on This World.",
                UnlockHintJa = "解放ヒント：六文化との絆を深め、年代記の歩みを積み重ねることで最終章が拓かれます。",
                UnlockHintEn = "Unlock Hint: Deepen bonds across all six cultures and progress through the chronicle to unlock the final chapter."
            }
        };

        private static readonly SeasonalFestivalDefinition[] Festivals = new SeasonalFestivalDefinition[]
        {
            new SeasonalFestivalDefinition
            {
                SeasonKey = "spring",
                TitleJa = "春の芽吹きと種分けの祭",
                TitleEn = "Spring Sprouting & Seed-Sharing Festival",
                SeasonLabelJa = "春（Aprimay）",
                SeasonLabelEn = "Spring (Aprimay)",
                DescriptionJa = "根海共同体の慣習に由来する春の祝祭。新しい種苗と冬越しの記録を分かち合い、今年の豊穣と安寧を祈る。",
                DescriptionEn = "A spring gathering rooted in Rootsea Commonwealth customs, sharing fresh seeds and winter logs for a steady harvest."
            },
            new SeasonalFestivalDefinition
            {
                SeasonKey = "summer",
                TitleJa = "夏の水門開きと灯船の祭",
                TitleEn = "Summer Sluice-Opening & Lantern-Boat Festival",
                SeasonLabelJa = "夏（Jugust）",
                SeasonLabelEn = "Summer (Jugust)",
                DescriptionJa = "分水の都から広まった夏の祭礼。澄んだ水辺に小さな灯を浮かべ、遠方の拠点や隊商の無事を願う。",
                DescriptionEn = "A summer tradition from the City of Divided Waters, floating small lanterns on clear canals to wish safe travels to distant caravans."
            },
            new SeasonalFestivalDefinition
            {
                SeasonKey = "fall",
                TitleJa = "秋の炉開きと収穫謝恩の祭",
                TitleEn = "Autumn Hearth-Kindling & Harvest Thanksgiving",
                SeasonLabelJa = "秋（Septober）",
                SeasonLabelEn = "Autumn (Septober)",
                DescriptionJa = "千炉環と碑原評議会の交流から生まれた実りの祭。修繕された道具と収穫の恵みに感謝し、冬支度を整える。",
                DescriptionEn = "Born from fellowship between the Thousand-Hearth Ring and Stelefield Council, giving thanks for mended tools and autumn stores."
            },
            new SeasonalFestivalDefinition
            {
                SeasonKey = "winter",
                TitleJa = "冬の遠標灯火と物語の夜",
                TitleEn = "Winter Farbeacon Vigil & Storyteller's Night",
                SeasonLabelJa = "冬（Decembary）",
                SeasonLabelEn = "Winter (Decembary)",
                DescriptionJa = "灯群台と白冠の座で受け継がれる静かな冬至の集い。暖かい炉を囲み、一年間の記憶と年代記を語り継ぐ。",
                DescriptionEn = "A calm winter gathering from the Lantern Array and Seat of Whitecrown, sharing warm hearths and reading the year's chronicle."
            }
        };

        private static readonly LiraEventArchiveDefinition[] LiraEvents = new LiraEventArchiveDefinition[]
        {
            new LiraEventArchiveDefinition
            {
                IncidentDefName = "INH_Lira_QuietCaravanGreeting",
                TitleJa = "1. 静かな隊商の挨拶",
                TitleEn = "1. Quiet Caravan Greeting",
                MotifJa = "交易と最初の信頼",
                MotifEn = "Trade & First Trust",
                SummaryJa = "六文化の旅商人が穏やかな季節風に合わせ、地域の特産と遠方の便りを携えて訪れる導入イベント。",
                SummaryEn = "Envoys from the six cultures arrive with regional goods and distant news, fostering early goodwill."
            },
            new LiraEventArchiveDefinition
            {
                IncidentDefName = "INH_Lira_SharedBlueprints",
                TitleJa = "2. 分かち合われる青写真",
                TitleEn = "2. Shared Blueprints",
                MotifJa = "協働技術交流",
                MotifEn = "Collaborative Tech Exchange",
                SummaryJa = "友好国の技師団から図面の写しが届き、協働技術研究や傑作製作の契機をもたらす物語イベント。",
                SummaryEn = "Allied artisans share draft blueprints, inspiring collaborative research and masterwork crafting."
            },
            new LiraEventArchiveDefinition
            {
                IncidentDefName = "INH_Lira_SeasonalEnvoy",
                TitleJa = "3. 季節の祝祭使節",
                TitleEn = "3. Seasonal Festival Envoy",
                MotifJa = "四季の循環と祝祭",
                MotifEn = "Turn of the Seasons",
                SummaryJa = "季節の節目に文化使節が訪れ、入植地の士気と六国家との絆を温める祝祭イベント。",
                SummaryEn = "Cultural envoys visit at the turn of a season, lifting colony spirits and strengthening six-nation bonds."
            },
            new LiraEventArchiveDefinition
            {
                IncidentDefName = "INH_Lira_ReclamationPulse",
                TitleJa = "4. 還元群の静かな脈動",
                TitleEn = "4. Quiet Pulse of the Reduction Swarm",
                MotifJa = "惑星生態系との向き合い",
                MotifEn = "Planetary Reclamation Cycle",
                SummaryJa = "鉱物・生体回収生態系である還元群の移動兆候を灯群台が観測し、防衛と備えの猶予を告げるイベント。",
                SummaryEn = "The Lantern Array detects movement in the Reduction Swarm reclamation ecology, granting time to prepare."
            },
            new LiraEventArchiveDefinition
            {
                IncidentDefName = "INH_Lira_AlliedCityRelief",
                TitleJa = "5. 盟友都市への救援要請",
                TitleEn = "5. Allied City Relief Call",
                MotifJa = "相互扶助と連帯",
                MotifEn = "Mutual Aid & Solidarity",
                SummaryJa = "包囲や物資不足に直面した友好都市から救援要請が届き、多拠点支援の真価が試されるイベント。",
                SummaryEn = "A friendly city facing siege or shortage requests aid, highlighting the value of multi-outpost logistics."
            },
            new LiraEventArchiveDefinition
            {
                IncidentDefName = "INH_Lira_HomeOnThisWorld",
                TitleJa = "6. 《この星の家》の灯火",
                TitleEn = "6. Hearthlight of Home on This World",
                MotifJa = "定住と継承の到達点",
                MotifEn = "Culmination of Belonging",
                SummaryJa = "長い歳月を経て六文化と歩みを共にしたコロニーへ、リラ・継ぎ手が静かな祝福を贈る記念イベント。",
                SummaryEn = "After seasons of fellowship across the six cultures, Lira, the Inheritor offers a quiet blessing to your lasting home."
            }
        };

        private List<StoryBookmarkRecord> bookmarks;
        private int festivalCelebrationCount;
        private int lastFestivalCelebrationDay;
        private int lettersReissuedCount;

        public RimWorld17LiraStoryTheaterController(RimWorld.Planet.World world)
            : base(world)
        {
            bookmarks = new List<StoryBookmarkRecord>();
            festivalCelebrationCount = 0;
            lastFestivalCelebrationDay = -1;
            lettersReissuedCount = 0;
        }

        public static RimWorld17LiraStoryTheaterController Current
        {
            get
            {
                if (Find.World == null)
                {
                    return null;
                }
                return Find.World.GetComponent<RimWorld17LiraStoryTheaterController>();
            }
        }

        public int FestivalCelebrationCount
        {
            get
            {
                return festivalCelebrationCount;
            }
        }

        public int LastFestivalCelebrationDay
        {
            get
            {
                return lastFestivalCelebrationDay;
            }
        }

        public int LettersReissuedCount
        {
            get
            {
                return lettersReissuedCount;
            }
        }

        public override void FinalizeInit(bool fromLoad)
        {
            base.FinalizeInit(fromLoad);
            EnsureCollections();
            SanitizeBookmarks();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref unlockedStories, "INH_Theater_UnlockedStories", 0);
            Scribe_Values.Look(ref storyRoute, "INH_Theater_StoryRoute", "");
            EnsureCollections();
            Scribe_Collections.Look<StoryBookmarkRecord>(ref bookmarks, "INH_LiraTheater_Bookmarks", LookMode.Deep);
            Scribe_Values.Look<int>(ref festivalCelebrationCount, "INH_LiraTheater_FestivalCount", 0);
            Scribe_Values.Look<int>(ref lastFestivalCelebrationDay, "INH_LiraTheater_LastFestivalDay", -1);
            Scribe_Values.Look<int>(ref lettersReissuedCount, "INH_LiraTheater_LettersReissued", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                EnsureCollections();
                SanitizeBookmarks();
            }
        }

        public static ChronicleChapterDefinition[] GetChapters()
        {
            return Chapters;
        }

        public static SeasonalFestivalDefinition[] GetFestivals()
        {
            return Festivals;
        }

        public static LiraEventArchiveDefinition[] GetLiraEvents()
        {
            return LiraEvents;
        }

        private static readonly string[] Parts = { "Prologue", "Turning", "Ending" };
        private static readonly int[] Days = { 1, 30, 60 };
        private int unlockedStories;
        private string storyRoute = "";
        public int UnlockedStories { get { return Math.Max(0, Math.Min(3, unlockedStories)); } }
        public string StoryRoute { get { return storyRoute; } }

        internal void UnlockScenario(InheritanceCampaignFacade campaign, RimWorld17LiveCampaignController live)
        {
            int day = campaign.CurrentDay;
            if (day < 1 || UnlockedStories == 3) return;
            if (string.IsNullOrEmpty(storyRoute))
            {
                storyRoute = campaign.StartRoute.Id.Replace('-', '_');
                // Older auto-start campaigns stored starmound for every scenario.
                if (storyRoute == "starmound")
                {
                    string detected = RimWorld17OpeningLetterDirector.DetectScenarioRoute();
                    storyRoute = detected == "mixed_four" ? "four_fires_one_home" :
                        detected == "mixed_six" ? "six_hands_home" : detected;
                }
            }
            int before = UnlockedStories;
            unlockedStories = before;
            while (unlockedStories < Days.Length && day >= Days[unlockedStories]) unlockedStories++;
            // Catch up silently on old saves. Only the current milestone announces itself.
            if (before < unlockedStories && day == Days[unlockedStories - 1] && live.NoticeAvailable(day))
                ReissueStory(unlockedStories - 1);
        }

        public string StoryText(int part, bool title)
        {
            if (part < 0 || part >= UnlockedStories || string.IsNullOrEmpty(storyRoute)) return "";
            return ReviewedContent.Text("INH_Story_" + storyRoute + "_" + Parts[part] + (title ? "Title" : "Body"));
        }

        public bool ReissueStory(int part)
        {
            var live = RimWorld17LiveCampaignController.Current;
            int day = ResolveCurrentCampaignDay();
            if (live == null || !live.NoticeAvailable(day) || Find.LetterStack == null) return false;
            string title = StoryText(part, true), body = StoryText(part, false);
            if (title.Length == 0 || body.Length == 0) return false;
            Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.NeutralEvent);
            live.RecordNotice(day);
            return true;
        }

        public static string StoryNote(int day, int chapter, bool ja)
        {
            int index = day - 1 + chapter;
            string lira = ReviewedContent.Lore("Lira", index, ja ? "【リラ・継ぎ手の語り】" : "[Lira, the Inheritor]");
            string craft = ReviewedContent.Lore("Craft", index, ja ? "【名工と遺物の伝承】" : "[Artisans and relics]");
            return lira.Length == 0 || craft.Length == 0 ? lira + craft : lira + "\n\n" + craft;
        }

        public static int ResolveCurrentCampaignDay()
        {
            if (RimWorld17LiveCampaignController.CurrentRuntimeHost != null
                && RimWorld17LiveCampaignController.CurrentRuntimeHost.IsEnabled
                && RimWorld17LiveCampaignController.CurrentRuntimeHost.Campaign != null)
            {
                return RimWorld17LiveCampaignController.CurrentRuntimeHost.Campaign.CurrentDay;
            }
            return GenDate.DaysPassed;
        }

        public static bool IsChapterUnlocked(ChronicleChapterDefinition chapter)
        {
            if (chapter == null)
            {
                return false;
            }
            RimWorld17ChronicleDirector director = RimWorld17ChronicleDirector.Current;
            if (director == null)
            {
                return chapter.Index == 1;
            }

            // Legacy aliases must not bypass the eight distinct milestones.
            if (chapter.Index == 8) return director.UnlockedCount >= 8;

            if (director.IsUnlocked(chapter.ChapterId))
            {
                return true;
            }
            if (chapter.FlagAliases != null)
            {
                for (int i = 0; i < chapter.FlagAliases.Length; i++)
                {
                    if (director.IsUnlocked(chapter.FlagAliases[i]))
                    {
                        return true;
                    }
                }
            }
            if (director.UnlockedCount >= chapter.Index)
            {
                return true;
            }
            return false;
        }

        public static int CountUnlockedChapters()
        {
            int count = 0;
            for (int i = 0; i < Chapters.Length; i++)
            {
                if (IsChapterUnlocked(Chapters[i]))
                {
                    count++;
                }
            }
            return count;
        }

        public StoryBookmarkRecord GetBookmark(string chapterId)
        {
            EnsureCollections();
            for (int i = 0; i < bookmarks.Count; i++)
            {
                if (bookmarks[i] != null && bookmarks[i].ChapterId == chapterId)
                {
                    return bookmarks[i];
                }
            }
            return null;
        }

        public void MarkChapterRead(string chapterId)
        {
            EnsureCollections();
            if (string.IsNullOrEmpty(chapterId))
            {
                return;
            }
            StoryBookmarkRecord rec = GetOrCreateBookmark(chapterId);
            rec.IsRead = true;
            rec.LastReadDay = ResolveCurrentCampaignDay();
        }

        public bool ToggleFavorite(string chapterId)
        {
            EnsureCollections();
            if (string.IsNullOrEmpty(chapterId))
            {
                return false;
            }
            StoryBookmarkRecord rec = GetOrCreateBookmark(chapterId);
            rec.IsFavorite = !rec.IsFavorite;
            return rec.IsFavorite;
        }

        public bool TryReissueChapterLetter(ChronicleChapterDefinition chapter, bool ja, out string feedback)
        {
            if (chapter == null)
            {
                feedback = ja ? "章が選択されていません。" : "No chapter selected.";
                return false;
            }
            if (!IsChapterUnlocked(chapter))
            {
                feedback = ja ? "未解放の章は朗読レターを再発行できません。" : "Locked chapters cannot be reissued as a letter.";
                return false;
            }
            if (Find.LetterStack == null)
            {
                feedback = ja ? "レタースタックが利用できません。" : "Letter stack is currently unavailable.";
                return false;
            }

            string title = ja ? chapter.TitleJa : chapter.TitleEn;
            string subtitle = ja ? chapter.SubtitleJa : chapter.SubtitleEn;
            string body = subtitle + "\n\n" + (ja ? chapter.BodyJa : chapter.BodyEn);
            Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.NeutralEvent);

            MarkChapterRead(chapter.ChapterId);
            lettersReissuedCount++;
            feedback = ja
                ? string.Format("朗読レター「{0}」を再発行しました。", title)
                : string.Format("Reissued chronicle letter: {0}", title);
            return true;
        }

        public bool TryTriggerSeasonalFestival(bool ja, out string feedback)
        {
            if (!Verse.Prefs.DevMode) { feedback = "季節便をお待ちください。"; return false; }
            RimWorld17ChronicleDirector director = RimWorld17ChronicleDirector.Current;
            if (director == null)
            {
                feedback = ja
                    ? "年代記ディレクターが初期化されていません。"
                    : "Chronicle director is not initialized.";
                return false;
            }

            if (!director.TriggerSeasonalFestivalIfDue(true))
            {
                feedback = ja ? "本拠地の季節祭は受理されませんでした。" : "The home festival was not accepted.";
                return false;
            }
            festivalCelebrationCount++;
            lastFestivalCelebrationDay = ResolveCurrentCampaignDay();
            feedback = ja
                ? string.Format("本拠地の季節祭を受理しました（第 {0} 日、通算 {1} 回）。", lastFestivalCelebrationDay, festivalCelebrationCount)
                : string.Format("Home festival accepted on day {0} (total {1}).", lastFestivalCelebrationDay, festivalCelebrationCount);
            return true;
        }

        public static string ResolveCurrentSeasonKey()
        {
            Map home = Find.AnyPlayerHomeMap;
            if (home == null || Find.TickManager == null) return string.Empty;
            return RimWorld17ChronicleDirector.FestivalSeason(home).ToString().ToLowerInvariant();
        }

        public static string GetLiraVoiceMessage(int voiceIndex, int currentDay, int unlockedCount, bool ja)
        {
            int idx = Mathf.Abs(voiceIndex) % 4;
            if (idx == 0)
            {
                return ja
                    ? string.Format("「Day {0} を迎えましたね。急ぐ必要はありません。六つの文化が灯した知恵をひとつずつ確かめながら、この星にあなたの居場所を育てていきましょう。」", currentDay)
                    : string.Format("\"Day {0} has arrived. There is no need to rush. Let us tend each lantern shared by the six cultures as your home takes root upon this world.\"", currentDay);
            }
            if (idx == 1)
            {
                return ja
                    ? string.Format("「これまでに {0} / 8 の年代記が紡がれました。未解放の章も、日々の交易や季節の巡りの中で自然と扉が開きます。」", unlockedCount)
                    : string.Format("\"{0} of 8 chronicle chapters have been woven so far. The remaining pages will open naturally as seasons turn and bonds deepen.\"", unlockedCount);
            }
            if (idx == 2)
            {
                return ja
                    ? "「還元群はただ惑星の循環を保つ静かな生態系です。恐れすぎず、備えと理解をもって向き合えば、道は必ず開けます。」"
                    : "\"The Reduction Swarm simply keeps the planet's quiet cycle turning. Meet it with steady preparation and understanding, and your settlement will endure.\"";
            }
            return ja
                ? "「遠い空へ帰ることだけが旅の結末ではありません。六つの都市と灯りを分け合う日々こそが、やがて『この星の家』になります。」"
                : "\"Departure is not the only ending to a journey. Sharing hearthlight with the six nations will, in time, build your true Home on This World.\"";
        }

        private StoryBookmarkRecord GetOrCreateBookmark(string chapterId)
        {
            StoryBookmarkRecord existing = GetBookmark(chapterId);
            if (existing != null)
            {
                return existing;
            }
            StoryBookmarkRecord created = new StoryBookmarkRecord();
            created.ChapterId = chapterId;
            bookmarks.Add(created);
            return created;
        }

        private void EnsureCollections()
        {
            if (bookmarks == null)
            {
                bookmarks = new List<StoryBookmarkRecord>();
            }
        }

        private void SanitizeBookmarks()
        {
            for (int i = bookmarks.Count - 1; i >= 0; i--)
            {
                if (bookmarks[i] == null || string.IsNullOrEmpty(bookmarks[i].ChapterId))
                {
                    bookmarks.RemoveAt(i);
                }
            }
        }
    }

    public sealed class RimWorld17LiraStoryTheaterWindow : Window
    {
        private const int TabChronicle = 0;
        private const int TabFestivals = 1;
        private const int TabLiraEvents = 2;
        private const int TabScenario = 3;

        private int activeTab;
        private int selectedChapterIndex;
        private int liraVoiceIndex;
        private string statusBannerText;
        private bool statusBannerIsError;

        private Vector2 chapterListScroll;
        private Vector2 chapterBodyScroll;
        private Vector2 festivalScroll;
        private Vector2 eventScroll;

        public RimWorld17LiraStoryTheaterWindow()
        {
            doCloseX = true;
            absorbInputAroundWindow = false;
            draggable = true;
            resizeable = false;
            forcePause = false;
            closeOnClickedOutside = false;

            activeTab = TabChronicle;
            selectedChapterIndex = 0;
            liraVoiceIndex = 0;
            statusBannerText = "";
            statusBannerIsError = false;

            chapterListScroll = Vector2.zero;
            chapterBodyScroll = Vector2.zero;
            festivalScroll = Vector2.zero;
            eventScroll = Vector2.zero;
        }

        public override Vector2 InitialSize
        {
            get
            {
                return WindowUi.Size(1040f, 680f);
            }
        }

        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect inRect)
        {
            WindowUi.Draw(inRect, ref viewportScroll, 1004f, 624f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                RimWorld17LiraStoryTheaterController controller = RimWorld17LiraStoryTheaterController.Current;
                if (controller == null)
                {
                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    WindowUi.Label(inRect, ja ? "ワールド読み込み後に利用できます。" : "Available after a world is loaded.");
                    return;
                }

                int currentDay = RimWorld17LiraStoryTheaterController.ResolveCurrentCampaignDay();
                int unlockedCount = RimWorld17LiraStoryTheaterController.CountUnlockedChapters();

                DrawHeader(new Rect(inRect.x, inRect.y, inRect.width, 46f), currentDay, unlockedCount, ja);
                DrawTabBar(new Rect(inRect.x, inRect.y + 52f, inRect.width, 32f), unlockedCount, ja);

                Rect contentRect = new Rect(inRect.x, inRect.y + 92f, inRect.width, inRect.height - 92f);
                if (activeTab == TabChronicle)
                {
                    DrawChronicleTab(contentRect, controller, ja);
                }
                else if (activeTab == TabFestivals)
                {
                    DrawFestivalsTab(contentRect, controller, ja);
                }
                else if (activeTab == TabScenario)
                {
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.UpperLeft;
                    GUI.color = Color.white;
                    for (int i = 0; i < 3; i++)
                    {
                        float y = contentRect.y + i * contentRect.height / 3f;
                        string title = controller.StoryText(i, true);
                        if (i >= controller.UnlockedStories)
                            title = (ja ? "解放日 " : "Unlocks on day ") + (i == 0 ? 1 : i == 1 ? 30 : 60);
                        WindowUi.Label(new Rect(8f, y, contentRect.width - 210f, 34f),
                            title.Length > 0 ? title : (ja ? "物語未収録" : "Story unavailable"));
                        if (i >= controller.UnlockedStories || title.Length == 0) continue;
                        WindowUi.Label(new Rect(8f, y + 38f, contentRect.width - 16f, contentRect.height / 3f - 42f), controller.StoryText(i, false));
                        if (WindowUi.ButtonText(new Rect(contentRect.xMax - 190f, y, 182f, 32f), ja ? "朗読レターを再発行" : "Reissue reading") &&
                            !controller.ReissueStory(i))
                            Messages.Message(ja ? "本日の通知枠は使用済みです。" : "Today's notice has already been sent.", MessageTypeDefOf.RejectInput, false);
                    }
                }
                else
                {
                    DrawLiraEventsTab(contentRect, currentDay, unlockedCount, ja);
                }
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void DrawHeader(Rect rect, int currentDay, int unlockedCount, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.12f, 0.14f, 0.19f, 0.96f));
            Widgets.DrawBox(rect, 1);

            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.96f, 0.91f, 0.78f);
                string title = ja
                    ? "リラ・継ぎ手の物語"
                    : "Lira, the Inheritor — Chronicle & Seasonal Story Theater";
                WindowUi.Label(new Rect(rect.x + 12f, rect.y + 4f, rect.width - 350f, 38f), title);

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = new Color(0.82f, 0.90f, 0.96f);
                string stats = ja
                    ? string.Format("経過 Day {0} ／ 年代記解放 {1}/8", currentDay, unlockedCount)
                    : string.Format("Day {0} | Chronicles {1}/8", currentDay, unlockedCount);
                WindowUi.Label(new Rect(rect.xMax - 330f, rect.y + 4f, 318f, 38f), stats);
            }
            finally
            {
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawTabBar(Rect rect, int unlockedCount, bool ja)
        {
            float tabW = (rect.width - 24f) / 4f;
            Rect t1 = new Rect(rect.x, rect.y, tabW, rect.height);
            Rect t2 = new Rect(rect.x + tabW + 8f, rect.y, tabW, rect.height);
            Rect t3 = new Rect(rect.x + (tabW + 8f) * 2f, rect.y, tabW, rect.height);

            Color savedColor = GUI.color;
            try
            {
                GUI.color = activeTab == TabScenario ? new Color(0.76f, 0.90f, 1f) : Color.white;
                if (WindowUi.ButtonText(new Rect(t3.xMax + 8f, rect.y, tabW, rect.height), ja ? "4. シナリオ物語" : "4. Scenario stories"))
                    activeTab = TabScenario;
                GUI.color = activeTab == TabChronicle ? new Color(0.76f, 0.90f, 1f) : Color.white;
                string label1 = ja
                    ? string.Format("1. 8 大年代記リーダー（{0}/8）", unlockedCount)
                    : string.Format("1. 8 Chronicle Chapters ({0}/8)", unlockedCount);
                if (WindowUi.ButtonText(t1, label1))
                {
                    activeTab = TabChronicle;
                }

                GUI.color = activeTab == TabFestivals ? new Color(0.76f, 0.90f, 1f) : Color.white;
                if (WindowUi.ButtonText(t2, ja ? "2. 季節祭と記念開催" : "2. Seasonal Festivals"))
                {
                    activeTab = TabFestivals;
                }

                GUI.color = activeTab == TabLiraEvents ? new Color(0.76f, 0.90f, 1f) : Color.white;
                if (WindowUi.ButtonText(t3, ja ? "3. 《リラ・継ぎ手》の出来事" : "3. Lira's 6 Signature Events"))
                {
                    activeTab = TabLiraEvents;
                }
            }
            finally
            {
                GUI.color = savedColor;
            }
        }

        private void DrawChronicleTab(Rect rect, RimWorld17LiraStoryTheaterController controller, bool ja)
        {
            float y = rect.y;
            if (!string.IsNullOrEmpty(statusBannerText))
            {
                DrawStatusBanner(new Rect(rect.x, y, rect.width, 28f));
                y += 34f;
            }

            float leftW = 360f;
            Rect leftRect = new Rect(rect.x, y, leftW, rect.yMax - y);
            Rect rightRect = new Rect(rect.x + leftW + 12f, y, rect.width - leftW - 12f, rect.yMax - y);

            ChronicleChapterDefinition[] chapters = RimWorld17LiraStoryTheaterController.GetChapters();
            if (selectedChapterIndex < 0 || selectedChapterIndex >= chapters.Length)
            {
                selectedChapterIndex = 0;
            }

            Widgets.DrawBoxSolid(leftRect, new Color(0.11f, 0.12f, 0.15f, 0.94f));
            Widgets.DrawBox(leftRect, 1);

            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                float rowH = 54f;
                Rect listOut = new Rect(leftRect.x + 6f, leftRect.y + 6f, leftRect.width - 12f, leftRect.height - 12f);
                Rect listView = new Rect(0f, 0f, listOut.width - 18f, chapters.Length * (rowH + 4f));

                WindowUi.BeginScrollView(listOut, ref chapterListScroll, listView);
                try
                {
                    for (int i = 0; i < chapters.Length; i++)
                    {
                        ChronicleChapterDefinition ch = chapters[i];
                        bool unlocked = RimWorld17LiraStoryTheaterController.IsChapterUnlocked(ch);
                        StoryBookmarkRecord bm = controller.GetBookmark(ch.ChapterId);
                        bool isFav = bm != null && bm.IsFavorite;
                        bool isRead = bm != null && bm.IsRead;

                        Rect rowRect = new Rect(0f, i * (rowH + 4f), listView.width, rowH);
                        Color bg = selectedChapterIndex == i
                            ? new Color(0.20f, 0.25f, 0.34f, 0.96f)
                            : (unlocked ? new Color(0.14f, 0.16f, 0.20f, 0.92f) : new Color(0.12f, 0.12f, 0.13f, 0.85f));
                        Widgets.DrawBoxSolid(rowRect, bg);
                        Widgets.DrawBox(rowRect, 1);

                        if (Widgets.ButtonInvisible(rowRect))
                        {
                            selectedChapterIndex = i;
                            if (unlocked)
                            {
                                controller.MarkChapterRead(ch.ChapterId);
                            }
                        }

                        Text.Font = GameFont.Small;
                        Text.Anchor = TextAnchor.MiddleLeft;
                        GUI.color = unlocked ? new Color(0.95f, 0.91f, 0.78f) : new Color(0.62f, 0.64f, 0.68f);
                        string prefix = isFav ? "★ " : "";
                        string title = unlocked
                            ? (prefix + (ja ? ch.TitleJa : ch.TitleEn))
                            : (ja ? string.Format("第{0}章（未解放）", ch.Index) : string.Format("Chapter {0} (Locked)", ch.Index));
                        WindowUi.Label(new Rect(rowRect.x + 8f, rowRect.y + 4f, rowRect.width - 16f, 22f), title);

                        GUI.color = unlocked ? new Color(0.74f, 0.86f, 0.82f) : new Color(0.56f, 0.58f, 0.62f);
                        string badge = unlocked
                            ? (isRead ? (ja ? "解放済・読了" : "Unlocked · Read") : (ja ? "解放済・未読" : "Unlocked · Unread"))
                            : (ja ? "クリックで解放ヒントを表示" : "Click to view unlock hint");
                        WindowUi.Label(new Rect(rowRect.x + 8f, rowRect.y + 28f, rowRect.width - 16f, 20f), badge);
                    }
                }
                finally
                {
                    Widgets.EndScrollView();
                }

                ChronicleChapterDefinition selected = chapters[selectedChapterIndex];
                DrawChapterReaderPane(rightRect, controller, selected, ja);
            }
            finally
            {
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawChapterReaderPane(Rect rect, RimWorld17LiraStoryTheaterController controller, ChronicleChapterDefinition chapter, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.12f, 0.13f, 0.16f, 0.95f));
            Widgets.DrawBox(rect, 1);

            bool unlocked = RimWorld17LiraStoryTheaterController.IsChapterUnlocked(chapter);
            StoryBookmarkRecord bm = controller.GetBookmark(chapter.ChapterId);
            bool isFav = bm != null && bm.IsFavorite;

            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                float x = rect.x + 16f;
                float y = rect.y + 14f;
                float w = rect.width - 32f;

                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.96f, 0.91f, 0.76f);
                WindowUi.Label(new Rect(x, y, w, 30f), ja ? chapter.TitleJa : chapter.TitleEn);
                y += 32f;

                Text.Font = GameFont.Small;
                GUI.color = new Color(0.78f, 0.85f, 0.92f);
                WindowUi.Label(new Rect(x, y, w, 24f), ja ? chapter.SubtitleJa : chapter.SubtitleEn);
                y += 32f;

                Rect bodyOut = new Rect(x, y, w, rect.height - 134f);
                Widgets.DrawBoxSolid(bodyOut, new Color(0.09f, 0.10f, 0.13f, 0.92f));
                Widgets.DrawBox(bodyOut, 1);

                string displayText = unlocked
                    ? (ja ? chapter.BodyJa : chapter.BodyEn)
                    : (ja ? "この章はまだ静かに閉じられています。\n\n" + chapter.UnlockHintJa : "This chapter remains gently sealed.\n\n" + chapter.UnlockHintEn);

                if (unlocked)
                {
                    string notes = RimWorld17LiraStoryTheaterController.StoryNote(
                        RimWorld17LiraStoryTheaterController.ResolveCurrentCampaignDay(), selectedChapterIndex, ja);
                    if (notes.Length != 0) displayText += "\n\n" + notes;
                }
                float textH = Text.CalcHeight(displayText, bodyOut.width - 40f) + 24f;
                Rect bodyView = new Rect(0f, 0f, bodyOut.width - 20f, Mathf.Max(bodyOut.height - 8f, textH));

                WindowUi.BeginScrollView(new Rect(bodyOut.x + 4f, bodyOut.y + 4f, bodyOut.width - 8f, bodyOut.height - 8f), ref chapterBodyScroll, bodyView);
                try
                {
                    Text.Anchor = TextAnchor.UpperLeft;
                    GUI.color = unlocked ? new Color(0.93f, 0.92f, 0.88f) : new Color(0.82f, 0.84f, 0.88f);
                    WindowUi.Label(new Rect(10f, 10f, bodyView.width - 20f, bodyView.height - 10f), displayText);
                }
                finally
                {
                    Widgets.EndScrollView();
                }

                float btnY = rect.yMax - 44f;
                GUI.color = isFav ? new Color(1f, 0.90f, 0.55f) : Color.white;
                string favBtn = isFav
                    ? (ja ? "★ お気に入り解除" : "★ Remove Favorite")
                    : (ja ? "★ お気に入り登録" : "★ Add Favorite");
                if (WindowUi.ButtonText(new Rect(x, btnY, 190f, 32f), favBtn))
                {
                    controller.ToggleFavorite(chapter.ChapterId);
                }

                GUI.color = unlocked ? new Color(0.76f, 0.94f, 0.84f) : new Color(0.65f, 0.65f, 0.65f);
                string letterBtn = ja ? "朗読レターを再発行" : "Reissue Reading Letter";
                if (WindowUi.ButtonText(new Rect(x + 202f, btnY, 220f, 32f), letterBtn))
                {
                    string feedback;
                    bool ok = controller.TryReissueChapterLetter(chapter, ja, out feedback);
                    statusBannerText = feedback;
                    statusBannerIsError = !ok;
                }

                if (unlocked)
                {
                    GUI.color = new Color(0.82f, 0.90f, 1f);
                    if (WindowUi.ButtonText(new Rect(rect.xMax - 176f, btnY, 160f, 32f), ja ? "読了として記録" : "Mark as Read"))
                    {
                        controller.MarkChapterRead(chapter.ChapterId);
                        statusBannerText = ja ? "読了フラグを記録しました。" : "Marked chapter as read.";
                        statusBannerIsError = false;
                    }
                }
            }
            finally
            {
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawFestivalsTab(Rect rect, RimWorld17LiraStoryTheaterController controller, bool ja)
        {
            float y = rect.y;
            if (!string.IsNullOrEmpty(statusBannerText))
            {
                DrawStatusBanner(new Rect(rect.x, y, rect.width, 28f));
                y += 34f;
            }

            string currentSeasonKey = RimWorld17LiraStoryTheaterController.ResolveCurrentSeasonKey();
            Rect actionBar = new Rect(rect.x, y, rect.width, 54f);
            Widgets.DrawBoxSolid(actionBar, new Color(0.13f, 0.16f, 0.20f, 0.95f));
            Widgets.DrawBox(actionBar, 1);

            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.95f, 0.91f, 0.78f);
                string lastDayText = controller.LastFestivalCelebrationDay >= 0
                    ? string.Format("Day {0}", controller.LastFestivalCelebrationDay)
                    : (ja ? "未記録" : "None");
                string info = ja
                    ? string.Format("季節祭の開催記録：{0} 回（最終記録：{1}） — 開催時期が到来していれば記念開催を実行できます。", controller.FestivalCelebrationCount, lastDayText)
                    : string.Format("Recorded Celebrations: {0} (Last: {1}) — Trigger a seasonal festival celebration when due.", controller.FestivalCelebrationCount, lastDayText);
                WindowUi.Label(new Rect(actionBar.x + 12f, actionBar.y + 6f, actionBar.width - 270f, 42f), info);

                GUI.color = new Color(0.78f, 0.95f, 0.82f);
                if (Verse.Prefs.DevMode && WindowUi.ButtonText(new Rect(actionBar.xMax - 246f, actionBar.y + 10f, 234f, 34f), ja ? "季節祭の記念開催を判定" : "Trigger Seasonal Festival"))
                {
                    string feedback;
                    bool ok = controller.TryTriggerSeasonalFestival(ja, out feedback);
                    statusBannerText = feedback;
                    statusBannerIsError = !ok;
                }

                y += 62f;
                SeasonalFestivalDefinition[] festivals = RimWorld17LiraStoryTheaterController.GetFestivals();
                Rect outRect = new Rect(rect.x, y, rect.width, rect.yMax - y);
                float cardH = 104f;
                Rect viewRect = new Rect(0f, 0f, outRect.width - 18f, festivals.Length * (cardH + 8f));

                WindowUi.BeginScrollView(outRect, ref festivalScroll, viewRect);
                try
                {
                    for (int i = 0; i < festivals.Length; i++)
                    {
                        SeasonalFestivalDefinition f = festivals[i];
                        bool isCurrentSeason = f.SeasonKey == currentSeasonKey;
                        Rect card = new Rect(0f, i * (cardH + 8f), viewRect.width, cardH);
                        Widgets.DrawBoxSolid(card, isCurrentSeason ? new Color(0.16f, 0.22f, 0.20f, 0.95f) : new Color(0.13f, 0.14f, 0.17f, 0.93f));
                        Widgets.DrawBox(card, 1);

                        Text.Font = GameFont.Medium;
                        Text.Anchor = TextAnchor.MiddleLeft;
                        GUI.color = isCurrentSeason ? new Color(0.98f, 0.92f, 0.70f) : new Color(0.90f, 0.88f, 0.80f);
                        string seasonBadge = isCurrentSeason ? (ja ? "  [現在の季節]" : "  [Current Season]") : "";
                        string heading = string.Format("{0} — {1}{2}", ja ? f.SeasonLabelJa : f.SeasonLabelEn, ja ? f.TitleJa : f.TitleEn, seasonBadge);
                        WindowUi.Label(new Rect(card.x + 14f, card.y + 8f, card.width - 28f, 28f), heading);

                        Text.Font = GameFont.Small;
                        Text.Anchor = TextAnchor.UpperLeft;
                        GUI.color = new Color(0.86f, 0.89f, 0.92f);
                        WindowUi.Label(new Rect(card.x + 14f, card.y + 40f, card.width - 28f, 56f), ja ? f.DescriptionJa : f.DescriptionEn);
                    }
                }
                finally
                {
                    Widgets.EndScrollView();
                }
            }
            finally
            {
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawLiraEventsTab(Rect rect, int currentDay, int unlockedCount, bool ja)
        {
            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;

            try
            {
                Rect voiceBox = new Rect(rect.x, rect.y, rect.width, 96f);
                Widgets.DrawBoxSolid(voiceBox, new Color(0.14f, 0.16f, 0.22f, 0.96f));
                Widgets.DrawBox(voiceBox, 1);

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.96f, 0.90f, 0.74f);
                string speaker = ja
                    ? string.Format("ストーリーテラー《リラ・継ぎ手》からの語りかけ（現在 Day {0} ／ 解放年代記 {1}/8）", currentDay, unlockedCount)
                    : string.Format("Message from Storyteller Lira, the Inheritor (Day {0} | Chronicles {1}/8)", currentDay, unlockedCount);
                WindowUi.Label(new Rect(voiceBox.x + 14f, voiceBox.y + 6f, voiceBox.width - 200f, 22f), speaker);

                GUI.color = new Color(0.82f, 0.91f, 1f);
                if (WindowUi.ButtonText(new Rect(voiceBox.xMax - 176f, voiceBox.y + 6f, 164f, 26f), ja ? "次の語りかけを聴く" : "Next Reflection"))
                {
                    liraVoiceIndex = (liraVoiceIndex + 1) % 4;
                }

                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = new Color(0.94f, 0.93f, 0.89f);
                string voiceLine = RimWorld17LiraStoryTheaterController.GetLiraVoiceMessage(liraVoiceIndex, currentDay, unlockedCount, ja);
                WindowUi.Label(new Rect(voiceBox.x + 14f, voiceBox.y + 36f, voiceBox.width - 28f, 54f), voiceLine);

                LiraEventArchiveDefinition[] events = RimWorld17LiraStoryTheaterController.GetLiraEvents();
                Rect outRect = new Rect(rect.x, voiceBox.yMax + 10f, rect.width, rect.yMax - voiceBox.yMax - 10f);
                float cardH = 80f;
                Rect viewRect = new Rect(0f, 0f, outRect.width - 18f, events.Length * (cardH + 6f));

                WindowUi.BeginScrollView(outRect, ref eventScroll, viewRect);
                try
                {
                    for (int i = 0; i < events.Length; i++)
                    {
                        LiraEventArchiveDefinition ev = events[i];
                        IncidentDef incDef = DefDatabase<IncidentDef>.GetNamedSilentFail(ev.IncidentDefName);
                        bool registered = incDef != null;

                        Rect card = new Rect(0f, i * (cardH + 6f), viewRect.width, cardH);
                        Widgets.DrawBoxSolid(card, new Color(0.12f, 0.14f, 0.17f, 0.94f));
                        Widgets.DrawBox(card, 1);

                        Text.Font = GameFont.Small;
                        Text.Anchor = TextAnchor.MiddleLeft;
                        GUI.color = new Color(0.95f, 0.91f, 0.76f);
                        string title = ja ? ev.TitleJa : ev.TitleEn;
                        string motif = ja ? ev.MotifJa : ev.MotifEn;
                        WindowUi.Label(new Rect(card.x + 12f, card.y + 6f, card.width - 274f, 22f), string.Format("{0}  —  {1}", title, motif));

                        Text.Anchor = TextAnchor.MiddleRight;
                        GUI.color = registered ? new Color(0.72f, 0.94f, 0.80f) : new Color(0.74f, 0.78f, 0.84f);
                        string defStatus = registered
                            ? (ja ? "発生可能" : "Available")
                            : (ja ? "現在は利用できません" : "Unavailable");
                        WindowUi.Label(new Rect(card.xMax - 256f, card.y + 6f, 244f, 22f), defStatus);

                        Text.Anchor = TextAnchor.UpperLeft;
                        GUI.color = new Color(0.86f, 0.89f, 0.92f);
                        WindowUi.Label(new Rect(card.x + 12f, card.y + 32f, card.width - 24f, 44f), ja ? ev.SummaryJa : ev.SummaryEn);
                    }
                }
                finally
                {
                    Widgets.EndScrollView();
                }
            }
            finally
            {
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawStatusBanner(Rect rect)
        {
            Color bg = statusBannerIsError ? new Color(0.38f, 0.15f, 0.15f, 0.95f) : new Color(0.14f, 0.30f, 0.20f, 0.95f);
            Widgets.DrawBoxSolid(rect, bg);
            Widgets.DrawBox(rect, 1);

            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                WindowUi.Label(new Rect(rect.x + 8f, rect.y, rect.width - 16f, rect.height), statusBannerText);
            }
            finally
            {
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }
    }
}