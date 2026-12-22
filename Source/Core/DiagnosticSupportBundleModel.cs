using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum DiagnosticFailureDomain
    {
        SaveMigrationRejected,
        AnomalyModConflict,
        MissingDependencyPack,
        SpentWitnessUnresolvedHold,
        RescueHandoverLocked,
        SubsystemFaultIsolated,
        XmlIntegrityMismatch
    }

    public enum DiagnosticLanguage { English, Japanese }

    // Arbitrary logs cannot be reliably scrubbed with a finite list of token formats.
    // Treat every nonempty free-text input as secret, including paths and credentials.
    public static class DiagnosticPrivacyScrubber
    {
        public const string Redacted = "[REDACTED]";
        public static string Scrub(string text)
        {
            return String.IsNullOrEmpty(text) ? String.Empty : Redacted;
        }
    }

    public sealed class DiagnosticSupportBundleModel
    {
        public DiagnosticFailureDomain Domain { get; private set; }
        public string SafeDetails { get; private set; }
        public string GuidanceEnglish { get; private set; }
        public string GuidanceJapanese { get; private set; }
        public string ReportDigest { get { return DiagnosticSupportXmlCodec.CalculateDigest(this); } }

        public DiagnosticSupportBundleModel(DiagnosticFailureDomain domain, string untrustedDetails)
        {
            string english;
            string japanese;
            GetGuidance(domain, out english, out japanese);
            Domain = domain;
            GuidanceEnglish = english;
            GuidanceJapanese = japanese;
            SafeDetails = DiagnosticPrivacyScrubber.Scrub(untrustedDetails);
        }

        public string Guidance(DiagnosticLanguage language)
        {
            switch (language)
            {
                case DiagnosticLanguage.English: return GuidanceEnglish;
                case DiagnosticLanguage.Japanese: return GuidanceJapanese;
                default: throw new ArgumentOutOfRangeException("language");
            }
        }

        private static void GetGuidance(DiagnosticFailureDomain domain, out string en, out string ja)
        {
            switch (domain)
            {
                case DiagnosticFailureDomain.SaveMigrationRejected:
                    en = "Keep a backup of the original save. Check the game and mod versions, then ask for help before trying a migration again.";
                    ja = "元のセーブをバックアップしてください。ゲームとMODのバージョンを確認し、再移行する前に相談してください。"; return;
                case DiagnosticFailureDomain.AnomalyModConflict:
                    en = "This mod does not support Anomaly. Back up the save and check the enabled DLC and mod list before trying again.";
                    ja = "このMODはAnomalyに対応していません。セーブをバックアップし、有効なDLCとMODの一覧を確認してください。"; return;
                case DiagnosticFailureDomain.MissingDependencyPack:
                    en = "Check the reported missing dependency and its load order. Install or enable it only if required, then restart the game.";
                    ja = "不足している前提MODと読み込み順を確認してください。必要な場合は導入または有効化し、ゲームを再起動してください。"; return;
                case DiagnosticFailureDomain.SpentWitnessUnresolvedHold:
                    en = "The record is still on hold. Keep the save and ask for help; do not remove or reset the record to force progress.";
                    ja = "記録は保留中です。セーブを保管して相談し、進行のために記録を削除したり初期化したりしないでください。"; return;
                case DiagnosticFailureDomain.RescueHandoverLocked:
                    en = "The rescue handover is locked. Keep the save and check the handover status before retrying or asking for help.";
                    ja = "救助の引き渡しはロックされています。セーブを保管し、再試行や相談の前に引き渡し状態を確認してください。"; return;
                case DiagnosticFailureDomain.SubsystemFaultIsolated:
                    en = "A subsystem reported a fault. Keep the save, restart the game, and share a privacy-reviewed report if the fault returns.";
                    ja = "一部の機能でエラーが発生しました。セーブを保管してゲームを再起動し、再発する場合は内容を確認したレポートを共有してください。"; return;
                case DiagnosticFailureDomain.XmlIntegrityMismatch:
                    en = "The report or XML failed an integrity check. Keep the original file and obtain a fresh copy; do not edit it to bypass the check.";
                    ja = "レポートまたはXMLの整合性確認に失敗しました。元ファイルを保管して新しいコピーを取得し、確認を回避するための編集はしないでください。"; return;
                default: throw new ArgumentOutOfRangeException("domain");
            }
        }
    }

    public static class DiagnosticSupportXmlCodec
    {
        private const int MaxXmlCharacters = 16384;

        // A digest detects corruption, not a forged report; it is not a signature.
        internal static string CalculateDigest(DiagnosticSupportBundleModel report)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Write(report, false));
            using (SHA256 hash = SHA256.Create())
            {
                byte[] digest = hash.ComputeHash(bytes);
                StringBuilder result = new StringBuilder(64);
                for (int i = 0; i < digest.Length; i++) result.Append(digest[i].ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public static string Serialize(DiagnosticSupportBundleModel report)
        {
            if (report == null) throw new ArgumentNullException("report");
            return Write(report, true);
        }

        private static string Write(DiagnosticSupportBundleModel report, bool includeDigest)
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("DiagnosticSupportReport");
                writer.WriteAttributeString("version", "1");
                writer.WriteElementString("Domain", report.Domain.ToString());
                writer.WriteElementString("SafeDetails", report.SafeDetails);
                writer.WriteElementString("GuidanceEnglish", report.GuidanceEnglish);
                writer.WriteElementString("GuidanceJapanese", report.GuidanceJapanese);
                if (includeDigest) writer.WriteElementString("ReportDigest", CalculateDigest(report));
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }

        public static DiagnosticSupportBundleModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > MaxXmlCharacters) throw new FormatException("Report is too large.");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = MaxXmlCharacters;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            doc.PreserveWhitespace = true;
            try
            {
                using (StringReader input = new StringReader(xml))
                using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
                XmlElement root = doc.DocumentElement;
                if (root == null || root.Name != "DiagnosticSupportReport" || root.ChildNodes.Count != 5) throw new FormatException("Invalid report structure.");
                string domainText = root.ChildNodes[0].InnerText;
                DiagnosticFailureDomain domain;
                if (!Enum.TryParse<DiagnosticFailureDomain>(domainText, false, out domain) || !Enum.IsDefined(typeof(DiagnosticFailureDomain), domain) || domain.ToString() != domainText) throw new FormatException("Invalid failure domain.");
                string detail = root.ChildNodes[1].InnerText;
                if (detail != String.Empty && detail != DiagnosticPrivacyScrubber.Redacted) throw new FormatException("Unsafe report details.");
                DiagnosticSupportBundleModel report = new DiagnosticSupportBundleModel(domain, detail);
                if (!String.Equals(xml, Serialize(report), StringComparison.Ordinal)) throw new FormatException("Report is not canonical or its digest does not match.");
                return report;
            }
            catch (XmlException error) { throw new FormatException("Invalid report XML.", error); }
        }
    }
}
