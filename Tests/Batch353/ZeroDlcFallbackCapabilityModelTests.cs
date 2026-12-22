using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class ZeroDlcFallbackCapabilityModelTests
{
    private static int passed, failed;
    private static void Check(bool condition, string name)
    {
        if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); } catch (Exception) { Check(true, name); }
    }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<fallback", StringComparison.Ordinal);
        int end = xml.LastIndexOf("</fallback>", StringComparison.Ordinal) + "</fallback>".Length;
        string payload = xml.Substring(start, end - start);
        byte[] bytes;
        using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder hash = new StringBuilder();
        foreach (byte b in bytes) hash.Append(b.ToString("x2"));
        return "<snapshot digest=\"" + hash + "\">" + payload + "</snapshot>";
    }
    private static ZeroDlcCapability Cap(string id, params string[] dlc)
    { return new ZeroDlcCapability(id, dlc, "enabled", "fallback"); }
    public static int Main()
    {
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int installed = 0; installed < 16; installed++)
        {
            List<string> have = new List<string>();
            for (int i = 0; i < 4; i++) if ((installed & (1 << i)) != 0) have.Add(dlcs[i]);
            for (int required = 0; required < 16; required++)
            {
                List<string> need = new List<string>();
                for (int i = 0; i < 4; i++) if ((required & (1 << i)) != 0) need.Add(dlcs[i]);
                ZeroDlcFallbackCapabilityModel model = new ZeroDlcFallbackCapabilityModel(have, new[] { Cap("test", need.ToArray()) });
                ZeroDlcCapabilityResult result = model.Resolve("test");
                bool enabled = (required & ~installed) == 0;
                Check(result.Enabled == enabled && result.Message == (enabled ? "enabled" : "fallback") && result.Id == "test", "resolution");
                List<string> missing = new List<string>();
                foreach (string dlc in need) if (!have.Contains(dlc)) missing.Add(dlc);
                missing.Sort(StringComparer.Ordinal);
                Check(String.Join(",", result.MissingDlc) == String.Join(",", missing.ToArray()), "missing DLC");
                string xml = model.ToXml();
                Check(ZeroDlcFallbackCapabilityModel.FromXml(xml).ToXml() == xml, "XML exact round trip");
            }
        }
        ZeroDlcFallbackCapabilityModel sample = new ZeroDlcFallbackCapabilityModel(new[] { "Royalty" }, new[] { Cap("z", "Biotech"), Cap("a", "Royalty") });
        Check(sample.Capabilities[0].Id == "a", "sorted capabilities");
        Reject(delegate { sample.InstalledDlc.Add("Biotech"); }, "installed immutable");
        Reject(delegate { sample.Capabilities.Clear(); }, "capabilities immutable");
        Reject(delegate { sample.Capabilities[0].RequiredDlc.Clear(); }, "requirements immutable");
        Reject(delegate { sample.Resolve("z").MissingDlc.Clear(); }, "missing immutable");
        Check(Cap(new string('x', 4096)).Id.Length == 4096, "maximum text");
        Reject(delegate { Cap(new string('x', 4097)); }, "oversized text");
        foreach (string bad in new string[] { null, "", " ", " x", "x ", "x\u0001" })
        { string value = bad; Reject(delegate { Cap(value); }, "invalid id"); }
        Reject(delegate { new ZeroDlcCapability("a", null, "yes", "no"); }, "null requirements");
        Reject(delegate { new ZeroDlcCapability("a", new string[0], null, "no"); }, "null enabled");
        Reject(delegate { new ZeroDlcCapability("a", new string[0], "yes", ""); }, "empty fallback");
        Reject(delegate { Cap("x", "Anomaly"); }, "unsupported requirement");
        Reject(delegate { Cap("x", "royalty"); }, "case sensitive DLC");
        Reject(delegate { Cap("x", "Royalty", "Royalty"); }, "duplicate requirement");
        Reject(delegate { new ZeroDlcFallbackCapabilityModel(null, new ZeroDlcCapability[0]); }, "null installed");
        Reject(delegate { new ZeroDlcFallbackCapabilityModel(new[] { "Anomaly" }, new ZeroDlcCapability[0]); }, "unsupported installed");
        Reject(delegate { new ZeroDlcFallbackCapabilityModel(new[] { "Royalty", "Royalty" }, new ZeroDlcCapability[0]); }, "duplicate installed");
        Reject(delegate { new ZeroDlcFallbackCapabilityModel(new string[0], null); }, "null entries");
        Reject(delegate { new ZeroDlcFallbackCapabilityModel(new string[0], new ZeroDlcCapability[] { null }); }, "null entry");
        Reject(delegate { new ZeroDlcFallbackCapabilityModel(new string[0], new[] { Cap("a"), Cap("a") }); }, "duplicate ID");
        Reject(delegate { sample.Resolve("unknown"); }, "unknown ID");
        Reject(delegate { sample.Resolve(null); }, "null ID");
        List<ZeroDlcCapability> many = new List<ZeroDlcCapability>();
        for (int i = 0; i < 10000; i++) many.Add(Cap(i.ToString()));
        Check(new ZeroDlcFallbackCapabilityModel(new string[0], many).Capabilities.Count == 10000, "entry maximum");
        many.Add(Cap("extra"));
        Reject(delegate { new ZeroDlcFallbackCapabilityModel(new string[0], many); }, "entry overflow");
        string original = sample.ToXml();
        string[] mutations = {
            original.Replace("version=\"1\"", "version=\"2\""),
            original.Replace("version=\"1\"", "version=\"1\" extra=\"x\""),
            original.Replace("<installed>", "<unexpected>" ).Replace("</installed>", "</unexpected>"),
            original.Replace("<capabilities>", "<capabilities extra=\"x\">"),
            original.Replace("id=\"a\"", "id=\"\""),
            original.Replace("id=\"a\"", "id=\"z\""),
            original.Replace("name=\"Royalty\"", "name=\"Anomaly\""),
            original.Replace("<dlc name=\"Biotech\" />", "<dlc name=\"Biotech\"><bad /></dlc>"),
            original.Replace("<capabilities>", "<capabilities><bad />"),
            original.Replace("enabled=\"enabled\"", "enabled=\"\"")
        };
        foreach (string mutation in mutations)
        { string altered = mutation; Check(altered != original, "mutation applied"); Reject(delegate { ZeroDlcFallbackCapabilityModel.FromXml(Rehash(altered)); }, "rehashed invalid XML"); }
        Reject(delegate { ZeroDlcFallbackCapabilityModel.FromXml(original.Replace("digest=\"", "digest=\"0")); }, "digest mismatch");
        Reject(delegate { ZeroDlcFallbackCapabilityModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'bad'>]>" + original); }, "DTD prohibited");
        Reject(delegate { ZeroDlcFallbackCapabilityModel.FromXml(null); }, "null XML");
        Reject(delegate { ZeroDlcFallbackCapabilityModel.FromXml(""); }, "empty XML");
        Reject(delegate { ZeroDlcFallbackCapabilityModel.FromXml(new string('x', 10000001)); }, "oversized XML");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
