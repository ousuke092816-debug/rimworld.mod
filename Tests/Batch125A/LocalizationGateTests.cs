using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using Inheritance.Core;

public static class LocalizationGateTests
{
    private static int checks;
    private static void Check(bool condition, string message)
    { checks++; if (!condition) throw new Exception(message); }
    private static bool Has(LocalizationGateReport report, string code, string key)
    { foreach (LocalizationGateIssue issue in report.Issues) if (issue.Code == code && (key == null || issue.Key == key)) return true; return false; }
    private static void Write(string root, string language, string kind, string path, string xml)
    {
        string file = Path.Combine(Path.Combine(Path.Combine(Path.Combine(root, "M"), "Languages"), language), Path.Combine(kind, path));
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        File.WriteAllText(file, xml, new UTF8Encoding(false));
    }
    private static void Put(string root, string language, string xml)
    { Write(root, language, "Keyed", "a.xml", xml); }

    public static void Main(string[] args)
    {
        string root = Path.Combine(args[0], "fixture-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        Stopwatch watch = Stopwatch.StartNew();
        try
        {
            Put(root, "English", "<LanguageData><K>Hello {0} {PAWN_nameDef} {0} {{literal}}</K><ForgeCultureTitle>Forge culture</ForgeCultureTitle><Description>smithing</Description><ForgeBuilding.label>forge</ForgeBuilding.label></LanguageData>");
            Put(root, "Japanese", "<LanguageData><K>{PAWN_nameDef} {0} {{literal}}</K><ForgeCultureTitle>炉の文化</ForgeCultureTitle><Description>鍛冶を行う</Description><ForgeBuilding.label>鍛冶場</ForgeBuilding.label></LanguageData>");
            Write(root, "English", "DefInjected", "ThingDef/a.xml", "<LanguageData><Thing.label>stone</Thing.label></LanguageData>");
            Write(root, "Japanese", "DefInjected", "ThingDef/different.xml", "<LanguageData><Thing.label>石</Thing.label></LanguageData>");
            LocalizationGateReport clean = LocalizationKeyCoverageGateModel.Audit(root);
            Check(clean.Passed && clean.EnglishKeyCount == 5 && clean.JapaneseKeyCount == 5, "matching sets and allowed non-title smithing");
            Check(clean.Sha256.Length == 64 && clean.Sha256 == LocalizationKeyCoverageGateModel.Audit(root).Sha256, "stable SHA-256");
            Write(root, "Japanese", "DefInjected", "ThingDef/different.xml", "<LanguageData><Thing.label>岩</Thing.label></LanguageData>");
            Check(clean.Sha256 != LocalizationKeyCoverageGateModel.Audit(root).Sha256, "digest includes values");
            Put(root, "Japanese", "<LanguageData><K>{1} {PAWN_nameDef}</K><ForgeCultureTitle>鍛冶の文化</ForgeCultureTitle><Extra>TODO FIXME TBD � 星塚 ã‚</Extra><Empty>  </Empty><Description>鍛冶を行う</Description></LanguageData>");
            LocalizationGateReport bad = LocalizationKeyCoverageGateModel.Audit(root);
            Check(Has(bad, "PlaceholderMismatch", "M/Keyed/K"), "placeholder mismatch");
            Check(Has(bad, "LegacyForgeTitle", "M/Keyed/ForgeCultureTitle"), "forge title drift");
            Check(Has(bad, "ExtraKey", "M/Keyed/Extra") && Has(bad, "ExtraKey", "M/Keyed/Empty"), "extra exact keys");
            Check(Has(bad, "StubValue", "M/Keyed/Extra") && Has(bad, "ReplacementCharacter", "M/Keyed/Extra") && Has(bad, "LegacyStarmound", "M/Keyed/Extra") && Has(bad, "Mojibake", "M/Keyed/Extra") && Has(bad, "EmptyValue", "M/Keyed/Empty"), "value defects");
            Put(root, "English", "<LanguageData><OnlyEnglish>methodology</OnlyEnglish><K>{0}</K><ForgeCultureTitle>Forge</ForgeCultureTitle></LanguageData>");
            bad = LocalizationKeyCoverageGateModel.Audit(root);
            Check(Has(bad, "MissingKey", "M/Keyed/OnlyEnglish") && !Has(bad, "StubValue", "M/Keyed/OnlyEnglish"), "missing exact key and word boundaries");
            Write(root, "English", "Keyed", "b.xml", "<LanguageData><K>duplicate</K></LanguageData>");
            Check(Has(LocalizationKeyCoverageGateModel.Audit(root), "DuplicateKey", "M/Keyed/K"), "duplicates fail");
            Put(root, "Japanese", "<!DOCTYPE LanguageData [<!ENTITY x 'unsafe'>]><LanguageData><K>&x;</K></LanguageData>");
            Check(Has(LocalizationKeyCoverageGateModel.Audit(root), "InvalidXml", "M/Keyed/a.xml"), "DTD prohibited");
            Put(root, "Japanese", "<LanguageData><K><nested>not a translation</nested></K></LanguageData>");
            Check(Has(LocalizationKeyCoverageGateModel.Audit(root), "InvalidXml", "M/Keyed/a.xml"), "nested value rejected");
            Directory.CreateDirectory(Path.Combine(root, "Untranslated"));
            Check(Has(LocalizationKeyCoverageGateModel.Audit(root), "MissingLanguages", "Untranslated"), "missing languages rejected");
            Directory.CreateDirectory(Path.Combine(Path.Combine(root, "Untranslated"), "Languages"));
            Check(Has(LocalizationKeyCoverageGateModel.Audit(root), "MissingLanguage", "Untranslated"), "missing language rejected");
            watch.Stop();
            Check(watch.ElapsedMilliseconds < 400, "test runtime exceeded 400 ms: " + watch.ElapsedMilliseconds);
            Console.WriteLine("Batch125A: {0} checks passed in {1} ms", checks, watch.ElapsedMilliseconds);
            LocalizationGateReport live = LocalizationKeyCoverageGateModel.Audit(args[1]);
            Console.WriteLine("Installed XML: EN={0} JA={1} issues={2} digest={3}", live.EnglishKeyCount, live.JapaneseKeyCount, live.Issues.Count, live.Sha256);
            foreach (LocalizationGateIssue issue in live.Issues) Console.WriteLine("{0} {1} {2} {3}", issue.Code, issue.Language, issue.Key, issue.Detail);
        }
        finally { Directory.Delete(root, true); }
    }
}
