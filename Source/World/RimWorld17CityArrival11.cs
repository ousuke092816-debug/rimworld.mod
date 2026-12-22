using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class PhysicalCityCompProperties11 : WorldObjectCompProperties
    {
        public PhysicalCityCompProperties11() { compClass = typeof(PhysicalCityComp11); }
    }

    public sealed class PhysicalCityComp11 : WorldObjectComp
    {
        private static Caravan entering;
        private static string requested;

        // Also covers a pod or shuttle once its native arrival action has formed a caravan.
        public override IEnumerable<Gizmo> GetGizmos()
        {
            Caravan caravan = parent as Caravan;
            if (caravan == null || !caravan.Spawned || !caravan.IsPlayerControlled || !caravan.Tile.Valid) yield break;
            var town = Find.WorldObjects.SettlementAt(caravan.Tile);
            if (town == null || town.def == null || RimWorld17ExchangeWorld11.Campaign == null) yield break;
            int localNation, localTier;
            if (RimWorld17CityRankIconResolver.TryLocal(town, out localNation, out localTier))
            {
                foreach (var shop in Market12(caravan, town, localNation, localTier)) yield return shop;
                yield break;
            }
            for (int i = 0; i < 6; i++)
            {
                string prefix = "INH_City_" + Nations11.Pascal(i) + "_Tier";
                if (!town.def.defName.StartsWith(prefix, StringComparison.Ordinal)) continue;
                string city = Nations11.Keys[i] + "-" + town.def.defName.Substring(prefix.Length);
                DistrictOffer11 offer;
                string error = Check(caravan, city, out offer);
                var command = new Command_Action();
                command.defaultLabel = "都市（地区）に入る";
                command.defaultDesc = error == null ? Summary(offer) : error;
                command.icon = TexCommand.ForbidOff;
                if (error != null) command.Disable(error);
                command.action = delegate { Enter(caravan, city); };
                yield return command;
                if (offer != null)
                    foreach (var shop in Market12(caravan, town, i, offer.Rank)) yield return shop;
                yield break;
            }
        }

        internal static int RankAt(int tile)
        {
            TerritorySite site;
            var overlay = RimWorld17WorldTerritoryOverlay.Current;
            return overlay != null && overlay.TrySite(tile, out site) ? (int)site.Rank + 1 : 0;
        }

        // Repeat the permission check at purchase. A cached gizmo is never proof of arrival.
        private static DistrictOffer11 MarketOffer(Caravan caravan, Settlement town, int n, int rank)
        {
            if (Scribe.mode != LoadSaveMode.Inactive || !caravan.Spawned || !town.Spawned || caravan.Tile != town.Tile ||
                caravan.Tile.Layer != Find.WorldGrid.Surface || !caravan.IsPlayerControlled || caravan.Faction != Faction.OfPlayer ||
                caravan.pather == null || caravan.pather.Moving || town.Faction == null || town.Faction.HostileTo(Faction.OfPlayer) ||
                !town.CanTradeNow || RimWorld17ExchangeWorld11.Campaign == null) return null;
            int i, tier;
            if (RimWorld17CityRankIconResolver.TryCity(town.def.defName, out i, out tier))
            {
                DistrictOffer11 o;
                if (i != n || Check(caravan, Nations11.Keys[i] + "-" + tier, out o) != null || o.Rank != rank) return null;
                return o;
            }
            if (!RimWorld17CityRankIconResolver.TryLocal(town, out i, out tier) || i != n || tier != rank) return null;
            string nation = Nations11.Keys[i];
            string player = PaymentBook707.Player();
            if (String.IsNullOrEmpty(player)) return null;
            var rel = RimWorld17ExchangeWorld11.Independent || player == nation ? null :
                RimWorld17ExchangeWorld11.Campaign.World.GetRelation(player, nation);
            if (rel != null && rel.Stance == DiplomacyStance.Hostile) return null;
            foreach (var pawn in caravan.PawnsListForReading)
                if (!pawn.Dead && !pawn.Downed && caravan.IsOwner(pawn))
                    return new DistrictOffer11(n, rel == null ? town.Faction.GoodwillWith(Faction.OfPlayer) : rel.Goodwill,
                        RimWorld17ExchangeWorld11.Surcharge(nation), rank);
            return null;
        }

        private static IEnumerable<Gizmo> Market12(Caravan caravan, Settlement town, int n, int rank)
        {
            var o = MarketOffer(caravan, town, n, rank);
            if (o == null) yield break;
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            var defense = RimWorld17CityDefenseAndLiberationController.Current;
            string first = defense == null || defense.ActiveSieges.Count == 0 ? (ja ? "なし" : "none") : defense.ActiveSieges[0].cityId;
            string hint = rank == 1 ? (ja ? "還元群の包囲警報　" : "Swarm siege alert  ") + first :
                rank == 2 ? (ja ? "街道の補給所　食料と医薬品" : "Road depot for food and medicine") :
                rank == 3 ? (ja ? "職人の噂　" + o.Role + "が語る名所　" : "Artisan rumour  ") +
                    (ja ? new[]{"星墓の石碑","鉄樹の森","炉の鍛冶場","白冠の織場","潮環の塩田","空標の観測所"}[n] : Nations11.Pascal(n)) +
                    (ja ? "。地区で中核依頼を受注できます。" : "  Visit the district for a commission.") :
                    (ja ? "地区で条約署名料を銀30軽減。職人と移住希望者を紹介。" : "Save 30 silver on treaties inside. Meet artisans and migrants.");
            string label = RimWorld17CityRankIconResolver.Label((CityRank)(rank - 1), rank, ja);
            if (rank <= 2)
                yield return Supply(caravan,town,n,o,"MealSurvivalPack",rank == 1 ? 1 : 4,20,label,hint);
            if (rank == 2 || rank == 4)
                yield return Supply(caravan,town,n,o,"MedicineIndustrial",2,25,label,hint);
            if (rank >= 3)
                yield return Supply(caravan,town,n,o,o.Specialty,rank == 4 ? 5 : 2,0,label,hint);
            if (rank == 4)
                yield return Supply(caravan,town,n,o,"ComponentSpacer",1,300,label,hint);
        }

        private static Command_Action Supply(Caravan caravan, Settlement town, int n, DistrictOffer11 offer,
            string name, int qty, int unit, string label, string hint)
        {
            var def = DefDatabase<ThingDef>.GetNamed(name);
            int basis = qty * Math.Max(unit, (int)Math.Ceiling(def.BaseMarketValue * 1.25f));
            int price = offer.Price(basis);
            return new Command_Action { defaultLabel = label + "  " + def.label + " ×" + qty,
                defaultDesc = hint + "\n" + offer.PricePercent + "%  " + ThingDefOf.Silver.label + " ×" + price,
                icon = def.uiIcon, action = delegate {
                    var current = MarketOffer(caravan, town, n, offer.Rank);
                    if (current != null && current.Price(basis) == price)
                    {
                        foreach (var pawn in caravan.PawnsListForReading)
                        {
                            if (pawn.inventory == null) continue;
                            var bag = pawn.inventory.innerContainer;
                            for (int i = 0; i < bag.Count; i++)
                            {
                                var silver = bag[i];
                                if (silver.def != ThingDefOf.Silver || silver.stackCount < price) continue;
                                var goods = ThingMaker.MakeThing(def);
                                goods.stackCount = qty;
                                if (!bag.TryAdd(goods, false)) { goods.Destroy(); break; }
                                silver.SplitOff(price).Destroy();
                                Messages.Message(town.Label + "  +" + def.label + " ×" + qty, MessageTypeDefOf.PositiveEvent, false);
                                return;
                            }
                        }
                    }
                    Messages.Message("取引条件と手持ちの銀を確認してください。", MessageTypeDefOf.RejectInput, false);
                } };
        }

        private static string Summary(DistrictOffer11 o)
        {
            var item = DefDatabase<ThingDef>.GetNamedSilentFail(o.Specialty);
            string name = item == null ? "特産品" : item.label;
            return Nations11.Names[Nations11.Index(o.Nation)] + "の名物　" + name + "　特注価格 " + o.PricePercent +
                "％　宿泊優待 " + o.Nights + "泊　移住希望者・" + o.Role + "の紹介と現地の依頼";
        }

        private static string Check(Caravan caravan, string city, out DistrictOffer11 offer)
        {
            offer = null;
            int tile, i = Nations11.CityNation(city);
            var live = RimWorld17LiveCampaignController.Current;
            var c = RimWorld17ExchangeWorld11.Campaign;
            var maps = RimWorld17CityDistrictMapController.Current;
            if (i < 0 || live == null || maps == null || c == null || caravan == null || !caravan.Spawned ||
                !caravan.Tile.Valid || !live.TryGetCityTile(city, out tile) || tile < 0 ||
                !caravan.Tile.Equals(new PlanetTile(tile, 0))) return "都市の位置を確認できません。";
            if (maps.FindActiveDistrictSite() != null) return "先に開いている地区から退出してください。";
            var town = Find.WorldObjects.SettlementAt(caravan.Tile);
            if (town == null || town.Faction == null || town.Faction.def == null ||
                town.Faction.def.defName != "INH_Faction_" + Nations11.Pascal(i)) return "都市の所属を確認できません。";
            string key = Nations11.Keys[i];
            string player = PaymentBook707.Player();
            if (String.IsNullOrEmpty(player)) return "開拓団の所属を確認できません。";
            bool separate = RimWorld17ExchangeWorld11.Independent;
            var relation = separate || player == key ? null : c.World.GetRelation(player, key);
            string prior;
            var access = live.DistrictAccess(city, out prior);
            bool owner = false;
            foreach (Pawn p in caravan.PawnsListForReading)
                if (p != null && !p.Dead && !p.Downed && caravan.IsOwner(p)) { owner = true; break; }
            var facts = new ArrivalFacts11 {
                Rank = RankAt(tile) == 4 ? 4 : 3, City = city, Tile = caravan.Tile.tileId, Destination = tile, SameLayer = caravan.Tile.Layer == Find.WorldGrid.Surface,
                Mode = caravan.Shuttle == null ? Arrival11.Caravan : Arrival11.Shuttle,
                Player = caravan.IsPlayerControlled && caravan.Faction == Faction.OfPlayer,
                HasOwner = owner, Spawned = caravan.Spawned, Stopped = caravan.pather != null && !caravan.pather.Moving,
                Access = access != null && access.HostNationId == key && prior == null,
                Hostile = town.Faction.HostileTo(Faction.OfPlayer) || (relation != null && relation.Stance == DiplomacyStance.Hostile),
                Relation = separate ? town.Faction.GoodwillWith(Faction.OfPlayer) : relation == null ? 0 : relation.Goodwill
            };
            return RimWorld17PhysicalCityVisitGate.Evaluate(facts, Prefs.DevMode, RimWorld17ExchangeWorld11.Surcharge(key), out offer);
        }

        internal static bool TakePermission(string city, bool dispatch)
        {
            if (entering == null) return RimWorld17PhysicalCityVisitGate.DebugAllowed(Prefs.DevMode, dispatch);
            if (dispatch || requested != city) return false;
            requested = null;
            DistrictOffer11 offer;
            return Check(entering, city, out offer) == null;
        }

        private static void Enter(Caravan caravan, string city)
        {
            if (entering != null || Scribe.mode != LoadSaveMode.Inactive) return;
            DistrictOffer11 offer;
            string reason = Check(caravan, city, out offer);
            if (reason != null) { Messages.Message(reason, MessageTypeDefOf.RejectInput, false); return; }
            var ctrl = RimWorld17CityDistrictMapController.Current;
            bool created;
            entering = caravan;
            requested = city;
            try
            {
                if (!ctrl.TryEnterCityDistrictMap(city, false, out created, out reason) || !created)
                {
                    Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
                    return;
                }
                var site = ctrl.FindActiveDistrictSite();
                int tile;
                if (site == null || site.Map == null || !site.districtBuilt || site.cityId != city ||
                    !caravan.Spawned || !caravan.IsPlayerControlled || caravan.pather.Moving ||
                    !RimWorld17LiveCampaignController.Current.TryGetCityTile(city, out tile) || caravan.Tile != new PlanetTile(tile, 0) ||
                    site.Faction.HostileTo(Faction.OfPlayer))
                {
                    if (site != null && site.cityId == city) ctrl.ExitActiveDistrictMap();
                    Messages.Message("到着条件が変わったため、入場を中止しました。", MessageTypeDefOf.RejectInput, false);
                    return;
                }
                CaravanEnterMapUtility.Enter(caravan, site.Map, CaravanEnterMode.Edge, CaravanDropInventoryMode.DoNotDrop, false, null);
                if (site.Map.mapPawns.FreeColonistsSpawned.Count == 0) return;
                RimWorld17ExchangeWorld11.Current.Arrived(site, offer);
                Messages.Message(Summary(offer), MessageTypeDefOf.PositiveEvent, false);
            }
            finally { entering = null; requested = null; }
        }
    }

    public sealed partial class RimWorld17ExchangeWorld11
    {
        private string visit;
        private long stayUntil;
        internal void Arrived(RimWorld17CityDistrictSite site, DistrictOffer11 offer)
        {
            visit = site.visitId;
            stayUntil = Find.TickManager.TicksGame + 60000L * offer.Nights;
        }

        internal static bool OnSite(string nation)
        {
            var ctrl = RimWorld17CityDistrictMapController.Current;
            var site = ctrl == null ? null : ctrl.FindActiveDistrictSite();
            var w = Current;
            return w != null && site != null && !String.IsNullOrEmpty(w.visit) && w.visit == site.visitId &&
                site.cultureKey == nation && site.districtBuilt && site.Map != null &&
                site.Map.mapPawns.FreeColonistsSpawned.Count > 0 && site.Faction != null && !site.Faction.HostileTo(Faction.OfPlayer)
                && (Independent ? w.opened == site.visitId && w.openedCity == site.cityId :
                    RimWorld17LiveCampaignController.Current.CheckDistrict(site.cityId, site.visitId, nation, false));
        }

        internal static int VisitRank(string nation)
        {
            int tile;
            return OnSite(nation) && RimWorld17LiveCampaignController.Current.TryGetCityTile(
                RimWorld17CityDistrictMapController.Current.FindActiveDistrictSite().cityId, out tile)
                ? PhysicalCityComp11.RankAt(tile) : 0;
        }

        private void Rest(int now)
        {
            if (now >= stayUntil || String.IsNullOrEmpty(visit) || now % 2500 != 0) return;
            var site = RimWorld17CityDistrictMapController.Current.FindActiveDistrictSite();
            if (site == null || !OnSite(site.cultureKey)) return;
            foreach (Pawn p in site.Map.mapPawns.FreeColonistsSpawned)
                if (p.needs != null && p.needs.rest != null && !p.Awake()) p.needs.rest.CurLevel += VisitRank(site.cultureKey) == 4 ? 0.05f : 0.03f;
        }

        internal static int LocalPrice(string nation, int price)
        {
            int i = Nations11.Index(nation);
            if (price <= 0 || i < 0) return price;
            int goodwill;
            int extra = Surcharge(nation);
            if (!OnSite(nation) || !RimWorld17TechExchangeController.TryGetCultureGoodwill(nation, out goodwill))
                return checked((int)(((long)price * (100 + extra) + 99) / 100));
            return new DistrictOffer11(i, goodwill, extra).Price(price);
        }

        internal static IEnumerable<Gizmo> LocalGizmos(RimWorld17CityDistrictSite site)
        {
            if (site == null || !OnSite(site.cultureKey)) yield break;
            int i = Nations11.Index(site.cultureKey);
            if (i < 0) yield break;
            var o = new DistrictOffer11(i, 0, 0);
            foreach (Gizmo action in Current.People(site, o)) yield return action;
            yield return new Command_Action { defaultLabel = "現地の依頼を受ける", defaultDesc = "この国からの要請を引き受けます。",
                action = delegate
                {
                    if (OnSite(o.Nation)) Messages.Message(RimWorld17CulturalQuestBoardController.Current.AcceptQuest(o.Request),
                        MessageTypeDefOf.NeutralEvent, false);
                } };
            yield return new Command_Action { defaultLabel = o.Role + "を招く", defaultDesc = "この国の職人を本拠地に招きます。シルバー120が必要です。",
                action = delegate
                {
                    if (OnSite(o.Nation)) Messages.Message(RimWorld17DistrictEncounterAndHospitalityController.Current.InviteCulturalGuest(o.Nation),
                        MessageTypeDefOf.NeutralEvent, false);
                } };
        }
    }
}

