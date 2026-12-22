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
    public enum ProsperityPillar { Diplomacy, Trade, Technology, Heritage, Defense, Delegation }

    // These budgets are a detached modelling assumption; they are not native game scores.
    public sealed class ProsperityPillarSnapshot
    {
        private static readonly int[] Budgets = { 200, 160, 180, 160, 150, 150 };
        public ProsperityPillar Pillar { get; private set; }
        public int Score { get; private set; }
        // Caller-supplied upper bound under the current conditions, not proof of reachability.
        public int Attainable { get; private set; }
        public static int Budget(ProsperityPillar pillar)
        {
            int i = (int)pillar;
            if (i < 0 || i >= Budgets.Length) throw new ArgumentOutOfRangeException("pillar");
            return Budgets[i];
        }
        public ProsperityPillarSnapshot(ProsperityPillar pillar, int score, int attainable)
        {
            int budget = Budget(pillar);
            if (score < 0 || score > budget) throw new ArgumentOutOfRangeException("score");
            if (attainable < score || attainable > budget) throw new ArgumentOutOfRangeException("attainable");
            Pillar = pillar; Score = score; Attainable = attainable;
        }
    }

    public sealed class ProsperityObservation
    {
        private readonly ReadOnlyCollection<ProsperityPillarSnapshot> pillars;
        public int Day { get; private set; }
        public int Score { get; private set; }
        public int AttainableScore { get; private set; }
        public IList<ProsperityPillarSnapshot> Pillars { get { return pillars; } }
        public ProsperityObservation(int day, IEnumerable<ProsperityPillarSnapshot> values)
        {
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            if (values == null) throw new ArgumentNullException("values");
            ProsperityPillarSnapshot[] ordered = new ProsperityPillarSnapshot[6];
            foreach (ProsperityPillarSnapshot value in values) {
                if (value == null) throw new ArgumentException("Null pillar.", "values");
                int i = (int)value.Pillar;
                if (i < 0 || i >= ordered.Length || ordered[i] != null) throw new ArgumentException("Invalid or duplicate pillar.", "values");
                ordered[i] = value;
            }
            for (int i = 0; i < ordered.Length; i++) {
                if (ordered[i] == null) throw new ArgumentException("All six pillars are required.", "values");
                Score += ordered[i].Score; AttainableScore += ordered[i].Attainable;
            }
            Day = day; pillars = Array.AsReadOnly(ordered);
        }
    }

    public sealed class ProsperityAudit
    {
        private readonly ReadOnlyCollection<ProsperityPillar> opportunities;
        public ProsperityObservation Current { get; private set; }
        public int CurrentRank { get; private set; }
        public int HighestObservedRank { get; private set; }
        public int HighestPotentialRank { get; private set; }
        public int NextRankScore { get; private set; }
        public int MissingForNextRank { get; private set; }
        public int DaysSinceRecordImprovement { get; private set; }
        public bool NextRankBlockedByReportedBounds { get; private set; }
        public IList<ProsperityPillar> Opportunities { get { return opportunities; } }
        internal ProsperityAudit(ProsperityObservation current, int best, int lastRecordDay)
        {
            Current = current; CurrentRank = ProsperityVictoryArcAuditModel.RankForScore(current.Score);
            HighestObservedRank = ProsperityVictoryArcAuditModel.RankForScore(best);
            HighestPotentialRank = ProsperityVictoryArcAuditModel.RankForScore(current.AttainableScore);
            NextRankScore = CurrentRank == 5 ? -1 : ProsperityVictoryArcAuditModel.RankThreshold(CurrentRank + 1);
            MissingForNextRank = NextRankScore < 0 ? 0 : NextRankScore - current.Score;
            NextRankBlockedByReportedBounds = NextRankScore >= 0 && current.AttainableScore < NextRankScore;
            DaysSinceRecordImprovement = current.Day - lastRecordDay;
            List<ProsperityPillar> result = new List<ProsperityPillar>();
            foreach (ProsperityPillarSnapshot p in current.Pillars) if (p.Score < p.Attainable) result.Add(p.Pillar);
            opportunities = result.AsReadOnly();
        }
    }

    // Scores can decrease; the record is historical. A reported bound is not a guarantee.
    public sealed class ProsperityVictoryArcAuditModel
    {
        public const int MaximumObservations = 10000;
        private static readonly int[] Thresholds = { 0, 150, 350, 600, 850 };
        private static readonly string[] SupportedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlc;
        private readonly List<ProsperityObservation> observations = new List<ProsperityObservation>();
        private readonly ReadOnlyCollection<ProsperityObservation> observationView;
        private int recordScore;
        private int lastRecordDay;
        public IList<string> Dlc { get { return dlc; } }
        public IList<ProsperityObservation> Observations { get { return observationView; } }
        public ProsperityVictoryArcAuditModel(IEnumerable<string> installedDlc)
        {
            if (installedDlc == null) throw new ArgumentNullException("installedDlc");
            bool[] selected = new bool[SupportedDlc.Length];
            foreach (string name in installedDlc) {
                if (String.IsNullOrWhiteSpace(name)) throw new ArgumentException("Empty DLC name.", "installedDlc");
                int i = Array.IndexOf(SupportedDlc, name);
                if (i < 0 || selected[i]) throw new ArgumentException("Unsupported or duplicate DLC.", "installedDlc");
                selected[i] = true;
            }
            List<string> ordered = new List<string>();
            for (int i = 0; i < selected.Length; i++) if (selected[i]) ordered.Add(SupportedDlc[i]);
            dlc = ordered.AsReadOnly(); observationView = observations.AsReadOnly();
        }
        public static int RankThreshold(int rank)
        {
            if (rank < 1 || rank > 5) throw new ArgumentOutOfRangeException("rank");
            return Thresholds[rank - 1];
        }
        public static int RankForScore(int score)
        {
            if (score < 0 || score > 1000) throw new ArgumentOutOfRangeException("score");
            for (int i = Thresholds.Length - 1; i >= 0; i--) if (score >= Thresholds[i]) return i + 1;
            throw new InvalidOperationException();
        }
        public static string RankTitle(int rank, string language)
        {
            RankThreshold(rank);
            if (language != "en" && language != "ja") throw new ArgumentException("Language must be en or ja.", "language");
            string[] en = { "Frontier Hearth (Founding Era)", "Recognized Frontier Settlement", "Regional Stronghold", "Pillar of the Inheritance Sphere", "Eternal Homeland (Star of the Sphere)" };
            string[] ja = { "辺境の灯火（開拓期）", "六国に知られる拠点", "地域圏の要衝", "継承圏の礎（大拠点）", "永遠の故郷（継承圏の星）" };
            return language == "en" ? en[rank - 1] : ja[rank - 1];
        }
        // A jump across several ranks reaches each of them on that observation day.
        public int FirstAttainmentDay(int rank)
        {
            int threshold = RankThreshold(rank);
            foreach (ProsperityObservation observation in observations)
                if (observation.Score >= threshold) return observation.Day;
            return -1;
        }
        public void Observe(ProsperityObservation observation)
        {
            if (observation == null) throw new ArgumentNullException("observation");
            if (observations.Count >= MaximumObservations) throw new InvalidOperationException("Observation limit reached.");
            if (observations.Count > 0 && observation.Day <= observations[observations.Count - 1].Day)
                throw new ArgumentException("Observation days must strictly increase.", "observation");
            if (observations.Count == 0 || observation.Score > recordScore) {
                recordScore = observation.Score; lastRecordDay = observation.Day;
            }
            observations.Add(observation);
        }
        public ProsperityAudit Audit()
        {
            if (observations.Count == 0) throw new InvalidOperationException("An observation is required.");
            return new ProsperityAudit(observations[observations.Count - 1], recordScore, lastRecordDay);
        }
    }

    // Strict canonical representation; SHA-256 detects corruption, not forgery.
    public static class ProsperityVictoryArcXml
    {
        private const int MaxXmlCharacters = 4000000;
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(ProsperityVictoryArcAuditModel model)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings)) {
                w.WriteStartElement("Prosperity"); w.WriteAttributeString("version", "1");
                w.WriteStartElement("Dlc");
                foreach (string name in model.Dlc) { w.WriteStartElement("Item"); w.WriteAttributeString("name", name); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("Observations");
                foreach (ProsperityObservation o in model.Observations) {
                    w.WriteStartElement("Observation"); w.WriteAttributeString("day", Number(o.Day));
                    foreach (ProsperityPillarSnapshot p in o.Pillars) {
                        w.WriteStartElement("Pillar"); w.WriteAttributeString("name", p.Pillar.ToString());
                        w.WriteAttributeString("score", Number(p.Score)); w.WriteAttributeString("attainable", Number(p.Attainable)); w.WriteEndElement();
                    }
                    w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(ProsperityVictoryArcAuditModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            using (SHA256 hash = SHA256.Create()) {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload(model)));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static string Serialize(ProsperityVictoryArcAuditModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            return "<ProsperityArchive digest=\"" + Digest(model) + "\">" + Payload(model) + "</ProsperityArchive>";
        }
        private static int Int(XmlElement e, string name)
        {
            string text = e.GetAttribute(name); int value;
            if (!Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) || Number(value) != text)
                throw new FormatException("Invalid integer: " + name);
            return value;
        }
        public static ProsperityVictoryArcAuditModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > MaxXmlCharacters) throw new FormatException("Invalid XML length.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null; settings.MaxCharactersInDocument = MaxXmlCharacters;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "ProsperityArchive") throw new FormatException("Invalid archive.");
            XmlElement payload = root.FirstChild as XmlElement;
            if (payload == null || payload.Name != "Prosperity" || payload.GetAttribute("version") != "1") throw new FormatException("Invalid payload.");
            XmlElement dlcNode = payload.FirstChild as XmlElement;
            XmlElement observationNode = dlcNode == null ? null : dlcNode.NextSibling as XmlElement;
            if (dlcNode == null || dlcNode.Name != "Dlc" || observationNode == null || observationNode.Name != "Observations")
                throw new FormatException("Invalid lists.");
            List<string> names = new List<string>();
            foreach (XmlNode node in dlcNode.ChildNodes) {
                XmlElement item = node as XmlElement;
                if (item == null || item.Name != "Item") throw new FormatException("Invalid DLC item.");
                names.Add(item.GetAttribute("name"));
            }
            ProsperityVictoryArcAuditModel model = new ProsperityVictoryArcAuditModel(names);
            foreach (XmlNode node in observationNode.ChildNodes) {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "Observation") throw new FormatException("Invalid observation.");
                List<ProsperityPillarSnapshot> pillars = new List<ProsperityPillarSnapshot>();
                foreach (XmlNode child in element.ChildNodes) {
                    XmlElement p = child as XmlElement; ProsperityPillar pillar;
                    if (p == null || p.Name != "Pillar" || !Enum.TryParse<ProsperityPillar>(p.GetAttribute("name"), false, out pillar)
                        || pillar.ToString() != p.GetAttribute("name")) throw new FormatException("Invalid pillar.");
                    pillars.Add(new ProsperityPillarSnapshot(pillar, Int(p, "score"), Int(p, "attainable")));
                }
                model.Observe(new ProsperityObservation(Int(element, "day"), pillars));
            }
            if (!String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return model;
        }
    }
}
