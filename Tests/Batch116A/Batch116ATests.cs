using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

internal static class Batch116ATests
{
    private static int checks;
    private static void Check(bool condition, string name)
    { checks++; if (!condition) throw new Exception(name); }
    private static void Reject(string xml)
    {
        bool rejected = false;
        try { CultureSoundAndEffectRefXmlCodec.Read(xml); }
        catch (XmlException) { rejected = true; }
        Check(rejected, "Expected XML rejection");
    }
    private static void Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        List<string> items = new List<string>();
        foreach (CultureContentItem item in SixCultureContentCatalogue.CreateStandard60()) items.Add(item.DefName);
        Check(items.Count == 60 && CultureSoundAndEffectRegistry.HasExactItemCoverage(items), "Catalog coverage");
        items.RemoveAt(0);
        Check(!CultureSoundAndEffectRegistry.HasExactItemCoverage(items), "Missing item");
        items.Add(items[0]);
        Check(!CultureSoundAndEffectRegistry.HasExactItemCoverage(items), "Duplicate item");
        items[items.Count - 1] = "INH_Good_Unknown";
        Check(!CultureSoundAndEffectRegistry.HasExactItemCoverage(items), "Unexpected item");
        Check(CultureSoundAndEffectRegistry.Entries.Count == 68, "Registry count");
        foreach (CultureSoundAndEffectRef entry in CultureSoundAndEffectRegistry.Entries)
        {
            Check(Object.ReferenceEquals(entry, CultureSoundAndEffectRegistry.Find(entry.Key)), "Lookup");
            Check(entry.SoundDefName.Length > 0 && entry.FleckDefName.Length > 0, "References");
            if (entry.Key.StartsWith("INH_Ritual_", StringComparison.Ordinal)) Check(entry.RequiredDlc == "Ludeon.RimWorld.Ideology", "Ritual DLC");
            else Check(entry.RequiredDlc == "", "Core references");
        }
        Check(CultureSoundAndEffectRegistry.Find("missing") == null, "Unknown key");
        HashSet<string> sounds = new HashSet<string>();
        HashSet<string> flecks = new HashSet<string>();
        foreach (CultureSoundAndEffectRef entry in CultureSoundAndEffectRegistry.Entries) { sounds.Add(entry.SoundDefName); flecks.Add(entry.FleckDefName); }
        Check(CultureSoundAndEffectRegistry.FindMissingReferences(sounds, flecks).Count == 0, "Reference audit");
        sounds.Remove("Shot_Shotgun");
        flecks.Remove("Smoke");
        Check(CultureSoundAndEffectRegistry.FindMissingReferences(sounds, flecks).Count == 2, "Missing references");
        Check(CultureSoundAndEffectRegistry.FindMissingReferences(flecks, sounds).Count > 0, "Type isolation");
        string xml = CultureSoundAndEffectRefXmlCodec.Write();
        Check(CultureSoundAndEffectRefXmlCodec.Read(xml).Count == 68, "Round trip");
        Check(CultureSoundAndEffectRefXmlCodec.Digest().Length == 64, "SHA256 length");
        string body = xml.Substring(xml.IndexOf("<Entries>", StringComparison.Ordinal));
        body = body.Substring(0, body.Length - "</CultureSoundAndEffectRegistry>".Length);
        using (SHA256 sha = SHA256.Create())
        {
            byte[] digest = sha.ComputeHash(Encoding.UTF8.GetBytes(body));
            string hex = BitConverter.ToString(digest).Replace("-", "").ToLowerInvariant();
            Check(hex == CultureSoundAndEffectRefXmlCodec.Digest(), "Independent SHA256");
        }
        Check(xml == CultureSoundAndEffectRefXmlCodec.Write(), "Deterministic encoding");
        Reject(xml.Replace("Shot_Shotgun", "Shot_Bogus"));
        Reject(xml.Replace("version=\"1\"", "version=\"2\""));
        Reject(xml.Replace("sha256=\"", "sha256=\"0"));
        Reject(xml.Replace("<Entries>", "<Entries><Entry key=\"duplicate\" />"));
        Reject("<!DOCTYPE x [<!ENTITY x SYSTEM 'file:///C:/secret'>]><x>&x;</x>");
        Reject("<x/>");
        Reject(xml + " ");
        Reject(new String('x', 65537));
        watch.Stop();
        Console.WriteLine("Batch 116A: {0} checks passed in {1} ms", checks, watch.ElapsedMilliseconds);
        if (watch.ElapsedMilliseconds >= 400) throw new Exception("Test runtime exceeded 400 ms");
    }
}
