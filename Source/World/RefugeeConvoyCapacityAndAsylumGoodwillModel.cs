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
    // Capacity reserves one slot for each temporary or settled person. Goodwill
    // is a cumulative one point per admission, not a native-game calculation.
    public sealed class ConvoyAsylumDestination
    {
        public string Id { get; private set; }
        public int Capacity { get; private set; }
        public int Temporary { get; private set; }
        public int Settled { get; private set; }
        public int Returned { get; private set; }
        public long Admitted { get { return (long)Temporary + Settled + Returned; } }
        public long Goodwill { get { return Admitted; } }
        public int Available { get { return Capacity - Temporary - Settled; } }

        public ConvoyAsylumDestination(string id, int capacity, int temporary, int settled, int returned)
        {
            RefugeeConvoyCapacityAndAsylumGoodwillModel.ValidateText(id, "id");
            if (capacity < 0 || temporary < 0 || settled < 0 || returned < 0 ||
                (long)temporary + settled > capacity)
                throw new ArgumentOutOfRangeException("capacity", "Invalid destination population or capacity.");
            Id = id; Capacity = capacity; Temporary = temporary; Settled = settled; Returned = returned;
        }
    }

    // Population is conserved across onboard, temporary protection, settlement,
    // and return. The destination list is the set of allowed reroute endpoints.
    public sealed class RefugeeConvoyCapacityAndAsylumGoodwillModel
    {
        private readonly ReadOnlyCollection<ConvoyAsylumDestination> destinations;
        private readonly ReadOnlyCollection<string> dlcs;
        public string ConvoyId { get; private set; }
        public string OriginCity { get; private set; }
        public string CurrentDestination { get; private set; }
        public int Population { get; private set; }
        public int Onboard { get; private set; }
        public IList<ConvoyAsylumDestination> Destinations { get { return destinations; } }
        public IList<string> Dlcs { get { return dlcs; } }
        public long TotalAdmitted { get { return (long)Population - Onboard; } }
        public long TotalGoodwill { get { return TotalAdmitted; } }

        public RefugeeConvoyCapacityAndAsylumGoodwillModel(string convoyId, string originCity,
            string currentDestination, int population, int onboard,
            IEnumerable<ConvoyAsylumDestination> destinations, IEnumerable<string> dlcs)
        {
            ValidateText(convoyId, "convoyId"); ValidateText(originCity, "originCity");
            ValidateText(currentDestination, "currentDestination");
            if (population <= 0 || onboard < 0 || onboard > population) throw new ArgumentOutOfRangeException("population");
            if (destinations == null) throw new ArgumentNullException("destinations");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<ConvoyAsylumDestination> copy = new List<ConvoyAsylumDestination>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            long admitted = 0;
            foreach (ConvoyAsylumDestination destination in destinations)
            {
                if (destination == null) throw new ArgumentException("Null destination.", "destinations");
                if (!ids.Add(destination.Id)) throw new ArgumentException("Duplicate destination.", "destinations");
                if (copy.Count >= 10000) throw new ArgumentException("Too many destinations.", "destinations");
                copy.Add(destination); admitted += destination.Admitted;
            }
            if (!ids.Contains(currentDestination)) throw new ArgumentException("Unknown destination.", "currentDestination");
            if (admitted + onboard != population) throw new ArgumentException("Population must be conserved.");
            copy.Sort(delegate(ConvoyAsylumDestination a, ConvoyAsylumDestination b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> dlcCopy = new List<string>();
            HashSet<string> dlcSet = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                if (dlc == null) throw new ArgumentNullException("dlcs");
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!dlcSet.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                dlcCopy.Add(dlc);
            }
            dlcCopy.Sort(StringComparer.Ordinal);
            ConvoyId = convoyId; OriginCity = originCity; CurrentDestination = currentDestination;
            Population = population; Onboard = onboard; this.destinations = copy.AsReadOnly(); this.dlcs = dlcCopy.AsReadOnly();
        }

        internal static void ValidateText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim() || value.Length > 128)
                throw new ArgumentException("Invalid identifier.", name);
            XmlConvert.VerifyXmlChars(value);
        }

        private ConvoyAsylumDestination Find(string id)
        {
            ValidateText(id, "id");
            foreach (ConvoyAsylumDestination destination in destinations) if (destination.Id == id) return destination;
            throw new ArgumentException("Unknown destination.", "id");
        }
        private RefugeeConvoyCapacityAndAsylumGoodwillModel Copy(string current, int onboard, IList<ConvoyAsylumDestination> next)
        { return new RefugeeConvoyCapacityAndAsylumGoodwillModel(ConvoyId, OriginCity, current, Population, onboard, next, dlcs); }
        private IList<ConvoyAsylumDestination> Replace(ConvoyAsylumDestination changed)
        {
            List<ConvoyAsylumDestination> next = new List<ConvoyAsylumDestination>();
            foreach (ConvoyAsylumDestination destination in destinations) next.Add(destination.Id == changed.Id ? changed : destination);
            return next;
        }
        public RefugeeConvoyCapacityAndAsylumGoodwillModel Reroute(string destinationId)
        {
            Find(destinationId);
            if (Onboard == 0 || destinationId == CurrentDestination) throw new InvalidOperationException("Reroute unavailable.");
            return Copy(destinationId, Onboard, destinations);
        }
        public RefugeeConvoyCapacityAndAsylumGoodwillModel Admit(int count)
        {
            ConvoyAsylumDestination d = Find(CurrentDestination);
            if (count <= 0) throw new ArgumentOutOfRangeException("count");
            if (count > Onboard || count > d.Available) throw new InvalidOperationException("Insufficient passengers or capacity.");
            return Copy(CurrentDestination, Onboard - count, Replace(new ConvoyAsylumDestination(d.Id, d.Capacity,
                checked(d.Temporary + count), d.Settled, d.Returned)));
        }
        // Only protected people may choose either outcome. Return safety and
        // consent are supplied explicitly by the caller, not inferred here.
        public RefugeeConvoyCapacityAndAsylumGoodwillModel Resolve(string destinationId, int settle, int returnHome, bool voluntary, bool returnAllowed)
        {
            ConvoyAsylumDestination d = Find(destinationId);
            if (settle < 0 || returnHome < 0 || (long)settle + returnHome == 0) throw new ArgumentOutOfRangeException("settle");
            if (!voluntary || (returnHome > 0 && !returnAllowed) || (long)settle + returnHome > d.Temporary)
                throw new InvalidOperationException("Resolution unavailable.");
            return Copy(CurrentDestination, Onboard, Replace(new ConvoyAsylumDestination(d.Id, d.Capacity,
                d.Temporary - settle - returnHome, checked(d.Settled + settle), checked(d.Returned + returnHome))));
        }
    }

    // The digest is over the normalized UTF-8 state XML and detects accidental
    // changes; it is not a signature or a guarantee of authenticity.
    public static class RefugeeConvoyCapacityAndAsylumGoodwillXml
    {
        private static string N(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string State(RefugeeConvoyCapacityAndAsylumGoodwillModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("convoy");
                w.WriteAttributeString("version", "1"); w.WriteAttributeString("id", model.ConvoyId);
                w.WriteAttributeString("origin", model.OriginCity); w.WriteAttributeString("destination", model.CurrentDestination);
                w.WriteAttributeString("population", N(model.Population)); w.WriteAttributeString("onboard", N(model.Onboard));
                foreach (string dlc in model.Dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", dlc); w.WriteEndElement(); }
                foreach (ConvoyAsylumDestination d in model.Destinations)
                {
                    w.WriteStartElement("destination"); w.WriteAttributeString("id", d.Id); w.WriteAttributeString("capacity", N(d.Capacity));
                    w.WriteAttributeString("temporary", N(d.Temporary)); w.WriteAttributeString("settled", N(d.Settled));
                    w.WriteAttributeString("returned", N(d.Returned)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return text.ToString();
        }
        public static string Digest(RefugeeConvoyCapacityAndAsylumGoodwillModel model)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(State(model)));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static string Serialize(RefugeeConvoyCapacityAndAsylumGoodwillModel model)
        { return "<snapshot digest=\"" + Digest(model) + "\">" + State(model) + "</snapshot>"; }

        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.NamespaceURI.Length != 0 || element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static int Integer(XmlElement element, string name)
        {
            string s = element.GetAttribute(name); int value;
            if (!Int32.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value) || N(value) != s)
                throw new FormatException("Invalid integer.");
            return value;
        }
        public static RefugeeConvoyCapacityAndAsylumGoodwillModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0) throw new ArgumentException("Empty XML.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 2000000; settings.IgnoreWhitespace = true;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            foreach (XmlNode node in doc.ChildNodes)
                if (node != root && node.NodeType != XmlNodeType.XmlDeclaration) throw new FormatException("Unexpected document content.");
            Attributes(root, "digest");
            string expected = root.GetAttribute("digest");
            if (expected.Length != 64) throw new FormatException("Invalid digest.");
            foreach (char c in expected) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) throw new FormatException("Invalid digest.");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot content.");
            XmlElement state = (XmlElement)root.FirstChild;
            if (state.Name != "convoy") throw new FormatException("Invalid state.");
            Attributes(state, "version", "id", "origin", "destination", "population", "onboard");
            if (state.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<string> dlcs = new List<string>(); List<ConvoyAsylumDestination> destinations = new List<ConvoyAsylumDestination>();
            foreach (XmlNode node in state.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.HasChildNodes) throw new FormatException("Invalid state content.");
                if (item.Name == "dlc") { Attributes(item, "name"); dlcs.Add(item.GetAttribute("name")); }
                else if (item.Name == "destination")
                {
                    Attributes(item, "id", "capacity", "temporary", "settled", "returned");
                    destinations.Add(new ConvoyAsylumDestination(item.GetAttribute("id"), Integer(item, "capacity"),
                        Integer(item, "temporary"), Integer(item, "settled"), Integer(item, "returned")));
                }
                else throw new FormatException("Unknown element.");
            }
            RefugeeConvoyCapacityAndAsylumGoodwillModel result = new RefugeeConvoyCapacityAndAsylumGoodwillModel(
                state.GetAttribute("id"), state.GetAttribute("origin"), state.GetAttribute("destination"),
                Integer(state, "population"), Integer(state, "onboard"), destinations, dlcs);
            if (!String.Equals(expected, Digest(result), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
