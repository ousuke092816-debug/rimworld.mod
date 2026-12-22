using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum DebugActionId
    {
        DumpPreLaunchAuditSummary,
        DumpDlcAndAnomalyGuardStatus,
        DumpConservationAuditSummary,
        DumpDiagnosticsPrivacySafeReport
    }

    public enum DebugObservedState { Unknown, Inactive, Active }

    // Only fixed, non-identifying facts can enter the log; no save objects or callbacks.
    public sealed class DebugActionSnapshot
    {
        public DebugObservedState Royalty { get; private set; }
        public DebugObservedState Ideology { get; private set; }
        public DebugObservedState Biotech { get; private set; }
        public DebugObservedState Odyssey { get; private set; }
        public DebugObservedState ExcludedDlc { get; private set; }

        public DebugActionSnapshot(DebugObservedState royalty, DebugObservedState ideology,
            DebugObservedState biotech, DebugObservedState odyssey, DebugObservedState excludedDlc)
        {
            Validate(royalty); Validate(ideology); Validate(biotech); Validate(odyssey); Validate(excludedDlc);
            Royalty = royalty; Ideology = ideology; Biotech = biotech; Odyssey = odyssey; ExcludedDlc = excludedDlc;
        }

        private static void Validate(DebugObservedState state)
        {
            if (!Enum.IsDefined(typeof(DebugObservedState), state)) throw new ArgumentOutOfRangeException("state");
        }

        public static DebugActionSnapshot Unknown()
        {
            return new DebugActionSnapshot(DebugObservedState.Unknown, DebugObservedState.Unknown,
                DebugObservedState.Unknown, DebugObservedState.Unknown, DebugObservedState.Unknown);
        }
    }

    public sealed class DebugActionDefinition
    {
        public DebugActionId Id { get; private set; }
        public bool ReadOnly { get { return true; } }
        internal DebugActionDefinition(DebugActionId id) { Id = id; }
    }

    public static class DeveloperDebugActionRegistry
    {
        private static readonly ReadOnlyCollection<DebugActionDefinition> definitions =
            new List<DebugActionDefinition> {
                new DebugActionDefinition(DebugActionId.DumpPreLaunchAuditSummary),
                new DebugActionDefinition(DebugActionId.DumpDlcAndAnomalyGuardStatus),
                new DebugActionDefinition(DebugActionId.DumpConservationAuditSummary),
                new DebugActionDefinition(DebugActionId.DumpDiagnosticsPrivacySafeReport)
            }.AsReadOnly();

        public static ReadOnlyCollection<DebugActionDefinition> Actions { get { return definitions; } }

        internal static void Validate(DebugActionId id)
        {
            if (!Enum.IsDefined(typeof(DebugActionId), id)) throw new ArgumentOutOfRangeException("id");
        }

        internal static string Describe(DebugActionId id, DebugActionSnapshot snapshot)
        {
            Validate(id);
            switch (id)
            {
                case DebugActionId.DumpPreLaunchAuditSummary:
                    return "Pre-launch audit: unavailable; no audit was run.";
                case DebugActionId.DumpConservationAuditSummary:
                    return "Conservation audit: unavailable; no audit was run.";
                case DebugActionId.DumpDlcAndAnomalyGuardStatus:
                    return "Observed DLC: Royalty=" + snapshot.Royalty + ", Ideology=" + snapshot.Ideology +
                        ", Biotech=" + snapshot.Biotech + ", Odyssey=" + snapshot.Odyssey +
                        "; Anomaly=" + snapshot.ExcludedDlc + " (unsupported; guard status not verified).";
                case DebugActionId.DumpDiagnosticsPrivacySafeReport:
                    return "Privacy-safe diagnostics: no save data, paths, identifiers or raw logs collected; audits unavailable.";
                default: throw new ArgumentOutOfRangeException("id");
            }
        }
    }

    public sealed class DebugActionLogEntry
    {
        public int Sequence { get; private set; }
        public DebugActionId Action { get; private set; }
        public DebugActionSnapshot Snapshot { get; private set; }
        public string Summary { get; private set; }
        public string PreviousDigest { get; private set; }
        public string Digest { get; private set; }

        internal DebugActionLogEntry(int sequence, DebugActionId action, DebugActionSnapshot snapshot, string previousDigest)
        {
            Sequence = sequence; Action = action; Snapshot = snapshot; PreviousDigest = previousDigest;
            Summary = DeveloperDebugActionRegistry.Describe(action, snapshot);
            Digest = DebugActionContractXmlCodec.HashEntry(this);
        }
    }

    public sealed class DebugActionExecutionLog
    {
        public const int MaximumEntries = 1024;
        internal const string InitialDigest = "0000000000000000000000000000000000000000000000000000000000000000";
        private readonly List<DebugActionLogEntry> entries = new List<DebugActionLogEntry>();
        private readonly ReadOnlyCollection<DebugActionLogEntry> view;

        public DebugActionExecutionLog() { view = entries.AsReadOnly(); }
        public ReadOnlyCollection<DebugActionLogEntry> Entries { get { return view; } }
        public string Digest { get { return entries.Count == 0 ? InitialDigest : entries[entries.Count - 1].Digest; } }

        public DebugActionLogEntry Execute(DebugActionId action, DebugActionSnapshot snapshot)
        {
            DeveloperDebugActionRegistry.Validate(action);
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            if (entries.Count >= MaximumEntries) throw new InvalidOperationException("Debug action log is full.");
            DebugActionLogEntry entry = new DebugActionLogEntry(entries.Count + 1, action, snapshot, Digest);
            entries.Add(entry);
            return entry;
        }
    }

    public static class DebugActionContractXmlCodec
    {
        private const int MaxXmlCharacters = 1048576;

        internal static string HashEntry(DebugActionLogEntry entry)
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                writer.Write("Inheritance.DebugAction.v1"); writer.Write(entry.Sequence); writer.Write(entry.Action.ToString());
                writer.Write(entry.Snapshot.Royalty.ToString()); writer.Write(entry.Snapshot.Ideology.ToString());
                writer.Write(entry.Snapshot.Biotech.ToString()); writer.Write(entry.Snapshot.Odyssey.ToString());
                writer.Write(entry.Snapshot.ExcludedDlc.ToString()); writer.Write(entry.Summary); writer.Write(entry.PreviousDigest);
                writer.Flush();
                using (SHA256 sha = SHA256.Create())
                    return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }

        public static string Serialize(DebugActionExecutionLog log)
        {
            if (log == null) throw new ArgumentNullException("log");
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None };
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("DebugActionLog"); writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("digest", log.Digest);
                foreach (DebugActionLogEntry entry in log.Entries)
                {
                    writer.WriteStartElement("Entry");
                    writer.WriteAttributeString("sequence", entry.Sequence.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("action", entry.Action.ToString());
                    writer.WriteAttributeString("royalty", entry.Snapshot.Royalty.ToString());
                    writer.WriteAttributeString("ideology", entry.Snapshot.Ideology.ToString());
                    writer.WriteAttributeString("biotech", entry.Snapshot.Biotech.ToString());
                    writer.WriteAttributeString("odyssey", entry.Snapshot.Odyssey.ToString());
                    writer.WriteAttributeString("excludedDlc", entry.Snapshot.ExcludedDlc.ToString());
                    writer.WriteAttributeString("previous", entry.PreviousDigest); writer.WriteAttributeString("digest", entry.Digest);
                    writer.WriteString(entry.Summary); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        private static T ParseEnum<T>(string value) where T : struct
        {
            T result;
            if (!Enum.TryParse<T>(value, false, out result) || !Enum.IsDefined(typeof(T), result) || result.ToString() != value)
                throw new FormatException("Invalid debug action value.");
            return result;
        }

        public static DebugActionExecutionLog Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > MaxXmlCharacters) throw new FormatException("Debug action log is too large.");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxXmlCharacters };
            XmlDocument doc = new XmlDocument { XmlResolver = null, PreserveWhitespace = true };
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "DebugActionLog") throw new FormatException("Invalid debug action log.");
            DebugActionExecutionLog log = new DebugActionExecutionLog();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "Entry" || log.Entries.Count >= DebugActionExecutionLog.MaximumEntries)
                    throw new FormatException("Invalid debug action entry.");
                DebugActionId action = ParseEnum<DebugActionId>(element.GetAttribute("action"));
                DebugActionSnapshot snapshot = new DebugActionSnapshot(
                    ParseEnum<DebugObservedState>(element.GetAttribute("royalty")), ParseEnum<DebugObservedState>(element.GetAttribute("ideology")),
                    ParseEnum<DebugObservedState>(element.GetAttribute("biotech")), ParseEnum<DebugObservedState>(element.GetAttribute("odyssey")),
                    ParseEnum<DebugObservedState>(element.GetAttribute("excludedDlc")));
                log.Execute(action, snapshot);
            }
            // Canonical replay checks every field, ordering, chain link and digest; hashes are not signatures.
            if (!String.Equals(xml, Serialize(log), StringComparison.Ordinal)) throw new FormatException("Debug action log integrity mismatch.");
            return log;
        }
    }
}
