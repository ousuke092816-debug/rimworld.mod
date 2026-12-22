using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    // Only units deployed by the wave adapter have this link. The guard follows
    // the individual through save/load, including a corpse or a resurrection.
    public sealed class Hediff_SwarmLink : Hediff
    {
        private bool credited;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref credited, "INH_SwarmCredited", false);
        }

        public override void Notify_PawnDied(DamageInfo? dinfo, Hediff culprit = null)
        {
            base.Notify_PawnDied(dinfo, culprit);
            if (credited || pawn == null || !pawn.Dead || Find.World == null) return;
            var rewards = Find.World.GetComponent<RimWorld17SwarmLiberationRewardDispatcher>();
            if (rewards != null) credited = rewards.RecordDefeat(pawn);
        }
    }

    // Explicitly invoked by the owner of the liberation event; it does not poll or
    // duplicate the existing city-defense controller's own rewards.
    public sealed class RimWorld17SwarmLiberationRewardDispatcher : WorldComponent
    {
        private List<string> completed = new List<string>();
        private string pendingId;
        private int pendingHomeId = -1;
        private string pendingCity;
        private string pendingDef;
        private int remaining;
        private int goodwill;
        private bool relationDone;
        private bool letterDone;
        private List<PaidFlowOrder> orders = new List<PaidFlowOrder>();
        private string bonusDef;
        private int bonusLeft;
        private long bonusRetry;
        private int targetId = -1;
        private int defeated;
        private int cores;
        private int salvage;
        public int DefeatedUnits { get { return defeated; } }
        public int DefeatedCores { get { return cores; } }
        public int PendingSilver { get { return salvage; } }

        internal bool RecordDefeat(Pawn pawn)
        {
            if (pawn.kindDef == null || !pawn.kindDef.defName.StartsWith("INH_Swarm_", StringComparison.Ordinal)) return false;
            if (pawn.kindDef.defName == "INH_Swarm_GreatReductionBed")
            {
                var bridge = RimWorld17SwarmAdaptationGameBridge.Current;
                if (bridge == null) return false;
                string id = "core-" + pawn.thingIDNumber.ToString(System.Globalization.CultureInfo.InvariantCulture);
                var front = new ReductionSwarmFrontlineModel();
                int tile = pawn.Tile.Valid ? pawn.Tile.tileId : 0;
                front.AddNode(tile, 1, 0, 0);
                front.PreparePurification(id, tile, PurificationForce.Player, "Core", 1);
                bridge.RecordOperation(front.Execute(id));
                cores++;
                salvage += SwarmCoreBossPhaseTransitionModel.VictoryReward(RimWorld17LiveCampaignController.ActivePacks().Count);
            }
            else salvage += Math.Max(1, (int)pawn.kindDef.combatPower / 50);
            defeated++;
            return true;
        }

        // Batch same-tick kills. A missing home must leave the balance intact.
        public bool DispatchSalvage(Map home)
        {
            if (salvage <= 0 || home == null || !home.IsPlayerHome) return false;
            while (salvage > 0) DropStack(home, ThingDefOf.Silver, ref salvage);
            return true;
        }

        private static void DropStack(Map map, ThingDef def, ref int balance)
        {
            int amount = NextDropCount(balance, def.stackLimit);
            IntVec3 spot = DropCellFinder.TradeDropSpot(map);
            if (!spot.IsValid || !spot.InBounds(map)) spot = map.Center;
            Thing item = ThingMaker.MakeThing(def);
            item.stackCount = amount;
            DropPodUtility.DropThingsNear(spot, map, new List<Thing> { item }, 110, false, false, true, false);
            balance -= amount;
        }

        public RimWorld17SwarmLiberationRewardDispatcher(RimWorld.Planet.World world) : base(world) { }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref defeated, "INH_SwarmDefeated", 0);
            Scribe_Values.Look(ref cores, "INH_SwarmCores", 0);
            Scribe_Values.Look(ref salvage, "INH_SwarmPendingSilver", 0);
            Scribe_Collections.Look(ref completed, "INH_SwarmLiberationReward_Completed", LookMode.Value);
            Scribe_Values.Look(ref pendingId, "INH_SwarmLiberationReward_Id");
            Scribe_Values.Look(ref pendingHomeId, "INH_SwarmLiberationReward_HomeId", -1);
            Scribe_Values.Look(ref pendingCity, "INH_SwarmLiberationReward_City");
            Scribe_Values.Look(ref pendingDef, "INH_SwarmLiberationReward_Def");
            Scribe_Values.Look(ref remaining, "INH_SwarmLiberationReward_Remaining", 0);
            Scribe_Values.Look(ref goodwill, "INH_SwarmLiberationReward_Goodwill", 0);
            Scribe_Values.Look(ref relationDone, "INH_SwarmLiberationReward_RelationDone", false);
            Scribe_Values.Look(ref letterDone, "INH_SwarmLiberationReward_LetterDone", false);
            Scribe_Collections.Look(ref orders, "inhReliefOrders", LookMode.Deep);
            Scribe_Values.Look(ref bonusDef, "inhReliefBonus");
            Scribe_Values.Look(ref bonusLeft, "inhReliefBonusLeft", 0);
            Scribe_Values.Look(ref bonusRetry, "inhReliefRetry", 0L);
            Scribe_Values.Look(ref targetId, "inhReliefTarget", -1);
            if (orders == null) orders = new List<PaidFlowOrder>();
            if (completed == null) completed = new List<string>();
        }

        public static int NextDropCount(int count, int stackLimit)
        {
            if (count < 0) throw new ArgumentOutOfRangeException("count");
            if (stackLimit <= 0) throw new ArgumentOutOfRangeException("stackLimit");
            return Math.Min(count, Math.Min(500, stackLimit));
        }

        public static void ValidateEvent(CitySiegeLiberationPlanModel cities, string cityId, ReductionSwarmFrontlineModel frontline, string operationId, IEnumerable<string> dlcs)
        {
            if (cities == null) throw new ArgumentNullException("cities");
            if (frontline == null) throw new ArgumentNullException("frontline");
            if (String.IsNullOrEmpty(operationId)) throw new ArgumentException("Operation ID required.", "operationId");
            CitySiegeLiberationPlanModel.ValidateCityId(cityId);
            SiegePlanCity city = null;
            foreach (SiegePlanCity candidate in cities.Cities) if (candidate.Id == cityId) city = candidate;
            if (city == null || city.Alert) throw new InvalidOperationException("City is not liberated.");
            PurificationOperation operation = frontline.GetOperation(operationId);
            if (operation.Status != PurificationStatus.Cleared && operation.Status != PurificationStatus.Repelled) throw new InvalidOperationException("Operation is not resolved.");
            if (dlcs != null) foreach (string dlc in dlcs)
                if (dlc == null || !(String.Equals(dlc, "Royalty", StringComparison.OrdinalIgnoreCase) || String.Equals(dlc, "Ideology", StringComparison.OrdinalIgnoreCase) || String.Equals(dlc, "Biotech", StringComparison.OrdinalIgnoreCase) || String.Equals(dlc, "Odyssey", StringComparison.OrdinalIgnoreCase)))
                    throw new ArgumentException("Unsupported DLC.", "dlcs");
        }

        public void Begin(CitySiegeLiberationPlanModel cities, string cityId, ReductionSwarmFrontlineModel frontline, string operationId, IEnumerable<string> dlcs, string rewardDef, int count, int goodwillGain)
        {
            Begin(cities, cityId, frontline, operationId, dlcs, rewardDef, count, goodwillGain, -1);
        }

        internal void Begin(CitySiegeLiberationPlanModel cities, string cityId, ReductionSwarmFrontlineModel frontline,
            string operationId, IEnumerable<string> dlcs, string rewardDef, int count, int goodwillGain, int homeId)
        {
            if (!Verse.Prefs.DevMode) throw new InvalidOperationException("開発者モード専用です。");
            ValidateEvent(cities, cityId, frontline, operationId, dlcs);
            if (rewardDef != "Silver" && rewardDef != "Plasteel" && rewardDef != "ComponentIndustrial" && rewardDef != "MedicineIndustrial" && rewardDef != "Pemmican") throw new ArgumentException("Unsupported reward definition.", "rewardDef");
            if (count < 0 || count > 500) throw new ArgumentOutOfRangeException("count");
            if (goodwillGain < 0 || goodwillGain > 100) throw new ArgumentOutOfRangeException("goodwillGain");
            if (completed.Contains(operationId) || PaidFlowOrder.Exists(orders, operationId)) throw new InvalidOperationException("Reward already dispatched.");
            if (!String.IsNullOrEmpty(pendingId)) throw new InvalidOperationException("A reward is already pending.");
            pendingHomeId = homeId;
            pendingId = operationId; pendingCity = cityId; pendingDef = rewardDef;
            remaining = count; goodwill = goodwillGain; relationDone = false; letterDone = false;
            bonusDef = null; bonusLeft = 0; bonusRetry = 0;
            var order = PaidFlowOrder.Create(operationId, cityId, "single", Find.AnyPlayerHomeMap, rewardDef, count);
            targetId = order.Target;
            order.State = "ready";
            orders.Add(order);
        }

        internal bool TryStart(CitySiegeLiberationPlanModel cities, string city, ReductionSwarmFrontlineModel front,
            string id, IEnumerable<string> packs, Map home, string tactic, int cost, string item, int count, int gain, string bonus, int extra)
        {
            var bridge = RimWorld17EmergencyAirDropRuntimeBridge.Current;
            if (Pending || completed.Contains(id) || PaidFlowOrder.Exists(orders, id) || bridge == null || bridge.HasDispatch(id) ||
                !PaidFlowOrder.ValidDestination(home) || !PaidFlowOrder.CanSend(item, count) || !PaidFlowOrder.CanSend(bonus, extra)) return false;
            if (String.IsNullOrEmpty(id) || !id.EndsWith("-" + city, StringComparison.Ordinal)) return false;
            bool quoted = tactic == "Steel" && cost == 30 && item == "Silver" && count == 350 && gain == 15 && bonus == "Plasteel" && extra == 20
                || tactic == "Silver" && cost == 150 && item == "Silver" && count == 200 && gain == 12 && bonus == "ComponentIndustrial" && extra == 3
                || tactic == "Shelter" && cost == 60 && item == "MedicineIndustrial" && count == 4 && gain == 8 && bonus == "Pemmican" && extra == 40;
            if (!quoted) return false;
            ValidateEvent(cities, city, front, id, packs);
            var order = PaidFlowOrder.Create(id, city, tactic, home, item, count);
            var payment = cost == 0 ? null : DefDatabase<ThingDef>.GetNamedSilentFail(tactic == "Shelter" ? "Pemmican" : tactic);
            pendingId = id; pendingCity = city; pendingDef = item; remaining = count; goodwill = gain;
            bonusDef = bonus; bonusLeft = extra; bonusRetry = 0; targetId = home.uniqueID;
            relationDone = false; letterDone = false;
            if (order.Pay(orders, new Map[] { home }, payment, null, cost)) return true;
            if (order.State == "new")
            {
                pendingId = pendingCity = pendingDef = bonusDef = null;
                remaining = bonusLeft = 0; targetId = -1;
            }
            return false;
        }

        private bool ValidOrder(PaidFlowOrder order)
        {
            if (order == null || order.State != "ready" || completed.Contains(pendingId) || order.Target != targetId ||
                order.Left != remaining || remaining < 0 || remaining > 500 || goodwill < 0 || goodwill > 100) return false;
            CitySiegeLiberationPlanModel.ValidateCityId(pendingCity);
            if (order.Choice == "single")
                return bonusLeft == 0 && bonusDef == null && order.Total <= 500 &&
                    (pendingDef == "Silver" || pendingDef == "Plasteel" || pendingDef == "ComponentIndustrial" ||
                     pendingDef == "MedicineIndustrial" || pendingDef == "Pemmican") &&
                    order.Matches(pendingId, pendingCity, "single", pendingDef, order.Total, 0);
            if (targetId < 0 || !pendingId.EndsWith("-" + pendingCity, StringComparison.Ordinal) || bonusRetry < 0) return false;
            if (order.Choice == "Steel") return pendingDef == "Silver" && goodwill == 15 && bonusDef == "Plasteel" &&
                (bonusLeft == 20 || bonusLeft == 0) && order.Matches(pendingId, pendingCity, "Steel", pendingDef, 350, 30);
            if (order.Choice == "Silver") return pendingDef == "Silver" && goodwill == 12 && bonusDef == "ComponentIndustrial" &&
                (bonusLeft == 3 || bonusLeft == 0) && order.Matches(pendingId, pendingCity, "Silver", pendingDef, 200, 150);
            return pendingDef == "MedicineIndustrial" && goodwill == 8 && bonusDef == "Pemmican" &&
                (bonusLeft == 40 || bonusLeft == 0) && (order.Matches(pendingId, pendingCity, "Shelter", pendingDef, 4, 60) || order.Matches(pendingId, pendingCity, "Shelter", pendingDef, 4, 0));
        }

        private bool DispatchBonus(PaidFlowOrder order)
        {
            if (order.Choice == "single") return true;
            long now = Find.TickManager == null ? 0L : Find.TickManager.TicksGame;
            if (now < bonusRetry) return false;
            var bridge = RimWorld17EmergencyAirDropRuntimeBridge.Current;
            if (bridge == null) return false;
            if (bonusLeft == 0)
            {
                if (bridge.HasDispatch(pendingId)) return true;
                order.State = "hold";
                return false;
            }
            if (bridge.HasDispatch(pendingId)) { order.State = "hold"; return false; }
            bonusRetry = now + 60000L;
            Map home = order.Destination(false);
            if (home == null || !PaidFlowOrder.CanSend(bonusDef, bonusLeft)) return false;
            var drop = new EmergencyReliefAirDropPlannerModel.Drop(pendingId, pendingCity, "Pod", bonusLeft, 1m, 0m);
            bridge.SetModel(RimWorld17EmergencyAirDropRuntimeBridge.CreateModel(RimWorld17LiveCampaignController.ActivePacks(), new[] { drop }));
            order.State = "bonus";
            if (!bridge.Dispatch(pendingId, pendingCity, home, DefDatabase<ThingDef>.GetNamed(bonusDef), bonusLeft))
            {
                if (!bridge.HasDispatch(pendingId)) order.State = "ready";
                return false;
            }
            bonusLeft = 0;
            bonusRetry = 0;
            order.State = "ready";
            return true;
        }
        // Returns false when a required game service is unavailable. Retry on a later tick.
        public bool Pending { get { return !String.IsNullOrEmpty(pendingId); } }
        public int CompletedCount { get { return completed.Count; } }

        public override void WorldComponentTick()
        {
            if (salvage > 0 && Find.TickManager != null && Find.TickManager.TicksGame % 60 == 0) DispatchSalvage(Find.AnyPlayerHomeMap);
            if (Pending && Find.TickManager != null && Find.TickManager.TicksGame % 2500 == 0) Dispatch();
        }

        public bool Dispatch()
        {
            if (!Pending || completed.Contains(pendingId)) return false;
            PaidFlowOrder order = null;
            try
            {
                foreach (PaidFlowOrder row in orders)
                {
                    if (row == null) return false;
                    if (row.Id != pendingId) continue;
                    if (order != null) return false;
                    order = row;
                }
                if (!ValidOrder(order)) return false;
                if (!relationDone)
                {
                    var live = RimWorld17LiveCampaignController.Current;
                    if (live == null) return false;
                    relationDone = true;
                    live.ApplyPaidRelation11(pendingCity.Substring(0, pendingCity.LastIndexOf('-')), goodwill);
                }
                bool sent = order.Send(order.Choice == "single");
                remaining = order.Left;
                targetId = order.Target;
                if (!sent || !DispatchBonus(order)) return false;
                string city = pendingCity;
                completed.Add(pendingId);
                order.State = "done";
                pendingId = pendingCity = pendingDef = bonusDef = null;
                if (!letterDone && Find.LetterStack != null)
                {
                    letterDone = true;
                    try
                    {
                        Find.LetterStack.ReceiveLetter(new TaggedString(ReviewedContent.Japanese ? "都市解放" : "City liberated"),
                            new TaggedString(city + (ReviewedContent.Japanese ? " の報酬を発送しました。" : " rewards dispatched.")), LetterDefOf.PositiveEvent);
                    }
                    catch (Exception ex) { Log.Warning(ex.Message); }
                }
                return true;
            }
            catch (Exception ex)
            {
                if (order != null && order.State != "done") order.State = "hold";
                Log.Warning("Relief held " + ex.Message);
                return false;
            }
        }
    }
}
