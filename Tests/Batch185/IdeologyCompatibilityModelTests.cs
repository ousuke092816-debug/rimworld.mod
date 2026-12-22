using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

internal static class Batch185Tests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Traditions = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "Coalition", "Preservation" };
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool condition, string name)
    {
        if (condition) { passed++; return; }
        failed++;
        Console.WriteLine("FAIL: " + name);
    }

    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (System.Xml.XmlException) { Check(true, name); }
    }

    private static IdeologyCompatibilitySnapshot Make(string culture, string festival, int quality, IEnumerable<string> memes, IEnumerable<string> dlcs)
    {
        return new IdeologyCompatibilitySnapshot(culture, festival, quality, memes, dlcs);
    }

    private static List<string> Selected(string[] choices, int mask)
    {
        List<string> result = new List<string>();
        for (int i = 0; i < choices.Length; i++) if ((mask & (1 << i)) != 0) result.Add(choices[i]);
        return result;
    }

    private static string Hash(string value)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] digest = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
            StringBuilder text = new StringBuilder();
            foreach (byte b in digest) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return text.ToString();
        }
    }

    // The mutated document itself is hashed, so these checks cannot pass merely
    // because the original digest no longer matches.
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf(" sha256=\"", StringComparison.Ordinal);
        if (start < 0) throw new InvalidOperationException("Missing digest attribute in fixture.");
        int end = xml.IndexOf('"', start + 9);
        if (end < 0) throw new InvalidOperationException("Unterminated digest attribute in fixture.");
        string without = xml.Remove(start, end - start + 1);
        return without.Insert(start, " sha256=\"" + Hash(without) + "\"");
    }

    private static void Matrix()
    {
        foreach (string culture in Cultures)
        foreach (string festival in Traditions)
        for (int memesMask = 1; memesMask < 256; memesMask++)
        {
            List<string> memes = Selected(Traditions, memesMask);
            int score = 0;
            foreach (string meme in memes)
            {
                if (meme == culture) score += 20;
                if (meme == festival) score += 20;
                if (meme == "Coalition" || meme == "Preservation") score += 10;
            }
            for (int dlcMask = 0; dlcMask < 16; dlcMask++)
            {
                bool enabled = (dlcMask & 2) != 0;
                int quality = (memesMask + dlcMask) % 101;
                IdeologyCompatibilitySnapshot s = Make(culture, festival, quality, memes, Selected(Dlcs, dlcMask));
                int expectedScore = enabled ? score / memes.Count : 0;
                int expectedQuality = enabled ? Math.Min(100, quality * (100 + expectedScore) / 100) : quality;
                Check(s.IdeologyEnabled == enabled && s.Compatibility == expectedScore &&
                    s.QualityFactorPercent == 100 + expectedScore && s.FestivalQuality == expectedQuality &&
                    s.MoodOffset == (enabled ? (expectedQuality - 50) / 10 : 0), "matrix " + culture + "/" + festival + "/" + memesMask + "/" + dlcMask);
            }
        }
    }

    private static void Validation()
    {
        string[] meme = { "Starmound" };
        string[] enabled = { "Ideology" };
        foreach (int quality in new int[] { 0, 1, 49, 50, 99, 100 })
        {
            IdeologyCompatibilitySnapshot s = Make("Starmound", "Starmound", quality, meme, enabled);
            Check(s.Compatibility == 40 && s.FestivalQuality == Math.Min(100, quality * 140 / 100), "quality boundary " + quality);
        }
        Reject(delegate { Make(null, "Starmound", 0, meme, enabled); }, "null culture");
        Reject(delegate { Make("", "Starmound", 0, meme, enabled); }, "empty culture");
        Reject(delegate { Make("starmound", "Starmound", 0, meme, enabled); }, "unknown culture");
        Reject(delegate { Make("Starmound", null, 0, meme, enabled); }, "null festival");
        Reject(delegate { Make("Starmound", "", 0, meme, enabled); }, "empty festival");
        Reject(delegate { Make("Starmound", "unknown", 0, meme, enabled); }, "unknown festival");
        Reject(delegate { Make("Starmound", "Starmound", -1, meme, enabled); }, "quality below zero");
        Reject(delegate { Make("Starmound", "Starmound", 101, meme, enabled); }, "quality above 100");
        Reject(delegate { Make("Starmound", "Starmound", 0, null, enabled); }, "null memes");
        Reject(delegate { Make("Starmound", "Starmound", 0, new string[0], enabled); }, "empty memes");
        Reject(delegate { Make("Starmound", "Starmound", 0, new string[] { null }, enabled); }, "null meme");
        Reject(delegate { Make("Starmound", "Starmound", 0, new string[] { "" }, enabled); }, "empty meme");
        Reject(delegate { Make("Starmound", "Starmound", 0, new string[] { "unknown" }, enabled); }, "unknown meme");
        Reject(delegate { Make("Starmound", "Starmound", 0, new string[] { "Starmound", "Starmound" }, enabled); }, "duplicate meme");
        Reject(delegate { Make("Starmound", "Starmound", 0, meme, null); }, "null dlcs");
        Reject(delegate { Make("Starmound", "Starmound", 0, meme, new string[] { null }); }, "null dlc");
        Reject(delegate { Make("Starmound", "Starmound", 0, meme, new string[] { "" }); }, "empty dlc");
        Reject(delegate { Make("Starmound", "Starmound", 0, meme, new string[] { "Ideology", "Ideology" }); }, "duplicate dlc");
        string excluded = "Ano" + "maly";
        Reject(delegate { Make("Starmound", "Starmound", 0, meme, new string[] { excluded }); }, "excluded dlc");
        Reject(delegate { Make(excluded, "Starmound", 0, meme, enabled); }, "excluded culture");
        Reject(delegate { Make("Starmound", excluded, 0, meme, enabled); }, "excluded festival");
        Reject(delegate { Make("Starmound", "Starmound", 0, new string[] { excluded }, enabled); }, "excluded meme");

        List<string> inputMemes = new List<string>(new string[] { "Skymark", "Forge" });
        List<string> inputDlcs = new List<string>(new string[] { "Odyssey", "Ideology" });
        IdeologyCompatibilitySnapshot copy = Make("Forge", "Coalition", 50, inputMemes, inputDlcs);
        inputMemes.Clear(); inputDlcs.Clear();
        Check(copy.Memes.Count == 2 && copy.Memes[0] == "Forge" && copy.Memes[1] == "Skymark", "defensive meme copy and order");
        Check(copy.ActiveDlcs.Count == 2 && copy.ActiveDlcs[0] == "Ideology" && copy.ActiveDlcs[1] == "Odyssey", "defensive dlc copy and order");
        try { ((IList<string>)copy.Memes).Add("Irontree"); Check(false, "readonly memes"); }
        catch (NotSupportedException) { Check(true, "readonly memes"); }
        try { ((IList<string>)copy.ActiveDlcs).Clear(); Check(false, "readonly dlcs"); }
        catch (NotSupportedException) { Check(true, "readonly dlcs"); }
    }

    private static void XmlTests()
    {
        IdeologyCompatibilitySnapshot original = Make("Forge", "Coalition", 37,
            new string[] { "Forge", "Coalition", "Skymark" }, new string[] { "Royalty", "Ideology", "Odyssey" });
        string xml = original.ToXml();
        IdeologyCompatibilitySnapshot restored = IdeologyCompatibilitySnapshot.FromXml(xml);
        Check(xml == restored.ToXml(), "exact XML round trip");
        Check(original.Digest == restored.Digest && original.Digest.Length == 64, "digest round trip");
        Check(original.Culture == restored.Culture && original.Festival == restored.Festival && original.BaseQuality == restored.BaseQuality &&
            original.Compatibility == restored.Compatibility && original.FestivalQuality == restored.FestivalQuality && original.MoodOffset == restored.MoodOffset,
            "round trip fields and derived values");
        Check(String.Join(",", original.Memes) == String.Join(",", restored.Memes) && String.Join(",", original.ActiveDlcs) == String.Join(",", restored.ActiveDlcs), "round trip collections");
        Check(Rehash(xml) == xml, "independent digest calculation");
        foreach (int mask in new int[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 })
        {
            IdeologyCompatibilitySnapshot s = Make("Starmound", "Preservation", mask == 0 ? 0 : 100, Traditions, Selected(Dlcs, mask));
            Check(s.ToXml() == IdeologyCompatibilitySnapshot.FromXml(s.ToXml()).ToXml(), "round trip dlc mask " + mask);
        }
        Reject(delegate { IdeologyCompatibilitySnapshot.FromXml(null); }, "null XML");
        Reject(delegate { IdeologyCompatibilitySnapshot.FromXml(""); }, "empty XML");
        Reject(delegate { IdeologyCompatibilitySnapshot.FromXml(new string('x', 32769)); }, "oversized XML");
        Reject(delegate { IdeologyCompatibilitySnapshot.FromXml(xml.Replace("culture=\"Forge\"", "culture=\"Irontree\"")); }, "changed content with stale digest");
        Reject(delegate { IdeologyCompatibilitySnapshot.FromXml(xml.Replace(original.Digest, new string('0', 64))); }, "bad digest");
        Reject(delegate { IdeologyCompatibilitySnapshot.FromXml("<!DOCTYPE ideologyCompatibility [<!ENTITY x 'Forge'>]>" + xml); }, "DTD injection");
        string[] mutations = {
            xml.Replace("version=\"1\"", "version=\"2\""),
            xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\""),
            xml.Replace("baseQuality=\"37\"", "baseQuality=\"037\""),
            xml.Replace("baseQuality=\"37\"", "baseQuality=\"101\""),
            xml.Replace("culture=\"Forge\"", "culture=\"Unknown\""),
            xml.Replace("festival=\"Coalition\"", "festival=\"\""),
            xml.Replace("<dlcs>", "<dlcs extra=\"x\">"),
            xml.Replace("<meme>Forge</meme>", "<meme extra=\"x\">Forge</meme>"),
            xml.Replace("</memes>", "<meme>Forge</meme></memes>"),
            xml.Replace("</dlcs>", "<dlc>" + "Ano" + "maly</dlc></dlcs>"),
            xml.Replace("</memes>", "<unexpected /></memes>"),
            xml.Replace("</dlcs>", "</dlcs><dlcs />"),
            xml.Replace("<meme>Coalition</meme><meme>Forge</meme>", "<meme>Forge</meme><meme>Coalition</meme>"),
            xml.Replace("</ideologyCompatibility>", "<unexpected /></ideologyCompatibility>")
        };
        for (int i = 0; i < mutations.Length; i++)
        {
            Check(mutations[i] != xml, "mutation applied " + i);
            string altered = Rehash(mutations[i]);
            Reject(delegate { IdeologyCompatibilitySnapshot.FromXml(altered); }, "rehashed mutation " + i);
        }
        IdeologyCompatibilitySnapshot changed = Make("Irontree", "Coalition", 37,
            new string[] { "Forge", "Coalition", "Skymark" }, new string[] { "Royalty", "Ideology", "Odyssey" });
        string validChange = Rehash(xml.Replace("culture=\"Forge\"", "culture=\"Irontree\""));
        Check(validChange == changed.ToXml() && IdeologyCompatibilitySnapshot.FromXml(validChange).Culture == "Irontree", "valid rehashed content is accepted");
    }

    public static int Main()
    {
        try { Matrix(); Validation(); XmlTests(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch 185b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
