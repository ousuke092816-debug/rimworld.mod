using System;
using System.Diagnostics;
using System.Xml;
using Inheritance.Core;

internal static class SaveSchemaV10MigrationTests
{
    private static int checks;
    private const string Source = "<InheritanceSnapshot schemaVersion='9' rollbackBackupHash='existing'><entities><li id='e-1'><unknown a='1'>x</unknown></li></entities><pawns><li id='p-1'>pawn</li></pawns><cities><li id='c-1'>city</li></cities><goodwill><li from='a' to='b' value='-55'/></goodwill><silver><li amount='120.25'/><li amount='-3.25'/></silver><inventory><li id='steel' quantity='999999999999'/></inventory><researchIds><li>INH_Research_iron-tree</li><li>starmound-basics</li></researchIds><localizationKeys><li>INH_Test_Desc</li></localizationKeys><unknown>preserve</unknown></InheritanceSnapshot>";
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(string value)
    {
        bool failed = false;
        try { SaveSchemaV10MigrationModel.Migrate(value, false); }
        catch (Exception ex) { if (ex is XmlException || ex is FormatException || ex is NotSupportedException || ex is OverflowException) failed = true; else throw; }
        Check(failed, "invalid input accepted");
    }
    public static int Main()
    {
        Stopwatch clock = Stopwatch.StartNew();
        SaveSchemaV10MigrationResult preview = SaveSchemaV10MigrationModel.Migrate(Source, true);
        SaveSchemaV10MigrationResult result = SaveSchemaV10MigrationModel.Migrate(Source, false);
        Check(preview.DryRun && !result.DryRun && preview.Xml == result.Xml, "dry run");
        Check(result.Changed && result.BeforeCount == 7 && result.AfterCount == 7, "count");
        Check(result.BeforeSilver == 117m && result.AfterSilver == 117m, "silver");
        Check(result.Xml.Contains("rollbackBackupHash=\"existing\""), "backup hash");
        Check(result.Xml.Contains("<ModVersion>0.4.17</ModVersion>"), "version");
        Check(result.Xml.Contains("<status>unknown</status>"), "DLC unknown");
        Check(result.Xml.Contains("INH_Research_iron_tree") && result.Xml.Contains("starmound_basics"), "research");
        Check(result.Xml.Contains("INH_Test_Description") && result.Xml.Contains("<unknown>preserve</unknown>"), "keys and unknown");
        Check(result.Xml.Contains("quantity=\"999999999999\"") && result.Xml.Contains("value=\"-55\""), "inventory and goodwill");
        Check(result.Changes.Count == 6, "change entries");
        SaveSchemaV10MigrationResult second = SaveSchemaV10MigrationModel.Migrate(result.Xml, false);
        Check(!second.Changed && second.Xml == result.Xml && second.Changes.Count == 0, "idempotence");
        string noHash = Source.Replace(" rollbackBackupHash='existing'", "");
        SaveSchemaV10MigrationResult withHash = SaveSchemaV10MigrationModel.Migrate(noHash, false);
        XmlDocument doc = new XmlDocument(); doc.LoadXml(withHash.Xml);
        Check(doc.DocumentElement.GetAttribute("rollbackBackupHash").Length == 64, "hash length");
        Check(SaveSchemaV10MigrationModel.Migrate(noHash, false).Xml == withHash.Xml, "determinism");
        string supplied = Source.Replace("<unknown>preserve</unknown>", "<ModVersion>custom</ModVersion><DlcEnvironmentSnapshot><status>known</status></DlcEnvironmentSnapshot><unknown>preserve</unknown>");
        string kept = SaveSchemaV10MigrationModel.Migrate(supplied, false).Xml;
        Check(kept.Contains("<ModVersion>custom</ModVersion>") && kept.Contains("<status>known</status>"), "existing metadata");
        Reject(Source.Replace("schemaVersion='9'", "schemaVersion='11'"));
        Reject(Source.Replace("schemaVersion='9'", "schemaVersion='8'"));
        Reject(Source.Replace("schemaVersion='9'", "schemaVersion='not-a-number'"));
        Reject("<!DOCTYPE InheritanceSnapshot [<!ENTITY a 'x'>]>" + Source);
        Reject(Source + "<broken>");
        Reject(Source.Replace("<cities><li id='c-1'>city</li></cities>", ""));
        Reject(Source.Replace("<cities>", "<cities/><cities>"));
        Reject(Source.Replace("amount='120.25'", "amount='garbage'"));
        Reject(Source.Replace("<li>starmound-basics</li>", "<li>INH_Research_iron_tree</li>"));
        Reject(Source.Replace("INH_Research_iron-tree", "INH_Research_iron-!tree"));
        Reject(Source.Replace("<li>INH_Test_Desc</li>", "<li>INH_Test_Desc</li><li>INH_Test_Description</li>"));
        Reject(Source.Replace("<li>INH_Test_Desc</li>", "<li><part>INH_Test_Desc</part></li>"));
        Reject(Source.Replace("InheritanceSnapshot", "savegame"));
        clock.Stop();
        Console.WriteLine("Batch 120A: " + checks + " checks passed in " + clock.ElapsedMilliseconds + " ms");
        return 0;
    }
}
