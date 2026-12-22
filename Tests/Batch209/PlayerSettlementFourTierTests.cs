using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class PlayerSettlementFourTierTests
{
    private static int passed;
    private static int failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); failed++; Console.WriteLine("FAIL: accepted " + name); }
        catch (ArgumentException) { passed++; }
        catch (FormatException) { passed++; }
        catch (InvalidOperationException) { passed++; }
        catch (System.Xml.XmlException) { passed++; }
    }
    private static SettlementTierMetrics M(int c, int b, decimal f, int p, int u, int s)
    { return new SettlementTierMetrics(c, b, f, p, u, s); }
    private static SettlementTierSnapshot S(string id, int tier, SettlementPeaceSpecialization spec, SettlementTierMetrics m)
    { return new SettlementTierSnapshot(id, tier, spec, m); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</playerSettlementState>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        byte[] digest;
        using (SHA256 sha = SHA256.Create()) digest = sha.ComputeHash(new UTF8Encoding(false, true).GetBytes(payload));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in digest) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return "<playerSettlementState sha256=\"" + hex.ToString() + "\">" + payload + "</playerSettlementState>";
    }
    private static void Mutant(string xml, string from, string to, string name)
    {
        Check(xml.Contains(from), "mutation fixture " + name);
        string altered = Rehash(xml.Replace(from, to));
        Reject(delegate { PlayerSettlementFourTierXml.Deserialize(altered); }, name);
    }
    public static int Main()
    {
        SettlementTierMetrics zero = M(0, 0, 0, 0, 0, 0);
        SettlementTierMetrics two = M(5, 5, 15, 2, 0, 0);
        SettlementTierMetrics three = M(8, 8, 35, 5, 2, 500);
        SettlementTierMetrics four = M(12, 12, 60, 8, 4, 1500);
        Check(zero.QualifiedTier == 1, "tier 1");
        Check(two.QualifiedTier == 2, "tier 2 exact");
        Check(three.QualifiedTier == 3, "tier 3 exact");
        Check(four.QualifiedTier == 4, "tier 4 exact");
        Check(M(4, 5, 15, 2, 0, 0).QualifiedTier == 1, "tier 2 colonists");
        Check(M(5, 4, 15, 2, 0, 0).QualifiedTier == 1, "tier 2 beds");
        Check(M(5, 5, 14.999m, 2, 0, 0).QualifiedTier == 1, "tier 2 food");
        Check(M(5, 5, 15, 1, 0, 0).QualifiedTier == 1, "tier 2 production");
        Check(M(7, 8, 35, 5, 2, 500).QualifiedTier == 2, "tier 3 colonists");
        Check(M(8, 7, 35, 5, 2, 500).QualifiedTier == 2, "tier 3 beds");
        Check(M(8, 8, 34.999m, 5, 2, 500).QualifiedTier == 2, "tier 3 food");
        Check(M(8, 8, 35, 4, 2, 500).QualifiedTier == 2, "tier 3 production");
        Check(M(8, 8, 35, 5, 1, 500).QualifiedTier == 2, "tier 3 culture");
        Check(M(8, 8, 35, 5, 2, 499).QualifiedTier == 2, "tier 3 silver");
        Check(M(11, 12, 60, 8, 4, 1500).QualifiedTier == 3, "tier 4 colonists");
        Check(M(12, 11, 60, 8, 4, 1500).QualifiedTier == 3, "tier 4 beds");
        Check(M(12, 12, 59.999m, 8, 4, 1500).QualifiedTier == 3, "tier 4 food");
        Check(M(12, 12, 60, 7, 4, 1500).QualifiedTier == 3, "tier 4 production");
        Check(M(12, 12, 60, 8, 3, 1500).QualifiedTier == 3, "tier 4 culture");
        Check(M(12, 12, 60, 8, 4, 1499).QualifiedTier == 3, "tier 4 silver");
        Check(M(Int32.MaxValue, Int32.MaxValue, Decimal.MaxValue, Int32.MaxValue, Int32.MaxValue, Int32.MaxValue).QualifiedTier == 4, "maximum metrics");
        Reject(delegate { M(-1, 0, 0, 0, 0, 0); }, "negative colonists");
        Reject(delegate { M(0, -1, 0, 0, 0, 0); }, "negative beds");
        Reject(delegate { M(0, 0, -0.01m, 0, 0, 0); }, "negative food");
        Reject(delegate { M(0, 0, 0, -1, 0, 0); }, "negative production");
        Reject(delegate { M(0, 0, 0, 0, -1, 0); }, "negative culture");
        Reject(delegate { M(0, 0, 0, 0, 0, -1); }, "negative silver");
        SettlementTierSnapshot initial = S("alpha", 1, SettlementPeaceSpecialization.None, zero);
        for (int tier = 1; tier <= 4; tier++)
        {
            SettlementTierSnapshot retained = S("alpha", tier, SettlementPeaceSpecialization.None, zero);
            SettlementTierMetrics[] all = new SettlementTierMetrics[] { zero, two, three, four };
            for (int q = 0; q < all.Length; q++)
            {
                SettlementTierSnapshot next = retained.Evaluate(all[q]);
                Check(next.Tier == Math.Max(tier, q + 1), "promotion " + tier + "/" + q);
                Check(next.MaintenanceWarning == (q + 1 < tier), "warning " + tier + "/" + q);
                Check(next.Id == "alpha" && next.Metrics == all[q] && retained.Metrics == zero, "evaluate immutable " + tier + "/" + q);
            }
        }
        foreach (SettlementPeaceSpecialization spec in Enum.GetValues(typeof(SettlementPeaceSpecialization)))
        {
            for (int tier = 2; tier <= 4; tier++)
            {
                SettlementTierSnapshot original = S("alpha", tier, SettlementPeaceSpecialization.None, zero);
                SettlementTierSnapshot selected = original.SelectSpecialization(spec);
                Check(selected.Specialization == spec && selected.Tier == tier && original.Specialization == SettlementPeaceSpecialization.None, "specialization " + spec + "/" + tier);
                Check(selected.Evaluate(four).Specialization == spec, "specialization retained " + spec + "/" + tier);
            }
        }
        Reject(delegate { initial.SelectSpecialization(SettlementPeaceSpecialization.None); }, "tier 1 selection");
        Reject(delegate { initial.Evaluate(null); }, "null evaluation");
        Reject(delegate { S(null, 1, SettlementPeaceSpecialization.None, zero); }, "null id");
        Reject(delegate { S("", 1, SettlementPeaceSpecialization.None, zero); }, "empty id");
        Reject(delegate { S(" ", 1, SettlementPeaceSpecialization.None, zero); }, "blank id");
        Reject(delegate { S(" a", 1, SettlementPeaceSpecialization.None, zero); }, "untrimmed id");
        Reject(delegate { S(new string('x', 257), 1, SettlementPeaceSpecialization.None, zero); }, "long id");
        Check(S(new string('x', 256), 1, SettlementPeaceSpecialization.None, zero).Id.Length == 256, "maximum id");
        Reject(delegate { S("x\u0001", 1, SettlementPeaceSpecialization.None, zero); }, "invalid XML character");
        Reject(delegate { S("aNO" + "mALy", 1, SettlementPeaceSpecialization.None, zero); }, "unsupported id");
        Reject(delegate { S("a", 0, SettlementPeaceSpecialization.None, zero); }, "tier zero");
        Reject(delegate { S("a", 5, SettlementPeaceSpecialization.None, zero); }, "tier five");
        Reject(delegate { S("a", 1, SettlementPeaceSpecialization.None, null); }, "null metrics");
        Reject(delegate { S("a", 1, (SettlementPeaceSpecialization)99, zero); }, "invalid enum");
        Reject(delegate { S("a", 1, SettlementPeaceSpecialization.Trade, zero); }, "premature specialization");
        Reject(delegate { S("a", 1, SettlementPeaceSpecialization.None, two); }, "inconsistent tier");
        Reject(delegate { new PlayerSettlementFourTierModel(null, null); }, "null list");
        Reject(delegate { new PlayerSettlementFourTierModel(new SettlementTierSnapshot[] { null }, null); }, "null item");
        Reject(delegate { new PlayerSettlementFourTierModel(new SettlementTierSnapshot[] { initial, initial }, null); }, "duplicate id");
        Reject(delegate { new PlayerSettlementFourTierModel(new SettlementTierSnapshot[] { initial }, ""); }, "empty capital");
        Reject(delegate { new PlayerSettlementFourTierModel(new SettlementTierSnapshot[] { initial }, "missing"); }, "unknown capital");
        SettlementTierSnapshot beta = S("beta", 2, SettlementPeaceSpecialization.Trade, two);
        List<SettlementTierSnapshot> input = new List<SettlementTierSnapshot>(new SettlementTierSnapshot[] { beta, initial });
        PlayerSettlementFourTierModel state = new PlayerSettlementFourTierModel(input, "alpha");
        input.Clear();
        Check(state.Settlements.Count == 2 && state.Settlements[0].Id == "alpha" && state.Settlements[1].Id == "beta", "copy and ordinal sort");
        PlayerSettlementFourTierModel moved = state.SetCapital("beta");
        Check(moved.CapitalId == "beta" && state.CapitalId == "alpha", "capital immutable");
        Reject(delegate { state.SetCapital(null); }, "null capital operation");
        Reject(delegate { state.SetCapital("unknown"); }, "unknown capital operation");
        Reject(delegate { state.Replace(null); }, "null replacement");
        Reject(delegate { state.Replace(S("other", 1, SettlementPeaceSpecialization.None, zero)); }, "unknown replacement");
        Reject(delegate { state.Replace(S("beta", 1, SettlementPeaceSpecialization.None, zero)); }, "demotion replacement");
        PlayerSettlementFourTierModel upgraded = state.Replace(initial.Evaluate(four));
        Check(upgraded.Settlements[0].Tier == 4 && state.Settlements[0].Tier == 1 && upgraded.CapitalId == "alpha", "replacement immutable");
        Reject(delegate { PlayerSettlementFourTierXml.Serialize(null); }, "null serialization");
        Reject(delegate { PlayerSettlementFourTierXml.Digest(null); }, "null digest");
        Reject(delegate { PlayerSettlementFourTierXml.Deserialize(null); }, "null XML");
        Reject(delegate { PlayerSettlementFourTierXml.Deserialize(""); }, "empty XML");
        Reject(delegate { PlayerSettlementFourTierXml.Deserialize(new string('x', 4000001)); }, "oversized XML");
        string xml = PlayerSettlementFourTierXml.Serialize(state);
        PlayerSettlementFourTierModel round = PlayerSettlementFourTierXml.Deserialize(xml);
        Check(PlayerSettlementFourTierXml.Serialize(round) == xml, "exact XML round trip");
        Check(round.CapitalId == "alpha" && round.Settlements.Count == 2, "round trip collection");
        Check(round.Settlements[1].Id == "beta" && round.Settlements[1].Tier == 2 && round.Settlements[1].Specialization == SettlementPeaceSpecialization.Trade, "round trip identity");
        SettlementTierMetrics rm = round.Settlements[1].Metrics;
        Check(rm.Colonists == 5 && rm.Beds == 5 && rm.Food == 15 && rm.Production == 2 && rm.Culture == 0 && rm.Silver == 0, "round trip metrics");
        Check(PlayerSettlementFourTierXml.Digest(state) == PlayerSettlementFourTierXml.Digest(round) && PlayerSettlementFourTierXml.Digest(state).Length == 64, "round trip digest");
        PlayerSettlementFourTierModel empty = new PlayerSettlementFourTierModel(new SettlementTierSnapshot[0], null);
        string emptyXml = PlayerSettlementFourTierXml.Serialize(empty);
        Check(PlayerSettlementFourTierXml.Serialize(PlayerSettlementFourTierXml.Deserialize(emptyXml)) == emptyXml, "empty round trip");
        SettlementTierSnapshot special = S("a & <\" world", 4, SettlementPeaceSpecialization.Culture, M(0, 0, 0.125m, 0, 0, 0));
        PlayerSettlementFourTierModel complex = new PlayerSettlementFourTierModel(new SettlementTierSnapshot[] { special }, special.Id);
        string complexXml = PlayerSettlementFourTierXml.Serialize(complex);
        Check(PlayerSettlementFourTierXml.Serialize(PlayerSettlementFourTierXml.Deserialize(complexXml)) == complexXml, "escaped fractional round trip");
        Check(PlayerSettlementFourTierXml.Deserialize(complexXml).Settlements[0].MaintenanceWarning, "warning round trip");
        foreach (SettlementPeaceSpecialization spec in Enum.GetValues(typeof(SettlementPeaceSpecialization)))
        {
            for (int tier = 2; tier <= 4; tier++)
            {
                SettlementTierSnapshot item = S("round", tier, spec, zero);
                string saved = PlayerSettlementFourTierXml.Serialize(new PlayerSettlementFourTierModel(new SettlementTierSnapshot[] { item }, null));
                PlayerSettlementFourTierModel restored = PlayerSettlementFourTierXml.Deserialize(saved);
                Check(PlayerSettlementFourTierXml.Serialize(restored) == saved && restored.CapitalId == null && restored.Settlements[0].Tier == tier && restored.Settlements[0].Specialization == spec, "round trip specialization " + spec + "/" + tier);
            }
        }
        SettlementTierMetrics maximum = M(Int32.MaxValue, Int32.MaxValue, Decimal.MaxValue, Int32.MaxValue, Int32.MaxValue, Int32.MaxValue);
        string maxXml = PlayerSettlementFourTierXml.Serialize(new PlayerSettlementFourTierModel(new SettlementTierSnapshot[] { S("max", 4, SettlementPeaceSpecialization.None, maximum) }, null));
        Check(PlayerSettlementFourTierXml.Serialize(PlayerSettlementFourTierXml.Deserialize(maxXml)) == maxXml, "maximum metrics round trip");
        Reject(delegate { PlayerSettlementFourTierXml.Deserialize(xml.Replace("tier=\"2\"", "tier=\"3\"")); }, "stale digest");
        Mutant(xml, "version=\"1\"", "version=\"2\"", "version");
        Mutant(xml, "version=\"1\"", "version=\"1\" extra=\"x\"", "extra payload attribute");
        Mutant(xml, "tier=\"2\"", "tier=\"02\"", "noncanonical integer");
        Mutant(xml, "food=\"15\"", "food=\"15.0\"", "noncanonical decimal");
        Mutant(xml, "specialization=\"Trade\"", "specialization=\"trade\"", "enum case");
        Mutant(xml, "specialization=\"Trade\"", "specialization=\"99\"", "enum range");
        Mutant(xml, "tier=\"2\"", "tier=\"0\"", "invalid tier");
        Mutant(xml, "colonists=\"5\"", "colonists=\"-1\"", "negative metric");
        Mutant(xml, "id=\"beta\"", "id=\"alpha\"", "duplicate identifier");
        Mutant(xml, "id=\"beta\"", "id=\"ano" + "maly\"", "unsupported identifier");
        Mutant(xml, "capital=\"alpha\"", "capital=\"missing\"", "missing capital");
        Mutant(xml, "silver=\"0\"", "silver=\"0\" extra=\"x\"", "extra item attribute");
        Mutant(xml, "<settlement id=\"beta\"", "<other id=\"beta\"", "element name");
        Mutant(xml, "</settlements>", "<extra /></settlements>", "extra element");
        Mutant(xml, "</settlements>", "<!-- added --></settlements>", "comment element");
        Mutant(xml, "id=\"beta\"", "id=\"\"", "empty id in XML");
        string validChange = Rehash(xml.Replace("capital=\"alpha\"", "capital=\"beta\""));
        Check(PlayerSettlementFourTierXml.Deserialize(validChange).CapitalId == "beta", "digest is not authentication");
        Reject(delegate { PlayerSettlementFourTierXml.Deserialize("<!DOCTYPE playerSettlementState [<!ENTITY x SYSTEM 'file:///C:/Windows/win.ini'>]>" + xml); }, "DTD external entity");
        Reject(delegate { PlayerSettlementFourTierXml.Deserialize("<!DOCTYPE playerSettlementState [<!ENTITY x 'test'>]>" + xml); }, "DTD internal entity");
        Console.WriteLine("Batch 209b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
