using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class IntelligenceAndTrustTests
    {
        private const IntelligenceNation A = IntelligenceNation.Starmound;
        private const IntelligenceNation B = IntelligenceNation.Irontree;

        private static IntelligenceAndTrustModel Example()
        {
            IntelligenceAndTrustModel m = new IntelligenceAndTrustModel();
            m.RecordTreatyOutcome("treaty", A, B, false, 2);
            m.RunRecon("mission", A, B, IntelligenceThreat.SwarmWave, 50, 10, 3);
            m.AdvanceTo(4);
            return m;
        }

        private static void Same(IntelligenceAndTrustModel expected, IntelligenceAndTrustModel actual)
        {
            PureAssert.AreEqual(expected.CurrentDay, actual.CurrentDay);
            PureAssert.AreEqual(expected.StateDigest, actual.StateDigest);
            PureAssert.AreEqual(expected.Warnings.Count, actual.Warnings.Count);
            for (int i = 0; i < expected.Warnings.Count; i++)
            {
                IntelligenceWarning x = expected.Warnings[i], y = actual.Warnings[i];
                PureAssert.AreEqual(x.MissionId, y.MissionId);
                PureAssert.AreEqual(x.Observer, y.Observer);
                PureAssert.AreEqual(x.Subject, y.Subject);
                PureAssert.AreEqual(x.Threat, y.Threat);
                PureAssert.AreEqual(x.ReportDay, y.ReportDay);
                PureAssert.AreEqual(x.ExpectedDay, y.ExpectedDay);
            }
            for (int a = 0; a < 6; a++) for (int b = a + 1; b < 6; b++)
                PureAssert.AreEqual(expected.Trust((IntelligenceNation)a, (IntelligenceNation)b), actual.Trust((IntelligenceNation)a, (IntelligenceNation)b));
        }

        // Recompute the unkeyed digest so structural and replay validation are exercised independently.
        private static string Rehash(string xml)
        {
            const string marker = " digest=\"";
            int start = xml.IndexOf(marker, StringComparison.Ordinal);
            int end = xml.IndexOf('"', start + marker.Length);
            string payload = xml.Remove(start, end - start + 1);
            byte[] bytes;
            using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder digest = new StringBuilder();
            foreach (byte b in bytes) digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return payload.Insert(start, marker + digest.ToString() + "\"");
        }

        private static void Reject(string xml)
        {
            bool rejected = false;
            try { IntelligenceTrustXmlCodec.Read(xml); }
            catch (Exception) { rejected = true; }
            PureAssert.IsTrue(rejected);
        }

        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("intelligence-trust/" + name, test); };

            // Each ordered pair is independent and symmetric for treaty trust.
            for (int a = 0; a < 6; a++) for (int b = 0; b < 6; b++) if (a != b)
            {
                IntelligenceNation first = (IntelligenceNation)a, second = (IntelligenceNation)b;
                add("pair-" + a + "-" + b, delegate {
                    IntelligenceAndTrustModel m = new IntelligenceAndTrustModel();
                    PureAssert.AreEqual(50, m.Trust(first, second));
                    m.RecordTreatyOutcome("breach", first, second, false, 0);
                    PureAssert.AreEqual(35, m.Trust(first, second));
                    PureAssert.AreEqual(35, m.Trust(second, first));
                    m.AdvanceTo(7);
                    PureAssert.AreEqual(42, m.Trust(first, second));
                    m.AdvanceTo(15);
                    PureAssert.AreEqual(50, m.Trust(first, second));
                });
            }

            for (int score = 0; score <= 100; score++)
            {
                int s = score;
                add("recon-score-" + s, delegate {
                    IntelligenceAndTrustModel m = new IntelligenceAndTrustModel();
                    IntelligenceWarning w = m.RunRecon("mission", A, B, IntelligenceThreat.SwarmWave, s, 13, 3);
                    PureAssert.AreEqual(3, m.CurrentDay);
                    PureAssert.AreEqual(s >= 50 ? 1 : 0, m.Warnings.Count);
                    if (s < 50) PureAssert.IsNull(w);
                    else
                    {
                        PureAssert.IsNotNull(w); PureAssert.AreEqual("mission", w.MissionId);
                        PureAssert.AreEqual(A, w.Observer); PureAssert.AreEqual(B, w.Subject);
                        PureAssert.AreEqual(IntelligenceThreat.SwarmWave, w.Threat);
                        PureAssert.AreEqual(3, w.ReportDay); PureAssert.AreEqual(13, w.ExpectedDay);
                        PureAssert.AreEqual(10, w.ExpectedDay - w.ReportDay);
                    }
                });
            }

            int[] leads = { 1, 2, 3, 7, 15, 30, 60, 365, 1000, Int32.MaxValue };
            foreach (int n in leads)
            {
                int lead = n;
                add("swarm-lead-" + lead, delegate {
                    IntelligenceWarning w = new IntelligenceAndTrustModel().RunRecon("m", A, A, IntelligenceThreat.SwarmWave, 100, lead, 0);
                    PureAssert.AreEqual(lead, w.ExpectedDay - w.ReportDay);
                });
            }

            for (int a = 0; a < 6; a++) for (int b = 0; b < 6; b++) if (a != b)
            {
                IntelligenceNation observer = (IntelligenceNation)a, subject = (IntelligenceNation)b;
                add("troop-observation-" + a + "-" + b, delegate {
                    IntelligenceAndTrustModel m = new IntelligenceAndTrustModel();
                    IntelligenceWarning w = m.RunRecon("troops", observer, subject, IntelligenceThreat.TroopMovement, 50, 8, 7);
                    PureAssert.AreEqual(observer, w.Observer); PureAssert.AreEqual(subject, w.Subject);
                    PureAssert.AreEqual(IntelligenceThreat.TroopMovement, w.Threat);
                    PureAssert.AreEqual(1, w.ExpectedDay - w.ReportDay);
                    Same(m, IntelligenceTrustXmlCodec.Read(IntelligenceTrustXmlCodec.Write(m)));
                });
            }

            for (int i = 0; i <= 25; i++)
            {
                int count = i;
                add("trust-bounds-" + count, delegate {
                    IntelligenceAndTrustModel high = new IntelligenceAndTrustModel(), low = new IntelligenceAndTrustModel();
                    for (int j = 0; j < count; j++)
                    {
                        high.RecordTreatyOutcome("h" + j, A, B, true, 0);
                        low.RecordTreatyOutcome("l" + j, A, B, false, 0);
                    }
                    PureAssert.AreEqual(Math.Min(100, 50 + 5 * count), high.Trust(A, B));
                    PureAssert.AreEqual(Math.Max(0, 50 - 15 * count), low.Trust(A, B));
                    high.AdvanceTo(100); low.AdvanceTo(100);
                    PureAssert.AreEqual(50, high.Trust(A, B)); PureAssert.AreEqual(50, low.Trust(A, B));
                });
            }

            for (int i = 0; i <= 20; i++)
            {
                int elapsed = i;
                add("breach-decay-" + elapsed, delegate {
                    IntelligenceAndTrustModel m = new IntelligenceAndTrustModel();
                    m.RecordTreatyOutcome("breach", A, B, false, 0); m.AdvanceTo(elapsed);
                    PureAssert.AreEqual(Math.Min(50, 35 + elapsed), m.Trust(A, B));
                });
            }

            add("duplicate-ids-are-rejected-without-state-change", delegate {
                IntelligenceAndTrustModel m = new IntelligenceAndTrustModel();
                m.RecordTreatyOutcome("key", A, B, false, 1); string before = m.StateDigest;
                PureAssert.Throws<InvalidOperationException>(delegate { m.RecordTreatyOutcome("key", A, B, false, 2); });
                PureAssert.AreEqual(before, m.StateDigest); PureAssert.AreEqual(1, m.CurrentDay);
                PureAssert.Throws<InvalidOperationException>(delegate { m.RunRecon("key", A, B, IntelligenceThreat.SwarmWave, 50, 3, 2); });
                PureAssert.AreEqual(before, m.StateDigest);
                m.RunRecon("other", A, B, IntelligenceThreat.TroopMovement, 0, 3, 2);
                before = m.StateDigest;
                PureAssert.Throws<InvalidOperationException>(delegate { m.RunRecon("other", A, B, IntelligenceThreat.TroopMovement, 0, 3, 2); });
                PureAssert.AreEqual(before, m.StateDigest);
            });
            add("invalid-operations-do-not-advance-time", delegate {
                IntelligenceAndTrustModel m = new IntelligenceAndTrustModel(); string before = m.StateDigest;
                PureAssert.Throws<ArgumentException>(delegate { m.RecordTreatyOutcome("x", A, A, true, 5); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.RunRecon("x", A, B, IntelligenceThreat.SwarmWave, 101, 10, 5); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.RunRecon("x", A, B, IntelligenceThreat.SwarmWave, -1, 10, 5); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.RunRecon("x", A, B, IntelligenceThreat.SwarmWave, 50, 5, 5); });
                PureAssert.Throws<ArgumentException>(delegate { m.RunRecon("x", A, A, IntelligenceThreat.TroopMovement, 50, 10, 5); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.RunRecon("x", A, B, (IntelligenceThreat)2, 50, 10, 5); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.RecordTreatyOutcome("x", (IntelligenceNation)6, B, true, 5); });
                PureAssert.AreEqual(before, m.StateDigest); PureAssert.AreEqual(0, m.CurrentDay);
            });
            add("clock-and-identifier-validation", delegate {
                IntelligenceAndTrustModel m = new IntelligenceAndTrustModel(); m.AdvanceTo(5); string before = m.StateDigest;
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.AdvanceTo(4); });
                PureAssert.Throws<ArgumentException>(delegate { m.RecordTreatyOutcome("", A, B, true, 5); });
                PureAssert.Throws<ArgumentException>(delegate { m.RecordTreatyOutcome("bad id", A, B, true, 5); });
                PureAssert.Throws<ArgumentException>(delegate { m.RecordTreatyOutcome(new string('a', 129), A, B, true, 5); });
                PureAssert.AreEqual(before, m.StateDigest);
                m.RecordTreatyOutcome(new string('a', 128), A, B, true, 5);
            });
            add("warning-list-read-only", delegate {
                IntelligenceAndTrustModel m = Example();
                PureAssert.Throws<NotSupportedException>(delegate { m.Warnings.Clear(); });
                PureAssert.AreEqual(1, m.Warnings.Count);
            });

            for (int i = 0; i < 40; i++)
            {
                int seed = i;
                add("xml-roundtrip-" + seed, delegate {
                    IntelligenceAndTrustModel m = new IntelligenceAndTrustModel();
                    for (int j = 0; j < seed % 7; j++)
                    {
                        int day = j * 2;
                        m.RecordTreatyOutcome("t" + j, (IntelligenceNation)(j % 6), (IntelligenceNation)((j + 1) % 6), j % 2 == 0, day);
                        m.RunRecon("r" + j, (IntelligenceNation)(j % 6), (IntelligenceNation)((j + 1) % 6), (IntelligenceThreat)(j % 2), (seed * 13 + j * 17) % 101, day + 10, day + 1);
                    }
                    string xml = IntelligenceTrustXmlCodec.Write(m);
                    IntelligenceAndTrustModel restored = IntelligenceTrustXmlCodec.Read(xml);
                    Same(m, restored); PureAssert.AreEqual(xml, IntelligenceTrustXmlCodec.Write(restored));
                });
            }

            string[] substitutions = {
                "version=\"1\"|version=\"2\"", "<intelligenceTrust|<other", "kind=\"treaty\"|kind=\"unknown\"",
                "id=\"treaty\"|id=\"bad id\"", "a=\"0\"|a=\"6\"", "b=\"1\"|b=\"6\"",
                "b=\"1\"|b=\"0\"", "c=\"0\"|c=\"2\"", "d=\"0\"|d=\"1\"",
                "day=\"2\"|day=\"-1\"", "day=\"2\"|day=\"02\"", "day=\"2\"|day=\"2147483648\"",
                "kind=\"recon\"|kind=\"bad\"", "id=\"mission\"|id=\"treaty\"", "c=\"50\"|c=\"202\"",
                "d=\"10\"|d=\"3\"", "day=\"3\"|day=\"1\"", "kind=\"advance\"|kind=\"bad\"",
                "id=\"\"|id=\"x\"", "day=\"4\"|day=\"2\"", "a=\"0\"|a=\"00\"",
                "b=\"1\"|b=\"+1\"", "c=\"50\"|c=\"-1\"", "d=\"10\"|d=\" 10\"",
                "version=\"1\"|version=\"01\"", "kind=\"treaty\"|kind=\"Treaty\""
            };
            for (int i = 0; i < substitutions.Length; i++)
            {
                int index = i; string[] parts = substitutions[i].Split('|');
                add("xml-rehashed-invalid-" + index, delegate {
                    string xml = IntelligenceTrustXmlCodec.Write(Example());
                    PureAssert.IsTrue(xml.Contains(parts[0]));
                    string changed = xml.Replace(parts[0], parts[1]);
                    Reject(Rehash(changed));
                });
            }
            add("xml-tamper-and-canonical-rejections", delegate {
                string xml = IntelligenceTrustXmlCodec.Write(Example());
                Reject(xml.Replace("id=\"treaty\"", "id=\"changed\""));
                Reject(xml.Replace("digest=\"", "digest=\"0"));
                Reject(xml.Replace("<event ", "<event extra=\"x\" "));
                Reject(Rehash(xml.Replace("<event ", "<event extra=\"x\" ")));
                Reject(xml + " ");
                Reject("<?xml version=\"1.0\"?>" + xml);
                Reject(xml.Replace("<event ", "<!--x--><event "));
                Reject(xml.Replace("<event ", "<event ").Replace(" />", "></event>"));
                Reject("<!DOCTYPE intelligenceTrust [<!ENTITY x SYSTEM 'file:///missing'>]>" + xml);
                Reject("<intelligenceTrust version=\"1\" />");
            });
            add("xml-null-inputs", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { IntelligenceTrustXmlCodec.Read(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { IntelligenceTrustXmlCodec.Write(null); });
            });
        }
    }
}
