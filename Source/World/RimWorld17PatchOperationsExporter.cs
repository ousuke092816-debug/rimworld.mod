using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.XPath;

namespace Inheritance.World
{
    // Explicit, reviewed PawnKind mapping. It does not implement the model's
    // encounter-channel routing or replace world-generation faction selection.
    public sealed class RimWorld17FactionPatchMapping
    {
        public FactionReplacementRule Rule { get; private set; }
        public string PawnKindDefName { get; private set; }
        public string TargetFactionDefName { get; private set; }

        public RimWorld17FactionPatchMapping(FactionReplacementRule rule, string pawnKindDefName, string targetFactionDefName)
        {
            if (rule == null) throw new ArgumentNullException("rule");
            RimWorld17PatchOperationsExporter.CheckDefName(pawnKindDefName);
            RimWorld17PatchOperationsExporter.CheckDefName(targetFactionDefName);
            RimWorld17PatchOperationsExporter.CheckDefName(rule.VanillaFactionDefName);
            if (rule.Policy == ReplacementPolicy.ReplaceWithSixNations)
            {
                string[] targets = { "INH_Faction_Starmound", "INH_Faction_Irontree", "INH_Faction_Forge", "INH_Faction_Whitecrown", "INH_Faction_Tidering", "INH_Faction_Skymark" };
                string[] cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
                bool valid = false;
                for (int i = 0; i < targets.Length; i++)
                    if (targetFactionDefName == targets[i] && (rule.TargetCultureKey == "any-nation" || rule.TargetCultureKey == cultures[i])) valid = true;
                if (!valid) throw new ArgumentException("Target does not match the replacement culture.");
            }
            else if (rule.Policy != ReplacementPolicy.ReplaceWithReductionSwarm || targetFactionDefName != "INH_ReductionSwarm")
                throw new ArgumentException("This policy has no supported PawnKind faction target.");
            Rule = rule; PawnKindDefName = pawnKindDefName; TargetFactionDefName = targetFactionDefName;
        }
    }

    public static class RimWorld17PatchOperationsExporter
    {
        // FindMod compares the mod's display name, not its package ID.
        public const string WorldModName = "継承圏 — World";
        private static readonly string[] Dlcs = { "royalty", "ideology", "biotech", "odyssey" };
        private static readonly string[] DlcNames = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private sealed class Utf8Writer : StringWriter { public override Encoding Encoding { get { return new UTF8Encoding(false); } } }

        internal static void CheckDefName(string name)
        {
            if (String.IsNullOrEmpty(name) || P12Validation.Anomaly(name)) throw new ArgumentException("Invalid or excluded defName.");
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')) throw new ArgumentException("Invalid defName.");
            }
            if (name[0] >= '0' && name[0] <= '9') throw new ArgumentException("Invalid defName.");
        }

        private static int DlcIndex(string dlc)
        {
            for (int i = 0; i < Dlcs.Length; i++) if (dlc == Dlcs[i]) return i;
            throw new ArgumentException("Unsupported DLC.", "dlc");
        }

        public static ReadOnlyCollection<string> SupportedDlcs { get { return Array.AsReadOnly((string[])Dlcs.Clone()); } }

        // Null selects vanilla; the four named DLCs select their corresponding rules.
        // Each supplied mapping affects only an explicitly named PawnKindDef.
        public static string ExportFactionPatch(IEnumerable<RimWorld17FactionPatchMapping> mappings, string dlc)
        {
            if (mappings == null) throw new ArgumentNullException("mappings");
            int dlcIndex = dlc == null ? -1 : DlcIndex(dlc);
            List<RimWorld17FactionPatchMapping> selected = new List<RimWorld17FactionPatchMapping>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (RimWorld17FactionPatchMapping mapping in mappings)
            {
                if (mapping == null) throw new ArgumentException("Null mapping.", "mappings");
                if (!seen.Add(mapping.PawnKindDefName)) throw new ArgumentException("Duplicate PawnKind mapping.", "mappings");
                if (mapping.Rule.RequiresDlc == dlc) selected.Add(mapping);
            }
            selected.Sort(delegate(RimWorld17FactionPatchMapping a, RimWorld17FactionPatchMapping b) { return StringComparer.Ordinal.Compare(a.PawnKindDefName, b.PawnKindDefName); });
            return WritePatch(delegate(XmlWriter w)
            {
                foreach (RimWorld17FactionPatchMapping mapping in selected)
                {
                    StartFind(w, "Operation", WorldModName);
                    if (dlcIndex >= 0) StartFind(w, "match", DlcNames[dlcIndex]);
                    string branch = "match";
                    StartConditional(w, branch, "Defs/FactionDef[defName='" + mapping.TargetFactionDefName + "']");
                    string path = "Defs/PawnKindDef[defName='" + mapping.PawnKindDefName + "']/defaultFactionDef[.='" + mapping.Rule.VanillaFactionDefName + "']";
                    StartConditional(w, "match", path);
                    StartOperation(w, "match", "PatchOperationReplace");
                    w.WriteElementString("xpath", path);
                    w.WriteStartElement("value"); w.WriteElementString("defaultFactionDef", mapping.TargetFactionDefName); w.WriteEndElement();
                    w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
                    if (dlcIndex >= 0) w.WriteEndElement();
                    w.WriteEndElement();
                }
            });
        }

        public static string ExportMainTabPatch()
        {
            return WritePatch(delegate(XmlWriter w)
            {
                StartFind(w, "Operation", WorldModName);
                StartConditional(w, "match", "Defs/MainButtonDef[defName='INH_SphereDashboard']");
                StartOperation(w, "nomatch", "PatchOperationAdd");
                w.WriteElementString("xpath", "Defs"); w.WriteStartElement("value"); w.WriteStartElement("MainButtonDef");
                w.WriteElementString("defName", "INH_SphereDashboard"); w.WriteElementString("label", "Inheritance");
                w.WriteElementString("description", "Review your allegiance, city growth, diplomacy and swarm alerts.");
                w.WriteElementString("tabWindowClass", "Inheritance.World.RimWorld17MainTabBridge");
                w.WriteElementString("order", "95"); w.WriteElementString("validWithoutMap", "true");
                w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement(); w.WriteEndElement();
            });
        }

        private static string WritePatch(Action<XmlWriter> write)
        {
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter w = XmlWriter.Create(output, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, NewLineChars = "\n", NewLineHandling = NewLineHandling.Replace }))
                { w.WriteStartDocument(); w.WriteStartElement("Patch"); write(w); w.WriteEndElement(); w.WriteEndDocument(); }
                string xml = output.ToString(); ValidateXml(xml); return xml;
            }
        }
        private static void StartOperation(XmlWriter w, string element, string type) { w.WriteStartElement(element); w.WriteAttributeString("Class", type); }
        private static void StartFind(XmlWriter w, string element, string name)
        { StartOperation(w, element, "PatchOperationFindMod"); w.WriteStartElement("mods"); w.WriteElementString("li", name); w.WriteEndElement(); }
        private static void StartConditional(XmlWriter w, string element, string xpath)
        { StartOperation(w, element, "PatchOperationConditional"); w.WriteElementString("xpath", xpath); }

        // This validates the supported operation grammar and XPath syntax, not
        // the presence or meaning of Defs in a particular mod load order.
        public static void ValidateXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (P12Validation.Anomaly(xml)) throw new FormatException("Excluded content reference.");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            // XML character references are decoded by the parser; inspect their
            // resolved representation as well as the original input.
            if (P12Validation.Anomaly(doc.OuterXml)) throw new FormatException("Excluded content reference.");
            if (doc.DocumentElement == null || doc.DocumentElement.Name != "Patch" || doc.DocumentElement.HasAttributes) throw new FormatException("Expected Patch root.");
            foreach (XmlNode node in doc.DocumentElement.ChildNodes)
            {
                XmlElement op = node as XmlElement;
                if (op == null || op.Name != "Operation") throw new FormatException("Invalid patch child.");
                ValidateOperation(op);
            }
        }
        private static readonly string[] AllowedMayRequire = { "Ludeon.RimWorld.Royalty", "Ludeon.RimWorld.Ideology", "Ludeon.RimWorld.Biotech", "Ludeon.RimWorld.Odyssey" };
        private static void ValidateOperation(XmlElement operation)
        {
            if (!operation.HasAttribute("Class") || operation.Attributes.Count > 2) throw new FormatException("Invalid operation attributes.");
            if (operation.Attributes.Count == 2)
            {
                if (!operation.HasAttribute("MayRequire")) throw new FormatException("Invalid operation attributes.");
                string req = operation.GetAttribute("MayRequire");
                if (Array.IndexOf(AllowedMayRequire, req) < 0) throw new FormatException("Unsupported MayRequire attribute.");
            }
            string type = operation.GetAttribute("Class");
            bool find = type == "PatchOperationFindMod", conditional = type == "PatchOperationConditional";
            bool change = type == "PatchOperationAdd" || type == "PatchOperationReplace";
            if (!find && !conditional && !change) throw new FormatException("Unsupported operation.");
            Dictionary<string, XmlElement> children = new Dictionary<string, XmlElement>(StringComparer.Ordinal);
            foreach (XmlNode node in operation.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child == null || children.ContainsKey(child.Name)) throw new FormatException("Invalid operation child.");
                children.Add(child.Name, child);
            }
            if (find)
            {
                if (!children.ContainsKey("mods") || children.Count < 2 || children.Count > 3) throw new FormatException("Invalid FindMod.");
                XmlElement mods = children["mods"];
                if (mods.HasAttributes || mods.ChildNodes.Count != 1 || mods.FirstChild.Name != "li" || ((XmlElement)mods.FirstChild).HasAttributes || mods.FirstChild.ChildNodes.Count != 1 || mods.FirstChild.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid mod name.");
                string n = mods.InnerText;
                if (n != WorldModName && Array.IndexOf(DlcNames, n) < 0) throw new FormatException("Unsupported mod name.");
            }
            else
            {
                if (!children.ContainsKey("xpath")) throw new FormatException("Missing XPath.");
                XmlElement path = children["xpath"];
                if (path.HasAttributes || path.ChildNodes.Count != 1 || path.FirstChild.NodeType != XmlNodeType.Text || String.IsNullOrWhiteSpace(path.InnerText)) throw new FormatException("Invalid XPath.");
                try { XmlDocument test = new XmlDocument(); test.LoadXml("<Defs/>"); test.SelectNodes(path.InnerText); }
                catch (XPathException e) { throw new FormatException("Invalid XPath.", e); }
            }
            if (change)
            {
                if (children.Count != 2 || !children.ContainsKey("value") || children["value"].HasAttributes || children["value"].ChildNodes.Count == 0) throw new FormatException("Invalid value.");
                foreach (XmlNode n in children["value"].ChildNodes) if (!(n is XmlElement)) throw new FormatException("Invalid value child.");
                return;
            }
            if (!find && (children.Count < 2 || children.Count > 3)) throw new FormatException("Invalid conditional.");
            bool hasBranch = false;
            foreach (KeyValuePair<string, XmlElement> child in children)
            {
                if (child.Key == "match" || child.Key == "nomatch") { hasBranch = true; ValidateOperation(child.Value); }
                else if (child.Key != (find ? "mods" : "xpath")) throw new FormatException("Invalid branch.");
            }
            if (!hasBranch) throw new FormatException("Missing branch.");
        }

        // SHA-256 of the exact UTF-8 bytes of the supplied, validated document.
        public static string Digest(string xml)
        {
            ValidateXml(xml);
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(xml))).Replace("-", "").ToLowerInvariant();
        }
    }
}
