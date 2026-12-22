using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class DelegatedEducationAndChildcareTests
    {
        private static EducationLearner Learner(string id, int age, bool food, bool safe, int learning, int tier, string tutor)
        { return new EducationLearner(id, age, food, safe, learning, tier, tutor); }

        private static DelegatedEducationAndChildcareModel Model(bool biotech, params EducationLearner[] learners)
        { return new DelegatedEducationAndChildcareModel(biotech, new EducationTutor[] { new EducationTutor("tutor", 30) }, learners); }

        private static EducationLearner Child(int learning, int tier)
        { return Learner("child", 10, true, true, learning, tier, "tutor"); }

        private static string Encode(DelegatedEducationAndChildcareModel model)
        { return DelegatedEducationAndChildcareXmlCodec.Encode(model); }

        private static string Rehash(string xml)
        {
            int start = xml.IndexOf("<education", StringComparison.Ordinal);
            int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
            string payload = xml.Substring(start, end - start);
            byte[] digest;
            using (SHA256 sha = SHA256.Create()) digest = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder hex = new StringBuilder();
            foreach (byte b in digest) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return "<snapshot sha256=\"" + hex + "\">" + payload + "</snapshot>";
        }

        private static void Reject(string xml)
        {
            try { DelegatedEducationAndChildcareXmlCodec.Decode(xml); }
            catch (FormatException) { return; }
            catch (ArgumentException) { return; }
            catch (XmlException) { return; }
            throw new Exception("Invalid XML was accepted");
        }

        public static void Register(TestSuiteRunner runner)
        {
            int[] ages = { 0, 1, 2, 3, 4, 12, 13, 16, 17, 18, 19, 200 };
            foreach (int ageValue in ages)
            {
                int age = ageValue;
                runner.Add("education stage and Biotech age " + age, delegate {
                    EducationLearner p = Learner("p", age, true, true, 0, 0, null);
                    EducationAgeStage stage = age < 3 ? EducationAgeStage.Baby : age < 13 ? EducationAgeStage.Child : age < 18 ? EducationAgeStage.Teen : EducationAgeStage.Adult;
                    PureAssert.AreEqual(stage, p.Stage);
                    PureAssert.AreEqual(age, Model(true, p).Learners[0].Age);
                    if (age < 18) PureAssert.Throws<ArgumentException>(delegate { Model(false, p); });
                    else PureAssert.AreEqual(age, Model(false, p).Learners[0].Age);
                });
            }
            for (int t = 0; t <= 8; t++)
            {
                int tier = t;
                runner.Add("education tier entitlements " + tier, delegate {
                    DelegatedEducationAndChildcareModel initial = Model(true, Child(50, 0));
                    DelegatedEducationAndChildcareModel next = initial.RecordGrowthMoment("child", tier);
                    EducationLearner p = next.Learners[0];
                    PureAssert.AreEqual(tier, p.GrowthTier);
                    PureAssert.AreEqual((tier >= 3 ? 1 : 0) + (tier >= 5 ? 1 : 0) + (tier >= 7 ? 1 : 0), p.TraitMilestones);
                    PureAssert.AreEqual(tier / 2, p.PassionMilestones);
                    PureAssert.AreEqual(0, initial.Learners[0].GrowthTier);
                    PureAssert.AreEqual(Encode(next), Encode(next.RecordGrowthMoment("child", tier)));
                });
                for (int u = 0; u <= 8; u++)
                {
                    int target = u;
                    runner.Add("education tier transition " + tier + " to " + target, delegate {
                        DelegatedEducationAndChildcareModel m = Model(true, Child(50, tier));
                        if (target < tier) PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.RecordGrowthMoment("child", target); });
                        else PureAssert.AreEqual(target, m.RecordGrowthMoment("child", target).Learners[0].GrowthTier);
                    });
                }
            }
            int[] values = { 0, 1, 25, 50, 75, 99, 100 };
            int[] deltas = { -100, -51, -1, 0, 1, 51, 100 };
            foreach (int initialValue in values)
            {
                int initial = initialValue;
                foreach (int deltaValue in deltas)
                {
                    int delta = deltaValue;
                    runner.Add("education learning " + initial + " delta " + delta, delegate {
                        DelegatedEducationAndChildcareModel m = Model(true, Child(initial, 4));
                        DelegatedEducationAndChildcareModel next = m.AdjustLearning("child", delta);
                        PureAssert.AreEqual(Math.Max(0, Math.Min(100, initial + delta)), next.Learners[0].Learning);
                        PureAssert.AreEqual(initial, m.Learners[0].Learning);
                        PureAssert.AreEqual(4, next.Learners[0].GrowthTier);
                    });
                }
            }
            for (int countValue = 0; countValue <= 5; countValue++)
            {
                int count = countValue;
                runner.Add("education tutor load " + count, delegate {
                    EducationLearner[] pupils = new EducationLearner[count];
                    for (int i = 0; i < count; i++) pupils[i] = Learner("p" + i, 5 + i, true, true, 0, 0, "tutor");
                    PureAssert.AreEqual(3, DelegatedEducationAndChildcareModel.MaximumPupilsPerTutor);
                    if (count > 3) PureAssert.Throws<ArgumentException>(delegate { Model(true, pupils); });
                    else PureAssert.AreEqual(count, Model(true, pupils).Learners.Count);
                });
            }
            runner.Add("education capacity is per tutor", delegate {
                EducationTutor[] tutors = { new EducationTutor("a", 18), new EducationTutor("b", 200) };
                EducationLearner[] pupils = new EducationLearner[6];
                for (int i = 0; i < pupils.Length; i++) pupils[i] = Learner("p" + i, 8, true, true, 0, 0, i < 3 ? "a" : "b");
                PureAssert.AreEqual(6, new DelegatedEducationAndChildcareModel(true, tutors, pupils).Learners.Count);
                pupils[3] = Learner("p3", 8, true, true, 0, 0, "a");
                PureAssert.Throws<ArgumentException>(delegate { new DelegatedEducationAndChildcareModel(true, tutors, pupils); });
            });
            for (int flagsValue = 0; flagsValue < 4; flagsValue++)
            {
                int flags = flagsValue;
                runner.Add("education care prerequisite " + flags, delegate {
                    bool food = (flags & 1) != 0, safe = (flags & 2) != 0;
                    DelegatedEducationAndChildcareModel m = Model(true, Child(50, 1), Learner("baby", 1, food, safe, 0, 0, null));
                    PureAssert.AreEqual(food && safe, m.YouthCareSecure);
                    PureAssert.AreEqual(49, m.AdjustLearning("child", -1).Learners[1].Learning);
                    if (food && safe) {
                        PureAssert.AreEqual(51, m.AdjustLearning("child", 1).Learners[1].Learning);
                        PureAssert.AreEqual(2, m.RecordGrowthMoment("child", 2).Learners[1].GrowthTier);
                    } else {
                        PureAssert.Throws<InvalidOperationException>(delegate { m.AdjustLearning("child", 1); });
                        PureAssert.Throws<InvalidOperationException>(delegate { m.RecordGrowthMoment("child", 2); });
                        PureAssert.AreEqual(1, m.RecordGrowthMoment("child", 1).Learners[1].GrowthTier);
                    }
                });
            }
            runner.Add("education recovery after host restores care", delegate {
                DelegatedEducationAndChildcareModel crisis = Model(true, Child(50, 0), Learner("baby", 1, false, true, 0, 0, null));
                DelegatedEducationAndChildcareModel decayed = crisis.AdjustLearning("child", -20);
                PureAssert.Throws<InvalidOperationException>(delegate { decayed.AdjustLearning("child", 10); });
                DelegatedEducationAndChildcareModel restored = Model(true, decayed.Learners[1], Learner("baby", 1, true, true, 0, 0, null));
                PureAssert.AreEqual(40, restored.AdjustLearning("child", 10).Learners[1].Learning);
                PureAssert.AreEqual(50, crisis.Learners[1].Learning);
            });
            runner.Add("education adult apprenticeship without Biotech", delegate {
                DelegatedEducationAndChildcareModel m = Model(false, Learner("adult", 18, true, true, 99, 8, "tutor"));
                PureAssert.AreEqual(100, m.AdjustLearning("adult", 5).Learners[0].Learning);
                PureAssert.AreEqual(3, m.Learners[0].TraitMilestones);
                PureAssert.Throws<InvalidOperationException>(delegate { m.RecordGrowthMoment("adult", 8); });
                PureAssert.IsFalse(DelegatedEducationAndChildcareXmlCodec.Decode(Encode(m)).BiotechActive);
            });
            runner.Add("education missing tutor blocks positive changes", delegate {
                DelegatedEducationAndChildcareModel m = Model(true, Learner("p", 5, true, true, 20, 1, null));
                PureAssert.Throws<InvalidOperationException>(delegate { m.AdjustLearning("p", 1); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.RecordGrowthMoment("p", 2); });
                PureAssert.AreEqual(19, m.AdjustLearning("p", -1).Learners[0].Learning);
            });
            runner.Add("education validation boundaries", delegate {
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new EducationTutor("t", 17); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new EducationTutor("t", 201); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Learner("p", -1, true, true, 0, 0, null); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Learner("p", 201, true, true, 0, 0, null); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Learner("p", 3, true, true, -1, 0, null); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Learner("p", 3, true, true, 101, 0, null); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Learner("p", 3, true, true, 0, -1, null); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Learner("p", 3, true, true, 0, 9, null); });
                PureAssert.Throws<ArgumentException>(delegate { Learner("p", 2, true, true, 0, 1, null); });
                PureAssert.Throws<ArgumentException>(delegate { Learner("p", 2, true, true, 0, 0, "tutor"); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Model(true, Child(0, 0)).AdjustLearning("child", 101); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Model(true, Child(0, 0)).AdjustLearning("child", -101); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Model(true, Child(0, 0)).RecordGrowthMoment("child", 9); });
            });
            runner.Add("education identity and assignment validation", delegate {
                PureAssert.Throws<ArgumentException>(delegate { Learner("bad-id", 5, true, true, 0, 0, null); });
                PureAssert.Throws<ArgumentException>(delegate { Model(true, Child(0, 0), Child(0, 0)); });
                PureAssert.Throws<ArgumentException>(delegate { Model(true, Learner("tutor", 18, true, true, 0, 0, null)); });
                PureAssert.Throws<ArgumentException>(delegate { Model(true, Learner("p", 5, true, true, 0, 0, "missing")); });
                PureAssert.Throws<ArgumentException>(delegate { Model(true, Child(0, 0)).AdjustLearning("missing", 0); });
            });
            for (int t = 0; t <= 8; t++)
            {
                int tier = t;
                runner.Add("education XML round trip tier " + tier, delegate {
                    DelegatedEducationAndChildcareModel m = Model(true, Child(tier * 10, tier), Learner("baby", 1, true, false, 8, 0, null));
                    string xml = Encode(m);
                    DelegatedEducationAndChildcareModel decoded = DelegatedEducationAndChildcareXmlCodec.Decode(xml);
                    PureAssert.AreEqual(xml, Encode(decoded));
                    PureAssert.AreEqual(tier, decoded.Learners[1].GrowthTier);
                    PureAssert.AreEqual(tier * 10, decoded.Learners[1].Learning);
                    PureAssert.IsFalse(decoded.YouthCareSecure);
                    PureAssert.AreEqual(xml, Rehash(xml));
                });
            }
            runner.Add("education XML ordinal ordering", delegate {
                EducationLearner a = Learner("a", 5, true, true, 1, 0, "tutor");
                EducationLearner z = Learner("z", 9, true, true, 2, 0, "tutor");
                PureAssert.AreEqual(Encode(Model(true, z, a)), Encode(Model(true, a, z)));
            });
            string[] original = { "version=\"1\"", "biotech=\"true\"", "id=\"child\"", "age=\"10\"", "food=\"true\"", "safe=\"true\"", "learning=\"50\"", "tier=\"2\"", "tutor=\"tutor\"", "<learner", "<education" };
            string[] changed = { "version=\"2\"", "biotech=\"false\"", "id=\"bad-id\"", "age=\"201\"", "food=\"TRUE\"", "safe=\"0\"", "learning=\"101\"", "tier=\"9\"", "tutor=\"missing\"", "<unknown", "<education extra=\"x\"" };
            for (int i = 0; i < original.Length; i++)
            {
                string from = original[i], to = changed[i];
                runner.Add("education XML rejects rehashed tamper " + i, delegate {
                    string xml = Encode(Model(true, Child(50, 2)));
                    PureAssert.IsTrue(xml.Contains(from));
                    Reject(Rehash(xml.Replace(from, to)));
                });
            }
            runner.Add("education XML rejects digest and structure tampering", delegate {
                string xml = Encode(Model(true, Child(50, 2)));
                Reject(xml.Replace("learning=\"50\"", "learning=\"51\""));
                Reject(xml.Replace("sha256=\"", "sha256=\"0"));
                Reject(xml.Replace("</snapshot>", "<!--extra--></snapshot>"));
                Reject(xml + " ");
                Reject("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml);
                Reject(Rehash(xml.Replace("<learner", "<learner extra=\"x\"")));
            });
        }
    }
}
