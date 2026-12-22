using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Rules = Inheritance.World.TerritoryGovernanceState;

namespace Inheritance.World
{
    public sealed class RimWorld17TerritoryGovernanceAndIndependenceController : GameComponent
    {
        private string payload;
        private int[] political;
        private int checkedDay = -1;
        public static int SovereignTile()
        {
            var instance = Instance;
            if (instance == null || instance.State == null || !instance.State.Founded) return -1;
            Map home = instance.Home();
            if (home == null || !home.Tile.Valid || home.Tile != new PlanetTile(home.Tile.tileId, 0)) return -1;
            return home.Tile.tileId;
        }
        public static bool Covered(string nation)
        {
            return Active && Instance.State.Bound && Instance.State.Patron == nation && !Instance.State.Owes(Day);
        }
        public Rules State { get; private set; }
        public RimWorld17TerritoryGovernanceAndIndependenceController(Game game) { }
        public static RimWorld17TerritoryGovernanceAndIndependenceController Instance
        {
            get { return Current.Game == null ? null : Current.Game.GetComponent<RimWorld17TerritoryGovernanceAndIndependenceController>(); }
        }
        public static bool Active { get { return Instance != null && Instance.State != null; } }
        public static int Tick { get { return Find.TickManager == null ? 0 : Find.TickManager.TicksGame; } }
        public static int Day { get { return Tick / Rules.DayTicks; } }
        private bool guideSeen = true;
        public bool GuideSeen { get { return guideSeen; } }
        public override void StartedNewGame()
        {
            guideSeen = false;
            State = new Rules();
            checkedDay = -1;
            RefreshBorders();
        }
        public override void LoadedGame()
        {
            if (State != null) RefreshBorders();
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref guideSeen, "inhGuideSeen11H", true);
            if (Scribe.mode == LoadSaveMode.Saving && State != null) payload = State.Save();
            Scribe_Values.Look(ref payload, "INH_11B_Affiliation", null);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                State = Rules.Load(payload);
                if (State == null && !String.IsNullOrEmpty(payload))
                    Log.Warning("[Inheritance] 未対応の所属記録を保持し、統治処理を停止しました。");
            }
        }

        public static void SetPoliticalMap(int[] values)
        {
            var instance = Instance;
            if (instance == null) return;
            instance.political = values;
            instance.checkedDay = -1;
        }
        public static string Label(string id)
        {
            return Rules.Nation(id) ? CanonicalCultureNames.Get(id, true) : "無所属";
        }
        public static Faction NationFaction(string key)
        {
            if (key == null || Find.FactionManager == null) return null;
            int n = Array.IndexOf(Rules.Nations, key.ToLowerInvariant());
            if (n < 0) return null;
            var def = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_" + RimWorld17SixNationOfficeAndHonorController.Nations[n]);
            var f = def == null ? null : Find.FactionManager.FirstFactionOfDef(def);
            return f == null || f.IsPlayer || f.defeated ? null : f;
        }
        public static bool ReadGoodwill(string key, out int value)
        {
            Faction f = NationFaction(key);
            value = 0;
            if (f == null || Faction.OfPlayer == null) return false;
            value = f.GoodwillWith(Faction.OfPlayer);
            return true;
        }
        public static void Adjust(string key, int delta)
        {
            Faction f = NationFaction(key);
            if (f == null || Faction.OfPlayer == null) throw new InvalidOperationException("外交相手が見つかりません。");
            f.TryAffectGoodwillWith(Faction.OfPlayer, delta, false, false);
        }
        public static bool MayServe(string nation)
        {
            return !Active || Instance.State.CanServe(nation, Tick);
        }
        public static int Office(Pawn pawn, string nation)
        {
            var offices = RimWorld17SixNationOfficeAndHonorController.Current;
            if (pawn == null || pawn.Dead || pawn.Faction != Faction.OfPlayer || offices == null || !MayServe(nation)) return 0;
            int index = Array.IndexOf(Rules.Nations, nation.ToLowerInvariant());
            return index < 0 ? 0 : offices.GetRecord(pawn, RimWorld17SixNationOfficeAndHonorController.Nations[index]).rank;
        }
        private Map Home()
        {
            if (State.Home < 0) return Find.AnyPlayerHomeMap;
            foreach (Map map in Find.Maps)
                if (map.uniqueID == State.Home && map.IsPlayerHome) return map;
            return null;
        }
        private bool Locate(Map home)
        {
            if (State.Founded || State.Phase == Sovereignty.War) return true;
            if (home == null || !home.Tile.Valid || political == null || Find.World == null) return false;
            int tile = home.Tile.tileId;
            var surface = Find.World.grid.Surface;
            if (tile < 0 || tile >= political.Length || tile >= surface.TilesCount || home.Tile != new PlanetTile(tile, 0)) return false;
            int index = political[tile];
            if (index < -1 || index >= Rules.Nations.Length) return false;
            string owner = index < 0 ? "" : Rules.Nations[index];
            string nearest = owner;
            if (index < 0)
            {
                Vector3 center = surface.GetTileCenter(tile).normalized;
                float best = float.MaxValue;
                var host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
                foreach (Settlement city in Find.WorldObjects.Settlements)
                {
                    if (city.def == null || !city.Tile.Valid || city.Tile != new PlanetTile(city.Tile.tileId, 0)) continue;
                    float distance = Vector3.Distance(center, surface.GetTileCenter(city.Tile.tileId).normalized);
                    if (distance > best) continue;
                    foreach (string nation in RimWorld17SixNationOfficeAndHonorController.Nations)
                    {
                        string prefix = "INH_City_" + nation + "_Tier";
                        if (!city.def.defName.StartsWith(prefix, StringComparison.Ordinal)) continue;
                        string id = nation.ToLowerInvariant();
                        if (host != null && host.IsEnabled && !host.IsFaulted && host.Campaign != null)
                            id = host.Campaign.World.GetCityController(id + "-" + city.def.defName.Substring(prefix.Length), host.Campaign.CurrentTick);
                        if (!Rules.Nation(id) || NationFaction(id) == null || (distance == best && String.CompareOrdinal(id, nearest) >= 0)) continue;
                        best = distance; nearest = id;
                    }
                }
            }
            return State.Locate(home.uniqueID, owner, nearest, Day);
        }
        public override void GameComponentUpdate()
        {
            if (State == null || State.Chosen || Current.ProgramState != ProgramState.Playing || Scribe.mode != LoadSaveMode.Inactive ||
                Find.WindowStack == null || Find.World == null || Faction.OfPlayerSilentFail == null) return;
            Map map = Home();
            Settlement settlement = map == null ? null : map.Parent as Settlement;
            if (settlement == null || !settlement.namedByPlayer || !settlement.HasName || !Faction.OfPlayer.HasName) return;
            var stack = Find.WindowStack;
            if (!Rules.Prompt(Faction.OfPlayer.HasName, settlement.HasName,
                stack.IsOpen<Dialog_NamePlayerFactionAndSettlement>() || stack.IsOpen<Dialog_NamePlayerSettlement>() ||
                stack.IsOpen<Dialog_NamePlayerFaction>(), stack.IsOpen<RimWorld17AffiliationChoiceDialog>())) return;
            if (Locate(map)) Open();
        }
        public void Open()
        {
            if (State == null || Find.WindowStack == null || Home() == null || State.Home < 0 ||
                Find.WindowStack.IsOpen<RimWorld17AffiliationChoiceDialog>()) return;
            Find.WindowStack.Add(new RimWorld17AffiliationChoiceDialog(this));
        }
        public bool Commit(string nation, bool join)
        {
            if (!Locate(Home())) return false;
            if (nation != "")
            {
                Faction f = NationFaction(nation);
                if (f == null || f.HostileTo(Faction.OfPlayer)) return false;
            }
            if (join)
            {
                if (!State.Join(nation, Day)) return false;
            }
            else if ((nation != "" && nation != State.Offer) || !State.Choose(nation != "", Day)) return false;
            RefreshBorders();
            if (!join && !guideSeen && Find.WindowStack != null)
            {
                guideSeen = true;
                Find.WindowStack.Add(new FirstStepsWindow());
            }
            return true;
        }
        private bool Spend(string name, int count)
        {
            Map map = Home();
            if (map == null || count <= 0 || Scribe.mode != LoadSaveMode.Inactive) return false;
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
            if (def == null) return false;
            var pieces = new List<Thing>();
            int left = count;
            foreach (Thing item in map.listerThings.ThingsOfDef(def))
            {
                if (!Receipt707.Eligible(map, item, def) || !item.IsInAnyStorage()) continue;
                pieces.Add(item);
                left -= Math.Min(left, item.stackCount);
                if (left == 0) break;
            }
            if (left > 0) return false;
            var held = new List<Thing>();
            left = count;
            try
            {
                foreach (Thing item in pieces)
                {
                    if (!Receipt707.Eligible(map, item, def)) return false;
                    Thing slice = item.SplitOff(Math.Min(left, item.stackCount));
                    if (slice == null) return false;
                    held.Add(slice);
                    left -= slice.stackCount;
                }
                if (left != 0) return false;
                foreach (Thing item in held) item.Destroy(DestroyMode.Vanish);
                return true;
            }
            finally
            {
                foreach (Thing item in held)
                    if (!item.Destroyed && !item.Spawned) GenPlace.TryPlaceThing(item, map.Center, map, ThingPlaceMode.Near);
            }
        }
        public bool Pay()
        {
            if (!State.Pay(Day, Spend)) return false;
            var office = RimWorld17SixNationOfficeAndHonorController.Current;
            if (office != null && State.CanServe(State.Patron, Tick))
            {
                string nation = RimWorld17SixNationOfficeAndHonorController.Nations[Array.IndexOf(Rules.Nations, State.Patron)];
                foreach (Pawn pawn in Home().mapPawns.FreeColonistsSpawned) office.CreditPayment(pawn, nation);
            }
            return true;
        }
        public bool Purchase()
        {
            if (NationFaction(State.Counterparty) == null || !State.Buy(Day, Spend)) return false;
            AnnounceFounding();
            return true;
        }
        public bool Declare()
        {
            if (NationFaction(State.Counterparty) == null || !State.Declare()) return false;
            RefreshBorders();
            Adjust(State.Opponent, -200);
            State.NextAttemptDay = Day;
            return true;
        }
        private static void Notice(string title, string body)
        {
            if (Find.LetterStack != null) Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.NeutralEvent);
        }
        private void AnnounceFounding()
        {
            Milestones.Play(Milestone.Founding);
            Notice("独立建国", Faction.OfPlayer.Name + " は第7の勢力として独立しました。これからもこの星で暮らしていけます。");
            RefreshBorders();
        }
        private static void RefreshBorders()
        {
            var overlay = RimWorld17WorldTerritoryOverlay.Current;
            if (overlay != null) overlay.RefreshSites();
        }
        internal static int ClaimOwner()
        {
            if (!Active || Instance.State.Founded) return 6;
            var state = Instance.State;
            return state.Bound ? Array.IndexOf(Rules.Nations, state.Patron) : -1;
        }
        private int Fighters(Map map, Faction enemy)
        {
            int count = 0;
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
                if (pawn.Faction == enemy && !pawn.Downed && !pawn.Dead && !pawn.IsPrisoner) count++;
            return count;
        }
        private void War(Map map)
        {
            Faction enemy = NationFaction(State.Opponent);
            if (enemy == null) return;
            int before = Fighters(map, enemy);
            bool deployed = false;
            if (!State.BattleSeen && Day >= State.NextAttemptDay)
            {
                State.NextAttemptDay = Day + 1;
                if (!enemy.HostileTo(Faction.OfPlayer)) Adjust(State.Opponent, -200);
                if (!enemy.HostileTo(Faction.OfPlayer)) return;
                var raid = DefDatabase<IncidentDef>.GetNamedSilentFail("RaidEnemy");
                if (raid == null || raid.Worker == null) return;
                IncidentParms p = StorytellerUtility.DefaultParmsNow(raid.category, map);
                p.faction = enemy; p.forced = true; p.points = Math.Max(350f, p.points);
                p.raidArrivalMode = PawnsArrivalModeDefOf.EdgeWalkIn;
                p.raidStrategy = RaidStrategyDefOf.ImmediateAttack;
                deployed = raid.Worker.TryExecute(p) && Fighters(map, enemy) > before;
            }
            bool defended = false;
            foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
                if (!pawn.Downed && !pawn.Dead) { defended = true; break; }
            if (State.Battle(State.Opponent, map.uniqueID, deployed, Fighters(map, enemy) > 0, defended)) AnnounceFounding();
        }
        public override void GameComponentTick()
        {
            if (State == null || !State.Chosen || State.Founded || Tick % 250 != 0 || Scribe.mode != LoadSaveMode.Inactive) return;
            Map home = Home();
            if (home == null) return;
            if (State.Phase == Sovereignty.War)
            {
                try { War(home); }
                catch (Exception error) { Log.Warning("[Inheritance] 独立戦争の処理を保留しました。" + error.Message); }
                return;
            }
            if (checkedDay == Day || !Locate(home)) return;
            checkedDay = Day;
            if (State.Friction(Day))
            {
                if (NationFaction(State.Owner) != null) Adjust(State.Owner, -5);
                Notice("国境摩擦", Label(State.Owner) + " が領内の開拓に抗議しています。所属と自治の画面で加盟や自治権購入、独立宣言を検討できます。");
            }
            if (!State.Bound) return;
            if (State.Owes(Day))
            {
                if (State.LastNotice != Day)
                {
                    State.LastNotice = Day;
                    Notice("庇護国からの要請", Label(State.Patron) + (State.Supply ? " に鉄鋼60を届けてください。" : " にシルバー100を納めてください。") + "納付まで支援と昇任は停止されます。");
                }
                return;
            }
            if (Day < State.NextService || Find.AnyPlayerHomeMap != home) return;
            var visitors = RimWorld17CultureCaravanVisitorController.Current;
            if (visitors == null) return;
            int caravans = visitors.CaravansSummonedCount;
            int aid = visitors.AlliedAidCalledCount;
            if (GenHostility.AnyHostileActiveThreatToPlayer(home)) visitors.RequestAlliedMilitaryAid(State.Patron, false);
            else visitors.RequestCulturalTradeCaravan(State.Patron);
            State.NextService = Day + ((visitors.CaravansSummonedCount > caravans || visitors.AlliedAidCalledCount > aid) ? 5 : 1);
        }
        public bool Ready(SphereEnding path)
        {
            var home = RimWorld17HomeOnThisWorldController.Current;
            var treaties = RimWorld17SixNationTreatyController.Current;
            int count = 0, rank = 0;
            if (path == SphereEnding.Union && treaties != null)
                foreach (string id in Rules.Nations)
                    if (treaties.HasTreaty(id, SixNationTreatyKind.MutualDefensePact)) count++;
            if (path == SphereEnding.CouncilDeparture && Home() != null && State.CanServe(State.Patron, Tick))
                foreach (Pawn pawn in Home().mapPawns.FreeColonistsSpawned)
                    rank = Math.Max(rank, Office(pawn, State.Patron));
            return State.Ready(path, home != null && home.CeremonyCompleted, count, treaties == null ? 0 : treaties.TotalCouncilSessionsHeld,
                rank, Tick, RimWorld17CampaignPresetAndBalanceController.UseRoyalty(), RimWorld17CampaignPresetAndBalanceController.UseOdyssey());
        }
        public bool Conclude(SphereEnding path)
        {
            if (!Ready(path)) return false;
            if (path == SphereEnding.Union && !State.Union)
            {
                State.Union = true;
                Notice("6国連合", "六つの国は共同防衛を誓い、継承圏に連合評議会が誕生しました。");
                return true;
            }
            if (path != SphereEnding.CouncilDeparture) return false;
            var song = DefDatabase<SongDef>.GetNamedSilentFail("EndCreditsSong");
            if (song == null) return false;
            State.Departed = true;
            GameVictoryUtility.ShowCredits(Label(State.Patron) + " の評議会代表として、継ぎ手たちはこの星を旅立った。", song, true, 0f);
            return true;
        }
    }
}
