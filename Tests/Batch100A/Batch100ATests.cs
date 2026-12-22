using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Inheritance.Core;

internal static class Batch100ATests
{
    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(Action action, string message) { bool failed = false; try { action(); } catch (FormatException) { failed = true; } catch (System.Xml.XmlException) { failed = true; } Check(failed, message); }
    public static int Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        string csv = File.ReadAllText(@"C:\Inheritance\Docs\ArtDirection\Inheritance_Prompts_132.csv");
        var entries = ArtTextureManifestBridgeModel.ParseCsv(csv);
        Check(entries.Count == 132, "catalog count");
        Check(entries[0].AssetId == "M1-MBS" && entries[131].AssetId == "M6-G02", "catalog boundaries");
        Check(entries[12].TargetTexPath == "Inheritance/Things/starmound/Architecture/INH_Arch_StarmoundSteleWall", "provisional path");
        Check(entries[0].IsRecolorableGrayscale && !entries[12].IsRecolorableGrayscale, "grayscale policy");
        HashSet<string> fallbacks = new HashSet<string>(StringComparer.Ordinal);
        foreach (ArtAssetEntry e in entries) fallbacks.Add(e.SafeVanillaFallbackTexPath);
        var none = ArtTextureManifestBridgeModel.Evaluate(entries, new string[0], new string[0]);
        Check(!none.AllPathsResolved && none.Unresolved.Count == 132 && none.MissingCustom.Count == 132, "fail closed");
        var fallback = ArtTextureManifestBridgeModel.Evaluate(entries, new string[0], fallbacks);
        Check(fallback.AllPathsResolved && fallback.MissingCustom.Count == 132 && fallback.CountsByCulture["forge"] == 22, "fallback coverage");
        Check(fallback.CountsByCategory["Species"] == 72 && fallback.CountsByCategory["Arch"] == 24 && fallback.CountsByCategory["Wep"] == 12 && fallback.CountsByCategory["App"] == 12 && fallback.CountsByCategory["Good"] == 12, "categories");
        var mixed = ArtTextureManifestBridgeModel.Evaluate(entries, new string[] { entries[0].TargetTexPath }, fallbacks);
        Check(mixed.Resolutions[0].UsesCustom && mixed.Resolutions[0].ResolvedTexPath == entries[0].TargetTexPath && mixed.MissingCustom.Count == 131, "custom preference");
        Check(!ArtTextureManifestBridgeModel.Evaluate(entries, new string[] { entries[0].TargetTexPath.ToUpperInvariant() }, new string[0]).Resolutions[0].UsesCustom, "case sensitive");
        string xml = ArtTextureManifestXmlCodec.Serialize(entries); string digest = ArtTextureManifestXmlCodec.StateDigest(entries);
        Check(digest.Length == 64 && xml.Contains(digest), "sha256");
        Check(ArtTextureManifestXmlCodec.Serialize(ArtTextureManifestXmlCodec.Deserialize(xml)) == xml, "roundtrip");
        Reject(delegate { ArtTextureManifestXmlCodec.Deserialize(xml.Replace("M1-MBS", "M1-MBX")); }, "tamper");
        Reject(delegate { ArtTextureManifestXmlCodec.Deserialize("<!DOCTYPE x [<!ENTITY ext SYSTEM 'file:///C:/secret'>]>" + xml); }, "DTD");
        Reject(delegate { ArtTextureManifestXmlCodec.Deserialize(xml.Replace("<Asset ", "<Asset unknown=\"x\" ")); }, "extra attribute");
        Reject(delegate { ArtTextureManifestXmlCodec.Deserialize(" " + xml); }, "noncanonical XML");
        Reject(delegate { ArtTextureManifestBridgeModel.ParseCsv(csv.Replace("M1-MBS,", "M1-MBE,")); }, "duplicate ID");
        Reject(delegate { ArtTextureManifestBridgeModel.ParseCsv(csv.Replace("INH_Arch_StarmoundArchive", "INH_Arch_StarmoundArchiveX")); }, "wrong def");
        Reject(delegate { ArtTextureManifestBridgeModel.ParseCsv(csv + "\"unterminated"); }, "bad csv quoting");
        string quoted = csv.Replace("M1-MBS,", "\"M1-MBS\",");
        Check(ArtTextureManifestBridgeModel.ParseCsv(quoted).Count == 132, "quoted field");
        quoted = csv.Replace("M1-MBS,", "\"M1-MBS\",").Replace("mineral skin and veins", "\"mineral, \"\"skin\"\"\nveins\"");
        Check(ArtTextureManifestBridgeModel.ParseCsv(quoted).Count == 132, "quoted comma quote newline");
        timer.Stop(); Console.WriteLine("Batch100A: " + checks + " checks passed in " + timer.ElapsedMilliseconds + " ms");
        return 0;
    }
}
