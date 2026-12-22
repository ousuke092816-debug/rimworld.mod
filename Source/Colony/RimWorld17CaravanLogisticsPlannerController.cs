using Inheritance.Core;
using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.Colony
{
    public sealed class PlannedSupplyRouteRecord : IExposable
    {
        public string RouteId;
        public string OriginLabel;
        public string DestinationCode;
        public string CargoKind;
        public int Quantity;
        public int IntervalDays;
        public bool Enabled;
        public int TotalDispatches;
        public int LastDispatchedTick;
        public int LastDispatchedDay;

        public PlannedSupplyRouteRecord()
        {
            RouteId = "";
            OriginLabel = "";
            DestinationCode = RimWorld17CaravanLogisticsPlannerController.DestGranary;
            CargoKind = RimWorld17CaravanLogisticsPlannerController.CargoFood;
            Quantity = 40;
            IntervalDays = 5;
            Enabled = true;
            TotalDispatches = 0;
            LastDispatchedTick = -999999;
            LastDispatchedDay = -1;
        }

        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref RouteId, "INH_CaravanPlan_RouteId", "");
            Scribe_Values.Look<string>(ref OriginLabel, "INH_CaravanPlan_OriginLabel", "");
            Scribe_Values.Look<string>(ref DestinationCode, "INH_CaravanPlan_DestinationCode", RimWorld17CaravanLogisticsPlannerController.DestGranary);
            Scribe_Values.Look<string>(ref CargoKind, "INH_CaravanPlan_CargoKind", RimWorld17CaravanLogisticsPlannerController.CargoFood);
            Scribe_Values.Look<int>(ref Quantity, "INH_CaravanPlan_Quantity", 40);
            Scribe_Values.Look<int>(ref IntervalDays, "INH_CaravanPlan_IntervalDays", 5);
            Scribe_Values.Look<bool>(ref Enabled, "INH_CaravanPlan_Enabled", true);
            Scribe_Values.Look<int>(ref TotalDispatches, "INH_CaravanPlan_TotalDispatches", 0);
            Scribe_Values.Look<int>(ref LastDispatchedTick, "INH_CaravanPlan_LastDispatchedTick", -999999);
            Scribe_Values.Look<int>(ref LastDispatchedDay, "INH_CaravanPlan_LastDispatchedDay", -1);
        }
    }

    public sealed class HomeCaravanCapacitySnapshot
    {
        public bool HasHomeMap;
        public string HomeMapName;
        public int ActiveColonistCount;
        public int CombatCapableColonistCount;
        public int PackAnimalCount;
        public float ColonistCarryCapacityKg;
        public float PackAnimalCarryCapacityKg;
        public float TotalCarryCapacityKg;
        public int FoodStockCount;
        public int SteelStockCount;
        public int MedicineStockCount;
        public int PreservedStockCount;
        public int SilverStockCount;
        public float ActiveRoutesTotalMassKg;
        public int EnabledRouteCount;
        public int RecommendedEscortCount;
        public float SafetyRatio;
    }

    public sealed class RimWorld17CaravanLogisticsPlannerController : WorldComponent
    {
        public const int MaxRoutes = 8;
        public const int MaxLogEntries = 30;
        public const int DispatchCooldownTicks = 2500;

        public const string DestGranary = "granary_outpost";
        public const string DestMining = "mining_outpost";
        public const string DestFoundry = "foundry_outpost";
        public const string DestClinic = "clinic_outpost";
        public const string DestWatch = "watch_outpost";

        public const string CargoFood = "food";
        public const string CargoSteel = "steel";
        public const string CargoMedicine = "medicine";
        public const string CargoPreserved = "preserved";

        public static readonly string[] AllDestinationCodes = new string[]
        {
            DestGranary,
            DestMining,
            DestFoundry,
            DestClinic,
            DestWatch
        };

        public static readonly string[] AllCargoKinds = new string[]
        {
            CargoFood,
            CargoSteel,
            CargoMedicine,
            CargoPreserved
        };

        private List<PlannedSupplyRouteRecord> routes;
        private List<string> dispatchLogs;
        private int nextRouteNumber;
        private int totalDispatchesAllTime;
        private int totalUnitsDispatchedAllTime;
        private bool dispatchInProgress;

        public RimWorld17CaravanLogisticsPlannerController(RimWorld.Planet.World world)
            : base(world)
        {
            routes = new List<PlannedSupplyRouteRecord>();
            dispatchLogs = new List<string>();
            nextRouteNumber = 1;
            totalDispatchesAllTime = 0;
            totalUnitsDispatchedAllTime = 0;
            dispatchInProgress = false;
        }

        public static RimWorld17CaravanLogisticsPlannerController Current
        {
            get
            {
                if (Find.World == null)
                {
                    return null;
                }
                return Find.World.GetComponent<RimWorld17CaravanLogisticsPlannerController>();
            }
        }

        public int RouteCount
        {
            get
            {
                EnsureCollections();
                return routes.Count;
            }
        }

        public int TotalDispatchesAllTime
        {
            get
            {
                return totalDispatchesAllTime;
            }
        }

        public int TotalUnitsDispatchedAllTime
        {
            get
            {
                return totalUnitsDispatchedAllTime;
            }
        }

        public override void FinalizeInit(bool fromLoad)
        {
            base.FinalizeInit(fromLoad);
            EnsureCollections();
            SanitizeLoadedRoutes();
            dispatchInProgress = false;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            EnsureCollections();
            Scribe_Collections.Look<PlannedSupplyRouteRecord>(ref routes, "INH_CaravanPlan_Routes", LookMode.Deep);
            Scribe_Collections.Look<string>(ref dispatchLogs, "INH_CaravanPlan_Logs", LookMode.Value);
            Scribe_Values.Look<int>(ref nextRouteNumber, "INH_CaravanPlan_NextRouteNumber", 1);
            Scribe_Values.Look<int>(ref totalDispatchesAllTime, "INH_CaravanPlan_TotalDispatchesAllTime", 0);
            Scribe_Values.Look<int>(ref totalUnitsDispatchedAllTime, "INH_CaravanPlan_TotalUnitsDispatchedAllTime", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                EnsureCollections();
                SanitizeLoadedRoutes();
                dispatchInProgress = false;
            }
        }

        public static bool IsJapaneseLanguage()
        {
            return LanguageDatabase.activeLanguage != null
                && LanguageDatabase.activeLanguage.folderName != null
                && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase);
        }

        public List<PlannedSupplyRouteRecord> GetRoutesSnapshot()
        {
            EnsureCollections();
            List<PlannedSupplyRouteRecord> copy = new List<PlannedSupplyRouteRecord>();
            for (int i = 0; i < routes.Count; i++)
            {
                if (routes[i] != null)
                {
                    copy.Add(routes[i]);
                }
            }
            return copy;
        }

        public List<string> GetDispatchLogsSnapshot()
        {
            EnsureCollections();
            List<string> copy = new List<string>();
            for (int i = 0; i < dispatchLogs.Count; i++)
            {
                if (dispatchLogs[i] != null)
                {
                    copy.Add(dispatchLogs[i]);
                }
            }
            return copy;
        }

        public static Map ResolveHomeMap()
        {
            return HomePayment.Current.Home;
        }

        public static string GetHomeMapLabel(Map map, bool ja)
        {
            if (map == null)
            {
                return ja ? "本拠地なし" : "No Home Map";
            }
            if (map.Parent != null && !string.IsNullOrEmpty(map.Parent.LabelCap))
            {
                return map.Parent.LabelCap;
            }
            return ja ? "本拠地コロニー" : "Home Colony";
        }

        public static string GetDestinationLabel(string destinationCode, bool ja)
        {
            if (destinationCode == DestGranary)
            {
                return ja ? "穀倉委任拠点" : "Granary Outpost";
            }
            if (destinationCode == DestMining)
            {
                return ja ? "採掘委任拠点" : "Mining Outpost";
            }
            if (destinationCode == DestFoundry)
            {
                return ja ? "鍛造委任拠点" : "Foundry Outpost";
            }
            if (destinationCode == DestClinic)
            {
                return ja ? "療養委任拠点" : "Clinic Outpost";
            }
            if (destinationCode == DestWatch)
            {
                return ja ? "哨戒委任拠点" : "Watch Outpost";
            }
            return ja ? "穀倉委任拠点" : "Granary Outpost";
        }

        public static string GetCargoLabel(string cargoKind, bool ja)
        {
            if (cargoKind == CargoFood)
            {
                return ja ? "食料" : "Food";
            }
            if (cargoKind == CargoSteel)
            {
                return ja ? "スチール" : "Steel";
            }
            if (cargoKind == CargoMedicine)
            {
                return ja ? "医薬品" : "Medicine";
            }
            if (cargoKind == CargoPreserved)
            {
                return ja ? "保存食" : "Preserved Rations";
            }
            return ja ? "食料" : "Food";
        }

        public static float GetUnitMassKg(string cargoKind)
        {
            if (cargoKind == CargoSteel)
            {
                if (ThingDefOf.Steel != null && ThingDefOf.Steel.BaseMass > 0f)
                {
                    return ThingDefOf.Steel.BaseMass;
                }
                return 0.5f;
            }
            if (cargoKind == CargoMedicine)
            {
                if (ThingDefOf.MedicineIndustrial != null && ThingDefOf.MedicineIndustrial.BaseMass > 0f)
                {
                    return ThingDefOf.MedicineIndustrial.BaseMass;
                }
                return 0.5f;
            }
            if (cargoKind == CargoPreserved)
            {
                ThingDef pemmicanDef = DefDatabase<ThingDef>.GetNamedSilentFail("Pemmican");
                if (pemmicanDef != null && pemmicanDef.BaseMass > 0f)
                {
                    return pemmicanDef.BaseMass;
                }
                return 0.05f;
            }
            return 0.35f;
        }

        public static float EstimateCargoMassKg(string cargoKind, int quantity)
        {
            if (quantity <= 0)
            {
                return 0f;
            }
            return GetUnitMassKg(cargoKind) * (float)quantity;
        }

        public static int CalculateRecommendedEscorts(float cargoMassKg, int silverIncluded)
        {
            int byMass = 1 + Mathf.FloorToInt(Mathf.Max(0f, cargoMassKg) / 120f);
            int bySilver = Mathf.FloorToInt(Mathf.Max(0, silverIncluded) / 1200f);
            int total = byMass + bySilver;
            if (total < 1)
            {
                total = 1;
            }
            if (total > 8)
            {
                total = 8;
            }
            return total;
        }

        public HomeCaravanCapacitySnapshot BuildHomeSnapshot(bool ja)
        {
            EnsureCollections();
            HomeCaravanCapacitySnapshot snap = new HomeCaravanCapacitySnapshot();
            Map homeMap = ResolveHomeMap();
            snap.HasHomeMap = homeMap != null;
            snap.HomeMapName = DispatchSource(homeMap, ja);

            if (homeMap != null && homeMap.mapPawns != null)
            {
                List<Pawn> colonists = homeMap.mapPawns.FreeColonistsSpawned;
                if (colonists != null)
                {
                    for (int i = 0; i < colonists.Count; i++)
                    {
                        Pawn p = colonists[i];
                        if (p == null || p.Dead || p.Downed)
                        {
                            continue;
                        }
                        snap.ActiveColonistCount++;
                        if (!p.WorkTagIsDisabled(WorkTags.Violent))
                        {
                            snap.CombatCapableColonistCount++;
                        }
                        float cap = MassUtility.Capacity(p);
                        if (cap > 0f)
                        {
                            snap.ColonistCarryCapacityKg += cap;
                        }
                    }
                }

                List<Pawn> animals = homeMap.mapPawns.SpawnedColonyAnimals;
                if (animals != null)
                {
                    for (int i = 0; i < animals.Count; i++)
                    {
                        Pawn a = animals[i];
                        if (a == null || a.Dead || a.Downed || a.RaceProps == null || !a.RaceProps.packAnimal)
                        {
                            continue;
                        }
                        snap.PackAnimalCount++;
                        float cap = MassUtility.Capacity(a);
                        if (cap > 0f)
                        {
                            snap.PackAnimalCarryCapacityKg += cap;
                        }
                    }
                }

                snap.TotalCarryCapacityKg = snap.ColonistCarryCapacityKg + snap.PackAnimalCarryCapacityKg;
                // Preserved meals can also count as food. Keep the four totals independent.
                var things = homeMap.listerThings == null ? null : homeMap.listerThings.AllThings;
                if (things != null)
                {
                    for (int i = 0; i < things.Count; i++)
                    {
                        Thing thing = things[i];
                        if (thing == null || thing.def == null) continue;
                        ThingDef def = thing.def;
                        bool steel = def == ThingDefOf.Steel;
                        bool preserved = def.defName == "Pemmican" || def.defName == "MealSurvivalPack";
                        bool food = IsCargoFood(def);
                        if (!steel && !preserved && !food && !def.IsMedicine) continue;
                        if (!thing.Spawned || thing.Destroyed || thing.IsForbidden(Faction.OfPlayer)) continue;
                        if (food) snap.FoodStockCount += thing.stackCount;
                        if (steel) snap.SteelStockCount += thing.stackCount;
                        if (def.IsMedicine) snap.MedicineStockCount += thing.stackCount;
                        if (preserved) snap.PreservedStockCount += thing.stackCount;
                    }
                }
                snap.SilverStockCount = CountSilverStockOnMap(homeMap);
            }

            float activeMass = 0f;
            int enabledCount = 0;
            for (int i = 0; i < routes.Count; i++)
            {
                PlannedSupplyRouteRecord r = routes[i];
                if (r != null && r.Enabled)
                {
                    enabledCount++;
                    activeMass += EstimateCargoMassKg(r.CargoKind, r.Quantity);
                }
            }
            snap.EnabledRouteCount = enabledCount;
            snap.ActiveRoutesTotalMassKg = activeMass;
            snap.RecommendedEscortCount = CalculateRecommendedEscorts(activeMass, 0);

            if (snap.RecommendedEscortCount <= 0)
            {
                snap.SafetyRatio = 1f;
            }
            else
            {
                float ratio = (float)snap.CombatCapableColonistCount / (float)snap.RecommendedEscortCount;
                snap.SafetyRatio = Mathf.Clamp01(ratio);
            }
            return snap;
        }

        public static bool MatchesCargoThing(Thing thing, string cargoKind)
        {
            if (thing == null || thing.def == null || !thing.Spawned || thing.Destroyed)
            {
                return false;
            }
            if (thing.IsForbidden(Faction.OfPlayer))
            {
                return false;
            }
            if (cargoKind == CargoSteel)
            {
                return ThingDefOf.Steel != null && thing.def == ThingDefOf.Steel;
            }
            if (cargoKind == CargoMedicine)
            {
                return thing.def.IsMedicine;
            }
            if (cargoKind == CargoPreserved)
            {
                string defName = thing.def.defName != null ? thing.def.defName : "";
                return defName == "Pemmican" || defName == "MealSurvivalPack";
            }
            return cargoKind == CargoFood && IsCargoFood(thing.def);
        }

        private static bool IsCargoFood(ThingDef def)
        {
            return def.category == ThingCategory.Item && def.IsNutritionGivingIngestible &&
                !def.IsCorpse && !def.IsDrug && (def.ingestible == null ||
                def.ingestible.preferability != FoodPreferability.DesperateOnlyForHumanlikes);
        }

        public static int CountCargoStockOnMap(Map map, string cargoKind)
        {
            return HomePayment.On(map).CountMatching(delegate(Thing t) { return MatchesCargoThing(t, cargoKind); });
        }

        public static int CountSilverStockOnMap(Map map)
        {
            return HomePayment.On(map).Count(ThingDefOf.Silver);
        }

        public bool TryCreateRoute(string destinationCode, string cargoKind, int quantity, int intervalDays, bool ja, out string feedbackMessage)
        {
            EnsureCollections();
            if (routes.Count >= MaxRoutes)
            {
                feedbackMessage = ja
                    ? string.Format("定期補給ルートは最大 {0} 件まで登録できます。", MaxRoutes)
                    : string.Format("Up to {0} scheduled supply routes can be registered.", MaxRoutes);
                return false;
            }

            string normalizedDest = NormalizeDestinationCode(destinationCode);
            string normalizedCargo = NormalizeCargoKind(cargoKind);
            int clampedQty = Mathf.Clamp(quantity, 5, 1000);
            int clampedDays = Mathf.Clamp(intervalDays, 1, 60);

            Map homeMap = ResolveHomeMap();
            PlannedSupplyRouteRecord record = new PlannedSupplyRouteRecord();
            record.RouteId = AllocateRouteId();
            record.OriginLabel = GetHomeMapLabel(homeMap, ja);
            record.DestinationCode = normalizedDest;
            record.CargoKind = normalizedCargo;
            record.Quantity = clampedQty;
            record.IntervalDays = clampedDays;
            record.Enabled = true;
            record.TotalDispatches = 0;
            record.LastDispatchedTick = -999999;
            record.LastDispatchedDay = -1;

            routes.Add(record);
            feedbackMessage = ja
                ? string.Format("ルート {0}（{1} 向け／{2} ×{3}／{4}日周期）を登録しました。", record.RouteId, GetDestinationLabel(normalizedDest, true), GetCargoLabel(normalizedCargo, true), clampedQty, clampedDays)
                : string.Format("Registered route {0} ({1} / {2} x{3} / every {4}d).", record.RouteId, GetDestinationLabel(normalizedDest, false), GetCargoLabel(normalizedCargo, false), clampedQty, clampedDays);
            AppendLog(feedbackMessage);
            return true;
        }

        public bool ToggleRouteEnabled(string routeId, bool ja, out string feedbackMessage)
        {
            EnsureCollections();
            PlannedSupplyRouteRecord route = FindRouteById(routeId);
            if (route == null)
            {
                feedbackMessage = ja ? "対象ルートが見つかりません。" : "Target route was not found.";
                return false;
            }
            route.Enabled = !route.Enabled;
            feedbackMessage = ja
                ? string.Format("ルート {0} を {1} に切り替えました。", route.RouteId, route.Enabled ? "有効" : "一時停止")
                : string.Format("Route {0} switched to {1}.", route.RouteId, route.Enabled ? "Enabled" : "Paused");
            return true;
        }

        public bool DeleteRoute(string routeId, bool ja, out string feedbackMessage)
        {
            EnsureCollections();
            for (int i = 0; i < routes.Count; i++)
            {
                if (routes[i] != null && routes[i].RouteId == routeId)
                {
                    routes.RemoveAt(i);
                    feedbackMessage = ja
                        ? string.Format("ルート {0} を削除しました。", routeId)
                        : string.Format("Deleted route {0}.", routeId);
                    AppendLog(feedbackMessage);
                    return true;
                }
            }
            feedbackMessage = ja ? "削除対象のルートが見つかりません。" : "Route to delete was not found.";
            return false;
        }

        public int GetRemainingCooldownTicks(PlannedSupplyRouteRecord route)
        {
            if (route == null)
            {
                return 0;
            }
            int nowTick = GenTicks.TicksGame;
            int elapsed = nowTick - route.LastDispatchedTick;
            if (elapsed < 0)
            {
                return 0;
            }
            int remaining = DispatchCooldownTicks - elapsed;
            return remaining > 0 ? remaining : 0;
        }

        public bool TryExecuteTestDispatch(string routeId, bool ja, out string feedbackMessage)
        {
            // Legacy callers have no proof of consent.
            feedbackMessage = ja ? "発送元と消費量を確認してください。" : "Confirm the source and cost first.";
            return false;
        }

        private static string DispatchSource(Map map, bool ja)
        {
            return map == null ? GetHomeMapLabel(null, ja) : "#" + map.uniqueID + " " + GetHomeMapLabel(map, ja);
        }

        private sealed class DispatchConsent
        {
            internal readonly Map Home, ViewedMap;
            internal readonly int MapId, Quantity, Dispatches;
            internal readonly string Source, RouteId, Cargo, Destination;
            internal readonly PlannedSupplyRouteRecord Route;

            internal DispatchConsent(Map home, PlannedSupplyRouteRecord route, bool ja)
            {
                Home = home;
                ViewedMap = Find.CurrentMap;
                MapId = home.uniqueID;
                Source = DispatchSource(home, ja);
                Route = route;
                RouteId = route.RouteId;
                Cargo = route.CargoKind;
                Quantity = route.Quantity;
                Destination = route.DestinationCode;
                Dispatches = route.TotalDispatches;
            }
        }

        private object latestRequest;

        private bool StillMatches(DispatchConsent choice, bool ja)
        {
            if (this != Current || choice == null || choice.ViewedMap != Find.CurrentMap || choice.MapId < 0) return false;
            Map map = ResolveHomeMap();
            if (Find.Maps == null || map == null || !Find.Maps.Contains(map)) return false;
            foreach (Map other in Find.Maps)
                if (other != null && other != map && other.uniqueID == choice.MapId) return false;
            PlannedSupplyRouteRecord route = FindRouteById(choice.RouteId);
            return map == choice.Home && map.uniqueID == choice.MapId && map.IsPlayerHome
                && map.listerThings != null && DispatchSource(map, ja) == choice.Source
                && route != null && route == choice.Route && route.Enabled
                && route.TotalDispatches == choice.Dispatches && route.CargoKind == choice.Cargo
                && route.Quantity == choice.Quantity && route.DestinationCode == choice.Destination;
        }

        public void RequestTestDispatch(PlannedSupplyRouteRecord route, bool ja, Action<bool, string> finished)
        {
            if (finished == null || dispatchInProgress) return;
            latestRequest = null;
            EnsureCollections();
            Map home = ResolveHomeMap();
            if (home == null || route == null || Find.WindowStack == null
                || route.Quantity < 5 || route.Quantity > 1000 || Array.IndexOf(AllCargoKinds, route.CargoKind) < 0
                || Array.IndexOf(AllDestinationCodes, route.DestinationCode) < 0)
            {
                finished(false, ja ? "本拠地と経路を確認してください。" : "Check the home map and route.");
                return;
            }
            DispatchConsent choice = new DispatchConsent(home, route, ja);
            if (!StillMatches(choice, ja) || GetRemainingCooldownTicks(route) > 0)
            {
                finished(false, ja ? "発送元、経路の有効状態、待機時間を確認してください。" : "Check source, route availability and cooldown.");
                return;
            }
            string prompt = string.Format(ja
                ? "物資の発送 {0}（{1} 行き）\n発送元 {2}\nこの本拠地の在庫から {3} ×{4} を消費します。続けますか？"
                : "Test dispatch {0} to {1}\nSource {2}\nConsume {3} x{4} from this home map?",
                choice.RouteId, GetDestinationLabel(choice.Destination, ja), choice.Source, GetCargoLabel(choice.Cargo, ja), choice.Quantity);
            object request = new object();
            latestRequest = request;
            Find.WindowStack.Add(new Dialog_MessageBox(prompt, ja ? "消費して発送" : "Consume and dispatch", delegate
            {
                if (request != latestRequest) return;
                latestRequest = null;
                string feedback;
                bool ok = TryDispatchConfirmed(choice, ja, out feedback);
                finished(ok, feedback);
            }, ja ? "取消" : "Cancel", delegate
            {
                if (request == latestRequest) latestRequest = null;
            }, null, true));
        }

        private bool TryDispatchConfirmed(DispatchConsent choice, bool ja, out string feedbackMessage)
        {
            feedbackMessage = ja ? "発送元または経路が変わりました。再確認してください。" : "Source or route changed. Confirm again.";
            if (!StillMatches(choice, ja)) return false;
            string routeId = choice.RouteId;
            EnsureCollections();
            if (dispatchInProgress)
            {
                feedbackMessage = ja
                    ? "別の発送処理を実行中です。二重発送防止のため待機してください。"
                    : "Another dispatch is already running. Blocked to prevent duplicate shipment.";
                return false;
            }

            PlannedSupplyRouteRecord route = FindRouteById(routeId);
            if (route == null)
            {
                feedbackMessage = ja ? "対象ルートが見つかりません。" : "Target route was not found.";
                return false;
            }

            if (!route.Enabled)
            {
                feedbackMessage = ja
                    ? string.Format("ルート {0} は一時停止中です。有効化してから発送してください。", route.RouteId)
                    : string.Format("Route {0} is paused. Enable it before running a test dispatch.", route.RouteId);
                Messages.Message(feedbackMessage, MessageTypeDefOf.RejectInput, false);
                return false;
            }

            int cooldownRemaining = GetRemainingCooldownTicks(route);
            if (cooldownRemaining > 0)
            {
                float hoursLeft = (float)cooldownRemaining / 2500f;
                feedbackMessage = ja
                    ? string.Format("二重発送防止：ルート {0} は直前に発送済みです（残り約 {1:0.0} 時間）。", route.RouteId, hoursLeft)
                    : string.Format("Duplicate dispatch guard: Route {0} was just dispatched ({1:0.0}h cooldown remaining).", route.RouteId, hoursLeft);
                Messages.Message(feedbackMessage, MessageTypeDefOf.RejectInput, false);
                return false;
            }

            HomePayment payment = HomePayment.Current;
            Map homeMap = payment.Home;
            if (homeMap == null || homeMap.listerThings == null)
            {
                feedbackMessage = ja
                    ? "本拠地マップが見つからないため発送できません。"
                    : "Cannot execute test dispatch because no player home map is available.";
                Messages.Message(feedbackMessage, MessageTypeDefOf.RejectInput, false);
                return false;
            }
            if (homeMap != choice.Home || !StillMatches(choice, ja)) return false;
            List<Thing> stock = homeMap.listerThings.AllThings;
            if (stock != null)
            {
                foreach (Thing item in stock)
                    if (MatchesCargoThing(item, choice.Cargo) && (item.Map != homeMap || item.stackCount <= 0))
                    {
                        feedbackMessage = ja ? "発送元の在庫を確認してください。" : "Check stock on the source map.";
                        return false;
                    }
            }

            dispatchInProgress = true;
            try
            {
                string cargo = route.CargoKind;
                int units = route.Quantity;
                Predicate<Thing> match = delegate(Thing t) { return MatchesCargoThing(t, cargo); };
                int available = payment.CountMatching(match);

                if (units < 5 || units > 1000 || available < units)
                {
                    feedbackMessage = ja
                        ? string.Format("在庫不足のため発送を中止しました（{0}：必要 {1} ／ 本拠地在庫 {2}）。在庫は消費されていません。", GetCargoLabel(route.CargoKind, true), route.Quantity, available)
                        : string.Format("Dispatch aborted due to insufficient stock ({0}: need {1}, available {2}). No items were consumed.", GetCargoLabel(route.CargoKind, false), route.Quantity, available);
                    Messages.Message(feedbackMessage, MessageTypeDefOf.RejectInput, false);
                    return false;
                }

                if (route.CargoKind != cargo || route.Quantity != units || !payment.PayMatching(match, units))
                {
                    feedbackMessage = ja ? "発送元と在庫を確認してください。" : "Check source and inventory.";
                    return false;
                }
                int actuallyConsumed = units;

                route.TotalDispatches++;
                route.LastDispatchedTick = GenTicks.TicksGame;
                route.LastDispatchedDay = GenDate.DaysPassed;
                route.OriginLabel = GetHomeMapLabel(homeMap, ja);
                totalDispatchesAllTime++;
                totalUnitsDispatchedAllTime += actuallyConsumed;

                string destName = GetDestinationLabel(route.DestinationCode, ja);
                string cargoName = GetCargoLabel(route.CargoKind, ja);
                int dayNum = GenDate.DaysPassed;
                feedbackMessage = ja
                    ? string.Format("[Day {0}] {1} 実発送完了：{2} → {3}（{4} ×{5} 消費／累計 {6} 回）", dayNum, route.RouteId, route.OriginLabel, destName, cargoName, actuallyConsumed, route.TotalDispatches)
                    : string.Format("[Day {0}] {1} dispatched: {2} -> {3} ({4} x{5} consumed / total {6})", dayNum, route.RouteId, route.OriginLabel, destName, cargoName, actuallyConsumed, route.TotalDispatches);
                AppendLog(feedbackMessage);
                Messages.Message(feedbackMessage, MessageTypeDefOf.PositiveEvent, false);
                return true;
            }
            finally
            {
                dispatchInProgress = false;
            }
        }

        private PlannedSupplyRouteRecord FindRouteById(string routeId)
        {
            if (string.IsNullOrEmpty(routeId))
            {
                return null;
            }
            for (int i = 0; i < routes.Count; i++)
            {
                if (routes[i] != null && routes[i].RouteId == routeId)
                {
                    return routes[i];
                }
            }
            return null;
        }

        private void AppendLog(string entry)
        {
            EnsureCollections();
            if (string.IsNullOrEmpty(entry))
            {
                return;
            }
            dispatchLogs.Insert(0, entry);
            while (dispatchLogs.Count > MaxLogEntries)
            {
                dispatchLogs.RemoveAt(dispatchLogs.Count - 1);
            }
        }

        private void EnsureCollections()
        {
            if (routes == null)
            {
                routes = new List<PlannedSupplyRouteRecord>();
            }
            if (dispatchLogs == null)
            {
                dispatchLogs = new List<string>();
            }
            if (nextRouteNumber < 1)
            {
                nextRouteNumber = 1;
            }
        }

        private string AllocateRouteId()
        {
            string id;
            do
            {
                id = string.Format(System.Globalization.CultureInfo.InvariantCulture, "RT-{0:00}", nextRouteNumber);
                nextRouteNumber = nextRouteNumber == int.MaxValue ? 1 : nextRouteNumber + 1;
            } while (FindRouteById(id) != null);
            return id;
        }

        private void SanitizeLoadedRoutes()
        {
            var first = new Dictionary<string, PlannedSupplyRouteRecord>();
            foreach (var route in routes)
            {
                if (route == null) continue;
                if (!string.IsNullOrWhiteSpace(route.RouteId) && !first.ContainsKey(route.RouteId))
                    first.Add(route.RouteId, route);
                else
                {
                    if (!string.IsNullOrWhiteSpace(route.RouteId)) first[route.RouteId].Enabled = false;
                    route.Enabled = false;
                    route.RouteId = AllocateRouteId();
                }
            }
            for (int i = routes.Count - 1; i >= 0; i--)
            {
                PlannedSupplyRouteRecord r = routes[i];
                if (r == null)
                {
                    routes.RemoveAt(i);
                    continue;
                }
                r.DestinationCode = NormalizeDestinationCode(r.DestinationCode);
                r.CargoKind = NormalizeCargoKind(r.CargoKind);
                r.Quantity = Mathf.Clamp(r.Quantity, 5, 1000);
                r.IntervalDays = Mathf.Clamp(r.IntervalDays, 1, 60);
                if (r.TotalDispatches < 0)
                {
                    r.TotalDispatches = 0;
                }
            }
            while (routes.Count > MaxRoutes)
            {
                routes.RemoveAt(routes.Count - 1);
            }
        }

        private static string NormalizeDestinationCode(string code)
        {
            for (int i = 0; i < AllDestinationCodes.Length; i++)
            {
                if (AllDestinationCodes[i] == code)
                {
                    return code;
                }
            }
            return DestGranary;
        }

        private static string NormalizeCargoKind(string kind)
        {
            for (int i = 0; i < AllCargoKinds.Length; i++)
            {
                if (AllCargoKinds[i] == kind)
                {
                    return kind;
                }
            }
            return CargoFood;
        }
    }

    public sealed class RimWorld17CaravanLogisticsPlannerWindow : Window
    {
        private const int TabSimulator = 0;
        private const int TabRoutes = 1;

        private int activeTab;
        private int simColonists;
        private int simPackAnimals;
        private int simFoodUnits;
        private int simSteelUnits;
        private int simMedicineUnits;
        private int simPreservedUnits;
        private int simSilverUnits;
        private bool simInitialized;

        private int selectedDestIndex;
        private int selectedCargoIndex;
        private int draftQuantity;
        private int draftIntervalDays;

        private string statusBannerText;
        private bool statusBannerIsError;

        private Vector2 routeScrollPos;
        private Vector2 logScrollPos;

        public RimWorld17CaravanLogisticsPlannerWindow()
        {
            doCloseX = true;
            absorbInputAroundWindow = false;
            draggable = true;
            resizeable = false;
            forcePause = false;
            closeOnClickedOutside = false;

            activeTab = TabSimulator;
            simColonists = 2;
            simPackAnimals = 1;
            simFoodUnits = 40;
            simSteelUnits = 60;
            simMedicineUnits = 10;
            simPreservedUnits = 30;
            simSilverUnits = 0;
            simInitialized = false;

            selectedDestIndex = 0;
            selectedCargoIndex = 0;
            draftQuantity = 40;
            draftIntervalDays = 5;

            statusBannerText = "";
            statusBannerIsError = false;
            routeScrollPos = Vector2.zero;
            logScrollPos = Vector2.zero;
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
            using (HomePayment.Capture().Bind())
                WindowUi.Draw(inRect, ref viewportScroll, 1004f, 624f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                bool ja = RimWorld17CaravanLogisticsPlannerController.IsJapaneseLanguage();
                RimWorld17CaravanLogisticsPlannerController controller = RimWorld17CaravanLogisticsPlannerController.Current;
                if (controller == null)
                {
                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    WindowUi.Label(inRect, ja ? "ワールド読み込み後に利用できます。" : "Available after a world is loaded.");
                    return;
                }

                HomeCaravanCapacitySnapshot snapshot = controller.BuildHomeSnapshot(ja);
                SyncSimulatorBounds(snapshot);

                DrawHeader(new Rect(inRect.x, inRect.y, inRect.width, 46f), snapshot, controller, ja);
                DrawTabBar(new Rect(inRect.x, inRect.y + 52f, inRect.width, 32f), controller, ja);

                Rect contentRect = new Rect(inRect.x, inRect.y + 92f, inRect.width, inRect.height - 92f);
                if (activeTab == TabSimulator)
                {
                    DrawSimulatorTab(contentRect, snapshot, ja);
                }
                else
                {
                    DrawRoutesTab(contentRect, controller, snapshot, ja);
                }
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void SyncSimulatorBounds(HomeCaravanCapacitySnapshot snapshot)
        {
            if (!simInitialized)
            {
                simColonists = snapshot.ActiveColonistCount > 0 ? Mathf.Min(2, snapshot.ActiveColonistCount) : 0;
                simPackAnimals = snapshot.PackAnimalCount > 0 ? Mathf.Min(2, snapshot.PackAnimalCount) : 0;
                simFoodUnits = Mathf.Min(40, snapshot.FoodStockCount);
                simSteelUnits = Mathf.Min(60, snapshot.SteelStockCount);
                simMedicineUnits = Mathf.Min(10, snapshot.MedicineStockCount);
                simPreservedUnits = Mathf.Min(30, snapshot.PreservedStockCount);
                simSilverUnits = Mathf.Min(500, snapshot.SilverStockCount);
                simInitialized = true;
            }
            simColonists = Mathf.Clamp(simColonists, 0, snapshot.ActiveColonistCount);
            simPackAnimals = Mathf.Clamp(simPackAnimals, 0, snapshot.PackAnimalCount);
            simFoodUnits = Mathf.Clamp(simFoodUnits, 0, snapshot.FoodStockCount);
            simSteelUnits = Mathf.Clamp(simSteelUnits, 0, snapshot.SteelStockCount);
            simMedicineUnits = Mathf.Clamp(simMedicineUnits, 0, snapshot.MedicineStockCount);
            simPreservedUnits = Mathf.Clamp(simPreservedUnits, 0, snapshot.PreservedStockCount);
            simSilverUnits = Mathf.Clamp(simSilverUnits, 0, snapshot.SilverStockCount);
        }

        private void DrawHeader(Rect rect, HomeCaravanCapacitySnapshot snapshot, RimWorld17CaravanLogisticsPlannerController controller, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.11f, 0.14f, 0.19f, 0.95f));
            Widgets.DrawBox(rect, 1);

            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.95f, 0.92f, 0.80f);
                string title = ja
                    ? "キャラバンと輸送計画"
                    : "Inheritance Sphere: Caravan & Multi-Outpost Logistics Planner";
                WindowUi.Label(new Rect(rect.x + 12f, rect.y + 4f, rect.width - 400f, 38f), title);

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = new Color(0.80f, 0.88f, 0.95f);
                string summary = ja
                    ? string.Format("本拠地：{0} ／ 登録ルート {1}/{2} ／ 累計発送 {3}回", snapshot.HomeMapName, controller.RouteCount, RimWorld17CaravanLogisticsPlannerController.MaxRoutes, controller.TotalDispatchesAllTime)
                    : string.Format("Home: {0} | Routes {1}/{2} | Dispatches {3}", snapshot.HomeMapName, controller.RouteCount, RimWorld17CaravanLogisticsPlannerController.MaxRoutes, controller.TotalDispatchesAllTime);
                WindowUi.Label(new Rect(rect.xMax - 380f, rect.y + 4f, 368f, 38f), summary);
            }
            finally
            {
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawTabBar(Rect rect, RimWorld17CaravanLogisticsPlannerController controller, bool ja)
        {
            float halfW = (rect.width - 8f) * 0.5f;
            Rect tab1Rect = new Rect(rect.x, rect.y, halfW, rect.height);
            Rect tab2Rect = new Rect(rect.x + halfW + 8f, rect.y, halfW, rect.height);

            string tab1Label = ja
                ? "1. 荷物と旅の安全"
                : "1. Home Loadout & Escort Simulator";
            string tab2Label = ja
                ? string.Format("2. 定期補給ルート計画表（{0}/{1}）", controller.RouteCount, RimWorld17CaravanLogisticsPlannerController.MaxRoutes)
                : string.Format("2. Scheduled Supply Routes ({0}/{1})", controller.RouteCount, RimWorld17CaravanLogisticsPlannerController.MaxRoutes);

            Color savedColor = GUI.color;
            try
            {
                GUI.color = activeTab == TabSimulator ? new Color(0.75f, 0.90f, 1f) : Color.white;
                if (WindowUi.ButtonText(tab1Rect, tab1Label))
                {
                    activeTab = TabSimulator;
                }

                GUI.color = activeTab == TabRoutes ? new Color(0.75f, 0.90f, 1f) : Color.white;
                if (WindowUi.ButtonText(tab2Rect, tab2Label))
                {
                    activeTab = TabRoutes;
                }
            }
            finally
            {
                GUI.color = savedColor;
            }
        }

        private void DrawSimulatorTab(Rect rect, HomeCaravanCapacitySnapshot snapshot, bool ja)
        {
            float leftW = 470f;
            Rect leftRect = new Rect(rect.x, rect.y, leftW, rect.height);
            Rect rightRect = new Rect(rect.x + leftW + 12f, rect.y, rect.width - leftW - 12f, rect.height);

            DrawHomeInventoryCard(leftRect, snapshot, ja);
            DrawFormationSimulatorCard(rightRect, snapshot, ja);
        }

        private void DrawHomeInventoryCard(Rect rect, HomeCaravanCapacitySnapshot snapshot, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.13f, 0.14f, 0.16f, 0.92f));
            Widgets.DrawBox(rect, 1);

            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                float y = rect.y + 10f;
                float x = rect.x + 12f;
                float w = rect.width - 24f;

                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.95f, 0.90f, 0.72f);
                WindowUi.Label(new Rect(x, y, w, 28f), ja ? "本拠地の人員と在庫" : "Crew and supplies");
                y += 34f;

                Text.Font = GameFont.Small;
                GUI.color = Color.white;

                if (!snapshot.HasHomeMap)
                {
                    GUI.color = new Color(1f, 0.72f, 0.55f);
                    WindowUi.Label(new Rect(x, y, w, 40f), ja ? "本拠地マップが検出できません。" : "No active player home map detected.");
                    return;
                }

                DrawMetricRow(new Rect(x, y, w, 24f), ja ? "稼働入植者（うち戦闘可能）" : "Active Colonists (Combat-capable)", string.Format("{0} ({1})", snapshot.ActiveColonistCount, snapshot.CombatCapableColonistCount));
                y += 26f;
                DrawMetricRow(new Rect(x, y, w, 24f), ja ? "稼働中の荷役動物" : "Active Pack Animals", snapshot.PackAnimalCount.ToString());
                y += 26f;
                DrawMetricRow(new Rect(x, y, w, 24f), ja ? "入植者 合計積載上限" : "Colonist Carry Capacity", string.Format("{0:0.0} kg", snapshot.ColonistCarryCapacityKg));
                y += 26f;
                DrawMetricRow(new Rect(x, y, w, 24f), ja ? "運搬動物 合計積載上限" : "Pack Animal Carry Capacity", string.Format("{0:0.0} kg", snapshot.PackAnimalCarryCapacityKg));
                y += 26f;
                DrawMetricRow(new Rect(x, y, w, 26f), ja ? "本拠地 総積載可能重量" : "Total Home Carry Capacity", string.Format("{0:0.0} kg", snapshot.TotalCarryCapacityKg));
                y += 36f;

                GUI.color = new Color(0.85f, 0.92f, 1f);
                WindowUi.Label(new Rect(x, y, w, 24f), ja ? "実在庫（禁止解除・マップ配置済）" : "Available Home Stock (Unforbidden)");
                y += 26f;
                GUI.color = Color.white;

                DrawMetricRow(new Rect(x, y, w, 24f), ja ? "食料（栄養食全般）" : "Food (All Nutrition)", snapshot.FoodStockCount.ToString());
                y += 25f;
                DrawMetricRow(new Rect(x, y, w, 24f), ja ? "保存食（ペミカン／携帯食）" : "Preserved Rations (Pemmican / Survival)", snapshot.PreservedStockCount.ToString());
                y += 25f;
                DrawMetricRow(new Rect(x, y, w, 24f), ja ? "スチール" : "Steel", snapshot.SteelStockCount.ToString());
                y += 25f;
                DrawMetricRow(new Rect(x, y, w, 24f), ja ? "医薬品（全等級合計）" : "Medicine (All Tiers)", snapshot.MedicineStockCount.ToString());
                y += 25f;
                DrawMetricRow(new Rect(x, y, w, 24f), ja ? "シルバー" : "Silver", snapshot.SilverStockCount.ToString());
                y += 34f;

                GUI.color = new Color(0.85f, 0.92f, 1f);
                WindowUi.Label(new Rect(x, y, w, 24f), ja ? "有効ルート合計負荷 vs 本拠地積載力" : "Active Routes Load vs Home Capacity");
                y += 26f;

                float routeFill = snapshot.TotalCarryCapacityKg > 0.01f
                    ? Mathf.Clamp01(snapshot.ActiveRoutesTotalMassKg / snapshot.TotalCarryCapacityKg)
                    : 0f;
                Widgets.FillableBar(new Rect(x, y, w, 24f), routeFill);
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = Color.white;
                string barText = ja
                    ? string.Format("有効ルート {0}件：{1:0.0} / {2:0.0} kg", snapshot.EnabledRouteCount, snapshot.ActiveRoutesTotalMassKg, snapshot.TotalCarryCapacityKg)
                    : string.Format("Active Routes ({0}): {1:0.0} / {2:0.0} kg", snapshot.EnabledRouteCount, snapshot.ActiveRoutesTotalMassKg, snapshot.TotalCarryCapacityKg);
                WindowUi.Label(new Rect(x, y, w, 24f), barText);
                y += 34f;

                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.78f, 0.85f, 0.88f);
                string escortHint = ja
                    ? string.Format("有効ルート一括運用時の推奨護衛：{0} 名（現在戦闘可能 {1} 名）", snapshot.RecommendedEscortCount, snapshot.CombatCapableColonistCount)
                    : string.Format("Recommended Escorts for Active Routes: {0} (Combat-capable: {1})", snapshot.RecommendedEscortCount, snapshot.CombatCapableColonistCount);
                var hint = new Rect(x, y, w, 32f);
                WindowUi.Label(hint, (ja ? "推奨護衛　" : "Recommended guards   ") + snapshot.RecommendedEscortCount);
                TooltipHandler.TipRegion(hint, escortHint);
            }
            finally
            {
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawFormationSimulatorCard(Rect rect, HomeCaravanCapacitySnapshot snapshot, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.13f, 0.14f, 0.16f, 0.92f));
            Widgets.DrawBox(rect, 1);

            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                float x = rect.x + 12f;
                float y = rect.y + 10f;
                float w = rect.width - 24f;

                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.95f, 0.90f, 0.72f);
                WindowUi.Label(new Rect(x, y, w, 28f), ja ? "キャラバンの積み荷と安全" : "Caravan Load & Escort Safety Simulator");
                y += 34f;

                Text.Font = GameFont.Small;
                GUI.color = Color.white;

                simColonists = DrawStepperRow(new Rect(x, y, w, 28f), ja ? "編成入植者数" : "Assigned Colonists", simColonists, 0, snapshot.ActiveColonistCount, 1);
                y += 32f;
                simPackAnimals = DrawStepperRow(new Rect(x, y, w, 28f), ja ? "同行運搬動物数" : "Assigned Pack Animals", simPackAnimals, 0, snapshot.PackAnimalCount, 1);
                y += 36f;

                simFoodUnits = DrawStepperRow(new Rect(x, y, w, 28f), ja ? "積載：食料" : "Cargo: Food", simFoodUnits, 0, snapshot.FoodStockCount, 10);
                y += 32f;
                simSteelUnits = DrawStepperRow(new Rect(x, y, w, 28f), ja ? "積載：スチール" : "Cargo: Steel", simSteelUnits, 0, snapshot.SteelStockCount, 20);
                y += 32f;
                simMedicineUnits = DrawStepperRow(new Rect(x, y, w, 28f), ja ? "積載：医薬品" : "Cargo: Medicine", simMedicineUnits, 0, snapshot.MedicineStockCount, 5);
                y += 32f;
                simPreservedUnits = DrawStepperRow(new Rect(x, y, w, 28f), ja ? "積載：保存食" : "Cargo: Preserved Rations", simPreservedUnits, 0, snapshot.PreservedStockCount, 10);
                y += 32f;
                simSilverUnits = DrawStepperRow(new Rect(x, y, w, 28f), ja ? "携行：シルバー" : "Carried: Silver", simSilverUnits, 0, snapshot.SilverStockCount, 100);
                y += 38f;

                float avgColonistCap = snapshot.ActiveColonistCount > 0
                    ? snapshot.ColonistCarryCapacityKg / (float)snapshot.ActiveColonistCount
                    : 35f;
                float avgAnimalCap = snapshot.PackAnimalCount > 0
                    ? snapshot.PackAnimalCarryCapacityKg / (float)snapshot.PackAnimalCount
                    : 70f;
                float teamCapacityKg = avgColonistCap * (float)simColonists + avgAnimalCap * (float)simPackAnimals;

                float silverMass = (ThingDefOf.Silver != null && ThingDefOf.Silver.BaseMass > 0f ? ThingDefOf.Silver.BaseMass : 0.008f) * (float)simSilverUnits;
                float plannedMassKg =
                    RimWorld17CaravanLogisticsPlannerController.EstimateCargoMassKg(RimWorld17CaravanLogisticsPlannerController.CargoFood, simFoodUnits)
                    + RimWorld17CaravanLogisticsPlannerController.EstimateCargoMassKg(RimWorld17CaravanLogisticsPlannerController.CargoSteel, simSteelUnits)
                    + RimWorld17CaravanLogisticsPlannerController.EstimateCargoMassKg(RimWorld17CaravanLogisticsPlannerController.CargoMedicine, simMedicineUnits)
                    + RimWorld17CaravanLogisticsPlannerController.EstimateCargoMassKg(RimWorld17CaravanLogisticsPlannerController.CargoPreserved, simPreservedUnits)
                    + silverMass;

                int recEscorts = RimWorld17CaravanLogisticsPlannerController.CalculateRecommendedEscorts(plannedMassKg, simSilverUnits);
                float loadRatio = teamCapacityKg > 0.01f ? plannedMassKg / teamCapacityKg : (plannedMassKg > 0f ? 2f : 0f);
                float escortRatio = recEscorts > 0 ? Mathf.Clamp01((float)simColonists / (float)recEscorts) : 1f;

                GUI.color = new Color(0.85f, 0.92f, 1f);
                WindowUi.Label(new Rect(x, y, w, 22f), ja ? "積載重量ゲージ" : "Carry Weight Gauge");
                y += 24f;
                Widgets.FillableBar(new Rect(x, y, w, 26f), Mathf.Clamp01(loadRatio));
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = loadRatio > 1f ? new Color(1f, 0.55f, 0.55f) : Color.white;
                string massGaugeText = ja
                    ? string.Format("{0:0.0} / {1:0.0} kg（積載率 {2:0}%）", plannedMassKg, teamCapacityKg, loadRatio * 100f)
                    : string.Format("{0:0.0} / {1:0.0} kg ({2:0}% load)", plannedMassKg, teamCapacityKg, loadRatio * 100f);
                WindowUi.Label(new Rect(x, y, w, 26f), massGaugeText);
                y += 34f;

                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.85f, 0.92f, 1f);
                WindowUi.Label(new Rect(x, y, w, 22f), ja ? "護衛充足ゲージ（推奨護衛人数に対する編成入植者）" : "Escort Readiness Gauge (Assigned vs Recommended)");
                y += 24f;
                Widgets.FillableBar(new Rect(x, y, w, 26f), escortRatio);
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = simColonists < recEscorts ? new Color(1f, 0.85f, 0.45f) : new Color(0.75f, 1f, 0.78f);
                string escortGaugeText = ja
                    ? string.Format("編成 {0} 名 ／ 推奨護衛 {1} 名", simColonists, recEscorts)
                    : string.Format("Assigned {0} / Recommended {1} escorts", simColonists, recEscorts);
                WindowUi.Label(new Rect(x, y, w, 26f), escortGaugeText);
                y += 36f;

                Text.Anchor = TextAnchor.MiddleLeft;
                string verdict;
                if (simColonists <= 0)
                {
                    GUI.color = new Color(1f, 0.55f, 0.55f);
                    verdict = ja ? "出発不可　入植者なし" : "Status: At least 1 colonist is required to depart.";
                }
                else if (loadRatio > 1f)
                {
                    GUI.color = new Color(1f, 0.55f, 0.55f);
                    verdict = ja ? "積載超過　荷物を削減" : "Status: Overloaded. Add pack animals or reduce cargo.";
                }
                else if (simColonists < recEscorts)
                {
                    GUI.color = new Color(1f, 0.85f, 0.45f);
                    verdict = ja ? "護衛不足　増員を推奨" : "More guards recommended";
                }
                else
                {
                    GUI.color = new Color(0.72f, 1f, 0.76f);
                    verdict = ja ? "出発可能　積載・護衛とも基準内" : "Ready to depart";
                }
                WindowUi.Label(new Rect(x, y, w, 30f), verdict);

                Rect resetRect = new Rect(x + w - 160f, rect.yMax - 38f, 160f, 28f);
                GUI.color = Color.white;
                if (WindowUi.ButtonText(resetRect, ja ? "実在庫に合わせて再読込" : "Reset to Home Stock"))
                {
                    simInitialized = false;
                    SyncSimulatorBounds(snapshot);
                }
            }
            finally
            {
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawRoutesTab(Rect rect, RimWorld17CaravanLogisticsPlannerController controller, HomeCaravanCapacitySnapshot snapshot, bool ja)
        {
            float y = rect.y;

            if (!string.IsNullOrEmpty(statusBannerText))
            {
                Rect bannerRect = new Rect(rect.x, y, rect.width, 30f);
                Color bg = statusBannerIsError ? new Color(0.38f, 0.14f, 0.14f, 0.95f) : new Color(0.14f, 0.30f, 0.20f, 0.95f);
                Widgets.DrawBoxSolid(bannerRect, bg);
                Widgets.DrawBox(bannerRect, 1);

                TextAnchor savedAnchor = Text.Anchor;
                Color savedColor = GUI.color;
                try
                {
                    Text.Anchor = TextAnchor.MiddleLeft;
                    GUI.color = Color.white;
                    WindowUi.Label(new Rect(bannerRect.x + 10f, bannerRect.y, bannerRect.width - 20f, bannerRect.height), statusBannerText);
                }
                finally
                {
                    Text.Anchor = savedAnchor;
                    GUI.color = savedColor;
                }
                y += 36f;
            }

            Rect creatorRect = new Rect(rect.x, y, rect.width, 96f);
            DrawRouteCreatorPanel(creatorRect, controller, ja);
            y += 104f;

            float remainingH = rect.yMax - y;
            float routeListH = remainingH - 134f;
            if (routeListH < 140f)
            {
                routeListH = 140f;
            }
            Rect listContainer = new Rect(rect.x, y, rect.width, routeListH);
            DrawRouteListPanel(listContainer, controller, snapshot, ja);
            y += routeListH + 8f;

            Rect logContainer = new Rect(rect.x, y, rect.width, rect.yMax - y);
            DrawDispatchLogPanel(logContainer, controller, ja);
        }

        private void DrawRouteCreatorPanel(Rect rect, RimWorld17CaravanLogisticsPlannerController controller, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.13f, 0.15f, 0.18f, 0.94f));
            Widgets.DrawBox(rect, 1);

            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.95f, 0.90f, 0.72f);
                WindowUi.Label(new Rect(rect.x + 10f, rect.y + 6f, rect.width - 20f, 22f), ja ? "新規 定期補給ルート登録（5 専門委任拠点向け・最大 8 ルート）" : "Create Scheduled Supply Route (5 Specialized Outposts, Max 8)");

                GUI.color = Color.white;
                float rowY = rect.y + 34f;

                string destCode = RimWorld17CaravanLogisticsPlannerController.AllDestinationCodes[selectedDestIndex];
                string destBtnText = (ja ? "宛先：" : "Dest: ") + RimWorld17CaravanLogisticsPlannerController.GetDestinationLabel(destCode, ja);
                if (WindowUi.ButtonText(new Rect(rect.x + 10f, rowY, 210f, 30f), destBtnText))
                {
                    selectedDestIndex = (selectedDestIndex + 1) % RimWorld17CaravanLogisticsPlannerController.AllDestinationCodes.Length;
                }

                string cargoKind = RimWorld17CaravanLogisticsPlannerController.AllCargoKinds[selectedCargoIndex];
                string cargoBtnText = (ja ? "積荷：" : "Cargo: ") + RimWorld17CaravanLogisticsPlannerController.GetCargoLabel(cargoKind, ja);
                if (WindowUi.ButtonText(new Rect(rect.x + 228f, rowY, 170f, 30f), cargoBtnText))
                {
                    selectedCargoIndex = (selectedCargoIndex + 1) % RimWorld17CaravanLogisticsPlannerController.AllCargoKinds.Length;
                }

                if (WindowUi.ButtonText(new Rect(rect.x + 408f, rowY, 32f, 30f), "-"))
                {
                    draftQuantity = Mathf.Clamp(draftQuantity - 10, 5, 1000);
                }
                Text.Anchor = TextAnchor.MiddleCenter;
                WindowUi.Label(new Rect(rect.x + 442f, rowY, 92f, 30f), (ja ? "数量 " : "Qty ") + draftQuantity.ToString());
                if (WindowUi.ButtonText(new Rect(rect.x + 536f, rowY, 32f, 30f), "+"))
                {
                    draftQuantity = Mathf.Clamp(draftQuantity + 10, 5, 1000);
                }

                if (WindowUi.ButtonText(new Rect(rect.x + 578f, rowY, 32f, 30f), "-"))
                {
                    draftIntervalDays = Mathf.Clamp(draftIntervalDays - 1, 1, 60);
                }
                WindowUi.Label(new Rect(rect.x + 612f, rowY, 96f, 30f), ja ? string.Format("{0}日周期", draftIntervalDays) : string.Format("Every {0}d", draftIntervalDays));
                if (WindowUi.ButtonText(new Rect(rect.x + 710f, rowY, 32f, 30f), "+"))
                {
                    draftIntervalDays = Mathf.Clamp(draftIntervalDays + 1, 1, 60);
                }

                bool canAdd = controller.RouteCount < RimWorld17CaravanLogisticsPlannerController.MaxRoutes;
                GUI.color = canAdd ? new Color(0.75f, 0.96f, 0.80f) : new Color(0.65f, 0.65f, 0.65f);
                if (WindowUi.ButtonText(new Rect(rect.x + 756f, rowY, rect.width - 766f, 30f), ja ? "ルートを追加" : "Add Route"))
                {
                    string feedback;
                    bool ok = controller.TryCreateRoute(destCode, cargoKind, draftQuantity, draftIntervalDays, ja, out feedback);
                    statusBannerText = feedback;
                    statusBannerIsError = !ok;
                }

                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.76f, 0.82f, 0.88f);
                float estMass = RimWorld17CaravanLogisticsPlannerController.EstimateCargoMassKg(cargoKind, draftQuantity);
                string preview = ja
                    ? string.Format("見積重量：{0:0.0} kg ／ クリックで宛先（穀倉・採掘・鍛造・療養・哨戒）と積荷を切替できます。", estMass)
                    : string.Format("Estimated mass: {0:0.0} kg | Click destination or cargo buttons to cycle options.", estMass);
                var weight = new Rect(rect.x + 10f, rect.y + 68f, rect.width - 20f, 22f);
                WindowUi.Label(weight, (ja ? "見積重量　" : "Estimated mass   ") + estMass.ToString("0.0") + " kg");
                TooltipHandler.TipRegion(weight, preview);
            }
            finally
            {
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawRouteListPanel(Rect rect, RimWorld17CaravanLogisticsPlannerController controller, HomeCaravanCapacitySnapshot snapshot, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.11f, 0.12f, 0.14f, 0.94f));
            Widgets.DrawBox(rect, 1);

            List<PlannedSupplyRouteRecord> list = controller.GetRoutesSnapshot();
            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;

            try
            {
                Text.Font = GameFont.Small;
                if (list.Count == 0)
                {
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = new Color(0.75f, 0.78f, 0.82f);
                    WindowUi.Label(rect, ja ? "登録済みの定期補給ルートはありません。上のフォームから作成してください。" : "No scheduled supply routes yet. Create one using the form above.");
                    return;
                }

                float rowH = 44f;
                Rect outRect = new Rect(rect.x + 6f, rect.y + 6f, rect.width - 12f, rect.height - 12f);
                Rect viewRect = new Rect(0f, 0f, outRect.width - 18f, list.Count * (rowH + 4f));

                WindowUi.BeginScrollView(outRect, ref routeScrollPos, viewRect);
                try
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        PlannedSupplyRouteRecord r = list[i];
                        Rect rowRect = new Rect(0f, i * (rowH + 4f), viewRect.width, rowH);
                        Color rowBg = r.Enabled ? new Color(0.16f, 0.19f, 0.22f, 0.95f) : new Color(0.14f, 0.14f, 0.15f, 0.80f);
                        Widgets.DrawBoxSolid(rowRect, rowBg);
                        Widgets.DrawBox(rowRect, 1);

                        int stockForCargo = GetSnapshotStockForCargo(snapshot, r.CargoKind);
                        bool hasEnoughStock = stockForCargo >= r.Quantity;
                        int cooldownTicks = controller.GetRemainingCooldownTicks(r);

                        Text.Anchor = TextAnchor.MiddleLeft;
                        GUI.color = r.Enabled ? Color.white : new Color(0.68f, 0.68f, 0.68f);
                        string line1 = ja
                            ? string.Format("[{0}] {1} → {2} ／ {3} ×{4}（{5}日周期・累計{6}回）", r.RouteId, snapshot.HomeMapName, RimWorld17CaravanLogisticsPlannerController.GetDestinationLabel(r.DestinationCode, true), RimWorld17CaravanLogisticsPlannerController.GetCargoLabel(r.CargoKind, true), r.Quantity, r.IntervalDays, r.TotalDispatches)
                            : string.Format("[{0}] {1} -> {2} | {3} x{4} (every {5}d, sent {6})", r.RouteId, snapshot.HomeMapName, RimWorld17CaravanLogisticsPlannerController.GetDestinationLabel(r.DestinationCode, false), RimWorld17CaravanLogisticsPlannerController.GetCargoLabel(r.CargoKind, false), r.Quantity, r.IntervalDays, r.TotalDispatches);
                        WindowUi.Label(new Rect(rowRect.x + 8f, rowRect.y + 2f, rowRect.width - 370f, 20f), line1);

                        GUI.color = hasEnoughStock ? new Color(0.72f, 0.92f, 0.78f) : new Color(1f, 0.68f, 0.52f);
                        string stockText = ja
                            ? string.Format("本拠地在庫：{0}（{1}）{2}", stockForCargo, hasEnoughStock ? "発送可" : "在庫不足", cooldownTicks > 0 ? " ／ 二重発送待機中" : "")
                            : string.Format("Home stock: {0} ({1}){2}", stockForCargo, hasEnoughStock ? "Ready" : "Low stock", cooldownTicks > 0 ? " | Cooldown" : "");
                        WindowUi.Label(new Rect(rowRect.x + 8f, rowRect.y + 22f, rowRect.width - 370f, 18f), stockText);

                        float btnY = rowRect.y + 7f;
                        GUI.color = r.Enabled ? new Color(0.80f, 0.95f, 0.82f) : new Color(0.95f, 0.85f, 0.65f);
                        if (WindowUi.ButtonText(new Rect(rowRect.xMax - 356f, btnY, 76f, 30f), r.Enabled ? (ja ? "有効" : "ON") : (ja ? "停止中" : "OFF")))
                        {
                            string feedback;
                            bool ok = controller.ToggleRouteEnabled(r.RouteId, ja, out feedback);
                            statusBannerText = feedback;
                            statusBannerIsError = !ok;
                        }

                        GUI.color = (r.Enabled && hasEnoughStock && cooldownTicks <= 0) ? new Color(0.78f, 0.92f, 1f) : new Color(0.75f, 0.75f, 0.75f);
                        string testBtnLabel = ja ? "消費量を確認して発送" : "Review dispatch cost";
                        if (WindowUi.ButtonText(new Rect(rowRect.xMax - 274f, btnY, 194f, 30f), testBtnLabel))
                        {
                            controller.RequestTestDispatch(r, ja, delegate(bool ok, string feedback)
                            {
                                statusBannerText = feedback;
                                statusBannerIsError = !ok;
                            });
                        }

                        GUI.color = new Color(1f, 0.72f, 0.72f);
                        if (WindowUi.ButtonText(new Rect(rowRect.xMax - 74f, btnY, 66f, 30f), ja ? "削除" : "Del"))
                        {
                            string feedback;
                            bool ok = controller.DeleteRoute(r.RouteId, ja, out feedback);
                            statusBannerText = feedback;
                            statusBannerIsError = !ok;
                            break;
                        }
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

        private void DrawDispatchLogPanel(Rect rect, RimWorld17CaravanLogisticsPlannerController controller, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.10f, 0.11f, 0.13f, 0.94f));
            Widgets.DrawBox(rect, 1);

            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.90f, 0.88f, 0.75f);
                string header = ja
                    ? string.Format("発送実行ログ（累計発送 {0}回 ／ 累計消費 {1}個）", controller.TotalDispatchesAllTime, controller.TotalUnitsDispatchedAllTime)
                    : string.Format("Dispatch Execution Log (Total: {0} dispatches / {1} units)", controller.TotalDispatchesAllTime, controller.TotalUnitsDispatchedAllTime);
                WindowUi.Label(new Rect(rect.x + 8f, rect.y + 4f, rect.width - 16f, 22f), header);

                List<string> logs = controller.GetDispatchLogsSnapshot();
                Rect outRect = new Rect(rect.x + 8f, rect.y + 28f, rect.width - 16f, rect.height - 34f);
                float lineH = 20f;
                Rect viewRect = new Rect(0f, 0f, outRect.width - 18f, Mathf.Max(outRect.height, logs.Count * lineH));

                WindowUi.BeginScrollView(outRect, ref logScrollPos, viewRect);
                try
                {
                    GUI.color = new Color(0.84f, 0.88f, 0.92f);
                    if (logs.Count == 0)
                    {
                        WindowUi.Label(new Rect(0f, 0f, viewRect.width, 22f), ja ? "発送記録はまだありません。" : "No dispatch records yet.");
                    }
                    else
                    {
                        for (int i = 0; i < logs.Count; i++)
                        {
                            WindowUi.Label(new Rect(0f, i * lineH, viewRect.width, lineH), logs[i]);
                        }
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

        private static int GetSnapshotStockForCargo(HomeCaravanCapacitySnapshot snapshot, string cargoKind)
        {
            if (cargoKind == RimWorld17CaravanLogisticsPlannerController.CargoSteel)
            {
                return snapshot.SteelStockCount;
            }
            if (cargoKind == RimWorld17CaravanLogisticsPlannerController.CargoMedicine)
            {
                return snapshot.MedicineStockCount;
            }
            if (cargoKind == RimWorld17CaravanLogisticsPlannerController.CargoPreserved)
            {
                return snapshot.PreservedStockCount;
            }
            return snapshot.FoodStockCount;
        }

        private static void DrawMetricRow(Rect rect, string label, string value)
        {
            TextAnchor savedAnchor = Text.Anchor;
            try
            {
                Text.Anchor = TextAnchor.MiddleLeft;
                WindowUi.Label(new Rect(rect.x, rect.y, rect.width * 0.64f, rect.height), label);
                Text.Anchor = TextAnchor.MiddleRight;
                WindowUi.Label(new Rect(rect.x + rect.width * 0.64f, rect.y, rect.width * 0.36f, rect.height), value);
            }
            finally
            {
                Text.Anchor = savedAnchor;
            }
        }

        private static int DrawStepperRow(Rect rect, string label, int currentValue, int minValue, int maxValue, int step)
        {
            int nextValue = currentValue;
            TextAnchor savedAnchor = Text.Anchor;
            try
            {
                Text.Anchor = TextAnchor.MiddleLeft;
                WindowUi.Label(new Rect(rect.x, rect.y, rect.width - 210f, rect.height), label);

                if (WindowUi.ButtonText(new Rect(rect.xMax - 204f, rect.y, 34f, rect.height), "-"))
                {
                    nextValue = Mathf.Clamp(currentValue - step, minValue, maxValue);
                }

                Text.Anchor = TextAnchor.MiddleCenter;
                WindowUi.Label(new Rect(rect.xMax - 166f, rect.y, 126f, rect.height), string.Format("{0} / {1}", nextValue, maxValue));

                if (WindowUi.ButtonText(new Rect(rect.xMax - 36f, rect.y, 34f, rect.height), "+"))
                {
                    nextValue = Mathf.Clamp(currentValue + step, minValue, maxValue);
                }
            }
            finally
            {
                Text.Anchor = savedAnchor;
            }
            return nextValue;
        }
    }
}
