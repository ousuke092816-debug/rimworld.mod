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
    public enum CampaignVictoryPath
    {
        SixNationCoalitionUnity, ReductionSwarmPurification,
        GrandInheritanceArchive, ProsperousSphereMetropolis
    }

    // Each observation is supplied by the caller; the model does not verify its origin.
    public sealed class CampaignVictoryObservation
    {
        public int Day { get; private set; }
        public int AlliedNations { get; private set; }
        public int PeacefulNations { get; private set; }
        public bool CouncilConsensus { get; private set; }
        public int FrontlineNodes { get; private set; }
        public int UnpurifiedNodes { get; private set; }
        public bool Containment { get; private set; }
        public int ExchangedCultures { get; private set; }
        public int Relics { get; private set; }
        public int ResearchMilestones { get; private set; }
        public int DirectCities { get; private set; }
        public int DelegatedCities { get; private set; }
        public bool AllCitiesTierFour { get; private set; }
        public bool Stable { get; private set; }

        public CampaignVictoryObservation(int day, int alliedNations, int peacefulNations, bool councilConsensus,
            int frontlineNodes, int unpurifiedNodes, bool containment, int exchangedCultures, int relics,
            int researchMilestones, int directCities, int delegatedCities, bool allCitiesTierFour, bool stable)
        {
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            Mask(alliedNations, "alliedNations"); Mask(peacefulNations, "peacefulNations"); Mask(exchangedCultures, "exchangedCultures");
            Count(frontlineNodes, "frontlineNodes"); Count(unpurifiedNodes, "unpurifiedNodes");
            Count(relics, "relics"); Count(researchMilestones, "researchMilestones");
            Count(directCities, "directCities"); Count(delegatedCities, "delegatedCities");
            if (unpurifiedNodes > frontlineNodes || (containment && (frontlineNodes == 0 || unpurifiedNodes != 0)))
                throw new ArgumentException("Containment requires an established, fully purified frontline.");
            if (allCitiesTierFour && (directCities == 0 || delegatedCities == 0))
                throw new ArgumentException("Tier four requires both direct and delegated cities.");
            Day = day; AlliedNations = alliedNations; PeacefulNations = peacefulNations; CouncilConsensus = councilConsensus;
            FrontlineNodes = frontlineNodes; UnpurifiedNodes = unpurifiedNodes; Containment = containment;
            ExchangedCultures = exchangedCultures; Relics = relics; ResearchMilestones = researchMilestones;
            DirectCities = directCities; DelegatedCities = delegatedCities; AllCitiesTierFour = allCitiesTierFour; Stable = stable;
        }
        private static void Mask(int value, string name) { if (value < 0 || value > 63) throw new ArgumentOutOfRangeException(name); }
        private static void Count(int value, string name) { if (value < 0 || value > 1000000) throw new ArgumentOutOfRangeException(name); }
    }

    public sealed class CampaignVictoryCard
    {
        public CampaignVictoryPath Path { get; private set; }
        public int Day { get; private set; }
        public string Title { get; private set; }
        public string Summary { get; private set; }
        internal CampaignVictoryCard(CampaignVictoryPath path, int day, string title, string summary)
        { Path = path; Day = day; Title = title; Summary = summary; }
    }

    internal sealed class CampaignVictoryEvent
    {
        internal CampaignVictoryObservation Observation;
        internal CampaignVictoryPath? Claim;
    }

    // Stages are sequential: foundation, completed prerequisites, then an explicit claim.
    // A new observation can advance each path by at most one stage. Prerequisites must
    // still hold at claim time. Stability means 30 consecutive daily observations.
    public sealed class CampaignVictoryArcModel
    {
        public const int RequiredStableDays = 30;
        public const int MaximumEvents = 10000;
        private readonly List<CampaignVictoryEvent> events = new List<CampaignVictoryEvent>();
        private readonly int[] stages = new int[4];
        private readonly int[] claimDays = new int[] { -1, -1, -1, -1 };
        private CampaignVictoryObservation current;
        private int stableDays;
        internal IList<CampaignVictoryEvent> Events { get { return events.AsReadOnly(); } }
        public CampaignVictoryObservation Current { get { return current; } }
        public int StableDays { get { return stableDays; } }
        public int GetStage(CampaignVictoryPath path) { return stages[Index(path)]; }
        public int GetClaimDay(CampaignVictoryPath path) { return claimDays[Index(path)]; }
        private static int Index(CampaignVictoryPath path)
        { int i = (int)path; if (i < 0 || i >= 4) throw new ArgumentOutOfRangeException("path"); return i; }
        private void Room() { if (events.Count >= MaximumEvents) throw new InvalidOperationException("Event limit reached."); }
        private static bool Metro(CampaignVictoryObservation o)
        { return o.DirectCities > 0 && o.DelegatedCities > 0 && o.AllCitiesTierFour && o.Stable; }
        private bool Foundation(int i, CampaignVictoryObservation o)
        {
            switch (i) {
                case 0: return (o.AlliedNations & o.PeacefulNations) != 0;
                case 1: return o.FrontlineNodes > 0;
                case 2: return o.ExchangedCultures != 0;
                default: return o.DirectCities > 0 && o.DelegatedCities > 0;
            }
        }
        private bool Ready(int i, CampaignVictoryObservation o)
        {
            switch (i) {
                case 0: return o.AlliedNations == 63 && o.PeacefulNations == 63 && o.CouncilConsensus;
                case 1: return o.FrontlineNodes > 0 && o.UnpurifiedNodes == 0 && o.Containment;
                case 2: return o.ExchangedCultures == 63 && o.Relics > 0 && o.ResearchMilestones > 0;
                default: return Metro(o) && stableDays >= RequiredStableDays;
            }
        }
        public void Observe(CampaignVictoryObservation observation)
        {
            if (observation == null) throw new ArgumentNullException("observation");
            Room();
            if (current != null && observation.Day <= current.Day) throw new InvalidOperationException("Observation days must increase.");
            bool consecutive = current != null && (long)observation.Day == (long)current.Day + 1;
            stableDays = Metro(observation) ? (consecutive && Metro(current) ? Math.Min(RequiredStableDays, stableDays + 1) : 1) : 0;
            current = observation;
            for (int i = 0; i < 4; i++) {
                if (stages[i] == 0 && Foundation(i, observation)) stages[i] = 1;
                else if (stages[i] == 1 && Ready(i, observation)) stages[i] = 2;
            }
            events.Add(new CampaignVictoryEvent { Observation = observation });
        }
        public bool CanClaim(CampaignVictoryPath path)
        { int i = Index(path); return current != null && stages[i] == 2 && Ready(i, current); }
        public void Claim(CampaignVictoryPath path)
        {
            int i = Index(path); Room();
            if (!CanClaim(path)) throw new InvalidOperationException("Victory prerequisites are not satisfied.");
            stages[i] = 3; claimDays[i] = current.Day;
            events.Add(new CampaignVictoryEvent { Claim = path });
        }
        public CampaignVictoryCard CreateEpilogue(CampaignVictoryPath path, string language)
        {
            int i = Index(path);
            if (stages[i] != 3) throw new InvalidOperationException("Victory has not been claimed.");
            if (language != "en" && language != "ja") throw new ArgumentException("Language must be en or ja.", "language");
            string[] en = { "Six Nation Coalition Unity", "Reduction Swarm Purification", "Grand Inheritance Archive", "Prosperous Sphere Metropolis" };
            string[] ja = { "六国連合の統一", "還元群の浄化", "継承大書庫", "繁栄する継承圏都市" };
            string[] enSummary = { "Six nations stand together in peace under a united council.", "The frontline is purified and the swarm contained.", "Six cultures share their technologies, relics and research.", "Direct cities and delegated settlements thrive in lasting stability." };
            string[] jaSummary = { "六国は平和のうちに結ばれ、評議会は合意に至った。", "前線は浄化され、還元群は封じ込められた。", "六文化の技術、遺物、研究が継承された。", "直轄都市と委任拠点は安定の中で繁栄した。" };
            return new CampaignVictoryCard(path, claimDays[i], language == "en" ? en[i] : ja[i], language == "en" ? enSummary[i] : jaSummary[i]);
        }
    }

    // Canonical XML is deliberately strict. Digest detects corruption, not authorship.
    public static class CampaignVictoryXmlCodec
    {
        private static string N(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string B(bool value) { return value ? "1" : "0"; }
        private static void Attr(XmlWriter w, string name, string value) { w.WriteAttributeString(name, value); }
        private static string Payload(CampaignVictoryArcModel model)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings)) {
                w.WriteStartElement("Events");
                foreach (CampaignVictoryEvent e in model.Events) {
                    if (e.Observation != null) {
                        CampaignVictoryObservation o = e.Observation; w.WriteStartElement("Observe");
                        Attr(w,"day",N(o.Day)); Attr(w,"allied",N(o.AlliedNations)); Attr(w,"peaceful",N(o.PeacefulNations));
                        Attr(w,"council",B(o.CouncilConsensus)); Attr(w,"nodes",N(o.FrontlineNodes)); Attr(w,"unpurified",N(o.UnpurifiedNodes));
                        Attr(w,"containment",B(o.Containment)); Attr(w,"cultures",N(o.ExchangedCultures)); Attr(w,"relics",N(o.Relics));
                        Attr(w,"research",N(o.ResearchMilestones)); Attr(w,"direct",N(o.DirectCities)); Attr(w,"delegated",N(o.DelegatedCities));
                        Attr(w,"tier4",B(o.AllCitiesTierFour)); Attr(w,"stable",B(o.Stable)); w.WriteEndElement();
                    } else { w.WriteStartElement("Claim"); Attr(w,"path",e.Claim.Value.ToString()); w.WriteEndElement(); }
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string StateDigest(CampaignVictoryArcModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            byte[] bytes = Encoding.UTF8.GetBytes(Payload(model));
            using (SHA256 sha = SHA256.Create()) {
                byte[] hash = sha.ComputeHash(bytes); StringBuilder result = new StringBuilder(64);
                foreach (byte value in hash) result.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static string Serialize(CampaignVictoryArcModel model)
        { return "<CampaignVictory version=\"1\" StateDigest=\"" + StateDigest(model) + "\">" + Payload(model) + "</CampaignVictory>"; }
        private static int Int(XmlElement e, string name)
        {
            int value; string s = e.GetAttribute(name);
            if (!Int32.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value) || N(value) != s) throw new FormatException("Invalid integer: " + name);
            return value;
        }
        private static bool Bool(XmlElement e, string name)
        { string s = e.GetAttribute(name); if (s == "1") return true; if (s == "0") return false; throw new FormatException("Invalid boolean: " + name); }
        public static CampaignVictoryArcModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 4000000) throw new FormatException("XML limit exceeded.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "CampaignVictory" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            XmlElement list = root.FirstChild as XmlElement;
            if (list == null || list.Name != "Events") throw new FormatException("Invalid events.");
            CampaignVictoryArcModel model = new CampaignVictoryArcModel();
            foreach (XmlNode node in list.ChildNodes) {
                XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Invalid event.");
                if (e.Name == "Observe") {
                    model.Observe(new CampaignVictoryObservation(Int(e,"day"),Int(e,"allied"),Int(e,"peaceful"),Bool(e,"council"),
                        Int(e,"nodes"),Int(e,"unpurified"),Bool(e,"containment"),Int(e,"cultures"),Int(e,"relics"),Int(e,"research"),
                        Int(e,"direct"),Int(e,"delegated"),Bool(e,"tier4"),Bool(e,"stable")));
                } else if (e.Name == "Claim") {
                    string name = e.GetAttribute("path"); CampaignVictoryPath path;
                    if (!Enum.TryParse<CampaignVictoryPath>(name, false, out path) || path.ToString() != name) throw new FormatException("Invalid path.");
                    model.Claim(path);
                } else throw new FormatException("Unknown event.");
            }
            if (!String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return model;
        }
    }
}
