using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class WeaponArmorBalanceMatrixTests
{
    private static int passed;
    private static int failed;
    private static readonly string[,] Rows = {
        { "Starmound", "StarmoundHammer", "StarmoundEchoGun", "30", "StarmoundArmor", "StarmoundMantle" },
        { "Irontree", "IrontreeSpear", "IrontreeBlowgun", "22", "IrontreeCoat", "IrontreeHood" },
        { "Forge", "ForgeMaul", "ForgeShotgun", "16", "ForgeArmor", "ForgeMask" },
        { "Whitecrown", "WhitecrownSpear", "WhitecrownBow", "31", "WhitecrownCoat", "WhitecrownHelm" },
        { "Tidering", "TideringHarpoon", "TideringWaterJet", "23", "TideringCoat", "TideringBoots" },
        { "Skymark", "SkymarkSword", "SkymarkRifle", "40", "SkymarkCoat", "SkymarkGoggles" }
    };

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
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + name + " unexpected " + e.GetType().FullName); }
    }
    private static EquipmentBalancePolicy Policy() { return new EquipmentBalancePolicy(10, 30, 10, 10, 100, 2); }
    private static List<EquipmentBalanceItem> Items()
    {
        List<EquipmentBalanceItem> items = new List<EquipmentBalanceItem>();
        for (int i = 0; i < 6; i++)
        {
            string c = Rows[i, 0];
            items.Add(new EquipmentBalanceItem(Rows[i, 1], c, EquipmentBalanceKind.Melee, 10, 0, 0, 0, 100));
            items.Add(new EquipmentBalanceItem(Rows[i, 2], c, EquipmentBalanceKind.Ranged, 10, Decimal.Parse(Rows[i, 3], CultureInfo.InvariantCulture), 0, 0, 100));
            items.Add(new EquipmentBalanceItem(Rows[i, 4], c, EquipmentBalanceKind.Apparel, 0, 0, 10, 10, 100));
            items.Add(new EquipmentBalanceItem(Rows[i, 5], c, EquipmentBalanceKind.Apparel, 0, 0, 10, 10, 100));
        }
        return items;
    }
    private static EquipmentBalanceItem Item(string id, string culture, EquipmentBalanceKind kind, decimal dps, decimal range, decimal cold, decimal heat, decimal cost)
    { return new EquipmentBalanceItem(id, culture, kind, dps, range, cold, heat, cost); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf(" sha256=\"", StringComparison.Ordinal);
        if (start < 0) throw new Exception("Missing digest in fixture");
        int end = xml.IndexOf('"', start + 9);
        string payload = xml.Remove(start, end - start + 1);
        byte[] data;
        using (SHA256 hash = SHA256.Create()) data = hash.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in data) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return payload.Insert(start, " sha256=\"" + hex.ToString() + "\"");
    }
    private static string ReplaceOne(string source, string before, string after)
    {
        int i = source.IndexOf(before, StringComparison.Ordinal);
        if (i < 0) throw new Exception("Fixture token missing: " + before);
        return source.Substring(0, i) + after + source.Substring(i + before.Length);
    }
    private static void RejectMutation(string xml, string before, string after, string name)
    {
        string mutated = Rehash(ReplaceOne(xml, before, after));
        Reject(delegate { WeaponArmorBalanceMatrixModel.Deserialize(mutated); }, name);
    }
    public static int Main()
    {
        try { Run(); }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: unexpected exception " + e); }
        Console.WriteLine("Batch 176b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
    private static void Run()
    {
        List<EquipmentBalanceItem> items = Items();
        WeaponArmorBalanceMatrix matrix = new WeaponArmorBalanceMatrix(items, Policy());
        Check(matrix.Items.Count == 24, "catalogue count");
        Check(matrix.Evaluate().Count == 24, "score count");
        Dictionary<string, EquipmentBalanceScore> scores = new Dictionary<string, EquipmentBalanceScore>();
        foreach (EquipmentBalanceScore score in matrix.Evaluate()) scores.Add(score.Item.Id, score);
        for (int i = 0; i < 6; i++)
        {
            decimal range = Decimal.Parse(Rows[i, 3], CultureInfo.InvariantCulture);
            Check(scores[Rows[i, 1]].Score == 0.5m, Rows[i, 1] + " melee score");
            Check(scores[Rows[i, 2]].Score == (1m + range / 30m) / 4m, Rows[i, 2] + " ranged score");
            Check(scores[Rows[i, 4]].Score == 0.5m && scores[Rows[i, 5]].Score == 0.5m, Rows[i, 0] + " apparel scores");
            Check(scores[Rows[i, 2]].Item.Range == range, Rows[i, 0] + " range");
            Check(!scores[Rows[i, 1]].AbovePeerThreshold && !scores[Rows[i, 2]].AbovePeerThreshold && !scores[Rows[i, 4]].AbovePeerThreshold && !scores[Rows[i, 5]].AbovePeerThreshold, Rows[i, 0] + " no bias");
        }
        items[0] = Item(Rows[0, 1], Rows[0, 0], EquipmentBalanceKind.Melee, 100, 0, 0, 0, 100);
        int flags = 0;
        foreach (EquipmentBalanceScore s in new WeaponArmorBalanceMatrix(items, Policy()).Evaluate())
            if (s.AbovePeerThreshold) { flags++; Check(s.Item.Id == Rows[0, 1], "flag identity"); }
        Check(flags == 1, "one biased item");
        items = Items(); items[0] = Item(Rows[0, 1], Rows[0, 0], EquipmentBalanceKind.Melee, 25, 0, 0, 0, 100);
        foreach (EquipmentBalanceScore s in new WeaponArmorBalanceMatrix(items, Policy()).Evaluate())
            if (s.Item.Id == Rows[0, 1]) Check(!s.AbovePeerThreshold, "bias threshold is exclusive");
        items = Items(); items[1] = Item(Rows[0, 2], Rows[0, 0], EquipmentBalanceKind.Ranged, 1000, 30, 0, 0, 100);
        flags = 0;
        foreach (EquipmentBalanceScore s in new WeaponArmorBalanceMatrix(items, Policy()).Evaluate())
            if (s.AbovePeerThreshold) { flags++; Check(s.Item.Id == Rows[0, 2], "ranged flag identity"); }
        Check(flags == 1, "one biased ranged item");
        items = Items(); items[2] = Item(Rows[0, 4], Rows[0, 0], EquipmentBalanceKind.Apparel, 0, 0, 1000, 1000, 100);
        flags = 0;
        foreach (EquipmentBalanceScore s in new WeaponArmorBalanceMatrix(items, Policy()).Evaluate())
            if (s.AbovePeerThreshold) { flags++; Check(s.Item.Id == Rows[0, 4], "apparel flag identity"); }
        Check(flags == 1, "one biased apparel item");
        items = Items(); items.Reverse();
        Check(new WeaponArmorBalanceMatrix(items, Policy()).ToXml() == matrix.ToXml(), "order independent serialization");
        Check(Item("x", "Forge", EquipmentBalanceKind.Melee, 0.001m, 0, 0, 0, 0.001m).Dps == 0.001m, "positive minimum");
        Check(Item("x", "Forge", EquipmentBalanceKind.Ranged, 10000, 10000, 0, 0, 1000000).Cost == 1000000, "weapon maxima");
        Check(Item("x", "Forge", EquipmentBalanceKind.Apparel, 0, 0, 0, 10000, 1).Heat == 10000, "apparel boundaries");
        Check(new EquipmentBalancePolicy(0.001m, 1000000, 1, 1, 1, 100).BiasRatio == 100, "policy boundaries");
        Reject(delegate { Item(null, "Forge", EquipmentBalanceKind.Melee, 1, 0, 0, 0, 1); }, "null id");
        Reject(delegate { Item("", "Forge", EquipmentBalanceKind.Melee, 1, 0, 0, 0, 1); }, "empty id");
        Reject(delegate { Item(" x", "Forge", EquipmentBalanceKind.Melee, 1, 0, 0, 0, 1); }, "whitespace id");
        Reject(delegate { Item(new string('x', 129), "Forge", EquipmentBalanceKind.Melee, 1, 0, 0, 0, 1); }, "long id");
        Reject(delegate { Item("x", null, EquipmentBalanceKind.Melee, 1, 0, 0, 0, 1); }, "null culture");
        Reject(delegate { Item("x", "", EquipmentBalanceKind.Melee, 1, 0, 0, 0, 1); }, "empty culture");
        string excluded = "Ano" + "maly";
        Reject(delegate { Item(excluded, "Forge", EquipmentBalanceKind.Melee, 1, 0, 0, 0, 1); }, "excluded id");
        Reject(delegate { Item("x", excluded.ToLowerInvariant(), EquipmentBalanceKind.Melee, 1, 0, 0, 0, 1); }, "excluded culture case insensitive");
        Reject(delegate { Item("x", "Forge", (EquipmentBalanceKind)3, 1, 0, 0, 0, 1); }, "invalid kind");
        Reject(delegate { Item("x", "Forge", EquipmentBalanceKind.Melee, -1, 0, 0, 0, 1); }, "negative dps");
        Reject(delegate { Item("x", "Forge", EquipmentBalanceKind.Melee, 10001, 0, 0, 0, 1); }, "excess dps");
        Reject(delegate { Item("x", "Forge", EquipmentBalanceKind.Ranged, 1, 10001, 0, 0, 1); }, "excess range");
        Reject(delegate { Item("x", "Forge", EquipmentBalanceKind.Apparel, 0, 0, -1, 0, 1); }, "negative cold");
        Reject(delegate { Item("x", "Forge", EquipmentBalanceKind.Apparel, 0, 0, 0, 10001, 1); }, "excess heat");
        Reject(delegate { Item("x", "Forge", EquipmentBalanceKind.Melee, 1, 0, 0, 0, 0); }, "zero cost");
        Reject(delegate { Item("x", "Forge", EquipmentBalanceKind.Melee, 1, 0, 0, 0, 1000001); }, "excess cost");
        Reject(delegate { Item("x", "Forge", EquipmentBalanceKind.Melee, 0, 0, 0, 0, 1); }, "weapon zero dps");
        Reject(delegate { Item("x", "Forge", EquipmentBalanceKind.Melee, 1, 1, 0, 0, 1); }, "melee range");
        Reject(delegate { Item("x", "Forge", EquipmentBalanceKind.Ranged, 1, 0, 0, 0, 1); }, "ranged zero range");
        Reject(delegate { Item("x", "Forge", EquipmentBalanceKind.Ranged, 1, 1, 1, 0, 1); }, "weapon insulation");
        Reject(delegate { Item("x", "Forge", EquipmentBalanceKind.Apparel, 1, 0, 0, 0, 1); }, "apparel dps");
        Reject(delegate { Item("x", "Forge", EquipmentBalanceKind.Apparel, 0, 1, 0, 0, 1); }, "apparel range");
        for (int n = 0; n < 5; n++)
        {
            decimal[] v = { 1, 1, 1, 1, 1 }; v[n] = 0.0009m;
            Reject(delegate { new EquipmentBalancePolicy(v[0], v[1], v[2], v[3], v[4], 2); }, "scale below " + n);
            v[n] = 1000001;
            Reject(delegate { new EquipmentBalancePolicy(v[0], v[1], v[2], v[3], v[4], 2); }, "scale above " + n);
        }
        Reject(delegate { new EquipmentBalancePolicy(1, 1, 1, 1, 1, 1); }, "bias lower bound exclusive");
        Reject(delegate { new EquipmentBalancePolicy(1, 1, 1, 1, 1, 100.001m); }, "bias upper bound");
        Reject(delegate { new WeaponArmorBalanceMatrix(null, Policy()); }, "null source");
        Reject(delegate { new WeaponArmorBalanceMatrix(Items(), null); }, "null policy");
        Reject(delegate { new WeaponArmorBalanceMatrix(new List<EquipmentBalanceItem>(), Policy()); }, "empty catalogue");
        List<EquipmentBalanceItem> bad = Items(); bad[0] = null;
        Reject(delegate { new WeaponArmorBalanceMatrix(bad, Policy()); }, "null member");
        bad = Items(); bad[0] = bad[1];
        Reject(delegate { new WeaponArmorBalanceMatrix(bad, Policy()); }, "duplicate member");
        bad = Items(); bad.Add(bad[0]);
        Reject(delegate { new WeaponArmorBalanceMatrix(bad, Policy()); }, "too many");
        bad = Items(); bad.RemoveAt(0);
        Reject(delegate { new WeaponArmorBalanceMatrix(bad, Policy()); }, "too few");
        bad = Items(); bad[0] = Item(Rows[0, 1], "Forge", EquipmentBalanceKind.Melee, 1, 0, 0, 0, 1);
        Reject(delegate { new WeaponArmorBalanceMatrix(bad, Policy()); }, "catalogue culture");
        bad = Items(); bad[0] = Item("Unknown", Rows[0, 0], EquipmentBalanceKind.Melee, 1, 0, 0, 0, 1);
        Reject(delegate { new WeaponArmorBalanceMatrix(bad, Policy()); }, "unknown catalogue id");
        for (int i = 0; i < 6; i++)
        {
            bad = Items(); bad[i * 4 + 1] = Item(Rows[i, 2], Rows[i, 0], EquipmentBalanceKind.Ranged, 1, 1, 0, 0, 1);
            Reject(delegate { new WeaponArmorBalanceMatrix(bad, Policy()); }, "catalogue range " + i);
        }
        string xml = matrix.ToXml();
        Check(matrix.Digest.Length == 64, "digest length");
        Check(WeaponArmorBalanceMatrixModel.Deserialize(xml).ToXml() == xml, "exact XML round trip");
        Check(Rehash(xml) == xml, "independent digest recomputation");
        string validChange = Rehash(ReplaceOne(xml, "dps=\"10\"", "dps=\"11\""));
        Check(WeaponArmorBalanceMatrixModel.Deserialize(validChange).ToXml() == validChange, "valid rehashed edit accepted");
        Reject(delegate { WeaponArmorBalanceMatrixModel.Deserialize(null); }, "null xml");
        Reject(delegate { WeaponArmorBalanceMatrixModel.Deserialize(""); }, "empty xml");
        Reject(delegate { WeaponArmorBalanceMatrixModel.Deserialize(new string('x', 100001)); }, "oversized xml");
        Reject(delegate { WeaponArmorBalanceMatrixModel.Deserialize(ReplaceOne(xml, "dps=\"10\"", "dps=\"11\"")); }, "stale digest");
        Reject(delegate { WeaponArmorBalanceMatrixModel.Deserialize("<!DOCTYPE equipmentBalance [<!ENTITY injected 'x'>]>" + xml); }, "DTD injection");
        RejectMutation(xml, "version=\"1\"", "version=\"2\"", "version mutation");
        RejectMutation(xml, "version=\"1\"", "version=\"1\" extra=\"x\"", "root extra attribute");
        RejectMutation(xml, "<policy ", "<policy extra=\"x\" ", "policy extra attribute");
        RejectMutation(xml, "dpsScale=\"10\"", "dpsScale=\"0\"", "invalid policy scale");
        RejectMutation(xml, "biasRatio=\"2\"", "biasRatio=\"1\"", "invalid ratio");
        RejectMutation(xml, "dpsScale=\"10\"", "dpsScale=\"10.0\"", "noncanonical number");
        RejectMutation(xml, "<policy ", "<policies ", "policy element name");
        RejectMutation(xml, "<item ", "<item extra=\"x\" ", "item extra attribute");
        RejectMutation(xml, "kind=\"Apparel\"", "kind=\"apparel\"", "kind case");
        RejectMutation(xml, "kind=\"Apparel\"", "kind=\"99\"", "kind number");
        RejectMutation(xml, "culture=\"Forge\"", "culture=\"Starmound\"", "culture mismatch");
        RejectMutation(xml, "id=\"ForgeArmor\"", "id=\"ForgeMask\"", "duplicate XML id");
        RejectMutation(xml, "id=\"ForgeArmor\"", "id=\"" + excluded + "\"", "excluded XML id");
        RejectMutation(xml, "range=\"16\"", "range=\"17\"", "wrong catalogue range");
        RejectMutation(xml, "cost=\"100\"", "cost=\"0\"", "zero XML cost");
        RejectMutation(xml, "cost=\"100\" />", "cost=\"100\">text</item>", "unexpected element content");
        RejectMutation(xml, "<item ", "<unexpected ", "item element name");
        RejectMutation(xml, "</equipmentBalance>", "<extra /></equipmentBalance>", "extra child element");
        RejectMutation(xml, "</equipmentBalance>", "<!--x--></equipmentBalance>", "comment child");
    }
}
