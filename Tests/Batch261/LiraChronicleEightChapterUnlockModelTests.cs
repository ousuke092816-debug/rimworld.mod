using System;
using System.Collections.Generic;
using Inheritance.World;

public static class LiraChronicleEightChapterUnlockModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static LiraUnlockRecord R(LiraUnlockKind k, string id, int day, int year) { return new LiraUnlockRecord(k, id, day, year); }
    static LiraChronicleEightChapterUnlockModel M(params LiraUnlockRecord[] records) { return new LiraChronicleEightChapterUnlockModel(new string[0], records); }
    public static int Main()
    {
        string[] chapters = { "first_season", "year_one", "year_three", "year_five", "first_district_visit", "first_quest_completed", "first_alliance", "first_delegated_base" };
        int[] days = { 15, 60, 180, 300, 300, 300, 300, 300 };
        string[] festivals = { "Spring", "Summer", "Autumn", "Winter" };
        string[] events = { "INH_Lira_ArchiveSurvey", "INH_Lira_SeedSupply", "INH_Lira_ForgeContract", "INH_Lira_WhitecrownTreaty", "INH_Lira_TideringFloodRelief", "INH_Lira_SkymarkSignal" };
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<string> selected = new List<string>();
            for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) selected.Add(dlcs[j]);
            LiraChronicleEightChapterUnlockModel x = LiraChronicleEightChapterUnlockModel.Empty(selected);
            Check(x.Dlcs.Count == selected.Count, "DLC combination " + mask);
            Check(LiraChronicleEightChapterUnlockXml.Serialize(LiraChronicleEightChapterUnlockXml.Deserialize(LiraChronicleEightChapterUnlockXml.Serialize(x))) == LiraChronicleEightChapterUnlockXml.Serialize(x), "DLC roundtrip " + mask);
        }
        LiraChronicleEightChapterUnlockModel model = M();
        for (int i = 0; i < chapters.Length; i++) {
            LiraChronicleEightChapterUnlockModel previous = model;
            model = model.WithUnlock(R(LiraUnlockKind.Chapter, chapters[i], days[i], -1));
            Check(model.IsUnlocked(LiraUnlockKind.Chapter, chapters[i], -1), "chapter " + i);
            Check(!previous.IsUnlocked(LiraUnlockKind.Chapter, chapters[i], -1), "immutable " + i);
        }
        for (int i = 0; i < festivals.Length; i++) {
            model = model.WithUnlock(R(LiraUnlockKind.Festival, festivals[i], 300, 0));
            model = model.WithUnlock(R(LiraUnlockKind.Festival, festivals[i], 300, 1));
            Check(model.IsUnlocked(LiraUnlockKind.Festival, festivals[i], 0), "festival year 0");
            Check(model.IsUnlocked(LiraUnlockKind.Festival, festivals[i], 1), "festival year 1");
            Check(!model.IsUnlocked(LiraUnlockKind.Festival, festivals[i], 2), "festival absent year");
        }
        for (int i = 0; i < events.Length; i++) { model = model.WithUnlock(R(LiraUnlockKind.SignatureEvent, events[i], 300, -1)); Check(model.IsUnlocked(LiraUnlockKind.SignatureEvent, events[i], -1), "event " + i); }
        for (int i = 0; i < 4; i++) {
            List<LiraUnlockRecord> prefix = new List<LiraUnlockRecord>();
            for (int j = 0; j < i; j++) prefix.Add(R(LiraUnlockKind.Chapter, chapters[j], days[j], -1));
            int n = i; LiraChronicleEightChapterUnlockModel p = M(prefix.ToArray());
            Reject(delegate { p.WithUnlock(R(LiraUnlockKind.Chapter, chapters[n], days[n] - 1, -1)); }, "early timed chapter " + i);
        }
        Reject(delegate { M(R(LiraUnlockKind.Chapter, "year_one", 60, -1)); }, "skipped chapter");
        Reject(delegate { M(R(LiraUnlockKind.Festival, "Spring", 2, 0), R(LiraUnlockKind.Festival, "Spring", 1, 1)); }, "reverse day");
        Reject(delegate { M(R(LiraUnlockKind.Festival, "Spring", 0, 0), R(LiraUnlockKind.Festival, "Spring", 0, 0)); }, "duplicate festival");
        Reject(delegate { model.WithUnlock(R(LiraUnlockKind.Chapter, chapters[0], 300, -1)); }, "duplicate chapter");
        Reject(delegate { R((LiraUnlockKind)3, "Spring", 0, 0); }, "bad kind");
        Reject(delegate { R(LiraUnlockKind.Festival, null, 0, 0); }, "null id");
        Reject(delegate { R(LiraUnlockKind.Festival, " ", 0, 0); }, "blank id");
        Reject(delegate { R(LiraUnlockKind.Festival, "spring", 0, 0); }, "unknown id");
        Reject(delegate { R(LiraUnlockKind.Festival, "Spring", -1, 0); }, "negative day");
        Reject(delegate { R(LiraUnlockKind.Festival, "Spring", 0, -1); }, "negative year");
        Reject(delegate { R(LiraUnlockKind.Chapter, chapters[0], 15, 0); }, "chapter year");
        Check(R(LiraUnlockKind.Festival, "Spring", Int32.MaxValue, Int32.MaxValue).Year == Int32.MaxValue, "integer max");
        Reject(delegate { LiraChronicleEightChapterUnlockModel.Empty(new string[] { "Anomaly" }); }, "Anomaly");
        Reject(delegate { LiraChronicleEightChapterUnlockModel.Empty(new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { LiraChronicleEightChapterUnlockModel.Empty(new string[] { null }); }, "null DLC");
        Reject(delegate { M(null); }, "null records");
        Reject(delegate { model.WithUnlock(null); }, "null unlock");
        Reject(delegate { model.Dlcs.Add("Royalty"); }, "read only DLC");
        Reject(delegate { model.Records.Clear(); }, "read only records");
        string xml = LiraChronicleEightChapterUnlockXml.Serialize(model);
        LiraChronicleEightChapterUnlockModel round = LiraChronicleEightChapterUnlockXml.Deserialize(xml);
        Check(round.Records.Count == model.Records.Count, "roundtrip count");
        for (int i = 0; i < model.Records.Count; i++) { LiraUnlockRecord a = model.Records[i], b = round.Records[i]; Check(a.Kind == b.Kind && a.Id == b.Id && a.Day == b.Day && a.Year == b.Year, "roundtrip record " + i); }
        Check(xml == LiraChronicleEightChapterUnlockXml.Serialize(round), "roundtrip exact XML");
        string[] mutations = { xml.Replace("version=\"1\"", "version=\"2\""), xml.Replace("liraUnlocks", "wrong"), xml.Replace("<records>", "<records extra=\"x\">"), xml.Replace("day=\"15\"", "day=\"16\""), xml.Replace("year=\"-1\"", "year=\"0\""), xml.Replace("kind=\"Chapter\"", "kind=\"0\""), xml.Replace("first_season", "unknown"), xml.Replace("<dlcs />", "<dlcs><dlc id=\"Anomaly\" /></dlcs>"), xml.Replace("sha256=\"", "sha256=\"0"), xml.Replace("day=\"15\"", "day=\"015\""), xml.Replace("<records>", "<records><unexpected />"), "<!DOCTYPE liraUnlocks [<!ENTITY x 'test'>]>" + xml };
        for (int i = 0; i < mutations.Length; i++) { string m = mutations[i]; Check(m != xml, "mutation applied " + i); Reject(delegate { LiraChronicleEightChapterUnlockXml.Deserialize(m); }, "XML mutation " + i); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
