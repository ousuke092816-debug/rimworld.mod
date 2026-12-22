using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Inheritance.World
{
    // Playable temporary cultural district map (Market & Civic Quarter) for any of the 24 Six-Nation cities.
    // Scales dynamically across city tiers (Tier 1 village 65x65 .. Tier 4 capital 95x95 with dual merchants).
    // Preserves legacy Schema-9 save compatibility via standard RimWorld MapParent Scribe persistence.
    public sealed class RimWorld17CityDistrictSite : MapParent
    {
        public string cityId = "";
        public string cultureKey = "starmound";
        public string cityDisplayName = "";
        public int cityTier = 2;
        public bool districtBuilt;
        public bool envoyNegotiatedThisVisit;
        public int dispatchedPawnThingId = -1;
        public int returnHomeTileId = -1;
        public IntVec3 returnHomeCell = IntVec3.Invalid;
        public int civicEnvoyThingId = -1;
        public string visitId = "";
        public int districtMapId = -1;
        public bool mapRetired;
        public List<int> returnIds = new List<int>();
        public List<Pawn> detached = new List<Pawn>();

        public override string Label
        {
            get
            {
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                string name = String.IsNullOrEmpty(cityDisplayName) ? (String.IsNullOrEmpty(cityId) ? base.Label : cityId) : cityDisplayName;
                string tierStr = ja ? ("段階" + cityTier.ToString(CultureInfo.InvariantCulture)) : ("T" + cityTier.ToString(CultureInfo.InvariantCulture));
                return ja ? ("都市地区：" + name + "（" + tierStr + "・市場行政区）") : ("City District: " + name + " (" + tierStr + ")");
            }
        }

        public override bool ShouldRemoveMapNow(out bool alsoRemoveWorldObject)
        {
            // Keep the district map open until the player explicitly departs via the dashboard or map gizmo.
            alsoRemoveWorldObject = false;
            return false;
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo g in base.GetGizmos()) yield return g;
foreach (Gizmo local in RimWorld17ExchangeWorld11.LocalGizmos(this)) yield return local;

            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (HasMap && Map != null)
            {
                Command_Action jump = new Command_Action();
                jump.defaultLabel = ja ? "地区マップを見る" : "View District Map";
                jump.defaultDesc = ja ? "この都市の市場・行政区マップへカメラを移動します。" : "Jump camera to this city's Market & Civic District map.";
                jump.action = delegate
                {
                    CameraJumper.TryJump(new GlobalTargetInfo(Map.Center, Map));
                };
                yield return jump;

                Command_Action negotiate = new Command_Action();
                negotiate.defaultLabel = ja
                    ? (envoyNegotiatedThisVisit ? "現地交渉済み（済）" : "現地外交使節と交渉")
                    : (envoyNegotiatedThisVisit ? "Envoy Talked (Done)" : "Negotiate with Civic Envoy");
                negotiate.defaultDesc = ja
                    ? "派遣使節と現地使節がいる場合に交渉します。友好度が上がるのは訪問ごとに一度です。"
                    : "Both envoys must be present. Gain goodwill once per visit.";
                if (envoyNegotiatedThisVisit)
                    negotiate.Disable(ja ? "今回の訪問ではすでに交渉を完了しています。" : "Already negotiated during this visit.");
                else if (dispatchedPawnThingId < 0 || civicEnvoyThingId < 0 || String.IsNullOrEmpty(visitId))
                    negotiate.Disable(ja ? "両使節と訪問記録が必要です。" : "Requires both envoys and an identified visit.");
                negotiate.action = delegate
                {
                    RimWorld17CityDistrictMapController ctrl = RimWorld17CityDistrictMapController.Current;
                    if (ctrl != null)
                    {
                        string msg = ctrl.NegotiateWithDistrictEnvoy(this);
                        Messages.Message(msg, MessageTypeDefOf.NeutralEvent, false);
                    }
                };
                if (Prefs.DevMode) yield return negotiate;

                Command_Action exit = new Command_Action();
                exit.defaultLabel = ja ? "地区を閉じる" : "Depart District Map";
                exit.defaultDesc = ja ? "キャラバンを再編成し、全員が退出してから地区を閉じます。" : "Reform your caravan and leave before closing the district.";
                exit.action = delegate
                {
                    RimWorld17CityDistrictMapController ctrl = RimWorld17CityDistrictMapController.Current;
                    if (ctrl != null)
                    {
                        string msg = ctrl.ExitDistrict(this);
                        Messages.Message(msg, MessageTypeDefOf.NeutralEvent, false);
                    }
                };
                yield return exit;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref cityId, "inhDistrictCityId", "");
            Scribe_Values.Look(ref cultureKey, "inhDistrictCultureKey", "starmound");
            Scribe_Values.Look(ref cityDisplayName, "inhDistrictCityName", "");
            Scribe_Values.Look(ref cityTier, "inhDistrictCityTier", 2);
            Scribe_Values.Look(ref districtBuilt, "inhDistrictBuilt", false);
            Scribe_Values.Look(ref envoyNegotiatedThisVisit, "inhDistrictNegotiated", false);
            Scribe_Values.Look(ref dispatchedPawnThingId, "inhDistrictEnvoyId", -1);
            Scribe_Values.Look(ref returnHomeTileId, "inhDistrictReturnTile", -1);
            Scribe_Values.Look(ref returnHomeCell, "inhDistrictReturnCell", IntVec3.Invalid);
            Scribe_Values.Look(ref civicEnvoyThingId, "inhDistrictCivicEnvoyId", -1);
            Scribe_Values.Look(ref visitId, "inhDistrictVisitId", "");
            Scribe_Values.Look(ref districtMapId, "inhDistrictMapId", -1);
            Scribe_Values.Look(ref mapRetired, "inhDistrictMapRetired", false);
            Scribe_Collections.Look(ref returnIds, "inhDistrictReturnIds", LookMode.Value);
            Scribe_Collections.Look(ref detached, "inhDistrictDetached", LookMode.Deep);
            if (returnIds == null) returnIds = new List<int>();
            if (detached == null) detached = new List<Pawn>();
        }
    }

    // WorldComponent managing playable Tier 1..4 NPC City Market & Civic District maps (Design Doc Sec. 3 & Sec. 15).
    public sealed class RimWorld17CityDistrictMapController : WorldComponent
    {
        private static readonly string[] CultureKeys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] PascalNames = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

        private static readonly Dictionary<string, string[]> CultureArchitectureDefs = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "starmound",  new string[] { "INH_Arch_StarmoundArchive", "INH_Arch_StarmoundRepairBench", "INH_Arch_StarmoundAnchorLamp", "INH_Arch_StarmoundSteleWall" } },
            { "irontree",   new string[] { "INH_Arch_IrontreeGreenhouse", "INH_Arch_IrontreeVat", "INH_Arch_IrontreeBed", "INH_Arch_IrontreeFence" } },
            { "forge",      new string[] { "INH_Arch_ForgeFurnace", "INH_Arch_ForgeAnvil", "INH_Arch_ForgeGenerator", "INH_Arch_ForgeShieldWall" } },
            { "whitecrown", new string[] { "INH_Arch_WhitecrownTable", "INH_Arch_WhitecrownRack", "INH_Arch_WhitecrownWatchtower", "INH_Arch_WhitecrownFloor" } },
            { "tidering",   new string[] { "INH_Arch_TideringPurifier", "INH_Arch_TideringBasin", "INH_Arch_TideringRack", "INH_Arch_TideringSeawall" } },
            { "skymark",    new string[] { "INH_Arch_SkymarkSignal", "INH_Arch_SkymarkBench", "INH_Arch_SkymarkTower", "INH_Arch_SkymarkFrame" } }
        };

        private static readonly Dictionary<string, string> CultureExchangeLandmark = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "starmound",  "INH_Exch_RepairBarricade" },
            { "irontree",   "INH_Exch_PurifyingCultivationTank" },
            { "forge",      "INH_Exch_HeavyForgedFortressDoor" },
            { "whitecrown", "INH_Exch_ObservationPatrolTower" },
            { "tidering",   "INH_Exch_PurifyingCultivationTank" },
            { "skymark",    "INH_Exch_FiringEmplacement" }
        };

        private static readonly Dictionary<string, string[]> CulturePlazaTerrains = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "starmound",  new string[] { "FlagstoneSandstone", "FlagstoneGranite", "PavedTile", "Concrete" } },
            { "irontree",   new string[] { "WoodPlankFloor", "PavedTile", "Concrete" } },
            { "forge",      new string[] { "MetalTile", "PavedTile", "Concrete" } },
            { "whitecrown", new string[] { "TileMarble", "FlagstoneLimestone", "PavedTile", "Concrete" } },
            { "tidering",   new string[] { "Concrete", "FlagstoneSlate", "PavedTile" } },
            { "skymark",    new string[] { "PavedTile", "MetalTile", "Concrete" } }
        };

        private static readonly Dictionary<string, string[]> CultureTradeSpecialtyDefs = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "starmound",  new string[] { "INH_Apparel_StarmoundRobe", "INH_Weapon_StarmoundStaff", "BlocksSandstone", "Gold", "ComponentIndustrial", "Plasteel" } },
            { "irontree",   new string[] { "INH_Apparel_IrontreeCloak", "INH_Weapon_IrontreeBow", "MedicineHerbal", "MedicineIndustrial", "Neutroamine", "Gold" } },
            { "forge",      new string[] { "INH_Apparel_ForgeApron", "INH_Weapon_ForgeHammer", "Steel", "ComponentIndustrial", "Plasteel", "Uranium" } },
            { "whitecrown", new string[] { "INH_Apparel_WhitecrownCoat", "INH_Weapon_WhitecrownBlade", "MedicineIndustrial", "Gold", "INH_Exch_CoastalScoutGear", "ComponentIndustrial" } },
            { "tidering",   new string[] { "INH_Apparel_TideringSuit", "INH_Weapon_TideringHarpoon", "Chemfuel", "ComponentIndustrial", "INH_Exch_CoastalScoutGear", "Plasteel" } },
            { "skymark",    new string[] { "INH_Apparel_SkymarkVisor", "INH_Weapon_SkymarkCarbine", "ComponentIndustrial", "Plasteel", "Gold", "MedicineIndustrial" } }
        };

        public int LastCityTier { get; private set; }
        public int LastMapSize { get; private set; }
        public int LastBuiltBuildingCount { get; private set; }
        public int LastSpawnedNpcCount { get; private set; }
        public int LastTraderCount { get; private set; }
        public bool LastTraderReady { get; private set; }
        public bool LastEnvoyDispatched { get; private set; }

        public RimWorld17CityDistrictMapController(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17CityDistrictMapController Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17CityDistrictMapController>(); }
        }

        public RimWorld17CityDistrictSite FindActiveDistrictSite()
        {
            if (Find.WorldObjects == null) return null;
            foreach (WorldObject wo in Find.WorldObjects.AllWorldObjects)
            {
                RimWorld17CityDistrictSite site = wo as RimWorld17CityDistrictSite;
                if (site != null) return site;
            }
            return null;
        }

        public string ActiveCityId
        {
            get
            {
                RimWorld17CityDistrictSite site = FindActiveDistrictSite();
                return site == null ? null : site.cityId;
            }
        }

        public bool IsDistrictMapOpen
        {
            get
            {
                RimWorld17CityDistrictSite site = FindActiveDistrictSite();
                return site != null && (site.mapRetired || (site.HasMap && site.Map != null));
            }
        }

        private bool districtBusy;

        private static bool Owns(Map map, RimWorld17CityDistrictSite site)
        {
            if (site == null || map == null || map.IsPlayerHome || map.Parent != site || site.Map != map ||
                map.Tile != site.Tile || !site.HasMap || !Find.WorldObjects.Contains(site) || !Find.Maps.Contains(map) ||
                (site.districtMapId != -1 && site.districtMapId != map.uniqueID)) return false;
            foreach (Map other in Find.Maps)
                if (other != null && other != map && (other.Tile == site.Tile || other.Parent == site)) return false;
            return true;
        }

        private static bool EnvoyPresent(Map map, int id, Faction faction)
        {
            if (id < 0 || faction == null) return false;
            int matches = 0;
            foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
            {
                if (p == null || p.thingIDNumber != id) continue;
                if (!OnMap(p, map, id) || p.Faction != faction || p.Downed || p.InMentalState) return false;
                matches++;
            }
            return matches == 1;
        }

        private static bool BothEnvoys(RimWorld17CityDistrictSite site)
        {
            return site != null && site.districtBuilt && site.cityTier >= 2 && !site.envoyNegotiatedThisVisit &&
                !String.IsNullOrEmpty(site.visitId) && site.dispatchedPawnThingId != site.civicEnvoyThingId &&
                site.Faction != null && !site.Faction.IsPlayer && site.Faction.def != null &&
                site.Faction.def.defName == "INH_Faction_" + ToPascalCulture(site.cultureKey) &&
                Owns(site.Map, site) && EnvoyPresent(site.Map, site.dispatchedPawnThingId, Faction.OfPlayer) &&
                EnvoyPresent(site.Map, site.civicEnvoyThingId, site.Faction);
        }

        public string NegotiateWithDistrictEnvoy()
        {
            return NegotiateWithDistrictEnvoy(FindActiveDistrictSite());
        }

        internal string NegotiateWithDistrictEnvoy(RimWorld17CityDistrictSite site)
        {
            if (!Prefs.DevMode) return "現地の依頼または贈り物を選んでください。";
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            string denied = ja ? "訪問と両使節の所在を確認できないか、交渉済みです。" : "Visit or envoys unavailable, or talks already completed.";
            if (districtBusy || site == null || site != FindActiveDistrictSite()) return denied;
            districtBusy = true;
            try
            {
                RimWorld17LiveCampaignController live = RimWorld17LiveCampaignController.Current;
                if (live == null || !BothEnvoys(site)) return denied;
                string id;
                DistrictAccessReport access = live.DistrictAccess(site.cityId, out id);
                if (access == null || id != site.visitId || access.HostNationId != site.cultureKey ||
                    access.VisitorNationId == access.HostNationId) return denied;

                int gain;
                if (!live.TryDistrictGoodwill(access, site.cityTier >= 4 ? 8 : (site.cityTier == 3 ? 6 : 5), out gain))
                    return ja ? "友好度が上がらなかったため、交渉権を保持しました。" : "No goodwill gained. Talks remain available.";
                site.envoyNegotiatedThisVisit = true;
                bool mirrored = false;
                try { mirrored = RimWorld17ExchangeWorld11.Independent || site.Faction.TryAffectGoodwillWith(Faction.OfPlayer, gain, false, false, null, null); }
                catch (Exception ex) { Log.Warning("[Inheritance-World] Faction goodwill: " + ex.Message); }
                string note = mirrored ? "" : (ja ? " 勢力への反映は未確認です。" : " Faction update unconfirmed.");
                string nation = CanonicalCultureNames.Get(site.cultureKey, ja);
                RimWorld17CityDistrictLoreTable.CityDistrictProfile prof = RimWorld17CityDistrictLoreTable.Get(site.cityId);
                string line = prof == null ? "" : " " + (ja ? prof.EnvoyLineJa : prof.EnvoyLineEn);
                return (ja ? nation + "との交渉で友好度が " + gain + " 上がりました。" :
                    "Talks with " + nation + " increased goodwill by " + gain + ".") + line + note;
            }
            catch (Exception ex)
            {
                Log.Warning("[Inheritance-World] District talks: " + ex.Message);
                return site.envoyNegotiatedThisVisit ? (ja ? "交渉済みです。" : "Talks already completed.") : denied;
            }
            finally { districtBusy = false; }
        }

        public string EnterCityDistrictMap(string cityId, bool dispatchEnvoyPawn)
        {
            string feedback;
            bool created;
            TryEnterCityDistrictMap(cityId, dispatchEnvoyPawn, out created, out feedback);
            return feedback;
        }

        internal bool TryEnterCityDistrictMap(string cityId, bool dispatchEnvoyPawn, out bool created, out string feedback)
        {
            created = false;
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            feedback = ja ? "地区の処理中です。" : "District operation in progress.";
            if (!PhysicalCityComp11.TakePermission(cityId, dispatchEnvoyPawn)) { feedback = "到着したキャラバンから入場してください。"; return false; }
            if (districtBusy) return false;
            districtBusy = true;
            try
            {
                bool jumped;
                feedback = EnterDistrict(cityId, dispatchEnvoyPawn, ja, out created, out jumped);
                return created || jumped;
            }
            catch (Exception ex)
            {
                Log.Warning("[Inheritance-World] District entry: " + ex);
                feedback = (ja ? "地区への入場を中止しました。 " : "District entry stopped. ") + ex.Message;
                return false;
            }
            finally { districtBusy = false; }
        }

        private static bool SameAccess(DistrictAccessReport expected, DistrictAccessReport actual)
        {
            return actual != null && expected.CityId == actual.CityId &&
                expected.VisitorNationId == actual.VisitorNationId && expected.HostNationId == actual.HostNationId;
        }

        private static bool VisitMatches(RimWorld17LiveCampaignController live, DistrictAccessReport access, string id)
        {
            string current;
            return !String.IsNullOrEmpty(id) && SameAccess(access, live.DistrictAccess(access.CityId, out current)) &&
                id == current;
        }

        private string EnterDistrict(string cityId, bool dispatchEnvoyPawn, bool ja, out bool created, out bool jumped)
        {
            created = false;
            jumped = false;
            string denied = ja ? "訪問条件を確認できないため入場を中止しました。" : "District visit not authorized.";
            string occupied = ja ? "地区用の空きタイルを確認できません。" : "No free district tile confirmed.";
            RimWorld17CityDistrictSite existing = FindActiveDistrictSite();
            if (String.IsNullOrEmpty(cityId)) return denied;
            if (existing != null && existing.cityId == cityId && Owns(existing.Map, existing) && existing.districtBuilt)
            {
                CameraJumper.TryJump(new GlobalTargetInfo(existing.Map.Center, existing.Map));
                jumped = true;
                return ja ? "開いている地区に移動しました。" : "Focused the open district.";
            }

            RimWorld17LiveCampaignController live = RimWorld17LiveCampaignController.Current;
            WorldObjectDef def = DefDatabase<WorldObjectDef>.GetNamedSilentFail("INH_CityDistrictMap");
            if (live == null || def == null || Find.Maps == null || Find.WorldObjects == null) return denied;
            string prior;
            DistrictAccessReport access = live.DistrictAccess(cityId, out prior);
            if (access == null) return denied;
            int cityTileId;
            if (!live.TryGetCityTile(cityId, out cityTileId) || cityTileId < 0) return denied;
            int tileId = PickDistrictSiteTile(cityTileId);
            if (tileId < 0) return occupied;
            PlanetTile tile = new PlanetTile(tileId, 0);
            string cultureKey = ParseCultureKey(cityId);
            int tier = ParseCityTier(cityId);
            string pascal = ToPascalCulture(cultureKey);
            Settlement settlement = FindCitySettlement(cityTileId, pascal);
            Faction cityFaction = ResolveCityFaction(settlement, pascal);
            if (cityFaction == null || cityFaction.IsPlayer || cityFaction.def == null ||
                cityFaction.def.defName != "INH_Faction_" + pascal) return denied;
            string cityName = settlement != null && !String.IsNullOrEmpty(settlement.Name)
                ? settlement.Name : CanonicalCultureNames.Get(cultureKey, ja);
            int mapDim = tier <= 1 ? 65 : (tier == 2 ? 75 : (tier == 3 ? 85 : 95));
            string current;
            if (!SameAccess(access, live.DistrictAccess(cityId, out current)) || prior != current) return denied;
            if (!FreeTile(tile, null)) return occupied;
            if (existing != null)
            {
                string reason;
                if (!TryExitDistrict(existing, ja, out reason)) return reason;
            }
            if (FindActiveDistrictSite() != null || !FreeTile(tile, null)) return occupied;
            if (!SameAccess(access, live.DistrictAccess(cityId, out current)) || current != prior) return denied;

            RimWorld17CityDistrictSite site = WorldObjectMaker.MakeWorldObject(def) as RimWorld17CityDistrictSite;
            if (site == null || Find.WorldObjects.Contains(site) || site.HasMap) return denied;
            site.Tile = tile;
            site.cityId = cityId;
            site.cultureKey = cultureKey;
            site.cityDisplayName = cityName;
            site.cityTier = tier;
            site.SetFaction(cityFaction);
            site.districtMapId = -2; // No map is trusted until identity has been proved.
            HashSet<Map> before = new HashSet<Map>(Find.Maps);
            bool attemptedAdd = false;
            bool generating = false;
            Map generated = null;
            string visit = prior;
            try
            {
                if (visit == null) visit = live.BeginDistrictVisit(access);
                if (!VisitMatches(live, access, visit)) return denied;
                site.visitId = visit;
                if (!FreeTile(tile, null)) return occupied;
                attemptedAdd = true;
                Find.WorldObjects.Add(site);
                if (!VisitMatches(live, access, visit)) return denied;
                if (!FreeTile(tile, site)) return occupied;
                before.UnionWith(Find.Maps);
                generating = true;
                Map districtMap = GetOrGenerateMapUtility.GetOrGenerateMap(tile, new IntVec3(mapDim, 1, mapDim), null);
                generating = false;
                if (!NewDistrict(site, tile, districtMap, before)) return occupied;
                generated = districtMap;
                site.districtMapId = districtMap.uniqueID;
                if (!VisitMatches(live, access, visit) || !Owns(districtMap, site) || !NoResidents(districtMap)) return denied;

                LastCityTier = tier;
                LastMapSize = mapDim;
                LastBuiltBuildingCount = 0;
                LastSpawnedNpcCount = 0;
                LastTraderCount = 0;
                LastTraderReady = false;
                LastEnvoyDispatched = false;
                BuildCulturalDistrict(districtMap, site, cultureKey, pascal, tier, cityFaction);
                site.districtBuilt = true;
                if (!VisitMatches(live, access, visit) || !Owns(districtMap, site)) return denied;
                Pawn dispatchedEnvoy = dispatchEnvoyPawn ? TryDispatchPlayerEnvoy(districtMap, site, tier) : null;
                LastEnvoyDispatched = dispatchedEnvoy != null;
                if (!VisitMatches(live, access, visit) || !Owns(districtMap, site)) return denied;
                created = true;
                try
                {
                    RimWorld17ChronicleDirector chron = RimWorld17ChronicleDirector.Current;
                    if (chron != null) chron.NotifyMilestoneFlag("first_district_visit");
                }
                catch (Exception ex) { Log.Warning("[Inheritance-World] District milestone: " + ex.Message); }
                try
                {
                    if (dispatchedEnvoy != null && dispatchedEnvoy.Spawned)
                        CameraJumper.TryJumpAndSelect(new GlobalTargetInfo(dispatchedEnvoy));
                    else
                        CameraJumper.TryJump(new GlobalTargetInfo(districtMap.Center, districtMap));
                }
                catch { }

                Log.Message("[Inheritance-World] Entered Tier " + tier + " city district map: city=" + cityId + " (" + cityName + "); size=" + mapDim + "; buildings=" + LastBuiltBuildingCount + "; npcs=" + LastSpawnedNpcCount + "; traders=" + LastTraderCount + "; envoy=" + LastEnvoyDispatched);

                RimWorld17CityDistrictLoreTable.CityDistrictProfile cityProf = RimWorld17CityDistrictLoreTable.Get(cityId);
                if (cityProf != null)
                {
                    try
                    {
                        string welcomeBanner = ja
                            ? ("【" + cityProf.NameJa + "】" + cityProf.IntroJa + " 商人：" + cityProf.MerchantLineJa)
                            : ("[" + cityProf.NameEn + "] " + cityProf.IntroEn + " Merchant: " + cityProf.MerchantLineEn);
                        Messages.Message(welcomeBanner, MessageTypeDefOf.PositiveEvent, false);
                    }
                    catch { }
                }

                return ja
                    ? ("都市「" + cityName + "」（段階" + tier + "・" + mapDim + "×" + mapDim + "）の市場・行政区マップに入場しました（文化建築 " + LastBuiltBuildingCount + " 棟／NPC " + LastSpawnedNpcCount + " 名／商人 " + LastTraderCount + " 名" + (LastEnvoyDispatched ? "／使節派遣済・右クリックで取引可能" : "／見学モード") + "）。")
                    : ("Entered Tier " + tier + " " + cityName + " District (" + mapDim + "x" + mapDim + ", buildings=" + LastBuiltBuildingCount + ", NPCs=" + LastSpawnedNpcCount + ", traders=" + LastTraderCount + ").");
            }
            finally
            {
                // A transfer in doubt must leave its own site, map and visit available for recovery.
                if (!created && site.dispatchedPawnThingId < 0)
                {
                    if (attemptedAdd) CancelNewSite(site, tile, before, generating ? site.Map : generated);
                    if (prior == null && !String.IsNullOrEmpty(visit) && !Find.WorldObjects.Contains(site) &&
                        !live.EndDistrictVisit(cityId, visit))
                        throw new InvalidOperationException(ja ? "訪問終了を確認できません。" : "Visit closure unconfirmed.");
                }
            }
        }

        private static bool NewDistrict(RimWorld17CityDistrictSite site, PlanetTile tile, Map map, HashSet<Map> before)
        {
            if (map == null || map.uniqueID < 0 || before.Contains(map) || site.Tile != tile || map.Tile != tile ||
                map.Parent != site || site.Map != map || map.IsPlayerHome || !Find.Maps.Contains(map) ||
                !Find.WorldObjects.Contains(site) || !site.HasMap) return false;
            foreach (Map prior in before)
                if (prior != null && prior.uniqueID == map.uniqueID) return false;
            foreach (Map other in Find.Maps)
                if (other != null && other != map && (other.Tile == tile || other.Parent == site)) return false;
            foreach (WorldObject other in Find.WorldObjects.AllWorldObjects)
                if (other != null && other != site && other.Tile == tile) return false;
            return true;
        }

        private static void CancelNewSite(RimWorld17CityDistrictSite site, PlanetTile tile, HashSet<Map> before, Map generated)
        {
            if (!Find.WorldObjects.Contains(site) || site.Tile != tile) return;
            Map map = site.Map;
            if (map != null)
            {
                if (map != generated || !NewDistrict(site, tile, map, before) || !NoResidents(map)) return;
                site.districtMapId = map.uniqueID;
                Verse.Current.Game.DeinitAndRemoveMap(map, true);
                if (Find.Maps.Contains(map)) return;
            }
            if (site.HasMap || site.Map != null) return;
            foreach (Map other in Find.Maps)
                if (other != null && other.Parent == site) return;
            if (Find.WorldObjects.Contains(site)) Find.WorldObjects.Remove(site);
        }

        public string ExitActiveDistrictMap()
        {
            return ExitDistrict(FindActiveDistrictSite());
        }

        internal string ExitDistrict(RimWorld17CityDistrictSite site)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (districtBusy) return ja ? "地区の処理中です。" : "District operation in progress.";
            districtBusy = true;
            try
            {
                string result;
                TryExitDistrict(site, ja, out result);
                return result;
            }
            finally { districtBusy = false; }
        }

        private bool TryExitDistrict(RimWorld17CityDistrictSite site, bool ja, out string result)
        {
            result = ja ? "全員の帰還と地区の保全を確認できません。退出を中止しました。" :
                "Party or map ownership unconfirmed. Departure stopped.";
            try
            {
                if (site == null || site != FindActiveDistrictSite() || Find.Maps == null) return false;
                if (!site.mapRetired)
                {
                    Map district = site.Map;
                    if (!Prefs.DevMode && site.dispatchedPawnThingId < 0 && site.returnIds.Count == 0 && site.detached.Count == 0 && (district == null || !NoResidents(district))) { result = "全員でキャラバンを再編成してから地区を閉じてください。"; return false; }
                    if (!Owns(district, site) || !ReturnParty(site, district)) return false;
                    if (!Owns(district, site) || !NoResidents(district)) return false;
                    result = ja ? "地図の撤去を確認できません。" : "Map removal unconfirmed.";
                    Verse.Current.Game.DeinitAndRemoveMap(district, true);
                    if (Find.Maps.Contains(district) || site.HasMap || site.Map != null) return false;
                    site.mapRetired = true;
                }
                if (site.HasMap || site.Map != null) return false;
                foreach (Map map in Find.Maps)
                    if (map != null && (map.Parent == site || map.Tile == site.Tile)) return false;
                result = ja ? "帰還後の訪問終了を確認できません。" : "Party returned. Visit closure unconfirmed.";
                RimWorld17LiveCampaignController live = RimWorld17LiveCampaignController.Current;
                if (!String.IsNullOrEmpty(site.visitId) && (live == null || !live.EndDistrictVisit(site.cityId, site.visitId)))
                    return false;
                result = ja ? "地区サイトの撤去を確認できません。" : "District site removal unconfirmed.";
                if (Find.WorldObjects.Contains(site)) Find.WorldObjects.Remove(site);
                if (Find.WorldObjects.Contains(site)) return false;
                result = ja ? "地区から帰還しました。" : "Departed the district safely.";
                return true;
            }
            catch (Exception ex)
            {
                Log.Warning("[Inheritance-World] District departure stopped: " + ex);
                return false;
            }
        }

        private static bool OnMap(Pawn p, Map map, int id)
        {
            return p != null && id >= 0 && p.thingIDNumber == id && !p.Destroyed && !p.Dead && p.Spawned &&
                // In 1.7.5041 even a spawned colonist can have a holdingOwner.
                // Confirm the live map and its pawn registry. Detached transfers still require no owner.
                p.Map == map && p.MapHeld == map && Find.Maps.Contains(map) &&
                p.Position.IsValid && p.Position.InBounds(map) && map.mapPawns.AllPawnsSpawned.Contains(p);
        }

        private static bool Carrying(Pawn p)
        {
            return p.carryTracker != null && p.carryTracker.CarriedThing != null;
        }

        private static bool NoHiddenPlayers(Map map)
        {
            if (Faction.OfPlayer == null || map.mapPawns == null) return false;
            foreach (Pawn p in map.mapPawns.AllPawnsUnspawned)
                if (p == null || p.Faction == Faction.OfPlayer) return false;
            foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
            {
                if (p == null) return false;
                if (!Carrying(p)) continue;
                Pawn passenger = p.carryTracker.CarriedThing as Pawn;
                Corpse body = p.carryTracker.CarriedThing as Corpse;
                if (p.Faction == Faction.OfPlayer || (passenger != null && passenger.Faction == Faction.OfPlayer) ||
                    (body != null && body.InnerPawn != null && body.InnerPawn.Faction == Faction.OfPlayer)) return false;
            }
            foreach (Thing t in map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse))
            {
                Corpse body = t as Corpse;
                if (body != null && body.InnerPawn != null && body.InnerPawn.Faction == Faction.OfPlayer) return false;
            }
            return true;
        }

        private static bool NoResidents(Map district)
        {
            if (!NoHiddenPlayers(district)) return false;
            foreach (Pawn p in district.mapPawns.AllPawnsSpawned)
                if (p.Faction == Faction.OfPlayer) return false;
            return true;
        }

        private static bool SafeCell(Map map, IntVec3 cell)
        {
            return cell.IsValid && cell.InBounds(map) && cell.Standable(map) && cell.GetFirstPawn(map) == null;
        }

        private static IntVec3 Reserve(Map map, IntVec3 center, HashSet<IntVec3> used)
        {
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(center, 6, true))
                if (SafeCell(map, cell) && used.Add(cell)) return cell;
            return IntVec3.Invalid;
        }

        private sealed class Transfer
        {
            internal readonly Pawn Pawn;
            internal readonly int Id;
            internal readonly Map Source;
            internal readonly IntVec3 Origin, Target;
            internal readonly Rot4 Facing;

            internal Transfer(Pawn pawn, IntVec3 target)
            {
                Pawn = pawn;
                Id = pawn.thingIDNumber;
                Source = pawn.Map;
                Origin = pawn.Position;
                Facing = pawn.Rotation;
                Target = target;
            }

            internal bool Arrived(Map map)
            {
                return OnMap(Pawn, map, Id) && Pawn.Faction == Faction.OfPlayer && Pawn.Position == Target && !Carrying(Pawn);
            }

            internal bool Move(RimWorld17CityDistrictSite site, Map map, Rot4 rotation)
            {
                if (Pawn.Faction != Faction.OfPlayer || Carrying(Pawn) || !Find.Maps.Contains(map) ||
                    !SafeCell(map, Target)) return false;
                if (Source != null)
                {
                    if (!OnMap(Pawn, Source, Id) || Pawn.Position != Origin) return false;
                    Pawn.DeSpawn(DestroyMode.Vanish);
                }
                else if (!site.detached.Remove(Pawn)) return false;
                if (Pawn.Spawned || Pawn.holdingOwner != null || Pawn.Destroyed || Pawn.Dead || Find.WorldPawns.Contains(Pawn) ||
                    !SafeCell(map, Target) || GenSpawn.Spawn(Pawn, Target, map, rotation) != Pawn || !Arrived(map)) return false;
                if (Pawn.jobs != null) Pawn.jobs.StopAll(false, true);
                return Arrived(map);
            }

            internal bool Restore(RimWorld17CityDistrictSite site, Map destination)
            {
                try
                {
                    if (Pawn.Spawned && Pawn.Map == destination) Pawn.DeSpawn(DestroyMode.Vanish);
                    if (Source != null && !Pawn.Spawned && !Pawn.Destroyed && !Pawn.Dead && Pawn.holdingOwner == null &&
                        !Find.WorldPawns.Contains(Pawn) &&
                        Find.Maps.Contains(Source) && SafeCell(Source, Origin))
                        GenSpawn.Spawn(Pawn, Origin, Source, Facing);
                    if (Source != null && OnMap(Pawn, Source, Id) && Pawn.Position == Origin && Pawn.Faction == Faction.OfPlayer)
                    {
                        Pawn.Rotation = Facing;
                        return true;
                    }
                }
                catch (Exception ex) { Log.Error("[Inheritance-World] District rollback: " + ex); }
                // Preserve an unattached original across saves even if both spawns failed.
                if (!Pawn.Spawned && !Pawn.Destroyed && Pawn.holdingOwner == null && !Find.WorldPawns.Contains(Pawn) &&
                    !site.detached.Contains(Pawn)) site.detached.Add(Pawn);
                return Source == null && site.detached.Contains(Pawn);
            }
        }

        private static bool ReturnParty(RimWorld17CityDistrictSite site, Map district)
        {
            if (site.dispatchedPawnThingId < -1 || !NoHiddenPlayers(district)) return false;
            Map home = ResolveReturnHomeMap(site, district);
            HashSet<int> needed = new HashSet<int>(site.returnIds);
            if (needed.Count != site.returnIds.Count || needed.Contains(-1)) return false;
            if (site.dispatchedPawnThingId >= 0) needed.Add(site.dispatchedPawnThingId);
            List<Pawn> party = new List<Pawn>();
            HashSet<int> seen = new HashSet<int>();
            foreach (Pawn p in site.detached)
            {
                if (p == null || p.Dead || p.Destroyed || p.Faction != Faction.OfPlayer || p.holdingOwner != null ||
                    p.Spawned || p.Map != null || Find.WorldPawns.Contains(p) || Carrying(p) ||
                    !needed.Contains(p.thingIDNumber) || !seen.Add(p.thingIDNumber)) return false;
                party.Add(p);
            }
            foreach (Pawn p in district.mapPawns.AllPawnsSpawned)
            {
                if (p.Faction != Faction.OfPlayer) continue;
                if (!OnMap(p, district, p.thingIDNumber) || !seen.Add(p.thingIDNumber) || Carrying(p)) return false;
                party.Add(p);
                needed.Add(p.thingIDNumber);
            }
            if (needed.Count == 0) return site.returnHomeTileId < 0 && !site.returnHomeCell.IsValid && NoResidents(district);
            if (home == null || !home.IsPlayerHome || !Find.Maps.Contains(home)) return false;
            foreach (Pawn p in home.mapPawns.AllPawnsSpawned)
                if (p != null && needed.Contains(p.thingIDNumber) &&
                    (!OnMap(p, home, p.thingIDNumber) || p.Faction != Faction.OfPlayer || !seen.Add(p.thingIDNumber)))
                    return false;
            if (!seen.SetEquals(needed)) return false;

            IntVec3 center = site.returnHomeCell;
            if (!center.IsValid || !center.InBounds(home)) center = DropCellFinder.TradeDropSpot(home);
            if (!center.IsValid || !center.InBounds(home)) center = home.Center;
            List<Transfer> plan = new List<Transfer>();
            HashSet<IntVec3> used = new HashSet<IntVec3>();
            foreach (Pawn p in party)
            {
                IntVec3 target = Reserve(home, center, used);
                if (!target.IsValid) return false;
                plan.Add(new Transfer(p, target));
            }
            site.returnIds = new List<int>(needed);
            int attempted = 0;
            bool complete = false;
            try
            {
                foreach (Transfer move in plan)
                {
                    attempted++;
                    if (!home.IsPlayerHome || !move.Move(site, home, Rot4.South)) return false;
                }
                try { CameraJumper.TryJump(new GlobalTargetInfo(center, home)); } catch { }
                foreach (Transfer move in plan) if (!move.Arrived(home)) return false;
                foreach (Pawn p in home.mapPawns.AllPawnsSpawned)
                    if (p != null && p.Faction == Faction.OfPlayer && OnMap(p, home, p.thingIDNumber)) needed.Remove(p.thingIDNumber);
                if (needed.Count != 0 || !home.IsPlayerHome || !Owns(district, site) || !NoResidents(district)) return false;
                complete = true;
                return true;
            }
            finally
            {
                if (!complete)
                    for (int i = attempted - 1; i >= 0; i--)
                        if (!plan[i].Restore(site, home)) Log.Error("[Inheritance-World] District return incomplete: " + plan[i].Id);
            }
        }

        private void BuildCulturalDistrict(Map map, RimWorld17CityDistrictSite site, string cultureKey, string pascal, int tier, Faction cityFaction)
        {
            IntVec3 center = map.Center;
            TerrainDef plazaTerrain = ResolvePlazaTerrain(cultureKey);

            // 1. Scale paved Market & Civic Plaza radius by city tier: T1=7 (15x15), T2=9 (19x19), T3=11 (23x23), T4=13 (27x27)
            int halfR = 5 + tier * 2;
            for (int dx = -halfR; dx <= halfR; dx++)
            {
                for (int dz = -halfR; dz <= halfR; dz++)
                {
                    IntVec3 cell = new IntVec3(center.x + dx, 0, center.z + dz);
                    if (!cell.InBounds(map)) continue;

                    List<Thing> things = cell.GetThingList(map).ToList();
                    for (int i = 0; i < things.Count; i++)
                    {
                        Thing t = things[i];
                        if (t != null && !t.Destroyed && !(t is Pawn) && t.def != null && t.def.destroyable)
                        {
                            try { t.Destroy(DestroyMode.Vanish); } catch { }
                        }
                    }

                    if (plazaTerrain != null)
                    {
                        try { map.terrainGrid.SetTerrain(cell, plazaTerrain); } catch { }
                    }
                }
            }

            // 2. Place Tier-scaled cultural architecture buildings (T1=4, T2=6, T3=9, T4=12+)
            string[] archDefs;
            if (!CultureArchitectureDefs.TryGetValue(cultureKey, out archDefs))
                archDefs = CultureArchitectureDefs["starmound"];

            var slots = new List<KeyValuePair<IntVec3, int>>();
            // Core Market (West) & Civic (East) — present in all tiers (4 buildings)
            slots.Add(new KeyValuePair<IntVec3, int>(new IntVec3(center.x - 5, 0, center.z + 3), 0));
            slots.Add(new KeyValuePair<IntVec3, int>(new IntVec3(center.x - 5, 0, center.z - 2), 1));
            slots.Add(new KeyValuePair<IntVec3, int>(new IntVec3(center.x + 5, 0, center.z + 3), 0));
            slots.Add(new KeyValuePair<IntVec3, int>(new IntVec3(center.x + 5, 0, center.z - 2), 2));

            // Tier 2+: Southern Gate & Northern Banner Pillars (+2 -> 6 buildings)
            if (tier >= 2)
            {
                slots.Add(new KeyValuePair<IntVec3, int>(new IntVec3(center.x - 7, 0, center.z - 6), 3));
                slots.Add(new KeyValuePair<IntVec3, int>(new IntVec3(center.x + 7, 0, center.z - 6), 3));
            }
            // Tier 3+: Upper Civic Wing & Perimeter Watchtowers (+3 -> 9 buildings)
            if (tier >= 3)
            {
                slots.Add(new KeyValuePair<IntVec3, int>(new IntVec3(center.x - 8, 0, center.z + 8), 3));
                slots.Add(new KeyValuePair<IntVec3, int>(new IntVec3(center.x + 8, 0, center.z + 8), 3));
                slots.Add(new KeyValuePair<IntVec3, int>(new IntVec3(center.x, 0, center.z + 8), 2));
            }
            // Tier 4 Capital: Grand Bazaar Annexes & Outer Bastions (+3 -> 12 cultural buildings)
            if (tier >= 4)
            {
                slots.Add(new KeyValuePair<IntVec3, int>(new IntVec3(center.x - 10, 0, center.z + 1), 1));
                slots.Add(new KeyValuePair<IntVec3, int>(new IntVec3(center.x + 10, 0, center.z + 1), 1));
                slots.Add(new KeyValuePair<IntVec3, int>(new IntVec3(center.x, 0, center.z + 11), 0));
            }

            int built = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                string defName = archDefs[slots[i].Value % archDefs.Length];
                ThingDef bDef = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
                if (bDef == null) continue;
                if (TrySpawnBuilding(map, bDef, slots[i].Key, cityFaction)) built++;
            }

            // Tier 3+ Cities & Capitals also display a Cooperative Exchange Landmark building!
            if (tier >= 3)
            {
                string exchDefName;
                if (CultureExchangeLandmark.TryGetValue(cultureKey, out exchDefName))
                {
                    ThingDef exchDef = DefDatabase<ThingDef>.GetNamedSilentFail(exchDefName);
                    if (exchDef != null && TrySpawnBuilding(map, exchDef, new IntVec3(center.x, 0, center.z + 5), cityFaction))
                        built++;
                }
            }

            // Central gathering tables & plaza torches
            ThingDef tableDef = DefDatabase<ThingDef>.GetNamedSilentFail("Table2x2c");
            if (tableDef != null)
            {
                TrySpawnBuilding(map, tableDef, new IntVec3(center.x, 0, center.z + 1), cityFaction);
                if (tier >= 3) TrySpawnBuilding(map, tableDef, new IntVec3(center.x, 0, center.z - 3), cityFaction);
            }

            ThingDef lampDef = DefDatabase<ThingDef>.GetNamedSilentFail("TorchLamp");
            if (lampDef != null)
            {
                TrySpawnBuilding(map, lampDef, new IntVec3(center.x - 3, 0, center.z + 5), cityFaction);
                TrySpawnBuilding(map, lampDef, new IntVec3(center.x + 3, 0, center.z + 5), cityFaction);
                if (tier >= 2)
                {
                    TrySpawnBuilding(map, lampDef, new IntVec3(center.x - 3, 0, center.z - 5), cityFaction);
                    TrySpawnBuilding(map, lampDef, new IntVec3(center.x + 3, 0, center.z - 5), cityFaction);
                }
                if (tier >= 4)
                {
                    TrySpawnBuilding(map, lampDef, new IntVec3(center.x - 7, 0, center.z), cityFaction);
                    TrySpawnBuilding(map, lampDef, new IntVec3(center.x + 7, 0, center.z), cityFaction);
                }
            }
            LastBuiltBuildingCount = built;

            // 3. Spawn anime-species NPC citizens scaled by city tier (T1=2, T2=4, T3=5, T4=7 with DUAL merchants!)
            List<Pawn> npcs = new List<Pawn>();
            int tradersReady = 0;
            PawnKindDef npcKind = ResolveNpcKind(cityFaction);
            if (npcKind != null && cityFaction != null)
            {
                // Primary Market Merchant (Caravan / Market Goods)
                int primarySilver = tier <= 1 ? 1200 : (tier == 2 ? 1800 : (tier == 3 ? 2600 : 2200));
                int itemVariety = tier <= 1 ? 2 : (tier == 2 ? 3 : (tier == 3 ? 4 : 6));
                Pawn merchant1 = TrySpawnDistrictNpc(map, npcKind, cityFaction, new IntVec3(center.x - 3, 0, center.z + 1));
                if (merchant1 != null)
                {
                    if (ConfigureMerchantTrader(merchant1, site.cityId, cultureKey, pascal, false, primarySilver, itemVariety))
                        tradersReady++;
                    npcs.Add(merchant1);
                }

                // Tier 4 Capital Bonus: Second Grand Capital Merchant (INH_Trader_<Culture>_Base, 4000 silver!)
                if (tier >= 4)
                {
                    Pawn grandMerchant = TrySpawnDistrictNpc(map, npcKind, cityFaction, new IntVec3(center.x - 3, 0, center.z + 4));
                    if (grandMerchant != null)
                    {
                        if (ConfigureMerchantTrader(grandMerchant, site.cityId, cultureKey, pascal, true, 4000, 6))
                            tradersReady++;
                        npcs.Add(grandMerchant);
                    }
                }

                // Tier 2+: Civic Diplomatic Envoy (East quarter)
                if (tier >= 2)
                {
                    Pawn envoyNpc = TrySpawnDistrictNpc(map, npcKind, cityFaction, new IntVec3(center.x + 3, 0, center.z + 1));
                    if (envoyNpc != null)
                    {
                        site.civicEnvoyThingId = envoyNpc.thingIDNumber;
                        npcs.Add(envoyNpc);
                    }
                }

                // City District Guards scaled by tier: T1=1, T2=2, T3=3, T4=4
                IntVec3[] guardPosts = new IntVec3[]
                {
                    new IntVec3(center.x - 3, 0, center.z - 4),
                    new IntVec3(center.x + 3, 0, center.z - 4),
                    new IntVec3(center.x - 6, 0, center.z + 6),
                    new IntVec3(center.x + 6, 0, center.z + 6)
                };
                int guardCount = Math.Max(1, Math.Min(4, tier));
                for (int g = 0; g < guardCount; g++)
                {
                    Pawn guard = TrySpawnDistrictNpc(map, npcKind, cityFaction, guardPosts[g]);
                    if (guard != null) npcs.Add(guard);
                }

                if (npcs.Count > 0)
                {
                    try
                    {
                        LordMaker.MakeNewLord(cityFaction, new LordJob_DefendPoint(center, halfR + 4f, halfR + 10f), map, npcs);
                    }
                    catch (Exception lordEx)
                    {
                        Log.Warning("[Inheritance-World] District NPC patrol lord fallback: " + lordEx.Message);
                    }
                }
            }
            LastSpawnedNpcCount = npcs.Count;
            LastTraderCount = tradersReady;
            LastTraderReady = tradersReady > 0;
        }

        private static bool ConfigureMerchantTrader(Pawn merchant, string cityId, string cultureKey, string pascal, bool preferCapitalBase, int silverAmount, int itemVariety)
        {
            try
            {
                string firstKey = preferCapitalBase ? ("INH_Trader_" + pascal + "_Base") : ("INH_Trader_" + pascal + "_Caravan");
                string secondKey = preferCapitalBase ? ("INH_Trader_" + pascal + "_Caravan") : ("INH_Trader_" + pascal + "_Base");
                TraderKindDef tk = DefDatabase<TraderKindDef>.GetNamedSilentFail(firstKey);
                if (tk == null) tk = DefDatabase<TraderKindDef>.GetNamedSilentFail(secondKey);
                if (tk == null || tk.orbital) return false;

                if (merchant.trader == null) merchant.trader = new Pawn_TraderTracker(merchant);
                merchant.trader.traderKind = tk;
                if (merchant.mindState != null) merchant.mindState.wantsToTradeWithColony = true;

                if (merchant.inventory != null && merchant.inventory.innerContainer != null)
                {
                    Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
                    silver.stackCount = silverAmount;
                    merchant.inventory.innerContainer.TryAdd(silver, true);

                    // Add city-specific signature specialty good from the 24-city lore table!
                    RimWorld17CityDistrictLoreTable.CityDistrictProfile prof = RimWorld17CityDistrictLoreTable.Get(cityId);
                    if (prof != null && !String.IsNullOrEmpty(prof.SpecialtyDefName) && prof.SpecialtyCount > 0)
                    {
                        ThingDef specDef = DefDatabase<ThingDef>.GetNamedSilentFail(prof.SpecialtyDefName);
                        if (specDef != null)
                        {
                            try
                            {
                                ThingDef stuff = specDef.MadeFromStuff ? GenStuff.DefaultStuffFor(specDef) : null;
                                Thing specItem = ThingMaker.MakeThing(specDef, stuff);
                                if (specItem != null)
                                {
                                    if (specDef.stackLimit > 1) specItem.stackCount = Math.Min(specDef.stackLimit, prof.SpecialtyCount);
                                    merchant.inventory.innerContainer.TryAdd(specItem, true);
                                }
                            }
                            catch { }
                        }
                    }

                    string[] goods;
                    if (CultureTradeSpecialtyDefs.TryGetValue(cultureKey, out goods))
                    {
                        int count = Math.Min(goods.Length, Math.Max(1, itemVariety));
                        for (int i = 0; i < count; i++)
                        {
                            ThingDef itemDef = DefDatabase<ThingDef>.GetNamedSilentFail(goods[i]);
                            if (itemDef == null) continue;
                            try
                            {
                                ThingDef stuff = itemDef.MadeFromStuff ? GenStuff.DefaultStuffFor(itemDef) : null;
                                Thing item = ThingMaker.MakeThing(itemDef, stuff);
                                if (item == null) continue;
                                if (itemDef.stackLimit > 1)
                                    item.stackCount = Math.Min(itemDef.stackLimit, Math.Max(5, itemDef.stackLimit / 3));
                                merchant.inventory.innerContainer.TryAdd(item, true);
                            }
                            catch { }
                        }
                    }
                }
                return merchant.CanTradeNow;
            }
            catch (Exception ex)
            {
                Log.Warning("[Inheritance-World] Merchant trader setup warning: " + ex.Message);
                return false;
            }
        }

        private static bool TrySpawnBuilding(Map map, ThingDef def, IntVec3 pos, Faction faction)
        {
            try
            {
                if (def == null || !pos.InBounds(map)) return false;
                ThingDef stuff = def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null;
                Thing building = ThingMaker.MakeThing(def, stuff);
                if (building == null) return false;
                if (faction != null && def.CanHaveFaction) building.SetFaction(faction);

                // Avoid non-destroyable map features (e.g. SteamGeyser); shift slightly if blocked.
                IntVec3 placePos = pos;
                if (!CanClearFootprint(map, placePos, def.size))
                {
                    bool foundAlt = false;
                    for (int radius = 1; radius <= 3 && !foundAlt; radius++)
                    {
                        foreach (IntVec3 adj in GenRadial.RadialCellsAround(pos, radius, false))
                        {
                            if (CanClearFootprint(map, adj, def.size))
                            {
                                placePos = adj;
                                foundAlt = true;
                                break;
                            }
                        }
                    }
                    if (!foundAlt) return false;
                }

                CellRect rect = GenAdj.OccupiedRect(placePos, Rot4.South, def.size);
                foreach (IntVec3 c in rect)
                {
                    if (!c.InBounds(map)) return false;
                    foreach (Thing existing in c.GetThingList(map).ToList())
                    {
                        if (existing != null && !existing.Destroyed && !(existing is Pawn) && existing.def != null && existing.def.destroyable)
                        {
                            try { existing.Destroy(DestroyMode.Vanish); } catch { }
                        }
                    }
                }

                GenSpawn.Spawn(building, placePos, map, Rot4.South);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool CanClearFootprint(Map map, IntVec3 pos, IntVec2 size)
        {
            CellRect rect = GenAdj.OccupiedRect(pos, Rot4.South, size);
            foreach (IntVec3 c in rect)
            {
                if (!c.InBounds(map)) return false;
                List<Thing> list = c.GetThingList(map);
                for (int i = 0; i < list.Count; i++)
                {
                    Thing t = list[i];
                    if (t != null && !t.Destroyed && t.def != null && !t.def.destroyable)
                        return false;
                }
            }
            return true;
        }

        private static Pawn TrySpawnDistrictNpc(Map map, PawnKindDef kind, Faction faction, IntVec3 targetCell)
        {
            try
            {
                PawnGenerationRequest req = new PawnGenerationRequest(
                    kind,
                    faction,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    false, false, false, true, false, 1f, false, true, false, true, true, false, false, false, false, 0f, 0f, null, 1f, null, null, null, null, null, null, null, null, null, null, null, null, false, false, false, false, null, null, null, null, null, 0f, DevelopmentalStage.Adult);
                Pawn pawn = PawnGenerator.GeneratePawn(req);
                if (pawn == null) return null;
                IntVec3 spawnPos = CellFinder.RandomClosewalkCellNear(targetCell, map, 3);
                if (!spawnPos.IsValid || !spawnPos.InBounds(map)) spawnPos = map.Center;
                GenSpawn.Spawn(pawn, spawnPos, map, Rot4.South);
                return pawn;
            }
            catch (Exception ex)
            {
                Log.Warning("[Inheritance-World] District NPC spawn fallback: " + ex.Message);
                return null;
            }
        }

        private Pawn TryDispatchPlayerEnvoy(Map districtMap, RimWorld17CityDistrictSite site, int tier)
        {
            Map home = Find.AnyPlayerHomeMap;
            if (home == null || !home.IsPlayerHome || home == districtMap || !Find.Maps.Contains(home)) return null;
            Pawn candidate = null;
            foreach (Pawn p in home.mapPawns.FreeColonistsSpawned)
            {
                if (p != null && p.Faction == Faction.OfPlayer && OnMap(p, home, p.thingIDNumber) &&
                    !p.Downed && !p.InMentalState && !Carrying(p))
                {
                    candidate = p;
                    break;
                }
            }
            if (candidate == null) return null;
            IntVec3 center = new IntVec3(districtMap.Center.x, 0, districtMap.Center.z - 5 - tier);
            IntVec3 arrival = Reserve(districtMap, center, new HashSet<IntVec3>());
            if (!arrival.IsValid) throw new InvalidOperationException("No safe envoy arrival cell.");
            Transfer move = new Transfer(candidate, arrival);
            site.dispatchedPawnThingId = move.Id;
            site.returnHomeTileId = home.Tile.tileId;
            site.returnHomeCell = move.Origin;
            try
            {
                if (!Owns(districtMap, site) || !move.Move(site, districtMap, Rot4.North))
                    throw new InvalidOperationException("Envoy transfer unconfirmed.");
                return candidate;
            }
            catch
            {
                if (!move.Restore(site, districtMap)) Log.Error("[Inheritance-World] Envoy recovery pending: " + move.Id);
                throw;
            }
        }

        private static Map ResolveReturnHomeMap(RimWorld17CityDistrictSite site, Map districtMap)
        {
            if (Find.Maps != null && site != null && site.returnHomeTileId >= 0)
            {
                foreach (Map m in Find.Maps)
                {
                    if (m != null && m != districtMap && m.IsPlayerHome && m.Tile.tileId == site.returnHomeTileId)
                        return m;
                }
            }
            if (Find.Maps != null)
            {
                foreach (Map m in Find.Maps)
                {
                    if (m != null && m != districtMap && m.IsPlayerHome) return m;
                }
            }
            return null;
        }

        private static TerrainDef ResolvePlazaTerrain(string cultureKey)
        {
            string[] candidates;
            if (CulturePlazaTerrains.TryGetValue(cultureKey, out candidates))
            {
                for (int i = 0; i < candidates.Length; i++)
                {
                    TerrainDef td = DefDatabase<TerrainDef>.GetNamedSilentFail(candidates[i]);
                    if (td != null) return td;
                }
            }
            return TerrainDefOf.Concrete;
        }

        private static PawnKindDef ResolveNpcKind(Faction faction)
        {
            if (faction != null)
            {
                try
                {
                    PawnKindDef pk = faction.RandomPawnKind();
                    if (pk != null) return pk;
                }
                catch { }
            }
            PawnKindDef villager = DefDatabase<PawnKindDef>.GetNamedSilentFail("Villager");
            if (villager != null) return villager;
            return PawnKindDefOf.Colonist;
        }

        private static Settlement FindCitySettlement(int tileId, string pascal)
        {
            if (Find.WorldObjects == null) return null;
            PlanetTile pt = new PlanetTile(tileId, 0);
            foreach (WorldObject wo in Find.WorldObjects.AllWorldObjects)
            {
                Settlement s = wo as Settlement;
                if (s != null && s.Tile == pt) return s;
            }
            string prefix = "INH_City_" + pascal + "_";
            foreach (WorldObject wo in Find.WorldObjects.AllWorldObjects)
            {
                Settlement s = wo as Settlement;
                if (s != null && s.def != null && s.def.defName != null && s.def.defName.StartsWith(prefix, StringComparison.Ordinal))
                    return s;
            }
            return null;
        }

        private static Faction ResolveCityFaction(Settlement citySettlement, string pascal)
        {
            if (citySettlement != null && citySettlement.Faction != null && citySettlement.Faction.def != null) return citySettlement.Faction;
            FactionDef fDef = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_" + pascal);
            if (fDef != null && Find.FactionManager != null)
            {
                Faction f = Find.FactionManager.FirstFactionOfDef(fDef);
                if (f != null) return f;
            }
            return null;
        }

        private bool FreeTile(PlanetTile tile, RimWorld17CityDistrictSite allowed)
        {
            if (world == null || world.grid == null || world.grid.Surface == null || Find.Maps == null ||
                Find.WorldObjects == null || tile.tileId < 0 || tile.tileId >= world.grid.Surface.TilesCount ||
                tile != new PlanetTile(tile.tileId, 0)) return false;
            Tile t = world.grid.Surface[tile.tileId];
            if (t == null || t.WaterCovered || t.PrimaryBiome == null || t.PrimaryBiome.impassable ||
                !t.PrimaryBiome.canBuildBase || t.hilliness == Hilliness.Impassable) return false;
            if (allowed == null && Find.WorldObjects.AnyWorldObjectAt(tile)) return false;
            if (allowed != null && (!Find.WorldObjects.Contains(allowed) || allowed.Tile != tile || allowed.HasMap)) return false;
            foreach (WorldObject other in Find.WorldObjects.AllWorldObjects)
                if (other != null && other != allowed && other.Tile == tile) return false;
            foreach (Map map in Find.Maps)
                if (map != null && (map.Tile == tile || (allowed != null && map.Parent == allowed))) return false;
            return true;
        }

        private int PickDistrictSiteTile(int cityTileId)
        {
            if (world == null || world.grid == null || world.grid.Surface == null ||
                cityTileId < 0 || cityTileId >= world.grid.Surface.TilesCount) return -1;
            try
            {
                List<PlanetTile> neighbors = new List<PlanetTile>();
                world.grid.Surface.GetTileNeighbors(new PlanetTile(cityTileId, 0), neighbors);
                foreach (PlanetTile tile in neighbors)
                    if (tile.tileId != cityTileId && FreeTile(tile, null)) return tile.tileId;
            }
            catch (Exception ex) { Log.Warning("[Inheritance-World] District tile: " + ex.Message); }
            return -1;
        }

        private static string ParseCultureKey(string cityId)
        {
            if (!String.IsNullOrEmpty(cityId))
            {
                int dash = cityId.IndexOf('-');
                string key = (dash > 0 ? cityId.Substring(0, dash) : cityId).Trim().ToLowerInvariant();
                if (Array.IndexOf(CultureKeys, key) >= 0) return key;
            }
            return "starmound";
        }

        private static int ParseCityTier(string cityId)
        {
            if (!String.IsNullOrEmpty(cityId))
            {
                int dash = cityId.LastIndexOf('-');
                if (dash >= 0 && dash + 1 < cityId.Length)
                {
                    int parsed;
                    if (Int32.TryParse(cityId.Substring(dash + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
                        return Math.Max(1, Math.Min(4, parsed));
                }
            }
            return 2;
        }

        private static string ToPascalCulture(string cultureKey)
        {
            int idx = Array.IndexOf(CultureKeys, cultureKey);
            return idx >= 0 ? PascalNames[idx] : "Starmound";
        }
    }
}
