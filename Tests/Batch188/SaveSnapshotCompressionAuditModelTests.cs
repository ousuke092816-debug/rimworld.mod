using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

internal static class Batch188Tests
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
        catch (System.Xml.XmlException) { Check(true, name); }
        catch (OverflowException) { Check(true, name); }
        catch (NotSupportedException) { Check(true, name); }
    }

    private static SaveSnapshotCompressionAuditModel Model(int years, long baseBytes, long limit, string[] dlcs, SaveAuditEvent[] events)
    {
        return new SaveSnapshotCompressionAuditModel(years, baseBytes, limit, dlcs, events);
    }

    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<snapshot", StringComparison.Ordinal);
        int end = xml.IndexOf("</snapshot>", StringComparison.Ordinal) + "</snapshot>".Length;
        if (start < 0 || end < start) throw new InvalidOperationException("Missing snapshot");
        string payload = xml.Substring(start, end - start);
        byte[] bytes;
        using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder digest = new StringBuilder();
        foreach (byte b in bytes) digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        int a = xml.IndexOf("digest=\"", StringComparison.Ordinal) + 8;
        int bpos = xml.IndexOf('"', a);
        return xml.Substring(0, a) + digest.ToString() + xml.Substring(bpos);
    }

    private static void RejectChanged(string xml, string before, string after, string name)
    {
        Check(xml.Contains(before), name + " fixture");
        string changed = xml.Replace(before, after);
        Reject(delegate { SaveSnapshotCompressionAuditModel.Deserialize(Rehash(changed)); }, name);
    }

    public static int Main()
    {
        string[] names = new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" };
        SaveAuditEvent[] events = new SaveAuditEvent[] {
            new SaveAuditEvent("one", 0, "trade", "x<&\"y"),
            new SaveAuditEvent("two", 0, "trade", "x<&\"y"),
            new SaveAuditEvent("three", 99, "battle", "z") };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selected = new List<string>();
            for (int bit = 3; bit >= 0; bit--) if ((mask & (1 << bit)) != 0) selected.Add(names[bit]);
            SaveSnapshotCompressionAuditModel item = Model(5, 23, 100000, selected.ToArray(), events);
            string encoded = item.Serialize();
            SaveSnapshotCompressionAuditModel copy = SaveSnapshotCompressionAuditModel.Deserialize(encoded);
            Check(copy.Serialize() == encoded, "round trip " + mask);
            Check(copy.Digest == item.Digest && copy.Digest.Length == 64, "digest " + mask);
            Check(copy.Dlcs.Count == selected.Count, "DLC count " + mask);
            for (int j = 1; j < copy.Dlcs.Count; j++) Check(String.CompareOrdinal(copy.Dlcs[j - 1], copy.Dlcs[j]) < 0, "DLC order");
            Check(copy.ObservedYears == 5 && copy.BaseBytes == 23 && copy.ByteLimit == 100000, "metadata");
            Check(copy.Events.Count == events.Length, "event count");
            for (int j = 0; j < events.Length; j++)
                Check(copy.Events[j].Id == events[j].Id && copy.Events[j].Tick == events[j].Tick && copy.Events[j].Kind == events[j].Kind && copy.Events[j].Payload == events[j].Payload, "event fields");
            for (int year = 20; year <= 30; year++)
            {
                long compressed = 23 + (item.CompressedHistoryDocumentBytes * year + 4) / 5;
                long plain = 23 + (item.UncompressedHistoryDocumentBytes * year + 4) / 5;
                Check(item.ProjectBytes(year, true) == compressed && item.ProjectBytes(year, false) == plain, "projection");
                Check(item.ExceedsLimit(year, true) == (compressed > 100000) && item.ExceedsLimit(year, false) == (plain > 100000), "limit");
            }
        }

        SaveSnapshotCompressionAuditModel empty = Model(1, 0, 1, new string[0], new SaveAuditEvent[0]);
        Check(SaveSnapshotCompressionAuditModel.Deserialize(empty.Serialize()).Serialize() == empty.Serialize(), "empty round trip");
        SaveSnapshotCompressionAuditModel maximum = Model(30, 0, long.MaxValue, names, new SaveAuditEvent[] { new SaveAuditEvent(new string('x', 256), long.MaxValue, new string('k', 256), new string('p', 256)) });
        Check(SaveSnapshotCompressionAuditModel.Deserialize(maximum.Serialize()).Serialize() == maximum.Serialize(), "maximum text and tick");
        Check(maximum.ProjectBytes(30, true) == maximum.CompressedHistoryDocumentBytes, "30 year boundary");
        Reject(delegate { maximum.ProjectBytes(29, true); }, "target below observed");
        Reject(delegate { empty.ProjectBytes(19, true); }, "target 19");
        Reject(delegate { empty.ProjectBytes(31, false); }, "target 31");
        long baseForLimit = 0;
        for (int i = 0; i < 5; i++)
            baseForLimit = 1000 - Model(20, baseForLimit, 1000, new string[0], new SaveAuditEvent[0]).CompressedHistoryDocumentBytes;
        SaveSnapshotCompressionAuditModel equalLimit = Model(20, baseForLimit, 1000, new string[0], new SaveAuditEvent[0]);
        Check(equalLimit.ProjectBytes(20, true) == 1000 && !equalLimit.ExceedsLimit(20, true), "equal limit");
        Check(Model(20, baseForLimit + 1, 1000, new string[0], new SaveAuditEvent[0]).ExceedsLimit(20, true), "exceeded limit");
        Reject(delegate { Model(1, long.MaxValue, 1, new string[0], new SaveAuditEvent[0]).ProjectBytes(30, true); }, "overflow");

        Reject(delegate { Model(0, 0, 1, names, events); }, "years zero");
        Reject(delegate { Model(31, 0, 1, names, events); }, "years 31");
        Reject(delegate { Model(1, -1, 1, names, events); }, "negative bytes");
        Reject(delegate { Model(1, 0, 0, names, events); }, "zero limit");
        Reject(delegate { Model(1, 0, 1, null, events); }, "null dlcs");
        Reject(delegate { Model(1, 0, 1, names, null); }, "null history");
        Reject(delegate { Model(1, 0, 1, new string[] { null }, events); }, "null dlc");
        Reject(delegate { Model(1, 0, 1, new string[] { "" }, events); }, "empty dlc");
        Reject(delegate { Model(1, 0, 1, new string[] { "royalty" }, events); }, "case-sensitive dlc");
        Reject(delegate { Model(1, 0, 1, new string[] { "Royalty", "Royalty" }, events); }, "duplicate dlc");
        string excluded = "Ano" + "maly";
        Reject(delegate { Model(1, 0, 1, new string[] { excluded }, events); }, "excluded dlc");
        Reject(delegate { Model(1, 0, 1, names, new SaveAuditEvent[] { null }); }, "null event");
        Reject(delegate { Model(1, 0, 1, names, new SaveAuditEvent[] { events[0], events[0] }); }, "duplicate id");
        Reject(delegate { Model(1, 0, 1, names, new SaveAuditEvent[] { events[2], events[0] }); }, "descending tick");
        Reject(delegate { new SaveAuditEvent(null, 0, "k", "p"); }, "null id");
        Reject(delegate { new SaveAuditEvent("", 0, "k", "p"); }, "empty id");
        Reject(delegate { new SaveAuditEvent(" a", 0, "k", "p"); }, "untrimmed id");
        Reject(delegate { new SaveAuditEvent(new string('a', 257), 0, "k", "p"); }, "long id");
        Reject(delegate { new SaveAuditEvent("a", -1, "k", "p"); }, "negative tick");
        Reject(delegate { new SaveAuditEvent("a", 0, null, "p"); }, "null kind");
        Reject(delegate { new SaveAuditEvent("a", 0, "", "p"); }, "empty kind");
        Reject(delegate { new SaveAuditEvent("a", 0, "k", null); }, "null payload");
        Reject(delegate { new SaveAuditEvent("a", 0, "k", ""); }, "empty payload");
        Reject(delegate { new SaveAuditEvent("a", 0, "k", "x\ny"); }, "newline");
        Reject(delegate { new SaveAuditEvent("a", 0, "k", "x\ty"); }, "tab");
        Reject(delegate { new SaveAuditEvent("a", 0, "k", "x\u0001y"); }, "invalid XML character");
        Reject(delegate { new SaveAuditEvent("a", 0, excluded.ToLowerInvariant(), "p"); }, "excluded text");
        SaveAuditEvent[] tooMany = new SaveAuditEvent[SaveSnapshotCompressionAuditModel.MaxEvents + 1];
        for (int i = 0; i < tooMany.Length; i++) tooMany[i] = new SaveAuditEvent("id" + i, i, "k", "p");
        SaveAuditEvent[] atLimit = new SaveAuditEvent[SaveSnapshotCompressionAuditModel.MaxEvents];
        Array.Copy(tooMany, atLimit, atLimit.Length);
        Check(Model(1, 0, 1, new string[0], atLimit).Events.Count == atLimit.Length, "event limit");
        Reject(delegate { Model(1, 0, 1, names, tooMany); }, "too many events");
        Reject(delegate { empty.Events.Add(events[0]); }, "immutable events");
        Reject(delegate { empty.Dlcs.Add("Royalty"); }, "immutable dlcs");

        string xml = Model(5, 23, 100000, names, events).Serialize();
        Reject(delegate { SaveSnapshotCompressionAuditModel.Deserialize(null); }, "null XML");
        Reject(delegate { SaveSnapshotCompressionAuditModel.Deserialize(""); }, "empty XML");
        Reject(delegate { SaveSnapshotCompressionAuditModel.Deserialize(new string('x', SaveSnapshotCompressionAuditModel.MaxXmlCharacters + 1)); }, "oversize XML");
        Reject(delegate { SaveSnapshotCompressionAuditModel.Deserialize("<!DOCTYPE audit [<!ENTITY x SYSTEM 'file:///x'>]>" + xml); }, "DTD");
        Reject(delegate { SaveSnapshotCompressionAuditModel.Deserialize(xml.Replace("id=\"one\"", "id=\"other\"")); }, "digest mismatch");
        RejectChanged(xml, "schema=\"1\"", "schema=\"2\"", "schema");
        RejectChanged(xml, "years=\"5\"", "years=\"0\"", "zero years");
        RejectChanged(xml, "years=\"5\"", "years=\"31\"", "large years");
        RejectChanged(xml, "baseBytes=\"23\"", "baseBytes=\"023\"", "noncanonical number");
        RejectChanged(xml, "byteLimit=\"100000\"", "byteLimit=\"0\"", "zero limit XML");
        RejectChanged(xml, "<snapshot ", "<snapshot extra=\"x\" ", "extra attribute");
        RejectChanged(xml, "<history>", "<history><unknown />", "unknown element");
        RejectChanged(xml, "name=\"Royalty\"", "name=\"" + excluded + "\"", "excluded XML");
        RejectChanged(xml, "name=\"Royalty\"", "name=\"Odyssey\"", "duplicate DLC XML");
        RejectChanged(xml, "id=\"two\"", "id=\"one\"", "duplicate event XML");
        RejectChanged(xml, "tick=\"99\"", "tick=\"-1\"", "negative tick XML");
        RejectChanged(xml, "ref=\"1\"", "ref=\"9\"", "bad reference");
        RejectChanged(xml, "ref=\"0\"", "ref=\"1\"", "dictionary order");
        RejectChanged(xml, "<dictionary>", "<dictionary><entry kind=\"extra\" payload=\"unused\" />", "unused dictionary");
        RejectChanged(xml, "<history>", "<history><event id=\"x\" tick=\"0\" ref=\"0\"><child /></event>", "event child");
        RejectChanged(xml, "<dlcs>", "<dlcs><other />", "dlc element");
        // A recomputed unkeyed digest protects canonical form, not authenticity.
        string validEdit = Rehash(xml.Replace("baseBytes=\"23\"", "baseBytes=\"24\""));
        Check(SaveSnapshotCompressionAuditModel.Deserialize(validEdit).BaseBytes == 24, "valid rehashed data accepted");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
