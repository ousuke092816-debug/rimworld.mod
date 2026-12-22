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
    // Scores and weights use the inclusive range 0..100. Roads are undirected.
    public sealed class AtlasSafetySite
    {
        public string Id { get; private set; }
        public int BaseSafety { get; private set; }
        public int SwarmPressure { get; private set; }
        public int SeasonalHazard { get; private set; }
        public AtlasSafetySite(string id, int baseSafety, int swarmPressure, int seasonalHazard)
        {
            WorldAtlasSafetyHeatMapModel.CheckId(id);
            WorldAtlasSafetyHeatMapModel.CheckScore(baseSafety);
            WorldAtlasSafetyHeatMapModel.CheckScore(swarmPressure);
            WorldAtlasSafetyHeatMapModel.CheckScore(seasonalHazard);
            Id = id; BaseSafety = baseSafety; SwarmPressure = swarmPressure; SeasonalHazard = seasonalHazard;
        }
        public int Safety(int pressureWeight, int hazardWeight)
        {
            WorldAtlasSafetyHeatMapModel.CheckScore(pressureWeight);
            WorldAtlasSafetyHeatMapModel.CheckScore(hazardWeight);
            int penalty = (SwarmPressure * pressureWeight + SeasonalHazard * hazardWeight + 50) / 100;
            return Math.Max(0, BaseSafety - penalty);
        }
    }

    public sealed class AtlasSafetyRoad
    {
        public string From { get; private set; }
        public string To { get; private set; }
        public AtlasSafetySite Conditions { get; private set; }
        public AtlasSafetyRoad(string from, string to, int baseSafety, int swarmPressure, int seasonalHazard)
        {
            WorldAtlasSafetyHeatMapModel.CheckId(from); WorldAtlasSafetyHeatMapModel.CheckId(to);
            if (String.Equals(from, to, StringComparison.Ordinal)) throw new ArgumentException("Road endpoints must differ.");
            if (String.CompareOrdinal(from, to) > 0) { string t = from; from = to; to = t; }
            From = from; To = to; Conditions = new AtlasSafetySite(from, baseSafety, swarmPressure, seasonalHazard);
        }
    }

    public sealed class WorldAtlasSafetyHeatMapModel
    {
        private readonly ReadOnlyCollection<AtlasSafetySite> cities;
        private readonly ReadOnlyCollection<AtlasSafetyRoad> roads;
        private readonly ReadOnlyCollection<string> dlcs;
        public IList<AtlasSafetySite> Cities { get { return cities; } }
        public IList<AtlasSafetyRoad> Roads { get { return roads; } }
        public IList<string> Dlcs { get { return dlcs; } }
        public int PressureWeight { get; private set; }
        public int HazardWeight { get; private set; }

        internal static void CheckId(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length == 0 || id != id.Trim()) throw new ArgumentException("Invalid identifier.");
            XmlConvert.VerifyXmlChars(id);
        }
        internal static void CheckScore(int value)
        {
            if (value < 0 || value > 100) throw new ArgumentOutOfRangeException("value");
        }
        public WorldAtlasSafetyHeatMapModel(IEnumerable<AtlasSafetySite> cities, IEnumerable<AtlasSafetyRoad> roads, IEnumerable<string> dlcs, int pressureWeight, int hazardWeight)
        {
            if (cities == null) throw new ArgumentNullException("cities");
            if (roads == null) throw new ArgumentNullException("roads");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            CheckScore(pressureWeight); CheckScore(hazardWeight);
            PressureWeight = pressureWeight; HazardWeight = hazardWeight;
            List<AtlasSafetySite> cs = new List<AtlasSafetySite>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (AtlasSafetySite c in cities) { if (c == null || !ids.Add(c.Id)) throw new ArgumentException("Null or duplicate city."); cs.Add(c); }
            if (cs.Count != 24) throw new ArgumentException("Exactly 24 cities are required.");
            cs.Sort(delegate(AtlasSafetySite a, AtlasSafetySite b) { return String.CompareOrdinal(a.Id, b.Id); });
            List<AtlasSafetyRoad> rs = new List<AtlasSafetyRoad>();
            HashSet<string> pairs = new HashSet<string>(StringComparer.Ordinal);
            foreach (AtlasSafetyRoad r in roads)
            {
                if (r == null || !ids.Contains(r.From) || !ids.Contains(r.To)) throw new ArgumentException("Invalid road.");
                string key = r.From.Length.ToString(CultureInfo.InvariantCulture) + ":" + r.From + r.To;
                if (!pairs.Add(key)) throw new ArgumentException("Duplicate road.");
                rs.Add(r);
            }
            rs.Sort(delegate(AtlasSafetyRoad a, AtlasSafetyRoad b) { int c = String.CompareOrdinal(a.From, b.From); return c != 0 ? c : String.CompareOrdinal(a.To, b.To); });
            List<string> ds = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs)
            {
                if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unsupported DLC.");
                if (!seen.Add(d)) throw new ArgumentException("Duplicate DLC."); ds.Add(d);
            }
            ds.Sort(StringComparer.Ordinal); this.cities = cs.AsReadOnly(); this.roads = rs.AsReadOnly(); this.dlcs = ds.AsReadOnly();
        }
        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static void SiteAttributes(XmlWriter w, AtlasSafetySite s)
        {
            w.WriteAttributeString("base", Number(s.BaseSafety)); w.WriteAttributeString("pressure", Number(s.SwarmPressure)); w.WriteAttributeString("hazard", Number(s.SeasonalHazard));
        }
        private string Write(string digest)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("atlasSafety"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("pressureWeight", Number(PressureWeight)); w.WriteAttributeString("hazardWeight", Number(HazardWeight));
                if (digest != null) w.WriteAttributeString("sha256", digest);
                w.WriteStartElement("dlcs"); foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("id", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("cities"); foreach (AtlasSafetySite c in cities) { w.WriteStartElement("city"); w.WriteAttributeString("id", c.Id); SiteAttributes(w, c); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("roads"); foreach (AtlasSafetyRoad r in roads) { w.WriteStartElement("road"); w.WriteAttributeString("from", r.From); w.WriteAttributeString("to", r.To); SiteAttributes(w, r.Conditions); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest { get { using (SHA256 h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(Write(null)))).Replace("-", "").ToLowerInvariant(); } }
        public string ToXml() { return Write(Digest); }

        private static void Shape(XmlElement e, string name, params string[] attributes)
        {
            if (e.Name != name || e.NamespaceURI.Length != 0 || e.Attributes.Count != attributes.Length) throw new FormatException("Unexpected XML element or attributes.");
            foreach (string a in attributes) if (!e.HasAttribute(a)) throw new FormatException("Missing XML attribute.");
        }
        private static int ReadScore(XmlElement e, string name)
        {
            int n; string s = e.GetAttribute(name);
            if (!Int32.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n) || Number(n) != s) throw new FormatException("Invalid number.");
            CheckScore(n); return n;
        }
        private static List<XmlElement> Children(XmlElement e)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode n in e.ChildNodes) { XmlElement child = n as XmlElement; if (child == null) throw new FormatException("Unexpected XML content."); result.Add(child); }
            return result;
        }
        public static WorldAtlasSafetyHeatMapModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000; settings.IgnoreWhitespace = true;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader r = XmlReader.Create(new StringReader(xml), settings)) doc.Load(r);
            XmlElement root = doc.DocumentElement; if (root == null) throw new FormatException("Missing root.");
            Shape(root, "atlasSafety", "version", "pressureWeight", "hazardWeight", "sha256");
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<XmlElement> groups = Children(root); if (groups.Count != 3) throw new FormatException("Invalid groups.");
            Shape(groups[0], "dlcs"); Shape(groups[1], "cities"); Shape(groups[2], "roads");
            List<string> ds = new List<string>(); List<AtlasSafetySite> cs = new List<AtlasSafetySite>(); List<AtlasSafetyRoad> rs = new List<AtlasSafetyRoad>();
            foreach (XmlElement e in Children(groups[0])) { Shape(e, "dlc", "id"); if (Children(e).Count != 0) throw new FormatException(); ds.Add(e.GetAttribute("id")); }
            foreach (XmlElement e in Children(groups[1])) { Shape(e, "city", "id", "base", "pressure", "hazard"); if (Children(e).Count != 0) throw new FormatException(); cs.Add(new AtlasSafetySite(e.GetAttribute("id"), ReadScore(e, "base"), ReadScore(e, "pressure"), ReadScore(e, "hazard"))); }
            foreach (XmlElement e in Children(groups[2])) { Shape(e, "road", "from", "to", "base", "pressure", "hazard"); if (Children(e).Count != 0) throw new FormatException(); rs.Add(new AtlasSafetyRoad(e.GetAttribute("from"), e.GetAttribute("to"), ReadScore(e, "base"), ReadScore(e, "pressure"), ReadScore(e, "hazard"))); }
            WorldAtlasSafetyHeatMapModel model = new WorldAtlasSafetyHeatMapModel(cs, rs, ds, ReadScore(root, "pressureWeight"), ReadScore(root, "hazardWeight"));
            if (!String.Equals(model.Digest, root.GetAttribute("sha256"), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
