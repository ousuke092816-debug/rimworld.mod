using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;
using Governance = Inheritance.World.RimWorld17TerritoryGovernanceAndIndependenceController;

namespace Inheritance.World
{
    public sealed class RimWorld17HeroBountyDoctrineComponent : WorldComponent
    {
        public static Func<int, int> RequestSpawnVaultNear;
        public static Action OpenWindowAction;
        public static RimWorld17HeroBountyDoctrineComponent Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17HeroBountyDoctrineComponent>(); }
        }

        private static readonly string[] DoctrineDefs = { null, "INH_Hediff_Doctrine_Commerce",
            "INH_Hediff_Doctrine_Bastion", "INH_Hediff_Doctrine_Academy", "INH_Hediff_Doctrine_Harmony" };
        private static readonly string[] BanditKinds = { "INH_Bandit_Boss", "INH_Bandit_Raider",
            "INH_Bandit_Gunner", "INH_Bandit_Heavy", "INH_Bandit_Gunner" };
        private const int RecruitPrice = 1500;
        private string serializedXml;
        private HeroBountyDoctrineModel model = new HeroBountyDoctrineModel();
        public HeroBountyDoctrineModel Model { get { return model; } }
        // Keep a live reference during combat so a destroyed corpse cannot erase a kill.
        private readonly Dictionary<string, Pawn> tracked = new Dictionary<string, Pawn>();

        public RimWorld17HeroBountyDoctrineComponent(RimWorld.Planet.World world) : base(world) { }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving) serializedXml = Model.SaveToXml();
            Scribe_Values.Look(ref serializedXml, "inhStage15HeroBountyDoctrineXml", null, false);
            if (Scribe.mode != LoadSaveMode.LoadingVars) return;
            tracked.Clear();
            try { model = HeroBountyDoctrineModel.LoadFromXml(serializedXml); }
            catch (XmlException ex)
            {
                Log.Warning("[Inheritance] Invalid hero board data. " + ex.Message);
                model = new HeroBountyDoctrineModel();
            }
        }

        private static bool Japanese
        {
            get { return RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese; }
        }

        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            if (Governance.Tick % 250 != 0 || Faction.OfPlayer == null) return;
            RefreshColonists();
            RefreshBoard();
            foreach (NationalHeroRecord h in Model.Heroes)
                if (h.Status == NationalHeroStatus.AlliedVisit || h.Status == NationalHeroStatus.DuelActive ||
                    (h.Status == NationalHeroStatus.InNation && h.VisitEndTick > 0))
                    TrackHero(h);
            foreach (BountyContractRecord b in Model.Contracts)
            {
                if (b.Status != BountyStatus.Accepted || b.Cleared) continue;
                CheckObjective(b);
                if (b.Kind == BountyKind.BanditHunt && !b.Cleared && !b.Engaged &&
                    Governance.Tick >= b.ArrivalTick)
                {
                    b.ArrivalTick = Governance.Tick + GenDate.TicksPerHour;
                    StartRaid(b, Japanese);
                }
            }
        }

        private void RefreshColonists()
        {
            if (Find.Maps == null) return;
            for (int i = 1; i < DoctrineDefs.Length; i++)
            {
                HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(DoctrineDefs[i]);
                if (def == null) continue;
                foreach (Map map in Find.Maps)
                {
                    if (!map.IsPlayerHome || map.Disposed || map.mapPawns == null) continue;
                    foreach (Pawn pawn in map.mapPawns.AllPawns)
                    {
                        if (pawn.Dead || !pawn.IsColonist || pawn.Faction != Faction.OfPlayer || pawn.health == null) continue;
                        if ((int)Model.ActiveDoctrine == i)
                        {
                            Hediff effect = pawn.health.GetOrAddHediff(def);
                            if (effect == null) continue;
                            HediffComp_Disappears timer = effect.TryGetComp<HediffComp_Disappears>();
                            if (timer != null) timer.ResetElapsedTicks();
                        }
                        else
                        {
                            Hediff old = pawn.health.hediffSet.GetFirstHediffOfDef(def);
                            if (old != null) pawn.health.RemoveHediff(old);
                        }
                    }
                }
            }
        }

        public bool SetDoctrine(NationalDoctrineKind kind, bool ja, out string msg)
        {
            int day = Governance.Day;
            msg = ja ? "この方針は採択できません。" : "This doctrine is unavailable.";
            if (kind <= NationalDoctrineKind.None || kind > NationalDoctrineKind.SixNationHarmony ||
                DefDatabase<HediffDef>.GetNamedSilentFail(DoctrineDefs[(int)kind]) == null) return false;
            if (!Model.TrySwitch(kind, day))
            {
                int wait = Model.SwitchDaysLeft(day);
                if (wait > 0) msg = String.Format(ja ? "方針の変更まであと{0}日。" : "Change doctrine in {0} days.", wait);
                return false;
            }
            RefreshColonists();
            msg = ja ? "全本拠地に新たな国家方針を適用しました。" : "The new doctrine applies to all home colonies.";
            return true;
        }

        internal static Faction Nation(string id)
        {
            Faction f = Governance.NationFaction(id);
            return f == null || f.deactivated ? null : f;
        }

        internal static int CityTier(Map map)
        {
            var cities = RimWorld17PlayerCityTierController.TryGetCurrent();
            if (cities == null || map == null) return 0;
            var record = cities.FindRecordByMapId(map.uniqueID);
            return record == null ? 1 : record.CurrentTier;
        }

        private static Faction Bandits()
        {
            FactionDef def = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_MixedBandits");
            Faction f = def == null || Find.FactionManager == null ? null : Find.FactionManager.FirstFactionOfDef(def);
            return f == null || f.defeated || f.deactivated || !f.HostileTo(Faction.OfPlayer) ? null : f;
        }

        private static int HiveRemaining(out int tile)
        {
            tile = -1;
            var cluster = RimWorld17SwarmHiveClusterComponent.Current;
            if (cluster == null || !cluster.Model.Generated) return -1;
            if (cluster.Model.BossDefeated) return 0;
            int distance = -1;
            foreach (HiveTileNode node in cluster.Model.Nodes)
            {
                if (node.Cleared || node.RingDistance <= distance) continue;
                distance = node.RingDistance;
                tile = node.Tile;
            }
            return cluster.Model.TotalRemainingSatelliteTiles() + 1;
        }

        private void ReleaseRaid(BountyContractRecord b)
        {
            tracked.Remove(b.WarlordThingId);
            foreach (string id in b.RaiderIds) tracked.Remove(id);
            b.RaiderIds.Clear();
            b.WarlordThingId = String.Empty;
        }

        private void ExpireContracts()
        {
            int day = Governance.Day;
            foreach (BountyContractRecord b in Model.Contracts)
                if (b.Active && day >= b.ExpiryDay && b.Engaged) ReleaseRaid(b);
            Model.Expire(day);
        }

        internal void RefreshBoard()
        {
            int day = Governance.Day;
            ExpireContracts();
            if (!Model.RefreshDue(day) || Find.AnyPlayerHomeMap == null) return;
            var issuers = new List<NationalHeroRecord>();
            foreach (NationalHeroRecord h in Model.Heroes)
                if (Nation(h.CultureId) != null) issuers.Add(h);
            int tile;
            HiveRemaining(out tile);
            Model.RefreshBoard(day, issuers, Bandits() != null, tile, RequestSpawnVaultNear != null);
        }

        private Pawn Track(Pawn pawn)
        {
            tracked[pawn.ThingID] = pawn;
            return pawn;
        }

        private Pawn Locate(string id)
        {
            if (String.IsNullOrEmpty(id)) return null;
            Pawn cached;
            if (tracked.TryGetValue(id, out cached)) return cached;
            foreach (Map map in Find.Maps)
            {
                foreach (Pawn pawn in map.mapPawns.AllPawns)
                    if (pawn.ThingID == id) return Track(pawn);
                foreach (Thing t in map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse))
                {
                    Corpse corpse = t as Corpse;
                    if (corpse != null && corpse.InnerPawn != null && corpse.InnerPawn.ThingID == id)
                        return Track(corpse.InnerPawn);
                }
            }
            if (Find.WorldPawns != null)
                foreach (Pawn pawn in Find.WorldPawns.AllPawnsAliveOrDead)
                    if (pawn.ThingID == id) return Track(pawn);
            return null;
        }

        private static void Train(Pawn pawn, SkillDef def, int level)
        {
            SkillRecord skill = pawn.skills.GetSkill(def);
            if (skill != null && !skill.TotallyDisabled) skill.Level = level;
        }

        private static SkillDef Specialty(string culture)
        {
            switch (culture)
            {
                case "starmound": return SkillDefOf.Construction;
                case "irontree": return SkillDefOf.Plants;
                case "forge": return SkillDefOf.Crafting;
                case "whitecrown": return SkillDefOf.Social;
                case "tidering": return SkillDefOf.Medicine;
                default: return SkillDefOf.Intellectual;
            }
        }

        private static Pawn GenerateHero(NationalHeroRecord h, Faction faction, Map map, bool ja)
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Town_Guard");
            ThingDef weapon = DefDatabase<ThingDef>.GetNamedSilentFail(h.WeaponDefName);
            if (weapon == null && h.AlternateWeaponDefName != null)
                weapon = DefDatabase<ThingDef>.GetNamedSilentFail(h.AlternateWeaponDefName);
            ThingDef armor = DefDatabase<ThingDef>.GetNamedSilentFail(h.ArmorDefName);
            ThingDef helm = DefDatabase<ThingDef>.GetNamedSilentFail(h.HelmDefName);
            XenotypeDef xeno = ModsConfig.BiotechActive ? DefDatabase<XenotypeDef>.GetNamedSilentFail(h.XenotypeDefName) : null;
            HediffDef aura = DefDatabase<HediffDef>.GetNamedSilentFail("INH_Hediff_NationalHeroAura");
            if (kind == null || weapon == null || armor == null || helm == null ||
                (ModsConfig.BiotechActive && xeno == null)) return null;
            SkillDef specialty = Specialty(h.CultureId);
            Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, faction, PawnGenerationContext.NonPlayer,
                map.Tile, forceGenerateNewPawn: true, mustBeCapableOfViolence: true, canGeneratePawnRelations: false,
                validatorPreGear: delegate(Pawn candidate) { return !candidate.skills.GetSkill(specialty).TotallyDisabled; },
                fixedGender: h.Gender == "Male" ? Gender.Male : Gender.Female, forcedXenotype: xeno));
            if (pawn == null) return null;
            string name = h.Name(ja);
            int split = ja ? name.IndexOf('の') + 1 : name.IndexOf(' ');
            string first = name.Substring(0, split), last = name.Substring(split).TrimStart();
            pawn.Name = new NameTriple(first, ja ? last : first.TrimEnd(','), last);
            pawn.equipment.DestroyAllEquipment();
            pawn.equipment.AddEquipment((ThingWithComps)ThingMaker.MakeThing(weapon));
            pawn.apparel.Wear((Apparel)ThingMaker.MakeThing(armor), false);
            pawn.apparel.Wear((Apparel)ThingMaker.MakeThing(helm), false);
            Train(pawn, SkillDefOf.Shooting, 16);
            Train(pawn, SkillDefOf.Melee, 14);
            Train(pawn, specialty, 15);
            if (aura != null) pawn.health.GetOrAddHediff(aura);
            return pawn;
        }

        private static List<IntVec3> Entry(Map map, int count)
        {
            IntVec3 edge;
            if (!RCellFinder.TryFindRandomPawnEntryCell(out edge, map, CellFinder.EdgeRoadChance_Hostile)) return null;
            var cells = new List<IntVec3>();
            foreach (IntVec3 c in GenRadial.RadialCellsAround(edge, 12f, true))
            {
                if (!c.InBounds(map) || !c.Standable(map) || c.GetFirstPawn(map) != null) continue;
                cells.Add(c);
                if (cells.Count == count) return cells;
            }
            return null;
        }

        private static void Leave(Pawn pawn)
        {
            if (!pawn.Spawned || pawn.Dead || pawn.Downed || pawn.IsPrisoner || pawn.Faction == Faction.OfPlayer) return;
            Lord old = pawn.GetLord();
            if (old != null && old.ownedPawns.Count == 1) pawn.Map.lordManager.RemoveLord(old);
            if (pawn.GetLord() == null)
                LordMaker.MakeNewLord(pawn.Faction, new LordJob_ExitMapBest(), pawn.Map, new[] { pawn });
        }

        private static void Assault(Map home, Faction enemy, List<Pawn> attackers, List<IntVec3> cells)
        {
            for (int i = 0; i < attackers.Count; i++)
                GenSpawn.Spawn(attackers[i], cells[i], home);
            LordMaker.MakeNewLord(enemy, new LordJob_AssaultColony(enemy, false, false, false, false, false), home, attackers);
            Find.TickManager.Notify_GeneratedPotentiallyHostileMap();
        }

        private static void Announce(Pawn pawn, string title, string body, bool hostile)
        {
            Find.LetterStack.ReceiveLetter(title, body, hostile ? LetterDefOf.ThreatBig : LetterDefOf.PositiveEvent,
                new LookTargets(pawn));
        }

        private bool Ready(NationalHeroRecord h, Faction nation, Map home, bool visiting, bool ja, out string msg)
        {
            msg = ja ? "対象国または本拠地が見つかりません。" : "Nation or home map unavailable.";
            if (home == null || nation == null || h == null) return false;
            msg = ja ? "この英雄は現在応じられません。" : "This hero is unavailable.";
            if (visiting && h.Status == NationalHeroStatus.AlliedVisit) return Governance.Tick < h.VisitEndTick;
            if (h.Status != NationalHeroStatus.InNation || h.VisitEndTick > 0 || Governance.Day < h.CooldownUntilDay) return false;
            Pawn former = Locate(h.PawnThingId);
            if (former == null) return true;
            if (former.Dead || former.Faction == Faction.OfPlayer)
            {
                h.Status = former.Dead ? NationalHeroStatus.Defeated : NationalHeroStatus.Recruited;
                tracked.Remove(h.PawnThingId);
                return false;
            }
            return !former.Spawned && !former.Downed && former.Faction == nation && !former.IsPrisoner &&
                former.holdingOwner == null && Find.WorldPawns.Contains(former);
        }

        private Pawn ArrivingHero(NationalHeroRecord h, Faction nation, Map home, bool ja)
        {
            Pawn existing = Locate(h.PawnThingId);
            if (existing == null) return GenerateHero(h, nation, home, ja);
            Find.WorldPawns.RemovePawn(existing);
            return existing;
        }

        public bool RequestHeroAlliedAid(string cultureId, bool ja, out string msg)
        {
            NationalHeroRecord h = Model.Hero(cultureId);
            Map home = HomePayment.Capture().Home;
            Faction nation = Nation(cultureId);
            if (!Ready(h, nation, home, false, ja, out msg)) return false;
            msg = ja ? "共闘要請には友好度60以上が必要です。" : "Aid requires at least 60 goodwill.";
            if (nation.PlayerGoodwill < 60 || nation.HostileTo(Faction.OfPlayer)) return false;
            msg = ja ? "援軍の到着地点または装備を確保できません。" : "No safe entry or hero equipment available.";
            List<IntVec3> cells = Entry(home, 1);
            IntVec3 point = DropCellFinder.TradeDropSpot(home);
            if (cells == null || !point.IsValid || !point.InBounds(home)) return false;
            Pawn pawn = ArrivingHero(h, nation, home, ja);
            if (pawn == null) return false;
            GenSpawn.Spawn(pawn, cells[0], home);
            LordMaker.MakeNewLord(nation, new LordJob_DefendPoint(point, 12f, 32f), home, new[] { pawn });
            h.Status = NationalHeroStatus.AlliedVisit;
            h.PawnThingId = Track(pawn).ThingID;
            h.VisitEndTick = Governance.Tick + 3 * GenDate.TicksPerDay;
            msg = h.Name(ja) + (ja ? "が3日間、本拠地の防衛に加わります。" : " will defend your home for three days.");
            Announce(pawn, ja ? "英雄の来援" : "A hero arrives", msg, false);
            return true;
        }

        public bool RecruitHero(string cultureId, bool ja, out string msg)
        {
            NationalHeroRecord h = Model.Hero(cultureId);
            HomePayment payment = HomePayment.Capture();
            Map home = payment.Home;
            Faction nation = Nation(cultureId);
            if (!Ready(h, nation, home, true, ja, out msg)) return false;
            msg = ja ? "正式勧誘には友好度85以上、都市ランク3以上が必要です。" :
                "Recruitment requires 85 goodwill and a tier 3 home city.";
            if (nation.PlayerGoodwill < 85 || nation.HostileTo(Faction.OfPlayer) || CityTier(home) < 3) return false;
            msg = ja ? "本拠地に使用可能な銀が1500必要です。" : "You need 1,500 available silver at home.";
            if (payment.Count(ThingDefOf.Silver) < RecruitPrice) return false;
            bool visitor = h.Status == NationalHeroStatus.AlliedVisit;
            Pawn pawn;
            msg = ja ? "英雄が本拠地に合流できません。" : "The hero cannot join this colony.";
            if (visitor)
            {
                pawn = Locate(h.PawnThingId);
                if (pawn == null || pawn.Map != home || !pawn.Spawned || pawn.Dead || pawn.Downed ||
                    pawn.Faction != nation || pawn.IsPrisoner) return false;
            }
            else
            {
                List<IntVec3> cells = Entry(home, 1);
                if (cells == null) return false;
                pawn = ArrivingHero(h, nation, home, ja);
                if (pawn == null) return false;
                GenSpawn.Spawn(pawn, cells[0], home);
            }
            if (!payment.Pay(ThingDefOf.Silver, RecruitPrice))
            {
                if (!visitor)
                {
                    h.PawnThingId = pawn.ThingID;
                    Leave(pawn);
                }
                msg = ja ? "銀の支払いができませんでした。" : "Silver payment failed.";
                return false;
            }
            pawn.SetFaction(Faction.OfPlayer);
            h.Status = NationalHeroStatus.Recruited;
            h.VisitEndTick = 0;
            h.PawnThingId = pawn.ThingID;
            tracked.Remove(h.PawnThingId);
            msg = h.Name(ja) + (ja ? "が正式に加入しました。" : " has joined your colony permanently.");
            return true;
        }

        public bool ChallengeHeroDuel(string cultureId, bool ja, out string msg)
        {
            NationalHeroRecord h = Model.Hero(cultureId);
            Map home = HomePayment.Capture().Home;
            Faction nation = Nation(cultureId);
            if (!Ready(h, nation, home, false, ja, out msg)) return false;
            msg = ja ? "敵対中または友好度−50以下の国にのみ挑戦できます。" :
                "A duel requires hostility or goodwill of −50 or lower.";
            if (nation.PlayerGoodwill > -50 && !nation.HostileTo(Faction.OfPlayer)) return false;
            msg = ja ? "決闘部隊を編成できません。" : "The duel party could not assemble.";
            List<IntVec3> cells = Entry(home, 5);
            PawnKindDef elite = DefDatabase<PawnKindDef>.GetNamedSilentFail("Mercenary_Elite");
            if (cells == null || elite == null) return false;
            var squad = new List<Pawn>();
            for (int i = 0; i < 4; i++)
            {
                Pawn escort = PawnGenerator.GeneratePawn(new PawnGenerationRequest(elite, nation,
                    PawnGenerationContext.NonPlayer, home.Tile, forceGenerateNewPawn: true));
                if (escort == null) return false;
                squad.Add(escort);
            }
            Pawn hero = ArrivingHero(h, nation, home, ja);
            if (hero == null) return false;
            squad.Insert(0, hero);
            // Assault orders alone do not make a neutral faction attack the player.
            if (!nation.HostileTo(Faction.OfPlayer))
                nation.TryAffectGoodwillWith(Faction.OfPlayer, -76 - nation.PlayerGoodwill, true, true);
            Assault(home, nation, squad, cells);
            h.Status = NationalHeroStatus.DuelActive;
            h.PawnThingId = Track(hero).ThingID;
            msg = h.Name(ja) + (ja ? "と精鋭護衛4名が決闘に現れました！" : " has arrived with four elite escorts!");
            Announce(hero, ja ? "国家英雄との決闘" : "Duel with a national hero", msg, true);
            return true;
        }

        private void TrackHero(NationalHeroRecord h)
        {
            Pawn pawn = Locate(h.PawnThingId);
            if (pawn != null && pawn.Faction == Faction.OfPlayer && !pawn.Dead)
            {
                h.Status = NationalHeroStatus.Recruited;
                h.VisitEndTick = 0;
                tracked.Remove(h.PawnThingId);
                return;
            }
            bool duel = h.Status == NationalHeroStatus.DuelActive;
            if (duel && pawn != null && (pawn.Dead || pawn.Downed))
            {
                Map home = pawn.MapHeld;
                if (home == null || !home.IsPlayerHome) home = Find.AnyPlayerHomeMap;
                if (home == null) return;
                IntVec3 spot = DropCellFinder.TradeDropSpot(home);
                if (!spot.IsValid || !spot.InBounds(home)) return;
                h.Status = NationalHeroStatus.Defeated;
                h.DefeatedCount++;
                tracked.Remove(h.PawnThingId);
                bool ja = Japanese;
                string note = String.Format(ja ? "決闘で{0}を破った。" : "Defeated {0} in a duel.", h.Name(ja));
                var theater = RimWorld17LiveWarTheaterComponent.Current;
                if (theater != null) theater.Model.AddLog(note);
                DropRewards(home, spot, 1200, Heirloom(h));
                Messages.Message(note, MessageTypeDefOf.PositiveEvent, false);
                return;
            }
            if (pawn != null && pawn.Dead)
            {
                h.Status = NationalHeroStatus.Defeated;
                h.VisitEndTick = 0;
                tracked.Remove(h.PawnThingId);
                return;
            }
            if (pawn != null && pawn.MapHeld != null && (duel || Governance.Tick < h.VisitEndTick)) return;
            // The visit expires on schedule. A wounded guest can finish recovering before
            // walking away, without extending the cooldown or permitting a second copy.
            if (h.Status != NationalHeroStatus.InNation)
            {
                h.Status = NationalHeroStatus.InNation;
                h.CooldownUntilDay = Governance.Day + 12;
            }
            if (!duel && pawn != null && pawn.MapHeld != null && (!pawn.Spawned || pawn.Downed || pawn.IsPrisoner)) return;
            if (!duel && pawn != null && pawn.Spawned)
            {
                Leave(pawn);
                bool ja = Japanese;
                Messages.Message(h.Name(ja) + (ja ? "が任務を終え、帰国します。" : " has finished the visit and is returning home."),
                    MessageTypeDefOf.NeutralEvent, false);
            }
            h.VisitEndTick = 0;
            tracked.Remove(h.PawnThingId);
        }

        private static ThingDef Heirloom(NationalHeroRecord h)
        {
            ThingDef preferred = DefDatabase<ThingDef>.GetNamedSilentFail(h.HeirloomDefName);
            if (preferred != null) return preferred;
            var all = new List<ThingDef>();
            var local = new List<ThingDef>();
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def.category != ThingCategory.Item || !def.defName.StartsWith("INH_Heirloom_", StringComparison.Ordinal)) continue;
                all.Add(def);
                if (def.defName.StartsWith("INH_Heirloom_" + h.CultureId, StringComparison.OrdinalIgnoreCase)) local.Add(def);
            }
            if (local.Count != 0) return local.RandomElement();
            return all.Count == 0 ? null : all.RandomElement();
        }

        private static void DropRewards(Map map, IntVec3 spot, int silver, ThingDef relic)
        {
            List<Thing> cargo = new List<Thing>();
            while (silver > 0)
            {
                Thing stack = ThingMaker.MakeThing(ThingDefOf.Silver);
                stack.stackCount = Math.Min(silver, stack.def.stackLimit);
                cargo.Add(stack);
                silver -= stack.stackCount;
            }
            if (relic != null) cargo.Add(ThingMaker.MakeThing(relic));
            DropPodUtility.DropThingsNear(spot, map, cargo, 110, false, false, true, false);
        }

        public bool AcceptBounty(int contractId, bool ja, out string msg)
        {
            ExpireContracts();
            BountyContractRecord b = Model.Contract(contractId);
            msg = ja ? "この依頼は受注できません。" : "This contract is unavailable.";
            if (b == null || b.Status != BountyStatus.Available || Nation(b.IssuerCultureId) == null) return false;
            Map home = HomePayment.Capture().Home;
            if (home == null)
            {
                msg = ja ? "本拠地が必要です。" : "A home colony is required.";
                return false;
            }
            if (b.Kind == BountyKind.AncientVault)
            {
                msg = ja ? "近くに継承庫を発見できませんでした。" : "No vault site could be located nearby.";
                if (RequestSpawnVaultNear == null || !home.Tile.Valid || home.Tile.Layer != Find.WorldGrid.Surface) return false;
                int tile = RequestSpawnVaultNear(home.Tile.tileId);
                if (tile < 0 || tile >= Find.WorldGrid.Surface.TilesCount) return false;
                b.TargetTile = tile;
            }
            else if (b.Kind == BountyKind.HiveSweep)
            {
                int tile;
                int remaining = HiveRemaining(out tile);
                msg = ja ? "掃討できる巣域がありません。" : "No active hive remains.";
                if (tile < 0 || remaining <= 0) return false;
                b.HiveRemaining = remaining;
                b.TargetTile = tile;
            }
            else if (b.Kind == BountyKind.BanditHunt)
            {
                if (Bandits() == null) return false;
                b.HomeMapId = home.uniqueID;
                b.ArrivalTick = Governance.Tick + GenDate.TicksPerDay;
                if (home.Tile.Layer == Find.WorldGrid.Surface) b.TargetTile = home.Tile.tileId;
            }
            b.Status = BountyStatus.Accepted;
            b.ExpiryDay = Governance.Day + 10;
            if (b.Kind == BountyKind.BanditHunt) CheckObjective(b);
            msg = b.Kind == BountyKind.BanditHunt && !b.Engaged ?
                (ja ? "受注しました。今すぐ首領を誘い出すか、1日後の襲撃に備えてください。" :
                    "Accepted. Lure the warlord now or prepare for an attack in one day.") :
                (ja ? "依頼を受注しました。期限は10日です。" : "Contract accepted. You have ten days.");
            return true;
        }

        public void NotifyVaultCleared(int tile)
        {
            if (tile < 0) return;
            foreach (BountyContractRecord b in Model.Contracts)
                if (b.Status == BountyStatus.Accepted && b.Kind == BountyKind.AncientVault &&
                    b.TargetTile == tile && Governance.Day < b.ExpiryDay) b.Cleared = true;
        }

        private void CheckObjective(BountyContractRecord b)
        {
            if (b.Cleared) return;
            if (b.Kind == BountyKind.HiveSweep)
            {
                int tile;
                int remaining = HiveRemaining(out tile);
                b.Cleared = remaining >= 0 && remaining < b.HiveRemaining;
            }
            else if (b.Kind == BountyKind.BanditHunt)
            {
                Map home = HomePayment.Resolve(b.HomeMapId);
                if (home == null) return;
                // A natural mixed raid may arrive first. Track its living attackers, never old
                // corpses or prisoners. With no boss the whole observed squad must be beaten.
                if (!b.Engaged)
                {
                    Faction enemy = Bandits();
                    if (enemy == null) return;
                    foreach (Pawn p in home.mapPawns.AllPawnsSpawned)
                    {
                        if (p.Faction != enemy || p.Downed || p.Dead || p.IsPrisoner) continue;
                        if (p.kindDef.defName == BanditKinds[0])
                        {
                            ReleaseRaid(b);
                            b.WarlordThingId = Track(p).ThingID;
                            break;
                        }
                        b.RaiderIds.Add(Track(p).ThingID);
                    }
                }
                if (!b.Engaged) return;
                if (b.RaiderIds.Count > 0)
                {
                    for (int i = b.RaiderIds.Count - 1; i >= 0; i--)
                    {
                        Pawn raider = Locate(b.RaiderIds[i]);
                        if (raider == null || (!raider.Dead && raider.MapHeld != home))
                        {
                            ReleaseRaid(b);
                            return;
                        }
                        if (!raider.Dead && !raider.Downed) continue;
                        tracked.Remove(b.RaiderIds[i]);
                        b.RaiderIds.RemoveAt(i);
                    }
                    b.Cleared = b.RaiderIds.Count == 0;
                }
                else
                {
                    Pawn target = Locate(b.WarlordThingId);
                    if (target == null || (!target.Dead && target.MapHeld != home))
                    {
                        ReleaseRaid(b);
                        b.ArrivalTick = Governance.Tick + GenDate.TicksPerDay;
                        return;
                    }
                    b.Cleared = target.Dead || target.Downed;
                    if (b.Cleared) tracked.Remove(b.WarlordThingId);
                }
            }
        }

        private bool StartRaid(BountyContractRecord b, bool ja)
        {
            Faction enemy = Bandits();
            Map home = HomePayment.Resolve(b.HomeMapId);
            if (home == null || enemy == null || b.Engaged) return false;
            List<IntVec3> cells = Entry(home, BanditKinds.Length);
            if (cells == null) return false;
            var squad = new List<Pawn>();
            foreach (string id in BanditKinds)
            {
                PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(id);
                if (kind == null) return false;
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, enemy,
                    PawnGenerationContext.NonPlayer, home.Tile, forceGenerateNewPawn: true));
                if (pawn == null) return false;
                squad.Add(pawn);
            }
            Assault(home, enemy, squad, cells);
            b.WarlordThingId = Track(squad[0]).ThingID;
            Announce(squad[0], ja ? "混成山賊の襲撃" : "Mixed bandit raid",
                ja ? "首領が護衛を率いて襲来しました。首領を倒し、掲示板で報告してください。" :
                "The warlord and escorts have arrived. Defeat the warlord and report to the board.", true);
            return true;
        }

        public bool CompleteBounty(int contractId, bool ja, out string msg)
        {
            ExpireContracts();
            BountyContractRecord b = Model.Contract(contractId);
            msg = ja ? "有効な受注記録がありません。" : "No active contract found.";
            if (b == null || b.Status != BountyStatus.Accepted) return false;
            CheckObjective(b);
            if (b.Kind == BountyKind.BanditHunt && !b.Cleared && !b.Engaged)
            {
                bool started = StartRaid(b, ja);
                msg = started ? (ja ? "山賊首領を誘い出しました！" : "The warlord has taken the bait!") :
                    (ja ? "山賊を誘い出せませんでした。" : "The bandits could not reach your home.");
                return started;
            }
            bool delivery = b.Kind == BountyKind.WarSupply || b.Kind == BountyKind.CulturalDelivery;
            msg = ja ? "まだ目標を達成していません。" : "The objective is still pending.";
            if (!delivery && !b.Cleared) return false;
            HomePayment payment = HomePayment.Capture();
            Map home = payment.Home;
            Faction issuer = Nation(b.IssuerCultureId);
            msg = ja ? "依頼国または報酬の投下地点が見つかりません。" : "Issuer or reward drop site unavailable.";
            if (issuer == null || home == null) return false;
            IntVec3 spot = DropCellFinder.TradeDropSpot(home);
            if (!spot.IsValid || !spot.InBounds(home)) return false;
            if (delivery)
            {
                ThingDef item = DefDatabase<ThingDef>.GetNamedSilentFail(b.RequestedDefName);
                msg = ja ? "本拠地に納品可能な物資が不足しています。" : "Insufficient available supplies at home.";
                if (item == null || b.RequestedCount <= 0) return false;
                if (b.Kind == BountyKind.WarSupply && payment.Count(item) < b.RequestedCount)
                {
                    if (!payment.Pay(ThingDefOf.Silver, b.SupplyPrice)) return false;
                }
                else if (!payment.Pay(item, b.RequestedCount)) return false;
            }
            bool bonus = Model.ActiveDoctrine == NationalDoctrineKind.SixNationHarmony;
            int silver = b.Silver(bonus), goodwill = b.Goodwill(bonus);
            b.Status = BountyStatus.Completed;
            ThingDef relic = b.Kind == BountyKind.AncientVault ? Heirloom(Model.Hero(b.IssuerCultureId)) : null;
            DropRewards(home, spot, silver, relic);
            issuer.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, false, false);
            msg = String.Format(ja ? "達成報酬　銀{0}、友好度+{1}" : "Contract complete · {0} silver · +{1} goodwill",
                silver, goodwill);
            if (relic != null) msg += " · " + relic.LabelCap;
            return true;
        }
    }
}
