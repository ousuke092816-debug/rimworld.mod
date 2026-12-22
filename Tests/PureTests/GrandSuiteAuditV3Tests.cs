using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class GrandSuiteAuditV3Tests
    {
        private static bool HasPrefix(IEnumerable<string> values, string prefix)
        {
            foreach (string value in values)
                if (value.StartsWith(prefix, StringComparison.Ordinal)) return true;
            return false;
        }

        public static void Register(TestSuiteRunner runner)
        {
            GrandSuiteAuditV3Report sample = new GrandSuiteAuditV3Report(
                new List<string> { "z=last", "a=<&\"", "middle=entry" },
                new List<string> { GrandSuiteAuditV3.CoverageLimit, GrandSuiteAuditV3.NativeLimit, "fixture" });
            string xml = GrandSuiteAuditV3XmlCodec.Serialize(sample);
            string digest = sample.GrandMasterDigest;
            runner.Add("99b/sample-fail-closed", delegate { PureAssert.IsFalse(sample.OfflinePassed); PureAssert.IsFalse(sample.NativeInGameVerified); });
            runner.Add("99b/sorted-evidence", delegate { PureAssert.AreEqual("a=<&\"", sample.Evidence[0]); PureAssert.AreEqual("z=last", sample.Evidence[2]); });
            runner.Add("99b/sorted-violations", delegate { for (int i = 1; i < sample.Violations.Count; i++) PureAssert.IsTrue(StringComparer.Ordinal.Compare(sample.Violations[i - 1], sample.Violations[i]) <= 0); });
            runner.Add("99b/roundtrip", delegate { PureAssert.AreEqual(xml, GrandSuiteAuditV3XmlCodec.Serialize(GrandSuiteAuditV3XmlCodec.Deserialize(xml))); });
            runner.Add("99b/hash-utf8-body", delegate {
                string body = xml.Substring(xml.IndexOf('>') + 1); body = body.Substring(0, body.Length - "</report>".Length);
                using (SHA256 sha = SHA256.Create()) PureAssert.AreEqual(BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(body))).Replace("-", "").ToLowerInvariant(), digest);
            });
            runner.Add("99b/null-serialize", delegate { PureAssert.Throws<ArgumentNullException>(delegate { GrandSuiteAuditV3XmlCodec.Serialize(null); }); });
            runner.Add("99b/null-deserialize", delegate { PureAssert.Throws<ArgumentNullException>(delegate { GrandSuiteAuditV3XmlCodec.Deserialize(null); }); });
            runner.Add("99b/dtd-rejected", delegate { PureAssert.Throws<XmlException>(delegate { GrandSuiteAuditV3XmlCodec.Deserialize("<!DOCTYPE report [<!ENTITY x SYSTEM 'file:///test'>]>" + xml); }); });
            runner.Add("99b/missing-body", delegate { PureAssert.Throws<FormatException>(delegate { GrandSuiteAuditV3XmlCodec.Deserialize("<report />"); }); });
            runner.Add("99b/missing-coverage", delegate {
                GrandSuiteAuditV3Report x = new GrandSuiteAuditV3Report(new List<string>(), new List<string> { GrandSuiteAuditV3.NativeLimit });
                PureAssert.Throws<FormatException>(delegate { GrandSuiteAuditV3XmlCodec.Deserialize(GrandSuiteAuditV3XmlCodec.Serialize(x)); });
            });
            runner.Add("99b/missing-native-limit", delegate {
                GrandSuiteAuditV3Report x = new GrandSuiteAuditV3Report(new List<string>(), new List<string> { GrandSuiteAuditV3.CoverageLimit });
                PureAssert.Throws<FormatException>(delegate { GrandSuiteAuditV3XmlCodec.Deserialize(GrandSuiteAuditV3XmlCodec.Serialize(x)); });
            });
            string[] mutations = {
                xml.Replace("nativeVerified=\"false\"", "nativeVerified=\"true\""),
                xml.Replace("offlinePassed=\"false\"", "offlinePassed=\"true\""),
                xml.Replace("version=\"1\"", "version=\"2\""),
                xml.Replace("<report digest=", "<report extra=\"x\" digest="),
                xml.Replace("<grandSuite ", "<grandSuite extra=\"x\" "),
                xml.Replace("<evidence>", "<evidence extra=\"x\">"),
                xml.Replace("<evidence>", "<evidence><!--comment-->"),
                xml.Replace("<evidence>", "<evidence><item />"),
                xml.Replace("<evidence>", "<evidence><item attr=\"x\">x</item>"),
                xml.Replace("<evidence>", "<evidence><item><nested /></item>"),
                xml.Replace("<evidence>", "<evidence><other>x</other>"),
                xml.Replace("<evidence>", "<evidence> "),
                xml.Replace("<violations>", "<violations><item />"),
                xml.Replace("middle=entry", "middle=altered"),
                xml + " ",
                "<?xml version=\"1.0\"?>" + xml
            };
            for (int i = 0; i < mutations.Length; i++) {
                int index = i; string altered = mutations[i];
                runner.Add("99b/noncanonical-" + index, delegate { PureAssert.Throws<FormatException>(delegate { GrandSuiteAuditV3XmlCodec.Deserialize(altered); }); });
            }
            for (int i = 0; i < digest.Length; i++) {
                int index = i;
                runner.Add("99b/digest-tamper-" + index, delegate {
                    char replacement = digest[index] == '0' ? '1' : '0';
                    string changed = digest.Substring(0, index) + replacement + digest.Substring(index + 1);
                    PureAssert.Throws<FormatException>(delegate { GrandSuiteAuditV3XmlCodec.Deserialize(xml.Replace(digest, changed)); });
                });
            }
            for (int i = 0; i < 16; i++) {
                int index = i;
                runner.Add("99b/item-tamper-" + index, delegate {
                    string marker = "unique-" + index.ToString("D2");
                    GrandSuiteAuditV3Report x = new GrandSuiteAuditV3Report(new List<string> { marker }, new List<string> { GrandSuiteAuditV3.CoverageLimit, GrandSuiteAuditV3.NativeLimit });
                    string encoded = GrandSuiteAuditV3XmlCodec.Serialize(x);
                    PureAssert.Throws<FormatException>(delegate { GrandSuiteAuditV3XmlCodec.Deserialize(encoded.Replace(marker, marker + "x")); });
                });
            }
            runner.Add("99b/default-audit", delegate {
                GrandSuiteAuditV3Report report = GrandSuiteAuditV3.EvaluateAll();
                PureAssert.IsFalse(report.OfflinePassed); PureAssert.IsFalse(report.NativeInGameVerified);
                PureAssert.IsTrue(HasPrefix(report.Violations, "DLC observations are synthetic"));
                PureAssert.IsTrue(HasPrefix(report.Violations, "Asset documents and mounted inventory"));
                foreach (string gate in new string[] { "release-v2=", "four-dlc-matrix=", "art-tale=", "quests=", "swarm-research=", "release-docs=" }) PureAssert.IsTrue(HasPrefix(report.Evidence, gate));
                string encoded = GrandSuiteAuditV3XmlCodec.Serialize(report);
                PureAssert.AreEqual(encoded, GrandSuiteAuditV3XmlCodec.Serialize(GrandSuiteAuditV3XmlCodec.Deserialize(encoded)));
            });
        }
    }
}
