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
    public enum SupportedDlcKind { Royalty = 0, Ideology = 1, Biotech = 2, Odyssey = 3 }

    internal static class DlcProgressionUtil
    {
        internal static string Token(string value, string name)
        {
            if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("A non-empty token is required.", name);
            foreach (char c in value) if (Char.IsWhiteSpace(c) || Char.IsControl(c)) throw new ArgumentException("Invalid token.", name);
            return value;
        }
        internal static string Required(string value, string name)
        {
            if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("A non-empty value is required.", name);
            return value;
        }
        internal static HashSet<SupportedDlcKind> Active(IEnumerable<SupportedDlcKind> values)
        {
            HashSet<SupportedDlcKind> set = new HashSet<SupportedDlcKind>();
            if (values != null) foreach (SupportedDlcKind value in values)
            {
                if (!Enum.IsDefined(typeof(SupportedDlcKind), value)) throw new ArgumentException("Unsupported DLC.", "activeDlcs");
                set.Add(value);
            }
            return set;
        }
        internal static string Hash(string scope, string id, string cause, string milestone, SupportedDlcKind dlc, string actor, long tick)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8, true))
                {
                    writer.Write(scope); writer.Write(id); writer.Write(cause); writer.Write(milestone);
                    writer.Write((int)dlc); writer.Write(actor); writer.Write(tick);
                }
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] bytes = sha.ComputeHash(stream.ToArray());
                    StringBuilder result = new StringBuilder(64);
                    foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }
    }

    public sealed class DlcMilestoneDefinition
    {
        public string Id { get; private set; }
        public SupportedDlcKind Dlc { get; private set; }
        public int StageOrder { get; private set; }
        public string PrerequisiteId { get; private set; }
        public string TitleJa { get; private set; }
        public string TitleEn { get; private set; }
        public string DescriptionJa { get; private set; }
        public string DescriptionEn { get; private set; }
        public string RewardTag { get; private set; }
        public DlcMilestoneDefinition(string id, SupportedDlcKind dlc, int stageOrder, string prerequisiteId, string titleJa, string titleEn, string descriptionJa, string descriptionEn, string rewardTag)
        {
            Id = id; Dlc = dlc; StageOrder = stageOrder; PrerequisiteId = prerequisiteId;
            TitleJa = titleJa; TitleEn = titleEn; DescriptionJa = descriptionJa; DescriptionEn = descriptionEn; RewardTag = rewardTag;
        }
    }

    public sealed class DlcCompletionRecordSnapshot
    {
        public string Id { get; private set; }
        public string Cause { get; private set; }
        public string MilestoneId { get; private set; }
        public SupportedDlcKind Dlc { get; private set; }
        public string ActorId { get; private set; }
        public long Tick { get; private set; }
        public string Digest { get; private set; }
        internal DlcCompletionRecordSnapshot(string id, string cause, string milestoneId, SupportedDlcKind dlc, string actorId, long tick, string digest)
        { Id = id; Cause = cause; MilestoneId = milestoneId; Dlc = dlc; ActorId = actorId; Tick = tick; Digest = digest; }
    }

    public sealed class DlcCompatibilityReport
    {
        public ReadOnlyCollection<SupportedDlcKind> ActiveSupportedDlcs { get; private set; }
        public bool AnomalyPresentInInput { get; private set; }
        public ReadOnlyCollection<SupportedDlcKind> MissingDlcsWithHistory { get; private set; }
        public int HistoricalRecordsPreservedCount { get; private set; }
        public ReadOnlyCollection<string> AvailableMilestoneIds { get; private set; }
        public ReadOnlyCollection<string> BlockedHistoricalMilestoneIds { get; private set; }
        internal DlcCompatibilityReport(ReadOnlyCollection<SupportedDlcKind> active, bool anomaly, List<SupportedDlcKind> missing, int count, List<string> available, List<string> blocked)
        { ActiveSupportedDlcs = active; AnomalyPresentInInput = anomaly; MissingDlcsWithHistory = missing.AsReadOnly(); HistoricalRecordsPreservedCount = count; AvailableMilestoneIds = available.AsReadOnly(); BlockedHistoricalMilestoneIds = blocked.AsReadOnly(); }
    }

    public static class InheritanceDlcMilestones
    {
        public static ReadOnlyCollection<DlcMilestoneDefinition> CreateStandard24()
        {
            string[][] ja = {
                new string[] { "使節叙任", "評議会列席", "勅命補給", "六国儀礼協定", "特使免責権", "継承圏元老院認証" },
                new string[] { "文化象徴確立", "混成寛容憲章", "六文化共同祭典", "伝承聖遺物照合", "思想対話会議", "継承圏倫理綱領" },
                new string[] { "基礎遺伝子抽出", "改良遺伝子安全移植", "混成ゼノタイプ登録", "異種間共生育児", "代謝均衡実証", "継承遺伝子庫確立" },
                new string[] { "遠隔観測航路", "長距離補給中継", "辺境探査拠点", "軌道気象解析", "遠征艦隊連絡網", "外縁継承圏接続" }
            };
            string[][] en = {
                new string[] { "Envoy Investiture", "Council Attendance", "Imperial Supply", "Six Nations Ritual Accord", "Envoy Immunity", "Inheritance Senate Recognition" },
                new string[] { "Cultural Symbol", "Mixed Tolerance Charter", "Six Cultures Festival", "Relic Verification", "Ideological Dialogue", "Inheritance Ethics Charter" },
                new string[] { "Basic Gene Extraction", "Safe Gene Implantation", "Mixed Xenotype Registry", "Interspecies Childcare", "Metabolic Balance", "Inheritance Gene Bank" },
                new string[] { "Remote Observation Route", "Long Distance Supply Relay", "Frontier Exploration Base", "Orbital Weather Analysis", "Expedition Fleet Network", "Outer Inheritance Connection" }
            };
            List<DlcMilestoneDefinition> result = new List<DlcMilestoneDefinition>();
            for (int d = 0; d < 4; d++) for (int i = 0; i < 6; i++)
            {
                string prefix = "INH_DLC_" + ((SupportedDlcKind)d).ToString() + "_";
                string id = prefix + (i + 1).ToString(CultureInfo.InvariantCulture);
                string prerequisite = i < 2 ? null : prefix + (i - 1).ToString(CultureInfo.InvariantCulture);
                result.Add(new DlcMilestoneDefinition(id, (SupportedDlcKind)d, i / 2 + 1, prerequisite, ja[d][i], en[d][i], ja[d][i] + "を達成する。", "Complete " + en[d][i] + ".", "Reward_" + ((SupportedDlcKind)d).ToString() + "_" + (i + 1).ToString(CultureInfo.InvariantCulture)));
            }
            ValidateCatalog(result); return result.AsReadOnly();
        }
        public static void ValidateCatalog(IEnumerable<DlcMilestoneDefinition> definitions)
        {
            if (definitions == null) throw new ArgumentNullException("definitions");
            Dictionary<string, DlcMilestoneDefinition> map = new Dictionary<string, DlcMilestoneDefinition>(StringComparer.Ordinal);
            foreach (DlcMilestoneDefinition d in definitions)
            {
                if (d == null) throw new ArgumentException("Null milestone.");
                DlcProgressionUtil.Token(d.Id, "Id");
                if (!d.Id.StartsWith("INH_DLC_", StringComparison.Ordinal) || d.Id.IndexOf("anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid milestone ID.");
                if (!Enum.IsDefined(typeof(SupportedDlcKind), d.Dlc) || d.StageOrder < 1 || d.StageOrder > 3) throw new ArgumentException("Invalid DLC or stage.");
                DlcProgressionUtil.Required(d.TitleJa, "TitleJa"); DlcProgressionUtil.Required(d.TitleEn, "TitleEn");
                DlcProgressionUtil.Required(d.DescriptionJa, "DescriptionJa"); DlcProgressionUtil.Required(d.DescriptionEn, "DescriptionEn"); DlcProgressionUtil.Token(d.RewardTag, "RewardTag");
                if (d.PrerequisiteId != null) DlcProgressionUtil.Token(d.PrerequisiteId, "PrerequisiteId");
                if (map.ContainsKey(d.Id)) throw new ArgumentException("Duplicate milestone ID.");
                map.Add(d.Id, d);
            }
            if (map.Count == 0) throw new ArgumentException("Empty catalog.");
            Dictionary<string, int> marks = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (DlcMilestoneDefinition d in map.Values) Visit(d, map, marks);
        }
        private static void Visit(DlcMilestoneDefinition d, Dictionary<string, DlcMilestoneDefinition> map, Dictionary<string, int> marks)
        {
            int mark;
            if (marks.TryGetValue(d.Id, out mark)) { if (mark == 1) throw new ArgumentException("Cyclic prerequisites."); return; }
            marks.Add(d.Id, 1);
            if (d.PrerequisiteId != null)
            {
                DlcMilestoneDefinition prerequisite;
                if (!map.TryGetValue(d.PrerequisiteId, out prerequisite) || prerequisite.Dlc != d.Dlc) throw new ArgumentException("Invalid prerequisite.");
                Visit(prerequisite, map, marks);
                if (prerequisite.StageOrder >= d.StageOrder) throw new ArgumentException("Prerequisite must be an earlier stage.");
            }
            marks[d.Id] = 2;
        }
        public static ReadOnlyCollection<SupportedDlcKind> ParseActiveDlcs(IEnumerable<string> packageIds, out bool anomalyPresent)
        {
            anomalyPresent = false; SortedSet<SupportedDlcKind> active = new SortedSet<SupportedDlcKind>();
            if (packageIds != null) foreach (string raw in packageIds)
            {
                if (raw == null) continue;
                string value = raw.Trim();
                if (value.StartsWith("ludeon.rimworld.", StringComparison.OrdinalIgnoreCase)) value = value.Substring("ludeon.rimworld.".Length);
                if (String.Equals(value, "anomaly", StringComparison.OrdinalIgnoreCase)) anomalyPresent = true;
                else if (String.Equals(value, "royalty", StringComparison.OrdinalIgnoreCase)) active.Add(SupportedDlcKind.Royalty);
                else if (String.Equals(value, "ideology", StringComparison.OrdinalIgnoreCase)) active.Add(SupportedDlcKind.Ideology);
                else if (String.Equals(value, "biotech", StringComparison.OrdinalIgnoreCase)) active.Add(SupportedDlcKind.Biotech);
                else if (String.Equals(value, "odyssey", StringComparison.OrdinalIgnoreCase)) active.Add(SupportedDlcKind.Odyssey);
            }
            return new List<SupportedDlcKind>(active).AsReadOnly();
        }
    }

    public sealed class DlcProgressionEngine
    {
        private readonly Dictionary<string, DlcMilestoneDefinition> definitions = new Dictionary<string, DlcMilestoneDefinition>(StringComparer.Ordinal);
        private readonly List<DlcCompletionRecordSnapshot> records = new List<DlcCompletionRecordSnapshot>();
        public string ScopeId { get; private set; }
        public bool IsFaulted { get; private set; }
        public string FaultReason { get; private set; }
        public ReadOnlyCollection<DlcMilestoneDefinition> Catalog { get; private set; }
        public DlcProgressionEngine(string scopeId, IEnumerable<DlcMilestoneDefinition> catalog = null)
        {
            ScopeId = DlcProgressionUtil.Token(scopeId, "scopeId");
            List<DlcMilestoneDefinition> list = new List<DlcMilestoneDefinition>(catalog ?? InheritanceDlcMilestones.CreateStandard24());
            InheritanceDlcMilestones.ValidateCatalog(list); Catalog = list.AsReadOnly();
            foreach (DlcMilestoneDefinition d in list) definitions.Add(d.Id, d);
        }
        public ReadOnlyCollection<DlcCompletionRecordSnapshot> ReadCompletions() { return new List<DlcCompletionRecordSnapshot>(records).AsReadOnly(); }
        public bool IsCompleted(string milestoneId) { return GetCompletion(milestoneId) != null; }
        public DlcCompletionRecordSnapshot GetCompletion(string milestoneId)
        { foreach (DlcCompletionRecordSnapshot r in records) if (String.Equals(r.MilestoneId, milestoneId, StringComparison.Ordinal)) return r; return null; }
        public ReadOnlyCollection<DlcMilestoneDefinition> GetAvailableMilestones(IEnumerable<SupportedDlcKind> activeDlcs)
        {
            HashSet<SupportedDlcKind> active = DlcProgressionUtil.Active(activeDlcs);
            List<DlcMilestoneDefinition> available = new List<DlcMilestoneDefinition>();
            foreach (DlcMilestoneDefinition d in Catalog) if (active.Contains(d.Dlc) && !IsCompleted(d.Id) && (d.PrerequisiteId == null || IsCompleted(d.PrerequisiteId))) available.Add(d);
            available.Sort(delegate(DlcMilestoneDefinition a, DlcMilestoneDefinition b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            return available.AsReadOnly();
        }
        public DlcCompatibilityReport EvaluateCompatibility(IEnumerable<string> activePackageIds)
        {
            bool anomaly; ReadOnlyCollection<SupportedDlcKind> active = InheritanceDlcMilestones.ParseActiveDlcs(activePackageIds, out anomaly);
            HashSet<SupportedDlcKind> activeSet = DlcProgressionUtil.Active(active); SortedSet<SupportedDlcKind> missing = new SortedSet<SupportedDlcKind>();
            List<string> blocked = new List<string>(); List<string> available = new List<string>();
            foreach (DlcCompletionRecordSnapshot r in records) if (!activeSet.Contains(r.Dlc)) { missing.Add(r.Dlc); blocked.Add(r.MilestoneId); }
            foreach (DlcMilestoneDefinition d in GetAvailableMilestones(active)) available.Add(d.Id);
            blocked.Sort(StringComparer.Ordinal);
            return new DlcCompatibilityReport(active, anomaly, new List<SupportedDlcKind>(missing), records.Count, available, blocked);
        }
        public DlcCompletionRecordSnapshot CompleteMilestone(string cause, string milestoneId, string actorId, IEnumerable<SupportedDlcKind> activeDlcs, long tick)
        {
            if (IsFaulted) throw new InvalidOperationException("Engine is faulted: " + FaultReason);
            DlcProgressionUtil.Token(cause, "cause"); DlcProgressionUtil.Token(milestoneId, "milestoneId"); DlcProgressionUtil.Token(actorId, "actorId");
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            foreach (DlcCompletionRecordSnapshot r in records) if (r.Cause == cause)
            {
                if (r.MilestoneId == milestoneId && r.ActorId == actorId && r.Tick == tick) return r;
                throw new InvalidOperationException("CauseConflict");
            }
            if (records.Count > 0 && tick < records[records.Count - 1].Tick) throw new InvalidOperationException("TickRegression");
            DlcMilestoneDefinition d;
            if (!definitions.TryGetValue(milestoneId, out d)) throw new InvalidOperationException("UnknownMilestone");
            if (IsCompleted(milestoneId)) throw new InvalidOperationException("AlreadyCompleted");
            if (!DlcProgressionUtil.Active(activeDlcs).Contains(d.Dlc)) throw new InvalidOperationException("DlcNotActive");
            if (d.PrerequisiteId != null && !IsCompleted(d.PrerequisiteId)) throw new InvalidOperationException("PrerequisiteNotMet");
            string id = "DLC_" + (records.Count + 1).ToString(CultureInfo.InvariantCulture);
            DlcCompletionRecordSnapshot snapshot = new DlcCompletionRecordSnapshot(id, cause, milestoneId, d.Dlc, actorId, tick, DlcProgressionUtil.Hash(ScopeId, id, cause, milestoneId, d.Dlc, actorId, tick));
            records.Add(snapshot); return snapshot;
        }
        internal void Restore(DlcCompletionRecordSnapshot record) { records.Add(record); }
        public void Validate()
        {
            if (IsFaulted) throw new InvalidOperationException("Engine is faulted: " + FaultReason);
            try
            {
                HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal), causes = new HashSet<string>(StringComparer.Ordinal);
                Dictionary<string, DlcCompletionRecordSnapshot> completed = new Dictionary<string, DlcCompletionRecordSnapshot>(StringComparer.Ordinal);
                long previous = -1;
                foreach (DlcCompletionRecordSnapshot r in records)
                {
                    if (r == null) throw new InvalidOperationException("Null record.");
                    DlcProgressionUtil.Token(r.Id, "Id"); DlcProgressionUtil.Token(r.Cause, "Cause"); DlcProgressionUtil.Token(r.MilestoneId, "MilestoneId"); DlcProgressionUtil.Token(r.ActorId, "ActorId");
                    DlcMilestoneDefinition d; DlcCompletionRecordSnapshot prior;
                    if (!ids.Add(r.Id) || !causes.Add(r.Cause) || completed.ContainsKey(r.MilestoneId)) throw new InvalidOperationException("Duplicate record.");
                    if (!definitions.TryGetValue(r.MilestoneId, out d) || d.Dlc != r.Dlc) throw new InvalidOperationException("Invalid milestone or DLC.");
                    if (r.Tick < 0 || r.Tick < previous) throw new InvalidOperationException("Invalid tick order.");
                    if (d.PrerequisiteId != null && (!completed.TryGetValue(d.PrerequisiteId, out prior) || prior.Tick > r.Tick)) throw new InvalidOperationException("PrerequisiteNotMet");
                    if (!String.Equals(r.Digest, DlcProgressionUtil.Hash(ScopeId, r.Id, r.Cause, r.MilestoneId, r.Dlc, r.ActorId, r.Tick), StringComparison.Ordinal)) throw new InvalidOperationException("DigestMismatch");
                    completed.Add(r.MilestoneId, r); previous = r.Tick;
                }
            }
            catch (Exception ex) { IsFaulted = true; FaultReason = ex.Message; throw; }
        }
    }

    public static class DlcProgressionXmlCodec
    {
        public static string Serialize(DlcProgressionEngine engine)
        {
            if (engine == null) throw new ArgumentNullException("engine");
            if (engine.IsFaulted) throw new InvalidOperationException("Engine is faulted.");
            engine.Validate();
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = true;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("DlcProgression"); writer.WriteAttributeString("format", "1"); writer.WriteAttributeString("scopeId", engine.ScopeId);
                ReadOnlyCollection<DlcCompletionRecordSnapshot> records = engine.ReadCompletions();
                writer.WriteStartElement("Completions"); writer.WriteAttributeString("count", records.Count.ToString(CultureInfo.InvariantCulture));
                foreach (DlcCompletionRecordSnapshot r in records)
                {
                    writer.WriteStartElement("Completion"); writer.WriteAttributeString("id", r.Id); writer.WriteAttributeString("cause", r.Cause);
                    writer.WriteAttributeString("milestoneId", r.MilestoneId); writer.WriteAttributeString("dlc", r.Dlc.ToString());
                    writer.WriteAttributeString("actorId", r.ActorId); writer.WriteAttributeString("tick", r.Tick.ToString(CultureInfo.InvariantCulture)); writer.WriteAttributeString("digest", r.Digest); writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return text.ToString();
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected or missing attributes: " + element.Name);
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            foreach (XmlAttribute attribute in element.Attributes) if (attribute.NamespaceURI.Length != 0 || Array.IndexOf(names, attribute.Name) < 0) throw new FormatException("Unknown attribute.");
        }
        private static List<XmlElement> Children(XmlElement parent, string name)
        {
            List<XmlElement> list = new List<XmlElement>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                XmlElement child = node as XmlElement;
                if (child == null || child.Name != name || child.NamespaceURI.Length != 0) throw new FormatException("Unexpected XML content.");
                list.Add(child);
            }
            return list;
        }
        public static DlcProgressionEngine Deserialize(string xml, string expectedScopeId = null, IEnumerable<DlcMilestoneDefinition> catalog = null)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null; document.PreserveWhitespace = true;
            using (StringReader text = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(text, settings)) document.Load(reader);
            foreach (XmlNode node in document.ChildNodes) if (node.NodeType != XmlNodeType.Element && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace) throw new FormatException("Unexpected document content.");
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "DlcProgression" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root.");
            Attributes(root, "format", "scopeId"); if (root.GetAttribute("format") != "1") throw new FormatException("Unsupported format.");
            string scope = root.GetAttribute("scopeId");
            if (expectedScopeId != null && !String.Equals(scope, expectedScopeId, StringComparison.Ordinal)) throw new FormatException("Scope mismatch.");
            DlcProgressionEngine engine = new DlcProgressionEngine(scope, catalog);
            List<XmlElement> containers = Children(root, "Completions"); if (containers.Count != 1) throw new FormatException("Expected one Completions element.");
            XmlElement container = containers[0]; Attributes(container, "count");
            int count; if (!Int32.TryParse(container.GetAttribute("count"), NumberStyles.None, CultureInfo.InvariantCulture, out count) || count < 0) throw new FormatException("Invalid count.");
            List<XmlElement> items = Children(container, "Completion"); if (items.Count != count) throw new FormatException("Count mismatch.");
            foreach (XmlElement item in items)
            {
                Attributes(item, "id", "cause", "milestoneId", "dlc", "actorId", "tick", "digest");
                if (item.HasChildNodes) throw new FormatException("Completion must be empty.");
                SupportedDlcKind dlc; string dlcText = item.GetAttribute("dlc");
                if (!Enum.TryParse<SupportedDlcKind>(dlcText, false, out dlc) || !Enum.IsDefined(typeof(SupportedDlcKind), dlc) || dlc.ToString() != dlcText) throw new FormatException("Invalid DLC.");
                long tick; if (!Int64.TryParse(item.GetAttribute("tick"), NumberStyles.None, CultureInfo.InvariantCulture, out tick) || tick < 0) throw new FormatException("Invalid tick.");
                engine.Restore(new DlcCompletionRecordSnapshot(item.GetAttribute("id"), item.GetAttribute("cause"), item.GetAttribute("milestoneId"), dlc, item.GetAttribute("actorId"), tick, item.GetAttribute("digest")));
            }
            engine.Validate(); return engine;
        }
    }
}
