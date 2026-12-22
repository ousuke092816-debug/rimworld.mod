using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class EnemyReplacementReachabilityTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(string name, bool condition)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject(string name, Action action)
    {
        try { action(); Check(name, false); }
        catch (ArgumentException) { Check(name, true); }
        catch (FormatException) { Check(name, true); }
        catch (System.Xml.XmlException) { Check(name, true); }
        catch (InvalidOperationException) { Check(name, true); }
        catch (NotSupportedException) { Check(name, true); }
    }

    private static List<EnemyReplacementRoute> Routes(string requirement)
    {
        List<EnemyReplacementRoute> routes = new List<EnemyReplacementRoute>();
        foreach (EnemyReplacementPath path in Enum.GetValues(typeof(EnemyReplacementPath)))
            routes.Add(new EnemyReplacementRoute(path, "ReductionSwarm", new string[] { requirement }));
        return routes;
    }

    private static EnemyReachabilitySnapshot Snapshot(int mask)
    {
        List<string> active = new List<string>();
        for (int i = 0; i < Packs.Length; i++)
            if ((mask & (1 << i)) != 0) active.Add(Packs[i]);
        List<EnemyCapabilityStep> steps = new List<EnemyCapabilityStep>();
        steps.Add(new EnemyCapabilityStep("b", "Core", "goal", new string[] { "middle", "seed" }));
        steps.Add(new EnemyCapabilityStep("a", "Core", "middle", new string[] { "seed" }));
        return new EnemyReachabilitySnapshot(active, new string[] { "seed" }, Routes("goal"), steps);
    }

    // Rehash the exact mutated payload without its sha256 attribute, independently of the model.
    private static string Rehash(string xml)
    {
        string marker = " sha256=\"";
        int start = xml.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0) throw new Exception("Missing digest attribute");
        int end = xml.IndexOf('"', start + marker.Length);
        if (end < 0) throw new Exception("Unterminated digest attribute");
        string payload = xml.Remove(start, end - start + 1);
        string hash;
        using (SHA256 sha = SHA256.Create())
            hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
        return payload.Insert(start, marker + hash + "\"");
    }

    private static void MutatedReject(string name, string xml, string from, string to)
    {
        Check(name + " fixture", xml.Contains(from));
        string changed = xml.Replace(from, to);
        string rehashed = Rehash(changed);
        Check(name + " digest changed", rehashed != changed);
        Reject(name, delegate { EnemyReachabilityXml.Deserialize(rehashed); });
    }

    public static int Main()
    {
        string[] routePacks = { "Core", "Core", "Core", "Royalty", "Biotech", "Ideology", "Odyssey", "Odyssey", "Core" };
        for (int mask = 0; mask < 16; mask++)
        {
            EnemyReachabilitySnapshot s = Snapshot(mask);
            EnemyReachabilityResult result = s.Evaluate();
            Check("reachable " + mask, result.AllActiveRequirementsReachable && result.Reachable.Contains("goal") && result.Reachable.Contains("middle"));
            for (int path = 0; path < 9; path++)
            {
                string pack = routePacks[path];
                bool active = pack == "Core" || s.ActiveDlcs.Contains(pack);
                Check("route gate " + mask + "/" + path, result.InactivePaths.Contains((EnemyReplacementPath)path) == !active && s.Routes[path].RequiredDlc == pack);
            }
            string xml = EnemyReachabilityXml.Serialize(s);
            EnemyReachabilitySnapshot copy = EnemyReachabilityXml.Deserialize(xml);
            Check("roundtrip bytes " + mask, EnemyReachabilityXml.Serialize(copy) == xml);
            Check("roundtrip digest " + mask, EnemyReachabilityXml.Digest(copy) == EnemyReachabilityXml.Digest(s));
            Check("roundtrip result " + mask, copy.Evaluate().AllActiveRequirementsReachable && copy.Evaluate().InactivePaths.Count == result.InactivePaths.Count);
            string[] stepPacks = { "Core", "Royalty", "Ideology", "Biotech", "Odyssey" };
            foreach (string stepPack in stepPacks)
            {
                EnemyCapabilityStep gatedStep = new EnemyCapabilityStep("step", stepPack, "goal", new string[] { "seed" });
                EnemyReachabilitySnapshot check = new EnemyReachabilitySnapshot(s.ActiveDlcs, new string[] { "seed" }, Routes("goal"), new EnemyCapabilityStep[] { gatedStep });
                Check("step gate " + mask + "/" + stepPack, check.Evaluate().AllActiveRequirementsReachable == (stepPack == "Core" || s.ActiveDlcs.Contains(stepPack)));
            }
        }

        List<EnemyCapabilityStep> steps = new List<EnemyCapabilityStep>();
        steps.Add(new EnemyCapabilityStep("a", "Core", "loop1", new string[] { "loop2" }));
        steps.Add(new EnemyCapabilityStep("b", "Core", "loop2", new string[] { "loop1" }));
        steps.Add(new EnemyCapabilityStep("c", "Royalty", "goal", new string[] { "seed" }));
        steps.Add(new EnemyCapabilityStep("d", "Core", "goal", new string[] { "loop1" }));
        EnemyReachabilitySnapshot blocked = new EnemyReachabilitySnapshot(new string[0], new string[] { "seed" }, Routes("goal"), steps);
        Check("cycle blocked", !blocked.Evaluate().Reachable.Contains("loop1") && !blocked.Evaluate().AllActiveRequirementsReachable);
        Check("missing exactly four core routes", blocked.Evaluate().Missing.Count == 4);
        EnemyReachabilitySnapshot gated = new EnemyReachabilitySnapshot(new string[] { "Royalty" }, new string[] { "seed" }, Routes("goal"), steps);
        Check("dlc alternative enabled", gated.Evaluate().AllActiveRequirementsReachable);
        EnemyReachabilitySnapshot seeded = new EnemyReachabilitySnapshot(new string[0], new string[] { "loop1" }, Routes("goal"), steps);
        Check("seeded cycle", seeded.Evaluate().AllActiveRequirementsReachable && seeded.Evaluate().Reachable.Contains("loop2"));
        Check("empty graph", new EnemyReachabilitySnapshot(new string[0], new string[0], Routes("goal"), new EnemyCapabilityStep[0]).Evaluate().Missing.Count == 4);

        string maxToken = new string('x', 128);
        Check("token length 128", new EnemyReplacementRoute(EnemyReplacementPath.Hive, maxToken, new string[] { "a" }).Replacement == maxToken);
        Reject("token length 129", delegate { new EnemyReplacementRoute(EnemyReplacementPath.Hive, maxToken + "x", new string[] { "a" }); });
        Reject("negative enum", delegate { new EnemyReplacementRoute((EnemyReplacementPath)(-1), "x", new string[] { "a" }); });
        Reject("high enum", delegate { new EnemyReplacementRoute((EnemyReplacementPath)9, "x", new string[] { "a" }); });
        Reject("null replacement", delegate { new EnemyReplacementRoute(EnemyReplacementPath.Hive, null, new string[] { "a" }); });
        Reject("empty replacement", delegate { new EnemyReplacementRoute(EnemyReplacementPath.Hive, "", new string[] { "a" }); });
        Reject("spaced token", delegate { new EnemyReplacementRoute(EnemyReplacementPath.Hive, " a", new string[] { "a" }); });
        Reject("invalid token character", delegate { new EnemyReplacementRoute(EnemyReplacementPath.Hive, "a/b", new string[] { "a" }); });
        Reject("null requirements", delegate { new EnemyReplacementRoute(EnemyReplacementPath.Hive, "x", null); });
        Reject("empty requirements", delegate { new EnemyReplacementRoute(EnemyReplacementPath.Hive, "x", new string[0]); });
        Reject("duplicate requirements", delegate { new EnemyReplacementRoute(EnemyReplacementPath.Hive, "x", new string[] { "a", "a" }); });
        Reject("null step id", delegate { new EnemyCapabilityStep(null, "Core", "x", new string[] { "a" }); });
        Reject("empty step output", delegate { new EnemyCapabilityStep("x", "Core", "", new string[] { "a" }); });
        Reject("unknown pack", delegate { new EnemyCapabilityStep("x", "Other", "x", new string[] { "a" }); });
        Reject("empty prerequisites", delegate { new EnemyCapabilityStep("x", "Core", "x", new string[0]); });
        string forbidden = "Ano" + "maly";
        Reject("unsupported pack", delegate { new EnemyCapabilityStep("x", forbidden, "x", new string[] { "a" }); });
        Reject("unsupported embedded token", delegate { new EnemyCapabilityStep("x", "Core", "pre" + forbidden.ToLowerInvariant(), new string[] { "a" }); });
        Reject("null packs", delegate { new EnemyReachabilitySnapshot(null, new string[0], Routes("x"), steps); });
        Reject("duplicate packs", delegate { new EnemyReachabilitySnapshot(new string[] { "Royalty", "Royalty" }, new string[0], Routes("x"), steps); });
        Reject("core in active packs", delegate { new EnemyReachabilitySnapshot(new string[] { "Core" }, new string[0], Routes("x"), steps); });
        Reject("duplicate starting", delegate { new EnemyReachabilitySnapshot(new string[0], new string[] { "a", "a" }, Routes("x"), steps); });
        Reject("null starting item", delegate { new EnemyReachabilitySnapshot(new string[0], new string[] { null }, Routes("x"), steps); });
        List<string> many = new List<string>();
        for (int i = 0; i < 4096; i++) many.Add("v" + i.ToString("D4"));
        Check("4096 starting capabilities accepted", new EnemyReachabilitySnapshot(new string[0], many, Routes("x"), steps).StartingCapabilities.Count == 4096);
        many.Add("v4096");
        Reject("4097 starting capabilities rejected", delegate { new EnemyReachabilitySnapshot(new string[0], many, Routes("x"), steps); });
        Reject("null routes", delegate { new EnemyReachabilitySnapshot(new string[0], new string[0], null, steps); });
        Reject("missing routes", delegate { new EnemyReachabilitySnapshot(new string[0], new string[0], new EnemyReplacementRoute[0], steps); });
        List<EnemyReplacementRoute> duplicates = Routes("goal"); duplicates.Add(duplicates[0]);
        Reject("duplicate routes", delegate { new EnemyReachabilitySnapshot(new string[0], new string[0], duplicates, steps); });
        Reject("null steps", delegate { new EnemyReachabilitySnapshot(new string[0], new string[0], Routes("goal"), null); });
        Reject("duplicate steps", delegate { new EnemyReachabilitySnapshot(new string[0], new string[0], Routes("goal"), new EnemyCapabilityStep[] { steps[0], steps[0] }); });
        Reject("null xml", delegate { EnemyReachabilityXml.Deserialize(null); });
        Reject("empty xml", delegate { EnemyReachabilityXml.Deserialize(""); });
        Reject("oversized xml", delegate { EnemyReachabilityXml.Deserialize(new string('x', 4000001)); });
        Reject("null serialize", delegate { EnemyReachabilityXml.Serialize(null); });
        Reject("null digest", delegate { EnemyReachabilityXml.Digest(null); });

        string valid = EnemyReachabilityXml.Serialize(Snapshot(15));
        Check("independent digest", Rehash(valid) == valid);
        string legitimate = Rehash(valid.Replace("replacement=\"ReductionSwarm\"", "replacement=\"Replacement\""));
        Check("valid edited content is accepted", EnemyReachabilityXml.Serialize(EnemyReachabilityXml.Deserialize(legitimate)) == legitimate);
        Reject("stale digest", delegate { EnemyReachabilityXml.Deserialize(valid.Replace("ReductionSwarm", "Replacement")); });
        MutatedReject("extra root attribute", valid, "version=\"1\"", "version=\"1\" extra=\"1\"");
        MutatedReject("invalid version", valid, "version=\"1\"", "version=\"2\"");
        MutatedReject("unsupported replacement", valid, "replacement=\"ReductionSwarm\"", "replacement=\"" + forbidden + "\"");
        MutatedReject("invalid route path", valid, "path=\"Hive\"", "path=\"9\"");
        MutatedReject("extra route attribute", valid, "path=\"Hive\"", "path=\"Hive\" extra=\"1\"");
        MutatedReject("unknown step dlc", valid, "dlc=\"Core\"", "dlc=\"" + forbidden + "\"");
        MutatedReject("extra item element", valid, "<item id=\"seed\" />", "<item id=\"seed\" /><item id=\"seed\" />");
        MutatedReject("extra child element", valid, "</steps>", "<unexpected /></steps>");
        MutatedReject("unknown container", valid, "starting", "unknown");
        Reject("dtd internal", delegate { EnemyReachabilityXml.Deserialize("<!DOCTYPE enemyReachability [<!ENTITY x 'seed'>]>" + valid); });
        Reject("dtd external", delegate { EnemyReachabilityXml.Deserialize("<!DOCTYPE enemyReachability SYSTEM 'file:///nonexistent'>" + valid); });
        Console.WriteLine("Batch 213b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
