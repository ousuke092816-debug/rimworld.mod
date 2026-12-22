using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace Inheritance.World
{
    // Thin RimWorld 1.7 IncidentWorker adapter for the eight cultural IncidentDefs.
    // Fails closed with isolated logging if the host or letter stack is unavailable.
    public sealed class RimWorld17CulturalIncidentWorker : IncidentWorker
    {
        public static Action<string, IncidentParms> OnCulturalIncidentFired;
        public static int LastSpawnedSwarmCount { get; private set; }

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            if (parms == null || def == null || String.IsNullOrEmpty(def.defName)) return false;
            return base.CanFireNowSub(parms);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            if (parms == null || def == null || String.IsNullOrEmpty(def.defName)) return false;
            bool deployed = false;
            try
            {
                LastSpawnedSwarmCount = 0;
                LookTargets targets = LookTargets.Invalid;
                if (String.Equals(def.defName, "INH_Event_SwarmRaidPressure", StringComparison.Ordinal))
                {
                    Map map = parms.target as Map;
                    if (map == null || !map.IsPlayerHome) return false;
                    List<Pawn> spawned = TrySpawnSwarmWave(map, parms.points);
                    LastSpawnedSwarmCount = spawned.Count;
                    if (spawned.Count == 0) return false;
                    deployed = true;
                    targets = new LookTargets(spawned);
                }

                string titleKey = def.defName + "_Title";
                string descKey = def.defName + "_Description";
                TaggedString label = titleKey.CanTranslate() ? titleKey.Translate() : new TaggedString(def.letterLabel ?? def.label ?? def.defName);
                TaggedString text = descKey.CanTranslate() ? descKey.Translate() : new TaggedString(def.letterText ?? def.description ?? def.defName);
                LetterDef letterDef = def.letterDef ?? (def.category == IncidentCategoryDefOf.ThreatBig ? LetterDefOf.ThreatBig : LetterDefOf.NeutralEvent);

                try
                {
                if (Find.LetterStack != null)
                {
                    Find.LetterStack.ReceiveLetter(label, text, letterDef, targets);
                }
                }
                catch (Exception ex) { Log.Warning(ex.Message); }

                try
                {
                Action<string, IncidentParms> callback = OnCulturalIncidentFired;
                if (callback != null) callback(def.defName, parms);
                }
                catch (Exception ex) { Log.Warning(ex.Message); }
                return true;
            }
            catch (Exception ex)
            {
                if (deployed) { Log.Warning(ex.Message); return true; }
                Log.ErrorOnce("[Inheritance] Cultural incident worker failed for " + def.defName + ": " + ex.Message, 183720901);
                return false;
            }
        }

        private static List<Pawn> TrySpawnSwarmWave(Map map, float points)
        {
            var spawned = new List<Pawn>();
            try
            {
                if (Find.World == null || Find.TickManager == null || !map.Tile.Valid || map.Tile.tileId < 0) return spawned;
                if (LossMap722.Blocked(map)) return spawned;
                FactionDef swarmDef = DefDatabase<FactionDef>.GetNamedSilentFail("INH_ReductionSwarm");
                Faction swarmFaction = swarmDef == null || Find.FactionManager == null ? null : Find.FactionManager.FirstFactionOfDef(swarmDef);
                if (swarmFaction == null && swarmDef != null && Find.FactionManager != null)
                {
                    swarmFaction = FactionGenerator.NewGeneratedFaction(new FactionGeneratorParms(swarmDef));
                    if (swarmFaction != null) Find.FactionManager.Add(swarmFaction);
                }
                if (swarmFaction == null && !RimWorld17VanillaFactionReplacementBridge.Active) swarmFaction = Faction.OfInsects;

                if (swarmFaction == null) return spawned;
                var waves = Find.World.GetComponent<RimWorld17SwarmDoctrineWaveCoordinator>();
                var adaptation = RimWorld17SwarmAdaptationGameBridge.Current;
                long now = Find.TickManager.TicksGame;
                if (waves == null || adaptation == null || !waves.CanStart(now)) return spawned;
                var host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
                int pressure = host == null || host.Campaign == null || host.Campaign.World.Threat == null
                    ? 0 : Math.Min(100, Math.Max(0, host.Campaign.World.Threat.ThreatPoints));
                int resistance = adaptation.ResistanceFor("Steel") + adaptation.ResistanceFor("Silver") + adaptation.ResistanceFor("Shelter") + adaptation.ResistanceFor("Core");
                int n = map.mapPawns.FreeColonistsSpawned.Count;
                int budget = Inheritance.Core.Balance722.Budget((int)points,n,pressure,resistance,
                    now < 7200000L || Settings722.Preset == 0);
                if (now >= 36000000L && Settings722.Preset != 0)
                {
                    int ready = 0;
                    foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
                        if (!pawn.Downed && !pawn.Dead) ready++;
                    budget = Inheritance.Core.Balance722.LateWave(budget, 1 + (int)(now / 3600000L),
                        ready, (int)map.wealthWatcher.WealthTotal, resistance);
                }
                if (budget < ReductionSwarmRaidPatternModel.MinPoints) return spawned;
                SwarmRaidArrival arrival = pressure >= 50 || resistance > 0
                    ? SwarmRaidArrival.BreacherAssault : SwarmRaidArrival.EdgeWalkIn;
                if (!ReductionSwarmRaidPatternModel.ArrivalAllowed(budget,arrival)) arrival = SwarmRaidArrival.EdgeWalkIn;
                var plan = ReductionSwarmRaidPatternModel.Plan(budget,arrival);
                var doctrine = RimWorld17SwarmEightUnitSpawnerAdapter.Formation(plan);
                spawned = RimWorld17SwarmEightUnitSpawnerAdapter.Deploy(map, swarmFaction, doctrine, plan.Arrival, waves, plan, now);
                if (spawned.Count == 0) return spawned;
                Log.Message("[Inheritance] swarm wave=" + waves.CompletedWaves + " budget=" + plan.Budget +
                    " stage=" + plan.Stage + " resistance=" + resistance + " units=" + spawned.Count);
                LordMaker.MakeNewLord(swarmFaction, new LordJob_AssaultColony(swarmFaction, false, false, plan.Arrival == SwarmRaidArrival.BreacherAssault, false, false), map, spawned);
            }
            catch (Exception ex)
            {
                Log.ErrorOnce("[Inheritance] Swarm raid wave spawn fallback: " + ex.Message, 183720902);
            }
            return spawned;
        }
    }
}
