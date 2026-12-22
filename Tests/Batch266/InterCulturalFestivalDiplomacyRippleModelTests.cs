using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class InterCulturalFestivalDiplomacyRippleModelTests
{
    static int passed, failed;
    static readonly string[] nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    static readonly string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    static void Check(bool b, string label) { if (b) passed++; else { failed++; Console.WriteLine("FAIL " + label); } }
    static void Reject(Action a, string label) { try { a(); Check(false, label); } catch (Exception) { Check(true, label); } }
    static InterCulturalFestivalEntry Entry(int day, string kind, string host, int q, string[] n, string[] d) { return new InterCulturalFestivalEntry(day, kind, host, q, n, d); }
    static InterCulturalFestivalDiplomacyRippleModel Model(params InterCulturalFestivalEntry[] e) { return new InterCulturalFestivalDiplomacyRippleModel(e); }
    static string Rehash(string xml) {
        int start = xml.IndexOf('>') + 1, end = xml.LastIndexOf("</FestivalRipple>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start); StringBuilder h = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) h.Append(b.ToString("x2"));
        return "<FestivalRipple version=\"1\" sha256=\"" + h + "\">" + payload + "</FestivalRipple>";
    }
    static void BadXml(string xml, string label) { Reject(delegate { InterCulturalFestivalDiplomacyRippleModel.FromXml(xml); }, label); }
    public static int Main() {
        string[] pair = { "Starmound", "Irontree" }; string[] none = new string[0];
        for (int mask = 0; mask < 16; mask++) {
            List<string> dlc = new List<string>(); for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) dlc.Add(packs[j]);
            foreach (string kind in new string[] { "Festival", "JointCeremony" }) {
                InterCulturalFestivalDiplomacyRippleModel m = Model(Entry(0, kind, "Starmound", 100, nations, dlc.ToArray()));
                InterCulturalFestivalEffect e = m.Effects[0];
                Check(e.GoodwillPerPair == (kind == "Festival" ? 4 : 6), "goodwill");
                Check(e.MoralePerNation == (kind == "Festival" ? 8 : 6), "morale");
                for (int i = 0; i < 6; i++) { Check(e.GetMorale(nations[i]) == e.MoralePerNation, "nation morale"); for (int j = i + 1; j < 6; j++) Check(e.ApplyGoodwill(nations[i], nations[j], 99) == 100, "pair cap"); }
                string xml = m.ToXml(); InterCulturalFestivalDiplomacyRippleModel copy = InterCulturalFestivalDiplomacyRippleModel.FromXml(xml);
                Check(copy.ToXml() == xml && copy.Digest == m.Digest, "exact roundtrip");
                InterCulturalFestivalEntry x = copy.Effects[0].Entry;
                Check(x.Day == 0 && x.Kind == kind && x.Host == "Starmound" && x.Quality == 100 && String.Join(",", x.Participants) == String.Join(",", nations) && String.Join(",", x.Dlcs) == String.Join(",", dlc.ToArray()), "all fields");
            }
        }
        List<InterCulturalFestivalEntry> seq = new List<InterCulturalFestivalEntry>();
        for (int i = 0; i < 22; i++) seq.Add(Entry(i * 60, "Festival", "Starmound", 100, pair, none));
        seq.Add(Entry(1321, "JointCeremony", "Irontree", 100, pair, none));
        InterCulturalFestivalDiplomacyRippleModel streak = new InterCulturalFestivalDiplomacyRippleModel(seq);
        for (int i = 0; i < 22; i++) { int div = 100 + 25 * (Math.Min(i + 1, 20) - 1); Check(streak.Effects[i].ConsecutiveCount == i + 1 && streak.Effects[i].GoodwillPerPair == 400 / div && streak.Effects[i].MoralePerNation == 800 / div, "streak " + i); }
        Check(streak.Effects[22].ConsecutiveCount == 1 && streak.Effects[22].GoodwillPerPair == 6, "gap reset");
        InterCulturalFestivalEffect zero = Model(Entry(1000000, "Festival", "Starmound", 0, pair, none)).Effects[0];
        Check(zero.GoodwillPerPair == 0 && zero.MoralePerNation == 0 && zero.ApplyGoodwill("Starmound", "Irontree", -100) == -100, "lower bounds");
        Reject(delegate { Entry(-1, "Festival", "Starmound", 50, pair, none); }, "day negative");
        Reject(delegate { Entry(1000001, "Festival", "Starmound", 50, pair, none); }, "day high");
        Reject(delegate { Entry(0, "Festival", "Starmound", -1, pair, none); }, "quality negative");
        Reject(delegate { Entry(0, "Festival", "Starmound", 101, pair, none); }, "quality high");
        Reject(delegate { Entry(0, "Bad", "Starmound", 1, pair, none); }, "kind");
        Reject(delegate { Entry(0, "Festival", "Forge", 1, pair, none); }, "host absent");
        Reject(delegate { Entry(0, "Festival", "Starmound", 1, new string[] { "Starmound", "Starmound" }, none); }, "duplicate nation");
        Reject(delegate { Entry(0, "Festival", "Starmound", 1, pair, new string[] { "Anomaly" }); }, "Anomaly");
        Reject(delegate { Entry(0, "Festival", "Starmound", 1, pair, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { Model(null); }, "null entries");
        Reject(delegate { Model(zero.Entry, zero.Entry); }, "duplicate day");
        Reject(delegate { zero.ApplyGoodwill("Starmound", "Starmound", 0); }, "same nation");
        Reject(delegate { zero.ApplyGoodwill("Starmound", "Forge", 0); }, "nonparticipant");
        Reject(delegate { zero.ApplyGoodwill("Starmound", "Irontree", 101); }, "goodwill high");
        Reject(delegate { zero.ApplyGoodwill("Starmound", "Irontree", -101); }, "goodwill low");
        Reject(delegate { zero.GetMorale("Forge"); }, "morale nonparticipant");
        string good = Model(Entry(5, "Festival", "Starmound", 50, pair, new string[] { "Royalty" })).ToXml();
        BadXml(good.Replace("quality=\"50\"", "quality=\"51\""), "digest mismatch");
        string[] mutations = { good.Replace("day=\"5\"", "day=\"-1\""), good.Replace("quality=\"50\"", "quality=\"101\""), good.Replace("kind=\"Festival\"", "kind=\"Bad\""), good.Replace("host=\"Starmound\"", "host=\"Forge\""), good.Replace("<Nation>Irontree</Nation>", "<Nation>Starmound</Nation>"), good.Replace("<Dlc>Royalty</Dlc>", "<Dlc>Anomaly</Dlc>"), good.Replace("<Participants>", "<Participants extra=\"1\">"), good.Replace("<Nation>Irontree</Nation>", "<Other>Irontree</Other>"), good.Replace("<Dlcs>", "<Dlcs extra=\"1\">") };
        for (int i = 0; i < mutations.Length; i++) BadXml(Rehash(mutations[i]), "rehashed mutation " + i);
        BadXml(good.Replace("version=\"1\"", "version=\"2\""), "version");
        BadXml(good.Replace("<FestivalRipple ", "<FestivalRipple extra=\"x\" "), "root attribute");
        BadXml("<!DOCTYPE FestivalRipple [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + good, "DTD");
        Check(InterCulturalFestivalDiplomacyRippleModel.FromXml(Rehash(good.Replace("quality=\"50\"", "quality=\"51\""))).Effects[0].Entry.Quality == 51, "digest is not authentication");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
