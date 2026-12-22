using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class RimWorld17MedicalAlertProjectionTests
    {
        private static readonly string[] English = { "Acute bleeding", "Untreated disease", "Unresolved treatment hold", "Medicine shortage", "Doctor overload" };
        private static readonly string[] Japanese = { "急性出血", "未治療の疾病", "未解決の治療保留", "医薬品不足", "医師の過負荷" };
        private static readonly string[] JapaneseSeverity = { "通常", "高", "危機" };

        private static MedicalAlertObservation O(int category, int severity, string resident, string site)
        {
            return new MedicalAlertObservation((MedicalAlertCategory)category, (MedicalAlertSeverity)severity, resident, site);
        }

        private static MedicalAlertProjectionState P(long tick, long cooldown, MedicalAlertProjectionState previous, params MedicalAlertObservation[] observations)
        {
            return RimWorld17MedicalAlertProjection.Project(tick, cooldown, observations, previous);
        }

        private static string Rehash(string xml)
        {
            int start = xml.IndexOf("<state", StringComparison.Ordinal);
            int end = xml.LastIndexOf("</medicalAlerts>", StringComparison.Ordinal);
            string payload = xml.Substring(start, end - start);
            StringBuilder digest = new StringBuilder();
            using (SHA256 sha = SHA256.Create())
                foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload)))
                    digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return "<medicalAlerts digest=\"" + digest + "\">" + payload + "</medicalAlerts>";
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int c = 0; c < 5; c++)
            {
                int category = c;
                for (int s = 0; s < 3; s++)
                {
                    int severity = s;
                    runner.Add("medical/label-and-explanation/" + c + "/" + s, delegate {
                        MedicalProjectedAlert alert = P(7, 20, null, O(category, severity, "住民_A", "星墓")).Alerts[0];
                        PureAssert.AreEqual((MedicalAlertCategory)category, alert.Category);
                        PureAssert.AreEqual((MedicalAlertSeverity)severity, alert.Severity);
                        PureAssert.AreEqual(English[category], alert.Label(false));
                        PureAssert.AreEqual(Japanese[category], alert.Label(true));
                        PureAssert.AreEqual(English[category] + "\n- 住民_A @ 星墓 [" + ((MedicalAlertSeverity)severity) + "]", alert.Explanation(false));
                        PureAssert.AreEqual(Japanese[category] + "\n- 住民_A @ 星墓 [" + JapaneseSeverity[severity] + "]", alert.Explanation(true));
                    });
                    runner.Add("medical/roundtrip/" + c + "/" + s, delegate {
                        MedicalAlertProjectionState original = P(7, 20, null, O(category, severity, "A & <B>", "site\"1"));
                        string xml = MedicalAlertProjectionXmlCodec.Serialize(original);
                        MedicalAlertProjectionState loaded = MedicalAlertProjectionXmlCodec.Deserialize(xml);
                        PureAssert.AreEqual(xml, MedicalAlertProjectionXmlCodec.Serialize(loaded));
                        PureAssert.AreEqual(64, MedicalAlertProjectionXmlCodec.Digest(loaded).Length);
                        PureAssert.AreEqual("A & <B>", loaded.Alerts[0].Targets[0].ResidentId);
                        PureAssert.AreEqual("site\"1", loaded.Alerts[0].Targets[0].SiteId);
                        PureAssert.AreEqual((MedicalAlertSeverity)severity, loaded.Alerts[0].Severity);
                    });
                    for (int t = 0; t < 3; t++)
                    {
                        int secondSeverity = t;
                        runner.Add("medical/deduplicate/" + c + "/" + s + "/" + t, delegate {
                            MedicalAlertObservation first = O(category, severity, "resident", "site");
                            MedicalAlertObservation second = O(category, secondSeverity, "resident", "site");
                            MedicalAlertProjectionState a = P(0, 10, null, first, second, first);
                            MedicalAlertProjectionState b = P(0, 10, null, second, first);
                            PureAssert.AreEqual(1, a.Alerts.Count);
                            PureAssert.AreEqual(1, a.Alerts[0].Targets.Count);
                            PureAssert.AreEqual((MedicalAlertSeverity)Math.Max(severity, secondSeverity), a.Alerts[0].Targets[0].Severity);
                            PureAssert.AreEqual(MedicalAlertProjectionXmlCodec.Serialize(a), MedicalAlertProjectionXmlCodec.Serialize(b));
                        });
                    }
                }
                for (int s = 0; s < 3; s++)
                {
                    int severity = s;
                    runner.Add("medical/cooldown-boundary/" + c + "/" + s, delegate {
                        MedicalAlertObservation observation = O(category, severity, "A", "site");
                        MedicalAlertProjectionState initial = P(10, 20, null, observation);
                        MedicalAlertProjectionState ongoing = P(11, 20, initial, observation);
                        PureAssert.AreEqual(1, ongoing.Alerts.Count);
                        MedicalAlertProjectionState cleared = P(12, 20, ongoing);
                        PureAssert.AreEqual(0, cleared.Alerts.Count);
                        MedicalAlertProjectionState suppressed = P(13, 20, cleared, observation);
                        PureAssert.AreEqual(0, suppressed.Alerts.Count);
                        PureAssert.AreEqual(0, P(29, 20, suppressed, observation).Alerts.Count);
                        PureAssert.AreEqual(1, P(30, 20, suppressed, observation).Alerts.Count);
                        PureAssert.AreEqual(1, P(13, 0, cleared, observation).Alerts.Count);
                        PureAssert.AreEqual(1, initial.Alerts.Count);
                    });
                    runner.Add("medical/cooldown-reload/" + c + "/" + s, delegate {
                        MedicalAlertObservation observation = O(category, severity, "A", "site");
                        MedicalAlertProjectionState cleared = P(12, 20, P(10, 20, null, observation));
                        MedicalAlertProjectionState suppressed = P(13, 20, cleared, observation);
                        string xml = MedicalAlertProjectionXmlCodec.Serialize(suppressed);
                        MedicalAlertProjectionState loaded = MedicalAlertProjectionXmlCodec.Deserialize(xml);
                        PureAssert.AreEqual(0, loaded.Alerts.Count);
                        PureAssert.AreEqual(MedicalAlertProjectionXmlCodec.Serialize(P(29, 20, suppressed, observation)), MedicalAlertProjectionXmlCodec.Serialize(P(29, 20, loaded, observation)));
                        PureAssert.AreEqual(MedicalAlertProjectionXmlCodec.Serialize(P(30, 20, suppressed, observation)), MedicalAlertProjectionXmlCodec.Serialize(P(30, 20, loaded, observation)));
                    });
                }
                for (int s = 0; s < 2; s++)
                {
                    int severity = s;
                    runner.Add("medical/escalation-bypasses-cooldown/" + c + "/" + s, delegate {
                        MedicalAlertProjectionState initial = P(0, 50, null, O(category, severity, "A", "site"));
                        MedicalAlertProjectionState cleared = P(1, 50, initial);
                        MedicalAlertProjectionState escalated = P(2, 50, cleared, O(category, severity + 1, "A", "site"));
                        PureAssert.AreEqual(1, escalated.Alerts.Count);
                        PureAssert.AreEqual((MedicalAlertSeverity)(severity + 1), escalated.Alerts[0].Severity);
                        MedicalAlertProjectionState clearedAgain = P(3, 50, escalated);
                        PureAssert.AreEqual(0, P(4, 50, clearedAgain, O(category, severity + 1, "A", "site")).Alerts.Count);
                    });
                }
            }
            AddOrderingTests(runner);
            AddValidationTests(runner);
            AddTamperTests(runner);
        }

        private static void AddOrderingTests(TestSuiteRunner runner)
        {
            for (int c = 0; c < 5; c++)
            {
                int category = c;
                runner.Add("medical/target-order/" + c, delegate {
                    MedicalProjectedAlert alert = P(1, 0, null, O(category, 1, "z", "zsite"), O(category, 2, "b", "bsite"), O(category, 2, "A", "asite"), O(category, 0, "0", "zero")).Alerts[0];
                    PureAssert.AreEqual(4, alert.Targets.Count);
                    PureAssert.AreEqual("A", alert.Targets[0].ResidentId);
                    PureAssert.AreEqual("asite", alert.Targets[0].SiteId);
                    PureAssert.AreEqual("b", alert.Targets[1].ResidentId);
                    PureAssert.AreEqual("z", alert.Targets[2].ResidentId);
                    PureAssert.AreEqual("0", alert.Targets[3].ResidentId);
                    PureAssert.AreEqual(MedicalAlertSeverity.Critical, alert.Severity);
                });
                runner.Add("medical/category-order/" + c, delegate {
                    MedicalAlertProjectionState state = P(0, 0, null, O(4, 1, "E", "S"), O(3, 1, "D", "S"), O(2, 1, "C", "S"), O(1, 1, "B", "S"), O(0, 1, "A", "S"));
                    PureAssert.AreEqual(5, state.Alerts.Count);
                    PureAssert.AreEqual((MedicalAlertCategory)category, state.Alerts[category].Category);
                });
            }
            runner.Add("medical/category-severity-ranking", delegate {
                MedicalAlertProjectionState state = P(0, 0, null, O(0, 0, "A", "S"), O(1, 2, "B", "S"), O(2, 1, "C", "S"), O(3, 2, "D", "S"), O(4, 1, "E", "S"));
                int[] order = { 1, 3, 2, 4, 0 };
                for (int i = 0; i < order.Length; i++) PureAssert.AreEqual((MedicalAlertCategory)order[i], state.Alerts[i].Category);
            });
            runner.Add("medical/same-resident-distinct-categories", delegate {
                MedicalAlertProjectionState state = P(0, 10, null, O(0, 1, "A", "S"), O(2, 2, "A", "S"));
                PureAssert.AreEqual(2, state.Alerts.Count);
                PureAssert.AreEqual(MedicalAlertCategory.UnresolvedTreatmentHold, state.Alerts[0].Category);
                PureAssert.AreEqual("A", state.Alerts[0].Targets[0].ResidentId);
            });
            runner.Add("medical/escalation-visible-does-not-reset-clock", delegate {
                MedicalAlertProjectionState a = P(10, 20, null, O(2, 0, "A", "S"));
                a = P(15, 20, a, O(2, 2, "A", "S"));
                a = P(16, 20, a);
                PureAssert.AreEqual(0, P(29, 20, a, O(2, 1, "A", "S")).Alerts.Count);
                PureAssert.AreEqual(1, P(30, 20, a, O(2, 1, "A", "S")).Alerts.Count);
            });
        }

        private static void AddValidationTests(TestSuiteRunner runner)
        {
            string[] invalid = { null, "", " A", "A ", "a\tb", new string('x', 257) };
            for (int i = 0; i < invalid.Length; i++)
            {
                string value = invalid[i];
                runner.Add("medical/invalid-resident/" + i, delegate { PureAssert.Throws<ArgumentException>(delegate { O(0, 0, value, "site"); }); });
                runner.Add("medical/invalid-site/" + i, delegate { PureAssert.Throws<ArgumentException>(delegate { O(0, 0, "resident", value); }); });
            }
            runner.Add("medical/invalid-category-low", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { O(-1, 0, "A", "S"); }); });
            runner.Add("medical/invalid-category-high", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { O(5, 0, "A", "S"); }); });
            runner.Add("medical/invalid-severity-low", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { O(0, -1, "A", "S"); }); });
            runner.Add("medical/invalid-severity-high", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { O(0, 3, "A", "S"); }); });
            runner.Add("medical/negative-tick", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { P(-1, 0, null); }); });
            runner.Add("medical/backward-tick", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { P(9, 0, P(10, 0, null)); }); });
            runner.Add("medical/negative-cooldown", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { P(0, -1, null); }); });
            runner.Add("medical/null-input", delegate { PureAssert.Throws<ArgumentNullException>(delegate { RimWorld17MedicalAlertProjection.Project(0, 0, null, null); }); });
            runner.Add("medical/null-observation", delegate { PureAssert.Throws<ArgumentException>(delegate { P(0, 0, null, (MedicalAlertObservation)null); }); });
            runner.Add("medical/conflicting-sites", delegate { PureAssert.Throws<ArgumentException>(delegate { P(0, 0, null, O(0, 1, "A", "S1"), O(2, 1, "A", "S2")); }); });
            runner.Add("medical/null-digest", delegate { PureAssert.Throws<ArgumentNullException>(delegate { MedicalAlertProjectionXmlCodec.Digest(null); }); });
            runner.Add("medical/null-deserialize", delegate { PureAssert.Throws<ArgumentNullException>(delegate { MedicalAlertProjectionXmlCodec.Deserialize(null); }); });
            runner.Add("medical/maximum-tick", delegate {
                MedicalAlertProjectionState cleared = P(1, 1, P(0, 1, null, O(0, 0, "A", "S")));
                PureAssert.AreEqual(1, P(Int64.MaxValue, Int64.MaxValue, cleared, O(0, 0, "A", "S")).Alerts.Count);
            });
        }

        private static void AddTamperTests(TestSuiteRunner runner)
        {
            string xml = MedicalAlertProjectionXmlCodec.Serialize(P(10, 20, null, O(2, 1, "A", "S")));
            string[] from = { "category=\"UnresolvedTreatmentHold\"", "severity=\"High\"", "resident=\"A\"", "site=\"S\"", "last=\"10\"", "emittedSeverity=\"High\"", "visible=\"1\"", "tick=\"10\"" };
            string[] to = { "category=\"DoctorOverload\"", "severity=\"Normal\"", "resident=\"B\"", "site=\"T\"", "last=\"9\"", "emittedSeverity=\"Critical\"", "visible=\"0\"", "tick=\"11\"" };
            for (int i = 0; i < from.Length; i++)
            {
                string changed = xml.Replace(from[i], to[i]);
                runner.Add("medical/digest-tamper/" + i, delegate { PureAssert.Throws<FormatException>(delegate { MedicalAlertProjectionXmlCodec.Deserialize(changed); }); });
            }
            string[] badFrom = { "category=\"UnresolvedTreatmentHold\"", "category=\"UnresolvedTreatmentHold\"", "severity=\"High\"", "emittedSeverity=\"High\"", "visible=\"1\"", "last=\"10\"", "tick=\"10\"", "resident=\"A\"", "site=\"S\"", "<state", "<entry", "visible=\"1\"", "tick=\"10\"" };
            string[] badTo = { "category=\"2\"", "category=\"Unknown\"", "severity=\"high\"", "emittedSeverity=\"Normal\"", "visible=\"true\"", "last=\"11\"", "tick=\"-1\"", "resident=\" A\"", "site=\"\"", "<state extra=\"x\"", "<entry extra=\"x\"", "visible=\"2\"", "tick=\"010\"" };
            for (int i = 0; i < badFrom.Length; i++)
            {
                string changed = Rehash(xml.Replace(badFrom[i], badTo[i]));
                bool invalidId = i == 7 || i == 8;
                runner.Add("medical/rehash-invalid/" + i, delegate {
                    if (invalidId) PureAssert.Throws<ArgumentException>(delegate { MedicalAlertProjectionXmlCodec.Deserialize(changed); });
                    else PureAssert.Throws<FormatException>(delegate { MedicalAlertProjectionXmlCodec.Deserialize(changed); });
                });
            }
            runner.Add("medical/dtd-rejected", delegate { PureAssert.Throws<XmlException>(delegate { MedicalAlertProjectionXmlCodec.Deserialize("<!DOCTYPE medicalAlerts [<!ENTITY x 'bad'>]>" + xml); }); });
            runner.Add("medical/unknown-root-attribute", delegate { PureAssert.Throws<FormatException>(delegate { MedicalAlertProjectionXmlCodec.Deserialize(xml.Replace("<medicalAlerts ", "<medicalAlerts extra=\"x\" ")); }); });
            runner.Add("medical/duplicate-entry-rehashed", delegate {
                int start = xml.IndexOf("<entry", StringComparison.Ordinal);
                int end = xml.IndexOf("/>", start, StringComparison.Ordinal) + 2;
                string duplicate = xml.Insert(end, xml.Substring(start, end - start));
                PureAssert.Throws<FormatException>(delegate { MedicalAlertProjectionXmlCodec.Deserialize(Rehash(duplicate)); });
            });
            runner.Add("medical/empty-roundtrip", delegate {
                string empty = MedicalAlertProjectionXmlCodec.Serialize(P(0, 0, null));
                PureAssert.AreEqual(empty, MedicalAlertProjectionXmlCodec.Serialize(MedicalAlertProjectionXmlCodec.Deserialize(empty)));
            });
        }
    }
}
