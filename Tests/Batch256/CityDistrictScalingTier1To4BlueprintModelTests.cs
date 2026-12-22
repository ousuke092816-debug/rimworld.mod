using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

internal static class CityDistrictScalingTier1To4BlueprintModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Names = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool condition, string message)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + message); }
    }

    private static void Reject<T>(Action action, string message) where T : Exception
    {
        try { action(); Check(false, message + " (no exception)"); }
        catch (T) { Check(true, message); }
        catch (Exception ex) { Check(false, message + " (" + ex.GetType().Name + ")"); }
    }

    private static string Digest(string canonical)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(canonical));
            StringBuilder result = new StringBuilder();
            foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return result.ToString();
        }
    }

    private static string Signed(string tier, string schema, string children)
    {
        string attributes = " schemaVersion=\"" + schema + "\" tier=\"" + tier + "\"";
        string tail = children.Length == 0 ? " />" : ">" + children + "</CityDistrictBlueprint>";
        string canonical = "<CityDistrictBlueprint" + attributes + tail;
        return "<CityDistrictBlueprint" + attributes + " digest=\"" + Digest(canonical) + "\"" + tail;
    }

    private static void NormalCases()
    {
        int[] buildings = { 4, 6, 10, 13 };
        int[] merchants = { 1, 1, 1, 2 };
        int[] npcs = { 2, 4, 5, 7 };
        for (int tier = 1; tier <= 4; tier++)
        {
            for (int mask = 0; mask < 16; mask++)
            {
                List<string> input = new List<string>();
                List<string> expected = new List<string>();
                string children = "";
                for (int i = 0; i < 4; i++)
                    if ((mask & (1 << i)) != 0) { expected.Add(Names[i]); children += "<Dlc name=\"" + Names[i] + "\" />"; }
                for (int i = 3; i >= 0; i--)
                    if ((mask & (1 << i)) != 0) input.Add(Names[i]);
                CityDistrictScalingTier1To4BlueprintModel model = new CityDistrictScalingTier1To4BlueprintModel(tier, input);
                string label = "tier=" + tier + " mask=" + mask;
                Check(model.Tier == tier, label + " tier");
                Check(model.MapSize == 55 + 10 * tier && model.MapWidth == model.MapSize && model.MapHeight == model.MapSize, label + " map");
                Check(model.BuildingCount == buildings[tier - 1], label + " buildings");
                Check(model.MerchantCount == merchants[tier - 1], label + " merchants");
                Check(model.GuardCount == tier && model.NpcCount == npcs[tier - 1], label + " population");
                Check(String.Join(",", model.Dlcs) == String.Join(",", expected.ToArray()), label + " DLC order");
                string xml = Signed(tier.ToString(CultureInfo.InvariantCulture), "9", children);
                Check(model.ToXml() == xml, label + " exact XML and independently computed digest");
                CityDistrictScalingTier1To4BlueprintModel copy = CityDistrictScalingTier1To4BlueprintModel.FromXml(xml);
                Check(copy.ToXml() == xml && copy.Digest == model.Digest && copy.Tier == model.Tier && String.Join(",", copy.Dlcs) == String.Join(",", model.Dlcs), label + " round trip");
                input.Clear();
                Check(String.Join(",", model.Dlcs) == String.Join(",", expected.ToArray()), label + " defensive copy");
            }
        }
    }

    private static void InvalidCases()
    {
        foreach (int tier in new int[] { Int32.MinValue, -1, 0, 5, Int32.MaxValue })
            Reject<ArgumentOutOfRangeException>(delegate { new CityDistrictScalingTier1To4BlueprintModel(tier, new string[0]); }, "invalid tier " + tier);
        Reject<ArgumentNullException>(delegate { new CityDistrictScalingTier1To4BlueprintModel(1, null); }, "null list");
        foreach (string name in new string[] { null, "", " ", "Anomaly", "royalty", "Royalty ", "Unknown" })
            Reject<ArgumentException>(delegate { new CityDistrictScalingTier1To4BlueprintModel(1, new string[] { name }); }, "invalid DLC " + name);
        Reject<ArgumentException>(delegate { new CityDistrictScalingTier1To4BlueprintModel(1, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        CityDistrictScalingTier1To4BlueprintModel immutable = new CityDistrictScalingTier1To4BlueprintModel(1, new string[] { "Royalty" });
        Reject<NotSupportedException>(delegate { ((IList<string>)immutable.Dlcs).Add("Ideology"); }, "read-only DLC list");
        Reject<ArgumentException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(null); }, "null XML");
        Reject<ArgumentException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(""); }, "empty XML");
        string valid = Signed("1", "9", "<Dlc name=\"Royalty\" />");
        Reject<FormatException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(valid.Replace("tier=\"1\"", "tier=\"2\"")); }, "tampered tier");
        Reject<FormatException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(valid.Replace("Royalty", "Biotech")); }, "tampered DLC");
        Reject<FormatException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(valid.Replace("digest=\"", "digest=\"0")); }, "tampered digest");
        Reject<ArgumentOutOfRangeException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(Signed("5", "9", "")); }, "recomputed digest, invalid tier");
        Reject<ArgumentException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(Signed("1", "9", "<Dlc name=\"Anomaly\" />")); }, "recomputed digest, excluded DLC");
        Reject<ArgumentException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(Signed("1", "9", "<Dlc name=\"Royalty\" /><Dlc name=\"Royalty\" />")); }, "recomputed digest, duplicate DLC");
        Reject<FormatException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(Signed("1", "8", "")); }, "recomputed digest, invalid schema");
        foreach (string tier in new string[] { "01", "+1", " 1", "1 ", "-1", "2147483648", "x" })
            Reject<FormatException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(Signed(tier, "9", "")); }, "invalid XML tier " + tier);
        Reject<FormatException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(valid.Replace("CityDistrictBlueprint", "Other")); }, "wrong root");
        Reject<FormatException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(valid.Replace("schemaVersion=\"9\"", "schemaVersion=\"9\" extra=\"1\"")); }, "extra root attribute");
        Reject<FormatException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(valid.Replace("<Dlc name=\"Royalty\" />", "<Dlc name=\"Royalty\" extra=\"1\" />")); }, "extra DLC attribute");
        Reject<FormatException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(valid.Replace("<Dlc name=\"Royalty\" />", "<Dlc name=\"Royalty\">text</Dlc>")); }, "DLC child text");
        Reject<FormatException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(valid.Replace("<Dlc name=\"Royalty\" />", "<!-- comment -->")); }, "unexpected node");
        Reject<XmlException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml("<!DOCTYPE CityDistrictBlueprint [<!ENTITY e 'Royalty'>]>" + valid.Replace("Royalty", "&e;")); }, "internal DTD");
        Reject<XmlException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml("<!DOCTYPE CityDistrictBlueprint SYSTEM 'file:///nonexistent.dtd'>" + valid); }, "external DTD");
        Reject<XmlException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml("<CityDistrictBlueprint>"); }, "malformed XML");
        Reject<XmlException>(delegate { CityDistrictScalingTier1To4BlueprintModel.FromXml(new string(' ', 16400) + valid); }, "XML size limit");
        string recomputedValid = Signed("2", "9", "<Dlc name=\"Biotech\" />");
        Check(CityDistrictScalingTier1To4BlueprintModel.FromXml(recomputedValid).ToXml() == recomputedValid, "valid modified data with recomputed digest is accepted");
    }

    public static int Main()
    {
        NormalCases();
        InvalidCases();
        Console.WriteLine("Assertions: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
