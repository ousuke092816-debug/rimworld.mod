using System;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using Inheritance.World;

public static class CulturalFestivalSeasonPlannerModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action a, string name) { try { a(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static FestivalSeasonEntry E(int y, int s, int d, string host, int cost, params string[] guests) { return new FestivalSeasonEntry(y, s, d, host, cost, guests); }
    static CulturalFestivalSeasonPlannerModel M(int materials, string[] dlcs, params FestivalSeasonEntry[] entries) { return new CulturalFestivalSeasonPlannerModel(materials, dlcs, entries); }
    static string Rehash(string xml) {
        int p = xml.IndexOf('>') + 1; int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(p, end - p); StringBuilder b = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) { foreach (byte x in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) b.Append(x.ToString("x2")); }
        return "<snapshot digest=\"" + b.ToString() + "\">" + payload + "</snapshot>";
    }
    static void BadXml(string xml, string from, string to) { string changed = xml.Replace(from, to); Check(changed != xml, "mutation exists " + from); Reject(delegate { CulturalFestivalSeasonPlannerModel.FromXml(Rehash(changed)); }, "mutated " + from + " -> " + to); }
    public static int Main() {
        string[] nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<string> ds = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) ds.Add(packs[i]);
            CulturalFestivalSeasonPlannerModel m = M(20, ds.ToArray(), E(0, 0, 0, "Starmound", 5, "Skymark", "Forge"));
            string xml = m.ToXml(); CulturalFestivalSeasonPlannerModel round = CulturalFestivalSeasonPlannerModel.FromXml(xml);
            Check(round.ToXml() == xml && round.Digest() == m.Digest(), "roundtrip " + mask);
            Check(round.Materials == 20 && round.History.Count == 1 && round.Dlcs.Count == ds.Count && round.History[0].Guests[0] == "Forge", "fields " + mask);
        }
        foreach (string host in nations) foreach (string guest in nations) if (host != guest) {
            FestivalSeasonEntry e = E(999999, 3, 14, host, 1000000, guest);
            Check(e.ApplyGoodwill(guest, -100) == -98 && e.ApplyGoodwill(guest, 99) == 100 && e.ApplyGoodwill(guest, 100) == 100, "goodwill " + host + guest);
        }
        CulturalFestivalSeasonPlannerModel initial = M(1000000, packs); FestivalSeasonEntry held = E(0, 0, 0, "Forge", 1000000, "Irontree");
        CulturalFestivalSeasonPlannerModel next = initial.Hold(held);
        Check(initial.Materials == 1000000 && initial.History.Count == 0 && next.Materials == 0 && next.History.Count == 1, "hold immutable");
        Check(M(1000000000, new string[0]).Materials == 1000000000, "max materials");
        Check(M(0, new string[0]).Hold(E(0, 0, 0, "Forge", 0)).Materials == 0, "zero cost");
        Reject(delegate { E(-1,0,0,"Forge",0); }, "negative year"); Reject(delegate { E(1000000,0,0,"Forge",0); }, "year max");
        Reject(delegate { E(0,-1,0,"Forge",0); }, "season min"); Reject(delegate { E(0,4,0,"Forge",0); }, "season max");
        Reject(delegate { E(0,0,-1,"Forge",0); }, "day min"); Reject(delegate { E(0,0,15,"Forge",0); }, "day max");
        Reject(delegate { E(0,0,0,null,0); }, "null host"); Reject(delegate { E(0,0,0,"Anomaly",0); }, "bad host");
        Reject(delegate { E(0,0,0,"Forge",-1); }, "cost min"); Reject(delegate { E(0,0,0,"Forge",1000001); }, "cost max");
        Reject(delegate { new FestivalSeasonEntry(0,0,0,"Forge",0,null); }, "null guests");
        Reject(delegate { E(0,0,0,"Forge",0,"Forge"); }, "host guest"); Reject(delegate { E(0,0,0,"Forge",0,"Irontree","Irontree"); }, "duplicate guest");
        Reject(delegate { E(0,0,0,"Forge",0,"Anomaly"); }, "bad guest");
        Reject(delegate { held.ApplyGoodwill("Skymark",0); }, "uninvited"); Reject(delegate { held.ApplyGoodwill("Irontree",-101); }, "goodwill min"); Reject(delegate { held.ApplyGoodwill("Irontree",101); }, "goodwill max");
        Reject(delegate { M(-1, packs); }, "materials min"); Reject(delegate { M(1000000001, packs); }, "materials max");
        Reject(delegate { M(0, null); }, "null dlcs"); Reject(delegate { new CulturalFestivalSeasonPlannerModel(0,packs,null); }, "null history");
        Reject(delegate { M(0,new string[] { "Anomaly" }); }, "anomaly dlc"); Reject(delegate { M(0,new string[] { "Royalty", "Royalty" }); }, "duplicate dlc"); Reject(delegate { M(0,new string[] { null }); }, "null dlc");
        Reject(delegate { M(0,packs,(FestivalSeasonEntry)null); }, "null history entry");
        Reject(delegate { M(0,packs,held,held); }, "same day"); Reject(delegate { M(0,packs,E(1,0,0,"Forge",0),held); }, "reverse date");
        Reject(delegate { initial.Hold(null); }, "null hold"); Reject(delegate { M(0,packs).Hold(held); }, "insufficient"); Reject(delegate { next.Hold(held); }, "duplicate hold date");
        Check(M(0,packs,E(0,3,14,"Forge",0),E(1,0,0,"Forge",0)).History.Count == 2, "year rollover");
        string valid = M(20,packs,E(1,2,3,"Starmound",5,"Forge","Irontree")).ToXml();
        BadXml(valid, "materials=\"20\"", "materials=\"-1\""); BadXml(valid, "materials=\"20\"", "materials=\"020\"");
        BadXml(valid, "<festivalSeason ", "<festivalSeason extra=\"1\" "); BadXml(valid, "<event ", "<event extra=\"1\" ");
        BadXml(valid, "year=\"1\"", "year=\"1000000\""); BadXml(valid, "season=\"2\"", "season=\"4\""); BadXml(valid, "day=\"3\"", "day=\"15\"");
        BadXml(valid, "host=\"Starmound\"", "host=\"Anomaly\""); BadXml(valid, "cost=\"5\"", "cost=\"1000001\"");
        BadXml(valid, "<dlc>Royalty</dlc>", "<dlc>Anomaly</dlc>"); BadXml(valid, "<dlc>Royalty</dlc>", "<dlc>Royalty</dlc><dlc>Royalty</dlc>");
        BadXml(valid, "<guest>Forge</guest>", "<guest>Starmound</guest>"); BadXml(valid, "<guest>Forge</guest>", "<guest>Forge</guest><guest>Forge</guest>");
        BadXml(valid, "</history>", "<unexpected /></history>"); BadXml(valid, "</festivalSeason>", "<unexpected /></festivalSeason>");
        Reject(delegate { CulturalFestivalSeasonPlannerModel.FromXml(valid.Replace("digest=\"", "digest=\"0")); }, "digest mismatch");
        Reject(delegate { CulturalFestivalSeasonPlannerModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + valid); }, "DTD");
        Reject(delegate { CulturalFestivalSeasonPlannerModel.FromXml(null); }, "null xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
