using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class SixNationTreatyAndCouncilTests
    {
        private static readonly string[] Ids = { "A", "B", "C", "D", "E", "F" };
        private static SixNationTreatyAndCouncilModel NewModel() { return new SixNationTreatyAndCouncilModel(Ids); }
        private static Dictionary<string, int> Cities(int n)
        {
            Dictionary<string, int> result = new Dictionary<string, int>();
            foreach (string id in Ids) result.Add(id, n);
            return result;
        }
        private static void RoundTrip(SixNationTreatyAndCouncilModel m)
        {
            string xml = SixNationTreatyCouncilXmlCodec.Serialize(m);
            SixNationTreatyAndCouncilModel copy = SixNationTreatyCouncilXmlCodec.Deserialize(xml);
            PureAssert.AreEqual(xml, SixNationTreatyCouncilXmlCodec.Serialize(copy));
            PureAssert.AreEqual(m.StateDigest, copy.StateDigest);
            PureAssert.AreEqual(m.CurrentDay, copy.CurrentDay);
            PureAssert.AreEqual(m.Treaties.Count, copy.Treaties.Count);
            foreach (string a in Ids) foreach (string b in Ids) if (a != b)
            {
                PureAssert.AreEqual(m.Relation(a, b), copy.Relation(a, b));
                PureAssert.AreEqual(m.Trust(a, b), copy.Trust(a, b));
                PureAssert.AreEqual(m.AtWar(a, b), copy.AtWar(a, b));
            }
        }
        private static string Rehash(string xml)
        {
            XmlDocument doc = new XmlDocument(); doc.LoadXml(xml);
            string payload = doc.DocumentElement.FirstChild.OuterXml;
            using (SHA256 hash = SHA256.Create())
            {
                StringBuilder s = new StringBuilder();
                foreach (byte b in hash.ComputeHash(Encoding.UTF8.GetBytes(payload))) s.Append(b.ToString("x2"));
                doc.DocumentElement.SetAttribute("digest", s.ToString());
            }
            return doc.OuterXml;
        }
        private static void Reject(string xml)
        {
            bool rejected = false;
            try { SixNationTreatyCouncilXmlCodec.Deserialize(xml); }
            catch (FormatException) { rejected = true; }
            catch (ArgumentException) { rejected = true; }
            catch (InvalidOperationException) { rejected = true; }
            catch (XmlException) { rejected = true; }
            PureAssert.IsTrue(rejected);
        }
        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("six-nation/" + name, test); };
            TreatyKind[] kinds = { TreatyKind.NonAggression, TreatyKind.TradePact, TreatyKind.TechExchangeAccord, TreatyKind.MutualDefense, TreatyKind.Ceasefire };
            int[] thresholds = { 0, 20, 40, 60, -100 };
            for (int i = 0; i < kinds.Length; i++)
            {
                TreatyKind kind = kinds[i]; int threshold = thresholds[i];
                add("threshold-" + kind, delegate {
                    PureAssert.AreEqual(threshold, SixNationTreatyAndCouncilModel.MinimumRelation(kind));
                    SixNationTreatyAndCouncilModel m = NewModel();
                    if (threshold > -100) { m.SetRelations("A", "B", threshold - 1, 0, 0); PureAssert.Throws<InvalidOperationException>(delegate { m.SignTreaty("A", "B", kind, 10, 0); }); }
                    m.SetRelations("A", "B", threshold, 0, 0);
                    TreatyRecord t = m.SignTreaty("B", "A", kind, 10, 1);
                    PureAssert.AreEqual("A", t.NationA); PureAssert.AreEqual("B", t.NationB); PureAssert.AreEqual(kind, t.Kind);
                    PureAssert.IsFalse(t.IsActive(0)); PureAssert.IsTrue(t.IsActive(1)); PureAssert.IsTrue(t.IsActive(10)); PureAssert.IsFalse(t.IsActive(11));
                    PureAssert.Throws<InvalidOperationException>(delegate { m.SignTreaty("A", "B", kind, 1, 10); });
                    m.SignTreaty("B", "A", kind, 1, 11); PureAssert.AreEqual(2, m.Treaties.Count); RoundTrip(m);
                });
                add("breach-cooldown-" + kind, delegate {
                    SixNationTreatyAndCouncilModel m = NewModel(); m.SetRelations("A", "B", 100, 100, 0);
                    TreatyRecord t = m.SignTreaty("A", "B", kind, 100, 0); m.BreachTreaty("B", "A", kind, 2);
                    PureAssert.IsTrue(t.Breached); PureAssert.IsFalse(t.IsActive(2)); PureAssert.AreEqual(32, t.CooldownUntilDay);
                    PureAssert.AreEqual(80, m.Relation("A", "B")); PureAssert.AreEqual(70, m.Trust("B", "A"));
                    PureAssert.Throws<InvalidOperationException>(delegate { m.BreachTreaty("A", "B", kind, 2); });
                    PureAssert.Throws<InvalidOperationException>(delegate { m.SignTreaty("A", "B", kind, 1, 31); });
                    m.SignTreaty("A", "B", kind, 1, 32); RoundTrip(m);
                });
                add("war-conflict-" + kind, delegate {
                    SixNationTreatyAndCouncilModel m = NewModel(); m.SetRelations("A", "B", 100, 0, 0); m.SetWar("A", "B", true, 0);
                    if (kind == TreatyKind.Ceasefire) { m.SignTreaty("A", "B", kind, 5, 1); PureAssert.IsFalse(m.AtWar("A", "B")); }
                    else { PureAssert.Throws<InvalidOperationException>(delegate { m.SignTreaty("A", "B", kind, 5, 1); }); m.SetWar("B", "A", false, 1); m.SignTreaty("A", "B", kind, 5, 1); }
                    PureAssert.Throws<InvalidOperationException>(delegate { m.SetWar("B", "A", true, 2); });
                    m.BreachTreaty("A", "B", kind, 2); m.SetWar("A", "B", true, 2); PureAssert.IsTrue(m.AtWar("B", "A")); RoundTrip(m);
                });
            }
            int[] relations = { -100, -60, -1, 0, 1, 59, 60, 100 };
            int[] threats = { 0, 10, 590, 600, 1000 };
            foreach (int relValue in relations) foreach (int threatValue in threats)
            {
                int rel = relValue, threat = threatValue;
                add("vote-boundaries-" + rel + "-" + threat, delegate {
                    SixNationTreatyAndCouncilModel m = NewModel();
                    for (int j = 1; j < 6; j++) m.SetRelations("A", Ids[j], rel, 0, 0);
                    CouncilResult result = m.Propose(CouncilResolution.Aid, "B", "A", threat, Cities(0), 1);
                    int score = rel + threat / 10; CouncilVote expected = score >= 60 ? CouncilVote.Yes : score < 0 ? CouncilVote.No : CouncilVote.Abstain;
                    PureAssert.AreEqual(CouncilVote.Yes, result.VoteOf("A"));
                    for (int j = 1; j < 6; j++) PureAssert.AreEqual(expected, result.VoteOf(Ids[j]));
                    PureAssert.AreEqual(expected == CouncilVote.Yes ? 6 : 1, result.Yes);
                    PureAssert.AreEqual(expected == CouncilVote.No ? 5 : 0, result.No);
                    PureAssert.AreEqual(expected == CouncilVote.Abstain ? 5 : 0, result.Abstain);
                    PureAssert.AreEqual(expected == CouncilVote.Yes, result.Passed);
                });
            }
            for (int yesCount = 1; yesCount <= 6; yesCount++) for (int noCount = 0; noCount <= 6 - yesCount; noCount++)
            {
                int yes = yesCount, no = noCount;
                add("quorum-" + yes + "-" + no, delegate {
                    SixNationTreatyAndCouncilModel m = NewModel();
                    for (int j = 1; j < 6; j++) m.SetRelations("A", Ids[j], j < yes ? 60 : j < yes + no ? -1 : 0, 0, 0);
                    CouncilResult result = m.Propose(CouncilResolution.JointDefense, "A", "A", 0, Cities(0), 0);
                    PureAssert.AreEqual(yes, result.Yes); PureAssert.AreEqual(no, result.No); PureAssert.AreEqual(6 - yes - no, result.Abstain);
                    PureAssert.AreEqual(yes + no >= 4 && yes > no, result.Passed);
                });
            }
            for (int i = 0; i < 30; i++)
            {
                int n = i;
                add("xml-roundtrip-" + n, delegate {
                    SixNationTreatyAndCouncilModel m = NewModel(); m.SetRelations("A", "B", 100 - n, n - 15, 0);
                    TreatyKind kind = kinds[n % kinds.Length]; m.SignTreaty("A", "B", kind, 20 + n, 1);
                    if (n % 2 == 0) m.BreachTreaty("A", "B", kind, 2);
                    m.Propose((CouncilResolution)(n % 3), "B", "A", n * 30, Cities(n), 3);
                    RoundTrip(m);
                });
            }
            string[] before = { "version=\"1\"", "<state", "<nation id=\"A\"", "id=\"B\"", "kind=\"relations\"", "a=\"A\"", "b=\"B\"", "value=\"\"", "number=\"80\"", "number=\"80\"", "number=\"80\"", "number=\"80\"", "extra=\"50\"", "day=\"0\"", "kind=\"sign\"", "value=\"TradePact\"", "number=\"10\"", "day=\"1\"", "<event", "<nation id=\"A\" />", "</state>", "</state>", "<SixNationTreatyCouncil ", "digest=\"", "<state", "<event", "id=\"F\"", "kind=\"sign\"", "extra=\"0\"", "number=\"10\"" };
            string[] after = { "version=\"2\"", "<state extra=\"x\"", "<nation extra=\"x\" id=\"A\"", "id=\"A\"", "kind=\"unknown\"", "a=\"Z\"", "b=\"A\"", "value=\"x\"", "number=\"080\"", "number=\"+80\"", "number=\"101\"", "number=\"oops\"", "extra=\"101\"", "day=\"-1\"", "kind=\"unknown\"", "value=\"tradepact\"", "number=\"0\"", "day=\"-1\"", "<event extra=\"x\"", "", "<unknown /></state>", "<!--x--></state>", "<Wrong ", "digest=\"bad", "<state xmlns=\"urn:x\"", "<event bogus=\"1\"", "id=\" F\"", "kind=\"breach\"", "extra=\"1\"", "number=\"-1\"" };
            for (int i = 0; i < before.Length; i++)
            {
                int index = i;
                add("xml-tamper-" + index, delegate {
                    SixNationTreatyAndCouncilModel m = NewModel(); m.SetRelations("A", "B", 80, 50, 0); m.SignTreaty("A", "B", TreatyKind.TradePact, 10, 1);
                    string xml = SixNationTreatyCouncilXmlCodec.Serialize(m); string bad = xml.Replace(before[index], after[index]);
                    PureAssert.AreNotEqual(xml, bad);
                    if (index != 18 && index != 22 && index != 23) bad = Rehash(bad);
                    Reject(bad);
                });
            }
            add("xml-dtd", delegate { Reject("<!DOCTYPE SixNationTreatyCouncil [<!ENTITY x 'x'>]><SixNationTreatyCouncil>&x;</SixNationTreatyCouncil>"); });
            add("deterministic-repeated-proposal", delegate {
                SixNationTreatyAndCouncilModel m = NewModel(); CouncilResult a = m.Propose(CouncilResolution.Relief, "A", "B", 500, Cities(2), 0);
                CouncilResult b = m.Propose(CouncilResolution.Relief, "A", "B", 500, Cities(2), 0);
                foreach (string id in Ids) PureAssert.AreEqual(a.VoteOf(id), b.VoteOf(id)); PureAssert.AreEqual(a.Passed, b.Passed); RoundTrip(m);
            });
            add("penalty-floor", delegate {
                SixNationTreatyAndCouncilModel m = NewModel(); m.SetRelations("A", "B", -100, -100, 0); m.SignTreaty("A", "B", TreatyKind.Ceasefire, 2, 0); m.BreachTreaty("A", "B", TreatyKind.Ceasefire, 1);
                PureAssert.AreEqual(-100, m.Relation("A", "B")); PureAssert.AreEqual(-100, m.Trust("A", "B"));
            });
        }
    }
}
