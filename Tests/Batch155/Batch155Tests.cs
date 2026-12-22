using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

internal static class Batch155Tests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Empty = new string[0];
    private static readonly BackstorySkillOffset[] NoOffsets = new BackstorySkillOffset[0];
    private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Roles = { "Artisan", "Diplomat", "Guard" };
    private static readonly string[] Skills = { "Shooting", "Melee", "Construction", "Mining", "Cooking", "Plants", "Animals", "Crafting", "Artistic", "Medical", "Social", "Intellectual" };

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (XmlException) { Check(true, name); }
    }
    private static BackstoryCompatibilityTrait Trait(string id, string[] tags, string[] incompatible, params BackstorySkillOffset[] offsets)
    { return new BackstoryCompatibilityTrait(id, tags, incompatible, offsets); }
    private static List<BackstorySkillWorkTags> Maps()
    {
        List<BackstorySkillWorkTags> maps = new List<BackstorySkillWorkTags>();
        foreach (string skill in Skills) maps.Add(new BackstorySkillWorkTags(skill, new string[] { "Work_" + skill }));
        return maps;
    }
    private static BackstoryCompatibilitySnapshot Snapshot()
    {
        return new BackstoryCompatibilitySnapshot(BackstoryTraitCompatibilityModel.CreateDefaultStories(), new BackstoryCompatibilityTrait[] {
            Trait("Alpha", Empty, new string[] { "Beta" }),
            Trait("Beta", Empty, Empty),
            Trait("Blocked", new string[] { "Work_Crafting", "Work_Melee", "Work_Social" }, Empty),
            Trait("Bonus", Empty, Empty, new BackstorySkillOffset("Medical", 2)),
            Trait("High", Empty, Empty, new BackstorySkillOffset("Crafting", 20)),
            Trait("Minus", Empty, Empty, new BackstorySkillOffset("Crafting", -8))
        }, Maps());
    }
    private static string Id(string culture, string role, string stage) { return culture + "_" + role + "_" + stage; }
    private static int Offset(BackstoryCompatibilityResult result, string skill)
    { foreach (BackstorySkillOffset o in result.CombinedOffsets) if (o.Skill == skill) return o.Offset; return 0; }
    private static bool Has(BackstoryCompatibilityResult result, string value)
    { return result.Conflicts.Contains(value); }
    private static string Hash(string value)
    {
        using (SHA256 sha = SHA256.Create())
        {
            StringBuilder b = new StringBuilder();
            foreach (byte item in sha.ComputeHash(Encoding.UTF8.GetBytes(value))) b.Append(item.ToString("x2"));
            return b.ToString();
        }
    }
    // Hash the actual mutated catalogue bytes, without normalizing away the mutation.
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<catalogue", StringComparison.Ordinal);
        int end = xml.IndexOf("</catalogue>", StringComparison.Ordinal) + "</catalogue>".Length;
        string digest = Hash(xml.Substring(start, end - start));
        int hashStart = xml.IndexOf("sha256=\"", StringComparison.Ordinal) + 8;
        return xml.Substring(0, hashStart) + digest + xml.Substring(hashStart + 64);
    }
    private static void Mutation(string valid, string before, string after, string name)
    {
        Check(valid.Contains(before), name + " fixture");
        string mutated = valid.Replace(before, after);
        Check(mutated != valid, name + " changed");
        string rehashed = Rehash(mutated);
        Check(rehashed != mutated, name + " rehashed");
        Reject(delegate { BackstoryCompatibilityXml.Deserialize(rehashed); }, name + " rejection");
    }
    private static void Run()
    {
        BackstoryCompatibilitySnapshot snapshot = Snapshot();
        Check(snapshot.Stories.Count == 36, "catalogue count");
        Check(snapshot.SkillTags.Count == 12, "skill count");
        foreach (string culture in Cultures)
            foreach (string childRole in Roles)
                foreach (string adultRole in Roles)
                {
                    BackstoryCompatibilityResult result = BackstoryTraitCompatibilityModel.Evaluate(snapshot, Id(culture, childRole, "Childhood"), Id(culture, adultRole, "Adulthood"), new string[] { "Bonus" });
                    Check(result.Compatible && Offset(result, "Medical") == 2, culture + " " + childRole + " " + adultRole);
                    string childSkill = childRole == "Artisan" ? "Crafting" : childRole == "Diplomat" ? "Social" : "Melee";
                    string adultSkill = adultRole == "Artisan" ? "Crafting" : adultRole == "Diplomat" ? "Social" : "Melee";
                    Check(Offset(result, childSkill) == (childSkill == adultSkill ? 8 : 3), "child offset");
                    Check(Offset(result, adultSkill) == (childSkill == adultSkill ? 8 : 5), "adult offset");
                }
        string child = Id("Forge", "Artisan", "Childhood");
        string adult = Id("Forge", "Artisan", "Adulthood");
        Check(BackstoryTraitCompatibilityModel.AuditAll(snapshot).Count == 54 * snapshot.Traits.Count, "audit coverage");
        Check(Has(BackstoryTraitCompatibilityModel.Evaluate(snapshot, child, adult, new string[] { "Beta", "Alpha" }), "traits:Alpha:Beta"), "trait conflict");
        Check(Has(BackstoryTraitCompatibilityModel.Evaluate(snapshot, child, adult, new string[] { "Blocked" }), "disabled:Crafting:Work_Crafting"), "disabled work");
        Check(Has(BackstoryTraitCompatibilityModel.Evaluate(snapshot, child, adult, new string[] { "High" }), "offset-range:Crafting"), "total range");
        BackstoryCompatibilityResult cancelled = BackstoryTraitCompatibilityModel.Evaluate(snapshot, child, adult, new string[] { "Minus" });
        Check(cancelled.Compatible && Offset(cancelled, "Crafting") == 0 && cancelled.CombinedOffsets.Count == 0, "zero sum omitted");
        Check(BackstoryTraitCompatibilityModel.Evaluate(snapshot, child, adult, Empty).Compatible, "empty traits allowed");
        foreach (string culture in Cultures)
        {
            BackstoryCompatibilityResult recommendation = BackstoryTraitCompatibilityModel.Recommend(snapshot, culture, new string[] { "Beta", "Bonus" });
            Check(recommendation.Compatible && recommendation.Traits[0] == "Bonus" && Offset(recommendation, "Medical") == 2, "recommend best " + culture);
            Check(BackstoryTraitCompatibilityModel.Recommend(snapshot, culture, new string[] { "Blocked" }) == null, "no recommendation " + culture);
        }
        BackstoryCompatibilityResult tie = BackstoryTraitCompatibilityModel.Recommend(snapshot, "Forge", new string[] { "Beta", "Alpha" });
        Check(tie.Traits[0] == "Alpha" && tie.ChildhoodId == child && tie.AdulthoodId == adult, "lexical tie");
        Check(new BackstorySkillOffset("Melee", -20).Offset == -20, "minimum offset");
        Check(new BackstorySkillOffset("Melee", 20).Offset == 20, "maximum offset");
        Reject(delegate { new BackstorySkillOffset("Melee", -21); }, "below offset range");
        Reject(delegate { new BackstorySkillOffset("Melee", 21); }, "above offset range");
        Reject(delegate { new BackstorySkillOffset("Melee", 0); }, "zero offset");
        Reject(delegate { new BackstorySkillOffset(null, 1); }, "null skill");
        Reject(delegate { new BackstorySkillOffset("", 1); }, "empty skill");
        Reject(delegate { new BackstorySkillOffset("Unknown", 1); }, "unknown skill");
        Reject(delegate { Trait(null, Empty, Empty); }, "null id");
        Reject(delegate { Trait("", Empty, Empty); }, "empty id");
        Reject(delegate { Trait(" A", Empty, Empty); }, "whitespace id");
        Reject(delegate { Trait(new string('x', 129), Empty, Empty); }, "long id");
        Check(Trait(new string('x', 128), Empty, Empty).Id.Length == 128, "max id");
        Reject(delegate { Trait("Ano" + "maly", Empty, Empty); }, "excluded id");
        Reject(delegate { Trait("A", new string[] { "ano" + "maly_tag" }, Empty); }, "excluded work tag");
        Reject(delegate { Trait("A", Empty, new string[] { "Ano" + "maly" }); }, "excluded incompatible trait");
        Reject(delegate { Trait("A", new string[] { "Work", "work" }, Empty); }, "duplicate tags");
        Reject(delegate { Trait("A", Empty, new string[] { "a" }); }, "self conflict");
        Reject(delegate { Trait("A", null, Empty); }, "null tags");
        Reject(delegate { Trait("A", Empty, null); }, "null incompatible");
        Reject(delegate { new BackstorySkillWorkTags("Melee", Empty); }, "empty mapping");
        Reject(delegate { new BackstoryCompatibilityStory("Forge", "Unknown", "Childhood", Empty, NoOffsets); }, "unknown role");
        Reject(delegate { new BackstoryCompatibilityStory("Forge", "Guard", "Unknown", Empty, NoOffsets); }, "unknown stage");
        Reject(delegate { new BackstoryCompatibilityStory(null, "Guard", "Childhood", Empty, NoOffsets); }, "null culture");
        Reject(delegate { new BackstoryCompatibilityStory("Forge", "Guard", "Childhood", Empty, new BackstorySkillOffset[] { new BackstorySkillOffset("Melee", 1), new BackstorySkillOffset("Melee", 2) }); }, "duplicate offsets");
        Reject(delegate { new BackstoryCompatibilitySnapshot(null, snapshot.Traits, snapshot.SkillTags); }, "null stories");
        Reject(delegate { new BackstoryCompatibilitySnapshot(snapshot.Stories, null, snapshot.SkillTags); }, "null traits");
        Reject(delegate { new BackstoryCompatibilitySnapshot(snapshot.Stories, snapshot.Traits, null); }, "null maps");
        Reject(delegate { new BackstoryCompatibilitySnapshot(new BackstoryCompatibilityStory[0], snapshot.Traits, snapshot.SkillTags); }, "missing stories");
        List<BackstoryCompatibilityStory> duplicateStories = new List<BackstoryCompatibilityStory>(snapshot.Stories); duplicateStories[0] = duplicateStories[1];
        Reject(delegate { new BackstoryCompatibilitySnapshot(duplicateStories, snapshot.Traits, snapshot.SkillTags); }, "duplicate story");
        Reject(delegate { new BackstoryCompatibilitySnapshot(snapshot.Stories, new BackstoryCompatibilityTrait[] { snapshot.Traits[0], snapshot.Traits[0] }, snapshot.SkillTags); }, "duplicate trait");
        Reject(delegate { new BackstoryCompatibilitySnapshot(snapshot.Stories, new BackstoryCompatibilityTrait[] { Trait("A", Empty, new string[] { "Missing" }) }, snapshot.SkillTags); }, "unknown incompatible");
        List<BackstorySkillWorkTags> duplicateMaps = Maps(); duplicateMaps[0] = duplicateMaps[1];
        Reject(delegate { new BackstoryCompatibilitySnapshot(snapshot.Stories, snapshot.Traits, duplicateMaps); }, "duplicate mapping");
        Reject(delegate { BackstoryTraitCompatibilityModel.Evaluate(null, child, adult, Empty); }, "null snapshot");
        Reject(delegate { BackstoryTraitCompatibilityModel.Evaluate(snapshot, child, adult, null); }, "null selection");
        Reject(delegate { BackstoryTraitCompatibilityModel.Evaluate(snapshot, child, adult, new string[] { "Alpha", "alpha" }); }, "duplicate selection");
        Reject(delegate { BackstoryTraitCompatibilityModel.Evaluate(snapshot, child, adult, new string[] { "Missing" }); }, "unknown selection");
        Reject(delegate { BackstoryTraitCompatibilityModel.Evaluate(snapshot, child, adult, new string[] { "Ano" + "maly" }); }, "excluded selection");
        Reject(delegate { BackstoryTraitCompatibilityModel.Evaluate(snapshot, adult, child, Empty); }, "swapped stages");
        Reject(delegate { BackstoryTraitCompatibilityModel.Evaluate(snapshot, child, Id("Skymark", "Guard", "Adulthood"), Empty); }, "different cultures");
        Reject(delegate { BackstoryTraitCompatibilityModel.Recommend(snapshot, "Forge", Empty); }, "empty candidates");
        Reject(delegate { BackstoryTraitCompatibilityModel.Recommend(snapshot, "Unknown", new string[] { "Alpha" }); }, "unknown recommendation culture");
        string xml = BackstoryCompatibilityXml.Serialize(snapshot);
        Check(xml == BackstoryCompatibilityXml.Serialize(BackstoryCompatibilityXml.Deserialize(xml)), "exact XML roundtrip");
        Check(BackstoryCompatibilityXml.Digest(snapshot).Length == 64, "digest length");
        Check(BackstoryCompatibilityXml.Digest(snapshot) == BackstoryCompatibilityXml.Digest(BackstoryCompatibilityXml.Deserialize(xml)), "digest roundtrip");
        Reject(delegate { BackstoryCompatibilityXml.Deserialize(null); }, "null XML");
        Reject(delegate { BackstoryCompatibilityXml.Deserialize(""); }, "empty XML");
        Reject(delegate { BackstoryCompatibilityXml.Deserialize(new string('x', 2000001)); }, "oversize XML");
        Reject(delegate { BackstoryCompatibilityXml.Deserialize("<!DOCTYPE compatibility [<!ENTITY x 'x'>]>" + xml); }, "DTD prohibited");
        Reject(delegate { BackstoryCompatibilityXml.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); }, "changed version");
        Mutation(xml, "<catalogue version=\"1\">", "<catalogue version=\"1\" extra=\"x\">", "extra catalogue attribute");
        Mutation(xml, "<story culture=\"Forge\"", "<story extra=\"x\" culture=\"Forge\"", "extra story attribute");
        Mutation(xml, "<trait id=\"Alpha\">", "<trait id=\"Alpha\"><unknown />", "unknown trait element");
        Mutation(xml, "<catalogue version=\"1\">", "<catalogue version=\"1\"><unknown />", "unknown catalogue element");
        Mutation(xml, "version=\"1\"", "version=\"2\"", "invalid version");
        Mutation(xml, "culture=\"Forge\"", "culture=\"Unknown\"", "unknown culture");
        Mutation(xml, "culture=\"Forge\"", "culture=\"Ano" + "maly\"", "excluded culture");
        Mutation(xml, "value=\"3\"", "value=\"0\"", "invalid offset");
        Mutation(xml, "<tag id=\"Work_Animals\" />", "<tag id=\"Work_Animals\" /><tag id=\"Work_Animals\" />", "duplicate tag");
    }
    public static int Main()
    {
        try { Run(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch 155b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
