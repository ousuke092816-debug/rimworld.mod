using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class CulturalFestivalCalendarModelTests
{
    private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }

    private static void Reject(Action action, string label)
    {
        try { action(); Check(false, label); }
        catch (ArgumentException) { Check(true, label); }
        catch (FormatException) { Check(true, label); }
        catch (XmlException) { Check(true, label); }
    }

    private static CulturalFestivalRequest Request(int y, int s, string culture, int day, int demand, string[] guests)
    {
        return new CulturalFestivalRequest(y, s, culture, day, demand, guests);
    }

    private static List<CulturalFestivalRequest> Requests(CulturalFestivalCalendarModel calendar)
    {
        List<CulturalFestivalRequest> result = new List<CulturalFestivalRequest>();
        foreach (CulturalFestivalEvent item in calendar.Events) result.Add(item.Request);
        return result;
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

    private static string Rehash(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        root.RemoveAttribute("sha256");
        byte[] bytes;
        using (SHA256 hash = SHA256.Create()) bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(doc.OuterXml));
        StringBuilder digest = new StringBuilder();
        foreach (byte b in bytes) digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        root.SetAttribute("sha256", digest.ToString());
        return doc.OuterXml;
    }

    private static void InvalidMutation(string xml, Action<XmlDocument> edit, string label)
    {
        XmlDocument doc = Parse(xml);
        edit(doc);
        string mutated = Rehash(doc);
        Reject(delegate { CulturalFestivalCalendarModel.FromXml(mutated); }, label);
    }

    private static void TestRequests()
    {
        for (int host = 0; host < 6; host++)
        {
            for (int mask = 0; mask < 32; mask++)
            {
                List<string> guests = new List<string>();
                for (int i = 5; i >= 0; i--)
                    if (i != host && (mask & (1 << (i < host ? i : i - 1))) != 0) guests.Add(Names[i]);
                CulturalFestivalRequest req = Request(9, 3, Names[host], 14, 1000000, guests.ToArray());
                int previous = -1;
                foreach (string guest in req.Guests)
                {
                    int index = Array.IndexOf(Names, guest);
                    Check(index > previous && index != host, "canonical guest order");
                    previous = index;
                }
                Check(req.Guests.Count == guests.Count, "guest subset retained");
                Check(req.Year == 9 && req.Season == 3 && req.PreferredDay == 14 && req.BaseDemand == 1000000, "upper boundaries");
            }
        }
        CulturalFestivalRequest low = Request(0, 0, Names[0], 0, 0, new string[0]);
        Check(low.Year == 0 && low.Season == 0 && low.PreferredDay == 0 && low.BaseDemand == 0 && low.Guests.Count == 0, "lower boundaries");
        string[] mutable = { Names[1] };
        CulturalFestivalRequest copied = Request(0, 0, Names[0], 0, 1, mutable);
        mutable[0] = Names[2];
        Check(copied.Guests[0] == Names[1], "guests copied");
        Reject(delegate { Request(-1, 0, Names[0], 0, 0, new string[0]); }, "negative year");
        Reject(delegate { Request(10, 0, Names[0], 0, 0, new string[0]); }, "year 10");
        Reject(delegate { Request(0, -1, Names[0], 0, 0, new string[0]); }, "negative season");
        Reject(delegate { Request(0, 4, Names[0], 0, 0, new string[0]); }, "season 4");
        Reject(delegate { Request(0, 0, Names[0], -1, 0, new string[0]); }, "negative day");
        Reject(delegate { Request(0, 0, Names[0], 15, 0, new string[0]); }, "day 15");
        Reject(delegate { Request(0, 0, Names[0], 0, -1, new string[0]); }, "negative demand");
        Reject(delegate { Request(0, 0, Names[0], 0, 1000001, new string[0]); }, "excess demand");
        Reject(delegate { Request(0, 0, null, 0, 0, new string[0]); }, "null culture");
        Reject(delegate { Request(0, 0, "", 0, 0, new string[0]); }, "empty culture");
        Reject(delegate { Request(0, 0, "starmound", 0, 0, new string[0]); }, "case-sensitive culture");
        Reject(delegate { Request(0, 0, "Anom" + "aly", 0, 0, new string[0]); }, "unsupported host");
        Reject(delegate { Request(0, 0, Names[0], 0, 0, null); }, "null guests");
        Reject(delegate { Request(0, 0, Names[0], 0, 0, new string[] { null }); }, "null guest");
        Reject(delegate { Request(0, 0, Names[0], 0, 0, new string[] { "" }); }, "empty guest");
        Reject(delegate { Request(0, 0, Names[0], 0, 0, new string[] { "Anom" + "aly" }); }, "unsupported guest");
        Reject(delegate { Request(0, 0, Names[0], 0, 0, new string[] { Names[0] }); }, "host guest");
        Reject(delegate { Request(0, 0, Names[0], 0, 0, new string[] { Names[1], Names[1] }); }, "duplicate guest");
    }

    private static void TestCalendar()
    {
        CulturalFestivalCalendarModel calendar = CulturalFestivalCalendarModel.CreateDefault();
        Check(calendar.Events.Count == 240, "complete calendar");
        for (int y = 0; y < 10; y++) for (int s = 0; s < 4; s++)
        {
            bool[] occupied = new bool[15];
            for (int c = 0; c < 6; c++)
            {
                CulturalFestivalEvent item = calendar.Events[(y * 4 + s) * 6 + c];
                Check(item.Request.Year == y && item.Request.Season == s && item.Request.Culture == Names[c], "canonical event order");
                Check(item.Request.PreferredDay == (c * 2 + y + s) % 15, "default preferred day");
                Check(item.Day >= 0 && item.Day < 15 && !occupied[item.Day], "unique day");
                occupied[item.Day] = true;
                Check(item.Request.Guests.Count == 1 && item.Request.Guests[0] == Names[(c + 1) % 6], "default guest");
                Check(item.ExtraDemand == 10 && item.TotalDemand == 110 && item.GoodwillPerGuest == 2, "default effects");
                Check(item.ApplyGuestGoodwill(item.Request.Guests[0], -100) == -98, "minimum goodwill");
                Check(item.ApplyGuestGoodwill(item.Request.Guests[0], 98) == 100 && item.ApplyGuestGoodwill(item.Request.Guests[0], 100) == 100, "goodwill cap");
            }
        }
        CulturalFestivalEvent first = calendar.Events[0];
        Reject(delegate { first.ApplyGuestGoodwill(null, 0); }, "null goodwill guest");
        Reject(delegate { first.ApplyGuestGoodwill("", 0); }, "empty goodwill guest");
        Reject(delegate { first.ApplyGuestGoodwill(Names[2], 0); }, "non-attending guest");
        Reject(delegate { first.ApplyGuestGoodwill(Names[1], -101); }, "goodwill below minimum");
        Reject(delegate { first.ApplyGuestGoodwill(Names[1], 101); }, "goodwill above maximum");
        Reject(delegate { new CulturalFestivalCalendarModel(null); }, "null calendar requests");
        Reject(delegate { new CulturalFestivalCalendarModel(new CulturalFestivalRequest[0]); }, "empty calendar requests");
        List<CulturalFestivalRequest> requests = Requests(calendar);
        requests.Add(null);
        Reject(delegate { new CulturalFestivalCalendarModel(requests); }, "null request entry");
        requests.RemoveAt(requests.Count - 1);
        requests.Add(requests[0]);
        Reject(delegate { new CulturalFestivalCalendarModel(requests); }, "duplicate request");
        requests.RemoveAt(requests.Count - 1);
        requests.RemoveAt(0);
        Reject(delegate { new CulturalFestivalCalendarModel(requests); }, "missing request");
        requests = new List<CulturalFestivalRequest>();
        for (int y = 0; y < 10; y++) for (int s = 0; s < 4; s++) for (int c = 0; c < 6; c++)
        {
            List<string> guests = new List<string>();
            for (int i = 0; i < c; i++) guests.Add(Names[(c + i + 1) % 6]);
            requests.Add(Request(y, s, Names[c], 14, 13, guests.ToArray()));
        }
        CulturalFestivalCalendarModel collisions = new CulturalFestivalCalendarModel(requests);
        for (int c = 0; c < 6; c++)
        {
            CulturalFestivalEvent item = collisions.Events[c];
            Check(item.Day == (14 + c) % 15 && item.DelayDays == c, "collision and wrap");
            Check(item.ExtraDemand == 13 * c / 10 && item.TotalDemand == 13 + 13 * c / 10, "all guest counts and rounding");
        }
        string expected = collisions.ToXml();
        requests.Reverse();
        Check(new CulturalFestivalCalendarModel(requests).ToXml() == expected, "input ordering independent");
        Check(CulturalFestivalCalendarModel.FromXml(expected).ToXml() == expected, "variable guest round trip");
    }

    private static void TestXml()
    {
        CulturalFestivalCalendarModel model = CulturalFestivalCalendarModel.CreateDefault();
        string xml = model.ToXml();
        CulturalFestivalCalendarModel restored = CulturalFestivalCalendarModel.FromXml(xml);
        Check(restored.ToXml() == xml && restored.Digest == model.Digest && model.Digest.Length == 64, "exact default round trip");
        XmlDocument original = Parse(xml);
        Check(Rehash(original) == xml, "independent digest agrees");
        Reject(delegate { CulturalFestivalCalendarModel.FromXml(null); }, "null XML");
        Reject(delegate { CulturalFestivalCalendarModel.FromXml(""); }, "empty XML");
        Reject(delegate { CulturalFestivalCalendarModel.FromXml("  "); }, "blank XML");
        Reject(delegate { CulturalFestivalCalendarModel.FromXml("<!DOCTYPE CulturalFestivalCalendar [<!ENTITY x SYSTEM 'file:///nonexistent'>]>" + xml); }, "DTD injection");
        Reject(delegate { CulturalFestivalCalendarModel.FromXml(xml + "<!-- Anom" + "aly -->"); }, "unsupported XML content");
        Reject(delegate { CulturalFestivalCalendarModel.FromXml(xml.Replace("baseDemand=\"100\"", "baseDemand=\"101\"")); }, "unrehashed edit");
        InvalidMutation(xml, delegate(XmlDocument d) { d.DocumentElement.SetAttribute("version", "2"); }, "unsupported version");
        InvalidMutation(xml, delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "1"); }, "extra root attribute");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("extra", "1"); }, "extra festival attribute");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).RemoveAttribute("culture"); }, "missing festival attribute");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("year", "10"); }, "year out of range");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("season", "4"); }, "season out of range");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("preferredDay", "15"); }, "day out of range");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("baseDemand", "1000001"); }, "demand out of range");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("year", "00"); }, "noncanonical number");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("culture", ""); }, "empty host");
        InvalidMutation(xml, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("culture", "Anom" + "aly"); }, "unsupported XML host");
        InvalidMutation(xml, delegate(XmlDocument d) { XmlElement f = (XmlElement)d.DocumentElement.FirstChild; f.AppendChild(f.FirstChild.CloneNode(true)); }, "duplicate guest element");
        InvalidMutation(xml, delegate(XmlDocument d) { XmlElement g = (XmlElement)d.DocumentElement.FirstChild.FirstChild; g.SetAttribute("extra", "1"); }, "extra guest attribute");
        InvalidMutation(xml, delegate(XmlDocument d) { XmlElement g = (XmlElement)d.DocumentElement.FirstChild.FirstChild; g.AppendChild(d.CreateElement("Nested")); }, "nested guest element");
        InvalidMutation(xml, delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.DocumentElement.FirstChild.CloneNode(true)); }, "duplicate festival element");
        InvalidMutation(xml, delegate(XmlDocument d) { d.DocumentElement.RemoveChild(d.DocumentElement.FirstChild); }, "missing festival element");
        InvalidMutation(xml, delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("Unknown")); }, "unknown element");
        XmlDocument valid = Parse(xml);
        ((XmlElement)valid.DocumentElement.FirstChild).SetAttribute("baseDemand", "101");
        string changed = Rehash(valid);
        CulturalFestivalCalendarModel edited = CulturalFestivalCalendarModel.FromXml(changed);
        Check(edited.Events[0].Request.BaseDemand == 101 && edited.ToXml() == changed, "valid rehashed edit accepted");
    }

    public static int Main()
    {
        try { TestRequests(); TestCalendar(); TestXml(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Batch 174b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
