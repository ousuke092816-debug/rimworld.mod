using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    [Flags]
    public enum SmokeMatrixDlc { None = 0, Royalty = 1, Ideology = 2, Biotech = 4, Odyssey = 8 }
    public enum PlayerLogVerdict { NotExecuted, Pass, Fail }

    public sealed class SmokeMatrixScenario
    {
        public string Id { get; private set; }
        public string Language { get; private set; }
        public SmokeMatrixDlc Dlcs { get; private set; }
        public string Steps { get; private set; }
        internal SmokeMatrixScenario(string id, string language, SmokeMatrixDlc dlcs, string steps)
        { Id = id; Language = language; Dlcs = dlcs; Steps = steps; }
    }

    // This is a test plan, never a record of completed native tests.
    public sealed class NativeSmokeTestScenarioMatrixModel
    {
        public const string GameVersion = "1.7.5033 rev1153";
        private static readonly ReadOnlyCollection<SmokeMatrixScenario> scenarios = CreateScenarios();
        public ReadOnlyCollection<SmokeMatrixScenario> Scenarios { get { return scenarios; } }
        private static ReadOnlyCollection<SmokeMatrixScenario> CreateScenarios()
        {
            SmokeMatrixDlc all = SmokeMatrixDlc.Royalty | SmokeMatrixDlc.Ideology | SmokeMatrixDlc.Biotech | SmokeMatrixDlc.Odyssey;
            return new List<SmokeMatrixScenario> {
                new SmokeMatrixScenario("base_en", "EN", SmokeMatrixDlc.None, "Launch"),
                new SmokeMatrixScenario("base_ja", "JA", SmokeMatrixDlc.None, "Launch"),
                new SmokeMatrixScenario("royalty", "EN", SmokeMatrixDlc.Royalty, "Launch"),
                new SmokeMatrixScenario("ideology", "EN", SmokeMatrixDlc.Ideology, "Launch"),
                new SmokeMatrixScenario("biotech", "EN", SmokeMatrixDlc.Biotech, "Launch"),
                new SmokeMatrixScenario("odyssey", "EN", SmokeMatrixDlc.Odyssey, "Launch"),
                new SmokeMatrixScenario("all_four_ja", "JA", all, "NewGame,Save,Reload,1000TickSoak"),
                new SmokeMatrixScenario("legacy_schema_9", "EN", SmokeMatrixDlc.None, "LegacySchema9SaveUpgradeLoad")
            }.AsReadOnly();
        }
    }

    public sealed class PlayerLogFinding
    {
        public int LineNumber { get; private set; }
        public string Pattern { get; private set; }
        public string Line { get; private set; }
        internal PlayerLogFinding(int lineNumber, string pattern, string line)
        { LineNumber = lineNumber; Pattern = pattern; Line = line; }
    }

    public sealed class PlayerLogVerdictResult
    {
        public PlayerLogVerdict Verdict { get; private set; }
        public ReadOnlyCollection<PlayerLogFinding> Findings { get; private set; }
        internal PlayerLogVerdictResult(PlayerLogVerdict verdict, List<PlayerLogFinding> findings)
        { Verdict = verdict; Findings = findings.AsReadOnly(); }
    }

    // Pass requires at least one RimWorld runtime marker and zero failure signatures.
    // It still does not prove full interactive scenario success without human/log review.
    public static class PlayerLogVerdictParser
    {
        private static readonly string[] patterns = {
            "XML error", "Could not resolve cross-reference", "Config error",
            "NullReferenceException", "MissingMethodException", "TypeLoadException",
            "InvalidOperationException", "Exception ticking"
        };
        private static readonly string[] markers = {
            "RimWorld ", "Initialize engine version"
        };
        public static PlayerLogVerdictResult Parse(string logText)
        {
            List<PlayerLogFinding> findings = new List<PlayerLogFinding>();
            if (String.IsNullOrWhiteSpace(logText)) return new PlayerLogVerdictResult(PlayerLogVerdict.NotExecuted, findings);
            bool hasMarker = false;
            using (StringReader reader = new StringReader(logText))
            {
                string line; int number = 0;
                while ((line = reader.ReadLine()) != null)
                {
                    number++;
                    if (!hasMarker)
                    {
                        foreach (string marker in markers)
                            if (line.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0) { hasMarker = true; break; }
                    }
                    foreach (string pattern in patterns)
                        if (line.IndexOf(pattern, StringComparison.OrdinalIgnoreCase) >= 0)
                            findings.Add(new PlayerLogFinding(number, pattern, line));
                }
            }
            if (findings.Count > 0) return new PlayerLogVerdictResult(PlayerLogVerdict.Fail, findings);
            return new PlayerLogVerdictResult(hasMarker ? PlayerLogVerdict.Pass : PlayerLogVerdict.NotExecuted, findings);
        }
    }

    // Closed-world plan codec. Parsing cannot import verdicts or arbitrary scenarios.
    public static class NativeSmokeTestScenarioMatrixXmlCodec
    {
        public static string Write(NativeSmokeTestScenarioMatrixModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("NativeSmokeTestMatrix");
                writer.WriteAttributeString("version", NativeSmokeTestScenarioMatrixModel.GameVersion);
                foreach (SmokeMatrixScenario scenario in model.Scenarios)
                {
                    writer.WriteStartElement("Scenario");
                    writer.WriteAttributeString("id", scenario.Id);
                    writer.WriteAttributeString("language", scenario.Language);
                    writer.WriteAttributeString("dlcs", ((int)scenario.Dlcs).ToString(System.Globalization.CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("steps", scenario.Steps);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        public static NativeSmokeTestScenarioMatrixModel Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.IgnoreWhitespace = true;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            NativeSmokeTestScenarioMatrixModel model = new NativeSmokeTestScenarioMatrixModel();
            XmlDocument expected = new XmlDocument();
            expected.XmlResolver = null;
            expected.LoadXml(Write(model));
            if (!SameNode(doc, expected)) throw new FormatException("Invalid or altered smoke test matrix.");
            return model;
        }

        private static bool SameNode(XmlNode actual, XmlNode expected)
        {
            if (actual.NodeType != expected.NodeType || actual.Name != expected.Name || actual.Value != expected.Value) return false;
            if (actual.Attributes != null)
            {
                if (expected.Attributes == null || actual.Attributes.Count != expected.Attributes.Count) return false;
                foreach (XmlAttribute attribute in actual.Attributes)
                {
                    XmlAttribute other = expected.Attributes[attribute.Name];
                    if (other == null || attribute.Value != other.Value) return false;
                }
            }
            if (actual.ChildNodes.Count != expected.ChildNodes.Count) return false;
            for (int i = 0; i < actual.ChildNodes.Count; i++)
                if (!SameNode(actual.ChildNodes[i], expected.ChildNodes[i])) return false;
            return true;
        }

        // SHA-256 of canonical XML encoded as UTF-8 without a BOM.
        public static string Digest(NativeSmokeTestScenarioMatrixModel model)
        {
            byte[] bytes = new UTF8Encoding(false).GetBytes(Write(model));
            using (SHA256 hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
    }
}
