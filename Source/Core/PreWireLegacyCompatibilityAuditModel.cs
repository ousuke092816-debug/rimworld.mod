using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // All observations are supplied by the caller; this model does not inspect DLLs,
    // bootstraps, game state or About.xml and cannot establish native compatibility.
    public sealed class NativeWiringObservation
    {
        private readonly HashSet<string> verified = new HashSet<string>(StringComparer.Ordinal);
        private readonly bool[,] references = new bool[3, 3];
        public bool DependencyInventoryComplete { get; set; }
        public bool CrossDllTypeLookupInventoryComplete { get; set; }
        public bool CrossDllTypeGetTypeAssumptionsPresent { get; set; }
        public void SetVerified(string id, bool value)
        {
            if (!PreWireLegacyCompatibilityAuditModel.IsRequirement(id)) throw new ArgumentException("Unknown requirement.", "id");
            if (value) verified.Add(id); else verified.Remove(id);
        }
        public bool IsVerified(string id)
        {
            if (!PreWireLegacyCompatibilityAuditModel.IsRequirement(id)) throw new ArgumentException("Unknown requirement.", "id");
            return verified.Contains(id);
        }
        public void SetReference(int from, int to, bool present)
        {
            CheckIndex(from); CheckIndex(to); references[from, to] = present;
        }
        public bool HasReference(int from, int to)
        {
            CheckIndex(from); CheckIndex(to); return references[from, to];
        }
        private static void CheckIndex(int index)
        { if (index < 0 || index > 2) throw new ArgumentOutOfRangeException("index"); }
    }

    public sealed class NativeWiringChecklistStep
    {
        public int Order { get; private set; }
        public string Id { get; private set; }
        public string Bug { get; private set; }
        public string Instruction { get; private set; }
        public bool Verified { get; private set; }
        internal NativeWiringChecklistStep(int order, string id, string bug, string instruction, bool verified)
        { Order = order; Id = id; Bug = bug; Instruction = instruction; Verified = verified; }
    }

    public sealed class NativeWiringChecklistReport
    {
        public ReadOnlyCollection<NativeWiringChecklistStep> Steps { get; private set; }
        public bool DependencyInventoryComplete { get; private set; }
        public bool DependencyGraphValid { get; private set; }
        public bool HasCycle { get; private set; }
        public bool CrossDllTypeLookupInventoryComplete { get; private set; }
        public bool CrossDllTypeGetTypeAssumptionsPresent { get; private set; }
        public bool Passed { get; private set; }
        internal NativeWiringObservation Snapshot { get; private set; }
        internal NativeWiringChecklistReport(NativeWiringObservation snapshot, List<NativeWiringChecklistStep> steps, bool graphValid, bool cycle)
        {
            Snapshot = snapshot; Steps = steps.AsReadOnly(); DependencyInventoryComplete = snapshot.DependencyInventoryComplete;
            DependencyGraphValid = graphValid; HasCycle = cycle;
            CrossDllTypeLookupInventoryComplete = snapshot.CrossDllTypeLookupInventoryComplete;
            CrossDllTypeGetTypeAssumptionsPresent = snapshot.CrossDllTypeGetTypeAssumptionsPresent;
            bool all = true; foreach (NativeWiringChecklistStep step in steps) all = all && step.Verified;
            Passed = all && graphValid && CrossDllTypeLookupInventoryComplete && !CrossDllTypeGetTypeAssumptionsPresent;
        }
    }

    public static class PreWireLegacyCompatibilityAuditModel
    {
        // Indexes represent actual compile-time references, not package load order.
        public const int Core = 0, World = 1, Colony = 2;
        private static readonly string[] ids = {
            "codec_ration", "codec_retirement", "codec_life", "codec_rescue", "codec_diplomacy", "codec_order",
            "restore_handlers", "world_projection", "colony_factory", "alert_provider", "alert_dashboard",
            "settings_read", "settings_write", "about_core", "about_world", "about_colony"
        };
        private static readonly string[] instructions = {
            "Register RationSupplyDeliveryXmlCodec.Deserialize with RegisterCodecValidator.",
            "Register SpentWitnessRetirementXmlCodec.ImportXml with RegisterCodecValidator.",
            "Register DelegatedLifeXmlCodec.Deserialize with RegisterCodecValidator.",
            "Register DelegatedRescueHandoverXmlCodec.ImportXml with RegisterCodecValidator.",
            "Supply WorldDiplomacyXmlCodec.Deserialize validator through the World boundary and register it.",
            "Complete all five registrations before any blob validation or load; initialize the binder only after its required callbacks are supplied.",
            "Set RestoreHandlers before loading; rebind WorldDaily, AiUpdate, CulturalEvent, SwarmPressure and DelegatedLife handlers to the newly restored campaign and director.",
            "Supply RimWorld17MainTabBridge.WorldProjection from current World state.",
            "Supply RimWorld17MainTabBridge.ColonyWindowFactory via a delegate; do not rely on cross-DLL type lookup.",
            "Supply the live Colony AlertProvider before InitializeAll.",
            "Supply OpenDashboard as RimWorld17MainTabBridge.Open before InitializeAll.",
            "Provide and verify the native settings read and migration bridge; the standalone settings model is not the legacy settings contract.",
            "Provide and verify the native settings write and persistence bridge, including reload behavior.",
            "Update and verify Mods/Inheritance.Core/About/About.xml for 1.7 and 0.4.17.",
            "Update and verify Mods/Inheritance.World/About/About.xml for 1.7 and 0.4.17.",
            "Update and verify Mods/Inheritance.Colony/About/About.xml for 1.7 and 0.4.17."
        };
        public static bool IsRequirement(string id) { return Array.IndexOf(ids, id) >= 0; }
        public static NativeWiringChecklistReport Audit(NativeWiringObservation input)
        {
            if (input == null) throw new ArgumentNullException("input");
            NativeWiringObservation copy = new NativeWiringObservation();
            copy.DependencyInventoryComplete = input.DependencyInventoryComplete;
            copy.CrossDllTypeLookupInventoryComplete = input.CrossDllTypeLookupInventoryComplete;
            copy.CrossDllTypeGetTypeAssumptionsPresent = input.CrossDllTypeGetTypeAssumptionsPresent;
            for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++) copy.SetReference(a, b, input.HasReference(a, b));
            List<NativeWiringChecklistStep> steps = new List<NativeWiringChecklistStep>();
            for (int i = 0; i < ids.Length; i++) {
                bool ok = input.IsVerified(ids[i]); copy.SetVerified(ids[i], ok);
                string bug = i < 6 ? "BUG-001" : i == 6 ? "BUG-002" : i < 13 ? "BUG-021" : "BUG-023";
                steps.Add(new NativeWiringChecklistStep(i + 1, ids[i], bug, instructions[i], ok));
            }
            bool[,] reach = new bool[3, 3];
            for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++) reach[a, b] = copy.HasReference(a, b);
            for (int k = 0; k < 3; k++) for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++) reach[a, b] = reach[a, b] || (reach[a, k] && reach[k, b]);
            bool cycle = reach[0, 0] || reach[1, 1] || reach[2, 2];
            bool graph = copy.DependencyInventoryComplete && !cycle && copy.HasReference(World, Core) && copy.HasReference(Colony, World)
                && !copy.HasReference(Core, World) && !copy.HasReference(Core, Colony) && !copy.HasReference(World, Colony);
            return new NativeWiringChecklistReport(copy, steps, graph, cycle);
        }
        internal static string[] Ids { get { return (string[])ids.Clone(); } }
    }

    // The digest protects the complete canonical observation, not the origin or truth of evidence.
    public static class NativeWiringChecklistXmlCodec
    {
        private static string Payload(NativeWiringObservation o)
        {
            StringBuilder b = new StringBuilder();
            b.Append(o.DependencyInventoryComplete ? '1' : '0');
            b.Append(o.CrossDllTypeLookupInventoryComplete ? '1' : '0');
            b.Append(o.CrossDllTypeGetTypeAssumptionsPresent ? '1' : '0');
            for (int a = 0; a < 3; a++) for (int c = 0; c < 3; c++) b.Append(o.HasReference(a, c) ? '1' : '0');
            foreach (string id in PreWireLegacyCompatibilityAuditModel.Ids) b.Append(o.IsVerified(id) ? '1' : '0');
            return b.ToString();
        }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes("NativeWiringChecklist/1:" + value))).Replace("-", "").ToLowerInvariant();
        }
        public static string Serialize(NativeWiringChecklistReport report)
        {
            if (report == null) throw new ArgumentNullException("report");
            string payload = Payload(report.Snapshot);
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings)) {
                w.WriteStartElement("NativeWiringChecklist"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("sha256", Hash(payload));
                w.WriteString(payload); w.WriteEndElement();
            }
            return b.ToString();
        }
        public static NativeWiringChecklistReport Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4096;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader s = new StringReader(xml)) using (XmlReader r = XmlReader.Create(s, settings)) doc.Load(r);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "NativeWiringChecklist" || root.Attributes.Count != 2 || root.GetAttribute("version") != "1" || !root.HasAttribute("sha256") || root.ChildNodes.Count != 1 || root.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid checklist XML.");
            string payload = root.InnerText; int expected = 12 + PreWireLegacyCompatibilityAuditModel.Ids.Length;
            if (payload.Length != expected) throw new FormatException("Invalid payload length.");
            foreach (char c in payload) if (c != '0' && c != '1') throw new FormatException("Invalid payload bit.");
            if (!String.Equals(root.GetAttribute("sha256"), Hash(payload), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            int n = 0; NativeWiringObservation o = new NativeWiringObservation();
            o.DependencyInventoryComplete = payload[n++] == '1'; o.CrossDllTypeLookupInventoryComplete = payload[n++] == '1'; o.CrossDllTypeGetTypeAssumptionsPresent = payload[n++] == '1';
            for (int a = 0; a < 3; a++) for (int c = 0; c < 3; c++) o.SetReference(a, c, payload[n++] == '1');
            foreach (string id in PreWireLegacyCompatibilityAuditModel.Ids) o.SetVerified(id, payload[n++] == '1');
            NativeWiringChecklistReport report = PreWireLegacyCompatibilityAuditModel.Audit(o);
            if (!String.Equals(xml, Serialize(report), StringComparison.Ordinal)) throw new FormatException("Noncanonical checklist XML.");
            return report;
        }
    }
}

