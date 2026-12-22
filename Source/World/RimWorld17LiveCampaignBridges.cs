using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Inheritance.World
{
    public sealed partial class RimWorld17LiveCampaignController
    {
        private int lastBridgeDay = -1;
        private int lastConflictDay = -1;
        private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

        private static readonly string[] BridgeItems = { "Steel", "Silver", "MedicineIndustrial", "MealSurvivalPack", "WoodLog", "ComponentIndustrial" };
        private static readonly string[] BridgeCityIds = BuildBridgeCityIds();
        private static string[] BuildBridgeCityIds()
        {
            var ids = new string[24];
            for (int i = 0; i < ids.Length; i++) ids[i] = Nations11.Keys[i / 4] + "-" + (i % 4 + 1);
            return ids;
        }

        private void RefreshWorldBridges(InheritanceCampaignFacade campaign)
        {
            Map home = Find.AnyPlayerHomeMap;
            if (home == null || Faction.OfPlayer == null || Find.FactionManager == null || Find.TickManager == null) return;
            var packs = Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.EnabledIntegrations();
            var theater = world.GetComponent<RimWorld17LiraStoryTheaterController>();
            string route = NormalizeCultureRoute(theater != null && !String.IsNullOrEmpty(theater.StoryRoute)
                ? theater.StoryRoute : campaign.StartRoute == null ? null : campaign.StartRoute.Id);
            var pacing = world.GetComponent<RimWorld17LiraPacingRuntimeBridge>();
            var siege = RimWorld17CityDefenseAndLiberationController.Current;
            var border = RimWorld17BorderFrictionRuntimeBridge.Current;
            var conflict = RimWorld17BorderSkirmishRuntimeBridge.Current;
            var opening = world.GetComponent<RimWorld17EightScenarioPrologueRuntimeBridge>();
            var expedition = RimWorld17GravshipExpeditionRuntimeBridge.Current;
            if (pacing == null || (pacing.State == null && !pacing.CanInitialize) ||
                siege == null || border == null || conflict == null || opening == null || expedition == null) return;
            int day = campaign.CurrentDay;
            if (day < lastBridgeDay || (day == lastBridgeDay && (opening.Prepared || Find.TickManager.TicksGame >= 60000))) return;
            var relations = new List<PrologueRelation>();
            var cities = new List<PrologueCity>();
            var economy = new List<SphereEconomicCity>();
            var corridors = new List<SphereCorridor>();
            int[] strengths = new int[6];
            int origin = Math.Max(0, Array.IndexOf(CultureKeys, route)); // NPC economy and narrative only
            int rival = -1;
            int worst = -1;
            for (int i = 0; i < Nations.Length; i++)
            {
                var def = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_" + Nations[i]);
                var faction = def == null ? null : Find.FactionManager.FirstFactionOfDef(def);
                if (faction == null) return;
                relations.Add(new PrologueRelation(Nations[i], faction.GoodwillWith(Faction.OfPlayer)));
                for (int tier = 1; tier <= 4; tier++)
                {
                    int tile;
                    string id = BridgeCityIds[i * 4 + tier - 1];
                    if (!cityTileCache.TryGetValue(id, out tile) || tile < 0) return;
                    cities.Add(new PrologueCity(Nations[i], tier, tile));
                    if (!siege.IsCityUnderSiege(id)) strengths[i] += tier * 10;
                }
                strengths[i] = Math.Max(1, strengths[i]);
                economy.Add(new SphereEconomicCity(Nations[i], 1m, 100m, strengths[i], 0.1m));
                if (i == origin) continue;
                var relation = campaign.World.GetRelation(CultureKeys[origin], CultureKeys[i]);
                int friction = Math.Max(0, Math.Min(100, 50 - relation.Goodwill / 2));
                corridors.Add(new SphereCorridor(CultureKeys[i], Nations[origin], Nations[i], SphereCorridorMode.Land,
                    friction, strengths[i], 100 - strengths[i]));
                if (friction > worst) { worst = friction; rival = i; }
            }
            var cargo = new List<OrbitalCargo>();
            var resources = new List<PrologueResource>();
            foreach (string item in BridgeItems)
            {
                var def = DefDatabase<ThingDef>.GetNamedSilentFail(item);
                if (def == null) continue;
                int count = 0;
                var items = home.listerThings.ThingsOfDef(def);
                for (int k = 0; k < items.Count; k++)
                    if (!items[k].IsForbidden(Faction.OfPlayer)) count = checked(count + items[k].stackCount);
                if (count <= 0) continue;
                resources.Add(new PrologueResource(item, Math.Min(1000000, count)));
                int load = Math.Min(count, def.stackLimit);
                cargo.Add(new OrbitalCargo(item, Math.Max(0.01m, (decimal)def.BaseMass * load), (decimal)def.BaseMarketValue * load));
            }
            // Even a start with no loose items has a real workforce.
            int residents = home.mapPawns.FreeColonistsSpawned.Count;
            if (residents > 0) resources.Add(new PrologueResource("Colonists", residents));
            if (!opening.Prepared && Find.TickManager.TicksGame < 60000)
            {
                if (resources.Count == 0) return;
                string scenario = route == "six-hands-home" ? "SixCultureMixed" :
                    route == "four-fires-one-home" ? "FrontierTradingParty" : Nations[origin];
                opening.CaptureOpenedScenario(new PrologueSnapshot(scenario, packs, resources, relations, cities, true, true));
                if (!opening.Prepared) return;
            }
            // An old save can have a premature bridge stamp. Recover only the missing opening.
            if (day == lastBridgeDay) return;
            bool ground;
            var plan = RimWorld17GravshipExpeditionRuntimeBridge.CreatePlan(packs, cargo, 150m, 100m,
                10m, 1m, 0.02m, 0.05m, 0.001m, 0.5m, out ground);
            if (pacing.State == null)
                pacing.Initialize(RimWorld17LiraPacingRuntimeBridge.CreateState(route,
                    RimWorld17LiraPacingRuntimeBridge.DayFromTicks(Find.TickManager.TicksGame), 0, 5, 3, 0, packs));
            if (pacing.State == null) return;
            if (day > lastConflictDay)
            {
                border.SetModel(RimWorld17BorderFrictionRuntimeBridge.CreateModel(packs, corridors));
                if (conflict.Skirmish == null || conflict.Skirmish.Ceasefire)
                {
                    var skirmish = new InterFactionBorderSkirmishResolverModel(packs, strengths, Nations[origin], Nations[rival]);
                    var market = new SphereEconomicInflationAndTaxModel(economy, packs, 0m, 0m, 100m, 0m, 100m);
                    conflict.SetSnapshots(skirmish.Serialize(), market.ToXml());
                }
                if (worst > 50 && !conflict.Skirmish.Ceasefire) conflict.AdvanceRound();
                lastConflictDay = day;
            }
            expedition.SetPlan(plan, ground);
            lastBridgeDay = day;
            Log.Message("[Inheritance] day=" + campaign.CurrentDay + " tension=" + pacing.State.Tension +
                " opening=" + opening.Prepared + " season=" + world.GetComponent<RimWorld17SeasonalFestivalRuntimeBridge>().LastSeason +
                " corridor=" + Nations[rival] + " supply=" + border.Supply(Nations[origin], Nations[rival]) +
                " borderRound=" + conflict.Skirmish.Round + " ground=" + ground +
                " cargo=" + RimWorld17GravshipExpeditionRuntimeBridge.CalculateCargo(plan).Count);
        }
    }
}
