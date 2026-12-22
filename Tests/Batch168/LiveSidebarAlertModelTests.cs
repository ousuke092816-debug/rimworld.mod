using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class LiveSidebarAlertModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Empty = new string[0];

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL " + name); }
    }

    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (XmlException) { Check(true, name); }
        catch (NotSupportedException) { Check(true, name); }
    }

    private static SidebarAlertInput Input(int mask)
    {
        return new SidebarAlertInput((mask & 1) != 0 ? new string[] { "s2", "s1" } : Empty,
            (mask & 2) != 0 ? new string[] { "q1" } : Empty,
            (mask & 4) != 0 ? new string[] { "d1" } : Empty);
    }

    private static void CheckRows(SidebarAlertResult result, int mask, string name)
    {
        int row = 0;
        for (int i = 0; i < 3; i++)
        {
            if ((mask & (1 << i)) == 0) continue;
            Check(row < result.Rows.Count, name + " row present " + i);
            if (row >= result.Rows.Count) continue;
            SidebarAlertRow item = result.Rows[row++];
            Check((int)item.Kind == i, name + " kind " + i);
            Check(item.Count == (i == 0 ? 2 : 1), name + " count " + i);
            Check(item.Priority == (i == 0 ? SidebarAlertPriority.High : SidebarAlertPriority.Medium), name + " priority " + i);
            Check((int)item.Destination == i, name + " destination " + i);
        }
        Check(result.Rows.Count == row, name + " row total");
    }

    private static void CheckNotifications(SidebarAlertResult result, int mask, string name)
    {
        int position = 0;
        for (int i = 0; i < 3; i++)
        {
            if ((mask & (1 << i)) == 0) continue;
            Check(position < result.Notifications.Count && (int)result.Notifications[position] == i, name + " notification " + i);
            position++;
        }
        Check(result.Notifications.Count == position, name + " notifications total");
    }

    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<state", StringComparison.Ordinal);
        int end = xml.IndexOf("</state>", StringComparison.Ordinal) + "</state>".Length;
        string payload = xml.Substring(start, end - start);
        StringBuilder digest = new StringBuilder();
        using (SHA256 algorithm = SHA256.Create())
        {
            foreach (byte b in algorithm.ComputeHash(Encoding.UTF8.GetBytes(payload)))
                digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        }
        int hashStart = xml.IndexOf("sha256=\"", StringComparison.Ordinal) + 8;
        return xml.Substring(0, hashStart) + digest.ToString() + xml.Substring(hashStart + 64);
    }

    private static void RejectMutation(string valid, string before, string after, string name)
    {
        Check(valid.IndexOf(before, StringComparison.Ordinal) >= 0, name + " mutation applied");
        string mutated = Rehash(valid.Replace(before, after));
        Reject(delegate { LiveSidebarAlertModel.FromXml(mutated); }, name);
    }

    private static void TestTransitions()
    {
        for (int first = 0; first < 8; first++)
        {
            for (int second = 0; second < 8; second++)
            {
                string name = first + " to " + second;
                LiveSidebarAlertModel model = new LiveSidebarAlertModel();
                Check(model.LastRefreshTick == -1, name + " initial tick");
                SidebarAlertResult result = model.Evaluate(10, Input(first));
                Check(result.Refreshed, name + " initial refresh");
                CheckRows(result, first, name + " first");
                CheckNotifications(result, first, name + " first");
                result = model.Evaluate(69, Input(second));
                Check(!result.Refreshed && model.LastRefreshTick == 10, name + " cache 59");
                CheckRows(result, first, name + " cached");
                CheckNotifications(result, 0, name + " cached");
                result = model.Evaluate(70, Input(second));
                Check(result.Refreshed && model.LastRefreshTick == 70, name + " refresh 60");
                CheckRows(result, second, name + " second");
                CheckNotifications(result, second & ~first, name + " second");
                string xml = model.ToXml();
                LiveSidebarAlertModel restored = LiveSidebarAlertModel.FromXml(xml);
                Check(restored.ToXml() == xml && restored.Digest == model.Digest, name + " exact roundtrip");
                result = restored.Evaluate(69, Input(first));
                Check(result.Refreshed && restored.LastRefreshTick == 69, name + " rewind");
                CheckRows(result, first, name + " rewind");
                CheckNotifications(result, first & ~second, name + " rewind");
            }
        }
    }

    private static void TestInputs()
    {
        Reject(delegate { new SidebarAlertInput(null, Empty, Empty); }, "null siege list");
        Reject(delegate { new SidebarAlertInput(Empty, null, Empty); }, "null delivery list");
        Reject(delegate { new SidebarAlertInput(Empty, Empty, null); }, "null dividend list");
        string[] invalid = new string[] { null, "", " ", " leading", "trailing ", "a\u0001b", new string('x', 257), "pre-aNo" + "MaLy-post" };
        foreach (string value in invalid)
        {
            string id = value;
            for (int i = 0; i < 3; i++)
            {
                int kind = i;
                Reject(delegate { new SidebarAlertInput(kind == 0 ? new string[] { id } : Empty, kind == 1 ? new string[] { id } : Empty, kind == 2 ? new string[] { id } : Empty); }, "invalid id kind " + i);
            }
        }
        Reject(delegate { new SidebarAlertInput(new string[] { "a", "a" }, Empty, Empty); }, "duplicate siege");
        Reject(delegate { new SidebarAlertInput(Empty, new string[] { "a", "a" }, Empty); }, "duplicate delivery");
        Reject(delegate { new SidebarAlertInput(Empty, Empty, new string[] { "a", "b" }); }, "multiple dividends");
        SidebarAlertInput sameAcrossKinds = new SidebarAlertInput(new string[] { "same" }, new string[] { "same" }, new string[] { "same" });
        Check(sameAcrossKinds.Ids(SidebarAlertKind.CitySiege).Count == 1, "cross-kind identifiers allowed");
        string[] original = new string[] { "z", "a", new string('x', 256) };
        SidebarAlertInput copy = new SidebarAlertInput(original, Empty, Empty);
        original[0] = "changed";
        Check(copy.Ids(SidebarAlertKind.CitySiege)[0] == "a" && copy.Ids(SidebarAlertKind.CitySiege)[2] == "z", "copy and ordinal ordering");
        Reject(delegate { copy.Ids(SidebarAlertKind.CitySiege)[0] = "edit"; }, "read only identifiers");
        Reject(delegate { copy.Ids((SidebarAlertKind)(-1)); }, "negative kind");
        Reject(delegate { copy.Ids((SidebarAlertKind)3); }, "large kind");
        List<string> maximum = new List<string>();
        for (int i = 0; i < 10000; i++) maximum.Add("id" + i.ToString(CultureInfo.InvariantCulture));
        Check(new SidebarAlertInput(maximum, Empty, Empty).Ids(SidebarAlertKind.CitySiege).Count == 10000, "10000 identifiers accepted");
        maximum.Add("overflow");
        Reject(delegate { new SidebarAlertInput(maximum, Empty, Empty); }, "10001 identifiers rejected");
        LiveSidebarAlertModel model = new LiveSidebarAlertModel();
        Reject(delegate { model.Evaluate(-1, Input(0)); }, "negative tick");
        Reject(delegate { model.Evaluate(0, null); }, "null snapshot");
        Check(model.Evaluate(Int32.MaxValue, Input(7)).Refreshed, "maximum tick accepted");
        Check(!model.Evaluate(Int32.MaxValue, Input(0)).Refreshed, "maximum tick cached");
        Check(model.Evaluate(0, Input(7)).Refreshed, "maximum tick rewind");
        SidebarAlertResult readOnly = model.Evaluate(60, Input(7));
        Reject(delegate { readOnly.Rows.Clear(); }, "read only rows");
        Reject(delegate { readOnly.Notifications.Clear(); }, "read only notifications");
    }

    private static void TestXml()
    {
        LiveSidebarAlertModel empty = new LiveSidebarAlertModel();
        Check(LiveSidebarAlertModel.FromXml(empty.ToXml()).ToXml() == empty.ToXml(), "uninitialized exact XML");
        LiveSidebarAlertModel model = new LiveSidebarAlertModel();
        model.Evaluate(42, new SidebarAlertInput(new string[] { "b&<", "a" }, new string[] { "quest" }, new string[] { "div" }));
        string xml = model.ToXml();
        Check(LiveSidebarAlertModel.FromXml(xml).ToXml() == xml, "escaped exact XML");
        Reject(delegate { LiveSidebarAlertModel.FromXml(null); }, "null XML");
        Reject(delegate { LiveSidebarAlertModel.FromXml(""); }, "empty XML");
        Reject(delegate { LiveSidebarAlertModel.FromXml("  "); }, "blank XML");
        Reject(delegate { LiveSidebarAlertModel.FromXml(new string('x', 10000001)); }, "oversized XML");
        Reject(delegate { LiveSidebarAlertModel.FromXml(xml.Replace("quest", "other")); }, "digest mismatch");
        Reject(delegate { LiveSidebarAlertModel.FromXml("<!DOCTYPE sidebarAlerts [<!ENTITY x SYSTEM 'file:///missing'>]>" + xml); }, "DTD injection");
        RejectMutation(xml, "version=\"1\"", "version=\"2\"", "version");
        RejectMutation(xml, "<sidebarAlerts ", "<sidebarAlerts extra=\"x\" ", "root extra attribute");
        RejectMutation(xml, "tick=\"42\"", "tick=\"-2\"", "negative persisted tick");
        RejectMutation(xml, "tick=\"42\"", "tick=\"2147483648\"", "overflow persisted tick");
        RejectMutation(xml, "tick=\"42\"", "tick=\"-1\"", "uninitialized nonempty");
        RejectMutation(xml, "tick=\"42\"", "tick=\"no\"", "nonnumeric tick");
        RejectMutation(xml, "<state tick=", "<state extra=\"x\" tick=", "state extra attribute");
        RejectMutation(xml, "kind=\"CitySiege\"", "kind=\"CulturalDelivery\"", "duplicate alert kind");
        RejectMutation(xml, "kind=\"CitySiege\"", "kind=\"unknown\"", "unknown alert kind");
        RejectMutation(xml, "<alert kind=\"CitySiege\"", "<alert extra=\"x\" kind=\"CitySiege\"", "alert extra attribute");
        RejectMutation(xml, "<id>quest</id>", "<item>quest</item>", "wrong identifier element");
        RejectMutation(xml, "<id>quest</id>", "<id extra=\"x\">quest</id>", "identifier extra attribute");
        RejectMutation(xml, "<id>quest</id>", "<id></id>", "empty identifier element");
        RejectMutation(xml, "<id>quest</id>", "<id> quest</id>", "invalid identifier whitespace");
        RejectMutation(xml, "<id>quest</id>", "<id>" + "Ano" + "maly" + "</id>", "unsupported identifier");
        RejectMutation(xml, "<id>quest</id>", "<id>quest</id><id>quest</id>", "duplicate identifier element");
        RejectMutation(xml, "<id>div</id>", "<id>div</id><id>div2</id>", "multiple dividend elements");
        RejectMutation(xml, "<id>quest</id>", "<id><nested /></id>", "nested identifier");
        RejectMutation(xml, "<id>quest</id>", "<id><![CDATA[quest]]></id>", "CDATA identifier");
        RejectMutation(xml, "<id>quest</id>", "<id>quest</id><!--extra-->", "extra child");
        RejectMutation(xml, "</state>", "<alert kind=\"CitySiege\" /></state>", "extra alert");
        RejectMutation(xml, "<alert kind=\"TreatyDividend\"><id>div</id></alert>", "", "missing alert");
        string validEdit = Rehash(xml.Replace("<id>quest</id>", "<id>other</id>"));
        Check(LiveSidebarAlertModel.FromXml(validEdit).CachedInput.Ids(SidebarAlertKind.CulturalDelivery)[0] == "other", "valid rehashed edit accepted");
    }

    public static int Main()
    {
        try { TestTransitions(); TestInputs(); TestXml(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED " + ex); }
        Console.WriteLine("passed=" + passed + " failed=" + failed);
        return failed == 0 ? 0 : 1;
    }
}
