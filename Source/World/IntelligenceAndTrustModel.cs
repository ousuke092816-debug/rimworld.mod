using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum IntelligenceNation { Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark }
    public enum IntelligenceThreat { SwarmWave, TroopMovement }

    public sealed class IntelligenceWarning
    {
        public string MissionId { get; internal set; }
        public IntelligenceNation Observer { get; internal set; }
        public IntelligenceNation Subject { get; internal set; }
        public IntelligenceThreat Threat { get; internal set; }
        public int ReportDay { get; internal set; }
        public int ExpectedDay { get; internal set; }
    }

    internal sealed class IntelligenceTrustEvent
    {
        internal string Kind, Id;
        internal int A, B, C, D, Day;
    }

    // Standalone planning rules; caller supplies actual observations and treaty outcomes.
    public sealed class IntelligenceAndTrustModel
    {
        public const int InitialTrust = 50;
        public const int FulfillmentGain = 5;
        public const int BreachPenalty = 15;
        public const int DetectionThreshold = 50;
        public const int MaxEvents = 10000;
        private readonly int[,] trust = new int[6, 6];
        private readonly HashSet<string> identifiers = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<IntelligenceWarning> warnings = new List<IntelligenceWarning>();
        private readonly List<IntelligenceTrustEvent> events = new List<IntelligenceTrustEvent>();
        private int day;

        public IntelligenceAndTrustModel()
        {
            for (int i = 0; i < 6; i++) for (int j = 0; j < 6; j++) trust[i, j] = InitialTrust;
        }
        public int CurrentDay { get { return day; } }
        public IList<IntelligenceWarning> Warnings { get { return warnings.AsReadOnly(); } }
        public string StateDigest { get { return IntelligenceTrustXmlCodec.Digest(this); } }
        internal IList<IntelligenceTrustEvent> Events { get { return events.AsReadOnly(); } }
        private static void Nation(IntelligenceNation n)
        { if ((int)n < 0 || (int)n >= 6) throw new ArgumentOutOfRangeException("n"); }
        private static void Id(string id)
        {
            if (String.IsNullOrEmpty(id) || id.Length > 128) throw new ArgumentException("Invalid identifier", "id");
            foreach (char c in id)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_' || c == '.'))
                    throw new ArgumentException("Invalid identifier", "id");
        }
        private void Check(int when)
        {
            if (when < day) throw new ArgumentOutOfRangeException("when");
            if (events.Count >= MaxEvents) throw new InvalidOperationException("Event limit reached");
        }
        private void CheckId(string id)
        { Id(id); if (identifiers.Contains(id)) throw new InvalidOperationException("Duplicate event identifier"); }
        private void MoveTo(int when)
        {
            long elapsed = (long)when - day;
            for (int a = 0; a < 6; a++) for (int b = a + 1; b < 6; b++)
            {
                int value = trust[a, b];
                if (value > InitialTrust) value -= (int)Math.Min(elapsed, value - InitialTrust);
                else value += (int)Math.Min(elapsed, InitialTrust - value);
                trust[a, b] = trust[b, a] = value;
            }
            day = when;
        }
        public int Trust(IntelligenceNation a, IntelligenceNation b)
        {
            Nation(a); Nation(b); if (a == b) throw new ArgumentException("Nations must differ");
            return trust[(int)a, (int)b];
        }
        public void AdvanceTo(int when)
        {
            Check(when); MoveTo(when);
            events.Add(new IntelligenceTrustEvent { Kind = "advance", Id = "", Day = when });
        }
        public void RecordTreatyOutcome(string id, IntelligenceNation a, IntelligenceNation b, bool fulfilled, int when)
        {
            Check(when); CheckId(id); Nation(a); Nation(b);
            if (a == b) throw new ArgumentException("Nations must differ");
            MoveTo(when);
            int value = trust[(int)a, (int)b] + (fulfilled ? FulfillmentGain : -BreachPenalty);
            value = Math.Max(0, Math.Min(100, value));
            trust[(int)a, (int)b] = trust[(int)b, (int)a] = value;
            identifiers.Add(id);
            events.Add(new IntelligenceTrustEvent { Kind = "treaty", Id = id, A = (int)a, B = (int)b, C = fulfilled ? 1 : 0, Day = when });
        }
        // A score supplied by the caller detects a future event at 50 or above.
        // A swarm subject is the threatened nation; a troop subject is the moving nation.
        public IntelligenceWarning RunRecon(string id, IntelligenceNation observer, IntelligenceNation subject,
            IntelligenceThreat threat, int detectionScore, int expectedDay, int when)
        {
            Check(when); CheckId(id); Nation(observer); Nation(subject);
            if (threat != IntelligenceThreat.SwarmWave && threat != IntelligenceThreat.TroopMovement) throw new ArgumentOutOfRangeException("threat");
            if (threat == IntelligenceThreat.TroopMovement && observer == subject) throw new ArgumentException("Troop movement must concern a neighbor");
            if (detectionScore < 0 || detectionScore > 100) throw new ArgumentOutOfRangeException("detectionScore");
            if (expectedDay <= when) throw new ArgumentOutOfRangeException("expectedDay");
            MoveTo(when); identifiers.Add(id);
            IntelligenceWarning warning = null;
            if (detectionScore >= DetectionThreshold)
            {
                warning = new IntelligenceWarning { MissionId = id, Observer = observer, Subject = subject, Threat = threat, ReportDay = when, ExpectedDay = expectedDay };
                warnings.Add(warning);
            }
            events.Add(new IntelligenceTrustEvent { Kind = "recon", Id = id, A = (int)observer, B = (int)subject, C = (int)threat * 101 + detectionScore, D = expectedDay, Day = when });
            return warning;
        }
    }

    public static class IntelligenceTrustXmlCodec
    {
        private static string N(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static int Parse(string value)
        {
            int n;
            if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || N(n) != value) throw new FormatException("Invalid integer");
            return n;
        }
        private static string Xml(IntelligenceAndTrustModel model, string digest)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None };
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("intelligenceTrust"); w.WriteAttributeString("version", "1");
                if (digest != null) w.WriteAttributeString("digest", digest);
                foreach (IntelligenceTrustEvent e in model.Events)
                {
                    w.WriteStartElement("event");
                    w.WriteAttributeString("kind", e.Kind); w.WriteAttributeString("id", e.Id);
                    w.WriteAttributeString("a", N(e.A)); w.WriteAttributeString("b", N(e.B));
                    w.WriteAttributeString("c", N(e.C)); w.WriteAttributeString("d", N(e.D));
                    w.WriteAttributeString("day", N(e.Day)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        internal static string Digest(IntelligenceAndTrustModel model)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Xml(model, null)));
                StringBuilder b = new StringBuilder(64);
                foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public static string Write(IntelligenceAndTrustModel model)
        { if (model == null) throw new ArgumentNullException("model"); return Xml(model, Digest(model)); }
        public static IntelligenceAndTrustModel Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 4000000) throw new FormatException("XML too large");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "intelligenceTrust" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root");
            IntelligenceAndTrustModel model = new IntelligenceAndTrustModel();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "event" || e.HasChildNodes) throw new FormatException("Invalid event");
                string kind = e.GetAttribute("kind"), id = e.GetAttribute("id");
                int a = Parse(e.GetAttribute("a")), b = Parse(e.GetAttribute("b")), c = Parse(e.GetAttribute("c")), d = Parse(e.GetAttribute("d")), day = Parse(e.GetAttribute("day"));
                if (kind == "advance" && id == "" && a == 0 && b == 0 && c == 0 && d == 0) model.AdvanceTo(day);
                else if (kind == "treaty" && c <= 1 && d == 0) model.RecordTreatyOutcome(id, (IntelligenceNation)a, (IntelligenceNation)b, c == 1, day);
                else if (kind == "recon" && c <= 201) model.RunRecon(id, (IntelligenceNation)a, (IntelligenceNation)b, (IntelligenceThreat)(c / 101), c % 101, d, day);
                else throw new FormatException("Invalid event fields");
            }
            if (!String.Equals(Write(model), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch");
            return model;
        }
    }
}
