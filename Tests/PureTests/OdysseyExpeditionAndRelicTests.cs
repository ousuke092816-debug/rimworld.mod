using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class OdysseyExpeditionAndRelicTests
    {
        private static readonly string[] Cultures = { "a", "b", "c", "d", "e", "f" };
        private static OdysseyExpeditionEngine NewEngine() { return new OdysseyExpeditionEngine(Cultures, true); }
        private static OdysseyExpeditionEngine Fixture()
        {
            OdysseyExpeditionEngine m = NewEngine();
            m.Prepare("one", "home", "a"); m.Launch("one"); m.Resolve("one", true);
            m.TransferRelic("a", "home", "base");
            m.Prepare("two", "site", "b"); m.Launch("two");
            m.AddLink("home", "base"); m.AddLink("base", "site");
            return m;
        }
        private static string Mutate(string xml, string path, string attr, string value)
        {
            XmlDocument d = new XmlDocument(); d.XmlResolver = null; d.LoadXml(xml);
            XmlElement e = (XmlElement)d.SelectSingleNode(path);
            if (value == null) e.RemoveAttribute(attr); else e.SetAttribute(attr, value);
            return d.OuterXml;
        }
        private static void Reject(string xml) { PureAssert.Throws<Exception>(delegate { OdysseyExpeditionXmlCodec.Read(xml, true); }); }
        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("Odyssey six distinct relics", delegate { OdysseyExpeditionEngine m = NewEngine(); HashSet<string> ids = new HashSet<string>(); foreach (OdysseyRelic r in m.Relics) { PureAssert.IsTrue(ids.Add(r.RelicId)); PureAssert.IsFalse(r.Discovered); PureAssert.IsNull(r.OwnerId); } PureAssert.AreEqual(6, ids.Count); });
            runner.Add("Odyssey rejects duplicate cultures", delegate { PureAssert.Throws<ArgumentException>(delegate { new OdysseyExpeditionEngine(new string[] { "a", "a", "b", "c", "d", "e" }, true); }); });
            runner.Add("Odyssey rejects wrong culture count", delegate { PureAssert.Throws<ArgumentException>(delegate { new OdysseyExpeditionEngine(new string[] { "a" }, true); }); });
            runner.Add("Odyssey rejects null cultures", delegate { PureAssert.Throws<ArgumentNullException>(delegate { new OdysseyExpeditionEngine(null, true); }); });
            foreach (string item in Cultures)
            {
                string culture = item;
                runner.Add("Odyssey relic identity " + culture, delegate { OdysseyRelic r = NewEngine().GetRelic(culture); PureAssert.AreEqual("Relic_" + culture, r.RelicId); PureAssert.AreEqual(culture, r.CultureKey); });
                runner.Add("Odyssey prepare " + culture, delegate { OdysseyExpeditionEngine m = NewEngine(); m.Prepare("x", "site", culture); PureAssert.AreEqual(OdysseyExpeditionStatus.Prepared, m.GetExpedition("x").Status); PureAssert.AreEqual("site", m.GetExpedition("x").SiteId); });
                runner.Add("Odyssey launch " + culture, delegate { OdysseyExpeditionEngine m = NewEngine(); m.Prepare("x", "site", culture); m.Launch("x"); PureAssert.AreEqual(OdysseyExpeditionStatus.InTransit, m.GetExpedition("x").Status); });
                runner.Add("Odyssey discover " + culture, delegate { OdysseyExpeditionEngine m = NewEngine(); m.Prepare("x", "site", culture); m.Launch("x"); m.Resolve("x", true); PureAssert.AreEqual(OdysseyExpeditionStatus.Resolved, m.GetExpedition("x").Status); PureAssert.IsTrue(m.GetRelic(culture).Discovered); PureAssert.AreEqual("site", m.GetRelic(culture).OwnerId); });
                runner.Add("Odyssey empty resolution " + culture, delegate { OdysseyExpeditionEngine m = NewEngine(); m.Prepare("x", "site", culture); m.Launch("x"); m.Resolve("x", false); PureAssert.IsFalse(m.GetRelic(culture).Discovered); PureAssert.IsNull(m.GetRelic(culture).OwnerId); });
                runner.Add("Odyssey abort prepared " + culture, delegate { OdysseyExpeditionEngine m = NewEngine(); m.Prepare("x", "site", culture); m.Abort("x"); PureAssert.AreEqual(OdysseyExpeditionStatus.Aborted, m.GetExpedition("x").Status); PureAssert.Throws<InvalidOperationException>(delegate { m.Launch("x"); }); });
                runner.Add("Odyssey abort transit " + culture, delegate { OdysseyExpeditionEngine m = NewEngine(); m.Prepare("x", "site", culture); m.Launch("x"); m.Abort("x"); PureAssert.Throws<InvalidOperationException>(delegate { m.Resolve("x", true); }); });
                runner.Add("Odyssey reject early resolve " + culture, delegate { OdysseyExpeditionEngine m = NewEngine(); m.Prepare("x", "site", culture); string before = OdysseyExpeditionXmlCodec.Write(m); PureAssert.Throws<InvalidOperationException>(delegate { m.Resolve("x", true); }); PureAssert.AreEqual(before, OdysseyExpeditionXmlCodec.Write(m)); });
                runner.Add("Odyssey reject duplicate discovery " + culture, delegate { OdysseyExpeditionEngine m = NewEngine(); m.Prepare("x", "first", culture); m.Launch("x"); m.Resolve("x", true); m.Prepare("y", "second", culture); m.Launch("y"); string before = OdysseyExpeditionXmlCodec.Write(m); PureAssert.Throws<InvalidOperationException>(delegate { m.Resolve("y", true); }); PureAssert.AreEqual(before, OdysseyExpeditionXmlCodec.Write(m)); PureAssert.AreEqual("first", m.GetRelic(culture).OwnerId); });
                runner.Add("Odyssey transfer " + culture, delegate { OdysseyExpeditionEngine m = NewEngine(); m.Prepare("x", "first", culture); m.Launch("x"); m.Resolve("x", true); m.TransferRelic(culture, "first", "second"); PureAssert.AreEqual("second", m.GetRelic(culture).OwnerId); });
                runner.Add("Odyssey wrong owner " + culture, delegate { OdysseyExpeditionEngine m = NewEngine(); m.Prepare("x", "first", culture); m.Launch("x"); m.Resolve("x", true); PureAssert.Throws<InvalidOperationException>(delegate { m.TransferRelic(culture, "wrong", "second"); }); PureAssert.AreEqual("first", m.GetRelic(culture).OwnerId); });
                runner.Add("Odyssey unresolved transfer " + culture, delegate { OdysseyExpeditionEngine m = NewEngine(); PureAssert.Throws<InvalidOperationException>(delegate { m.TransferRelic(culture, "first", "second"); }); });
                runner.Add("Odyssey duplicate prepare rejected " + culture, delegate { OdysseyExpeditionEngine m = NewEngine(); m.Prepare("x", "site", culture); string before = OdysseyExpeditionXmlCodec.Write(m); PureAssert.Throws<InvalidOperationException>(delegate { m.Prepare("x", "site", culture); }); PureAssert.AreEqual(before, OdysseyExpeditionXmlCodec.Write(m)); });
                runner.Add("Odyssey duplicate launch rejected " + culture, delegate { OdysseyExpeditionEngine m = NewEngine(); m.Prepare("x", "site", culture); m.Launch("x"); string before = OdysseyExpeditionXmlCodec.Write(m); PureAssert.Throws<InvalidOperationException>(delegate { m.Launch("x"); }); PureAssert.AreEqual(before, OdysseyExpeditionXmlCodec.Write(m)); });
                runner.Add("Odyssey duplicate resolution rejected " + culture, delegate { OdysseyExpeditionEngine m = NewEngine(); m.Prepare("x", "site", culture); m.Launch("x"); m.Resolve("x", true); string before = OdysseyExpeditionXmlCodec.Write(m); PureAssert.Throws<InvalidOperationException>(delegate { m.Resolve("x", true); }); PureAssert.AreEqual(before, OdysseyExpeditionXmlCodec.Write(m)); });
            }
            for (int i = 0; i <= 8; i++)
            {
                int count = i;
                runner.Add("Odyssey relay chain " + count, delegate { OdysseyExpeditionEngine m = NewEngine(); for (int j = 0; j < count; j++) m.AddLink("s" + j, "s" + (j + 1)); int expected = Math.Min(5, count); PureAssert.AreEqual(expected, m.GetBonus("s0").Logistics); PureAssert.AreEqual(expected * 2, m.GetBonus("s0").Intel); PureAssert.AreEqual(expected, m.GetBonus("s" + count).Logistics); });
            }
            runner.Add("Odyssey relay cycle and unlink", delegate { OdysseyExpeditionEngine m = NewEngine(); m.AddLink("a", "b"); m.AddLink("b", "c"); m.AddLink("c", "a"); PureAssert.AreEqual(2, m.GetBonus("a").Logistics); m.RemoveLink("a", "b"); PureAssert.AreEqual(2, m.GetBonus("a").Logistics); m.RemoveLink("c", "a"); PureAssert.AreEqual(0, m.GetBonus("a").Logistics); });
            runner.Add("Odyssey relay duplicate reverse rejected", delegate { OdysseyExpeditionEngine m = NewEngine(); m.AddLink("a", "b"); string before = OdysseyExpeditionXmlCodec.Write(m); PureAssert.Throws<InvalidOperationException>(delegate { m.AddLink("b", "a"); }); PureAssert.AreEqual(before, OdysseyExpeditionXmlCodec.Write(m)); });
            runner.Add("Odyssey relay self link rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { NewEngine().AddLink("a", "a"); }); });
            runner.Add("Odyssey disabled preserves and resumes", delegate { OdysseyExpeditionEngine m = Fixture(); string before = OdysseyExpeditionXmlCodec.Write(m); m.SetOdysseyEnabled(false); PureAssert.AreEqual(0, m.GetBonus("home").Logistics); PureAssert.AreEqual("base", m.GetRelic("a").OwnerId); PureAssert.Throws<InvalidOperationException>(delegate { m.Resolve("two", true); }); PureAssert.Throws<InvalidOperationException>(delegate { m.AddLink("a", "b"); }); PureAssert.AreEqual(before, OdysseyExpeditionXmlCodec.Write(m)); m.SetOdysseyEnabled(true); PureAssert.AreEqual(2, m.GetBonus("home").Logistics); m.Resolve("two", true); PureAssert.AreEqual("site", m.GetRelic("b").OwnerId); });
            runner.Add("Odyssey all six discoveries remain unique", delegate { OdysseyExpeditionEngine m = NewEngine(); for (int i = 0; i < 6; i++) { m.Prepare("x" + i, "s" + i, Cultures[i]); m.Launch("x" + i); m.Resolve("x" + i, true); } HashSet<string> ids = new HashSet<string>(); foreach (OdysseyRelic r in m.Relics) { PureAssert.IsTrue(r.Discovered); PureAssert.IsTrue(ids.Add(r.RelicId)); } PureAssert.AreEqual(6, ids.Count); });
            runner.Add("Odyssey output excludes unsupported DLC", delegate { string xml = OdysseyExpeditionXmlCodec.Write(Fixture()); PureAssert.AreEqual(-1, xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase)); });
            for (int i = 0; i < 24; i++)
            {
                int n = i;
                runner.Add("Odyssey XML round trip " + n, delegate { OdysseyExpeditionEngine m = NewEngine(); for (int j = 0; j < n % 6; j++) { m.Prepare("e" + j, "s" + j, Cultures[j]); m.Launch("e" + j); m.Resolve("e" + j, (n & 1) == 0); } for (int j = 0; j < n / 6; j++) m.AddLink("s" + j, "s" + (j + 1)); string xml = OdysseyExpeditionXmlCodec.Write(m); OdysseyExpeditionEngine copy = OdysseyExpeditionXmlCodec.Read(xml, (n & 2) == 0); PureAssert.AreEqual(xml, OdysseyExpeditionXmlCodec.Write(copy)); PureAssert.AreEqual(OdysseyExpeditionXmlCodec.StateDigest(m), OdysseyExpeditionXmlCodec.StateDigest(copy)); PureAssert.AreEqual(m.Expeditions.Count, copy.Expeditions.Count); for (int j = 0; j < 6; j++) { PureAssert.AreEqual(m.GetRelic(Cultures[j]).Discovered, copy.GetRelic(Cultures[j]).Discovered); PureAssert.AreEqual(m.GetRelic(Cultures[j]).OwnerId, copy.GetRelic(Cultures[j]).OwnerId); } });
            }
            string original = OdysseyExpeditionXmlCodec.Write(Fixture());
            string[,] edits = {
                { "/OdysseySave", "digest", "bad" }, { "/OdysseySave", "digest", null }, { "/OdysseySave", "extra", "x" },
                { "/OdysseySave/OdysseyExpedition", "version", "2" }, { "/OdysseySave/OdysseyExpedition", "version", null }, { "/OdysseySave/OdysseyExpedition", "extra", "x" },
                { "/OdysseySave/OdysseyExpedition/Culture[1]", "id", "z" }, { "/OdysseySave/OdysseyExpedition/Culture[1]", "id", "b" }, { "/OdysseySave/OdysseyExpedition/Culture[1]", "id", null }, { "/OdysseySave/OdysseyExpedition/Culture[1]", "extra", "x" },
                { "/OdysseySave/OdysseyExpedition/Operation[1]", "kind", "unknown" }, { "/OdysseySave/OdysseyExpedition/Operation[1]", "a", "other" }, { "/OdysseySave/OdysseyExpedition/Operation[1]", "b", "elsewhere" }, { "/OdysseySave/OdysseyExpedition/Operation[1]", "c", "b" },
                { "/OdysseySave/OdysseyExpedition/Operation[1]", "kind", null }, { "/OdysseySave/OdysseyExpedition/Operation[1]", "a", null }, { "/OdysseySave/OdysseyExpedition/Operation[1]", "b", null }, { "/OdysseySave/OdysseyExpedition/Operation[1]", "c", null }, { "/OdysseySave/OdysseyExpedition/Operation[1]", "extra", "x" },
                { "/OdysseySave/OdysseyExpedition/Operation[2]", "b", "unexpected" }, { "/OdysseySave/OdysseyExpedition/Operation[2]", "c", "unexpected" }, { "/OdysseySave/OdysseyExpedition/Operation[3]", "b", "2" }, { "/OdysseySave/OdysseyExpedition/Operation[3]", "c", "unexpected" },
                { "/OdysseySave/OdysseyExpedition/Operation[4]", "a", "b" }, { "/OdysseySave/OdysseyExpedition/Operation[4]", "b", "wrong" }, { "/OdysseySave/OdysseyExpedition/Operation[4]", "c", "other" },
                { "/OdysseySave/OdysseyExpedition/Operation[7]", "c", "unexpected" }, { "/OdysseySave/OdysseyExpedition/Operation[7]", "a", "other" }
            };
            for (int i = 0; i < edits.GetLength(0); i++) { int index = i; runner.Add("Odyssey XML tamper " + index, delegate { Reject(Mutate(original, edits[index, 0], edits[index, 1], edits[index, 2])); }); }
            runner.Add("Odyssey XML DTD rejected", delegate { Reject("<!DOCTYPE OdysseySave [<!ENTITY x 'x'>]>" + original); });
            runner.Add("Odyssey XML unexpected element rejected", delegate { Reject(original.Replace("</OdysseyExpedition>", "<Unexpected /></OdysseyExpedition>")); });
            runner.Add("Odyssey XML malformed rejected", delegate { Reject("<OdysseySave>"); });
        }
    }
}
