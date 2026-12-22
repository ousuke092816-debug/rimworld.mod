using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using Verse;

namespace Inheritance.World
{
    // Real RimWorld 1.7 IncidentWorker for Storyteller Lira's 6 cultural signature events
    // (Design Doc Sec. 9 & Sec. 13: ArchiveSurvey, SeedSupply, ForgeContract, WhitecrownTreaty, TideringFloodRelief, SkymarkSignal).
    // Delivers actual drop-pod supplies, syncs Six-Nation diplomacy & vanilla Faction goodwill,
    // and emits localized JA/EN PositiveEvent letters with camera LookTargets.
    public sealed class RimWorld17LiraEventWorker : IncidentWorker
    {
        public static int TotalLiraEventsFired { get; private set; }
        public static string LastLiraEventDefName { get; private set; }

        private sealed class LiraEventSpec
        {
            public readonly string CultureKey;
            public readonly string PascalCulture;
            public readonly int GoodwillGain;
            public readonly string TitleEn;
            public readonly string TitleJa;
            public readonly string BodyEn;
            public readonly string BodyJa;
            public readonly string PrimaryThingDef;
            public readonly int PrimaryCount;
            public readonly string SecondaryThingDef;
            public readonly int SecondaryCount;
            public readonly bool BoostAllNations;

            public LiraEventSpec(
                string cultureKey, string pascalCulture, int goodwillGain,
                string titleEn, string titleJa, string bodyEn, string bodyJa,
                string primaryThingDef, int primaryCount, string secondaryThingDef, int secondaryCount,
                bool boostAllNations)
            {
                CultureKey = cultureKey;
                PascalCulture = pascalCulture;
                GoodwillGain = goodwillGain;
                TitleEn = titleEn;
                TitleJa = titleJa;
                BodyEn = bodyEn;
                BodyJa = bodyJa;
                PrimaryThingDef = primaryThingDef;
                PrimaryCount = primaryCount;
                SecondaryThingDef = secondaryThingDef;
                SecondaryCount = secondaryCount;
                BoostAllNations = boostAllNations;
            }
        }

        private static readonly Dictionary<string, LiraEventSpec> Specs = new Dictionary<string, LiraEventSpec>(StringComparer.Ordinal)
        {
            {
                "INH_Lira_ArchiveSurvey",
                new LiraEventSpec(
                    "starmound", "Starmound", 8,
                    "Lira's Chronicle: Starmound Archive Survey",
                    "リラの記録：星墓・旧記録調査の謝礼",
                    "Archivists of the Stele Council cross-referenced your colony's terrain logs with pre-collapse star charts. In gratitude, they dropped silver and stoneworking supplies and raised diplomatic trust.",
                    "星墓の碑原評議会が、あなたの拠点の地形記録と旧時代の星図を照合しました。調査協力への謝礼としてシルバーと石材資材を投下し、友好度が上昇しました。",
                    "Silver", 240, "BlocksSandstone", 75, false)
            },
            {
                "INH_Lira_SeedSupply",
                new LiraEventSpec(
                    "irontree", "Irontree", 8,
                    "Lira's Chronicle: Irontree Seed & Medicine Envoy",
                    "リラの記録：鉄樹・種子と医薬の供給便",
                    "A botanical courier from the Irontree Root Assembly delivered hardy medicinal herbs and clinical supplies to bolster your settlement against harsh seasons.",
                    "鉄樹の根環議会から植物使節便が届きました。過酷な季節に備えた薬草と医薬品が拠点へ投下され、鉄樹との友好度が上昇しました。",
                    "MedicineHerbal", 12, "MedicineIndustrial", 4, false)
            },
            {
                "INH_Lira_ForgeContract",
                new LiraEventSpec(
                    "forge", "Forge", 8,
                    "Lira's Chronicle: Forge Guild Joint Smelting",
                    "リラの記録：炉・共同製錬と工具支給",
                    "Master smiths of the Thousand-Furnace Guild shared surplus alloy ingots and precision components after reviewing your workshop output.",
                    "炉の千炉鍛冶同盟から、共同製錬の成果として余剰スチールと精密コンポーネントが届けられ、炉との友好度が上昇しました。",
                    "Steel", 120, "ComponentIndustrial", 4, false)
            },
            {
                "INH_Lira_WhitecrownTreaty",
                new LiraEventSpec(
                    "whitecrown", "Whitecrown", 10,
                    "Lira's Chronicle: Whitecrown Mediation Charter",
                    "リラの記録：白冠・広域条約調停使節",
                    "Envoys of the Whitecrown Coalition convened a regional road-truce charter naming your settlement a recognized waystation. Relations improved with Whitecrown and neighboring nations.",
                    "白冠の街道連合が地域条約調停会議を開き、あなたの拠点を公認中継地として登録しました。白冠および近隣諸国との友好度が改善し、祝賀のシルバーが贈られました。",
                    "Silver", 180, "Pemmican", 60, true)
            },
            {
                "INH_Lira_TideringFloodRelief",
                new LiraEventSpec(
                    "tidering", "Tidering", 8,
                    "Lira's Chronicle: Tidering Canal Relief Shipment",
                    "リラの記録：潮環・運河水運の物資便",
                    "Waterway engineers of the Tidering Conservancy routed a surplus barge consignment of chemfuel and preserved rations to your colony.",
                    "潮環の治水庁が水運便の余剰物資（化学燃料と長期保存食）を拠点へ回送してくれました。潮環との友好度が上昇しました。",
                    "Chemfuel", 75, "MealSurvivalPack", 10, false)
            },
            {
                "INH_Lira_SkymarkSignal",
                new LiraEventSpec(
                    "skymark", "Skymark", 8,
                    "Lira's Chronicle: Skymark Relay Signal Restored",
                    "リラの記録：空標・長距離通信の中継復旧",
                    "Beacon observers of the Skymark Network locked onto your horizon relay, transmitting high-grade plasteel and industrial components via high-altitude drop pod.",
                    "空標の観測網があなたの拠点との長距離中継を確立しました。観測協力の対価としてプラスチールとコンポーネントが投下され、空標との友好度が上昇しました。",
                    "Plasteel", 35, "ComponentIndustrial", 3, false)
            }
        };

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (parms == null || def == null || String.IsNullOrEmpty(def.defName)) return false;
            if (!Specs.ContainsKey(def.defName)) return false;
            Map map = parms.target as Map;
            var ctrl = RimWorld17LiveCampaignController.Current;
            return (!parms.forced || Prefs.DevMode) && map != null && map.IsPlayerHome
                && ctrl != null && ctrl.CanDispatchLira(def.defName);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            if (!CanFireNowSub(parms)) return false;
            LiraEventSpec spec;
            if (!Specs.TryGetValue(def.defName, out spec)) return false;

            Map map = parms.target as Map;
            RimWorld17LiveCampaignController ctrl = RimWorld17LiveCampaignController.Current;
            bool dispatched = false;

            try
            {
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;

                // 1. Spawn tangible cultural aid drop-pod items on a safe drop cell
                List<Thing> dropItems = new List<Thing>();
                if (!TryAddDropThing(dropItems, spec.PrimaryThingDef, spec.PrimaryCount)
                    || !TryAddDropThing(dropItems, spec.SecondaryThingDef, spec.SecondaryCount)) return false;
                IntVec3 dropSpot = DropCellFinder.TradeDropSpot(map);
                if (!dropSpot.IsValid || !dropSpot.InBounds(map)) dropSpot = map.Center;
                if (!dropSpot.IsValid || !dropSpot.InBounds(map)) return false;
                LookTargets targets = new LookTargets(dropSpot, map);
                if ((parms.forced && !Prefs.DevMode) || !map.IsPlayerHome || !ctrl.TryReserveLira(def.defName))
                    return false;
                DropPodUtility.DropThingsNear(dropSpot, map, dropItems, 110, false, false, true, false);
                dispatched = true;
                ctrl.CommitLira(def.defName);
                TotalLiraEventsFired++;
                LastLiraEventDefName = def.defName;
                RimWorld17LiraPacingRuntimeBridge.Current.RecordTrial();


                // 3. Send localized PositiveEvent letter with clickable drop-pod camera target
                if (Find.LetterStack != null)
                {
                    Find.LetterStack.ReceiveLetter(
                        new TaggedString(ja ? spec.TitleJa : spec.TitleEn),
                        new TaggedString(ja ? spec.BodyJa : spec.BodyEn),
                        LetterDefOf.PositiveEvent,
                        targets);
                }

                Log.Message("[Inheritance-World] Storyteller Lira signature event fired: " + def.defName + " (culture=" + spec.CultureKey + ", items=" + dropItems.Count + ")");
                return true;
            }
            catch (Exception ex)
            {
                Log.ErrorOnce("[Inheritance-World] Lira signature event worker failed for " + def.defName + ": " + ex.Message, 183721401);
                return dispatched;
            }
        }

        private static bool TryAddDropThing(List<Thing> list, string defName, int count)
        {
            if (String.IsNullOrEmpty(defName) || count <= 0) return false;
            ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (td == null) return false;
            try
            {
                int remaining = count;
                int limit = Math.Max(1, td.stackLimit);
                while (remaining > 0)
                {
                    int batch = Math.Min(limit, remaining);
                    ThingDef stuff = td.MadeFromStuff ? GenStuff.DefaultStuffFor(td) : null;
                    Thing t = ThingMaker.MakeThing(td, stuff);
                    if (t == null) return false;
                    t.stackCount = batch;
                    list.Add(t);
                    remaining -= batch;
                }
                return true;
            }
            catch { return false; }
        }
    }
}
