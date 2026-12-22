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
    // Pure planning model. The caller owns the real inventory, diplomacy and delivery.
    public sealed class CooperativeTechPact
    {
        public string ResearchId { get; private set; }
        public string CultureA { get; private set; }
        public string CultureB { get; private set; }
        public string UnlockId { get; private set; }
        public bool PrototypeIsItem { get; private set; }
        public int RequiredGoodwill { get { return 10; } }
        public int SilverFee { get { return 150; } }

        internal CooperativeTechPact(string researchId, string a, string b, string unlockId, bool item)
        {
            ResearchId = researchId; CultureA = a; CultureB = b; UnlockId = unlockId; PrototypeIsItem = item;
        }
    }

    public sealed class CooperativeTechSigning
    {
        public string ResearchId { get; private set; }
        public int GoodwillA { get; private set; }
        public int GoodwillB { get; private set; }
        public int SilverPaid { get; private set; }
        public string PrototypeId { get; private set; }
        public int PrototypeCount { get; private set; }
        public string AdditionalMaterialId { get; private set; }
        public int AdditionalMaterialCount { get; private set; }

        internal CooperativeTechSigning(CooperativeTechPact pact, int a, int b, int paid)
        {
            ResearchId = pact.ResearchId; GoodwillA = a; GoodwillB = b; SilverPaid = paid;
            PrototypeId = pact.PrototypeIsItem ? pact.UnlockId : "Steel";
            PrototypeCount = pact.PrototypeIsItem ? 1 : 45;
            AdditionalMaterialId = pact.PrototypeIsItem ? String.Empty : "ComponentIndustrial";
            AdditionalMaterialCount = pact.PrototypeIsItem ? 0 : 2;
        }
    }

    public sealed class CooperativeTechExchangeGraphModel
    {
        private static readonly CooperativeTechPact[] Catalog = new CooperativeTechPact[] {
            new CooperativeTechPact("INH_ExchangeResearch_repair_barricade", "starmound", "irontree", "INH_Exch_RepairBarricade", false),
            new CooperativeTechPact("INH_ExchangeResearch_firing_emplacement", "forge", "skymark", "INH_Exch_FiringEmplacement", false),
            new CooperativeTechPact("INH_ExchangeResearch_heavy_forged_fortress_door", "starmound", "forge", "INH_Exch_HeavyForgedFortressDoor", false),
            new CooperativeTechPact("INH_ExchangeResearch_purifying_cultivation_tank", "irontree", "tidering", "INH_Exch_PurifyingCultivationTank", false),
            new CooperativeTechPact("INH_ExchangeResearch_coastal_scout_gear", "whitecrown", "tidering", "INH_Exch_CoastalScoutGear", true),
            new CooperativeTechPact("INH_ExchangeResearch_observation_patrol_tower", "whitecrown", "skymark", "INH_Exch_ObservationPatrolTower", false)
        };
        private readonly Dictionary<string, ReadOnlyCollection<string>> dependencies;
        private readonly ReadOnlyCollection<CooperativeTechSigning> signings;
        private readonly int initialSilver;
        public int Silver { get; private set; }
        public int InitialSilver { get { return initialSilver; } }
        public ReadOnlyCollection<CooperativeTechSigning> Signings { get { return signings; } }
        public static ReadOnlyCollection<CooperativeTechPact> Pacts { get { return Array.AsReadOnly((CooperativeTechPact[])Catalog.Clone()); } }

        // Unspecified nodes have no prerequisites; edges are supplied explicitly, never invented.
        public CooperativeTechExchangeGraphModel(int silver, IDictionary<string, IEnumerable<string>> prerequisites)
            : this(silver, ValidateGraph(prerequisites), new List<CooperativeTechSigning>(), silver) { }

        private CooperativeTechExchangeGraphModel(int initial, Dictionary<string, ReadOnlyCollection<string>> graph, List<CooperativeTechSigning> records, int silver)
        {
            if (initial < 0) throw new ArgumentOutOfRangeException("silver");
            initialSilver = initial; dependencies = graph; signings = records.AsReadOnly(); Silver = silver;
        }

        private static CooperativeTechPact Find(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length == 0 || id.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid research identifier.", "id");
            foreach (CooperativeTechPact pact in Catalog) if (String.Equals(pact.ResearchId, id, StringComparison.Ordinal)) return pact;
            throw new ArgumentException("Unknown research identifier.", "id");
        }

        private static Dictionary<string, ReadOnlyCollection<string>> ValidateGraph(IDictionary<string, IEnumerable<string>> input)
        {
            if (input == null) throw new ArgumentNullException("prerequisites");
            Dictionary<string, ReadOnlyCollection<string>> result = new Dictionary<string, ReadOnlyCollection<string>>(StringComparer.Ordinal);
            foreach (CooperativeTechPact pact in Catalog) result.Add(pact.ResearchId, new List<string>().AsReadOnly());
            foreach (KeyValuePair<string, IEnumerable<string>> entry in input)
            {
                Find(entry.Key);
                if (entry.Value == null) throw new ArgumentNullException("prerequisites");
                List<string> list = new List<string>();
                foreach (string id in entry.Value)
                {
                    Find(id);
                    if (list.Contains(id)) throw new ArgumentException("Duplicate prerequisite.");
                    list.Add(id);
                }
                list.Sort(StringComparer.Ordinal);
                result[entry.Key] = list.AsReadOnly();
            }
            Dictionary<string, int> marks = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (CooperativeTechPact pact in Catalog) Visit(pact.ResearchId, result, marks);
            return result;
        }

        private static void Visit(string id, Dictionary<string, ReadOnlyCollection<string>> graph, Dictionary<string, int> marks)
        {
            int mark;
            if (marks.TryGetValue(id, out mark)) { if (mark == 1) throw new ArgumentException("Research dependencies contain a cycle."); return; }
            marks.Add(id, 1);
            foreach (string parent in graph[id]) Visit(parent, graph, marks);
            marks[id] = 2;
        }

        public ReadOnlyCollection<string> Prerequisites(string researchId) { return dependencies[Find(researchId).ResearchId]; }
        public bool IsSigned(string researchId)
        {
            Find(researchId);
            foreach (CooperativeTechSigning signing in signings) if (signing.ResearchId == researchId) return true;
            return false;
        }

        public CooperativeTechExchangeGraphModel Sign(string researchId, int goodwillA, int goodwillB)
        {
            CooperativeTechPact pact = Find(researchId);
            if (goodwillA < -100 || goodwillA > 100) throw new ArgumentOutOfRangeException("goodwillA");
            if (goodwillB < -100 || goodwillB > 100) throw new ArgumentOutOfRangeException("goodwillB");
            if (IsSigned(researchId)) throw new InvalidOperationException("Pact already signed.");
            foreach (string prerequisite in dependencies[researchId]) if (!IsSigned(prerequisite)) throw new InvalidOperationException("Research prerequisite not signed.");
            int paid = goodwillA >= pact.RequiredGoodwill && goodwillB >= pact.RequiredGoodwill ? 0 : pact.SilverFee;
            if (Silver < paid) throw new InvalidOperationException("Insufficient silver.");
            List<CooperativeTechSigning> next = new List<CooperativeTechSigning>(signings);
            next.Add(new CooperativeTechSigning(pact, goodwillA, goodwillB, paid));
            return new CooperativeTechExchangeGraphModel(initialSilver, dependencies, next, Silver - paid);
        }

        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static int ParseNumber(string s) { return Int32.Parse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder builder = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(builder, settings))
            {
                writer.WriteStartElement("state"); writer.WriteAttributeString("initialSilver", Number(initialSilver));
                List<string> ids = new List<string>(dependencies.Keys); ids.Sort(StringComparer.Ordinal);
                foreach (string id in ids)
                {
                    writer.WriteStartElement("research"); writer.WriteAttributeString("id", id);
                    foreach (string parent in dependencies[id]) { writer.WriteStartElement("requires"); writer.WriteAttributeString("id", parent); writer.WriteEndElement(); }
                    writer.WriteEndElement();
                }
                foreach (CooperativeTechSigning signing in signings)
                {
                    writer.WriteStartElement("signed"); writer.WriteAttributeString("id", signing.ResearchId);
                    writer.WriteAttributeString("a", Number(signing.GoodwillA)); writer.WriteAttributeString("b", Number(signing.GoodwillB));
                    writer.WriteAttributeString("paid", Number(signing.SilverPaid)); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return builder.ToString();
        }

        private static string Hash(string text)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text)); StringBuilder result = new StringBuilder();
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public string ToXml()
        {
            string payload = Payload();
            return "<exchange version=\"1\" sha256=\"" + Hash(payload) + "\">" + payload + "</exchange>";
        }

        public static CooperativeTechExchangeGraphModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader text = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(text, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "exchange" || root.GetAttribute("version") != "1") throw new FormatException("Invalid exchange document.");
            XmlElement state = root.SelectSingleNode("state") as XmlElement;
            if (state == null || !String.Equals(root.GetAttribute("sha256"), Hash(state.OuterXml), StringComparison.Ordinal)) throw new FormatException("Integrity check failed.");
            Dictionary<string, IEnumerable<string>> graph = new Dictionary<string, IEnumerable<string>>(StringComparer.Ordinal);
            List<XmlElement> events = new List<XmlElement>();
            foreach (XmlNode node in state.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null) throw new FormatException("Invalid state content.");
                if (element.Name == "research")
                {
                    List<string> parents = new List<string>();
                    foreach (XmlNode child in element.ChildNodes) { XmlElement p = child as XmlElement; if (p == null || p.Name != "requires") throw new FormatException("Invalid prerequisite."); parents.Add(p.GetAttribute("id")); }
                    graph.Add(element.GetAttribute("id"), parents);
                }
                else if (element.Name == "signed") events.Add(element);
                else throw new FormatException("Invalid state content.");
            }
            CooperativeTechExchangeGraphModel model = new CooperativeTechExchangeGraphModel(ParseNumber(state.GetAttribute("initialSilver")), graph);
            foreach (XmlElement e in events)
            {
                model = model.Sign(e.GetAttribute("id"), ParseNumber(e.GetAttribute("a")), ParseNumber(e.GetAttribute("b")));
                if (model.signings[model.signings.Count - 1].SilverPaid != ParseNumber(e.GetAttribute("paid"))) throw new FormatException("Invalid payment.");
            }
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Document is not canonical.");
            return model;
        }
    }
}
