using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class FullYearCampaignStressTests
    {
        private static StressRunReport first;
        private static StressRunReport second;
        private static StressRunReport First { get { if (first == null) first = FullYearCampaignStressModel.Run(); return first; } }
        private static StressRunReport Second { get { if (second == null) second = FullYearCampaignStressModel.Run(); return second; } }
        private static string Xml { get { return StressRunReportXmlCodec.Serialize(First); } }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create()) {
                StringBuilder result = new StringBuilder();
                foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(value))) result.Append(b.ToString("x2"));
                return result.ToString();
            }
        }
        private static XmlDocument Document()
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(Xml); return doc;
        }
        private static string Signed(XmlDocument doc)
        {
            doc.DocumentElement.SetAttribute("digest", Hash(doc.DocumentElement.FirstChild.OuterXml));
            return doc.OuterXml;
        }
        private static void Reject(string xml) { PureAssert.Throws<Exception>(delegate { StressRunReportXmlCodec.Deserialize(xml); }); }
        private static void CheckSchedule()
        {
            string[] nations = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
            CulturalEventDirectorEngine engine = new CulturalEventDirectorEngine(new CulturalEventDirectorConfig(13028, EventDirectorPacingMode.FrontierHard, 2, 10, 4, 2));
            Dictionary<CulturalEventCategory, int> lastCategory = new Dictionary<CulturalEventCategory, int>();
            int lastDay = -1000, lastMajor = -1000, count = 0;
            int[] quadrums = new int[25];
            for (int day = 1; day <= 365; day++) {
                foreach (ScheduledCulturalEvent e in engine.EvaluateDay(new CulturalEventTriggerContext(day, nations, 20, 85, 1, 15, 4, 4))) {
                    PureAssert.IsTrue(e.Day - lastDay >= 2);
                    if (lastCategory.ContainsKey(e.Category)) PureAssert.IsTrue(e.Day - lastCategory[e.Category] >= CulturalEventDirectorEngine.GetCategoryCooldownDays(e.Category));
                    if (e.Severity == EventSeverityTier.MajorCrisis) { PureAssert.IsTrue(e.Day - lastMajor >= 10); lastMajor = e.Day; }
                    lastCategory[e.Category] = e.Day; lastDay = e.Day; quadrums[e.Day / 15]++; count++;
                }
                if (day == 60 || day == 180 || day == 365) {
                    int index = day == 60 ? 0 : day == 180 ? 1 : 2;
                    PureAssert.AreEqual(First.Checkpoints[index].EventCount, count);
                }
            }
            foreach (int n in quadrums) PureAssert.IsTrue(n <= 4);
            PureAssert.IsTrue(count > 0); PureAssert.IsTrue(engine.VerifyIntegrity());
        }
        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("49b three checkpoints", delegate { PureAssert.AreEqual(3, First.Checkpoints.Count); });
            runner.Add("49b independent full year report digest", delegate { PureAssert.AreEqual(First.Digest, Second.Digest); });
            runner.Add("49b independent full year report bytes", delegate { PureAssert.AreEqual(Xml, StressRunReportXmlCodec.Serialize(Second)); });
            runner.Add("49b final state digest after midyear reload", delegate { PureAssert.IsTrue(First.Checkpoints[1].ContinuationMatches); PureAssert.AreEqual(First.Checkpoints[2].StateDigest, Second.Checkpoints[2].StateDigest); });
            runner.Add("49b report round trip", delegate { PureAssert.AreEqual(Xml, StressRunReportXmlCodec.Serialize(StressRunReportXmlCodec.Deserialize(Xml))); });
            runner.Add("49b independent report SHA256", delegate { XmlDocument doc = Document(); PureAssert.AreEqual(Hash(doc.DocumentElement.FirstChild.OuterXml), First.Digest); });
            runner.Add("49b full year event cooldowns", delegate { CheckSchedule(); });
            runner.Add("49b scaling 60 to 180", delegate { double ratio = (double)First.Checkpoints[1].XmlBytes / First.Checkpoints[0].XmlBytes; PureAssert.IsTrue(ratio >= 1.0 && ratio <= 4.0); });
            runner.Add("49b scaling 180 to 365", delegate { double ratio = (double)First.Checkpoints[2].XmlBytes / First.Checkpoints[1].XmlBytes; PureAssert.IsTrue(ratio >= 1.0 && ratio <= 3.0); });
            runner.Add("49b null report", delegate { PureAssert.Throws<ArgumentNullException>(delegate { StressRunReportXmlCodec.Serialize(null); }); });
            runner.Add("49b null XML", delegate { PureAssert.Throws<ArgumentNullException>(delegate { StressRunReportXmlCodec.Deserialize(null); }); });
            int[] days = { 60, 180, 365 };
            for (int i = 0; i < days.Length; i++) {
                int index = i, day = days[i];
                runner.Add("49b day " + day + " identity", delegate { PureAssert.AreEqual(day, First.Checkpoints[index].Day); });
                runner.Add("49b day " + day + " conservation", delegate { PureAssert.AreEqual(0, First.Checkpoints[index].ConservationViolations); });
                runner.Add("49b day " + day + " anti arbitrage", delegate { PureAssert.AreEqual(0, First.Checkpoints[index].AntiArbitrageViolations); });
                runner.Add("49b day " + day + " reload continuation", delegate { PureAssert.IsTrue(First.Checkpoints[index].ContinuationMatches); });
                runner.Add("49b day " + day + " deterministic state", delegate { PureAssert.AreEqual(First.Checkpoints[index].StateDigest, Second.Checkpoints[index].StateDigest); });
                runner.Add("49b day " + day + " digest format", delegate { string h = First.Checkpoints[index].StateDigest; PureAssert.AreEqual(64, h.Length); foreach (char c in h) PureAssert.IsTrue((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')); });
                runner.Add("49b day " + day + " xml budget", delegate { PureAssert.IsTrue(First.Checkpoints[index].XmlBytes > 0 && First.Checkpoints[index].XmlBytes <= 5000000); });
                runner.Add("49b day " + day + " retirement", delegate { PureAssert.AreEqual((day / 30) * 4, First.Checkpoints[index].RetiredWitnesses); });
                runner.Add("49b day " + day + " events present", delegate { PureAssert.IsTrue(First.Checkpoints[index].EventCount > 0); });
                string[] fields = { "day", "bytes", "events", "retired", "conservation", "arbitrage", "state", "continuation" };
                foreach (string field in fields) {
                    string name = field;
                    runner.Add("49b missing " + name + " day " + day, delegate { XmlDocument d = Document(); ((XmlElement)d.DocumentElement.FirstChild.ChildNodes[index]).RemoveAttribute(name); Reject(Signed(d)); });
                    runner.Add("49b unsigned change " + name + " day " + day, delegate { XmlDocument d = Document(); XmlElement e = (XmlElement)d.DocumentElement.FirstChild.ChildNodes[index]; e.SetAttribute(name, e.GetAttribute(name) + "x"); Reject(d.OuterXml); });
                    runner.Add("49b malformed " + name + " day " + day, delegate { XmlDocument d = Document(); XmlElement e = (XmlElement)d.DocumentElement.FirstChild.ChildNodes[index]; e.SetAttribute(name, name == "state" ? new string('z', 64) : name == "continuation" ? "True" : "-1"); Reject(Signed(d)); });
                }
            }
            runner.Add("49b xml wrong version", delegate { XmlDocument d = Document(); ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("version", "2"); Reject(Signed(d)); });
            runner.Add("49b xml extra root attribute", delegate { XmlDocument d = Document(); d.DocumentElement.SetAttribute("extra", "x"); Reject(d.OuterXml); });
            runner.Add("49b xml extra payload attribute", delegate { XmlDocument d = Document(); ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("extra", "x"); Reject(Signed(d)); });
            runner.Add("49b xml extra checkpoint attribute", delegate { XmlDocument d = Document(); ((XmlElement)d.DocumentElement.FirstChild.FirstChild).SetAttribute("extra", "x"); Reject(Signed(d)); });
            runner.Add("49b xml missing checkpoint", delegate { XmlDocument d = Document(); d.DocumentElement.FirstChild.RemoveChild(d.DocumentElement.FirstChild.FirstChild); Reject(Signed(d)); });
            runner.Add("49b xml duplicated checkpoint", delegate { XmlDocument d = Document(); XmlNode p = d.DocumentElement.FirstChild; p.AppendChild(p.LastChild.CloneNode(true)); Reject(Signed(d)); });
            runner.Add("49b xml wrong day signed", delegate { XmlDocument d = Document(); ((XmlElement)d.DocumentElement.FirstChild.FirstChild).SetAttribute("day", "61"); Reject(Signed(d)); });
            runner.Add("49b xml oversized signed", delegate { XmlDocument d = Document(); ((XmlElement)d.DocumentElement.FirstChild.LastChild).SetAttribute("bytes", "5000001"); Reject(Signed(d)); });
            runner.Add("49b xml shrinking signed", delegate { XmlDocument d = Document(); ((XmlElement)d.DocumentElement.FirstChild.LastChild).SetAttribute("bytes", "1"); Reject(Signed(d)); });
            runner.Add("49b xml dtd prohibited", delegate { Reject("<!DOCTYPE StressRunReport [<!ENTITY x 'x'>]><StressRunReport>&x;</StressRunReport>"); });
            runner.Add("49b xml document comment rejected", delegate { Reject(Xml + "<!--extra-->"); });
            runner.Add("49b xml root changed", delegate { Reject(Xml.Replace("StressRunReport", "Other")); });
            runner.Add("49b xml checkpoint child rejected", delegate { XmlDocument d = Document(); d.DocumentElement.FirstChild.FirstChild.AppendChild(d.CreateElement("extra")); Reject(Signed(d)); });
            runner.Add("49b xml leading zero rejected", delegate { XmlDocument d = Document(); ((XmlElement)d.DocumentElement.FirstChild.FirstChild).SetAttribute("day", "060"); Reject(Signed(d)); });
            runner.Add("49b xml overflow rejected", delegate { XmlDocument d = Document(); ((XmlElement)d.DocumentElement.FirstChild.FirstChild).SetAttribute("events", "2147483648"); Reject(Signed(d)); });
        }
    }
}
