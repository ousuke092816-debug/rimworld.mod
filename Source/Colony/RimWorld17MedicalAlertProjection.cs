using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    public enum MedicalAlertCategory { AcuteBleeding, UntreatedDisease, UnresolvedTreatmentHold, MedicineShortage, DoctorOverload }
    public enum MedicalAlertSeverity { Normal, High, Critical }

    // Severity and category are supplied by the caller; this model does not invent clinical thresholds.
    public sealed class MedicalAlertObservation
    {
        public MedicalAlertCategory Category { get; private set; }
        public MedicalAlertSeverity Severity { get; private set; }
        public string ResidentId { get; private set; }
        public string SiteId { get; private set; }
        public MedicalAlertObservation(MedicalAlertCategory category, MedicalAlertSeverity severity, string residentId, string siteId)
        {
            if (category < MedicalAlertCategory.AcuteBleeding || category > MedicalAlertCategory.DoctorOverload) throw new ArgumentOutOfRangeException("category");
            if (severity < MedicalAlertSeverity.Normal || severity > MedicalAlertSeverity.Critical) throw new ArgumentOutOfRangeException("severity");
            CheckId(residentId); CheckId(siteId);
            Category = category; Severity = severity; ResidentId = residentId; SiteId = siteId;
        }
        internal static void CheckId(string value)
        {
            if (String.IsNullOrEmpty(value) || value != value.Trim() || value.Length > 256) throw new ArgumentException("Invalid identifier.");
            foreach (char c in value) if (Char.IsControl(c)) throw new ArgumentException("Invalid identifier.");
            XmlConvert.VerifyXmlChars(value);
        }
    }

    public sealed class MedicalJumpTarget
    {
        public string ResidentId { get; private set; }
        public string SiteId { get; private set; }
        public MedicalAlertSeverity Severity { get; private set; }
        internal MedicalJumpTarget(MedicalAlertObservation observation) { ResidentId = observation.ResidentId; SiteId = observation.SiteId; Severity = observation.Severity; }
    }

    public sealed class MedicalProjectedAlert
    {
        public MedicalAlertCategory Category { get; private set; }
        public MedicalAlertSeverity Severity { get; private set; }
        public ReadOnlyCollection<MedicalJumpTarget> Targets { get; private set; }
        internal MedicalProjectedAlert(MedicalAlertCategory category, List<MedicalJumpTarget> targets)
        {
            Category = category; Targets = targets.AsReadOnly(); Severity = MedicalAlertSeverity.Normal;
            foreach (MedicalJumpTarget t in targets) if (t.Severity > Severity) Severity = t.Severity;
        }
        public string Label(bool japanese)
        {
            switch (Category) {
                case MedicalAlertCategory.AcuteBleeding: return japanese ? "急性出血" : "Acute bleeding";
                case MedicalAlertCategory.UntreatedDisease: return japanese ? "未治療の疾病" : "Untreated disease";
                case MedicalAlertCategory.UnresolvedTreatmentHold: return japanese ? "未解決の治療保留" : "Unresolved treatment hold";
                case MedicalAlertCategory.MedicineShortage: return japanese ? "医薬品不足" : "Medicine shortage";
                case MedicalAlertCategory.DoctorOverload: return japanese ? "医師の過負荷" : "Doctor overload";
                default: throw new InvalidOperationException();
            }
        }
        public string Explanation(bool japanese)
        {
            StringBuilder b = new StringBuilder(Label(japanese));
            foreach (MedicalJumpTarget t in Targets) {
                string level = japanese ? (t.Severity == MedicalAlertSeverity.Critical ? "危機" : t.Severity == MedicalAlertSeverity.High ? "高" : "通常") : t.Severity.ToString();
                b.Append('\n').Append("- ").Append(t.ResidentId).Append(" @ ").Append(t.SiteId).Append(" [").Append(level).Append(']');
            }
            return b.ToString();
        }
    }

    internal sealed class MedicalAlertHistory
    {
        internal MedicalAlertObservation Observation;
        internal long LastEmission;
        internal MedicalAlertSeverity LastEmittedSeverity;
        internal bool Visible;
    }

    public sealed class MedicalAlertProjectionState
    {
        internal readonly List<MedicalAlertHistory> History;
        public long Tick { get; private set; }
        public ReadOnlyCollection<MedicalProjectedAlert> Alerts { get; private set; }
        internal MedicalAlertProjectionState(long tick, List<MedicalAlertHistory> history)
        {
            Tick = tick; History = history;
            List<MedicalProjectedAlert> alerts = new List<MedicalProjectedAlert>();
            foreach (MedicalAlertCategory category in Enum.GetValues(typeof(MedicalAlertCategory))) {
                List<MedicalJumpTarget> targets = new List<MedicalJumpTarget>();
                foreach (MedicalAlertHistory h in history) if (h.Visible && h.Observation.Category == category) targets.Add(new MedicalJumpTarget(h.Observation));
                targets.Sort(delegate(MedicalJumpTarget a, MedicalJumpTarget b) { int c = b.Severity.CompareTo(a.Severity); return c != 0 ? c : StringComparer.Ordinal.Compare(a.ResidentId, b.ResidentId); });
                if (targets.Count > 0) alerts.Add(new MedicalProjectedAlert(category, targets));
            }
            alerts.Sort(delegate(MedicalProjectedAlert a, MedicalProjectedAlert b) { int c = b.Severity.CompareTo(a.Severity); return c != 0 ? c : a.Category.CompareTo(b.Category); });
            Alerts = alerts.AsReadOnly();
        }
    }

    public static class RimWorld17MedicalAlertProjection
    {
        internal static string Key(MedicalAlertObservation o) { return ((int)o.Category).ToString(CultureInfo.InvariantCulture) + ":" + o.ResidentId; }
        // A visible condition remains visible. After it disappears, reappearance is suppressed until
        // cooldown has elapsed; worsening beyond the last emitted severity bypasses suppression.
        public static MedicalAlertProjectionState Project(long tick, long cooldownTicks, IEnumerable<MedicalAlertObservation> observations, MedicalAlertProjectionState previous)
        {
            if (tick < 0 || (previous != null && tick < previous.Tick)) throw new ArgumentOutOfRangeException("tick");
            if (cooldownTicks < 0) throw new ArgumentOutOfRangeException("cooldownTicks");
            if (observations == null) throw new ArgumentNullException("observations");
            Dictionary<string, MedicalAlertObservation> current = new Dictionary<string, MedicalAlertObservation>(StringComparer.Ordinal);
            Dictionary<string, string> sites = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (MedicalAlertObservation o in observations) {
                if (o == null) throw new ArgumentException("Null observation.");
                string site; if (sites.TryGetValue(o.ResidentId, out site) && site != o.SiteId) throw new ArgumentException("Resident has conflicting sites.");
                sites[o.ResidentId] = o.SiteId;
                string key = Key(o); MedicalAlertObservation existing;
                if (!current.TryGetValue(key, out existing) || o.Severity > existing.Severity) current[key] = o;
            }
            Dictionary<string, MedicalAlertHistory> old = new Dictionary<string, MedicalAlertHistory>(StringComparer.Ordinal);
            if (previous != null) foreach (MedicalAlertHistory h in previous.History) old.Add(Key(h.Observation), h);
            List<MedicalAlertHistory> next = new List<MedicalAlertHistory>();
            foreach (KeyValuePair<string, MedicalAlertObservation> entry in current) {
                MedicalAlertHistory prior; bool found = old.TryGetValue(entry.Key, out prior);
                bool visible = !found || prior.Visible || tick - prior.LastEmission >= cooldownTicks || entry.Value.Severity > prior.LastEmittedSeverity;
                MedicalAlertHistory h = new MedicalAlertHistory(); h.Observation = entry.Value; h.Visible = visible;
                if (!found || (visible && !prior.Visible)) { h.LastEmission = tick; h.LastEmittedSeverity = entry.Value.Severity; }
                else { h.LastEmission = prior.LastEmission; h.LastEmittedSeverity = prior.LastEmittedSeverity; if (visible && entry.Value.Severity > h.LastEmittedSeverity) h.LastEmittedSeverity = entry.Value.Severity; }
                next.Add(h); old.Remove(entry.Key);
            }
            foreach (MedicalAlertHistory prior in old.Values) next.Add(new MedicalAlertHistory { Observation = prior.Observation, LastEmission = prior.LastEmission, LastEmittedSeverity = prior.LastEmittedSeverity, Visible = false });
            next.Sort(delegate(MedicalAlertHistory a, MedicalAlertHistory b) { int c = a.Observation.Category.CompareTo(b.Observation.Category); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Observation.ResidentId, b.Observation.ResidentId); });
            return new MedicalAlertProjectionState(tick, next);
        }
    }

    public static class MedicalAlertProjectionXmlCodec
    {
        private static string Payload(MedicalAlertProjectionState state)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, settings)) {
                w.WriteStartElement("state"); w.WriteAttributeString("tick", state.Tick.ToString(CultureInfo.InvariantCulture));
                foreach (MedicalAlertHistory h in state.History) {
                    w.WriteStartElement("entry"); w.WriteAttributeString("category", h.Observation.Category.ToString()); w.WriteAttributeString("severity", h.Observation.Severity.ToString());
                    w.WriteAttributeString("resident", h.Observation.ResidentId); w.WriteAttributeString("site", h.Observation.SiteId);
                    w.WriteAttributeString("last", h.LastEmission.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("emittedSeverity", h.LastEmittedSeverity.ToString()); w.WriteAttributeString("visible", h.Visible ? "1" : "0"); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(MedicalAlertProjectionState state)
        {
            if (state == null) throw new ArgumentNullException("state");
            using (SHA256 sha = SHA256.Create()) { StringBuilder b = new StringBuilder(); foreach (byte x in sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(state)))) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public static string Serialize(MedicalAlertProjectionState state) { return "<medicalAlerts digest=\"" + Digest(state) + "\">" + Payload(state) + "</medicalAlerts>"; }
        private static T ParseEnum<T>(string value) where T : struct
        {
            T result; if (!Enum.TryParse<T>(value, false, out result) || !Enum.IsDefined(typeof(T), result) || result.ToString() != value) throw new FormatException("Invalid enum."); return result;
        }
        private static long ParseTick(string value) { long tick; if (!Int64.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out tick) || tick < 0) throw new FormatException("Invalid tick."); return tick; }
        public static MedicalAlertProjectionState Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "medicalAlerts" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid root.");
            XmlElement node = (XmlElement)root.FirstChild; if (node.Name != "state") throw new FormatException("Invalid state.");
            long tick = ParseTick(node.GetAttribute("tick")); List<MedicalAlertHistory> history = new List<MedicalAlertHistory>(); HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode child in node.ChildNodes) {
                XmlElement e = child as XmlElement; if (e == null || e.Name != "entry" || e.HasChildNodes) throw new FormatException("Invalid entry.");
                MedicalAlertObservation o = new MedicalAlertObservation(ParseEnum<MedicalAlertCategory>(e.GetAttribute("category")), ParseEnum<MedicalAlertSeverity>(e.GetAttribute("severity")), e.GetAttribute("resident"), e.GetAttribute("site"));
                long last = ParseTick(e.GetAttribute("last")); string v = e.GetAttribute("visible"); MedicalAlertSeverity emitted = ParseEnum<MedicalAlertSeverity>(e.GetAttribute("emittedSeverity"));
                if (last > tick || (v != "0" && v != "1") || (v == "1" && o.Severity > emitted) || !keys.Add(RimWorld17MedicalAlertProjection.Key(o))) throw new FormatException("Inconsistent entry.");
                history.Add(new MedicalAlertHistory { Observation = o, LastEmission = last, LastEmittedSeverity = emitted, Visible = v == "1" });
            }
            MedicalAlertProjectionState state = new MedicalAlertProjectionState(tick, history);
            if (!String.Equals(Serialize(state), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupted medical alert XML.");
            for (int i = 1; i < history.Count; i++) { MedicalAlertObservation a = history[i - 1].Observation; MedicalAlertObservation b = history[i].Observation; if (a.Category > b.Category || (a.Category == b.Category && StringComparer.Ordinal.Compare(a.ResidentId, b.ResidentId) >= 0)) throw new FormatException("Unsorted entries."); }
            Dictionary<string, string> sites = new Dictionary<string, string>(StringComparer.Ordinal); foreach (MedicalAlertHistory h in history) if (h.Visible) { string site; if (sites.TryGetValue(h.Observation.ResidentId, out site) && site != h.Observation.SiteId) throw new FormatException("Conflicting visible sites."); sites[h.Observation.ResidentId] = h.Observation.SiteId; }
            return state;
        }
    }
}
