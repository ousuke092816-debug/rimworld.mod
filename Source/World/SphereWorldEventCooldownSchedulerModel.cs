using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum SphereWorldEventKind { CulturalIncident, Bulletin, LiraNarrative, SwarmWave }

    public sealed class SphereWorldEventRecord
    {
        public string Id { get; private set; }
        public SphereWorldEventKind Kind { get; private set; }
        public string Culture { get; private set; }
        public long Tick { get; private set; }
        public SphereWorldEventRecord(string id, SphereWorldEventKind kind, string culture, long tick)
        {
            if (String.IsNullOrEmpty(id) || id.Trim() != id || id.Length > 128) throw new ArgumentException("Invalid event id.");
            XmlConvert.VerifyXmlChars(id);
            if (!Enum.IsDefined(typeof(SphereWorldEventKind), kind)) throw new ArgumentOutOfRangeException("kind");
            if (culture == null) throw new ArgumentNullException("culture");
            if (kind == SphereWorldEventKind.CulturalIncident)
            {
                if (culture != "Starmound" && culture != "Irontree" && culture != "Forge" && culture != "Whitecrown" && culture != "Tidering" && culture != "Skymark") throw new ArgumentException("Invalid culture.");
            }
            else if (culture != "") throw new ArgumentException("Culture is only valid for cultural incidents.");
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            Id = id; Kind = kind; Culture = culture; Tick = tick;
        }
    }

    public sealed class SphereWorldEventCooldownSchedulerModel
    {
        private readonly ReadOnlyCollection<SphereWorldEventRecord> records;
        private readonly ReadOnlyCollection<string> dlcs;
        public long GlobalCooldown { get; private set; }
        public long KindCooldown { get; private set; }
        public IList<SphereWorldEventRecord> Records { get { return records; } }
        public IList<string> Dlcs { get { return dlcs; } }

        public SphereWorldEventCooldownSchedulerModel(long globalCooldown, long kindCooldown, IEnumerable<string> enabledDlcs, IEnumerable<SphereWorldEventRecord> events)
        {
            if (globalCooldown < 0) throw new ArgumentOutOfRangeException("globalCooldown");
            if (kindCooldown < 0) throw new ArgumentOutOfRangeException("kindCooldown");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (events == null) throw new ArgumentNullException("events");
            List<string> d = new List<string>();
            foreach (string x in enabledDlcs)
            {
                if (x != "Royalty" && x != "Ideology" && x != "Biotech" && x != "Odyssey") throw new ArgumentException("Invalid DLC.");
                if (d.Contains(x)) throw new ArgumentException("Duplicate DLC.");
                d.Add(x);
            }
            d.Sort(StringComparer.Ordinal);
            List<SphereWorldEventRecord> e = new List<SphereWorldEventRecord>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (SphereWorldEventRecord x in events)
            {
                if (x == null) throw new ArgumentException("Null event.");
                if (!ids.Add(x.Id)) throw new ArgumentException("Duplicate event id.");
                if (e.Count != 0 && x.Tick < e[e.Count - 1].Tick) throw new ArgumentException("Events must be chronological.");
                foreach (SphereWorldEventRecord prior in e)
                {
                    long elapsed = x.Tick - prior.Tick;
                    if (elapsed < globalCooldown || (prior.Kind == x.Kind && elapsed < kindCooldown)) throw new ArgumentException("Event cooldown violated.");
                }
                e.Add(x);
            }
            GlobalCooldown = globalCooldown; KindCooldown = kindCooldown;
            dlcs = d.AsReadOnly(); records = e.AsReadOnly();
        }

        public bool CanSchedule(SphereWorldEventRecord candidate)
        {
            if (candidate == null) throw new ArgumentNullException("candidate");
            foreach (SphereWorldEventRecord prior in records)
            {
                if (prior.Id == candidate.Id || candidate.Tick < prior.Tick) return false;
                long elapsed = candidate.Tick - prior.Tick;
                if (elapsed < GlobalCooldown || (prior.Kind == candidate.Kind && elapsed < KindCooldown)) return false;
            }
            return true;
        }
        public SphereWorldEventCooldownSchedulerModel Schedule(SphereWorldEventRecord candidate)
        {
            if (!CanSchedule(candidate)) throw new InvalidOperationException("Event cannot be scheduled.");
            List<SphereWorldEventRecord> next = new List<SphereWorldEventRecord>(records); next.Add(candidate);
            return new SphereWorldEventCooldownSchedulerModel(GlobalCooldown, KindCooldown, dlcs, next);
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("scheduler");
                w.WriteAttributeString("version", "1");
                w.WriteAttributeString("global", GlobalCooldown.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("kind", KindCooldown.ToString(CultureInfo.InvariantCulture));
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (SphereWorldEventRecord e in records)
                {
                    w.WriteStartElement("event"); w.WriteAttributeString("id", e.Id); w.WriteAttributeString("kind", e.Kind.ToString());
                    w.WriteAttributeString("culture", e.Culture); w.WriteAttributeString("tick", e.Tick.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder(64);
                foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml()
        {
            string payload = Payload();
            return "<snapshot digest=\"" + Digest() + "\">" + payload + "</snapshot>";
        }
        public static SphereWorldEventCooldownSchedulerModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement s = root.FirstChild as XmlElement;
            if (s == null || s.Name != "scheduler" || s.Attributes.Count != 3 || s.GetAttribute("version") != "1" || !s.HasAttribute("global") || !s.HasAttribute("kind")) throw new FormatException("Invalid scheduler.");
            long global = Int64.Parse(s.GetAttribute("global"), NumberStyles.None, CultureInfo.InvariantCulture);
            long kind = Int64.Parse(s.GetAttribute("kind"), NumberStyles.None, CultureInfo.InvariantCulture);
            List<string> d = new List<string>(); List<SphereWorldEventRecord> e = new List<SphereWorldEventRecord>();
            foreach (XmlNode node in s.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.HasChildNodes) throw new FormatException("Invalid item.");
                if (item.Name == "dlc" && item.Attributes.Count == 1 && item.HasAttribute("name")) d.Add(item.GetAttribute("name"));
                else if (item.Name == "event" && item.Attributes.Count == 4 && item.HasAttribute("id") && item.HasAttribute("kind") && item.HasAttribute("culture") && item.HasAttribute("tick"))
                {
                    SphereWorldEventKind k;
                    if (!Enum.TryParse<SphereWorldEventKind>(item.GetAttribute("kind"), false, out k) || !Enum.IsDefined(typeof(SphereWorldEventKind), k) || k.ToString() != item.GetAttribute("kind")) throw new FormatException("Invalid kind.");
                    e.Add(new SphereWorldEventRecord(item.GetAttribute("id"), k, item.GetAttribute("culture"), Int64.Parse(item.GetAttribute("tick"), NumberStyles.None, CultureInfo.InvariantCulture)));
                }
                else throw new FormatException("Invalid item.");
            }
            SphereWorldEventCooldownSchedulerModel result = new SphereWorldEventCooldownSchedulerModel(global, kind, d, e);
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt snapshot.");
            return result;
        }
    }
}
