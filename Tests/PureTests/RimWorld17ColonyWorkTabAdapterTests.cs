using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class RimWorld17ColonyWorkTabAdapterTests
    {
        private static readonly WorkTabDuty[] Critical = { WorkTabDuty.Doctoring, WorkTabDuty.Growing, WorkTabDuty.Cooking, WorkTabDuty.Hauling, WorkTabDuty.Guarding };
        private static readonly string[] En = { "Name", "Efficiency", "Fatigue", "Priority", "Doctoring", "Growing", "Cooking", "Crafting", "Construction", "Mining", "Hauling", "Research", "Guarding" };
        private static readonly string[] Ja = { "名前", "効率", "疲労", "優先度", "医療", "栽培", "調理", "工芸", "建設", "採掘", "運搬", "研究", "警備" };

        private static int[] Fill(int value)
        { int[] a = new int[9]; for (int i = 0; i < a.Length; i++) a[i] = value; return a; }
        private static WorkTabResident Resident(string id, string name, int health, int fatigue, int mask, int[] skills, int[] passions, WorkTabDuty? role)
        { return new WorkTabResident(id, name, health, fatigue, mask, role, skills, passions); }
        private static WorkTabResident Resident(string id, int health, int fatigue, int mask, int skill)
        { return Resident(id, id, health, fatigue, mask, Fill(skill), Fill(0), null); }
        private static RimWorld17ColonyWorkTabAdapter Model(params WorkTabResident[] people)
        { return new RimWorld17ColonyWorkTabAdapter(people); }
        private static int BestCoverage(WorkTabResident[] people, int duty, int[] used)
        {
            if (duty == Critical.Length) return 0;
            int best = BestCoverage(people, duty + 1, used);
            for (int p = 0; p < people.Length; p++)
            {
                WorkTabResident r = people[p];
                if (r.Skill(Critical[duty]) < 0 || used[p] >= r.ShiftCapacity) continue;
                int available = 0;
                for (int s = 0; s < 3; s++) if ((r.ShiftMask & (1 << s)) != 0) available++;
                if (used[p] >= available) continue;
                used[p]++;
                best = Math.Max(best, 1 + BestCoverage(people, duty + 1, used));
                used[p]--;
            }
            return best;
        }
        private static void CheckCoverage(WorkTabResident[] people)
        {
            RimWorld17ColonyWorkTabAdapter m = Model(people);
            PureAssert.AreEqual(BestCoverage(people, 0, new int[people.Length]), m.Assignments.Count);
            PureAssert.AreEqual(5, m.Assignments.Count + m.UncoveredCriticalDuties.Count);
            HashSet<string> slots = new HashSet<string>();
            HashSet<WorkTabDuty> duties = new HashSet<WorkTabDuty>();
            foreach (WorkTabAssignment a in m.Assignments)
            {
                PureAssert.IsTrue(duties.Add(a.Duty));
                PureAssert.IsTrue(slots.Add(a.ResidentId + ":" + a.Shift));
                WorkTabResident r = Array.Find(people, delegate(WorkTabResident x) { return x.Id == a.ResidentId; });
                PureAssert.IsNotNull(r);
                PureAssert.IsTrue(r.Skill(a.Duty) >= 0 && r.ShiftCapacity > 0 && (r.ShiftMask & (1 << a.Shift)) != 0);
                WorkTabRow row = Array.Find(new List<WorkTabRow>(m.Rows).ToArray(), delegate(WorkTabRow x) { return x.Resident.Id == a.ResidentId; });
                PureAssert.AreEqual((int?)1, row.Priority(a.Duty));
            }
            foreach (WorkTabDuty d in m.UncoveredCriticalDuties) PureAssert.IsTrue(duties.Add(d));
        }
        private static string Ids(IList<WorkTabRow> rows)
        { string s = ""; foreach (WorkTabRow row in rows) s += row.Resident.Id; return s; }
        private static void Reject(string xml)
        { PureAssert.Throws<Exception>(delegate { RimWorld17ColonyWorkTabAdapter.FromXml(xml); }); }

        public static void Register(TestSuiteRunner runner)
        {
            for (int duty = 0; duty < 9; duty++)
            {
                int d = duty;
                foreach (int level in new int[] { -1, 0, 9, 10, 19, 20 })
                {
                    int l = level;
                    runner.Add("102B priority duty " + d + " level " + l, delegate {
                        int[] skills = Fill(-1); skills[d] = l;
                        WorkTabRow row = Model(Resident("a", "a", 100, 0, 1, skills, Fill(0), null)).Rows[0];
                        int? p = row.Priority((WorkTabDuty)d);
                        bool critical = Array.IndexOf(Critical, (WorkTabDuty)d) >= 0;
                        int? expected = l < 0 ? (int?)null : critical ? (int?)1 : l >= 20 ? (int?)2 : l >= 10 ? (int?)3 : (int?)4;
                        PureAssert.AreEqual(expected, p);
                        if (p.HasValue) PureAssert.IsTrue(p.Value >= 1 && p.Value <= 4);
                    });
                }
            }
            for (int i = 0; i < 13; i++)
            {
                int column = i;
                runner.Add("102B bilingual header " + i, delegate {
                    PureAssert.AreEqual(En[column], RimWorld17ColonyWorkTabAdapter.Header(column, WorkTabLanguage.English));
                    PureAssert.AreEqual(Ja[column], RimWorld17ColonyWorkTabAdapter.Header(column, WorkTabLanguage.Japanese));
                    PureAssert.IsTrue(RimWorld17ColonyWorkTabAdapter.Tooltip(column, WorkTabLanguage.English).StartsWith(En[column], StringComparison.Ordinal));
                    PureAssert.IsTrue(RimWorld17ColonyWorkTabAdapter.Tooltip(column, WorkTabLanguage.Japanese).StartsWith(Ja[column], StringComparison.Ordinal));
                });
            }
            foreach (int health in new int[] { 0, 39, 40, 69, 70, 100 })
                foreach (int fatigue in new int[] { 0, 49, 50, 79, 80, 100 })
                {
                    int h = health, f = fatigue;
                    runner.Add("102B health " + h + " fatigue " + f, delegate {
                        WorkTabResident r = Resident("a", h, f, 7, 10);
                        int capacity = h < 40 || f >= 80 ? 0 : h < 70 || f >= 50 ? 1 : 3;
                        PureAssert.AreEqual(capacity, r.ShiftCapacity);
                        PureAssert.AreEqual(h * (100 - f) / 100, r.Efficiency);
                        RimWorld17ColonyWorkTabAdapter m = Model(r);
                        PureAssert.AreEqual(capacity, m.Assignments.Count);
                        foreach (WorkTabDuty d in Enum.GetValues(typeof(WorkTabDuty)))
                        { int? p = m.Rows[0].Priority(d); PureAssert.AreEqual(capacity == 0, !p.HasValue); }
                    });
                }
            for (int mask = 0; mask < 8; mask++)
            {
                int bits = mask;
                runner.Add("102B shift mask " + bits, delegate {
                    WorkTabResident r = Resident("a", 100, 0, bits, 1);
                    CheckCoverage(new WorkTabResident[] { r });
                    int count = 0; for (int s = 0; s < 3; s++) if ((bits & (1 << s)) != 0) count++;
                    PureAssert.AreEqual(count, Model(r).Assignments.Count);
                });
            }
            for (int seed = 0; seed < 48; seed++)
            {
                int value = seed;
                runner.Add("102B maximum matching scenario " + value, delegate {
                    Random random = new Random(value + 700);
                    WorkTabResident[] people = new WorkTabResident[4];
                    for (int p = 0; p < people.Length; p++)
                    {
                        int[] skills = Fill(-1);
                        foreach (WorkTabDuty d in Critical) if (random.Next(2) == 0) skills[(int)d] = random.Next(21);
                        people[p] = Resident("p" + p, "n" + p, random.Next(2) == 0 ? 60 : 100, random.Next(3) == 0 ? 80 : 0, random.Next(8), skills, Fill(0), null);
                    }
                    CheckCoverage(people);
                });
            }
            runner.Add("102B augmenting path preserves scarce doctor", delegate {
                int[] flexible = Fill(-1), doctor = Fill(-1);
                flexible[0] = 20; flexible[1] = 20; doctor[0] = 0;
                RimWorld17ColonyWorkTabAdapter m = Model(Resident("a", "a", 100, 0, 1, flexible, Fill(0), null), Resident("b", "b", 100, 0, 1, doctor, Fill(0), null));
                PureAssert.AreEqual(2, m.Assignments.Count);
                PureAssert.AreEqual("b", m.Assignments[0].ResidentId);
                PureAssert.AreEqual("a", m.Assignments[1].ResidentId);
            });
            runner.Add("102B score boundaries passion and role", delegate {
                int[] skills = Fill(-1), passions = Fill(0); skills[3] = 8;
                WorkTabResident a = Resident("a", "a", 100, 0, 1, skills, passions, null);
                passions[3] = 2;
                WorkTabResident b = Resident("b", "b", 100, 0, 1, skills, passions, null);
                WorkTabResident c = Resident("c", "c", 100, 0, 1, skills, passions, WorkTabDuty.Crafting);
                PureAssert.AreEqual((int?)4, Model(a).Rows[0].Priority(WorkTabDuty.Crafting));
                PureAssert.AreEqual((int?)3, Model(b).Rows[0].Priority(WorkTabDuty.Crafting));
                PureAssert.AreEqual((int?)3, Model(c).Rows[0].Priority(WorkTabDuty.Crafting));
                skills[3] = 12;
                PureAssert.AreEqual((int?)2, Model(Resident("d", "d", 100, 0, 1, skills, passions, WorkTabDuty.Crafting)).Rows[0].Priority(WorkTabDuty.Crafting));
            });
            foreach (WorkTabSort sort in Enum.GetValues(typeof(WorkTabSort)))
                foreach (bool descending in new bool[] { false, true })
                {
                    WorkTabSort column = sort; bool desc = descending;
                    runner.Add("102B stable tie sorting " + column + " " + desc, delegate {
                        RimWorld17ColonyWorkTabAdapter m = Model(Resident("c", "same", 100, 0, 1, Fill(0), Fill(0), null), Resident("a", "same", 100, 0, 1, Fill(0), Fill(0), null), Resident("b", "same", 100, 0, 1, Fill(0), Fill(0), null));
                        PureAssert.AreEqual("abc", Ids(m.Sort(column, WorkTabDuty.Crafting, desc)));
                        PureAssert.AreEqual("abc", Ids(m.Sort(column, WorkTabDuty.Crafting, desc)));
                        PureAssert.AreEqual("abc", Ids(m.Rows));
                    });
                }
            runner.Add("102B sorting values and unavailable last", delegate {
                int[] noCraft = Fill(0); noCraft[3] = -1;
                RimWorld17ColonyWorkTabAdapter m = Model(Resident("a", "Zulu", 100, 0, 1, Fill(0), Fill(0), null), Resident("b", "Alpha", 80, 20, 1, Fill(20), Fill(0), null), Resident("c", "Mike", 100, 40, 1, noCraft, Fill(0), null));
                PureAssert.AreEqual("bca", Ids(m.Sort(WorkTabSort.Name, WorkTabDuty.Crafting, false)));
                PureAssert.AreEqual("acb", Ids(m.Sort(WorkTabSort.Name, WorkTabDuty.Crafting, true)));
                PureAssert.AreEqual("cba", Ids(m.Sort(WorkTabSort.Efficiency, WorkTabDuty.Crafting, false)));
                PureAssert.AreEqual("abc", Ids(m.Sort(WorkTabSort.Fatigue, WorkTabDuty.Crafting, false)));
                PureAssert.AreEqual("bac", Ids(m.Sort(WorkTabSort.Priority, WorkTabDuty.Crafting, false)));
                PureAssert.AreEqual("abc", Ids(m.Sort(WorkTabSort.Priority, WorkTabDuty.Crafting, true)));
            });
            runner.Add("102B reconstruct and XML repeated idempotence", delegate {
                WorkTabResident[] people = { Resident("b", "星墓 & <炉>", 80, 10, 5, Fill(10), Fill(2), WorkTabDuty.Guarding), Resident("a", 100, 0, 7, 20) };
                RimWorld17ColonyWorkTabAdapter m = Model(people);
                string xml = m.ToXml(), hash = m.Sha256();
                PureAssert.AreEqual(64, hash.Length);
                PureAssert.AreEqual(xml, Model(people[1], people[0]).ToXml());
                PureAssert.IsTrue(xml.Contains("&amp;") && xml.Contains("&lt;"));
                for (int i = 0; i < 3; i++) { m = RimWorld17ColonyWorkTabAdapter.FromXml(xml); PureAssert.AreEqual(xml, m.ToXml()); PureAssert.AreEqual(hash, m.Sha256()); }
                PureAssert.AreEqual("星墓 & <炉>", m.Residents[1].Name);
                CheckCoverage(people);
            });
            runner.Add("102B empty XML round trip", delegate { string xml = Model().ToXml(); PureAssert.AreEqual(xml, RimWorld17ColonyWorkTabAdapter.FromXml(xml).ToXml()); PureAssert.AreEqual(5, Model().UncoveredCriticalDuties.Count); });
            runner.Add("102B constructor clones skill and passion arrays", delegate {
                int[] skills = Fill(10), passions = Fill(1); WorkTabResident r = Resident("a", "a", 100, 0, 1, skills, passions, null);
                string before = Model(r).ToXml(); skills[0] = -1; passions[0] = 2;
                PureAssert.AreEqual(10, r.Skill(WorkTabDuty.Doctoring)); PureAssert.AreEqual(1, r.Passion(WorkTabDuty.Doctoring)); PureAssert.AreEqual(before, Model(r).ToXml());
            });
            runner.Add("102B invalid constructor inputs", delegate {
                PureAssert.Throws<ArgumentException>(delegate { Resident("", 100, 0, 1, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Resident("a", -1, 0, 1, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Resident("a", 100, 101, 1, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Resident("a", 100, 0, 8, 0); });
                PureAssert.Throws<ArgumentException>(delegate { Resident("a", 100, 0, 1, 21); });
                PureAssert.Throws<ArgumentException>(delegate { Resident("a", "a", 100, 0, 1, Fill(0), Fill(3), null); });
                PureAssert.Throws<ArgumentException>(delegate { Model(Resident("a", 100, 0, 1, 0), Resident("a", 100, 0, 1, 0)); });
            });
            runner.Add("102B invalid header and sort inputs", delegate {
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { RimWorld17ColonyWorkTabAdapter.Header(-1, WorkTabLanguage.English); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { RimWorld17ColonyWorkTabAdapter.Header(13, WorkTabLanguage.English); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { RimWorld17ColonyWorkTabAdapter.Header(0, (WorkTabLanguage)2); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Model().Sort((WorkTabSort)4, WorkTabDuty.Cooking, false); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Model().Sort(WorkTabSort.Name, (WorkTabDuty)9, false); });
            });
            string canonical = Model(Resident("a", 100, 0, 1, 0)).ToXml();
            string[] altered = {
                canonical.Replace("version=\"1\"", "version=\"2\""),
                canonical.Replace("<WorkTab", "<WorkTab extra=\"1\""),
                canonical.Replace("<Resident ", "<Resident extra=\"1\" "),
                canonical.Replace("<Skill ", "<Skill extra=\"1\" "),
                canonical.Replace("duty=\"0\"", "duty=\"1\""),
                canonical.Replace("level=\"0\"", "level=\"21\""),
                canonical.Replace("passion=\"0\"", "passion=\"3\""),
                canonical.Replace("health=\"100\"", "health=\"101\""),
                canonical.Replace("fatigue=\"0\"", "fatigue=\"-1\""),
                canonical.Replace("shifts=\"1\"", "shifts=\"8\""),
                canonical.Replace("role=\"none\"", "role=\"9\""),
                canonical.Replace("health=\"100\"", "health=\"0100\""),
                canonical.Replace("<Skill duty=\"0\" level=\"0\" passion=\"0\" />", ""),
                canonical.Replace("</WorkTab>", "<Unknown /></WorkTab>"),
                canonical.Replace("</Resident>", "<Skill duty=\"9\" level=\"0\" passion=\"0\" /></Resident>"),
                " " + canonical, canonical + " ",
                canonical.Replace("<Resident", "<!--comment--><Resident"),
                "<!DOCTYPE WorkTab [<!ENTITY x 'x'>]>" + canonical,
                canonical.Replace("</WorkTab>", "</Wrong>"),
                canonical.Replace("id=\"a\"", "id=\"\""),
                canonical.Replace("version=\"1\"", "version=\"01\"")
            };
            for (int i = 0; i < altered.Length; i++)
            {
                int index = i; string xml = altered[i];
                runner.Add("102B reject XML mutation " + index, delegate { PureAssert.AreNotEqual(canonical, xml); Reject(xml); });
            }
            runner.Add("102B reject null and oversized XML", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { RimWorld17ColonyWorkTabAdapter.FromXml(null); });
                // At the supported boundary malformed content must reach XML validation.
                PureAssert.Throws<XmlException>(delegate { RimWorld17ColonyWorkTabAdapter.FromXml(new string('x', 2000001)); });
                PureAssert.Throws<XmlException>(delegate { RimWorld17ColonyWorkTabAdapter.FromXml(new string('x', 3500000)); });
                PureAssert.Throws<ArgumentException>(delegate { RimWorld17ColonyWorkTabAdapter.FromXml(new string('x', 3500001)); });
            });
        }
    }
}
