using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;
using P = Inheritance.World.VanillaReplacementPolicy;
using Bridge = Inheritance.World.RimWorld17VanillaFactionReplacementBridge;

namespace Inheritance.World
{
    // The flag belongs to the world, never to a static or a shared Def.
    public sealed class RimWorld17VanillaFactionReplacementBridge : WorldComponent
    {
        private bool active;
        public RimWorld17VanillaFactionReplacementBridge(RimWorld.Planet.World world) : base(world) { }
        public override void ExposeData()
        {
            Scribe_Values.Look(ref active, "inhSixNationRoster11A", false);
        }
        public static bool Active
        {
            get
            {
                Bridge b = Find.World == null ? null : Find.World.GetComponent<Bridge>();
                return b != null && b.active;
            }
        }
        internal static bool Ja { get { return RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese; } }
        internal static FactionDef Definition(string name) { return DefDatabase<FactionDef>.GetNamedSilentFail(name); }
        internal static Faction Get(string name)
        {
            FactionDef d = Definition(name);
            return d == null || Find.FactionManager == null ? null : Find.FactionManager.FirstFactionOfDef(d);
        }

        internal void Generate(PlanetLayer layer)
        {
            List<string> ids = new List<string>();
            if (world.info.factions != null)
            {
                foreach (FactionDef f in world.info.factions)
                    if (f != null && !f.isPlayer) ids.Add(f.defName);
            }
            else
                foreach (FactionDef other in DefDatabase<FactionDef>.AllDefsListForReading)
                    if (!other.isPlayer && !P.Managed(other.defName))
                        for (int j = 0; j < other.requiredCountAtGameStart; j++) ids.Add(other.defName);
            List<FactionDef> roster = new List<FactionDef>();
            foreach (string name in P.Roster(ids, delegate(string id) { return Definition(id) != null; }))
            {
                FactionDef d = Definition(name);
                if (d == null) throw new InvalidOperationException("Missing faction: " + name);
                roster.Add(d);
            }
            // Override hidden on the INSTANCE. Do not hide legacy settlements or edit DefOf.
            foreach (string name in P.Shells)
            {
                FactionDef d = Definition(name);
                if (d == null || Get(name) != null || (name == "TradersGuild" ?
                    layer.Def.defName != "Orbit" : !layer.IsRootSurface)) continue;
                Faction shell = FactionGenerator.NewGeneratedFaction(layer, new FactionGeneratorParms(d, hidden: true));
                Find.FactionManager.Add(shell);
            }
            world.info.factions = roster;
            FactionGenerator.GenerateFactionsIntoWorldLayer(layer, roster);
            if (!layer.IsRootSurface) return;
            foreach (string id in P.Nations)
            {
                Faction nation = Get(P.Prefix + id);
                if (nation != null) nation.Name = Inheritance.Core.CanonicalCultureNames.Get(id.ToLowerInvariant(), Ja);
            }
            Faction swarm = Get(P.Swarm);
            Faction bandits = Get(P.MixedBandits);
            if (bandits != null) bandits.Name = Ja ? "無籍の混成略奪団" : "Mixed-Species Raiders";
            if (swarm != null) swarm.Name = Ja ? "還元群" : "Reduction Swarm";
            active = true;
        }

        internal static int Nation(Faction f)
        {
            return f == null || f.def == null || f.defeated || f.deactivated ? -1 : P.Nation(f.def.defName);
        }
        internal static bool Select(IncidentParms p, bool enemy, bool aid, bool trade, bool orbital, bool commit)
        {
            if (p == null || (!(p.target is Map) && !(enemy && p.target is Caravan)) ||
                Find.FactionManager == null || Faction.OfPlayer == null) return false;
            int preferred = Nation(p.faction);
            if (enemy && !aid && !trade)
            {
                Faction bandits = Get(P.MixedBandits);
                if (bandits != null && !bandits.defeated && !bandits.deactivated && bandits.HostileTo(Faction.OfPlayer))
                {
                    bool hostileNation = false;
                    foreach (string id in P.Nations)
                    {
                        Faction nation = Get(P.Prefix + id);
                        if (Nation(nation) >= 0 && nation.HostileTo(Faction.OfPlayer)) { hostileNation = true; break; }
                    }
                    if (!hostileNation || (preferred < 0 && commit && Rand.Chance(0.45f)))
                    {
                        if (commit) p.faction = bandits;
                        return true;
                    }
                }
            }
            int start = preferred >= 0 ? preferred : (commit ? Rand.Range(0, 6) : 0);
            for (int n = 0; n < (preferred >= 0 ? 1 : 6); n++)
            {
                int index = (start + n) % 6;
                Faction f = Get(P.Prefix + P.Nations[index]);
                if (Nation(f) < 0 || !P.Eligible(enemy, aid, f.HostileTo(Faction.OfPlayer),
                    f.PlayerRelationKind == FactionRelationKind.Ally)) continue;
                TraderKindDef kind = null;
                if (trade)
                {
                    kind = DefDatabase<TraderKindDef>.GetNamedSilentFail(P.Trader(index, orbital));
                    if (kind == null || kind.faction != f.def || kind.orbital != orbital) continue;
                }
                if (commit)
                {
                    p.faction = f;
                    if (trade) p.traderKind = kind;
                }
                return true;
            }
            return false;
        }

        internal static bool Wave(IncidentParms p, bool commit)
        {
            Map map = p == null ? null : p.target as Map;
            Faction swarm = Get(P.Swarm);
            if (map == null || swarm == null || !map.Tile.Valid || swarm.defeated || swarm.deactivated) return false;
            if (!commit) return true;
            float points = p.points;
            if (!(points > 0) || Single.IsInfinity(points)) points = StorytellerUtility.DefaultThreatPointsNow(map);
            int budget = Math.Max(50, Math.Min(10000, (int)points));
            SwarmRaidPlan plan = ReductionSwarmRaidPatternModel.Plan(budget, SwarmRaidArrival.EdgeWalkIn);
            var formation = RimWorld17SwarmEightUnitSpawnerAdapter.Formation(plan);
            List<string> units = RimWorld17SwarmEightUnitSpawnerAdapter.Plan(formation);
            foreach (string unit in units)
                if (DefDatabase<PawnKindDef>.GetNamedSilentFail("INH_Swarm_" + unit) == null) return false;
            List<Pawn> pawns = RimWorld17SwarmEightUnitSpawnerAdapter.Spawn(map, swarm, formation);
            if (pawns.Count == 0) return false;
            p.faction = swarm;
            LordMaker.MakeNewLord(swarm, new LordJob_AssaultColony(swarm, false, false, false, false, false), map, pawns);
            if (!p.silent && Find.LetterStack != null)
                Find.LetterStack.ReceiveLetter(new TaggedString(Ja ? "還元群の襲撃" : "Reduction swarm raid"),
                    new TaggedString(Ja ? "還元群が迫っています。防衛に備えてください。" : "The reduction swarm is approaching. Prepare your defenses."),
                    LetterDefOf.ThreatBig, new LookTargets(pawns));
            return true;
        }

        // Called only after the quest board has committed its delivery receipt.
        public static void OnDelivery(string id)
        {
            if (!Active || !ModsConfig.RoyaltyActive || RimWorld17FourDlcHubController.Current == null) return;
            foreach (string country in P.Nations)
                if (id == "INH_Quest_" + country)
                {
                    try
                    {
                        string result = RimWorld17FourDlcHubController.Current.GrantNextCulturalTitle(country.ToLowerInvariant());
                        Messages.Message(result, MessageTypeDefOf.NeutralEvent, false);
                    }
                    catch (Exception ex) { Log.Warning("[Inheritance] Commission settled. Office review failed: " + ex.Message); }
                    return;
                }
        }
    }

    public sealed class WorldGenStep_SixNationRoster : WorldGenStep_Factions
    {
        public override void GenerateFresh(string seed, PlanetLayer layer)
        {
            RimWorld.Planet.World w = Current.CreatingWorld;
            if (w == null || Scribe.mode != LoadSaveMode.Inactive)
            {
                if (w != null) base.GenerateFresh(seed, layer);
                return;
            }
            Bridge bridge = w.GetComponent<Bridge>();
            if (bridge == null)
            {
                Log.ErrorOnce("[Inheritance] Missing roster component.", 1103112);
                base.GenerateFresh(seed, layer);
                return;
            }
            bridge.Generate(layer);
        }
    }

    public sealed class SixNationCaravan : IncidentWorker_TraderCaravanArrival
    {
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            return (!Bridge.Active || Bridge.Select(p, false, false, true, false, true)) && base.TryExecuteWorker(p);
        }
    }
    public sealed class SixNationOrbital : IncidentWorker_OrbitalTraderArrival
    {
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            return (!Bridge.Active || Bridge.Select(p, false, false, true, true, true)) && base.TryExecuteWorker(p);
        }
    }
    public sealed class SixNationVisit : IncidentWorker_VisitorGroup
    {
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            return (!Bridge.Active || Bridge.Select(p, false, false, false, false, true)) && base.TryExecuteWorker(p);
        }
    }
    public sealed class SixNationAid : IncidentWorker_RaidFriendly
    {
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            return (!Bridge.Active || Bridge.Select(p, false, true, false, false, true)) && base.TryExecuteWorker(p);
        }
    }
    public sealed class SixNationAttack : IncidentWorker_RaidEnemy
    {
        protected override bool CanFireNowSub(IncidentParms p)
        {
            return Bridge.Active ? Bridge.Select(p, true, false, false, false, false) || Bridge.Wave(p, false) : base.CanFireNowSub(p);
        }
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            if (!Bridge.Active) return base.TryExecuteWorker(p);
            if (p.faction != null && Bridge.Nation(p.faction) < 0 && p.faction != Bridge.Get(P.MixedBandits)) return Bridge.Wave(p, true);
            if (p.faction == null && Rand.Chance(0.35f)) return Bridge.Wave(p, true);
            if (!Bridge.Select(p, true, false, false, false, true)) return Bridge.Wave(p, true);
            return base.TryExecuteWorker(p);
        }
    }
    public sealed class SixNationTravel : IncidentWorker_TravelerGroup
    {
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            return (!Bridge.Active || Bridge.Select(p, false, false, false, false, true)) && base.TryExecuteWorker(p);
        }
    }

    public sealed class SixNationAmbush : IncidentWorker_Ambush_EnemyFaction
    {
        protected override List<Pawn> GeneratePawns(IncidentParms p)
        {
            if (!Bridge.Active) return base.GeneratePawns(p);
            if (!Bridge.Select(p, true, false, false, false, true)) p.faction = Bridge.Get(P.Swarm);
            if (p.faction == null) return new List<Pawn>();
            PawnGroupMakerParms group = IncidentParmsUtility.GetDefaultPawnGroupMakerParms(PawnGroupKindDefOf.Combat, p);
            group.generateFightersOnly = true;
            group.dontUseSingleUseRocketLaunchers = true;
            return new List<Pawn>(PawnGroupMakerUtility.GeneratePawns(group));
        }
    }

    // Keep native worker ancestry for casts, drill prerequisites and old worlds.
    public sealed class SwarmInfestation : IncidentWorker_Infestation
    {
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            return Bridge.Active ? Bridge.Wave(p, true) : base.TryExecuteWorker(p);
        }
    }
    public sealed class SwarmDrill : IncidentWorker_DeepDrillInfestation
    {
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            return Bridge.Active ? Bridge.Wave(p, true) : base.TryExecuteWorker(p);
        }
    }
    public sealed class SwarmShip : IncidentWorker_CrashedShipPart
    {
        protected override bool CanFireNowSub(IncidentParms p)
        {
            return Bridge.Active ? Bridge.Wave(p, false) : base.CanFireNowSub(p);
        }
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            return Bridge.Active ? Bridge.Wave(p, true) : base.TryExecuteWorker(p);
        }
    }
    public sealed class SwarmCluster : IncidentWorker_MechCluster
    {
        protected override bool CanFireNowSub(IncidentParms p)
        {
            return Bridge.Active ? Bridge.Wave(p, false) : base.CanFireNowSub(p);
        }
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            return Bridge.Active ? Bridge.Wave(p, true) : base.TryExecuteWorker(p);
        }
    }
    public sealed class SwarmWaste : IncidentWorker_WastepackInfestation
    {
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            return Bridge.Active ? Bridge.Wave(p, true) : base.TryExecuteWorker(p);
        }
    }
    public sealed class SwarmJelly : IncidentWorker_InsectJelly
    {
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            return Bridge.Active ? Bridge.Wave(p, true) : base.TryExecuteWorker(p);
        }
    }
    public sealed class SwarmProblem : IncidentWorker_GiveQuest_Map
    {
        protected override bool CanFireNowSub(IncidentParms p)
        {
            return Bridge.Active ? Bridge.Wave(p, false) : base.CanFireNowSub(p);
        }
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            return Bridge.Active ? Bridge.Wave(p, true) : base.TryExecuteWorker(p);
        }
    }
    public sealed class SixNationCommissionLetter : ChoiceLetter
    {
        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                DiaOption board = new DiaOption(Bridge.Ja ? "文化依頼を確認する" : "Review cultural requests");
                board.action = delegate
                {
                    Find.WindowStack.Add(new RimWorld17CulturalQuestBoardWindow());
                    Find.LetterStack.RemoveLetter(this);
                };
                board.resolveTree = true;
                yield return board;
                yield return Option_Close;
            }
        }
        internal static bool Offer(bool send)
        {
            LetterDef letter = DefDatabase<LetterDef>.GetNamedSilentFail("INH_SixNationCommission");
            if (letter == null || Find.LetterStack == null || RimWorld17CulturalQuestBoardController.Current == null) return false;
            foreach (Letter pending in Find.LetterStack.LettersListForReading)
                if (pending is SixNationCommissionLetter) return false;
            bool available = false;
            foreach (string country in P.Nations)
            {
                ActiveCulturalQuestState state = RimWorld17CulturalQuestBoardController.Current.FindState("INH_Quest_" + country);
                if (state == null || !state.completed) { available = true; break; }
            }
            if (!available || !send) return available;
            bool royal = ModsConfig.RoyaltyActive;
            string title = Bridge.Ja ? "六か国からの依頼" : "Requests from the six nations";
            string text = Bridge.Ja ? "各国が物資の納入を求めています。依頼ごとに必要な品と期限を確認できます。"
                : "The six nations need supplies. Review the goods and deadline for each request.";
            if (royal) text += Bridge.Ja ? "依頼を果たして信頼を得ると、その国の官位に就く道が開けます。"
                : "Earn trust through deliveries to qualify for office in the commissioning nation.";
            Find.LetterStack.ReceiveLetter(LetterMaker.MakeLetter(new TaggedString(title), new TaggedString(text), letter));
            return true;
        }
    }
    public sealed class SixNationCommission : IncidentWorker_GiveQuest
    {
        protected override bool CanFireNowSub(IncidentParms p)
        {
            return Bridge.Active ? SixNationCommissionLetter.Offer(false) : base.CanFireNowSub(p);
        }
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            return Bridge.Active ? SixNationCommissionLetter.Offer(true) : base.TryExecuteWorker(p);
        }
    }
    public sealed class SixNationTribute : IncidentWorker_CaravanArrivalTributeCollector
    {
        protected override bool CanFireNowSub(IncidentParms p)
        {
            return Bridge.Active ? SixNationCommissionLetter.Offer(false) : base.CanFireNowSub(p);
        }
        protected override bool TryExecuteWorker(IncidentParms p)
        {
            return Bridge.Active ? SixNationCommissionLetter.Offer(true) : base.TryExecuteWorker(p);
        }
    }
}
