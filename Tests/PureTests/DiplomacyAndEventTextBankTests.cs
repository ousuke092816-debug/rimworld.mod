using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class DiplomacyAndEventTextBankTests
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Routes = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark", "four-fires-one-home", "six-hands-home" };

        private static Dictionary<string, string> ReadXml(string xml)
        {
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            doc.LoadXml(xml);
            PureAssert.AreEqual("LanguageData", doc.DocumentElement.Name);
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (XmlNode node in doc.DocumentElement.ChildNodes)
                if (node.NodeType == XmlNodeType.Element) result.Add(node.Name, node.InnerText);
            return result;
        }

        private static string Hash(string english, string japanese)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                foreach (string text in new string[] { english, japanese })
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(text);
                    int size = bytes.Length;
                    stream.WriteByte((byte)(size >> 24));
                    stream.WriteByte((byte)(size >> 16));
                    stream.WriteByte((byte)(size >> 8));
                    stream.WriteByte((byte)size);
                    stream.Write(bytes, 0, size);
                }
                using (SHA256 sha = SHA256.Create())
                {
                    StringBuilder hash = new StringBuilder();
                    foreach (byte b in sha.ComputeHash(stream.ToArray())) hash.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                    return hash.ToString();
                }
            }
        }

        private static void CheckEntry(BilingualTextEntry entry, string key, bool location, bool subject, Dictionary<string, string> en, Dictionary<string, string> ja)
        {
            PureAssert.AreEqual(key, entry.Key);
            PureAssert.IsFalse(String.IsNullOrWhiteSpace(entry.English));
            PureAssert.IsFalse(String.IsNullOrWhiteSpace(entry.Japanese));
            PureAssert.AreEqual(entry.English, en[key]);
            PureAssert.AreEqual(entry.Japanese, ja[key]);
            foreach (string text in new string[] { entry.English, entry.Japanese })
            {
                PureAssert.AreEqual(location, text.Contains("{0}"));
                PureAssert.AreEqual(subject, text.Contains("{1}"));
                string formatted = String.Format(CultureInfo.InvariantCulture, text, "PLACE_SAMPLE", "SUBJECT_SAMPLE");
                PureAssert.AreEqual(location, formatted.Contains("PLACE_SAMPLE"));
                PureAssert.AreEqual(subject, formatted.Contains("SUBJECT_SAMPLE"));
                PureAssert.IsFalse(formatted.Contains("{0}"));
                PureAssert.IsFalse(formatted.Contains("{1}"));
            }
        }

        private static string Mutate(string xml, string key, int mode)
        {
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            doc.LoadXml(xml);
            XmlNode node = doc.DocumentElement.SelectSingleNode(key);
            PureAssert.IsNotNull(node);
            if (mode == 0) node.ParentNode.RemoveChild(node);
            else if (mode == 1) node.ParentNode.AppendChild(node.CloneNode(true));
            else if (mode == 2) node.InnerText = node.InnerText.Replace("{0}", "{1}");
            else if (mode == 3) node.InnerText = " ";
            else if (mode == 4) node.InnerText = node.InnerText + " {";
            else if (mode == 5) node.InnerText = node.InnerText + " Reduction Swarm";
            else if (mode == 6) node.InnerText = node.InnerText + " Anomaly";
            return doc.OuterXml;
        }

        private static void HasIssue(LocalizationAuditReport report, string code, string language, string key)
        {
            PureAssert.IsFalse(report.Passed);
            foreach (LocalizationAuditIssue issue in report.Issues)
                if (issue.Code == code && issue.Language == language && issue.Key == key && !issue.IsWarning) return;
            throw new Exception("Missing expected issue " + code + " " + language + " " + key);
        }

        public static void Register(TestSuiteRunner runner)
        {
            string enXml = DiplomacyAndEventTextBankModel.ExportKeyedXml(false);
            string jaXml = DiplomacyAndEventTextBankModel.ExportKeyedXml(true);
            Dictionary<string, string> en = ReadXml(enXml);
            Dictionary<string, string> ja = ReadXml(jaXml);
            foreach (string value in Cultures)
            {
                string culture = value;
                for (int i = 0; i < 8; i++)
                {
                    DiplomaticSituation situation = (DiplomaticSituation)i;
                    string key = "INH_Dialogue_" + culture + "_" + situation.ToString();
                    bool subject = situation == DiplomaticSituation.TradeOffer || situation == DiplomaticSituation.Warning;
                    runner.Add("Text bank dialogue " + key, delegate { CheckEntry(DiplomacyAndEventTextBankModel.Dialogue(culture, situation), key, true, subject, en, ja); });
                }
            }
            for (int i = 0; i < 8; i++)
            {
                CulturalEventCategory category = (CulturalEventCategory)i;
                foreach (bool value in new bool[] { true, false })
                {
                    bool title = value;
                    string key = "INH_Text_Event_" + category.ToString() + (title ? "_Title" : "_Body");
                    bool subject = !title && category == CulturalEventCategory.DiplomaticEnvoy;
                    runner.Add("Text bank event " + key, delegate { CheckEntry(DiplomacyAndEventTextBankModel.Event(category, title), key, !title, subject, en, ja); });
                }
            }
            foreach (string value in Routes)
            {
                string route = value;
                foreach (bool valueTitle in new bool[] { true, false })
                {
                    bool title = valueTitle;
                    string key = "INH_Text_Start_" + route.Replace('-', '_') + (title ? "_Title" : "_Body");
                    runner.Add("Text bank start " + key, delegate { CheckEntry(DiplomacyAndEventTextBankModel.Start(route, title), key, !title, false, en, ja); });
                }
            }
            for (int i = 0; i < 4; i++)
            {
                CampaignVictoryPath path = (CampaignVictoryPath)i;
                foreach (bool value in new bool[] { true, false })
                {
                    bool title = value;
                    string key = "INH_Text_Victory_" + path.ToString() + (title ? "_Title" : "_Body");
                    runner.Add("Text bank victory " + key, delegate { CheckEntry(DiplomacyAndEventTextBankModel.Victory(path, title), key, !title, false, en, ja); });
                }
            }
            runner.Add("Text bank complete sorted unique exports", delegate {
                PureAssert.AreEqual(88, DiplomacyAndEventTextBankModel.Entries.Count);
                PureAssert.AreEqual(88, en.Count); PureAssert.AreEqual(88, ja.Count);
                string previous = null;
                foreach (BilingualTextEntry entry in DiplomacyAndEventTextBankModel.Entries)
                {
                    if (previous != null) PureAssert.IsTrue(StringComparer.Ordinal.Compare(previous, entry.Key) < 0);
                    PureAssert.AreEqual(entry.English, en[entry.Key]); PureAssert.AreEqual(entry.Japanese, ja[entry.Key]);
                    previous = entry.Key;
                }
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<BilingualTextEntry>)DiplomacyAndEventTextBankModel.Entries).Clear(); });
            });
            runner.Add("Text bank audit has no errors or warnings", delegate {
                LocalizationAuditReport audit = DiplomacyAndEventTextBankModel.Audit();
                PureAssert.IsTrue(audit.Passed); PureAssert.AreEqual(0, audit.Issues.Count);
                PureAssert.AreEqual(0, LocalizationGlossaryAndParityAuditor.Audit(enXml, jaXml).Issues.Count);
            });
            runner.Add("Text bank SHA256 independent and deterministic", delegate {
                string expected = Hash(enXml, jaXml);
                PureAssert.AreEqual(64, expected.Length);
                PureAssert.AreEqual("1ee3957fdbef45b3f5a698867230b0479ebf102b50e9f98c72f0656f4f2d1400", expected);
                for (int i = 0; i < 3; i++) PureAssert.AreEqual(expected, DiplomacyAndEventTextBankModel.Digest());
                PureAssert.AreNotEqual(expected, Hash(jaXml, enXml));
                PureAssert.AreNotEqual(expected, Hash(enXml + " ", jaXml));
                PureAssert.AreNotEqual(expected, Hash(enXml, jaXml + " "));
            });
            string sampleKey = "INH_Dialogue_starmound_Greeting";
            runner.Add("Text bank tamper missing Japanese key", delegate { HasIssue(LocalizationGlossaryAndParityAuditor.Audit(enXml, Mutate(jaXml, sampleKey, 0)), "MissingKey", "JA", sampleKey); });
            runner.Add("Text bank tamper extra Japanese key", delegate { HasIssue(LocalizationGlossaryAndParityAuditor.Audit(Mutate(enXml, sampleKey, 0), jaXml), "ExtraKey", "JA", sampleKey); });
            runner.Add("Text bank tamper duplicate key", delegate { HasIssue(LocalizationGlossaryAndParityAuditor.Audit(Mutate(enXml, sampleKey, 1), jaXml), "DuplicateKey", "EN", sampleKey); });
            runner.Add("Text bank tamper placeholder mismatch", delegate { HasIssue(LocalizationGlossaryAndParityAuditor.Audit(enXml, Mutate(jaXml, sampleKey, 2)), "PlaceholderMismatch", "PAIR", sampleKey); });
            runner.Add("Text bank tamper empty translation", delegate { HasIssue(LocalizationGlossaryAndParityAuditor.Audit(enXml, Mutate(jaXml, sampleKey, 3)), "EmptyValue", "JA", sampleKey); });
            runner.Add("Text bank tamper malformed placeholder", delegate { HasIssue(LocalizationGlossaryAndParityAuditor.Audit(Mutate(enXml, sampleKey, 4), jaXml), "InvalidPlaceholder", "EN", sampleKey); });
            runner.Add("Text bank tamper glossary", delegate { HasIssue(LocalizationGlossaryAndParityAuditor.Audit(Mutate(enXml, sampleKey, 5), jaXml), "GlossaryMismatch", "PAIR", sampleKey); });
            runner.Add("Text bank tamper excluded DLC", delegate { HasIssue(LocalizationGlossaryAndParityAuditor.Audit(Mutate(enXml, sampleKey, 6), jaXml), "ForbiddenTerm", "EN", sampleKey); });
            runner.Add("Text bank tamper malformed XML", delegate { HasIssue(LocalizationGlossaryAndParityAuditor.Audit("<LanguageData>", jaXml), "InvalidXml", "EN", ""); });
            runner.Add("Text bank tamper DTD", delegate { HasIssue(LocalizationGlossaryAndParityAuditor.Audit("<!DOCTYPE LanguageData [<!ENTITY x 'bad'>]><LanguageData>&x;</LanguageData>", jaXml), "InvalidXml", "EN", ""); });
            runner.Add("Text bank invalid culture", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { DiplomacyAndEventTextBankModel.Dialogue(null, DiplomaticSituation.Greeting); });
                foreach (string culture in new string[] { "", "Starmound", " starmound", "unknown" }) PureAssert.Throws<ArgumentException>(delegate { DiplomacyAndEventTextBankModel.Dialogue(culture, DiplomaticSituation.Greeting); });
            });
            runner.Add("Text bank invalid route", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { DiplomacyAndEventTextBankModel.Start(null, true); });
                foreach (string route in new string[] { "", "Starmound", "four_fires_one_home", "unknown" }) PureAssert.Throws<ArgumentException>(delegate { DiplomacyAndEventTextBankModel.Start(route, false); });
            });
            runner.Add("Text bank invalid enum bounds", delegate {
                foreach (int n in new int[] { -1, 8, Int32.MinValue, Int32.MaxValue }) {
                    int invalid = n;
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { DiplomacyAndEventTextBankModel.Dialogue("forge", (DiplomaticSituation)invalid); });
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { DiplomacyAndEventTextBankModel.Event((CulturalEventCategory)invalid, false); });
                }
                foreach (int n in new int[] { -1, 4, Int32.MinValue, Int32.MaxValue }) {
                    int invalid = n;
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { DiplomacyAndEventTextBankModel.Victory((CampaignVictoryPath)invalid, true); });
                }
            });
        }
    }
}
