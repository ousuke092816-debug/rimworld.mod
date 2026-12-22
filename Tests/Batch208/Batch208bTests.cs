using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class Batch208bTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject(Action action, string name)
    {
        bool rejected = false;
        try { action(); }
        catch (ArgumentException) { rejected = true; }
        catch (FormatException) { rejected = true; }
        catch (XmlException) { rejected = true; }
        catch (NotSupportedException) { rejected = true; }
        Check(rejected, name);
    }

    private static BulletinStrengthEstimate Estimate(string nation, int lower, int upper, BulletinSource source, int observed)
    {
        return new BulletinStrengthEstimate(nation, lower, upper, source, observed);
    }

    private static BulletinStrengthEstimate[] Values(string observer, int day)
    {
        List<BulletinStrengthEstimate> result = new List<BulletinStrengthEstimate>();
        for (int i = Nations.Length - 1; i >= 0; i--)
            if (Nations[i] != observer) result.Add(Estimate(Nations[i], i, i + 10, (BulletinSource)(i % 3 + 1), day));
        return result.ToArray();
    }

    private static BulletinIssue Issue(int day, string observer)
    {
        return new BulletinIssue(day, observer, Values(observer, day));
    }

    private static InheritanceSphereBulletinModel Empty()
    {
        return new InheritanceSphereBulletinModel(new string[0], new BulletinIssue[0]);
    }

    // Hash the supplied XML bytes without the digest attribute, independently of the model.
    private static string Rehash(string xml)
    {
        const string marker = " sha256=\"";
        int start = xml.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0) throw new InvalidOperationException("Missing digest attribute");
        int end = xml.IndexOf('"', start + marker.Length);
        string body = xml.Remove(start, end - start + 1);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(body));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return body.Insert(start, marker + hex.ToString() + "\"");
    }

    private static string Change(string xml, string before, string after)
    {
        if (xml.IndexOf(before, StringComparison.Ordinal) < 0) throw new InvalidOperationException("Mutation target missing: " + before);
        return xml.Replace(before, after);
    }

    private static void RejectRehashed(string xml, string before, string after, string name)
    {
        string mutation = Rehash(Change(xml, before, after));
        Reject(delegate { InheritanceSphereBulletinModel.FromXml(mutation); }, name);
    }

    public static int Main()
    {
        try { Run(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch208b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }

    private static void Run()
    {
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selected = new List<string>();
            for (int i = 3; i >= 0; i--) if ((mask & (1 << i)) != 0) selected.Add(Packs[i]);
            InheritanceSphereBulletinModel m = new InheritanceSphereBulletinModel(selected, new BulletinIssue[0]);
            int position = 0;
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) Check(m.InstalledDlc[position++] == Packs[i], "DLC ordering " + mask);
            Check(m.InstalledDlc.Count == selected.Count, "DLC subset " + mask);
            Check(InheritanceSphereBulletinModel.FromXml(m.ToXml()).ToXml() == m.ToXml(), "empty archive round trip " + mask);
        }
        for (int observer = 0; observer < Nations.Length; observer++)
        {
            BulletinIssue issue = Issue(5, Nations[observer]);
            Check(issue.Number == 1 && issue.Day == 5 && issue.Observer == Nations[observer], "observer " + observer);
            Check(issue.Title == "\u7d99\u627f\u570f\u5831\u77e5", "title");
            Check(issue.Estimates.Count == 5, "other nations count");
            int at = 0;
            for (int i = 0; i < Nations.Length; i++) if (i != observer) Check(issue.Estimates[at++].Nation == Nations[i], "canonical order");
            InheritanceSphereBulletinModel m = new InheritanceSphereBulletinModel(Packs, new BulletinIssue[] { issue });
            InheritanceSphereBulletinModel copy = InheritanceSphereBulletinModel.FromXml(m.ToXml());
            Check(copy.ToXml() == m.ToXml() && copy.Digest == m.Digest, "full XML round trip");
            for (int i = 0; i < issue.Estimates.Count; i++)
            {
                BulletinStrengthEstimate a = issue.Estimates[i]; BulletinStrengthEstimate b = copy.Issues[0].Estimates[i];
                Check(a.Nation == b.Nation && a.Lower == b.Lower && a.Upper == b.Upper && a.Source == b.Source && a.ObservedDay == b.ObservedDay, "all estimate fields");
            }
        }
        for (int source = 1; source <= 3; source++)
        {
            BulletinStrengthEstimate e = Estimate("Forge", 0, 1000000000, (BulletinSource)source, 0);
            Check(e.Lower == 0 && e.Upper == 1000000000 && e.Source == (BulletinSource)source && e.ObservedDay == 0, "source and bounds " + source);
            e = Estimate("Forge", 1000000000, 1000000000, (BulletinSource)source, Int32.MaxValue);
            Check(e.Lower == e.Upper && e.ObservedDay == Int32.MaxValue, "max values " + source);
        }
        BulletinIssue latest = Issue(2147483645, "Starmound");
        Check(latest.Number == 429496729, "maximum issue date");
        InheritanceSphereBulletinModel archive = Empty();
        for (int day = 5; day <= 125; day += 5) archive = archive.Publish(day, "Starmound", Values("Starmound", day));
        Check(archive.Issues.Count == 24 && archive.Issues[0].Day == 10 && archive.Issues[23].Day == 125, "24 issue eviction");
        Check(InheritanceSphereBulletinModel.FromXml(archive.ToXml()).ToXml() == archive.ToXml(), "full archive round trip");
        InheritanceSphereBulletinModel skipped = Empty().Publish(5, "Starmound", Values("Starmound", 5)).Publish(15, "Starmound", Values("Starmound", 15));
        Check(skipped.Issues.Count == 2 && skipped.Issues[1].Number == 3, "skipped issue dates");
        Check(Empty().Issues.Count == 0, "immutable publish");
        Reject(delegate { archive.Issues.Clear(); }, "read-only history");
        Reject(delegate { archive.InstalledDlc.Add("Royalty"); }, "read-only packs");
        Reject(delegate { archive.Issues[0].Estimates.Clear(); }, "read-only estimates");

        Reject(delegate { Estimate(null, 0, 0, BulletinSource.Public, 0); }, "null nation");
        Reject(delegate { Estimate("", 0, 0, BulletinSource.Public, 0); }, "empty nation");
        Reject(delegate { Estimate("starmound", 0, 0, BulletinSource.Public, 0); }, "nation case");
        Reject(delegate { Estimate("Anomaly", 0, 0, BulletinSource.Public, 0); }, "excluded nation");
        Reject(delegate { Estimate("Forge", -1, 0, BulletinSource.Public, 0); }, "negative lower");
        Reject(delegate { Estimate("Forge", 1000000001, 1000000001, BulletinSource.Public, 0); }, "lower too large");
        Reject(delegate { Estimate("Forge", 1, 0, BulletinSource.Public, 0); }, "inverted bounds");
        Reject(delegate { Estimate("Forge", 0, 1000000001, BulletinSource.Public, 0); }, "upper too large");
        Reject(delegate { Estimate("Forge", 0, 0, (BulletinSource)0, 0); }, "invalid source zero");
        Reject(delegate { Estimate("Forge", 0, 0, (BulletinSource)4, 0); }, "invalid source four");
        Reject(delegate { Estimate("Forge", 0, 0, BulletinSource.Public, -1); }, "negative observation day");
        Reject(delegate { Issue(0, "Starmound"); }, "issue day zero");
        Reject(delegate { Issue(4, "Starmound"); }, "issue day before first");
        Reject(delegate { Issue(6, "Starmound"); }, "issue day not divisible");
        Reject(delegate { Issue(5, null); }, "null observer");
        Reject(delegate { Issue(5, ""); }, "empty observer");
        Reject(delegate { new BulletinIssue(5, "Starmound", null); }, "null estimates");
        Reject(delegate { new BulletinIssue(5, "Starmound", new BulletinStrengthEstimate[0]); }, "empty estimates");
        Reject(delegate { new BulletinIssue(5, "Starmound", new BulletinStrengthEstimate[] { null }); }, "null estimate");
        Reject(delegate { new BulletinIssue(5, "Starmound", new BulletinStrengthEstimate[] { Estimate("Starmound", 0, 0, BulletinSource.Public, 0) }); }, "own nation");
        Reject(delegate { new BulletinIssue(5, "Starmound", new BulletinStrengthEstimate[] { Estimate("Forge", 0, 0, BulletinSource.Public, 0), Estimate("Forge", 1, 1, BulletinSource.Envoy, 0) }); }, "duplicate nation");
        Reject(delegate { new BulletinIssue(5, "Starmound", new BulletinStrengthEstimate[] { Estimate("Forge", 0, 0, BulletinSource.Public, 6) }); }, "future observation");
        Reject(delegate { new InheritanceSphereBulletinModel(null, new BulletinIssue[0]); }, "null packs");
        Reject(delegate { new InheritanceSphereBulletinModel(Packs, null); }, "null history");
        Reject(delegate { new InheritanceSphereBulletinModel(new string[] { null }, new BulletinIssue[0]); }, "null pack");
        Reject(delegate { new InheritanceSphereBulletinModel(new string[] { "" }, new BulletinIssue[0]); }, "empty pack");
        Reject(delegate { new InheritanceSphereBulletinModel(new string[] { "Anomaly" }, new BulletinIssue[0]); }, "excluded pack");
        Reject(delegate { new InheritanceSphereBulletinModel(new string[] { "Royalty", "Royalty" }, new BulletinIssue[0]); }, "duplicate pack");
        Reject(delegate { new InheritanceSphereBulletinModel(Packs, new BulletinIssue[] { null }); }, "null history entry");
        Reject(delegate { new InheritanceSphereBulletinModel(Packs, new BulletinIssue[] { Issue(5, "Starmound"), Issue(5, "Starmound") }); }, "duplicate issue");
        Reject(delegate { new InheritanceSphereBulletinModel(Packs, new BulletinIssue[] { Issue(10, "Starmound"), Issue(5, "Starmound") }); }, "descending history");
        Reject(delegate { new InheritanceSphereBulletinModel(Packs, new BulletinIssue[] { Issue(5, "Starmound"), Issue(10, "Forge") }); }, "mixed observer history");
        List<BulletinIssue> tooMany = new List<BulletinIssue>();
        for (int i = 1; i <= 25; i++) tooMany.Add(Issue(i * 5, "Starmound"));
        Reject(delegate { new InheritanceSphereBulletinModel(Packs, tooMany); }, "history over 24");
        Reject(delegate { archive.Publish(125, "Starmound", Values("Starmound", 125)); }, "duplicate publication");
        Reject(delegate { archive.Publish(130, "Forge", Values("Forge", 130)); }, "changed observer");

        string xml = new InheritanceSphereBulletinModel(Packs, new BulletinIssue[] { Issue(5, "Starmound") }).ToXml();
        Check(Rehash(xml) == xml, "independent digest agrees");
        Reject(delegate { InheritanceSphereBulletinModel.FromXml(null); }, "null XML");
        Reject(delegate { InheritanceSphereBulletinModel.FromXml(""); }, "empty XML");
        Reject(delegate { InheritanceSphereBulletinModel.FromXml(new string('x', 1000001)); }, "oversized XML");
        Reject(delegate { InheritanceSphereBulletinModel.FromXml(Change(xml, "upper=\"11\"", "upper=\"12\"")); }, "stale digest");
        Reject(delegate { InheritanceSphereBulletinModel.FromXml("<!DOCTYPE BulletinArchive [<!ENTITY x 'evil'>]>" + xml); }, "internal DTD");
        Reject(delegate { InheritanceSphereBulletinModel.FromXml("<!DOCTYPE BulletinArchive SYSTEM 'file:///C:/missing.dtd'>" + xml); }, "external DTD");
        RejectRehashed(xml, "version=\"1\"", "version=\"2\"", "version mutation");
        RejectRehashed(xml, "version=\"1\"", "version=\"1\" extra=\"x\"", "extra root attribute");
        RejectRehashed(xml, "<Dlc>", "<Dlc extra=\"x\">", "extra DLC attribute");
        RejectRehashed(xml, "name=\"Royalty\"", "name=\"Anomaly\"", "excluded pack XML");
        RejectRehashed(xml, "name=\"Royalty\"", "name=\"\"", "empty pack XML");
        RejectRehashed(xml, "name=\"Royalty\"", "name=\"Ideology\"", "duplicate pack XML");
        RejectRehashed(xml, "<Pack name=\"Royalty\" />", "<Other name=\"Royalty\" />", "pack element mutation");
        RejectRehashed(xml, "<Pack name=\"Royalty\" />", "<Pack name=\"Royalty\"><Nested /></Pack>", "pack child mutation");
        RejectRehashed(xml, "day=\"5\"", "day=\"6\"", "invalid issue day XML");
        RejectRehashed(xml, "day=\"5\"", "day=\"05\"", "noncanonical number XML");
        RejectRehashed(xml, "observer=\"Starmound\"", "observer=\"Forge\"", "own nation XML");
        RejectRehashed(xml, "observer=\"Starmound\"", "observer=\"\"", "empty observer XML");
        RejectRehashed(xml, "nation=\"Irontree\"", "nation=\"Forge\"", "duplicate nation XML");
        RejectRehashed(xml, "lower=\"1\"", "lower=\"12\"", "inverted bounds XML");
        RejectRehashed(xml, "upper=\"11\"", "upper=\"1000000001\"", "upper out of range XML");
        RejectRehashed(xml, "observedDay=\"5\"", "observedDay=\"6\"", "future observation XML");
        RejectRehashed(xml, "source=\"Envoy\"", "source=\"4\"", "invalid source XML");
        RejectRehashed(xml, "<Estimate ", "<Wrong ", "estimate element mutation");
        RejectRehashed(xml, "nation=\"Irontree\"", "nation=\"Irontree\" extra=\"x\"", "extra estimate attribute");
        RejectRehashed(xml, "</Dlc>", "<Unexpected /></Dlc>", "unexpected DLC element");
        RejectRehashed(xml, "</Issue>", "<Unexpected /></Issue>", "unexpected issue element");
        RejectRehashed(xml, "</Issue>", "text</Issue>", "unexpected issue text");
        // The digest is unkeyed: a semantically valid modification can be rehashed and accepted.
        string validEdit = Rehash(Change(xml, "upper=\"11\"", "upper=\"12\""));
        Check(InheritanceSphereBulletinModel.FromXml(validEdit).Issues[0].Estimates[0].Upper == 12, "rehashed valid edit is not authenticated");
    }
}
