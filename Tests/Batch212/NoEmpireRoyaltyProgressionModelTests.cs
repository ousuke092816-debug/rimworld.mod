using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class NoEmpireRoyaltyProgressionModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (System.Xml.XmlException) { Check(true, name); }
    }

    private static List<NoEmpireStanding> Standings()
    {
        List<NoEmpireStanding> result = new List<NoEmpireStanding>();
        foreach (string nation in Nations) result.Add(new NoEmpireStanding(nation, 0));
        return result;
    }

    private static NoEmpireRoyaltyProgressionModel State()
    {
        return new NoEmpireRoyaltyProgressionModel(new string[] { "Royalty", "Biotech" },
            new NoEmpireOffice[] { new NoEmpireOffice("p1", "Starmound", 2, 40) }, Standings());
    }

    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<progression", StringComparison.Ordinal);
        int end = xml.IndexOf("</progression>", StringComparison.Ordinal) + "</progression>".Length;
        string payload = xml.Substring(start, end - start);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return "<snapshot digest=\"" + hex.ToString() + "\">" + payload + "</snapshot>";
    }

    private static void InvalidMutation(string xml, string before, string after, string name)
    {
        Check(xml.Contains(before), "mutation source " + name);
        string changed = Rehash(xml.Replace(before, after));
        Reject(delegate { NoEmpireRoyaltyProgressionXml.Deserialize(changed); }, "rehashed " + name);
    }

    private static void Run()
    {
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> selected = new List<string>();
            for (int i = Dlcs.Length - 1; i >= 0; i--) if ((mask & (1 << i)) != 0) selected.Add(Dlcs[i]);
            NoEmpireRoyaltyProgressionModel m = new NoEmpireRoyaltyProgressionModel(selected, new NoEmpireOffice[0], Standings());
            bool royal = (mask & 1) != 0;
            Check(m.RoyaltyEnabled == royal, "royalty flag " + mask);
            Check(m.IsRouteAvailable(NoEmpireResearchRoute.PublicResearch), "public route " + mask);
            Check(m.IsRouteAvailable(NoEmpireResearchRoute.NationalTraining) == royal, "training route " + mask);
            Check(m.IsRouteAvailable(NoEmpireResearchRoute.RoyaltyPsytech) == royal, "psytech route " + mask);
            int index = 0;
            for (int i = 0; i < Dlcs.Length; i++) if ((mask & (1 << i)) != 0) Check(m.EnabledDlcs[index++] == Dlcs[i], "DLC order");
            string encoded = NoEmpireRoyaltyProgressionXml.Serialize(m);
            Check(NoEmpireRoyaltyProgressionXml.Serialize(NoEmpireRoyaltyProgressionXml.Deserialize(encoded)) == encoded, "subset round trip " + mask);
        }
        foreach (string nation in Nations)
        {
            foreach (int rank in new int[] { 0, 1, 2, 3 })
            {
                foreach (int honor in new int[] { 0, 1000000 })
                {
                    NoEmpireOffice office = new NoEmpireOffice("A_z-9.1", nation, rank, honor);
                    Check(office.Nation == nation && office.Rank == rank && office.Honor == honor && office.PersonId == "A_z-9.1", "office bounds");
                }
            }
            Check(new NoEmpireStanding(nation, -100).Trust == -100, "minimum trust");
            Check(new NoEmpireStanding(nation, 100).Trust == 100, "maximum trust");
        }
        Check(new NoEmpireOffice(new string('a', 128), "Forge", 0, 0).PersonId.Length == 128, "max id");
        List<NoEmpireOffice> many = new List<NoEmpireOffice>();
        for (int i = 0; i < 10000; i++) many.Add(new NoEmpireOffice("p" + i.ToString(CultureInfo.InvariantCulture), "Forge", 0, 0));
        NoEmpireRoyaltyProgressionModel maximum = new NoEmpireRoyaltyProgressionModel(new string[0], many, Standings());
        Check(maximum.Offices.Count == 10000, "maximum office count");
        many.Add(new NoEmpireOffice("overflow", "Forge", 0, 0));
        Check(maximum.Offices.Count == 10000, "input collection copied");
        Reject(delegate { new NoEmpireRoyaltyProgressionModel(new string[0], many, Standings()); }, "too many offices");
        NoEmpireRoyaltyProgressionModel original = State();
        NoEmpireRoyaltyProgressionModel updated = original.WithOffice(new NoEmpireOffice("p1", "Starmound", 3, 1000000));
        Check(original.Offices[0].Rank == 2 && original.Offices[0].Honor == 40, "office immutability");
        Check(updated.Offices.Count == 1 && updated.Offices[0].Rank == 3, "office replacement");
        updated = updated.WithOffice(new NoEmpireOffice("p1", "Forge", 0, 0));
        Check(updated.Offices.Count == 2 && updated.Offices[0].Nation == "Forge", "same person different nation and sorting");
        NoEmpireRoyaltyProgressionModel changed = updated.WithTrust("Starmound", -100);
        Check(updated.Standings[0].Trust == 0 && changed.Standings[0].Trust == -100, "trust immutability");
        Check(changed.Offices[1].Honor == 1000000, "trust independent of honor");
        string xml = NoEmpireRoyaltyProgressionXml.Serialize(original);
        Check(Rehash(xml) == xml, "independent SHA-256 calculation");
        Check(NoEmpireRoyaltyProgressionXml.Serialize(NoEmpireRoyaltyProgressionXml.Deserialize(xml)) == xml, "full round trip");
        string changedXml = NoEmpireRoyaltyProgressionXml.Serialize(changed);
        Check(NoEmpireRoyaltyProgressionXml.Serialize(NoEmpireRoyaltyProgressionXml.Deserialize(changedXml)) == changedXml, "multi office round trip");
        Check(NoEmpireRoyaltyProgressionXml.Digest(original).Length == 64, "SHA-256 length");

        Reject(delegate { new NoEmpireOffice(null, "Forge", 0, 0); }, "null id");
        Reject(delegate { new NoEmpireOffice("", "Forge", 0, 0); }, "empty id");
        Reject(delegate { new NoEmpireOffice(" ", "Forge", 0, 0); }, "blank id");
        Reject(delegate { new NoEmpireOffice(new string('a', 129), "Forge", 0, 0); }, "oversize id");
        Reject(delegate { new NoEmpireOffice("a b", "Forge", 0, 0); }, "invalid id");
        Reject(delegate { new NoEmpireOffice("ano" + "maly", "Forge", 0, 0); }, "excluded id");
        Reject(delegate { new NoEmpireOffice("p", null, 0, 0); }, "null nation");
        Reject(delegate { new NoEmpireOffice("p", "", 0, 0); }, "empty nation");
        Reject(delegate { new NoEmpireOffice("p", "forge", 0, 0); }, "unknown nation");
        Reject(delegate { new NoEmpireOffice("p", "Forge", -1, 0); }, "low rank");
        Reject(delegate { new NoEmpireOffice("p", "Forge", 4, 0); }, "high rank");
        Reject(delegate { new NoEmpireOffice("p", "Forge", 0, -1); }, "low honor");
        Reject(delegate { new NoEmpireOffice("p", "Forge", 0, 1000001); }, "high honor");
        Reject(delegate { new NoEmpireStanding("Forge", -101); }, "low trust");
        Reject(delegate { new NoEmpireStanding("Forge", 101); }, "high trust");
        Reject(delegate { new NoEmpireRoyaltyProgressionModel(null, new NoEmpireOffice[0], Standings()); }, "null dlcs");
        Reject(delegate { new NoEmpireRoyaltyProgressionModel(new string[0], null, Standings()); }, "null offices");
        Reject(delegate { new NoEmpireRoyaltyProgressionModel(new string[0], new NoEmpireOffice[0], null); }, "null standings");
        Reject(delegate { new NoEmpireRoyaltyProgressionModel(new string[] { null }, new NoEmpireOffice[0], Standings()); }, "null dlc");
        Reject(delegate { new NoEmpireRoyaltyProgressionModel(new string[] { "" }, new NoEmpireOffice[0], Standings()); }, "empty dlc");
        Reject(delegate { new NoEmpireRoyaltyProgressionModel(new string[] { "ano" + "maly" }, new NoEmpireOffice[0], Standings()); }, "excluded dlc");
        Reject(delegate { new NoEmpireRoyaltyProgressionModel(new string[] { "Royalty", "Royalty" }, new NoEmpireOffice[0], Standings()); }, "duplicate dlc");
        Reject(delegate { new NoEmpireRoyaltyProgressionModel(new string[0], new NoEmpireOffice[] { null }, Standings()); }, "null office element");
        Reject(delegate { new NoEmpireRoyaltyProgressionModel(new string[0], new NoEmpireOffice[] { original.Offices[0], original.Offices[0] }, Standings()); }, "duplicate office");
        Reject(delegate { new NoEmpireRoyaltyProgressionModel(new string[0], new NoEmpireOffice[0], new NoEmpireStanding[0]); }, "missing standings");
        List<NoEmpireStanding> duplicate = Standings(); duplicate.Add(duplicate[0]);
        Reject(delegate { new NoEmpireRoyaltyProgressionModel(new string[0], new NoEmpireOffice[0], duplicate); }, "duplicate standing");
        List<NoEmpireStanding> nullStanding = Standings(); nullStanding[0] = null;
        Reject(delegate { new NoEmpireRoyaltyProgressionModel(new string[0], new NoEmpireOffice[0], nullStanding); }, "null standing element");
        Reject(delegate { original.WithOffice(null); }, "null replacement");
        Reject(delegate { original.WithTrust("Forge", 101); }, "invalid replacement trust");
        Reject(delegate { original.IsRouteAvailable((NoEmpireResearchRoute)(-1)); }, "invalid route");
        Reject(delegate { NoEmpireRoyaltyProgressionXml.Serialize(null); }, "null serialization");
        Reject(delegate { NoEmpireRoyaltyProgressionXml.Deserialize(null); }, "null XML");
        Reject(delegate { NoEmpireRoyaltyProgressionXml.Deserialize(""); }, "empty XML");
        Reject(delegate { NoEmpireRoyaltyProgressionXml.Deserialize(new string('x', 4000001)); }, "oversize XML");

        InvalidMutation(xml, "version=\"1\"", "version=\"2\"", "version");
        InvalidMutation(xml, "rank=\"2\"", "rank=\"4\"", "rank range");
        InvalidMutation(xml, "honor=\"40\"", "honor=\"1000001\"", "honor range");
        InvalidMutation(xml, "trust=\"0\"", "trust=\"101\"", "trust range");
        InvalidMutation(xml, "rank=\"2\"", "rank=\"02\"", "noncanonical integer");
        InvalidMutation(xml, "person=\"p1\"", "person=\"\"", "empty person");
        InvalidMutation(xml, "name=\"Royalty\"", "name=\"ano" + "maly\"", "excluded DLC");
        InvalidMutation(xml, "name=\"Biotech\"", "name=\"Royalty\"", "duplicate DLC");
        InvalidMutation(xml, "<dlcs>", "<dlcs extra=\"1\">", "extra attribute");
        InvalidMutation(xml, "<offices>", "<offices><unexpected />", "extra child");
        InvalidMutation(xml, "rank=\"2\"", "other=\"2\"", "missing attribute");
        InvalidMutation(xml, "<dlcs>", "<dlcs xmlns=\"urn:wrong\">", "namespace");
        InvalidMutation(xml, "<offices>", "<offices>text", "text content");
        InvalidMutation(xml, "<standing nation=\"Starmound\" trust=\"0\" />", "", "missing standing");
        InvalidMutation(xml, "<office nation=\"Starmound\" person=\"p1\" rank=\"2\" honor=\"40\" />", "<office nation=\"Starmound\" person=\"p1\" rank=\"2\" honor=\"40\" /><office nation=\"Starmound\" person=\"p1\" rank=\"2\" honor=\"40\" />", "duplicate office");
        Reject(delegate { NoEmpireRoyaltyProgressionXml.Deserialize(xml.Replace("honor=\"40\"", "honor=\"41\"")); }, "unrehashed mutation");
        Reject(delegate { NoEmpireRoyaltyProgressionXml.Deserialize("<!DOCTYPE snapshot [<!ENTITY x 'test'>]>" + xml); }, "internal DTD");
        Reject(delegate { NoEmpireRoyaltyProgressionXml.Deserialize("<!DOCTYPE snapshot SYSTEM 'file:///nonexistent'>" + xml); }, "external DTD");
        string validEdit = Rehash(xml.Replace("honor=\"40\"", "honor=\"41\""));
        Check(NoEmpireRoyaltyProgressionXml.Deserialize(validEdit).Offices[0].Honor == 41, "valid rehashed edit is accepted");
    }

    public static int Main()
    {
        try { Run(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch 212b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
