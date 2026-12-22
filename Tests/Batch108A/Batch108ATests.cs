using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

internal static class Batch108ATests
{
    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static long Add(RimWorld17LetterAndMessageFeedModel m, long tick, FeedSeverity s, string cat, string subject, FeedEnqueueResult expected)
    {
        long id;
        FeedEnqueueResult result = m.Enqueue(tick, FeedChannel.Letter, s, cat, subject, "map:123", "Title & <name>", "Body\nline", "星墓と鉄樹の炉", "白冠 潮環 空標 還元群 継承圏", out id);
        Check(result == expected, "enqueue result"); Check((result == FeedEnqueueResult.Accepted) == (id > 0), "id result"); return id;
    }
    private static void Reject(string xml)
    {
        bool failed = false; try { RimWorld17LetterAndMessageFeedModel.FromXml(xml); } catch (FormatException) { failed = true; }
        Check(failed, "invalid snapshot accepted");
    }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<feed", StringComparison.Ordinal); int end = xml.IndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start); string hash = "";
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash += b.ToString("x2");
        return "<snapshot sha256=\"" + hash + "\">" + payload + "</snapshot>";
    }
    public static int Main()
    {
        Stopwatch sw = Stopwatch.StartNew();
        try
        {
            RimWorld17LetterAndMessageFeedModel m = new RimWorld17LetterAndMessageFeedModel(3, 10, 20, 30, 40, 50);
            long a = Add(m, 0, FeedSeverity.PositiveEvent, "a", "one", FeedEnqueueResult.Accepted);
            Add(m, 9, FeedSeverity.PositiveEvent, "a", "one", FeedEnqueueResult.Cooldown);
            long b = Add(m, 10, FeedSeverity.NeutralEvent, "a", "two", FeedEnqueueResult.Accepted);
            long c = Add(m, 10, FeedSeverity.ThreatSmall, "a", "three", FeedEnqueueResult.Accepted);
            long d = Add(m, 10, FeedSeverity.ThreatBig, "a", "four", FeedEnqueueResult.Accepted);
            Check(m.Entries[(int)a - 1].State == FeedEntryState.Evicted, "lowest priority eviction");
            Add(m, 10, FeedSeverity.PositiveEvent, "a", "five", FeedEnqueueResult.Capacity);
            long f = Add(m, 10, FeedSeverity.Death, "a", "six", FeedEnqueueResult.Accepted);
            Check(m.Entries[(int)b - 1].State == FeedEntryState.Evicted, "priority eviction");
            Check(m.MarkRead(c) && !m.MarkRead(c) && m.Dismiss(c) && !m.Dismiss(c), "state transitions");
            Add(m, 11, FeedSeverity.ThreatBig, "x", "one", FeedEnqueueResult.Accepted);
            Add(m, 11, FeedSeverity.Death, "x", "two", FeedEnqueueResult.Capacity);
            Check(m.Entries[(int)d - 1].State == FeedEntryState.Unread && m.Entries[(int)f - 1].State == FeedEntryState.Unread, "critical retained");
            Check(m.ActiveCount == 3 && m.Entries[(int)c - 1].State == FeedEntryState.Dismissed, "capacity and history");
            Check(m.Entries[0].Title(true) == "星墓と鉄樹の炉" && m.Entries[0].Body(false) == "Body\nline" && m.Entries[0].LookTarget == "map:123", "localized payload");
            string xml = m.ToXml(); RimWorld17LetterAndMessageFeedModel copy = RimWorld17LetterAndMessageFeedModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.ActiveCount == 3 && copy.Entries[2].State == FeedEntryState.Dismissed, "roundtrip");
            Reject(xml.Replace("map:123", "map:124"));
            Reject("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml);
            Reject(xml.Replace("<snapshot ", "<snapshot extra=\"x\" "));
            Reject(Rehash(xml.Replace("<read>3</read>", "<read>999</read>")));
            Reject(Rehash(xml.Replace("<subject>one</subject>", "<subject>one</subject><unknown />")));
            Reject(Rehash(xml.Replace("severity=\"Death\"", "severity=\"99\"")));
            Reject(xml + " ");
            RimWorld17LetterAndMessageFeedModel cooldown = new RimWorld17LetterAndMessageFeedModel(5, 10, 10, 10, 10, 10);
            Check(RimWorld17LetterAndMessageFeedModel.FromXml(cooldown.ToXml()).ToXml() == cooldown.ToXml(), "empty snapshot roundtrip");
            long x = Add(cooldown, 100, FeedSeverity.PositiveEvent, "cat", "id", FeedEnqueueResult.Accepted);
            Check(cooldown.Dismiss(x), "dismiss");
            Add(cooldown, 109, FeedSeverity.PositiveEvent, "cat", "id", FeedEnqueueResult.Cooldown);
            Add(cooldown, 110, FeedSeverity.PositiveEvent, "cat", "id", FeedEnqueueResult.Accepted);
            long msg;
            Check(cooldown.Enqueue(110, FeedChannel.Message, FeedSeverity.NeutralEvent, "other", "id", "", "EN", "", "日本語", "", out msg) == FeedEnqueueResult.Accepted && cooldown.Entries[(int)msg - 1].Channel == FeedChannel.Message, "message");
            Check(cooldown.Enqueue(111, FeedChannel.Message, FeedSeverity.NeutralEvent, "cat", "id", "", "EN", "", "日本語", "", out msg) == FeedEnqueueResult.Cooldown && msg == 0, "dedup across channels");
            Check(RimWorld17LetterAndMessageFeedModel.FromXml(cooldown.ToXml()).ToXml() == cooldown.ToXml(), "empty text roundtrip");
            bool backwards = false; try { Add(cooldown, 109, FeedSeverity.PositiveEvent, "q", "z", FeedEnqueueResult.Accepted); } catch (ArgumentOutOfRangeException) { backwards = true; }
            Check(backwards, "monotonic tick");
            RimWorld17LetterAndMessageFeedModel tie = new RimWorld17LetterAndMessageFeedModel(2, 0, 0, 0, 0, 0);
            long first = Add(tie, 0, FeedSeverity.NeutralEvent, "a", "1", FeedEnqueueResult.Accepted);
            Add(tie, 0, FeedSeverity.NeutralEvent, "a", "2", FeedEnqueueResult.Accepted);
            Add(tie, 0, FeedSeverity.NeutralEvent, "a", "3", FeedEnqueueResult.Accepted);
            Check(tie.Entries[(int)first - 1].State == FeedEntryState.Evicted, "oldest equal severity");
            Check(!tie.MarkRead(0) && !tie.Dismiss(long.MaxValue), "unknown ids");
            sw.Stop(); Console.WriteLine("Batch108A: " + checks + " checks passed in " + sw.ElapsedMilliseconds + " ms");
            return 0;
        }
        catch (Exception ex) { Console.WriteLine(ex); return 1; }
    }
}
