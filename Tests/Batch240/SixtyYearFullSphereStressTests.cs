using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Inheritance.Core;
using Inheritance.World;
using Inheritance.Colony;

// Offline scenario. The coupling below is a test driver, not a game balance specification.
public static class SixtyYearFullSphereStressTests
{
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
    private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static long checks;

    private static void Check(bool ok, string message)
    {
        checks++;
        if (!ok) throw new InvalidOperationException(message);
    }

    private static void Reject(Action action, string label)
    {
        bool rejected = false;
        try { action(); }
        catch (ArgumentException) { rejected = true; }
        catch (NotSupportedException) { rejected = true; }
        Check(rejected, label);
    }

    private static void CheckUnique(IEnumerable<string> ids, string label)
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in ids) Check(seen.Add(id), label + " duplicate " + id);
    }

    private static List<string> Simulate(int presetIndex)
    {
        List<CampaignDlcState> states = new List<CampaignDlcState>();
        foreach (string dlc in Dlcs) states.Add(new CampaignDlcState(dlc, true, true));
        CampaignPresetScalingContractModel preset = CampaignPresetScalingContractModel.FromPreset((CampaignScalingPreset)presetIndex, states);
        SwarmFourStageMembraneModel swarm = new SwarmFourStageMembraneModel(0, 0, 0, Nations, Dlcs);
        CityHospitalityAndMarketCycleModel city = new CityHospitalityAndMarketCycleModel(0, Dlcs);
        GenerationalLineageContinuityModel lineage = new GenerationalLineageContinuityModel(Dlcs);
        lineage = lineage.Register(0, "founder-event", "person0", "Founder", Cultures[0], LineageRole.Founder, null);
        DelegatedCrisisLogisticsTimingModel crisis = new DelegatedCrisisLogisticsTimingModel(0, 10000, 10000, 10000, 10000, Dlcs, new CrisisLogisticsAssignment[0], new CrisisLogisticsEvent[0], new CrisisLogisticsSpecialty[0]);
        for (int i = 0; i < 5; i++) crisis = crisis.Assign(new CrisisLogisticsAssignment("worker" + i, (CrisisLogisticsSpecialty)i, false, false, 10, CrisisLogisticsPassion.Major, 0));
        List<string> daily = new List<string>();
        int stageMask = 0, choiceMask = 0, kindMask = 0, encounters = 0, guests = 0, crises = 0, successions = 0;
        string parent = "person0";
        for (int day = 1; day <= 3600; day++)
        {
            HospitalityMarket previousMarket = city.Market(Cultures[day % 6]);
            int threat = (int)((day * preset.SwarmPacing * 7m + previousMarket.Food + 1m) % 1001m);
            int membrane = (day * 3) % 101;
            int research = Math.Min(100, day / 36);
            swarm = swarm.WithProgress(threat, membrane, research);
            if (day % 60 == 0) swarm = swarm.ExecuteJointDefense();
            stageMask |= 1 << (swarm.Stage - 1);
            city = city.AdvanceTo(day);
            crisis = crisis.AdvanceTo(day);
            if (day % 30 == 0)
            {
                string id = "guest" + day;
                city = city.Invite(id, Cultures[(day / 30) % 6], 120);
                guests++;
            }
            if (day % 15 == 0)
            {
                string id = "encounter" + day;
                city = city.DrawEncounter(id, Cultures[(day / 15) % 6]);
                int diplomacyChoice = (int)((day / 15) * preset.DiplomacyGain) % 3;
                city = city.ResolveEncounter(id, (HospitalityChoice)(1 + diplomacyChoice), 100);
                encounters++;
            }
            if (day % 60 == 0)
            {
                CrisisLogisticsSpecialty site = (CrisisLogisticsSpecialty)((day / 60) % 5);
                CrisisLogisticsKind kind = (CrisisLogisticsKind)((day / 60) % 3);
                crisis = crisis.Trigger(site, kind);
                // Preset affects deterministic crisis response selection; no random runtime state.
                int selector = (int)((day / 60) * preset.DelegatedCrisis) % 3;
                CrisisLogisticsChoice choice = (CrisisLogisticsChoice)selector;
                choiceMask |= 1 << selector;
                kindMask |= 1 << (int)kind;
                crisis = crisis.Resolve(site, choice, 0);
                if (crisis.IsSuspended(site))
                {
                    crisis = crisis.Resume(site);
                    crisis = crisis.Assign(new CrisisLogisticsAssignment("replacement" + day, site, false, false, 10, CrisisLogisticsPassion.Major, day));
                }
                crises++;
            }
            if (day % 600 == 0)
            {
                string child = "person" + (day / 600);
                lineage = lineage.Register(day, "birth" + day, child, "Heir " + day, Cultures[(day / 600) % 6], LineageRole.StarChild, parent);
                lineage = lineage.Succeed(day, "succession" + day, child);
                lineage = lineage.RecordDeath(day, "death" + day, parent);
                parent = child;
                successions++;
            }
            Check(swarm.ThreatPoints >= 0 && swarm.ThreatPoints <= 1000 && swarm.MembranePercent >= 0 && swarm.MembranePercent <= 100 && swarm.ResearchPercent >= 0 && swarm.ResearchPercent <= 100 && swarm.Stage >= 1 && swarm.Stage <= 4, "swarm bounds day " + day);
            Check(city.Day == day && city.ActiveGuestCount <= 2 && city.Guests.Count == guests && city.Encounters.Count == encounters, "city counts day " + day);
            int expectedMilestones = Math.Max(0, (day - 5) / 30) + Math.Max(0, (day - 10) / 30);
            Check(city.Milestones.Count == expectedMilestones, "guest milestones day " + day);
            Check(crisis.Tick == day && crisis.Crises.Count == 0 && crisis.Steel >= 0 && crisis.Meals >= 0 && crisis.Medicine >= 0 && crisis.HerbalMedicine >= 0, "crisis state day " + day);
            Check(lineage.CurrentGeneration == successions + 1 && lineage.People.Count == successions + 1, "lineage day " + day);
            StringBuilder row = new StringBuilder();
            row.Append(day).Append('|').Append(swarm.ToXml()).Append('|');
            for (int i = 0; i < Cultures.Length; i++)
            {
                HospitalityMarket market = city.Market(Cultures[i]);
                Check(market.Cycle == day / 5 && market.Food >= -1 && market.Food <= 1 && market.Steel >= -1 && market.Steel <= 1 && market.Medicine >= -1 && market.Medicine <= 1 && market.Crafts >= -1 && market.Crafts <= 1, "market bounds day " + day);
                row.Append(market.Cycle).Append(',').Append(market.Food).Append(',').Append(market.Steel).Append(',').Append(market.Medicine).Append(',').Append(market.Crafts).Append(';');
            }
            // Every history-changing event falls on a 15-day boundary; other days change only day/tick and swarm/market.
            if (day % 15 == 0)
            {
                string s = swarm.ToXml(), c = city.ToXml(), l = lineage.ToXml(), d = crisis.Serialize(), p = preset.ToXml();
                Check(SwarmFourStageMembraneModel.FromXml(s).ToXml() == s, "swarm round trip");
                Check(CityHospitalityAndMarketCycleModel.FromXml(c).ToXml() == c, "city round trip");
                Check(GenerationalLineageContinuityModel.FromXml(l).ToXml() == l, "lineage round trip");
                Check(DelegatedCrisisLogisticsTimingModel.Deserialize(d).Serialize() == d, "crisis round trip");
                Check(CampaignPresetScalingContractModel.FromXml(p).ToXml() == p, "preset round trip");
                List<string> ids = new List<string>();
                foreach (HospitalityGuest x in city.Guests) ids.Add(x.Id);
                CheckUnique(ids, "guest"); ids.Clear();
                foreach (HospitalityEncounter x in city.Encounters) ids.Add(x.Id);
                CheckUnique(ids, "encounter"); ids.Clear();
                foreach (LineagePerson x in lineage.People) ids.Add(x.Id);
                CheckUnique(ids, "person"); ids.Clear();
                foreach (LineageHistoryEntry x in lineage.History) ids.Add(x.Id);
                CheckUnique(ids, "lineage event"); ids.Clear();
                foreach (CrisisLogisticsAssignment x in crisis.Assignments) ids.Add(x.ThingId);
                CheckUnique(ids, "assignment");
                row.Append('|').Append(c).Append('|').Append(l).Append('|').Append(d).Append('|').Append(p);
            }
            daily.Add(row.ToString());
        }
        Check(stageMask == 15 && choiceMask == 7 && kindMask == 7 && guests == 120 && encounters == 240 && crises == 60 && successions == 6, "coverage");
        Console.WriteLine("preset={0} days=3600 stages=4 guests={1} encounters={2} crises={3} successions={4}", presetIndex, guests, encounters, crises, successions);
        return daily;
    }

    public static int Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            Reject(delegate { new SwarmFourStageMembraneModel(0, 0, 0, new string[0], new string[] { "Anomaly" }); }, "swarm excluded DLC");
            Reject(delegate { new GenerationalLineageContinuityModel(new string[] { "Anomaly" }); }, "lineage excluded DLC");
            Reject(delegate { new CityHospitalityAndMarketCycleModel(0, new string[] { "Anomaly" }); }, "city excluded DLC");
            Reject(delegate { new CampaignDlcState("Anomaly", true, true); }, "preset excluded DLC");
            Reject(delegate { new DelegatedCrisisLogisticsTimingModel(0, 0, 0, 0, 0, new string[] { "Anomaly" }, new CrisisLogisticsAssignment[0], new CrisisLogisticsEvent[0], new CrisisLogisticsSpecialty[0]); }, "crisis excluded DLC");
            for (int p = 0; p < 3; p++)
            {
                List<string> first = Simulate(p), second = Simulate(p);
                Check(first.Count == 3600 && second.Count == first.Count, "day count");
                for (int i = 0; i < first.Count; i++) Check(first[i] == second[i], "determinism preset " + p + " day " + (i + 1));
            }
            Console.WriteLine("PASS checks={0}; repeated daily comparisons=10800/10800", checks);
            return 0;
        }
        catch (Exception e) { Console.WriteLine("FAIL: " + e); return 1; }
    }
}
