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
    public enum ReinforcementRoute { TransportPod, Caravan }

    public sealed class ReinforcementArrival
    {
        public string Nation { get; private set; }
        public ReinforcementRoute Route { get; private set; }
        public int DepartureTick { get; private set; }
        public int TravelTicks { get; private set; }
        public int ArrivalTick { get { return checked(DepartureTick + TravelTicks); } }
        public int Committed { get; private set; }
        public int Casualties { get; private set; }
        public int LossShare { get; private set; }
        public int GratitudePoints { get; private set; }

        public ReinforcementArrival(string nation, ReinforcementRoute route, int departureTick, int travelTicks, int committed, int casualties, int lossShare, int gratitudePoints)
        {
            AlliedReinforcementArrivalTimelineModel.ValidateNation(nation);
            if (route != ReinforcementRoute.TransportPod && route != ReinforcementRoute.Caravan) throw new ArgumentOutOfRangeException("route");
            if (departureTick < 0) throw new ArgumentOutOfRangeException("departureTick");
            if (travelTicks <= 0 || (long)departureTick + travelTicks > Int32.MaxValue) throw new ArgumentOutOfRangeException("travelTicks");
            if (committed <= 0 || committed > 1000000) throw new ArgumentOutOfRangeException("committed");
            if (casualties < 0 || casualties > committed) throw new ArgumentOutOfRangeException("casualties");
            if (lossShare < 0 || lossShare > 1000000) throw new ArgumentOutOfRangeException("lossShare");
            if (gratitudePoints < 0 || gratitudePoints > 1000000) throw new ArgumentOutOfRangeException("gratitudePoints");
            Nation = nation; Route = route; DepartureTick = departureTick; TravelTicks = travelTicks;
            Committed = committed; Casualties = casualties; LossShare = lossShare; GratitudePoints = gratitudePoints;
        }
        public int RemainingTicks(int nowTick)
        {
            if (nowTick < 0) throw new ArgumentOutOfRangeException("nowTick");
            return nowTick >= ArrivalTick ? 0 : ArrivalTick - nowTick;
        }
    }

    public sealed class AlliedReinforcementArrivalTimelineModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<ReinforcementArrival> arrivals;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<ReinforcementArrival> Arrivals { get { return arrivals; } }

        internal static void ValidateNation(string nation)
        {
            if (nation == null) throw new ArgumentNullException("nation");
            if (nation != "Starmound" && nation != "Irontree" && nation != "Forge" && nation != "Whitecrown" && nation != "Tidering" && nation != "Skymark") throw new ArgumentException("Unknown nation.", "nation");
        }
        private static void ValidateDlc(string dlc)
        {
            if (dlc == null) throw new ArgumentNullException("dlc");
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unknown DLC.", "dlc");
        }
        public AlliedReinforcementArrivalTimelineModel(IEnumerable<string> dlcs, IEnumerable<ReinforcementArrival> arrivals)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (arrivals == null) throw new ArgumentNullException("arrivals");
            List<string> d = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in dlcs) { ValidateDlc(item); if (!seen.Add(item)) throw new ArgumentException("Duplicate DLC.", "dlcs"); d.Add(item); }
            d.Sort(StringComparer.Ordinal);
            List<ReinforcementArrival> a = new List<ReinforcementArrival>();
            seen.Clear();
            foreach (ReinforcementArrival item in arrivals) { if (item == null) throw new ArgumentException("Null arrival.", "arrivals"); if (!seen.Add(item.Nation)) throw new ArgumentException("Duplicate nation.", "arrivals"); a.Add(item); }
            if (a.Count == 0) throw new ArgumentException("At least one arrival is required.", "arrivals");
            a.Sort(delegate(ReinforcementArrival x, ReinforcementArrival y) { return StringComparer.Ordinal.Compare(x.Nation, y.Nation); });
            this.dlcs = d.AsReadOnly(); this.arrivals = a.AsReadOnly();
        }
        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("timeline"); w.WriteAttributeString("version", "1");
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (ReinforcementArrival a in arrivals)
                {
                    w.WriteStartElement("arrival"); w.WriteAttributeString("nation", a.Nation); w.WriteAttributeString("route", a.Route.ToString());
                    w.WriteAttributeString("departure", Number(a.DepartureTick)); w.WriteAttributeString("travel", Number(a.TravelTicks));
                    w.WriteAttributeString("committed", Number(a.Committed)); w.WriteAttributeString("casualties", Number(a.Casualties));
                    w.WriteAttributeString("lossShare", Number(a.LossShare)); w.WriteAttributeString("gratitude", Number(a.GratitudePoints)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest
        {
            get { using (SHA256 hash = SHA256.Create()) { byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder b = new StringBuilder(64); foreach (byte x in bytes) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); } }
        }
        public string ToXml()
        {
            return "<reinforcement digest=\"" + Digest + "\">" + Payload() + "</reinforcement>";
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.NamespaceURI.Length != 0 || element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes or namespace.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
        }
        private static int ParseNumber(XmlElement e, string name)
        {
            int n; string value = e.GetAttribute(name);
            if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || Number(n) != value) throw new FormatException("Invalid number: " + name);
            return n;
        }
        public static AlliedReinforcementArrivalTimelineModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 100000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "reinforcement") throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid envelope.");
            XmlElement timeline = (XmlElement)root.FirstChild;
            if (timeline.Name != "timeline") throw new FormatException("Invalid timeline.");
            Attributes(timeline, "version"); if (timeline.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<string> d = new List<string>(); List<ReinforcementArrival> a = new List<ReinforcementArrival>();
            foreach (XmlNode node in timeline.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.HasChildNodes) throw new FormatException("Invalid child.");
                if (e.Name == "dlc") { Attributes(e, "name"); d.Add(e.GetAttribute("name")); }
                else if (e.Name == "arrival")
                {
                    Attributes(e, "nation", "route", "departure", "travel", "committed", "casualties", "lossShare", "gratitude");
                    ReinforcementRoute route;
                    if (e.GetAttribute("route") == "TransportPod") route = ReinforcementRoute.TransportPod;
                    else if (e.GetAttribute("route") == "Caravan") route = ReinforcementRoute.Caravan;
                    else throw new FormatException("Invalid route.");
                    a.Add(new ReinforcementArrival(e.GetAttribute("nation"), route, ParseNumber(e, "departure"), ParseNumber(e, "travel"), ParseNumber(e, "committed"), ParseNumber(e, "casualties"), ParseNumber(e, "lossShare"), ParseNumber(e, "gratitude")));
                }
                else throw new FormatException("Unknown element.");
            }
            AlliedReinforcementArrivalTimelineModel result = new AlliedReinforcementArrivalTimelineModel(d, a);
            if (!String.Equals(root.GetAttribute("digest"), result.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
