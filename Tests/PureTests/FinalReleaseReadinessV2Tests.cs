using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class FinalReleaseReadinessV2Tests
    {
        private static bool ContainsPrefix(IEnumerable<string> values, string prefix)
        {
            foreach (string value in values) if (value.StartsWith(prefix, StringComparison.Ordinal)) return true;
            return false;
        }

        public static void Register(TestSuiteRunner runner)
        {
            string patch = RimWorld17PatchOperationsExporter.ExportMainTabPatch();
            byte[] data = Encoding.UTF8.GetBytes("fixture");
            SafeModFile file = new SafeModFile("pack/file.xml", data, SafeModStagingDeployModel.Hash(data));
            SafeModStagingDeployModel stage = new SafeModStagingDeployModel(new SafeModFile[] { file }, new SafeModFile[0], new string[] { file.Path }, new string[0]);
            FinalReleaseReadinessV2Report audited = FinalReleaseReadinessV2Auditor.EvaluateCompleteSuite(new string[] { patch, "<Defs />", null }, stage);
            FinalReleaseReadinessV2Report sample = new FinalReleaseReadinessV2Report(
                new string[] { "z=2", "a=1", "escaped=<&\"" },
                new string[] { FinalReleaseReadinessV2Auditor.MissingInventory, FinalReleaseReadinessV2Auditor.MissingDistribution, "sample" });
            string xml = FinalReleaseReadinessV2XmlCodec.Serialize(sample);
            runner.Add("release-v2/audit-fails-closed", delegate { PureAssert.IsFalse(audited.OfflineReadinessPassed); PureAssert.IsFalse(audited.NativeInGameVerified); });
            runner.Add("release-v2/distribution-limitation", delegate { PureAssert.IsTrue(audited.Violations.Contains(FinalReleaseReadinessV2Auditor.MissingDistribution)); });
            runner.Add("release-v2/inventory-limitation", delegate { PureAssert.IsTrue(audited.Violations.Contains(FinalReleaseReadinessV2Auditor.MissingInventory)); });
            runner.Add("release-v2/lint-evidence", delegate { PureAssert.IsTrue(ContainsPrefix(audited.Evidence, "partial-pack-lint=")); });
            runner.Add("release-v2/lore-evidence", delegate { PureAssert.IsTrue(ContainsPrefix(audited.Evidence, "rich-lore=")); PureAssert.IsFalse(ContainsPrefix(audited.Violations, "Rich lore")); });
            runner.Add("release-v2/text-evidence", delegate { PureAssert.IsTrue(ContainsPrefix(audited.Evidence, "diplomacy-text=")); PureAssert.IsFalse(ContainsPrefix(audited.Violations, "Diplomacy")); });
            runner.Add("release-v2/main-patch", delegate { PureAssert.IsTrue(audited.Evidence.Contains("patch-main-tab=" + RimWorld17PatchOperationsExporter.Digest(patch))); });
            runner.Add("release-v2/supplied-patch", delegate { PureAssert.IsTrue(audited.Evidence.Contains("patch-supplied-00000000=" + RimWorld17PatchOperationsExporter.Digest(patch))); });
            runner.Add("release-v2/invalid-patches", delegate { PureAssert.IsTrue(ContainsPrefix(audited.Violations, "Invalid patch supplied-00000001:")); PureAssert.IsTrue(ContainsPrefix(audited.Violations, "Invalid patch supplied-00000002:")); });
            runner.Add("release-v2/staging-evidence", delegate { PureAssert.IsTrue(audited.Evidence.Contains("staging=" + stage.StateDigest)); PureAssert.IsTrue(ContainsPrefix(audited.Violations, "Staging backup")); });
            runner.Add("release-v2/roundtrip-audit", delegate { PureAssert.AreEqual(FinalReleaseReadinessV2XmlCodec.Serialize(audited), FinalReleaseReadinessV2XmlCodec.Serialize(FinalReleaseReadinessV2XmlCodec.Deserialize(FinalReleaseReadinessV2XmlCodec.Serialize(audited)))); });
            runner.Add("release-v2/roundtrip-escaping", delegate { PureAssert.AreEqual(xml, FinalReleaseReadinessV2XmlCodec.Serialize(FinalReleaseReadinessV2XmlCodec.Deserialize(xml))); });
            runner.Add("release-v2/sorted-evidence", delegate { PureAssert.AreEqual("a=1", sample.Evidence[0]); PureAssert.AreEqual("z=2", sample.Evidence[2]); });
            runner.Add("release-v2/digest-length", delegate { PureAssert.AreEqual(64, sample.ReleaseV2MasterDigest.Length); });
            runner.Add("release-v2/null-write", delegate { PureAssert.Throws<ArgumentNullException>(delegate { FinalReleaseReadinessV2XmlCodec.Serialize(null); }); });
            runner.Add("release-v2/null-read", delegate { PureAssert.Throws<ArgumentNullException>(delegate { FinalReleaseReadinessV2XmlCodec.Deserialize(null); }); });
            runner.Add("release-v2/dtd", delegate { PureAssert.Throws<XmlException>(delegate { FinalReleaseReadinessV2XmlCodec.Deserialize("<!DOCTYPE report [<!ENTITY x 'x'>]>" + xml); }); });
            runner.Add("release-v2/missing-body", delegate { PureAssert.Throws<FormatException>(delegate { FinalReleaseReadinessV2XmlCodec.Deserialize("<report />"); }); });
            runner.Add("release-v2/native-claim", delegate { PureAssert.Throws<FormatException>(delegate { FinalReleaseReadinessV2XmlCodec.Deserialize(xml.Replace("nativeVerified=\"false\"", "nativeVerified=\"true\"")); }); });
            runner.Add("release-v2/offline-claim", delegate { PureAssert.Throws<FormatException>(delegate { FinalReleaseReadinessV2XmlCodec.Deserialize(xml.Replace("offlinePassed=\"false\"", "offlinePassed=\"true\"")); }); });
            runner.Add("release-v2/missing-distribution", delegate { string bad = FinalReleaseReadinessV2XmlCodec.Serialize(new FinalReleaseReadinessV2Report(new string[0], new string[] { FinalReleaseReadinessV2Auditor.MissingInventory })); PureAssert.Throws<FormatException>(delegate { FinalReleaseReadinessV2XmlCodec.Deserialize(bad); }); });
            runner.Add("release-v2/missing-inventory", delegate { string bad = FinalReleaseReadinessV2XmlCodec.Serialize(new FinalReleaseReadinessV2Report(new string[0], new string[] { FinalReleaseReadinessV2Auditor.MissingDistribution })); PureAssert.Throws<FormatException>(delegate { FinalReleaseReadinessV2XmlCodec.Deserialize(bad); }); });
            string[] mutations = { "<evidence extra=\"1\">", "<evidence><unexpected />", "<evidence><item attr=\"1\">bad</item>", "<evidence><item />", "<evidence><item><nested /></item>" };
            for (int i = 0; i < mutations.Length; i++)
            {
                int index = i; string mutation = mutations[i];
                runner.Add("release-v2/invalid-section-" + index, delegate { PureAssert.Throws<FormatException>(delegate { FinalReleaseReadinessV2XmlCodec.Deserialize(xml.Replace("<evidence>", mutation)); }); });
            }
            for (int i = 0; i < 64; i++)
            {
                int index = i;
                runner.Add("release-v2/digest-byte-" + index, delegate
                {
                    string digest = sample.ReleaseV2MasterDigest;
                    char replacement = digest[index] == '0' ? '1' : '0';
                    string altered = digest.Substring(0, index) + replacement + digest.Substring(index + 1);
                    PureAssert.Throws<FormatException>(delegate { FinalReleaseReadinessV2XmlCodec.Deserialize(xml.Replace(digest, altered)); });
                });
            }
            for (int i = 0; i < 32; i++)
            {
                int index = i;
                runner.Add("release-v2/evidence-tamper-" + index, delegate
                {
                    string marker = "evidence-" + index.ToString("D2");
                    FinalReleaseReadinessV2Report item = new FinalReleaseReadinessV2Report(new string[] { marker }, sample.Violations);
                    string original = FinalReleaseReadinessV2XmlCodec.Serialize(item);
                    PureAssert.Throws<FormatException>(delegate { FinalReleaseReadinessV2XmlCodec.Deserialize(original.Replace(marker, marker + "x")); });
                });
            }
        }
    }
}
