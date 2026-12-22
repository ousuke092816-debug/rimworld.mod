using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class SixNationPublicOfficeHonorModelTests
{
    static int passed, failed;
    static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static SixNationOfficeRecord[] Records(int rank, int honor, int last, int count)
    {
        SixNationOfficeRecord[] a = new SixNationOfficeRecord[6];
        for (int i = 0; i < a.Length; i++) a[i] = new SixNationOfficeRecord(Nations[i], rank, honor, i, last, count);
        return a;
    }
    static string Hash(string s)
    {
        using (SHA256 h = SHA256.Create())
        {
            StringBuilder b = new StringBuilder();
            foreach (byte x in h.ComputeHash(Encoding.UTF8.GetBytes(s))) b.Append(x.ToString("x2"));
            return b.ToString();
        }
    }
    static void BadXml(string xml, string name) { Reject(delegate { SixNationPublicOfficeHonorModel.FromXml(xml, Hash(xml)); }, name); }
    public static int Main()
    {
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> enabled = new List<string>();
            for (int j = 3; j >= 0; j--) if ((mask & (1 << j)) != 0) enabled.Add(Dlcs[j]);
            SixNationOfficeRecord[] reversed = Records(0, 10, -1, 0); Array.Reverse(reversed);
            SixNationPublicOfficeHonorModel m = new SixNationPublicOfficeHonorModel(reversed, enabled);
            string xml = m.ToXml(); SixNationPublicOfficeHonorModel round = SixNationPublicOfficeHonorModel.FromXml(xml, m.Digest());
            Check(xml == round.ToXml() && m.Digest() == round.Digest(), "round trip " + mask);
            for (int i = 0; i < 6; i++)
            {
                Check(m.Records[i].Nation == Nations[i] && round.Records[i].DiplomaticTrust == i, "canonical records");
                SixNationPublicOfficeHonorModel merit = m.ReportMerit(Nations[i]);
                Check(merit.Records[i].Honor == 15 && m.Records[i].Honor == 10, "merit immutable");
                SixNationPublicOfficeHonorModel promoted = m.Promote(Nations[i], 10);
                Check(promoted.Records[i].Rank == 1 && promoted.Records[i].Honor == 0, "promotion");
                SixNationPublicOfficeHonorModel used = promoted.UseCharter(Nations[i], 0);
                Check(used.Records[i].CharterCount == 1 && used.Records[i].LastCharterDay == 0, "charter");
                Check(used.CharterDaysRemaining(Nations[i], 9) == 1 && used.CharterDaysRemaining(Nations[i], 10) == 0, "cooldown boundary");
                Reject(delegate { used.UseCharter(Nations[i], 9); }, "cooldown rejection");
                Check(used.UseCharter(Nations[i], 10).Records[i].CharterCount == 2, "reuse");
            }
        }
        SixNationPublicOfficeHonorModel baseModel = new SixNationPublicOfficeHonorModel(Records(1, 20, -1, 0), Dlcs);
        for (int rank = 0; rank <= 2; rank++)
        {
            SixNationPublicOfficeHonorModel m = new SixNationPublicOfficeHonorModel(Records(rank, 20, -1, 0), Dlcs);
            Check(m.Promote("Forge", 1).Records[2].Rank == rank + 1, "rank promotion");
        }
        Reject(delegate { new SixNationOfficeRecord("Anomaly", 0, 0, 0, -1, 0); }, "unknown nation");
        Reject(delegate { new SixNationOfficeRecord("Forge", -1, 0, 0, -1, 0); }, "negative rank");
        Reject(delegate { new SixNationOfficeRecord("Forge", 4, 0, 0, -1, 0); }, "high rank");
        Reject(delegate { new SixNationOfficeRecord("Forge", 0, -1, 0, -1, 0); }, "negative honor");
        Reject(delegate { new SixNationOfficeRecord("Forge", 0, 0, -1, -1, 0); }, "negative trust");
        Reject(delegate { new SixNationOfficeRecord("Forge", 0, 0, 0, -2, 0); }, "negative day");
        Reject(delegate { new SixNationOfficeRecord("Forge", 0, 0, 0, -1, 1); }, "count without day");
        Reject(delegate { new SixNationOfficeRecord("Forge", 0, 0, 0, 0, 0); }, "day without count");
        Reject(delegate { new SixNationOfficeRecord("Forge", 0, 0, 0, 0, -1); }, "negative count");
        Reject(delegate { new SixNationPublicOfficeHonorModel(null, Dlcs); }, "null records");
        Reject(delegate { new SixNationPublicOfficeHonorModel(Records(0, 0, -1, 0), null); }, "null dlc");
        Reject(delegate { new SixNationPublicOfficeHonorModel(Records(0, 0, -1, 0), new string[] { "Anomaly" }); }, "Anomaly");
        Reject(delegate { new SixNationPublicOfficeHonorModel(Records(0, 0, -1, 0), new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        SixNationOfficeRecord[] duplicate = Records(0, 0, -1, 0); duplicate[1] = duplicate[0];
        Reject(delegate { new SixNationPublicOfficeHonorModel(duplicate, Dlcs); }, "duplicate record");
        Reject(delegate { new SixNationPublicOfficeHonorModel(new SixNationOfficeRecord[0], Dlcs); }, "missing records");
        Reject(delegate { baseModel.Promote("Forge", 0); }, "zero cost");
        Reject(delegate { baseModel.Promote("Forge", 21); }, "insufficient honor");
        Reject(delegate { new SixNationPublicOfficeHonorModel(Records(3, 20, -1, 0), Dlcs).Promote("Forge", 1); }, "max rank");
        Reject(delegate { baseModel.CharterDaysRemaining("Forge", -1); }, "negative current day");
        Reject(delegate { new SixNationPublicOfficeHonorModel(Records(0, 0, -1, 0), Dlcs).UseCharter("Forge", 0); }, "rank zero charter");
        Reject(delegate { new SixNationPublicOfficeHonorModel(Records(1, Int32.MaxValue, -1, 0), Dlcs).ReportMerit("Forge"); }, "honor overflow");
        Reject(delegate { new SixNationPublicOfficeHonorModel(Records(1, 0, 0, Int32.MaxValue), Dlcs).UseCharter("Forge", 10); }, "count overflow");
        Reject(delegate { new SixNationPublicOfficeHonorModel(Records(1, 0, 10, 1), Dlcs).CharterDaysRemaining("Forge", 9); }, "past day");
        Check(new SixNationPublicOfficeHonorModel(Records(1, 0, 0, 1), Dlcs).CharterDaysRemaining("Forge", Int32.MaxValue) == 0, "maximum day");
        string x = baseModel.ToXml();
        Reject(delegate { SixNationPublicOfficeHonorModel.FromXml(x, new string('0', 64)); }, "bad digest");
        Reject(delegate { SixNationPublicOfficeHonorModel.FromXml(null, "x"); }, "null xml");
        Reject(delegate { SixNationPublicOfficeHonorModel.FromXml(x, null); }, "null digest");
        BadXml(x.Replace("version=\"1\"", "version=\"2\""), "version");
        BadXml(x.Replace("version=\"1\"", "version=\"1\" extra=\"x\""), "extra root attribute");
        BadXml(x.Replace("nation=\"Forge\"", "nation=\"Forge\" extra=\"x\""), "extra record attribute");
        BadXml(x.Replace("name=\"Royalty\"", "name=\"Anomaly\""), "Anomaly XML");
        BadXml(x.Replace("rank=\"1\"", "rank=\"4\""), "invalid rank XML");
        BadXml(x.Replace("honor=\"20\"", "honor=\"-1\""), "negative honor XML");
        BadXml(x.Replace("<records>", "<ignored/><records>"), "extra element");
        BadXml(x.Replace("<records>", "<records><unknown/>"), "unknown record element");
        BadXml(x.Replace("<dlc>", "<dlc><item name=\"Royalty\"/>"), "duplicate dlc XML");
        BadXml(x.Replace("<records>", "<records><record nation=\"Forge\" rank=\"1\" honor=\"20\" trust=\"2\" lastDay=\"-1\" count=\"0\" />"), "duplicate record XML");
        BadXml("<!DOCTYPE sixNationOffice [<!ENTITY x 'evil'>]>" + x, "DTD");
        Console.WriteLine("passed=" + passed + " failed=" + failed);
        return failed == 0 ? 0 : 1;
    }
}
