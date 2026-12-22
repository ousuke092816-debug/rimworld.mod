using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;
using Inheritance.Colony;
using Ledger = Inheritance.World.CulturalDiplomacyTreatyLedgerModel;
using Doctrine = Inheritance.World.ReductionSwarmInvasionDoctrineModel;
using Pacing = Inheritance.World.LiraNarrativeTensionPacingModel;
using PaceXml = Inheritance.World.LiraNarrativeTensionPacingXml;
using Border = Inheritance.World.SphereBorderFrictionAndCorridorModel;
using Economy = Inheritance.World.SphereEconomicInflationAndTaxModel;
using Flow = Inheritance.World.RefugeeEvacuationFlowAndShelterModel;
using Family = Inheritance.Colony.SixSpeciesCrossCultureInheritanceModel;
using Quota = Inheritance.Colony.DelegatedColonyQuotaAndCrisisModel;
using Home = Inheritance.Colony.HomeOnThisWorldVictoryMilestoneModel;
using Planner = Inheritance.Core.SaveSchemaV1ToV9MigrationPlannerModel;

internal static class Wave11TrueTenModel500YAnd2000FuzzTests
{
    private static readonly string[] Packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Charter = { "charter_open_hearth", "charter_living_archive", "charter_mutual_shield" };
    private static readonly int[] Weights = { 1, 0, 2, 0, 2, 1, 2, 1, 0 };
    private const string Expected = "2f7b6f919a5cf4fcbeb17771cce816804fedbe92f106dbaa6a4b381f6dc8da43";
    private static int passed;
    private static string phase;

    private static void Require(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException(phase + " " + detail);
    }

    private static void Nonnegative(double value)
    {
        Require(!Double.IsNaN(value) && !Double.IsInfinity(value) && value >= 0, "invalid magnitude");
    }

    private static Doctrine Formation(int budget, int pressure, int season, string[] packs)
    {
        DoctrineUnit[] units = new DoctrineUnit[8];
        for (int i = 0; i < units.Length; ++i)
            units[i] = new DoctrineUnit("u" + i, i + 1, 1 + (i + pressure) % 4);
        return new Doctrine(budget, units, packs, new int[] { 20 + pressure, 25 + season, 30 },
            new int[] { pressure, season, pressure / 2 }, Weights);
    }

    private static Family Founder(int generation, int index, string[] packs)
    {
        return new Family(generation, new string[] { Nations[index] }, packs,
            new CrossCultureGene[] { new CrossCultureGene("link", 0, true) });
    }

    private static Home Milestones(int years, int deliveries, int generations, int trials,
        int peace, int returns, string[] packs)
    {
        HomeOnThisWorldPillar[] ps = {
            new HomeOnThisWorldPillar("years", years, 500),
            new HomeOnThisWorldPillar("deliveries", Math.Min(500, deliveries), 500),
            new HomeOnThisWorldPillar("generations", generations, 500),
            new HomeOnThisWorldPillar("trials", Math.Min(500, trials), 500),
            new HomeOnThisWorldPillar("peace", Math.Min(500, peace), 500),
            new HomeOnThisWorldPillar("returns", Math.Min(500, returns), 500)
        };
        return new Home(ps, packs, "Home on This World", Charter, HomeOnThisWorldEnding.SixNationMediation, false);
    }

    private static string Hash(string[] digests)
    {
        Require(digests.Length == 10, "component count");
        foreach (string s in digests) Require(s.Length == 64, "digest length");
        byte[] data = Encoding.UTF8.GetBytes(String.Join("\n", digests));
        using (SHA256 h = SHA256.Create())
            return BitConverter.ToString(h.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
    }

    // A fixture year has four 15-day seasons, two events per day. Only the second advances the day.
    private static string Endurance()
    {
        Ledger ledger = new Ledger(Packs);
        Pacing pace = new Pacing("six-hands-home", 0, 0, 7, 3, 0, Packs);
        Family family = Founder(0, 0, Packs);
        Quota quota = null;
        Planner.Snapshot backup = null;
        int trials = 0, returns = 0, deliveries = 0, peace = 0, crises = 0, seasons = 0;
        decimal currency = 1000m;
        int waiting = 0;
        const CulturalTreatyKind trade = CulturalTreatyKind.Trade;
        const string a = "Starmound", b = "Irontree";
        for (int step = 0; step < 60000; ++step)
        {
            phase = "step " + step;
            int day = step / 2, year = step / 120, season = step / 30 % 4;
            bool evening = step % 2 == 1, yearEnd = step % 120 == 119;
            int priorCrisis = backup == null ? 0 : Int32.Parse(backup.Fields["crisis"], CultureInfo.InvariantCulture);
            if (step % 120 == 0)
                ledger = ledger.Sign(a, b, trade, day, day + 60);
            if (step % 30 == 0)
            {
                ++seasons;
                quota = new Quota(b, day, priorCrisis, 2, Packs,
                    new DelegatedQuota[] { new DelegatedQuota("relief", "food", 40 + season * 5, 0, day + 3) });
            }
            if (step % 120 == 90)
                ledger = ledger.Breach(a, b, trade, day, b, 1 + priorCrisis);
            if (step % 120 == 110)
            {
                ledger = ledger.Resolve(a, b, trade, day);
                ++peace;
            }
            CulturalTreatyRecord pact = ledger.Treaties[0];
            bool open = pact.IsActiveOn(day);
            Require(ledger.Treaties.Count == 1 && open == (step % 120 < 90) &&
                pact.Penalty >= 0 && ledger.Day <= day, "treaty");

            int pressure = (open ? 1 : 12) + priorCrisis + pace.Tension / 20;
            Doctrine doctrine = Formation(200 + pressure, pressure, season, Packs);
            DoctrineTactic tactic = doctrine.SelectTactic();
            long spent = 0;
            foreach (DoctrineUnit unit in doctrine.Units) spent += (long)unit.Cost * unit.Count;
            Require(spent == doctrine.Spent && spent > 0 && spent + doctrine.Remaining == doctrine.Budget &&
                doctrine.Remaining >= 0 && doctrine.Score(tactic) >= 0, "formation");

            if (evening) pace = pace.Advance(1);
            bool trial = pace.Tension >= 70 + (int)tactic * 5;
            if (trial) { pace = pace.RecordTrial(); ++trials; }
            Require(pace.Day == (step + 1) / 2 && pace.Tension >= 0 && pace.Tension <= 100 &&
                pace.CooldownRemaining >= 0 && pace.CooldownRemaining <= 3, "pacing");
            int friction = open ? 10 : 50;
            int disruption = trial ? 100 : pace.Tension / 2 + pressure;
            SphereCorridor route = new SphereCorridor("road", a, b, SphereCorridorMode.Land,
                friction, 100 + season * 10, disruption);
            Border border = new Border(Packs, new SphereCorridor[] { route });
            int supply = checked((int)border.Supply(a, b));
            Require(supply == route.Capacity * (100 - friction) * (100 - disruption) / 10000 &&
                route.IsCut == trial, "capacity");

            SphereEconomicCity city = new SphereEconomicCity(b, 1m, 1m + (100 - supply) / 500m, supply, 0.1m);
            Economy economy = new Economy(new SphereEconomicCity[] { city }, Packs, season, 0.01m, currency, 5m, 1m);
            Nonnegative((double)economy.InflationIndex);
            Nonnegative((double)economy.StabilizedCurrencySupply);
            Require(economy.TotalTaxRevenue == supply / 10m && economy.StabilizationSpending >= 0m &&
                economy.StabilizationSpending <= 5m && economy.BondRepayment >= 0m, "economy");
            currency = economy.StabilizedCurrencySupply + economy.TotalTaxRevenue;

            int newArrivals = trial ? 12 : (open ? 0 : 2);
            Flow flow = new Flow(a, waiting + newArrivals, 1, 2, 1, supply / 5, open,
                new RefugeeShelterInput[] { new RefugeeShelterInput(b, 10 + (int)economy.TotalTaxRevenue, 0) }, Packs);
            Require(flow.Sheltered >= 0 && flow.Unsheltered >= 0 &&
                flow.Sheltered + flow.Unsheltered == flow.Displaced && flow.FoodDemand == 2L * flow.Displaced &&
                flow.SanitationDemand == flow.Displaced && flow.PlannedReturn == (open ? Math.Min(flow.Displaced, supply / 5) : 0),
                "evacuation");
            waiting = flow.RemainingAfterReturn;
            returns += flow.PlannedReturn;
            Require(waiting >= 0 && waiting + flow.PlannedReturn == flow.Displaced, "return balance");

            if (yearEnd)
            {
                Family partner = Founder(0, (year + 1) % 6, Packs);
                family = Family.Inherit(family, partner, new string[] { "link" });
            }
            int years = (step + 1) / 120;
            Require(family.Generation == years && family.Species.Count == Math.Min(6, years + 1) &&
                family.Metabolism == 0 && family.Genes.Count == 1, "ancestry");
            DelegatedQuota q = quota.Quotas[0];
            int amount = Math.Min(q.Target - q.Delivered, Math.Max(0, supply / 20 + family.Species.Count / 3 - flow.Unsheltered));
            if (amount > 0)
            {
                quota = quota.Deliver(q.Id, amount);
                if (q.Delivered + amount == q.Target) ++deliveries;
            }
            if (evening) quota = quota.AdvanceDay();
            if (quota.CrisisLevel > 0) ++crises;
            Require(quota.Day == pace.Day && quota.CrisisLevel >= 0 && quota.CrisisLevel <= 3 &&
                amount >= 0 && quota.Quotas[0].Delivered == q.Delivered + amount &&
                quota.Quotas[0].Delivered <= q.Target, "quota");

            Home home = Milestones(years, deliveries, family.Generation, trials, peace, returns, Packs);
            Require(home.Ready == (step == 59999), "early or missing ending");
            if (home.Ready) home = home.Declare();
            int version = Math.Min(9, year + 1);
            Planner.Snapshot input = new Planner.Snapshot(version, Packs, new Dictionary<string, string> {
                { "step", step.ToString() }, { "crisis", quota.CrisisLevel.ToString() },
                { "ready", home.Declared.ToString() }, { "waiting", waiting.ToString() }
            });
            Planner.Plan plan = Planner.CreatePlan(input, 9);
            Require(plan.Versions.Count == 10 - version && plan.Versions[0] == version &&
                plan.Versions[plan.Versions.Count - 1] == 9, "plan");
            backup = yearEnd ? plan.Rollback(Planner.Deserialize(Planner.Serialize(input))) : plan.Original;
            Require(backup.Fields["step"] == step.ToString() && backup.Fields["ready"] == home.Declared.ToString(),
                "checkpoint");
            ++passed;
            if (step == 59999)
            {
                Require(seasons == 2000 && crises > 0 && trials >= 500 && deliveries >= 500 &&
                    peace == 500 && returns >= 500 && home.GetEnding() == HomeOnThisWorldEnding.SixNationMediation &&
                    backup.Version == 9, "coverage");
                ++passed;
                Console.WriteLine("Years=500 Seasons={0} Steps={1} Trials={2} CrisisEvents={3} Deliveries={4} Returns={5}",
                    seasons, step + 1, trials, crises, deliveries, returns);
                string[] hashes = { ledger.Digest(), doctrine.Digest(), PaceXml.Digest(pace), border.Digest(),
                    economy.Digest(), flow.Digest(), family.Digest(), quota.Digest(), home.Digest(), Planner.Digest(backup) };
                for (int i = 0; i < hashes.Length; ++i) Console.WriteLine("Component{0}={1}", i + 1, hashes[i]);
                return Hash(hashes);
            }
        }
        throw new InvalidOperationException("No final state");
    }

    // Keep all other arguments valid. The same seed also produces a positive XML round trip.
    private static string Sample(int model, int seed, string[] packs, bool boundary)
    {
        int n = boundary ? (seed == 0 ? Int32.MinValue : -seed) : seed;
        switch (model)
        {
            case 0: return new Ledger(packs).Sign("Forge", "Skymark", CulturalTreatyKind.Trade, n, seed + 1).ToXml();
            case 1: return Formation(boundary ? n : 200 + seed, seed, 1, packs).ToXml();
            case 2: return PaceXml.Serialize(new Pacing("forge", n, seed, 1, 2, 0, packs));
            case 3: return new Border(packs, new SphereCorridor[] {
                new SphereCorridor("r", "Forge", "Skymark", SphereCorridorMode.Sea, n, 100, seed) }).ToXml();
            case 4: return new Economy(new SphereEconomicCity[] {
                new SphereEconomicCity("c", 1m, 1m, 10m, 0.1m) }, packs, n, 0m, seed, 1m, 1m).ToXml();
            case 5: return new Flow("c", n, 1, 2, 1, seed, true,
                new RefugeeShelterInput[] { new RefugeeShelterInput("s", 40, seed) }, packs).ToXml();
            case 6: return Founder(n, seed % 6, packs).ToXml();
            case 7: return new Quota("c", n, 1, 1, packs,
                new DelegatedQuota[] { new DelegatedQuota("q", "food", 40, seed, 3) }).ToXml();
            case 8: return Milestones(n, seed, seed, seed, 0, 0, packs).ToXml();
            case 9: return Planner.Serialize(new Planner.Snapshot(boundary ? n : seed % 9 + 1, packs,
                new Dictionary<string, string> { { "event", seed.ToString() } }));
            default: throw new InvalidOperationException("model");
        }
    }

    private static string Restore(int model, string xml)
    {
        switch (model)
        {
            case 0: return Ledger.FromXml(xml).ToXml();
            case 1: return Doctrine.FromXml(xml).ToXml();
            case 2: return PaceXml.Serialize(PaceXml.Deserialize(xml));
            case 3: return Border.FromXml(xml).ToXml();
            case 4: return Economy.FromXml(xml).ToXml();
            case 5: return Flow.FromXml(xml).ToXml();
            case 6: return Family.FromXml(xml).ToXml();
            case 7: return Quota.FromXml(xml).ToXml();
            case 8: return Home.FromXml(xml).ToXml();
            case 9: return Planner.Serialize(Planner.Deserialize(xml));
            default: throw new InvalidOperationException("model");
        }
    }

    private static string Inject(string valid, int seed)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        using (StringReader input = new StringReader(valid))
        using (XmlReader r = XmlReader.Create(input, settings))
        {
            r.MoveToContent();
            string definition = seed % 2 == 0 ? " [<!ENTITY x '" + seed + "'>]" : " SYSTEM 'urn:test:" + seed + "'";
            return "<!DOCTYPE " + r.Name + definition + ">" + valid;
        }
    }

    private static void Reject(Type expected, Action action)
    {
        try { action(); }
        catch (Exception e)
        {
            if (e.GetType() != expected) throw;
            ++passed;
            return;
        }
        throw new InvalidOperationException(phase + " accepted");
    }

    // Generate 40 distinct ordered prefixes from the four allowed packs.
    private static string[] InvalidList(int seed, int kind)
    {
        List<string> pool = new List<string>(Packs);
        List<string> list = new List<string>();
        int rank = seed % 24;
        while (pool.Count > 0)
        {
            int i = rank % pool.Count;
            rank /= pool.Count;
            list.Add(pool[i]);
            pool.RemoveAt(i);
        }
        if (seed >= 24) list.RemoveAt(3);
        list.Add(kind == 0 ? null : kind == 1 ? list[0] : "Anomaly");
        return list.ToArray();
    }

    private static void Fuzz()
    {
        for (int model = 0; model < 10; ++model)
        {
            int start = passed;
            for (int seed = 0; seed < 40; ++seed)
            {
                phase = "model " + (model + 1) + " seed " + seed;
                string valid = Sample(model, seed, Packs, false);
                Require(Restore(model, valid) == valid, "control");
                string injected = Inject(valid, seed);
                Reject(typeof(XmlException), delegate { Restore(model, injected); });
                Reject(typeof(ArgumentOutOfRangeException), delegate { Sample(model, seed, Packs, true); });
                for (int kind = 0; kind < 3; ++kind)
                {
                    string[] invalid = InvalidList(seed, kind);
                    bool nullError = kind == 0 && (model == 0 || model == 7 || model == 8);
                    Reject(nullError ? typeof(ArgumentNullException) : typeof(ArgumentException),
                        delegate { Sample(model, seed, invalid, false); });
                }
            }
            Require(passed - start == 200, "fuzz count");
            Console.WriteLine("Model{0} rejected={1}/200", model + 1, passed - start);
        }
    }

    public static int Main()
    {
        CultureInfo previous = System.Threading.Thread.CurrentThread.CurrentCulture;
        try
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            string digest = Endurance();
            Console.WriteLine("Final SHA-256=" + digest);
            Fuzz();
            phase = "final verification";
            Require(digest == Expected, "final digest");
            ++passed;
            Require(passed == 62002, "assertion count");
            Console.WriteLine("Batch509: {0} passed, 0 failed", passed);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(phase + " " + ex);
            Console.WriteLine("FAIL: Batch509 at " + phase);
            Console.WriteLine("Batch509: {0} passed, 1 failed", passed);
            return 1;
        }
        finally { System.Threading.Thread.CurrentThread.CurrentCulture = previous; }
    }
}
