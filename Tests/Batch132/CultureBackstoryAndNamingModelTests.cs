using System;
using System.Collections.Generic;
using Inheritance.Core;

internal static class CultureBackstoryAndNamingModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Japanese = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
    private static readonly string[] Primary = { "Crafting", "Social", "Melee" };

    private static void Check(bool value, string label)
    {
        if (value) { passed++; return; }
        failed++;
        Console.WriteLine("FAIL: " + label);
    }

    private static void Reject<T>(Action action, string label) where T : Exception
    {
        try { action(); Check(false, label + " accepted"); }
        catch (T) { Check(true, label); }
        catch (Exception ex) { Check(false, label + " wrong exception: " + ex.GetType().Name); }
    }

    private static void RejectXml(string xml, string label)
    {
        try { CultureBackstoryAndNamingModel.Deserialize(xml); Check(false, label + " accepted"); }
        catch (Exception ex)
        {
            Check(ex is FormatException || ex is ArgumentException || ex is System.Xml.XmlException, label + " wrong exception: " + ex.GetType().Name);
        }
    }

    private static CultureStoryEntry Entry(string id, string culture, CultureStoryRole role, CultureStoryStage stage,
        string en, string ja, string descEn, string descJa, IEnumerable<CultureStorySkill> skills)
    {
        return new CultureStoryEntry(id, culture, role, stage, en, ja, descEn, descJa, skills);
    }

    private static CultureStoryEntry ValidEntry(IEnumerable<CultureStorySkill> skills)
    {
        return Entry("Starmound_Artisan_Childhood", "Starmound", CultureStoryRole.Artisan, CultureStoryStage.Childhood,
            "Starmound title", "星墓の題", "Starmound description", "星墓の説明", skills);
    }

    private static void CatalogueAndRoundTrip()
    {
        CultureBackstoryAndNamingSnapshot a = CultureBackstoryAndNamingModel.CreateDefault();
        Check(a.Stories.Count == 36, "story count");
        Check(a.Names.Count == 18, "name count");
        bool[,,] seen = new bool[6, 3, 2];
        bool[,] names = new bool[6, 3];
        foreach (CultureStoryEntry story in a.Stories)
        {
            int c = Array.IndexOf(Cultures, story.Culture);
            int r = (int)story.Role;
            int s = (int)story.Stage;
            Check(c >= 0 && r >= 0 && r < 3 && s >= 0 && s < 2, "valid story dimensions");
            if (c < 0 || r < 0 || r >= 3 || s < 0 || s >= 2) continue;
            Check(!seen[c, r, s], "unique story dimensions");
            seen[c, r, s] = true;
            Check(story.Id == Cultures[c] + "_" + story.Role + "_" + story.Stage, "story id");
            Check(story.TitleEn.Contains(Cultures[c]) && story.DescriptionEn.Contains(Cultures[c]), "English culture");
            Check(story.TitleJa.Contains(Japanese[c]) && story.DescriptionJa.Contains(Japanese[c]), "Japanese culture");
            Check(story.Skills.Count == 1 && story.Skills[0].Skill == Primary[r] && story.Skills[0].Offset == (s == 0 ? 3 : 5), "role skill and stage offset");
        }
        for (int c = 0; c < 6; c++) for (int r = 0; r < 3; r++) for (int s = 0; s < 2; s++) Check(seen[c, r, s], "required story");
        foreach (CulturePersonName name in a.Names)
        {
            int c = Array.IndexOf(Cultures, name.Culture);
            int k = (int)name.Kind;
            Check(c >= 0 && k >= 0 && k < 3, "valid name dimensions");
            if (c < 0 || k < 0 || k >= 3) continue;
            Check(!names[c, k], "unique name bucket");
            names[c, k] = true;
            Check(!String.IsNullOrEmpty(name.English) && !String.IsNullOrEmpty(name.Japanese), "translated name");
        }
        for (int c = 0; c < 6; c++) for (int k = 0; k < 3; k++) Check(names[c, k], "required name bucket");

        string xml = CultureBackstoryAndNamingModel.Serialize(a);
        CultureBackstoryAndNamingSnapshot b = CultureBackstoryAndNamingModel.Deserialize(xml);
        Check(xml == CultureBackstoryAndNamingModel.Serialize(b), "canonical XML exact round trip");
        Check(CultureBackstoryAndNamingModel.Sha256(a) == CultureBackstoryAndNamingModel.Sha256(b), "digest round trip");
        Check(CultureBackstoryAndNamingModel.Sha256(a).Length == 64, "digest length");
        Check(a.Stories.Count == b.Stories.Count && a.Names.Count == b.Names.Count, "round trip counts");
        for (int i = 0; i < a.Stories.Count && i < b.Stories.Count; i++)
        {
            CultureStoryEntry x = a.Stories[i]; CultureStoryEntry y = b.Stories[i];
            Check(x.Id == y.Id && x.Culture == y.Culture && x.Role == y.Role && x.Stage == y.Stage &&
                x.TitleEn == y.TitleEn && x.TitleJa == y.TitleJa && x.DescriptionEn == y.DescriptionEn && x.DescriptionJa == y.DescriptionJa, "round trip story fields");
            Check(x.Skills.Count == y.Skills.Count, "round trip skill count");
            for (int j = 0; j < x.Skills.Count && j < y.Skills.Count; j++)
                Check(x.Skills[j].Skill == y.Skills[j].Skill && x.Skills[j].Offset == y.Skills[j].Offset, "round trip skill fields");
        }
        for (int i = 0; i < a.Names.Count && i < b.Names.Count; i++)
            Check(a.Names[i].Culture == b.Names[i].Culture && a.Names[i].Kind == b.Names[i].Kind && a.Names[i].English == b.Names[i].English && a.Names[i].Japanese == b.Names[i].Japanese, "round trip name fields");

        List<CultureStoryEntry> reversedStories = new List<CultureStoryEntry>(a.Stories); reversedStories.Reverse();
        List<CulturePersonName> reversedNames = new List<CulturePersonName>(a.Names); reversedNames.Reverse();
        CultureBackstoryAndNamingSnapshot sorted = new CultureBackstoryAndNamingSnapshot(reversedStories, reversedNames);
        Check(xml == CultureBackstoryAndNamingModel.Serialize(sorted), "input order normalization");
        reversedStories.Clear(); reversedNames.Clear();
        Check(sorted.Stories.Count == 36 && sorted.Names.Count == 18, "defensive copies");
        Reject<NotSupportedException>(delegate { ((IList<CultureStoryEntry>)sorted.Stories).Clear(); }, "readonly stories");
        Reject<NotSupportedException>(delegate { ((IList<CulturePersonName>)sorted.Names).Clear(); }, "readonly names");
        Reject<NotSupportedException>(delegate { ((IList<CultureStorySkill>)sorted.Stories[0].Skills).Clear(); }, "readonly skills");

        List<CultureStoryEntry> customStories = new List<CultureStoryEntry>(a.Stories);
        int customIndex = customStories.FindIndex(delegate(CultureStoryEntry item) { return item.Id == "Starmound_Artisan_Childhood"; });
        customStories[customIndex] = Entry("Starmound_Artisan_Childhood", "Starmound", 0, 0,
            "Starmound & <title>", "星墓 & <題>", "Starmound \"description\"", "星墓 & 説明",
            new CultureStorySkill[] { new CultureStorySkill("Social", -10), new CultureStorySkill("Crafting", 10) });
        List<CulturePersonName> customNames = new List<CulturePersonName>(a.Names);
        customNames.Add(new CulturePersonName("Starmound", CultureNameKind.Male, "A & <B>", "名 & <字>"));
        CultureBackstoryAndNamingSnapshot custom = new CultureBackstoryAndNamingSnapshot(customStories, customNames);
        string customXml = CultureBackstoryAndNamingModel.Serialize(custom);
        Check(customXml.Contains("&amp;") && customXml.Contains("&lt;"), "XML special character escaping");
        CultureBackstoryAndNamingSnapshot customRoundTrip = CultureBackstoryAndNamingModel.Deserialize(customXml);
        Check(customXml == CultureBackstoryAndNamingModel.Serialize(customRoundTrip), "custom XML exact round trip");
        CultureStoryEntry customStory = new List<CultureStoryEntry>(customRoundTrip.Stories).Find(delegate(CultureStoryEntry item) { return item.Id == "Starmound_Artisan_Childhood"; });
        Check(customStory.TitleEn == "Starmound & <title>" && customStory.TitleJa == "星墓 & <題>" && customStory.DescriptionEn == "Starmound \"description\"" && customStory.DescriptionJa == "星墓 & 説明", "custom translated fields round trip");
        Check(customStory.Skills.Count == 2 && customStory.Skills[0].Skill == "Crafting" && customStory.Skills[0].Offset == 10 && customStory.Skills[1].Skill == "Social" && customStory.Skills[1].Offset == -10, "multiple sorted skills round trip");
        Check(new List<CulturePersonName>(customRoundTrip.Names).Exists(delegate(CulturePersonName item) { return item.English == "A & <B>" && item.Japanese == "名 & <字>"; }), "custom name round trip");

        RejectXml(xml.Replace("offset=\"3\"", "offset=\"4\""), "changed payload");
        RejectXml(xml.Replace("sha256=\"", "sha256=\"0"), "changed digest");
        RejectXml(xml.Replace("version=\"1\"", "version=\"2\""), "changed version");
        RejectXml(xml.Replace("<catalog", "<catalog extra=\"x\""), "unexpected attribute");
        RejectXml(xml.Replace("</catalog>", "<unknown /></catalog>"), "unknown element");
        RejectXml(xml.Replace("role=\"Artisan\"", "role=\"0\""), "noncanonical enum");
        RejectXml(xml + " ", "trailing whitespace");
        RejectXml("<!DOCTYPE snapshot [<!ENTITY injected 'value'>]>" + xml, "DTD injection");
        RejectXml("<!DOCTYPE snapshot SYSTEM 'file:///nonexistent.dtd'>" + xml, "external DTD injection");
        RejectXml("", "empty XML");
        RejectXml(new string('x', 2000001), "oversize XML");
        Reject<ArgumentNullException>(delegate { CultureBackstoryAndNamingModel.Deserialize(null); }, "null XML");
        Reject<ArgumentNullException>(delegate { CultureBackstoryAndNamingModel.Serialize(null); }, "null serialize");
        Reject<ArgumentNullException>(delegate { CultureBackstoryAndNamingModel.Sha256(null); }, "null hash");
    }

    private static void Validation()
    {
        string excluded = "Ano" + "maly";
        string[] skills = { "Shooting", "Melee", "Construction", "Mining", "Cooking", "Plants", "Animals", "Crafting", "Artistic", "Medical", "Social", "Intellectual" };
        foreach (string skill in skills)
        {
            Check(new CultureStorySkill(skill, -10).Offset == -10, "minimum skill offset");
            Check(new CultureStorySkill(skill, 10).Offset == 10, "maximum skill offset");
            Check(new CultureStorySkill(skill, -1).Offset == -1 && new CultureStorySkill(skill, 1).Offset == 1, "adjacent skill offsets");
        }
        Reject<ArgumentNullException>(delegate { new CultureStorySkill(null, 1); }, "null skill");
        Reject<ArgumentException>(delegate { new CultureStorySkill("", 1); }, "empty skill");
        Reject<ArgumentException>(delegate { new CultureStorySkill("Unknown", 1); }, "unknown skill");
        Reject<ArgumentOutOfRangeException>(delegate { new CultureStorySkill("Melee", -11); }, "offset below range");
        Reject<ArgumentOutOfRangeException>(delegate { new CultureStorySkill("Melee", 11); }, "offset above range");
        Reject<ArgumentOutOfRangeException>(delegate { new CultureStorySkill("Melee", 0); }, "zero offset");
        CultureStorySkill primary = new CultureStorySkill("Crafting", 1);
        CultureStorySkill[] valid = { primary };
        Reject<ArgumentNullException>(delegate { ValidEntry(null); }, "null skills");
        Reject<ArgumentException>(delegate { ValidEntry(new CultureStorySkill[0]); }, "empty skills");
        Reject<ArgumentException>(delegate { ValidEntry(new CultureStorySkill[] { null }); }, "null skill item");
        Reject<ArgumentException>(delegate { ValidEntry(new CultureStorySkill[] { primary, primary }); }, "duplicate skills");
        Reject<ArgumentException>(delegate { ValidEntry(new CultureStorySkill[] { new CultureStorySkill("Crafting", -1) }); }, "negative primary");
        Reject<ArgumentException>(delegate { ValidEntry(new CultureStorySkill[] { new CultureStorySkill("Social", 1) }); }, "missing primary");
        Reject<ArgumentNullException>(delegate { Entry(null, "Starmound", 0, 0, "Starmound", "星墓", "Starmound", "星墓", valid); }, "null id");
        Reject<ArgumentException>(delegate { Entry("", "Starmound", 0, 0, "Starmound", "星墓", "Starmound", "星墓", valid); }, "empty id");
        Reject<ArgumentException>(delegate { Entry("incorrect", "Starmound", 0, 0, "Starmound", "星墓", "Starmound", "星墓", valid); }, "mismatched id");
        Reject<ArgumentOutOfRangeException>(delegate { Entry("x", "Starmound", (CultureStoryRole)(-1), 0, "Starmound", "星墓", "Starmound", "星墓", valid); }, "negative role");
        Reject<ArgumentOutOfRangeException>(delegate { Entry("x", "Starmound", (CultureStoryRole)3, 0, "Starmound", "星墓", "Starmound", "星墓", valid); }, "role above range");
        Reject<ArgumentOutOfRangeException>(delegate { Entry("x", "Starmound", 0, (CultureStoryStage)(-1), "Starmound", "星墓", "Starmound", "星墓", valid); }, "negative stage");
        Reject<ArgumentOutOfRangeException>(delegate { Entry("x", "Starmound", 0, (CultureStoryStage)2, "Starmound", "星墓", "Starmound", "星墓", valid); }, "stage above range");
        Reject<ArgumentException>(delegate { Entry("Starmound_Artisan_Childhood", "Starmound", 0, 0, "Starmound", "鉄樹", "Starmound", "星墓", valid); }, "mismatched translation");
        Reject<ArgumentException>(delegate { Entry("Starmound_Artisan_Childhood", "Starmound", 0, 0, "Starmound", "星墓", "Starmound " + excluded, "星墓", valid); }, "excluded story text");
        Reject<ArgumentNullException>(delegate { new CulturePersonName(null, 0, "A", "名"); }, "null culture");
        Reject<ArgumentException>(delegate { new CulturePersonName("", 0, "A", "名"); }, "empty culture");
        Reject<ArgumentException>(delegate { new CulturePersonName(excluded, 0, "A", "名"); }, "excluded culture");
        Reject<ArgumentOutOfRangeException>(delegate { new CulturePersonName("Starmound", (CultureNameKind)(-1), "A", "名"); }, "negative name kind");
        Reject<ArgumentOutOfRangeException>(delegate { new CulturePersonName("Starmound", (CultureNameKind)3, "A", "名"); }, "name kind above range");
        Reject<ArgumentNullException>(delegate { new CulturePersonName("Starmound", 0, null, "名"); }, "null English name");
        Reject<ArgumentException>(delegate { new CulturePersonName("Starmound", 0, " ", "名"); }, "blank name");
        Reject<ArgumentException>(delegate { new CulturePersonName("Starmound", 0, " A", "名"); }, "padded name");
        Reject<ArgumentException>(delegate { new CulturePersonName("Starmound", 0, "A\nB", "名"); }, "control character");
        Reject<ArgumentException>(delegate { new CulturePersonName("Starmound", 0, excluded.ToUpperInvariant(), "名"); }, "excluded name case insensitive");
        Check(new CulturePersonName("Starmound", 0, new string('a', 1024), "名").English.Length == 1024, "maximum text length");
        Reject<ArgumentException>(delegate { new CulturePersonName("Starmound", 0, new string('a', 1025), "名"); }, "text exceeds maximum");

        CultureBackstoryAndNamingSnapshot a = CultureBackstoryAndNamingModel.CreateDefault();
        Reject<ArgumentNullException>(delegate { new CultureBackstoryAndNamingSnapshot(null, a.Names); }, "null stories");
        Reject<ArgumentNullException>(delegate { new CultureBackstoryAndNamingSnapshot(a.Stories, null); }, "null names");
        Reject<ArgumentException>(delegate { new CultureBackstoryAndNamingSnapshot(new CultureStoryEntry[0], a.Names); }, "empty stories");
        Reject<ArgumentException>(delegate { new CultureBackstoryAndNamingSnapshot(a.Stories, new CulturePersonName[0]); }, "empty names");
        List<CultureStoryEntry> stories = new List<CultureStoryEntry>(a.Stories); stories.Add(a.Stories[0]);
        Reject<ArgumentException>(delegate { new CultureBackstoryAndNamingSnapshot(stories, a.Names); }, "duplicate story");
        stories = new List<CultureStoryEntry>(a.Stories); stories[0] = null;
        Reject<ArgumentException>(delegate { new CultureBackstoryAndNamingSnapshot(stories, a.Names); }, "null story item");
        List<CulturePersonName> names = new List<CulturePersonName>(a.Names); names.Add(a.Names[0]);
        Reject<ArgumentException>(delegate { new CultureBackstoryAndNamingSnapshot(a.Stories, names); }, "duplicate name");
        names = new List<CulturePersonName>(a.Names); names.Add(new CulturePersonName(a.Names[0].Culture, a.Names[0].Kind, a.Names[0].English.ToUpperInvariant(), "別名"));
        Reject<ArgumentException>(delegate { new CultureBackstoryAndNamingSnapshot(a.Stories, names); }, "case insensitive duplicate English name");
        names = new List<CulturePersonName>(a.Names); names.Add(new CulturePersonName(a.Names[0].Culture, a.Names[0].Kind, "Different", a.Names[0].Japanese));
        Reject<ArgumentException>(delegate { new CultureBackstoryAndNamingSnapshot(a.Stories, names); }, "duplicate translated name");
        names = new List<CulturePersonName>(a.Names); names[0] = null;
        Reject<ArgumentException>(delegate { new CultureBackstoryAndNamingSnapshot(a.Stories, names); }, "null name item");
        names = new List<CulturePersonName>(a.Names); names.RemoveAt(0);
        Reject<ArgumentException>(delegate { new CultureBackstoryAndNamingSnapshot(a.Stories, names); }, "missing name bucket");
        names = new List<CulturePersonName>();
        for (int c = 0; c < 6; c++) for (int k = 0; k < 3; k++) for (int i = 0; i < 100; i++)
            names.Add(new CulturePersonName(Cultures[c], (CultureNameKind)k, "Name" + i, "名" + i));
        Check(new CultureBackstoryAndNamingSnapshot(a.Stories, names).Names.Count == 1800, "maximum names");
        names.Add(new CulturePersonName("Starmound", 0, "Name100", "名100"));
        Reject<ArgumentException>(delegate { new CultureBackstoryAndNamingSnapshot(a.Stories, names); }, "too many names");
    }

    public static int Main()
    {
        try { CatalogueAndRoundTrip(); Validation(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
