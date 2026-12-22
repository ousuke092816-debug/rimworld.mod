using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class ResidentPolicyAndMoraleTests
    {
        private static ResidentPolicyPreset Policy(string suffix)
        { return new ResidentPolicyPreset("food" + suffix, "apparel" + suffix, "medical" + suffix, "work" + suffix); }

        private static void AssertPolicy(ResidentPolicyPreset p, string suffix)
        {
            PureAssert.AreEqual("food" + suffix, p.FoodPolicy);
            PureAssert.AreEqual("apparel" + suffix, p.ApparelPolicy);
            PureAssert.AreEqual("medical" + suffix, p.MedicalPolicy);
            PureAssert.AreEqual("work" + suffix, p.WorkSchedulePolicy);
        }

        private static ResidentPolicyAndMoraleModel Sample()
        {
            ResidentPolicyAndMoraleModel m = new ResidentPolicyAndMoraleModel();
            m.SetSitePolicy("A", Policy("A")); m.SetSitePolicy("B", Policy("B"));
            m.AddResident("alice", "culture1", "A", 50, 0);
            m.AddResident("bob", "culture2", "A", 70, 0);
            m.SetResidentPolicy("bob", Policy("override"));
            m.AddKinship(new KinshipEdge("alice", "bob", KinshipKind.Parent));
            m.AddKinship(new KinshipEdge("outsider", "alice", KinshipKind.Spouse));
            return m;
        }

        private static void Reject(string xml)
        {
            bool rejected = false;
            try { ResidentPolicyMoraleXmlCodec.Deserialize(xml); }
            catch (ArgumentException) { rejected = true; }
            catch (FormatException) { rejected = true; }
            catch (InvalidOperationException) { rejected = true; }
            catch (KeyNotFoundException) { rejected = true; }
            catch (OverflowException) { rejected = true; }
            catch (XmlException) { rejected = true; }
            PureAssert.IsTrue(rejected);
        }

        // Recompute the unkeyed digest so malformed data must also fail structural or canonical validation.
        private static string Rehash(string xml)
        {
            int start = xml.IndexOf("<state", StringComparison.Ordinal);
            int end = xml.IndexOf("</state>", StringComparison.Ordinal) + "</state>".Length;
            string payload = xml.Substring(start, end - start);
            byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder b = new StringBuilder();
            foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
            return "<residentPolicyMorale digest=\"" + b + "\">" + payload + "</residentPolicyMorale>";
        }

        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("resident-policy-morale/" + name, test); };
            add("preset-clone-and-site-independence", delegate {
                ResidentPolicyAndMoraleModel m = Sample(); ResidentPolicyPreset original = Policy("X"), clone = original.Clone();
                PureAssert.IsFalse(Object.ReferenceEquals(original, clone)); AssertPolicy(clone, "X");
                m.SetSitePolicy("A", original); m.CloneSitePolicy("A", "B");
                PureAssert.IsFalse(Object.ReferenceEquals(m.SitePolicy("A"), m.SitePolicy("A")));
                m.SetSitePolicy("A", Policy("changed")); AssertPolicy(m.SitePolicy("B"), "X");
                AssertPolicy(m.EffectivePolicy("alice"), "changed"); AssertPolicy(m.EffectivePolicy("bob"), "override");
                m.UseSitePolicy("bob"); AssertPolicy(m.EffectivePolicy("bob"), "changed");
                m.MoveResident("bob", "B", false); AssertPolicy(m.EffectivePolicy("bob"), "X");
            });
            for (int axis = 0; axis < 4; axis++)
            {
                int a = axis;
                add("policy-axis-" + a, delegate {
                    string[] values = { "food", "apparel", "medical", "work" }; values[a] = "changed";
                    ResidentPolicyAndMoraleModel m = Sample();
                    m.SetResidentPolicy("alice", new ResidentPolicyPreset(values[0], values[1], values[2], values[3]));
                    ResidentPolicyPreset p = m.EffectivePolicy("alice");
                    PureAssert.AreEqual(values[0], p.FoodPolicy); PureAssert.AreEqual(values[1], p.ApparelPolicy);
                    PureAssert.AreEqual(values[2], p.MedicalPolicy); PureAssert.AreEqual(values[3], p.WorkSchedulePolicy);
                    ResidentPolicyAndMoraleModel copy = ResidentPolicyMoraleXmlCodec.Deserialize(ResidentPolicyMoraleXmlCodec.Serialize(m));
                    p = copy.EffectivePolicy("alice"); PureAssert.AreEqual(values[0], p.FoodPolicy); PureAssert.AreEqual(values[1], p.ApparelPolicy);
                    PureAssert.AreEqual(values[2], p.MedicalPolicy); PureAssert.AreEqual(values[3], p.WorkSchedulePolicy);
                    AssertPolicy(copy.SitePolicy("A"), "A");
                });
            }
            add("kinship-preserved-across-updates-and-reload", delegate {
                ResidentPolicyAndMoraleModel m = Sample();
                m.AddKinship(new KinshipEdge("bob", "alice", KinshipKind.Child));
                m.AddKinship(new KinshipEdge("alice", "remote", KinshipKind.Sibling));
                string before = String.Join("|", EdgeStrings(m));
                IList<KinshipEdge> links = m.KinshipLinks();
                PureAssert.Throws<NotSupportedException>(delegate { links.Clear(); });
                m.SetSitePolicy("A", Policy("new")); m.SetResidentPolicy("alice", Policy("personal"));
                m.MoveResident("alice", "B", true); m.AdvanceDay("alice", 1, 0, false, 0, 24);
                PureAssert.AreEqual(before, String.Join("|", EdgeStrings(m)));
                ResidentPolicyAndMoraleModel copy = ResidentPolicyMoraleXmlCodec.Deserialize(ResidentPolicyMoraleXmlCodec.Serialize(m));
                PureAssert.AreEqual(before, String.Join("|", EdgeStrings(copy)));
                PureAssert.AreEqual("B", copy.Resident("alice").SiteId); PureAssert.IsTrue(copy.Resident("alice").InCustody);
                AssertPolicy(copy.EffectivePolicy("alice"), "personal");
                copy.MoveResident("alice", "A", false); copy.UseSitePolicy("alice"); copy.AdvanceDay("alice", 2, 100, true, 100, 0);
                PureAssert.AreEqual(before, String.Join("|", EdgeStrings(copy)));
                PureAssert.AreEqual(before, String.Join("|", EdgeStrings(m)));
            });
            add("kinship-validation", delegate {
                ResidentPolicyAndMoraleModel m = Sample();
                PureAssert.Throws<ArgumentException>(delegate { new KinshipEdge("a", "a", KinshipKind.Parent); });
                PureAssert.Throws<ArgumentException>(delegate { new KinshipEdge("a", "b", (KinshipKind)99); });
                PureAssert.Throws<ArgumentException>(delegate { m.AddKinship(new KinshipEdge("alice", "bob", KinshipKind.Parent)); });
                PureAssert.Throws<ArgumentNullException>(delegate { m.AddKinship(null); });
            });
            for (int morale = 0; morale <= 100; morale += 5)
            {
                int initial = morale;
                add("bounds-shortage-" + initial, delegate {
                    ResidentPolicyAndMoraleModel m = Sample(); m.AddResident("test", "culture1", "B", initial, 0);
                    m.AdvanceDay("test", 1, 0, false, 0, 24);
                    PureAssert.AreEqual(Math.Max(0, initial - 21), m.Resident("test").Morale);
                });
                add("bounds-positive-" + initial, delegate {
                    ResidentPolicyAndMoraleModel m = Sample(); m.AddResident("test", "culture1", "B", initial, 0);
                    m.AdvanceDay("test", 1, 100, true, 100, 0);
                    PureAssert.AreEqual(Math.Min(100, initial + 8), m.Resident("test").Morale);
                });
            }
            for (int harmony = 0; harmony <= 100; harmony += 10)
            {
                int h = harmony;
                add("multiculture-harmony-" + h, delegate {
                    ResidentPolicyAndMoraleModel m = Sample();
                    // One local and one absent relative cancel; distinct cultures unlock the harmony bonus.
                    m.AdvanceDay("alice", 1, 50, false, h, 8);
                    PureAssert.AreEqual(50 + h / 25, m.Resident("alice").Morale);
                    m.MoveResident("bob", "B", false);
                    m.AdvanceDay("alice", 2, 50, false, h, 8);
                    PureAssert.AreEqual(48 + h / 25, m.Resident("alice").Morale);
                });
            }
            for (int food = 0; food <= 100; food += 5)
            {
                int f = food;
                add("food-shortage-effect-" + f, delegate {
                    ResidentPolicyAndMoraleModel m = Sample(); m.AddResident("test", "culture1", "B", 50, 0);
                    m.AdvanceDay("test", 1, f, false, 0, 8);
                    PureAssert.AreEqual(50 + (f - 50) / 10, m.Resident("test").Morale);
                });
            }
            for (int hours = 0; hours <= 24; hours++)
            {
                int h = hours;
                add("work-hours-" + h, delegate {
                    ResidentPolicyAndMoraleModel m = Sample(); m.AddResident("test", "culture1", "B", 50, 0);
                    m.AdvanceDay("test", 1, 50, false, 0, h);
                    PureAssert.AreEqual(50 - Math.Max(0, h - 8), m.Resident("test").Morale);
                });
            }
            add("day-retry-and-skips-leave-state-unchanged", delegate {
                ResidentPolicyAndMoraleModel m = Sample(); m.AdvanceDay("alice", 1, 50, true, 75, 8);
                string after = m.StateDigest;
                PureAssert.Throws<InvalidOperationException>(delegate { m.AdvanceDay("alice", 1, 50, true, 75, 8); });
                PureAssert.AreEqual(after, m.StateDigest);
                PureAssert.Throws<InvalidOperationException>(delegate { m.AdvanceDay("alice", 3, 50, true, 75, 8); });
                PureAssert.AreEqual(after, m.StateDigest);
                ResidentPolicyAndMoraleModel copy = ResidentPolicyMoraleXmlCodec.Deserialize(ResidentPolicyMoraleXmlCodec.Serialize(m));
                PureAssert.Throws<InvalidOperationException>(delegate { copy.AdvanceDay("alice", 1, 50, true, 75, 8); });
                PureAssert.AreEqual(after, copy.StateDigest);
                m.AdvanceDay("alice", 2, 50, false, 25, 8); copy.AdvanceDay("alice", 2, 50, false, 25, 8);
                PureAssert.AreEqual(m.StateDigest, copy.StateDigest);
            });
            add("invalid-day-inputs-are-atomic", delegate {
                ResidentPolicyAndMoraleModel m = Sample(); string before = m.StateDigest;
                int[,] bad = { { -1, 50, 8 }, { 101, 50, 8 }, { 50, -1, 8 }, { 50, 101, 8 }, { 50, 50, -1 }, { 50, 50, 25 } };
                for (int i = 0; i < bad.GetLength(0); i++)
                {
                    int index = i;
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.AdvanceDay("alice", 1, bad[index, 0], false, bad[index, 1], bad[index, 2]); });
                    PureAssert.AreEqual(before, m.StateDigest);
                }
                m.AddResident("end", "culture", "A", 0, Int32.MaxValue);
                PureAssert.Throws<InvalidOperationException>(delegate { m.AdvanceDay("end", Int32.MinValue, 50, false, 50, 8); });
            });
            add("relationship-cap-and-deduplication", delegate {
                ResidentPolicyAndMoraleModel m = new ResidentPolicyAndMoraleModel(); m.SetSitePolicy("A", Policy("A"));
                m.AddResident("p", "c", "A", 50, 0);
                for (int i = 0; i < 5; i++) { string id = "r" + i; m.AddResident(id, "c", "A", 50, 0); m.AddKinship(new KinshipEdge("p", id, KinshipKind.Parent)); }
                m.AddKinship(new KinshipEdge("r0", "p", KinshipKind.Child));
                m.AdvanceDay("p", 1, 50, false, 0, 8); PureAssert.AreEqual(53, m.Resident("p").Morale);
                m.MoveResident("p", "A", true); m.AdvanceDay("p", 2, 50, false, 0, 8); PureAssert.AreEqual(50, m.Resident("p").Morale);
            });
            for (int i = 0; i < 30; i++)
            {
                int n = i;
                add("xml-roundtrip-" + n, delegate {
                    ResidentPolicyAndMoraleModel m = Sample();
                    string id = "r<&\"" + n; m.AddResident(id, "culture" + n, "B", n * 3, n);
                    m.SetResidentPolicy(id, Policy("<&\"" + n)); m.MoveResident(id, "B", n % 2 == 0);
                    m.AddKinship(new KinshipEdge(id, "outside&" + n, (KinshipKind)(n % 4)));
                    string xml = ResidentPolicyMoraleXmlCodec.Serialize(m);
                    ResidentPolicyAndMoraleModel copy = ResidentPolicyMoraleXmlCodec.Deserialize(xml);
                    PureAssert.AreEqual(xml, ResidentPolicyMoraleXmlCodec.Serialize(copy)); PureAssert.AreEqual(m.StateDigest, copy.StateDigest);
                    PureAssert.AreEqual(n * 3, copy.Resident(id).Morale); PureAssert.AreEqual(n, copy.Resident(id).LastDay);
                    PureAssert.AreEqual(n % 2 == 0, copy.Resident(id).InCustody); AssertPolicy(copy.EffectivePolicy(id), "<&\"" + n);
                    PureAssert.AreEqual(String.Join("|", EdgeStrings(m)), String.Join("|", EdgeStrings(copy)));
                });
            }
            add("xml-empty-roundtrip", delegate {
                ResidentPolicyAndMoraleModel m = new ResidentPolicyAndMoraleModel(); string xml = ResidentPolicyMoraleXmlCodec.Serialize(m);
                PureAssert.AreEqual(xml, ResidentPolicyMoraleXmlCodec.Serialize(ResidentPolicyMoraleXmlCodec.Deserialize(xml)));
            });
            string valid = ResidentPolicyMoraleXmlCodec.Serialize(Sample());
            string[,] changes = {
                { "digest=\"", "digest=\"0" }, { "version=\"1\"", "version=\"2\"" },
                { "id=\"A\"", "id=\"C\"" }, { "food=\"foodA\"", "food=\"other\"" },
                { "apparel=\"apparelA\"", "apparel=\"other\"" }, { "medical=\"medicalA\"", "medical=\"other\"" },
                { "work=\"workA\"", "work=\"other\"" }, { "id=\"alice\"", "id=\"eve\"" },
                { "culture=\"culture1\"", "culture=\"culture3\"" }, { "site=\"A\"", "site=\"B\"" },
                { "custody=\"0\"", "custody=\"1\"" }, { "morale=\"50\"", "morale=\"51\"" },
                { "day=\"0\"", "day=\"1\"" }, { "food=\"foodoverride\"", "food=\"other\"" },
                { "from=\"alice\"", "from=\"bob\"" }, { "to=\"bob\"", "to=\"alice\"" },
                { "kind=\"Parent\"", "kind=\"Sibling\"" }, { "<state ", "<state extra=\"x\" " },
                { "<site ", "<site extra=\"x\" " }, { "<resident ", "<resident extra=\"x\" " },
                { "<override ", "<override extra=\"x\" " }, { "<edge ", "<edge extra=\"x\" " },
                { "morale=\"50\"", "morale=\"101\"" }, { "day=\"0\"", "day=\"-1\"" },
                { "custody=\"0\"", "custody=\"false\"" }, { "kind=\"Parent\"", "kind=\"Bogus\"" },
                { "morale=\"50\"", "morale=\"050\"" }, { "site=\"A\"", "site=\"missing\"" },
                { "<sites>", "<sites extra=\"x\">" }, { "<kinship>", "<kinship extra=\"x\">" },
                { "<residents>", "<residents extra=\"x\">" }, { "food=\"foodA\"", "food=\"\"" },
                { "id=\"bob\"", "id=\"alice\"" }, { "version=\"1\"", "version=\"1\" xmlns=\"urn:x\"" }
            };
            for (int i = 0; i < changes.GetLength(0); i++)
            {
                int n = i; string from = changes[i, 0], to = changes[i, 1];
                add("xml-tamper-" + n, delegate { PureAssert.IsTrue(valid.Contains(from)); Reject(valid.Replace(from, to)); });
            }
            string[,] structural = {
                { "version=\"1\"", "version=\"2\"" }, { "morale=\"50\"", "morale=\"101\"" },
                { "day=\"0\"", "day=\"-1\"" }, { "custody=\"0\"", "custody=\"false\"" },
                { "kind=\"Parent\"", "kind=\"Bogus\"" }, { "morale=\"50\"", "morale=\"050\"" },
                { "site=\"A\"", "site=\"missing\"" }, { "<state ", "<state extra=\"x\" " },
                { "<site ", "<site extra=\"x\" " }, { "<resident ", "<resident extra=\"x\" " },
                { "<override ", "<override extra=\"x\" " }, { "<edge ", "<edge extra=\"x\" " },
                { "<sites>", "<sites extra=\"x\">" }, { "<kinship>", "<kinship extra=\"x\">" },
                { "<residents>", "<residents extra=\"x\">" }, { "food=\"foodA\"", "food=\"\"" },
                { "id=\"bob\"", "id=\"alice\"" }, { "kind=\"Parent\"", "kind=\"99\"" },
                { "from=\"alice\" to=\"bob\"", "from=\"alice\" to=\"alice\"" },
                { "version=\"1\"", "version=\"1\" xmlns=\"urn:x\"" }
            };
            for (int i = 0; i < structural.GetLength(0); i++)
            {
                int n = i; string from = structural[i, 0], to = structural[i, 1];
                add("xml-rehashed-invalid-" + n, delegate { PureAssert.IsTrue(valid.Contains(from)); Reject(Rehash(valid.Replace(from, to))); });
            }
            add("xml-dtd-and-truncation-rejected", delegate {
                Reject("<!DOCTYPE residentPolicyMorale [<!ENTITY x 'bad'>]>" + valid);
                Reject(valid.Substring(0, valid.Length - 3));
            });
            add("xml-deterministic-insertion-order", delegate {
                ResidentPolicyAndMoraleModel a = new ResidentPolicyAndMoraleModel(), b = new ResidentPolicyAndMoraleModel();
                a.SetSitePolicy("A", Policy("A")); a.SetSitePolicy("B", Policy("B"));
                b.SetSitePolicy("B", Policy("B")); b.SetSitePolicy("A", Policy("A"));
                a.AddResident("a", "c", "A", 5, 0); a.AddResident("b", "d", "B", 6, 0);
                b.AddResident("b", "d", "B", 6, 0); b.AddResident("a", "c", "A", 5, 0);
                a.AddKinship(new KinshipEdge("b", "a", KinshipKind.Child)); a.AddKinship(new KinshipEdge("a", "b", KinshipKind.Parent));
                b.AddKinship(new KinshipEdge("a", "b", KinshipKind.Parent)); b.AddKinship(new KinshipEdge("b", "a", KinshipKind.Child));
                PureAssert.AreEqual(ResidentPolicyMoraleXmlCodec.Serialize(a), ResidentPolicyMoraleXmlCodec.Serialize(b));
            });
        }

        private static string[] EdgeStrings(ResidentPolicyAndMoraleModel m)
        {
            List<string> result = new List<string>();
            foreach (KinshipEdge e in m.KinshipLinks()) result.Add(e.FromId + "/" + e.ToId + "/" + e.Kind);
            return result.ToArray();
        }
    }
}
