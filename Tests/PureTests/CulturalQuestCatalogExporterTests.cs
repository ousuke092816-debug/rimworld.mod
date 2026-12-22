using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class CulturalQuestCatalogExporterTests
    {
        private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark", "CoalitionCouncil", "CoalitionRelief", "CoalitionDefense", "SwarmSurvey", "SwarmPurification", "SwarmRecovery" };

        private static XmlDocument Parse(string xml)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(xml); return doc;
        }

        private static CulturalQuestLifecycle Offered(int index)
        {
            CulturalQuestLifecycle m = new CulturalQuestLifecycle();
            m.Offer("q", "INH_Quest_" + Names[index], 2, 8); return m;
        }

        private static CulturalQuestLifecycle Completed(int index)
        {
            CulturalQuestLifecycle m = Offered(index); m.Accept("q", 3); m.Complete("q", "payment", 7); return m;
        }

        private static void RoundTrip(CulturalQuestLifecycle m)
        {
            string xml = CulturalQuestStateXmlCodec.Encode(m);
            CulturalQuestLifecycle restored = CulturalQuestStateXmlCodec.Decode(xml);
            PureAssert.AreEqual(xml, CulturalQuestStateXmlCodec.Encode(restored));
            PureAssert.AreEqual(m.StateDigest, restored.StateDigest);
            PureAssert.AreEqual(m.TotalReward, restored.TotalReward);
            PureAssert.AreEqual(m.CurrentDay, restored.CurrentDay);
            PureAssert.AreEqual(m.Get("q").Status, restored.Get("q").Status);
            PureAssert.AreEqual(m.Get("q").PayoutCauseKey, restored.Get("q").PayoutCauseKey);
        }

        private static string Redigest(string xml)
        {
            int start = xml.IndexOf("<Events", StringComparison.Ordinal);
            int end = xml.IndexOf("</CulturalQuestState>", StringComparison.Ordinal);
            string body = xml.Substring(start, end - start), digest;
            using (SHA256 sha = SHA256.Create())
                digest = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes("CulturalQuestState-v1:" + body))).Replace("-", "").ToLowerInvariant();
            int pos = xml.IndexOf("digest=\"", StringComparison.Ordinal) + 8;
            return xml.Substring(0, pos) + digest + xml.Substring(pos + 64);
        }

        private static string Change(string xml, string path, string name, string value)
        {
            XmlDocument doc = Parse(xml); XmlElement element = (XmlElement)doc.SelectSingleNode(path);
            PureAssert.IsNotNull(element);
            if (value == null) element.RemoveAttribute(name); else element.SetAttribute(name, value);
            return doc.OuterXml;
        }

        private static void Reject(string xml)
        {
            bool rejected = false;
            try { CulturalQuestStateXmlCodec.Decode(xml); }
            catch (FormatException) { rejected = true; }
            catch (ArgumentException) { rejected = true; }
            catch (InvalidOperationException) { rejected = true; }
            catch (XmlException) { rejected = true; }
            PureAssert.IsTrue(rejected);
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int i = 0; i < Names.Length; i++)
            {
                int n = i;
                runner.Add("quest definition and export " + n, delegate {
                    CulturalQuestDefinition d = CulturalQuestCatalogExporter.Definitions[n];
                    PureAssert.AreEqual("INH_Quest_" + Names[n], d.DefName);
                    PureAssert.IsTrue(Object.ReferenceEquals(d, CulturalQuestCatalogExporter.Find(d.DefName)));
                    PureAssert.AreEqual(n < 6 ? CulturalQuestCategory.Culture : n < 9 ? CulturalQuestCategory.Coalition : CulturalQuestCategory.Purification, d.Category);
                    PureAssert.AreEqual(n < 6 ? Names[n] : "", d.Culture);
                    PureAssert.AreEqual(n < 6 ? 100 : n < 9 ? 200 : 300, d.Reward);
                    XmlNode node = Parse(CulturalQuestCatalogExporter.ExportQuestScriptDefs()).SelectNodes("/Defs/QuestScriptDef")[n];
                    PureAssert.AreEqual(6, node.ChildNodes.Count);
                    PureAssert.AreEqual(d.DefName, node.SelectSingleNode("defName").InnerText);
                    PureAssert.AreEqual("0", node.SelectSingleNode("rootSelectionWeight").InnerText);
                    PureAssert.AreEqual("4~8", node.SelectSingleNode("expireDaysRange").InnerText);
                    PureAssert.AreEqual("questName->" + d.TitleEn, node.SelectSingleNode("questNameRules/rulesStrings/li").InnerText);
                    PureAssert.AreEqual("questDescription->" + d.DescriptionEn, node.SelectSingleNode("questDescriptionRules/rulesStrings/li").InnerText);
                    XmlNode root = node.SelectSingleNode("root");
                    PureAssert.AreEqual("QuestNode_Sequence", root.Attributes["Class"].Value);
                    PureAssert.AreEqual(1, root.ChildNodes.Count);
                    XmlNodeList seqNodes = root.SelectNodes("nodes/li");
                    PureAssert.AreEqual(1, seqNodes.Count);
                    PureAssert.AreEqual("QuestNode_End", seqNodes[0].Attributes["Class"].Value);
                });
                runner.Add("quest localization parity " + n, delegate {
                    CulturalQuestDefinition d = CulturalQuestCatalogExporter.Definitions[n];
                    XmlDocument en = Parse(CulturalQuestCatalogExporter.ExportKeyedXml("en"));
                    XmlDocument ja = Parse(CulturalQuestCatalogExporter.ExportKeyedXml("ja"));
                    PureAssert.AreEqual(d.DefName + "_Title", d.TitleKey); PureAssert.AreEqual(d.DefName + "_Description", d.DescriptionKey);
                    PureAssert.AreEqual(d.TitleEn, en.DocumentElement.SelectSingleNode(d.TitleKey).InnerText);
                    PureAssert.AreEqual(d.TitleJa, ja.DocumentElement.SelectSingleNode(d.TitleKey).InnerText);
                    PureAssert.AreEqual(d.DescriptionEn, en.DocumentElement.SelectSingleNode(d.DescriptionKey).InnerText);
                    PureAssert.AreEqual(d.DescriptionJa, ja.DocumentElement.SelectSingleNode(d.DescriptionKey).InnerText);
                    PureAssert.IsTrue(d.TitleEn.Length > 0 && d.TitleJa.Length > 0 && d.DescriptionEn.Length > 0 && d.DescriptionJa.Length > 0);
                });
                runner.Add("quest complete once " + n, delegate {
                    CulturalQuestLifecycle m = Offered(n); CulturalQuestInstance q = m.Get("q");
                    PureAssert.AreEqual(CulturalQuestStatus.Offered, q.Status); PureAssert.AreEqual(2, q.OfferedDay); PureAssert.AreEqual(8, q.DeadlineDay);
                    m.Accept("q", 3); PureAssert.AreEqual(CulturalQuestStatus.Accepted, q.Status);
                    PureAssert.IsTrue(m.Complete("q", "payment", 7)); PureAssert.AreEqual(CulturalQuestStatus.Completed, q.Status);
                    int reward = n < 6 ? 100 : n < 9 ? 200 : 300;
                    PureAssert.AreEqual(reward, m.TotalReward); PureAssert.AreEqual("payment", q.PayoutCauseKey);
                    string before = CulturalQuestStateXmlCodec.Encode(m);
                    PureAssert.IsFalse(m.Complete("q", "payment", 7));
                    PureAssert.Throws<InvalidOperationException>(delegate { m.Complete("q", "different", 7); });
                    PureAssert.AreEqual(before, CulturalQuestStateXmlCodec.Encode(m)); PureAssert.AreEqual(reward, m.TotalReward);
                });
                runner.Add("quest failure terminal " + n, delegate {
                    CulturalQuestLifecycle m = Offered(n); m.Accept("q", 3); m.Fail("q", 7);
                    PureAssert.AreEqual(CulturalQuestStatus.Failed, m.Get("q").Status); PureAssert.AreEqual(0, m.TotalReward);
                    string before = CulturalQuestStateXmlCodec.Encode(m);
                    PureAssert.Throws<InvalidOperationException>(delegate { m.Complete("q", "pay", 7); });
                    PureAssert.Throws<InvalidOperationException>(delegate { m.Fail("q", 7); });
                    PureAssert.AreEqual(before, CulturalQuestStateXmlCodec.Encode(m)); RoundTrip(m);
                });
                runner.Add("quest offered expires " + n, delegate {
                    CulturalQuestLifecycle m = Offered(n); PureAssert.Throws<InvalidOperationException>(delegate { m.Expire("q", 7); });
                    PureAssert.Throws<InvalidOperationException>(delegate { m.Accept("q", 8); }); m.Expire("q", 8);
                    PureAssert.AreEqual(CulturalQuestStatus.Expired, m.Get("q").Status); PureAssert.AreEqual(0, m.TotalReward);
                    PureAssert.Throws<InvalidOperationException>(delegate { m.Accept("q", 8); }); RoundTrip(m);
                });
                runner.Add("quest accepted expires " + n, delegate {
                    CulturalQuestLifecycle m = Offered(n); m.Accept("q", 3);
                    PureAssert.Throws<InvalidOperationException>(delegate { m.Complete("q", "pay", 8); });
                    PureAssert.Throws<InvalidOperationException>(delegate { m.Fail("q", 8); });
                    m.Expire("q", 8); PureAssert.AreEqual(CulturalQuestStatus.Expired, m.Get("q").Status);
                    PureAssert.Throws<InvalidOperationException>(delegate { m.Complete("q", "pay", 8); }); RoundTrip(m);
                });
                runner.Add("quest offered roundtrip " + n, delegate { RoundTrip(Offered(n)); });
                runner.Add("quest accepted roundtrip " + n, delegate { CulturalQuestLifecycle m = Offered(n); m.Accept("q", 3); RoundTrip(m); });
                runner.Add("quest completed roundtrip " + n, delegate {
                    CulturalQuestLifecycle m = Completed(n); RoundTrip(m);
                    CulturalQuestLifecycle copy = CulturalQuestStateXmlCodec.Decode(CulturalQuestStateXmlCodec.Encode(m));
                    PureAssert.IsFalse(copy.Complete("q", "payment", 8)); PureAssert.AreEqual(m.TotalReward, copy.TotalReward);
                });
            }

            runner.Add("quest catalog structure and translations", delegate {
                PureAssert.AreEqual(12, CulturalQuestCatalogExporter.Definitions.Count);
                XmlDocument defs = Parse(CulturalQuestCatalogExporter.ExportQuestScriptDefs());
                XmlDocument en = Parse(CulturalQuestCatalogExporter.ExportKeyedXml("en")); XmlDocument ja = Parse(CulturalQuestCatalogExporter.ExportKeyedXml("ja"));
                PureAssert.AreEqual("Defs", defs.DocumentElement.Name); PureAssert.AreEqual(12, defs.DocumentElement.ChildNodes.Count);
                PureAssert.AreEqual("LanguageData", en.DocumentElement.Name); PureAssert.AreEqual("LanguageData", ja.DocumentElement.Name);
                PureAssert.AreEqual(24, en.DocumentElement.ChildNodes.Count); PureAssert.AreEqual(24, ja.DocumentElement.ChildNodes.Count);
                HashSet<string> names = new HashSet<string>(StringComparer.Ordinal); HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
                foreach (CulturalQuestDefinition d in CulturalQuestCatalogExporter.Definitions) PureAssert.IsTrue(names.Add(d.DefName));
                foreach (XmlNode key in en.DocumentElement.ChildNodes) { PureAssert.IsTrue(keys.Add(key.Name)); PureAssert.IsNotNull(ja.DocumentElement.SelectSingleNode(key.Name)); }
                foreach (XmlNode key in ja.DocumentElement.ChildNodes) PureAssert.IsTrue(keys.Contains(key.Name));
                string all = defs.OuterXml + en.OuterXml + ja.OuterXml;
                PureAssert.IsTrue(all.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) < 0);
                PureAssert.AreEqual(-1, ja.OuterXml.IndexOf("星塚", StringComparison.Ordinal));
                PureAssert.AreEqual(-1, ja.OuterXml.IndexOf("鍛冶", StringComparison.Ordinal));
                PureAssert.AreEqual(-1, ja.OuterXml.IndexOf("天標", StringComparison.Ordinal));
                PureAssert.AreEqual(-1, ja.OuterXml.IndexOf("還元群体", StringComparison.Ordinal));
                PureAssert.IsTrue(ja.OuterXml.IndexOf("星墓", StringComparison.Ordinal) >= 0);
                PureAssert.IsTrue(ja.OuterXml.IndexOf("炉", StringComparison.Ordinal) >= 0);
                PureAssert.IsTrue(ja.OuterXml.IndexOf("空標", StringComparison.Ordinal) >= 0);
                PureAssert.IsTrue(ja.OuterXml.IndexOf("還元群", StringComparison.Ordinal) >= 0);
            });
            runner.Add("quest catalog invalid inputs", delegate {
                PureAssert.Throws<ArgumentException>(delegate { CulturalQuestCatalogExporter.Find(null); });
                PureAssert.Throws<ArgumentException>(delegate { CulturalQuestCatalogExporter.Find("INH_Quest_unknown"); });
                PureAssert.Throws<ArgumentException>(delegate { CulturalQuestCatalogExporter.ExportKeyedXml(null); });
                PureAssert.Throws<ArgumentException>(delegate { CulturalQuestCatalogExporter.ExportKeyedXml("EN"); });
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<CulturalQuestDefinition>)CulturalQuestCatalogExporter.Definitions).Clear(); });
            });
            runner.Add("quest cross-instance payout collision", delegate {
                CulturalQuestLifecycle m = Completed(0); m.Offer("other", "INH_Quest_Forge", 7, 9); m.Accept("other", 7);
                string before = CulturalQuestStateXmlCodec.Encode(m);
                PureAssert.Throws<InvalidOperationException>(delegate { m.Complete("other", "payment", 7); });
                PureAssert.AreEqual(before, CulturalQuestStateXmlCodec.Encode(m)); PureAssert.AreEqual(100, m.TotalReward);
                PureAssert.IsTrue(m.Complete("other", "new_payment", 7)); PureAssert.AreEqual(200, m.TotalReward);
            });
            runner.Add("quest invalid transitions preserve state", delegate {
                CulturalQuestLifecycle m = Offered(0); string before = CulturalQuestStateXmlCodec.Encode(m);
                PureAssert.Throws<InvalidOperationException>(delegate { m.Complete("q", "pay", 3); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.Fail("q", 3); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.Accept("q", 1); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.Offer("q", "INH_Quest_Forge", 3, 8); });
                PureAssert.Throws<ArgumentException>(delegate { m.Offer("bad id", "INH_Quest_Forge", 3, 8); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.Offer("new", "INH_Quest_Forge", 3, 3); });
                PureAssert.AreEqual(before, CulturalQuestStateXmlCodec.Encode(m));
            });
            runner.Add("quest empty state roundtrip", delegate {
                CulturalQuestLifecycle m = new CulturalQuestLifecycle(); string xml = CulturalQuestStateXmlCodec.Encode(m);
                PureAssert.AreEqual(xml, CulturalQuestStateXmlCodec.Encode(CulturalQuestStateXmlCodec.Decode(xml)));
                PureAssert.AreEqual(64, m.StateDigest.Length);
                PureAssert.Throws<ArgumentNullException>(delegate { CulturalQuestStateXmlCodec.Encode(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { CulturalQuestStateXmlCodec.Decode(null); });
            });

            string[,] changes = {
                {"/CulturalQuestState", "version", "2"}, {"/CulturalQuestState", "version", null}, {"/CulturalQuestState", "digest", "bad"}, {"/CulturalQuestState", "extra", "x"},
                {"/CulturalQuestState/Events", "extra", "x"},
                {"/CulturalQuestState/Events/Event[1]", "kind", "unknown"}, {"/CulturalQuestState/Events/Event[1]", "id", "bad id"},
                {"/CulturalQuestState/Events/Event[1]", "id", null}, {"/CulturalQuestState/Events/Event[1]", "def", "unknown"},
                {"/CulturalQuestState/Events/Event[1]", "day", "-1"}, {"/CulturalQuestState/Events/Event[1]", "day", "02"},
                {"/CulturalQuestState/Events/Event[1]", "day", "2147483648"}, {"/CulturalQuestState/Events/Event[1]", "deadline", "2"},
                {"/CulturalQuestState/Events/Event[1]", "cause", "unexpected"}, {"/CulturalQuestState/Events/Event[1]", "extra", "x"},
                {"/CulturalQuestState/Events/Event[2]", "kind", "complete"}, {"/CulturalQuestState/Events/Event[2]", "id", "other"},
                {"/CulturalQuestState/Events/Event[2]", "def", "unexpected"}, {"/CulturalQuestState/Events/Event[2]", "day", "1"},
                {"/CulturalQuestState/Events/Event[2]", "deadline", "1"}, {"/CulturalQuestState/Events/Event[2]", "cause", "unexpected"},
                {"/CulturalQuestState/Events/Event[3]", "kind", "offer"}, {"/CulturalQuestState/Events/Event[3]", "day", "8"},
                {"/CulturalQuestState/Events/Event[3]", "deadline", "1"}, {"/CulturalQuestState/Events/Event[3]", "cause", ""},
                {"/CulturalQuestState/Events/Event[3]", "cause", "bad key"}, {"/CulturalQuestState/Events/Event[3]", "cause", null}
            };
            for (int i = 0; i < changes.GetLength(0); i++)
            {
                int n = i; string path = changes[i, 0], attribute = changes[i, 1], value = changes[i, 2];
                runner.Add("quest XML reject tamper " + n, delegate {
                    string xml = Change(CulturalQuestStateXmlCodec.Encode(Completed(0)), path, attribute, value);
                    Reject(xml);
                    if (n >= 5) Reject(Redigest(xml));
                });
            }
            runner.Add("quest XML reject valid edit with stale digest", delegate {
                string xml = CulturalQuestStateXmlCodec.Encode(Completed(0)).Replace("cause=\"payment\"", "cause=\"another\"");
                Reject(xml); PureAssert.AreEqual(100, CulturalQuestStateXmlCodec.Decode(Redigest(xml)).TotalReward);
            });
            runner.Add("quest XML reject reordered and repeated events", delegate {
                XmlDocument doc = Parse(CulturalQuestStateXmlCodec.Encode(Completed(0))); XmlNode events = doc.SelectSingleNode("/CulturalQuestState/Events");
                events.AppendChild(events.FirstChild.CloneNode(true)); Reject(Redigest(doc.OuterXml));
                doc = Parse(CulturalQuestStateXmlCodec.Encode(Completed(0))); events = doc.SelectSingleNode("/CulturalQuestState/Events");
                events.PrependChild(events.LastChild); Reject(Redigest(doc.OuterXml));
            });
            runner.Add("quest XML reject DTD and noncanonical structure", delegate {
                Reject("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///secret'>]><x>&e;</x>");
                string xml = CulturalQuestStateXmlCodec.Encode(Completed(0));
                Reject(xml.Replace("<Events>", "<Events> "));
                Reject(xml.Replace("<Event ", "<!--comment--><Event "));
                Reject(xml.Replace("<Events>", "<Events extra=\"x\">"));
                Reject(xml.Replace("<CulturalQuestState ", "<Other ").Replace("</CulturalQuestState>", "</Other>"));
            });
        }
    }
}
