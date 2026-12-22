using System;
using System.Collections.Generic;
using System.Diagnostics;
using Inheritance.Core;

internal static class ValidatorTests
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static XmlCrossRefAuditReport Audit(string xml) { return RimWorld17DefCrossReferenceValidator.Audit(new Dictionary<string, string> { { "Mods/X/Defs/test.xml", xml } }); }
    private static bool Has(XmlCrossRefAuditReport report, string code) { foreach (XmlCrossRefError error in report.Errors) if (error.Code == code) return true; return false; }
    private static void Reject(string xml, string code) { XmlCrossRefAuditReport report = Audit(xml); Check(Has(report, code), code); }
    private static void Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        string valid = "<Defs><ThingDef Abstract='True' Name='LocalBase' ParentName='BuildingBase'/><ThingDef ParentName='LocalBase'><defName>Valid_1</defName><graphicData><texPath>Things/A</texPath></graphicData></ThingDef><GeneCategoryDef><defName>Custom</defName></GeneCategoryDef><GeneDef><defName>Gene_1</defName><displayCategory>Custom</displayCategory><iconPath>Genes/A</iconPath></GeneDef><ResearchProjectDef><defName>CustomResearch</defName><prerequisites><li>Electricity</li></prerequisites></ResearchProjectDef><ResearchProjectDef><defName>Another</defName><prerequisites><li>CustomResearch</li></prerequisites></ResearchProjectDef><PawnKindDef><defName>Pawn</defName><lifeStages><li><bodyGraphicData><texPath>Pawn/A</texPath></bodyGraphicData></li></lifeStages></PawnKindDef></Defs>";
        Check(Audit(valid).IsValid, "valid local and vanilla references");
        Reject("<Other/>", "INVALID_ROOT");
        Reject("<!DOCTYPE Defs [<!ENTITY e SYSTEM 'file:///secret'>]><Defs>&e;</Defs>", "INVALID_XML");
        Reject("<Defs><ThingDef><defName>bad-name</defName></ThingDef><ThingDef><defName>bad name</defName></ThingDef></Defs>", "INVALID_DEFNAME");
        Reject("<Defs><ThingDef/><ThingDef><defName>A</defName><defName>B</defName></ThingDef></Defs>", "INVALID_DEFNAME");
        Reject("<Defs><ThingDef><defName>A</defName></ThingDef><ThingDef><defName>A</defName></ThingDef></Defs>", "DUPLICATE_DEFNAME");
        Check(Audit("<Defs><ThingDef><defName>A</defName></ThingDef><GeneCategoryDef><defName>A</defName></GeneCategoryDef></Defs>").IsValid, "distinct def types");
        Reject("<Defs><ThingDef Abstract='True' Name='A'><defName>X</defName></ThingDef></Defs>", "ABSTRACT_DEFNAME");
        foreach (string parent in new string[] { "BaseHuman", "FestivalBase", "Settlement", "FactionBase", "Missing" }) Reject("<Defs><ThingDef ParentName='" + parent + "'><defName>A</defName></ThingDef></Defs>", "UNKNOWN_PARENT");
        foreach (string parent in new string[] { "BuildingBase", "BasePawn", "ResourceBase", "ApparelMakeableBase", "BaseMeleeWeapon_Sharp_Quality", "BaseHumanMakeableGun" }) Check(Audit("<Defs><ThingDef ParentName='" + parent + "'><defName>A</defName></ThingDef></Defs>").IsValid, parent);
        Reject("<Defs><ThingDef Abstract='True' Name='A' ParentName='B'/><ThingDef Abstract='True' Name='B' ParentName='A'/></Defs>", "PARENT_CYCLE");
        Reject("<Defs><GeneDef><defName>A</defName><displayCategory>Unknown</displayCategory><iconPath>X</iconPath></GeneDef></Defs>", "UNKNOWN_GENE_CATEGORY");
        Reject("<Defs><GeneDef><defName>A</defName></GeneDef></Defs>", "MISSING_ICON_PATH");
        Reject("<Defs><ThingDef><defName>A</defName><graphicData><texPath> </texPath></graphicData></ThingDef></Defs>", "MISSING_TEX_PATH");
        Reject("<Defs><ThingDef><defName>A</defName><iconPath/></ThingDef></Defs>", "EMPTY_ICON_PATH");
        Reject("<Defs><PawnKindDef><defName>A</defName><lifeStages/></PawnKindDef></Defs>", "MISSING_LIFE_STAGES");
        Reject("<Defs><ResearchProjectDef><defName>A</defName><prerequisites><li>Missing</li></prerequisites></ResearchProjectDef></Defs>", "UNKNOWN_RESEARCH");
        Reject("<Defs><ThingDef MayRequire='ludeon.rimworld.anomaly'><defName>A</defName></ThingDef></Defs>", "ANOMALY_REFERENCE");
        Reject("<Defs><ThingDef><defName>CreepJoiner</defName></ThingDef></Defs>", "ANOMALY_REFERENCE");
        Reject("<Defs><ThingDef><defName>My_AnomalyThing</defName></ThingDef></Defs>", "ANOMALY_REFERENCE");
        Check(Has(RimWorld17DefCrossReferenceValidator.Audit(new Dictionary<string, string> { { "About/About.xml", "<ModMetaData><packageId>ludeon.rimworld.anomaly</packageId></ModMetaData>" } }), "ANOMALY_REFERENCE"), "non-Defs package references");
        Check(Audit("<Defs><GeneDef Abstract='True' Name='G'><iconPath>G</iconPath><displayCategory>Ability</displayCategory></GeneDef><GeneDef ParentName='G'><defName>A</defName></GeneDef><PawnKindDef Abstract='True' Name='P'><lifeStages><li/></lifeStages></PawnKindDef><PawnKindDef ParentName='P'><defName>B</defName></PawnKindDef></Defs>").IsValid, "inherited required fields");
        Dictionary<string, string> one = new Dictionary<string, string>(); one.Add("Defs/b.xml", "<Defs><ThingDef><defName>B</defName></ThingDef></Defs>"); one.Add("Defs/a.xml", "<Defs><ThingDef><defName>A</defName></ThingDef></Defs>");
        Dictionary<string, string> two = new Dictionary<string, string>(); two.Add("Defs/a.xml", one["Defs/a.xml"]); two.Add("Defs/b.xml", one["Defs/b.xml"]);
        string hash = RimWorld17DefCrossReferenceValidator.Audit(one).Sha256Digest;
        Check(hash.Length == 64 && hash == RimWorld17DefCrossReferenceValidator.Audit(two).Sha256Digest, "deterministic digest");
        two["Defs/b.xml"] += " "; Check(hash != RimWorld17DefCrossReferenceValidator.Audit(two).Sha256Digest, "digest binds content");
        Check(((ICollection<XmlCrossRefError>)Audit(valid).Errors).IsReadOnly, "immutable errors");
        timer.Stop(); Console.WriteLine("Batch 107A: " + checks + " passed, 0 failed; " + timer.ElapsedMilliseconds + " ms");
        if (timer.ElapsedMilliseconds >= 400) throw new Exception("Test budget exceeded");
    }
}
