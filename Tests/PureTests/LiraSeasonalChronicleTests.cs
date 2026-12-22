using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.World;

internal static class LiraSeasonalChronicleTests
{
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string name)
    {
        if (condition) { passed++; return; }
        failed++;
        Console.WriteLine("FAIL: " + name);
    }

    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " accepted"); }
        catch (T) { Check(true, name); }
        catch (Exception ex) { Check(false, name + " threw " + ex.GetType().Name); }
    }

    private static void EqualFestival(LiraFestival a, LiraFestival b, string label)
    {
        Check(a.Year == b.Year, label + " year");
        Check(a.Season == b.Season, label + " season");
        Check(a.Culture == b.Culture, label + " culture");
        Check(a.TitleJapanese == b.TitleJapanese, label + " title ja");
        Check(a.TitleEnglish == b.TitleEnglish, label + " title en");
        Check(a.BodyJapanese == b.BodyJapanese, label + " body ja");
        Check(a.BodyEnglish == b.BodyEnglish, label + " body en");
    }

    private static void EqualMilestone(LiraAnnualMilestone a, LiraAnnualMilestone b, string label)
    {
        Check(a.Year == b.Year, label + " year");
        Check(a.ElapsedDays == b.ElapsedDays, label + " days");
        Check(a.TitleJapanese == b.TitleJapanese, label + " title ja");
        Check(a.TitleEnglish == b.TitleEnglish, label + " title en");
        Check(a.BodyJapanese == b.BodyJapanese, label + " body ja");
        Check(a.BodyEnglish == b.BodyEnglish, label + " body en");
    }

    private static LiraFestival Festival(int year, LiraSeason season, LiraCulture culture)
    {
        return LiraSeasonalCatalogue.CreateFestival(year, season, culture);
    }

    private static void CatalogueAndRoundTrips()
    {
        string[] ja = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        string[] en = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        string[] seasonJa = { "春", "夏", "秋", "冬" };
        string[] seasonEn = { "Spring", "Summer", "Autumn", "Winter" };
        for (int s = 0; s < 4; s++)
        {
            for (int c = 0; c < 6; c++)
            {
                LiraFestival f = Festival(0, (LiraSeason)s, (LiraCulture)c);
                string label = "catalogue " + s + "/" + c;
                Check(f.Year == 0 && f.Season == (LiraSeason)s && f.Culture == (LiraCulture)c, label + " identity");
                Check(f.TitleJapanese.Contains(ja[c]) && f.TitleJapanese.Contains(seasonJa[s]), label + " title ja");
                Check(f.TitleEnglish.Contains(en[c]) && f.TitleEnglish.Contains(seasonEn[s]), label + " title en");
                Check(f.BodyJapanese.Contains(ja[c]) && f.BodyJapanese.Contains(seasonJa[s]), label + " body ja");
                Check(f.BodyEnglish.Contains(en[c]) && f.BodyEnglish.Contains(seasonEn[s].ToLowerInvariant()), label + " body en");
                LiraSeasonalChronicleModel single = LiraSeasonalChronicleModel.Empty().WithFestival(f);
                string xml = LiraSeasonalChronicleXml.Serialize(single);
                LiraSeasonalChronicleModel restored = LiraSeasonalChronicleXml.Deserialize(xml);
                Check(xml == LiraSeasonalChronicleXml.Serialize(restored), label + " exact xml");
                Check(LiraSeasonalChronicleXml.Digest(single) == LiraSeasonalChronicleXml.Digest(restored), label + " digest");
                EqualFestival(f, restored.Festivals[0], label);
            }
        }
        int[] years = { 1, 3, 5 };
        foreach (int year in years)
        {
            LiraAnnualMilestone m = LiraSeasonalCatalogue.CreateMilestone(year, year * 60);
            Check(m.Year == year && m.ElapsedDays == year * 60, "milestone lower bound " + year);
            Check(m.TitleJapanese.Contains(year.ToString()) && m.TitleEnglish.Contains(year.ToString()), "milestone title " + year);
            Check(m.BodyJapanese.Contains(year.ToString()) && m.BodyEnglish.Contains(year.ToString()), "milestone body " + year);
            LiraSeasonalChronicleModel one = LiraSeasonalChronicleModel.Empty().WithMilestone(m);
            string xml = LiraSeasonalChronicleXml.Serialize(one);
            LiraSeasonalChronicleModel round = LiraSeasonalChronicleXml.Deserialize(xml);
            Check(xml == LiraSeasonalChronicleXml.Serialize(round), "milestone exact xml " + year);
            EqualMilestone(m, round.Milestones[0], "milestone " + year);
            Check(LiraSeasonalCatalogue.CreateMilestone(year, Int32.MaxValue).ElapsedDays == Int32.MaxValue, "milestone upper bound " + year);
        }

        LiraSeasonalChronicleModel empty = LiraSeasonalChronicleModel.Empty();
        string emptyXml = LiraSeasonalChronicleXml.Serialize(empty);
        Check(emptyXml == LiraSeasonalChronicleXml.Serialize(LiraSeasonalChronicleXml.Deserialize(emptyXml)), "empty exact xml");
        LiraFestival special = new LiraFestival(Int32.MaxValue, LiraSeason.Winter, LiraCulture.Skymark,
            "<&\"'", new string('x', 4096), "日本語\n二行", "A & B\nC");
        LiraAnnualMilestone specialMilestone = new LiraAnnualMilestone(5, Int32.MaxValue, "<&", "\"'", "一\n二", "A & B");
        LiraSeasonalChronicleModel state = empty.WithFestival(special).WithFestival(Festival(0, LiraSeason.Autumn, LiraCulture.Forge))
            .WithFestival(Festival(0, LiraSeason.Spring, LiraCulture.Starmound))
            .WithMilestone(specialMilestone).WithMilestone(LiraSeasonalCatalogue.CreateMilestone(1, 60));
        Check(empty.Festivals.Count == 0 && empty.Milestones.Count == 0, "immutable empty");
        Check(state.Festivals[0].Season == LiraSeason.Spring && state.Festivals[1].Season == LiraSeason.Autumn && state.Festivals[2].Year == Int32.MaxValue, "festival sorted");
        Check(state.Milestones[0].Year == 1 && state.Milestones[1].Year == 5, "milestone sorted");
        string fullXml = LiraSeasonalChronicleXml.Serialize(state);
        LiraSeasonalChronicleModel copy = LiraSeasonalChronicleXml.Deserialize(fullXml);
        Check(fullXml == LiraSeasonalChronicleXml.Serialize(copy), "full exact xml");
        Check(copy.Festivals.Count == state.Festivals.Count && copy.Milestones.Count == state.Milestones.Count, "full counts");
        for (int i = 0; i < state.Festivals.Count; i++) EqualFestival(state.Festivals[i], copy.Festivals[i], "full festival " + i);
        for (int i = 0; i < state.Milestones.Count; i++) EqualMilestone(state.Milestones[i], copy.Milestones[i], "full milestone " + i);
        Reject<NotSupportedException>(delegate { state.Festivals.Add(special); }, "festival readonly");
        Reject<NotSupportedException>(delegate { state.Milestones.Clear(); }, "milestone readonly");
    }

    private static void InputRejections()
    {
        LiraSeasonalChronicleModel empty = LiraSeasonalChronicleModel.Empty();
        LiraFestival f = Festival(1, LiraSeason.Spring, LiraCulture.Forge);
        LiraAnnualMilestone m = LiraSeasonalCatalogue.CreateMilestone(1, 60);
        Reject<ArgumentOutOfRangeException>(delegate { Festival(-1, LiraSeason.Spring, LiraCulture.Forge); }, "negative year");
        Reject<ArgumentOutOfRangeException>(delegate { Festival(0, (LiraSeason)(-1), LiraCulture.Forge); }, "negative season");
        Reject<ArgumentOutOfRangeException>(delegate { Festival(0, (LiraSeason)4, LiraCulture.Forge); }, "season above range");
        Reject<ArgumentOutOfRangeException>(delegate { Festival(0, LiraSeason.Spring, (LiraCulture)(-1)); }, "negative culture");
        Reject<ArgumentOutOfRangeException>(delegate { Festival(0, LiraSeason.Spring, (LiraCulture)6); }, "culture above range");
        foreach (int year in new int[] { -1, 0, 2, 4, 6, Int32.MaxValue })
            Reject<ArgumentOutOfRangeException>(delegate { LiraSeasonalCatalogue.CreateMilestone(year, Int32.MaxValue); }, "invalid milestone year " + year);
        foreach (int year in new int[] { 1, 3, 5 })
            Reject<ArgumentOutOfRangeException>(delegate { LiraSeasonalCatalogue.CreateMilestone(year, year * 60 - 1); }, "milestone too early " + year);
        Reject<ArgumentNullException>(delegate { new LiraSeasonalChronicleModel(null, new LiraAnnualMilestone[0]); }, "null festivals");
        Reject<ArgumentNullException>(delegate { new LiraSeasonalChronicleModel(new LiraFestival[0], null); }, "null milestones");
        Reject<ArgumentException>(delegate { new LiraSeasonalChronicleModel(new LiraFestival[] { null }, new LiraAnnualMilestone[0]); }, "null festival item");
        Reject<ArgumentException>(delegate { new LiraSeasonalChronicleModel(new LiraFestival[0], new LiraAnnualMilestone[] { null }); }, "null milestone item");
        Reject<ArgumentNullException>(delegate { empty.WithFestival(null); }, "null addition festival");
        Reject<ArgumentNullException>(delegate { empty.WithMilestone(null); }, "null addition milestone");
        Reject<ArgumentException>(delegate { empty.WithFestival(f).WithFestival(Festival(1, LiraSeason.Spring, LiraCulture.Skymark)); }, "global duplicate festival");
        Reject<ArgumentException>(delegate { empty.WithMilestone(m).WithMilestone(LiraSeasonalCatalogue.CreateMilestone(1, 120)); }, "duplicate milestone");
        Check(empty.WithFestival(f).WithFestival(Festival(1, LiraSeason.Summer, LiraCulture.Forge)).Festivals.Count == 2, "different seasons accepted");
        Check(empty.WithFestival(f).WithFestival(Festival(2, LiraSeason.Spring, LiraCulture.Forge)).Festivals.Count == 2, "different years accepted");
        string blocked = new string(new char[] { 'a', 'N', 'o', 'M', 'a', 'L', 'y' });
        string[] invalid = { null, "", " \t\n", new string('x', 4097), "a\rb", "a\u0001b", blocked };
        for (int field = 0; field < 4; field++)
        {
            foreach (string bad in invalid)
            {
                string[] values = { "ja", "en", "body ja", "body en" }; values[field] = bad;
                Reject<ArgumentException>(delegate { new LiraFestival(0, LiraSeason.Spring, LiraCulture.Forge, values[0], values[1], values[2], values[3]); }, "festival invalid text " + field);
                Reject<ArgumentException>(delegate { new LiraAnnualMilestone(1, 60, values[0], values[1], values[2], values[3]); }, "milestone invalid text " + field);
            }
        }
        Reject<ArgumentNullException>(delegate { LiraSeasonalChronicleXml.Serialize(null); }, "serialize null");
        Reject<ArgumentNullException>(delegate { LiraSeasonalChronicleXml.Digest(null); }, "digest null");
        Reject<ArgumentNullException>(delegate { LiraSeasonalChronicleXml.Deserialize(null); }, "deserialize null");
        Reject<XmlException>(delegate { LiraSeasonalChronicleXml.Deserialize(""); }, "empty xml");
    }

    private static void XmlRejections()
    {
        LiraSeasonalChronicleModel state = LiraSeasonalChronicleModel.Empty()
            .WithFestival(Festival(1, LiraSeason.Spring, LiraCulture.Forge))
            .WithMilestone(LiraSeasonalCatalogue.CreateMilestone(1, 60));
        string xml = LiraSeasonalChronicleXml.Serialize(state);
        Reject<FormatException>(delegate { LiraSeasonalChronicleXml.Deserialize(xml.Replace("culture=\"Forge\"", "culture=\"Skymark\"")); }, "tampered culture");
        Reject<FormatException>(delegate { LiraSeasonalChronicleXml.Deserialize(xml.Replace("elapsedDays=\"60\"", "elapsedDays=\"61\"")); }, "tampered days");
        Reject<FormatException>(delegate { LiraSeasonalChronicleXml.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject<FormatException>(delegate { LiraSeasonalChronicleXml.Deserialize(xml.Replace("version=\"1\"", "version=\"1\" extra=\"1\"")); }, "extra attribute");
        Reject<FormatException>(delegate { LiraSeasonalChronicleXml.Deserialize(xml.Replace("season=\"Spring\"", "season=\"0\"")); }, "numeric enum");
        Reject<FormatException>(delegate { LiraSeasonalChronicleXml.Deserialize(xml.Replace("year=\"1\"", "year=\"01\"")); }, "noncanonical number");
        Reject<FormatException>(delegate { LiraSeasonalChronicleXml.Deserialize(xml.Replace("<titleJa>", "<titleJa extra=\"x\">")); }, "message attribute");
        Reject<FormatException>(delegate { LiraSeasonalChronicleXml.Deserialize(xml.Replace("<titleJa>", "<titleJa><x/>")); }, "nested text");
        Reject<FormatException>(delegate { LiraSeasonalChronicleXml.Deserialize(xml.Replace("<festivals>", "<festivals><!--comment-->")); }, "section comment");
        Reject<XmlException>(delegate { LiraSeasonalChronicleXml.Deserialize("<!DOCTYPE liraChronicle [<!ENTITY x 'injected'>]>" + xml); }, "internal DTD");
        Reject<XmlException>(delegate { LiraSeasonalChronicleXml.Deserialize("<!DOCTYPE liraChronicle SYSTEM 'file:///C:/no-such-file'>" + xml); }, "external DTD");
        Reject<XmlException>(delegate { LiraSeasonalChronicleXml.Deserialize("<!DOCTYPE liraChronicle [<!ENTITY x SYSTEM 'file:///C:/no-such-file'>]>" + xml.Replace("<titleJa>", "<titleJa>&x;")); }, "external entity");
    }

    private static int Main()
    {
        try { CatalogueAndRoundTrips(); InputRejections(); XmlRejections(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
