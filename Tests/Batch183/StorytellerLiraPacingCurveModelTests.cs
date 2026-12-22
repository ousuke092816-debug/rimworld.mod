using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class StorytellerLiraPacingCurveModelTests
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
        catch (OverflowException) { Check(true, name); }
        catch (NotSupportedException) { Check(true, name); }
    }
    private static LiraPacingPolicy Policy(int[] v)
    {
        return new LiraPacingPolicy(v[0], v[1], v[2], v[3], v[4], v[5], v[6]);
    }
    private static int Roll(int seed, int index)
    {
        using (SHA256 sha = SHA256.Create())
        {
            for (int counter = 0; ; counter++)
            {
                string s = String.Format(CultureInfo.InvariantCulture, "LiraPacing-v1|{0}|{1}|{2}", seed, index, counter);
                byte[] b = sha.ComputeHash(Encoding.UTF8.GetBytes(s));
                long n = (long)b[0] * 16777216L + (long)b[1] * 65536L + (long)b[2] * 256L + b[3];
                if (n < 4294967200L) return (int)(n % 100L);
            }
        }
    }
    private static void VerifySequence(int seed, LiraPacingPolicy p, int count)
    {
        LiraPacingSnapshot s = new LiraPacingSnapshot(seed, p, new string[0], count);
        int day = 0, trials = 0, remaining = 0;
        for (int i = 0; i < count; i++)
        {
            int interval = (int)Math.Min((long)p.MaximumIntervalDays, (long)p.InitialIntervalDays + (long)(day / p.CurvePeriodDays) * p.IntervalIncreaseDays);
            day += interval;
            bool candidate = Roll(seed, i) < p.OpportunityPercent;
            bool suppressed = remaining > 0 && !candidate;
            bool opportunity = candidate || remaining > 0;
            if (remaining > 0) remaining--;
            if (opportunity) trials = 0;
            else if (++trials == p.MaximumConsecutiveTrials) remaining = p.CooldownEvents;
            LiraPacingEvent e = s.Events[i];
            Check(e.Index == i && e.Day == day && e.IntervalDays == interval && e.IsOpportunity == opportunity && e.CooldownSuppressedTrial == suppressed, "sequence " + seed + "/" + p.OpportunityPercent + "/" + i);
        }
    }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument();
        doc.XmlResolver = null;
        using (StringReader text = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(text, settings)) doc.Load(reader);
        return doc;
    }
    private static string Rehash(XmlDocument doc)
    {
        string payload = doc.DocumentElement.FirstChild.OuterXml;
        using (SHA256 sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder hex = new StringBuilder();
            foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            doc.DocumentElement.SetAttribute("sha256", hex.ToString());
        }
        return doc.OuterXml;
    }
    private static void Mutate(string xml, string xpath, string attribute, string value, string label)
    {
        XmlDocument doc = Parse(xml);
        XmlElement target = (XmlElement)doc.SelectSingleNode(xpath);
        if (value == null) target.RemoveAttribute(attribute);
        else target.SetAttribute(attribute, value);
        string changed = Rehash(doc);
        Reject(delegate { LiraPacingXml.Deserialize(changed); }, label);
    }
    private static void ElementMutation(string xml, string xpath, int operation, string label)
    {
        XmlDocument doc = Parse(xml);
        XmlNode target = doc.SelectSingleNode(xpath);
        if (operation == 0) target.ParentNode.RemoveChild(target);
        else if (operation == 1) target.ParentNode.AppendChild(target.CloneNode(true));
        else target.AppendChild(doc.CreateElement("Unexpected"));
        string changed = Rehash(doc);
        Reject(delegate { LiraPacingXml.Deserialize(changed); }, label);
    }
    public static int Main()
    {
        int[] baseline = { 2, 3, 10, 20, 45, 3, 2 };
        LiraPacingPolicy policy = Policy(baseline);
        Check(policy.IntervalAtDay(0) == 2 && policy.IntervalAtDay(9) == 2 && policy.IntervalAtDay(10) == 5, "interval step");
        Check(policy.IntervalAtDay(60) == 20 && policy.IntervalAtDay(Int32.MaxValue) == 20, "interval cap and overflow");
        Reject(delegate { policy.IntervalAtDay(-1); }, "negative day");
        int[] low = { 1, 0, 1, 1, 0, 1, 1 };
        int[] high = { 365, 365, 1000000, 3650, 100, 100, 100 };
        Check(Policy(low).IntervalAtDay(Int32.MaxValue) == 1, "minimum bounds");
        Check(Policy(high).IntervalAtDay(Int32.MaxValue) == 3650, "maximum bounds");
        int[] min = { 1, 0, 1, 2, 0, 1, 1 };
        int[] max = { 365, 365, 1000000, 3650, 100, 100, 100 };
        for (int j = 0; j < baseline.Length; j++)
        {
            int[] v = (int[])baseline.Clone(); v[j] = min[j] - 1;
            Reject(delegate { Policy(v); }, "policy below bound " + j);
            v = (int[])baseline.Clone(); v[j] = max[j] + 1;
            Reject(delegate { Policy(v); }, "policy above bound " + j);
        }
        Reject(delegate { new LiraPacingSnapshot(0, null, new string[0], 0); }, "null policy");
        Reject(delegate { new LiraPacingSnapshot(0, policy, null, 0); }, "null expansions");
        Reject(delegate { new LiraPacingSnapshot(0, policy, new string[] { null }, 0); }, "null expansion");
        Reject(delegate { new LiraPacingSnapshot(0, policy, new string[] { "" }, 0); }, "empty expansion");
        Reject(delegate { new LiraPacingSnapshot(0, policy, new string[] { "  " }, 0); }, "whitespace expansion");
        Reject(delegate { new LiraPacingSnapshot(0, policy, new string[] { "Royalty", "Royalty" }, 0); }, "duplicate expansion");
        Reject(delegate { new LiraPacingSnapshot(0, policy, new string[] { "royalty" }, 0); }, "case mismatch");
        Reject(delegate { new LiraPacingSnapshot(0, policy, new string[] { "Anomaly" }, 0); }, "unsupported DLC");
        Reject(delegate { new LiraPacingSnapshot(0, policy, new string[0], -1); }, "negative event count");
        Reject(delegate { new LiraPacingSnapshot(0, policy, new string[0], 10001); }, "excess event count");
        Check(new LiraPacingSnapshot(0, policy, new string[0], 10000).Events.Count == 10000, "maximum event count");
        string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> chosen = new List<string>();
            for (int j = 0; j < packs.Length; j++) if ((mask & (1 << j)) != 0) chosen.Add(packs[j]);
            LiraPacingSnapshot s = new LiraPacingSnapshot(mask - 8, policy, chosen, 12);
            string xml = LiraPacingXml.Serialize(s);
            LiraPacingSnapshot copy = LiraPacingXml.Deserialize(xml);
            Check(xml == LiraPacingXml.Serialize(copy), "exact XML round trip " + mask);
            Check(copy.Seed == s.Seed && copy.Expansions.Count == chosen.Count && copy.Events.Count == 12, "round-trip metadata " + mask);
            Check(copy.Policy.InitialIntervalDays == 2 && copy.Policy.IntervalIncreaseDays == 3 && copy.Policy.CurvePeriodDays == 10 && copy.Policy.MaximumIntervalDays == 20 && copy.Policy.OpportunityPercent == 45 && copy.Policy.MaximumConsecutiveTrials == 3 && copy.Policy.CooldownEvents == 2, "round-trip policy " + mask);
            for (int j = 0; j < s.Expansions.Count; j++) Check(copy.Expansions[j] == s.Expansions[j], "round-trip expansion " + mask + "/" + j);
            for (int j = 0; j < s.Events.Count; j++)
            {
                LiraPacingEvent a = s.Events[j], b = copy.Events[j];
                Check(a.Index == b.Index && a.Day == b.Day && a.IntervalDays == b.IntervalDays && a.IsOpportunity == b.IsOpportunity && a.CooldownSuppressedTrial == b.CooldownSuppressedTrial, "round-trip event " + mask + "/" + j);
            }
        }
        foreach (int percent in new int[] { 0, 1, 45, 99, 100 })
            foreach (int seed in new int[] { Int32.MinValue, -1, 0, 1, Int32.MaxValue })
                VerifySequence(seed, new LiraPacingPolicy(2, 3, 10, 20, percent, 3, 2), 80);
        VerifySequence(0, new LiraPacingPolicy(1, 0, 1, 1, 0, 1, 1), 12);
        VerifySequence(0, new LiraPacingPolicy(1, 0, 1, 1, 100, 100, 100), 12);
        LiraPacingSnapshot original = new LiraPacingSnapshot(9, policy, new string[] { "Royalty", "Odyssey" }, 8);
        string good = LiraPacingXml.Serialize(original);
        Check(Rehash(Parse(good)) == good, "independent digest matches valid payload");
        string empty = LiraPacingXml.Serialize(new LiraPacingSnapshot(0, policy, new string[0], 0));
        XmlDocument validEdit = Parse(empty);
        ((XmlElement)validEdit.SelectSingleNode("/LiraPacingEnvelope/LiraPacing")).SetAttribute("seed", "1");
        Check(LiraPacingXml.Deserialize(Rehash(validEdit)).Seed == 1, "valid rehashed edit is accepted");
        Reject(delegate { ((IList<string>)original.Expansions).Add("Biotech"); }, "read-only expansions");
        Reject(delegate { ((IList<LiraPacingEvent>)original.Events).Clear(); }, "read-only events");
        Check(good == LiraPacingXml.Serialize(new LiraPacingSnapshot(9, policy, new string[] { "Odyssey", "Royalty" }, 8)), "sorted deterministic XML");
        Check(LiraPacingXml.Serialize(LiraPacingXml.Deserialize(LiraPacingXml.Serialize(new LiraPacingSnapshot(0, policy, new string[0], 0)))) == LiraPacingXml.Serialize(new LiraPacingSnapshot(0, policy, new string[0], 0)), "empty round trip");
        Reject(delegate { LiraPacingXml.Serialize(null); }, "null serialize");
        Reject(delegate { LiraPacingXml.Digest(null); }, "null digest");
        Reject(delegate { LiraPacingXml.Deserialize(null); }, "null XML");
        Reject(delegate { LiraPacingXml.Deserialize(""); }, "empty XML");
        Reject(delegate { LiraPacingXml.Deserialize("  "); }, "whitespace XML");
        Reject(delegate { LiraPacingXml.Deserialize("<!DOCTYPE LiraPacingEnvelope [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + good); }, "DTD injection");
        Reject(delegate { LiraPacingXml.Deserialize(good.Replace("sha256=\"", "sha256=\"0")); }, "wrong digest");
        string root = "/LiraPacingEnvelope/LiraPacing";
        Mutate(good, root, "version", "2", "rehash version");
        Mutate(good, root, "seed", "bad", "rehash invalid seed");
        Mutate(good, root, "extra", "x", "rehash extra root attribute");
        Mutate(good, root + "/Policy", "initialIntervalDays", "0", "rehash policy bounds");
        Mutate(good, root + "/Policy", "cooldownEvents", null, "rehash missing policy field");
        Mutate(good, root + "/Policy", "opportunityPercent", "101", "rehash percent bounds");
        Mutate(good, root + "/Policy", "extra", "x", "rehash extra policy attribute");
        Mutate(good, root + "/Expansions/Expansion[1]", "name", "Anomaly", "rehash unsupported DLC");
        Mutate(good, root + "/Expansions/Expansion[1]", "name", "Royalty", "rehash duplicate DLC");
        Mutate(good, root + "/Events/Event[1]", "index", "9", "rehash index");
        Mutate(good, root + "/Events/Event[1]", "day", "999", "rehash day");
        Mutate(good, root + "/Events/Event[1]", "intervalDays", "99", "rehash interval");
        Mutate(good, root + "/Events/Event[1]", "kind", "Invalid", "rehash kind");
        Mutate(good, root + "/Events/Event[1]", "suppressed", "invalid", "rehash suppressed");
        Mutate(good, root + "/Events/Event[1]", "extra", "x", "rehash extra event attribute");
        ElementMutation(good, root + "/Policy", 0, "rehash missing policy");
        ElementMutation(good, root + "/Events/Event[1]", 1, "rehash extra event");
        ElementMutation(good, root + "/Policy", 2, "rehash nested element");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
