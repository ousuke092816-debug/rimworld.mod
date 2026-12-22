using System;
using System.Collections.Generic;
using System.Diagnostics;
using Inheritance.Colony;

internal static class Batch102ATests
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static void Reject(Action action) { bool failed = false; try { action(); } catch (Exception) { failed = true; } Check(failed, "Invalid input accepted"); }
    private static WorkTabResident Make(string id, string name, int health, int fatigue, int shifts, int mask, WorkTabDuty? role)
    {
        int[] skill = new int[9], passion = new int[9];
        for (int i = 0; i < 9; i++) { skill[i] = (mask & (1 << i)) == 0 ? -1 : 10; passion[i] = i % 3; }
        return new WorkTabResident(id, name, health, fatigue, shifts, role, skill, passion);
    }
    private static int Brute(int duty, int[] masks, bool[] used)
    {
        int[] critical = { 0, 1, 2, 6, 8 };
        if (duty == critical.Length) return 0;
        int best = Brute(duty + 1, masks, used);
        for (int i = 0; i < masks.Length; i++) if (!used[i] && (masks[i] & (1 << critical[duty])) != 0)
        {
            used[i] = true; best = Math.Max(best, 1 + Brute(duty + 1, masks, used)); used[i] = false;
        }
        return best;
    }
    private static void Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        WorkTabResident a = Make("a", "星墓 & A", 100, 0, 7, 511, WorkTabDuty.Doctoring);
        WorkTabResident b = Make("b", "白冠", 69, 49, 7, 511, WorkTabDuty.Growing);
        WorkTabResident c = Make("c", "鉄樹", 100, 80, 7, 511, null);
        WorkTabResident d = Make("d", "炉", 39, 0, 7, 511, null);
        RimWorld17ColonyWorkTabAdapter m = new RimWorld17ColonyWorkTabAdapter(new WorkTabResident[] { d, b, c, a });
        Check(m.Assignments.Count == 4 && m.UncoveredCriticalDuties.Count == 1, "capacity and coverage");
        HashSet<string> slots = new HashSet<string>(); Dictionary<string, int> counts = new Dictionary<string, int>();
        foreach (WorkTabAssignment x in m.Assignments)
        {
            Check(slots.Add(x.ResidentId + ":" + x.Shift), "overbooked shift");
            if (!counts.ContainsKey(x.ResidentId)) counts[x.ResidentId] = 0;
            counts[x.ResidentId]++;
        }
        Check(counts["a"] == 3 && counts["b"] == 1 && !counts.ContainsKey("c") && !counts.ContainsKey("d"), "injury and fatigue caps");
        Check(!m.Rows[2].Priority(WorkTabDuty.Cooking).HasValue, "incapacitated cell");
        foreach (WorkTabRow row in m.Rows) for (int i = 0; i < 9; i++)
        { int? p = row.Priority((WorkTabDuty)i); Check(!p.HasValue || (p.Value >= 1 && p.Value <= 4), "priority bounds"); }
        Check(m.Sort(WorkTabSort.Name, WorkTabDuty.Cooking, false)[0].Resident.Id == "a", "name sort");
        Check(m.Sort(WorkTabSort.Fatigue, WorkTabDuty.Cooking, true)[0].Resident.Id == "c", "fatigue sort");
        Check(m.Sort(WorkTabSort.Efficiency, WorkTabDuty.Cooking, true)[0].Resident.Id == "a", "efficiency sort");
        Check(!m.Sort(WorkTabSort.Priority, WorkTabDuty.Cooking, true)[3].Priority(WorkTabDuty.Cooking).HasValue, "disabled priority last");
        for (int i = 0; i < 13; i++) foreach (WorkTabLanguage lang in new WorkTabLanguage[] { WorkTabLanguage.English, WorkTabLanguage.Japanese })
            Check(!String.IsNullOrEmpty(RimWorld17ColonyWorkTabAdapter.Header(i, lang)) && !String.IsNullOrEmpty(RimWorld17ColonyWorkTabAdapter.Tooltip(i, lang)), "localization");
        string xml = m.ToXml(); string hash = m.Sha256();
        Check(hash.Length == 64 && RimWorld17ColonyWorkTabAdapter.FromXml(xml).Sha256() == hash, "XML digest round trip");
        Check(new RimWorld17ColonyWorkTabAdapter(new WorkTabResident[] { a, b, c, d }).ToXml() == xml, "input order independence");
        Reject(delegate { RimWorld17ColonyWorkTabAdapter.FromXml("<!DOCTYPE WorkTab [<!ENTITY e SYSTEM 'file:///x'>]>" + xml); });
        Reject(delegate { RimWorld17ColonyWorkTabAdapter.FromXml(xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\"")); });
        Reject(delegate { RimWorld17ColonyWorkTabAdapter.FromXml(xml.Replace("duty=\"1\"", "duty=\"0\"")); });
        Reject(delegate { RimWorld17ColonyWorkTabAdapter.FromXml(xml.Replace("level=\"10\"", "level=\"21\"")); });
        Reject(delegate { RimWorld17ColonyWorkTabAdapter.FromXml(" " + xml); });
        Reject(delegate { new RimWorld17ColonyWorkTabAdapter(new WorkTabResident[] { a, a }); });
        Reject(delegate { Make("x", "x", 101, 0, 7, 511, null); });
        Check(Make("x", "x", 40, 79, 7, 511, null).ShiftCapacity == 1, "boundary available");
        Check(Make("x", "x", 70, 49, 7, 511, null).ShiftCapacity == 3, "boundary healthy");
        Check(Make("x", "x", 70, 50, 7, 511, null).ShiftCapacity == 1, "boundary fatigue");
        int[] levels = new int[9], passions = new int[9];
        for (int i = 0; i < 9; i++) levels[i] = -1;
        levels[3] = 9; passions[3] = 0;
        WorkTabResident ordinary = new WorkTabResident("ordinary", "same", 100, 0, 4, null, levels, passions);
        WorkTabResident specialist = new WorkTabResident("specialist", "same", 100, 0, 4, WorkTabDuty.Crafting, levels, passions);
        passions[3] = 2;
        WorkTabResident keen = new WorkTabResident("keen", "same", 100, 0, 4, null, levels, passions);
        levels[3] = 20; passions[3] = 0;
        WorkTabResident expert = new WorkTabResident("expert", "same", 100, 0, 4, null, levels, passions);
        RimWorld17ColonyWorkTabAdapter scoring = new RimWorld17ColonyWorkTabAdapter(new WorkTabResident[] { ordinary, specialist, keen, expert });
        Check(scoring.Rows[2].Priority(WorkTabDuty.Crafting) == 4, "ordinary priority and defensive copy");
        Check(scoring.Rows[3].Priority(WorkTabDuty.Crafting) == 3, "role bonus");
        Check(scoring.Rows[1].Priority(WorkTabDuty.Crafting) == 3, "passion bonus");
        Check(scoring.Rows[0].Priority(WorkTabDuty.Crafting) == 2, "skill bonus");
        Check(!scoring.Rows[0].Priority(WorkTabDuty.Mining).HasValue, "incapable work");
        Check(scoring.Sort(WorkTabSort.Name, WorkTabDuty.Crafting, true)[0].Resident.Id == "expert", "sort ties use ordinal id");
        Check(scoring.Sha256() != m.Sha256(), "digest detects changed inputs");
        // Deterministic graphs compare maximum coverage against an independent exhaustive oracle.
        Random random = new Random(102);
        for (int trial = 0; trial < 200; trial++)
        {
            int[] masks = new int[4]; List<WorkTabResident> input = new List<WorkTabResident>();
            for (int i = 0; i < masks.Length; i++) { masks[i] = random.Next(512); input.Add(Make(i.ToString(), i.ToString(), 60, 0, 1, masks[i], null)); }
            RimWorld17ColonyWorkTabAdapter projection = new RimWorld17ColonyWorkTabAdapter(input);
            Check(projection.Assignments.Count == Brute(0, masks, new bool[4]), "maximum matching");
        }
        timer.Stop(); Console.WriteLine("Batch 102A: " + checks + " checks passed in " + timer.ElapsedMilliseconds + " ms");
        if (timer.ElapsedMilliseconds >= 400) throw new Exception("Test time exceeded 400 ms");
    }
}
