using System;
using System.Diagnostics;
using System.Xml;
using Inheritance.Core;

internal static class Batch95ATests
{
    private static int checks;
    private static void Check(bool condition, string name) { checks++; if (!condition) throw new Exception(name); }
    private static bool Has(ModLoadOrderReport r, string code, string id, string related)
    { foreach (ModLoadOrderIssue i in r.Issues) if (i.Code == code && i.PackageId == id && i.RelatedPackageId == related) return true; return false; }
    private static void Reject(Action action, string name) { bool rejected = false; try { action(); } catch (Exception ex) { if (!(ex is ArgumentException) && !(ex is FormatException) && !(ex is XmlException)) throw; rejected = true; } Check(rejected, name); }
    private static int Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        string[] good = { "brrainz.harmony", "ludeon.rimworld", "ludeon.rimworld.royalty", "ludeon.rimworld.ideology", "ludeon.rimworld.biotech", "ludeon.rimworld.odyssey", "erdelf.humanoidalienraces", "inheritance.core", "inheritance.world", "inheritance.colony", "inheritance.genes", "inheritance.species.forge", "inheritance.architecture.forge", "inheritance.arsenal.forge" };
        ModLoadOrderReport valid = ModLoadOrderCompatibilityModel.Evaluate(good);
        Check(valid.IsCompatible, "valid order");
        Check(ModLoadOrderCompatibilityModel.Evaluate(new[] { "ludeon.rimworld", "inheritance.core" }).IsCompatible, "optional mods absent");
        Check(Has(ModLoadOrderCompatibilityModel.Evaluate(new string[0]), "MissingDependency", "ludeon.rimworld", ""), "missing base");
        ModLoadOrderReport bad = ModLoadOrderCompatibilityModel.Evaluate(new[] { "ludeon.rimworld", "inheritance.colony", "inheritance.species.forge", "erdelf.humanoidalienraces", "inheritance.core", "ludeon.rimworld.biotech", "ludeon.rimworld.anomaly", "INHERITANCE.CORE" });
        Check(Has(bad, "WrongOrder", "inheritance.colony", "inheritance.core"), "colony before core");
        Check(Has(bad, "WrongOrder", "inheritance.species.forge", "erdelf.humanoidalienraces"), "species before HAR");
        Check(Has(bad, "WrongOrder", "inheritance.species.forge", "ludeon.rimworld.biotech"), "species before biotech");
        Check(Has(bad, "DuplicatePackage", "inheritance.core", "inheritance.core"), "case insensitive duplicate");
        Check(Has(bad, "ExcludedDlc", "ludeon.rimworld.anomaly", ""), "excluded DLC");
        ModLoadOrderReport missing = ModLoadOrderCompatibilityModel.Evaluate(new[] { "ludeon.rimworld", "inheritance.species.forge", "inheritance.genes", "inheritance.starts" });
        Check(Has(missing, "MissingDependency", "inheritance.species.forge", "erdelf.humanoidalienraces"), "missing HAR");
        Check(Has(missing, "MissingDependency", "inheritance.species.forge", "inheritance.core"), "missing core");
        Check(Has(missing, "MissingDependency", "inheritance.genes", "ludeon.rimworld.biotech"), "missing biotech");
        Check(Has(missing, "MissingDependency", "inheritance.starts", "inheritance.settlement"), "missing settlement");
        Check(Has(ModLoadOrderCompatibilityModel.Evaluate(new[] { "ludeon.rimworld", "brrainz.harmony" }), "WrongOrder", "ludeon.rimworld", "brrainz.harmony"), "harmony order");
        Check(Has(ModLoadOrderCompatibilityModel.Evaluate(new[] { "ludeon.rimworld", "ludeon.rimworld.odyssey", "ludeon.rimworld.royalty" }), "WrongOrder", "ludeon.rimworld.odyssey", "ludeon.rimworld.royalty"), "DLC order");
        Check(Has(ModLoadOrderCompatibilityModel.Evaluate(new[] { "ludeon.rimworld", "inheritance.core", "ludeon.rimworld.royalty" }), "WrongOrder", "inheritance.core", "ludeon.rimworld.royalty"), "DLC before mods");
        ModLoadOrderReport legacy = ModLoadOrderCompatibilityModel.EvaluateEntries(new[] { new ModLoadOrderEntry("ludeon.rimworld"), new ModLoadOrderEntry("inheritance.core"), new ModLoadOrderEntry("old.core", "1.6", "inheritance.core") });
        Check(Has(legacy, "LegacyVersion", "old.core", "inheritance.core"), "legacy warning");
        Check(Has(legacy, "LegacyDuplicate", "old.core", "inheritance.core"), "legacy identity conflict");
        ModLoadOrderReport same = ModLoadOrderCompatibilityModel.EvaluateEntries(new[] { new ModLoadOrderEntry("ludeon.rimworld"), new ModLoadOrderEntry("inheritance.core", "1.6", null), new ModLoadOrderEntry("inheritance.core", "1.7", null) });
        Check(Has(same, "LegacyDuplicate", "inheritance.core", "inheritance.core"), "same id old version");
        Check(Has(same, "DuplicatePackage", "inheritance.core", "inheritance.core"), "same id duplicate");
        foreach (ModLoadOrderIssue issue in bad.Issues) Check(issue.SuggestionEn.Length > 0 && issue.SuggestionJa.Length > 0, "bilingual advice");
        string xml = ModLoadOrderXmlCodec.Write(bad);
        Check(xml == ModLoadOrderXmlCodec.Write(ModLoadOrderXmlCodec.Read(xml)), "round trip");
        Check(xml == ModLoadOrderXmlCodec.Write(ModLoadOrderCompatibilityModel.Evaluate(new[] { "ludeon.rimworld", "inheritance.colony", "inheritance.species.forge", "erdelf.humanoidalienraces", "inheritance.core", "ludeon.rimworld.biotech", "ludeon.rimworld.anomaly", "inheritance.core" })), "deterministic normalization");
        Check(ModLoadOrderXmlCodec.Write(legacy) == ModLoadOrderXmlCodec.Write(ModLoadOrderXmlCodec.Read(ModLoadOrderXmlCodec.Write(legacy))), "legacy metadata round trip");
        Reject(delegate { ModLoadOrderXmlCodec.Read("<!DOCTYPE x [<!ENTITY a SYSTEM 'file:///C:/secret'>]><ModLoadOrderReport>&a;</ModLoadOrderReport>"); }, "DTD prohibited");
        Reject(delegate { ModLoadOrderXmlCodec.Read(xml.Replace("WrongOrder", "OtherOrder")); }, "tampered issues");
        Reject(delegate { ModLoadOrderXmlCodec.Read(xml.Replace("version=\"1\"", "version=\"2\"")); }, "unknown version");
        Reject(delegate { ModLoadOrderXmlCodec.Read(xml.Replace("<Issues>", "<Extra /><Issues>")); }, "unknown element");
        Reject(delegate { ModLoadOrderCompatibilityModel.Evaluate(new[] { "bad id" }); }, "invalid ID");
        Reject(delegate { new ModLoadOrderEntry("old.core", "1.7", "inheritance.core"); }, "unproven legacy identity");
        timer.Stop(); Console.WriteLine("Batch95A: {0} checks passed in {1} ms", checks, timer.ElapsedMilliseconds);
        if (timer.ElapsedMilliseconds >= 400) throw new Exception("Test runtime exceeded 400 ms.");
        return 0;
    }
}
