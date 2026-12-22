using System;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class BeginnerTutorialProgressTests
    {
        private static BeginnerTutorialProgressModel Progress(int count, bool enabled)
        {
            BeginnerTutorialProgressModel model = new BeginnerTutorialProgressModel();
            for (int i = 0; i < count; i++)
                model.CompleteStep((BeginnerTutorialStep)i, "cause-" + i);
            if (!enabled) model.Dismiss();
            return model;
        }

        private static void AssertState(BeginnerTutorialProgressModel model, int count, bool enabled)
        {
            PureAssert.AreEqual(enabled, model.Enabled);
            PureAssert.AreEqual(count, model.CompletedCount);
            PureAssert.AreEqual(count == 7, model.IsComplete);
            BeginnerTutorialStep? expected = count == 7 ? (BeginnerTutorialStep?)null : (BeginnerTutorialStep)count;
            PureAssert.AreEqual(expected, model.CurrentStep);
            for (int i = 0; i < count; i++) PureAssert.AreEqual("cause-" + i, model.CompletionCauseKeys[i]);
        }

        private static void RejectXml(string xml)
        {
            try { BeginnerTutorialXmlCodec.Deserialize(xml); }
            catch (FormatException) { return; }
            catch (ArgumentException) { return; }
            catch (InvalidOperationException) { return; }
            catch (XmlException) { return; }
            throw new Exception("Invalid tutorial XML was accepted: " + xml);
        }

        private static string Mutate(string xml, int variant)
        {
            XmlDocument document = new XmlDocument();
            document.LoadXml(xml);
            XmlElement root = document.DocumentElement;
            XmlElement first = (XmlElement)root.ChildNodes[0];
            XmlElement second = (XmlElement)root.ChildNodes[1];
            switch (variant)
            {
                case 0: root.SetAttribute("version", "2"); break;
                case 1: root.RemoveAttribute("version"); break;
                case 2: root.SetAttribute("enabled", "True"); break;
                case 3: root.RemoveAttribute("enabled"); break;
                case 4: root.SetAttribute("enabled", "false"); break;
                case 5: root.RemoveAttribute("digest"); break;
                case 6: root.SetAttribute("digest", "0"); break;
                case 7: root.SetAttribute("digest", new string('G', 64)); break;
                case 8: root.SetAttribute("digest", new string('A', 64)); break;
                case 9: root.SetAttribute("digest", new string('0', 64)); break;
                case 10: root.SetAttribute("extra", "x"); break;
                case 11: first.SetAttribute("step", "ObserveRationShortage"); break;
                case 12: first.SetAttribute("step", "0"); break;
                case 13: first.RemoveAttribute("step"); break;
                case 14: first.RemoveAttribute("causeKey"); break;
                case 15: first.SetAttribute("causeKey", "changed"); break;
                case 16: first.SetAttribute("causeKey", ""); break;
                case 17: first.SetAttribute("causeKey", " padded "); break;
                case 18: first.SetAttribute("extra", "x"); break;
                case 19: second.SetAttribute("causeKey", "cause-0"); break;
                case 20: root.RemoveChild(first); break;
                case 21: root.InsertBefore(second, first); break;
                case 22: root.AppendChild(first.CloneNode(true)); break;
                case 23: first.AppendChild(document.CreateElement("nested")); break;
                case 24: first.AppendChild(document.CreateTextNode("text")); break;
                case 25: root.AppendChild(document.CreateComment("comment")); break;
                case 26: root.AppendChild(document.CreateTextNode("text")); break;
                case 27: root.AppendChild(document.CreateElement("Unknown")); break;
                case 28: root.SetAttribute("step", "ignored"); break;
                case 29: first.SetAttribute("causeKey", new string('x', 257)); break;
                case 30: first.SetAttribute("step", "inspectfrozencustody"); break;
                case 31: root.SetAttribute("enabled", "1"); break;
                default: throw new ArgumentOutOfRangeException("variant");
            }
            return document.OuterXml;
        }

        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action action) { runner.Add("beginner-tutorial/" + name, action); };
            for (int count = 0; count <= 7; count++)
            {
                int n = count;
                add("state-" + n, delegate { AssertState(Progress(n, true), n, true); });
                add("dismiss-reenable-" + n, delegate {
                    BeginnerTutorialProgressModel m = Progress(n, true);
                    string before = BeginnerTutorialXmlCodec.StateDigest(m);
                    m.Dismiss(); m.Dismiss(); AssertState(m, n, false);
                    PureAssert.IsNull(m.GetCurrentCard("en")); PureAssert.IsNull(m.GetCurrentCard("ja"));
                    m.Reenable(); m.Reenable(); AssertState(m, n, true);
                    PureAssert.AreEqual(before, BeginnerTutorialXmlCodec.StateDigest(m));
                });
                for (int enabled = 0; enabled < 2; enabled++)
                {
                    bool on = enabled == 1;
                    for (int flavor = 0; flavor < 3; flavor++)
                    {
                        int f = flavor;
                        add("xml-roundtrip-" + n + "-" + enabled + "-" + f, delegate {
                            BeginnerTutorialProgressModel m = new BeginnerTutorialProgressModel();
                            for (int i = 0; i < n; i++)
                            {
                                string key = f == 0 ? "cause-" + i : f == 1 ? "雪 & <\"' >" + i : new string('x', 255) + i;
                                m.CompleteStep((BeginnerTutorialStep)i, key);
                            }
                            if (!on) m.Dismiss();
                            string xml = BeginnerTutorialXmlCodec.Serialize(m);
                            BeginnerTutorialProgressModel restored = BeginnerTutorialXmlCodec.Deserialize(xml);
                            PureAssert.AreEqual(xml, BeginnerTutorialXmlCodec.Serialize(restored));
                            PureAssert.AreEqual(BeginnerTutorialXmlCodec.StateDigest(m), BeginnerTutorialXmlCodec.StateDigest(restored));
                            PureAssert.AreEqual(on, restored.Enabled); PureAssert.AreEqual(n, restored.CompletedCount);
                            for (int i = 0; i < n; i++) PureAssert.AreEqual(m.CompletionCauseKeys[i], restored.CompletionCauseKeys[i]);
                        });
                    }
                }
            }
            for (int step = 0; step < 7; step++)
            {
                int s = step;
                add("complete-and-replay-" + s, delegate {
                    BeginnerTutorialProgressModel m = Progress(s, true);
                    PureAssert.IsTrue(m.CompleteStep((BeginnerTutorialStep)s, "cause-" + s));
                    PureAssert.IsFalse(m.CompleteStep((BeginnerTutorialStep)s, "cause-" + s));
                    AssertState(m, s + 1, true);
                    PureAssert.Throws<InvalidOperationException>(delegate { m.CompleteStep((BeginnerTutorialStep)s, "new-key"); });
                    AssertState(m, s + 1, true);
                });
                add("dismissed-completion-" + s, delegate {
                    BeginnerTutorialProgressModel m = Progress(s, false);
                    PureAssert.IsTrue(m.CompleteStep((BeginnerTutorialStep)s, "cause-" + s));
                    AssertState(m, s + 1, false); m.Reenable(); AssertState(m, s + 1, true);
                });
                add("card-parity-" + s, delegate {
                    BeginnerTutorialProgressModel m = Progress(s, true);
                    BeginnerTutorialCard en = m.GetCurrentCard("en"), ja = m.GetCurrentCard("ja");
                    PureAssert.AreEqual((BeginnerTutorialStep)s, en.Step); PureAssert.AreEqual(en.Step, ja.Step);
                    PureAssert.IsFalse(String.IsNullOrWhiteSpace(en.CurrentMode)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(ja.CurrentMode));
                    PureAssert.IsFalse(String.IsNullOrWhiteSpace(en.WhyItMatters)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(ja.WhyItMatters));
                    PureAssert.IsFalse(String.IsNullOrWhiteSpace(en.NextClick)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(ja.NextClick));
                    PureAssert.AreNotEqual(en.CurrentMode, ja.CurrentMode);
                    PureAssert.AreEqual(en.NextClick, BeginnerTutorialProgressModel.GetStepCard((BeginnerTutorialStep)s, "en").NextClick);
                    PureAssert.AreEqual(ja.WhyItMatters, BeginnerTutorialProgressModel.GetStepCard((BeginnerTutorialStep)s, "ja").WhyItMatters);
                    AssertState(m, s, true);
                });
                for (int other = 0; other < 7; other++)
                {
                    int o = other;
                    if (o == s) continue;
                    add("out-of-order-" + s + "-" + o, delegate {
                        BeginnerTutorialProgressModel m = Progress(s, true);
                        PureAssert.Throws<InvalidOperationException>(delegate { m.CompleteStep((BeginnerTutorialStep)o, "fresh"); });
                        AssertState(m, s, true);
                        PureAssert.IsTrue(m.CompleteStep((BeginnerTutorialStep)s, "cause-" + s));
                    });
                    add("cross-step-key-" + s + "-" + o, delegate {
                        BeginnerTutorialProgressModel m = Progress(7, true);
                        PureAssert.Throws<InvalidOperationException>(delegate { m.CompleteStep((BeginnerTutorialStep)o, "cause-" + s); });
                        AssertState(m, 7, true);
                    });
                }
            }
            for (int variant = 0; variant < 32; variant++)
            {
                int v = variant;
                add("xml-tamper-" + v, delegate { RejectXml(Mutate(BeginnerTutorialXmlCodec.Serialize(Progress(3, true)), v)); });
            }
            string[] invalidXml = {
                "", "<Other/>", "<BeginnerTutorial/>", "<!DOCTYPE BeginnerTutorial [<!ENTITY x 'bad'>]><BeginnerTutorial>&x;</BeginnerTutorial>",
                "<BeginnerTutorial xmlns='urn:other' version='1' enabled='true' digest='" + new string('0', 64) + "'/>",
                "<BeginnerTutorial version='1' enabled='true' digest='" + new string('0', 64) + "'/><Other/>",
                new string(' ', 65537)
            };
            for (int i = 0; i < invalidXml.Length; i++)
            {
                string bad = invalidXml[i]; int index = i;
                add("xml-invalid-" + index, delegate { RejectXml(bad); });
            }
            string[] badKeys = { null, "", " ", " leading", "trailing ", "line\nbreak", "tab\tkey", new string('x', 257), "\ud800" };
            for (int i = 0; i < badKeys.Length; i++)
            {
                string key = badKeys[i]; int index = i;
                add("invalid-key-" + index, delegate {
                    BeginnerTutorialProgressModel m = Progress(0, true);
                    if (index == 8) PureAssert.Throws<XmlException>(delegate { m.CompleteStep((BeginnerTutorialStep)0, key); });
                    else PureAssert.Throws<ArgumentException>(delegate { m.CompleteStep((BeginnerTutorialStep)0, key); });
                    AssertState(m, 0, true);
                });
            }
            add("invalid-inputs", delegate {
                BeginnerTutorialProgressModel m = Progress(0, true);
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.CompleteStep((BeginnerTutorialStep)(-1), "key"); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.CompleteStep((BeginnerTutorialStep)7, "key"); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { BeginnerTutorialProgressModel.GetStepCard((BeginnerTutorialStep)7, "en"); });
                PureAssert.Throws<ArgumentException>(delegate { m.GetCurrentCard("EN"); });
                PureAssert.Throws<ArgumentException>(delegate { BeginnerTutorialProgressModel.GetStepCard((BeginnerTutorialStep)0, null); });
                PureAssert.Throws<ArgumentNullException>(delegate { BeginnerTutorialXmlCodec.Deserialize(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { BeginnerTutorialXmlCodec.Serialize(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { BeginnerTutorialXmlCodec.StateDigest(null); });
                AssertState(m, 0, true);
            });
            add("completed-cards-and-replays", delegate {
                BeginnerTutorialProgressModel m = Progress(7, true);
                PureAssert.IsNull(m.GetCurrentCard("en")); PureAssert.IsNull(m.GetCurrentCard("ja"));
                for (int i = 0; i < 7; i++) PureAssert.IsFalse(m.CompleteStep((BeginnerTutorialStep)i, "cause-" + i));
                AssertState(m, 7, true);
            });
            add("completion-keys-read-only", delegate {
                BeginnerTutorialProgressModel m = Progress(1, true);
                PureAssert.Throws<NotSupportedException>(delegate { ((System.Collections.Generic.IList<string>)m.CompletionCauseKeys)[0] = "other"; });
                AssertState(m, 1, true);
            });
        }
    }
}
