using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class OpeningLetterAndMilestoneDirectorModelTests
{
    private static int passed;
    private static int failed;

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
        catch (Exception ex) { Check(false, name + " (unexpected " + ex.GetType().Name + ")"); }
    }

    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument();
        doc.XmlResolver = null;
        using (StringReader input = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
        return doc;
    }

    // Hash the altered document without its digest, independently of the model.
    private static string Resign(XmlDocument doc)
    {
        doc.DocumentElement.RemoveAttribute("sha256");
        byte[] bytes = Encoding.UTF8.GetBytes(doc.OuterXml);
        StringBuilder digest = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(bytes)) digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        doc.DocumentElement.SetAttribute("sha256", digest.ToString());
        return doc.OuterXml;
    }

    private static void Mutation(string xml, Action<XmlDocument> mutate, string name)
    {
        XmlDocument doc = Parse(xml);
        mutate(doc);
        string altered = Resign(doc);
        Reject(delegate { OpeningLetterAndMilestoneDirectorModel.FromXml(altered); }, name);
    }

    private static void TestCatalogueAndOpening()
    {
        string[] ids = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark", "mixed_four", "mixed_six" };
        Check(OpeningChronicleCatalogue.Origins.Count == 8, "eight origins");
        Check(OpeningChronicleCatalogue.Milestones.Count == 8, "eight milestones");
        Check(OpeningChronicleCatalogue.Festivals.Count == 4, "four festivals");
        foreach (string id in ids)
        {
            OpeningChronicleTemplate t = OpeningChronicleCatalogue.Origin(id);
            Check(t.Id == id && t.TitleJa.Length > 0 && t.TitleEn.Length > 0 && t.BodyJa.Length > 0 && t.BodyEn.Length > 0, "bilingual origin " + id);
            OpeningLetterAndMilestoneDirectorModel state = OpeningLetterAndMilestoneDirectorModel.Create(id);
            OpeningChronicleTemplate letter;
            Check(Object.ReferenceEquals(state, state.TryOpening(119, false, false, out letter)) && letter == null, "opening before threshold " + id);
            Check(Object.ReferenceEquals(state, state.TryOpening(120, true, false, out letter)) && letter == null, "loading " + id);
            Check(Object.ReferenceEquals(state, state.TryOpening(120, false, true, out letter)) && letter == null, "suppression " + id);
            OpeningLetterAndMilestoneDirectorModel next = state.TryOpening(120, false, false, out letter);
            Check(!state.OpeningSent && next.OpeningSent && letter.Id == id, "opening fires " + id);
            Check(Object.ReferenceEquals(next, next.TryOpening(Int32.MaxValue, false, false, out letter)) && letter == null, "opening once " + id);
            Check(OpeningLetterAndMilestoneDirectorModel.FromXml(next.ToXml()).ToXml() == next.ToXml(), "origin round trip " + id);
        }
        Reject(delegate { OpeningLetterAndMilestoneDirectorModel.Create(null); }, "null origin");
        Reject(delegate { OpeningLetterAndMilestoneDirectorModel.Create(""); }, "empty origin");
        Reject(delegate { OpeningLetterAndMilestoneDirectorModel.Create(" "); }, "blank origin");
        Reject(delegate { OpeningLetterAndMilestoneDirectorModel.Create("unknown"); }, "unknown origin");
        Reject(delegate { OpeningChronicleTemplate ignored; OpeningLetterAndMilestoneDirectorModel.Create("forge").TryOpening(-1, false, false, out ignored); }, "negative ticks");
    }

    private static void TestMilestones()
    {
        string[] ids = { "first_season", "year_one", "year_three", "year_five", "first_district_visit", "first_quest_completed", "first_alliance", "first_delegated_base" };
        int[] days = { 15, 60, 180, 300 };
        for (int i = 0; i < ids.Length; i++)
        {
            string id = ids[i];
            OpeningChronicleTemplate t = OpeningChronicleCatalogue.Milestone(id);
            Check(t.Id == id && t.TitleJa.Length > 0 && t.TitleEn.Length > 0 && t.BodyJa.Length > 0 && t.BodyEn.Length > 0, "bilingual milestone " + id);
            OpeningLetterAndMilestoneDirectorModel s = OpeningLetterAndMilestoneDirectorModel.Create("forge");
            OpeningChronicleTemplate letter;
            if (i < days.Length)
            {
                Check(Object.ReferenceEquals(s, s.TryMilestone(id, days[i] - 1, true, out letter)) && letter == null, "before day " + id);
                s = s.TryMilestone(id, days[i], false, out letter);
            }
            else
            {
                Check(Object.ReferenceEquals(s, s.TryMilestone(id, Int32.MaxValue, false, out letter)) && letter == null, "event absent " + id);
                s = s.TryMilestone(id, 0, true, out letter);
            }
            Check(letter != null && letter.Id == id && s.UnlockedMilestones.Count == 1, "milestone fires " + id);
            Check(Object.ReferenceEquals(s, s.TryMilestone(id, Int32.MaxValue, true, out letter)) && letter == null, "milestone once " + id);
        }
        Reject(delegate { OpeningChronicleTemplate t; OpeningLetterAndMilestoneDirectorModel.Create("forge").TryMilestone("first_season", -1, true, out t); }, "negative days");
        Reject(delegate { OpeningChronicleCatalogue.Milestone(null); }, "null milestone");
        Reject(delegate { OpeningChronicleCatalogue.Milestone(""); }, "empty milestone");
        Reject(delegate { OpeningChronicleCatalogue.Milestone("unknown"); }, "unknown milestone");
    }

    private static void TestFestivals()
    {
        for (int i = 0; i < 4; i++)
        {
            OpeningChronicleSeason season = (OpeningChronicleSeason)i;
            OpeningChronicleTemplate t = OpeningChronicleCatalogue.Festival(season);
            Check(t.Id == season.ToString() && t.TitleJa.Length > 0 && t.TitleEn.Length > 0 && t.BodyJa.Length > 0 && t.BodyEn.Length > 0, "bilingual season " + season);
            OpeningLetterAndMilestoneDirectorModel s = OpeningLetterAndMilestoneDirectorModel.Create("forge");
            OpeningChronicleTemplate letter;
            Check(Object.ReferenceEquals(s, s.TryFestival(0, season, 59999, true, false, out letter)) && letter == null, "festival before threshold " + season);
            Check(Object.ReferenceEquals(s, s.TryFestival(0, season, 60000, false, true, out letter)) && letter == null, "festival no home " + season);
            OpeningLetterAndMilestoneDirectorModel sent = s.TryFestival(0, season, 60000, true, false, out letter);
            Check(letter != null && letter.Id == season.ToString() && sent.SentFestivals.Count == 1 && s.SentFestivals.Count == 0, "festival fires " + season);
            Check(Object.ReferenceEquals(sent, sent.TryFestival(0, season, 0, true, true, out letter)) && letter == null, "festival duplicate " + season);
            sent = sent.TryFestival(1, season, 0, true, true, out letter);
            Check(letter != null && sent.SentFestivals.Count == 2, "festival new year forced " + season);
            sent = sent.TryFestival(Int32.MaxValue, season, Int32.MaxValue, true, false, out letter);
            Check(letter != null && sent.SentFestivals.Count == 3, "festival max year " + season);
        }
        Reject(delegate { new OpeningChronicleFestivalKey(-1, OpeningChronicleSeason.Spring); }, "negative year");
        Reject(delegate { new OpeningChronicleFestivalKey(0, (OpeningChronicleSeason)(-1)); }, "negative season");
        Reject(delegate { OpeningChronicleCatalogue.Festival((OpeningChronicleSeason)4); }, "season above range");
        Reject(delegate { OpeningChronicleTemplate t; OpeningLetterAndMilestoneDirectorModel.Create("forge").TryFestival(0, OpeningChronicleSeason.Spring, -1, true, true, out t); }, "negative festival ticks");
    }

    private static void TestInputs()
    {
        string banned = new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' });
        for (int mask = 0; mask < 16; mask++)
        {
            string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
            List<string> active = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) active.Add(all[i]);
            OpeningChronicleCatalogue.ValidateDlcs(active);
            Check(true, "DLC subset " + mask);
        }
        Reject(delegate { OpeningChronicleCatalogue.ValidateDlcs(null); }, "null DLC list");
        Reject(delegate { OpeningChronicleCatalogue.ValidateDlcs(new string[] { null }); }, "null DLC");
        Reject(delegate { OpeningChronicleCatalogue.ValidateDlcs(new string[] { "" }); }, "empty DLC");
        Reject(delegate { OpeningChronicleCatalogue.ValidateDlcs(new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { OpeningChronicleCatalogue.ValidateDlcs(new string[] { banned }); }, "excluded DLC");
        Reject(delegate { OpeningLetterAndMilestoneDirectorModel.Create(banned.ToLowerInvariant()); }, "excluded identifier case insensitive");
        Reject(delegate { new OpeningLetterAndMilestoneDirectorModel("forge", false, null, new OpeningChronicleFestivalKey[0]); }, "null milestones");
        Reject(delegate { new OpeningLetterAndMilestoneDirectorModel("forge", false, new string[0], null); }, "null festivals");
        Reject(delegate { new OpeningLetterAndMilestoneDirectorModel("forge", false, new string[] { "first_season", "first_season" }, new OpeningChronicleFestivalKey[0]); }, "duplicate milestones");
        Reject(delegate { new OpeningLetterAndMilestoneDirectorModel("forge", false, new string[0], new OpeningChronicleFestivalKey[] { null }); }, "null festival entry");
        Reject(delegate { new OpeningLetterAndMilestoneDirectorModel("forge", false, new string[0], new OpeningChronicleFestivalKey[] { new OpeningChronicleFestivalKey(0, OpeningChronicleSeason.Spring), new OpeningChronicleFestivalKey(0, OpeningChronicleSeason.Spring) }); }, "duplicate festival keys");
    }

    private static void TestXml()
    {
        List<string> milestones = new List<string>(new string[] { "year_one", "first_season" });
        List<OpeningChronicleFestivalKey> festivals = new List<OpeningChronicleFestivalKey>(new OpeningChronicleFestivalKey[] { new OpeningChronicleFestivalKey(2, OpeningChronicleSeason.Winter), new OpeningChronicleFestivalKey(0, OpeningChronicleSeason.Spring) });
        OpeningLetterAndMilestoneDirectorModel state = new OpeningLetterAndMilestoneDirectorModel("forge", true, milestones, festivals);
        milestones.Clear(); festivals.Clear();
        Check(state.UnlockedMilestones.Count == 2 && state.SentFestivals.Count == 2, "snapshot copies input");
        string xml = state.ToXml();
        OpeningLetterAndMilestoneDirectorModel round = OpeningLetterAndMilestoneDirectorModel.FromXml(xml);
        Check(round.ToXml() == xml && round.Digest() == state.Digest(), "exact XML and digest round trip");
        Check(round.OriginId == "forge" && round.OpeningSent && round.UnlockedMilestones[0] == "first_season" && round.UnlockedMilestones[1] == "year_one", "round trip fields and order");
        Check(round.SentFestivals[0].Year == 0 && round.SentFestivals[0].Season == OpeningChronicleSeason.Spring && round.SentFestivals[1].Year == 2 && round.SentFestivals[1].Season == OpeningChronicleSeason.Winter, "round trip festival fields");
        Check(Resign(Parse(xml)) == xml, "independent digest recomputation matches valid XML");
        Reject(delegate { OpeningLetterAndMilestoneDirectorModel.FromXml(null); }, "null XML");
        Reject(delegate { OpeningLetterAndMilestoneDirectorModel.FromXml(""); }, "empty XML");
        Reject(delegate { OpeningLetterAndMilestoneDirectorModel.FromXml(new string(' ', 1048577)); }, "oversized XML");
        Reject(delegate { OpeningLetterAndMilestoneDirectorModel.FromXml(xml.Replace("origin=\"forge\"", "origin=\"irontree\"")); }, "unrecomputed digest");
        Reject(delegate { OpeningLetterAndMilestoneDirectorModel.FromXml("<!DOCTYPE chronicle [<!ENTITY x 'forge'>]>" + xml); }, "DTD prohibited");
        Mutation(xml, delegate(XmlDocument d) { d.DocumentElement.SetAttribute("version", "2"); }, "rehashed version");
        Mutation(xml, delegate(XmlDocument d) { d.DocumentElement.SetAttribute("opening", "True"); }, "rehashed boolean");
        Mutation(xml, delegate(XmlDocument d) { d.DocumentElement.SetAttribute("origin", "unknown"); }, "rehashed unknown origin");
        Mutation(xml, delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "1"); }, "rehashed extra root attribute");
        Mutation(xml, delegate(XmlDocument d) { d.DocumentElement.RemoveAttribute("opening"); }, "rehashed missing root attribute");
        Mutation(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.SelectSingleNode("milestone")).SetAttribute("id", "unknown"); }, "rehashed unknown milestone");
        Mutation(xml, delegate(XmlDocument d) { XmlNode n = d.DocumentElement.SelectSingleNode("milestone"); d.DocumentElement.AppendChild(n.CloneNode(true)); }, "rehashed duplicate milestone");
        Mutation(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.SelectSingleNode("milestone")).SetAttribute("extra", "1"); }, "rehashed extra milestone attribute");
        Mutation(xml, delegate(XmlDocument d) { XmlElement e = (XmlElement)d.DocumentElement.SelectSingleNode("festival"); e.SetAttribute("year", "-1"); }, "rehashed negative year");
        Mutation(xml, delegate(XmlDocument d) { XmlElement e = (XmlElement)d.DocumentElement.SelectSingleNode("festival"); e.SetAttribute("year", "00"); }, "rehashed noncanonical year");
        Mutation(xml, delegate(XmlDocument d) { XmlElement e = (XmlElement)d.DocumentElement.SelectSingleNode("festival"); e.SetAttribute("season", "spring"); }, "rehashed invalid season");
        Mutation(xml, delegate(XmlDocument d) { XmlNode n = d.DocumentElement.SelectSingleNode("festival"); d.DocumentElement.AppendChild(n.CloneNode(true)); }, "rehashed duplicate festival");
        Mutation(xml, delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("unknown")); }, "rehashed unknown child");
        Mutation(xml, delegate(XmlDocument d) { d.DocumentElement.SelectSingleNode("milestone").AppendChild(d.CreateElement("nested")); }, "rehashed nested child");
        Mutation(xml, delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateComment("unexpected")); }, "rehashed comment");
        XmlDocument validChange = Parse(xml);
        validChange.DocumentElement.SetAttribute("origin", "irontree");
        string changedXml = Resign(validChange);
        Check(OpeningLetterAndMilestoneDirectorModel.FromXml(changedXml).OriginId == "irontree", "consistent valid change is accepted");
    }

    public static int Main()
    {
        try { TestCatalogueAndOpening(); TestMilestones(); TestFestivals(); TestInputs(); TestXml(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch 158b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
