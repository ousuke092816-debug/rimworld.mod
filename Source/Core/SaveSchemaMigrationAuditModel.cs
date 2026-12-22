using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Logical audit inventory, not the native save XML format. Adapters must establish
    // node presence and counts independently; an absent node is never an empty node.
    public sealed class SaveSchemaDescriptor
    {
        public int CoreVersion { get; set; }
        public int ColonyVersion { get; set; }
        public int WorldVersion { get; set; }
        public string RimWorldVersion { get; set; }
        public List<string> ActiveModPackageIds { get; set; }
        public long EntityCounter { get; set; }
        public long OperationCounter { get; set; }
        public long ProofCounter { get; set; }
        public Dictionary<string, int> KnownTables { get; set; }
        public string HeaderDigest { get; set; }
        public SaveSchemaDescriptor()
        {
            RimWorldVersion = String.Empty; HeaderDigest = String.Empty;
            ActiveModPackageIds = new List<string>();
            KnownTables = new Dictionary<string, int>(StringComparer.Ordinal);
        }
        public string ComputeHeaderDigest() { return SaveMigrationFormat.Hash(SaveMigrationFormat.Descriptor(this, false)); }
    }

    public enum MigrationDecisionKind
    {
        AcceptedNoChange, AcceptedCleanUpgrade, RejectedSilentDowngrade,
        RejectedForwardContamination, RejectedAnomalyPresent, RejectedCounterRegression,
        RejectedUnsupportedVersion, RejectedMissingRequiredTable, RejectedTamperedDigest
    }

    public sealed class SaveMigrationAuditReceipt
    {
        public MigrationDecisionKind Decision { get; internal set; }
        public SaveSchemaDescriptor SourceSchema { get; internal set; }
        public SaveSchemaDescriptor TargetSchema { get; internal set; }
        public List<string> AddedEmptyTables { get; internal set; }
        public List<string> MigrationSteps { get; internal set; }
        public bool PreservedCountersVerified { get; internal set; }
        public List<string> Violations { get; internal set; }
        public string ReceiptDigest { get; internal set; }
    }

    public sealed class SaveSchemaMigrationAuditor
    {
        // These are model-level table names, not claims that Core10 or module v2
        // already exist in the native product. All names are case-sensitive.
        private static readonly string[] Names = { "entities", "reservations", "operations", "pawnCustody", "rationDebits", "supplyIntents", "supplyTransfers", "deliveryProofs", "colonyState", "colonyV2", "worldState", "worldV2" };
        private static int Introduced(string name, SaveSchemaDescriptor d)
        {
            switch (name)
            {
                case "entities": case "reservations": case "operations": case "pawnCustody": case "rationDebits": return 1;
                case "supplyIntents": return d.CoreVersion >= 8 ? 1 : 0;
                case "supplyTransfers": return d.CoreVersion >= 9 ? 1 : 0;
                case "deliveryProofs": return d.CoreVersion >= 10 ? 1 : 0;
                case "colonyState": case "worldState": return 1;
                case "colonyV2": return d.ColonyVersion >= 2 ? 1 : 0;
                case "worldV2": return d.WorldVersion >= 2 ? 1 : 0;
                default: return -1;
            }
        }
        private static SaveSchemaDescriptor Copy(SaveSchemaDescriptor s)
        {
            var d = new SaveSchemaDescriptor { CoreVersion = s.CoreVersion, ColonyVersion = s.ColonyVersion, WorldVersion = s.WorldVersion,
                RimWorldVersion = s.RimWorldVersion, EntityCounter = s.EntityCounter, OperationCounter = s.OperationCounter,
                ProofCounter = s.ProofCounter, HeaderDigest = s.HeaderDigest };
            d.ActiveModPackageIds = new List<string>(s.ActiveModPackageIds);
            d.KnownTables = new Dictionary<string, int>(s.KnownTables, StringComparer.Ordinal);
            return d;
        }
        public SaveMigrationAuditReceipt EvaluateMigration(SaveSchemaDescriptor source, int targetCoreVersion, int targetColonyVersion, int targetWorldVersion)
        {
            if (source == null) throw new ArgumentNullException("source");
            if (source.ActiveModPackageIds == null || source.KnownTables == null || source.RimWorldVersion == null || source.HeaderDigest == null)
                throw new ArgumentException("Descriptor fields must be present.", "source");
            foreach (string id in source.ActiveModPackageIds) if (String.IsNullOrWhiteSpace(id)) throw new ArgumentException("Invalid mod package ID.", "source");
            foreach (KeyValuePair<string, int> p in source.KnownTables) if (String.IsNullOrWhiteSpace(p.Key)) throw new ArgumentException("Invalid table name.", "source");
            var r = new SaveMigrationAuditReceipt { SourceSchema = Copy(source), TargetSchema = Copy(source),
                AddedEmptyTables = new List<string>(), MigrationSteps = new List<string>(), Violations = new List<string>() };
            r.TargetSchema.CoreVersion = targetCoreVersion; r.TargetSchema.ColonyVersion = targetColonyVersion; r.TargetSchema.WorldVersion = targetWorldVersion;
            if (source.CoreVersion < 7 || source.CoreVersion > 10 || targetCoreVersion < 7 || targetCoreVersion > 10 ||
                source.ColonyVersion < 1 || source.ColonyVersion > 2 || targetColonyVersion < 1 || targetColonyVersion > 2 ||
                source.WorldVersion < 1 || source.WorldVersion > 2 || targetWorldVersion < 1 || targetWorldVersion > 2 || String.IsNullOrWhiteSpace(source.RimWorldVersion))
                return Reject(r, MigrationDecisionKind.RejectedUnsupportedVersion, "Unsupported or missing schema/version.");
            foreach (string id in source.ActiveModPackageIds)
                if (String.Equals(id.Trim(), "ludeon.rimworld.anomaly", StringComparison.OrdinalIgnoreCase))
                    return Reject(r, MigrationDecisionKind.RejectedAnomalyPresent, "Anomaly is active.");
            if (!String.Equals(source.HeaderDigest, source.ComputeHeaderDigest(), StringComparison.Ordinal))
                return Reject(r, MigrationDecisionKind.RejectedTamperedDigest, "Header digest mismatch.");
            if (targetCoreVersion < source.CoreVersion || targetColonyVersion < source.ColonyVersion || targetWorldVersion < source.WorldVersion)
                return Reject(r, MigrationDecisionKind.RejectedSilentDowngrade, "Schema downgrade is forbidden.");
            if (source.EntityCounter < 0 || source.OperationCounter < 0 || source.ProofCounter < 0)
                return Reject(r, MigrationDecisionKind.RejectedCounterRegression, "Negative counter.");
            var ordered = new List<string>(source.KnownTables.Keys); ordered.Sort(StringComparer.Ordinal);
            foreach (string name in ordered)
            {
                int state = Introduced(name, source), count = source.KnownTables[name];
                if (state < 0 || count < 0) return Reject(r, MigrationDecisionKind.RejectedUnsupportedVersion, "Unknown table or invalid row count: " + name);
                if (state == 0 && count != 0) return Reject(r, MigrationDecisionKind.RejectedForwardContamination, "Newer table contains rows: " + name);
            }
            foreach (string name in Names)
                if (Introduced(name, source) == 1 && !source.KnownTables.ContainsKey(name))
                    return Reject(r, MigrationDecisionKind.RejectedMissingRequiredTable, "Required table missing: " + name);
            if (source.EntityCounter < source.KnownTables["entities"] || source.OperationCounter < source.KnownTables["operations"] ||
                (source.KnownTables.ContainsKey("deliveryProofs") && source.ProofCounter < source.KnownTables["deliveryProofs"]))
                return Reject(r, MigrationDecisionKind.RejectedCounterRegression, "Counter is below its table row count.");
            for (int version = source.CoreVersion + 1; version <= targetCoreVersion; version++)
            {
                string name = version == 8 ? "supplyIntents" : version == 9 ? "supplyTransfers" : "deliveryProofs";
                AddTable(r, name); r.MigrationSteps.Add("Core " + (version - 1).ToString(CultureInfo.InvariantCulture) + "->" + version.ToString(CultureInfo.InvariantCulture) + ": ensure empty " + name);
            }
            if (targetColonyVersion > source.ColonyVersion) { AddTable(r, "colonyV2"); r.MigrationSteps.Add("Colony 1->2: ensure empty colonyV2"); }
            if (targetWorldVersion > source.WorldVersion) { AddTable(r, "worldV2"); r.MigrationSteps.Add("World 1->2: ensure empty worldV2"); }
            r.TargetSchema.HeaderDigest = r.TargetSchema.ComputeHeaderDigest();
            r.PreservedCountersVerified = true;
            r.Decision = r.MigrationSteps.Count == 0 ? MigrationDecisionKind.AcceptedNoChange : MigrationDecisionKind.AcceptedCleanUpgrade;
            return Finish(r);
        }
        private static void AddTable(SaveMigrationAuditReceipt r, string name)
        {
            if (!r.TargetSchema.KnownTables.ContainsKey(name)) { r.TargetSchema.KnownTables.Add(name, 0); r.AddedEmptyTables.Add(name); }
        }
        private static SaveMigrationAuditReceipt Reject(SaveMigrationAuditReceipt r, MigrationDecisionKind kind, string reason)
        { r.Decision = kind; r.Violations.Add(reason); return Finish(r); }
        private static SaveMigrationAuditReceipt Finish(SaveMigrationAuditReceipt r)
        { r.ReceiptDigest = SaveMigrationFormat.Hash(SaveMigrationFormat.Receipt(r, false)); return r; }
    }

    internal static class SaveMigrationFormat
    {
        internal static string Hash(string text)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text)); var b = new StringBuilder(64);
                foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        private static XmlWriter Writer(StringBuilder b)
        { return XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None }); }
        private static void Attr(XmlWriter w, string key, object value) { w.WriteAttributeString(key, Convert.ToString(value, CultureInfo.InvariantCulture)); }
        internal static string Descriptor(SaveSchemaDescriptor d, bool digest)
        { var b = new StringBuilder(); using (XmlWriter w = Writer(b)) WriteDescriptor(w, "schema", d, digest); return b.ToString(); }
        private static void WriteDescriptor(XmlWriter w, string name, SaveSchemaDescriptor d, bool digest)
        {
            w.WriteStartElement(name); Attr(w, "core", d.CoreVersion); Attr(w, "colony", d.ColonyVersion); Attr(w, "world", d.WorldVersion);
            Attr(w, "game", d.RimWorldVersion); Attr(w, "entityCounter", d.EntityCounter); Attr(w, "operationCounter", d.OperationCounter); Attr(w, "proofCounter", d.ProofCounter);
            if (digest) Attr(w, "headerDigest", d.HeaderDigest);
            w.WriteStartElement("mods"); foreach (string id in d.ActiveModPackageIds) { w.WriteStartElement("mod"); Attr(w, "id", id); w.WriteEndElement(); } w.WriteEndElement();
            w.WriteStartElement("tables"); var keys = new List<string>(d.KnownTables.Keys); keys.Sort(StringComparer.Ordinal);
            foreach (string key in keys) { w.WriteStartElement("table"); Attr(w, "name", key); Attr(w, "count", d.KnownTables[key]); w.WriteEndElement(); }
            w.WriteEndElement(); w.WriteEndElement();
        }
        internal static string Receipt(SaveMigrationAuditReceipt r, bool digest)
        {
            var b = new StringBuilder(); using (XmlWriter w = Writer(b))
            {
                w.WriteStartElement("migrationReceipt"); Attr(w, "format", 1); Attr(w, "decision", r.Decision.ToString()); Attr(w, "preservedCountersVerified", r.PreservedCountersVerified ? "true" : "false");
                if (digest) Attr(w, "digest", r.ReceiptDigest);
                WriteDescriptor(w, "source", r.SourceSchema, true); WriteDescriptor(w, "target", r.TargetSchema, true);
                WriteList(w, "added", r.AddedEmptyTables); WriteList(w, "steps", r.MigrationSteps); WriteList(w, "violations", r.Violations); w.WriteEndElement();
            } return b.ToString();
        }
        private static void WriteList(XmlWriter w, string name, List<string> values)
        { w.WriteStartElement(name); foreach (string v in values) { w.WriteStartElement("item"); Attr(w, "value", v); w.WriteEndElement(); } w.WriteEndElement(); }
        internal static SaveSchemaDescriptor ReadDescriptor(XmlElement e)
        {
            var d = new SaveSchemaDescriptor { CoreVersion = Int32.Parse(e.GetAttribute("core"), CultureInfo.InvariantCulture), ColonyVersion = Int32.Parse(e.GetAttribute("colony"), CultureInfo.InvariantCulture),
                WorldVersion = Int32.Parse(e.GetAttribute("world"), CultureInfo.InvariantCulture), RimWorldVersion = e.GetAttribute("game"),
                EntityCounter = Int64.Parse(e.GetAttribute("entityCounter"), CultureInfo.InvariantCulture), OperationCounter = Int64.Parse(e.GetAttribute("operationCounter"), CultureInfo.InvariantCulture),
                ProofCounter = Int64.Parse(e.GetAttribute("proofCounter"), CultureInfo.InvariantCulture), HeaderDigest = e.GetAttribute("headerDigest") };
            XmlElement mods = e["mods"], tables = e["tables"]; if (mods == null || tables == null) throw new FormatException("Missing inventory.");
            foreach (XmlNode n in mods.ChildNodes) { XmlElement x = n as XmlElement; if (x == null || x.Name != "mod") throw new FormatException("Invalid mod."); d.ActiveModPackageIds.Add(x.GetAttribute("id")); }
            foreach (XmlNode n in tables.ChildNodes) { XmlElement x = n as XmlElement; if (x == null || x.Name != "table") throw new FormatException("Invalid table."); d.KnownTables.Add(x.GetAttribute("name"), Int32.Parse(x.GetAttribute("count"), CultureInfo.InvariantCulture)); }
            return d;
        }
    }

    public static class SaveMigrationReceiptXmlCodec
    {
        public static string ExportXml(SaveMigrationAuditReceipt receipt)
        {
            if (receipt == null || receipt.SourceSchema == null || receipt.TargetSchema == null) throw new ArgumentException("Invalid receipt.", "receipt");
            var expected = new SaveSchemaMigrationAuditor().EvaluateMigration(receipt.SourceSchema, receipt.TargetSchema.CoreVersion, receipt.TargetSchema.ColonyVersion, receipt.TargetSchema.WorldVersion);
            string xml = SaveMigrationFormat.Receipt(receipt, true);
            if (!String.Equals(xml, SaveMigrationFormat.Receipt(expected, true), StringComparison.Ordinal)) throw new InvalidOperationException("Receipt does not match the audited migration.");
            return xml;
        }
        public static SaveMigrationAuditReceipt ImportXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4000000 };
            var doc = new XmlDocument(); doc.XmlResolver = null;
            using (var reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "migrationReceipt" || root["source"] == null || root["target"] == null) throw new FormatException("Invalid receipt root.");
            SaveSchemaDescriptor source = SaveMigrationFormat.ReadDescriptor(root["source"]), target = SaveMigrationFormat.ReadDescriptor(root["target"]);
            SaveMigrationAuditReceipt receipt = new SaveSchemaMigrationAuditor().EvaluateMigration(source, target.CoreVersion, target.ColonyVersion, target.WorldVersion);
            if (!String.Equals(xml, SaveMigrationFormat.Receipt(receipt, true), StringComparison.Ordinal)) throw new FormatException("Receipt is noncanonical, invalid, or tampered.");
            return receipt;
        }
    }
}
