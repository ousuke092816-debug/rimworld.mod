using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class FourDlcSynergyMatrixTests
    {
        private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private static readonly string[] Features = { "Titles", "Permits", "Memes", "Precepts", "Genes", "Xenotypes", "Expeditions", "Relics" };
        private static readonly string[] Pairs = { "Royalty+Ideology", "Royalty+Biotech", "Royalty+Odyssey", "Ideology+Biotech", "Ideology+Odyssey", "Biotech+Odyssey" };
        private static FourDlcMatrixReport baseline;
        private static FourDlcMatrixReport failures;
        private static FourDlcMatrixReport Baseline()
        {
            if (baseline == null) baseline = FourDlcSynergyMatrixModel.Audit(Fixtures());
            return baseline;
        }
        private static List<FourDlcObservation> Fixtures()
        {
            List<FourDlcObservation> list = new List<FourDlcObservation>();
            for (int i = 0; i < 16; i++) list.Add(FourDlcSynergyMatrixModel.CreateExpectedObservation(i));
            return list;
        }
        private static FourDlcObservation Change(FourDlcObservation o, bool baseWorks, bool saveWorks, int genes, int xenotypes, IEnumerable<string> features, IEnumerable<string> pairs, IEnumerable<string> dependencies)
        { return new FourDlcObservation(o.Mask, baseWorks, saveWorks, genes, xenotypes, features, pairs, dependencies); }
        private static FourDlcMatrixReport Failures()
        {
            if (failures == null) {
                List<FourDlcObservation> list = Fixtures();
                for (int variant = 0; variant < 8; variant++) {
                    FourDlcObservation o = list[variant];
                    list[variant] = Change(o, variant != 0, variant != 1,
                        o.GeneCount + (variant == 2 ? 1 : 0), o.XenotypeCount + (variant == 3 ? 1 : 0),
                        variant == 4 ? (IEnumerable<string>)new string[0] : o.Features,
                        variant == 5 ? (IEnumerable<string>)new string[0] : o.Synergies,
                        variant >= 6 ? new string[] { "Odyssey" } : new string[0]);
                }
                failures = FourDlcSynergyMatrixModel.Audit(list);
            }
            return failures;
        }
        private static void Add(TestSuiteRunner runner, string name, Action action)
        { runner.Add("four DLC matrix " + name, action); }
        private static void RejectXml(string xml)
        {
            try { FourDlcMatrixXmlCodec.Deserialize(xml); }
            catch (FormatException) { return; }
            catch (XmlException) { return; }
            catch (ArgumentException) { return; }
            throw new Exception("Invalid XML was accepted");
        }
        private static string ReplaceOnce(string input, string oldValue, string newValue)
        {
            int index = input.IndexOf(oldValue, StringComparison.Ordinal);
            if (index < 0) throw new Exception("Tamper target missing: " + oldValue);
            return input.Substring(0, index) + newValue + input.Substring(index + oldValue.Length);
        }
        // Hash the exact altered bytes with the digest attribute removed, as the codec does.
        private static string Rehash(string xml)
        {
            int start = xml.IndexOf(" stateDigest=\"", StringComparison.Ordinal);
            if (start < 0) throw new Exception("Missing digest");
            int end = xml.IndexOf('"', start + " stateDigest=\"".Length);
            string body = xml.Remove(start, end - start + 1);
            StringBuilder hash = new StringBuilder();
            using (SHA256 sha = SHA256.Create())
                foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(body))) hash.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return body.Insert(start, " stateDigest=\"" + hash.ToString() + "\"");
        }
        private static void CheckHistory(int mask, int removed)
        {
            List<SupportedDlcKind> active = new List<SupportedDlcKind>();
            List<string> remaining = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) {
                active.Add((SupportedDlcKind)i); if (i != removed) remaining.Add(Dlcs[i]);
            }
            DlcProgressionEngine engine = new DlcProgressionEngine("history92b");
            foreach (SupportedDlcKind dlc in active)
                engine.CompleteMilestone("cause" + (int)dlc, "INH_DLC_" + dlc + "_1", "actor", active, (int)dlc);
            string before = DlcProgressionXmlCodec.Serialize(engine);
            DlcProgressionEngine restored = DlcProgressionXmlCodec.Deserialize(before, "history92b");
            DlcCompatibilityReport off = restored.EvaluateCompatibility(remaining);
            string id = "INH_DLC_" + Dlcs[removed] + "_1";
            PureAssert.AreEqual(active.Count, off.HistoricalRecordsPreservedCount);
            PureAssert.AreEqual(1, off.MissingDlcsWithHistory.Count);
            PureAssert.AreEqual((SupportedDlcKind)removed, off.MissingDlcsWithHistory[0]);
            PureAssert.AreEqual(1, off.BlockedHistoricalMilestoneIds.Count);
            PureAssert.AreEqual(id, off.BlockedHistoricalMilestoneIds[0]);
            PureAssert.IsTrue(restored.IsCompleted(id));
            foreach (string available in off.AvailableMilestoneIds)
                PureAssert.IsFalse(available.StartsWith("INH_DLC_" + Dlcs[removed] + "_", StringComparison.Ordinal));
            PureAssert.AreEqual(before, DlcProgressionXmlCodec.Serialize(restored));
            remaining.Add(Dlcs[removed]);
            DlcCompatibilityReport on = restored.EvaluateCompatibility(remaining);
            PureAssert.AreEqual(0, on.MissingDlcsWithHistory.Count);
            PureAssert.AreEqual(0, on.BlockedHistoricalMilestoneIds.Count);
            PureAssert.AreEqual(active.Count, on.HistoricalRecordsPreservedCount);
            PureAssert.AreEqual(before, DlcProgressionXmlCodec.Serialize(restored));
            PureAssert.AreEqual(before, DlcProgressionXmlCodec.Serialize(engine));
        }
        public static void Register(TestSuiteRunner runner)
        {
            for (int m = 0; m < 16; m++) {
                int mask = m;
                Add(runner, "supported state " + mask, delegate {
                    FourDlcObservation o = Baseline().Observations[mask]; FourDlcMatrixState s = Baseline().States[mask * 2];
                    PureAssert.AreEqual(mask, o.Mask); PureAssert.AreEqual(mask, s.Mask);
                    PureAssert.IsFalse(s.AnomalyRequested); PureAssert.IsTrue(s.Accepted);
                    PureAssert.IsTrue(s.FeatureSetValid && s.DependenciesValid && s.HistoricalProgressPreserved && s.Passed);
                    PureAssert.IsTrue(FourDlcSynergyMatrixModel.AcceptRequest(mask, false));
                    for (int bit = 0; bit < 4; bit++) for (int n = 0; n < 2; n++)
                        PureAssert.AreEqual((mask & (1 << bit)) != 0, o.Features.Contains(Features[bit * 2 + n]));
                    PureAssert.AreEqual((mask & 4) == 0 ? 0 : 300, o.GeneCount);
                    PureAssert.AreEqual((mask & 4) == 0 ? 0 : 16, o.XenotypeCount);
                });
                Add(runner, "excluded request " + mask, delegate {
                    FourDlcMatrixState s = Baseline().States[mask * 2 + 1];
                    PureAssert.AreEqual(mask, s.Mask); PureAssert.IsTrue(s.AnomalyRequested);
                    PureAssert.IsFalse(s.Accepted); PureAssert.IsTrue(s.Passed);
                    PureAssert.IsFalse(FourDlcSynergyMatrixModel.AcceptRequest(mask, true));
                });
                int p = 0;
                for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++, p++) {
                    int pair = p; int bits = (1 << a) | (1 << b);
                    Add(runner, "pair " + mask + "/" + Pairs[pair], delegate {
                        PureAssert.AreEqual((mask & bits) == bits, Baseline().Observations[mask].Synergies.Contains(Pairs[pair]));
                    });
                }
                for (int d = 0; d < 4; d++) if ((mask & (1 << d)) != 0) {
                    int removed = d;
                    Add(runner, "history toggle " + mask + "/" + Dlcs[removed], delegate { CheckHistory(mask, removed); });
                }
            }
            Add(runner, "complete report and deterministic input order", delegate {
                FourDlcMatrixReport r = Baseline(); List<FourDlcObservation> reversed = Fixtures(); reversed.Reverse();
                FourDlcMatrixReport other = FourDlcSynergyMatrixModel.Audit(reversed);
                PureAssert.IsTrue(r.Passed); PureAssert.AreEqual(16, r.Observations.Count); PureAssert.AreEqual(32, r.States.Count);
                PureAssert.AreEqual(64, r.StateDigest.Length); PureAssert.AreEqual(r.StateDigest, other.StateDigest);
                PureAssert.AreEqual(FourDlcMatrixXmlCodec.Serialize(r), FourDlcMatrixXmlCodec.Serialize(other));
            });
            Add(runner, "canonical XML round trip", delegate {
                string xml = FourDlcMatrixXmlCodec.Serialize(Baseline()); FourDlcMatrixReport r = FourDlcMatrixXmlCodec.Deserialize(xml);
                PureAssert.AreEqual(xml, FourDlcMatrixXmlCodec.Serialize(r)); PureAssert.AreEqual(Baseline().StateDigest, r.StateDigest);
            });
            for (int v = 0; v < 8; v++) {
                int variant = v;
                Add(runner, "failed observation " + variant, delegate {
                    FourDlcMatrixReport failed = Failures();
                    PureAssert.IsFalse(failed.Passed);
                    FourDlcMatrixState state = failed.States[variant * 2]; PureAssert.IsFalse(state.Passed);
                    if (variant == 4 || variant == 5 || variant == 2 || variant == 3) PureAssert.IsFalse(state.FeatureSetValid);
                    if (variant >= 6) PureAssert.IsFalse(state.DependenciesValid);
                    if (variant == 0) {
                        string xml = FourDlcMatrixXmlCodec.Serialize(failed); FourDlcMatrixReport decoded = FourDlcMatrixXmlCodec.Deserialize(xml);
                        PureAssert.IsFalse(decoded.Passed); PureAssert.AreEqual(xml, FourDlcMatrixXmlCodec.Serialize(decoded));
                    }
                    PureAssert.AreNotEqual(Baseline().StateDigest, failed.StateDigest);
                });
            }
            string[,] changes = {
                { "format=\"1\"", "format=\"2\"" }, { "stateDigest=\"", "stateDigest=\"0" },
                { "passed=\"true\"", "passed=\"false\"" }, { "mask=\"0\"", "mask=\"00\"" },
                { "baseWorks=\"true\"", "baseWorks=\"false\"" }, { "saveWorks=\"true\"", "saveWorks=\"false\"" },
                { "genes=\"300\"", "genes=\"299\"" }, { "xenotypes=\"16\"", "xenotypes=\"15\"" },
                { "anomalyRequested=\"false\"", "anomalyRequested=\"true\"" }, { "accepted=\"true\"", "accepted=\"false\"" },
                { "features=\"true\"", "features=\"false\"" }, { "dependencies=\"true\"", "dependencies=\"false\"" },
                { "history=\"true\"", "history=\"false\"" }, { "<Features", "<Features extra=\"x\"" },
                { "<Item name=\"Titles\"", "<Item name=\"Unknown\"" }, { "<Synergies", "<Unknown" },
                { "<RequiredDlcs", "<RequiredDlcs extra=\"x\"" }, { "<Observation ", "<Observation extra=\"x\" " },
                { "<State ", "<State extra=\"x\" " }, { "<FourDlcMatrixReport ", "<FourDlcMatrixReport extra=\"x\" " },
                { "baseWorks=\"true\"", "baseWorks=\"True\"" }, { "genes=\"0\"", "genes=\"-1\"" },
                { "mask=\"0\"", "mask=\"16\"" }, { "<Features />", "<Features><Item name=\"Titles\" /></Features>" },
                { "<Synergies />", "<Synergies><Item name=\"Royalty+Anomaly\" /></Synergies>" },
                { "<RequiredDlcs />", "<RequiredDlcs><Item name=\"Anomaly\" /></RequiredDlcs>" }
            };
            for (int i = 0; i < changes.GetLength(0); i++) {
                string from = changes[i, 0]; string to = changes[i, 1]; int number = i;
                Add(runner, "XML rejects tamper " + number, delegate { RejectXml(ReplaceOnce(FourDlcMatrixXmlCodec.Serialize(Baseline()), from, to)); });
            }
            string[] computed = { "accepted", "features", "dependencies", "history", "passed" };
            foreach (string item in computed) {
                string attribute = item;
                Add(runner, "XML rejects rehashed derived " + attribute, delegate {
                    string xml = ReplaceOnce(FourDlcMatrixXmlCodec.Serialize(Baseline()), attribute + "=\"true\"", attribute + "=\"false\"");
                    RejectXml(Rehash(xml));
                });
            }
            Add(runner, "XML rejects DTD", delegate { RejectXml("<!DOCTYPE FourDlcMatrixReport [<!ENTITY x 'bad'>]>" + FourDlcMatrixXmlCodec.Serialize(Baseline())); });
            Add(runner, "XML rejects trailing whitespace", delegate { RejectXml(FourDlcMatrixXmlCodec.Serialize(Baseline()) + " "); });
            Add(runner, "XML rejects duplicate observation", delegate {
                string xml = FourDlcMatrixXmlCodec.Serialize(Baseline()); int start = xml.IndexOf("<Observation", StringComparison.Ordinal);
                int end = xml.IndexOf("</Observation>", start, StringComparison.Ordinal) + "</Observation>".Length;
                RejectXml(xml.Insert(end, xml.Substring(start, end - start)));
            });
            Add(runner, "missing and duplicate observations", delegate {
                PureAssert.Throws<ArgumentException>(delegate { FourDlcSynergyMatrixModel.Audit(new FourDlcObservation[0]); });
                List<FourDlcObservation> list = Fixtures(); list.Add(list[0]);
                PureAssert.Throws<ArgumentException>(delegate { FourDlcSynergyMatrixModel.Audit(list); });
            });
            Add(runner, "invalid input and excluded vocabulary", delegate {
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { FourDlcSynergyMatrixModel.AcceptRequest(-1, false); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { FourDlcSynergyMatrixModel.AcceptRequest(16, true); });
                FourDlcObservation o = Fixtures()[15];
                PureAssert.Throws<ArgumentException>(delegate { Change(o, true, true, 300, 16, o.Features, o.Synergies, new string[] { "Anomaly" }); });
                PureAssert.Throws<ArgumentException>(delegate { Change(o, true, true, 300, 16, new string[] { "Titles", "Titles" }, o.Synergies, new string[0]); });
            });
        }
    }
}
