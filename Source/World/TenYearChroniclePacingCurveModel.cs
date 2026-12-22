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
    public enum ChroniclePacingPhase { Peace, Crisis }

    public sealed class ChroniclePacingYear
    {
        public int Year { get; private set; }
        public ChroniclePacingPhase Phase { get; private set; }
        public int EventDensity { get; private set; }

        // Density is an integer score from 0 to 100, not a probability.
        public ChroniclePacingYear(int year, ChroniclePacingPhase phase, int eventDensity)
        {
            if (year < 1 || year > 10) throw new ArgumentOutOfRangeException("year");
            if (phase != ChroniclePacingPhase.Peace && phase != ChroniclePacingPhase.Crisis) throw new ArgumentOutOfRangeException("phase");
            if (eventDensity < 0 || eventDensity > 100) throw new ArgumentOutOfRangeException("eventDensity");
            Year = year;
            Phase = phase;
            EventDensity = eventDensity;
        }
    }

    public sealed class TenYearChroniclePacingCurveModel
    {
        private readonly ReadOnlyCollection<ChroniclePacingYear> years;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<ChroniclePacingYear> Years { get { return years; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }

        public TenYearChroniclePacingCurveModel(IEnumerable<ChroniclePacingYear> years, IEnumerable<string> dlcs)
        {
            if (years == null) throw new ArgumentNullException("years");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            ChroniclePacingYear[] ordered = new ChroniclePacingYear[10];
            foreach (ChroniclePacingYear item in years)
            {
                if (item == null) throw new ArgumentException("Null year.", "years");
                if (ordered[item.Year - 1] != null) throw new ArgumentException("Duplicate year.", "years");
                ordered[item.Year - 1] = item;
            }
            foreach (ChroniclePacingYear item in ordered)
                if (item == null) throw new ArgumentException("All ten years are required.", "years");
            List<string> names = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string name in dlcs)
            {
                if (name == null) throw new ArgumentException("Null DLC.", "dlcs");
                if (name != "Royalty" && name != "Ideology" && name != "Biotech" && name != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(name)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                names.Add(name);
            }
            names.Sort(StringComparer.Ordinal);
            this.years = Array.AsReadOnly(ordered);
            this.dlcs = names.AsReadOnly();
        }

        public ChroniclePacingYear ForYear(int year)
        {
            if (year < 1 || year > 10) throw new ArgumentOutOfRangeException("year");
            return years[year - 1];
        }

        private string WriteXml(string digest)
        {
            StringBuilder result = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(result, settings))
            {
                writer.WriteStartElement("TenYearChroniclePacingCurve");
                writer.WriteAttributeString("version", "1");
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                writer.WriteStartElement("Dlcs");
                foreach (string name in dlcs) writer.WriteElementString("Dlc", name);
                writer.WriteEndElement();
                writer.WriteStartElement("Years");
                foreach (ChroniclePacingYear item in years)
                {
                    writer.WriteStartElement("Year");
                    writer.WriteAttributeString("number", item.Year.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("phase", item.Phase.ToString());
                    writer.WriteAttributeString("density", item.EventDensity.ToString(CultureInfo.InvariantCulture));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
                writer.WriteEndElement();
            }
            return result.ToString();
        }

        public string ComputeDigest()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(WriteXml(null));
            using (SHA256 hash = SHA256.Create())
            {
                byte[] value = hash.ComputeHash(bytes);
                StringBuilder text = new StringBuilder(64);
                foreach (byte b in value) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return text.ToString();
            }
        }

        public string ToXml() { return WriteXml(ComputeDigest()); }

        // Only the canonical representation is accepted, including the digest and element order.
        public static TenYearChroniclePacingCurveModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0) throw new ArgumentException("Empty XML.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "TenYearChroniclePacingCurve" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root or version.");
            XmlNode d = root.SelectSingleNode("Dlcs");
            XmlNode y = root.SelectSingleNode("Years");
            if (d == null || y == null) throw new FormatException("Missing sections.");
            List<string> names = new List<string>();
            foreach (XmlNode node in d.ChildNodes)
            {
                if (node.Name != "Dlc") throw new FormatException("Invalid DLC element.");
                names.Add(node.InnerText);
            }
            List<ChroniclePacingYear> items = new List<ChroniclePacingYear>();
            foreach (XmlNode node in y.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "Year") throw new FormatException("Invalid year element.");
                int number;
                int density;
                if (!int.TryParse(element.GetAttribute("number"), NumberStyles.None, CultureInfo.InvariantCulture, out number) ||
                    !int.TryParse(element.GetAttribute("density"), NumberStyles.None, CultureInfo.InvariantCulture, out density)) throw new FormatException("Invalid numeric value.");
                ChroniclePacingPhase phase;
                string phaseText = element.GetAttribute("phase");
                if (phaseText == "Peace") phase = ChroniclePacingPhase.Peace;
                else if (phaseText == "Crisis") phase = ChroniclePacingPhase.Crisis;
                else throw new FormatException("Invalid phase.");
                items.Add(new ChroniclePacingYear(number, phase, density));
            }
            TenYearChroniclePacingCurveModel model = new TenYearChroniclePacingCurveModel(items, names);
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return model;
        }
    }
}
