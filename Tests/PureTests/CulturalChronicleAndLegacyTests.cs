using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class CulturalChronicleAndLegacyTests
    {
        private static readonly string[] En = { "founded", "advanced the city", "signed a treaty", "defended a siege", "reclaimed the city", "recovered a relic", "exchanged technology", "won a coalition victory", "marked a generational succession" };
        private static readonly string[] Ja = { "を建国した", "の都市を発展させた", "で条約を締結した", "で包囲戦を防衛した", "の都市を奪還した", "で遺物を回収した", "で技術を交換した", "で連合軍の勝利を収めた", "で世代交代を迎えた" };

        private static CulturalChronicleAndLegacyModel Sample(int count)
        {
            CulturalChronicleAndLegacyModel model = new CulturalChronicleAndLegacyModel();
            for (int i = 0; i < count; i++)
                model.Append(i / 2, (ChronicleCategory)(i % 9), i % 2 == 0 ? "East" : "West", i % 3 == 0 ? "文化" : "Culture", "Site " + i, i % 2 == 0 ? "detail" : "");
            return model;
        }

        // Independent implementation of the documented little-endian length framing.
        private static string Hash(params string[] fields)
        {
            List<byte> bytes = new List<byte>();
            foreach (string field in fields)
            {
                byte[] data = Encoding.UTF8.GetBytes(field);
                int n = data.Length;
                bytes.Add((byte)n); bytes.Add((byte)(n >> 8)); bytes.Add((byte)(n >> 16)); bytes.Add((byte)(n >> 24));
                bytes.AddRange(data);
            }
            using (SHA256 sha = SHA256.Create())
            {
                StringBuilder result = new StringBuilder();
                foreach (byte b in sha.ComputeHash(bytes.ToArray())) result.Append(b.ToString("x2"));
                return result.ToString();
            }
        }

        private static string Change(string xml, string path, string attribute, string value)
        {
            XmlDocument doc = new XmlDocument(); doc.LoadXml(xml);
            XmlElement element = (XmlElement)doc.SelectSingleNode(path);
            PureAssert.IsNotNull(element);
            if (value == null) element.RemoveAttribute(attribute); else element.SetAttribute(attribute, value);
            return doc.OuterXml;
        }

        private static void Reject(string xml)
        {
            PureAssert.Throws<FormatException>(delegate { CulturalChronicleXmlCodec.Read(xml); });
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int i = 0; i < 9; i++)
            {
                int kind = i;
                runner.Add("chronicle kind fields " + kind, delegate {
                    ChronicleEntry e = Sample(9).Entries[kind];
                    PureAssert.AreEqual((ChronicleCategory)kind, e.Category); PureAssert.AreEqual(kind + 1, e.Sequence);
                    PureAssert.AreEqual((long)(kind / 2), e.Tick); PureAssert.AreEqual("Site " + kind, e.Subject);
                });
                runner.Add("chronicle narrative en " + kind, delegate {
                    ChronicleEntry e = new CulturalChronicleAndLegacyModel().Append(0, (ChronicleCategory)kind, "N<&", "C\"", "S'", "D>");
                    PureAssert.AreEqual("<b>N&lt;&amp;</b> (C&quot;) " + En[kind] + ": S&apos; (D&gt;).", CulturalChronicleNarrative.RenderEnglish(e));
                });
                runner.Add("chronicle narrative ja " + kind, delegate {
                    ChronicleEntry e = new CulturalChronicleAndLegacyModel().Append(0, (ChronicleCategory)kind, "N<&", "C\"", "S'", "D>");
                    PureAssert.AreEqual("<b>N&lt;&amp;</b>（C&quot;）はS&apos;" + Ja[kind] + " (D&gt;)。", CulturalChronicleNarrative.RenderJapanese(e));
                });
                runner.Add("chronicle monument " + kind, delegate {
                    CulturalChronicleAndLegacyModel m = Sample(9); ChronicleEntry e = m.Entries[kind]; CulturalMonument monument = m.Memorialize(kind + 1);
                    PureAssert.IsTrue(Object.ReferenceEquals(e, monument.Milestone));
                    PureAssert.AreEqual(CulturalChronicleNarrative.RenderEnglish(e), monument.RenderEnglish());
                    PureAssert.AreEqual(CulturalChronicleNarrative.RenderJapanese(e), monument.RenderJapanese());
                    PureAssert.AreEqual(9, m.Entries.Count);
                });
                runner.Add("chronicle category query " + kind, delegate {
                    IList<ChronicleEntry> list = Sample(18).Query(null, null, (ChronicleCategory)kind, 0, 10);
                    PureAssert.AreEqual(2, list.Count); PureAssert.AreEqual(kind + 1, list[0].Sequence); PureAssert.AreEqual(kind + 10, list[1].Sequence);
                });
                runner.Add("chronicle kind xml " + kind, delegate {
                    CulturalChronicleAndLegacyModel m = new CulturalChronicleAndLegacyModel();
                    m.Append(42, (ChronicleCategory)kind, "N<&", "文化", "S\"", "a\r\nb\tc");
                    string xml = CulturalChronicleXmlCodec.Write(m); CulturalChronicleAndLegacyModel copy = CulturalChronicleXmlCodec.Read(xml);
                    PureAssert.AreEqual(xml, CulturalChronicleXmlCodec.Write(copy)); PureAssert.AreEqual(m.StateDigest, copy.StateDigest);
                    PureAssert.AreEqual(m.Entries[0].Detail, copy.Entries[0].Detail); PureAssert.AreEqual((ChronicleCategory)kind, copy.Entries[0].Category);
                });
            }

            runner.Add("chronicle independent entry and state hashes", delegate {
                CulturalChronicleAndLegacyModel m = Sample(9); string prev = CulturalChronicleAndLegacyModel.GenesisHash;
                for (int i = 0; i < m.Entries.Count; i++) {
                    ChronicleEntry e = m.Entries[i];
                    PureAssert.AreEqual(prev, e.PreviousHash);
                    string expected = Hash("entry-v1", (i + 1).ToString(CultureInfo.InvariantCulture), (i / 2).ToString(CultureInfo.InvariantCulture), e.Category.ToString(), e.Nation, e.Culture, e.Subject, e.Detail, prev);
                    PureAssert.AreEqual(expected, e.EntryHash); PureAssert.AreEqual(64, e.EntryHash.Length); prev = expected;
                }
                PureAssert.AreEqual(Hash("chronicle-state-v1", "9", prev), m.StateDigest);
            });
            runner.Add("chronicle empty digest", delegate { PureAssert.AreEqual(Hash("chronicle-state-v1", "0", CulturalChronicleAndLegacyModel.GenesisHash), Sample(0).StateDigest); });
            runner.Add("chronicle length framing ambiguity", delegate {
                CulturalChronicleAndLegacyModel a = new CulturalChronicleAndLegacyModel(), b = new CulturalChronicleAndLegacyModel();
                a.Append(0, ChronicleCategory.Founding, "ab", "c", "S", ""); b.Append(0, ChronicleCategory.Founding, "a", "bc", "S", "");
                PureAssert.AreNotEqual(a.Entries[0].EntryHash, b.Entries[0].EntryHash);
            });
            runner.Add("chronicle deterministic chain", delegate { PureAssert.AreEqual(CulturalChronicleXmlCodec.Write(Sample(18)), CulturalChronicleXmlCodec.Write(Sample(18))); });
            runner.Add("chronicle identical appends are distinct", delegate {
                CulturalChronicleAndLegacyModel m = new CulturalChronicleAndLegacyModel();
                ChronicleEntry a = m.Append(1, ChronicleCategory.Founding, "N", "C", "S", "");
                ChronicleEntry b = m.Append(1, ChronicleCategory.Founding, "N", "C", "S", "");
                PureAssert.AreEqual(2, m.Entries.Count); PureAssert.AreNotEqual(a.EntryHash, b.EntryHash); PureAssert.AreEqual(a.EntryHash, b.PreviousHash);
            });
            runner.Add("chronicle nation query ordinal", delegate { CulturalChronicleAndLegacyModel m = Sample(9); PureAssert.AreEqual(5, m.Query("East", null, null, 0, 20).Count); PureAssert.AreEqual(0, m.Query("east", null, null, 0, 20).Count); });
            runner.Add("chronicle culture query ordinal", delegate { CulturalChronicleAndLegacyModel m = Sample(9); PureAssert.AreEqual(3, m.Query(null, "文化", null, 0, 20).Count); PureAssert.AreEqual(0, m.Query(null, "culture", null, 0, 20).Count); });
            runner.Add("chronicle combined query", delegate { IList<ChronicleEntry> q = Sample(18).Query("West", "文化", ChronicleCategory.Founding, 0, 20); PureAssert.AreEqual(1, q.Count); PureAssert.AreEqual(10, q[0].Sequence); });
            runner.Add("chronicle pagination", delegate { IList<ChronicleEntry> q = Sample(9).Query("East", null, null, 1, 2); PureAssert.AreEqual(2, q.Count); PureAssert.AreEqual(3, q[0].Sequence); PureAssert.AreEqual(5, q[1].Sequence); });
            runner.Add("chronicle zero page", delegate { PureAssert.AreEqual(0, Sample(9).Query(null, null, null, 0, 0).Count); });
            runner.Add("chronicle huge offset", delegate { PureAssert.AreEqual(0, Sample(9).Query(null, null, null, Int32.MaxValue, Int32.MaxValue).Count); });
            runner.Add("chronicle negative offset", delegate { PureAssert.Throws<ArgumentException>(delegate { Sample(1).Query(null, null, null, -1, 1); }); });
            runner.Add("chronicle negative limit", delegate { PureAssert.Throws<ArgumentException>(delegate { Sample(1).Query(null, null, null, 0, -1); }); });
            runner.Add("chronicle invalid query kind", delegate { PureAssert.Throws<ArgumentException>(delegate { Sample(1).Query(null, null, (ChronicleCategory)99, 0, 1); }); });
            runner.Add("chronicle entries immutable", delegate { CulturalChronicleAndLegacyModel m = Sample(1); PureAssert.Throws<NotSupportedException>(delegate { m.Entries.Clear(); }); PureAssert.AreEqual(1, m.Entries.Count); });
            runner.Add("chronicle query immutable", delegate { PureAssert.Throws<NotSupportedException>(delegate { Sample(1).Query(null, null, null, 0, 1).Clear(); }); });
            runner.Add("chronicle bad monument zero", delegate { PureAssert.Throws<ArgumentException>(delegate { Sample(1).Memorialize(0); }); });
            runner.Add("chronicle bad monument upper", delegate { PureAssert.Throws<ArgumentException>(delegate { Sample(1).Memorialize(2); }); });
            runner.Add("chronicle null english", delegate { PureAssert.Throws<ArgumentNullException>(delegate { CulturalChronicleNarrative.RenderEnglish(null); }); });
            runner.Add("chronicle null japanese", delegate { PureAssert.Throws<ArgumentNullException>(delegate { CulturalChronicleNarrative.RenderJapanese(null); }); });
            runner.Add("chronicle blank detail omitted", delegate { ChronicleEntry e = Sample(2).Entries[1]; PureAssert.AreEqual("<b>West</b> (Culture) advanced the city: Site 1.", CulturalChronicleNarrative.RenderEnglish(e)); PureAssert.AreEqual("<b>West</b>（Culture）はSite 1の都市を発展させた。", CulturalChronicleNarrative.RenderJapanese(e)); });
            runner.Add("chronicle reject tick and preserve state", delegate { CulturalChronicleAndLegacyModel m = Sample(3); string before = CulturalChronicleXmlCodec.Write(m); PureAssert.Throws<ArgumentException>(delegate { m.Append(0, ChronicleCategory.Founding, "N", "C", "S", ""); }); PureAssert.AreEqual(before, CulturalChronicleXmlCodec.Write(m)); });
            runner.Add("chronicle negative tick", delegate { PureAssert.Throws<ArgumentException>(delegate { new CulturalChronicleAndLegacyModel().Append(-1, ChronicleCategory.Founding, "N", "C", "S", ""); }); });
            runner.Add("chronicle invalid append category", delegate { PureAssert.Throws<ArgumentException>(delegate { new CulturalChronicleAndLegacyModel().Append(0, (ChronicleCategory)99, "N", "C", "S", ""); }); });
            runner.Add("chronicle text maximum length", delegate { CulturalChronicleAndLegacyModel m = new CulturalChronicleAndLegacyModel(); m.Append(0, ChronicleCategory.Founding, new string('x', 1024), "C", "S", new string('d', 1024)); PureAssert.AreEqual(1, m.Entries.Count); });
            for (int field = 0; field < 4; field++)
            {
                int f = field;
                foreach (string bad in new string[] { null, new string('x', 1025), "bad\u0001" })
                {
                    string value = bad;
                    runner.Add("chronicle invalid text field " + f + " " + (value == null ? "null" : value.Length.ToString()), delegate {
                        string[] parts = { "N", "C", "S", "D" }; parts[f] = value;
                        PureAssert.Throws<ArgumentException>(delegate { new CulturalChronicleAndLegacyModel().Append(0, ChronicleCategory.Founding, parts[0], parts[1], parts[2], parts[3]); });
                    });
                }
                if (f < 3) runner.Add("chronicle whitespace required field " + f, delegate {
                    string[] parts = { "N", "C", "S", "" }; parts[f] = " \t";
                    PureAssert.Throws<ArgumentException>(delegate { new CulturalChronicleAndLegacyModel().Append(0, ChronicleCategory.Founding, parts[0], parts[1], parts[2], parts[3]); });
                });
            }
            for (int count = 0; count <= 12; count++)
            {
                int n = count;
                runner.Add("chronicle xml roundtrip count " + n, delegate {
                    CulturalChronicleAndLegacyModel m = Sample(n); string xml = CulturalChronicleXmlCodec.Write(m); CulturalChronicleAndLegacyModel copy = CulturalChronicleXmlCodec.Read(xml);
                    PureAssert.AreEqual(xml, CulturalChronicleXmlCodec.Write(copy)); PureAssert.AreEqual(n, copy.Entries.Count); PureAssert.AreEqual(m.StateDigest, copy.StateDigest);
                    ChronicleEntry a = m.Append(20, ChronicleCategory.Founding, "N", "C", "S", ""); ChronicleEntry b = copy.Append(20, ChronicleCategory.Founding, "N", "C", "S", "");
                    PureAssert.AreEqual(a.EntryHash, b.EntryHash);
                });
            }
            runner.Add("chronicle null xml read", delegate { PureAssert.Throws<ArgumentNullException>(delegate { CulturalChronicleXmlCodec.Read(null); }); });
            runner.Add("chronicle null xml write", delegate { PureAssert.Throws<ArgumentNullException>(delegate { CulturalChronicleXmlCodec.Write(null); }); });
            string[,] changes = {
                {"/chronicle", "version", "2"}, {"/chronicle", "version", null}, {"/chronicle", "digest", "0"}, {"/chronicle", "extra", "x"},
                {"/chronicle/entry[1]", "sequence", "0"}, {"/chronicle/entry[1]", "sequence", "01"}, {"/chronicle/entry[1]", "sequence", null},
                {"/chronicle/entry[1]", "tick", "-1"}, {"/chronicle/entry[1]", "tick", "00"}, {"/chronicle/entry[1]", "tick", "9223372036854775808"},
                {"/chronicle/entry[1]", "category", "0"}, {"/chronicle/entry[1]", "category", "founding"}, {"/chronicle/entry[1]", "category", "99"},
                {"/chronicle/entry[1]", "nation", "changed"}, {"/chronicle/entry[1]", "nation", ""}, {"/chronicle/entry[1]", "culture", "changed"},
                {"/chronicle/entry[1]", "subject", "changed"}, {"/chronicle/entry[1]", "detail", "changed"}, {"/chronicle/entry[1]", "previousHash", "bad"},
                {"/chronicle/entry[1]", "entryHash", "bad"}, {"/chronicle/entry[1]", "extra", "x"}, {"/chronicle/entry[2]", "previousHash", "bad"},
                {"/chronicle/entry[2]", "sequence", "1"}, {"/chronicle/entry[3]", "tick", "0"}, {"/chronicle/entry[2]", "entryHash", null}
            };
            for (int i = 0; i < changes.GetLength(0); i++)
            {
                string path = changes[i, 0], attribute = changes[i, 1], value = changes[i, 2]; int index = i;
                runner.Add("chronicle xml reject attribute " + index + " " + attribute, delegate { Reject(Change(CulturalChronicleXmlCodec.Write(Sample(3)), path, attribute, value)); });
            }
            string[] invalidXml = {
                "", "<chronicle", "<other version='1' digest='x'/>",
                "<!DOCTYPE chronicle [<!ENTITY x 'x'>]><chronicle version='1' digest='x'>&x;</chronicle>",
                "<!DOCTYPE chronicle SYSTEM 'file:///missing'><chronicle version='1' digest='x'/>",
                "<chronicle xmlns='urn:test' version='1' digest='x'/>",
                "<chronicle version='1' version='1' digest='x'/>",
                "<chronicle version='1' digest='x'><unexpected /></chronicle>"
            };
            for (int i = 0; i < invalidXml.Length; i++) { string xml = invalidXml[i]; int index = i; runner.Add("chronicle invalid xml " + index, delegate { Reject(xml); }); }
            runner.Add("chronicle xml rejects comment", delegate { Reject(CulturalChronicleXmlCodec.Write(Sample(1)).Replace("<entry ", "<!--x--><entry ")); });
            runner.Add("chronicle xml rejects child text", delegate { string xml = CulturalChronicleXmlCodec.Write(Sample(1)); Reject(xml.Replace(" />", ">text</entry>")); });
            runner.Add("chronicle xml rejects removal", delegate { XmlDocument d = new XmlDocument(); d.LoadXml(CulturalChronicleXmlCodec.Write(Sample(3))); XmlNode n = d.SelectSingleNode("/chronicle/entry[2]"); n.ParentNode.RemoveChild(n); Reject(d.OuterXml); });
            runner.Add("chronicle xml rejects reorder", delegate { XmlDocument d = new XmlDocument(); d.LoadXml(CulturalChronicleXmlCodec.Write(Sample(3))); XmlNode n = d.SelectSingleNode("/chronicle/entry[1]"); n.ParentNode.AppendChild(n); Reject(d.OuterXml); });
            runner.Add("chronicle xml rejects duplicate", delegate { XmlDocument d = new XmlDocument(); d.LoadXml(CulturalChronicleXmlCodec.Write(Sample(3))); XmlNode n = d.SelectSingleNode("/chronicle/entry[1]"); n.ParentNode.AppendChild(n.CloneNode(true)); Reject(d.OuterXml); });
        }
    }
}
