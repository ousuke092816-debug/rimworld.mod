using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

internal static class Batch93ATests
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static void Reject(Action action)
    {
        bool rejected = false;
        try { action(); }
        catch (ArgumentException) { rejected = true; }
        catch (InvalidOperationException) { rejected = true; }
        catch (FormatException) { rejected = true; }
        catch (XmlException) { rejected = true; }
        Check(rejected, "expected rejection");
    }
    private static string Rehash(string state)
    {
        int first = state.IndexOf("<entries", StringComparison.Ordinal);
        int last = state.IndexOf("</assetFallbackRegistry>", StringComparison.Ordinal);
        string body = state.Substring(first, last - first);
        byte[] data = Encoding.UTF8.GetBytes("AssetFallbackRegistry:1\n" + AssetPathFallbackRegistryModel.CoreFallback + "\n" + body);
        StringBuilder digest = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(data)) digest.Append(b.ToString("x2"));
        int start = state.IndexOf("stateDigest=\"", StringComparison.Ordinal) + "stateDigest=\"".Length;
        return state.Substring(0, start) + digest.ToString() + state.Substring(start + 64);
    }
    private static void Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        string fallback = AssetPathFallbackRegistryModel.CoreFallback;
        string[] inventory = { fallback, "Custom/Exists" };
        string xml = "<Defs><iconPath>Custom/Missing</iconPath><texPath>Custom/Exists</texPath><factionIconPath>Custom/Missing</factionIconPath><expandingIconTexture>Custom/Missing</expandingIconTexture><texture>Custom/Missing</texture><iconPath>Custom/Missing</iconPath></Defs>";
        AssetPathFallbackRegistryModel registry = AssetPathFallbackRegistryModel.Scan(new string[] { xml }, inventory);
        Check(registry.Entries.Count == 5, "all five tags and deduplication");
        Check(registry.Entries[2].Tag == "iconPath" && registry.Entries[2].Count == 2, "count and ordinal ordering");
        string rewritten = registry.Rewrite(xml, true);
        XmlDocument doc = new XmlDocument(); doc.LoadXml(rewritten);
        Check(doc.SelectSingleNode("/Defs/texPath").InnerText == "Custom/Exists", "shipped preserved");
        foreach (XmlNode n in doc.SelectNodes("/Defs/*[name() != 'texPath']")) Check(n.InnerText == fallback, "missing replaced");
        Reject(delegate { registry.Rewrite(xml, false); });
        Reject(delegate { registry.Rewrite("<Defs><iconPath>Other/NotScanned</iconPath></Defs>", true); });
        string good = "<Defs><texPath>Custom/Exists</texPath></Defs>";
        Check(registry.Rewrite(good, false).Contains("Custom/Exists"), "normal mode available path");
        // Reconstruct exactly two occurrences across separately ordered documents.
        AssetPathFallbackRegistryModel permuted = AssetPathFallbackRegistryModel.Scan(new string[] { xml.Replace("<iconPath>Custom/Missing</iconPath>", "").Replace("</Defs>", "<iconPath>Custom/Missing</iconPath></Defs>"), "<Defs><iconPath>Custom/Missing</iconPath></Defs>" }, new string[] { "Custom/Exists", fallback });
        Check(registry.StateDigest == permuted.StateDigest, "document and inventory order independent");
        string state = AssetFallbackRegistryXmlCodec.Serialize(registry);
        Check(state == AssetFallbackRegistryXmlCodec.Serialize(AssetFallbackRegistryXmlCodec.Deserialize(state)), "canonical round trip");
        Check(registry.StateDigest.Length == 64, "SHA-256 length");
        Reject(delegate { AssetFallbackRegistryXmlCodec.Deserialize(state.Replace("Custom/Missing", "Custom/Changed")); });
        Reject(delegate { AssetFallbackRegistryXmlCodec.Deserialize(state.Replace("count=\"2\"", "count=\"02\"")); });
        Reject(delegate { AssetFallbackRegistryXmlCodec.Deserialize(state.Replace("version=\"1\"", "version=\"2\"")); });
        Reject(delegate { AssetFallbackRegistryXmlCodec.Deserialize(state.Replace("<entry ", "<entry extra=\"x\" ")); });
        string inconsistent = state.Replace("tag=\"factionIconPath\" path=\"Custom/Missing\" count=\"1\" available=\"false\"", "tag=\"factionIconPath\" path=\"Custom/Missing\" count=\"1\" available=\"true\"");
        Check(inconsistent != state, "inconsistent fixture changed");
        Reject(delegate { AssetFallbackRegistryXmlCodec.Deserialize(Rehash(inconsistent)); });
        Reject(delegate { AssetFallbackRegistryXmlCodec.Deserialize(" " + state); });
        Reject(delegate { AssetFallbackRegistryXmlCodec.Deserialize("<!DOCTYPE assetFallbackRegistry [<!ENTITY x 'a'>]>" + state); });
        Reject(delegate { AssetPathFallbackRegistryModel.Scan(new string[] { "<!DOCTYPE Defs [<!ENTITY x 'a'>]><Defs><iconPath>&x;</iconPath></Defs>" }, inventory); });
        Reject(delegate { AssetPathFallbackRegistryModel.Scan(new string[] { xml }, new string[] { "Custom/Exists" }); });
        Reject(delegate { AssetPathFallbackRegistryModel.Scan(new string[] { xml }, new string[] { fallback, fallback }); });
        Reject(delegate { AssetPathFallbackRegistryModel.Scan(new string[] { "<Defs xmlns='urn:x'><iconPath>Good</iconPath></Defs>" }, inventory); });
        Reject(delegate { AssetPathFallbackRegistryModel.Scan(new string[] { "<Defs><iconPath><x>Good</x></iconPath></Defs>" }, inventory); });
        Reject(delegate { AssetPathFallbackRegistryModel.Scan(new string[] { "<Defs><iconPath a='1'>Good</iconPath></Defs>" }, inventory); });
        string[] bad = { "", "/root", "root/", "root//x", "../x", "x/../y", "x\\y", "x.png", "x.PSD", "C:/x", "x y", "x\nY", "http://x", ".", "x/./y", "x\u0001y" };
        foreach (string path in bad) Check(!AssetPathFallbackRegistryModel.IsSafePath(path), "unsafe path " + path);
        Check(AssetPathFallbackRegistryModel.IsSafePath("UI/Icons/Example_01-A"), "safe path");
        Check(registry.Entries.IsReadOnly, "immutable list");
        timer.Stop();
        Console.WriteLine("Batch93A: {0} checks passed in {1} ms", checks, timer.ElapsedMilliseconds);
        if (timer.ElapsedMilliseconds >= 400) throw new Exception("Test budget exceeded.");
    }
}
