using System;
using System.Collections.Generic;

namespace Inheritance.World
{
    public sealed partial class RimWorld17LiveCampaignController
    {
        // A district must bind to one active visit for this party, city and current host.
        internal DistrictAccessReport DistrictAccess(string cityId, out string active)
        {
            active = null;
            RimWorld17InheritanceRuntimeHost host = CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null) return null;
            InheritanceCampaignFacade campaign = host.Campaign;
            if (campaign.Visits.IsFaulted) return null;
            if (RimWorld17ExchangeWorld11.Independent) return RimWorld17ExchangeWorld11.Current.SettlerAccess(cityId, out active);
            string visitor = GetPlayerNationId(campaign);
            DistrictAccessReport access = campaign.Visits.EvaluateAccess(campaign.World, visitor, cityId, campaign.CurrentTick);
            if (!access.EntryAllowed) return null;
            HashSet<string> closed = new HashSet<string>(StringComparer.Ordinal);
            foreach (VisitOperation op in campaign.Visits.Journal)
                if (op.Kind == "depart" || op.Kind == "expel") closed.Add(op.A);
            foreach (VisitOperation op in campaign.Visits.Journal)
            {
                if (op.Kind != "enter" || op.D != cityId || closed.Contains(op.Id)) continue;
                if (active != null || op.A != "player-envoy-" + cityId || op.B != visitor ||
                    op.C != access.HostNationId || op.Tick > campaign.CurrentTick) return null;
                active = op.Id;
            }
            return access;
        }

        internal string BeginDistrictVisit(DistrictAccessReport access)
        {
            if (RimWorld17ExchangeWorld11.Independent) return RimWorld17ExchangeWorld11.Current.StartSettler(access.CityId);
            InheritanceCampaignFacade campaign = CurrentRuntimeHost.Campaign;
            return campaign.Visits.EnterCity(campaign.World, NextCause("ui-enter"), "player-envoy-" + access.CityId,
                access.VisitorNationId, access.CityId, campaign.CurrentTick).Id;
        }

        internal bool EndDistrictVisit(string cityId, string id)
        {
            if (String.IsNullOrEmpty(id)) return true; // Legacy map: never guess a visit.
            if (id.StartsWith("inh11-visit-", StringComparison.Ordinal)) return RimWorld17ExchangeWorld11.Current.EndSettler(cityId, id);
            RimWorld17InheritanceRuntimeHost host = CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null) return false;
            InheritanceCampaignFacade campaign = host.Campaign;
            bool found = false;
            foreach (VisitOperation op in campaign.Visits.Journal)
            {
                if ((op.Kind == "depart" || op.Kind == "expel") && op.A == id) return true;
                if (op.Kind == "enter" && op.Id == id && op.D == cityId &&
                    op.A == "player-envoy-" + cityId && op.B == GetPlayerNationId(campaign)) found = true;
            }
            if (!found) return false;
            DistrictVisitSessionSnapshot ended = campaign.Visits.DepartCity(NextCause("ui-depart"), id, campaign.CurrentTick);
            return ended.Id == id && ended.Phase == VisitSessionPhase.Departed;
        }

        internal bool TryDistrictGoodwill(DistrictAccessReport access, int amount, out int gain)
        {
            gain = 0;
            if (access.VisitorNationId == access.HostNationId || amount <= 0) return false;
            InheritanceCampaignFacade campaign = CurrentRuntimeHost.Campaign;
            if (RimWorld17ExchangeWorld11.Independent)
            {
                int oldValue, newValue;
                if (!RimWorld17TerritoryGovernanceAndIndependenceController.ReadGoodwill(access.HostNationId, out oldValue)) return false;
                ImproveNationRelation(access.HostNationId, amount);
                if (!RimWorld17TerritoryGovernanceAndIndependenceController.ReadGoodwill(access.HostNationId, out newValue)) return false;
                gain = newValue - oldValue;
                return gain > 0;
            }
            int before = campaign.World.GetRelation(access.VisitorNationId, access.HostNationId).Goodwill;
            if (before >= 100) return false;
            ImproveNationRelation(access.HostNationId, amount);
            gain = campaign.World.GetRelation(access.VisitorNationId, access.HostNationId).Goodwill - before;
            return gain > 0;
        }
    }
}
