using System;
using System.Linq;
using System.Collections.Generic;
using Inheritance.Core;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class WorldUiViewModelProjectionTests
    {
        static InheritanceCampaignFacade New() { return new InheritanceCampaignFacade("scope", "seed", InheritanceStartRoutes.CreateStandardEight()[0].Id); }
        static WorldUiDashboardProjection Project(InheritanceCampaignFacade c, UiLanguage l) { return WorldUiViewModelProjector.ProjectDashboard(c, l); }
        static CityDetailCard City(WorldUiDashboardProjection p) { return p.Cities.First(x => x.CityId == "irontree-4"); }
        static void Text(string s)
        {
            PureAssert.IsFalse(String.IsNullOrWhiteSpace(s));
            foreach (string bad in new[] { "Exception", "HostileNation", "CityEvacuated", "System.", "AnomalyUnsupported", "envoy-dip:" }) PureAssert.IsFalse(s.Contains(bad));
        }
        static void Check(InheritanceCampaignFacade c, int day)
        {
            var ja = Project(c, UiLanguage.Japanese); var en = Project(c, UiLanguage.English);
            PureAssert.IsFalse(ja.IsFaulted); PureAssert.IsFalse(en.IsFaulted);
            PureAssert.AreEqual(day, ja.CampaignDay); PureAssert.AreEqual(day, en.CampaignDay);
            PureAssert.AreEqual(6, ja.Nations.Count); PureAssert.AreEqual(24, ja.Cities.Count);
            PureAssert.AreEqual(ja.Nations.Count, en.Nations.Count); PureAssert.AreEqual(ja.Cities.Count, en.Cities.Count);
            PureAssert.AreEqual(ja.ActiveDlcBadges.Count, en.ActiveDlcBadges.Count);
            for (int i = 0; i < ja.Nations.Count; i++)
            {
                var a = ja.Nations[i]; var b = en.Nations[i];
                PureAssert.AreEqual(a.NationId, b.NationId); PureAssert.AreEqual(a.ActiveCityCount, b.ActiveCityCount); PureAssert.AreEqual(a.IsTemporaryCapital, b.IsTemporaryCapital);
                foreach (string s in new[] { a.DisplayName, a.StanceLabel, a.CapitalCityName, a.WarningBadge, a.NextRecommendedActionText, b.DisplayName, b.StanceLabel, b.CapitalCityName, b.WarningBadge, b.NextRecommendedActionText }) Text(s);
            }
            for (int i = 0; i < ja.Cities.Count; i++)
            {
                var a = ja.Cities[i]; var b = en.Cities[i]; PureAssert.AreEqual(a.CityId, b.CityId); PureAssert.AreEqual(a.OwnerNationId, b.OwnerNationId);
                PureAssert.AreEqual(a.CanVisitDistrict, b.CanVisitDistrict); PureAssert.AreEqual(a.IsOccupied, b.IsOccupied); PureAssert.AreEqual(5, a.AvailableEnvoyActions.Count); PureAssert.AreEqual(a.AvailableEnvoyActions.Count, b.AvailableEnvoyActions.Count);
                foreach (string s in new[] { a.CityName, a.TierLabel, a.VisitBlockedReason, b.CityName, b.TierLabel, b.VisitBlockedReason }) Text(s);
                for (int j = 0; j < 5; j++) { var x = a.AvailableEnvoyActions[j]; var y = b.AvailableEnvoyActions[j]; PureAssert.AreEqual(x.ActionKind, y.ActionKind); PureAssert.AreEqual(x.Enabled, y.Enabled); PureAssert.AreEqual(x.CooldownTicksRemaining, y.CooldownTicksRemaining); Text(x.Label); Text(y.Label); Text(x.DisabledReason); Text(y.DisabledReason); }
            }
            foreach (string s in new[] { ja.FaultBanner, en.FaultBanner, ja.SwarmBanner.PhaseLabel, en.SwarmBanner.PhaseLabel, ja.SwarmBanner.ActivePressureSummary, en.SwarmBanner.ActivePressureSummary, ja.SwarmBanner.RecommendedPrepText, en.SwarmBanner.RecommendedPrepText }) Text(s);
            PureAssert.AreEqual(ja.ProjectionDigest, Project(c, UiLanguage.Japanese).ProjectionDigest); PureAssert.AreEqual(en.ProjectionDigest, Project(c, UiLanguage.English).ProjectionDigest);
            PureAssert.AreNotEqual(ja.ProjectionDigest, en.ProjectionDigest); PureAssert.AreEqual(64, ja.ProjectionDigest.Length);
            PureAssert.IsTrue(ja.ProjectionDigest.All(x => "0123456789abcdef".Contains(x)));
        }
        static void Mutated(InheritanceCampaignFacade c, Action change) { string before = Project(c, UiLanguage.English).ProjectionDigest; change(); PureAssert.AreNotEqual(before, Project(c, UiLanguage.English).ProjectionDigest); }
        static DistrictVisitSessionSnapshot Visit(InheritanceCampaignFacade c)
        {
            c.World.ChangeDiplomacy("ally", "starmound", "irontree", DiplomacyStance.Allied, 40, 0, 0);
            return c.Visits.EnterCity(c.World, "enter", "party", "starmound", "irontree-4", 0);
        }
        public static void Register(TestSuiteRunner r)
        {
            foreach (int value in new[] { 0, 10, 30 }) { int day = value; r.Add("ui/day/" + day, delegate { var c = New(); c.AdvanceCampaignDays(day); Check(c, day); }); }
            foreach (int value in new[] { 0, 199, 200, 399, 400, 649, 650, 849, 850, 1000 })
            {
                int points = value; r.Add("ui/threat/" + points, delegate { var c = New(); if (points != 0) c.World.AdvanceReductionThreat("threat", points, 0); Check(c, 0); var b = Project(c, UiLanguage.English).SwarmBanner; PureAssert.AreEqual(points, b.ThreatIndex); PureAssert.AreEqual(points < 200 ? SwarmWarningLevel.Calm : points < 650 ? SwarmWarningLevel.Alert : SwarmWarningLevel.Critical, b.WarningLevel); });
            }
            foreach (UiLanguage value in new[] { UiLanguage.Japanese, UiLanguage.English })
            {
                UiLanguage l = value;
                r.Add("ui/occupied/" + l, delegate { var c = New(); Mutated(c, delegate { c.World.RecordCityCapture("capture", "irontree-4", "starmound", 0); }); var p = Project(c, l); PureAssert.IsTrue(City(p).IsOccupied); PureAssert.AreEqual("starmound", City(p).OwnerNationId); PureAssert.IsTrue(p.Nations.First(x => x.NationId == "irontree").IsTemporaryCapital); Check(c, 0); });
                r.Add("ui/evacuated/" + l, delegate { var c = New(); Mutated(c, delegate { c.World.EvacuateCity("evac", "irontree-4", 0); }); var p = Project(c, l); PureAssert.IsFalse(City(p).CanVisitDistrict); PureAssert.IsTrue(p.Nations.First(x => x.NationId == "irontree").IsTemporaryCapital); Check(c, 0); });
                r.Add("ui/reclaimed/" + l, delegate { var c = New(); c.World.EvacuateCity("evac", "irontree-4", 0); Mutated(c, delegate { c.World.ReclaimCity("reclaim", "irontree-4", 0); }); PureAssert.IsFalse(Project(c, l).Nations.First(x => x.NationId == "irontree").IsTemporaryCapital); Check(c, 0); });
                r.Add("ui/visit/" + l, delegate { var c = New(); PureAssert.IsFalse(City(Project(c, l)).CanVisitDistrict); Mutated(c, delegate { Visit(c); }); var city = City(Project(c, l)); PureAssert.IsTrue(city.CanVisitDistrict); PureAssert.IsTrue(city.AvailableEnvoyActions[1].Enabled); Check(c, 0); });
                r.Add("ui/hostile/" + l, delegate { var c = New(); Visit(c); c.World.ChangeDiplomacy("hostile", "starmound", "irontree", DiplomacyStance.Hostile, -60, 0, 0); var city = City(Project(c, l)); PureAssert.IsFalse(city.CanVisitDistrict); Text(city.VisitBlockedReason); Check(c, 0); });
                r.Add("ui/cooldown-active/" + l, delegate { var c = New(); var v = Visit(c); c.Visits.ExecuteEnvoyAction(c.World, "trade", v.Id, EnvoyActionKind.NegotiateTradeCharter, CityDistrictKind.MarketSquare, null, 1, 0); c.Visits.ExecuteEnvoyAction(c.World, "festival", v.Id, EnvoyActionKind.HostCulturalFestival, CityDistrictKind.CouncilSeat, null, 1, 0); var a = City(Project(c, l)).AvailableEnvoyActions; PureAssert.AreEqual(300000L, a[2].CooldownTicksRemaining); PureAssert.AreEqual(600000L, a[3].CooldownTicksRemaining); Check(c, 0); });
                r.Add("ui/cooldown-expired/" + l, delegate { var c = New(); var v = Visit(c); c.Visits.ExecuteEnvoyAction(c.World, "trade", v.Id, EnvoyActionKind.NegotiateTradeCharter, CityDistrictKind.MarketSquare, null, 1, 0); c.Visits.ExecuteEnvoyAction(c.World, "festival", v.Id, EnvoyActionKind.HostCulturalFestival, CityDistrictKind.CouncilSeat, null, 1, 0); c.AdvanceCampaignDays(10); var actions = City(Project(c, l)).AvailableEnvoyActions; PureAssert.AreEqual(0L, actions[2].CooldownTicksRemaining); PureAssert.AreEqual(0L, actions[3].CooldownTicksRemaining); Check(c, 10); });
                r.Add("ui/null-facade/" + l, delegate { var p = Project(null, l); PureAssert.IsTrue(p.IsFaulted); PureAssert.AreEqual(0, p.Nations.Count); PureAssert.AreEqual(0, p.Cities.Count); PureAssert.AreEqual(0, p.ActiveDlcBadges.Count); Text(p.FaultBanner); PureAssert.AreEqual(64, p.ProjectionDigest.Length); });
                r.Add("ui/faulted-facade/" + l, delegate { var c = New(); c.World.AdvanceReductionThreat("future", 1, 1); var p = Project(c, l); PureAssert.IsTrue(p.IsFaulted); PureAssert.AreEqual(0, p.Nations.Count); PureAssert.AreEqual(0, p.Cities.Count); PureAssert.AreEqual(0, p.ActiveDlcBadges.Count); Text(p.FaultBanner); });
                r.Add("ui/corrupt-visit-facade/" + l, delegate { var c = New(); Visit(c); c.Visits.Journal.First().Digest = "invalid"; var p = Project(c, l); PureAssert.IsTrue(p.IsFaulted); PureAssert.AreEqual(0, p.Nations.Count); PureAssert.AreEqual(0, p.Cities.Count); Text(p.FaultBanner); });
            }
            foreach (int maskValue in Enumerable.Range(0, 16)) foreach (bool anomalyValue in new[] { false, true }) foreach (int routeValue in Enumerable.Range(0, 8))
            {
                int mask = maskValue, route = routeValue; bool anomaly = anomalyValue;
                r.Add("ui/routes/" + mask + "/" + anomaly + "/" + route, delegate {
                    var dlc = DlcDetectionContract.Capture((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0, (mask & 8) != 0, anomaly, false);
                    var ja = WorldUiViewModelProjector.ProjectStartRoutes(dlc, UiLanguage.Japanese); var en = WorldUiViewModelProjector.ProjectStartRoutes(dlc, UiLanguage.English);
                    PureAssert.AreEqual(8, ja.Count); PureAssert.AreEqual(ja.Count, en.Count); PureAssert.AreEqual(8, ja.Select(x => x.RouteId).Distinct().Count());
                    var a = ja[route]; var b = en[route]; PureAssert.AreEqual(a.RouteId, b.RouteId); PureAssert.AreEqual((mask & 4) != 0 && !anomaly, a.IsAvailableUnderCurrentDlc); PureAssert.AreEqual(a.IsAvailableUnderCurrentDlc, b.IsAvailableUnderCurrentDlc);
                    foreach (string s in new[] { a.Title, a.Summary, a.RequiredPacksSummary, a.UnavailableReason, b.Title, b.Summary, b.RequiredPacksSummary, b.UnavailableReason }) Text(s);
                });
            }
            r.Add("ui/null-dlc", delegate { PureAssert.Throws<ArgumentNullException>(delegate { WorldUiViewModelProjector.ProjectStartRoutes(null, UiLanguage.English); }); });
            r.Add("ui/live-dlc-base-only", delegate {
                var c = New();
                var dlc = DlcDetectionContract.Capture(false, false, false, false, false, false);
                var p = WorldUiViewModelProjector.ProjectDashboard(c, UiLanguage.Japanese, dlc, false);
                PureAssert.IsFalse(p.IsFaulted);
                PureAssert.AreEqual(6, p.Nations.Count);
                PureAssert.AreEqual(0, p.ActiveDlcBadges.Count);
            });
            r.Add("ui/live-dlc-subset", delegate {
                var c = New();
                var dlc = DlcDetectionContract.Capture(true, false, true, false, false, false);
                var p = WorldUiViewModelProjector.ProjectDashboard(c, UiLanguage.English, dlc, false);
                PureAssert.IsFalse(p.IsFaulted);
                PureAssert.AreEqual(2, p.ActiveDlcBadges.Count);
                PureAssert.IsTrue(p.ActiveDlcBadges.Contains("Royalty"));
                PureAssert.IsTrue(p.ActiveDlcBadges.Contains("Biotech"));
            });
        }
    }
}
