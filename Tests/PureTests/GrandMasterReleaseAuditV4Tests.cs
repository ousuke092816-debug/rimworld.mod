using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class GrandMasterReleaseAuditV4Tests
    {
        public static void Register(TestSuiteRunner runner)
        {
            GrandMasterReleaseAuditV4Report baseReport = GrandMasterReleaseAuditV4.EvaluateAll();
            string baseXml = GrandMasterReleaseAuditV4XmlCodec.Serialize(baseReport);

            var cleanDocs = new Dictionary<string, string>(StringComparer.Ordinal);
            cleanDocs.Add("Defs/ThingDefs/CultureItems.xml", CultureContentXmlExporter.ExportThingDefsXml(SixCultureContentCatalogue.CreateStandard60()));
            cleanDocs.Add("Defs/ResearchProjectDefs/Research.xml", ResearchAndScenarioXmlExporter.ExportResearchDefsXml());
            cleanDocs.Add("Defs/FactionDefs/Factions.xml", FactionAndIncidentXmlExporter.ExportDefsXml());

            var catalog = ArtTextureManifestBridgeModel.CreateCanonical();
            var fallbacks = new HashSet<string>(StringComparer.Ordinal);
            foreach (ArtAssetEntry e in catalog) fallbacks.Add(e.SafeVanillaFallbackTexPath);
            var customTwo = new string[] { catalog[0].TargetTexPath, catalog[1].TargetTexPath };

            var fullInputs = new GrandMasterReleaseAuditV4Inputs
            {
                XmlDocuments = cleanDocs,
                CustomTexturePaths = customTwo,
                VanillaTexturePaths = fallbacks,
                Wiring = new NativeWiringObservation()
            };
            GrandMasterReleaseAuditV4Report populated = GrandMasterReleaseAuditV4.EvaluateAll(fullInputs);
            string populatedXml = GrandMasterReleaseAuditV4XmlCodec.Serialize(populated);

            runner.Add("129B default report fails closed honestly", delegate
            {
                PureAssert.IsFalse(baseReport.OfflineGatePassed);
                PureAssert.IsFalse(baseReport.NativeSteam175033Verified);
                PureAssert.IsFalse(baseReport.AnomalyZeroVerified);
                PureAssert.IsFalse(baseReport.SaveMigrationVerified);
                PureAssert.IsTrue(baseReport.InterchangeMigrationFixturePassed);
                PureAssert.AreEqual(-1, baseReport.XmlCrossRefErrorCount);
                PureAssert.AreEqual(-1, baseReport.LocalizationParityViolations);
                PureAssert.IsTrue(baseReport.Violations.Contains(GrandMasterReleaseAuditV4.CoverageLimit));
            });

            runner.Add("129B populated report validates XML cross-ref with zero errors and counts art", delegate
            {
                PureAssert.IsFalse(populated.OfflineGatePassed);
                PureAssert.IsFalse(populated.NativeSteam175033Verified);
                PureAssert.IsFalse(populated.AnomalyZeroVerified);
                PureAssert.IsFalse(populated.SaveMigrationVerified);
                PureAssert.IsTrue(populated.InterchangeMigrationFixturePassed);
                PureAssert.AreEqual(0, populated.XmlCrossRefErrorCount);
                PureAssert.IsTrue(populated.ArtCoverageSummary.Contains("132 catalog assets"));
                PureAssert.IsTrue(populated.ArtCoverageSummary.Contains("2 custom"));
                PureAssert.IsTrue(populated.ArtCoverageSummary.Contains("130 fallback"));
                PureAssert.IsTrue(populated.ArtCoverageSummary.Contains("0 unresolved"));
            });

            runner.Add("129B invalid XML increases cross-ref error count", delegate
            {
                var badDocs = new Dictionary<string, string>(StringComparer.Ordinal);
                badDocs.Add("Defs/ThingDefs/Bad.xml", "<Defs><ThingDef ParentName=\"MissingParent\"><defName>bad-hyphen</defName></ThingDef></Defs>");
                GrandMasterReleaseAuditV4Report r = GrandMasterReleaseAuditV4.EvaluateAll(new GrandMasterReleaseAuditV4Inputs { XmlDocuments = badDocs });
                PureAssert.IsTrue(r.XmlCrossRefErrorCount >= 2);
                bool foundViolation = false;
                foreach (string v in r.Violations) if (v.StartsWith("XML cross-reference errors:", StringComparison.Ordinal)) foundViolation = true;
                PureAssert.IsTrue(foundViolation);
            });

            runner.Add("129B unresolved art inventory reports unresolved violation", delegate
            {
                GrandMasterReleaseAuditV4Report r = GrandMasterReleaseAuditV4.EvaluateAll(new GrandMasterReleaseAuditV4Inputs
                {
                    CustomTexturePaths = new string[0],
                    VanillaTexturePaths = new string[0]
                });
                PureAssert.IsTrue(r.ArtCoverageSummary.Contains("132 unresolved"));
                PureAssert.IsTrue(r.Violations.Contains("Art paths unresolved."));
            });

            runner.Add("129B null input rejected", delegate
            {
                PureAssert.Throws<ArgumentNullException>(delegate { GrandMasterReleaseAuditV4.EvaluateAll(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { GrandMasterReleaseAuditV4XmlCodec.Serialize(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { GrandMasterReleaseAuditV4XmlCodec.Deserialize(null); });
            });

            runner.Add("129B roundtrip preserves base and populated reports", delegate
            {
                GrandMasterReleaseAuditV4Report c1 = GrandMasterReleaseAuditV4XmlCodec.Deserialize(baseXml);
                PureAssert.AreEqual(baseXml, GrandMasterReleaseAuditV4XmlCodec.Serialize(c1));
                PureAssert.AreEqual(baseReport.GrandMasterV4Digest, c1.GrandMasterV4Digest);
                PureAssert.AreEqual(64, c1.GrandMasterV4Digest.Length);

                GrandMasterReleaseAuditV4Report c2 = GrandMasterReleaseAuditV4XmlCodec.Deserialize(populatedXml);
                PureAssert.AreEqual(populatedXml, GrandMasterReleaseAuditV4XmlCodec.Serialize(c2));
                PureAssert.AreEqual(populated.GrandMasterV4Digest, c2.GrandMasterV4Digest);
                PureAssert.AreEqual(0, c2.XmlCrossRefErrorCount);
            });

            runner.Add("129B deterministic repeat evaluation", delegate
            {
                GrandMasterReleaseAuditV4Report again = GrandMasterReleaseAuditV4.EvaluateAll();
                PureAssert.AreEqual(baseReport.GrandMasterV4Digest, again.GrandMasterV4Digest);
                PureAssert.AreEqual(baseXml, GrandMasterReleaseAuditV4XmlCodec.Serialize(again));
            });

            runner.Add("129B sorted evidence and violations", delegate
            {
                for (int i = 1; i < baseReport.Evidence.Count; i++)
                    PureAssert.IsTrue(StringComparer.Ordinal.Compare(baseReport.Evidence[i - 1], baseReport.Evidence[i]) <= 0);
                for (int i = 1; i < baseReport.Violations.Count; i++)
                    PureAssert.IsTrue(StringComparer.Ordinal.Compare(baseReport.Violations[i - 1], baseReport.Violations[i]) <= 0);
            });

            runner.Add("129B rejects DTD and malformed XML", delegate
            {
                PureAssert.Throws<XmlException>(delegate { GrandMasterReleaseAuditV4XmlCodec.Deserialize("<!DOCTYPE report [<!ENTITY x 'x'>]>" + baseXml); });
                PureAssert.Throws<XmlException>(delegate { GrandMasterReleaseAuditV4XmlCodec.Deserialize("<report>"); });
            });

            string[] structuralTampers = {
                "<report />",
                baseXml.Replace("nativeVerified=\"false\"", "nativeVerified=\"true\""),
                baseXml.Replace("anomalyZeroVerified=\"false\"", "anomalyZeroVerified=\"true\""),
                baseXml.Replace("offlinePassed=\"false\"", "offlinePassed=\"true\""),
                baseXml.Replace("version=\"1\"", "version=\"2\""),
                baseXml.Replace("<xmlErrors>-1</xmlErrors>", "<xmlErrors>-2</xmlErrors>"),
                baseXml.Replace("<xmlErrors>-1</xmlErrors>", "<xmlErrors>abc</xmlErrors>"),
                baseXml.Replace("<localizationViolations>-1</localizationViolations>", "<localizationViolations>-5</localizationViolations>"),
                baseXml.Replace("<balancePassed>false</balancePassed>", "<balancePassed>maybe</balancePassed>"),
                baseXml.Replace("<art>" + baseReport.ArtCoverageSummary + "</art>", "<art></art>"),
                baseXml.Replace("<evidence>", "<evidence extra=\"1\">"),
                baseXml.Replace("<violations>", "<violations extra=\"1\">"),
                baseXml.Replace("<item>", "<item attr=\"1\">"),
                " " + baseXml,
                baseXml + " ",
                baseXml.Replace(GrandMasterReleaseAuditV4.CoverageLimit, "removed")
            };
            for (int i = 0; i < structuralTampers.Length; i++)
            {
                int index = i;
                string tampered = structuralTampers[i];
                runner.Add("129B rejects structural tamper " + index, delegate
                {
                    PureAssert.Throws<FormatException>(delegate { GrandMasterReleaseAuditV4XmlCodec.Deserialize(tampered); });
                });
            }

            for (int i = 0; i < 64; i++)
            {
                int index = i;
                runner.Add("129B rejects digest bit flip " + index, delegate
                {
                    string digest = baseReport.GrandMasterV4Digest;
                    char flip = digest[index] == '0' ? '1' : '0';
                    string mutated = digest.Substring(0, index) + flip + digest.Substring(index + 1);
                    PureAssert.Throws<FormatException>(delegate { GrandMasterReleaseAuditV4XmlCodec.Deserialize(baseXml.Replace(digest, mutated)); });
                });
            }

            string[] expectedEvidencePrefixes = {
                "grand-suite-v3=",
                "art-manifest=",
                "interchange-migration-fixture=",
                "balance-simulation=",
                "pre-wire=",
                "native-smoke-plan="
            };
            for (int i = 0; i < expectedEvidencePrefixes.Length; i++)
            {
                string prefix = expectedEvidencePrefixes[i];
                runner.Add("129B base evidence includes " + prefix, delegate
                {
                    bool found = false;
                    foreach (string e in baseReport.Evidence) if (e.StartsWith(prefix, StringComparison.Ordinal)) found = true;
                    PureAssert.IsTrue(found);
                });
            }

            string[] populatedEvidencePrefixes = {
                "xml-cross-ref=",
                "art:M1-MBS=",
                "art:M1-MBE=",
                "art:M6-G02="
            };
            for (int i = 0; i < populatedEvidencePrefixes.Length; i++)
            {
                string prefix = populatedEvidencePrefixes[i];
                runner.Add("129B populated evidence includes " + prefix, delegate
                {
                    bool found = false;
                    foreach (string e in populated.Evidence) if (e.StartsWith(prefix, StringComparison.Ordinal)) found = true;
                    PureAssert.IsTrue(found);
                });
            }

            for (int i = 0; i < 6; i++)
            {
                int cultureIdx = i;
                runner.Add("129B populated art asset M" + (cultureIdx + 1) + "-A01 present", delegate
                {
                    string prefix = "art:M" + (cultureIdx + 1) + "-A01=";
                    bool found = false;
                    foreach (string e in populated.Evidence) if (e.StartsWith(prefix, StringComparison.Ordinal)) found = true;
                    PureAssert.IsTrue(found);
                });
            }
        }
    }
}
