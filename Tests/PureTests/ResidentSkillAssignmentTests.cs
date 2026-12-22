using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class ResidentSkillAssignmentTests
    {
        private static ResidentWorkSite Site(string id, ResidentWorkRole primary, int[] demand)
        { return new ResidentWorkSite(id, primary, demand); }

        private static ResidentSkillProfile Person(string id, string site, int[] skills, ResidentPassion[] passions, int health)
        { return new ResidentSkillProfile(id, site, (health & 1) != 0, (health & 2) != 0, (health & 4) != 0, skills, passions); }

        private static ResidentSkillProfile Person(string id, string site, int role, int skill, ResidentPassion passion, int health)
        {
            int[] skills = new int[6]; ResidentPassion[] passions = new ResidentPassion[6];
            skills[role] = skill; passions[role] = passion;
            return Person(id, site, skills, passions, health);
        }

        private static ResidentSkillAssignmentModel Single(int role, int hours, int demand, params ResidentSkillProfile[] people)
        {
            int[] needs = new int[6]; needs[role] = demand;
            return new ResidentSkillAssignmentModel(hours, new ResidentWorkSite[] { Site("A", (ResidentWorkRole)role, needs) }, people);
        }

        private static ResidentSkillAssignmentModel Sample()
        {
            return new ResidentSkillAssignmentModel(8,
                new ResidentWorkSite[] { Site("B", ResidentWorkRole.Mining, new int[] { 0, 1, 0, 0, 0, 0 }), Site("A", ResidentWorkRole.Farming, new int[] { 1, 0, 0, 1, 0, 1 }) },
                new ResidentSkillProfile[] {
                    Person("alice", "A", new int[] { 10, 2, 3, 7, 5, 6 }, new ResidentPassion[] { ResidentPassion.Major, ResidentPassion.None, ResidentPassion.Minor, ResidentPassion.Minor, ResidentPassion.None, ResidentPassion.None }, 0),
                    Person("bob", "A", new int[] { 4, 8, 2, 15, 3, 9 }, new ResidentPassion[] { ResidentPassion.None, ResidentPassion.Minor, ResidentPassion.None, ResidentPassion.Major, ResidentPassion.None, ResidentPassion.Minor }, 0),
                    Person("cara", "A", 5, 12, ResidentPassion.None, 0),
                    Person("dave", "B", 1, 20, ResidentPassion.Major, 0),
                    Person("eve", "B", 1, 20, ResidentPassion.Major, 1)
                });
        }

        private static string Snapshot(ResidentSkillAssignmentModel model)
        {
            StringBuilder result = new StringBuilder();
            foreach (ResidentWorkAssignment a in model.Assignments)
                result.Append(a.SiteId).Append('/').Append(a.ResidentId).Append('/').Append(a.Role).Append('/').Append(a.Throughput).Append(';');
            return result.ToString();
        }

        private static void Reject(string xml)
        {
            try { ResidentSkillAssignmentXmlCodec.Deserialize(xml); }
            catch (ArgumentException) { return; }
            catch (FormatException) { return; }
            catch (OverflowException) { return; }
            catch (XmlException) { return; }
            throw new Exception("Invalid XML was accepted");
        }

        // This digest detects accidental changes; rehashing tests validation independently.
        private static string Rehash(string xml)
        {
            const string marker = " digest=\"";
            int start = xml.IndexOf(marker, StringComparison.Ordinal);
            if (start < 0) throw new Exception("Missing digest");
            int end = xml.IndexOf('"', start + marker.Length);
            string payload = xml.Remove(start, end - start + 1);
            byte[] bytes;
            using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder hash = new StringBuilder();
            foreach (byte b in bytes) hash.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return payload.Insert(start, marker + hash + "\"");
        }

        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("resident-skill/" + name, test); };
            for (int role = 0; role < 6; role++)
            {
                int r = role;
                for (int skill = 0; skill <= 20; skill++)
                {
                    int s = skill;
                    add("skill-throughput-" + r + "-" + s, delegate {
                        ResidentSkillAssignmentModel m = Single(r, 8, 1, Person("worker", "A", r, s, ResidentPassion.Major, 0));
                        PureAssert.AreEqual(1, m.Assignments.Count);
                        PureAssert.AreEqual((ResidentWorkRole)r, m.Assignments[0].Role);
                        PureAssert.AreEqual(8 * (s + 1), m.Throughput("A", (ResidentWorkRole)r));
                        PureAssert.AreEqual(s, m.Residents[0].Skill((ResidentWorkRole)r));
                    });
                }
                add("ranking-and-ties-" + r, delegate {
                    ResidentSkillAssignmentModel m = Single(r, 1, 3,
                        Person("z", "A", r, 9, ResidentPassion.Major, 0), Person("b", "A", r, 10, ResidentPassion.Major, 0),
                        Person("a", "A", r, 10, ResidentPassion.Major, 0), Person("c", "A", r, 10, ResidentPassion.Minor, 0),
                        Person("d", "A", r, 11, ResidentPassion.None, 0));
                    PureAssert.AreEqual("d", m.Assignments[0].ResidentId); PureAssert.AreEqual("a", m.Assignments[1].ResidentId);
                    PureAssert.AreEqual("b", m.Assignments[2].ResidentId); PureAssert.AreEqual(34, m.Throughput("A", (ResidentWorkRole)r));
                });
                for (int health = 0; health < 8; health++)
                {
                    int h = health;
                    add("health-exclusion-" + r + "-" + h, delegate {
                        ResidentSkillProfile p = Person("worker", "A", r, 20, ResidentPassion.Major, h);
                        ResidentSkillAssignmentModel m = Single(r, 8, 1, p);
                        PureAssert.AreEqual(h == 0, p.Eligible); PureAssert.AreEqual(h == 0 ? 1 : 0, m.Staffed("A", (ResidentWorkRole)r));
                        PureAssert.AreEqual(h != 0, m.Understaffed("A", (ResidentWorkRole)r));
                        PureAssert.AreEqual(h == 0 ? 168 : 0, m.Throughput("A", (ResidentWorkRole)r));
                    });
                }
                for (int demand = 0; demand <= 4; demand++)
                {
                    int d = demand;
                    add("understaffed-" + r + "-" + d, delegate {
                        ResidentSkillAssignmentModel m = Single(r, 8, d, Person("a", "A", r, 3, ResidentPassion.None, 0), Person("b", "A", r, 2, ResidentPassion.None, 0));
                        PureAssert.AreEqual(Math.Min(2, d), m.Staffed("A", (ResidentWorkRole)r));
                        PureAssert.AreEqual(d > 2, m.Understaffed("A", (ResidentWorkRole)r));
                        PureAssert.AreEqual((r == 3 || r == 5) && d > 2, m.CriticalUnderstaffed("A"));
                    });
                }
            }
            add("critical-then-primary-and-no-double-assignment", delegate {
                ResidentWorkSite site = Site("A", ResidentWorkRole.Trading, new int[] { 1, 1, 1, 1, 1, 1 });
                List<ResidentSkillProfile> people = new List<ResidentSkillProfile>();
                for (int i = 0; i < 5; i++) people.Add(Person("p" + i, "A", i, 5, ResidentPassion.None, 0));
                ResidentSkillAssignmentModel m = new ResidentSkillAssignmentModel(8, new ResidentWorkSite[] { site }, people);
                ResidentWorkRole[] expected = { ResidentWorkRole.Medical, ResidentWorkRole.Guarding, ResidentWorkRole.Trading, ResidentWorkRole.Farming, ResidentWorkRole.Mining };
                HashSet<string> ids = new HashSet<string>();
                for (int i = 0; i < expected.Length; i++) { PureAssert.AreEqual(expected[i], m.Assignments[i].Role); PureAssert.IsTrue(ids.Add(m.Assignments[i].ResidentId)); }
                PureAssert.IsTrue(m.Understaffed("A", ResidentWorkRole.Crafting)); PureAssert.IsFalse(m.CriticalUnderstaffed("A"));
            });
            add("site-isolation-and-determinism", delegate {
                ResidentSkillAssignmentModel a = Sample();
                List<ResidentWorkSite> sites = new List<ResidentWorkSite>(a.Sites); sites.Reverse();
                List<ResidentSkillProfile> people = new List<ResidentSkillProfile>(a.Residents); people.Reverse();
                ResidentSkillAssignmentModel b = new ResidentSkillAssignmentModel(a.ShiftHours, sites, people);
                PureAssert.AreEqual(Snapshot(a), Snapshot(b)); PureAssert.AreEqual(a.StateDigest, b.StateDigest);
                PureAssert.AreEqual(ResidentSkillAssignmentXmlCodec.Serialize(a), ResidentSkillAssignmentXmlCodec.Serialize(b));
                PureAssert.AreEqual("A/bob/Medical/128;A/cara/Guarding/104;A/alice/Farming/88;B/dave/Mining/168;", Snapshot(a));
                foreach (ResidentWorkAssignment assignment in a.Assignments)
                    foreach (ResidentSkillProfile p in a.Residents) if (p.Id == assignment.ResidentId) PureAssert.AreEqual(p.SiteId, assignment.SiteId);
            });
            add("defensive-copies-and-repeat-snapshots", delegate {
                int[] skills = { 3, 4, 5, 6, 7, 8 }; ResidentPassion[] passions = { ResidentPassion.None, ResidentPassion.Minor, ResidentPassion.Major, ResidentPassion.None, ResidentPassion.None, ResidentPassion.None };
                int[] demand = { 1, 0, 0, 0, 0, 0 };
                ResidentSkillProfile person = Person("a", "A", skills, passions, 0); ResidentWorkSite site = Site("A", ResidentWorkRole.Farming, demand);
                ResidentSkillAssignmentModel a = new ResidentSkillAssignmentModel(8, new ResidentWorkSite[] { site }, new ResidentSkillProfile[] { person });
                string xml = ResidentSkillAssignmentXmlCodec.Serialize(a); string assignments = Snapshot(a);
                for (int i = 0; i < 6; i++) { skills[i] = 20; passions[i] = ResidentPassion.Major; demand[i] = 10; }
                for (int i = 0; i < 10; i++) {
                    ResidentSkillAssignmentModel next = new ResidentSkillAssignmentModel(8, a.Sites, a.Residents);
                    PureAssert.AreEqual(xml, ResidentSkillAssignmentXmlCodec.Serialize(next)); PureAssert.AreEqual(assignments, Snapshot(next));
                    a = ResidentSkillAssignmentXmlCodec.Deserialize(xml);
                }
                for (int i = 0; i < 6; i++) { PureAssert.AreEqual(i + 3, person.Skill((ResidentWorkRole)i)); PureAssert.AreEqual(i == 1 ? ResidentPassion.Minor : i == 2 ? ResidentPassion.Major : ResidentPassion.None, person.Passion((ResidentWorkRole)i)); }
                PureAssert.AreEqual(1, site.Demand(ResidentWorkRole.Farming)); PureAssert.AreEqual(0, site.Demand(ResidentWorkRole.Medical));
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<ResidentWorkAssignment>)a.Assignments).Clear(); });
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<ResidentSkillProfile>)a.Residents).Clear(); }); PureAssert.Throws<NotSupportedException>(delegate { ((IList<ResidentWorkSite>)a.Sites).Clear(); });
            });
            for (int hours = 1; hours <= 24; hours++)
            {
                int h = hours;
                add("xml-roundtrip-shift-" + h, delegate {
                    ResidentSkillAssignmentModel original = new ResidentSkillAssignmentModel(h, Sample().Sites, Sample().Residents);
                    string xml = ResidentSkillAssignmentXmlCodec.Serialize(original);
                    ResidentSkillAssignmentModel copy = ResidentSkillAssignmentXmlCodec.Deserialize(xml);
                    PureAssert.AreEqual(xml, ResidentSkillAssignmentXmlCodec.Serialize(copy)); PureAssert.AreEqual(original.StateDigest, copy.StateDigest);
                    PureAssert.AreEqual(Snapshot(original), Snapshot(copy)); PureAssert.AreEqual(h, copy.ShiftHours);
                    PureAssert.AreEqual(original.CriticalUnderstaffed("A"), copy.CriticalUnderstaffed("A"));
                });
            }
            add("xml-empty-and-escaped-identifiers", delegate {
                ResidentSkillAssignmentModel empty = new ResidentSkillAssignmentModel(1, new ResidentWorkSite[0], new ResidentSkillProfile[0]);
                string xml = ResidentSkillAssignmentXmlCodec.Serialize(empty); PureAssert.AreEqual(xml, ResidentSkillAssignmentXmlCodec.Serialize(ResidentSkillAssignmentXmlCodec.Deserialize(xml)));
                ResidentSkillAssignmentModel m = new ResidentSkillAssignmentModel(24, new ResidentWorkSite[] { Site("A<&\"", ResidentWorkRole.Farming, new int[] { 1, 0, 0, 0, 0, 0 }) }, new ResidentSkillProfile[] { Person("p<&\"", "A<&\"", 0, 20, ResidentPassion.Major, 0) });
                xml = ResidentSkillAssignmentXmlCodec.Serialize(m); ResidentSkillAssignmentModel copy = ResidentSkillAssignmentXmlCodec.Deserialize(xml);
                PureAssert.AreEqual(xml, ResidentSkillAssignmentXmlCodec.Serialize(copy)); PureAssert.AreEqual("p<&\"", copy.Assignments[0].ResidentId); PureAssert.AreEqual("A<&\"", copy.Assignments[0].SiteId);
            });
            string valid = ResidentSkillAssignmentXmlCodec.Serialize(Sample());
            string[,] changes = {
                { "version=\"1\"", "version=\"2\"" }, { "shiftHours=\"8\"", "shiftHours=\"9\"" },
                { "digest=\"", "digest=\"0" }, { "id=\"A\"", "id=\"C\"" },
                { "primary=\"Farming\"", "primary=\"Mining\"" }, { "d0=\"1\"", "d0=\"2\"" },
                { "d1=\"0\"", "d1=\"1\"" }, { "d2=\"0\"", "d2=\"1\"" },
                { "d3=\"1\"", "d3=\"2\"" }, { "d4=\"0\"", "d4=\"1\"" },
                { "d5=\"1\"", "d5=\"2\"" }, { "id=\"alice\"", "id=\"aaron\"" },
                { "site=\"A\"", "site=\"B\"" }, { "starving=\"false\"", "starving=\"true\"" },
                { "injured=\"false\"", "injured=\"true\"" }, { "deceased=\"false\"", "deceased=\"true\"" },
                { "s0=\"10\"", "s0=\"11\"" }, { "s1=\"2\"", "s1=\"1\"" },
                { "s2=\"3\"", "s2=\"4\"" }, { "s3=\"7\"", "s3=\"8\"" },
                { "s4=\"5\"", "s4=\"6\"" }, { "s5=\"6\"", "s5=\"7\"" },
                { "p0=\"Major\"", "p0=\"Minor\"" }, { "p1=\"None\"", "p1=\"Minor\"" },
                { "p2=\"Minor\"", "p2=\"Major\"" }, { "p3=\"Minor\"", "p3=\"Major\"" },
                { "p4=\"None\"", "p4=\"Major\"" }, { "p5=\"None\"", "p5=\"Major\"" }
            };
            for (int i = 0; i < changes.GetLength(0); i++)
            {
                int n = i; string from = changes[i, 0], to = changes[i, 1];
                add("xml-tamper-" + n, delegate { PureAssert.IsTrue(valid.Contains(from)); Reject(valid.Replace(from, to)); });
            }
            string[,] invalid = {
                { "version=\"1\"", "version=\"2\"" }, { "shiftHours=\"8\"", "shiftHours=\"0\"" },
                { "shiftHours=\"8\"", "shiftHours=\"25\"" }, { "shiftHours=\"8\"", "shiftHours=\"08\"" },
                { "primary=\"Farming\"", "primary=\"99\"" }, { "primary=\"Farming\"", "primary=\"farming\"" },
                { "d0=\"1\"", "d0=\"10001\"" }, { "d0=\"1\"", "d0=\"-1\"" },
                { "s0=\"10\"", "s0=\"21\"" }, { "s0=\"10\"", "s0=\"-1\"" },
                { "p0=\"Major\"", "p0=\"99\"" }, { "p0=\"Major\"", "p0=\"major\"" },
                { "starving=\"false\"", "starving=\"False\"" }, { "injured=\"false\"", "injured=\"0\"" },
                { "deceased=\"false\"", "deceased=\"yes\"" }, { "site=\"A\"", "site=\"missing\"" },
                { "id=\"alice\"", "id=\"\"" }, { "id=\"bob\"", "id=\"alice\"" },
                { "<ResidentSkillAssignment ", "<ResidentSkillAssignment extra=\"x\" " },
                { "<Site ", "<Site extra=\"x\" " }, { "<Resident ", "<Resident extra=\"x\" " },
                { "<Site ", "<Site xmlns=\"urn:test\" " }, { " />", "></Site>" },
                { "</ResidentSkillAssignment>", "<Unknown /></ResidentSkillAssignment>" },
                { "</ResidentSkillAssignment>", "<!-- comment --></ResidentSkillAssignment>" }
            };
            for (int i = 0; i < invalid.GetLength(0); i++)
            {
                int n = i; string from = invalid[i, 0], to = invalid[i, 1];
                add("xml-rehashed-invalid-" + n, delegate { PureAssert.IsTrue(valid.Contains(from)); Reject(Rehash(valid.Replace(from, to))); });
            }
            add("xml-dtd-and-truncated", delegate {
                Reject("<!DOCTYPE ResidentSkillAssignment [<!ENTITY x 'test'>]>" + valid);
                Reject(valid.Substring(0, valid.Length - 5)); Reject(" " + valid); Reject(valid + " ");
            });
            add("constructor-and-query-validation", delegate {
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Single(0, 0, 1); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Single(0, 25, 1); });
                PureAssert.Throws<ArgumentException>(delegate { Site("A", ResidentWorkRole.Farming, new int[5]); });
                PureAssert.Throws<ArgumentException>(delegate { Person("x", "A", new int[5], new ResidentPassion[6], 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Site("A", (ResidentWorkRole)6, new int[6]); });
                PureAssert.Throws<ArgumentException>(delegate { Single(0, 8, 1, Person("x", "missing", 0, 1, ResidentPassion.None, 0)); });
                ResidentSkillAssignmentModel m = Sample();
                PureAssert.Throws<ArgumentException>(delegate { m.Staffed("missing", ResidentWorkRole.Farming); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.Throughput("A", (ResidentWorkRole)(-1)); });
                PureAssert.Throws<ArgumentException>(delegate { new ResidentSkillAssignmentModel(8, new ResidentWorkSite[] { m.Sites[0], m.Sites[0] }, new ResidentSkillProfile[0]); });
            });
        }
    }
}
