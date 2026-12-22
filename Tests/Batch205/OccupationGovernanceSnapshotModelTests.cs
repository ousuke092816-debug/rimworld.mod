using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

internal static class OccupationGovernanceSnapshotModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Nations = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
    private static readonly OccupationGovernancePolicy[] Policies = { OccupationGovernancePolicy.LocalAutonomy, OccupationGovernancePolicy.JointAdmin, OccupationGovernancePolicy.DirectRule };

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " accepted"); }
        catch (T) { Check(true, name); }
        catch (Exception ex) { Check(false, name + " unexpected " + ex.GetType().Name); }
    }

    private static OccupiedCitySnapshot City(string id, OccupationGovernancePolicy policy, int damage, int unrest)
    {
        return new OccupiedCitySnapshot(id, "forge", "forge", "player", policy, damage, unrest);
    }

    private static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</occupation>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        string digest;
        using (SHA256 sha = SHA256.Create())
            digest = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
        int hashStart = xml.IndexOf("sha256=\"", StringComparison.Ordinal) + 8;
        return xml.Substring(0, hashStart) + digest + xml.Substring(hashStart + 64);
    }

    private static void InvalidXml(string xml, string name)
    {
        string rehashed = Rehash(xml);
        Reject<Exception>(delegate { OccupationGovernanceXml.Deserialize(rehashed); }, name);
    }

    private static void ValidCases()
    {
        int[] bases = { 80, 130, 190 };
        int[] guards = { 20, 35, 65 };
        int[] net = { 60, 95, 125 };
        for (int p = 0; p < Policies.Length; p++)
        {
            OccupiedCitySnapshot city = City("city", Policies[p], 0, 0);
            OccupationTaxBreakdown tax = city.CalculateTax();
            Check(tax.BaseGross == bases[p] && tax.OperatingPercent == 100 && tax.EffectiveGross == bases[p], "tax base " + p);
            Check(tax.GarrisonCost == guards[p] && tax.ReconstructionCost == 0 && tax.NetTax == net[p], "tax costs " + p);
            tax = City("city", Policies[p], 100, 100).CalculateTax();
            Check(tax.OperatingPercent == 15 && tax.NetTax == 0 && tax.GarrisonCost == guards[p] + 25, "tax floor " + p);
            Check(city.UnrestReasons().Contains((OccupationUnrestReason)(p == 0 ? 4 : p == 1 ? 3 : 1)), "policy reason " + p);
            Check(city.UnrestReasons().Contains(OccupationUnrestReason.HeavyTaxAndGarrison) == (p == 2), "garrison reason " + p);
            foreach (string culture in Nations)
                foreach (string origin in Nations)
                    for (int m = 0; m <= Nations.Length; m++)
                    {
                        string manager = m == Nations.Length ? "player" : Nations[m];
                        OccupiedCitySnapshot item = new OccupiedCitySnapshot("x", culture, origin, manager, Policies[p], 25, 65);
                        Check(item.OriginalCulture == culture && item.OriginalNation == origin && item.ManagingNation == manager && item.Policy == Policies[p], "field preservation");
                        Check(item.Returned == (origin == manager), "returned");
                        IList<OccupationUnrestReason> reasons = item.UnrestReasons();
                        Check(item.Returned ? reasons.Count == 0 : reasons.Contains(OccupationUnrestReason.RemainingDamage) && reasons.Contains(OccupationUnrestReason.RebellionSigns), "reasons");
                        OccupiedCitySnapshot transfer = item.TransferTo(origin);
                        Check(transfer.Returned && transfer.OriginalCulture == culture && transfer.Policy == Policies[p] && transfer.DamagePercent == 25 && transfer.UnrestPercent == 65 && item.ManagingNation == manager, "transfer immutable");
                        OccupiedCitySnapshot changed = item.WithPolicy(Policies[(p + 1) % 3]);
                        Check(changed.Policy == Policies[(p + 1) % 3] && item.Policy == Policies[p] && changed.OriginalCulture == culture && changed.ManagingNation == manager, "policy immutable");
                        string xml = OccupationGovernanceXml.Serialize(new OccupationGovernanceSnapshot(new OccupiedCitySnapshot[] { item }));
                        OccupiedCitySnapshot decoded = OccupationGovernanceXml.Deserialize(xml).Cities[0];
                        Check(decoded.CityId == item.CityId && decoded.OriginalCulture == culture && decoded.OriginalNation == origin && decoded.ManagingNation == manager && decoded.Policy == Policies[p] && decoded.DamagePercent == 25 && decoded.UnrestPercent == 65, "all combinations xml fields");
                        Check(xml == OccupationGovernanceXml.Serialize(new OccupationGovernanceSnapshot(new OccupiedCitySnapshot[] { decoded })), "all combinations xml exact");
                    }
        }
        OccupiedCitySnapshot sample = City("sample", Policies[1], 30, 65);
        OccupationTaxBreakdown t = sample.CalculateTax();
        Check(t.EffectiveGross == 91 && t.GarrisonCost == 51 && t.ReconstructionCost == 15 && t.NetTax == 25, "worked example");
        Check(!City("x", Policies[0], 24, 64).UnrestReasons().Contains(OccupationUnrestReason.RemainingDamage), "damage below threshold");
        Check(!City("x", Policies[0], 24, 64).UnrestReasons().Contains(OccupationUnrestReason.RebellionSigns), "unrest below threshold");
        Check(City("x", Policies[0], 25, 65).UnrestReasons().Contains(OccupationUnrestReason.RemainingDamage), "damage threshold");
        Check(City("x", Policies[0], 25, 65).UnrestReasons().Contains(OccupationUnrestReason.RebellionSigns), "unrest threshold");
        Check(City("x", Policies[0], 85, 0).CalculateTax().OperatingPercent == 15 && City("x", Policies[0], 84, 0).CalculateTax().OperatingPercent == 16, "operating floor boundary");
        Check(City("x", Policies[1], 1, 3).CalculateTax().ReconstructionCost == 0 && City("x", Policies[1], 3, 4).CalculateTax().ReconstructionCost == 2, "round to even and guard step");
    }

    private static void Inputs()
    {
        OccupiedCitySnapshot valid = City("x", Policies[0], 0, 0);
        string excluded = "Ano" + "maly";
        string[] invalidIds = { "", " ", "x y", "x/1", "é", new string('a', 129), excluded, "xx" + excluded.ToLowerInvariant() + "yy" };
        Reject<ArgumentNullException>(delegate { City(null, Policies[0], 0, 0); }, "null id");
        foreach (string id in invalidIds) Reject<ArgumentException>(delegate { City(id, Policies[0], 0, 0); }, "bad id");
        Check(City(new string('a', 128), Policies[0], 0, 0).CityId.Length == 128, "id length boundary");
        Check(City("A-z_0.9", Policies[0], 100, 100).DamagePercent == 100, "allowed id characters");
        foreach (string bad in new string[] { null, "", "player", "Forge", "unknown", excluded })
        {
            Reject<ArgumentException>(delegate { new OccupiedCitySnapshot("x", bad, "forge", "player", Policies[0], 0, 0); }, "bad culture");
            Reject<ArgumentException>(delegate { new OccupiedCitySnapshot("x", "forge", bad, "player", Policies[0], 0, 0); }, "bad origin");
        }
        foreach (string bad in new string[] { null, "", "unknown", excluded })
            Reject<ArgumentException>(delegate { valid.TransferTo(bad); }, "bad manager");
        Reject<ArgumentOutOfRangeException>(delegate { valid.WithPolicy((OccupationGovernancePolicy)(-1)); }, "bad policy low");
        Reject<ArgumentOutOfRangeException>(delegate { valid.WithPolicy((OccupationGovernancePolicy)3); }, "bad policy high");
        foreach (int n in new int[] { -1, 101, Int32.MinValue, Int32.MaxValue })
        {
            Reject<ArgumentOutOfRangeException>(delegate { City("x", Policies[0], n, 0); }, "bad damage");
            Reject<ArgumentOutOfRangeException>(delegate { City("x", Policies[0], 0, n); }, "bad unrest");
        }
        Reject<ArgumentNullException>(delegate { new OccupationGovernanceSnapshot(null); }, "null collection");
        Reject<ArgumentException>(delegate { new OccupationGovernanceSnapshot(new OccupiedCitySnapshot[] { valid, null }); }, "null city");
        Reject<ArgumentException>(delegate { new OccupationGovernanceSnapshot(new OccupiedCitySnapshot[] { valid, City("X", Policies[0], 0, 0) }); }, "duplicate case insensitive");
        List<OccupiedCitySnapshot> many = new List<OccupiedCitySnapshot>();
        for (int i = 0; i < 10000; i++) many.Add(City("c" + i, Policies[0], 0, 0));
        OccupationGovernanceSnapshot full = new OccupationGovernanceSnapshot(many);
        Check(full.Cities.Count == 10000, "maximum cities");
        many.Add(City("extra", Policies[0], 0, 0));
        Check(full.Cities.Count == 10000, "snapshot copies input");
        Reject<ArgumentException>(delegate { new OccupationGovernanceSnapshot(many); }, "too many cities");
        Reject<NotSupportedException>(delegate { full.Cities.Clear(); }, "snapshot read only");
        Reject<NotSupportedException>(delegate { valid.UnrestReasons().Clear(); }, "reasons read only");
        Reject<ArgumentNullException>(delegate { OccupationGovernanceXml.Serialize(null); }, "serialize null");
        Reject<ArgumentNullException>(delegate { OccupationGovernanceXml.Digest(null); }, "digest null");
        Reject<ArgumentNullException>(delegate { OccupationGovernanceXml.Deserialize(null); }, "deserialize null");
        Reject<ArgumentException>(delegate { OccupationGovernanceXml.Deserialize(""); }, "deserialize empty");
        Reject<ArgumentException>(delegate { OccupationGovernanceXml.Deserialize(new string('x', 5000001)); }, "xml length");
    }

    private static void XmlCases()
    {
        OccupiedCitySnapshot a = City("a", Policies[1], 30, 65);
        OccupiedCitySnapshot b = new OccupiedCitySnapshot("b", "skymark", "irontree", "starmound", Policies[2], 100, 0);
        OccupationGovernanceSnapshot snapshot = new OccupationGovernanceSnapshot(new OccupiedCitySnapshot[] { b, a });
        string xml = OccupationGovernanceXml.Serialize(snapshot);
        Check(Rehash(xml) == xml, "independently computed digest");
        OccupationGovernanceSnapshot parsed = OccupationGovernanceXml.Deserialize(xml);
        Check(xml == OccupationGovernanceXml.Serialize(parsed), "exact xml roundtrip");
        Check(OccupationGovernanceXml.Digest(snapshot) == OccupationGovernanceXml.Digest(parsed), "digest roundtrip");
        Check(parsed.Cities.Count == 2 && parsed.Cities[0].CityId == "a" && parsed.Cities[1].CityId == "b", "sorted cities");
        Check(parsed.Cities[0].OriginalCulture == "forge" && parsed.Cities[0].OriginalNation == "forge" && parsed.Cities[0].ManagingNation == "player" && parsed.Cities[0].Policy == Policies[1] && parsed.Cities[0].DamagePercent == 30 && parsed.Cities[0].UnrestPercent == 65, "first fields");
        Check(parsed.Cities[1].OriginalCulture == "skymark" && parsed.Cities[1].OriginalNation == "irontree" && parsed.Cities[1].ManagingNation == "starmound" && parsed.Cities[1].Policy == Policies[2] && parsed.Cities[1].DamagePercent == 100 && parsed.Cities[1].UnrestPercent == 0, "second fields");
        Check(xml == OccupationGovernanceXml.Serialize(new OccupationGovernanceSnapshot(new OccupiedCitySnapshot[] { a, b })), "deterministic ordering");
        string empty = OccupationGovernanceXml.Serialize(new OccupationGovernanceSnapshot(new OccupiedCitySnapshot[0]));
        Check(empty == OccupationGovernanceXml.Serialize(OccupationGovernanceXml.Deserialize(empty)), "empty snapshot roundtrip");
        Reject<Exception>(delegate { OccupationGovernanceXml.Deserialize(xml.Replace("damage=\"30\"", "damage=\"31\"")); }, "stale digest");
        string validEdit = Rehash(xml.Replace("damage=\"30\"", "damage=\"31\""));
        Check(OccupationGovernanceXml.Deserialize(validEdit).Cities[0].DamagePercent == 31, "unkeyed digest accepts valid edit");
        string[] mutations = {
            xml.Replace("id=\"a\"", "id=\"\""),
            xml.Replace("id=\"a\"", "id=\"b\""),
            xml.Replace("id=\"a\"", "id=\"Ano" + "maly\""),
            xml.Replace("culture=\"forge\"", "culture=\"player\""),
            xml.Replace("originalNation=\"forge\"", "originalNation=\"unknown\""),
            xml.Replace("manager=\"player\"", "manager=\"Ano" + "maly\""),
            xml.Replace("policy=\"JointAdmin\"", "policy=\"0\""),
            xml.Replace("policy=\"JointAdmin\"", "policy=\"jointadmin\""),
            xml.Replace("damage=\"30\"", "damage=\"101\""),
            xml.Replace("damage=\"30\"", "damage=\"-1\""),
            xml.Replace("damage=\"30\"", "damage=\"030\""),
            xml.Replace("unrest=\"65\"", "unrest=\"101\""),
            xml.Replace("unrest=\"65\"", "unrest=\" 65\""),
            xml.Replace(" id=\"a\"", ""),
            xml.Replace("<city id=\"a\"", "<city extra=\"1\" id=\"a\""),
            xml.Replace("<cities>", "<cities extra=\"1\">"),
            xml.Replace("<city id=\"a\"", "<town id=\"a\""),
            xml.Replace("<cities>", "<cities><unexpected />"),
            xml.Replace("<cities>", "<cities>text"),
            xml.Replace("<cities>", "<cities><!-- comment -->"),
            xml.Replace("unrest=\"65\" />", "unrest=\"65\"><child /></city>"),
            xml.Replace("<cities>", "<cities xmlns=\"urn:other\">"),
            xml.Replace("version=\"1\"", "version=\"2\""),
            xml.Replace("<occupation version", "<occupation extra=\"1\" version")
        };
        for (int i = 0; i < mutations.Length; i++)
        {
            Check(mutations[i] != xml, "mutation applied " + i);
            InvalidXml(mutations[i], "rehashed invalid mutation " + i);
        }
        Reject<XmlException>(delegate { OccupationGovernanceXml.Deserialize("<!DOCTYPE occupation [<!ENTITY x 'x'>]>" + xml); }, "internal dtd");
        Reject<XmlException>(delegate { OccupationGovernanceXml.Deserialize("<!DOCTYPE occupation SYSTEM 'file:///does-not-exist'>" + xml); }, "external dtd");
    }

    public static int Main()
    {
        try { ValidCases(); Inputs(); XmlCases(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Occupation governance: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
