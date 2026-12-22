using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class GenerationalSuccessionTests
    {
        private static IDictionary<string, int> Skills(int level)
        { return new Dictionary<string, int> { { "craft", level } }; }

        private static void Add(GenerationalSuccessionModel m, string id, string site, int age, int skill)
        { m.AddPawn(id, site, age, null, null, Skills(skill)); }

        private static GenerationalSuccessionModel Pair(int mentor, int apprentice)
        {
            GenerationalSuccessionModel m = new GenerationalSuccessionModel();
            Add(m, "mentor", "site", 4000, mentor); Add(m, "student", "site", 500, apprentice);
            m.PairMentor("mentor", "student"); return m;
        }

        private static string Save(GenerationalSuccessionModel m)
        { return GenerationalSuccessionXmlCodec.Serialize(m); }

        private static void Unchanged(GenerationalSuccessionModel m, Action action)
        {
            string before = Save(m); bool rejected = false;
            try { action(); } catch (ArgumentException) { rejected = true; } catch (InvalidOperationException) { rejected = true; }
            PureAssert.IsTrue(rejected); PureAssert.AreEqual(before, Save(m));
        }

        private static string Hash(string text)
        {
            using (SHA256 sha = SHA256.Create())
            {
                StringBuilder b = new StringBuilder();
                foreach (byte value in sha.ComputeHash(Encoding.UTF8.GetBytes(text))) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }

        private static string Change(string xml, Action<XmlDocument> edit, bool rehash)
        {
            XmlDocument doc = new XmlDocument(); doc.PreserveWhitespace = true; doc.LoadXml(xml); edit(doc);
            if (rehash) doc.DocumentElement.SetAttribute("digest", Hash(doc.DocumentElement.FirstChild.OuterXml));
            return doc.OuterXml;
        }

        private static XmlElement Event(XmlDocument doc, int index)
        { return (XmlElement)doc.DocumentElement.FirstChild.ChildNodes[index]; }

        private static void Reject(string xml)
        {
            bool rejected = false;
            try { GenerationalSuccessionXmlCodec.Deserialize(xml); }
            catch (ArgumentException) { rejected = true; }
            catch (InvalidOperationException) { rejected = true; }
            catch (FormatException) { rejected = true; }
            catch (XmlException) { rejected = true; }
            PureAssert.IsTrue(rejected);
        }

        private static GenerationalSuccessionModel History()
        {
            GenerationalSuccessionModel m = new GenerationalSuccessionModel();
            Add(m, "parent", "site", 4000, 12);
            m.AddPawn("child", "site", 300, "parent", null, Skills(1));
            m.PairMentor("parent", "child"); m.Teach("child", "craft", 2);
            m.EndMentorship("child"); m.AdvanceDays(10); m.Retire("parent");
            m.RecordNaturalDeath("parent", "corpse", "witness"); return m;
        }

        private static void Tamper(TestSuiteRunner r, string name, Action<XmlDocument> edit, bool rehash)
        {
            r.Add("succession XML rejects " + name, delegate {
                string original = Save(History()); string changed = Change(original, edit, rehash);
                PureAssert.AreNotEqual(original, changed); Reject(changed);
            });
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int n = 1; n <= 30; n++)
            {
                int days = n;
                runner.Add("succession aging " + days, delegate {
                    GenerationalSuccessionModel m = new GenerationalSuccessionModel();
                    Add(m, "living", "site", 1000, 1); Add(m, "dead", "site", 4000, 1);
                    m.RecordNaturalDeath("dead", "corpse", "witness"); m.AdvanceDays(days);
                    PureAssert.AreEqual(1000 + days, m.GetPawn("living").BiologicalAgeDays);
                    PureAssert.AreEqual(4000, m.GetPawn("dead").BiologicalAgeDays);
                });
            }
            runner.Add("succession age rejects zero", delegate { GenerationalSuccessionModel m = History(); Unchanged(m, delegate { m.AdvanceDays(0); }); });
            runner.Add("succession age rejects negative", delegate { GenerationalSuccessionModel m = History(); Unchanged(m, delegate { m.AdvanceDays(-1); }); });
            runner.Add("succession age limit atomic", delegate {
                GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Add(m, "a", "site", 1, 0); Add(m, "z", "site", GenerationalSuccessionModel.MaximumAgeDays, 0);
                Unchanged(m, delegate { m.AdvanceDays(1); }); PureAssert.AreEqual(1, m.GetPawn("a").BiologicalAgeDays);
            });
            runner.Add("succession age limit exact", delegate {
                GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Add(m, "a", "site", GenerationalSuccessionModel.MaximumAgeDays - 1, 0); m.AdvanceDays(1);
                PureAssert.AreEqual(GenerationalSuccessionModel.MaximumAgeDays, m.GetPawn("a").BiologicalAgeDays);
            });
            for (int n = 1; n <= 20; n++)
            {
                int level = n;
                runner.Add("succession teach reaches mentor cap " + level, delegate {
                    GenerationalSuccessionModel m = Pair(level, level - 1); m.Teach("student", "craft", 1);
                    PureAssert.AreEqual(level, m.GetPawn("student").Skills["craft"]);
                    Unchanged(m, delegate { m.Teach("student", "craft", 1); });
                });
                runner.Add("succession teach refuses excess " + level, delegate {
                    GenerationalSuccessionModel m = Pair(level, level - 1);
                    Unchanged(m, delegate { m.Teach("student", "craft", 2); });
                });
            }
            runner.Add("succession teach two levels", delegate { GenerationalSuccessionModel m = Pair(20, 18); m.Teach("student", "craft", 2); PureAssert.AreEqual(20, m.GetPawn("student").Skills["craft"]); });
            runner.Add("succession teach rejects zero", delegate { GenerationalSuccessionModel m = Pair(5, 0); Unchanged(m, delegate { m.Teach("student", "craft", 0); }); });
            runner.Add("succession teach rejects three", delegate { GenerationalSuccessionModel m = Pair(5, 0); Unchanged(m, delegate { m.Teach("student", "craft", 3); }); });
            runner.Add("succession teach unknown skill", delegate { GenerationalSuccessionModel m = Pair(5, 0); Unchanged(m, delegate { m.Teach("student", "shoot", 1); }); });
            runner.Add("succession teach requires pairing", delegate { GenerationalSuccessionModel m = Pair(5, 0); m.EndMentorship("student"); Unchanged(m, delegate { m.Teach("student", "craft", 1); }); });
            runner.Add("succession pair self rejected", delegate { GenerationalSuccessionModel m = Pair(5, 0); Unchanged(m, delegate { m.PairMentor("mentor", "mentor"); }); });
            runner.Add("succession pair duplicate rejected", delegate { GenerationalSuccessionModel m = Pair(5, 0); Unchanged(m, delegate { m.PairMentor("mentor", "student"); }); });
            runner.Add("succession pair other site rejected", delegate { GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Add(m, "m", "one", 2000, 1); Add(m, "a", "two", 100, 0); Unchanged(m, delegate { m.PairMentor("m", "a"); }); });
            runner.Add("succession pair young mentor rejected", delegate { GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Add(m, "m", "site", 1079, 1); Add(m, "a", "site", 100, 0); Unchanged(m, delegate { m.PairMentor("m", "a"); }); });
            runner.Add("succession pair equal ages rejected", delegate { GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Add(m, "m", "site", 1080, 1); Add(m, "a", "site", 1080, 0); Unchanged(m, delegate { m.PairMentor("m", "a"); }); });
            runner.Add("succession end pairing allows new mentor", delegate { GenerationalSuccessionModel m = Pair(5, 0); m.EndMentorship("student"); m.PairMentor("mentor", "student"); PureAssert.AreEqual("mentor", m.GetPawn("student").MentorId); });
            runner.Add("succession end absent rejected", delegate { GenerationalSuccessionModel m = Pair(5, 0); m.EndMentorship("student"); Unchanged(m, delegate { m.EndMentorship("student"); }); });
            runner.Add("succession retirement boundary below", delegate { GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Add(m, "p", "site", 3599, 0); Unchanged(m, delegate { m.Retire("p"); }); });
            runner.Add("succession retirement boundary exact", delegate { GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Add(m, "p", "site", 3600, 0); m.Retire("p"); PureAssert.IsTrue(m.GetPawn("p").Retired); Unchanged(m, delegate { m.Retire("p"); }); });
            runner.Add("succession retirement clears all apprentices", delegate { GenerationalSuccessionModel m = Pair(5, 0); Add(m, "second", "site", 100, 0); m.PairMentor("mentor", "second"); m.Retire("mentor"); PureAssert.AreEqual("", m.GetPawn("student").MentorId); PureAssert.AreEqual("", m.GetPawn("second").MentorId); });
            runner.Add("succession retirement clears own mentor", delegate { GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Add(m, "elder", "site", 5000, 3); Add(m, "student", "site", 3600, 0); m.PairMentor("elder", "student"); m.Retire("student"); PureAssert.AreEqual("", m.GetPawn("student").MentorId); });
            runner.Add("succession death age boundary", delegate { GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Add(m, "p", "site", 3599, 0); Unchanged(m, delegate { m.RecordNaturalDeath("p", "body", "witness"); }); m.AdvanceDays(1); m.RecordNaturalDeath("p", "body", "witness"); PureAssert.IsTrue(m.GetPawn("p").Dead); });
            runner.Add("succession death requires witness", delegate { GenerationalSuccessionModel m = Pair(5, 0); Unchanged(m, delegate { m.RecordNaturalDeath("mentor", "body", ""); }); });
            runner.Add("succession death duplicate rejected", delegate { GenerationalSuccessionModel m = Pair(5, 0); m.RecordNaturalDeath("mentor", "body", "witness"); Unchanged(m, delegate { m.RecordNaturalDeath("mentor", "body", "witness"); }); });
            runner.Add("succession death clears pairing", delegate { GenerationalSuccessionModel m = Pair(5, 0); m.RecordNaturalDeath("mentor", "body", "witness"); PureAssert.AreEqual("", m.GetPawn("student").MentorId); Unchanged(m, delegate { m.Teach("student", "craft", 1); }); });
            runner.Add("succession corpse cannot be shared", delegate { GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Add(m, "a", "site", 4000, 0); Add(m, "b", "site", 4000, 0); m.RecordNaturalDeath("a", "body", "witness"); Unchanged(m, delegate { m.RecordNaturalDeath("b", "body", "witness"); }); });
            runner.Add("succession corpse cannot be pawn", delegate { GenerationalSuccessionModel m = Pair(5, 0); Unchanged(m, delegate { m.RecordNaturalDeath("mentor", "student", "witness"); }); });
            runner.Add("succession corpse cannot become pawn", delegate { GenerationalSuccessionModel m = Pair(5, 0); m.RecordNaturalDeath("mentor", "body", "witness"); Unchanged(m, delegate { Add(m, "body", "site", 1, 0); }); });
            runner.Add("succession dead cannot retire", delegate { GenerationalSuccessionModel m = Pair(5, 0); m.RecordNaturalDeath("mentor", "body", "witness"); Unchanged(m, delegate { m.Retire("mentor"); }); });
            runner.Add("succession parent age gap exact", delegate { GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Add(m, "parent", "site", 1180, 0); m.AddPawn("child", "site", 100, "parent", null, Skills(0)); PureAssert.AreEqual("parent", m.GetPawn("child").Parent1Id); });
            runner.Add("succession parent age gap below", delegate { GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Add(m, "parent", "site", 1179, 0); Unchanged(m, delegate { m.AddPawn("child", "site", 100, "parent", null, Skills(0)); }); });
            runner.Add("succession duplicate parents rejected", delegate { GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Add(m, "parent", "site", 2000, 0); Unchanged(m, delegate { m.AddPawn("child", "site", 0, "parent", "parent", Skills(0)); }); });
            runner.Add("succession unknown parent rejected", delegate { GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Unchanged(m, delegate { m.AddPawn("child", "site", 0, "missing", null, Skills(0)); }); });
            runner.Add("succession snapshots and lineage immutable", delegate {
                GenerationalSuccessionModel m = History(); SuccessionPawn old = m.GetPawn("child");
                PureAssert.AreEqual("parent", old.Parent1Id); PureAssert.AreEqual("", old.Parent2Id);
                PureAssert.Throws<NotSupportedException>(delegate { old.Skills["craft"] = 20; });
                m.AdvanceDays(1); PureAssert.AreEqual(310, old.BiologicalAgeDays); PureAssert.AreEqual(311, m.GetPawn("child").BiologicalAgeDays);
                PureAssert.AreEqual("parent", GenerationalSuccessionXmlCodec.Deserialize(Save(m)).GetPawn("child").Parent1Id);
            });
            runner.Add("succession caller skills copied", delegate { GenerationalSuccessionModel m = new GenerationalSuccessionModel(); IDictionary<string, int> s = Skills(3); m.AddPawn("p", "site", 1, null, null, s); s["craft"] = 20; PureAssert.AreEqual(3, m.GetPawn("p").Skills["craft"]); });
            for (int n = 0; n <= 20; n++)
            {
                int level = n;
                runner.Add("succession XML round trip skill " + level, delegate {
                    GenerationalSuccessionModel m = new GenerationalSuccessionModel(); Add(m, "p", "site", 100 + level, level); string xml = Save(m);
                    GenerationalSuccessionModel copy = GenerationalSuccessionXmlCodec.Deserialize(xml);
                    PureAssert.AreEqual(xml, Save(copy)); PureAssert.AreEqual(level, copy.GetPawn("p").Skills["craft"]);
                });
            }
            runner.Add("succession XML empty round trip", delegate { GenerationalSuccessionModel m = new GenerationalSuccessionModel(); PureAssert.AreEqual(Save(m), Save(GenerationalSuccessionXmlCodec.Deserialize(Save(m)))); });
            runner.Add("succession XML complete history round trip", delegate { GenerationalSuccessionModel m = History(); GenerationalSuccessionModel copy = GenerationalSuccessionXmlCodec.Deserialize(Save(m)); PureAssert.AreEqual(Save(m), Save(copy)); PureAssert.AreEqual("corpse", copy.GetPawn("parent").CorpseId); PureAssert.AreEqual("parent", copy.GetPawn("child").Parent1Id); });
            runner.Add("succession XML continuation after reload", delegate { GenerationalSuccessionModel m = History(); GenerationalSuccessionModel copy = GenerationalSuccessionXmlCodec.Deserialize(Save(m)); m.AdvanceDays(5); copy.AdvanceDays(5); PureAssert.AreEqual(Save(m), Save(copy)); });
            Tamper(runner, "digest", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("digest", new string('0', 64)); }, false);
            Tamper(runner, "version", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("version", "2"); }, false);
            Tamper(runner, "root attribute", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); }, false);
            Tamper(runner, "event attribute", delegate(XmlDocument d) { Event(d, 0).SetAttribute("extra", "x"); }, true);
            Tamper(runner, "missing event attribute", delegate(XmlDocument d) { Event(d, 0).RemoveAttribute("a"); }, true);
            Tamper(runner, "unknown kind", delegate(XmlDocument d) { Event(d, 0).SetAttribute("kind", "unknown"); }, true);
            Tamper(runner, "noncanonical number", delegate(XmlDocument d) { Event(d, 0).SetAttribute("n", "+4000"); }, true);
            Tamper(runner, "invalid number", delegate(XmlDocument d) { Event(d, 0).SetAttribute("n", "x"); }, true);
            Tamper(runner, "negative age", delegate(XmlDocument d) { Event(d, 0).SetAttribute("n", "-1"); }, true);
            Tamper(runner, "age overflow", delegate(XmlDocument d) { Event(d, 0).SetAttribute("n", "2147483648"); }, true);
            Tamper(runner, "invalid pawn id", delegate(XmlDocument d) { Event(d, 0).SetAttribute("a", "bad id"); }, true);
            Tamper(runner, "invalid site id", delegate(XmlDocument d) { Event(d, 0).SetAttribute("b", "bad id"); }, true);
            Tamper(runner, "invalid skill value", delegate(XmlDocument d) { Event(d, 0).SetAttribute("e", "craft=21"); }, true);
            Tamper(runner, "noncanonical skill value", delegate(XmlDocument d) { Event(d, 0).SetAttribute("e", "craft=012"); }, true);
            Tamper(runner, "duplicate skill", delegate(XmlDocument d) { Event(d, 0).SetAttribute("e", "craft=1;craft=2"); }, true);
            Tamper(runner, "missing parent", delegate(XmlDocument d) { Event(d, 1).SetAttribute("c", "unknown"); }, true);
            Tamper(runner, "duplicate pawn", delegate(XmlDocument d) { Event(d, 1).SetAttribute("a", "parent"); }, true);
            Tamper(runner, "self pairing", delegate(XmlDocument d) { Event(d, 2).SetAttribute("b", "parent"); }, true);
            Tamper(runner, "excess teaching", delegate(XmlDocument d) { Event(d, 3).SetAttribute("n", "3"); }, true);
            Tamper(runner, "unknown training skill", delegate(XmlDocument d) { Event(d, 3).SetAttribute("b", "missing"); }, true);
            Tamper(runner, "early retirement", delegate(XmlDocument d) { Event(d, 0).SetAttribute("n", "2000"); }, true);
            Tamper(runner, "corpse collides with pawn", delegate(XmlDocument d) { Event(d, 7).SetAttribute("b", "child"); }, true);
            Tamper(runner, "empty witness", delegate(XmlDocument d) { Event(d, 7).SetAttribute("c", ""); }, true);
            Tamper(runner, "unused field", delegate(XmlDocument d) { Event(d, 5).SetAttribute("a", "extra"); }, true);
            Tamper(runner, "extra event child", delegate(XmlDocument d) { Event(d, 0).AppendChild(d.CreateElement("extra")); }, true);
            Tamper(runner, "event reordered", delegate(XmlDocument d) { XmlNode events = d.DocumentElement.FirstChild; events.PrependChild(events.LastChild); }, true);
            Tamper(runner, "event removed", delegate(XmlDocument d) { XmlNode events = d.DocumentElement.FirstChild; events.RemoveChild(events.ChildNodes[2]); }, true);
            Tamper(runner, "event duplicated", delegate(XmlDocument d) { XmlNode events = d.DocumentElement.FirstChild; events.AppendChild(events.LastChild.CloneNode(true)); }, true);
            Tamper(runner, "changed age with stale digest", delegate(XmlDocument d) { Event(d, 0).SetAttribute("n", "4001"); }, false);
            runner.Add("succession XML rejects DTD", delegate { Reject("<!DOCTYPE succession [<!ENTITY x 'x'>]><succession version=\"1\" digest=\"x\"><events /></succession>"); });
            runner.Add("succession XML rejects noncanonical whitespace", delegate { Reject(Save(History()).Replace("<events>", "<events> ")); });
            runner.Add("succession XML rejects oversize", delegate { Reject(new string('x', GenerationalSuccessionXmlCodec.MaximumXmlCharacters + 1)); });
        }
    }
}
