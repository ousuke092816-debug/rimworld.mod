using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI.Group;
using Bridge = Inheritance.World.RimWorld17VanillaFactionReplacementBridge;
using Kind = Inheritance.World.TheaterPartyKind;
using Overlay = Inheritance.World.RimWorld17WorldTerritoryOverlay;
using Party = Inheritance.World.TheaterPartyRecord;

namespace Inheritance.World
{
    public sealed class RimWorld17LiveWarTheaterComponent : WorldComponent
    {
        private const int Swarm = 6, Bandits = 7;
        private const int StepTicks = 250, DayTicks = 60000, DispatchTicks = 15000;
        private static readonly string[] RoleJa = { "戦団", "商隊", "斥候", "援軍", "侵攻隊", "使節団", "襲撃隊" };
        private static readonly string[] RoleEn = { "warband", "traders", "scouts", "relief force", "column", "envoys", "raiders" };
        private readonly List<PlanetTile> neighbors = new List<PlanetTile>(8);
        private LiveWarTheaterModel model;
        private string stateXml = String.Empty;
        public static Action OpenTheaterWindow;

        public RimWorld17LiveWarTheaterComponent(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17LiveWarTheaterComponent Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17LiveWarTheaterComponent>(); }
        }

        public LiveWarTheaterModel Model
        {
            get
            {
                if (model == null) model = new LiveWarTheaterModel();
                return model;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving) stateXml = Model.ToXml();
            Scribe_Values.Look(ref stateXml, "INH_LiveWarTheater_StateV1", String.Empty);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                try { model = LiveWarTheaterModel.FromXml(stateXml); }
                catch (Exception ex)
                {
                    if (!(ex is XmlException || ex is FormatException || ex is OverflowException)) throw;
                    Log.Warning("[Inheritance] Invalid live war theater data. Starting with an empty theater. " + ex.Message);
                    model = new LiveWarTheaterModel();
                }
            }
        }

        private static int Day { get { return Find.TickManager.TicksGame / DayTicks; } }
        private static bool Japanese { get { return ReviewedContent.Japanese; } }
        private static InheritanceCampaignFacade Campaign { get { return RimWorld17ExchangeWorld11.Campaign; } }
        private static bool Nation(int n) { return n >= 0 && n < 6; }
        private static PlanetTile Surface(int id) { return new PlanetTile(id, 0); }
        private static bool Valid(int id)
        {
            return id >= 0 && Find.WorldGrid != null && Find.WorldGrid.Surface != null && id < Find.WorldGrid.Surface.TilesCount;
        }

        private static bool OnSurface(WorldObject obj)
        {
            return obj != null && obj.Spawned && obj.Tile.Valid && obj.Tile == Surface(obj.Tile.tileId);
        }

        private static string Name(int n, bool ja)
        {
            if (n == Swarm) return ja ? "還元群" : "Reduction Swarm";
            if (n == Bandits) return ja ? "混成山賊" : "Mixed Bandits";
            if (!Nation(n)) return ja ? "開拓地" : "Colony";
            return ja ? Nations11.Names[n] : Nations11.Pascal(n);
        }

        private static string Label(Party p, bool ja) { return ja ? p.LabelJa : p.LabelEn; }

        private static Faction FactionFor(int n)
        {
            if (Find.FactionManager == null) return null;
            if (Nation(n))
                return Available(RimWorld17TerritoryGovernanceAndIndependenceController.NationFaction(Nations11.Keys[n]));
            if (n == Swarm) return Available(Bridge.Get("INH_ReductionSwarm"));
            if (n != Bandits) return null;
            return Available(Bridge.Get("INH_Faction_MixedBandits")) ?? Available(Bridge.Get("Pirate")) ??
                Available(Faction.OfAncientsHostile);
        }

        private static Faction Available(Faction faction)
        {
            return faction == null || faction.IsPlayer || faction.defeated || faction.deactivated ? null : faction;
        }

        private static bool HasCombatGroup(Faction faction)
        {
            if (faction.def.pawnGroupMakers == null) return false;
            foreach (PawnGroupMaker maker in faction.def.pawnGroupMakers)
                if (maker.kindDef == PawnGroupKindDefOf.Combat) return true;
            return false;
        }

        private static int BanditCount(float points)
        {
            return Math.Max(1, (int)(points / Math.Max(1f, PawnKindDefOf.Pirate.combatPower)));
        }

        private static bool Allied(Faction f)
        {
            return f != null && !f.IsPlayer && f.PlayerRelationKind == FactionRelationKind.Ally;
        }

        private static bool Hostile(Faction f)
        {
            return f != null && Faction.OfPlayer != null && f.HostileTo(Faction.OfPlayer);
        }

        private bool Opposed(int a, int b)
        {
            if (a == b) return false;
            if (!Nation(a) || !Nation(b)) return true;
            if (Model.IsCoalitionActive(Day)) return false;
            var campaign = Campaign;
            if (campaign != null)
            {
                var relation = campaign.World.GetRelation(Nations11.Keys[a], Nations11.Keys[b]);
                if (relation.CoalitionCeasefire || relation.Stance == DiplomacyStance.Truce ||
                    relation.Stance == DiplomacyStance.NonAggression || relation.Stance == DiplomacyStance.Allied) return false;
                if (relation.Stance == DiplomacyStance.Hostile) return true;
            }
            Faction left = FactionFor(a), right = FactionFor(b);
            return left != null && right != null && left.HostileTo(right);
        }

        private static bool Home(Settlement s)
        {
            return s.HasMap && s.Map.IsPlayerHome && s.Faction != null && s.Faction.IsPlayer;
        }

        private static CityRank Rank(Settlement s)
        {
            if (Home(s)) return CityRank.Player;
            TerritorySite site;
            var overlay = Overlay.Current;
            if (overlay != null && overlay.TrySite(s.Tile.tileId, out site)) return site.Rank;
            int n, tier;
            if (RimWorld17CityRankIconResolver.TryLocal(s, out n, out tier) ||
                RimWorld17CityRankIconResolver.TryCity(s.def.defName, out n, out tier)) return (CityRank)(tier - 1);
            return CityRank.Frontier;
        }

        private SettlementGarrisonRecord Garrison(Settlement s)
        {
            return Model.GetOrCreateGarrison(s.Tile.tileId, Bridge.Nation(s.Faction), Rank(s), Day);
        }

        private static bool Land(int id)
        {
            if (!Valid(id)) return false;
            Tile t = Find.WorldGrid.Surface[id];
            return t != null && !t.WaterCovered && t.PrimaryBiome != null &&
                !t.PrimaryBiome.impassable && t.hilliness != Hilliness.Impassable;
        }

        private static float Distance(int from, int to)
        {
            return Find.WorldGrid.ApproxDistanceInTiles(Surface(from), Surface(to));
        }

        private static bool Road(int from, int to)
        {
            return Find.WorldGrid.GetRoadDef(Surface(from), Surface(to), true) != null;
        }

        private sealed class PathNode : IComparable<PathNode>
        {
            internal int Tile;
            internal float Cost, Score;
            internal PathNode Previous;
            public int CompareTo(PathNode other)
            {
                int order = Score.CompareTo(other.Score);
                return order == 0 ? Tile.CompareTo(other.Tile) : order;
            }
        }

        // Bounded search on the surface. A waypoint is a real neighbor, never a jump over water.
        public List<int> BuildRouteTiles(int fromTile, int toTile, int maxSteps)
        {
            var result = new List<int>();
            if (fromTile == toTile || maxSteps <= 0 || !Land(fromTile) || !Land(toTile)) return result;
            var open = new SortedSet<PathNode>();
            var costs = new Dictionary<int, float>();
            open.Add(new PathNode { Tile = fromTile });
            costs[fromTile] = 0;
            int budget = 4096;
            while (open.Count > 0 && budget-- > 0)
            {
                PathNode node = open.Min;
                open.Remove(node);
                if (node.Cost > costs[node.Tile]) continue;
                if (node.Tile == toTile)
                {
                    for (; node.Previous != null; node = node.Previous) result.Add(node.Tile);
                    result.Reverse();
                    if (result.Count > maxSteps) result.RemoveRange(maxSteps, result.Count - maxSteps);
                    break;
                }
                neighbors.Clear();
                Find.WorldGrid.GetTileNeighbors(Surface(node.Tile), neighbors);
                foreach (PlanetTile tile in neighbors)
                {
                    int id = tile.tileId;
                    if (!Land(id)) continue;
                    float cost = node.Cost + (Road(node.Tile, id) ? 0.75f : 1f);
                    float old;
                    if (costs.TryGetValue(id, out old) && old <= cost) continue;
                    costs[id] = cost;
                    open.Add(new PathNode { Tile = id, Previous = node,
                        Cost = cost, Score = cost + 1.15f * Distance(id, toTile) });
                }
            }
            return result;
        }

        private int NextStep(Party p)
        {
            neighbors.Clear();
            Find.WorldGrid.GetTileNeighbors(Surface(p.CurrentTile), neighbors);
            int next = -1;
            float best = Single.MaxValue;
            foreach (PlanetTile tile in neighbors)
            {
                int id = tile.tileId;
                if (!Land(id)) continue;
                if (id == p.DestinationTile || (p.RemainingSteps() > 0 && id == p.RouteTiles[p.RouteCursor])) return id;
                float score = Distance(id, p.DestinationTile) - (Road(p.CurrentTile, id) ? 0.3f : 0f);
                if (score < best) { best = score; next = id; }
            }
            return next;
        }

        private bool Advance(Party p)
        {
            if (p.CombatPower <= 0 || !Valid(p.CurrentTile) || !Valid(p.DestinationTile)) return false;
            if (p.CurrentTile == p.DestinationTile) return true;
            if (!Valid(p.NextTile)) p.NextTile = NextStep(p);
            p.SegmentProgress += p.TilesPerDay * (250f / 60000f);
            // A damaged save must never trap the game tick in a non-decreasing float loop.
            if (!(p.SegmentProgress >= 0f && p.SegmentProgress <= Find.WorldGrid.Surface.TilesCount)) return false;
            while (p.SegmentProgress >= 1f)
            {
                if (p.NextTile < 0 || p.NextTile == p.CurrentTile) return false;
                p.SegmentProgress -= 1f;
                p.CurrentTile = p.NextTile;
                if (p.RemainingSteps() > 0 && p.RouteTiles[p.RouteCursor] == p.CurrentTile) p.RouteCursor++;
                if (p.CurrentTile == p.DestinationTile) return true;
                p.NextTile = NextStep(p);
            }
            return p.NextTile >= 0 && (p.RemainingSteps() > 0 || Day - p.CreatedDay <= 60);
        }

        public override void WorldComponentTick()
        {
            if (Find.TickManager == null || Find.WorldObjects == null || Find.WorldGrid == null ||
                Find.TickManager.TicksGame % StepTicks != 0 || Find.WorldGrid.Surface == null) return;
            int tick = Find.TickManager.TicksGame;
            List<Party> parties = Model.Parties;
            for (int i = parties.Count - 1; i >= 0; i--)
                if (!Advance(parties[i])) parties.RemoveAt(i);
            ResolveClashes(tick);
            for (int i = parties.Count - 1; i >= 0; i--)
            {
                Party p = parties[i];
                if (p.CurrentTile != p.DestinationTile) continue;
                parties.RemoveAt(i);
                Settlement city = Find.WorldObjects.SettlementAt(Surface(p.DestinationTile));
                if (city != null) Arrive(p, city, tick);
            }
            if (tick % DispatchTicks == 0 && Day >= 2) Dispatch(tick / DispatchTicks);
        }

        private void ResolveClashes(int tick)
        {
            List<Party> parties = Model.Parties;
            for (int i = 0; i < parties.Count; i++)
            {
                Party a = parties[i];
                for (int j = i + 1; j < parties.Count && a.CombatPower > 0; j++)
                {
                    Party b = parties[j];
                    if (b.CombatPower <= 0 || a.CurrentTile != b.CurrentTile || !Opposed(a.NationIndex, b.NationIndex)) continue;
                    int winner = Model.ResolveFieldClash(a, b, tick ^ a.Id ^ (b.Id * 397));
                    Party win = winner == a.Id ? a : b, loss = winner == a.Id ? b : a;
                    if (Nation(a.NationIndex) && Nation(b.NationIndex)) Model.AddWarExhaustion(a.NationIndex, b.NationIndex, 4, true);
                    Model.AddLog(Japanese ? win.LabelJa + "が野戦で" + loss.LabelJa + "を撃破。" :
                        win.LabelEn + " defeated " + loss.LabelEn + " in the field.");
                }
            }
            parties.RemoveAll(delegate(Party p) { return p.CombatPower <= 0; });
        }

        private static void Letter(Settlement city, string title, string body, LetterDef type)
        {
            if (Find.LetterStack != null)
                Find.LetterStack.ReceiveLetter(new TaggedString(title), new TaggedString(body), type, new LookTargets(city));
        }

        private void Raid(Party p, Settlement city)
        {
            Faction enemy = FactionFor(p.NationIndex);
            if (!Hostile(enemy) || LossMap722.Blocked(city.Map)) return;
            IncidentDef raid = IncidentDefOf.RaidEnemy;
            IncidentParms parms = StorytellerUtility.DefaultParmsNow(raid.category, city.Map);
            parms.points = Mathf.Clamp(p.CombatPower, 300f, 5500f);
            parms.faction = enemy;
            parms.forced = true;
            parms.silent = true;
            parms.raidStrategy = RaidStrategyDefOf.ImmediateAttack;
            parms.raidArrivalMode = PawnsArrivalModeDefOf.EdgeWalkIn;
            // SixNationAttack redirects non-nation factions to a swarm wave. Keep bandits human.
            IncidentWorker worker = raid.Worker;
            if (p.Kind == Kind.BanditRaider && worker is SixNationAttack && Bridge.Active)
                worker = new IncidentWorker_RaidEnemy { def = raid };
            if (p.Kind == Kind.BanditRaider && !HasCombatGroup(enemy))
            {
                parms.pawnKind = PawnKindDefOf.Pirate;
                parms.pawnCount = BanditCount(parms.points);
            }
            bool ja = Japanese;
            if (!worker.TryExecute(parms))
            {
                Model.AddLog(ja ? p.LabelJa + "は襲撃を断念。" : p.LabelEn + " withdrew before the raid.");
                return;
            }
            string text = ja ? p.LabelJa + "が" + city.Label + "を襲撃。戦力 " + p.CombatPower + "。防衛に備えてください。" :
                p.LabelEn + " is attacking " + city.Label + " with " + p.CombatPower + " power. Prepare your defenses.";
            Model.AddLog(text);
            Letter(city, ja ? "開拓地への襲撃" : "Colony under attack", text, LetterDefOf.ThreatBig);
        }

        private void Arrive(Party p, Settlement city, int tick)
        {
            bool home = Home(city);
            if (home && (p.Kind == Kind.Warband || p.Kind == Kind.SwarmColumn || p.Kind == Kind.BanditRaider))
            {
                Raid(p, city);
                return;
            }
            int defender = Bridge.Nation(city.Faction);
            if (!home && !Nation(defender)) return;
            if (p.Kind == Kind.Trader || p.Kind == Kind.ReliefForce)
            {
                if (home ? Hostile(FactionFor(p.NationIndex)) : Opposed(p.NationIndex, defender)) return;
                var g = Garrison(city);
                g.CombatPower = Math.Min(g.MaxPower, g.CombatPower + (p.Kind == Kind.Trader ? 220 : 400));
                g.LastUpdateDay = Day;
                Model.AddLog(Japanese ? p.LabelJa + "が" + city.Label + "に補給物資を届けました。" :
                    p.LabelEn + " delivered supplies to " + city.Label + ".");
                return;
            }
            if (home || p.Kind == Kind.Scout || p.Kind == Kind.Envoy) return;
            if (p.Kind == Kind.BanditRaider && Rank(city) > CityRank.Regional) return;
            if (p.Kind == Kind.Warband && (!Nation(p.NationIndex) || p.TargetNationIndex != defender ||
                (!p.PlayerRequested && !Opposed(p.NationIndex, defender)) || Model.IsCoalitionActive(Day))) return;
            ResolveAttack(p, city, defender, tick);
        }

        private void ResolveAttack(Party p, Settlement city, int defender, int tick)
        {
            SettlementGarrisonRecord g = Garrison(city);
            int defense = g.CombatPower;
            TheaterSiegeOutcome outcome = LiveWarTheaterModel.ResolveSiege(p.CombatPower, defense, tick ^ p.Id);
            g.CombatPower = outcome.RemainingDefenderPower;
            g.LastUpdateDay = Day;
            bool ja = Japanese;
            if (p.Kind == Kind.SwarmColumn || p.Kind == Kind.BanditRaider)
            {
                string action = p.Kind == Kind.SwarmColumn ? (ja ? "に圧力をかけた" : " put pressure on ") :
                    (ja ? "で小競り合いの後に撤退" : " skirmished and withdrew at ");
                Model.AddLog(ja ? p.LabelJa + "が" + city.Label + action + "。守備力 " + g.CombatPower :
                    p.LabelEn + action + city.Label + ". Garrison " + g.CombatPower);
                return;
            }

            Faction attacker = FactionFor(p.NationIndex);
            bool relevant = p.PlayerRequested || Allied(attacker) || Allied(city.Faction);
            bool capture = outcome.AttackerWon && (Rank(city) != CityRank.Capital || p.CombatPower > defense * 2L) &&
                attacker != null && !attacker.IsPlayer && city.Faction != null && !city.Faction.IsPlayer;
            if (capture)
            {
                // Founding sites read their controller from the campaign journal. Local sites read Faction.
                var campaign = Campaign;
                int founder, tier;
                if (campaign != null && RimWorld17CityRankIconResolver.TryCity(city.def.defName, out founder, out tier))
                {
                    string id = Nations11.Keys[founder] + "-" + tier;
                    string owner = Nations11.Keys[p.NationIndex];
                    if (campaign.World.GetCityController(id, campaign.CurrentTick) != owner)
                        campaign.World.RecordCityCapture("theater-" + tick + "-" + p.Id, id, owner, campaign.CurrentTick);
                }
                city.SetFaction(attacker);
                g.NationIndex = p.NationIndex;
                g.CombatPower = Math.Min(g.MaxPower, outcome.RemainingAttackerPower);
                var overlay = Overlay.Current;
                if (overlay != null) overlay.InvalidateSites();
            }
            Model.AddWarExhaustion(p.NationIndex, defender, outcome.ExhaustionGain, true);
            string report = ja ? p.LabelJa + "が" + city.Label + (capture ? "を占領。" : "の攻略に失敗。") + "守備力 " + g.CombatPower :
                p.LabelEn + (capture ? " captured " : " failed to take ") + city.Label + ". Garrison " + g.CombatPower;
            Model.AddLog(report);
            if (relevant) Letter(city, ja ? "攻城戦の結果" : "Siege report", report, LetterDefOf.NeutralEvent);
        }

        private Party Launch(Kind kind, int nation, int target, int from, int to, int power, float speed, bool requested)
        {
            if (from == to || !Model.CanLaunchParty(nation, kind)) return null;
            List<int> route = BuildRouteTiles(from, to, 1024);
            if (route.Count == 0 || route[route.Count - 1] != to) return null;
            if (kind == Kind.Scout)
            {
                // Patrol the first border crossing instead of entering a foreign town.
                int edge = (route.Count - 1) / 2;
                var overlay = Overlay.Current;
                if (overlay != null)
                    for (int i = 0; i < route.Count; i++)
                    {
                        int owner = overlay.OwnerAt(route[i]);
                        if (!Nation(owner) || owner == nation) continue;
                        edge = Math.Max(0, i - 1);
                        target = owner;
                        break;
                    }
                to = route[edge];
                route.RemoveRange(edge + 1, route.Count - edge - 1);
            }
            Party p = Model.TryLaunchParty(kind, nation, target, from, to, power, speed, requested, Day,
                Name(nation, true) + RoleJa[(int)kind], Name(nation, false) + " " + RoleEn[(int)kind], route);
            if (p != null && kind == Kind.Warband && Nation(target)) Model.AddWarExhaustion(nation, target, 0, true);
            return p;
        }

        private bool Deployed(int nation, Kind kind)
        {
            foreach (Party p in Model.Parties)
                if (p.NationIndex == nation && p.Kind == kind) return true;
            return false;
        }

        private void Dispatch(int turn)
        {
            foreach (SettlementGarrisonRecord g in Model.Garrisons.Values)
            {
                g.CombatPower = Math.Min(g.MaxPower, g.CombatPower + 35);
                g.LastUpdateDay = Day;
            }

            var towns = new List<Settlement>();
            var frontier = new List<Settlement>();
            Settlement home = null;
            foreach (Settlement s in Find.WorldObjects.Settlements)
            {
                if (!OnSurface(s)) continue;
                if (Home(s)) { home = s; continue; }
                if (!Nation(Bridge.Nation(s.Faction))) continue;
                towns.Add(s);
                Garrison(s);
                if (Rank(s) <= CityRank.Regional) frontier.Add(s);
            }
            if (towns.Count == 0) return;

            var rng = new System.Random(turn);
            // Rotate the six nations through all three roles, leaving room for requested forces.
            for (int i = 0; i < 3; i++)
            {
                int n = (turn * 3 + i) % 6;
                Kind kind = (Kind)((turn / 2 + i) % 3);
                if (kind == Kind.Warband && Model.IsCoalitionActive(Day)) continue;
                if (!Model.CanLaunchParty(n, kind) || Deployed(n, kind)) continue;
                Settlement source = null;
                int seen = 0;
                foreach (Settlement s in towns)
                    if (Bridge.Nation(s.Faction) == n && (kind != Kind.Warband || Garrison(s).CombatPower >= 600) &&
                        rng.Next(++seen) == 0) source = s;
                if (source == null) continue;
                Settlement target = NearestDestination(source, n, kind, towns);
                if (kind == Kind.Warband && turn % 28 == 0 && home != null && Hostile(source.Faction)) target = home;
                if (target == null) continue;
                int power = kind == Kind.Warband ? Math.Min(2100, Garrison(source).CombatPower) :
                    kind == Kind.Trader ? rng.Next(300, 601) : rng.Next(220, 451);
                Launch(kind, n, Bridge.Nation(target.Faction), source.Tile.tileId, target.Tile.tileId,
                    power, kind == Kind.Scout ? 24f : kind == Kind.Trader ? 14f : 18f, false);
            }
            if (turn % 2 == 0 && frontier.Count > 0)
                DispatchRaiders(Bandits, Kind.BanditRaider, turn % 28 == 8 && Day > 5 && home != null ?
                    home : frontier[rng.Next(frontier.Count)], rng);
            var defense = RimWorld17CityDefenseAndLiberationController.Current;
            bool siege = defense != null && defense.ActiveSieges != null && defense.ActiveSieges.Count > 0;
            if ((Day > 10 || siege) && turn % 2 == 0)
                DispatchRaiders(Swarm, Kind.SwarmColumn, turn % 28 == 16 && Day > 10 && home != null ?
                    home : towns[rng.Next(towns.Count)], rng);
        }

        private Settlement NearestDestination(Settlement source, int nation, Kind kind, List<Settlement> towns)
        {
            Settlement target = null;
            float best = Single.MaxValue;
            bool[] allowed = new bool[6];
            for (int n = 0; n < 6; n++)
                allowed[n] = n != nation && (kind == Kind.Scout || Opposed(nation, n) == (kind == Kind.Warband));
            foreach (Settlement s in towns)
            {
                if (!allowed[Bridge.Nation(s.Faction)]) continue;
                float distance = Find.WorldGrid.ApproxDistanceInTiles(source.Tile, s.Tile);
                if (distance < best) { best = distance; target = s; }
            }
            return target;
        }

        private void DispatchRaiders(int nation, Kind kind, Settlement target, System.Random rng)
        {
            if (!Model.CanLaunchParty(nation, kind)) return;
            // Walk outward from the target so even a coastal outpost has a reachable land approach.
            int to = target.Tile.tileId, from = to;
            int length = rng.Next(16, 33);
            for (int i = 0; i < length; i++)
            {
                neighbors.Clear();
                Find.WorldGrid.GetTileNeighbors(Surface(from), neighbors);
                int next = -1;
                float best = -1f;
                foreach (PlanetTile tile in neighbors)
                {
                    int id = tile.tileId;
                    if (!Land(id) || Distance(id, to) <= Distance(from, to)) continue;
                    float score = (float)rng.NextDouble() + (kind == Kind.BanditRaider && Road(from, id) ? 2f : 0f);
                    if (score > best) { best = score; next = id; }
                }
                if (next < 0) break;
                from = next;
            }
            if (from == to) return;
            Launch(kind, nation, Bridge.Nation(target.Faction), from, to,
                kind == Kind.BanditRaider ? rng.Next(340, 701) : rng.Next(800, 1601), 16f, false);
        }

        public bool TryCallToArms(int allyNationIndex, Settlement target, bool ja, out string msg)
        {
            msg = ja ? "同盟国と派遣先を確認してください。" : "Select an ally and a valid destination.";
            if (!Nation(allyNationIndex) || !OnSurface(target) || Find.TickManager == null || Find.WorldObjects == null) return false;
            Faction ally = FactionFor(allyNationIndex);
            if (!Allied(ally)) return false;
            int rival = Bridge.Nation(target.Faction);
            if (!Home(target) && !Nation(rival)) return false;
            bool attack = !Home(target) && rival != allyNationIndex && Hostile(target.Faction);
            if (attack && (Model.IsCoalitionActive(Day) || !Opposed(allyNationIndex, rival)))
            {
                msg = ja ? "同盟国はこの国と交戦していません。" : "Your ally is not at war with that nation.";
                return false;
            }
            if (!attack && Nation(rival) && Opposed(allyNationIndex, rival)) return false;
            Kind kind = attack ? Kind.Warband : Kind.ReliefForce;
            msg = ja ? "派遣可能な部隊か陸路がありません。" : "No available force or land route.";
            if (!Model.CanLaunchParty(allyNationIndex, kind)) return false;
            Settlement origin = null;
            float best = Single.MaxValue;
            foreach (Settlement s in Find.WorldObjects.Settlements)
            {
                if (s == target || !OnSurface(s) || s.Faction != ally || Garrison(s).CombatPower < 600) continue;
                float distance = Find.WorldGrid.ApproxDistanceInTiles(s.Tile, target.Tile);
                if (distance < best) { best = distance; origin = s; }
            }
            if (origin == null) return false;
            Party p = Launch(kind, allyNationIndex, rival, origin.Tile.tileId, target.Tile.tileId,
                Math.Min(2000, Garrison(origin).CombatPower), 20f, true);
            if (p == null) return false;
            msg = ja ? p.LabelJa + "が" + target.Label + "へ出発しました。" : p.LabelEn + " dispatched to " + target.Label + ".";
            Model.AddLog(msg);
            return true;
        }

        public bool TryMediateCeasefire(int nationA, int nationB, bool ja, out string msg)
        {
            msg = ja ? "交戦中の二国を選んでください。" : "Select two nations at war.";
            if (!Nation(nationA) || !Nation(nationB) || nationA == nationB || Find.TickManager == null) return false;
            bool war = Opposed(nationA, nationB);
            foreach (WarExhaustionRecord pair in Model.ExhaustionPairs)
                if (pair.NationA == Math.Min(nationA, nationB) && pair.NationB == Math.Max(nationA, nationB) && pair.ActiveWar)
                    war = true;
            if (!war) return false;
            var campaign = Campaign;
            if (campaign != null)
            {
                string a = Nations11.Keys[nationA], b = Nations11.Keys[nationB];
                var rel = campaign.World.GetRelation(a, b);
                if (rel.Stance != DiplomacyStance.Allied && rel.Stance != DiplomacyStance.NonAggression &&
                    rel.Stance != DiplomacyStance.Truce)
                    campaign.World.ChangeDiplomacy("theater-truce-" + a + "-" + b + "-" + Find.TickManager.TicksGame,
                        a, b, DiplomacyStance.Truce, 0, 10L * DayTicks, campaign.CurrentTick);
            }
            int recalled = Model.MediateCeasefire(nationA, nationB);
            msg = ja ? Name(nationA, true) + "と" + Name(nationB, true) + "の停戦が成立。帰還する戦団 " + recalled :
                Name(nationA, false) + " and " + Name(nationB, false) + " agreed to a ceasefire. Warbands recalled " + recalled;
            Model.AddLog(msg);
            return true;
        }

        public bool TryCallAntiSwarmCoalition(bool ja, out string msg)
        {
            msg = ja ? "対還元群連合はすでに活動中です。" : "The anti-swarm coalition is already active.";
            if (Find.TickManager == null || Model.IsCoalitionActive(Day)) return false;
            int recalled = Model.ActivateCoalitionTruce(Day, 10);
            msg = ja ? "対還元群連合が発足。六国は10日間休戦します。帰還する戦団 " + recalled :
                "The six nations agreed to a 10-day truce against the Reduction Swarm. Warbands recalled " + recalled;
            Model.AddLog(msg);
            return true;
        }

        private static bool Nearby(Caravan caravan, Party p)
        {
            return OnSurface(caravan) && caravan.IsPlayerControlled && Valid(p.CurrentTile) &&
                Find.WorldGrid.ApproxDistanceInTiles(caravan.Tile, Surface(p.CurrentTile)) <= 5f;
        }

        private static bool Interceptable(Party p, Faction f)
        {
            return (p.Kind == Kind.Warband || p.Kind == Kind.SwarmColumn || p.Kind == Kind.BanditRaider) && Hostile(f);
        }

        public bool TryInterceptPartyWithCaravan(int partyId, Caravan caravan, bool ja, out string msg)
        {
            msg = ja ? "迎撃可能な敵部隊が5タイル以内にいません。" : "No hostile force within five tiles.";
            Party p = Model.Parties.Find(delegate(Party item) { return item.Id == partyId; });
            if (p == null || !Nearby(caravan, p)) return false;
            Faction enemy = FactionFor(p.NationIndex);
            if (!Interceptable(p, enemy)) return false;
            if (!CaravanIncidentUtility.CanFireIncidentWhichWantsToGenerateMapAt(caravan.Tile))
            {
                msg = ja ? "この場所では野戦を開始できません。" : "A battle map cannot be created here.";
                return false;
            }
            // Match the native caravan encounter sequence. Only consume the marker once a map exists.
            LongEventHandler.QueueLongEvent(delegate {
                if (Current != this || !Model.Parties.Contains(p) || !Nearby(caravan, p) || !Hostile(enemy) ||
                    !CaravanIncidentUtility.CanFireIncidentWhichWantsToGenerateMapAt(caravan.Tile)) return;
                var group = new PawnGroupMakerParms { faction = enemy, tile = caravan.Tile,
                    points = Mathf.Clamp(p.CombatPower, 300f, 5500f), groupKind = PawnGroupKindDefOf.Combat,
                    raidStrategy = RaidStrategyDefOf.ImmediateAttack, generateFightersOnly = true };
                var attackers = new List<Pawn>();
                if (HasCombatGroup(enemy))
                    attackers.AddRange(PawnGroupMakerUtility.GeneratePawns(group, false));
                if (attackers.Count == 0 && p.Kind == Kind.BanditRaider)
                    for (int i = 0; i < BanditCount(group.points); i++)
                        attackers.Add(PawnGenerator.GeneratePawn(PawnKindDefOf.Pirate, enemy, caravan.Tile));
                if (attackers.Count == 0)
                {
                    Messages.Message(ja ? "敵部隊を発見できませんでした。" : "The enemy force could not be located.",
                        MessageTypeDefOf.RejectInput, false);
                    return;
                }
                Map map = CaravanIncidentUtility.SetupCaravanAttackMap(caravan, attackers, true);
                if (map == null) return;
                Model.Parties.Remove(p);
                LordMaker.MakeNewLord(enemy, new LordJob_AssaultColony(enemy, false, true, false, false, false), map, attackers);
                Find.TickManager.Notify_GeneratedPotentiallyHostileMap();
                CameraJumper.TryJump(attackers[0]);
                Model.AddLog(ja ? p.LabelJa + "を迎撃。野戦開始。" : "Intercepted " + p.LabelEn + " in the field.");
            }, "GeneratingMap", false, null);
            msg = ja ? p.LabelJa + "の迎撃に向かいます。" : "Moving to intercept " + p.LabelEn + ".";
            return true;
        }

        // Check every stack first. Place the complete reward before committing any silver debit.
        private static bool Exchange(Caravan caravan, int price, ThingDef reward, int count)
        {
            var silver = new List<Thing>();
            int total = 0;
            foreach (Pawn pawn in caravan.PawnsListForReading)
            {
                if (pawn.inventory == null) continue;
                foreach (Thing stack in pawn.inventory.innerContainer)
                {
                    if (stack.def != ThingDefOf.Silver) continue;
                    silver.Add(stack);
                    total += stack.stackCount;
                }
            }
            if (total < price) return false;
            if (reward != null)
            {
                Thing goods = ThingMaker.MakeThing(reward);
                goods.stackCount = count;
                bool placed = false;
                foreach (Pawn pawn in caravan.PawnsListForReading)
                    if (pawn.inventory != null && pawn.inventory.innerContainer.TryAdd(goods, false))
                    {
                        placed = true;
                        break;
                    }
                if (!placed) { goods.Destroy(); return false; }
            }
            foreach (Thing stack in silver)
            {
                if (price == 0) break;
                int debit = Math.Min(price, stack.stackCount);
                stack.SplitOff(debit).Destroy();
                price -= debit;
            }
            caravan.RecacheInventory();
            return true;
        }

        private void TradeOrSupply(Party p, Caravan caravan, bool raid, bool ja)
        {
            Faction f = FactionFor(p.NationIndex);
            bool supply = p.Kind == Kind.ReliefForce || p.Kind == Kind.Warband;
            if (!Model.Parties.Contains(p) || !Nearby(caravan, p) || f == null || raid != Hostile(f) ||
                (supply && !Allied(f)) || (!supply && p.Kind != Kind.Trader))
            {
                Messages.Message(ja ? "状況が変わりました。" : "This action is no longer available.", MessageTypeDefOf.RejectInput, false);
                return;
            }
            int loot = raid ? new System.Random(p.Id).Next(120, 241) : 0;
            int cost = supply ? 120 : raid ? 0 : 60;
            ThingDef goods = supply ? null : raid ? ThingDefOf.Silver : ThingDefOf.MealSurvivalPack;
            if (!Exchange(caravan, cost, goods, raid ? loot : 4))
            {
                Messages.Message(ja ? "銀または積載場所が不足しています。" : "Insufficient silver or inventory space.",
                    MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (supply) p.CombatPower += 350;
            else Model.Parties.Remove(p);
            f.TryAffectGoodwillWith(Faction.OfPlayer, supply ? 6 : raid ? -10 : 3, false, false);
            string result = supply ? (ja ? "補給完了。戦力 +350、友好度 +6" : "Supplied. Power +350, goodwill +6") :
                raid ? (ja ? "通商破壊。銀 +" + loot + "、友好度 -10" : "Convoy raided. Silver +" + loot + ", goodwill -10") :
                (ja ? "交易成立。非常用食品 +4、友好度 +3" : "Trade complete. Packaged survival meals +4, goodwill +3");
            Model.AddLog(Label(p, ja) + "  " + result);
            Messages.Message(result, MessageTypeDefOf.NeutralEvent, false);
        }

        private void OpenMenu(Party p, bool ja)
        {
            var options = new List<FloatMenuOption>();
            options.Add(new FloatMenuOption(ja ? "戦略・戦争外交画面を開く" : "Open strategic war diplomacy", OpenTheaterWindow));
            Faction f = FactionFor(p.NationIndex);
            foreach (Caravan item in Find.WorldObjects.Caravans)
            {
                Caravan caravan = item;
                if (!Nearby(caravan, p) || f == null) continue;
                string suffix = "  " + caravan.Label;
                if (Interceptable(p, f))
                {
                    options.Add(new FloatMenuOption((ja ? "キャラバンで迎撃する（野戦）" : "Intercept with caravan (field battle)") + suffix,
                        delegate {
                            string message;
                            bool ok = TryInterceptPartyWithCaravan(p.Id, caravan, ja, out message);
                            Messages.Message(message, ok ? MessageTypeDefOf.NeutralEvent : MessageTypeDefOf.RejectInput, false);
                        }));
                }
                else if (p.Kind == Kind.Trader)
                {
                    bool raid = Hostile(f);
                    string title = raid ? (ja ? "敵商隊を通商破壊" : "Raid supply convoy") :
                        (ja ? "路上で交易・物資交換（60銀で非常用食品4食）" : "Road trade (60 silver for 4 survival meals)");
                    options.Add(new FloatMenuOption(title + suffix, delegate { TradeOrSupply(p, caravan, raid, ja); }));
                }
                else if ((p.Kind == Kind.Warband || p.Kind == Kind.ReliefForce) && Allied(f))
                    options.Add(new FloatMenuOption((ja ? "味方部隊に補給支援（120銀）" : "Supply allied unit (120 silver)") + suffix,
                        delegate { TradeOrSupply(p, caravan, false, ja); }));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static string Tooltip(Party p, bool ja)
        {
            Settlement target = Find.WorldObjects.SettlementAt(Surface(p.DestinationTile));
            string destination = target == null ? p.DestinationTile.ToString(CultureInfo.InvariantCulture) : target.Label;
            string speed = p.TilesPerDay.ToString("0.#", CultureInfo.InvariantCulture);
            return Label(p, ja) + "  #" + p.Id + (p.PlayerRequested ? (ja ? "  要請派遣" : "  Requested") : "") +
                (ja ? "\n戦力 " : "\nPower ") + p.CombatPower + (ja ? "　出発日 " : "   Departed day ") + p.CreatedDay +
                (ja ? "\n出発地 " : "\nOrigin ") + p.OriginTile + (ja ? "　現在地 " : "   Current tile ") + p.CurrentTile +
                (ja ? "\n目的地 " : "\nDestination ") + destination + " (" + Name(p.TargetNationIndex, ja) + ")" +
                (ja ? "\n残り " : "\nRemaining ") + p.RemainingSteps() + (ja ? "タイル　速度 " : " tiles   Speed ") +
                speed + (ja ? "タイル/日\nクリックで行動を選択" : " tiles/day\nClick for actions");
        }

        private static void DrawMarker(Party p, Rect rect, bool ja)
        {
            Color accent = p.NationIndex == Swarm ? new Color32(230, 36, 75, 255) :
                p.NationIndex == Bandits ? new Color32(255, 176, 60, 255) : Overlay.TerritoryColor(p.NationIndex, true, false);
            Color background = p.NationIndex == Swarm ? new Color32(7, 67, 70, 244) :
                p.NationIndex == Bandits ? new Color32(93, 39, 25, 244) : new Color32(16, 24, 37, 238);
            Widgets.DrawBoxSolid(rect, accent);
            Widgets.DrawBoxSolid(rect.ContractedBy(1f), background);
            Widgets.DrawBoxSolid(new Rect(rect.x + 1f, rect.y + 1f, 19f, rect.height - 2f), accent);
            string glyph = (ja ? "戦商斥援還使賊" : "WTSRCEB")[(int)p.Kind].ToString();
            string power = p.CombatPower >= 1000 ? (p.CombatPower / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + "k" :
                p.CombatPower.ToString(CultureInfo.InvariantCulture);
            Widgets.Label(new Rect(rect.x, rect.y, 21f, rect.height), glyph);
            Widgets.Label(new Rect(rect.x + 20f, rect.y, rect.width - 20f, rect.height), power);
        }

        private readonly List<Rect> occupied = new List<Rect>(LiveWarTheaterModel.MaxActiveParties);
        public override void WorldComponentOnGUI()
        {
            if (!WorldRendererUtility.WorldRendered || Find.WorldGrid == null || Find.WorldObjects == null ||
                Find.TickManager == null || model == null || model.Parties.Count == 0) return;
            bool ja = Japanese;
            TextAnchor anchor = Text.Anchor;
            GameFont font = Text.Font;
            Color color = GUI.color;
            occupied.Clear();
            try
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
                float elapsed = (Find.TickManager.TicksGame % StepTicks) / (float)DayTicks;
                foreach (Party p in model.Parties)
                {
                    if (!Valid(p.CurrentTile) || !Valid(p.DestinationTile)) continue;
                    Vector3 from = Find.WorldGrid.GetTileCenter(Surface(p.CurrentTile));
                    Vector3 to = Valid(p.NextTile) ? Find.WorldGrid.GetTileCenter(Surface(p.NextTile)) : from;
                    Vector3 pos = Vector3.Slerp(from, to, Mathf.Clamp01(p.SegmentProgress + elapsed * p.TilesPerDay));
                    if (WorldRendererUtility.HiddenBehindTerrainNow(pos)) continue;
                    Vector2 at = GenWorldUI.WorldToUIPosition(pos);
                    Rect rect = new Rect(at.x - 30f, at.y + 9f, 60f, 23f);
                    for (int i = 0; i < occupied.Count; i++)
                    {
                        if (!occupied[i].Overlaps(rect)) continue;
                        rect.y = occupied[i].yMax + 1f;
                        i = -1;
                    }
                    if (rect.x < 0 || rect.y < 0 || rect.xMax > UI.screenWidth || rect.yMax > UI.screenHeight) continue;
                    occupied.Add(rect);
                    if (Event.current.type == EventType.Repaint) DrawMarker(p, rect, ja);
                    if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, Tooltip(p, ja));
                    if (Widgets.ButtonInvisible(rect)) OpenMenu(p, ja);
                }
            }
            finally
            {
                Text.Anchor = anchor;
                Text.Font = font;
                GUI.color = color;
            }
        }
    }
}
