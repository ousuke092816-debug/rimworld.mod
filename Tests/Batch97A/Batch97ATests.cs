using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using Inheritance.Core;

internal static class Batch97ATests
{
    private static int checks;
    private static void Check(bool value, string message)
    { checks++; if (!value) throw new Exception(message); }

    private static void Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        foreach (ReleaseDocKind kind in Enum.GetValues(typeof(ReleaseDocKind)))
        foreach (ReleaseDocLanguage language in Enum.GetValues(typeof(ReleaseDocLanguage)))
        {
            string document = ReleaseDocsGeneratorModel.Generate(kind, language);
            Check(ReleaseDocsGeneratorModel.Validate(document, kind, language), "generated document rejected");
            Check(document == ReleaseDocsGeneratorModel.Generate(kind, language), "nondeterministic output");
            Check(document.Contains("0.4.17") && document.Contains("1.7.5033"), "version missing");
            Check(document.Contains("300") && document.Contains("16") && document.Contains("60"), "catalog counts missing");
            Check(document.Contains("Royalty, Ideology, Biotech, Odyssey"), "DLCs missing");
            Check(!ReleaseDocsGeneratorModel.Validate(document + "\nAnomaly is supported.", kind, language), "accepted supported Anomaly");
            Check(!ReleaseDocsGeneratorModel.Validate(document + "\nNative verification PASS.", kind, language), "accepted native PASS");
            Check(!ReleaseDocsGeneratorModel.Validate(document + "\n実機検証 PASS", kind, language), "accepted Japanese native PASS");
            Check(!ReleaseDocsGeneratorModel.Validate(document.Replace("300", "301"), kind, language), "accepted stale count");
            Check(!ReleaseDocsGeneratorModel.Validate(document.Replace("Anomaly", "ANOMALY"), kind, language), "accepted edited document");
            Check(!ReleaseDocsGeneratorModel.Validate(null, kind, language), "accepted null");
            if (kind == ReleaseDocKind.ModuleGuide)
                foreach (ModuleContractDefinition module in InheritanceModuleGraph.CreateStandardManifest())
                    Check(document.Contains(module.PackageId), "missing module " + module.PackageId);
        }
        string en = ReleaseDocsGeneratorModel.Generate(ReleaseDocKind.WorkshopDescription, ReleaseDocLanguage.English);
        Check(en.Contains("Genes: " + InheritanceGeneExpansion300.CreateCombined300().Count), "gene count");
        Check(en.Contains("Xenotypes: " + InheritanceGeneExpansion300.CreateStandardSixteenXenotypes().Count), "xenotype count");
        Check(en.Contains("Culture items: " + SixCultureContentCatalogue.CreateStandard60().Count), "culture count");
        Check(en.Contains("Species: " + InheritanceSixSpeciesCatalog.CreateStandardSix().Count), "species count");
        Check(en.Contains("Start routes: " + InheritanceStartRoutes.CreateStandardEight().Count), "start count");
        Check(en.Contains("Supported DLCs: " + Enum.GetValues(typeof(SupportedDlcKind)).Length), "DLC count");
        Check(en.Contains("Species: 6") && en.Contains("Start routes: 8") && en.Contains("Supported DLCs: 4"), "expected live counts");
        foreach (string oldLine in new string[] { "Genes: 300", "Xenotypes: 16", "Culture items: 60", "Species: 6", "Start routes: 8", "Supported DLCs: 4" })
            Check(!ReleaseDocsGeneratorModel.Validate(en.Replace(oldLine, oldLine + "0"), ReleaseDocKind.WorkshopDescription, ReleaseDocLanguage.English), "accepted changed count " + oldLine);
        Check(en.Contains("remain pending") && en.Contains("Offline pure-model tests"), "verification status");
        Check(!ReleaseDocsGeneratorModel.Validate(en, ReleaseDocKind.ReleaseNotes, ReleaseDocLanguage.English), "accepted wrong kind");
        Check(!ReleaseDocsGeneratorModel.Validate(en, ReleaseDocKind.WorkshopDescription, ReleaseDocLanguage.Japanese), "accepted wrong language");
        CultureInfo before = Thread.CurrentThread.CurrentCulture;
        try { Thread.CurrentThread.CurrentCulture = new CultureInfo("ar-SA"); Check(en == ReleaseDocsGeneratorModel.Generate(ReleaseDocKind.WorkshopDescription, ReleaseDocLanguage.English), "culture-dependent output"); }
        finally { Thread.CurrentThread.CurrentCulture = before; }
        bool badKind = false;
        try { ReleaseDocsGeneratorModel.Generate((ReleaseDocKind)999, ReleaseDocLanguage.English); } catch (ArgumentOutOfRangeException) { badKind = true; }
        Check(badKind, "invalid kind accepted");
        bool badLanguage = false;
        try { ReleaseDocsGeneratorModel.Generate(ReleaseDocKind.ReleaseNotes, (ReleaseDocLanguage)999); } catch (ArgumentOutOfRangeException) { badLanguage = true; }
        Check(badLanguage, "invalid language accepted");
        watch.Stop();
        Console.WriteLine("Batch 97A: " + checks + " checks passed in " + watch.ElapsedMilliseconds + " ms");
        if (watch.ElapsedMilliseconds >= 400) throw new Exception("Batch 97A exceeded 400 ms");
    }
}
