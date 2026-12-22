using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Inheritance.World
{
    public sealed partial class RimWorld17ExchangeWorld11
    {
        private bool handlingPeople;

        private static bool CanReturn(RimWorld17CityDistrictSite site, Pawn pawn)
        {
            return pawn != null && !pawn.Dead && pawn.Spawned && pawn.Map == site.Map && pawn.RaceProps.Humanlike &&
                pawn.Faction == site.Faction && !pawn.Faction.IsPlayer && pawn.guest != null && pawn.HostFaction == Faction.OfPlayer &&
                (pawn.IsPrisonerOfColony || pawn.Downed) && !pawn.IsSlaveOfColony;
        }

        private void Handover(RimWorld17CityDistrictSite site, Pawn pawn)
        {
            if (handlingPeople || Scribe.mode != LoadSaveMode.Inactive || Current != this || !OnSite(site.cultureKey) ||
                site != RimWorld17CityDistrictMapController.Current.FindActiveDistrictSite() || !CanReturn(site, pawn)) return;
            string id = pawn.GetUniqueLoadID();
            if (String.IsNullOrWhiteSpace(id) || spent.Contains("return-" + id)) return;
            handlingPeople = true;
            try
            {
                Exchange11 reason = pawn.IsPrisonerOfColony ? Exchange11.Prisoner : Exchange11.Wounded;
                pawn.guest.SetGuestStatus(null);
                if (pawn.HostFaction != null || pawn.IsPrisonerOfColony || pawn.Faction != site.Faction || pawn.Dead ||
                    !pawn.Spawned || pawn.Map != site.Map) return;
                string error = Record(reason, site.cultureKey, id);
                Messages.Message(error == null ? "現地の担当者に引き渡しました。" : error,
                    error == null ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent, false);
            }
            finally { handlingPeople = false; }
        }

        private void Welcome(RimWorld17CityDistrictSite site, DistrictOffer11 offer)
        {
            if (handlingPeople || Current != this || Scribe.mode != LoadSaveMode.Inactive || !OnSite(offer.Nation) ||
                site != RimWorld17CityDistrictMapController.Current.FindActiveDistrictSite() || site.Faction.def.defName != offer.Faction) return;
            var quest = RimWorld17CulturalQuestBoardController.Current.FindState(offer.Request);
            string key = "migrant-" + offer.Nation;
            if (quest == null || !quest.completed || spent.Contains(key)) return;
            var species = DefDatabase<ThingDef>.GetNamedSilentFail("INH_Species_" + Nations11.Pascal(Nations11.Index(offer.Nation)));
            PawnKindDef kind = null;
            foreach (var candidate in DefDatabase<PawnKindDef>.AllDefsListForReading)
                if (species != null && candidate.race == species && !candidate.isFighter && candidate.race.race.Humanlike)
                { kind = candidate; break; }
            IntVec3 cell;
            if (kind == null || !CellFinder.TryFindRandomCellNear(site.Map.Center, site.Map, 12,
                delegate(IntVec3 x) { return x.Standable(site.Map) && x.GetFirstPawn(site.Map) == null; }, out cell))
            {
                Messages.Message("この地区で移住希望者が見つかりませんでした。", MessageTypeDefOf.RejectInput, false);
                return;
            }
            handlingPeople = true;
            try
            {
                Pawn newcomer = PawnGenerator.GeneratePawn(kind, site.Faction);
                if (newcomer == null || newcomer.Spawned || newcomer.Dead || newcomer.def != species) return;
                spent.Add(key);
                GenSpawn.Spawn(newcomer, cell, site.Map);
                newcomer.SetFaction(Faction.OfPlayer);
                Messages.Message(newcomer.LabelShort + "が開拓団に加わりました。帰りのキャラバンに迎えましょう。",
                    MessageTypeDefOf.PositiveEvent, false);
            }
            finally { handlingPeople = false; }
        }

        internal IEnumerable<Gizmo> People(RimWorld17CityDistrictSite site, DistrictOffer11 offer)
        {
            var board = RimWorld17CulturalQuestBoardController.Current;
            var q = board == null ? null : board.FindState(offer.Request);
            if (q != null && q.completed && !spent.Contains("migrant-" + offer.Nation))
                yield return new Command_Action { defaultLabel = "移住希望者を迎える",
                    defaultDesc = "この国の依頼を終えたお礼に、一度だけ現地の住民を開拓団に迎えます。",
                    action = delegate { Welcome(site, offer); } };
            foreach (Pawn p in site.Map.mapPawns.AllPawnsSpawned)
            {
                if (!CanReturn(site, p) || spent.Contains("return-" + p.GetUniqueLoadID())) continue;
                Pawn person = p;
                yield return new Command_Action { defaultLabel = person.LabelShort + "を返還する",
                    defaultDesc = "この国の捕虜または負傷者の身柄を現地で引き渡します。",
                    action = delegate { Handover(site, person); } };
            }
        }
    }
}
