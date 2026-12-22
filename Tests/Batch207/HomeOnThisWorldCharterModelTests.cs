using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class Batch207Tests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Dlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static readonly string[] Articles = { "charter_open_hearth", "charter_living_archive", "charter_mutual_shield", "charter_fair_water_trade", "charter_ethical_genes", "charter_eternal_home" };
    private static readonly string Excluded = "Anom" + "aly";

    private static void Check(bool result, string label)
    {
        if (result) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Reject(Action action, string label)
    {
        bool rejected = false;
        try { action(); }
        catch (ArgumentException) { rejected = true; }
        catch (InvalidOperationException) { rejected = true; }
        catch (FormatException) { rejected = true; }
        catch (OverflowException) { rejected = true; }
        catch (System.Xml.XmlException) { rejected = true; }
        Check(rejected, label);
    }
    private static HomeWorldFacts F(int day, int homes, int people, bool stable, int commissions, int tech, int treaties, int prosperity, int allies, int chronicles)
    { return new HomeWorldFacts(day, homes, people, stable, commissions, tech, treaties, prosperity, allies, chronicles); }
    private static HomeWorldFacts Values(int[] x)
    { return F(x[0], x[1], x[2], false, x[3], x[4], x[5], x[6], x[7], x[8]); }
    private static HomeOnThisWorldCharterModel Base()
    { return new HomeOnThisWorldCharterModel(F(10, 2, 10, true, 1, 2, 3, 600, 3, 2), true, Dlc); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<home", StringComparison.Ordinal);
        int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        StringBuilder hex = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return "<snapshot digest=\"" + hex.ToString() + "\">" + payload + "</snapshot>";
    }
    private static void Mutation(string original, string before, string after, string label)
    {
        Check(original.Contains(before), "mutation fixture " + label);
        string altered = Rehash(original.Replace(before, after));
        Reject(delegate { HomeOnThisWorldCharterModel.FromXml(altered); }, "rehashed " + label);
    }
    private static void Stages()
    {
        HomeWorldFacts empty = F(0, 0, 0, false, 0, 0, 0, 0, 0, 0);
        for (int stage = 1; stage <= 5; stage++) Check(!empty.StageReached(stage), "empty stage " + stage);
        Check(F(1,1,3,false,0,0,0,0,0,0).StageReached(1), "stage1 threshold");
        Check(!F(0,1,3,false,0,0,0,0,0,0).StageReached(1), "stage1 day");
        Check(!F(1,0,3,false,0,0,0,0,0,0).StageReached(1), "stage1 homes");
        Check(!F(1,1,2,false,0,0,0,0,0,0).StageReached(1), "stage1 people");
        Check(F(0,0,5,true,0,0,0,0,0,0).StageReached(2), "stage2 resources");
        Check(F(0,0,5,false,1,0,0,0,0,0).StageReached(2), "stage2 commissions");
        Check(F(10,0,5,false,0,0,0,0,0,0).StageReached(2), "stage2 day");
        Check(!F(9,0,5,false,0,0,0,0,0,0).StageReached(2), "stage2 day below");
        Check(!F(10,0,4,true,1,0,0,0,0,0).StageReached(2), "stage2 people below");
        Check(F(0,0,0,false,0,1,0,0,0,0).StageReached(3), "stage3 tech");
        Check(F(0,0,0,false,0,0,1,0,0,0).StageReached(3), "stage3 treaty");
        Check(F(0,2,0,false,0,0,0,0,0,0).StageReached(3), "stage3 homes");
        Check(F(0,0,0,false,0,0,0,150,0,0).StageReached(3), "stage3 prosperity");
        Check(!F(0,1,0,false,0,0,0,149,0,0).StageReached(3), "stage3 below");
        Check(F(0,0,0,false,0,0,0,350,0,0).StageReached(4), "stage4 prosperity");
        Check(!F(0,0,0,false,0,0,0,349,0,0).StageReached(4), "stage4 prosperity below");
        Check(F(0,0,0,false,0,0,0,0,2,2).StageReached(4), "stage4 alliance");
        Check(!F(0,0,0,false,0,0,0,0,1,2).StageReached(4), "stage4 allies below");
        Check(!F(0,0,0,false,0,0,0,0,2,1).StageReached(4), "stage4 chronicles below");
        Check(F(0,0,0,false,0,0,0,600,0,0).StageReached(5), "stage5 prosperity");
        Check(!F(0,0,0,false,0,0,0,599,0,0).StageReached(5), "stage5 prosperity below");
        Check(F(0,0,10,false,0,0,0,0,3,0).StageReached(5), "stage5 population");
        Check(!F(0,0,9,false,0,0,0,0,3,0).StageReached(5), "stage5 population below");
        Check(!F(0,0,10,false,0,0,0,0,2,0).StageReached(5), "stage5 allies below");
        Check(F(0,2,0,false,0,2,3,0,0,0).StageReached(5), "stage5 federation");
        Check(!F(0,1,0,false,0,2,3,0,0,0).StageReached(5), "stage5 homes below");
        Check(!F(0,2,0,false,0,1,3,0,0,0).StageReached(5), "stage5 tech below");
        Check(!F(0,2,0,false,0,2,2,0,0,0).StageReached(5), "stage5 treaties below");
        Reject(delegate { empty.StageReached(0); }, "stage zero");
        Reject(delegate { empty.StageReached(6); }, "stage six");
        for (int i = 0; i < 9; i++)
        {
            int[] values = new int[9];
            int maximum = i == 6 ? 1000 : (i == 7 ? 6 : 1000000);
            values[i] = maximum;
            Check(Values(values) != null, "fact maximum " + i);
            values[i] = -1;
            int[] low = values;
            Reject(delegate { Values(low); }, "fact negative " + i);
            values = new int[9]; values[i] = maximum + 1;
            int[] high = values;
            Reject(delegate { Values(high); }, "fact exceeds maximum " + i);
        }
    }
    private static void RoundTrips()
    {
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int d = 3; d >= 0; d--) if ((mask & (1 << d)) != 0) dlcs.Add(Dlc[d]);
            for (int campaign = 0; campaign < 2; campaign++)
            {
                HomeOnThisWorldCharterModel origin = new HomeOnThisWorldCharterModel(F(10,2,10,true,1,2,3,600,3,2), campaign == 1, dlcs);
                Check(origin.SuppressEscapeGuidance == (campaign == 1), "campaign policy");
                Check(HomeOnThisWorldCharterModel.FromXml(origin.ToXml()).ToXml() == origin.ToXml(), "unfinished roundtrip");
                int pos = 0;
                for (int d = 0; d < 4; d++) if ((mask & (1 << d)) != 0) Check(origin.Dlcs[pos++] == Dlc[d], "normalized dlcs");
                for (int a = 0; a < 6; a++) for (int b = a + 1; b < 6; b++) for (int c = b + 1; c < 6; c++)
                    for (int style = 0; style < 3; style++)
                    {
                        HomeOnThisWorldCharterModel model = origin.Enact("Home & <World>", (HomeWorldStyle)style, new string[] { Articles[c], Articles[a], Articles[b] });
                        Check(!origin.CeremonyCompleted && model.CeremonyCompleted, "immutable enact");
                        Check(model.Charters[0] == Articles[a] && model.Charters[1] == Articles[b] && model.Charters[2] == Articles[c], "normalized articles");
                        string xml = model.ToXml();
                        HomeOnThisWorldCharterModel copy = HomeOnThisWorldCharterModel.FromXml(xml);
                        Check(copy.ToXml() == xml && copy.Digest == model.Digest, "full XML roundtrip");
                        Check(copy.CommunityName == "Home & <World>" && copy.Style == (HomeWorldStyle)style && copy.Facts.Day == 10 && copy.Facts.HomeCount == 2 && copy.Facts.Colonists == 10 && copy.Facts.ResourcesStable && copy.Facts.CulturalCommissions == 1 && copy.Facts.TechnologyPacts == 2 && copy.Facts.Treaties == 3 && copy.Facts.Prosperity == 600 && copy.Facts.AlliedNations == 3 && copy.Facts.Chronicles == 2 && copy.SettlementCampaign == (campaign == 1), "all scalar fields roundtrip");
                    }
            }
        }
    }
    private static void InvalidInputs()
    {
        HomeOnThisWorldCharterModel model = Base();
        string[] valid = { Articles[0], Articles[1], Articles[2] };
        Reject(delegate { new HomeOnThisWorldCharterModel(null, true, Dlc); }, "null facts");
        Reject(delegate { new HomeOnThisWorldCharterModel(model.Facts, true, null); }, "null dlc list");
        Reject(delegate { new HomeOnThisWorldCharterModel(model.Facts, true, new string[] { null }); }, "null dlc");
        Reject(delegate { new HomeOnThisWorldCharterModel(model.Facts, true, new string[] { "" }); }, "empty dlc");
        Reject(delegate { new HomeOnThisWorldCharterModel(model.Facts, true, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { new HomeOnThisWorldCharterModel(model.Facts, true, new string[] { Excluded }); }, "unsupported dlc");
        Reject(delegate { model.Enact(null, HomeWorldStyle.Metropolis, valid); }, "null name");
        Reject(delegate { model.Enact("", HomeWorldStyle.Metropolis, valid); }, "empty name");
        Reject(delegate { model.Enact(" x", HomeWorldStyle.Metropolis, valid); }, "untrimmed name");
        Reject(delegate { model.Enact(new string('x', 121), HomeWorldStyle.Metropolis, valid); }, "long name");
        Check(model.Enact(new string('x', 120), HomeWorldStyle.Metropolis, valid).CommunityName.Length == 120, "maximum name");
        Reject(delegate { model.Enact(Excluded, HomeWorldStyle.Metropolis, valid); }, "unsupported name");
        Reject(delegate { model.Enact("a\u0001b", HomeWorldStyle.Metropolis, valid); }, "invalid XML character");
        Reject(delegate { model.Enact("Home", (HomeWorldStyle)(-1), valid); }, "negative style");
        Reject(delegate { model.Enact("Home", (HomeWorldStyle)3, valid); }, "style too large");
        Reject(delegate { model.Enact("Home", HomeWorldStyle.Metropolis, null); }, "null articles");
        Reject(delegate { model.Enact("Home", HomeWorldStyle.Metropolis, new string[] { null, Articles[1], Articles[2] }); }, "null article");
        Reject(delegate { model.Enact("Home", HomeWorldStyle.Metropolis, new string[] { "", Articles[1], Articles[2] }); }, "empty article");
        Reject(delegate { model.Enact("Home", HomeWorldStyle.Metropolis, new string[] { Articles[0], Articles[0], Articles[2] }); }, "duplicate article");
        Reject(delegate { model.Enact("Home", HomeWorldStyle.Metropolis, new string[] { Articles[0], Articles[1] }); }, "too few articles");
        Reject(delegate { model.Enact("Home", HomeWorldStyle.Metropolis, new string[] { Articles[0], Articles[1], Articles[2], Articles[3] }); }, "too many articles");
        Reject(delegate { model.Enact("Home", HomeWorldStyle.Metropolis, new string[] { Articles[0], Articles[1], Excluded }); }, "unsupported article");
        HomeOnThisWorldCharterModel complete = model.Enact("Home", HomeWorldStyle.Metropolis, valid);
        Reject(delegate { complete.Enact("Home", HomeWorldStyle.Metropolis, valid); }, "repeat enact");
        HomeOnThisWorldCharterModel early = new HomeOnThisWorldCharterModel(F(0,0,0,false,0,0,0,0,0,0), false, new string[0]);
        Reject(delegate { early.Enact("Home", HomeWorldStyle.Metropolis, valid); }, "premature enact");
        Reject(delegate { HomeOnThisWorldCharterModel.FromXml(null); }, "null xml");
        Reject(delegate { HomeOnThisWorldCharterModel.FromXml(""); }, "empty xml");
        Reject(delegate { HomeOnThisWorldCharterModel.FromXml(new string('x', 16385)); }, "oversized xml");
    }
    private static void XmlMutations()
    {
        string xml = Base().Enact("Home", HomeWorldStyle.Federation, new string[] { Articles[0], Articles[1], Articles[2] }).ToXml();
        Check(xml == HomeOnThisWorldCharterModel.FromXml(xml).ToXml(), "seed roundtrip");
        Mutation(xml, "version=\"1\"", "version=\"2\"", "version");
        Mutation(xml, "version=\"1\"", "version=\"1\" extra=\"x\"", "extra home attribute");
        Mutation(xml, "day=\"10\"", "day=\"010\"", "noncanonical number");
        Mutation(xml, "day=\"10\"", "day=\"-1\"", "negative day");
        Mutation(xml, "homes=\"2\"", "homes=\"1000001\"", "homes out of range");
        Mutation(xml, "allies=\"3\"", "allies=\"7\"", "allies out of range");
        Mutation(xml, "prosperity=\"600\"", "prosperity=\"1001\"", "prosperity out of range");
        Mutation(xml, "resources=\"true\"", "resources=\"True\"", "boolean casing");
        Mutation(xml, "campaign=\"true\"", "campaign=\"1\"", "boolean numeric");
        Mutation(xml, "completed=\"true\"", "completed=\"false\"", "unfinished with charter");
        Mutation(xml, "name=\"Home\"", "name=\"\"", "empty completed name");
        Mutation(xml, "name=\"Home\"", "name=\"" + Excluded + "\"", "unsupported name");
        Mutation(xml, "style=\"1\"", "style=\"3\"", "invalid style");
        Mutation(xml, " day=\"10\"", "", "missing attribute");
        Mutation(xml, "<dlc id=\"Royalty\" />", "<dlc id=\"Royalty\" /><dlc id=\"Royalty\" />", "duplicate dlc");
        Mutation(xml, "id=\"Royalty\"", "id=\"" + Excluded + "\"", "unsupported dlc");
        Mutation(xml, "<dlc id=\"Royalty\" />", "<dlc id=\"Royalty\" extra=\"x\" />", "extra item attribute");
        Mutation(xml, "<dlc id=\"Royalty\" />", "<dlc id=\"Royalty\">text</dlc>", "item text");
        Mutation(xml, "<dlc id=\"Royalty\" />", "<unknown id=\"Royalty\" />", "unknown element");
        Mutation(xml, "<charter id=\"charter_mutual_shield\" />", "", "missing article");
        Mutation(xml, "id=\"charter_mutual_shield\"", "id=\"charter_open_hearth\"", "duplicate article");
        Mutation(xml, "<dlc id=\"Royalty\" /><dlc id=\"Ideology\" />", "<dlc id=\"Ideology\" /><dlc id=\"Royalty\" />", "dlc order");
        Mutation(xml, "<home ", "<home xmlns=\"urn:other\" ", "namespace");
        Reject(delegate { HomeOnThisWorldCharterModel.FromXml(xml.Replace("digest=\"", "digest=\"0")); }, "wrong digest");
        Reject(delegate { HomeOnThisWorldCharterModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'payload'>]>" + xml); }, "internal DTD");
        Reject(delegate { HomeOnThisWorldCharterModel.FromXml("<!DOCTYPE snapshot SYSTEM 'file:///missing.dtd'>" + xml); }, "external DTD");
        string validChanged = Rehash(xml.Replace("day=\"10\"", "day=\"11\""));
        Check(HomeOnThisWorldCharterModel.FromXml(validChanged).Facts.Day == 11, "rehashed valid data is accepted");
    }
    public static int Main()
    {
        try { Stages(); RoundTrips(); InvalidInputs(); XmlMutations(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
