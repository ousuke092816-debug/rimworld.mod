using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class SteamWorkshopPublishingPackTests
    {
        private static string ReplaceFirst(string text, string oldValue, string newValue)
        {
            int index = text.IndexOf(oldValue, StringComparison.Ordinal);
            if (index < 0) throw new Exception("Missing fixture: " + oldValue);
            return text.Substring(0, index) + newValue + text.Substring(index + oldValue.Length);
        }

        private static string Hash(string value)
        {
            byte[] bytes;
            using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
            StringBuilder result = new StringBuilder();
            foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return result.ToString();
        }

        private static string Resign(string xml, string originalHash)
        {
            string attribute = " sha256=\"" + originalHash + "\"";
            string payload = ReplaceFirst(xml, attribute, "");
            return ReplaceFirst(xml, attribute, " sha256=\"" + Hash(payload) + "\"");
        }

        public static void Register(TestSuiteRunner runner)
        {
            ReadOnlyCollection<WorkshopReleaseSpec> specs = SteamWorkshopPublishingPackModel.CreateStandard();
            string[] names = { "Core", "World", "Colony" };
            string[] ids = { "inheritance.core", "inheritance.world", "inheritance.colony" };
            string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
            runner.Add("126B exactly three unique packages", delegate {
                PureAssert.AreEqual(3, specs.Count);
                HashSet<string> unique = new HashSet<string>(StringComparer.Ordinal);
                foreach (WorkshopReleaseSpec spec in specs) PureAssert.IsTrue(unique.Add(spec.PackageId));
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<WorkshopReleaseSpec>)specs).Clear(); });
            });
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                WorkshopReleaseSpec spec = specs[index];
                string xml = WorkshopReleaseXmlCodec.Write(spec);
                string digest = WorkshopReleaseXmlCodec.Sha256(spec);
                runner.Add("126B identity versions preview " + names[index], delegate {
                    PureAssert.AreEqual(names[index], spec.ModuleName);
                    PureAssert.AreEqual(ids[index], spec.PackageId);
                    PureAssert.AreEqual("1.7", spec.SupportedVersion);
                    PureAssert.AreEqual("1.7.5033 rev1153", spec.TargetGameVersion);
                    PureAssert.AreEqual("0.4.17", spec.ModVersion);
                    PureAssert.AreEqual(640, spec.PreviewWidth);
                    PureAssert.AreEqual(360, spec.PreviewHeight);
                    PureAssert.IsTrue(spec.AnomalyExcluded);
                    PureAssert.IsFalse(spec.AnomalyRequired);
                });
                runner.Add("126B dependencies and load order " + names[index], delegate {
                    PureAssert.AreEqual(index == 0 ? 0 : 1, spec.RequiredDependencies.Count);
                    if (index != 0) PureAssert.AreEqual("inheritance.core", spec.RequiredDependencies[0]);
                    PureAssert.AreEqual(index == 0 ? 5 : 6, spec.LoadAfter.Count);
                    PureAssert.AreEqual("ludeon.rimworld", spec.LoadAfter[0]);
                    if (index != 0) PureAssert.AreEqual("inheritance.core", spec.LoadAfter[5]);
                    PureAssert.IsFalse(spec.LoadAfter.Contains("ludeon.rimworld.anomaly"));
                    PureAssert.IsFalse(spec.LoadAfter.Contains("inheritance.world"));
                    PureAssert.IsFalse(spec.LoadAfter.Contains("inheritance.colony"));
                    PureAssert.Throws<NotSupportedException>(delegate { ((IList<string>)spec.LoadAfter).Clear(); });
                    PureAssert.Throws<NotSupportedException>(delegate { ((IList<string>)spec.RequiredDependencies).Clear(); });
                });
                for (int j = 0; j < dlcs.Length; j++)
                {
                    int d = j;
                    runner.Add("126B DLC identity " + names[index] + " " + dlcs[d], delegate {
                        PureAssert.AreEqual(4, spec.OptionalDlcCompatibility.Count);
                        WorkshopDlcCompatibility entry = spec.OptionalDlcCompatibility[d];
                        PureAssert.AreEqual(dlcs[d], entry.Name);
                        PureAssert.AreEqual("ludeon.rimworld." + dlcs[d].ToLowerInvariant(), entry.PackageId);
                        PureAssert.AreEqual(entry.PackageId, spec.LoadAfter[d + 1]);
                        PureAssert.IsFalse(entry.Required);
                        PureAssert.IsFalse(entry.InGameVerified);
                    });
                    runner.Add("126B XML DLC " + names[index] + " " + dlcs[d], delegate {
                        XmlDocument document = new XmlDocument(); document.LoadXml(xml);
                        XmlElement entry = (XmlElement)document.SelectSingleNode("/WorkshopRelease/OptionalDlcCompatibility/Dlc[@name='" + dlcs[d] + "']");
                        PureAssert.IsNotNull(entry);
                        PureAssert.AreEqual("ludeon.rimworld." + dlcs[d].ToLowerInvariant(), entry.GetAttribute("packageId"));
                        PureAssert.AreEqual("false", entry.GetAttribute("required"));
                        PureAssert.AreEqual("false", entry.GetAttribute("inGameVerified"));
                    });
                }
                foreach (WorkshopLanguage value in new WorkshopLanguage[] { WorkshopLanguage.English, WorkshopLanguage.Japanese })
                {
                    WorkshopLanguage language = value;
                    string description = SteamWorkshopPublishingPackModel.RenderDescription(spec, language);
                    runner.Add("126B render " + names[index] + " " + language, delegate {
                        PureAssert.IsTrue(SteamWorkshopPublishingPackModel.HasBalancedTags(description));
                        PureAssert.IsTrue(SteamWorkshopPublishingPackModel.ValidateDescription(spec, language, description));
                        PureAssert.AreEqual(description, SteamWorkshopPublishingPackModel.RenderDescription(spec, language));
                        PureAssert.IsTrue(description.Contains(spec.PackageId));
                        PureAssert.IsTrue(description.Contains("1.7.5033 rev1153"));
                        PureAssert.IsTrue(description.Contains("0.4.17"));
                        foreach (string dlc in dlcs) PureAssert.IsTrue(description.Contains(dlc));
                        PureAssert.IsTrue(description.Contains(language == WorkshopLanguage.Japanese ? "継承圏" : "Inheritance Sphere"));
                        PureAssert.IsTrue(description.Contains(language == WorkshopLanguage.Japanese ? "Anomaly は対象外であり、必須ではありません。" : "Anomaly is excluded and is not required."));
                        PureAssert.IsTrue(description.Contains(language == WorkshopLanguage.Japanese ? "未検証" : "have not been verified"));
                    });
                    string[] changes = { description + " ", description.Replace("0.4.17", "0.4.18"), description.Replace("Anomaly", "Royalty"), description.Replace("[b]", "[i]"), "", "[b]fake[/b]" };
                    for (int c = 0; c < changes.Length; c++)
                    {
                        int change = c;
                        runner.Add("126B reject description edit " + names[index] + " " + language + " " + c, delegate {
                            PureAssert.IsFalse(SteamWorkshopPublishingPackModel.ValidateDescription(spec, language, changes[change]));
                        });
                    }
                    runner.Add("126B reject wrong language " + names[index] + " " + language, delegate {
                        WorkshopLanguage other = language == WorkshopLanguage.English ? WorkshopLanguage.Japanese : WorkshopLanguage.English;
                        PureAssert.IsFalse(SteamWorkshopPublishingPackModel.ValidateDescription(spec, other, description));
                        PureAssert.IsFalse(SteamWorkshopPublishingPackModel.ValidateDescription(spec, language, null));
                    });
                }
                runner.Add("126B XML round trip and independent digest " + names[index], delegate {
                    PureAssert.AreEqual(xml, WorkshopReleaseXmlCodec.Write(spec));
                    PureAssert.AreEqual(spec.PackageId, WorkshopReleaseXmlCodec.Read(xml).PackageId);
                    PureAssert.AreEqual(xml, WorkshopReleaseXmlCodec.Write(WorkshopReleaseXmlCodec.Read(xml)));
                    PureAssert.AreEqual(64, digest.Length);
                    PureAssert.AreEqual(digest, Hash(ReplaceFirst(xml, " sha256=\"" + digest + "\"", "")));
                    XmlDocument doc = new XmlDocument(); doc.LoadXml(xml);
                    PureAssert.AreEqual(digest, doc.DocumentElement.GetAttribute("sha256"));
                    PureAssert.AreEqual("Anomaly", ((XmlElement)doc.SelectSingleNode("/WorkshopRelease/ExcludedDlc")).GetAttribute("name"));
                    PureAssert.AreEqual("false", ((XmlElement)doc.SelectSingleNode("/WorkshopRelease/ExcludedDlc")).GetAttribute("required"));
                    PureAssert.AreEqual(SteamWorkshopPublishingPackModel.RenderDescription(spec, WorkshopLanguage.English), doc.SelectSingleNode("/WorkshopRelease/DescriptionEn").InnerText);
                    PureAssert.AreEqual(SteamWorkshopPublishingPackModel.RenderDescription(spec, WorkshopLanguage.Japanese), doc.SelectSingleNode("/WorkshopRelease/DescriptionJa").InnerText);
                });
                string[] before = { "schema=\"1\"", "<Module>" + spec.ModuleName + "</Module>", "<SupportedVersion>1.7</SupportedVersion>", "<TargetGameVersion>1.7.5033 rev1153</TargetGameVersion>", "<ModVersion>0.4.17</ModVersion>", "name=\"Anomaly\"", "width=\"640\"", "height=\"360\"", "name=\"Royalty\"", "inGameVerified=\"false\"", "<DescriptionEn>", "<DescriptionJa>", "<LoadAfter>", "<RequiredDependencies", "<OptionalDlcCompatibility>" };
                string[] after = { "schema=\"2\"", "<Module>Other</Module>", "<SupportedVersion>1.6</SupportedVersion>", "<TargetGameVersion>1.7.5036 rev31</TargetGameVersion>", "<ModVersion>0.4.18</ModVersion>", "name=\"Other\"", "width=\"641\"", "height=\"361\"", "name=\"Other\"", "inGameVerified=\"true\"", "<DescriptionEn>extra", "<DescriptionJa>extra", "<LoadAfter><PackageId>other</PackageId>", "<RequiredDependencies extra=\"x\"", "<OptionalDlcCompatibility><Dlc name=\"Other\" />" };
                for (int t = 0; t < before.Length; t++)
                {
                    int mutation = t;
                    runner.Add("126B XML field tamper " + names[index] + " " + t, delegate {
                        string altered = ReplaceFirst(xml, before[mutation], after[mutation]);
                        PureAssert.Throws<FormatException>(delegate { WorkshopReleaseXmlCodec.Read(altered); });
                        PureAssert.Throws<FormatException>(delegate { WorkshopReleaseXmlCodec.Read(Resign(altered, digest)); });
                    });
                }
                runner.Add("126B XML rejects noncanonical formatting " + names[index], delegate {
                    PureAssert.Throws<FormatException>(delegate { WorkshopReleaseXmlCodec.Read(" " + xml); });
                    PureAssert.Throws<FormatException>(delegate { WorkshopReleaseXmlCodec.Read(xml + " "); });
                    PureAssert.Throws<FormatException>(delegate { WorkshopReleaseXmlCodec.Read("<?xml version=\"1.0\"?>" + xml); });
                    PureAssert.Throws<FormatException>(delegate { WorkshopReleaseXmlCodec.Read(ReplaceFirst(xml, "<Module>", "<!--comment--><Module>")); });
                });
                runner.Add("126B XML rejects digest and package tamper " + names[index], delegate {
                    PureAssert.Throws<FormatException>(delegate { WorkshopReleaseXmlCodec.Read(ReplaceFirst(xml, digest, new string('z', 64))); });
                    PureAssert.Throws<FormatException>(delegate { WorkshopReleaseXmlCodec.Read(ReplaceFirst(xml, "packageId=\"" + spec.PackageId + "\"", "packageId=\"unknown\"")); });
                    PureAssert.Throws<XmlException>(delegate { WorkshopReleaseXmlCodec.Read("<!DOCTYPE WorkshopRelease [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + xml); });
                });
            }
            string[] valid = { "", "plain", "[b]bold[/b]", "[h1]title[/h1]", "[list][*]one[/list]", "[list][*]one[*]two[/list]", "[b][h1]nested[/h1][/b]", "[list][*][b]bold[/b][/list]", "[list][*][list][*]nested[/list][/list]", "[b][/b]" };
            string[] invalid = { "]", "[", "[b", "[b]", "[/b]", "[b][/h1]", "[b][h1][/b][/h1]", "[list][/list]", "[*]outside", "[b][*]outside[/b]", "[url]x[/url]", "[B]x[/B]", "[]", "[list][*]x", "[list][b][*]x[/b][/list]", "[list][*]x[/list]]", "[[b]]", "[b attr=x]x[/b]", "[list][*][list][/list][/list]", "[list][*]x[/list][*]" };
            for (int i = 0; i < valid.Length; i++)
            {
                int n = i;
                runner.Add("126B BBCode valid " + n, delegate { PureAssert.IsTrue(SteamWorkshopPublishingPackModel.HasBalancedTags(valid[n])); });
            }
            for (int i = 0; i < invalid.Length; i++)
            {
                int n = i;
                runner.Add("126B BBCode invalid " + n, delegate { PureAssert.IsFalse(SteamWorkshopPublishingPackModel.HasBalancedTags(invalid[n])); });
            }
            runner.Add("126B null and invalid inputs", delegate {
                PureAssert.IsFalse(SteamWorkshopPublishingPackModel.HasBalancedTags(null));
                PureAssert.Throws<ArgumentNullException>(delegate { SteamWorkshopPublishingPackModel.RenderDescription(null, WorkshopLanguage.English); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { SteamWorkshopPublishingPackModel.RenderDescription(specs[0], (WorkshopLanguage)99); });
                PureAssert.Throws<ArgumentNullException>(delegate { WorkshopReleaseXmlCodec.Write(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { WorkshopReleaseXmlCodec.Sha256(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { WorkshopReleaseXmlCodec.Read(null); });
                PureAssert.Throws<XmlException>(delegate { WorkshopReleaseXmlCodec.Read("<WorkshopRelease>"); });
                PureAssert.Throws<FormatException>(delegate { WorkshopReleaseXmlCodec.Read("<Unknown />"); });
            });
            runner.Add("126B culture independent serialization", delegate {
                CultureInfo previous = System.Threading.Thread.CurrentThread.CurrentCulture;
                try {
                    string original = WorkshopReleaseXmlCodec.Write(specs[0]);
                    System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
                    PureAssert.AreEqual(original, WorkshopReleaseXmlCodec.Write(SteamWorkshopPublishingPackModel.CreateStandard()[0]));
                } finally { System.Threading.Thread.CurrentThread.CurrentCulture = previous; }
            });
        }
    }
}
