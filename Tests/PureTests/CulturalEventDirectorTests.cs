using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class CulturalEventDirectorTests
    {
        private static CulturalEventDirectorConfig Config(int seed, EventDirectorPacingMode mode, int global, int major, int cap, int pity)
        { return new CulturalEventDirectorConfig(seed, mode, global, major, cap, pity); }
        private static CulturalEventTriggerContext Context(int day, int threat)
        { return new CulturalEventTriggerContext(day, new string[] { "beta", "alpha" }, 20, threat, 1, 15, 1, 1); }
        private static CulturalEventDirectorEngine Engine(int seed, EventDirectorPacingMode mode)
        { return new CulturalEventDirectorEngine(Config(seed, mode, 2, 20, 4, 2)); }
        private static List<ScheduledCulturalEvent> Run(CulturalEventDirectorEngine engine, int first, int last, int threat)
        {
            List<ScheduledCulturalEvent> result = new List<ScheduledCulturalEvent>();
            for (int day = first; day <= last; day++) result.AddRange(engine.EvaluateDay(Context(day, threat)));
            return result;
        }
        private static string Events(IEnumerable<ScheduledCulturalEvent> events)
        {
            StringBuilder b = new StringBuilder();
            foreach (ScheduledCulturalEvent e in events)
                b.Append(e.EventId).Append('|').Append(e.Day).Append('|').Append(e.Category).Append('|').Append(e.Severity).Append('|').Append(e.CultureKey).Append('|').Append(e.TitleKey).Append('|').Append(e.DescriptionKey).Append('|').Append(e.DurationDays).Append('|').Append(e.EffectMagnitude).Append('|').Append(e.CauseSeedHash).Append('\n');
            return b.ToString();
        }
        private static void RejectXml(string xml) { PureAssert.Throws<Exception>(delegate { CulturalEventDirectorXmlCodec.ImportXml(xml); }); }
        private static string XmlAt(int day)
        { CulturalEventDirectorEngine e = Engine(17, EventDirectorPacingMode.FrontierHard); Run(e, 0, day, 90); return CulturalEventDirectorXmlCodec.ExportXml(e); }
        private static string Tamper(string xml, string xpath, string attribute, string value)
        {
            XmlDocument doc = new XmlDocument(); doc.LoadXml(xml);
            XmlElement node = (XmlElement)doc.SelectSingleNode(xpath); PureAssert.IsNotNull(node);
            node.SetAttribute(attribute, value); return doc.OuterXml;
        }
        private static void CheckSchedule(int seed, EventDirectorPacingMode mode)
        {
            CulturalEventDirectorEngine engine = Engine(seed, mode);
            List<ScheduledCulturalEvent> events = Run(engine, 0, 119, 90);
            PureAssert.IsTrue(events.Count > 5); PureAssert.IsTrue(engine.VerifyIntegrity());
            Dictionary<CulturalEventCategory, int> previous = new Dictionary<CulturalEventCategory, int>();
            int[] quadrums = new int[8]; int lastMajor = -10000; ScheduledCulturalEvent last = null;
            foreach (ScheduledCulturalEvent e in events)
            {
                if (last != null) PureAssert.IsTrue(e.Day - last.Day >= 2);
                if (previous.ContainsKey(e.Category)) PureAssert.IsTrue(e.Day - previous[e.Category] >= CulturalEventDirectorEngine.GetCategoryCooldownDays(e.Category));
                previous[e.Category] = e.Day; quadrums[e.Day / 15]++;
                if (e.Severity == EventSeverityTier.MajorCrisis)
                { PureAssert.IsTrue(e.Day - lastMajor >= 20); if (last != null) PureAssert.AreNotEqual(EventSeverityTier.MajorCrisis, last.Severity); lastMajor = e.Day; }
                last = e;
            }
            foreach (int count in quadrums) PureAssert.IsTrue(count <= 4);
        }
        public static void Register(TestSuiteRunner r)
        {
            r.Add("director null config", delegate { PureAssert.Throws<ArgumentNullException>(delegate { new CulturalEventDirectorEngine(null); }); });
            r.Add("director invalid pacing", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Config(1, (EventDirectorPacingMode)99, 0, 0, 1, 1); }); });
            r.Add("director negative global cooldown", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Config(1, EventDirectorPacingMode.Standard, -1, 0, 1, 1); }); });
            r.Add("director negative major cooldown", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Config(1, EventDirectorPacingMode.Standard, 0, -1, 1, 1); }); });
            r.Add("director zero cap", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Config(1, EventDirectorPacingMode.Standard, 0, 0, 0, 1); }); });
            r.Add("director negative cap", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Config(1, EventDirectorPacingMode.Standard, 0, 0, -1, 1); }); });
            r.Add("director zero pity", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Config(1, EventDirectorPacingMode.Standard, 0, 0, 1, 0); }); });
            r.Add("director all integer seeds accepted", delegate { Config(Int32.MinValue, EventDirectorPacingMode.Standard, 0, 0, 1, 1); Config(0, EventDirectorPacingMode.Standard, 0, 0, 1, 1); Config(Int32.MaxValue, EventDirectorPacingMode.Standard, 0, 0, 1, 1); });
            r.Add("director negative day", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Context(-1, 0); }); });
            r.Add("director null cultures", delegate { PureAssert.Throws<ArgumentNullException>(delegate { new CulturalEventTriggerContext(0, null, 0, 0, 0, 0, 0, 0); }); });
            r.Add("director empty culture collection valid", delegate { var e = Engine(1, EventDirectorPacingMode.Standard); e.EvaluateDay(new CulturalEventTriggerContext(0, new string[0], 0, 0, 0, 0, 0, 0)); PureAssert.IsTrue(e.VerifyIntegrity()); });
            foreach (string invalid in new string[] { "", "a b", "a&b", new string('a', 129) }) { string key = invalid; r.Add("director invalid culture " + key.Length + ":" + key.Substring(0, Math.Min(3, key.Length)), delegate { PureAssert.Throws<ArgumentException>(delegate { new CulturalEventTriggerContext(0, new string[] { key }, 0, 0, 0, 0, 0, 0); }); }); }
            r.Add("director duplicate culture", delegate { PureAssert.Throws<ArgumentException>(delegate { new CulturalEventTriggerContext(0, new string[] { "a", "a" }, 0, 0, 0, 0, 0, 0); }); });
            r.Add("director cultures sorted", delegate { PureAssert.AreEqual("alpha", Context(0, 0).ActiveCultureKeys[0]); });
            r.Add("director null evaluation", delegate { PureAssert.Throws<ArgumentNullException>(delegate { Engine(1, EventDirectorPacingMode.Standard).EvaluateDay(null); }); });
            r.Add("director invalid category", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { CulturalEventDirectorEngine.GetCategoryCooldownDays((CulturalEventCategory)99); }); });
            for (int field = 0; field < 9; field++) { int f = field; r.Add("director invalid context field " + f, delegate { int[] x = { 0, 0, 0, 0, 0, 0 }; if (f == 0) x[0] = -101; if (f == 1) x[0] = 101; if (f == 2) x[1] = -1; if (f == 3) x[1] = 101; if (f == 4) x[2] = -1; if (f == 5) x[3] = -1; if (f == 6) x[3] = 16; if (f == 7) x[4] = -1; if (f == 8) x[5] = -1; PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new CulturalEventTriggerContext(0, new string[0], x[0], x[1], x[2], x[3], x[4], x[5]); }); }); }
            foreach (EventDirectorPacingMode mode in (EventDirectorPacingMode[])Enum.GetValues(typeof(EventDirectorPacingMode)))
            {
                EventDirectorPacingMode m = mode;
                for (int seed = 0; seed < 12; seed++)
                {
                    int s = seed;
                    r.Add("director schedule constraints " + m + " seed " + s, delegate { CheckSchedule(s, m); });
                    r.Add("director deterministic 60 days " + m + " seed " + s, delegate { var a = Engine(s, m); var b = Engine(s, m); PureAssert.AreEqual(Events(Run(a, 0, 59, 90)), Events(Run(b, 0, 59, 90))); PureAssert.AreEqual(CulturalEventDirectorXmlCodec.ExportXml(a), CulturalEventDirectorXmlCodec.ExportXml(b)); });
                    r.Add("director deterministic 120 days " + m + " seed " + s, delegate { var a = Engine(s, m); var b = Engine(s, m); PureAssert.AreEqual(Events(Run(a, 0, 119, 90)), Events(Run(b, 0, 119, 90))); PureAssert.AreEqual(CulturalEventDirectorXmlCodec.ExportXml(a), CulturalEventDirectorXmlCodec.ExportXml(b)); });
                }
                r.Add("director continuation " + m, delegate { var full = Engine(31, m); var split = Engine(31, m); Run(full, 0, 59, 90); Run(split, 0, 59, 90); var loaded = CulturalEventDirectorXmlCodec.ImportXml(CulturalEventDirectorXmlCodec.ExportXml(split)); PureAssert.AreEqual(Events(Run(full, 60, 89, 90)), Events(Run(loaded, 60, 89, 90))); PureAssert.AreEqual(CulturalEventDirectorXmlCodec.ExportXml(full), CulturalEventDirectorXmlCodec.ExportXml(loaded)); });
            }
            for (int seed = 0; seed < 10; seed++) { int s = seed; r.Add("director seed sensitivity " + s, delegate { var a = Engine(s, EventDirectorPacingMode.Standard); var b = Engine(s + 100, EventDirectorPacingMode.Standard); PureAssert.AreNotEqual(Events(Run(a, 0, 119, 90)), Events(Run(b, 0, 119, 90))); }); }
            r.Add("director peaceful no unprovoked swarm", delegate { var e = Engine(8, EventDirectorPacingMode.PeacefulBuilder); foreach (var item in Run(e, 0, 119, 0)) { PureAssert.AreNotEqual(CulturalEventCategory.SwarmRaidPressure, item.Category); PureAssert.AreNotEqual(EventSeverityTier.MajorCrisis, item.Severity); } });
            r.Add("director same day replay", delegate { var e = Engine(1, EventDirectorPacingMode.Standard); var a = e.EvaluateDay(Context(4, 90)); string before = CulturalEventDirectorXmlCodec.ExportXml(e); var b = e.EvaluateDay(Context(4, 90)); PureAssert.AreEqual(Events(a), Events(b)); PureAssert.AreEqual(before, CulturalEventDirectorXmlCodec.ExportXml(e)); });
            r.Add("director backwards day rejected", delegate { var e = Engine(1, EventDirectorPacingMode.Standard); e.EvaluateDay(Context(4, 90)); PureAssert.Throws<InvalidOperationException>(delegate { e.EvaluateDay(Context(3, 90)); }); });
            r.Add("director changed same day rejected", delegate { var e = Engine(1, EventDirectorPacingMode.Standard); e.EvaluateDay(Context(4, 90)); PureAssert.Throws<InvalidOperationException>(delegate { e.EvaluateDay(Context(4, 80)); }); });
            r.Add("director negative active day", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Engine(1, EventDirectorPacingMode.Standard).ResolveActiveEventsAtDay(-1); }); });
            r.Add("director active windows all boundaries", delegate { var e = Engine(5, EventDirectorPacingMode.FrontierHard); var all = Run(e, 0, 119, 90); PureAssert.IsTrue(all.Count > 0); for (int day = 0; day < 130; day++) { List<ScheduledCulturalEvent> expected = new List<ScheduledCulturalEvent>(); foreach (var item in all) if (item.Day <= day && day < item.Day + item.DurationDays) expected.Add(item); PureAssert.AreEqual(Events(expected), Events(e.ResolveActiveEventsAtDay(day))); } });
            r.Add("director pity forces next eligible relief", delegate { var e = new CulturalEventDirectorEngine(Config(12, EventDirectorPacingMode.FrontierHard, 0, 0, 15, 1)); var all = Run(e, 0, 119, 90); int checkedCrises = 0; for (int i = 0; i + 1 < all.Count; i++) if (all[i].Severity == EventSeverityTier.MinorCrisis || all[i].Severity == EventSeverityTier.MajorCrisis) { PureAssert.AreEqual(CulturalEventCategory.RecoveryRelief, all[i + 1].Category); checkedCrises++; } PureAssert.IsTrue(checkedCrises > 0); });
            r.Add("director major crises occur and obey spacing", delegate { int majors = 0; for (int seed = 0; seed < 8; seed++) { var e = new CulturalEventDirectorEngine(Config(seed, EventDirectorPacingMode.FrontierHard, 0, 25, 15, 9)); var all = Run(e, 0, 119, 100); int previous = -1000; ScheduledCulturalEvent last = null; foreach (var item in all) { if (item.Severity == EventSeverityTier.MajorCrisis) { majors++; PureAssert.IsTrue(item.Day - previous >= 25); if (last != null) PureAssert.AreNotEqual(EventSeverityTier.MajorCrisis, last.Severity); previous = item.Day; } last = item; } } PureAssert.IsTrue(majors >= 2); });
            r.Add("director two consecutive crises trigger pity", delegate { int checks = 0; for (int seed = 0; seed < 12; seed++) { var e = new CulturalEventDirectorEngine(Config(seed, EventDirectorPacingMode.FrontierHard, 0, 0, 15, 2)); var all = Run(e, 0, 119, 100); int crises = 0; foreach (var item in all) { if (crises >= 2) { PureAssert.AreEqual(CulturalEventCategory.RecoveryRelief, item.Category); checks++; } crises = item.Severity == EventSeverityTier.MinorCrisis || item.Severity == EventSeverityTier.MajorCrisis ? crises + 1 : 0; } } PureAssert.IsTrue(checks > 0); });
            foreach (int day in new int[] { 0, 30, 60 }) { int d = day; r.Add("director xml roundtrip day " + d, delegate { string xml = XmlAt(d); PureAssert.AreEqual(xml, CulturalEventDirectorXmlCodec.ExportXml(CulturalEventDirectorXmlCodec.ImportXml(xml))); }); }
            r.Add("director xml empty state roundtrip", delegate { var e = Engine(1, EventDirectorPacingMode.Standard); string xml = CulturalEventDirectorXmlCodec.ExportXml(e); PureAssert.AreEqual(xml, CulturalEventDirectorXmlCodec.ExportXml(CulturalEventDirectorXmlCodec.ImportXml(xml))); });
            r.Add("director xml null", delegate { RejectXml(null); });
            r.Add("director xml empty", delegate { RejectXml(""); });
            r.Add("director xml malformed", delegate { RejectXml("<CulturalEventDirector>"); });
            r.Add("director xml DTD", delegate { RejectXml("<!DOCTYPE CulturalEventDirector [<!ENTITY x 'x'>]><CulturalEventDirector>&x;</CulturalEventDirector>"); });
            r.Add("director xml wrong root", delegate { RejectXml(XmlAt(30).Replace("CulturalEventDirector", "Other")); });
            string[,] mutations = {
                {"/CulturalEventDirector", "Version", "2"}, {"/CulturalEventDirector", "StateDigest", "bad"},
                {"/CulturalEventDirector", "Seed", "bad"}, {"/CulturalEventDirector", "PacingMode", "99"},
                {"/CulturalEventDirector", "GlobalMinCooldownDays", "-1"}, {"/CulturalEventDirector", "MajorCrisisCooldownDays", "-1"},
                {"/CulturalEventDirector", "MaxEventsPerQuadrum", "0"}, {"/CulturalEventDirector", "PityReliefAfterConsecutiveCrises", "0"},
                {"/CulturalEventDirector", "extra", "1"}, {"/CulturalEventDirector/Day[2]", "Value", "0"},
                {"/CulturalEventDirector/Day[1]", "Digest", "bad"}, {"/CulturalEventDirector/Day[1]", "extra", "1"},
                {"/CulturalEventDirector/Day[1]", "AverageRelationScore", "101"}, {"/CulturalEventDirector/Day[1]", "SwarmThreatIndex", "-1"},
                {"/CulturalEventDirector/Day[1]/Culture[1]", "Key", ""}, {"/CulturalEventDirector/Day[1]/Culture[1]", "extra", "1"},
                {"/CulturalEventDirector/Day/Event[1]", "EventId", "bad"}, {"/CulturalEventDirector/Day/Event[1]", "CauseSeedHash", "bad"},
                {"/CulturalEventDirector/Day/Event[1]", "Category", "99"}, {"/CulturalEventDirector/Day/Event[1]", "Severity", "99"},
                {"/CulturalEventDirector/Day/Event[1]", "DurationDays", "0"}, {"/CulturalEventDirector/Day/Event[1]", "EffectMagnitude", "0"},
                {"/CulturalEventDirector/Day/Event[1]", "extra", "1"}, {"/CulturalEventDirector/Day/Event[1]", "Day", "999"},
                {"/CulturalEventDirector", "GlobalMinCooldownDays", "100"}, {"/CulturalEventDirector", "MajorCrisisCooldownDays", "999"}
            };
            for (int i = 0; i < mutations.GetLength(0); i++) { string path = mutations[i, 0], attr = mutations[i, 1], value = mutations[i, 2]; int n = i; r.Add("director xml tamper " + n + " " + attr, delegate { RejectXml(Tamper(XmlAt(30), path, attr, value)); }); }
            r.Add("director xml duplicate event id", delegate { var doc = new XmlDocument(); doc.LoadXml(XmlAt(60)); XmlNodeList events = doc.SelectNodes("/CulturalEventDirector/Day/Event"); PureAssert.IsTrue(events.Count >= 2); ((XmlElement)events[1]).SetAttribute("EventId", ((XmlElement)events[0]).GetAttribute("EventId")); RejectXml(doc.OuterXml); });
            r.Add("director xml extra event", delegate { var doc = new XmlDocument(); doc.LoadXml(XmlAt(30)); XmlNode node = doc.SelectSingleNode("/CulturalEventDirector/Day/Event"); PureAssert.IsNotNull(node); node.ParentNode.AppendChild(node.CloneNode(true)); RejectXml(doc.OuterXml); });
        }
    }
}
