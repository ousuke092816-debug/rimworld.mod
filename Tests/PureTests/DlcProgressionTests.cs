using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class DlcProgressionTests
    {
        private static readonly SupportedDlcKind[] All = { SupportedDlcKind.Royalty, SupportedDlcKind.Ideology, SupportedDlcKind.Biotech, SupportedDlcKind.Odyssey };
        private static string Id(int d, int n) { return "INH_DLC_" + ((SupportedDlcKind)d) + "_" + n; }
        private static DlcMilestoneDefinition Def(string id, SupportedDlcKind d, int stage, string pre, string tj, string te, string dj, string de, string reward)
        { return new DlcMilestoneDefinition(id, d, stage, pre, tj, te, dj, de, reward); }
        private static DlcMilestoneDefinition Def(string id, SupportedDlcKind d, int stage, string pre)
        { return Def(id, d, stage, pre, "ja", "en", "ja", "en", "reward"); }
        private static void RejectCatalog(params DlcMilestoneDefinition[] values)
        { PureAssert.Throws<ArgumentException>(delegate { InheritanceDlcMilestones.ValidateCatalog(values); }); }
        private static DlcProgressionEngine Filled(int count)
        {
            DlcProgressionEngine e = new DlcProgressionEngine("scope");
            for (int i = 0; i < count; i++) e.CompleteMilestone("cause" + i, Id(i / 6, i % 6 + 1), "actor" + i, All, i + 1);
            return e;
        }
        private static void RoundTrip(DlcProgressionEngine e)
        {
            e.Validate(); string xml = DlcProgressionXmlCodec.Serialize(e);
            DlcProgressionEngine copy = DlcProgressionXmlCodec.Deserialize(xml, "scope");
            PureAssert.AreEqual(xml, DlcProgressionXmlCodec.Serialize(copy));
            PureAssert.AreEqual(e.ReadCompletions().Count, copy.ReadCompletions().Count);
            foreach (DlcMilestoneDefinition d in e.Catalog) PureAssert.AreEqual(e.IsCompleted(d.Id), copy.IsCompleted(d.Id));
            for (int i = 0; i < e.ReadCompletions().Count; i++)
            {
                DlcCompletionRecordSnapshot a = e.ReadCompletions()[i], b = copy.ReadCompletions()[i];
                PureAssert.AreEqual(a.Id, b.Id); PureAssert.AreEqual(a.Cause, b.Cause); PureAssert.AreEqual(a.MilestoneId, b.MilestoneId);
                PureAssert.AreEqual(a.Dlc, b.Dlc); PureAssert.AreEqual(a.ActorId, b.ActorId); PureAssert.AreEqual(a.Tick, b.Tick); PureAssert.AreEqual(a.Digest, b.Digest);
            }
        }
        private static string Change(string xml, Action<XmlDocument> edit)
        { XmlDocument doc = new XmlDocument(); doc.LoadXml(xml); edit(doc); return doc.OuterXml; }
        private static void RejectXml(string xml) { PureAssert.Throws<Exception>(delegate { DlcProgressionXmlCodec.Deserialize(xml, "scope"); }); }
        public static void Register(TestSuiteRunner runner)
        {
            for (int d = 0; d < 4; d++) for (int n = 1; n <= 6; n++)
            {
                int dlc = d, index = n;
                runner.Add("DLC catalog " + d + "/" + n, delegate {
                    IList<DlcMilestoneDefinition> c = InheritanceDlcMilestones.CreateStandard24(); DlcMilestoneDefinition m = c[dlc * 6 + index - 1];
                    PureAssert.AreEqual(24, c.Count); PureAssert.AreEqual(Id(dlc, index), m.Id); PureAssert.AreEqual((SupportedDlcKind)dlc, m.Dlc);
                    PureAssert.AreEqual((index - 1) / 2 + 1, m.StageOrder); PureAssert.IsTrue(m.Id.StartsWith("INH_DLC_"));
                    PureAssert.IsFalse(m.Id.ToLowerInvariant().Contains("anomaly")); PureAssert.AreEqual(index < 3 ? null : Id(dlc, index - 2), m.PrerequisiteId);
                });
                runner.Add("DLC completion " + d + "/" + n, delegate {
                    DlcProgressionEngine e = new DlcProgressionEngine("scope");
                    for (int j = 1; j <= index; j++) e.CompleteMilestone("c" + j, Id(dlc, j), "actor", All, j);
                    PureAssert.IsTrue(e.IsCompleted(Id(dlc, index))); PureAssert.AreEqual(index, e.ReadCompletions().Count); e.Validate();
                });
            }
            runner.Add("DLC catalog unique and acyclic", delegate {
                IList<DlcMilestoneDefinition> c = InheritanceDlcMilestones.CreateStandard24(); Dictionary<string, DlcMilestoneDefinition> map = new Dictionary<string, DlcMilestoneDefinition>();
                foreach (DlcMilestoneDefinition m in c) map.Add(m.Id, m);
                foreach (DlcMilestoneDefinition m in c) { HashSet<string> seen = new HashSet<string>(); DlcMilestoneDefinition p = m; while (p != null) { PureAssert.IsTrue(seen.Add(p.Id)); PureAssert.AreEqual(m.Dlc, p.Dlc); p = p.PrerequisiteId == null ? null : map[p.PrerequisiteId]; } }
                InheritanceDlcMilestones.ValidateCatalog(c);
            });
            runner.Add("DLC catalog null", delegate { PureAssert.Throws<ArgumentNullException>(delegate { InheritanceDlcMilestones.ValidateCatalog(null); }); });
            runner.Add("DLC catalog empty", delegate { RejectCatalog(); });
            runner.Add("DLC catalog null item", delegate { RejectCatalog((DlcMilestoneDefinition)null); });
            runner.Add("DLC catalog duplicate", delegate { RejectCatalog(Def("INH_DLC_A", All[0], 1, null), Def("INH_DLC_A", All[0], 1, null)); });
            runner.Add("DLC catalog prefix", delegate { RejectCatalog(Def("bad", All[0], 1, null)); });
            foreach (string id in new string[] { "INH_DLC_anomaly", "INH_DLC_AnOmAlY" }) { string value = id; runner.Add("DLC catalog anomaly " + value, delegate { RejectCatalog(Def(value, All[0], 1, null)); }); }
            runner.Add("DLC catalog enum", delegate { RejectCatalog(Def("INH_DLC_A", (SupportedDlcKind)42, 1, null)); });
            foreach (int stage in new int[] { 0, 4 }) { int value = stage; runner.Add("DLC catalog stage " + stage, delegate { RejectCatalog(Def("INH_DLC_A", All[0], value, null)); }); }
            for (int i = 0; i < 5; i++) { int field = i; runner.Add("DLC catalog empty field " + i, delegate { string[] v = { "ja", "en", "ja", "en", "reward" }; v[field] = " "; RejectCatalog(Def("INH_DLC_A", All[0], 1, null, v[0], v[1], v[2], v[3], v[4])); }); }
            runner.Add("DLC catalog missing prerequisite", delegate { RejectCatalog(Def("INH_DLC_A", All[0], 2, "INH_DLC_B")); });
            runner.Add("DLC catalog cross prerequisite", delegate { RejectCatalog(Def("INH_DLC_A", All[0], 1, null), Def("INH_DLC_B", All[1], 2, "INH_DLC_A")); });
            runner.Add("DLC catalog self cycle", delegate { RejectCatalog(Def("INH_DLC_A", All[0], 1, "INH_DLC_A")); });
            runner.Add("DLC catalog two cycle", delegate { RejectCatalog(Def("INH_DLC_A", All[0], 1, "INH_DLC_B"), Def("INH_DLC_B", All[0], 2, "INH_DLC_A")); });
            runner.Add("DLC catalog three cycle", delegate { RejectCatalog(Def("INH_DLC_A", All[0], 1, "INH_DLC_B"), Def("INH_DLC_B", All[0], 2, "INH_DLC_C"), Def("INH_DLC_C", All[0], 3, "INH_DLC_A")); });
            runner.Add("DLC base game", delegate { bool anomaly; PureAssert.AreEqual(0, InheritanceDlcMilestones.ParseActiveDlcs(new string[0], out anomaly).Count); PureAssert.IsFalse(anomaly); PureAssert.AreEqual(0, new DlcProgressionEngine("scope").GetAvailableMilestones(new SupportedDlcKind[0]).Count); });
            for (int d = 0; d < 4; d++) for (int variant = 0; variant < 3; variant++)
            { int dlc = d, v = variant; runner.Add("DLC parse " + d + "/" + variant, delegate { bool anomaly; string name = All[dlc].ToString(); string input = v == 0 ? name : v == 1 ? "ludeon.rimworld." + name.ToUpperInvariant() : "  " + name.ToLowerInvariant() + "  "; IList<SupportedDlcKind> result = InheritanceDlcMilestones.ParseActiveDlcs(new string[] { input, input }, out anomaly); PureAssert.AreEqual(1, result.Count); PureAssert.AreEqual(All[dlc], result[0]); PureAssert.IsFalse(anomaly); }); }
            runner.Add("DLC parse all sorted", delegate { bool anomaly; IList<SupportedDlcKind> result = InheritanceDlcMilestones.ParseActiveDlcs(new string[] { "Odyssey", "Biotech", "royalty", "Ideology", "royalty", "other", null }, out anomaly); PureAssert.AreEqual(4, result.Count); for (int i = 0; i < 4; i++) PureAssert.AreEqual(All[i], result[i]); PureAssert.IsFalse(anomaly); });
            runner.Add("DLC parse null", delegate { bool anomaly; PureAssert.AreEqual(0, InheritanceDlcMilestones.ParseActiveDlcs(null, out anomaly).Count); PureAssert.IsFalse(anomaly); });
            foreach (string name in new string[] { "anomaly", "ludeon.rimworld.ANOMALY" }) { string input = name; runner.Add("DLC parse excluded " + name, delegate { bool anomaly; PureAssert.AreEqual(0, InheritanceDlcMilestones.ParseActiveDlcs(new string[] { input }, out anomaly).Count); PureAssert.IsTrue(anomaly); }); }
            runner.Add("DLC removed history preserved", delegate { DlcProgressionEngine e = Filled(2); string before = DlcProgressionXmlCodec.Serialize(e); DlcCompatibilityReport r = e.EvaluateCompatibility(new string[] { "biotech", "anomaly" }); PureAssert.AreEqual(1, r.MissingDlcsWithHistory.Count); PureAssert.AreEqual(All[0], r.MissingDlcsWithHistory[0]); PureAssert.AreEqual(2, r.HistoricalRecordsPreservedCount); PureAssert.AreEqual(2, r.BlockedHistoricalMilestoneIds.Count); PureAssert.IsTrue(r.BlockedHistoricalMilestoneIds.Contains(Id(0, 1))); PureAssert.IsTrue(r.BlockedHistoricalMilestoneIds.Contains(Id(0, 2))); PureAssert.IsTrue(r.AnomalyPresentInInput); PureAssert.IsTrue(r.AvailableMilestoneIds.Contains(Id(2, 1))); PureAssert.AreEqual(before, DlcProgressionXmlCodec.Serialize(e)); e.CompleteMilestone("next", Id(2, 1), "actor", new SupportedDlcKind[] { All[2] }, 3); PureAssert.AreEqual(3, e.ReadCompletions().Count); });
            runner.Add("DLC inactive", delegate { PureAssert.Throws<InvalidOperationException>(delegate { new DlcProgressionEngine("scope").CompleteMilestone("c", Id(0, 1), "a", new SupportedDlcKind[0], 0); }, "DlcNotActive"); });
            runner.Add("DLC missing prerequisite", delegate { PureAssert.Throws<InvalidOperationException>(delegate { new DlcProgressionEngine("scope").CompleteMilestone("c", Id(0, 3), "a", All, 0); }, "PrerequisiteNotMet"); });
            runner.Add("DLC unknown milestone", delegate { PureAssert.Throws<InvalidOperationException>(delegate { new DlcProgressionEngine("scope").CompleteMilestone("c", "unknown", "a", All, 0); }, "UnknownMilestone"); });
            runner.Add("DLC replay idempotent", delegate { DlcProgressionEngine e = Filled(1); DlcCompletionRecordSnapshot r = e.CompleteMilestone("cause0", Id(0, 1), "actor0", All, 1); PureAssert.AreEqual(e.ReadCompletions()[0].Digest, r.Digest); PureAssert.AreEqual(1, e.ReadCompletions().Count); });
            for (int i = 0; i < 3; i++) { int field = i; runner.Add("DLC cause conflict " + i, delegate { DlcProgressionEngine e = Filled(1); PureAssert.Throws<InvalidOperationException>(delegate { e.CompleteMilestone("cause0", field == 0 ? Id(0, 2) : Id(0, 1), field == 1 ? "other" : "actor0", All, field == 2 ? 2 : 1); }, "CauseConflict"); }); }
            runner.Add("DLC already completed", delegate { DlcProgressionEngine e = Filled(1); PureAssert.Throws<InvalidOperationException>(delegate { e.CompleteMilestone("other", Id(0, 1), "actor", All, 2); }, "AlreadyCompleted"); });
            runner.Add("DLC negative tick", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new DlcProgressionEngine("scope").CompleteMilestone("c", Id(0, 1), "a", All, -1); }); });
            runner.Add("DLC tick regression", delegate { DlcProgressionEngine e = Filled(1); PureAssert.Throws<InvalidOperationException>(delegate { e.CompleteMilestone("other", Id(0, 2), "actor", All, 0); }, "TickRegression"); });
            foreach (string token in new string[] { null, "", " ", "bad token", "bad\nvalue" }) for (int i = 0; i < 2; i++) { string value = token; int field = i; runner.Add("DLC invalid token " + (token == null ? "null" : token.Replace("\n", "newline")) + "/" + i, delegate { PureAssert.Throws<ArgumentException>(delegate { new DlcProgressionEngine("scope").CompleteMilestone(field == 0 ? value : "c", Id(0, 1), field == 1 ? value : "a", All, 0); }); }); }
            foreach (int count in new int[] { 0, 1, 6, 12, 18, 24 }) { int value = count; runner.Add("DLC XML round trip " + count, delegate { RoundTrip(Filled(value)); }); }
            RegisterXml(runner);
        }
        private static void RegisterXml(TestSuiteRunner runner)
        {
            string empty = DlcProgressionXmlCodec.Serialize(Filled(0)), one = DlcProgressionXmlCodec.Serialize(Filled(1)), three = DlcProgressionXmlCodec.Serialize(Filled(3));
            runner.Add("DLC XML DTD", delegate { RejectXml("<!DOCTYPE DlcProgression [<!ENTITY x 'x'>]>" + empty); });
            runner.Add("DLC XML root", delegate { RejectXml(empty.Replace("DlcProgression", "Wrong")); });
            runner.Add("DLC XML root unknown attribute", delegate { RejectXml(Change(empty, delegate(XmlDocument x) { x.DocumentElement.SetAttribute("extra", "x"); })); });
            runner.Add("DLC XML container unknown attribute", delegate { RejectXml(Change(empty, delegate(XmlDocument x) { ((XmlElement)x.DocumentElement.FirstChild).SetAttribute("extra", "x"); })); });
            runner.Add("DLC XML item unknown attribute", delegate { RejectXml(Change(one, delegate(XmlDocument x) { ((XmlElement)x.SelectSingleNode("//Completion")).SetAttribute("extra", "x"); })); });
            runner.Add("DLC XML unknown element", delegate { RejectXml(Change(empty, delegate(XmlDocument x) { x.DocumentElement.AppendChild(x.CreateElement("Unknown")); })); });
            runner.Add("DLC XML duplicate container", delegate { RejectXml(Change(empty, delegate(XmlDocument x) { x.DocumentElement.AppendChild(x.DocumentElement.FirstChild.CloneNode(true)); })); });
            runner.Add("DLC XML missing container", delegate { RejectXml(Change(empty, delegate(XmlDocument x) { x.DocumentElement.RemoveAll(); x.DocumentElement.SetAttribute("format", "1"); x.DocumentElement.SetAttribute("scopeId", "scope"); })); });
            foreach (string name in new string[] { "format", "scopeId" }) { string attr = name; runner.Add("DLC XML missing root " + name, delegate { RejectXml(Change(empty, delegate(XmlDocument x) { x.DocumentElement.RemoveAttribute(attr); })); }); }
            runner.Add("DLC XML missing count", delegate { RejectXml(Change(empty, delegate(XmlDocument x) { ((XmlElement)x.DocumentElement.FirstChild).RemoveAttribute("count"); })); });
            foreach (string name in new string[] { "id", "cause", "milestoneId", "dlc", "actorId", "tick", "digest" }) { string attr = name; runner.Add("DLC XML missing item " + name, delegate { RejectXml(Change(one, delegate(XmlDocument x) { ((XmlElement)x.SelectSingleNode("//Completion")).RemoveAttribute(attr); })); }); }
            runner.Add("DLC XML wrong format", delegate { RejectXml(empty.Replace("format=\"1\"", "format=\"2\"")); });
            runner.Add("DLC XML count mismatch", delegate { RejectXml(empty.Replace("count=\"0\"", "count=\"1\"")); });
            runner.Add("DLC XML invalid enum", delegate { RejectXml(one.Replace("dlc=\"Royalty\"", "dlc=\"99\"")); });
            runner.Add("DLC XML invalid tick", delegate { RejectXml(one.Replace("tick=\"1\"", "tick=\"-1\"")); });
            runner.Add("DLC XML digest", delegate { RejectXml(Change(one, delegate(XmlDocument x) { ((XmlElement)x.SelectSingleNode("//Completion")).SetAttribute("digest", "tampered"); })); });
            runner.Add("DLC XML prerequisite earlier tick", delegate { RejectXml(Change(three, delegate(XmlDocument x) { XmlElement r = (XmlElement)x.SelectNodes("//Completion")[2]; r.SetAttribute("tick", "0"); r.SetAttribute("digest", DlcProgressionUtil.Hash("scope", r.GetAttribute("id"), r.GetAttribute("cause"), r.GetAttribute("milestoneId"), SupportedDlcKind.Royalty, r.GetAttribute("actorId"), 0)); })); });
            runner.Add("DLC XML stage two without prerequisite", delegate { RejectXml(Change(three, delegate(XmlDocument x) { XmlNodeList items = x.SelectNodes("//Completion"); XmlNode container = items[0].ParentNode; container.RemoveChild(items[1]); container.RemoveChild(items[0]); ((XmlElement)container).SetAttribute("count", "1"); })); });
            runner.Add("DLC XML scope mismatch", delegate { PureAssert.Throws<FormatException>(delegate { DlcProgressionXmlCodec.Deserialize(empty, "other"); }); });
            runner.Add("DLC XML null engine", delegate { PureAssert.Throws<ArgumentNullException>(delegate { DlcProgressionXmlCodec.Serialize(null); }); });
            runner.Add("DLC XML faulted engine", delegate { DlcProgressionEngine e = Filled(1); e.Restore(e.ReadCompletions()[0]); PureAssert.Throws<InvalidOperationException>(delegate { e.Validate(); }); PureAssert.IsTrue(e.IsFaulted); PureAssert.Throws<InvalidOperationException>(delegate { DlcProgressionXmlCodec.Serialize(e); }); });
            runner.Add("DLC XML duplicate record", delegate { RejectXml(Change(one, delegate(XmlDocument x) { XmlNode r = x.SelectSingleNode("//Completion"); r.ParentNode.AppendChild(r.CloneNode(true)); ((XmlElement)r.ParentNode).SetAttribute("count", "2"); })); });
        }
    }
}
