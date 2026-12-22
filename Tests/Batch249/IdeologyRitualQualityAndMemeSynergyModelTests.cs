using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Inheritance.Core;

public static class IdeologyRitualQualityAndMemeSynergyModelTests
{
    private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "Mixed", "GeneEthics" };
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }

    private static void Reject(Action action, string label)
    {
        try { action(); Check(false, label); }
        catch (Exception e)
        {
            Check(e is ArgumentException || e is FormatException || e is System.Xml.XmlException, label + " (" + e.GetType().Name + ")");
        }
    }

    private static string[] Set(string[] values, int mask)
    {
        List<string> result = new List<string>();
        for (int i = 0; i < values.Length; i++) if ((mask & (1 << i)) != 0) result.Add(values[i]);
        return result.ToArray();
    }

    private static int Bits(int n)
    {
        int count = 0;
        while (n != 0) { count += n & 1; n >>= 1; }
        return count;
    }

    private static int Affinity(int a, int b)
    {
        if (a == b) return 100;
        if (a == 6 || b == 6) return 70;
        if (a == 7 || b == 7) return 60;
        return 40;
    }

    private static IdeologyRitualQualityAndMemeSynergyModel Model(string ritual, int quality, string[] source, string[] target, string[] dlcs)
    {
        return new IdeologyRitualQualityAndMemeSynergyModel(ritual, quality, source, target, dlcs);
    }

    private static string Rehash(string xml)
    {
        Match match = Regex.Match(xml, " sha256=\"[0-9a-f]{64}\"");
        if (!match.Success) throw new InvalidOperationException("Missing digest in fixture");
        string without = xml.Remove(match.Index, match.Length);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(without));
        StringBuilder digest = new StringBuilder();
        foreach (byte b in hash) digest.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
        return without.Insert(match.Index, " sha256=\"" + digest.ToString() + "\"");
    }

    private static void RejectXml(string xml, string label)
    {
        Reject(delegate { IdeologyRitualQualityAndMemeSynergyModel.FromXml(xml); }, label);
    }

    private static void TestCalculations()
    {
        for (int a = 0; a < 8; a++)
            for (int b = 0; b < 8; b++)
                Check(IdeologyRitualQualityAndMemeSynergyModel.PairSynergy(Names[a], Names[b]) == Affinity(a, b), "pair " + a + "," + b);

        int[] qualities = { 0, 1, 79, 80, 81, 99, 100 };
        for (int mask = 1; mask < 256; mask++)
        {
            string[] source = Set(Names, mask);
            int sum = 0, pairs = 0;
            for (int a = 0; a < 8; a++) for (int b = a + 1; b < 8; b++)
                if ((mask & (1 << a)) != 0 && (mask & (1 << b)) != 0) { sum += Affinity(a, b); pairs++; }
            int expectedSynergy = pairs == 0 ? 100 : sum / pairs;
            for (int ritual = 0; ritual < 8; ritual++)
            {
                int affinitySum = 0;
                for (int i = 0; i < 8; i++) if ((mask & (1 << i)) != 0) affinitySum += Affinity(ritual, i);
                foreach (int quality in qualities)
                {
                    IdeologyRitualQualityAndMemeSynergyModel m = Model(Names[ritual], quality, source, source, new string[] { "Ideology" });
                    Check(m.MemeSynergy == expectedSynergy, "synergy mask=" + mask);
                    Check(m.RitualQuality == Math.Min(100, quality + affinitySum / Bits(mask) / 5), "quality mask=" + mask + " ritual=" + ritual);
                    Check(m.ConversionFriction == 0, "identical friction");
                }
            }
            for (int target = 1; target < 256; target++)
            {
                IdeologyRitualQualityAndMemeSynergyModel m = Model("Starmound", 50, source, Set(Names, target), new string[] { "Ideology" });
                int union = Bits(mask | target);
                int expected = 100 * (union - Bits(mask & target)) / union;
                Check(m.ConversionFriction == expected, "friction " + mask + "," + target);
            }
        }
        for (int mask = 0; mask < 16; mask++)
        {
            IdeologyRitualQualityAndMemeSynergyModel m = Model("Forge", 51, new string[] { "Forge", "Mixed" }, new string[] { "Starmound" }, Set(Dlcs, mask));
            bool enabled = (mask & 2) != 0;
            Check(m.IdeologyEnabled == enabled, "DLC gate " + mask);
            Check(m.MemeSynergy == (enabled ? 70 : 0), "DLC synergy " + mask);
            Check(m.RitualQuality == (enabled ? 68 : 51), "DLC quality " + mask);
            Check(m.ConversionFriction == (enabled ? 100 : 0), "DLC friction " + mask);
        }
    }

    private static void TestInputs()
    {
        string[] one = { "Forge" };
        string[] none = new string[0];
        Reject(delegate { Model(null, 0, one, one, none); }, "null ritual");
        Reject(delegate { Model("", 0, one, one, none); }, "empty ritual");
        Reject(delegate { Model("forge", 0, one, one, none); }, "ritual case");
        Reject(delegate { Model("Anomaly", 0, one, one, none); }, "excluded ritual");
        foreach (int q in new int[] { Int32.MinValue, -1, 101, Int32.MaxValue })
        { int value = q; Reject(delegate { Model("Forge", value, one, one, none); }, "quality " + value); }
        Reject(delegate { Model("Forge", 0, null, one, none); }, "null source");
        Reject(delegate { Model("Forge", 0, one, null, none); }, "null target");
        Reject(delegate { Model("Forge", 0, one, one, null); }, "null DLCs");
        Reject(delegate { Model("Forge", 0, none, one, none); }, "empty source");
        Reject(delegate { Model("Forge", 0, one, none, none); }, "empty target");
        foreach (string bad in new string[] { null, "", "forge", "Anomaly", " Forge" })
        {
            string value = bad;
            Reject(delegate { Model("Forge", 0, new string[] { value }, one, none); }, "invalid source");
            Reject(delegate { Model("Forge", 0, one, new string[] { value }, none); }, "invalid target");
            Reject(delegate { Model("Forge", 0, one, one, new string[] { value }); }, "invalid DLC");
            Reject(delegate { IdeologyRitualQualityAndMemeSynergyModel.PairSynergy(value, "Forge"); }, "invalid pair first");
            Reject(delegate { IdeologyRitualQualityAndMemeSynergyModel.PairSynergy("Forge", value); }, "invalid pair second");
        }
        Reject(delegate { Model("Forge", 0, new string[] { "Forge", "Forge" }, one, none); }, "duplicate source");
        Reject(delegate { Model("Forge", 0, one, new string[] { "Forge", "Forge" }, none); }, "duplicate target");
        Reject(delegate { Model("Forge", 0, one, one, new string[] { "Ideology", "Ideology" }); }, "duplicate DLC");
        string[] mutable = { "Starmound", "Forge" };
        IdeologyRitualQualityAndMemeSynergyModel copy = Model("Forge", 1, mutable, mutable, none);
        mutable[0] = "Anomaly";
        Check(copy.Memes[0] == "Forge" && copy.Memes[1] == "Starmound", "sorted defensive source copy");
        Check(copy.TargetMemes[0] == "Forge" && copy.TargetMemes[1] == "Starmound", "sorted defensive target copy");
        try { ((IList<string>)copy.Memes)[0] = "Mixed"; Check(false, "read only"); }
        catch (NotSupportedException) { Check(true, "read only"); }
    }

    private static void TestXml()
    {
        for (int mask = 1; mask < 256; mask++)
        {
            IdeologyRitualQualityAndMemeSynergyModel m = Model(Names[mask % 8], mask % 101, Set(Names, mask), Set(Names, 256 - mask), Set(Dlcs, mask % 16));
            string xml = m.ToXml();
            IdeologyRitualQualityAndMemeSynergyModel r = IdeologyRitualQualityAndMemeSynergyModel.FromXml(xml);
            Check(xml == r.ToXml(), "exact XML roundtrip " + mask);
            Check(m.Digest == r.Digest && m.RitualMeme == r.RitualMeme && m.BaseQuality == r.BaseQuality, "roundtrip fields " + mask);
            Check(m.MemeSynergy == r.MemeSynergy && m.RitualQuality == r.RitualQuality && m.ConversionFriction == r.ConversionFriction, "roundtrip results " + mask);
        }
        string valid = Model("Forge", 50, new string[] { "Forge", "Mixed" }, new string[] { "Starmound" }, new string[] { "Ideology", "Royalty" }).ToXml();
        Check(valid == Rehash(valid), "independent SHA-256 calculation");
        RejectXml(null, "null XML");
        RejectXml("", "empty XML");
        RejectXml(new string('x', 32769), "oversized XML");
        RejectXml(valid.Replace("baseQuality=\"50\"", "baseQuality=\"51\""), "unrehashed value");
        RejectXml(valid.Replace("sha256=\"", "sha256=\"0"), "invalid digest");
        string[] mutations = {
            valid.Replace("version=\"1\"", "version=\"2\""),
            valid.Replace("version=\"1\"", "version=\"1\" extra=\"x\""),
            valid.Replace("ritualMeme=\"Forge\"", "ritualMeme=\"Anomaly\""),
            valid.Replace("baseQuality=\"50\"", "baseQuality=\"101\""),
            valid.Replace("baseQuality=\"50\"", "baseQuality=\"050\""),
            valid.Replace("<dlc>Royalty</dlc>", "<dlc>Anomaly</dlc>"),
            valid.Replace("<dlc>Royalty</dlc>", "<dlc>Ideology</dlc>"),
            valid.Replace("<meme>Mixed</meme>", "<meme>Forge</meme>"),
            valid.Replace("<meme>Mixed</meme>", "<meme>Anomaly</meme>"),
            valid.Replace("<meme>Mixed</meme>", "<unknown>Mixed</unknown>"),
            valid.Replace("<meme>Mixed</meme>", "<meme>Mixed</meme><extra />"),
            valid.Replace("<meme>Forge</meme><meme>Mixed</meme>", "<meme>Mixed</meme><meme>Forge</meme>"),
            valid.Replace("<targetMemes>", "<targetMemes flag=\"x\">"),
            valid.Replace("<targetMemes>", "<targetMemes><!-- injected -->"),
            valid.Replace("<meme>Starmound</meme>", "<meme><nested>Starmound</nested></meme>"),
            valid.Replace("<targetMemes>", "<unknown /><targetMemes>")
        };
        for (int i = 0; i < mutations.Length; i++)
        {
            Check(mutations[i] != valid, "mutation applied " + i);
            RejectXml(Rehash(mutations[i]), "rehashed mutation " + i);
        }
        string edited = Rehash(valid.Replace("baseQuality=\"50\"", "baseQuality=\"51\""));
        Check(IdeologyRitualQualityAndMemeSynergyModel.FromXml(edited).BaseQuality == 51, "digest is not authentication");
        RejectXml("<!DOCTYPE ideologyRitualQualityAndMemeSynergy [<!ENTITY x 'Forge'>]>" + valid.Replace("<meme>Forge</meme>", "<meme>&x;</meme>"), "internal DTD");
        RejectXml("<!DOCTYPE ideologyRitualQualityAndMemeSynergy SYSTEM 'file:///C:/nonexistent'>" + valid, "external DTD");
    }

    public static int Main()
    {
        try { TestCalculations(); TestInputs(); TestXml(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Batch249: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
