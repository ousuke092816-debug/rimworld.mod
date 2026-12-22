using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class OdysseyRelicExpeditionLootModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] PackNames = { "Royalty", "Ideology", "Biotech", "Odyssey" };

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
        catch (InvalidOperationException) { Check(true, name); }
        catch (NotSupportedException) { Check(true, name); }
        catch (System.IO.InvalidDataException) { Check(true, name); }
        catch (System.Xml.XmlException) { Check(true, name); }
    }

    private static OdysseyLootEntry[] Table()
    {
        return new OdysseyLootEntry[] { new OdysseyLootEntry("Zeta", 3), new OdysseyLootEntry("Alpha", 2), new OdysseyLootEntry("Middle", 1) };
    }

    private static OdysseyRelicExpeditionLootModel Model(string[] packs)
    {
        return new OdysseyRelicExpeditionLootModel(packs, Table(), new OdysseyLootClaim[0]);
    }

    private static string Hash(string value)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
            StringBuilder text = new StringBuilder();
            foreach (byte b in hash) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return text.ToString();
        }
    }

    private static void RejectMutation(string original, string oldValue, string newValue, string name)
    {
        Check(original.Contains(oldValue), "mutation anchor " + name);
        string altered = original.Replace(oldValue, newValue);
        Check(altered != original, "mutation differs " + name);
        Reject(delegate { OdysseyRelicExpeditionLootModel.FromXml(altered, Hash(altered)); }, name);
    }

    private static void TestCombinationsAndDraws()
    {
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> packs = new List<string>();
            for (int bit = 0; bit < 4; bit++) if ((mask & (1 << bit)) != 0) packs.Add(PackNames[bit]);
            OdysseyRelicExpeditionLootModel model = Model(packs.ToArray());
            bool enabled = (mask & 8) != 0;
            Check(model.Enabled == enabled, "pack enabled " + mask);
            Check(model.AvailableWeight == (enabled ? 6 : 0), "pack weight " + mask);
            Check(model.Dlcs.Count == packs.Count, "pack count " + mask);
            string id;
            OdysseyRelicExpeditionLootModel next = model.ScanAndClaim("Site", 0, out id);
            Check(enabled ? id == "Alpha" && next.Claims.Count == 1 : id == null && Object.ReferenceEquals(model, next), "pack scan " + mask);
            string xml = model.ToXml();
            OdysseyRelicExpeditionLootModel read = OdysseyRelicExpeditionLootModel.FromXml(xml, model.Digest());
            Check(read.ToXml() == xml && read.Digest() == model.Digest(), "pack xml " + mask);
        }
        OdysseyRelicExpeditionLootModel start = Model(new string[] { "Odyssey" });
        string[] expected = { "Alpha", "Alpha", "Middle", "Zeta", "Zeta", "Zeta" };
        for (int ticket = 0; ticket < expected.Length; ticket++)
        {
            string reward;
            OdysseyRelicExpeditionLootModel next = start.ScanAndClaim("Site", ticket, out reward);
            Check(reward == expected[ticket], "ticket " + ticket);
            Check(next.AvailableWeight == 6 - (ticket < 2 ? 2 : ticket == 2 ? 1 : 3), "remaining " + ticket);
            Check(start.Claims.Count == 0 && next.Claims.Count == 1, "immutable " + ticket);
        }
        string chosen;
        OdysseyRelicExpeditionLootModel one = start.ScanAndClaim("S1", 0, out chosen);
        Check(chosen == "Alpha" && one.AvailableWeight == 4, "first claim");
        OdysseyRelicExpeditionLootModel two = one.ScanAndClaim("S2", 0, out chosen);
        Check(chosen == "Middle" && two.AvailableWeight == 3, "second claim");
        OdysseyRelicExpeditionLootModel three = two.ScanAndClaim("S3", 2, out chosen);
        Check(chosen == "Zeta" && three.AvailableWeight == 0, "third claim");
        OdysseyRelicExpeditionLootModel exhausted = three.ScanAndClaim("S4", Int32.MaxValue, out chosen);
        Check(Object.ReferenceEquals(exhausted, three) && chosen == null, "exhausted");
        Reject(delegate { string x; three.ScanAndClaim("S1", 0, out x); }, "duplicate site even when exhausted");
        Reject(delegate { string x; one.ScanAndClaim("S1", 0, out x); }, "duplicate site");
        Reject(delegate { string x; start.ScanAndClaim("S", -1, out x); }, "negative ticket");
        Reject(delegate { string x; start.ScanAndClaim("S", 6, out x); }, "ticket upper bound");
        Reject(delegate { string x; one.ScanAndClaim("S2", 4, out x); }, "remaining ticket upper bound");
        OdysseyRelicExpeditionLootModel disabled = two.WithDlcs(new string[0]);
        OdysseyRelicExpeditionLootModel dormant = disabled.ScanAndClaim("S1", Int32.MaxValue, out chosen);
        Check(Object.ReferenceEquals(disabled, dormant) && chosen == null && disabled.Claims.Count == 2, "disabled preserves state");
        Reject(delegate { string x; disabled.ScanAndClaim("S", -1, out x); }, "disabled negative ticket");
        OdysseyRelicExpeditionLootModel restored = disabled.WithDlcs(new string[] { "Odyssey" });
        Check(restored.ToXml() == two.ToXml() && restored.AvailableWeight == 3, "restore preserves history");
        string xmlAll = three.ToXml();
        Check(OdysseyRelicExpeditionLootModel.FromXml(xmlAll, three.Digest()).ToXml() == xmlAll, "claimed xml exact");
        Check(three.Digest() == Hash(xmlAll), "digest independent SHA256");
    }

    private static void TestValidation()
    {
        Check(new OdysseyLootEntry(new string('a', 128), 1).Weight == 1, "id and weight lower boundary");
        Check(new OdysseyLootEntry("a-._9", 1000000).Weight == 1000000, "allowed id and upper weight");
        Reject(delegate { new OdysseyLootEntry(null, 1); }, "null id");
        Reject(delegate { new OdysseyLootEntry("", 1); }, "empty id");
        Reject(delegate { new OdysseyLootEntry(new string('a', 129), 1); }, "long id");
        Reject(delegate { new OdysseyLootEntry("bad id", 1); }, "space id");
        Reject(delegate { new OdysseyLootEntry("bad/id", 1); }, "punctuation id");
        Reject(delegate { new OdysseyLootEntry("preAnOmAlYpost", 1); }, "excluded id");
        Reject(delegate { new OdysseyLootEntry("A", 0); }, "zero weight");
        Reject(delegate { new OdysseyLootEntry("A", -1); }, "negative weight");
        Reject(delegate { new OdysseyLootEntry("A", 1000001); }, "large weight");
        Reject(delegate { new OdysseyLootClaim(null, "A"); }, "null site");
        Reject(delegate { new OdysseyLootClaim("S", ""); }, "empty claim reward");
        Reject(delegate { new OdysseyLootClaim("Anomaly", "A"); }, "excluded site");
        Reject(delegate { new OdysseyRelicExpeditionLootModel(null, Table(), new OdysseyLootClaim[0]); }, "null packs");
        Reject(delegate { new OdysseyRelicExpeditionLootModel(new string[0], null, new OdysseyLootClaim[0]); }, "null table");
        Reject(delegate { new OdysseyRelicExpeditionLootModel(new string[0], Table(), null); }, "null history");
        Reject(delegate { Model(new string[] { null }); }, "null pack");
        Reject(delegate { Model(new string[] { "" }); }, "empty pack");
        Reject(delegate { Model(new string[] { "odyssey" }); }, "unknown pack");
        Reject(delegate { Model(new string[] { "Anomaly" }); }, "excluded pack");
        Reject(delegate { Model(new string[] { "Odyssey", "Odyssey" }); }, "duplicate pack");
        Reject(delegate { new OdysseyRelicExpeditionLootModel(new string[0], new OdysseyLootEntry[0], new OdysseyLootClaim[0]); }, "empty table");
        Reject(delegate { new OdysseyRelicExpeditionLootModel(new string[0], new OdysseyLootEntry[] { null }, new OdysseyLootClaim[0]); }, "null entry");
        Reject(delegate { new OdysseyRelicExpeditionLootModel(new string[0], new OdysseyLootEntry[] { new OdysseyLootEntry("A", 1), new OdysseyLootEntry("A", 2) }, new OdysseyLootClaim[0]); }, "duplicate entry");
        Reject(delegate { new OdysseyRelicExpeditionLootModel(new string[0], Table(), new OdysseyLootClaim[] { null }); }, "null claim");
        Reject(delegate { new OdysseyRelicExpeditionLootModel(new string[0], Table(), new OdysseyLootClaim[] { new OdysseyLootClaim("S", "Missing") }); }, "unknown reward");
        Reject(delegate { new OdysseyRelicExpeditionLootModel(new string[0], Table(), new OdysseyLootClaim[] { new OdysseyLootClaim("S", "Alpha"), new OdysseyLootClaim("S", "Zeta") }); }, "duplicate claim site");
        Reject(delegate { new OdysseyRelicExpeditionLootModel(new string[0], Table(), new OdysseyLootClaim[] { new OdysseyLootClaim("S1", "Alpha"), new OdysseyLootClaim("S2", "Alpha") }); }, "duplicate claim reward");
        Reject(delegate { string x; Model(new string[0]).ScanAndClaim(null, 0, out x); }, "disabled null site");
        Reject(delegate { Model(new string[0]).WithDlcs(null); }, "null replacement packs");
        List<OdysseyLootEntry> large = new List<OdysseyLootEntry>();
        for (int i = 0; i < 2147; i++) large.Add(new OdysseyLootEntry("R" + i.ToString(CultureInfo.InvariantCulture), 1000000));
        large.Add(new OdysseyLootEntry("Last", 483647));
        Check(new OdysseyRelicExpeditionLootModel(new string[] { "Odyssey" }, large, new OdysseyLootClaim[0]).AvailableWeight == Int32.MaxValue, "total max");
        large.Add(new OdysseyLootEntry("Extra", 1));
        Reject(delegate { new OdysseyRelicExpeditionLootModel(new string[0], large, new OdysseyLootClaim[0]); }, "total overflow");
        List<string> mutablePacks = new List<string>(); mutablePacks.Add("Odyssey");
        List<OdysseyLootEntry> mutableTable = new List<OdysseyLootEntry>(Table());
        List<OdysseyLootClaim> mutableClaims = new List<OdysseyLootClaim>();
        OdysseyRelicExpeditionLootModel snapshot = new OdysseyRelicExpeditionLootModel(mutablePacks, mutableTable, mutableClaims);
        mutablePacks.Clear(); mutableTable.Clear(); mutableClaims.Add(new OdysseyLootClaim("S", "Alpha"));
        Check(snapshot.Enabled && snapshot.Entries.Count == 3 && snapshot.Claims.Count == 0, "input collections copied");
        Reject(delegate { ((IList<string>)snapshot.Dlcs).Add("Royalty"); }, "read only collection");
    }

    private static void TestXml()
    {
        OdysseyRelicExpeditionLootModel start = Model(new string[] { "Odyssey", "Biotech" });
        string id;
        OdysseyRelicExpeditionLootModel claimed = start.ScanAndClaim("Site", 0, out id);
        string xml = claimed.ToXml();
        Check(claimed.Digest().Length == 64, "digest length");
        string validChange = xml.Replace("site=\"Site\"", "site=\"Other\"");
        Check(OdysseyRelicExpeditionLootModel.FromXml(validChange, Hash(validChange)).Claims[0].SiteId == "Other", "valid changed data accepted with matching digest");
        string wrongRoot = xml.Replace("<OdysseyLoot", "<Wrong").Replace("</OdysseyLoot>", "</Wrong>");
        Reject(delegate { OdysseyRelicExpeditionLootModel.FromXml(wrongRoot, Hash(wrongRoot)); }, "well formed wrong root");
        string wrongSection = xml.Replace("<Rewards>", "<Unknown>").Replace("</Rewards>", "</Unknown>");
        Reject(delegate { OdysseyRelicExpeditionLootModel.FromXml(wrongSection, Hash(wrongSection)); }, "well formed wrong section");
        Reject(delegate { OdysseyRelicExpeditionLootModel.FromXml(null, claimed.Digest()); }, "xml null");
        Reject(delegate { OdysseyRelicExpeditionLootModel.FromXml("", claimed.Digest()); }, "xml empty");
        Reject(delegate { OdysseyRelicExpeditionLootModel.FromXml(xml, null); }, "digest null");
        Reject(delegate { OdysseyRelicExpeditionLootModel.FromXml(xml, ""); }, "digest empty");
        Reject(delegate { OdysseyRelicExpeditionLootModel.FromXml(xml, new string('g', 64)); }, "digest non hex");
        Reject(delegate { OdysseyRelicExpeditionLootModel.FromXml(xml, new string('A', 64)); }, "digest uppercase");
        Reject(delegate { OdysseyRelicExpeditionLootModel.FromXml(xml, new string('0', 64)); }, "digest mismatch");
        RejectMutation(xml, "version=\"1\"", "version=\"2\"", "version");
        RejectMutation(xml, "version=\"1\"", "version=\"1\" extra=\"x\"", "extra root attribute");
        RejectMutation(xml, "<OdysseyLoot", "<Wrong", "root name");
        RejectMutation(xml, "<Dlcs>", "<Dlcs extra=\"x\">", "section attribute");
        RejectMutation(xml, "<Rewards>", "<Unknown>", "section name");
        RejectMutation(xml, "<Claims>", "<Claims><Unexpected />", "unexpected child");
        RejectMutation(xml, "id=\"Biotech\"", "id=\"Unknown\"", "unknown pack xml");
        RejectMutation(xml, "id=\"Biotech\"", "id=\"Anomaly\"", "excluded pack xml");
        RejectMutation(xml, "<Dlc id=\"Biotech\" />", "<Dlc id=\"Biotech\" /><Dlc id=\"Biotech\" />", "duplicate pack xml");
        RejectMutation(xml, "id=\"Alpha\" weight=\"2\"", "id=\"Alpha\" weight=\"0\"", "zero weight xml");
        RejectMutation(xml, "id=\"Alpha\" weight=\"2\"", "id=\"Alpha\" weight=\"1000001\"", "large weight xml");
        RejectMutation(xml, "id=\"Alpha\" weight=\"2\"", "id=\"Alpha\" weight=\"-1\"", "negative weight xml");
        RejectMutation(xml, "id=\"Alpha\" weight=\"2\"", "id=\"Alpha\"", "missing attribute");
        RejectMutation(xml, "id=\"Alpha\" weight=\"2\"", "id=\"Alpha\" weight=\"2\" extra=\"x\"", "extra reward attribute");
        RejectMutation(xml, "<Reward id=\"Alpha\" weight=\"2\" />", "<Reward id=\"Alpha\" weight=\"2\" /><Reward id=\"Alpha\" weight=\"2\" />", "duplicate reward xml");
        RejectMutation(xml, "reward=\"Alpha\"", "reward=\"Missing\"", "unknown claim xml");
        RejectMutation(xml, "<Claim site=\"Site\" reward=\"Alpha\" />", "<Claim site=\"Site\" reward=\"Alpha\" /><Claim site=\"Other\" reward=\"Alpha\" />", "duplicate claim xml");
        RejectMutation(xml, "<Claims>", "<Claims>text", "text content");
        RejectMutation(xml, "<Claims>", "<Claims><!-- comment -->", "comment content");
        RejectMutation(xml, "<OdysseyLoot", "<!DOCTYPE OdysseyLoot [<!ENTITY injected 'x'>]><OdysseyLoot", "DTD injection");
    }

    public static int Main()
    {
        try { TestCombinationsAndDraws(); TestValidation(); TestXml(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
