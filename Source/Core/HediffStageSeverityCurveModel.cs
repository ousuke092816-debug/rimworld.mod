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
    // Thresholds and recovery rates are supplied policy, not native game rules.
    public sealed class HediffStageSeverityCurveModel
    {
        public sealed class Stage
        {
            public string Id { get; private set; }
            public double MinimumSeverity { get; private set; }
            public Stage(string id, double minimumSeverity)
            {
                CheckName(id, "id");
                CheckNumber(minimumSeverity, 0, 1, "minimumSeverity");
                Id = id;
                MinimumSeverity = minimumSeverity;
            }
        }

        public sealed class RecoveryPoint
        {
            public double Time { get; private set; }
            public double Recovered { get; private set; }
            public RecoveryPoint(double time, double recovered)
            {
                CheckNumber(time, 0, 1000000, "time");
                CheckNumber(recovered, 0, 1, "recovered");
                Time = time;
                Recovered = recovered;
            }
        }

        public string DefName { get; private set; }
        public string Dlc { get; private set; }
        public double LethalSeverity { get; private set; }
        public double SafetyMargin { get; private set; }
        public ReadOnlyCollection<Stage> Stages { get; private set; }
        public ReadOnlyCollection<RecoveryPoint> Recovery { get; private set; }

        public HediffStageSeverityCurveModel(string defName, string dlc, double lethalSeverity, double safetyMargin, IEnumerable<Stage> stages, IEnumerable<RecoveryPoint> recovery)
        {
            CheckName(defName, "defName");
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC", "dlc");
            CheckNumber(lethalSeverity, double.Epsilon, 1, "lethalSeverity");
            CheckNumber(safetyMargin, 0, lethalSeverity, "safetyMargin");
            if (stages == null) throw new ArgumentNullException("stages");
            if (recovery == null) throw new ArgumentNullException("recovery");
            List<Stage> ss = new List<Stage>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (Stage stage in stages)
            {
                if (stage == null || !ids.Add(stage.Id) || stage.MinimumSeverity >= lethalSeverity || (ss.Count > 0 && stage.MinimumSeverity <= ss[ss.Count - 1].MinimumSeverity)) throw new ArgumentException("Invalid or duplicate stage", "stages");
                ss.Add(stage);
            }
            if (ss.Count == 0 || ss[0].MinimumSeverity != 0) throw new ArgumentException("Stages must begin at zero", "stages");
            List<RecoveryPoint> rr = new List<RecoveryPoint>();
            foreach (RecoveryPoint point in recovery)
            {
                if (point == null || (rr.Count > 0 && (point.Time <= rr[rr.Count - 1].Time || point.Recovered < rr[rr.Count - 1].Recovered))) throw new ArgumentException("Invalid recovery curve", "recovery");
                rr.Add(point);
            }
            if (rr.Count == 0 || rr[0].Time != 0 || rr[0].Recovered != 0) throw new ArgumentException("Recovery must begin at zero", "recovery");
            DefName = defName; Dlc = dlc; LethalSeverity = lethalSeverity; SafetyMargin = safetyMargin;
            Stages = ss.AsReadOnly(); Recovery = rr.AsReadOnly();
        }

        public Stage StageAt(double severity)
        {
            CheckNumber(severity, 0, 1, "severity");
            Stage result = Stages[0];
            foreach (Stage stage in Stages) { if (stage.MinimumSeverity > severity) break; result = stage; }
            return result;
        }

        public bool IsWithinSafetyMargin(double severity)
        {
            CheckNumber(severity, 0, 1, "severity");
            return severity >= LethalSeverity - SafetyMargin;
        }

        public double SeverityAfterRecovery(double initialSeverity, double time)
        {
            CheckNumber(initialSeverity, 0, 1, "initialSeverity");
            CheckNumber(time, 0, 1000000, "time");
            RecoveryPoint previous = Recovery[0];
            foreach (RecoveryPoint next in Recovery)
            {
                if (time < next.Time)
                {
                    double fraction = (time - previous.Time) / (next.Time - previous.Time);
                    return Math.Max(0, initialSeverity - (previous.Recovered + fraction * (next.Recovered - previous.Recovered)));
                }
                previous = next;
            }
            return Math.Max(0, initialSeverity - previous.Recovered);
        }

        private static void CheckName(string value, string name)
        {
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim()) throw new ArgumentException("Invalid name", name);
            XmlConvert.VerifyXmlChars(value);
        }
        private static void CheckNumber(double value, double min, double max, string name)
        {
            if (Double.IsNaN(value) || Double.IsInfinity(value) || value < min || value > max) throw new ArgumentOutOfRangeException(name);
        }
        private static string Num(double n) { return n.ToString("R", CultureInfo.InvariantCulture); }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("HediffCurve");
                w.WriteAttributeString("def", DefName); w.WriteAttributeString("dlc", Dlc);
                w.WriteAttributeString("lethal", Num(LethalSeverity)); w.WriteAttributeString("margin", Num(SafetyMargin));
                foreach (Stage s in Stages) { w.WriteStartElement("Stage"); w.WriteAttributeString("id", s.Id); w.WriteAttributeString("min", Num(s.MinimumSeverity)); w.WriteEndElement(); }
                foreach (RecoveryPoint p in Recovery) { w.WriteStartElement("Point"); w.WriteAttributeString("time", Num(p.Time)); w.WriteAttributeString("recovered", Num(p.Recovered)); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder();
                foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml() { return "<Snapshot digest=\"" + Digest() + "\">" + Payload() + "</Snapshot>"; }

        public static HediffStageSeverityCurveModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("Empty XML", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "Snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot");
            XmlElement curve = root.FirstChild as XmlElement;
            if (curve == null || curve.Name != "HediffCurve" || curve.Attributes.Count != 4 || !curve.HasAttribute("def") || !curve.HasAttribute("dlc") || !curve.HasAttribute("lethal") || !curve.HasAttribute("margin")) throw new FormatException("Invalid curve");
            List<Stage> stages = new List<Stage>(); List<RecoveryPoint> points = new List<RecoveryPoint>();
            foreach (XmlNode node in curve.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.ChildNodes.Count != 0 || e.Attributes.Count != 2) throw new FormatException("Invalid entry");
                if (e.Name == "Stage" && e.HasAttribute("id") && e.HasAttribute("min") && points.Count == 0) stages.Add(new Stage(e.GetAttribute("id"), Parse(e.GetAttribute("min"))));
                else if (e.Name == "Point" && e.HasAttribute("time") && e.HasAttribute("recovered")) points.Add(new RecoveryPoint(Parse(e.GetAttribute("time")), Parse(e.GetAttribute("recovered"))));
                else throw new FormatException("Invalid entry");
            }
            HediffStageSeverityCurveModel result = new HediffStageSeverityCurveModel(curve.GetAttribute("def"), curve.GetAttribute("dlc"), Parse(curve.GetAttribute("lethal")), Parse(curve.GetAttribute("margin")), stages, points);
            if (!String.Equals(root.GetAttribute("digest"), result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch");
            return result;
        }
        private static double Parse(string value) { return Double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture); }
    }
}
