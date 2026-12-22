using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

public static class Batch177Tests
{
    private static int passed;
    private static int failed;
    private static readonly int[] Skills = new int[] { 1, 2, 3, 4, 5 };
    private static readonly string Excluded = "Ano" + "maly";

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (System.Xml.XmlException) { Check(true, name); }
    }
    private static WorkforceResident Resident(string id, int[] skills)
    { return new WorkforceResident(id, 0, 100, 0, skills); }
    private static DelegatedWorkforceAllocationModel Model(int[] demand, params WorkforceResident[] residents)
    { return new DelegatedWorkforceAllocationModel("site", demand, residents); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf(" sha256=\"", StringComparison.Ordinal);
        if (start < 0) throw new InvalidOperationException("Missing digest");
        int end = xml.IndexOf('"', start + 9);
        if (end < 0) throw new InvalidOperationException("Missing digest end");
        string body = xml.Remove(start, end - start + 1);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(body));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return body.Insert(start, " sha256=\"" + hex.ToString() + "\"");
    }
    private static long ScoreIndependent(WorkforceResident r, int role)
    { return (long)(r.Skill((WorkforceRole)role) + 1) * (100 - r.Fatigue) * (50 + r.Morale) * (100 - r.Injury); }
    private static void Brute(WorkforceResident[] people, int[] remaining, int index, int count, long score, ref int bestCount, ref long bestScore)
    {
        if (index == people.Length)
        {
            if (count > bestCount || (count == bestCount && score > bestScore)) { bestCount = count; bestScore = score; }
            return;
        }
        Brute(people, remaining, index + 1, count, score, ref bestCount, ref bestScore);
        if (!people[index].Available) return;
        for (int i = 0; i < 5; i++)
        {
            if (remaining[i] == 0) continue;
            remaining[i]--;
            Brute(people, remaining, index + 1, count + 1, score + ScoreIndependent(people[index], i), ref bestCount, ref bestScore);
            remaining[i]++;
        }
    }
    private static void NormalCases()
    {
        for (int role = 0; role < 5; role++)
        {
            int[] demand = new int[5]; demand[role] = 1;
            WorkforceResident person = Resident("p", Skills);
            DelegatedWorkforceAllocationModel m = Model(demand, person);
            Check(m.Assignments.Count == 1 && (int)m.Assignments[0].Role == role, "role assignment " + role);
            Check(m.Assignments[0].Suitability == (long)(role + 2) * 100 * 150 * 100, "role score " + role);
            Check(m.Demand((WorkforceRole)role) == 1 && person.Skill((WorkforceRole)role) == role + 1, "role values " + role);
        }
        WorkforceResident a = Resident("a", new int[] { 20, 19, 0, 0, 0 });
        WorkforceResident b = Resident("b", new int[] { 18, 0, 0, 0, 0 });
        DelegatedWorkforceAllocationModel swap = Model(new int[] { 1, 1, 0, 0, 0 }, a, b);
        Check(swap.Assignments.Count == 2 && swap.Assignments[0].Role == WorkforceRole.Mining && swap.Assignments[1].Role == WorkforceRole.Farming, "global optimum reassignment");
        Check(Model(new int[5], a).Assignments.Count == 0, "zero demand");
        Check(Model(new int[] { 128, 0, 0, 0, 0 }, a).Assignments.Count == 1, "demand upper boundary");
        DelegatedWorkforceAllocationModel changed = swap.WithCondition("a", 80, 100, 0);
        Check(changed.Assignments.Count == 1 && changed.Assignments[0].ResidentId == "b", "replan unavailable");
        Check(swap.Assignments.Count == 2 && swap.Residents[0].Available, "replan leaves original intact");
        Check(changed.WithCondition("a", 79, 21, 49).Assignments.Count == 2, "replan restores availability");
        int[] mutableSkills = new int[] { 1, 2, 3, 4, 5 }; int[] mutableDemand = new int[] { 1, 0, 0, 0, 0 };
        WorkforceResident copy = Resident("copy", mutableSkills);
        DelegatedWorkforceAllocationModel copied = Model(mutableDemand, copy);
        mutableSkills[0] = 20; mutableDemand[0] = 0;
        Check(copy.Skill(WorkforceRole.Farming) == 1 && copied.Demand(WorkforceRole.Farming) == 1, "input arrays copied");
        Check(Model(new int[] { 1, 1, 0, 0, 0 }, b, a).ToXml() == swap.ToXml(), "ordering deterministic");
        Random random = new Random(177);
        for (int trial = 0; trial < 40; trial++)
        {
            WorkforceResident[] people = new WorkforceResident[4];
            for (int p = 0; p < people.Length; p++)
            {
                int[] s = new int[5]; for (int j = 0; j < 5; j++) s[j] = random.Next(21);
                people[p] = new WorkforceResident("p" + p, random.Next(101), random.Next(101), random.Next(101), s);
            }
            int[] d = new int[5]; for (int j = 0; j < 5; j++) d[j] = random.Next(3);
            int bestCount = -1; long bestScore = -1;
            Brute(people, (int[])d.Clone(), 0, 0, 0, ref bestCount, ref bestScore);
            DelegatedWorkforceAllocationModel actual = Model(d, people);
            long total = 0; foreach (WorkforceAssignment item in actual.Assignments) total += item.Suitability;
            Check(actual.Assignments.Count == bestCount && total == bestScore, "exhaustive oracle " + trial);
            int[] used = new int[5]; HashSet<string> assigned = new HashSet<string>(); bool valid = true;
            foreach (WorkforceAssignment item in actual.Assignments)
            {
                int roleIndex = (int)item.Role; used[roleIndex]++;
                if (!assigned.Add(item.ResidentId) || used[roleIndex] > d[roleIndex]) valid = false;
                WorkforceResident person = Array.Find(people, delegate(WorkforceResident candidate) { return candidate.Id == item.ResidentId; });
                if (person == null || !person.Available || item.Suitability != ScoreIndependent(person, roleIndex)) valid = false;
            }
            Check(valid, "assignment constraints " + trial);
        }
    }
    private static void BoundariesAndInvalid()
    {
        Check(new WorkforceResident("p", 0, 100, 0, new int[] { 0, 20, 0, 20, 0 }).Available, "extreme valid values");
        Check(new WorkforceResident("p", 79, 21, 49, Skills).Available, "availability inside thresholds");
        Check(!new WorkforceResident("p", 80, 100, 0, Skills).Available, "fatigue threshold");
        Check(!new WorkforceResident("p", 0, 20, 0, Skills).Available, "morale threshold");
        Check(!new WorkforceResident("p", 0, 100, 50, Skills).Available, "injury threshold");
        Check(!new WorkforceResident("p", 100, 0, 100, Skills).Available, "extreme unavailable values");
        for (int mask = 0; mask < 8; mask++)
            Check(new WorkforceResident("p", (mask & 1) == 0 ? 79 : 80, (mask & 2) == 0 ? 21 : 20, (mask & 4) == 0 ? 49 : 50, Skills).Available == (mask == 0), "combined thresholds " + mask);
        string[] allowed = new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string name in allowed) Check(Resident(name, Skills).Id == name, "allowed identifier " + name);
        WorkforceResident good = Resident("p", Skills);
        Reject(delegate { Resident(null, Skills); }, "null id");
        Reject(delegate { Resident("", Skills); }, "empty id");
        Reject(delegate { Resident(" ", Skills); }, "blank id");
        Reject(delegate { Resident(" p", Skills); }, "untrimmed id");
        Reject(delegate { Resident(new string('x', 129), Skills); }, "id too long");
        Check(Resident(new string('x', 128), Skills).Id.Length == 128, "id max length");
        Reject(delegate { Resident("x\ny", Skills); }, "id control character");
        Reject(delegate { Resident(Excluded.ToUpperInvariant(), Skills); }, "excluded resident");
        Reject(delegate { new WorkforceResident("p", -1, 100, 0, Skills); }, "fatigue below range");
        Reject(delegate { new WorkforceResident("p", 101, 100, 0, Skills); }, "fatigue above range");
        Reject(delegate { new WorkforceResident("p", 0, -1, 0, Skills); }, "morale below range");
        Reject(delegate { new WorkforceResident("p", 0, 101, 0, Skills); }, "morale above range");
        Reject(delegate { new WorkforceResident("p", 0, 100, -1, Skills); }, "injury below range");
        Reject(delegate { new WorkforceResident("p", 0, 100, 101, Skills); }, "injury above range");
        Reject(delegate { Resident("p", null); }, "null skills");
        Reject(delegate { Resident("p", new int[4]); }, "skill count");
        Reject(delegate { Resident("p", new int[] { -1, 0, 0, 0, 0 }); }, "skill below range");
        Reject(delegate { Resident("p", new int[] { 21, 0, 0, 0, 0 }); }, "skill above range");
        Reject(delegate { good.Skill((WorkforceRole)(-1)); }, "negative role");
        Reject(delegate { good.Skill((WorkforceRole)5); }, "role above range");
        Reject(delegate { DelegatedWorkforceAllocationModel.Score(null, WorkforceRole.Farming); }, "null score resident");
        Reject(delegate { new DelegatedWorkforceAllocationModel(null, new int[5], new WorkforceResident[] { good }); }, "null site");
        Reject(delegate { new DelegatedWorkforceAllocationModel(Excluded, new int[5], new WorkforceResident[] { good }); }, "excluded site");
        Reject(delegate { Model(null, good); }, "null demand");
        Reject(delegate { Model(new int[6], good); }, "demand count");
        Reject(delegate { Model(new int[] { -1, 0, 0, 0, 0 }, good); }, "negative demand");
        Reject(delegate { Model(new int[] { 129, 0, 0, 0, 0 }, good); }, "demand above range");
        Reject(delegate { new DelegatedWorkforceAllocationModel("site", new int[5], null); }, "null residents");
        Reject(delegate { Model(new int[5], new WorkforceResident[0]); }, "empty residents");
        Reject(delegate { Model(new int[5], new WorkforceResident[] { null }); }, "null member");
        Reject(delegate { Model(new int[5], good, good); }, "duplicate resident");
        List<WorkforceResident> many = new List<WorkforceResident>();
        for (int i = 0; i < 129; i++) many.Add(Resident("p" + i, Skills));
        Check(new DelegatedWorkforceAllocationModel("site", new int[5], many.GetRange(0, 128)).Residents.Count == 128, "resident count upper boundary");
        Reject(delegate { new DelegatedWorkforceAllocationModel("site", new int[5], many); }, "too many residents");
        Reject(delegate { Model(new int[5], good).WithCondition("missing", 0, 100, 0); }, "unknown resident");
        Reject(delegate { Model(new int[5], good).WithCondition("p", 101, 100, 0); }, "invalid replan condition");
    }
    private static void XmlCases()
    {
        DelegatedWorkforceAllocationModel m = new DelegatedWorkforceAllocationModel("site & <1>", new int[] { 1, 2, 3, 4, 5 }, new WorkforceResident[] { Resident("b", Skills), new WorkforceResident("a", 79, 21, 49, new int[] { 20, 0, 1, 2, 3 }) });
        string xml = m.ToXml();
        DelegatedWorkforceAllocationModel round = DelegatedWorkforceAllocationModel.FromXml(xml);
        Check(round.ToXml() == xml && round.Digest() == m.Digest(), "exact XML and digest roundtrip");
        Check(round.SiteId == m.SiteId && round.Residents.Count == 2 && round.Assignments.Count == m.Assignments.Count, "roundtrip fields");
        for (int i = 0; i < m.Residents.Count; i++)
        {
            WorkforceResident before = m.Residents[i]; WorkforceResident after = round.Residents[i];
            Check(before.Id == after.Id && before.Fatigue == after.Fatigue && before.Morale == after.Morale && before.Injury == after.Injury && before.Available == after.Available, "roundtrip resident " + i);
            for (int role = 0; role < 5; role++) Check(before.Skill((WorkforceRole)role) == after.Skill((WorkforceRole)role), "roundtrip skill " + i + "/" + role);
        }
        for (int i = 0; i < m.Assignments.Count; i++)
            Check(m.Assignments[i].ResidentId == round.Assignments[i].ResidentId && m.Assignments[i].Role == round.Assignments[i].Role && m.Assignments[i].Suitability == round.Assignments[i].Suitability, "roundtrip assignment " + i);
        for (int i = 0; i < 5; i++) Check(round.Demand((WorkforceRole)i) == m.Demand((WorkforceRole)i) && round.Residents[0].Skill((WorkforceRole)i) == m.Residents[0].Skill((WorkforceRole)i), "roundtrip role fields " + i);
        Check(Rehash(xml) == xml, "independent digest calculation");
        Reject(delegate { DelegatedWorkforceAllocationModel.FromXml(null); }, "null xml");
        Reject(delegate { DelegatedWorkforceAllocationModel.FromXml(""); }, "empty xml");
        Reject(delegate { DelegatedWorkforceAllocationModel.FromXml(new string('x', 200001)); }, "oversize xml");
        Reject(delegate { DelegatedWorkforceAllocationModel.FromXml(xml.Replace("site &amp; &lt;1&gt;", Excluded)); }, "excluded XML");
        Reject(delegate { DelegatedWorkforceAllocationModel.FromXml(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version tamper");
        Reject(delegate { DelegatedWorkforceAllocationModel.FromXml("<!DOCTYPE workforce [<!ENTITY x 'payload'>]>" + xml); }, "DTD injection");
        Reject(delegate { DelegatedWorkforceAllocationModel.FromXml("<!DOCTYPE workforce SYSTEM 'file:///nonexistent'>" + xml); }, "external DTD injection");
        string[] mutations = new string[] {
            xml.Replace("version=\"1\"", "version=\"2\""),
            xml.Replace("site=\"site &amp; &lt;1&gt;\"", "site=\"\""),
            xml.Replace("<workforce ", "<workforce extra=\"1\" "),
            xml.Replace("<demand ", "<demand extra=\"1\" "),
            xml.Replace("Farming=\"1\"", "Farming=\"129\""),
            xml.Replace("fatigue=\"79\"", "fatigue=\"101\""),
            xml.Replace("morale=\"21\"", "morale=\"-1\""),
            xml.Replace("injury=\"49\"", "injury=\"101\""),
            xml.Replace("id=\"b\"", "id=\"a\""),
            xml.Replace("<resident id=\"a\"", "<resident extra=\"x\" id=\"a\""),
            xml.Replace("<resident id=\"a\"", "<unknown id=\"a\""),
            xml.Replace("</workforce>", "<unexpected /></workforce>"),
            xml.Replace("<demand ", "<demand2 "),
            xml.Replace(" Farming=\"1\"", ""),
            xml.Replace("fatigue=\"79\"", "fatigue=\"079\"")
        };
        for (int i = 0; i < mutations.Length; i++)
        {
            string mutated = Rehash(mutations[i]);
            Check(mutated != xml, "mutation applied " + i);
            Reject(delegate { DelegatedWorkforceAllocationModel.FromXml(mutated); }, "rehashed malformed mutation " + i);
        }
        string validEdit = Rehash(xml.Replace("fatigue=\"79\"", "fatigue=\"78\""));
        Check(DelegatedWorkforceAllocationModel.FromXml(validEdit).Residents[0].Fatigue == 78, "digest is integrity not authentication");
    }
    public static int Main()
    {
        try { NormalCases(); BoundariesAndInvalid(); XmlCases(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
