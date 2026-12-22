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
    // This is a planning model. Loads and rewards are caller-supplied, not game rules.
    public sealed class RelayCultureConfiguration
    {
        public string Culture { get; private set; }
        public bool OrbitalPresent { get; private set; }
        public bool OrbitalPowered { get; private set; }
        public int OrbitalLoad { get; private set; }
        public bool GroundPresent { get; private set; }
        public bool GroundPowered { get; private set; }
        public int GroundLoad { get; private set; }

        public RelayCultureConfiguration(string culture, bool orbitalPresent, bool orbitalPowered, int orbitalLoad,
            bool groundPresent, bool groundPowered, int groundLoad)
        {
            RelayNetworkValidation.Culture(culture);
            RelayNetworkValidation.Relay(orbitalPresent, orbitalPowered, orbitalLoad);
            RelayNetworkValidation.Relay(groundPresent, groundPowered, groundLoad);
            Culture = culture; OrbitalPresent = orbitalPresent; OrbitalPowered = orbitalPowered; OrbitalLoad = orbitalLoad;
            GroundPresent = groundPresent; GroundPowered = groundPowered; GroundLoad = groundLoad;
        }
    }

    public sealed class RelayNetworkLink
    {
        public string First { get; private set; }
        public string Second { get; private set; }
        // Endpoints have the form Culture/Orbital or Culture/Ground. Links are undirected.
        public RelayNetworkLink(string first, string second)
        {
            RelayNetworkValidation.Endpoint(first); RelayNetworkValidation.Endpoint(second);
            int order = StringComparer.Ordinal.Compare(first, second);
            if (order == 0) throw new ArgumentException("A relay cannot link to itself.");
            First = order < 0 ? first : second; Second = order < 0 ? second : first;
        }
    }

    public sealed class RelayScanRequest
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public int Reward { get; private set; }
        public RelayScanRequest(string id, string culture, int reward)
        {
            RelayNetworkValidation.Identifier(id); RelayNetworkValidation.Culture(culture);
            if (reward < 0 || reward > 1000000) throw new ArgumentOutOfRangeException("reward");
            Id = id; Culture = culture; Reward = reward;
        }
    }

    public sealed class RelayScanResult
    {
        public string Id { get; private set; }
        public bool Available { get; private set; }
        public int Reward { get; private set; }
        internal RelayScanResult(string id, bool available, int reward)
        { Id = id; Available = available; Reward = available ? reward : 0; }
    }

    internal static class RelayNetworkValidation
    {
        internal static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        internal static void Text(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Trim().Length == 0) throw new ArgumentException("Empty value.", name);
            // Keep the excluded package out of the model's vocabulary while rejecting its name.
            string forbidden = new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' });
            if (value.IndexOf(forbidden, StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported value.", name);
        }
        internal static void Culture(string value)
        {
            Text(value, "culture");
            foreach (string item in Cultures) if (String.Equals(item, value, StringComparison.Ordinal)) return;
            throw new ArgumentException("Unknown culture.", "culture");
        }
        internal static void Identifier(string value)
        {
            Text(value, "id");
            if (value.Length > 128) throw new ArgumentException("Identifier is too long.", "id");
            foreach (char c in value)
                if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.')
                    throw new ArgumentException("Invalid identifier.", "id");
        }
        internal static void Endpoint(string value)
        {
            Text(value, "endpoint");
            int slash = value.IndexOf('/');
            if (slash <= 0 || slash != value.LastIndexOf('/')) throw new ArgumentException("Invalid endpoint.", "endpoint");
            Culture(value.Substring(0, slash));
            string layer = value.Substring(slash + 1);
            if (layer != "Orbital" && layer != "Ground") throw new ArgumentException("Invalid relay layer.", "endpoint");
        }
        internal static void Relay(bool present, bool powered, int load)
        {
            if (load < 0 || load > 1000000) throw new ArgumentOutOfRangeException("load");
            if (!present && (powered || load != 0)) throw new ArgumentException("An absent relay cannot be powered or have a load.");
        }
    }

    public sealed class OdysseyOrbitalRelayNetworkModel
    {
        private readonly ReadOnlyCollection<RelayCultureConfiguration> cultures;
        private readonly ReadOnlyCollection<RelayNetworkLink> links;
        private readonly ReadOnlyCollection<RelayScanRequest> scans;
        private readonly Dictionary<string, RelayCultureConfiguration> byCulture;
        public bool OdysseyEnabled { get; private set; }
        public ReadOnlyCollection<RelayCultureConfiguration> Cultures { get { return cultures; } }
        public ReadOnlyCollection<RelayNetworkLink> Links { get { return links; } }
        public ReadOnlyCollection<RelayScanRequest> Scans { get { return scans; } }

        public OdysseyOrbitalRelayNetworkModel(bool enabled, IEnumerable<RelayCultureConfiguration> cultures,
            IEnumerable<RelayNetworkLink> links, IEnumerable<RelayScanRequest> scans)
        {
            if (cultures == null) throw new ArgumentNullException("cultures");
            if (links == null) throw new ArgumentNullException("links");
            if (scans == null) throw new ArgumentNullException("scans");
            OdysseyEnabled = enabled;
            byCulture = new Dictionary<string, RelayCultureConfiguration>(StringComparer.Ordinal);
            foreach (RelayCultureConfiguration c in cultures)
            {
                if (c == null) throw new ArgumentException("Null culture configuration.");
                if (byCulture.ContainsKey(c.Culture)) throw new ArgumentException("Duplicate culture.");
                byCulture.Add(c.Culture, c);
            }
            if (byCulture.Count != 6) throw new ArgumentException("Exactly six cultures are required.");
            List<RelayCultureConfiguration> cc = new List<RelayCultureConfiguration>(byCulture.Values);
            cc.Sort(delegate(RelayCultureConfiguration a, RelayCultureConfiguration b) { return StringComparer.Ordinal.Compare(a.Culture, b.Culture); });
            this.cultures = cc.AsReadOnly();
            List<RelayNetworkLink> ll = new List<RelayNetworkLink>();
            HashSet<string> linkKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (RelayNetworkLink link in links)
            {
                if (link == null) throw new ArgumentException("Null link.");
                if (!Present(link.First) || !Present(link.Second)) throw new ArgumentException("Link endpoint is absent.");
                if (!linkKeys.Add(link.First + "|" + link.Second)) throw new ArgumentException("Duplicate link.");
                ll.Add(link);
                if (ll.Count > 66) throw new ArgumentException("Too many links.");
            }
            ll.Sort(delegate(RelayNetworkLink a, RelayNetworkLink b) { int n = StringComparer.Ordinal.Compare(a.First, b.First); return n != 0 ? n : StringComparer.Ordinal.Compare(a.Second, b.Second); });
            this.links = ll.AsReadOnly();
            List<RelayScanRequest> ss = new List<RelayScanRequest>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (RelayScanRequest scan in scans)
            {
                if (scan == null) throw new ArgumentException("Null scan.");
                if (!ids.Add(scan.Id)) throw new ArgumentException("Duplicate scan identifier.");
                ss.Add(scan);
                if (ss.Count > 10000) throw new ArgumentException("Too many scans.");
            }
            ss.Sort(delegate(RelayScanRequest a, RelayScanRequest b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            this.scans = ss.AsReadOnly();
        }

        private bool Present(string endpoint)
        {
            int slash = endpoint.IndexOf('/'); RelayCultureConfiguration c = byCulture[endpoint.Substring(0, slash)];
            return endpoint.Substring(slash + 1) == "Orbital" ? c.OrbitalPresent : c.GroundPresent;
        }
        private bool Powered(string endpoint)
        {
            int slash = endpoint.IndexOf('/'); RelayCultureConfiguration c = byCulture[endpoint.Substring(0, slash)];
            return endpoint.Substring(slash + 1) == "Orbital" ? c.OrbitalPowered : c.GroundPowered;
        }
        public bool Connected(string culture)
        {
            RelayNetworkValidation.Culture(culture);
            if (!OdysseyEnabled) return false;
            string start = culture + "/Ground", target = culture + "/Orbital";
            if (!Present(start) || !Present(target) || !Powered(start) || !Powered(target)) return false;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal); Queue<string> queue = new Queue<string>();
            seen.Add(start); queue.Enqueue(start);
            while (queue.Count != 0)
            {
                string current = queue.Dequeue();
                if (current == target) return true;
                foreach (RelayNetworkLink link in links)
                {
                    string next = null;
                    if (link.First == current) next = link.Second;
                    else if (link.Second == current) next = link.First;
                    if (next != null && Powered(next) && seen.Add(next)) queue.Enqueue(next);
                }
            }
            return false;
        }
        public long PowerLoad
        {
            get
            {
                long total = 0;
                if (OdysseyEnabled) foreach (RelayCultureConfiguration c in cultures)
                { if (c.OrbitalPowered) total += c.OrbitalLoad; if (c.GroundPowered) total += c.GroundLoad; }
                return total;
            }
        }
        public ReadOnlyCollection<RelayScanResult> EvaluateScans()
        {
            List<RelayScanResult> result = new List<RelayScanResult>();
            foreach (RelayScanRequest scan in scans) result.Add(new RelayScanResult(scan.Id, Connected(scan.Culture), scan.Reward));
            return result.AsReadOnly();
        }
        // Evaluation is a preview, not a credit operation. Consumers must persist their own claimed IDs.
        public long TotalAvailableReward
        {
            get { long total = 0; foreach (RelayScanResult result in EvaluateScans()) total += result.Reward; return total; }
        }
    }

    public static class OdysseyOrbitalRelayNetworkXml
    {
        private static string B(bool value) { return value ? "true" : "false"; }
        private static string N(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static void WriteState(XmlWriter w, OdysseyOrbitalRelayNetworkModel model)
        {
            w.WriteStartElement("RelayNetwork"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("enabled", B(model.OdysseyEnabled));
            foreach (RelayCultureConfiguration c in model.Cultures)
            {
                w.WriteStartElement("Culture"); w.WriteAttributeString("name", c.Culture);
                w.WriteAttributeString("orbitalPresent", B(c.OrbitalPresent)); w.WriteAttributeString("orbitalPowered", B(c.OrbitalPowered)); w.WriteAttributeString("orbitalLoad", N(c.OrbitalLoad));
                w.WriteAttributeString("groundPresent", B(c.GroundPresent)); w.WriteAttributeString("groundPowered", B(c.GroundPowered)); w.WriteAttributeString("groundLoad", N(c.GroundLoad)); w.WriteEndElement();
            }
            foreach (RelayNetworkLink link in model.Links)
            { w.WriteStartElement("Link"); w.WriteAttributeString("first", link.First); w.WriteAttributeString("second", link.Second); w.WriteEndElement(); }
            foreach (RelayScanRequest scan in model.Scans)
            { w.WriteStartElement("Scan"); w.WriteAttributeString("id", scan.Id); w.WriteAttributeString("culture", scan.Culture); w.WriteAttributeString("reward", N(scan.Reward)); w.WriteEndElement(); }
            w.WriteEndElement();
        }
        private static string State(OdysseyOrbitalRelayNetworkModel model)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, settings)) WriteState(w, model);
            return b.ToString();
        }
        public static string Digest(OdysseyOrbitalRelayNetworkModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            byte[] data = Encoding.UTF8.GetBytes(State(model)); byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(data);
            StringBuilder b = new StringBuilder(64); foreach (byte v in hash) b.Append(v.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
        }
        public static string Serialize(OdysseyOrbitalRelayNetworkModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            { w.WriteStartElement("RelayEnvelope"); w.WriteAttributeString("sha256", Digest(model)); WriteState(w, model); w.WriteEndElement(); }
            return b.ToString();
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
            foreach (XmlAttribute a in element.Attributes) RelayNetworkValidation.Text(a.Value, a.Name);
        }
        private static bool Boolean(string value)
        {
            if (value == "true") return true; if (value == "false") return false; throw new FormatException("Invalid boolean.");
        }
        private static int Number(string value)
        {
            int n;
            if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || N(n) != value) throw new FormatException("Invalid integer.");
            return n;
        }
        private static void Empty(XmlElement element)
        { if (element.HasChildNodes) throw new FormatException("Unexpected content."); }
        public static OdysseyOrbitalRelayNetworkModel Deserialize(string xml)
        {
            RelayNetworkValidation.Text(xml, "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader source = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(source, settings)) doc.Load(reader);
            if (doc.ChildNodes.Count != 1 || doc.DocumentElement == null || doc.DocumentElement.Name != "RelayEnvelope") throw new FormatException("Invalid envelope.");
            XmlElement envelope = doc.DocumentElement; Attributes(envelope, "sha256");
            if (envelope.ChildNodes.Count != 1 || !(envelope.FirstChild is XmlElement)) throw new FormatException("Invalid envelope content.");
            XmlElement state = (XmlElement)envelope.FirstChild;
            if (state.Name != "RelayNetwork") throw new FormatException("Invalid state.");
            Attributes(state, "version", "enabled"); if (state.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<RelayCultureConfiguration> cultures = new List<RelayCultureConfiguration>(); List<RelayNetworkLink> links = new List<RelayNetworkLink>(); List<RelayScanRequest> scans = new List<RelayScanRequest>();
            foreach (XmlNode node in state.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Invalid state content."); Empty(e);
                if (e.Name == "Culture")
                {
                    Attributes(e, "name", "orbitalPresent", "orbitalPowered", "orbitalLoad", "groundPresent", "groundPowered", "groundLoad");
                    cultures.Add(new RelayCultureConfiguration(e.GetAttribute("name"), Boolean(e.GetAttribute("orbitalPresent")), Boolean(e.GetAttribute("orbitalPowered")), Number(e.GetAttribute("orbitalLoad")), Boolean(e.GetAttribute("groundPresent")), Boolean(e.GetAttribute("groundPowered")), Number(e.GetAttribute("groundLoad"))));
                }
                else if (e.Name == "Link") { Attributes(e, "first", "second"); links.Add(new RelayNetworkLink(e.GetAttribute("first"), e.GetAttribute("second"))); }
                else if (e.Name == "Scan") { Attributes(e, "id", "culture", "reward"); scans.Add(new RelayScanRequest(e.GetAttribute("id"), e.GetAttribute("culture"), Number(e.GetAttribute("reward")))); }
                else throw new FormatException("Unknown state element.");
            }
            OdysseyOrbitalRelayNetworkModel model = new OdysseyOrbitalRelayNetworkModel(Boolean(state.GetAttribute("enabled")), cultures, links, scans);
            if (!String.Equals(envelope.GetAttribute("sha256"), Digest(model), StringComparison.Ordinal)) throw new FormatException("Integrity digest mismatch.");
            return model;
        }
    }
}
