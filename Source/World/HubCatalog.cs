using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;
using K = Inheritance.Core.HubKey;
using Festivals = Inheritance.World.RimWorld17FestivalCalendarAndPlannerController;

namespace Inheritance.World
{
    internal sealed partial class HubPresenter
    {
        private void Nations(HubFrame f, int letters, K mode)
        {
            if (mode == K.Exchange && letters > 0)
            {
                f.Card(K.Letters, letters);
                f.Button(K.Reply, delegate
                {
                    var ctrl = RimWorld17DiplomacyWorldEventController.Current;
                    if (ctrl == null || !ctrl.OpenPendingDiplomacy()) Report(f.T(K.NoData));
                });
            }
            if (projection.Nations == null) return;
            foreach (NationOverviewRow nation in projection.Nations)
            {
                if (nation == null || Array.IndexOf(Cultures, nation.CultureKey) < 0) continue;
                f.Start(false, K.Powers, CanonicalCultureNames.Get(nation.CultureKey, ja));
                Goodwill(f, nation.CultureKey);
                if (mode == K.Powers)
                {
                    f.Line(K.Relation, f.T(K.Relation, nation.RelationScore, nation.ActiveCityCount), null,
                        (nation.RelationScore + 100f) / 200f);
                    f.Note(K.Capital, nation.CapitalCityName);
                    f.Line(K.Powers, nation.WarningBadge, null, -1f);
                    var visitors = RimWorld17CultureCaravanVisitorController.Current;
                    if (visitors != null)
                    {
                        f.Button(K.Invite, delegate { Report(visitors.RequestCulturalTradeCaravan(nation.CultureKey)); });
                        f.Button(K.Aid, delegate { Report(visitors.RequestAlliedMilitaryAid(nation.CultureKey, false)); });
                    }
                    continue;
                }
                bool connected = false;
                DiplomaticExchange(f, nation.CultureKey, ref connected);
                if (!connected) f.Jump(K.Treaties, K.Treaties);
            }
        }

        private void Borders(HubFrame f)
        {
            var overlay = RimWorld17WorldTerritoryOverlay.Current;
            if (overlay != null) f.Button(K.Territory, delegate { overlay.ToggleTerritoryColor(); });
            var district = RimWorld17CityDistrictMapController.Current;
            if (district != null && district.IsDistrictMapOpen)
            {
                f.Button(K.CloseCity, delegate
                {
                    var site = district.FindActiveDistrictSite();
                    if (site != null && site.HasMap && site.Map != null)
                        CameraJumper.TryJump(new GlobalTargetInfo(site.Map.Center, site.Map));
                });
                f.Button(K.Return, delegate { Report(district.ExitActiveDistrictMap()); });
            }
            if (projection.Cities == null) return;
            foreach (CityDetailCard city in projection.Cities)
            {
                if (city == null) continue;
                string owner = f.T(K.NoData);
                if (projection.Nations != null)
                    foreach (NationOverviewRow nation in projection.Nations)
                        if (nation != null && nation.NationId == city.OwnerNationId) owner = nation.DisplayName;
                f.Start(city.IsOccupied, K.Borders, f.T(K.GoalText, city.CityName, owner));
                f.Button(K.Focus, delegate
                {
                    var ctrl = RimWorld17LiveCampaignController.Current;
                    if (ctrl == null || !ctrl.FocusCityOnWorldMap(city.CityId)) Report(f.T(K.Disabled));
                });
            }
        }

        private void Calendar(HubFrame f, Festivals festival)
        {
            f.Note(K.Season);
            K[] labels = { K.Spring, K.Summer, K.Autumn, K.Winter };
            int[,] counts = new int[4,6];
            if (festival != null && festival.History != null)
                foreach (var entry in festival.History)
                    if (entry != null && entry.Season >= 0 && entry.Season < 4 && entry.Culture >= 0 && entry.Culture < 6)
                        counts[entry.Season, entry.Culture]++;
            for (int season = 0; season < 4; season++)
            {
                f.Card(labels[season]);
                for (int nation = 0; nation < 6; nation++)
                    f.Note(K.FestivalRow, CanonicalCultureNames.Get(Festivals.Keys[nation], ja), counts[season,nation]);
            }
        }

        private static void Heirlooms(HubFrame f)
        {
            List<ThingDef> things = new List<ThingDef>();
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
                if (def.defName.StartsWith("INH_Heirloom_", StringComparison.Ordinal)) things.Add(def);
            f.Note(K.Collection, things.Count);
            foreach (ThingDef def in things)
            {
                f.Start(false, K.Relics, def.label);
                f.Line(K.Relics, def.description, null, -1f);
            }
        }

        private static void Genes(HubFrame f)
        {
            if (!RimWorld17CampaignPresetAndBalanceController.UseBiotech()) { f.Note(K.GenOff); return; }
            int count = 0;
            foreach (GeneDef gene in DefDatabase<GeneDef>.AllDefsListForReading)
                if (gene.defName.StartsWith("INH_", StringComparison.Ordinal)) count++;
            List<XenotypeDef> types = new List<XenotypeDef>();
            foreach (XenotypeDef def in DefDatabase<XenotypeDef>.AllDefsListForReading)
                if (def.defName.StartsWith("INH_Xeno_", StringComparison.Ordinal)) types.Add(def);
            f.Note(K.Genes, count, types.Count);
            foreach (XenotypeDef def in types)
            {
                f.Start(false, K.Genetics, def.label);
                if (!String.IsNullOrEmpty(def.description)) f.Line(K.Genetics, def.description, null, -1f);
            }
        }
    }
}
