using System;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class DiagnosticSupportBundleTests
    {
        private static readonly DiagnosticFailureDomain[] Domains = {
            DiagnosticFailureDomain.SaveMigrationRejected,
            DiagnosticFailureDomain.AnomalyModConflict,
            DiagnosticFailureDomain.MissingDependencyPack,
            DiagnosticFailureDomain.SpentWitnessUnresolvedHold,
            DiagnosticFailureDomain.RescueHandoverLocked,
            DiagnosticFailureDomain.SubsystemFaultIsolated,
            DiagnosticFailureDomain.XmlIntegrityMismatch
        };
        private static readonly string[] EnglishClues = {
            "backup", "does not support", "load order", "do not remove",
            "handover", "restart", "integrity"
        };
        private static readonly string[] JapaneseClues = {
            "バックアップ", "対応していません", "読み込み順", "削除したり初期化したりしない",
            "引き渡し", "再起動", "整合性"
        };
        private static readonly string[][] EnglishRecovery = {
            new string[] { "original save", "versions", "ask for help", "migration" },
            new string[] { "Back up the save", "enabled DLC", "mod list" },
            new string[] { "missing dependency", "load order", "enable", "restart" },
            new string[] { "on hold", "Keep the save", "ask for help", "do not remove or reset" },
            new string[] { "locked", "Keep the save", "handover status", "retrying" },
            new string[] { "subsystem", "Keep the save", "restart", "privacy-reviewed report" },
            new string[] { "integrity", "original file", "fresh copy", "do not edit" }
        };
        private static readonly string[][] JapaneseRecovery = {
            new string[] { "元のセーブ", "バージョン", "相談", "再移行" },
            new string[] { "セーブをバックアップ", "有効なDLC", "MODの一覧" },
            new string[] { "不足している前提MOD", "読み込み順", "有効化", "再起動" },
            new string[] { "保留中", "セーブを保管", "相談", "削除したり初期化したりしない" },
            new string[] { "ロック", "セーブを保管", "引き渡し状態", "再試行" },
            new string[] { "一部の機能", "セーブを保管", "再起動", "内容を確認したレポート" },
            new string[] { "整合性", "元ファイル", "新しいコピー", "編集はしない" }
        };
        private static readonly string[] Secrets = {
            @"C:\Users\Ousuk\AppData\LocalLow\Ludeon Studios\RimWorld\Player.log",
            @"C:\Users\Ousuk\Documents\RimWorld\Saves\nested\colony.rws",
            @"D:\SteamLibrary\steamapps\common\RimWorld\Mods\file.xml",
            "C:/Users/Ousuk/AppData/LocalLow/RimWorld/Player.log",
            "c:/users/ousuk/a/b/c/nested.xml", "C:\\Users\\Ousuk\\folder with spaces\\save.rws",
            @"\\server\share\Users\Ousuk\private.txt", "/home/ousuk/.config/game/log.txt",
            "token=abc123SECRET", "Authorization: Bearer abc.def.ghi", "password: hunter2",
            "api_key=sk-secret-value", "access_token: xyz", "refresh_token=private",
            "user@example.com", "Ousuk", "private colonist name", " ", "\n", "\t",
            "prefix C:/Users/Ousuk/saves/a.rws suffix", "token=one&token=two",
            "秘密のトークン", "🔑", "<secret>&\"'", "\0", "line one\nline two",
            "C:/Users/Ousuk/a/C:/Users/Ousuk/b", "C:\\Users/Ousuk\\nested/path",
            "https://example.invalid/?token=secret", "cookie: session=secret",
            "Bearer\tsecret", "-----BEGIN PRIVATE KEY-----", "path=%43%3A%2FUsers%2FOusuk",
            "{\"password\":\"secret\"}", "session_id: secret", new string('x', 2048)
        };
        private static long elapsedTicks;

        private static void Add(TestSuiteRunner runner, string name, Action test)
        {
            runner.Add("Diagnostic bundle " + name, delegate {
                long start = Stopwatch.GetTimestamp();
                try { test(); }
                finally { elapsedTicks += Stopwatch.GetTimestamp() - start; }
            });
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int i = 0; i < Domains.Length; i++)
            {
                int index = i;
                DiagnosticFailureDomain domain = Domains[i];
                Add(runner, "classification and bilingual guidance " + domain, delegate { CheckGuidance(index); });
                Add(runner, "stable digest " + domain, delegate { CheckDigest(domain); });
                Add(runner, "different detail privacy equivalence " + domain, delegate {
                    PureAssert.AreEqual(NewReport(domain, "secret1").ReportDigest, NewReport(domain, "secret2").ReportDigest);
                    PureAssert.AreNotEqual(NewReport(domain, "").ReportDigest, NewReport(domain, "secret").ReportDigest);
                });
                foreach (string input in new string[] { null, "", "secret", Secrets[0] })
                {
                    string detail = input;
                    Add(runner, "XML round trip " + domain + " " + (detail == null ? "null" : detail.Length.ToString(CultureInfo.InvariantCulture)),
                        delegate { RoundTrip(domain, detail); });
                }
            }
            for (int i = 0; i < Secrets.Length; i++)
            {
                string secret = Secrets[i]; int index = i;
                Add(runner, "scrub secret " + index, delegate { CheckPrivacy(secret); });
            }
            Add(runner, "null and empty scrub", delegate {
                PureAssert.AreEqual("", DiagnosticPrivacyScrubber.Scrub(null));
                PureAssert.AreEqual("", DiagnosticPrivacyScrubber.Scrub(""));
            });
            Add(runner, "invalid domain negative", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { NewReport((DiagnosticFailureDomain)(-1), ""); }); });
            Add(runner, "invalid domain above range", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { NewReport((DiagnosticFailureDomain)999, ""); }); });
            Add(runner, "invalid language negative", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { NewReport(Domains[0], "").Guidance((DiagnosticLanguage)(-1)); }); });
            Add(runner, "invalid language above range", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { NewReport(Domains[0], "").Guidance((DiagnosticLanguage)2); }); });
            Add(runner, "null serialize", delegate { PureAssert.Throws<ArgumentNullException>(delegate { DiagnosticSupportXmlCodec.Serialize(null); }); });
            Add(runner, "null deserialize", delegate { PureAssert.Throws<ArgumentNullException>(delegate { DiagnosticSupportXmlCodec.Deserialize(null); }); });
            Add(runner, "different domains have different digests", delegate {
                for (int i = 0; i < Domains.Length; i++) for (int j = i + 1; j < Domains.Length; j++)
                    PureAssert.AreNotEqual(NewReport(Domains[i], "").ReportDigest, NewReport(Domains[j], "").ReportDigest);
            });
            foreach (string culture in new string[] { "en-US", "ja-JP", "tr-TR" })
            {
                string name = culture;
                Add(runner, "culture invariant " + name, delegate { CheckCulture(name); });
            }
            string[] tampered = TamperedDocuments();
            for (int i = 0; i < tampered.Length; i++)
            {
                string xml = tampered[i]; int index = i;
                Add(runner, "reject XML tamper " + index, delegate { PureAssert.Throws<FormatException>(delegate { DiagnosticSupportXmlCodec.Deserialize(xml); }); });
            }
            runner.Add("Diagnostic bundle execution time", delegate {
                double milliseconds = elapsedTicks * 1000.0 / Stopwatch.Frequency;
                Console.WriteLine("Diagnostic bundle test actions: {0:F1} ms", milliseconds);
                PureAssert.IsTrue(milliseconds < 500.0);
            });
        }

        private static DiagnosticSupportBundleModel NewReport(DiagnosticFailureDomain domain, string details)
        { return new DiagnosticSupportBundleModel(domain, details); }

        private static void CheckGuidance(int index)
        {
            DiagnosticSupportBundleModel report = NewReport(Domains[index], "secret");
            PureAssert.AreEqual(Domains[index], report.Domain);
            PureAssert.AreEqual(report.GuidanceEnglish, report.Guidance(DiagnosticLanguage.English));
            PureAssert.AreEqual(report.GuidanceJapanese, report.Guidance(DiagnosticLanguage.Japanese));
            PureAssert.IsTrue(report.GuidanceEnglish.Contains(EnglishClues[index]));
            PureAssert.IsTrue(report.GuidanceJapanese.Contains(JapaneseClues[index]));
            PureAssert.AreEqual(EnglishRecovery[index].Length, JapaneseRecovery[index].Length);
            for (int i = 0; i < EnglishRecovery[index].Length; i++)
            {
                PureAssert.IsTrue(report.GuidanceEnglish.Contains(EnglishRecovery[index][i]));
                PureAssert.IsTrue(report.GuidanceJapanese.Contains(JapaneseRecovery[index][i]));
            }
            PureAssert.IsFalse(report.GuidanceEnglish.Contains("secret"));
            PureAssert.IsFalse(report.GuidanceJapanese.Contains("secret"));
        }

        private static void CheckPrivacy(string secret)
        {
            PureAssert.AreEqual(DiagnosticPrivacyScrubber.Redacted, DiagnosticPrivacyScrubber.Scrub(secret));
            DiagnosticSupportBundleModel report = NewReport(Domains[0], secret);
            PureAssert.AreEqual(DiagnosticPrivacyScrubber.Redacted, report.SafeDetails);
            string xml = DiagnosticSupportXmlCodec.Serialize(report);
            PureAssert.IsTrue(xml.Contains("[REDACTED]"));
            if (secret.Length > 1) PureAssert.IsFalse(xml.Contains(secret));
        }

        private static void RoundTrip(DiagnosticFailureDomain domain, string details)
        {
            DiagnosticSupportBundleModel original = NewReport(domain, details);
            string xml = DiagnosticSupportXmlCodec.Serialize(original);
            DiagnosticSupportBundleModel result = DiagnosticSupportXmlCodec.Deserialize(xml);
            PureAssert.AreEqual(domain, result.Domain);
            PureAssert.AreEqual(original.SafeDetails, result.SafeDetails);
            PureAssert.AreEqual(original.GuidanceEnglish, result.GuidanceEnglish);
            PureAssert.AreEqual(original.GuidanceJapanese, result.GuidanceJapanese);
            PureAssert.AreEqual(original.ReportDigest, result.ReportDigest);
            PureAssert.AreEqual(xml, DiagnosticSupportXmlCodec.Serialize(result));
        }

        private static void CheckDigest(DiagnosticFailureDomain domain)
        {
            DiagnosticSupportBundleModel report = NewReport(domain, "private");
            string xml = DiagnosticSupportXmlCodec.Serialize(report);
            string digest = report.ReportDigest;
            PureAssert.AreEqual(64, digest.Length);
            PureAssert.AreEqual(digest, NewReport(domain, "private").ReportDigest);
            string unsignedXml = xml.Replace("<ReportDigest>" + digest + "</ReportDigest>", "");
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(unsignedXml));
                StringBuilder hex = new StringBuilder();
                foreach (byte b in bytes) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                PureAssert.AreEqual(hex.ToString(), digest);
            }
        }

        private static void CheckCulture(string name)
        {
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            try
            {
                string baseline = DiagnosticSupportXmlCodec.Serialize(NewReport(Domains[0], "private"));
                Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo(name);
                string changed = DiagnosticSupportXmlCodec.Serialize(NewReport(Domains[0], "private"));
                PureAssert.AreEqual(baseline, changed);
                PureAssert.AreEqual(changed, DiagnosticSupportXmlCodec.Serialize(DiagnosticSupportXmlCodec.Deserialize(changed)));
            }
            finally { Thread.CurrentThread.CurrentCulture = previous; }
        }

        private static string[] TamperedDocuments()
        {
            DiagnosticSupportBundleModel report = NewReport(Domains[0], "secret");
            string xml = DiagnosticSupportXmlCodec.Serialize(report);
            string digest = report.ReportDigest;
            string domain = "<Domain>SaveMigrationRejected</Domain>";
            string detail = "<SafeDetails>[REDACTED]</SafeDetails>";
            string en = "<GuidanceEnglish>" + report.GuidanceEnglish + "</GuidanceEnglish>";
            string ja = "<GuidanceJapanese>" + report.GuidanceJapanese + "</GuidanceJapanese>";
            string hash = "<ReportDigest>" + digest + "</ReportDigest>";
            return new string[] {
                "", "<", "<DiagnosticSupportReport/>", xml + " ", " " + xml,
                "<?xml version=\"1.0\"?>" + xml,
                "<!DOCTYPE DiagnosticSupportReport [<!ENTITY x 'secret'>]>" + xml,
                xml.Replace("version=\"1\"", "version=\"2\""),
                xml.Replace(" version=\"1\"", ""),
                xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\""),
                xml.Replace("DiagnosticSupportReport", "OtherReport"),
                xml.Replace(domain, "<Domain>MissingDependencyPack</Domain>"),
                xml.Replace(domain, "<Domain>999</Domain>"),
                xml.Replace(domain, "<Domain>0</Domain>"),
                xml.Replace(domain, "<Domain>savemigrationrejected</Domain>"),
                xml.Replace(domain, "<Domain> SaveMigrationRejected</Domain>"),
                xml.Replace(domain, "<Domain>Unknown</Domain>"),
                xml.Replace(domain, "<Domain/>"),
                xml.Replace(detail, "<SafeDetails>secret</SafeDetails>"),
                xml.Replace(detail, "<SafeDetails></SafeDetails>"),
                xml.Replace(detail, "<SafeDetails>[REDACTED]x</SafeDetails>"),
                xml.Replace(detail, "<SafeDetails><nested>[REDACTED]</nested></SafeDetails>"),
                xml.Replace(detail, "<SafeDetails><![CDATA[[REDACTED]]]></SafeDetails>"),
                xml.Replace(en, en.Replace("backup", "delete")),
                xml.Replace(ja, ja.Replace("バックアップ", "削除")),
                xml.Replace(hash, "<ReportDigest>" + new string('0', 64) + "</ReportDigest>"),
                xml.Replace(hash, "<ReportDigest>" + digest.ToUpperInvariant() + "</ReportDigest>"),
                xml.Replace(hash, "<ReportDigest>" + digest.Substring(1) + "</ReportDigest>"),
                xml.Replace(hash, "<ReportDigest/>"),
                xml.Replace(hash, ""),
                xml.Replace(hash, hash + hash),
                xml.Replace(detail, detail + detail),
                xml.Replace(domain + detail, detail + domain),
                xml.Replace("<Domain>", "<domain>").Replace("</Domain>", "</domain>"),
                xml.Replace("<Domain>", "<Domain extra=\"x\">"),
                xml.Replace(domain, "<!--comment-->" + domain),
                xml.Replace(domain, "\n" + domain),
                xml.Replace("[REDACTED]", "&#91;REDACTED]"),
                xml.Substring(0, xml.Length - 1),
                xml + xml,
                new string('x', 16385)
            };
        }
    }
}
