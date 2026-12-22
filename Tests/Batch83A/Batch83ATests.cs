using System;
using System.Diagnostics;
using Inheritance.Core;

internal static class Batch83ATests
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception(message);
    }
    private static void Reject(Action action, string message)
    {
        bool rejected = false;
        try { action(); } catch (Exception) { rejected = true; }
        Check(rejected, message);
    }
    private static void Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        for (int tier = 1; tier <= 3; tier++)
        for (int skill = 0; skill <= 20; skill++)
        {
            BlueprintCraftQualityModel model = new BlueprintCraftQualityModel("Culture_01", skill, tier, true, -123);
            int[] weights = model.GetWeights();
            float[] probabilities = model.GetProbabilities();
            int sum = 0;
            float probabilitySum = 0;
            for (int i = 0; i < 7; i++)
            {
                Check(weights[i] >= 0 && weights[i] <= 10000, "weight bounds");
                sum += weights[i];
                probabilitySum += probabilities[i];
            }
            Check(sum == 10000 && Math.Abs(probabilitySum - 1f) <= 0.0001f, "normalization");
            Check(model.Craft() == model.Craft(), "determinism");
            string xml = BlueprintCraftQualityXmlCodec.Write(model);
            BlueprintCraftQualityModel loaded = BlueprintCraftQualityXmlCodec.Read(xml);
            Check(xml == BlueprintCraftQualityXmlCodec.Write(loaded) && loaded.Craft() == model.Craft(), "round trip");
            weights[0] = -1;
            probabilities[0] = -1;
            Check(model.GetWeights()[0] >= 0 && model.GetProbabilities()[0] >= 0, "defensive copies");
            if (tier < 3)
            {
                int[] current = model.GetWeights();
                int[] upgraded = new BlueprintCraftQualityModel("Culture_01", skill, tier + 1, true, -123).GetWeights();
                int currentTail = 0, upgradedTail = 0;
                for (int i = 6; i > 0; i--)
                {
                    currentTail += current[i]; upgradedTail += upgraded[i];
                    Check(upgradedTail >= currentTail, "workshop upgrade must not worsen quality");
                }
            }
            if (skill < 20 || tier < 3)
            {
                BlueprintCraftQualityModel improved = skill < 20
                    ? new BlueprintCraftQualityModel("Culture_01", skill + 1, tier, true, -123)
                    : new BlueprintCraftQualityModel("Culture_01", skill, tier + 1, true, -123);
                int[] before = model.GetWeights();
                int[] after = improved.GetWeights();
                int oldTail = 0, newTail = 0;
                for (int i = 6; i > 0; i--)
                {
                    oldTail += before[i]; newTail += after[i];
                    Check(newTail >= oldTail, "quality must not regress with improvement");
                }
            }
        }
        BlueprintCraftQualityModel locked = new BlueprintCraftQualityModel("Locked", 20, 3, false, Int32.MinValue);
        Reject(delegate { locked.Craft(); }, "locked blueprint crafted");
        BlueprintCraftQualityModel lockedReload = BlueprintCraftQualityXmlCodec.Read(BlueprintCraftQualityXmlCodec.Write(locked));
        Reject(delegate { lockedReload.Craft(); }, "locked blueprint crafted after reload");
        int[] seeds = { 0, 1, -1, Int32.MaxValue, Int32.MinValue };
        BlueprintCraftQuality[] expected = { BlueprintCraftQuality.Poor, BlueprintCraftQuality.Poor, BlueprintCraftQuality.Normal, BlueprintCraftQuality.Masterwork, BlueprintCraftQuality.Normal };
        for (int i = 0; i < seeds.Length; i++)
            Check(new BlueprintCraftQualityModel("x", 0, 1, true, seeds[i]).Craft() == expected[i], "fixed seed vector");
        Reject(delegate { new BlueprintCraftQualityModel("x", -1, 1, true, 0); }, "negative skill");
        Reject(delegate { new BlueprintCraftQualityModel("x", 21, 1, true, 0); }, "high skill");
        Reject(delegate { new BlueprintCraftQualityModel("x", 1, 0, true, 0); }, "low tier");
        Reject(delegate { new BlueprintCraftQualityModel("x", 1, 4, true, 0); }, "high tier");
        Reject(delegate { new BlueprintCraftQualityModel("", 1, 1, true, 0); }, "empty ID");
        Reject(delegate { new BlueprintCraftQualityModel("<bad>", 1, 1, true, 0); }, "invalid ID");
        Reject(delegate { new BlueprintCraftQualityModel(new String('a', 129), 1, 1, true, 0); }, "long ID");
        string good = BlueprintCraftQualityXmlCodec.Write(locked);
        Check(BlueprintCraftQualityXmlCodec.StateDigest(locked).Length == 64, "SHA-256 length");
        Reject(delegate { BlueprintCraftQualityXmlCodec.Read(good.Replace("unlocked=\"false\"", "unlocked=\"true\"")); }, "tampering");
        Reject(delegate { BlueprintCraftQualityXmlCodec.Read(good.Replace("blueprint=\"Locked\"", "blueprint=\"Other\"")); }, "blueprint tampering");
        Reject(delegate { BlueprintCraftQualityXmlCodec.Read(good.Replace("skill=\"20\"", "skill=\"19\"")); }, "skill tampering");
        Reject(delegate { BlueprintCraftQualityXmlCodec.Read(good.Replace("workshop=\"3\"", "workshop=\"2\"")); }, "workshop tampering");
        Reject(delegate { BlueprintCraftQualityXmlCodec.Read(good.Replace("seed=\"-2147483648\"", "seed=\"0\"")); }, "seed tampering");
        Reject(delegate { BlueprintCraftQualityXmlCodec.Read(good.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { BlueprintCraftQualityXmlCodec.Read(good.Replace(" />", " extra=\"x\" />")); }, "unknown field");
        Reject(delegate { BlueprintCraftQualityXmlCodec.Read("<!DOCTYPE a [<!ENTITY x SYSTEM 'file:///C:/secret'>]><a>&x;</a>"); }, "DTD");
        Reject(delegate { BlueprintCraftQualityXmlCodec.Read(good + " "); }, "noncanonical");
        Reject(delegate { BlueprintCraftQualityXmlCodec.Read(new String('x', 4097)); }, "oversized");
        bool[] seen = new bool[7];
        for (int seed = 0; seed < 20000; seed++)
            seen[(int)new BlueprintCraftQualityModel("x", 0, 1, true, seed).Craft()] = true;
        foreach (bool value in seen) Check(value, "all tiers reachable");
        watch.Stop();
        Console.WriteLine("Batch83A: {0} checks passed in {1} ms", checks, watch.ElapsedMilliseconds);
    }
}
