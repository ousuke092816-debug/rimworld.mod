using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

public static class DelegatedCrisisLogisticsTimingModelTests
{
    private static int passed, failed;
    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (Exception e) { Check(e is ArgumentException || e is InvalidOperationException || e is FormatException || e is System.Xml.XmlException || e is OverflowException, name + " unexpected " + e.GetType().Name); }
    }
    private static DelegatedCrisisLogisticsTimingModel State(int steel, int meals, int med, int herb)
    {
        return new DelegatedCrisisLogisticsTimingModel(0, steel, meals, med, herb,
            new string[] { "Odyssey", "Biotech", "Ideology", "Royalty" }, new CrisisLogisticsAssignment[0], new CrisisLogisticsEvent[0], new CrisisLogisticsSpecialty[0]);
    }
    private static CrisisLogisticsAssignment Person(string id, CrisisLogisticsSpecialty site, int skill, CrisisLogisticsPassion passion, long tick)
    { return new CrisisLogisticsAssignment(id, site, false, false, skill, passion, tick); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</crisisLogisticsState>", StringComparison.Ordinal);
        string body = xml.Substring(start, end - start);
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create())
            foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(body))) hash.Append(b.ToString("x2"));
        return "<crisisLogisticsState digest=\"" + hash.ToString() + "\">" + body + "</crisisLogisticsState>";
    }
    private static void Mutation(string xml, string from, string to, string name)
    {
        Check(xml.Contains(from), "mutation fixture " + name);
        string changed = Rehash(xml.Replace(from, to));
        Reject(delegate { DelegatedCrisisLogisticsTimingModel.Deserialize(changed); }, "mutation " + name);
    }
    private static void Run()
    {
        DelegatedCrisisLogisticsTimingModel empty = State(35, 10, 2, 2);
        Check(String.Join(",", new List<string>(empty.Dlc).ToArray()) == "Royalty,Ideology,Biotech,Odyssey", "DLC order");
        for (int skill = 0; skill <= 20; skill++)
            for (int p = 0; p < 3; p++)
            {
                CrisisLogisticsAptitude expected = skill >= 8 || (skill >= 5 && p == 2) ? CrisisLogisticsAptitude.Excellent : skill >= 4 || p != 0 ? CrisisLogisticsAptitude.Good : CrisisLogisticsAptitude.None;
                Check(Person("pawn", 0, skill, (CrisisLogisticsPassion)p, 0).Aptitude == expected, "aptitude " + skill + "/" + p);
            }
        Check(new CrisisLogisticsAssignment("animal", 0, true, false, 0, 0, 0).Aptitude == CrisisLogisticsAptitude.None, "animal aptitude");
        Check(new CrisisLogisticsAssignment("pack", 0, true, true, 0, 0, 0).Aptitude == CrisisLogisticsAptitude.Pack, "pack aptitude");
        for (int s = 0; s < 5; s++)
            for (int k = 0; k < 3; k++)
                for (int c = 0; c < 3; c++)
                {
                    CrisisLogisticsSpecialty site = (CrisisLogisticsSpecialty)s;
                    DelegatedCrisisLogisticsTimingModel baseState = empty.Assign(Person("p", site, 0, 0, 0));
                    DelegatedCrisisLogisticsTimingModel crisis = baseState.Trigger(site, (CrisisLogisticsKind)k);
                    DelegatedCrisisLogisticsTimingModel result = crisis.Resolve(site, (CrisisLogisticsChoice)c, 0);
                    Check(result.Crises.Count == 0 && crisis.Crises.Count == 1 && empty.Assignments.Count == 0, "resolve immutable " + s + k + c);
                    Check(result.IsSuspended(site) == (c == 2), "suspension " + s + k + c);
                    Check(result.Assignments.Count == (c == 2 ? 0 : 1), "assignments " + s + k + c);
                    Check(result.Steel == (c == 1 && k == 0 ? 0 : 35) && result.Meals == (c == 1 && k == 1 ? 0 : 10) && result.Medicine == (c == 1 && k == 2 ? 0 : 2) && result.HerbalMedicine == (c == 1 && k == 2 ? 0 : 2), "cost " + s + k + c);
                    string xml = result.Serialize();
                    Check(DelegatedCrisisLogisticsTimingModel.Deserialize(xml).Serialize() == xml, "roundtrip " + s + k + c);
                }
        DelegatedCrisisLogisticsTimingModel defense = empty.Assign(Person("a", 0, 0, 0, 0)).Assign(new CrisisLogisticsAssignment("b", 0, true, true, 0, 0, 0)).Trigger(0, 0);
        Check(defense.DefensePercent(0) == 65, "defense mixed");
        Check(defense.Resolve(0, 0, 64).Assignments.Count == 2, "roll below threshold");
        Check(defense.Resolve(0, 0, 65).Assignments.Count == 1 && defense.Resolve(0, 0, 65).Assignments[0].ThingId == "a", "roll threshold removes last");
        Check(empty.Trigger(0, 0).Resolve(0, 0, 99).IsSuspended(0), "empty defense failure suspends");
        DelegatedCrisisLogisticsTimingModel capped = empty;
        for (int i = 0; i < 8; i++) capped = capped.Assign(Person("p" + i, 0, 0, 0, 0));
        Check(capped.DefensePercent(0) == 95, "defense cap");
        Check(capped.Trigger(0, 0).Resolve(0, 0, 94).Assignments.Count == 8, "capped defense success");
        Check(capped.Trigger(0, 0).Resolve(0, 0, 95).Assignments.Count == 7, "capped defense failure");
        DelegatedCrisisLogisticsTimingModel paused = empty.Trigger(0, 0).Resolve(0, CrisisLogisticsChoice.Evacuation, 0);
        Check(!paused.Resume(0).IsSuspended(0), "resume");
        Check(!paused.Assign(Person("new", 0, 0, 0, 0)).IsSuspended(0), "assign resumes");
        Check(defense.Unassign("a").Assignments.Count == 1, "unassign");
        Check(empty.AdvanceTo(100).Tick == 100 && empty.Tick == 0 && empty.AdvanceTo(0).Tick == 0, "advance");
        Check(State(0, 0, 4, 5).Trigger(0, CrisisLogisticsKind.Disease).Resolve(0, CrisisLogisticsChoice.Airlift, 99).HerbalMedicine == 5, "medicine first");
        Check(State(0, 0, 0, 4).Trigger(0, CrisisLogisticsKind.Disease).Resolve(0, CrisisLogisticsChoice.Airlift, 0).HerbalMedicine == 0, "herbal only");
        for (int k = 0; k < 3; k++) { int kind = k; Reject(delegate { State(34, 9, 1, 2).Trigger(0, (CrisisLogisticsKind)kind).Resolve(0, CrisisLogisticsChoice.Airlift, 0); }, "insufficient " + k); }
        Reject(delegate { empty.AdvanceTo(-1); }, "negative time");
        Reject(delegate { State(-1, 0, 0, 0); }, "negative stock");
        Reject(delegate { State(100000001, 0, 0, 0); }, "excess stock");
        Check(State(100000000, 0, 0, 0).Steel == 100000000, "max stock");
        Reject(delegate { empty.Assign(null); }, "null assignment");
        Reject(delegate { empty.Assign(Person("x", 0, 0, 0, 1)); }, "future assignment");
        Reject(delegate { empty.Assign(Person("x", 0, 0, 0, 0)).Assign(Person("x", CrisisLogisticsSpecialty.Mining, 0, 0, 0)); }, "duplicate id");
        Reject(delegate { empty.Unassign("missing"); }, "unknown id");
        Reject(delegate { empty.Resume(0); }, "resume active");
        Reject(delegate { empty.Trigger(0, 0).Trigger(0, CrisisLogisticsKind.Supply); }, "duplicate crisis");
        Reject(delegate { paused.Trigger(0, 0); }, "suspended crisis");
        Reject(delegate { empty.Resolve(0, 0, 0); }, "no crisis");
        Reject(delegate { defense.Resolve(0, 0, -1); }, "negative roll");
        Reject(delegate { defense.Resolve(0, 0, 100); }, "excess roll");
        Reject(delegate { defense.Resolve(0, (CrisisLogisticsChoice)3, 0); }, "invalid choice");
        Reject(delegate { empty.DefensePercent((CrisisLogisticsSpecialty)5); }, "invalid site");
        Reject(delegate { empty.Trigger(0, (CrisisLogisticsKind)3); }, "invalid kind");
        Reject(delegate { Person(" ", 0, 0, 0, 0); }, "blank id");
        Reject(delegate { Person(new string('x', 129), 0, 0, 0, 0); }, "long id");
        Check(Person(new string('x', 128), 0, 20, CrisisLogisticsPassion.Major, 0).Skill == 20, "max id and skill");
        Reject(delegate { Person("Anomaly", 0, 0, 0, 0); }, "excluded id");
        Reject(delegate { Person("x", 0, -1, 0, 0); }, "negative skill");
        Reject(delegate { Person("x", 0, 21, 0, 0); }, "excess skill");
        Reject(delegate { Person("x", 0, 0, (CrisisLogisticsPassion)3, 0); }, "invalid passion");
        Reject(delegate { new CrisisLogisticsAssignment("x", 0, false, true, 0, 0, 0); }, "human pack");
        Reject(delegate { new CrisisLogisticsAssignment("x", 0, true, false, 1, 0, 0); }, "animal skill");
        Reject(delegate { new CrisisLogisticsAssignment("x", 0, true, false, 0, CrisisLogisticsPassion.Minor, 0); }, "animal passion");
        Reject(delegate { new DelegatedCrisisLogisticsTimingModel(0, 0, 0, 0, 0, new string[] { "Anomaly" }, new CrisisLogisticsAssignment[0], new CrisisLogisticsEvent[0], new CrisisLogisticsSpecialty[0]); }, "excluded DLC");
        Reject(delegate { new DelegatedCrisisLogisticsTimingModel(0, 0, 0, 0, 0, new string[] { "Royalty", "Royalty" }, new CrisisLogisticsAssignment[0], new CrisisLogisticsEvent[0], new CrisisLogisticsSpecialty[0]); }, "duplicate DLC");
        Reject(delegate { new DelegatedCrisisLogisticsTimingModel(-1, 0, 0, 0, 0, new string[0], new CrisisLogisticsAssignment[0], new CrisisLogisticsEvent[0], new CrisisLogisticsSpecialty[0]); }, "negative model tick");
        Reject(delegate { new DelegatedCrisisLogisticsTimingModel(0, 0, 0, 0, 0, null, new CrisisLogisticsAssignment[0], new CrisisLogisticsEvent[0], new CrisisLogisticsSpecialty[0]); }, "null collection");
        Reject(delegate { new DelegatedCrisisLogisticsTimingModel(0, 0, 0, 0, 0, new string[0], new CrisisLogisticsAssignment[] { Person("future", 0, 0, 0, 1) }, new CrisisLogisticsEvent[0], new CrisisLogisticsSpecialty[0]); }, "future assignment constructor");
        Reject(delegate { new DelegatedCrisisLogisticsTimingModel(0, 0, 0, 0, 0, new string[0], new CrisisLogisticsAssignment[0], new CrisisLogisticsEvent[] { new CrisisLogisticsEvent(0, 0, 1) }, new CrisisLogisticsSpecialty[0]); }, "future crisis constructor");
        Reject(delegate { new DelegatedCrisisLogisticsTimingModel(0, 0, 0, 0, 0, new string[0], new CrisisLogisticsAssignment[0], new CrisisLogisticsEvent[0], new CrisisLogisticsSpecialty[] { 0, 0 }); }, "duplicate suspended site");
        Reject(delegate { new DelegatedCrisisLogisticsTimingModel(0, 0, 0, 0, 0, new string[0], new CrisisLogisticsAssignment[] { Person("x", 0, 0, 0, 0) }, new CrisisLogisticsEvent[0], new CrisisLogisticsSpecialty[] { 0 }); }, "assignment at suspended site");
        string fixture = empty.Assign(Person("a&b", 0, 5, CrisisLogisticsPassion.Major, 0)).Trigger(CrisisLogisticsSpecialty.Mining, CrisisLogisticsKind.Supply).Serialize();
        Check(DelegatedCrisisLogisticsTimingModel.Deserialize(fixture).Serialize() == fixture, "full XML equality and escaping");
        Check(DelegatedCrisisLogisticsTimingModel.Deserialize(fixture).StateDigest == empty.Assign(Person("a&b", 0, 5, CrisisLogisticsPassion.Major, 0)).Trigger(CrisisLogisticsSpecialty.Mining, CrisisLogisticsKind.Supply).StateDigest, "digest equality");
        Mutation(fixture, "version=\"1\"", "version=\"2\"", "version");
        Mutation(fixture, "tick=\"0\"", "tick=\"00\"", "numeric lexical form");
        Mutation(fixture, "steel=\"35\"", "steel=\"-1\"", "negative stock");
        Mutation(fixture, "name=\"Royalty\"", "name=\"Anomaly\"", "unsupported DLC");
        Mutation(fixture, "animal=\"false\"", "animal=\"False\"", "boolean");
        Mutation(fixture, "passion=\"Major\"", "passion=\"2\"", "enum lexical form");
        Mutation(fixture, "kind=\"Supply\"", "kind=\"Bogus\"", "invalid crisis kind");
        Mutation(fixture, "<dlc name=\"Royalty\" />", "<unknown />", "unknown element");
        Mutation(fixture, "<dlc name=\"Royalty\" />", "<dlc name=\"Royalty\" extra=\"1\" />", "extra attribute");
        Mutation(fixture, "<dlc name=\"Royalty\" />", "<dlc name=\"Royalty\"><x /></dlc>", "nested element");
        Mutation(fixture, "<dlc name=\"Royalty\" />", "<dlc name=\"Royalty\" /><dlc name=\"Royalty\" />", "duplicate DLC element");
        Mutation(paused.Serialize(), "<suspended site=\"Agriculture\" />", "<suspended site=\"Agriculture\" /><suspended site=\"Agriculture\" />", "duplicate suspension");
        Reject(delegate { DelegatedCrisisLogisticsTimingModel.Deserialize(fixture.Replace("steel=\"35\"", "steel=\"34\"")); }, "digest mismatch");
        Reject(delegate { DelegatedCrisisLogisticsTimingModel.Deserialize("<!DOCTYPE crisisLogisticsState [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + fixture); }, "DTD prohibited");
        Reject(delegate { DelegatedCrisisLogisticsTimingModel.Deserialize(null); }, "null XML");
        Reject(delegate { DelegatedCrisisLogisticsTimingModel.Deserialize(new string('x', 4000001)); }, "XML size");
    }
    public static int Main()
    {
        try { Run(); } catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
